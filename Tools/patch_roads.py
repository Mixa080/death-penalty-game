#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Патч kharkiv.bin: убирает старые дороги/тротуары/разметку из-под ансамбля
(Держпром + оба корпуса Каразина) и добавляет естественные связи:
  - два уличных захода с юга к фланкирующим дорогам (T-образные примыкания);
  - эскланады от поперечной аллеи к портикам обоих корпусов;
  - соединение центральной оси с южной площадью.
Работает офлайн по бинарнику; рантайм-код не меняется.
"""
import struct
import shutil
import sys

SRC = sys.argv[1] if len(sys.argv) > 1 else r'D:\WAR\Rubezh\Assets\StreamingAssets\kharkiv.bin'
OX, OZ = 300.0, 780.0  # сдвиг старого города при загрузке (KharkivCity.OffsetX/Z)

shutil.copy(SRC, SRC + '.bak')

# ---------------------------------------------------------------- чтение
data = open(SRC, 'rb').read()
assert data[:4] == b'KHX1'
off = 4
gc = struct.unpack_from('<i', data, off)[0]
off += 4
groups = []
for g in range(gc):
    name = data[off:off + 32].split(b'\x00')[0].decode('ascii')
    off += 32
    vc, ic = struct.unpack_from('<ii', data, off)
    off += 8
    verts = list(struct.unpack_from('<%df' % (vc * 3), data, off))
    off += vc * 12
    norms = list(struct.unpack_from('<%df' % (vc * 3), data, off))
    off += vc * 12
    idx = list(struct.unpack_from('<%di' % ic, data, off))
    off += ic * 4
    groups.append({'name': name, 'verts': verts, 'norms': norms, 'idx': idx})

# ---------------------------------------------------------------- клиппинг
# Прямоугольники в МИРОВЫХ координатах (x0, z0, x1, z1).
ROAD_RECTS = [
    (118, 680, 168, 856),    # западный корпус Каразина
    (424, 701, 492, 835),    # восточный корпус Каразина
    (130, 812, 470, 972),    # Держпром + диагональные полосы перед ним
    (160, 678, 405, 835),    # вся южная часть площади: развилка, диагональные
                             # авеню, остаток повёрнутого квада
    (380, 745, 424, 775),    # обрезок дороги западнее восточного корпуса
]
WALK_RECTS = [
    (118, 680, 168, 856),    # западный корпус
    (424, 701, 492, 835),    # восточный корпус
    (130, 835, 288, 972),    # под Держпромом, западнее центральной оси
    (314, 835, 470, 972),    # под Держпромом, восточнее центральной оси
]


def to_local_rect(r):
    return (r[0] - OX, r[1] - OZ, r[2] - OX, r[3] - OZ)


def split_by_line(poly, axis, value):
    """Разрезает выпуклый полигон [(x,z),...] прямой axis==value.
    Возвращает (greater, less) — части по обе стороны (может быть None)."""
    greater, less = [], []
    n = len(poly)
    for i in range(n):
        p = poly[i]
        q = poly[(i + 1) % n]
        pv = p[axis] - value
        qv = q[axis] - value
        if pv >= 0:
            greater.append(p)
        if pv <= 0:
            less.append(p)
        if (pv > 0 and qv < 0) or (pv < 0 and qv > 0):
            t = pv / (pv - qv)
            ix = p[0] + (q[0] - p[0]) * t
            iz = p[1] + (q[1] - p[1]) * t
            greater.append((ix, iz))
            less.append((ix, iz))
    return (greater if len(greater) >= 3 else None,
            less if len(less) >= 3 else None)


def subtract_rect(poly, rect):
    """Возвращает список выпуклых полигонов — часть poly ВНЕ rect."""
    x0, z0, x1, z1 = rect
    out = []
    rest = [poly]
    # x < x0 — сразу снаружи
    new_rest = []
    for p in rest:
        g, l = split_by_line(p, 0, x0)
        if l:
            out.append(l)
        if g:
            new_rest.append(g)
    rest = new_rest
    # x > x1 — снаружи
    new_rest = []
    for p in rest:
        g, l = split_by_line(p, 0, x1)
        if g:
            out.append(g)
        if l:
            new_rest.append(l)
    rest = new_rest
    # z < z0 — снаружи
    new_rest = []
    for p in rest:
        g, l = split_by_line(p, 1, z0)
        if l:
            out.append(l)
        if g:
            new_rest.append(g)
    rest = new_rest
    # z > z1 — снаружи; остаток — внутри (выбрасываем)
    for p in rest:
        g, l = split_by_line(p, 1, z1)
        if g:
            out.append(g)
    return out


def clip_group(group, rects_world):
    """Клиппинг горизонтальных треугольников группы по прямоугольникам."""
    rects = [to_local_rect(r) for r in rects_world]
    verts = group['verts']
    norms = group['norms']
    idx = group['idx']
    new_verts = []   # плоский список x,y,z
    new_norms = []
    new_idx = []
    vmap = {}

    def emit(x, y, z, nx, ny, nz):
        key = (round(x, 4), round(y, 4), round(z, 4), round(nx, 2), round(ny, 2), round(nz, 2))
        if key in vmap:
            return vmap[key]
        i = len(new_verts) // 3
        new_verts.extend([x, y, z])
        new_norms.extend([nx, ny, nz])
        vmap[key] = i
        return i

    kept_tris = 0
    clipped_tris = 0
    for t in range(0, len(idx), 3):
        a, b, c = idx[t], idx[t + 1], idx[t + 2]
        pa = (verts[a * 3], verts[a * 3 + 1], verts[a * 3 + 2])
        pb = (verts[b * 3], verts[b * 3 + 1], verts[b * 3 + 2])
        pc = (verts[c * 3], verts[c * 3 + 1], verts[c * 3 + 2])
        # плоскость треугольника
        ux, uy, uz = pb[0] - pa[0], pb[1] - pa[1], pb[2] - pa[2]
        vx, vy, vz = pc[0] - pa[0], pc[1] - pa[1], pc[2] - pa[2]
        nx = uy * vz - uz * vy
        ny = uz * vx - ux * vz
        nz = ux * vy - uy * vx
        nlen = (nx * nx + ny * ny + nz * nz) ** 0.5
        if nlen < 1e-9:
            continue
        nx, ny, nz = nx / nlen, ny / nlen, nz / nlen
        if abs(ny) < 0.5:
            # вертикальная грань (борт плиты) — не трогаем
            for p, vi in ((pa, a), (pb, b), (pc, c)):
                new_idx.append(emit(p[0], p[1], p[2],
                                    norms[vi * 3], norms[vi * 3 + 1], norms[vi * 3 + 2]))
            kept_tris += 1
            continue
        poly = [(pa[0], pa[2]), (pb[0], pb[2]), (pc[0], pc[2])]
        polys = [poly]
        for r in rects:
            nxt = []
            for p in polys:
                nxt.extend(subtract_rect(p, r))
            polys = nxt
            if not polys:
                break
        if not polys:
            clipped_tris += 1
            continue
        clipped_tris += 1

        def plane_y(px, pz):
            if abs(ny) < 1e-6:
                return pa[1]
            return pa[1] - (nx * (px - pa[0]) + nz * (pz - pa[2])) / ny

        for p in polys:
            # веерная триангуляция выпуклого полигона
            base = None
            for i in range(1, len(p) - 1):
                tri = [p[0], p[i], p[i + 1]]
                ids = []
                for (px, pz) in tri:
                    ids.append(emit(px, plane_y(px, pz), pz, 0.0, 1.0 if ny > 0 else -1.0, 0.0))
                new_idx.extend(ids)
    group['verts'] = new_verts
    group['norms'] = new_norms
    group['idx'] = new_idx
    return kept_tris, clipped_tris


# ---------------------------------------------------------------- новая геометрия
def add_quad(group, x0, z0, x1, z1, y_top, y_bottom=None, world=True):
    """Добавляет плиту (верх + борта) или плоский квад (если y_bottom=None)."""
    if world:
        x0 -= OX; x1 -= OX; z0 -= OZ; z1 -= OZ
    verts = group['verts']
    norms = group['norms']
    idx = group['idx']

    def emit(x, y, z, nx, ny, nz):
        i = len(verts) // 3
        verts.extend([x, y, z])
        norms.extend([nx, ny, nz])
        return i

    # ориентация как у существующих верхних граней: проверяем по cross
    # верхняя грань: нормаль +Y => при виде сверху обход по часовой (в XZ cross<0 при ny>0
    # по нашему соглашению выше). Используем тот же правило, что в clip_group.
    def top_face(xa, za, xb, zb, xc, zc, xd, zd, y):
        i0 = emit(xa, y, za, 0, 1, 0)
        i1 = emit(xb, y, zb, 0, 1, 0)
        i2 = emit(xc, y, zc, 0, 1, 0)
        i3 = emit(xd, y, zd, 0, 1, 0)
        # cross для (0,1,2)
        cross = (xb - xa) * (zc - za) - (zb - za) * (xc - xa)
        if cross > 0:
            idx.extend([i0, i2, i1, i0, i3, i2])
        else:
            idx.extend([i0, i1, i2, i0, i2, i3])

    def side_face(xa, za, xb, zb, ytop, ybot, nx, nz):
        i0 = emit(xa, ybot, za, nx, 0, nz)
        i1 = emit(xb, ybot, zb, nx, 0, nz)
        i2 = emit(xb, ytop, zb, nx, 0, nz)
        i3 = emit(xa, ytop, za, nx, 0, nz)
        idx.extend([i0, i1, i2, i0, i2, i3])
        idx.extend([i0, i2, i1, i0, i3, i2])  # вторая сторона (двусторонне видимая)

    top_face(x0, z0, x1, z0, x1, z1, x0, z1, y_top)
    if y_bottom is not None:
        side_face(x0, z0, x1, z0, y_top, y_bottom, 0, -1)
        side_face(x1, z0, x1, z1, y_top, y_bottom, 1, 0)
        side_face(x1, z1, x0, z1, y_top, y_bottom, 0, 1)
        side_face(x0, z1, x0, z0, y_top, y_bottom, -1, 0)


def add_flat_quad(group, x0, z0, x1, z1, y):
    add_quad(group, x0, z0, x1, z1, y, None)


by_name = {g['name']: g for g in groups}

# --- клиппинг ---
for gname, rects in (('road', ROAD_RECTS), ('mark', ROAD_RECTS), ('walk', WALK_RECTS)):
    if gname in by_name:
        kept, clipped = clip_group(by_name[gname], rects)
        print(f'clip {gname}: kept {kept} tris, clipped {clipped} tris -> {len(by_name[gname]["idx"]) // 3} tris')

# --- новая геометрия ---
road = by_name['road']
mark = by_name['mark']
walk = by_name['walk']

ROAD_TOP = 0.20
MARK_Y = 0.25
WALK_TOP = 0.17
WALK_BOT = 0.02

# южные уличные заходы (T-примыкания к фланкирующим дорогам x237-255 и x345-363)
add_quad(road, 50, 664, 237, 680, ROAD_TOP, 0.0)
add_quad(road, 363, 664, 490, 680, ROAD_TOP, 0.0)
# осевая разметка на заходах
x = 60.0
while x < 225:
    add_flat_quad(mark, x, 671.4, x + 3.0, 672.6, MARK_Y)
    x += 9.0
x = 375.0
while x < 478:
    add_flat_quad(mark, x, 671.4, x + 3.0, 672.6, MARK_Y)
    x += 9.0

# эскланады к портикам обоих корпусов (от поперечной аллеи X[230,370] Z[784,792])
add_quad(walk, 156, 758, 230, 792, WALK_TOP, WALK_BOT)   # западный корпус (колоннадa X[154,161])
add_quad(walk, 370, 758, 446, 792, WALK_TOP, WALK_BOT)   # восточный корпус (портик X[442,450])
# соединение центральной оси X[294,306] Z[715,845] с южной площадью (конец Z=690)
add_quad(walk, 294, 688, 306, 716, 0.23, WALK_BOT)

# ---------------------------------------------------------------- крыши
# Старый генератор ставил оконное стекло и на верхние грани коробок —
# с воздуха крыши читаются как «статика». Убираем горизонтальное стекло выше 8 м.
def filter_triangles(group, keep_fn):
    verts = group['verts']
    norms = group['norms']
    idx = group['idx']
    new_verts, new_norms, new_idx = [], [], []
    vmap = {}

    def emit(i):
        key = i
        if key in vmap:
            return vmap[key]
        j = len(new_verts) // 3
        new_verts.extend(verts[i * 3:i * 3 + 3])
        new_norms.extend(norms[i * 3:i * 3 + 3])
        vmap[key] = j
        return j

    removed = 0
    for t in range(0, len(idx), 3):
        a, b, c = idx[t], idx[t + 1], idx[t + 2]
        if keep_fn(a, b, c):
            new_idx.extend([emit(a), emit(b), emit(c)])
        else:
            removed += 1
    group['verts'] = new_verts
    group['norms'] = new_norms
    group['idx'] = new_idx
    return removed


def tri_plane(verts, a, b, c):
    pa = (verts[a * 3], verts[a * 3 + 1], verts[a * 3 + 2])
    pb = (verts[b * 3], verts[b * 3 + 1], verts[b * 3 + 2])
    pc = (verts[c * 3], verts[c * 3 + 1], verts[c * 3 + 2])
    ux, uy, uz = pb[0] - pa[0], pb[1] - pa[1], pb[2] - pa[2]
    vx, vy, vz = pc[0] - pa[0], pc[1] - pa[1], pc[2] - pa[2]
    nx = uy * vz - uz * vy
    ny = uz * vx - ux * vz
    nz = ux * vy - uy * vx
    nlen = (nx * nx + ny * ny + nz * nz) ** 0.5
    if nlen < 1e-9:
        return 0.0, 0.0
    cy = (pa[1] + pb[1] + pc[1]) / 3
    return ny / nlen, cy


if 'glass' in by_name:
    g = by_name['glass']
    verts = g['verts']

    def keep_glass(a, b, c):
        ny_n, cy = tri_plane(verts, a, b, c)
        if abs(ny_n) > 0.7 and cy > 8.0:
            return False  # горизонтальное стекло на крыше
        return True

    removed = filter_triangles(g, keep_glass)
    print(f'roofs: removed {removed} horizontal glass tris above y=8 '
          f'-> {len(g["idx"]) // 3} tris left')

# ---------------------------------------------------------------- запись
out = bytearray()
out += b'KHX1'
out += struct.pack('<i', len(groups))
for g in groups:
    name_b = g['name'].encode('ascii')[:31]
    out += name_b + b'\x00' * (32 - len(name_b))
    vc = len(g['verts']) // 3
    ic = len(g['idx'])
    out += struct.pack('<ii', vc, ic)
    out += struct.pack('<%df' % len(g['verts']), *g['verts'])
    out += struct.pack('<%df' % len(g['norms']), *g['norms'])
    out += struct.pack('<%di' % len(g['idx']), *g['idx'])
open(SRC, 'wb').write(bytes(out))
print(f'written {SRC}: {len(out)} bytes, groups={len(groups)}')
for g in groups:
    if g['name'] in ('road', 'walk', 'mark'):
        print(f"  {g['name']}: {len(g['idx']) // 3} tris")
