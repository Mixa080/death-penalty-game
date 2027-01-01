"""Packs the ensemble's solid footprint into a handful of oriented SceneBoxes.

Reads MapData/karazin_cells.json (2.5 m height grid produced by Tools/karazin2mesh.py),
aggregates it to 5 m, greedily covers the footprint with rectangles and merges the
neighbours so the collision set stays small while matching the real outline.
"""
import json

SRC = r'D:/WAR/MapData/karazin_cells.json'
DST = r'D:/WAR/MapData/karazin_boxes.json'

MIN_H = 10.0       # ниже — ступени, ограды, фонари: в коллизии не нужны
AGG = 2            # склеиваем клетки 2.5 -> 5 м, иначе остаётся куча огрызков
MIN_AREA = 25.0    # м^2
COVER = 0.90       # мелочь по краям не превращаем в отдельные коробки

NAMES = {
    'Derzhprom_Svobody_5': 'Держпром',
    'Karazin_Main_Svobody_4': 'Университет Каразина',
    'Karazin_North_Svobody_6': 'Университет Каразина',
}

d = json.load(open(SRC))
cell = d['cell']
x0 = d['x0']
y0 = d['y0']

groups = {}
for ix, iz, h, g in d['cells']:
    if h < MIN_H:
        continue
    key = (ix // AGG, iz // AGG)
    slot = groups.setdefault(g, {})
    slot[key] = max(slot.get(key, 0.0), h)

step = cell * AGG


def largest_rectangle(mask):
    width = len(mask[0])
    height = len(mask)
    best = (0, 0, 0, 0, 0)
    heights = [0] * width
    for j in range(height):
        for i in range(width):
            heights[i] = heights[i] + 1 if mask[j][i] else 0
        stack = []
        for i in range(width + 1):
            cur = heights[i] if i < width else 0
            start = i
            while stack and stack[-1][1] >= cur:
                s, h = stack.pop()
                area = h * (i - s)
                if area > best[0]:
                    best = (area, s, j - h + 1, i - 1, j)
                start = s
            stack.append((start, cur))
    return best


boxes = []
for name, cells in groups.items():
    xs = sorted({k[0] for k in cells})
    ys = sorted({k[1] for k in cells})
    xr = {v: i for i, v in enumerate(xs)}
    yr = {v: i for i, v in enumerate(ys)}
    mask = [[False] * len(xs) for _ in range(len(ys))]
    height = [[0.0] * len(xs) for _ in range(len(ys))]
    for (ix, iz), h in cells.items():
        mask[yr[iz]][xr[ix]] = True
        height[yr[iz]][xr[ix]] = h

    total = sum(1 for row in mask for v in row if v)
    remaining = total
    made = []
    while remaining and remaining > total * (1.0 - COVER):
        area, i0, j0, i1, j1 = largest_rectangle(mask)
        if area * step * step < MIN_AREA:
            break
        top = 0.0
        for j in range(j0, j1 + 1):
            for i in range(i0, i1 + 1):
                if mask[j][i]:
                    top = max(top, height[j][i])
                    mask[j][i] = False
                    remaining -= 1
        made.append(dict(
            x=x0 + (xs[i0] + xs[i1] + 1) * 0.5 * step,
            y=y0 + (ys[j0] + ys[j1] + 1) * 0.5 * step,
            w=(xs[i1] - xs[i0] + 1) * step,
            d=(ys[j1] - ys[j0] + 1) * step,
            a=0.0,
            h=round(top, 1),
            n=NAMES[name],
        ))
    boxes.extend(made)
    print('%-24s cells=%4d boxes=%2d coverage=%.0f%%' % (
        name, total, len(made), 100.0 * (total - remaining) / max(1, total)))

json.dump({'boxes': boxes}, open(DST, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('boxes', len(boxes), '->', DST)
for b in sorted(boxes, key=lambda b: (b['n'], b['x'])):
    print('  %-22s sim x=%7.1f y=%7.1f w=%5.1f d=%5.1f h=%5.1f' % (
        b['n'], b['x'] + 300, b['y'] + 780, b['w'], b['d'], b['h']))
