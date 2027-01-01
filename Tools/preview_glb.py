"""Diagnostic render of a GLB: plan view (height-coloured) + isometric view.

Usage: python Tools/preview_glb.py [src.glb] [out.png]
"""
import json, struct, math, sys
from PIL import Image

SRC = sys.argv[1] if len(sys.argv) > 1 else r'D:/WAR/karazin_ensemble.glb'
OUT = sys.argv[2] if len(sys.argv) > 2 else r'D:/WAR/MapData/karazin_preview.png'

data = open(SRC, 'rb').read()
off = 12
chunks = []
while off < len(data):
    clen, ctype = struct.unpack_from('<II', data, off)
    off += 8
    chunks.append((ctype, off, clen))
    off += clen
j = json.loads(data[chunks[0][1]:chunks[0][1] + chunks[0][2]].decode())
buf_off = chunks[1][1]

CT = {5120: ('b', 1), 5121: ('B', 1), 5122: ('h', 2), 5123: ('H', 2), 5125: ('I', 4), 5126: ('f', 4)}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


def acc(i):
    a = j['accessors'][i]
    bv = j['bufferViews'][a['bufferView']]
    base = buf_off + bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    fmt, size = CT[a['componentType']]
    n = NC[a['type']]
    stride = bv.get('byteStride') or size * n
    return [struct.unpack_from('<' + fmt * n, data, base + k * stride) for k in range(a['count'])]


def ident():
    return [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]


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


def xform(m, p):
    x, y, z = p
    return (m[0] * x + m[4] * y + m[8] * z + m[12],
            m[1] * x + m[5] * y + m[9] * z + m[13],
            m[2] * x + m[6] * y + m[10] * z + m[14])


def norm3(m, p):
    x, y, z = p
    v = (m[0] * x + m[4] * y + m[8] * z,
         m[1] * x + m[5] * y + m[9] * z,
         m[2] * x + m[6] * y + m[10] * z)
    l = math.sqrt(v[0] ** 2 + v[1] ** 2 + v[2] ** 2) or 1.0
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


tris = []          # (a, b, c, group_index)
mats = j['materials']
groups = []        # list of names, index = gid
roof_only = []


def gid_of(name):
    if name not in groups:
        groups.append(name)
    return groups.index(name)


def add_mesh(world, mesh_index, name):
    g = gid_of(name)
    mesh = j['meshes'][mesh_index]
    for p in mesh['primitives']:
        pos = acc(p['attributes']['POSITION'])
        nor = acc(p['attributes']['NORMAL']) if 'NORMAL' in p['attributes'] else None
        idx = acc(p['indices']) if 'indices' in p else [(k,) for k in range(len(pos))]
        wp = [xform(world, v) for v in pos]
        wn = [norm3(world, v) for v in nor] if nor else None
        for k in range(0, len(idx) - 2, 3):
            ia, ib, ic = idx[k][0], idx[k + 1][0], idx[k + 2][0]
            a, b, c = wp[ia], wp[ib], wp[ic]
            if wn:
                n = wn[ia]
            else:
                u = (b[0] - a[0], b[1] - a[1], b[2] - a[2])
                v = (c[0] - a[0], c[1] - a[1], c[2] - a[2])
                n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
                l = math.sqrt(n[0] ** 2 + n[1] ** 2 + n[2] ** 2) or 1.0
                n = (n[0] / l, n[1] / l, n[2] / l)
            tris.append((a, b, c, g, n))


stack = [(j['scene'] if isinstance(j.get('scene'), int) else 0, ident(), 'root')]
root_index = j['scenes'][j.get('scene', 0)]['nodes'][0]
stack = [(root_index, ident(), 'root')]
while stack:
    ni, parent, gname = stack.pop()
    n = j['nodes'][ni]
    world = mat_mul(parent, local(n))
    name = n.get('name') or gname
    # keep only the three named groups as distinct colours; everything else 'other'
    if name in ('Derzhprom_Svobody_5', 'Karazin_Main_Svobody_4', 'Karazin_North_Svobody_6'):
        gname = name
    inst = n.get('extensions', {}).get('EXT_mesh_gpu_instancing')
    if inst:
        ts = acc(inst['attributes']['TRANSLATION'])
        rs = acc(inst['attributes']['ROTATION'])
        ss = acc(inst['attributes']['SCALE'])
        for k in range(len(ts)):
            add_mesh(mat_mul(world, inst_matrix(ts[k], rs[k], ss[k])), n['mesh'], gname)
    elif 'mesh' in n:
        add_mesh(world, n['mesh'], gname)
    for c in n.get('children', []):
        stack.append((c, world, gname))

print('tris', len(tris))
mn = [min(min(t[0][i], t[1][i], t[2][i]) for t in tris) for i in range(3)]
mx = [max(max(t[0][i], t[1][i], t[2][i]) for t in tris) for i in range(3)]
print('bounds', [round(v, 1) for v in mn], [round(v, 1) for v in mx])
print('groups', groups)

for gi, gname in enumerate(groups):
    pts = [p for t in tris if t[3] == gi for p in (t[0], t[1], t[2])]
    if not pts:
        continue
    b = [(min(p[i] for p in pts), max(p[i] for p in pts)) for i in range(3)]
    print('  %-24s n=%6d x[%8.1f,%8.1f] y[%6.1f,%6.1f] z[%8.1f,%8.1f]' % (
        gname, sum(1 for t in tris if t[3] == gi), b[0][0], b[0][1], b[1][0], b[1][1], b[2][0], b[2][1]))

W = H = 1600
CX = (mn[0] + mx[0]) / 2
CZ = (mn[2] + mx[2]) / 2
SC = 0.94 * min(W / (mx[0] - mn[0]), H / (mx[2] - mn[2]))

