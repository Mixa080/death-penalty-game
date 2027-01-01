using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    /// <summary>
    /// Двумерная математика симуляции. Оси X/Y соответствуют X/Z мира Unity.
    /// Никаких зависимостей от UnityEngine: этот слой тестируется обычным dotnet.
    /// </summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2 Zero => new Vec2(0f, 0f);
        public static Vec2 Right => new Vec2(1f, 0f);
        public static Vec2 Up => new Vec2(0f, 1f);

        public float SqrMagnitude => X * X + Y * Y;
        public float Magnitude => MathF.Sqrt(SqrMagnitude);

        public Vec2 Normalized
        {
            get
            {
                float magnitude = Magnitude;
                return magnitude > 0.0001f ? new Vec2(X / magnitude, Y / magnitude) : Zero;
            }
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 a) => new Vec2(-a.X, -a.Y);
        public static Vec2 operator *(Vec2 a, float scalar) => new Vec2(a.X * scalar, a.Y * scalar);
        public static Vec2 operator *(float scalar, Vec2 a) => a * scalar;
        public static Vec2 operator /(Vec2 a, float scalar) => new Vec2(a.X / scalar, a.Y / scalar);

        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        public static float Cross(Vec2 a, Vec2 b) => a.X * b.Y - a.Y * b.X;
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Magnitude;
        public static float SqrDistance(Vec2 a, Vec2 b) => (a - b).SqrMagnitude;

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t)
        {
            t = Math2.Clamp01(t);
            return new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        public static Vec2 ClampMagnitude(Vec2 value, float maxLength)
        {
            float sqr = value.SqrMagnitude;
            if (sqr <= maxLength * maxLength || sqr <= 0.000001f)
            {
                return value;
            }

            return value.Normalized * maxLength;
        }

        public static Vec2 Perpendicular(Vec2 value) => new Vec2(-value.Y, value.X);

        public static Vec2 FromAngle(float radians) => new Vec2(MathF.Cos(radians), MathF.Sin(radians));

        public static Vec2 Rotate(Vec2 value, float radians)
        {
            float cos = MathF.Cos(radians);
            float sin = MathF.Sin(radians);
            return new Vec2(value.X * cos - value.Y * sin, value.X * sin + value.Y * cos);
        }

        public bool Equals(Vec2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is Vec2 other && Equals(other);
        public override int GetHashCode() => (X.GetHashCode() * 397) ^ Y.GetHashCode();
        public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);
        public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);
        public override string ToString() => $"({X:0.##}, {Y:0.##})";
    }

    public static class Math2
    {
        public const float Epsilon = 0.0001f;

        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        public static float Clamp(float value, float min, float max) =>
            value < min ? min : value > max ? max : value;

        public static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;

        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static float InverseLerp(float a, float b, float value)
        {
            if (MathF.Abs(b - a) < Epsilon)
            {
                return 0f;
            }

            return Clamp01((value - a) / (b - a));
        }

        public static bool Approximately(float a, float b) => MathF.Abs(a - b) <= Epsilon;
    }

    /// <summary>Прямоугольник, выровненный по осям. Для прототипа этого достаточно.</summary>
    public readonly struct Rect2
    {
        public readonly Vec2 Center;
        public readonly Vec2 HalfSize;

        public Rect2(Vec2 center, Vec2 halfSize)
        {
            Center = center;
            HalfSize = new Vec2(MathF.Abs(halfSize.X), MathF.Abs(halfSize.Y));
        }

        public float MinX => Center.X - HalfSize.X;
        public float MaxX => Center.X + HalfSize.X;
        public float MinY => Center.Y - HalfSize.Y;
        public float MaxY => Center.Y + HalfSize.Y;
        public Vec2 Size => HalfSize * 2f;
        public Vec2 Min => new Vec2(MinX, MinY);
        public Vec2 Max => new Vec2(MaxX, MaxY);

        public bool Contains(Vec2 point, float margin = 0f)
        {
            return point.X >= MinX - margin && point.X <= MaxX + margin &&
                   point.Y >= MinY - margin && point.Y <= MaxY + margin;
        }

        public Vec2 ClosestPoint(Vec2 point)
        {
            return new Vec2(
                Math2.Clamp(point.X, MinX, MaxX),
                Math2.Clamp(point.Y, MinY, MaxY));
        }

        public bool OverlapsCircle(Vec2 center, float radius)
        {
            Vec2 closest = ClosestPoint(center);
            return Vec2.SqrDistance(closest, center) <= radius * radius;
        }

        public bool Overlaps(Rect2 other)
        {
            return MinX <= other.MaxX && MaxX >= other.MinX &&
                   MinY <= other.MaxY && MaxY >= other.MinY;
        }
    }

    public static class Geometry2
    {
        public static bool SegmentsIntersect(Vec2 a, Vec2 b, Vec2 c, Vec2 d)
        {
            float denominator = Vec2.Cross(b - a, d - c);
            if (MathF.Abs(denominator) < Math2.Epsilon)
            {
                return false;
            }

            Vec2 difference = c - a;
            float t = Vec2.Cross(difference, d - c) / denominator;
            float u = Vec2.Cross(difference, b - a) / denominator;

            return t >= 0f && t <= 1f && u >= 0f && u <= 1f;
        }

        /// <summary>Пересечение отрезка с AABB через slab-метод.</summary>
        public static bool SegmentIntersectsRect(Vec2 start, Vec2 end, Rect2 rect)
        {
            Vec2 delta = end - start;
            float tMin = 0f;
            float tMax = 1f;

            if (MathF.Abs(delta.X) < Math2.Epsilon)
            {
                if (start.X < rect.MinX || start.X > rect.MaxX)
                {
                    return false;
                }
            }
            else
            {
                float tx1 = (rect.MinX - start.X) / delta.X;
                float tx2 = (rect.MaxX - start.X) / delta.X;
                if (tx1 > tx2)
                {
                    float swap = tx1;
                    tx1 = tx2;
                    tx2 = swap;
                }

                tMin = MathF.Max(tMin, tx1);
                tMax = MathF.Min(tMax, tx2);
                if (tMin > tMax)
                {
                    return false;
                }
            }

            if (MathF.Abs(delta.Y) < Math2.Epsilon)
            {
                if (start.Y < rect.MinY || start.Y > rect.MaxY)
                {
                    return false;
                }
            }
            else
            {
                float ty1 = (rect.MinY - start.Y) / delta.Y;
                float ty2 = (rect.MaxY - start.Y) / delta.Y;
                if (ty1 > ty2)
                {
                    float swap = ty1;
                    ty1 = ty2;
                    ty2 = swap;
                }

                tMin = MathF.Max(tMin, ty1);
                tMax = MathF.Min(tMax, ty2);
                if (tMin > tMax)
                {
                    return false;
                }
            }

            return true;
        }

        public static Vec2 ClosestPointOnSegment(Vec2 point, Vec2 a, Vec2 b)
        {
            Vec2 ab = b - a;
            float lengthSquared = ab.SqrMagnitude;
            if (lengthSquared < Math2.Epsilon)
            {
                return a;
            }

            float t = Math2.Clamp01(Vec2.Dot(point - a, ab) / lengthSquared);
            return a + ab * t;
        }

        public static float DistancePointToSegment(Vec2 point, Vec2 a, Vec2 b)
        {
            return Vec2.Distance(point, ClosestPointOnSegment(point, a, b));
        }

        public static bool PointInPolygon(Vec2 point, IReadOnlyList<Vec2> polygon)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return false;
            }

            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vec2 a = polygon[j];
                Vec2 b = polygon[i];
                if ((a.Y > point.Y) != (b.Y > point.Y) &&
                    point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        public static float DistancePointToPolygon(Vec2 point, IReadOnlyList<Vec2> polygon)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return float.MaxValue;
            }

            if (PointInPolygon(point, polygon))
            {
                return 0f;
            }

            float best = float.MaxValue;
            for (int i = 0; i < polygon.Count; i++)
            {
                Vec2 a = polygon[i];
                Vec2 b = polygon[(i + 1) % polygon.Count];
                best = MathF.Min(best, DistancePointToSegment(point, a, b));
            }

            return best;
        }

        public static bool SegmentIntersectsPolygon(Vec2 start, Vec2 end, IReadOnlyList<Vec2> polygon)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return false;
            }

            if (PointInPolygon(start, polygon) || PointInPolygon(end, polygon))
            {
                return true;
            }

            for (int i = 0; i < polygon.Count; i++)
            {
                Vec2 a = polygon[i];
                Vec2 b = polygon[(i + 1) % polygon.Count];
                if (SegmentsIntersect(start, end, a, b))
                {
                    return true;
                }
            }

            return false;
        }

        public static float SignedArea(IReadOnlyList<Vec2> polygon)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return 0f;
            }

            float sum = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                Vec2 a = polygon[i];
                Vec2 b = polygon[(i + 1) % polygon.Count];
                sum += a.X * b.Y - b.X * a.Y;
            }

            return sum * 0.5f;
        }
    }
}
