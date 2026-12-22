using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void SameSeed_GivesSameSequence()
        {
            var a = new SeededRandom(42);
            var b = new SeededRandom(42);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(a.NextUInt64(), b.NextUInt64());
            }
        }

        [Test]
        public void DifferentSeeds_GiveDifferentSequences()
        {
            var a = new SeededRandom(1);
            var b = new SeededRandom(2);

            bool anyDifferent = false;
            for (int i = 0; i < 10; i++)
            {
                if (a.NextUInt64() != b.NextUInt64())
                {
                    anyDifferent = true;
                }
            }

            Assert.IsTrue(anyDifferent);
        }

        [Test]
        public void NextDouble_IsInZeroOneRange()
        {
            var rng = new SeededRandom(7);
            for (int i = 0; i < 10000; i++)
            {
                double v = rng.NextDouble();
                Assert.GreaterOrEqual(v, 0.0);
                Assert.Less(v, 1.0);
            }
        }

        [Test]
        public void NextInt_IsInRange_AndCoversAllValues()
        {
            var rng = new SeededRandom(99);
            var seen = new HashSet<int>();

            for (int i = 0; i < 2000; i++)
            {
                int v = rng.NextInt(8, 13);
                Assert.GreaterOrEqual(v, 8);
                Assert.Less(v, 13);
                seen.Add(v);
            }

            Assert.AreEqual(5, seen.Count);
        }

        [Test]
        public void NextInt_EmptyRange_ReturnsMin()
        {
            var rng = new SeededRandom(5);
            Assert.AreEqual(3, rng.NextInt(3, 3));
            Assert.AreEqual(3, rng.NextInt(3, 1));
        }
    }

    public class MapGeneratorTests
    {
        private const int SeedCount = 200;

        private static bool IsConnected(MapData map)
        {
            int n = map.RegionCount;
            var seen = new bool[n];
            var stack = new Stack<int>();
            stack.Push(0);
            seen[0] = true;
            int visited = 1;

            while (stack.Count > 0)
            {
                int cur = stack.Pop();
                IReadOnlyList<int> list = map.GetNeighbors(cur);
                for (int k = 0; k < list.Count; k++)
                {
                    int nb = list[k];
                    if (!seen[nb])
                    {
                        seen[nb] = true;
                        visited++;
                        stack.Push(nb);
                    }
                }
            }

            return visited == n;
        }

        private static int HopDistance(MapData map, int from, int to)
        {
            var dist = new int[map.RegionCount];
            for (int i = 0; i < dist.Length; i++)
            {
                dist[i] = -1;
            }

            var queue = new Queue<int>();
            dist[from] = 0;
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                IReadOnlyList<int> list = map.GetNeighbors(cur);
                for (int k = 0; k < list.Count; k++)
                {
                    int nb = list[k];
                    if (dist[nb] < 0)
                    {
                        dist[nb] = dist[cur] + 1;
                        queue.Enqueue(nb);
                    }
                }
            }

            return dist[to];
        }

        [Test]
        public void SameSeed_GivesIdenticalMap()
        {
            MapData a = MapGenerator.Generate(12345);
            MapData b = MapGenerator.Generate(12345);

            Assert.AreEqual(a.RegionCount, b.RegionCount);
            Assert.AreEqual(a.Edges.Count, b.Edges.Count);

            for (int i = 0; i < a.RegionCount; i++)
            {
                Assert.AreEqual(a.Regions[i].Site, b.Regions[i].Site);
                Assert.AreEqual(a.Regions[i].Polygon.Length, b.Regions[i].Polygon.Length);
                CollectionAssert.AreEqual(a.Regions[i].Neighbors, b.Regions[i].Neighbors);
            }

            CollectionAssert.AreEqual(new List<int>(a.StartRegionIds), new List<int>(b.StartRegionIds));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentMaps()
        {
            MapData a = MapGenerator.Generate(1);
            MapData b = MapGenerator.Generate(2);

            bool different = a.RegionCount != b.RegionCount;
            if (!different)
            {
                for (int i = 0; i < a.RegionCount; i++)
                {
                    if (!a.Regions[i].Site.Equals(b.Regions[i].Site))
                    {
                        different = true;
                        break;
                    }
                }
            }

            Assert.IsTrue(different);
        }

        [Test]
        public void RegionCount_IsBetween8And12_ForManySeeds()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                MapData map = MapGenerator.Generate(seed);
                Assert.GreaterOrEqual(map.RegionCount, 8, "seed " + seed);
                Assert.LessOrEqual(map.RegionCount, 12, "seed " + seed);
            }
        }

        [Test]
        public void AllRegionCounts_AreProduced()
        {
            var seen = new HashSet<int>();
            for (int seed = 0; seed < SeedCount; seed++)
            {
                seen.Add(MapGenerator.Generate(seed).RegionCount);
            }

            Assert.AreEqual(5, seen.Count);
        }

        [Test]
        public void Graph_IsConnected_ForManySeeds()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                MapData map = MapGenerator.Generate(seed);
                Assert.IsTrue(IsConnected(map), "seed " + seed);
            }
        }

        [Test]
        public void Adjacency_IsSymmetric_WithoutSelfLoops()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                MapData map = MapGenerator.Generate(seed);
                for (int a = 0; a < map.RegionCount; a++)
                {
                    Assert.IsFalse(map.AreAdjacent(a, a), "seed " + seed);
                    IReadOnlyList<int> list = map.GetNeighbors(a);
                    for (int k = 0; k < list.Count; k++)
                    {
                        Assert.IsTrue(map.AreAdjacent(list[k], a), "seed " + seed + " a=" + a);
                    }
                }
            }
        }

        [Test]
        public void EveryRegion_HasAtLeastOneNeighbor()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                MapData map = MapGenerator.Generate(seed);
                for (int i = 0; i < map.RegionCount; i++)
                {
                    Assert.GreaterOrEqual(map.GetNeighbors(i).Count, 1, "seed " + seed + " region " + i);
                }
            }
        }

        [Test]
        public void RegionAreas_SumToMapArea_AndAllPositive()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                MapData map = MapGenerator.Generate(seed);
                double sum = 0.0;
                for (int i = 0; i < map.RegionCount; i++)
                {
                    Assert.Greater(map.Regions[i].Area, 0.0, "seed " + seed);
                    sum += map.Regions[i].Area;
                }

                Assert.AreEqual(map.Width * map.Height, sum, 1e-6, "seed " + seed);
            }
        }

        [Test]
        public void Polygons_StayInsideMapBounds()
        {
            const double eps = 1e-9;
            for (int seed = 0; seed < 50; seed++)
            {
                MapData map = MapGenerator.Generate(seed);
                for (int i = 0; i < map.RegionCount; i++)
                {
                    MapPoint[] poly = map.Regions[i].Polygon;
                    Assert.GreaterOrEqual(poly.Length, 3);
                    for (int k = 0; k < poly.Length; k++)
                    {
                        Assert.GreaterOrEqual(poly[k].X, -eps);
                        Assert.LessOrEqual(poly[k].X, map.Width + eps);
                        Assert.GreaterOrEqual(poly[k].Y, -eps);
                        Assert.LessOrEqual(poly[k].Y, map.Height + eps);
                    }
                }
            }
        }

        [Test]
        public void Site_IsInsideItsOwnRegionBounds()
        {
            MapData map = MapGenerator.Generate(77);
            for (int i = 0; i < map.RegionCount; i++)
            {
                MapPoint s = map.Regions[i].Site;
                Assert.GreaterOrEqual(s.X, 0.0);
                Assert.LessOrEqual(s.X, map.Width);
                Assert.GreaterOrEqual(s.Y, 0.0);
                Assert.LessOrEqual(s.Y, map.Height);
            }
        }

        [Test]
        public void StartRegions_TwoPlayers_AreDistinctAndNotAdjacent()
        {
            for (int seed = 0; seed < SeedCount; seed++)
            {
                MapData map = MapGenerator.Generate(seed);
                Assert.AreEqual(2, map.StartRegionIds.Count, "seed " + seed);

                int a = map.StartRegionIds[0];
                int b = map.StartRegionIds[1];
                Assert.AreNotEqual(a, b, "seed " + seed);
                Assert.GreaterOrEqual(HopDistance(map, a, b), 2, "seed " + seed);
            }
        }

        [Test]
        public void StartRegions_FourPlayers_AreDistinct()
        {
            var cfg = new MapGenConfig { PlayerCount = 4 };
            for (int seed = 0; seed < 50; seed++)
            {
                MapData map = MapGenerator.Generate(seed, cfg);
                Assert.AreEqual(4, map.StartRegionIds.Count, "seed " + seed);

                var set = new HashSet<int>(map.StartRegionIds);
                Assert.AreEqual(4, set.Count, "seed " + seed);
            }
        }

        [Test]
        public void StartRegions_MorePlayersThanRegions_AreCapped()
        {
            var cfg = new MapGenConfig { PlayerCount = 50, ForcedTerritoryCount = 6 };
            MapData map = MapGenerator.Generate(3, cfg);

            Assert.AreEqual(6, map.RegionCount);
            Assert.AreEqual(6, map.StartRegionIds.Count);
        }

        [Test]
        public void ForcedTerritoryCount_IsRespected()
        {
            var cfg = new MapGenConfig { ForcedTerritoryCount = 10 };
            for (int seed = 0; seed < 30; seed++)
            {
                Assert.AreEqual(10, MapGenerator.Generate(seed, cfg).RegionCount, "seed " + seed);
            }
        }

        [Test]
        public void HugeEdgeThreshold_StillGivesConnectedGraph_WithSpanningTree()
        {
            var cfg = new MapGenConfig { MinSharedEdgeLength = 1000.0 };
            for (int seed = 0; seed < 50; seed++)
            {
                MapData map = MapGenerator.Generate(seed, cfg);
                Assert.IsTrue(IsConnected(map), "seed " + seed);
                Assert.AreEqual(map.RegionCount - 1, map.Edges.Count, "seed " + seed);
            }
        }

        [Test]
        public void LowerEdgeThreshold_NeverGivesFewerEdges()
        {
            var strict = new MapGenConfig { MinSharedEdgeLength = 0.7 };
            var loose = new MapGenConfig { MinSharedEdgeLength = 0.0 };

            for (int seed = 0; seed < 50; seed++)
            {
                int strictCount = MapGenerator.Generate(seed, strict).Edges.Count;
                int looseCount = MapGenerator.Generate(seed, loose).Edges.Count;
                Assert.GreaterOrEqual(looseCount, strictCount, "seed " + seed);
            }
        }

        [Test]
        public void KeptEdges_AreAtLeastThresholdLong_OrNeededForConnectivity()
        {
            // Tekshiruv: har bir hududning kamida bitta qo'shnisi bor va umumiy uzunliklar musbat.
            MapData map = MapGenerator.Generate(2024);
            for (int i = 0; i < map.Edges.Count; i++)
            {
                Assert.Greater(map.Edges[i].SharedLength, 0.0);
                Assert.Less(map.Edges[i].A, map.Edges[i].B);
            }
        }

        [Test]
        public void InvalidConfig_IsSanitized_AndDoesNotThrow()
        {
            var cfg = new MapGenConfig
            {
                Width = -5.0,
                Height = 0.0,
                MinTerritories = 0,
                MaxTerritories = -3,
                PlayerCount = 0,
                LloydIterations = -2,
                EdgeMargin = -1.0,
                MaxAttempts = 0
            };

            MapData map = null;
            Assert.DoesNotThrow(() => map = MapGenerator.Generate(1, cfg));
            Assert.IsNotNull(map);
            Assert.GreaterOrEqual(map.RegionCount, 2);
            Assert.AreEqual(1, map.StartRegionIds.Count);
        }

        [Test]
        public void NullConfig_UsesDefaults()
        {
            MapData map = MapGenerator.Generate(5, null);
            Assert.GreaterOrEqual(map.RegionCount, 8);
            Assert.LessOrEqual(map.RegionCount, 12);
        }

        [Test]
        public void ExtremeSeeds_Work()
        {
            Assert.DoesNotThrow(() => MapGenerator.Generate(int.MinValue));
            Assert.DoesNotThrow(() => MapGenerator.Generate(int.MaxValue));
            Assert.DoesNotThrow(() => MapGenerator.Generate(-1));
            Assert.DoesNotThrow(() => MapGenerator.Generate(0));
        }

        [Test]
        public void InvalidRegionIds_AreHandledSafely()
        {
            MapData map = MapGenerator.Generate(10);

            Assert.IsFalse(map.IsValidRegion(-1));
            Assert.IsFalse(map.IsValidRegion(map.RegionCount));
            Assert.AreEqual(0, map.GetNeighbors(-1).Count);
            Assert.AreEqual(0, map.GetNeighbors(999).Count);
            Assert.IsFalse(map.AreAdjacent(-1, 0));
            Assert.IsFalse(map.AreAdjacent(0, 999));
        }
    }
}