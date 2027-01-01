import json, math, os

d = json.load(open(r'D:\WAR\MapData\kharkiv_boxes.json', encoding='utf-8'))
X0, X1 = -300.0, 300.0
Y0, Y1 = -780.0, 230.0
OX, OY = -X0, -Y0
W, H = X1 - X0, Y1 - Y0

NAME = {
    'wall': 'Держпром', 'wall2': 'Держпром', 'trim': 'Держпром',
    'uni': 'Университет', 'coop': 'Дом кооперации', 'hotel': 'Гостиница «Харьков»',
    'oda': 'Обладминистрация', 'acad': 'Военная академия', 'palace': 'Дворец детей',
    'h1': 'Жилой дом', 'h2': 'Жилой дом', 'red': 'Кирпичный дом', 'stone': 'Постамент',
}

def obb_corners(b):
    c, s = math.cos(b['a']), math.sin(b['a'])
    hw, hd = b['w'] * 0.5, b['d'] * 0.5
    pts = []
    for lx, ly in ((-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd)):
        pts.append((b['x'] + lx * c - ly * s, b['y'] + lx * s + ly * c))
    return pts


def clip(poly, a, b):
    """Sutherland–Hodgman: оставляем часть полигона слева от ребра a->b."""
    if not poly:
        return []
    out = []
    ex, ey = b[0] - a[0], b[1] - a[1]
    def side(p):
        return ex * (p[1] - a[1]) - ey * (p[0] - a[0])
    for i in range(len(poly)):
        cur = poly[i]
        nxt = poly[(i + 1) % len(poly)]
        sc, sn = side(cur), side(nxt)
        if sc >= 0:
            out.append(cur)
        if (sc >= 0) != (sn >= 0):
            t = sc / (sc - sn)
            out.append((cur[0] + (nxt[0] - cur[0]) * t, cur[1] + (nxt[1] - cur[1]) * t))
    return out


def poly_area(poly):
    a = 0.0
    for i in range(len(poly)):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % len(poly)]
        a += x1 * y2 - x2 * y1
    return abs(a) * 0.5


def overlap_share(a, b):
    poly = obb_corners(a)
    corners_b = obb_corners(b)
    for i in range(4):
        a1 = corners_b[i]
        a2 = corners_b[(i + 1) % 4]
        poly = clip(poly, a1, a2)
        if not poly:
            return 0.0
    return poly_area(poly) / max(1e-6, a['w'] * a['d'])


# Новый ансамбль: свои коробки вместо старых коробок Держпрома и университета.
try:
    kz = json.load(open(os.path.join(os.path.dirname(__file__), '..', 'MapData', 'karazin_boxes.json'), encoding='utf-8'))['boxes']
except (OSError, ValueError):
    kz = []
ens = [dict(x=b['x'] + OX, y=b['y'] + OY, w=b['w'], d=b['d'], a=b['a'], h=b['h'],
            n=b['n'], sight=True, cover=1) for b in kz]

boxes = []
replaced = 0
for o in d['all']:
    if not (X0 - 20 < o['x'] < X1 + 20 and Y0 - 20 < o['y'] < Y1 + 20):
        continue
    box = dict(x=o['x'] + OX, y=o['y'] + OY, w=o['w'], d=o['d'], a=o['a'], h=o['h'],
               n=NAME.get(o['m'], 'Здание'), sight=True, cover=1)
    if any(overlap_share(box, e) > 0.2 for e in ens):
        replaced += 1
        continue
    # остатки старой коробки Держпрома, попавшие в проёмы новой геометрии
    if ens and box['h'] > 20.0:
        bx0 = min(e['x'] - e['w'] * 0.5 for e in ens)
        bx1 = max(e['x'] + e['w'] * 0.5 for e in ens)
        by0 = min(e['y'] - e['d'] * 0.5 for e in ens)
        by1 = max(e['y'] + e['d'] * 0.5 for e in ens)
        if bx0 < box['x'] < bx1 and by0 < box['y'] < by1:
            replaced += 1
            continue
    boxes.append(box)
