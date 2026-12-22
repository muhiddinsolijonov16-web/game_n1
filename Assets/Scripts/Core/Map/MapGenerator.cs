using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Protsedura xarita generatori. Faqat sof C#, tashqi kutubxona yo'q.
    /// Bosqichlar:
    ///  1) tasodifiy nuqtalar (bir-biridan juda yaqin emas)
    ///  2) Lloyd relaksatsiyasi (hududlar tekislanadi)
    ///  3) Voronoi hududlari (to'rtburchakni yarim tekisliklar bilan qirqish usuli)
    ///  4) qo'shnilik grafi (juda qisqa umumiy chegara hisobga olinmaydi, lekin graf uzilmaydi)
    ///  5) boshlang'ich hududlar (bir-biridan eng uzoq)
    /// Bir xil seed + bir xil sozlama = har doim bir xil xarita.
    /// </summary>
    public static class MapGenerator
    {
        private const double VertexEps = 1e-9;
        private const double LineEps = 1e-6;
        private const int PointRetryLimit = 200;

        public static MapData Generate(int seed)
        {
            return Generate(seed, null);
        }

        public static MapData Generate(int seed, MapGenConfig config)
        {
            MapGenConfig cfg = config != null ? config.Clone() : new MapGenConfig();
            cfg.Sanitize();

            var rng = new SeededRandom(seed);
            int count = cfg.ForcedTerritoryCount > 0
                ? cfg.ForcedTerritoryCount
                : rng.NextInt(cfg.MinTerritories, cfg.MaxTerritories + 1);

            for (int attempt = 1; attempt <= cfg.MaxAttempts; attempt++)
            {
                bool lastAttempt = attempt == cfg.MaxAttempts;
                MapData map = TryBuild(seed, cfg, rng, count, lastAttempt);
                if (map != null)
                {
                    return map;
                }
            }

            // Bu holat amalda yuz bermaydi (to'liq Voronoi grafi har doim bog'langan).
            throw new InvalidOperationException("Xarita yaratib bo'lmadi, seed=" + seed);
        }

        // ------------------------------------------------------------------
        // Bitta urinish
        // ------------------------------------------------------------------

        private static MapData TryBuild(int seed, MapGenConfig cfg, SeededRandom rng, int count, bool lastAttempt)
        {
            List<MapPoint> sites = GeneratePoints(rng, cfg, count);

            for (int it = 0; it < cfg.LloydIterations; it++)
            {
                sites = Relax(sites, cfg.Width, cfg.Height);
            }

            // Hudud id'lari tartibli bo'lsin: yuqoridan pastga, chapdan o'ngga.
            sites.Sort(CompareSites);

            MapPoint[][] cells = ComputeCells(sites, cfg.Width, cfg.Height);

            var areas = new double[count];
            double totalArea = 0.0;
            for (int i = 0; i < count; i++)
            {
                if (cells[i].Length < 3)
                {
                    return null;
                }

                areas[i] = PolygonArea(cells[i]);
                totalArea += areas[i];
            }

            double minArea = lastAttempt ? 1e-9 : (totalArea / count) * cfg.MinRegionAreaFactor;
            for (int i = 0; i < count; i++)
            {
                if (areas[i] < minArea)
                {
                    return null;
                }
            }

            // --- Qo'shnilik grafi ---
            var kept = new List<MapEdge>();
            var dropped = new List<MapEdge>();
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    double len = SharedEdgeLength(cells[i], sites[i], sites[j]);
                    if (len <= LineEps)
                    {
                        continue; // faqat bir nuqtada tegadi yoki umuman tegmaydi
                    }

                    var edge = new MapEdge(i, j, len);
                    if (len >= cfg.MinSharedEdgeLength)
                    {
                        kept.Add(edge);
                    }
                    else
                    {
                        dropped.Add(edge);
                    }
                }
            }

            // Graf uzilib qolmasligi uchun: tashlab yuborilgan qirralardan eng uzunlarini qaytaramiz.
            var parent = new int[count];
            for (int i = 0; i < count; i++)
            {
                parent[i] = i;
            }

            for (int i = 0; i < kept.Count; i++)
            {
                Union(parent, kept[i].A, kept[i].B);
            }

            dropped.Sort(CompareEdgesLongestFirst);
            for (int i = 0; i < dropped.Count; i++)
            {
                if (Find(parent, dropped[i].A) != Find(parent, dropped[i].B))
                {
                    Union(parent, dropped[i].A, dropped[i].B);
                    kept.Add(dropped[i]);
                }
            }

            int root = Find(parent, 0);
            for (int i = 1; i < count; i++)
            {
                if (Find(parent, i) != root)
                {
                    return null; // graf bog'lanmagan -> yangi urinish
                }
            }

            kept.Sort(CompareEdgesById);

            // --- Qo'shni ro'yxatlari ---
            var neighborLists = new List<int>[count];
            for (int i = 0; i < count; i++)
            {
                neighborLists[i] = new List<int>();
            }

            for (int i = 0; i < kept.Count; i++)
            {
                neighborLists[kept[i].A].Add(kept[i].B);
                neighborLists[kept[i].B].Add(kept[i].A);
            }

            var neighborArrays = new int[count][];
            for (int i = 0; i < count; i++)
            {
                neighborLists[i].Sort();
                neighborArrays[i] = neighborLists[i].ToArray();
            }

            // --- Hududlar ---
            var regions = new MapRegion[count];
            for (int i = 0; i < count; i++)
            {
                regions[i] = new MapRegion(i, sites[i], PolygonCentroid(cells[i]), cells[i], areas[i], neighborArrays[i]);
            }

            int[] starts = SelectStartRegions(sites, neighborArrays, cfg.PlayerCount, cfg.Width, cfg.Height);

            return new MapData(seed, cfg.Width, cfg.Height, regions, kept.ToArray(), starts);
        }

        // ------------------------------------------------------------------
        // 1) Nuqtalar
        // ------------------------------------------------------------------

        private static List<MapPoint> GeneratePoints(SeededRandom rng, MapGenConfig cfg, int count)
        {
            double minX = cfg.EdgeMargin;
            double maxX = cfg.Width - cfg.EdgeMargin;
            double minY = cfg.EdgeMargin;
            double maxY = cfg.Height - cfg.EdgeMargin;

            double idealSpacing = Math.Sqrt(cfg.Width * cfg.Height / count);
            double minDist = cfg.MinPointDistanceFactor * idealSpacing;

            var points = new List<MapPoint>(count);
            int failures = 0;

            while (points.Count < count)
            {
                var p = new MapPoint(rng.NextDouble(minX, maxX), rng.NextDouble(minY, maxY));

                if (minDist < 1e-9 || IsFarEnough(points, p, minDist))
                {
                    points.Add(p);
                    failures = 0;
                }
                else
                {
                    failures++;
                    if (failures >= PointRetryLimit)
                    {
                        // Joy yetmayapti: talabni biroz yumshatamiz. Sikl albatta tugaydi.
                        minDist *= 0.9;
                        failures = 0;
                    }
                }
            }

            return points;
        }

        private static bool IsFarEnough(List<MapPoint> points, MapPoint p, double minDist)
        {
            double minSqr = minDist * minDist;
            for (int i = 0; i < points.Count; i++)
            {
                if (MapPoint.SqrDistance(points[i], p) < minSqr)
                {
                    return false;
                }
            }

            return true;
        }

        private static int CompareSites(MapPoint a, MapPoint b)
        {
            int c = a.Y.CompareTo(b.Y);
            return c != 0 ? c : a.X.CompareTo(b.X);
        }

        // ------------------------------------------------------------------
        // 2) Lloyd relaksatsiyasi
        // ------------------------------------------------------------------

        private static List<MapPoint> Relax(List<MapPoint> sites, double width, double height)
        {
            MapPoint[][] cells = ComputeCells(sites, width, height);
            var result = new List<MapPoint>(sites.Count);
            for (int i = 0; i < sites.Count; i++)
            {
                if (cells[i].Length >= 3 && PolygonArea(cells[i]) > 1e-9)
                {
                    result.Add(PolygonCentroid(cells[i]));
                }
                else
                {
                    result.Add(sites[i]);
                }
            }

            return result;
        }

        // ------------------------------------------------------------------
        // 3) Voronoi
        // ------------------------------------------------------------------

        /// <summary>
        /// Har bir nuqta uchun hudud: butun xarita to'rtburchagini boshqa nuqtalargacha bo'lgan
        /// o'rta perpendikulyar (bisektor) bilan ketma-ket qirqamiz. Nuqtalar soni kichik (8-12),
        /// shuning uchun O(n^2) yetarli va juda ishonchli.
        /// </summary>
        private static MapPoint[][] ComputeCells(List<MapPoint> sites, double width, double height)
        {
            int n = sites.Count;
            var cells = new MapPoint[n][];

            for (int i = 0; i < n; i++)
            {
                var poly = new List<MapPoint>(8)
                {
                    new MapPoint(0.0, 0.0),
                    new MapPoint(width, 0.0),
                    new MapPoint(width, height),
                    new MapPoint(0.0, height)
                };

                for (int j = 0; j < n && poly.Count > 0; j++)
                {
                    if (j == i)
                    {
                        continue;
                    }

                    MapPoint normal = sites[j] - sites[i];
                    if (normal.SqrLength < 1e-18)
                    {
                        continue; // bir xil nuqta, o'tkazib yuboramiz
                    }

                    MapPoint mid = (sites[i] + sites[j]) * 0.5;
                    poly = ClipHalfPlane(poly, mid, normal);
                }

                RemoveDuplicateVertices(poly);
                cells[i] = poly.ToArray();
            }

            return cells;
        }

        /// <summary>Ko'pburchakni yarim tekislik bilan qirqadi: Dot(p - mid, normal) &lt;= 0 tomoni qoladi.</summary>
        private static List<MapPoint> ClipHalfPlane(List<MapPoint> poly, MapPoint mid, MapPoint normal)
        {
            var result = new List<MapPoint>(poly.Count + 2);
            int cnt = poly.Count;

            for (int k = 0; k < cnt; k++)
            {
                MapPoint a = poly[k];
                MapPoint b = poly[(k + 1) % cnt];

                double da = MapPoint.Dot(a - mid, normal);
                double db = MapPoint.Dot(b - mid, normal);
                bool insideA = da <= 0.0;
                bool insideB = db <= 0.0;

                if (insideA)
                {
                    result.Add(a);
                }

                if (insideA != insideB)
                {
                    double t = da / (da - db);
                    result.Add(new MapPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
                }
            }

            return result;
        }

        private static void RemoveDuplicateVertices(List<MapPoint> poly)
        {
            double epsSqr = VertexEps * VertexEps;

            for (int k = poly.Count - 1; k >= 0 && poly.Count > 1; k--)
            {
                int next = (k + 1) % poly.Count;
                if (next != k && MapPoint.SqrDistance(poly[k], poly[next]) < epsSqr)
                {
                    poly.RemoveAt(k);
                }
            }
        }

        private static double PolygonArea(MapPoint[] poly)
        {
            double sum = 0.0;
            for (int k = 0; k < poly.Length; k++)
            {
                MapPoint p = poly[k];
                MapPoint q = poly[(k + 1) % poly.Length];
                sum += p.X * q.Y - q.X * p.Y;
            }

            return Math.Abs(sum) * 0.5;
        }

        private static MapPoint PolygonCentroid(MapPoint[] poly)
        {
            double a = 0.0;
            double cx = 0.0;
            double cy = 0.0;

            for (int k = 0; k < poly.Length; k++)
            {
                MapPoint p = poly[k];
                MapPoint q = poly[(k + 1) % poly.Length];
                double cross = p.X * q.Y - q.X * p.Y;
                a += cross;
                cx += (p.X + q.X) * cross;
                cy += (p.Y + q.Y) * cross;
            }

            if (Math.Abs(a) < 1e-12)
            {
                // Yo'qolgan (yassi) ko'pburchak: uchlarning o'rtachasi.
                double sx = 0.0;
                double sy = 0.0;
                for (int k = 0; k < poly.Length; k++)
                {
                    sx += poly[k].X;
                    sy += poly[k].Y;
                }

                int len = poly.Length > 0 ? poly.Length : 1;
                return new MapPoint(sx / len, sy / len);
            }

            a *= 0.5;
            return new MapPoint(cx / (6.0 * a), cy / (6.0 * a));
        }

        // ------------------------------------------------------------------
        // 4) Qo'shnilik
        // ------------------------------------------------------------------

        /// <summary>
        /// i-hudud ko'pburchagining (i, j) bisektori ustida yotgan tomonlari uzunligi yig'indisi.
        /// Aynan shu tomon ikki hududning umumiy chegarasi.
        /// </summary>
        private static double SharedEdgeLength(MapPoint[] poly, MapPoint siteI, MapPoint siteJ)
        {
            MapPoint normal = siteJ - siteI;
            double normalLength = normal.Length;
            if (normalLength < 1e-12)
            {
                return 0.0;
            }

            MapPoint mid = (siteI + siteJ) * 0.5;
            double total = 0.0;

            for (int k = 0; k < poly.Length; k++)
            {
                MapPoint a = poly[k];
                MapPoint b = poly[(k + 1) % poly.Length];

                double da = Math.Abs(MapPoint.Dot(a - mid, normal)) / normalLength;
                double db = Math.Abs(MapPoint.Dot(b - mid, normal)) / normalLength;

                if (da <= LineEps && db <= LineEps)
                {
                    total += MapPoint.Distance(a, b);
                }
            }

            return total;
        }

        private static int CompareEdgesLongestFirst(MapEdge x, MapEdge y)
        {
            int c = y.SharedLength.CompareTo(x.SharedLength);
            if (c != 0) return c;
            c = x.A.CompareTo(y.A);
            return c != 0 ? c : x.B.CompareTo(y.B);
        }

        private static int CompareEdgesById(MapEdge x, MapEdge y)
        {
            int c = x.A.CompareTo(y.A);
            return c != 0 ? c : x.B.CompareTo(y.B);
        }

        private static int Find(int[] parent, int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }

            return x;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Find(parent, a);
            int rb = Find(parent, b);
            if (ra != rb)
            {
                parent[rb] = ra;
            }
        }

        // ------------------------------------------------------------------
        // 5) Boshlang'ich hududlar
        // ------------------------------------------------------------------

        /// <summary>
        /// Boshlang'ich hududlarni bir-biridan iloji boricha uzoq tanlaydi.
        /// Avval graf bo'yicha qadamlar soni (nechta hudud orqali o'tish), teng bo'lsa to'g'ri chiziq masofasi hisobga olinadi.
        /// </summary>
        private static int[] SelectStartRegions(List<MapPoint> sites, int[][] neighbors, int playerCount, double width, double height)
        {
            int n = sites.Count;
            int p = playerCount < n ? playerCount : n;
            if (p < 1) p = 1;

            if (p == 1)
            {
                var center = new MapPoint(width * 0.5, height * 0.5);
                int best = 0;
                double bestDist = double.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    double d = MapPoint.SqrDistance(sites[i], center);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = i;
                    }
                }

                return new[] { best };
            }

            int[][] hops = new int[n][];
            for (int i = 0; i < n; i++)
            {
                hops[i] = BfsDistances(neighbors, i);
            }

            var chosen = new List<int>(p);

            // Eng uzoq juftlik.
            int bestA = 0;
            int bestB = 1;
            int bestHops = -1;
            double bestSqr = -1.0;
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    int h = hops[i][j];
                    double d = MapPoint.SqrDistance(sites[i], sites[j]);
                    if (h > bestHops || (h == bestHops && d > bestSqr))
                    {
                        bestHops = h;
                        bestSqr = d;
                        bestA = i;
                        bestB = j;
                    }
                }
            }

            chosen.Add(bestA);
            chosen.Add(bestB);

            // Qolganlari: tanlanganlardan eng uzoq turgan hudud.
            while (chosen.Count < p)
            {
                int bestCandidate = -1;
                int candHops = -1;
                double candSqr = -1.0;

                for (int c = 0; c < n; c++)
                {
                    if (chosen.Contains(c))
                    {
                        continue;
                    }

                    int minHops = int.MaxValue;
                    double minSqr = double.MaxValue;
                    for (int k = 0; k < chosen.Count; k++)
                    {
                        int h = hops[c][chosen[k]];
                        if (h < minHops) minHops = h;

                        double d = MapPoint.SqrDistance(sites[c], sites[chosen[k]]);
                        if (d < minSqr) minSqr = d;
                    }

                    if (minHops > candHops || (minHops == candHops && minSqr > candSqr))
                    {
                        candHops = minHops;
                        candSqr = minSqr;
                        bestCandidate = c;
                    }
                }

                if (bestCandidate < 0)
                {
                    break;
                }

                chosen.Add(bestCandidate);
            }

            return chosen.ToArray();
        }

        private static int[] BfsDistances(int[][] neighbors, int start)
        {
            int n = neighbors.Length;
            var dist = new int[n];
            for (int i = 0; i < n; i++)
            {
                dist[i] = int.MaxValue;
            }

            var queue = new Queue<int>();
            dist[start] = 0;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int[] list = neighbors[cur];
                for (int k = 0; k < list.Length; k++)
                {
                    int nb = list[k];
                    if (dist[nb] == int.MaxValue)
                    {
                        dist[nb] = dist[cur] + 1;
                        queue.Enqueue(nb);
                    }
                }
            }

            return dist;
        }
    }
}