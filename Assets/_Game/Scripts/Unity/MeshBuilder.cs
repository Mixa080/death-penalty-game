using System;
using System.Collections.Generic;
using Rubezh.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rubezh.Unity
{
    /// <summary>Строит меши зданий, дорог и площадей из контуров OpenStreetMap.</summary>
    public sealed class MeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>(256);
        private readonly List<Vector3> _normals = new List<Vector3>(256);
        private readonly List<Vector2> _uvs = new List<Vector2>(256);
        private readonly List<int>[] _triangles;

        public MeshBuilder(int submeshes = 1)
        {
            _triangles = new List<int>[Mathf.Max(1, submeshes)];
            for (int i = 0; i < _triangles.Length; i++)
            {
                _triangles[i] = new List<int>(256);
            }
        }

        public int VertexCount => _vertices.Count;

        public int AddVertex(Vector3 vertex, Vector3 normal, Vector2 uv)
        {
            _vertices.Add(vertex);
            _normals.Add(normal);
            _uvs.Add(uv);
            return _vertices.Count - 1;
        }

        public void AddTriangle(int submesh, int a, int b, int c)
        {
            List<int> list = _triangles[Mathf.Clamp(submesh, 0, _triangles.Length - 1)];
            list.Add(a);
            list.Add(b);
            list.Add(c);
        }

        public void AddQuad(int submesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int ia = AddVertex(a, normal, ua);
            int ib = AddVertex(b, normal, ub);
            int ic = AddVertex(c, normal, uc);
            int id = AddVertex(d, normal, ud);
            AddTriangle(submesh, ia, ib, ic);
            AddTriangle(submesh, ia, ic, id);
        }

        /// <summary>Горизонтальный полигон (земля, площадь).</summary>
        public void AddFlatPolygon(int submesh, IReadOnlyList<Vec2> polygon, float y, float uvScale)
        {
            int[] indices = Triangulate(polygon);
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vec2 a2 = polygon[indices[i]];
                Vec2 b2 = polygon[indices[i + 1]];
                Vec2 c2 = polygon[indices[i + 2]];
                Vector3 a = new Vector3(a2.X, y, a2.Y);
                Vector3 b = new Vector3(b2.X, y, b2.Y);
                Vector3 c = new Vector3(c2.X, y, c2.Y);
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.y < 0f)
                {
                    Vector3 swap = b;
                    b = c;
                    c = swap;
                    n = -n;
                }

                int ia = AddVertex(a, Vector3.up, new Vector2(a.x / uvScale, a.z / uvScale));
                int ib = AddVertex(b, Vector3.up, new Vector2(b.x / uvScale, b.z / uvScale));
                int ic = AddVertex(c, Vector3.up, new Vector2(c.x / uvScale, c.z / uvScale));
                AddTriangle(submesh, ia, ib, ic);
            }
        }

        /// <summary>Экструзия контура здания: стены + крыша.</summary>
        public void AddExtrudedPolygon(int wallSubmesh, int roofSubmesh, IReadOnlyList<Vec2> polygon,
            float height, float bayMeters = 3.4f, float floorMeters = 3.1f)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return;
            }

            Vec2[] points = EnsureCounterClockwise(polygon);
            float perimeter = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vec2 a2 = points[i];
                Vec2 b2 = points[(i + 1) % points.Length];
                Vec2 edge = b2 - a2;
                float length = edge.Magnitude;
                if (length < 0.05f)
                {
                    continue;
                }

                Vec2 normal2 = new Vec2(edge.Y, -edge.X).Normalized;
                Vector3 normal = new Vector3(normal2.X, 0f, normal2.Y);
                Vector3 a = new Vector3(a2.X, 0f, a2.Y);
                Vector3 b = new Vector3(b2.X, 0f, b2.Y);
                Vector3 at = a + Vector3.up * height;
                Vector3 bt = b + Vector3.up * height;
                float u0 = perimeter / (bayMeters * 4f);
                float u1 = (perimeter + length) / (bayMeters * 4f);
                float v0 = 0f;
                float v1 = height / (floorMeters * 4f);

                // Порядок обхода даёт внешнюю сторону стены.
                AddQuad(wallSubmesh, a, at, bt, b, normal,
                    new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
                perimeter += length;
            }

            int[] roof = Triangulate(points);
            for (int i = 0; i < roof.Length; i += 3)
            {
                Vec2 a2 = points[roof[i]];
                Vec2 b2 = points[roof[i + 1]];
                Vec2 c2 = points[roof[i + 2]];
                Vector3 a = new Vector3(a2.X, height, a2.Y);
                Vector3 b = new Vector3(b2.X, height, b2.Y);
                Vector3 c = new Vector3(c2.X, height, c2.Y);
                if (Vector3.Cross(b - a, c - a).y < 0f)
                {
                    Vector3 swap = b;
                    b = c;
                    c = swap;
                }

                int ia = AddVertex(a, Vector3.up, new Vector2(a.x / 4f, a.z / 4f));
                int ib = AddVertex(b, Vector3.up, new Vector2(b.x / 4f, b.z / 4f));
                int ic = AddVertex(c, Vector3.up, new Vector2(c.x / 4f, c.z / 4f));
                AddTriangle(roofSubmesh, ia, ib, ic);
            }
        }

        public GameObject Build(string name, Transform parent, Material[] materials, bool shadows = true)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.subMeshCount = _triangles.Length;
            for (int i = 0; i < _triangles.Length; i++)
            {
                mesh.SetTriangles(_triangles[i], i);
            }
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            go.isStatic = true;
            return go;
        }

        public static Vec2[] EnsureCounterClockwise(IReadOnlyList<Vec2> polygon)
        {
            var copy = new Vec2[polygon.Count];
            for (int i = 0; i < polygon.Count; i++) copy[i] = polygon[i];
            if (Geometry2.SignedArea(copy) < 0f)
            {
                Array.Reverse(copy);
            }
            return copy;
        }

        /// <summary>Ear clipping. Для выпуклых и большинства городских контуров работает без внешних библиотек.</summary>
        public static int[] Triangulate(IReadOnlyList<Vec2> polygon)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return Array.Empty<int>();
            }

            Vec2[] p = EnsureCounterClockwise(polygon);
            int n = p.Length;
            var indices = new List<int>(n);
            var remaining = new List<int>(n);
            for (int i = 0; i < n; i++) remaining.Add(i);

            int guard = 0;
            while (remaining.Count > 3 && guard++ < n * n)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int prev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                    int cur = remaining[i];
                    int next = remaining[(i + 1) % remaining.Count];
                    if (Cross(p[prev], p[cur], p[next]) <= 0.0001f)
                    {
                        continue;
                    }

                    bool contains = false;
                    for (int j = 0; j < remaining.Count; j++)
                    {
                        int test = remaining[j];
                        if (test == prev || test == cur || test == next) continue;
                        if (PointInTriangle(p[test], p[prev], p[cur], p[next]))
                        {
                            contains = true;
                            break;
                        }
                    }

                    if (contains) continue;
                    indices.Add(prev);
                    indices.Add(cur);
                    indices.Add(next);
                    remaining.RemoveAt(i);
                    found = true;
                    break;
                }

                if (!found)
                {
                    break;
                }
            }

            if (remaining.Count == 3)
            {
                indices.Add(remaining[0]);
                indices.Add(remaining[1]);
                indices.Add(remaining[2]);
            }
            else if (indices.Count == 0)
            {
                for (int i = 1; i < n - 1; i++)
                {
                    indices.Add(0);
                    indices.Add(i);
                    indices.Add(i + 1);
                }
            }

            return indices.ToArray();
        }

        private static float Cross(Vec2 a, Vec2 b, Vec2 c)
        {
            return (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        }

        private static bool PointInTriangle(Vec2 p, Vec2 a, Vec2 b, Vec2 c)
        {
            float d1 = Cross(a, b, p);
            float d2 = Cross(b, c, p);
            float d3 = Cross(c, a, p);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }
    }
}
