using System.Collections.Generic;
using Rubezh.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rubezh.Unity
{
    /// <summary>
    /// Центр Харькова: настоящая геометрия Майдана Свободи из модели,
    /// блокпост у точки захвата, зимний свет и постобработка.
    /// </summary>
    public sealed class KharkivEnvironment
    {
        private BattleSimulation _simulation;
        private Transform _root;
        private Material _sandbag;
        private Material _concrete;
        private Material _marking;

        public void Build(BattleSimulation simulation, Transform root)
        {
            _simulation = simulation;
            _root = root;
            _sandbag = ProceduralMaterials.Sandbag();
            _concrete = ProceduralMaterials.Concrete();
            _marking = ProceduralMaterials.Unlit(new Color(0.72f, 0.70f, 0.60f, 0.9f));

            KharkivCity.Load(root);
            // Держпром и корпуса университета — отдельная модель от другой команды.
            if (KarazinEnsemble.Load(root) == null)
            {
                BuildForecourt();
            }

            BuildCheckpoint();
            KharkivTrees.Build(root);
            var weather = new GameObject("Погода").AddComponent<Weather>();
            weather.Build(root);
            SetupAtmosphere();
        }

        /// <summary>Мягкий зимний градиент неба куполом: без бандинга и без насыщенной синевы.</summary>
        private void BuildSkyDome(Light sun)
        {
            // Шейдер лежит в Resources, иначе билдер его вырезает как неиспользуемый.
            Shader shader = Resources.Load<Shader>("SkyGradient");
            if (shader == null)
            {
                shader = Shader.Find("Rubezh/SkyGradient");
            }

            if (shader == null)
            {
                Debug.LogWarning("SkyGradient shader not found, keeping default skybox");
                return;
            }

            RenderSettings.skybox = null;
            var material = new Material(shader) { name = "Kharkiv winter sky" };
            material.SetColor("_Horizon", new Color(0.82f, 0.86f, 0.91f));
            material.SetColor("_Zenith", new Color(0.36f, 0.49f, 0.66f));
            material.SetColor("_SunColor", new Color(1f, 0.95f, 0.86f));
            Vector3 forward = sun.transform.forward;
            material.SetVector("_SunDir", new Vector4(-forward.x, -forward.y, -forward.z, 0f));

            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Небо";
            dome.transform.SetParent(_root, false);
            dome.transform.position = new Vector3(300f, 0f, 500f);
            dome.transform.localScale = Vector3.one * 2400f;
            Object.Destroy(dome.GetComponent<Collider>());
            var renderer = dome.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        /// <summary>Продолжение брусчатки от площади к Держпрому: в модели этот участок был снежным полем.</summary>
        private void BuildForecourt()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Брусчатка перед Держпромом";
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(300f, 0.155f, 735f);
            go.transform.localScale = new Vector3(150f, 0.05f, 230f);
            Object.Destroy(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = CityMaterials.Get("walk");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        /// <summary>Блокпост в центре площади: мешки и бетонные блоки вокруг точки захвата.</summary>
        private void BuildCheckpoint()
        {
            Vec2 center = _simulation != null ? _simulation.Capture.Position : KharkivScene.CapturePoint;
            float[] angles = { 30f, 120f, 210f, 300f };
            for (int i = 0; i < angles.Length; i++)
            {
                float t = angles[i] * Mathf.Deg2Rad;
                var position = new Vector3(center.X + Mathf.Sin(t) * 20f, 0f, center.Y + Mathf.Cos(t) * 20f);
                CreateSandbagWall(position, 16f, -angles[i]);
            }

            float[] blockAngles = { 75f, 255f };
            for (int i = 0; i < blockAngles.Length; i++)
            {
                float t = blockAngles[i] * Mathf.Deg2Rad;
                var position = new Vector3(center.X + Mathf.Sin(t) * 28f, 0f, center.Y + Mathf.Cos(t) * 28f);
                CreateBox("Бетонный блок", position + Vector3.up * 0.6f, new Vector3(6f, 1.2f, 2.4f),
                    _concrete, Quaternion.Euler(0f, -blockAngles[i], 0f));
            }
        }

        private void CreateSandbagWall(Vector3 center, float length, float yaw)
        {
            int bags = Mathf.Max(4, Mathf.RoundToInt(length / 0.8f));
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            var vertices = new List<Vector3>(bags * 3 * 24);
            var normals = new List<Vector3>(bags * 3 * 24);
            var triangles = new List<int>(bags * 3 * 36);
            for (int row = 0; row < 3; row++)
            {
                int rowBags = bags - row;
                for (int i = 0; i < rowBags; i++)
                {
                    float t = (i + 0.5f) / rowBags - 0.5f;
                    Vector3 offset = rotation * new Vector3(t * length, 0.19f + row * 0.33f, 0f);
                    var size = new Vector3(length / rowBags * 1.02f, 0.32f, 0.55f);
                    AddBox(vertices, normals, triangles, center + offset, size,
                        rotation * Quaternion.Euler(0f, (i % 3 - 1) * 2f, 0f));
                }
            }

            var mesh = new Mesh { name = "Sandbag wall" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Мешки с песком");
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _sandbag;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        private static void AddBox(List<Vector3> vertices, List<Vector3> normals, List<int> triangles,
            Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3[] corners =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z),
                new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z),
                new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z),
                new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z)
            };
            int[] faces = { 0, 1, 2, 3, 5, 4, 7, 6, 4, 0, 3, 7, 1, 5, 6, 2, 3, 2, 6, 7, 4, 5, 1, 0 };
            Vector3[] faceNormals =
            {
                Vector3.back, Vector3.forward, Vector3.left, Vector3.right, Vector3.up, Vector3.down
            };
            int start = vertices.Count;
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = rotation * faceNormals[f];
                for (int v = 0; v < 4; v++)
                {
                    vertices.Add(center + rotation * corners[faces[f * 4 + v]]);
                    normals.Add(n);
                }

                int b = start + f * 4;
                triangles.Add(b); triangles.Add(b + 1); triangles.Add(b + 2);
                triangles.Add(b); triangles.Add(b + 2); triangles.Add(b + 3);
            }
        }

        private void SetupAtmosphere()
        {
            Light sun = null;
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional && sun == null)
                {
                    sun = lights[i];
                }
                else if (lights[i].type == LightType.Directional)
                {
                    lights[i].enabled = false;
                }
            }

            if (sun == null)
            {
                var sunObject = new GameObject("Sun");
                sun = sunObject.AddComponent<Light>();
                sun.type = LightType.Directional;
            }

            // Низкое зимнее солнце: длинные тени, тёплый свет, холодная дымка.
            sun.transform.rotation = Quaternion.Euler(26f, 24f, 0f);
            sun.color = new Color(1f, 0.96f, 0.90f);
            sun.intensity = 2.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.06f;
            sun.shadowNearPlane = 0.5f;
            RenderSettings.sun = sun;

            var fillObject = new GameObject("Небо — холодный отблеск");
            fillObject.transform.SetParent(_root, false);
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(52f, 151f, 0f);
            fill.color = new Color(0.55f, 0.66f, 0.82f);
            fill.intensity = 0.38f;
            fill.shadows = LightShadows.None;

            // Отблеск снега с южной (камерной) стороны: без него вертикальные
            // поверхности, отвернутые от солнца и fill, уходят в чистый чёрный —
            // RenderSettings ambient в этом URP-проекте фактически не работает.
            var bounceObject = new GameObject("Снег — отблеск снизу");
            bounceObject.transform.SetParent(_root, false);
            var bounce = bounceObject.AddComponent<Light>();
            bounce.type = LightType.Directional;
            bounce.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
            bounce.color = new Color(0.72f, 0.78f, 0.88f);
            bounce.intensity = 0.35f;
            bounce.shadows = LightShadows.None;

            // Плоский ambient: Trilight в URP не даёт света на вертикальные
            // поверхности (стволы и столбы уходили в чистый чёрный).
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.60f, 0.66f, 0.76f);
            RenderSettings.ambientIntensity = 1.25f;
            // Без этого runtime-смена ambient не применяется — URP остаётся
            // на «запечённом» с билда чёрном окружении.
            DynamicGI.UpdateEnvironment();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0009f;
            RenderSettings.fogColor = new Color(0.80f, 0.85f, 0.90f);

            BuildSkyDome(sun);

            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.defaultReflectionResolution = 128;
            RenderSettings.reflectionIntensity = 1f;

            QualitySettings.shadowDistance = 700f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
            QualitySettings.antiAliasing = 4;

            var volumeObject = new GameObject("Постобработка");
            volumeObject.transform.SetParent(_root, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;

            var tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.16f);
            bloom.scatter.Override(0.62f);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0f);
            color.contrast.Override(6f);
            color.saturation.Override(0f);
            var white = profile.Add<WhiteBalance>();
            white.temperature.Override(0f);
            white.tint.Override(0f);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.15f);
            vignette.smoothness.Override(0.45f);
            var grain = profile.Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.04f);
            grain.response.Override(0.8f);
            var shadows = profile.Add<ShadowsMidtonesHighlights>();
            shadows.shadows.Override(new Vector4(0.90f, 0.96f, 1.08f, 0f));
            shadows.highlights.Override(new Vector4(1.05f, 1.01f, 0.93f, 0f));

            Camera camera = Camera.main;
            if (camera != null)
            {
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.None;
                camera.allowHDR = true;
                camera.farClipPlane = 3000f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.80f, 0.85f, 0.90f);
            }
        }

        private GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_root, false);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }
    }
}