GROUP_COL = {
    'Derzhprom_Svobody_5': (196, 96, 84),
    'Karazin_Main_Svobody_4': (96, 150, 206),
    'Karazin_North_Svobody_6': (108, 176, 120),
    'root': (150, 150, 150),
}


def height_colormap(h, hmax):
    t = max(0.0, min(1.0, h / max(hmax, 1.0)))
    stops = [(0.0, (38, 44, 58)), (0.25, (52, 92, 130)), (0.5, (70, 150, 120)),
             (0.75, (208, 176, 84)), (1.0, (236, 104, 72))]
    for k in range(len(stops) - 1):
        a, ca = stops[k]
        b, cb = stops[k + 1]
        if a <= t <= b:
            f = (t - a) / (b - a) if b > a else 0
            return tuple(int(ca[i] + (cb[i] - ca[i]) * f) for i in range(3))
    return stops[-1][1]


# ---------- plan view: roofs + wall slices, drawn back to front ----------
img = Image.new('RGB', (W, H), (14, 17, 21))
px = img.load()
HMAX = mx[1]


def ptop(p):
    return (W / 2 + (p[0] - CX) * SC, H / 2 + (p[2] - CZ) * SC)


def fill_tri(draw, pts, col):
    xs = [p[0] for p in pts]
    ys = [p[1] for p in pts]
    x0, x1 = int(max(0, min(xs))), int(min(W - 1, max(xs)))
    y0, y1 = int(max(0, min(ys))), int(min(H - 1, max(ys)))
    if x1 < x0 or y1 < y0:
        return
    (ax, ay), (bx, by), (cx, cy) = pts
    d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(d) < 1e-9:
        return
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            l1 = ((by - cy) * (x + 0.5 - cx) + (cx - bx) * (y + 0.5 - cy)) / d
            l2 = ((cy - ay) * (x + 0.5 - cx) + (ax - cx) * (y + 0.5 - cy)) / d
            l3 = 1 - l1 - l2
            if l1 >= 0 and l2 >= 0 and l3 >= 0:
                draw[x, y] = col


# painter order: by max height ascending so tall buildings land on top
order = sorted(range(len(tris)), key=lambda i: max(tris[i][0][1], tris[i][1][1], tris[i][2][1]))
for i in order:
    a, b, c, gi, n = tris[i]
    h = (a[1] + b[1] + c[1]) / 3
    col = height_colormap(h, HMAX)
    # apply simple N.L shading so roofs vs walls differ
    lit = 0.55 + 0.55 * abs(n[1]) + 0.25 * max(0.0, n[0])
    col = tuple(min(255, int(v * min(1.35, lit))) for v in col)
    fill_tri(px, [ptop(a), ptop(b), ptop(c)], col)

img.save(OUT)
print('saved', OUT)

# ---------- isometric with z-buffer ----------
yaw = math.radians(35)
pitch = math.radians(28)
cy_, sy_ = math.cos(yaw), math.sin(yaw)
cp, sp = math.cos(pitch), math.sin(pitch)


def cam(p):
    x = p[0] - CX
    y = p[1]
    z = p[2] - CZ
    u = x * cy_ - z * sy_
    w = x * sy_ + z * cy_
    return u, y * cp - w * sp, y * sp + w * cp


proj = [tuple(cam(p) for p in (t[0], t[1], t[2])) + (t[3], t[4]) for t in tris]
uu = [p[i][0] for p in proj for i in range(3)]
yy = [p[i][1] for p in proj for i in range(3)]
IW = IH = 1600
s = 0.94 * min(IW / (max(uu) - min(uu)), IH / (max(yy) - min(yy)))
uc = (max(uu) + min(uu)) / 2
yc = (max(yy) + min(yy)) / 2
depth_buf = [1e30] * (IW * IH)
iso = [0] * (IW * IH)
LIGHT = (-0.4, 0.82, 0.42)


def screen(p):
    return (IW / 2 + (p[0] - uc) * s, IH / 2 - (p[1] - yc) * s)


for a, b, c, gi, n in proj:
    nrm = n
    lam = max(0.0, nrm[0] * LIGHT[0] + nrm[1] * LIGHT[1] + nrm[2] * LIGHT[2])
    base = GROUP_COL.get(groups[gi], (150, 150, 150))
    shade = 0.35 + 0.75 * lam
    col = tuple(min(255, int(v * shade)) for v in base)
    (ax, ay), (bx, by), (cx, cy) = screen(a), screen(b), screen(c)
    z_a, z_b, z_c = a[2], b[2], c[2]
    x0, x1 = int(max(0, min(ax, bx, cx))), int(min(IW - 1, max(ax, bx, cx)))
    y0, y1 = int(max(0, min(ay, by, cy))), int(min(IH - 1, max(ay, by, cy)))
    d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(d) < 1e-9:
        continue
    for y in range(y0, y1 + 1):
        row = y * IW
        for x in range(x0, x1 + 1):
            l1 = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / d
            l2 = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / d
            l3 = 1 - l1 - l2
            if l1 < 0 or l2 < 0 or l3 < 0:
                continue
            z = l1 * z_a + l2 * z_b + l3 * z_c
            k = row + x
            if z < depth_buf[k]:
                depth_buf[k] = z
                iso[k] = (col[0] << 16) | (col[1] << 8) | col[2]

im = Image.new('RGB', (IW, IH), (14, 17, 21))
im.putdata([(v >> 16, (v >> 8) & 255, v & 255) if v else (14, 17, 21) for v in iso])
im.save(OUT.replace('.png', '_iso.png'))
print('saved iso')
