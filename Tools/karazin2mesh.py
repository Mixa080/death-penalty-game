"""Bake karazin_ensemble.glb into the game's streaming format.

Output
  Rubezh/Assets/StreamingAssets/karazin.bin      KRZ1, one group per glTF material
  Rubezh/Assets/StreamingAssets/karazin_mats.json  material manifest
  Rubezh/Assets/StreamingAssets/karazin_tex_*.png  embedded textures

Coordinates are baked straight into the Kharkiv map frame used by kharkiv.bin:
    bin = (-x, y, -z)   (pure 180 deg rotation, winding stays as authored)
so the runtime root simply sits at (300, 0, 780) just like the rest of the city.
"""
import json, struct, os

SRC = r'D:/WAR/karazin_ensemble.glb'
DST = r'D:/WAR/Rubezh/Assets/StreamingAssets/karazin.bin'
MAN = r'D:/WAR/Rubezh/Assets/StreamingAssets/karazin_mats.json'
TEXDIR = r'D:/WAR/Rubezh/Assets/StreamingAssets'
FLAT = 0.4    # ground plane detection: big + low triangles are the model's own ground plate

data = open(SRC, 'rb').read()
off = 12
chunks = []
while off < len(data):
    clen, ctype = struct.unpack_from('<II', data, off)
    off += 8
    chunks.append((ctype, off, clen))
    off += clen
j = json.loads(data[chunks[0][1]:chunks[0][1] + chunks[0][2]].decode())
bin_off = chunks[1][1]

CT = {5120: ('b', 1), 5121: ('B', 1), 5122: ('h', 2), 5123: ('H', 2), 5125: ('I', 4), 5126: ('f', 4)}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}


def acc(i):
    a = j['accessors'][i]
    bv = j['bufferViews'][a['bufferView']]
    base = bin_off + bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    fmt, size = CT[a['componentType']]
    n = NC[a['type']]
    stride = bv.get('byteStride') or size * n
    return [struct.unpack_from('<' + fmt * n, data, base + k * stride) for k in range(a['count'])]


def ident():
    return [1.0, 0, 0, 0, 0, 1.0, 0, 0, 0, 0, 1.0, 0, 0, 0, 0, 1.0]


def mat_mul(a, b):
    r = [0.0] * 16
    for c in range(4):
        for rr in range(4):
            r[c * 4 + rr] = sum(a[k * 4 + rr] * b[c * 4 + k] for k in range(4))
    return r


def local(n):
    if 'matrix' in n:
        return n['matrix']
    t = n.get('translation', [0, 0, 0])
    s = n.get('scale', [1, 1, 1])
    q = n.get('rotation', [0, 0, 0, 1])
    x, y, z, w = q
    m = [1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w), 0,
         2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w), 0,
         2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y), 0,
         0, 0, 0, 1]
    for c in range(3):
        for rr in range(3):
            m[c * 4 + rr] *= s[c]
    m[12], m[13], m[14] = t
    return m


def xf(m, p):
    x, y, z = p
    return (m[0] * x + m[4] * y + m[8] * z + m[12],
            m[1] * x + m[5] * y + m[9] * z + m[13],
            m[2] * x + m[6] * y + m[10] * z + m[14])


def rn(m, p):
    x, y, z = p
    v = (m[0] * x + m[4] * y + m[8] * z,
         m[1] * x + m[5] * y + m[9] * z,
         m[2] * x + m[6] * y + m[10] * z)
    l = (v[0] ** 2 + v[1] ** 2 + v[2] ** 2) ** 0.5 or 1.0
    return (v[0] / l, v[1] / l, v[2] / l)


def inst_matrix(t, r, s):
    x, y, z, w = r
    m = [1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w), 0,
         2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w), 0,
         2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y), 0,
         t[0], t[1], t[2], 1]
    for c in range(3):
        for rr in range(3):
            m[c * 4 + rr] *= s[c]
    return m


def tex_transform(texinfo):
    """KHR_texture_transform baked into the UVs."""
    tr = (texinfo or {}).get('extensions', {}).get('KHR_texture_transform')
    if not tr:
        return (1.0, 1.0), (0.0, 0.0), 0.0
    sc = tr.get('scale', [1.0, 1.0])
    of = tr.get('offset', [0.0, 0.0])
    rot = tr.get('rotation', 0.0)
    return sc, of, rot


def apply_uv(uv, sc, of, rot):
    import math
    u, v = uv[0] * sc[0], uv[1] * sc[1]
    if rot:
        c, s = math.cos(rot), math.sin(rot)
        u, v = c * u - s * v, s * u + c * v
    return (u + of[0], v + of[1])


# ---------------- materials ----------------
mat_count = len(j['materials'])

