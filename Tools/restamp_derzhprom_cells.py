"""Re-stamps the Derzhprom collision cells from the NEW derzhprom.bin (KRZ1).

Keeps the existing Karazin university cells untouched, drops the old
Derzhprom_Svobody_5 cells and rasterizes the new building into the same
2.5 m grid (origin 100, 640, bin-local frame = map - (300, 780)).

Two passes so that open spaces stay walkable:
  grounded — triangles touching the ground zone (min y < 6: ground-floor
             walls and the y=0 bottom caps) define the solid footprint;
  height   — every triangle with max y >= 6 raises the cell height, but only
             inside grounded cells. Arch passages, inner courtyards and
             other overhung-but-open areas therefore remain passable.

Facade clutter that duplicates the wall footprint (window panels, sills,
reveal boxes, thin steel railings) is skipped to keep the raster fast.

Run:  python Tools/restamp_derzhprom_cells.py
Then: python Tools/ensemble_boxes.py && python Tools/emit_scene.py
"""
import json, math, struct

CELLS = r'D:/WAR/MapData/karazin_cells.json'
BIN = r'D:/WAR/Rubezh/Assets/StreamingAssets/derzhprom.bin'
G = 'Derzhprom_Svobody_5'

CELL = 2.5
GX0, GY0 = 100.0, 640.0
GROUND_Y = 6.0          # triangles below this touch the walkable zone
MIN_H = 6.0             # cells shorter than this are not emitted
SKIP = ('d_win_', 'd_steel', 'd_reveal')   # facade clutter, same footprint as walls

# ---------------------------------------------------------------- load cells
d = json.load(open(CELLS, encoding='utf-8'))
cells = [c for c in d['cells'] if c[3] != G]
print('kept cells (universities):', len(cells))

# ---------------------------------------------------------------- parse KRZ1
raw = open(BIN, 'rb').read()
assert raw[:4] == b'KRZ1', 'not a KRZ1 file'
gcount = struct.unpack_from('<I', raw, 4)[0]
off = 8
groups = []
for _ in range(gcount):
    name = raw[off:off + 32].split(b'\0')[0].decode('ascii')
    vc, ic = struct.unpack_from('<II', raw, off + 32)
    off += 40
    pos = struct.unpack_from('<%df' % (vc * 3), raw, off); off += vc * 12
    off += vc * 12 + vc * 8                     # normals + uvs
    idx = struct.unpack_from('<%dI' % ic, raw, off); off += ic * 4
    groups.append((name, pos, idx))
assert off == len(raw), 'trailing bytes: %d' % (len(raw) - off)
print('bin groups:', len(groups))

# ---------------------------------------------------------------- rasterize
grounded = set()       # (ix, iz) touched by ground-zone triangles
height = {}            # (ix, iz) -> max triangle top, grounded cells only


def stamp(pos, idx, want_grounded):
    for t in range(0, len(idx), 3):
        pa = (pos[idx[t] * 3], pos[idx[t] * 3 + 1], pos[idx[t] * 3 + 2])
        pb = (pos[idx[t + 1] * 3], pos[idx[t + 1] * 3 + 1], pos[idx[t + 1] * 3 + 2])
        pc = (pos[idx[t + 2] * 3], pos[idx[t + 2] * 3 + 1], pos[idx[t + 2] * 3 + 2])
        ys = (pa[1], pb[1], pc[1])
        if want_grounded:
            if min(ys) >= GROUND_Y:
                continue
        else:
            if max(ys) < GROUND_Y:
                continue
        h = max(ys)
        xs = (pa[0], pb[0], pc[0])
        zs = (pa[2], pb[2], pc[2])
        x0, x1 = min(xs), max(xs)
        z0, z1 = min(zs), max(zs)
        ix0 = math.floor((x0 - GX0) / CELL)
        ix1 = math.floor((x1 - GX0) / CELL)
        iz0 = math.floor((z0 - GY0) / CELL)
        iz1 = math.floor((z1 - GY0) / CELL)
        dd = (pb[0] - pa[0]) * (pc[2] - pa[2]) - (pc[0] - pa[0]) * (pb[2] - pa[2])
        for ix in range(ix0, ix1 + 1):
            for iz in range(iz0, iz1 + 1):
                cx = GX0 + (ix + 0.5) * CELL
                cz = GY0 + (iz + 0.5) * CELL
                if abs(dd) < 1e-6:
                    inside = (x0 - 0.1 <= cx <= x1 + 0.1) and (z0 - 0.1 <= cz <= z1 + 0.1)
                else:
                    l1 = ((pb[0] - cx) * (pc[2] - cz) - (pc[0] - cx) * (pb[2] - cz)) / dd
                    l2 = ((pc[0] - cx) * (pa[2] - cz) - (pa[0] - cx) * (pc[2] - cz)) / dd
                    l3 = 1.0 - l1 - l2
                    inside = l1 > -0.02 and l2 > -0.02 and l3 > -0.02
                if not inside:
                    continue
                key = (ix, iz)
                if want_grounded:
                    grounded.add(key)
                elif key in grounded:
                    if h > height.get(key, 0.0):
                        height[key] = h


for name, pos, idx in groups:
    if name.startswith(SKIP):
        continue
    stamp(pos, idx, True)
print('grounded cells:', len(grounded))
for name, pos, idx in groups:
    if name.startswith(SKIP):
        continue
    stamp(pos, idx, False)
print('height cells:', len(height))

new_cells = [[ix, iz, round(h, 2), G] for (ix, iz), h in height.items() if h >= MIN_H]
new_cells.sort()
print('new Derzhprom cells:', len(new_cells))
if new_cells:
    xs = [c[0] for c in new_cells]
    zs = [c[1] for c in new_cells]
    print('  bin x [%.1f .. %.1f]  bin z [%.1f .. %.1f]' % (
        GX0 + min(xs) * CELL, GX0 + (max(xs) + 1) * CELL,
        GY0 + min(zs) * CELL, GY0 + (max(zs) + 1) * CELL))
    print('  map x [%.1f .. %.1f]  map z [%.1f .. %.1f]' % (
        300 + GX0 + min(xs) * CELL, 300 + GX0 + (max(xs) + 1) * CELL,
        780 + GY0 + min(zs) * CELL, 780 + GY0 + (max(zs) + 1) * CELL))

cells.extend(new_cells)
json.dump({'cell': d['cell'], 'x0': d['x0'], 'y0': d['y0'], 'cells': cells},
          open(CELLS, 'w', encoding='utf-8'))
print('total cells', len(cells), '->', CELLS)
