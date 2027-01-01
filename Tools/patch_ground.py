import io

def patch(path, pairs):
    s = open(path, 'rb').read().decode('utf-8').replace('\r\n', '\n')
    for old, new in pairs:
        if old not in s:
            raise SystemExit('ANCHOR MISSING in %s: %r' % (path, old[:70]))
        s = s.replace(old, new, 1)
    open(path, 'wb').write(s.replace('\n', '\r\n').encode('utf-8'))
    print('patched', path)

# Ground(): убираем низкочастотные пятна, из-за которых тайл 14 м читался шахматкой
patch('Rubezh/Assets/_Game/Scripts/Unity/KharkivCity.cs', [
("""                    float v = Mathf.Lerp(0.70f, 0.84f, large) * Mathf.Lerp(0.96f, 1.04f, patches) + grain;
                    float snow = Mathf.PerlinNoise(x * 0.011f + 31f, y * 0.011f + 17f);
                    Color c = new Color(v * 0.98f, v * 0.99f, v * 1.0f, patches);
                    if (snow > 0.42f)
                    {
                        c = Color.Lerp(c, new Color(0.88f, 0.91f, 0.95f), Mathf.Clamp01((snow - 0.42f) * 1.8f));
                    }""",
"""                    float v = Mathf.Lerp(0.76f, 0.82f, large) * Mathf.Lerp(0.99f, 1.01f, patches) + grain;
                    float snow = Mathf.PerlinNoise(x * 0.011f + 31f, y * 0.011f + 17f);
                    Color c = new Color(v * 0.98f, v * 0.99f, v * 1.0f, patches);
                    if (snow > 0.55f)
                    {
                        c = Color.Lerp(c, new Color(0.86f, 0.89f, 0.93f), Mathf.Clamp01((snow - 0.55f) * 1.2f));
                    }"""),
])
print('ALL OK')
