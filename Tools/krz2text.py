"""Exports the game's binary map models (KHX1 / KRZ1) into a text package that
another AI (or a human) can read without any byte mangling:

  D:/WAR/MapData/krz_text_export/
    00_FORMAT_SPEC.md      byte-exact spec of both formats + coordinate frames
    <name>_summary.txt     per-group stats: verts, tris, bounds, materials
    <name>_sample.txt      first vertices/indices of every group as decimal text
    <name>.obj/.mtl        full geometry in universal Wavefront OBJ text format
    <name>_mats.json       material manifests (already plain text, copied)

Run:  python Tools/krz2text.py
"""
import json, os, struct

SRC = r'D:/WAR/Rubezh/Assets/StreamingAssets'
DST = r'D:/WAR/MapData/krz_text_export'
FILES = ['kharkiv.bin', 'derzhprom.bin', 'karazin.bin']
ROOT_X, ROOT_Z = 300.0, 780.0          # map = bin + (300, y, 780)
LIFT = {'derzhprom': 0.05, 'karazin': 0.05, 'kharkiv': 0.0}
SAMPLE_VERTS = 12
SAMPLE_IDX = 12

os.makedirs(DST, exist_ok=True)


def parse(path):
    """Returns (magic, groups) where groups = list of dicts."""
    raw = open(path, 'rb').read()
    magic = raw[:4].decode('ascii')
    assert magic in ('KRZ1', 'KHX1'), 'unknown magic %r in %s' % (magic, path)
    gcount = struct.unpack_from('<I', raw, 4)[0]
    off = 8
    groups = []
    for _ in range(gcount):
        name = raw[off:off + 32].split(b'\0')[0].decode('ascii')
        vc, ic = struct.unpack_from('<II', raw, off + 32)
        off += 40
        pos = struct.unpack_from('<%df' % (vc * 3), raw, off); off += vc * 12
        nrm = struct.unpack_from('<%df' % (vc * 3), raw, off); off += vc * 12
        uv = None
        if magic == 'KRZ1':
            uv = struct.unpack_from('<%df' % (vc * 2), raw, off); off += vc * 8
        idx = struct.unpack_from('<%dI' % ic, raw, off); off += ic * 4
        groups.append(dict(name=name, pos=pos, nrm=nrm, uv=uv, idx=idx))
    assert off == len(raw), 'trailing bytes in %s: %d' % (path, len(raw) - off)
    return magic, groups


def f(v):
    """Shortest decimal that round-trips the exact float32 value."""
    s = repr(v)
    return s


def bounds(pos):
    xs = pos[0::3]; ys = pos[1::3]; zs = pos[2::3]
    return (min(xs), min(ys), min(zs)), (max(xs), max(ys), max(zs))


def load_manifest(base):
    p = os.path.join(SRC, base + '_mats.json')
    if not os.path.exists(p):
        return {}
    m = json.load(open(p, encoding='utf-8'))
    return {g['name']: g for g in m.get('groups', [])}


def write_summary(base, magic, groups, mats):
    lift = LIFT[base]
    lines = []
    lines.append('FILE: %s.bin   format: %s   groups: %d' % (base, magic, len(groups)))
    lines.append('Coordinate frame: bin-local meters, Y up. Map position = bin + (%.0f, %.2f, %.0f)'
                 % (ROOT_X, lift, ROOT_Z))
    lines.append('')
    lines.append('%-16s %8s %8s  %-28s %-28s %s' % ('group', 'verts', 'tris', 'bin bounds min', 'bin bounds max', 'material'))
    tot_v = tot_t = 0
    for g in groups:
        n = len(g['pos']) // 3
        t = len(g['idx']) // 3
        tot_v += n; tot_t += t
        mn, mx = bounds(g['pos'])
        mat = mats.get(g['name'], {})
        mat_s = ''
        if mat:
            mat_s = 'baseColor=%s rough=%.2f metal=%.2f tex=%s' % (
                [round(v, 3) for v in mat.get('baseColor', [])], mat.get('roughness', 0),
                mat.get('metallic', 0), mat.get('texture'))
        lines.append('%-16s %8d %8d  (%7.1f,%6.1f,%7.1f)  (%7.1f,%6.1f,%7.1f)  %s' % (
            g['name'], n, t, mn[0], mn[1], mn[2], mx[0], mx[1], mx[2], mat_s))
    lines.append('')
    lines.append('TOTAL: %d verts, %d tris' % (tot_v, tot_t))
    open(os.path.join(DST, base + '_summary.txt'), 'w', encoding='utf-8').write('\n'.join(lines))
    return tot_v, tot_t


