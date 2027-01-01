using System;
using System.Collections.Generic;

namespace Rubezh.Sim
{
    /// <summary>
    /// Сеточный A* для симуляции. В Unity-слое его можно заменить NavMesh,
    /// но прототип должен работать и тестироваться без редактора.
    /// </summary>
    public sealed class NavGrid
    {
        public readonly float CellSize;
        public readonly float AgentRadius;
        public readonly int Width;
        public readonly int Height;

        private readonly bool[] _blocked;
        private readonly float[] _terrainCost;
        private readonly float[] _gScore;
        private readonly float[] _fScore;
        private readonly int[] _cameFrom;
        private readonly bool[] _closed;
        private readonly MapData _map;
        private readonly MinHeap _open = new MinHeap(256);

        public NavGrid(MapData map, float cellSize, float agentRadius)
        {
            _map = map;
            CellSize = MathF.Max(0.25f, cellSize);
            AgentRadius = agentRadius;
            Width = Math.Max(1, (int)MathF.Ceiling(map.Width / CellSize));
            Height = Math.Max(1, (int)MathF.Ceiling(map.Height / CellSize));
            int cellCount = Width * Height;
            _blocked = new bool[cellCount];
            _terrainCost = new float[cellCount];
            _gScore = new float[cellCount];
            _fScore = new float[cellCount];
            _cameFrom = new int[cellCount];
            _closed = new bool[cellCount];

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Vec2 center = CellCenter(x, y);
                    int index = y * Width + x;
                    _blocked[index] = map.BlocksMovement(center, agentRadius);
                    _terrainCost[index] = 1f;
                }
            }

