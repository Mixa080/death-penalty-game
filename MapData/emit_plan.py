import json, math
plan=json.load(open('D:/WAR/MapData/kharkiv_plan.json',encoding='utf-8'))
CENTER=plan['size']/2.0
def fmt(v): return f'{v:.1f}f'
def vec(p): return f'new Vec2({fmt(p[0]+CENTER)}, {fmt(p[1]+CENTER)})'
def arr(points):
    return 'new[] { ' + ', '.join(vec(p) for p in points) + ' }'
def esc(s):
    if not s: return ''
    return s.replace(chr(92), chr(92)*2).replace('"', chr(92)+'"')
def style(b):
    s=b['style']
    if s in ('Derzhprom','University','Hotel','Civic','Office','Retail','Apartment'): return s
    # damage a couple of generic buildings
    if b.get('osm') in (506963199, 722629178): return 'Damaged'
    return 'Generic'
def cname(b):
    s=b.get('name','')
    if b['osm']==131446383: return 'Держпром'
    if b['osm']==131446400: return 'Харківський університет'
    if b['osm']==1353976719: return 'Готель «Харків»'
    if b['osm']==108448647: return 'Kharkiv Palace'
    if b['osm']==181582281: return 'Університетський корпус'
    if b['osm']==182033633: return 'Кафедральний собор'
    return ''
lines=[]
lines.append('using System.Collections.Generic;')
lines.append('')
lines.append('namespace Rubezh.Sim')
lines.append('{')
lines.append('    public enum PlanBuildingStyle { Generic, Apartment, Office, Retail, Civic, Hotel, Derzhprom, University, Damaged }')
lines.append('    public enum PlanRoadClass { Primary, Secondary, Tertiary, Residential, Pedestrian, Service }')
lines.append('    public enum PlanAreaKind { Plaza, Park }')
lines.append('')
lines.append('    public sealed class PlanBuilding')
lines.append('    {')
lines.append('        public string Name;')
lines.append('        public PlanBuildingStyle Style;')
lines.append('        public float Height;')
lines.append('        public Vec2[] Points;')
lines.append('    }')
lines.append('')
lines.append('    public sealed class PlanRoad')
lines.append('    {')
lines.append('        public string Name;')
lines.append('        public PlanRoadClass Class;')
lines.append('        public float Width;')
lines.append('        public Vec2[] Points;')
lines.append('    }')
lines.append('')
lines.append('    public sealed class PlanArea')
lines.append('    {')
lines.append('        public string Name;')
lines.append('        public PlanAreaKind Kind;')
lines.append('        public Vec2[] Points;')
lines.append('    }')
lines.append('')
lines.append('    /// <summary>')
lines.append('    /// Реальный центр Харькова: Майдан Свободи, Держпром и Харьковский университет.')
lines.append('    /// Координаты взяты из OpenStreetMap (ODbL), спроецированы в метры и обрезаны по карте 300×300.')
lines.append('    /// Для играбельности карта сжата и повёрнута незначительно; взаимное расположение объектов сохранено.')
lines.append('    /// </summary>')
lines.append('    public static class KharkivPlan')
lines.append('    {')
lines.append('        public const float Size = 300f;')
lines.append(f'        public static readonly Vec2 BlueSpawn = new Vec2({fmt(plan["blue"][0]+CENTER)}, {fmt(plan["blue"][1]+CENTER)});')
lines.append(f'        public static readonly Vec2 RedSpawn = new Vec2({fmt(plan["red"][0]+CENTER)}, {fmt(plan["red"][1]+CENTER)});')
lines.append(f'        public static readonly Vec2 CapturePoint = new Vec2({fmt(plan["capture"][0]+CENTER)}, {fmt(plan["capture"][1]+CENTER)});')
lines.append('')
lines.append('        public static readonly PlanBuilding[] Buildings =')
lines.append('        {')
for b in plan['buildings']:
    st=style(b)
    nm=cname(b)
    lines.append('            new PlanBuilding {')
    lines.append(f'                Name = "{esc(nm)}", Style = PlanBuildingStyle.{st}, Height = {fmt(b["height"])},')
    lines.append(f'                Points = {arr(b["points"])}')
    lines.append('            },')
lines.append('        };')
lines.append('')
lines.append('        public static readonly PlanRoad[] Roads =')
lines.append('        {')
for r in plan['roads']:
    cls={'primary':'Primary','secondary':'Secondary','tertiary':'Tertiary','residential':'Residential','pedestrian':'Pedestrian','service':'Service'}.get(r['cls'],'Service')
    lines.append('            new PlanRoad {')
    lines.append(f'                Name = "{esc(r.get("name",""))}", Class = PlanRoadClass.{cls}, Width = {fmt(r["width"])},')
    lines.append(f'                Points = {arr(r["points"])}')
    lines.append('            },')
lines.append('        };')
lines.append('')
lines.append('        public static readonly PlanArea[] Areas =')
lines.append('        {')
for p in plan['plazas']+plan['parks']:
    kind='Plaza' if p['kind']=='plaza' else 'Park'
    lines.append('            new PlanArea {')
    lines.append(f'                Name = "{esc(p.get("name",""))}", Kind = PlanAreaKind.{kind},')
    lines.append(f'                Points = {arr(p["points"])}')
    lines.append('            },')
lines.append('        };')
lines.append('    }')
lines.append('}')
open('D:/WAR/MapData/KharkivPlan.cs','w',encoding='utf-8').write('\n'.join(lines)+'\n')
print('wrote',len(lines),'lines')
