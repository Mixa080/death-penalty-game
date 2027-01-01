# Форматы бинарных моделей карты (KHX1 / KRZ1) — спецификация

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
    name = raw[off:off+32].split(b'\0')[0].decode('ascii')
    vc, ic = struct.unpack_from('<II', raw, off+32); off += 40
    pos = struct.unpack_from('<%df' % (vc*3), raw, off); off += vc*12
    nrm = struct.unpack_from('<%df' % (vc*3), raw, off); off += vc*12
    if magic == b'KRZ1':
        uv = struct.unpack_from('<%df' % (vc*2), raw, off); off += vc*8
    idx = struct.unpack_from('<%dI' % ic, raw, off); off += ic*4
    # pos[i*3:i*3+3] — вершина i; idx[0:3] — первый треугольник
```
