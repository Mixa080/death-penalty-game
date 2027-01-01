import json, struct, sys, os

SRC = r'D:\WAR\kharkiv_center.glb'
DST = r'D:\WAR\Rubezh\Assets\StreamingAssets\kharkiv.bin'
# Держпром, корпус университета и гостиницу «Харьков» теперь приносит
# karazin_ensemble.glb (Tools/karazin2mesh.py), старые коробки убираем.
SKIP = {'select', 'cap', 'pine', 'trunk', 'uni', 'hotel'}

# Что заменяет ансамбль: старый Держпром, корпус университета, гостиница «Харьков»
# и всё, что торчит в габаритах нового ансамбля. Координаты bin, (x0, x1, z0, z1, y_low).
REPLACED = [
    (-172.0, 172.0, 45.0, 195.0, 1.2),    # Держпром
    (112.0, 178.0, -170.0, 0.0, 1.2),     # старый корпус университета (uni)
    (-172.0, -100.0, -150.0, 8.0, 1.2),   # гостиница «Харьков»
    (118.0, 194.0, -95.0, 55.0, 1.2),     # место нового корпуса Каразина (юг)
    (-192.0, -110.0, -105.0, 80.0, 1.2),  # место нового северного корпуса
]

data = open(SRC, 'rb').read()
off = 12
chunks = []
while off < len(data):
    clen, ctype = struct.unpack_from('<II', data, off)
    off += 8
    chunks.append((ctype, off, clen))
    off += clen
j = json.loads(data[chunks[0][1]:chunks[0][1]+chunks[0][2]].decode('utf-8'))
bin_off = chunks[1][1]

CT = {5120: ('b', 1), 5121: ('B', 1), 5122: ('h', 2), 5123: ('H', 2), 5125: ('I', 4), 5126: ('f', 4)}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}

def read_accessor(i):
    a = j['accessors'][i]
    bv = j['bufferViews'][a['bufferView']]
    fmt, size = CT[a['componentType']]
    n = NC[a['type']]
    base = bin_off + bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    stride = bv.get('byteStride') or size * n
    out = []
    for k in range(a['count']):
        vals = struct.unpack_from('<' + fmt * n, data, base + k * stride)
        out.append(vals if n > 1 else vals[0])
    return out

# Снег на деревьях: ели теперь свои, а белые кубики над ними не нужны.
tree_grid = {}
try:
    _trees = json.load(open('D:/WAR/MapData/trees.json'))
    for _i, (_x, _y, _s) in enumerate(_trees):
        tree_grid.setdefault((int(_x // 6), int(_y // 6)), []).append((_x, _y))
except Exception as _e:
    print('no trees', _e)

def near_tree(x, y, radius=5.0):
    gx, gy = int(x // 6), int(y // 6)
    r2 = radius * radius
    for ix in range(gx - 1, gx + 2):
        for iy in range(gy - 1, gy + 2):
            for (tx, ty) in tree_grid.get((ix, iy), ()):
                if (x - tx) ** 2 + (y - ty) ** 2 <= r2:
                    return True
    return False

groups = []
total_v = 0
total_i = 0
for mesh in j['meshes']:
    name = mesh.get('name', 'mesh')
    if name in SKIP:
        continue
    pos = []
    nrm = []
    idx = []
    for p in mesh['primitives']:
        pv = read_accessor(p['attributes']['POSITION'])
        nv = read_accessor(p['attributes']['NORMAL']) if 'NORMAL' in p['attributes'] else None
        iv = read_accessor(p['indices']) if 'indices' in p else list(range(len(pv)))
        base = len(pos)
        for k, v in enumerate(pv):
            # glTF -> Unity: (x, y, z) => (x, y, -z); sim plane = (x, -z)
            pos.append((v[0], v[1], -v[2]))
            if nv is not None:
                n = nv[k]
                nrm.append((n[0], n[1], -n[2]))
            else:
                nrm.append((0.0, 1.0, 0.0))
        # winding flips because of the z mirror
        for k in range(0, len(iv), 3):
            idx.append(base + iv[k])
            idx.append(base + iv[k + 2])
            idx.append(base + iv[k + 1])
    if pos and idx:
        kept = []
        for k in range(0, len(idx), 3):
            a, b, c = idx[k], idx[k + 1], idx[k + 2]
            cx = (pos[a][0] + pos[b][0] + pos[c][0]) / 3.0
            cy = (pos[a][1] + pos[b][1] + pos[c][1]) / 3.0
            cz = (pos[a][2] + pos[b][2] + pos[c][2]) / 3.0
            gone = False
            for x0, x1, z0, z1, ylow in REPLACED:
                if cy > ylow and x0 <= cx <= x1 and z0 <= cz <= z1:
                    gone = True
                    break
            if gone:
                continue
            kept.extend((a, b, c))
        idx = kept

    if name == 'snow' and pos:
        kept = []
        for k in range(0, len(idx), 3):
            a, b, c = idx[k], idx[k + 1], idx[k + 2]
            cy = (pos[a][1] + pos[b][1] + pos[c][1]) / 3.0
            cx = (pos[a][0] + pos[b][0] + pos[c][0]) / 3.0
            cz = (pos[a][2] + pos[b][2] + pos[c][2]) / 3.0
            if cy < 10.0 and near_tree(cx, cz):
                continue
            kept.extend((a, b, c))
        idx = kept

    if not idx:
        print('empty after filter:', name)
        continue
    groups.append((name, pos, nrm, idx))
    total_v += len(pos)
    total_i += len(idx)

os.makedirs(os.path.dirname(DST), exist_ok=True)
with open(DST, 'wb') as f:
    f.write(b'KHX1')
    f.write(struct.pack('<I', len(groups)))
    for name, pos, nrm, idx in groups:
        raw = name.encode('ascii')[:31]
        f.write(raw.ljust(32, b'\0'))
        f.write(struct.pack('<II', len(pos), len(idx)))
        for p in pos:
            f.write(struct.pack('<fff', *p))
        for n in nrm:
            f.write(struct.pack('<fff', *n))
        for i in idx:
            f.write(struct.pack('<I', i))
print('groups', len(groups), 'verts', total_v, 'indices', total_i, 'tris', total_i // 3)
print('bytes', os.path.getsize(DST))
for name, pos, nrm, idx in groups:
    print(f'{name:12s} v={len(pos):7d} tris={len(idx)//3:7d}')
