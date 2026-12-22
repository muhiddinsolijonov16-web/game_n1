using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Core
{
    /// <summary>Ikki qo'shni hudud orasidagi bog'lanish (qo'shnilik grafining qirrasi). A &lt; B.</summary>
    public readonly struct MapEdge
    {
        public readonly int A;
        public readonly int B;

        /// <summary>Ikki hudud orasidagi umumiy chegara uzunligi.</summary>
        public readonly double SharedLength;

        public MapEdge(int a, int b, double sharedLength)
        {
            if (a < b)
            {
                A = a;
                B = b;
            }
            else
            {
                A = b;
                B = a;
            }

            SharedLength = sharedLength;
        }
    }

    /// <summary>Xaritadagi bitta hudud (Voronoi katagi).</summary>
    public sealed class MapRegion
    {
        public readonly int Id;

        /// <summary>Voronoi nuqtasi (Lloyd'dan keyin). Qal'a shu yerga qo'yiladi.</summary>
        public readonly MapPoint Site;

        /// <summary>Ko'pburchak og'irlik markazi.</summary>
        public readonly MapPoint Centroid;

        /// <summary>Hudud chegarasi: ko'pburchak uchlari (soat strelkasiga qarshi tartibda).</summary>
        public readonly MapPoint[] Polygon;

        public readonly double Area;

        /// <summary>Qo'shni hududlar id'lari (o'sish tartibida).</summary>
        public readonly int[] Neighbors;

        internal MapRegion(int id, MapPoint site, MapPoint centroid, MapPoint[] polygon, double area, int[] neighbors)
        {
            Id = id;
            Site = site;
            Centroid = centroid;
            Polygon = polygon;
            Area = area;
            Neighbors = neighbors;
        }
    }

    /// <summary>Tayyor xarita: hududlar, qo'shnilik grafi va boshlang'ich hududlar.</summary>
    public sealed class MapData
    {
        private readonly MapRegion[] _regions;
        private readonly MapEdge[] _edges;
        private readonly int[] _startRegionIds;

        public readonly int Seed;
        public readonly double Width;
        public readonly double Height;

        internal MapData(int seed, double width, double height, MapRegion[] regions, MapEdge[] edges, int[] startRegionIds)
        {
            Seed = seed;
            Width = width;
            Height = height;
            _regions = regions;
            _edges = edges;
            _startRegionIds = startRegionIds;
        }

        public int RegionCount
        {
            get { return _regions.Length; }
        }

        public IReadOnlyList<MapRegion> Regions
        {
            get { return _regions; }
        }

        /// <summary>Qo'shnilik grafining barcha qirralari (har juftlik bir marta).</summary>
        public IReadOnlyList<MapEdge> Edges
        {
            get { return _edges; }
        }

        /// <summary>O'yinchilar uchun boshlang'ich hududlar (bir-biridan uzoq). Indeks = o'yinchi tartibi.</summary>
        public IReadOnlyList<int> StartRegionIds
        {
            get { return _startRegionIds; }
        }

        /// <summary>Hudud id'si to'g'ri bo'lsa true.</summary>
        public bool IsValidRegion(int id)
        {
            return id >= 0 && id < _regions.Length;
        }

        /// <summary>Hududning qo'shnilari. Noto'g'ri id uchun bo'sh ro'yxat.</summary>
        public IReadOnlyList<int> GetNeighbors(int id)
        {
            if (!IsValidRegion(id))
            {
                return Array.Empty<int>();
            }

            return _regions[id].Neighbors;
        }

        /// <summary>Ikki hudud qo'shnimi? (Noto'g'ri id yoki o'zi bilan o'zi uchun false.)</summary>
        public bool AreAdjacent(int a, int b)
        {
            if (a == b || !IsValidRegion(a) || !IsValidRegion(b))
            {
                return false;
            }

            return Array.IndexOf(_regions[a].Neighbors, b) >= 0;
        }

        /// <summary>Konsolga chiqarish uchun matn: har bir hudud va uning qo'shnilari.</summary>
        public string ToDebugString()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("Xarita: seed=").Append(Seed.ToString(inv));
            sb.Append(", o'lcham=").Append(Width.ToString("0.##", inv)).Append("x").Append(Height.ToString("0.##", inv));
            sb.Append(", hududlar=").Append(_regions.Length.ToString(inv));
            sb.Append(", qirralar=").Append(_edges.Length.ToString(inv));
            sb.AppendLine();

            for (int i = 0; i < _regions.Length; i++)
            {
                MapRegion r = _regions[i];
                sb.Append("Hudud ").Append(r.Id.ToString(inv));
                sb.Append(" (maydon ").Append(r.Area.ToString("0.00", inv)).Append("): qo'shnilari -> ");
                for (int k = 0; k < r.Neighbors.Length; k++)
                {
                    if (k > 0) sb.Append(", ");
                    sb.Append(r.Neighbors[k].ToString(inv));
                }

                sb.AppendLine();
            }

            sb.Append("Boshlang'ich hududlar: ");
            for (int i = 0; i < _startRegionIds.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append("O'yinchi ").Append(i.ToString(inv)).Append(" = ").Append(_startRegionIds[i].ToString(inv));
            }

            return sb.ToString();
        }
    }
}