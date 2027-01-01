using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    public sealed class Obstacle
    {
        public int Id;
        public string Name;
        public Rect2 Bounds;
        public float Height;
        public bool BlocksSight;
        public bool BlocksMovement;
        public CoverHeight CoverHeight;
        /// <summary>Реальный контур здания; null для простых прямоугольников.</summary>
        public Vec2[] Polygon;
        public bool HasPolygon => Polygon != null && Polygon.Length >= 3;

        public Obstacle(int id, string name, Rect2 bounds, float height, bool blocksSight, bool blocksMovement, CoverHeight coverHeight)
        {
            Id = id;
            Name = name;
            Bounds = bounds;
            Height = height;
            BlocksSight = blocksSight;
            BlocksMovement = blocksMovement;
            CoverHeight = coverHeight;
        }
    }

    public sealed class CoverPoint
    {
        public int Id;
        public Vec2 Position;
        public Vec2 Normal;
        public CoverHeight Height;
        public int ObstacleId;
        public int OwnerSoldierId = -1;
        public float ReservedUntil = -1f;

        public bool IsAvailable(int soldierId, float time)
        {
            return OwnerSoldierId < 0 || OwnerSoldierId == soldierId || time >= ReservedUntil;
        }

        public bool IsOwnedByOther(int soldierId)
        {
            return OwnerSoldierId >= 0 && OwnerSoldierId != soldierId;
        }
    }

    /// <summary>Разреженная сетка для быстрого поиска ближайших укрытий.</summary>
    public sealed class CoverGrid
    {
        private readonly float _cellSize;
        private readonly Dictionary<int, List<int>> _cells = new Dictionary<int, List<int>>();
        private readonly List<CoverPoint> _points;
        private readonly int _columns;

        public CoverGrid(float width, float height, float cellSize, List<CoverPoint> points)
        {
            _cellSize = MathF.Max(0.5f, cellSize);
            _points = points;
            _columns = Math.Max(1, (int)MathF.Ceiling(width / _cellSize));
        }

        private int Key(int x, int y) => y * _columns + x;

        public void Add(CoverPoint point)
        {
            int x = Math2.Clamp((int)(point.Position.X / _cellSize), 0, _columns - 1);
            int y = Math.Max(0, (int)(point.Position.Y / _cellSize));
            int key = Key(x, y);
            if (!_cells.TryGetValue(key, out List<int> list))
            {
                list = new List<int>(8);
                _cells.Add(key, list);
            }

            list.Add(point.Id);
        }

        public void Query(Vec2 center, float radius, List<int> results)
        {
            results.Clear();
            int minX = Math2.Clamp((int)((center.X - radius) / _cellSize), 0, _columns - 1);
            int maxX = Math2.Clamp((int)((center.X + radius) / _cellSize), 0, _columns - 1);
            int minY = Math.Max(0, (int)((center.Y - radius) / _cellSize));
            int maxY = Math.Max(0, (int)((center.Y + radius) / _cellSize));
            float radiusSquared = radius * radius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!_cells.TryGetValue(Key(x, y), out List<int> list))
                    {
                        continue;
                    }

                    for (int i = 0; i < list.Count; i++)
                    {
                        CoverPoint point = _points[list[i]];
                        if (Vec2.SqrDistance(point.Position, center) <= radiusSquared)
                        {
                            results.Add(point.Id);
                        }
                    }
                }
            }
        }
    }

    public sealed class MapData
    {
        public readonly float Width;
        public readonly float Height;
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<CoverPoint> CoverPoints = new List<CoverPoint>();
        public CoverGrid CoverGrid { get; private set; }
        public NavGrid NavGrid { get; private set; }

        public Vec2 BlueSpawn = new Vec2(42f, 100f);
        public Vec2 RedSpawn = new Vec2(158f, 100f);
        public Vec2 CapturePoint = new Vec2(100f, 100f);
        public float CaptureRadius = 12f;

        private bool _built;
        private int _nextObstacleId;

        // Пространственный индекс препятствий: без него проверки движения и лучей
        // на карте центра Харькова (сотни домов) стоят слишком дорого.
        private const float IndexCell = 8f;
        private int _indexWidth;
        private int _indexHeight;
        private List<int>[] _indexCells;
        private int[] _stamp;
        private int _stampToken;

        public MapData(float width, float height)
        {
            Width = width;
            Height = height;
        }

        public Obstacle AddObstacle(string name, Vec2 center, Vec2 size, float height, bool blocksSight, bool blocksMovement, CoverHeight coverHeight)
        {
            var obstacle = new Obstacle(
                _nextObstacleId++,
                name,
                new Rect2(center, size * 0.5f),
                height,
                blocksSight,
                blocksMovement,
                coverHeight);
            Obstacles.Add(obstacle);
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

        /// <summary>Прямоугольное в плане препятствие, повёрнутое на угол angle (радианы).</summary>
        public Obstacle AddObstacleOriented(string name, Vec2 center, float width, float depth, float angle,
            float height, bool blocksSight, bool blocksMovement, CoverHeight coverHeight)
        {
            float c = MathF.Cos(angle);
            float s = MathF.Sin(angle);
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            var points = new Vec2[4];
            float[] lx = { -hw, hw, hw, -hw };
            float[] ly = { -hd, -hd, hd, hd };
            for (int i = 0; i < 4; i++)
            {
                points[i] = new Vec2(center.X + lx[i] * c - ly[i] * s, center.Y + lx[i] * s + ly[i] * c);
            }

            return AddObstaclePolygon(name, points, height, blocksSight, blocksMovement, coverHeight);
        }

        private void BuildObstacleIndex()
        {
            _indexWidth = Math.Max(1, (int)MathF.Ceiling(Width / IndexCell));
            _indexHeight = Math.Max(1, (int)MathF.Ceiling(Height / IndexCell));
            _indexCells = new List<int>[_indexWidth * _indexHeight];
            _stamp = new int[Obstacles.Count];

            const float pad = 1.5f;
            for (int i = 0; i < Obstacles.Count; i++)
            {
                Obstacle obstacle = Obstacles[i];
                Rect2 b = obstacle.Bounds;
                int x0 = Math2.Clamp((int)((b.MinX - pad) / IndexCell), 0, _indexWidth - 1);
                int x1 = Math2.Clamp((int)((b.MaxX + pad) / IndexCell), 0, _indexWidth - 1);
                int y0 = Math2.Clamp((int)((b.MinY - pad) / IndexCell), 0, _indexHeight - 1);
                int y1 = Math2.Clamp((int)((b.MaxY + pad) / IndexCell), 0, _indexHeight - 1);
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        int key = y * _indexWidth + x;
                        List<int> list = _indexCells[key];
                        if (list == null)
                        {
                            list = new List<int>(4);
                            _indexCells[key] = list;
                        }

                        list.Add(i);
                    }
                }
            }
        }

        private void TryCell(int cx, int cy, Vec2 point, float radius, ref bool blocked)
        {
            if (cx < 0 || cy < 0 || cx >= _indexWidth || cy >= _indexHeight)
            {
                return;
            }

            List<int> list = _indexCells[cy * _indexWidth + cx];
            if (list == null)
            {
                return;
            }

            for (int k = 0; k < list.Count; k++)
            {
                int id = list[k];
                if (_stamp[id] == _stampToken)
                {
                    continue;
                }

                _stamp[id] = _stampToken;
                Obstacle obstacle = Obstacles[id];
                if (!obstacle.BlocksMovement)
                {
                    continue;
                }

                bool hit = obstacle.HasPolygon
                    ? Geometry2.DistancePointToPolygon(point, obstacle.Polygon) < radius
                    : obstacle.Bounds.OverlapsCircle(point, radius);
                if (hit)
                {
                    blocked = true;
                    return;
                }
            }
        }

        public void Build()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            BuildObstacleIndex();
            GenerateCoverPoints();
            NavGrid = new NavGrid(this, 1f, 0.34f);

            // Убираем точки укрытий, которые попали в непроходимые клетки:
            // на реальных контурах зданий их особенно много у острых углов.
            var walkable = new List<CoverPoint>(CoverPoints.Count);
            for (int i = 0; i < CoverPoints.Count; i++)
            {
                CoverPoint point = CoverPoints[i];
                if (NavGrid.IsWalkable(point.Position))
                {
                    point.Id = walkable.Count;
                    walkable.Add(point);
                }
            }

            CoverPoints.Clear();
            CoverPoints.AddRange(walkable);
            CoverGrid = new CoverGrid(Width, Height, 4f, CoverPoints);
            for (int i = 0; i < CoverPoints.Count; i++)
            {
                CoverGrid.Add(CoverPoints[i]);
            }
        }

        public bool IsInside(Vec2 point, float margin = 0f)
        {
            return point.X >= margin && point.X <= Width - margin &&
                   point.Y >= margin && point.Y <= Height - margin;
        }

        public bool BlocksMovement(Vec2 point, float radius)
        {
            if (!IsInside(point, radius))
            {
                return true;
            }

            if (_indexCells == null)
            {
                BuildObstacleIndex();
            }

            _stampToken++;
            int x0 = Math2.Clamp((int)((point.X - radius) / IndexCell), 0, _indexWidth - 1);
            int x1 = Math2.Clamp((int)((point.X + radius) / IndexCell), 0, _indexWidth - 1);
            int y0 = Math2.Clamp((int)((point.Y - radius) / IndexCell), 0, _indexHeight - 1);
            int y1 = Math2.Clamp((int)((point.Y + radius) / IndexCell), 0, _indexHeight - 1);
            bool blocked = false;
            for (int y = y0; y <= y1 && !blocked; y++)
            {
                for (int x = x0; x <= x1 && !blocked; x++)
                {
                    TryCell(x, y, point, radius, ref blocked);
                }
            }

            return blocked;
        }

        /// <summary>
        /// 2D-проверка видимости. Низкие мешки с песком не закрывают обзор стоящему
        /// солдату, но остаются укрытием от огня.
        /// </summary>
        public bool BlocksSight(Vec2 from, Vec2 to, float eyeHeight = 1.45f, int ignoreObstacleId = -1)
        {
            if (_indexCells == null)
            {
                BuildObstacleIndex();
            }

            _stampToken++;
            int x = Math2.Clamp((int)(from.X / IndexCell), 0, _indexWidth - 1);
            int y = Math2.Clamp((int)(from.Y / IndexCell), 0, _indexHeight - 1);
            int x2 = Math2.Clamp((int)(to.X / IndexCell), 0, _indexWidth - 1);
            int y2 = Math2.Clamp((int)(to.Y / IndexCell), 0, _indexHeight - 1);
            int dx = Math.Abs(x2 - x);
            int dy = Math.Abs(y2 - y);
            int sx = x < x2 ? 1 : -1;
            int sy = y < y2 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                List<int> list = _indexCells[y * _indexWidth + x];
                if (list != null)
                {
                    for (int k = 0; k < list.Count; k++)
                    {
                        int id = list[k];
                        if (_stamp[id] == _stampToken)
                        {
                            continue;
                        }

                        _stamp[id] = _stampToken;
                        Obstacle obstacle = Obstacles[id];
                        if (!obstacle.BlocksSight || obstacle.Id == ignoreObstacleId || obstacle.Height < eyeHeight)
                        {
                            continue;
                        }

                        bool intersects = obstacle.HasPolygon
                            ? Geometry2.SegmentIntersectsPolygon(from, to, obstacle.Polygon)
                            : Geometry2.SegmentIntersectsRect(from, to, obstacle.Bounds);
                        if (intersects)
                        {
                            return true;
                        }
                    }
                }

                if (x == x2 && y == y2)
                {
                    break;
                }

                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x += sx;
                }

                if (e2 < dx)
                {
                    err += dx;
                    y += sy;
                }
            }

            return false;
        }

        public CoverPoint GetCoverPoint(int id)
        {
            if (id < 0 || id >= CoverPoints.Count)
            {
                return null;
            }

            return CoverPoints[id];
        }

        public void ReleaseCover(int soldierId)
        {
            for (int i = 0; i < CoverPoints.Count; i++)
            {
                CoverPoint point = CoverPoints[i];
                if (point.OwnerSoldierId == soldierId)
                {
                    point.OwnerSoldierId = -1;
                    point.ReservedUntil = -1f;
                }
            }
        }

        private void GenerateCoverPoints()
        {
            const float step = 1.1f;
            const float offset = 0.8f;

            for (int obstacleIndex = 0; obstacleIndex < Obstacles.Count; obstacleIndex++)
            {
                Obstacle obstacle = Obstacles[obstacleIndex];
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
            }
        }

        private void AddCoverLine(Obstacle obstacle, Vec2 from, Vec2 to, Vec2 normal, float step, float offset)
        {
            float length = Vec2.Distance(from, to);
            int count = Math.Max(1, (int)MathF.Ceiling(length / step));
            for (int i = 0; i <= count; i++)
            {
                float t = count == 0 ? 0f : i / (float)count;
                Vec2 position = Vec2.Lerp(from, to, t) + normal * offset;
                if (!IsInside(position, 0.6f))
                {
                    continue;
                }

                if (IsInsideOtherObstacle(position, obstacle.Id))
                {
                    continue;
                }

                if (obstacle.HasPolygon && Geometry2.PointInPolygon(position, obstacle.Polygon))
                {
                    continue;
                }

                CoverPoints.Add(new CoverPoint
                {
                    Id = CoverPoints.Count,
                    Position = position,
                    Normal = normal,
                    Height = obstacle.CoverHeight,
                    ObstacleId = obstacle.Id
                });
            }
        }

        private bool IsInsideOtherObstacle(Vec2 point, int ignoredObstacleId)
        {
            for (int i = 0; i < Obstacles.Count; i++)
            {
                Obstacle other = Obstacles[i];
                if (other.Id == ignoredObstacleId || !other.BlocksMovement)
                {
                    continue;
                }

                bool inside = other.HasPolygon
                    ? Geometry2.PointInPolygon(point, other.Polygon) ||
                      Geometry2.DistancePointToPolygon(point, other.Polygon) < 0.25f
                    : other.Bounds.Contains(point, 0.25f);
                if (inside)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Симметричная карта 200×200 для MVP.</summary>
        public static MapData CreatePrototype()
        {
            var map = new MapData(200f, 200f)
            {
                BlueSpawn = new Vec2(42f, 100f),
                RedSpawn = new Vec2(158f, 100f),
                CapturePoint = new Vec2(100f, 100f),
                CaptureRadius = 12f
            };

            // Центральные здания делят карту и не дают простреливать её насквозь.
            map.AddObstacle("Северный дом", new Vec2(100f, 116f), new Vec2(18f, 10f), 5.5f, true, true, CoverHeight.High);
            map.AddObstacle("Южная руина", new Vec2(100f, 84f), new Vec2(16f, 8f), 3.2f, true, true, CoverHeight.High);
            map.AddObstacle("Синий склад", new Vec2(63f, 78f), new Vec2(14f, 10f), 5f, true, true, CoverHeight.High);
            map.AddObstacle("Красный склад", new Vec2(137f, 122f), new Vec2(14f, 10f), 5f, true, true, CoverHeight.High);
            map.AddObstacle("Контейнер северо-запад", new Vec2(72f, 124f), new Vec2(8f, 3f), 2.6f, true, true, CoverHeight.High);
            map.AddObstacle("Контейнер юго-восток", new Vec2(128f, 76f), new Vec2(8f, 3f), 2.6f, true, true, CoverHeight.High);

            // Мешки с песком: низкое укрытие, огонь поверх.
            map.AddObstacle("Мешки у точки 1", new Vec2(86f, 104f), new Vec2(12f, 1f), 0.9f, false, true, CoverHeight.Low);
            map.AddObstacle("Мешки у точки 2", new Vec2(114f, 96f), new Vec2(12f, 1f), 0.9f, false, true, CoverHeight.Low);
            map.AddObstacle("Мешки у точки 3", new Vec2(96f, 70f), new Vec2(10f, 1f), 0.9f, false, true, CoverHeight.Low);
            map.AddObstacle("Мешки у точки 4", new Vec2(104f, 130f), new Vec2(10f, 1f), 0.9f, false, true, CoverHeight.Low);

            map.AddObstacle("Стена север", new Vec2(88f, 128f), new Vec2(1f, 9f), 1.8f, true, true, CoverHeight.High);
            map.AddObstacle("Стена юг", new Vec2(112f, 72f), new Vec2(1f, 9f), 1.8f, true, true, CoverHeight.High);

            map.Build();
            return map;
        }

        /// <summary>Центр Харькова: Майдан Свободи, Держпром, университет, гостиница, ОГА.</summary>
        public static MapData CreateKharkiv()
        {
            var map = new MapData(KharkivScene.Width, KharkivScene.Height)
            {
                BlueSpawn = KharkivScene.BlueSpawn,
                RedSpawn = KharkivScene.RedSpawn,
                CapturePoint = KharkivScene.CapturePoint,
                CaptureRadius = KharkivScene.CaptureRadius
            };

            for (int i = 0; i < KharkivScene.Boxes.Length; i++)
            {
                SceneBox box = KharkivScene.Boxes[i];
                map.AddObstacleOriented(
                    box.Name,
                    new Vec2(box.X, box.Y),
                    box.W,
                    box.D,
                    box.A,
                    box.H,
                    box.Sight,
                    true,
                    box.Cover != 0 ? CoverHeight.High : CoverHeight.Low);
            }

            map.Build();
            return map;
        }

        public static MapData CreateEmpty(float size = 200f)
        {
            var map = new MapData(size, size)
            {
                BlueSpawn = new Vec2(size * 0.25f, size * 0.5f),
                RedSpawn = new Vec2(size * 0.75f, size * 0.5f),
                CapturePoint = new Vec2(size * 0.5f, size * 0.5f)
            };
            map.Build();
            return map;
        }
    }

    public sealed class CaptureState
    {
        public readonly Vec2 Position;
        public readonly float Radius;
        public float Control;
        public Team Owner = Team.None;
        public int BluePresence;
        public int RedPresence;
        public float LastCaptureTime = -999f;

        public CaptureState(Vec2 position, float radius)
        {
            Position = position;
            Radius = radius;
        }

        public float NormalizedControl => Math2.Clamp(Control / 100f, -1f, 1f);
    }
}