def write_sample(base, magic, groups):
    lines = ['FILE: %s.bin (%s) — first %d vertices and %d indices per group, decimal text.'
             % (base, magic, SAMPLE_VERTS, SAMPLE_IDX),
             'Columns: index | position x y z | normal x y z | uv u v (KRZ1 only)',
             '']
    for g in groups:
        n = len(g['pos']) // 3
        lines.append('=== group "%s"  verts=%d tris=%d ===' % (g['name'], n, len(g['idx']) // 3))
        for i in range(min(SAMPLE_VERTS, n)):
            p = g['pos'][i * 3:i * 3 + 3]
            nr = g['nrm'][i * 3:i * 3 + 3]
            if g['uv'] is not None:
                u = g['uv'][i * 2:i * 2 + 2]
                lines.append('%5d | %s %s %s | %s %s %s | %s %s' % ((i,) + tuple(f(v) for v in p)
                             + tuple(f(v) for v in nr) + tuple(f(v) for v in u)))
            else:
                lines.append('%5d | %s %s %s | %s %s %s' % ((i,) + tuple(f(v) for v in p)
                             + tuple(f(v) for v in nr)))
        lines.append('indices: ' + ' '.join(str(v) for v in g['idx'][:SAMPLE_IDX]) + ' ...')
        lines.append('')
    open(os.path.join(DST, base + '_sample.txt'), 'w', encoding='utf-8').write('\n'.join(lines))


def write_obj(base, magic, groups, mats):
    """Full geometry as Wavefront OBJ (text). Winding kept as stored in the bin
    (Unity left-handed front faces); see 00_FORMAT_SPEC.md."""
    obj_path = os.path.join(DST, base + '.obj')
    mtl_path = os.path.join(DST, base + '.mtl')
    mtl = ['# materials for %s.obj' % base]
    for g in groups:
        m = mats.get(g['name'], {})
        bc = m.get('baseColor', [0.8, 0.8, 0.8, 1])
        mtl.append('newmtl %s' % g['name'])
        mtl.append('Kd %.4f %.4f %.4f' % (bc[0], bc[1], bc[2]))
        if m.get('texture'):
            mtl.append('map_Kd %s' % m['texture'])
        mtl.append('')
    open(mtl_path, 'w', encoding='utf-8').write('\n'.join(mtl))

    with open(obj_path, 'w', encoding='utf-8') as fobj:
        fobj.write('# %s.bin exported as Wavefront OBJ (text)\n' % base)
        fobj.write('# units: meters, Y up, bin-local frame; map = bin + (300, %.2f, 780)\n' % LIFT[base])
        fobj.write('mtllib %s.mtl\n' % base)
        base_idx = 1
        for g in groups:
            n = len(g['pos']) // 3
            fobj.write('o %s\n' % g['name'])
            fobj.write('usemtl %s\n' % g['name'])
            pos, nrm, uv, idx = g['pos'], g['nrm'], g['uv'], g['idx']
            for i in range(n):
                fobj.write('v %s %s %s\n' % (f(pos[i * 3]), f(pos[i * 3 + 1]), f(pos[i * 3 + 2])))
            for i in range(n):
                fobj.write('vn %s %s %s\n' % (f(nrm[i * 3]), f(nrm[i * 3 + 1]), f(nrm[i * 3 + 2])))
            if uv is not None:
                for i in range(n):
                    fobj.write('vt %s %s\n' % (f(uv[i * 2]), f(uv[i * 2 + 1])))
            for t in range(0, len(idx), 3):
                a, b, c = idx[t] + base_idx, idx[t + 1] + base_idx, idx[t + 2] + base_idx
                if uv is not None:
                    fobj.write('f %d/%d/%d %d/%d/%d %d/%d/%d\n' % (a, a, a, b, b, b, c, c, c))
                else:
                    fobj.write('f %d//%d %d//%d %d//%d\n' % (a, a, b, b, c, c))
            base_idx += n
    return os.path.getsize(obj_path)


SPEC = '''# Форматы бинарных моделей карты (KHX1 / KRZ1) — спецификация

Все числа — little-endian. Единицы — метры. Ось Y вверх.

## Общая система координат

Координаты в файлах **локальные** (bin-local). Позиция на карте:
`map_x = bin_x + 300`, `map_z = bin_z + 780`, `map_y = bin_y + lift`,
где `lift = 0.05` для `derzhprom.bin` и `karazin.bin` (ансамбль Майдана),
`lift = 0` для `kharkiv.bin` (остальной город).

Карта: Майдан Свободи, Харьков. Площадь — к югу (меньшие z) от Держпрома.

## KRZ1 — derzhprom.bin, karazin.bin (здания ансамбля)

```
offset  size  content
0       4     magic "KRZ1" (ASCII)
4       4     uint32 groupCount
 далее groupCount раз:
 +0     32    имя группы, ASCII, дополнено нулями до 32 байт
 +32    4     uint32 vertexCount (VC)
 +36    4     uint32 indexCount (IC)
 +40    VC*12 positions: VC раз по 3 float32 (x, y, z)
        VC*12 normals:   VC раз по 3 float32
        VC*8  uvs:       VC раз по 2 float32 (u, v)
        IC*4  indices:   IC uint32 (тройки, 0-based, внутри группы)
```

Materials: `<name>_mats.json` (обычный JSON, UTF-8), поле `groups[]`:
`name`, `texture` (имя PNG рядом с bin), `baseColor` [r,g,b,a] (sRGB 0..1,
умножается на текстуру), `metallic`, `roughness`, `emissive` [r,g,b],
`emissiveStrength`, `doubleSided`, `alphaClip` (альфа-тест, для вывески),
`vertexCount`, `indexCount`.

## KHX1 — kharkiv.bin (остальной город)

То же, но **без UV** и с другим magic:

```
0       4     magic "KHX1"
4       4     uint32 groupCount
 далее groupCount раз:
 +0     32    имя группы (ASCII, null-padded)
 +32    4     uint32 vertexCount
 +36    4     uint32 indexCount
 +40    VC*12 positions (3 float32 на вершину)
        VC*12 normals   (3 float32 на вершину)
        IC*4  indices   (uint32)
```

UV у города нет: материалы процедурные, задаются в коде (KharkivCity.cs)
по имени группы (wall, road, walk, mark, snow, trunk, pine и т.д.).

## Важные замечания

- Winding треугольников сохранён «как в Unity» (left-handed, front face =
  clockwise при виде спереди). В стандартных OBJ-просмотрщиках (CCW) модель
  может выглядеть вывернутой — тогда разверните порядок индексов в каждом
  треугольнике (a, c, b).
- `derzhprom.bin`: передний фасад смотрит на -Z (на площадь), крыша 64.5 м,
  ТВ-вышка до 103.6 м. Группы: d_wall, d_trim, d_plinth, d_roof, d_win_0..7
  (оконные секции), d_stairGlass, d_hallGlass, d_reveal, d_soffit, d_steel,
  d_doorBronze, d_towerRed, d_towerWhite, d_beacon, d_granite, d_sign.
- Текстуры — обычные PNG (бинарные); передавать их нужно файлом, не текстом.

## Минимальный парсер (Python)

```python
import struct
raw = open('derzhprom.bin','rb').read()
magic = raw[:4]                      # b'KRZ1' или b'KHX1'
gcount = struct.unpack_from('<I', raw, 4)[0]
off = 8
for _ in range(gcount):
    name = raw[off:off+32].split(b'\\0')[0].decode('ascii')
    vc, ic = struct.unpack_from('<II', raw, off+32); off += 40
    pos = struct.unpack_from('<%df' % (vc*3), raw, off); off += vc*12
    nrm = struct.unpack_from('<%df' % (vc*3), raw, off); off += vc*12
    if magic == b'KRZ1':
        uv = struct.unpack_from('<%df' % (vc*2), raw, off); off += vc*8
    idx = struct.unpack_from('<%dI' % ic, raw, off); off += ic*4
    # pos[i*3:i*3+3] — вершина i; idx[0:3] — первый треугольник
```
'''

open(os.path.join(DST, '00_FORMAT_SPEC.md'), 'w', encoding='utf-8').write(SPEC)

for fn in FILES:
    base = fn[:-4]
    path = os.path.join(SRC, fn)
    magic, groups = parse(path)
    mats = load_manifest(base)
    tv, tt = write_summary(base, magic, groups, mats)
    write_sample(base, magic, groups)
    obj_bytes = write_obj(base, magic, groups, mats)
    man = os.path.join(SRC, base + '_mats.json')
    if os.path.exists(man):
        open(os.path.join(DST, base + '_mats.json'), 'w', encoding='utf-8').write(
            open(man, encoding='utf-8').read())
    print('%-12s %s groups=%2d verts=%7d tris=%7d obj=%.1f MB' % (
        base, magic, len(groups), tv, tt, obj_bytes / 1e6))

print('done ->', DST)
