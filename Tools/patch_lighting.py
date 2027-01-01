import io, sys

def patch(path, pairs):
    s = open(path, 'rb').read().decode('utf-8').replace('\r\n', '\n')
    for old, new in pairs:
        if old not in s:
            raise SystemExit('ANCHOR MISSING in %s: %r' % (path, old[:70]))
        s = s.replace(old, new, 1)
    open(path, 'wb').write(s.replace('\n', '\r\n').encode('utf-8'))
    print('patched', path)

ENV = 'Rubezh/Assets/_Game/Scripts/Unity/KharkivEnvironment.cs'
CITY = 'Rubezh/Assets/_Game/Scripts/Unity/KharkivCity.cs'

patch(ENV, [
("""            sun.transform.rotation = Quaternion.Euler(24f, 22f, 0f);
            sun.color = new Color(1f, 0.94f, 0.86f);
            sun.intensity = 2.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.45f;
            sun.shadowNearPlane = 0.2f;""",
"""            sun.transform.rotation = Quaternion.Euler(26f, 24f, 0f);
            sun.color = new Color(1f, 0.96f, 0.90f);
            sun.intensity = 2.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.06f;
            sun.shadowNearPlane = 0.5f;"""),
("""            fill.color = new Color(0.48f, 0.60f, 0.78f);
            fill.intensity = 0.95f;""",
"""            fill.color = new Color(0.55f, 0.66f, 0.82f);
            fill.intensity = 0.38f;"""),
("""            RenderSettings.ambientSkyColor = new Color(0.42f, 0.50f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.39f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.15f, 0.14f, 0.13f);
            RenderSettings.ambientIntensity = 1.1f;""",
"""            RenderSettings.ambientSkyColor = new Color(0.56f, 0.63f, 0.73f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.53f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.50f, 0.53f, 0.58f);
            RenderSettings.ambientIntensity = 0.85f;"""),
("""            RenderSettings.fogDensity = 0.0012f;
            RenderSettings.fogColor = new Color(0.72f, 0.77f, 0.82f);""",
"""            RenderSettings.fogDensity = 0.0009f;
            RenderSettings.fogColor = new Color(0.80f, 0.85f, 0.90f);"""),
("""            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader) { name = "Kharkiv winter sky" };
                sky.SetFloat("_AtmosphereThickness", 0.62f);
                sky.SetColor("_SkyTint", new Color(0.50f, 0.60f, 0.72f));
                sky.SetColor("_GroundColor", new Color(0.70f, 0.75f, 0.80f));
                sky.SetFloat("_Exposure", 1.15f);
                sky.SetFloat("_SunSize", 0.05f);
                sky.SetFloat("_SunSizeConvergence", 5f);
                RenderSettings.skybox = sky;
            }""",
"""            BuildSkyDome(sun);"""),
("""            QualitySettings.shadowDistance = 300f;""",
"""            QualitySettings.shadowDistance = 700f;"""),
("""            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.3f);""",
"""            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.16f);"""),
("""            color.postExposure.Override(0.1f);
            color.contrast.Override(16f);
            color.saturation.Override(3f);""",
"""            color.postExposure.Override(0f);
            color.contrast.Override(6f);
            color.saturation.Override(0f);"""),
("""            white.temperature.Override(4f);
            white.tint.Override(-2f);""",
"""            white.temperature.Override(0f);
            white.tint.Override(0f);"""),
("""            vignette.intensity.Override(0.3f);""",
"""            vignette.intensity.Override(0.15f);"""),
("""            grain.intensity.Override(0.12f);""",
"""            grain.intensity.Override(0.04f);"""),
("""                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;""",
"""                data.antialiasing = AntialiasingMode.None;"""),
("""                camera.farClipPlane = 1400f;
                camera.clearFlags = CameraClearFlags.Skybox;""",
"""                camera.farClipPlane = 3000f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.80f, 0.85f, 0.90f);"""),
("""        /// <summary>Продолжение брусчатки от площади к Держпрому: в модели этот участок был снежным полем.</summary>""",
"""        /// <summary>Мягкий зимний градиент неба куполом: без бандинга и без насыщенной синевы.</summary>
        private void BuildSkyDome(Light sun)
        {
            Shader shader = Shader.Find("Rubezh/SkyGradient");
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

        /// <summary>Продолжение брусчатки от площади к Держпрому: в модели этот участок был снежным полем.</summary>"""),
])

patch(CITY, [
("""                case "snow":
                    return LitTex(Tex("snow"), 0.18f, 0f, Tex("snow_n"), 6f);
                case "ground":
                    return LitTex(Tex("ground"), 0.12f, 0f, Tex("ground_n"), 38f);
                case "road":
                    return LitTex(Tex("asphalt"), 0.3f, 0f, Tex("asphalt_n"), 8f);
                case "walk":
                    return LitTex(Tex("paving"), 0.2f, 0f, Tex("paving_n"), 9f);""",
"""                case "snow":
                    return LitTex(Tex("snow"), 0.18f, 0f, Tex("snow_n"), 9f);
                case "ground":
                    return LitTex(Tex("ground"), 0.12f, 0f, Tex("ground_n"), 14f);
                case "road":
                    return LitTex(Tex("asphalt"), 0.3f, 0f, Tex("asphalt_n"), 12f);
                case "walk":
                    return LitTex(Tex("paving"), 0.2f, 0f, Tex("paving_n"), 6f);"""),
("""                case "roof":
                    return LitTex(Tex("roof"), 0.16f, 0.05f, Tex("roof_n"), 5f);""",
"""                case "roof":
                    return LitTex(Tex("roof"), 0.16f, 0.05f, Tex("roof_n"), 8f);"""),
("""                case "dark":
                    return LitFlat(Flat(new Color(0.09f, 0.095f, 0.09f)), 0.3f, 0.2f);""",
"""                case "dark":
                    return LitFlat(Flat(new Color(0.17f, 0.18f, 0.17f)), 0.3f, 0.05f);"""),
("""                case "olive":
                    return LitFlat(Flat(new Color(0.26f, 0.29f, 0.16f)), 0.22f, 0.05f);""",
"""                case "olive":
                    return LitFlat(Flat(new Color(0.30f, 0.34f, 0.20f)), 0.22f, 0.02f);"""),
])
print('ALL OK')
