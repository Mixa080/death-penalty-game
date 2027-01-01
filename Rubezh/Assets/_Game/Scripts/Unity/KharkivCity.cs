using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rubezh.Unity
{
    /// <summary>
    /// Загружает настоящий центр Харькова из StreamingAssets/kharkiv.bin.
    /// Модель собрана в масштабе метров: Держпром, Майдан Свободи, университет,
    /// гостиница «Харьков», ОГА и прилегающие кварталы.
    /// </summary>
    public static class KharkivCity
    {
        public const float OffsetX = 300f;
        public const float OffsetZ = 780f;
        public const string FileName = "kharkiv.bin";

        private struct Group
        {
            public string Name;
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public int[] Indices;
        }

        public static GameObject Load(Transform parent)
        {
            string path = Path.Combine(Application.streamingAssetsPath, FileName);
            if (!File.Exists(path))
            {
                Debug.LogError("Kharkiv city mesh not found: " + path);
                return null;
            }

            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 8 || bytes[0] != 'K' || bytes[1] != 'H' || bytes[2] != 'X' || bytes[3] != '1')
            {
                Debug.LogError("Kharkiv city mesh has unexpected format");
                return null;
            }

            int offset = 4;
            int groupCount = BitConverter.ToInt32(bytes, offset);
            offset += 4;

            // Диагностика: -only=a,b или -hide=a,b фильтруют группы меша.
            string only = null, hide = null;
            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("-only=")) only = arg.Substring(6);
                if (arg.StartsWith("-hide=")) hide = arg.Substring(6);
            }

            var city = new GameObject("Kharkiv — Майдан Свободи");
            city.transform.SetParent(parent, false);
            city.transform.localPosition = new Vector3(OffsetX, 0f, OffsetZ);

            for (int g = 0; g < groupCount; g++)
            {
                string name = System.Text.Encoding.ASCII.GetString(bytes, offset, 32).TrimEnd('\0');
                offset += 32;
                int vertexCount = BitConverter.ToInt32(bytes, offset); offset += 4;
                int indexCount = BitConverter.ToInt32(bytes, offset); offset += 4;

                bool skip = only != null
                    ? !(" " + only.Replace(',', ' ') + " ").Contains(" " + name + " ")
                    : hide != null && (" " + hide.Replace(',', ' ') + " ").Contains(" " + name + " ");

                var vertices = new Vector3[vertexCount];
                var normals = new Vector3[vertexCount];
                var positions = new float[vertexCount * 3];
                Buffer.BlockCopy(bytes, offset, positions, 0, vertexCount * 12);
                offset += vertexCount * 12;
                for (int i = 0; i < vertexCount; i++)
                {
                    vertices[i] = new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
                }

                // Снег на крышах копланарен кровле и з-файтил «статикой».
                if (name == "snow")
                {
                    for (int i = 0; i < vertices.Length; i++) vertices[i] += Vector3.up * 0.03f;
                }

                var normalValues = new float[vertexCount * 3];
                Buffer.BlockCopy(bytes, offset, normalValues, 0, vertexCount * 12);
                offset += vertexCount * 12;
                for (int i = 0; i < vertexCount; i++)
                {
                    normals[i] = new Vector3(normalValues[i * 3], normalValues[i * 3 + 1], normalValues[i * 3 + 2]);
                }

                var indices = new int[indexCount];
                Buffer.BlockCopy(bytes, offset, indices, 0, indexCount * 4);
                offset += indexCount * 4;

                if (!skip)
                {
                BuildPart(city.transform, name, vertices, normals, indices);
                }
            }

            return city;
        }

        private static void BuildPart(Transform parent, string name, Vector3[] vertices, Vector3[] normals, int[] indices)
        {
            var mesh = new Mesh
            {
                name = "Kharkiv " + name,
                indexFormat = IndexFormat.UInt32
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, BuildUv(vertices, normals));
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CityMaterials.Get(name);
            renderer.shadowCastingMode = CastsShadow(name) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        }

        private static bool CastsShadow(string name)
        {
            switch (name)
            {
                case "glass":
                case "frame":
                case "walk":
                case "road":
                case "ground":
                case "mark":
                case "lit":
                case "cap":
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>Коробочная проекция UV в метрах: текстура не растягивается на стенах.</summary>
        private static Vector2[] BuildUv(Vector3[] vertices, Vector3[] normals)
        {
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i];
                Vector3 n = normals[i];
                float ax = Mathf.Abs(n.x);
                float ay = Mathf.Abs(n.y);
                float az = Mathf.Abs(n.z);
                if (ay >= ax && ay >= az)
                {
                    uv[i] = new Vector2(p.x, p.z);
                }
                else if (ax >= az)
                {
                    uv[i] = new Vector2(p.z, p.y);
                }
                else
                {
                    uv[i] = new Vector2(p.x, p.y);
                }
            }

            return uv;
        }
    }

    /// <summary>Материалы города: штукатурка, стекло, снег, асфальт, брусчатка.</summary>
    public static class CityMaterials
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

        public static Material Get(string name)
        {
            if (Cache.TryGetValue(name, out Material cached))
            {
                return cached;
            }

            Material material = Create(name);
            Cache[name] = material;
            return material;
        }

        private static Material Create(string name)
        {
            switch (name)
            {
                case "glass":
                    return LitFlat(Flat(new Color(0.40f, 0.45f, 0.50f)), 0.8f, 0.1f);
                case "lit":
                    return Emissive(new Color(1f, 0.72f, 0.36f), 3.2f);
                case "mark":
                    return LitFlat(Flat(new Color(0.78f, 0.76f, 0.62f)), 0.2f, 0f);
                case "snow":
                    return LitTex(Tex("snow"), 0.18f, 0f, Tex("snow_n"), 9f);
                case "ground":
                    return LitTex(Tex("ground"), 0.12f, 0f, Tex("ground_n"), 14f);
                case "road":
                    return LitTex(Tex("asphalt"), 0.3f, 0f, Tex("asphalt_n"), 12f);
                case "walk":
                    return LitTex(Tex("paving"), 0.2f, 0f, Tex("paving_n"), 6f);
                case "wall":
                case "wall2":
                case "uni":
                case "coop":
                case "hotel":
                case "oda":
                case "acad":
                case "palace":
                case "h1":
                case "h2":
                case "red":
                case "stone":
                case "trim":
                    return Facade(name);
                case "frame":
                    return LitFlat(Flat(new Color(0.60f, 0.58f, 0.54f)), 0.3f, 0.1f);
                case "roof":
                    return LitTex(Tex("roof"), 0.16f, 0.05f, Tex("roof_n"), 8f);
                case "pine":
                    // Хвоя в зимнем свете не должна читаться чёрным силуэтом.
                    Material pine = LitTex(Tex("pine"), 0.05f, 0f);
                    pine.SetColor("_BaseColor", new Color(2.6f, 2.9f, 2.6f));
                    return pine;
                case "trunk":
                    // Unlit-кора: у меша деревьев нормали не переживают сборку,
                    // и lit-материал стволов уходил в чистый чёрный.
                    return ProceduralMaterials.Unlit(new Color(0.62f, 0.52f, 0.44f));
                case "olive":
                    return LitFlat(Flat(new Color(0.30f, 0.34f, 0.20f)), 0.22f, 0.02f);
                case "khaki":
                    return LitFlat(Flat(new Color(0.34f, 0.31f, 0.22f)), 0.12f, 0f);
                case "dark":
                    return LitFlat(Flat(new Color(0.42f, 0.44f, 0.47f)), 0.3f, 0.05f);
                case "skin":
                    return LitFlat(Flat(new Color(0.62f, 0.47f, 0.37f)), 0.1f, 0f);
                case "sand":
                    return LitTex(Tex("sandbag"), 0.08f, 0f, null, 2f);
                case "car":
                    return LitFlat(Flat(new Color(0.18f, 0.25f, 0.33f)), 0.6f, 0.35f);
                case "grass":
                    return LitTex(Tex("winter_grass"), 0.12f, 0f, null, 7f);
                case "foliage":
                    // Хвоя деревьев карты: текстура + подсветка, иначе чёрные силуэты.
                    Material foliage = LitTex(Tex("pine"), 0.08f, 0f);
                    foliage.SetColor("_BaseColor", new Color(2.4f, 2.8f, 2.4f));
                    return foliage;
                case "bronze":
                    return LitFlat(Flat(new Color(0.24f, 0.25f, 0.18f)), 0.5f, 0.55f);
                case "blue":
                    return LitFlat(Flat(new Color(0.16f, 0.35f, 0.62f)), 0.25f, 0f);
                default:
                    return LitFlat(Flat(new Color(0.55f, 0.53f, 0.48f)), 0.1f, 0f);
            }
        }

        private static Material Facade(string name)
        {
            Color tint;
            switch (name)
            {
                case "uni": tint = new Color(0.66f, 0.64f, 0.58f); break;
                case "coop": tint = new Color(0.60f, 0.59f, 0.56f); break;
                case "hotel": tint = new Color(0.62f, 0.51f, 0.41f); break;
                case "oda": tint = new Color(0.68f, 0.62f, 0.51f); break;
                case "acad": tint = new Color(0.58f, 0.47f, 0.38f); break;
                case "palace": tint = new Color(0.66f, 0.59f, 0.45f); break;
                case "h1": tint = new Color(0.50f, 0.45f, 0.39f); break;
                case "h2": tint = new Color(0.45f, 0.48f, 0.49f); break;
                case "red": tint = new Color(0.47f, 0.23f, 0.18f); break;
                case "trim": tint = new Color(0.70f, 0.67f, 0.59f); break;
                case "stone": tint = new Color(0.48f, 0.47f, 0.44f); break;
                case "wall": tint = new Color(0.60f, 0.56f, 0.49f); break;
                default: tint = new Color(0.52f, 0.51f, 0.47f); break;
            }

            Texture2D albedo = Plaster("plaster_" + name, tint);
            Texture2D normal = NormalMap(albedo, 0.55f);
            return LitTex(albedo, 0.12f, 0.02f, normal, 6f);
        }

        private static Material LitTex(Texture2D albedo, float smoothness, float metallic, Texture2D normal = null, float tile = 4f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = albedo != null ? albedo.name : "city" };
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
            }

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", new Vector2(1f / tile, 1f / tile));
                material.SetFloat("_BumpScale", 0.45f);
                material.EnableKeyword("_NORMALMAP");
            }

            material.enableInstancing = true;
            return material;
        }

        private static Material LitFlat(Color color, float smoothness, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = "city flat" };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            material.enableInstancing = true;
            return material;
        }

        private static Material Emissive(Color color, float strength)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = "city window light" };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color * 0.35f);
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * strength);
            material.EnableKeyword("_EMISSION");
            return material;
        }

        private static Color Flat(Color srgb)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? srgb.linear : srgb;
        }

        private static Texture2D Tex(string key)
        {
            if (Textures.TryGetValue(key, out Texture2D cached))
            {
                return cached;
            }

            Texture2D texture;
            switch (key)
            {
                case "snow": texture = Snow(); break;
                case "snow_n": texture = NormalMap(Tex("snow"), 0.4f); break;
                case "ground": texture = Ground(); break;
                case "ground_n": texture = NormalMap(Tex("ground"), 0.5f); break;
                case "asphalt": texture = Asphalt(); break;
                case "asphalt_n": texture = NormalMap(Tex("asphalt"), 0.7f); break;
                case "paving": texture = Paving(); break;
                case "paving_n": texture = NormalMap(Tex("paving"), 0.8f); break;
                case "roof": texture = Roofing(); break;
                case "roof_n": texture = NormalMap(Tex("roof"), 0.6f); break;
                case "pine": texture = Pine(); break;
                case "sandbag": texture = Sandbag(); break;
                case "winter_grass": texture = WinterGrass(); break;
                default: texture = Snow(); break;
            }

            texture.wrapMode = TextureWrapMode.Repeat;
            texture.anisoLevel = 8;
            Textures[key] = texture;
            return texture;
        }

        private static Texture2D NewTexture(string name, int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
        }

        private static Texture2D Plaster(string name, Color tint)
        {
            const int size = 256;
            Texture2D texture = NewTexture(name, size);
            var pixels = new Color[size * size];
            var rng = new System.Random(name.GetHashCode());
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.05f;
                    float mottle = (Mathf.PerlinNoise(x * 0.021f, y * 0.021f) - 0.5f) * 0.075f;
                    float streak = (Mathf.PerlinNoise(x * 0.5f, y * 0.012f) - 0.5f) * 0.04f;
                    float height = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                    float weather = Mathf.Clamp01(1f - (y / (float)size) * 0.12f);
                    float v = grain + mottle + streak;
                    Color c = new Color(tint.r + v, tint.g + v, tint.b + v) * weather;
                    c.a = height;
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D Asphalt()
        {
            const int size = 256;
            Texture2D texture = NewTexture("asphalt", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(7731);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.055f;
                    float patch = (Mathf.PerlinNoise(x * 0.014f, y * 0.014f) - 0.5f) * 0.06f;
                    float crack = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    float height = crack;
                    Color c = new Color(0.26f + grain + patch, 0.27f + grain + patch, 0.29f + grain + patch);
                    if (crack < 0.36f)
                    {
                        c *= 0.7f;
                        height = 0.15f;
                    }

                    c.a = height;
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D Paving()
        {
            const int size = 256;
            Texture2D texture = NewTexture("paving", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(4201);
            const int slab = 32;
            float[] tints = new float[(size / slab + 1) * (size / slab + 1)];
            for (int i = 0; i < tints.Length; i++) tints[i] = ((float)rng.NextDouble() - 0.5f) * 0.05f;
            int columns = size / slab + 1;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int sx = x / slab;
                    int sy = y / slab;
                    float local = tints[sy * columns + sx];
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.02f;
                    bool grout = x % slab < 2 || y % slab < 2;
                    float v = 0.54f + local + grain;
                    if (grout)
                    {
                        v = 0.44f;
                    }

                    pixels[y * size + x] = new Color(v, v * 0.985f, v * 0.94f, grout ? 0.2f : 0.8f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D Snow()
        {
            const int size = 256;
            Texture2D texture = NewTexture("snow", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(3301);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.025f;
                    float drift = (Mathf.PerlinNoise(x * 0.018f, y * 0.018f) - 0.5f) * 0.04f;
                    float v = 0.80f + grain + drift;
                    // alpha — высота для normal map: только плавный drift, без пиксельного зерна
                    pixels[y * size + x] = new Color(v, v + 0.012f, v + 0.035f, 0.6f + drift * 2f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D Ground()
        {
            const int size = 256;
            Texture2D texture = NewTexture("ground", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(918);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.02f;
                    float large = Mathf.PerlinNoise(x * 0.007f, y * 0.007f);
                    float patches = Mathf.PerlinNoise(x * 0.028f + 13f, y * 0.028f + 7f);
                    float v = Mathf.Lerp(0.76f, 0.82f, large) * Mathf.Lerp(0.99f, 1.01f, patches) + grain;
                    float snow = Mathf.PerlinNoise(x * 0.011f + 31f, y * 0.011f + 17f);
                    Color c = new Color(v * 0.98f, v * 0.99f, v * 1.0f, patches);
                    if (snow > 0.55f)
                    {
                        c = Color.Lerp(c, new Color(0.86f, 0.89f, 0.93f), Mathf.Clamp01((snow - 0.55f) * 1.2f));
                    }
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D Roofing()
        {
            const int size = 128;
            Texture2D texture = NewTexture("roof", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(551);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.04f;
                    bool seam = y % 16 == 0 || x % 32 == 0;
                    float v = 0.20f + grain + (seam ? -0.05f : 0f);
                    pixels[y * size + x] = new Color(v, v, v * 1.02f, seam ? 0.2f : 0.7f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D Pine()
        {
            const int size = 128;
            Texture2D texture = NewTexture("pine", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(8842);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.06f;
                    float v = 0.19f + grain + (Mathf.PerlinNoise(x * 0.12f, y * 0.12f) - 0.5f) * 0.08f;
                    pixels[y * size + x] = new Color(v * 0.8f, v * 1.25f, v * 0.85f, 0.5f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D WinterGrass()
        {
            const int size = 256;
            Texture2D texture = NewTexture("winter_grass", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(1177);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.03f;
                    float patch = Mathf.PerlinNoise(x * 0.02f + 4f, y * 0.02f + 9f);
                    float tuft = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                    // Зимний газон: почти весь под снегом, трава лишь едва просвечивает.
                    float v = Mathf.Lerp(0.74f, 0.84f, patch) + grain;
                    Color c = new Color(v * 0.99f, v * 0.99f, v * 1.0f);
                    float show = Mathf.Clamp01((tuft - 0.62f) * 2.2f) * 0.30f;
                    c = Color.Lerp(c, new Color(0.52f, 0.50f, 0.42f), show);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D Sandbag()
        {
            const int size = 128;
            Texture2D texture = NewTexture("sandbag", size);
            var pixels = new Color[size * size];
            var rng = new System.Random(616);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.05f;
                    bool seam = y % 12 < 2 || x % 24 < 1;
                    float v = 0.38f + grain + (seam ? -0.08f : 0f);
                    pixels[y * size + x] = new Color(v, v * 0.88f, v * 0.62f, seam ? 0.15f : 0.65f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Texture2D NormalMap(Texture2D source, float strength)
        {
            int width = source.width;
            int height = source.height;
            Color[] pixels = source.GetPixels();
            var normal = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int xl = (x - 1 + width) % width;
                    int xr = (x + 1) % width;
                    int yd = (y - 1 + height) % height;
                    int yu = (y + 1) % height;
                    float left = pixels[y * width + xl].a;
                    float right = pixels[y * width + xr].a;
                    float down = pixels[yd * width + x].a;
                    float up = pixels[yu * width + x].a;
                    Vector3 n = new Vector3((left - right) * strength, (down - up) * strength, 1f).normalized;
                    normal[y * width + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = source.name + "_n",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            texture.SetPixels(normal);
            texture.Apply(true, false);
            return texture;
        }
    }
}
