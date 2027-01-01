import json, math, sys
from PIL import Image, ImageDraw

W = H = 300.0
HALF = W / 2.0
LAT0, LON0 = 50.0045, 36.2333
MLAT = 111320.0
MLON = 111320.0 * math.cos(math.radians(LAT0))

def project(q):
    return ((q['lon'] - LON0) * MLON, (q['lat'] - LAT0) * MLAT)

def clip_poly(poly, b=HALF-1.5):
    # Sutherland-Hodgman against axis-aligned square
    def clip_edge(pts, inside, intersect):
        out=[]
        if not pts: return out
        prev=pts[-1]; prev_in=inside(prev)
        for cur in pts:
            cur_in=inside(cur)
            if cur_in:
                if not prev_in: out.append(intersect(prev,cur))
                out.append(cur)
            elif prev_in:
                out.append(intersect(prev,cur))
            prev=cur; prev_in=cur_in
        return out
    def ix(a,b,x):
        t=(x-a[0])/(b[0]-a[0]) if abs(b[0]-a[0])>1e-9 else 0
        return (x, a[1]+(b[1]-a[1])*t)
    def iz(a,b,z):
        t=(z-a[1])/(b[1]-a[1]) if abs(b[1]-a[1])>1e-9 else 0
        return (a[0]+(b[0]-a[0])*t, z)
    p=poly
    p=clip_edge(p, lambda q:q[0]>=-b, lambda a,c:ix(a,c,-b))
    p=clip_edge(p, lambda q:q[0]<= b, lambda a,c:ix(a,c, b))
    p=clip_edge(p, lambda q:q[1]>=-b, lambda a,c:iz(a,c,-b))
    p=clip_edge(p, lambda q:q[1]<= b, lambda a,c:iz(a,c, b))
    return p

def area(p):
    s=0
    for i in range(len(p)):
        x1,z1=p[i]; x2,z2=p[(i+1)%len(p)]; s+=x1*z2-x2*z1
    return s/2

def simplify(p, eps=0.45):
    if len(p)<4: return p
    # Douglas-Peucker, closed ring handled by keeping endpoints
    def dp(pts):
        if len(pts)<3: return pts
        a,b=pts[0],pts[-1]; dx,dz=b[0]-a[0],b[1]-a[1]; L=math.hypot(dx,dz)
        best=-1; bi=0
        for i in range(1,len(pts)-1):
            x,z=pts[i]
            d=abs(dz*(x-a[0])-dx*(z-a[1]))/L if L>1e-6 else math.hypot(x-a[0],z-a[1])
            if d>best: best=d; bi=i
        if best>eps:
            return dp(pts[:bi+1])[:-1]+dp(pts[bi:])
        return [a,b]
    # split at farthest from first
    a=p[0]; far=max(range(1,len(p)), key=lambda i: (p[i][0]-a[0])**2+(p[i][1]-a[1])**2)
    r=dp(p[:far+1])[:-1]+dp(p[far:]+[p[0]])
    if len(r)>1 and r[0]==r[-1]: r=r[:-1]
    return r

def dedupe(p):
    out=[]
    for q in p:
        if not out or abs(q[0]-out[-1][0])+abs(q[1]-out[-1][1])>1e-4:
            out.append(q)
    if len(out)>1 and abs(out[0][0]-out[-1][0])+abs(out[0][1]-out[-1][1])<1e-4: out.pop()
    return out

def load():
    area=json.load(open('D:/WAR/MapData/kharkiv_area.json',encoding='utf-8'))
    land=json.load(open('D:/WAR/MapData/kharkiv_landmarks.json',encoding='utf-8'))
    sq=json.load(open('D:/WAR/MapData/kharkiv_square_relation.json',encoding='utf-8'))
    return area,land,sq

def square_ring(sq):
    pts=[]
    for e in sq['elements']:
        for m in e.get('members',[]):
            if m.get('role')!='outer': continue
            g=m.get('geometry',[])
            if len(g)<2: continue
            seg=[project(x) for x in g]
            if not pts: pts=seg
            else:
                d0=(pts[-1][0]-seg[0][0])**2+(pts[-1][1]-seg[0][1])**2
                d1=(pts[-1][0]-seg[-1][0])**2+(pts[-1][1]-seg[-1][1])**2
                if d1<d0: seg=seg[::-1]
                pts+=seg[1:]
    return dedupe(pts)

