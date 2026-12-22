using System;
using System.Globalization;

namespace Game.Core
{
    /// <summary>
    /// Xarita nuqtasi (2D). Core'da UnityEngine.Vector2 ishlatib bo'lmaydi,
    /// shuning uchun o'zimizning kichik tuzilma. double ishlatamiz: hisob aniqroq va qurilmalar orasida barqaror.
    /// </summary>
    public readonly struct MapPoint : IEquatable<MapPoint>
    {
        public readonly double X;
        public readonly double Y;

        public MapPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public double SqrLength
        {
            get { return X * X + Y * Y; }
        }

        public double Length
        {
            get { return Math.Sqrt(SqrLength); }
        }

        public static MapPoint operator +(MapPoint a, MapPoint b)
        {
            return new MapPoint(a.X + b.X, a.Y + b.Y);
        }

        public static MapPoint operator -(MapPoint a, MapPoint b)
        {
            return new MapPoint(a.X - b.X, a.Y - b.Y);
        }

        public static MapPoint operator *(MapPoint a, double k)
        {
            return new MapPoint(a.X * k, a.Y * k);
        }

        public static double Dot(MapPoint a, MapPoint b)
        {
            return a.X * b.X + a.Y * b.Y;
        }

        public static double SqrDistance(MapPoint a, MapPoint b)
        {
            return (a - b).SqrLength;
        }

        public static double Distance(MapPoint a, MapPoint b)
        {
            return (a - b).Length;
        }

        public bool Equals(MapPoint other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is MapPoint && Equals((MapPoint)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X.GetHashCode() * 397) ^ Y.GetHashCode();
            }
        }

        public override string ToString()
        {
            return "(" + X.ToString("0.00", CultureInfo.InvariantCulture) + ", "
                   + Y.ToString("0.00", CultureInfo.InvariantCulture) + ")";
        }
    }
}