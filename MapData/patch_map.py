from pathlib import Path

p = Path(r'D:\WAR\Assets\_Game\Scripts\Simulation\MapData.cs')
s = p.read_text(encoding='utf-8-sig')

old = '''        public bool BlocksMovement;
        public CoverHeight CoverHeight;
'''
new = '''        public bool BlocksMovement;
        public CoverHeight CoverHeight;
        /// <summary>Реальный контур здания; null для простых прямоугольников.</summary>
        public Vec2[] Polygon;
        public bool HasPolygon => Polygon != null && Polygon.Length >= 3;
'''
assert old in s
s = s.replace(old, new, 1)

old = '''            Obstacles.Add(obstacle);
            return obstacle;
        }

        public void Build()
'''
new = '''            Obstacles.Add(obstacle);
            return obstacle;
        }

        /// <summary>Добавляет здание/сооружение по реальному контуру (например, из OpenStreetMap).</summary>
        public Obstacle AddObstaclePolygon(string name, IReadOnlyList<Vec2> points, float height,
            bool blocksSight, bool blocksMovement, CoverHeight coverHeight)
        {
            if (points == null || points.Count < 3)
            {
                throw new ArgumentException("Polygon needs at least three points", nameof(points));
            }

            var copy = new Vec2[points.Count];
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < points.Count; i++)
            {
                Vec2 p = points[i];
                copy[i] = p;
                minX = MathF.Min(minX, p.X); maxX = MathF.Max(maxX, p.X);
                minY = MathF.Min(minY, p.Y); maxY = MathF.Max(maxY, p.Y);
            }

            // Гарантируем обход против часовой стрелки: от этого зависит внешняя нормаль укрытий.
            if (Geometry2.SignedArea(copy) < 0f)
            {
                Array.Reverse(copy);
            }

            var bounds = new Rect2(
                new Vec2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f),
                new Vec2((maxX - minX) * 0.5f, (maxY - minY) * 0.5f));
            var obstacle = new Obstacle(_nextObstacleId++, name, bounds, height, blocksSight, blocksMovement, coverHeight)
            {
                Polygon = copy
            };
            Obstacles.Add(obstacle);
            return obstacle;
        }

        public void Build()
'''
assert old in s
s = s.replace(old, new, 1)

old = '''                Obstacle obstacle = Obstacles[i];
                if (obstacle.BlocksMovement && obstacle.Bounds.OverlapsCircle(point, radius))
                {
                    return true;
                }
'''
new = '''                Obstacle obstacle = Obstacles[i];
                if (!obstacle.BlocksMovement)
                {
                    continue;
                }

                bool blocked = obstacle.HasPolygon
                    ? Geometry2.DistancePointToPolygon(point, obstacle.Polygon) < radius
                    : obstacle.Bounds.OverlapsCircle(point, radius);
                if (blocked)
                {
                    return true;
                }
'''
assert old in s
s = s.replace(old, new, 1)

old = '''                if (Geometry2.SegmentIntersectsRect(from, to, obstacle.Bounds))
                {
                    return true;
                }
'''
new = '''                bool intersects = obstacle.HasPolygon
                    ? Geometry2.SegmentIntersectsPolygon(from, to, obstacle.Polygon)
                    : Geometry2.SegmentIntersectsRect(from, to, obstacle.Bounds);
                if (intersects)
                {
                    return true;
                }
'''
assert old in s
s = s.replace(old, new, 1)

