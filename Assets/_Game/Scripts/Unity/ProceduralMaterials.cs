using System;
using System.Collections.Generic;
using Rubezh.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rubezh.Unity
{
    /// <summary>
    /// Процедурные материалы и текстуры. Никаких внешних ассетов: всё генерируется
    /// при запуске, поэтому проект остаётся переносимым и не тянет мегабайты текстур.
    /// </summary>
    public static class ProceduralMaterials
    {
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

        public static Material Facade(PlanBuildingStyle style, bool damaged = false)
        {
            string key = "facade_" + style + (damaged ? "_damaged" : "");
            if (Materials.TryGetValue(key, out Material cached))
            {
                return cached;
            }

            Color tint;
            Color window;
            float smoothness = 0.12f;
            switch (style)
            {
                case PlanBuildingStyle.Derzhprom:
                    tint = new Color(0.62f, 0.61f, 0.58f);
                    window = new Color(0.10f, 0.13f, 0.15f);
                    smoothness = 0.25f;
                    break;
                case PlanBuildingStyle.University:
                    tint = new Color(0.70f, 0.64f, 0.53f);
                    window = new Color(0.15f, 0.17f, 0.18f);
                    break;
                case PlanBuildingStyle.Hotel:
                    tint = new Color(0.56f, 0.55f, 0.52f);
                    window = new Color(0.12f, 0.15f, 0.17f);
                    smoothness = 0.3f;
                    break;
                case PlanBuildingStyle.Office:
                    tint = new Color(0.55f, 0.58f, 0.60f);
                    window = new Color(0.08f, 0.14f, 0.17f);
                    smoothness = 0.35f;
                    break;
                case PlanBuildingStyle.Apartment:
                    tint = new Color(0.55f, 0.54f, 0.50f);
                    window = new Color(0.12f, 0.14f, 0.15f);
                    break;
                case PlanBuildingStyle.Retail:
                    tint = new Color(0.52f, 0.50f, 0.46f);
                    window = new Color(0.10f, 0.12f, 0.13f);
                    break;
                case PlanBuildingStyle.Civic:
                    tint = new Color(0.64f, 0.63f, 0.58f);
                    window = new Color(0.11f, 0.13f, 0.14f);
                    break;
                default:
                    tint = new Color(0.50f, 0.49f, 0.46f);
                    window = new Color(0.12f, 0.14f, 0.15f);
                    break;
            }

            Texture2D albedo = FacadeTexture(style, tint, window, damaged);
            Texture2D normal = NormalFromLuminance(albedo, 1.4f);
            Material material = Lit(key, tint, albedo, normal, smoothness, 0.02f);
            Materials[key] = material;
            return material;
        }

        public static Material Asphalt()
        {
            if (Materials.TryGetValue("asphalt", out Material m)) return m;
            Texture2D albedo = NoiseTexture("asphalt", 256, new Color(0.16f, 0.17f, 0.18f), 0.07f, 0.55f);
            AddCracks(albedo, new Color(0.08f, 0.08f, 0.08f), 18);
            Texture2D normal = NormalFromLuminance(albedo, 0.8f);
            m = Lit("asphalt", Color.white, albedo, normal, 0.25f, 0.0f);
            Materials["asphalt"] = m;
            return m;
        }

        public static Material Paving()
        {
            if (Materials.TryGetValue("paving", out Material m)) return m;
            Texture2D albedo = PavingTexture();
            Texture2D normal = NormalFromLuminance(albedo, 0.9f);
            m = Lit("paving", Color.white, albedo, normal, 0.32f, 0.0f);
            Materials["paving"] = m;
            return m;
        }

        public static Material Sidewalk()
        {
            if (Materials.TryGetValue("sidewalk", out Material m)) return m;
            Texture2D albedo = NoiseTexture("sidewalk", 256, new Color(0.46f, 0.44f, 0.40f), 0.05f, 0.6f);
            AddGrid(albedo, new Color(0.35f, 0.34f, 0.31f), 32);
            Texture2D normal = NormalFromLuminance(albedo, 0.7f);
            m = Lit("sidewalk", Color.white, albedo, normal, 0.22f, 0.0f);
            Materials["sidewalk"] = m;
            return m;
        }

        public static Material Grass()
        {
            if (Materials.TryGetValue("grass", out Material m)) return m;
            Texture2D albedo = GrassTexture();
            m = Lit("grass", Color.white, albedo, null, 0.05f, 0.0f);
            Materials["grass"] = m;
            return m;
        }

        public static Material Roof()
        {
            if (Materials.TryGetValue("roof", out Material m)) return m;
            Texture2D albedo = NoiseTexture("roof", 256, new Color(0.29f, 0.28f, 0.26f), 0.08f, 0.65f);
            m = Lit("roof", Color.white, albedo, NormalFromLuminance(albedo, 0.5f), 0.18f, 0.0f);
            Materials["roof"] = m;
            return m;
        }

        public static Material Concrete()
        {
            if (Materials.TryGetValue("concrete", out Material m)) return m;
            Texture2D albedo = NoiseTexture("concrete", 256, new Color(0.56f, 0.54f, 0.50f), 0.05f, 0.4f);
            m = Lit("concrete", Color.white, albedo, NormalFromLuminance(albedo, 0.4f), 0.12f, 0.0f);
            Materials["concrete"] = m;
            return m;
        }

        public static Material Metal()
        {
            if (Materials.TryGetValue("metal", out Material m)) return m;
            Texture2D albedo = NoiseTexture("metal", 128, new Color(0.22f, 0.24f, 0.24f), 0.03f, 0.4f);
            m = Lit("metal", Color.white, albedo, null, 0.55f, 0.65f);
            Materials["metal"] = m;
            return m;
        }

        public static Material DarkMetal()
        {
            if (Materials.TryGetValue("darkmetal", out Material m)) return m;
            m = Lit("darkmetal", new Color(0.10f, 0.11f, 0.11f), null, null, 0.35f, 0.4f);
            Materials["darkmetal"] = m;
            return m;
        }

        public static Material Sandbag()
        {
            if (Materials.TryGetValue("sandbag", out Material m)) return m;
            Texture2D albedo = NoiseTexture("sandbag", 128, new Color(0.56f, 0.49f, 0.34f), 0.09f, 0.3f);
            m = Lit("sandbag", Color.white, albedo, null, 0.08f, 0.0f);
            Materials["sandbag"] = m;
            return m;
        }

        public static Material Rubble()
        {
            if (Materials.TryGetValue("rubble", out Material m)) return m;
            Texture2D albedo = NoiseTexture("rubble", 256, new Color(0.38f, 0.36f, 0.33f), 0.12f, 0.7f);
            m = Lit("rubble", Color.white, albedo, NormalFromLuminance(albedo, 0.9f), 0.12f, 0.0f);
            Materials["rubble"] = m;
            return m;
        }

        public static Material Glass()
        {
            if (Materials.TryGetValue("glass", out Material m)) return m;
            m = Lit("glass", new Color(0.07f, 0.12f, 0.15f), null, null, 0.88f, 0.45f);
            Materials["glass"] = m;
            return m;
        }

        public static Material Wood()
        {
            if (Materials.TryGetValue("wood", out Material m)) return m;
            Texture2D albedo = NoiseTexture("wood", 128, new Color(0.30f, 0.22f, 0.14f), 0.06f, 0.35f);
            m = Lit("wood", Color.white, albedo, null, 0.12f, 0.0f);
            Materials["wood"] = m;
            return m;
        }

        public static Material TeamUniform(Team team, bool helmet = false)
        {
            string key = "uniform_" + team + (helmet ? "_helmet" : "");
            if (Materials.TryGetValue(key, out Material m)) return m;
            if (helmet)
            {
                // Шлем — главный цветовой маркер стороны, его видно издалека.
                Color color = team == Team.Blue
                    ? new Color(0.14f, 0.33f, 0.68f)
                    : new Color(0.66f, 0.19f, 0.13f);
                m = Lit(key, color, null, null, 0.28f, 0.05f);
                Materials[key] = m;
                return m;
            }

            Texture2D camo = CamoTexture(team);
            m = Lit(key, Color.white, camo, NormalFromLuminance(camo, 0.4f), 0.12f, 0.0f);
            Materials[key] = m;
            return m;
        }

        public static Material Skin()
        {
            if (Materials.TryGetValue("skin", out Material m)) return m;
            m = Lit("skin", new Color(0.55f, 0.40f, 0.30f), null, null, 0.15f, 0.0f);
            Materials["skin"] = m;
            return m;
        }

        public static Material Vest()
        {
            if (Materials.TryGetValue("vest", out Material m)) return m;
            Texture2D albedo = NoiseTexture("vest", 64, new Color(0.32f, 0.33f, 0.29f), 0.03f, 0.2f);
            m = Lit("vest", Color.white, albedo, null, 0.18f, 0.0f);
            Materials["vest"] = m;
            return m;
        }

        public static Material Boot()
        {
            if (Materials.TryGetValue("boot", out Material m)) return m;
            m = Lit("boot", new Color(0.10f, 0.09f, 0.08f), null, null, 0.2f, 0.0f);
            Materials["boot"] = m;
            return m;
        }

        public static Material TeamAccent(Team team)
        {
            string key = "accent_" + team;
            if (Materials.TryGetValue(key, out Material m)) return m;
            Color c = team == Team.Blue
                ? new Color(0.16f, 0.42f, 0.85f)
                : new Color(0.82f, 0.18f, 0.12f);
            m = Lit(key, c, null, null, 0.3f, 0.0f);
            Materials[key] = m;
            return m;
        }

        public static Material Unlit(Color color)
        {
            string key = "unlit_" + ColorUtility.ToHtmlStringRGBA(color);
            if (Materials.TryGetValue(key, out Material m)) return m;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            Materials[key] = m;
            return m;
        }

        /// <summary>Unlit с настоящей прозрачностью (URP surface = transparent).</summary>
        public static Material UnlitTransparent(Color color)
        {
            string key = "unlitT_" + ColorUtility.ToHtmlStringRGBA(color);
            if (Materials.TryGetValue(key, out Material cached)) return cached;

            Material m = Unlit(color);
            m = new Material(m) { name = key };
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            Materials[key] = m;
            return m;
        }

        public static Material Lit(string key, Color color, Texture2D albedo, Texture2D normal,
            float smoothness, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var material = new Material(shader) { color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (albedo != null && material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
            if (albedo != null && material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 0.8f);
                material.EnableKeyword("_NORMALMAP");
            }
            material.enableInstancing = true;
            return material;
        }

        private static Texture2D FacadeTexture(PlanBuildingStyle style, Color tint, Color window, bool damaged)
        {
            string key = "facade_tex_" + style + (damaged ? "_d" : "");
            if (Textures.TryGetValue(key, out Texture2D cached)) return cached;

            const int size = 512;
            const int cells = 4;
            int cell = size / cells;
            var rng = new System.Random(771 + (int)style * 31 + (damaged ? 7 : 0));
            // Текстура серая: цвет здания задаёт материал, иначе tint умножается сам на себя.
            Color wall = damaged ? new Color(0.62f, 0.59f, 0.55f) : new Color(0.88f, 0.86f, 0.82f);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)rng.NextDouble() * 0.055f - 0.0275f;
                    float floorBand = (y % cell) < 7 ? -0.055f : 0f;
                    float pilaster = (x % cell) < 6 ? -0.035f : 0f;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(wall.r + n + floorBand + pilaster),
                        Mathf.Clamp01(wall.g + n + floorBand + pilaster),
                        Mathf.Clamp01(wall.b + n + floorBand + pilaster), 1f);
                }
            }

            for (int gy = 0; gy < cells; gy++)
            {
                for (int gx = 0; gx < cells; gx++)
                {
                    int x0 = gx * cell + 24;
                    int y0 = gy * cell + 28;
                    int w = cell - 48;
                    int h = cell - 56;
                    bool broken = damaged && rng.NextDouble() < 0.22;
                    Color glass = window;
                    if (!broken && rng.NextDouble() < 0.035)
                    {
                        glass = new Color(0.45f, 0.38f, 0.25f); // редкие тёплые окна
                    }
                    else if (!broken)
                    {
                        float shade = 0.75f + (float)rng.NextDouble() * 0.5f;
                        glass = new Color(window.r * shade, window.g * shade, window.b * shade, 1f);
                    }

                    FillRect(pixels, size, x0, y0, w, h, glass);
                    // рама
                    FillRect(pixels, size, x0 - 3, y0 - 3, w + 6, 3, new Color(0.22f, 0.21f, 0.19f));
                    FillRect(pixels, size, x0 - 3, y0 + h, w + 6, 3, new Color(0.22f, 0.21f, 0.19f));
                    FillRect(pixels, size, x0 - 3, y0 - 3, 3, h + 6, new Color(0.22f, 0.21f, 0.19f));
                    FillRect(pixels, size, x0 + w, y0 - 3, 3, h + 6, new Color(0.22f, 0.21f, 0.19f));
                    // переплёт
                    FillRect(pixels, size, x0 + w / 2 - 1, y0, 2, h, new Color(0.16f, 0.16f, 0.15f));
                    FillRect(pixels, size, x0, y0 + h / 2 - 1, w, 2, new Color(0.16f, 0.16f, 0.15f));

                    if (broken)
                    {
                        FillRect(pixels, size, x0 + 8, y0 + h / 2, w - 16, h / 2 - 6, new Color(0.05f, 0.05f, 0.05f));
                        for (int k = 0; k < 14; k++)
                        {
                            int sx = x0 + rng.Next(0, Mathf.Max(1, w));
                            int sy = y0 + rng.Next(0, Mathf.Max(1, h));
                            FillRect(pixels, size, sx, sy, 2 + rng.Next(0, 5), 1 + rng.Next(0, 3),
                                new Color(0.24f, 0.23f, 0.2f));
                        }
                    }
                }
            }

            if (damaged)
            {
                for (int i = 0; i < 18; i++)
                {
                    int x = rng.Next(0, size - 8);
                    int y = rng.Next(0, size - 8);
                    int w = rng.Next(4, 18);
                    int h = rng.Next(10, 80);
                    FillRect(pixels, size, x, y, w, h, new Color(0.17f, 0.16f, 0.15f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = key,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            Textures[key] = texture;
            return texture;
        }

        private static Texture2D NoiseTexture(string name, int size, Color baseColor, float noise, float grime)
        {
            if (Textures.TryGetValue(name, out Texture2D cached)) return cached;
            var rng = new System.Random(name.GetHashCode());
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = ((float)rng.NextDouble() - 0.5f) * noise;
                    float large = Mathf.PerlinNoise(x * 0.035f, y * 0.035f) * grime - grime * 0.5f;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(baseColor.r + n + large),
                        Mathf.Clamp01(baseColor.g + n + large),
                        Mathf.Clamp01(baseColor.b + n + large), 1f);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            Textures[name] = texture;
            return texture;
        }

        private static Texture2D PavingTexture()
        {
            if (Textures.TryGetValue("paving_tex", out Texture2D cached)) return cached;
            const int size = 512;
            var rng = new System.Random(991);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int tile = 64;
                    int tx = x % tile;
                    int ty = y % tile;
                    bool joint = tx < 3 || ty < 3;
                    float n = (float)rng.NextDouble() * 0.04f - 0.02f;
                    float shade = 0.76f + 0.06f * Mathf.PerlinNoise(x * 0.01f, y * 0.01f);
                    Color c = joint
                        ? new Color(0.30f, 0.29f, 0.27f)
                        : new Color(0.56f * shade + n, 0.53f * shade + n, 0.47f * shade + n);
                    pixels[y * size + x] = c;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "paving_tex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            Textures["paving_tex"] = texture;
            return texture;
        }

        private static Texture2D GrassTexture()
        {
            if (Textures.TryGetValue("grass_tex", out Texture2D cached)) return cached;
            const int size = 256;
            var rng = new System.Random(313);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)rng.NextDouble() * 0.12f - 0.06f;
                    float patch = Mathf.PerlinNoise(x * 0.035f, y * 0.035f);
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(0.22f + n + patch * 0.08f),
                        Mathf.Clamp01(0.30f + n + patch * 0.11f),
                        Mathf.Clamp01(0.16f + n + patch * 0.04f), 1f);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "grass_tex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            Textures["grass_tex"] = texture;
            return texture;
        }

        private static Texture2D CamoTexture(Team team)
        {
            string key = "camo_" + team;
            if (Textures.TryGetValue(key, out Texture2D cached)) return cached;
            const int size = 128;
            var rng = new System.Random(team == Team.Blue ? 411 : 733);
            var pixels = new Color[size * size];
            Color a = team == Team.Blue ? new Color(0.44f, 0.49f, 0.54f) : new Color(0.56f, 0.48f, 0.39f);
            Color b = team == Team.Blue ? new Color(0.54f, 0.60f, 0.65f) : new Color(0.66f, 0.58f, 0.47f);
            Color c = new Color(0.33f, 0.36f, 0.35f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float p = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                    float q = Mathf.PerlinNoise(x * 0.23f + 40f, y * 0.23f + 40f);
                    Color col = p < 0.42f ? a : p < 0.7f ? b : c;
                    if (q > 0.72f) col = Color.Lerp(col, c, 0.55f);
                    pixels[y * size + x] = col;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = key,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 2
            };
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            Textures[key] = texture;
            return texture;
        }

        private static Texture2D NormalFromLuminance(Texture2D source, float strength)
        {
            string key = source.name + "_n";
            if (Textures.TryGetValue(key, out Texture2D cached)) return cached;
            int w = source.width;
            int h = source.height;
            Color[] src = source.GetPixels();
            var normal = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float left = Lum(src[y * w + Mathf.Max(0, x - 1)]);
                    float right = Lum(src[y * w + Mathf.Min(w - 1, x + 1)]);
                    float down = Lum(src[Mathf.Max(0, y - 1) * w + x]);
                    float up = Lum(src[Mathf.Min(h - 1, y + 1) * w + x]);
                    var n = new Vector3((left - right) * strength, (down - up) * strength, 1f).normalized;
                    normal[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = key,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            texture.SetPixels(normal);
            texture.Apply(true, false);
            Textures[key] = texture;
            return texture;
        }

        private static float Lum(Color c) => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

        private static void FillRect(Color[] pixels, int size, int x, int y, int w, int h, Color color)
        {
            int x0 = Mathf.Clamp(x, 0, size);
            int y0 = Mathf.Clamp(y, 0, size);
            int x1 = Mathf.Clamp(x + w, 0, size);
            int y1 = Mathf.Clamp(y + h, 0, size);
            for (int py = y0; py < y1; py++)
            {
                for (int px = x0; px < x1; px++)
                {
                    pixels[py * size + px] = color;
                }
            }
        }

        private static void AddCracks(Texture2D texture, Color color, int count)
        {
            var rng = new System.Random(55);
            Color[] pixels = texture.GetPixels();
            int w = texture.width;
            int h = texture.height;
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(0, w);
                int y = rng.Next(0, h);
                int len = rng.Next(8, 40);
                for (int k = 0; k < len; k++)
                {
                    int px = Mathf.Clamp(x + k, 0, w - 1);
                    int py = Mathf.Clamp(y + (int)(Mathf.Sin(k * 0.35f) * 4f), 0, h - 1);
                    pixels[py * w + px] = color;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
        }

        private static void AddGrid(Texture2D texture, Color color, int step)
        {
            Color[] pixels = texture.GetPixels();
            int w = texture.width;
            int h = texture.height;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x % step < 1 || y % step < 1)
                    {
                        pixels[y * w + x] = color;
                    }
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
        }
    }
}
