import io

def patch(path, pairs):
    s = open(path, 'rb').read().decode('utf-8').replace('\r\n', '\n')
    for old, new in pairs:
        if old not in s:
            raise SystemExit('ANCHOR MISSING in %s: %r' % (path, old[:70]))
        s = s.replace(old, new, 1)
    open(path, 'wb').write(s.replace('\n', '\r\n').encode('utf-8'))
    print('patched', path)

patch('Rubezh/Assets/_Game/Scripts/Unity/KharkivCity.cs', [
("""                case "trunk":
                    return LitFlat(Flat(new Color(0.19f, 0.14f, 0.10f)), 0.05f, 0f);""",
"""                case "trunk":
                    return LitFlat(Flat(new Color(0.32f, 0.25f, 0.19f)), 0.05f, 0f);"""),
("""                case "foliage":
                    return LitFlat(Flat(new Color(0.22f, 0.32f, 0.19f)), 0.05f, 0f);""",
"""                case "foliage":
                    // Хвоя деревьев карты: текстура + подсветка, иначе чёрные силуэты.
                    Material foliage = LitTex(Tex("pine"), 0.08f, 0f);
                    foliage.SetColor("_BaseColor", new Color(2.4f, 2.8f, 2.4f));
                    return foliage;"""),
])
print('ALL OK')
