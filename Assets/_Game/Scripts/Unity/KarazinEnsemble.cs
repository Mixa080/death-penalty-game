using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rubezh.Unity
{
    /// <summary>
    /// Настоящий ансамбль Майдана Свободи: Держпром и два корпуса университета
    /// Каразина из модели karazin_ensemble.glb. Геометрия и UV уже запечены
    /// в координатах карты (Tools/karazin2mesh.py), текстуры лежат рядом.
    /// </summary>
    public static class KarazinEnsemble
    {
        public const float OffsetX = 300f;
        public const float OffsetZ = 780f;
        /// <summary>Чуть выше старого грунта: брусчатка площади не мерцает с дорогами.</summary>
        public const float Lift = 0.05f;
        /// <summary>Держпром — из 3d_derzhprom_stl(1).html (STL-призмы), корпуса Каразина — из 3d(1).html.</summary>
        public static readonly string[] Files = { "derzhprom", "karazin" };

        private const float RoughToSmooth = 1f;

        [Serializable]
        private class MaterialInfo
        {
            public string name;
            public string texture;
            public float[] baseColor = { 1f, 1f, 1f, 1f };
            public float metallic;
            public float roughness;
            public float[] emissive = { 0f, 0f, 0f };
            public float emissiveStrength = 1f;
            public bool doubleSided;
            public bool alphaClip;
        }

        public static GameObject Load(Transform parent)
        {
            var city = new GameObject("Майдан Свободи — Держпром і університет");
            city.transform.SetParent(parent, false);
            city.transform.localPosition = new Vector3(OffsetX, Lift, OffsetZ);

            bool any = false;
            for (int i = 0; i < Files.Length; i++)
            {
                any |= LoadFile(city.transform, Files[i]);
            }

            if (!any)
            {
                UnityEngine.Object.Destroy(city);
                return null;
            }

            var filters = city.GetComponentsInChildren<MeshFilter>();
            var bounds = new Bounds(city.transform.position, Vector3.zero);
            bool first = true;
            long tris = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh == null) continue;
                tris += filters[i].sharedMesh.GetIndexCount(0) / 3;
                if (first) { bounds = filters[i].sharedMesh.bounds; first = false; }
                else bounds.Encapsulate(filters[i].sharedMesh.bounds);
            }

            Debug.Log("Maidan ensemble: " + filters.Length + " parts, " + tris + " tris, " +
                      Textures.Count + " textures, mesh bounds center " + bounds.center + " size " + bounds.size);
            return city;
        }

        private static bool LoadFile(Transform parent, string baseName)
        {
            string meshPath = Path.Combine(Application.streamingAssetsPath, baseName + ".bin");
            string manifestPath = Path.Combine(Application.streamingAssetsPath, baseName + "_mats.json");
            if (!File.Exists(meshPath))
            {
                Debug.LogWarning("Maidan ensemble mesh not found: " + meshPath);
                return false;
            }

            byte[] bytes = File.ReadAllBytes(meshPath);
            if (bytes.Length < 8 || bytes[0] != 'K' || bytes[1] != 'R' || bytes[2] != 'Z' || bytes[3] != '1')
            {
                Debug.LogError("Maidan ensemble mesh has unexpected format: " + meshPath);
                return false;
            }

            Dictionary<string, MaterialInfo> infos = ReadManifest(manifestPath);

            int offset = 4;
            int groupCount = BitConverter.ToInt32(bytes, offset);
            offset += 4;

            for (int g = 0; g < groupCount; g++)
            {
                string name = System.Text.Encoding.ASCII.GetString(bytes, offset, 32).TrimEnd('\0');
                offset += 32;
                int vertexCount = BitConverter.ToInt32(bytes, offset); offset += 4;
                int indexCount = BitConverter.ToInt32(bytes, offset); offset += 4;

                var vertices = new Vector3[vertexCount];
                var normals = new Vector3[vertexCount];
                var uvs = new Vector2[vertexCount];
                var positions = new float[vertexCount * 3];
                Buffer.BlockCopy(bytes, offset, positions, 0, vertexCount * 12);
                offset += vertexCount * 12;
                for (int i = 0; i < vertexCount; i++)
                {
                    vertices[i] = new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
                }

                var normalValues = new float[vertexCount * 3];
                Buffer.BlockCopy(bytes, offset, normalValues, 0, vertexCount * 12);
                offset += vertexCount * 12;
                for (int i = 0; i < vertexCount; i++)
                {
                    normals[i] = new Vector3(normalValues[i * 3], normalValues[i * 3 + 1], normalValues[i * 3 + 2]);
                }

                var uvValues = new float[vertexCount * 2];
                Buffer.BlockCopy(bytes, offset, uvValues, 0, vertexCount * 8);
                offset += vertexCount * 8;
                for (int i = 0; i < vertexCount; i++)
                {
                    uvs[i] = new Vector2(uvValues[i * 2], uvValues[i * 2 + 1]);
                }

                var indices = new int[indexCount];
                Buffer.BlockCopy(bytes, offset, indices, 0, indexCount * 4);
                offset += indexCount * 4;

                if (indexCount == 0 || vertexCount == 0)
                {
                    continue;
                }

                infos.TryGetValue(name, out MaterialInfo info);
                if (info == null)
                {
                    Debug.LogWarning("Maidan ensemble: no material info for " + name);
                }

                BuildPart(parent, baseName + "_" + name, vertices, normals, uvs, indices, info);
            }

            return true;
        }

        private static void BuildPart(Transform parent, string name, Vector3[] vertices, Vector3[] normals,
            Vector2[] uvs, int[] indices, MaterialInfo info)
        {
            var mesh = new Mesh
            {
                name = "Maidan " + name,
                indexFormat = IndexFormat.UInt32
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            mesh.RecalculateBounds();

            var go = new GameObject("Майдан " + name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = BuildMaterial(name, info);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        }

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

        private static Material BuildMaterial(string name, MaterialInfo info)
        {
            if (Materials.TryGetValue(name, out Material cached))
            {
                return cached;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader) { name = "Майдан " + name };
            Color tint = Color.white;
            if (info != null && info.baseColor != null && info.baseColor.Length >= 3)
            {
                tint = new Color(info.baseColor[0], info.baseColor[1], info.baseColor[2],
                    info.baseColor.Length > 3 ? info.baseColor[3] : 1f);
            }

            Texture2D albedo = info != null && !string.IsNullOrEmpty(info.texture) ? Texture(info.texture) : null;
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", albedo);
            }

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", info != null ? Mathf.Clamp01(RoughToSmooth - info.roughness) : 0.2f);
            }

            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", info != null ? info.metallic : 0f);

            if (info != null && info.emissive != null && info.emissive.Length >= 3)
            {
                var glow = new Color(info.emissive[0], info.emissive[1], info.emissive[2]) * Mathf.Max(1f, info.emissiveStrength);
                if (glow.maxColorComponent > 0.01f && material.HasProperty("_EmissionColor"))
                {
                    material.SetColor("_EmissionColor", glow);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }

            if (info != null && info.doubleSided)
            {
                material.SetFloat("_Cull", (float)CullMode.Off);
            }

            // Ажурные элементы (вывеска «ДЕРЖПРОМ» на крыше): альфа-тест по текстуре.
            if (info != null && info.alphaClip)
            {
                if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 1f);
                if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", 0.35f);
                material.EnableKeyword("_ALPHATEST_ON");
            }

            material.enableInstancing = true;
            Materials[name] = material;
            return material;
        }

        private static Texture2D Texture(string file)
        {
            if (Textures.TryGetValue(file, out Texture2D cached))
            {
                return cached;
            }

            string path = Path.Combine(Application.streamingAssetsPath, file);
            if (!File.Exists(path))
            {
                Debug.LogWarning("Karazin ensemble texture not found: " + path);
                return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, false)
            {
                name = file,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                Debug.LogWarning("Karazin ensemble texture failed to decode: " + file);
                return null;
            }

            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 8;
            Textures[file] = texture;
            return texture;
        }

        // --- манифест материалов ---
        [Serializable]
        private class Manifest
        {
            public MaterialInfo[] groups;
        }

        private static Dictionary<string, MaterialInfo> ReadManifest(string path)
        {
            var result = new Dictionary<string, MaterialInfo>();
            if (!File.Exists(path))
            {
                Debug.LogWarning("Karazin ensemble manifest not found: " + path);
                return result;
            }

            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            if (manifest == null || manifest.groups == null)
            {
                Debug.LogWarning("Karazin ensemble manifest is empty");
                return result;
            }

            for (int i = 0; i < manifest.groups.Length; i++)
            {
                MaterialInfo info = manifest.groups[i];
                if (info != null && !string.IsNullOrEmpty(info.name))
                {
                    result[info.name] = info;
                }
            }

            return result;
        }

    }
}