old = '''                Obstacle obstacle = Obstacles[obstacleIndex];
                Rect2 bounds = obstacle.Bounds;

                AddCoverLine(obstacle, new Vec2(bounds.MinX, bounds.MinY), new Vec2(bounds.MaxX, bounds.MinY), new Vec2(0f, -1f), step, offset);
                AddCoverLine(obstacle, new Vec2(bounds.MinX, bounds.MaxY), new Vec2(bounds.MaxX, bounds.MaxY), new Vec2(0f, 1f), step, offset);
                AddCoverLine(obstacle, new Vec2(bounds.MinX, bounds.MinY), new Vec2(bounds.MinX, bounds.MaxY), new Vec2(-1f, 0f), step, offset);
                AddCoverLine(obstacle, new Vec2(bounds.MaxX, bounds.MinY), new Vec2(bounds.MaxX, bounds.MaxY), new Vec2(1f, 0f), step, offset);
'''
new = '''                Obstacle obstacle = Obstacles[obstacleIndex];
                Rect2 bounds = obstacle.Bounds;

                if (obstacle.HasPolygon)
                {
                    Vec2[] polygon = obstacle.Polygon;
                    for (int i = 0; i < polygon.Length; i++)
                    {
                        Vec2 a = polygon[i];
                        Vec2 b = polygon[(i + 1) % polygon.Length];
                        Vec2 edge = b - a;
                        if (edge.SqrMagnitude < 0.01f)
                        {
                            continue;
                        }

                        // Для CCW-контура внешняя нормаль — (dy, -dx).
                        Vec2 normal = new Vec2(edge.Y, -edge.X).Normalized;
                        AddCoverLine(obstacle, a, b, normal, step, offset);
                    }
                    continue;
                }

                AddCoverLine(obstacle, new Vec2(bounds.MinX, bounds.MinY), new Vec2(bounds.MaxX, bounds.MinY), new Vec2(0f, -1f), step, offset);
                AddCoverLine(obstacle, new Vec2(bounds.MinX, bounds.MaxY), new Vec2(bounds.MaxX, bounds.MaxY), new Vec2(0f, 1f), step, offset);
                AddCoverLine(obstacle, new Vec2(bounds.MinX, bounds.MinY), new Vec2(bounds.MinX, bounds.MaxY), new Vec2(-1f, 0f), step, offset);
                AddCoverLine(obstacle, new Vec2(bounds.MaxX, bounds.MinY), new Vec2(bounds.MaxX, bounds.MaxY), new Vec2(1f, 0f), step, offset);
'''
assert old in s
s = s.replace(old, new, 1)

old = '''                if (IsInsideOtherObstacle(position, obstacle.Id))
                {
                    continue;
                }

                CoverPoints.Add(new CoverPoint
'''
new = '''                if (IsInsideOtherObstacle(position, obstacle.Id))
                {
                    continue;
                }

                if (obstacle.HasPolygon && Geometry2.PointInPolygon(position, obstacle.Polygon))
                {
                    continue;
                }

                CoverPoints.Add(new CoverPoint
'''
assert old in s
s = s.replace(old, new, 1)

old = '''                if (other.Bounds.Contains(point, 0.25f))
                {
                    return true;
                }
'''
new = '''                bool inside = other.HasPolygon
                    ? Geometry2.PointInPolygon(point, other.Polygon) ||
                      Geometry2.DistancePointToPolygon(point, other.Polygon) < 0.25f
                    : other.Bounds.Contains(point, 0.25f);
                if (inside)
                {
                    return true;
                }
'''
assert old in s
s = s.replace(old, new, 1)

old = '''        public static MapData CreateEmpty(float size = 200f)
'''
new = '''        /// <summary>Реальный центр Харькова: Майдан Свободи, Держпром, университет и прилегающие кварталы.</summary>
        public static MapData CreateKharkiv()
        {
            var map = new MapData(KharkivPlan.Size, KharkivPlan.Size)
            {
                BlueSpawn = KharkivPlan.BlueSpawn,
                RedSpawn = KharkivPlan.RedSpawn,
                CapturePoint = KharkivPlan.CapturePoint,
                CaptureRadius = 14f
            };

            for (int i = 0; i < KharkivPlan.Buildings.Length; i++)
            {
                PlanBuilding building = KharkivPlan.Buildings[i];
                bool high = building.Height > 2.2f;
                map.AddObstaclePolygon(
                    string.IsNullOrEmpty(building.Name) ? "Будинок " + (i + 1) : building.Name,
                    building.Points,
                    building.Height,
                    high,
                    true,
                    high ? CoverHeight.High : CoverHeight.Low);
            }

            // Городская мебель и полевые укрепления, которые важны для боя.
            map.AddObstacle("Мешки у фонтана С", new Vec2(145f, 141f), new Vec2(9f, 1.1f), 0.95f, false, true, CoverHeight.Low);
            map.AddObstacle("Мешки у фонтана В", new Vec2(155f, 159f), new Vec2(9f, 1.1f), 0.95f, false, true, CoverHeight.Low);
            map.AddObstacle("Бетонный блок СЗ", new Vec2(132f, 162f), new Vec2(5f, 2.4f), 1.2f, false, true, CoverHeight.Low);
            map.AddObstacle("Бетонный блок ЮВ", new Vec2(168f, 138f), new Vec2(5f, 2.4f), 1.2f, false, true, CoverHeight.Low);
            map.AddObstacle("Баррикада у Держпрома", new Vec2(112f, 160f), new Vec2(10f, 1.2f), 1.1f, false, true, CoverHeight.Low);
            map.AddObstacle("Баррикада у университета", new Vec2(196f, 124f), new Vec2(10f, 1.2f), 1.1f, false, true, CoverHeight.Low);

            map.Build();
            return map;
        }

        public static MapData CreateEmpty(float size = 200f)
'''
assert old in s
s = s.replace(old, new, 1)

p.write_text(s, encoding='utf-8')
print('MapData updated')
