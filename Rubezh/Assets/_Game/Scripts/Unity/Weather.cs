using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>Лёгкий снег и позёмка: держится вокруг камеры и не влияет на бой.</summary>
    public sealed class Weather : MonoBehaviour
    {
        private ParticleSystem _snow;
        private Transform _camera;
        private float _nextFollow;

        public void Build(Transform parent)
        {
            transform.SetParent(parent, false);
            _camera = Camera.main != null ? Camera.main.transform : null;

            var go = new GameObject("Снег");
            go.transform.SetParent(transform, false);
            _snow = go.AddComponent<ParticleSystem>();
            var main = _snow.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
            main.startColor = new Color(0.92f, 0.95f, 1f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4000;
            main.gravityModifier = 0.02f;

            var emission = _snow.emission;
            emission.rateOverTime = 70f;

            var shape = _snow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(70f, 28f, 70f);

            var velocity = _snow.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.8f, -0.2f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.6f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.2f);

            var noise = _snow.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.15f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = SnowMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = 2f;
            _snow.Play();
        }

        private void Update()
        {
            if (_snow == null)
            {
                return;
            }

            if (_camera == null)
            {
                Camera camera = Camera.main;
                _camera = camera != null ? camera.transform : null;
                if (_camera == null) return;
            }

            if (Time.time < _nextFollow)
            {
                return;
            }

            _nextFollow = Time.time + 0.25f;
            Vector3 forward = _camera.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
            _snow.transform.position = _camera.position + forward * 34f + Vector3.up * 4f;
        }

        private static Material SnowMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var material = new Material(shader) { name = "Снежинки" };
            material.mainTexture = Snowflake();
            if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(0.95f, 0.97f, 1f, 0.75f));
            material.renderQueue = 3100;
            return material;
        }

        private static Texture2D Snowflake()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Снежинка",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