# Растительность/фонари не должны попадать в коллизии: помечаем материалы по цвету.
def is_solid(mi):
    pbr = j['materials'][mi].get('pbrMetallicRoughness', {})
    r, g, b = pbr.get('baseColorFactor', [1, 1, 1, 1])[:3]
    mx = max(r, g, b)
    if g >= r and g >= b and mx <= 0.2:
        return False          # листва
    if mx <= 0.12 and r >= g >= b:
        return False          # стволы, тёмное дерево
    return True


SOLID = [is_solid(i) for i in range(mat_count)]
print('vegetation materials:', [i for i in range(mat_count) if not SOLID[i]])

# Сетка «твёрдой» застройки для коллизий (2.5 м), только именованные группы.
CELL = 2.5
GX0, GY0 = 100.0, 640.0
cells = {}


def stamp(gname, tri):
    (pa, pb, pc) = tri
    if max(pa[1], pb[1], pc[1]) < 6.0:
        return
    h = max(pa[1], pb[1], pc[1])
    xs = (pa[0], pb[0], pc[0])
    zs = (pa[2], pb[2], pc[2])
    x0, x1 = min(xs), max(xs)
    z0, z1 = min(zs), max(zs)
    ix0, ix1 = int((x0 - GX0) // CELL), int((x1 - GX0) // CELL)
    iz0, iz1 = int((z0 - GY0) // CELL), int((z1 - GY0) // CELL)
    d = (pb[0] - pa[0]) * (pc[2] - pa[2]) - (pc[0] - pa[0]) * (pb[2] - pa[2])
    steps = 0
    for ix in range(ix0, ix1 + 1):
        for iz in range(iz0, iz1 + 1):
            steps += 1
            if steps > 400:
                break
            cx = GX0 + (ix + 0.5) * CELL
            cz = GY0 + (iz + 0.5) * CELL
            if abs(d) < 1e-6:
                inside = (x0 - 0.1 <= cx <= x1 + 0.1) and (z0 - 0.1 <= cz <= z1 + 0.1)
            else:
                l1 = ((pb[0] - cx) * (pc[2] - cz) - (pc[0] - cx) * (pb[2] - cz)) / d
                l2 = ((pc[0] - cx) * (pa[2] - cz) - (pa[0] - cx) * (pc[2] - cz)) / d
                l3 = 1.0 - l1 - l2
                inside = l1 > -0.02 and l2 > -0.02 and l3 > -0.02
            if inside:
                key = (ix, iz)
                cur = cells.get(key)
                if cur is None or h > cur[0]:
                    cells[key] = (h, gname)
positions = [[] for _ in range(mat_count)]
normals = [[] for _ in range(mat_count)]
uvs = [[] for _ in range(mat_count)]
indices = [[] for _ in range(mat_count)]
dropped = 0


def add_mesh(world, mesh_index, gname='root'):
    global dropped
    mesh = j['meshes'][mesh_index]
    for p in mesh['primitives']:
        mi = p.get('material', 0)
        if mi >= mat_count:
            mi = 0
        pos = acc(p['attributes']['POSITION'])
        nor = acc(p['attributes']['NORMAL']) if 'NORMAL' in p['attributes'] else None
        tex = acc(p['attributes']['TEXCOORD_0']) if 'TEXCOORD_0' in p['attributes'] else None
        idx = acc(p['indices']) if 'indices' in p else [(k,) for k in range(len(pos))]
        texinfo = j['materials'][mi].get('pbrMetallicRoughness', {}).get('baseColorTexture')
        sc, of, rot = tex_transform(texinfo)
        # glTF (right handed, +Z towards the viewer) -> map frame used by kharkiv.bin:
        # a pure 180 deg yaw, so the square faces the Maidan and winding stays as authored.
        wm = [xf(world, v) for v in pos]
        wp = [(-v[0], v[1], -v[2]) for v in wm]
        if nor:
            wn0 = [rn(world, v) for v in nor]
            wn = [(-v[0], v[1], -v[2]) for v in wn0]
        else:
            wn = [(0.0, 1.0, 0.0)] * len(pos)
        wuv = [apply_uv(tex[k], sc, of, rot) for k in range(len(pos))] if tex else [(0.0, 0.0)] * len(pos)
        base = len(positions[mi])
        positions[mi].extend(wp)
        normals[mi].extend(wn)
        uvs[mi].extend(wuv)
        for k in range(0, len(idx) - 2, 3):
            a, b, c = base + idx[k][0], base + idx[k + 1][0], base + idx[k + 2][0]
            pa, pb, pc = wp[idx[k][0]], wp[idx[k + 1][0]], wp[idx[k + 2][0]]
            if gname != 'root' and SOLID[mi]:
                stamp(gname, (pa, pb, pc))
            if max(pa[1], pb[1], pc[1]) <= FLAT:
                spanx = max(pa[0], pb[0], pc[0]) - min(pa[0], pb[0], pc[0])
                spanz = max(pa[2], pb[2], pc[2]) - min(pa[2], pb[2], pc[2])
                if spanx * spanz >= 2000.0:   # the big empty ground plate, the square keeps its own
                    dropped += 1
                    continue
            indices[mi].extend((a, b, c))


root = j['scenes'][j.get('scene', 0)]['nodes'][0]
NAMED = ('Derzhprom_Svobody_5', 'Karazin_Main_Svobody_4', 'Karazin_North_Svobody_6')
stack = [(root, ident(), 'root')]
while stack:
    ni, parent, gname = stack.pop()
    n = j['nodes'][ni]
    world = mat_mul(parent, local(n))
    if n.get('name') in NAMED:
        gname = n['name']
    inst = n.get('extensions', {}).get('EXT_mesh_gpu_instancing')
    if inst:
        ts = acc(inst['attributes']['TRANSLATION'])
        rs = acc(inst['attributes']['ROTATION'])
        ss = acc(inst['attributes']['SCALE'])
        for k in range(len(ts)):
            add_mesh(mat_mul(world, inst_matrix(ts[k], rs[k], ss[k])), n['mesh'], gname)
    elif 'mesh' in n:
        add_mesh(world, n['mesh'], gname)
    for ch in n.get('children', []):
        stack.append((ch, world, gname))

# ---------------- textures ----------------
manifest = {'groups': []}
used_tex = {}
for i, img in enumerate(j.get('images', [])):
    bv = j['bufferViews'][img['bufferView']]
    start = bin_off + bv.get('byteOffset', 0)
    raw = data[start:start + bv['byteLength']]
    name = 'karazin_tex_%02d.png' % i
    with open(os.path.join(TEXDIR, name), 'wb') as f:
        f.write(raw)
    used_tex[i] = name

texture_source = {}
for ti, tex in enumerate(j.get('textures', [])):
    texture_source[ti] = tex.get('source')

for mi in range(mat_count):
    m = j['materials'][mi]
    pbr = m.get('pbrMetallicRoughness', {})
    texfile = None
    bt = pbr.get('baseColorTexture')
    if bt is not None:
        src = texture_source.get(bt['index'])
        if src is not None:
            texfile = used_tex.get(src)
    man = {
        'name': 'm%02d' % mi,
        'texture': texfile,
        'baseColor': [round(v, 4) for v in pbr.get('baseColorFactor', [1, 1, 1, 1])],
        'metallic': round(pbr.get('metallicFactor', 1.0), 4),
        'roughness': round(pbr.get('roughnessFactor', 1.0), 4),
        'emissive': [round(v, 4) for v in m.get('emissiveFactor', [0, 0, 0])],
        'emissiveStrength': round(m.get('extensions', {}).get('KHR_materials_emissive_strength', {})
                                  .get('emissiveStrength', 1.0), 3),
        'doubleSided': bool(m.get('doubleSided', False)),
    }
    if indices[mi]:
        manifest['groups'].append(man)

# ---------------- write mesh ----------------
total_v = 0
total_t = 0
with open(DST, 'wb') as f:
    f.write(b'KRZ1')
    f.write(struct.pack('<I', len(manifest['groups'])))
    for man in manifest['groups']:
        mi = int(man['name'][1:])
        pos, nrm, uv, idx = positions[mi], normals[mi], uvs[mi], indices[mi]
        f.write(man['name'].encode('ascii').ljust(32, b'\0'))
        f.write(struct.pack('<II', len(pos), len(idx)))
        for p in pos:
            f.write(struct.pack('<fff', *p))
        for nn in nrm:
            f.write(struct.pack('<fff', *nn))
        for u in uv:
            f.write(struct.pack('<ff', *u))
        for k in idx:
            f.write(struct.pack('<I', k))
        total_v += len(pos)
        total_t += len(idx) // 3
        print('%-4s v=%6d tris=%6d tex=%s' % (man['name'], len(pos), len(idx) // 3, man['texture']))

with open(MAN, 'w') as f:
    json.dump(manifest, f, indent=1)

CELLS_OUT = r'D:/WAR/MapData/karazin_cells.json'
cell_list = [[ix, iz, round(h, 2), g] for (ix, iz), (h, g) in cells.items()]
json.dump({'cell': CELL, 'x0': GX0, 'y0': GY0, 'cells': cell_list}, open(CELLS_OUT, 'w'))
print('collision cells', len(cell_list), CELLS_OUT)
print('dropped flat tris', dropped)
print('total verts', total_v, 'tris', total_t)
print('bin bytes', os.path.getsize(DST), 'manifest bytes', os.path.getsize(MAN))
print('textures', len(used_tex), 'bytes', sum(os.path.getsize(os.path.join(TEXDIR, n)) for n in used_tex.values()))
