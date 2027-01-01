using System.Collections.Generic;
using UnityEngine;

namespace Rubezh.Unity
{
    /// <summary>Трассеры, вспышки и кровь. Пул линий, чтобы бой не аллоцировал каждый выстрел.</summary>
    public sealed class CombatFx : MonoBehaviour
    {
        private sealed class TracerLine
        {
            public LineRenderer Line;
            public float Life;
        }

        private readonly List<TracerLine> _tracers = new List<TracerLine>(64);
        private readonly List<GameObject> _temporary = new List<GameObject>(32);
        private Material _tracerMaterial;
        private Transform _root;

        private void Awake()
        {
            _root = new GameObject("Combat FX").transform;
            _root.SetParent(transform, false);
            _tracerMaterial = ProceduralMaterials.Unlit(new Color(1f, 0.72f, 0.26f, 0.85f));
        }

        public void Tracer(Vector3 from, Vector3 to, Color color)
        {
            TracerLine tracer = null;
            for (int i = 0; i < _tracers.Count; i++)
            {
                if (_tracers[i].Life <= 0f)
                {
                    tracer = _tracers[i];
                    break;
                }
            }

            if (tracer == null)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(_root, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.widthMultiplier = 0.07f;
                line.numCapVertices = 2;
                line.material = _tracerMaterial;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                tracer = new TracerLine { Line = line };
                _tracers.Add(tracer);
            }

            tracer.Line.gameObject.SetActive(true);
            tracer.Line.SetPosition(0, from);
            tracer.Line.SetPosition(1, to);
            tracer.Line.startColor = color;
            tracer.Line.endColor = new Color(color.r, color.g, color.b, 0.15f);
            tracer.Life = 0.075f;
        }

        public void Explosion(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Explosion";
            go.transform.SetParent(_root, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 1.2f;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = ProceduralMaterials.Unlit(new Color(1f, 0.48f, 0.10f, 0.75f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _temporary.Add(go);

            var lightObject = new GameObject("Explosion light");
            lightObject.transform.SetParent(_root, false);
            lightObject.transform.position = position + Vector3.up * 1.5f;
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 18f;
            light.intensity = 5f;
            light.color = new Color(1f, 0.55f, 0.2f);
            light.shadows = LightShadows.None;
            _temporary.Add(lightObject);
        }

        public void Blood(Vector3 position)
        {
            for (int i = 0; i < 3; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Blood";
                go.transform.SetParent(_root, false);
                go.transform.position = position + Random.insideUnitSphere * 0.25f;
                go.transform.localScale = Vector3.one * Random.Range(0.08f, 0.18f);
                var collider = go.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                go.GetComponent<Renderer>().sharedMaterial = ProceduralMaterials.Unlit(new Color(0.45f, 0.04f, 0.03f, 0.9f));
                _temporary.Add(go);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _tracers.Count; i++)
            {
                TracerLine tracer = _tracers[i];
                if (tracer.Life <= 0f) continue;
                tracer.Life -= dt;
                if (tracer.Life <= 0f)
                {
                    tracer.Line.gameObject.SetActive(false);
                }
                else
                {
                    Color c = tracer.Line.startColor;
                    c.a = Mathf.Clamp01(tracer.Life / 0.075f) * 0.85f;
                    tracer.Line.startColor = c;
                }
            }

            for (int i = _temporary.Count - 1; i >= 0; i--)
            {
                GameObject go = _temporary[i];
                if (go == null)
                {
                    _temporary.RemoveAt(i);
                    continue;
                }

                float scale = go.transform.localScale.x + dt * 16f;
                go.transform.localScale = Vector3.one * scale;
                var light = go.GetComponent<Light>();
                if (light != null)
                {
                    light.intensity -= dt * 25f;
                }

                if (scale > 7f || light != null && light.intensity <= 0f)
                {
                    Destroy(go);
                    _temporary.RemoveAt(i);
                }
            }
        }
    }
}
