import sys, types, json, math, os

BOXES = []

class Dummy:
    def __getattr__(self, k):
        if k.startswith('__'):
            raise AttributeError(k)
        return Dummy()
    def __getitem__(self, k):
        return Dummy()
    def __setitem__(self, k, v):
        pass
    def __call__(self, *a, **k):
        return Dummy()
    def __setattr__(self, k, v):
        pass

class Vec:
    __slots__ = ('x', 'y', 'z')
    def __init__(self, t):
        self.x, self.y, self.z = (list(t) + [0, 0])[:3]
    def __add__(self, o):
        return Vec((self.x + o.x, self.y + o.y, self.z + o.z))
    def __sub__(self, o):
        return Vec((self.x - o.x, self.y - o.y, self.z - o.z))
    def __truediv__(self, s):
        return Vec((self.x / s, self.y / s, self.z / s))
    @property
    def length(self):
        return math.sqrt(self.x ** 2 + self.y ** 2 + self.z ** 2)

bpy = types.ModuleType('bpy')
for n in ('data', 'ops', 'context', 'utils'):
    setattr(bpy, n, Dummy())
bpy_extras = types.ModuleType('bpy_extras')
bpy_extras.object_utils = Dummy()
mathutils = types.ModuleType('mathutils')
mathutils.Vector = Vec
sys.modules['bpy'] = bpy
sys.modules['bpy_extras'] = bpy_extras
sys.modules['bpy_extras.object_utils'] = Dummy()
sys.modules['mathutils'] = mathutils

src = open(r'D:\WAR\kharkiv_center.py', encoding='utf-8').read()
src = src.replace("def box(m,cx,cy,z0,sx,sy,h,a=0.0):\n",
                  "def box(m,cx,cy,z0,sx,sy,h,a=0.0):\n    BOXES.append((m,cx,cy,z0,sx,sy,h,a))\n", 1)
src = src.replace("import bpy, bmesh, math, random, sys", "import math, random, sys", 1)
src = src.replace("from mathutils import Vector", "Vector = mathutils.Vector", 1)

g = {'BOXES': BOXES, 'mathutils': mathutils, 'bpy': bpy, 'bmesh': Dummy()}
sys.argv = ['']
exec(compile(src, 'kharkiv_center.py', 'exec'), g)

print('boxes', len(BOXES))

BUILD = {'wall', 'wall2', 'uni', 'coop', 'hotel', 'oda', 'acad', 'palace', 'h1', 'h2', 'red', 'stone', 'trim'}
out = []
for (m, cx, cy, z0, sx, sy, h, a) in BOXES:
    if m not in BUILD:
        continue
    if z0 > 0.6 or h < 3.2:
        continue
    if sx * sy < 45:
        continue
    out.append(dict(m=m, x=round(cx, 2), y=round(cy, 2), w=round(sx, 2), d=round(sy, 2),
                    h=round(h, 2), a=round(a, 4), z0=round(z0, 2)))
print('obstacles', len(out))
# bounding of playable zone
zone = dict(x0=-280, x1=280, y0=-720, y1=110)
inner = [o for o in out if zone['x0'] - 30 < o['x'] < zone['x1'] + 30 and zone['y0'] - 30 < o['y'] < zone['y1'] + 30]
print('obstacles in zone', len(inner))
json.dump(dict(all=out, zone=zone), open(r'D:\WAR\MapData\kharkiv_boxes.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
