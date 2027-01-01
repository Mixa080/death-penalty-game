using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rubezh.Unity
{
    /// <summary>
    /// Хвойные деревья Харькова: позиции берём из модели, геометрию строим свою.
    /// Всё сливается в один меш с двумя подмешами — два вызова отрисовки на город.
    /// </summary>
    public static class KharkivTrees
    {
        public static GameObject Build(Transform parent)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "trees.bin");
            if (!File.Exists(path))
            {
                return null;
            }

            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 8 || bytes[0] != 'T' || bytes[1] != 'R' || bytes[2] != 'S' || bytes[3] != '1')
            {
                return null;
            }

            int count = BitConverter.ToInt32(bytes, 4);
            var rng = new System.Random(4711);
            var foliageVertices = new List<Vector3>(count * 90);
            var foliageNormals = new List<Vector3>(count * 90);
            var foliageTriangles = new List<int>(count * 90);
            var trunkVertices = new List<Vector3>(count * 24);
            var trunkNormals = new List<Vector3>(count * 24);
            var trunkTriangles = new List<int>(count * 24);
            int offset = 8;

            for (int i = 0; i < count; i++)
            {
                float x = BitConverter.ToSingle(bytes, offset) + KharkivCity.OffsetX;
                float z = BitConverter.ToSingle(bytes, offset + 4) + KharkivCity.OffsetZ;
                float s = BitConverter.ToSingle(bytes, offset + 8);
                offset += 12;
                if (s < 0.3f) s = 1f;
                float scale = s * (1.55f + (float)rng.NextDouble() * 0.55f);
                float yaw = (float)rng.NextDouble() * 360f;
                var position = new Vector3(x, 0f, z);
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);

                AddCone(foliageVertices, foliageNormals, foliageTriangles, position, rotation, scale, 1.75f, 2.9f, 1.05f, 8);
                AddCone(foliageVertices, foliageNormals, foliageTriangles, position, rotation, scale, 1.30f, 2.5f, 2.75f, 8);
                AddCone(foliageVertices, foliageNormals, foliageTriangles, position, rotation, scale, 0.85f, 2.2f, 4.25f, 8);
                AddTrunk(trunkVertices, trunkNormals, trunkTriangles, position, rotation, scale);
            }

            var mesh = new Mesh { name = "Харьковские ели", indexFormat = IndexFormat.UInt32 };
            var vertices = new List<Vector3>(foliageVertices.Count + trunkVertices.Count);
            var normals = new List<Vector3>(foliageVertices.Count + trunkVertices.Count);
            var triangles = new List<int>(foliageTriangles.Count * 3);
            vertices.AddRange(foliageVertices);
            normals.AddRange(foliageNormals);
            int foliageVertexCount = foliageVertices.Count;
            vertices.AddRange(trunkVertices);
            normals.AddRange(trunkNormals);

            triangles.AddRange(foliageTriangles);
            for (int i = 0; i < trunkTriangles.Count; i++)
            {
                triangles.Add(trunkTriangles[i] + foliageVertexCount);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(foliageTriangles, 0, false);
            var trunkIndices = new int[trunkTriangles.Count];
            for (int i = 0; i < trunkIndices.Length; i++)
            {
                trunkIndices[i] = trunkTriangles[i] + foliageVertexCount;
            }

            mesh.SetTriangles(trunkIndices, 1, false);
            mesh.RecalculateBounds();

            var go = new GameObject("Деревья");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { CityMaterials.Get("foliage"), CityMaterials.Get("trunk") };
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;

            return go;
        }

        private static void AddCone(List<Vector3> vertices, List<Vector3> normals, List<int> triangles,
            Vector3 position, Quaternion rotation, float scale, float radius, float height, float baseY, int segments)
        {
            Vector3 apex = position + rotation * new Vector3(0f, (baseY + height) * scale, 0f);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                Vector3 p0 = position + rotation * new Vector3(Mathf.Cos(a0) * radius * scale, baseY * scale, Mathf.Sin(a0) * radius * scale);
                Vector3 p1 = position + rotation * new Vector3(Mathf.Cos(a1) * radius * scale, baseY * scale, Mathf.Sin(a1) * radius * scale);
                Vector3 normal = Vector3.Cross(p1 - apex, p0 - apex).normalized;
                if (normal.y < 0f) normal = -normal;
                int start = vertices.Count;
                vertices.Add(apex); vertices.Add(p0); vertices.Add(p1);
                normals.Add(normal); normals.Add(normal); normals.Add(normal);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }
        }

        private static void AddTrunk(List<Vector3> vertices, List<Vector3> normals, List<int> triangles,
            Vector3 position, Quaternion rotation, float scale)
        {
            const int segments = 6;
            const float radius = 0.24f;
            const float height = 1.8f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                Vector3 p0 = position + rotation * new Vector3(Mathf.Cos(a0) * radius * scale, 0f, Mathf.Sin(a0) * radius * scale);
                Vector3 p1 = position + rotation * new Vector3(Mathf.Cos(a1) * radius * scale, 0f, Mathf.Sin(a1) * radius * scale);
                Vector3 n0 = rotation * new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 n1 = rotation * new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 up = Vector3.up * (height * scale);
                int start = vertices.Count;
                vertices.Add(p0); vertices.Add(p1); vertices.Add(p1 + up); vertices.Add(p0 + up);
                normals.Add(n0); normals.Add(n1); normals.Add(n1); normals.Add(n0);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }
        }
    }
}