            // Клетки рядом с укрытием немного дешевле: маршрут не идёт по чистому полю без нужды.
            // Идём от укрытий, а не от клеток: на карте города клеток в сотни раз больше.
            int coverRadius = Math.Max(1, (int)MathF.Ceiling(3f / CellSize));
            float coverRadiusSquared = 3f * 3f;
            for (int i = 0; i < map.CoverPoints.Count; i++)
            {
                Vec2 point = map.CoverPoints[i].Position;
                int cx = (int)(point.X / CellSize);
                int cy = (int)(point.Y / CellSize);
                for (int y = cy - coverRadius; y <= cy + coverRadius; y++)
                {
                    if (y < 0 || y >= Height)
                    {
                        continue;
                    }

                    for (int x = cx - coverRadius; x <= cx + coverRadius; x++)
                    {
                        if (x < 0 || x >= Width)
                        {
                            continue;
                        }

                        int index = y * Width + x;
                        if (_blocked[index])
                        {
                            continue;
                        }

                        if (Vec2.SqrDistance(CellCenter(x, y), point) <= coverRadiusSquared)
                        {
                            _terrainCost[index] = 0.9f;
                        }
                    }
                }
            }
        }

        public Vec2 CellCenter(int x, int y) => new Vec2((x + 0.5f) * CellSize, (y + 0.5f) * CellSize);

        public bool IsWalkable(Vec2 point)
        {
            int x = (int)(point.X / CellSize);
            int y = (int)(point.Y / CellSize);
            if (x < 0 || y < 0 || x >= Width || y >= Height)
            {
                return false;
            }

            return !_blocked[y * Width + x];
        }

        public Vec2 NearestWalkable(Vec2 point, int maxRadius = 8)
        {
            int cx = Math2.Clamp((int)(point.X / CellSize), 0, Width - 1);
            int cy = Math2.Clamp((int)(point.Y / CellSize), 0, Height - 1);
            int bestIndex = -1;
            float bestDistance = float.MaxValue;

            for (int radius = 0; radius <= maxRadius; radius++)
            {
                for (int y = cy - radius; y <= cy + radius; y++)
                {
                    for (int x = cx - radius; x <= cx + radius; x++)
                    {
                        if (x < 0 || y < 0 || x >= Width || y >= Height)
                        {
                            continue;
                        }

                        int index = y * Width + x;
                        if (_blocked[index])
                        {
                            continue;
                        }

                        float distance = Vec2.SqrDistance(CellCenter(x, y), point);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestIndex = index;
                        }
                    }
                }

                if (bestIndex >= 0)
                {
                    return CellCenter(bestIndex % Width, bestIndex / Width);
                }
            }

            return point;
        }

        public List<Vec2> FindPath(Vec2 start, Vec2 goal)
        {
            var result = new List<Vec2>();
            if (_blocked.Length == 0)
            {
                return result;
            }

            start = NearestWalkable(start);
            goal = NearestWalkable(goal);
            int startIndex = ToIndex(start);
            int goalIndex = ToIndex(goal);
            if (startIndex < 0 || goalIndex < 0)
            {
                return result;
            }

            if (startIndex == goalIndex)
            {
                return result;
            }

            int count = Width * Height;
            for (int i = 0; i < count; i++)
            {
                _gScore[i] = float.MaxValue;
                _fScore[i] = float.MaxValue;
                _cameFrom[i] = -1;
                _closed[i] = false;
            }

            _open.Clear();
            _gScore[startIndex] = 0f;
            _fScore[startIndex] = Heuristic(start, goal);
            _open.Push(startIndex, _fScore[startIndex]);

            int guard = 0;
            while (_open.Count > 0 && guard++ < count * 4)
            {
                int current = _open.Pop();
                if (_closed[current])
                {
                    continue;
                }

                if (current == goalIndex)
                {
                    ReconstructPath(_cameFrom, current, result);
                    Smooth(result, start);
                    return result;
                }

                _closed[current] = true;
                int cx = current % Width;
                int cy = current / Width;

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        int nx = cx + dx;
                        int ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height)
                        {
                            continue;
                        }

                        int neighbor = ny * Width + nx;
                        if (_blocked[neighbor] || _closed[neighbor])
                        {
                            continue;
                        }

                        // Не срезать углы зданий по диагонали.
                        if (dx != 0 && dy != 0)
                        {
                            if (_blocked[cy * Width + nx] || _blocked[ny * Width + cx])
                            {
                                continue;
                            }
                        }

                        float stepCost = (dx != 0 && dy != 0 ? 1.41421356f : 1f) * CellSize;
                        stepCost *= _terrainCost[neighbor];
                        float tentative = _gScore[current] + stepCost;
                        if (tentative >= _gScore[neighbor])
                        {
                            continue;
                        }

                        _cameFrom[neighbor] = current;
                        _gScore[neighbor] = tentative;
                        _fScore[neighbor] = tentative + Heuristic(CellCenter(nx, ny), goal);
                        _open.Push(neighbor, _fScore[neighbor]);
                    }
                }
            }

            return result;
        }

        private void ReconstructPath(int[] cameFrom, int current, List<Vec2> result)
        {
            while (current >= 0)
            {
                int x = current % Width;
                int y = current / Width;
                result.Add(CellCenter(x, y));
                current = cameFrom[current];
            }

            result.Reverse();
            if (result.Count > 0)
            {
                result.RemoveAt(0);
            }
        }

        /// <summary>Убирает лишние точки, если между ними есть прямой проход.</summary>
        private void Smooth(List<Vec2> path, Vec2 start)
        {
            if (path.Count <= 1)
            {
                return;
            }

            var smoothed = new List<Vec2>(path.Count);
            Vec2 anchor = start;
            int index = 0;
            while (index < path.Count)
            {
                int farthest = index;
                for (int candidate = path.Count - 1; candidate >= index; candidate--)
                {
                    if (IsLineWalkable(anchor, path[candidate]))
                    {
                        farthest = candidate;
                        break;
                    }
                }

                smoothed.Add(path[farthest]);
                anchor = path[farthest];
                index = farthest + 1;
            }

            path.Clear();
            path.AddRange(smoothed);
        }

        public bool IsLineWalkable(Vec2 start, Vec2 end)
        {
            float distance = Vec2.Distance(start, end);
            int steps = Math.Max(1, (int)MathF.Ceiling(distance / (CellSize * 0.5f)));
            for (int i = 0; i <= steps; i++)
            {
                Vec2 point = Vec2.Lerp(start, end, i / (float)steps);
                if (!IsWalkable(point))
                {
                    return false;
                }
            }

            return true;
        }

        private int ToIndex(Vec2 point)
        {
            int x = (int)(point.X / CellSize);
            int y = (int)(point.Y / CellSize);
            if (x < 0 || y < 0 || x >= Width || y >= Height)
            {
                return -1;
            }

            int index = y * Width + x;
            return _blocked[index] ? -1 : index;
        }

        private float Heuristic(Vec2 a, Vec2 b)
        {
            float dx = MathF.Abs(a.X - b.X);
            float dy = MathF.Abs(a.Y - b.Y);
            return (dx + dy) + (1.41421356f - 2f) * MathF.Min(dx, dy);
        }

        private sealed class MinHeap
        {
            private int[] _items;
            private float[] _priorities;
            private int _count;

            public MinHeap(int capacity)
            {
                _items = new int[Math.Max(4, capacity)];
                _priorities = new float[Math.Max(4, capacity)];
            }

            public int Count => _count;

            public void Clear() => _count = 0;

            public void Push(int item, float priority)
            {
                if (_count == _items.Length)
                {
                    Array.Resize(ref _items, _items.Length * 2);
                    Array.Resize(ref _priorities, _priorities.Length * 2);
                }

                int index = _count++;
                _items[index] = item;
                _priorities[index] = priority;
                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (_priorities[parent] <= _priorities[index])
                    {
                        break;
                    }

                    Swap(parent, index);
                    index = parent;
                }
            }

            public int Pop()
            {
                int result = _items[0];
                _count--;
                if (_count > 0)
                {
                    _items[0] = _items[_count];
                    _priorities[0] = _priorities[_count];
                    int index = 0;
                    while (true)
                    {
                        int left = index * 2 + 1;
                        if (left >= _count)
                        {
                            break;
                        }

                        int right = left + 1;
                        int smallest = right < _count && _priorities[right] < _priorities[left] ? right : left;
                        if (_priorities[index] <= _priorities[smallest])
                        {
                            break;
                        }

                        Swap(index, smallest);
                        index = smallest;
                    }
                }

                return result;
            }

            private void Swap(int a, int b)
            {
                int item = _items[a];
                _items[a] = _items[b];
                _items[b] = item;
                float priority = _priorities[a];
                _priorities[a] = _priorities[b];
                _priorities[b] = priority;
            }
        }
    }
}