boxes.extend(ens)
print('replaced old boxes:', replaced, 'ensemble boxes:', len(ens))

def add(x, y, w, dd, a, h, n, sight, cover):
    boxes.append(dict(x=x + OX, y=y + OY, w=w, d=dd, a=a, h=h, n=n, sight=sight, cover=cover))

def pol(r, t):
    return r * math.sin(math.radians(t)), r * math.cos(math.radians(t))

# мешки с песком у Держпрома (низкое укрытие)
for t in (-20, 20, -27, 27):
    x, y = pol(102, t)
    add(x, y, 14.4, 1.3, -math.radians(t), 0.95, 'Мешки с песком', False, 0)
# БТР-ы на площади — подвижное укрытие, здесь статичные
for t in (12, 19, 26):
    x, y = pol(83, t)
    add(x, y, 7.6, 3.4, -math.radians(t), 2.3, 'БТР', True, 1)
# грузовики
for t in (-52, -44, -8, 38):
    x, y = pol(93, t)
    add(x, y, 6.4, 3.0, -math.radians(t), 2.6, 'Грузовик', True, 1)
# блокпост в центре площади (точка захвата)
for t in (30, 120, 210, 300):
    x, y = pol(20, t)[0], pol(20, t)[1]
    add(x, y - 305, 16.0, 1.3, -math.radians(t), 0.95, 'Мешки с песком', False, 0)
for t in (75, 255):
    x, y = pol(28, t)[0], pol(28, t)[1]
    add(x, y - 305, 6.0, 2.4, -math.radians(t), 1.2, 'Бетонный блок', True, 0)
add(25, -345, 7.6, 3.4, 0.5, 2.3, 'БТР', True, 1)

# постаменты/памятники
add(-105, -290, 8.4, 8.4, 0, 12.5, 'Памятник Шевченко', True, 1)
add(104, -150, 6.4, 6.4, 0, 15.0, 'Памятник Каразину', True, 1)

lines = []
for b in boxes:
    lines.append('            new SceneBox({x:.2f}f, {y:.2f}f, {w:.2f}f, {d:.2f}f, {a:.5f}f, {h:.2f}f, {s}, {c}, "{n}"),'.format(
        x=b['x'], y=b['y'], w=b['w'], d=b['d'], a=b['a'], h=b['h'], s='true' if b['sight'] else 'false',
        c=b['cover'], n=b['n']))

cs = '''using System;

namespace Rubezh.Sim
{
    public struct SceneBox
    {
        public float X, Y, W, D, A, H;
        public bool Sight;
        public byte Cover;
        public string Name;

        public SceneBox(float x, float y, float w, float d, float a, float h, bool sight, byte cover, string name)
        {
            X = x; Y = y; W = w; D = d; A = a; H = h; Sight = sight; Cover = cover; Name = name;
        }
    }

    /// <summary>
    /// Центр Харькова в метрах: Майдан Свободи, Держпром, университет, гостиница, ОГА.
    /// Держпром и корпуса Каразина описаны коробками из Tools/ensemble_boxes.py —
    /// они считаны с той же модели (karazin_ensemble.glb), что и видимая геометрия,
    /// поэтому укрытия и лучи зрения совпадают с тем, что на экране.
    /// </summary>
    public static class KharkivScene
    {
        public const float OffsetX = %.1ff;
        public const float OffsetY = %.1ff;
        public const float Width = %.1ff;
        public const float Height = %.1ff;

        public static readonly Vec2 BlueSpawn = new Vec2(355f, 650f);
        public static readonly Vec2 RedSpawn = new Vec2(300f, 290f);
        public static readonly Vec2 CapturePoint = new Vec2(300f, 475f);
        public const float CaptureRadius = 15f;

        public static readonly SceneBox[] Boxes =
        {
%s
        };
    }
}
''' % (OX, OY, W, H, '\n'.join(lines))

open(r'D:\WAR\Assets\_Game\Scripts\Simulation\KharkivScene.cs', 'w', encoding='utf-8-sig').write(cs)
print('boxes', len(boxes), 'map', W, H, 'file bytes', len(cs))