def main():
    area_data,land,sq=load()
    buildings=[]; roads=[]; parks=[]; plazas=[]
    # key landmark ways: 131446383 Derzhprom, 131446400 University
    key={131446383:'Derzhprom',131446400:'University'}
    for e in land['elements']:
        if e.get('type')!='way' or e['id'] not in key or 'geometry' not in e: continue
        pts=[project(x) for x in e['geometry']]
        pts=clip_poly(pts)
        pts=dedupe(simplify(pts,0.35))
        if len(pts)>=3:
            buildings.append(dict(name=key[e['id']], style=key[e['id']], height=(64 if e['id']==131446383 else 20), points=pts, osm=e['id']))
    for e in area_data['elements']:
        t=e.get('tags',{}); g=e.get('geometry',[])
        if 'building' in t and len(g)>=3:
            pts=clip_poly([project(x) for x in g])
            pts=dedupe(simplify(pts,0.35))
            if len(pts)<3: continue
            ar=abs(area(pts))
            if ar<18: continue
            levels=t.get('building:levels','')
            try: h=float(levels.replace(',','.'))*3.2
            except: h=12.0
            h=max(4.5,min(38.0,h))
            if t.get('building')=='hotel': h=max(h,24)
            style='Generic'
            if t.get('building') in ('office','commercial'): style='Office'
            elif t.get('building') in ('retail','kiosk'): style='Retail'
            elif t.get('building') in ('civic','public','government'): style='Civic'
            elif t.get('building') in ('apartments','residential'): style='Apartment'
            elif t.get('building')=='hotel': style='Hotel'
            name=t.get('name','')
            buildings.append(dict(name=name, style=style, height=round(h,1), points=pts, osm=e['id'], levels=levels, tags=t.get('building')))
        if 'highway' in t and len(g)>=2:
            hw=t['highway']
            if hw in ('footway','steps','corridor','elevator','platform'): continue
            pts=clip_poly([project(x) for x in g], HALF-0.5)
            pts=dedupe(simplify(pts,0.5))
            if len(pts)>=2:
                width={'primary':14.0,'secondary':10.0,'tertiary':8.0,'residential':6.5,'pedestrian':5.0,'service':4.5,'unclassified':5.0}.get(hw,4.0)
                roads.append(dict(name=t.get('name',''), cls=hw, width=width, points=pts, osm=e['id']))
        if t.get('leisure')=='park' and len(g)>=3:
            pts=clip_poly([project(x) for x in g])
            pts=dedupe(simplify(pts,0.6))
            if len(pts)>=3: parks.append(dict(name=t.get('name',''), kind='park', points=pts, osm=e['id']))
    ring=clip_poly(square_ring(sq), HALF-1.0)
    ring=dedupe(simplify(ring,0.6))
    if len(ring)>=3: plazas.append(dict(name='Майдан Свободи', kind='plaza', points=ring, osm=2079658))
    # dedupe buildings by osm/centroid
    buildings.sort(key=lambda b:b['height'], reverse=True)
    # spawns
    blue=(120,-80); red=(-100,100); cap=(0,0)
    plan=dict(size=W, blue=blue, red=red, capture=cap, buildings=buildings, roads=roads, parks=parks, plazas=plazas)
    json.dump(plan,open('D:/WAR/MapData/kharkiv_plan.json','w',encoding='utf-8'),ensure_ascii=False,indent=1)
    # preview
    S=3.0; Wp=960; Hp=960; off=Wp/2
    img=Image.new('RGB',(Wp,Hp),(25,27,24)); dr=ImageDraw.Draw(img)
    def px(p): return (off+p[0]*S, off-p[1]*S)
    for r in roads:
        dr.line([px(p) for p in r['points']],fill=(58,58,60),width=max(2,int(r['width']*S)))
    for p in plazas:
        dr.polygon([px(q) for q in p['points']],fill=(76,72,58),outline=(190,170,100))
    for p in parks:
        dr.polygon([px(q) for q in p['points']],fill=(34,58,38),outline=(60,100,60))
    for b in buildings:
        col=(150,140,120)
        if b['style']=='Derzhprom': col=(205,85,60)
        elif b['style']=='University': col=(80,150,235)
        elif b['style']=='Hotel': col=(180,140,70)
        elif b['style']=='Civic': col=(120,130,130)
        dr.polygon([px(q) for q in b['points']],fill=col,outline=(220,210,190))
    for v in range(-120,121,40):
        dr.line([px((v,-130)),px((v,130))],fill=(42,44,40),width=1)
        dr.line([px((-130,v)),px((130,v))],fill=(42,44,40),width=1)
    for name,p,col in [('B',blue,(50,130,255)),('R',red,(255,60,50)),('C',cap,(255,210,50))]:
        x,z=px(p); dr.ellipse([x-7,z-7,x+7,z+7],fill=col); dr.text((x+9,z-6),name,fill=col)
    img.save('D:/WAR/MapData/kharkiv_plan_preview.png')
    print('buildings',len(buildings),'roads',len(roads),'parks',len(parks),'plazas',len(plazas))
    print('spawns',blue,red,cap)
    print('building list:')
    for b in buildings[:30]: print(b['osm'],b['style'],b['height'],len(b['points']),b['name'].encode('unicode_escape').decode()[:50])
    print('square bbox',min(x for x,z in ring),max(x for x,z in ring),min(z for x,z in ring),max(z for x,z in ring))

main()
