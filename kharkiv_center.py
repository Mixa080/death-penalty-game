import bpy, bmesh, math, random, sys
from mathutils import Vector
random.seed(7)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
B={}  # material -> (verts,faces)
def mat(n,rgb,em=0,rough=0.9):
    m=bpy.data.materials.new(n); m.use_nodes=True
    p=m.node_tree.nodes['Principled BSDF']
    lin=[(c/255)**2.2 for c in rgb]+[1]
    p.inputs['Base Color'].default_value=lin; p.inputs['Roughness'].default_value=rough
    if em: p.inputs['Emission Color'].default_value=lin; p.inputs['Emission Strength'].default_value=em
    B[n]=(m,[],[])
for n,c in dict(wall=(196,190,176),wall2=(181,176,164),trim=(214,209,197),glass=(46,56,66),frame=(120,118,112),
 roof=(92,94,96),snow=(226,230,235),ground=(207,213,220),road=(98,102,108),walk=(166,170,174),mark=(214,208,170),
 pine=(52,74,62),trunk=(74,58,44),olive=(92,100,62),dark=(40,42,40),khaki=(120,112,80),skin=(190,150,120),
 sand=(168,148,108),h1=(160,140,124),h2=(142,150,152),red=(150,66,52),select=(90,255,120),car=(70,96,122)).items():
    mat(n,c,em=(1.6 if n=='select' else 0))
mat('lit',(255,190,100),em=1.4)
def quad(m,pts):
    _,V,F=B[m]; i=len(V); V.extend(pts); F.append(tuple(range(i,i+len(pts))))
def box(m,cx,cy,z0,sx,sy,h,a=0.0):
    c,s=math.cos(a),math.sin(a)
    P=[(cx+x*c-y*s,cy+x*s+y*c,z) for z in (z0,z0+h) for x,y in ((-sx/2,-sy/2),(sx/2,-sy/2),(sx/2,sy/2),(-sx/2,sy/2))]
    for f in ((0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)): quad(m,[P[i] for i in f])
def pol(r,t): return (r*math.sin(math.radians(t)), r*math.cos(math.radians(t)))

# ---------- Derzhprom ----------
FH=4.7; R0=118
vols=[]  # (cx,cy,sx,sy,z0,z1,a,mat)
def vol(cx,cy,sx,sy,z0,z1,a,m='wall'): vols.append((cx,cy,sx,sy,z0,z1,a,m))
def radial(t,r0,r1,w,fl,m='wall'):
    x,y=pol((r0+r1)/2,t); vol(x,y,w,r1-r0,0,fl*FH,-math.radians(t),m)
def link(t1,r1,t2,r2,d,z0,z1,m='wall2'):
    p=Vector(pol(r1,t1)); q=Vector(pol(r2,t2)); c=(p+q)/2; v=q-p
    vol(c.x,c.y,v.length,d,z0,z1,math.atan2(v.y,v.x),m)
# central block (symmetrical)
for s in (-1,1):
    t=13*s
    radial(t,R0,R0+22,17,11)
    radial(t,R0+22,R0+42,19,13,'wall2')
    radial(t+0.4*s,R0+42,R0+68,16,10)
    radial(t-4.2*s,R0+27,R0+37,6,12,'trim')   # stair towers
    radial(t,R0+7,R0+16,21,9,'trim')
radial(0,R0+34,R0+66,18,9)
radial(0,R0+30,R0+35,10,11,'trim')
link(-13,R0+52,0,R0+52,15,0,8*FH); link(0,R0+52,13,R0+52,15,0,8*FH)
# side blocks
for s in (-1,1):
    for off,r0,fl in ((34,R0+2,9),(46,R0+26,7),(58,R0,6)):
        t=off*s; fl2=fl+2 if off==34 else fl+1
        radial(t,r0,r0+22,16,fl)
        radial(t,r0+22,r0+40,18,fl2,'wall2')
        radial(t,r0+40,R0+70,15,fl-1 if off!=46 else fl)
    link(34*s,R0+50,46*s,R0+50,14,0,7*FH); link(46*s,R0+50,58*s,R0+50,14,0,6*FH)
    radial(29.8*s,R0+25,R0+34,6,11,'trim')
    # skybridges over the two radial streets
    for r,a,b in ((R0+30,2,4),(R0+57,4,7)):
        link(13*s,r,34*s,r,7,a*FH,b*FH,'trim')
    link(13*s,R0+12,34*s,R0+12,5,2*FH,3*FH,'trim')

# ---------- landmarks (+x north, -y east) ----------
for n,c in dict(uni=(206,200,186),coop=(188,184,176),hotel=(203,170,140),oda=(214,196,162),acad=(186,150,120),palace=(208,186,140),stone=(150,146,140),bronze=(74,82,70),blue=(62,110,190),cap=(255,205,60),grass=(198,205,208)).items():
    mat(n,c,em=(1.5 if n=='cap' else 0))
def b(x,y,w,d,fl,m,a=0.0,z=0): vol(x,y,w,d,z,z+fl*FH,a,m)
# Karazin main building (north side), front faces -x
b(150,-85,30,40,14,'uni'); b(150,-85,18,22,3,'uni',z=14*FH)
for s in (-1,1):
    b(148,-85+s*36,24,32,10,'uni'); b(143,-85+s*62,42,20,8,'uni')
# North building (former House of Cooperation)
b(188,62,26,62,8,'coop'); b(188,62,30,24,11,'coop')
for s in (-1,1): b(165,62+s*40,62,18,7,'coop')
# Hotel Kharkiv (south side)
b(-148,-70,24,34,11,'hotel')
for s in (-1,1):
    b(-146,-70+s*34,20,34,7,'hotel'); b(-133,-70+s*59,46,16,7,'hotel')
# Regional administration, east end of the square
b(0,-572,104,22,6,'oda'); b(0,-570,32,30,7,'oda')
for s in (-1,1): b(s*55,-560,18,46,6,'oda')
# former military academy (north side of the rectangle)
for y in (-230,-345): b(100,y,24,100,5,'acad'); b(96,y,28,24,6,'acad')
b(122,-288,20,30,4,'acad')
# Children's palace (south-east corner)
b(-98,-478,24,86,4,'palace'); b(-101,-478,30,26,5,'palace')
for s in (-1,1): b(-125,-478+s*34,34,18,3,'palace')
def inside(p,skip):
    for i,(cx,cy,sx,sy,z0,z1,a,m) in enumerate(vols):
        if i==skip or not (z0-0.1<p[2]<z1-0.1): continue
        dx,dy=p[0]-cx,p[1]-cy; c,s=math.cos(a),math.sin(a)
        if abs(dx*c+dy*s)<sx/2-0.05 and abs(-dx*s+dy*c)<sy/2-0.05: return True
    return False
for i,(cx,cy,sx,sy,z0,z1,a,m) in enumerate(vols):
    box(m,cx,cy,z0,sx,sy,z1-z0,a)
    c,s=math.cos(a),math.sin(a)
    def W(u,v): return (cx+u*c-v*s, cy+u*s+v*c)
    # faces: (normal local, tangent, half-depth, length)
    for nx,ny,half,L in ((0,-1,sy/2,sx),(0,1,sy/2,sx),(1,0,sx/2,sy),(-1,0,sx/2,sy)):
        tx,ty=-ny,nx
        def P(u,d,z): x,y=W(nx*(half+d)+tx*u, ny*(half+d)+ty*u); return (x,y,z)
        def panel(mt,u0,u1,za,zb,d):
            quad(mt,[P(u0,d,za),P(u1,d,za),P(u1,d,zb),P(u0,d,zb)])
        n=max(1,int((L-1.2)/3.1)); bw=(L-1.2)/n
        stair = m=='trim' and L<12
        fl=int(round((z1-z0)/FH))
        for k in range(n):
            u=-L/2+0.6+bw*(k+0.5)
            if stair:
                if not inside(P(u,0.4,(z0+z1)/2),i): panel('glass',u-0.7,u+0.7,z0+2,z1-2.5,0.07)
                continue
            for f in range(fl):
                zb=z0+f*FH
                if inside(P(u,0.4,zb+2.3),i): continue
                h0,h1=(0.5,4.1) if (z0==0 and f==0) else (1.15,3.75)
                gm='lit' if random.random()<0.035 else 'glass'
                panel(gm,u-bw*0.38,u+bw*0.38,zb+h0,zb+h1,0.07)
                panel('frame',u-0.07,u+0.07,zb+h0,zb+h1,0.1)
                panel('frame',u-bw*0.38,u+bw*0.38,zb+h1-0.85,zb+h1-0.72,0.1)
                panel('trim',u-bw*0.42,u+bw*0.42,zb+h0-0.22,zb+h0,0.22)
        # cornice + parapet, only where exposed
        seg=max(1,int(L/3)); w=L/seg
        for k in range(seg):
            u=-L/2+w*(k+0.5)
            if inside(P(u,0.3,z1-0.5),i): continue
            x,y,_=P(u,-0.1,0); ang=a+math.atan2(ty,tx)
            box('trim',x,y,z1-0.35,w+0.05,0.8,1.3,ang)
            x,y,_=P(u,-0.1,0); box('snow',x,y,z1+0.95,w,0.7,0.18,ang)
    # roof
    box('snow' if i%3 else 'roof',cx,cy,z1,sx-1.4,sy-1.4,0.25,a)
    if sx>9 and sy>9 and m!='trim':
        for _ in range(4):
            x,y=W(random.uniform(-sx/3,sx/3),random.uniform(-sy/3,sy/3))
            if inside((x,y,z1+1),i): continue
            w,d,h=random.uniform(1.5,4),random.uniform(1.5,4),random.uniform(1,2.6)
            box('wall2',x,y,z1,w,d,h,a); box('snow',x,y,z1+h,w+.3,d+.3,.25,a)
# entrances
for t,r in ((-13,R0),(13,R0),(-34,R0+2),(34,R0+2),(-58,R0),(58,R0),(0,R0+34)):
    x,y=pol(r-1.6,t); a=-math.radians(t)
    box('trim',x,y,4.3,11,3.4,0.6,a); box('snow',x,y,4.9,11,3.4,.2,a)
    for k in (-4.5,0,4.5): box('trim',x+k*math.cos(a)-(-1.3)*0,y+k*math.sin(a),0,0.7,0.7,4.3,a)

# ---------- environment ----------
box('ground',0,-180,-3,1900,1600,3)
def ring(m,r0,r1,t0,t1,z,n=90):
    for k in range(n):
        a=t0+(t1-t0)*k/n; b=t0+(t1-t0)*(k+1)/n
        quad(m,[(*pol(r0,a),z),(*pol(r1,a),z),(*pol(r1,b),z),(*pol(r0,b),z)])
def road(x0,y0,x1,y1,w,z=.14,line=True):
    dx,dy=x1-x0,y1-y0; L=math.hypot(dx,dy); a=math.atan2(dy,dx)
    box('road',(x0+x1)/2,(y0+y1)/2,0,L,w,z,a)
    if line:
        for k in range(int(L//10)):
            t=(k*10+5)/L; box('mark',x0+dx*t,y0+dy*t,z+.04,4,.45,.04,a)
ring('walk',99,R0+3,-70,70,.05); ring('road',76,99,-180,180,.1,180)
ring('walk',70,76,-180,180,.12,180); ring('road',R0+88,R0+104,-80,80,.1)
for t in range(-180,180,6): ring('mark',87.2,87.8,t,t+2.5,.15,3)
for t in (-23.5,23.5):
    x,y=pol(185,t); box('road',x,y,0.1,15,190,.1,-math.radians(t))
# rectangle of the square
box('walk',0,-310,0,132,440,.16)
road(-54,-92,-54,-538,18,.2); road(54,-92,54,-538,18,.2)
road(-250,-534,250,-534,16,.22,False)
road(0,-612,0,-612.1,1,.1,False); road(-300,-622,300,-622,22)          # Sumska
road(-92,-30,-330,40,24)                        # Nauky avenue
road(84,-20,330,-20,14)
for y in range(-130,-500,-45):
    for x in (-24,24): box('grass',x,y,.16,26,30,.08)
def pine(x,y,s):
    box('trunk',x,y,0,.7*s,.7*s,2*s)
    for k,w in enumerate((5,3.9,2.8,1.6)):
        box('pine',x,y,(1.6+k*1.5)*s,w*s,w*s,1.2*s); box('snow',x,y,(2.8+k*1.5)*s,w*s*.7,w*s*.7,.25*s)
for _ in range(210):
    r=random.uniform(6,66); t=random.uniform(-180,180); x,y=pol(r,t)
    if abs(x)<9 or abs(y-8)<6 or y<-62: continue
    pine(x,y,random.uniform(.7,1.15))
box('walk',0,0,.13,12,130,.1); box('walk',0,8,.07,140,8,.1)
for t in range(-90,91,9):
    x,y=pol(73,t); box('dark',x,y,0,.35,.35,6); box('lit',x,y,6,1,1,.5)
def truck(x,y,a,body='olive'):
    c,s=math.cos(a),math.sin(a)
    def L(m,u,v,z,sx,sy,h): box(m,x+u*c-v*s,y+u*s+v*c,z,sx,sy,h,a)
    L(body,2.4,0,1,2.4,3,2.3); L('glass',3.65,0,2.2,.15,2.5,.8); L(body,-1.3,0,1.1,4.6,3.1,.7)
    L('khaki',-1.3,0,1.8,4.4,3,1.8); L('snow',-1.3,0,3.6,4.2,2.6,.15)
    for u in (2.5,-.4,-2.6):
        for v in (-1.6,1.6): L('dark',u,v,0,1.4,.6,1.3)
def apc(x,y,a):
    c,s=math.cos(a),math.sin(a)
    def L(m,u,v,z,sx,sy,h): box(m,x+u*c-v*s,y+u*s+v*c,z,sx,sy,h,a)
    L('olive',0,0,.8,7.6,3.4,1.5); L('olive',3.9,0,1,1,2.8,.9); L('olive',-.3,0,2.3,2.8,2.4,1)
    L('dark',2.6,0,2.8,3.6,.3,.3)
    for u in (-2.8,-.95,.95,2.8):
        for v in (-1.8,1.8): L('dark',u,v,0,1.5,.6,1.4)
def man(x,y):
    box('dark',x,y,0,.8,.55,1); box('olive',x,y,1,1.1,.7,1.2); box('skin',x,y,2.2,.6,.6,.55)
    box('khaki',x,y,2.65,.8,.8,.3); box('dark',x+.65,y+.2,1.5,.2,1.5,.2)
def select(x,y,r):
    for k in range(28):
        if k%7>4: continue
        a=k/28*6.283; box('select',x+r*math.cos(a),y+r*math.sin(a),.3,r*.22,.28,.12,a+1.571)
for t in (-52,-44,-8,38):
    x,y=pol(93,t); truck(x,y,-math.radians(t))
for t in (12,19,26):
    x,y=pol(83,t); apc(x,y,-math.radians(t)); select(x,y,5.6)
for gx,gy in ((-30,101),(20,106),(-63,80),(-3,77)):
    for k in range(7):
        x=gx+(k%4)*2.6+random.uniform(-.6,.6); y=gy+(k//4)*3+random.uniform(-.6,.6)
        man(x,y)
        if gx in(-30,-3): select(x,y,1.3)
for t in (-20,20,-27,27):
    for k in range(-4,5):
        x,y=pol(102,t+k*.85); box('sand',x,y,0,1.6,1,.9,-math.radians(t+k*.85))
def house(x,y,w,d,h,a,m):
    box(m,x,y,0,w,d,h,a); box('snow',x,y,h,w+.6,d+.6,.6,a)
    c,s=math.cos(a),math.sin(a)
    for side in (-1,1):
        for f in range(int(h//3.4)):
            for k in range(int(w//3.6)):
                u=-w/2+2.2+k*3.6; v=side*(d/2+.06)
                box('glass',x+u*c-v*s,y+u*s+v*c,1+f*3.4,1.4,.12,1.7,a)
taken=[(v[0],v[1],max(v[2],v[3])/2+6) for v in vols]
def free(x,y,r): return all(math.hypot(x-p,y-q)>r+s for p,q,s in taken)
def onroad(x,y,r):
    if -82-r<x<82+r and -600<y<-80: return True
    if math.hypot(x,y)<R0+110+r and (y>-95 or math.hypot(x,y)<100+r): return True
    if abs(y+622)<14+r or abs(y+534)<10+r or (abs(y+20)<9+r and x>80) : return True
    if x<-85 and abs(y-(-30-(x+92)*0.294))<15+r: return True
    return False
garden=lambda x,y: -235<x<-72 and -430<y<-150
# Shevchenko garden
box('grass',-153,-290,.1,160,280,.1)
for x0,y0,x1,y1 in ((-233,-290,-72,-290),(-153,-430,-153,-150),(-233,-430,-72,-150),(-233,-150,-72,-430)):
    dx,dy=x1-x0,y1-y0; box('walk',(x0+x1)/2,(y0+y1)/2,.2,math.hypot(dx,dy),6,.06+random.random()*.08,math.atan2(dy,dx))
for _ in range(520):
    x,y=random.uniform(-232,-75),random.uniform(-428,-153)
    if abs(x+153)<6 or abs(y+290)<6 or math.hypot(x+105,y+290)<16 or abs((x+153)*280-(y+290)*161)<1900 or abs((x+153)*280+(y+290)*161)<1900: continue
    pine(x,y,random.uniform(.8,1.25))
def statue(x,y,h):
    for k,(w,hh) in enumerate(((10,1.5),(6,2))): box('stone',x,y,sum((1.5,2)[:k]),w,w,hh)
    box('stone',x,y,3.5,3.4,3.4,h); box('bronze',x,y,3.5+h,2,1.5,4); box('bronze',x,y,7.5+h,1.2,1.2,1.2)
statue(-105,-290,9)    # Shevchenko
statue(104,-150,4)     # Karazin
# columns of the administration portico and flag
for x in range(-13,14,5): box('trim',x,-553.5,0,1.8,1.8,20)
box('trim',0,-553.5,20,31,4,2.5)
box('dark',0,-570,33,.4,.4,12); box('blue',3,-570,43,6,.2,2); box('cap',3,-570,41,6,.2,2)
# spire on the university
box('dark',150,-85,17*FH,.6,.6,16)
# metro entrances
for x,y in ((-70,-105),(70,-105),(-68,-505),(68,-505),(40,93)):
    box('glass',x,y,0,7,11,3.2); box('trim',x,y,3.2,8,12,.5); box('cap',x,y,3.7,2,2,.4)
# city blocks around
for gx in range(-430,440,54):
    for gy in range(-760,400,47):
        x,y=gx+random.uniform(-7,7),gy+random.uniform(-6,6)
        if garden(x,y) or not free(x,y,24) or onroad(x,y,24): continue
        if random.random()<.2:
            for _ in range(9): pine(x+random.uniform(-18,18),y+random.uniform(-16,16),random.uniform(.8,1.2))
            continue
        w,d=random.uniform(30,46),random.uniform(13,20); ang=random.choice((0,math.pi/2))
        house(x,y,w,d,random.choice((10.5,14,14,17.5)),ang,random.choice(('h1','h2','wall2','red','palace','coop')))
# street lamps, traffic, squads on the rectangle
for y in range(-110,-520,-34):
    for x in (-42,42): box('dark',x,y,0,.35,.35,6); box('lit',x,y,6,1,1,.5)
for y in (-140,-250,-420): truck(-54,y,1.5708,random.choice(('car','h2','red')))
for y in (-190,-370): truck(54,y,-1.5708)
for y in (-200,-222,-244): apc(-12,y,1.5708); select(-12,y,5.6)
for gx,gy in ((8,-160),(-14,-355),(10,-470),(22,-300)):
    for k in range(8):
        x=gx+(k%4)*2.6+random.uniform(-.6,.6); y=gy+(k//4)*3+random.uniform(-.6,.6); man(x,y); select(x,y,1.3) if gy!=-300 else None
for x in range(-700,0,1): pass
for x in (-220,-130,70,190): truck(x,-622,0,random.choice(('car','h2','red')))
# capture points
for x,y in ((0,8),(0,-305),(0,-505)):
    for k in range(40):
        if k%10>6: continue
        t=k/40*6.283; box('cap',x+13*math.cos(t),y+13*math.sin(t),.45,2.2,.6,.2,t+1.571)
    box('dark',x,y,0,.5,.5,13); box('cap',x+2.6,y,9.5,4.8,.25,3)
for n,(m,V,F) in B.items():
    if not V: continue
    me=bpy.data.meshes.new(n); me.from_pydata(V,[],F); me.materials.append(m); me.update()
    sc.collection.objects.link(bpy.data.objects.new(n,me))

# ---------- light, camera ----------
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True
bg=w.node_tree.nodes['Background']; bg.inputs[0].default_value=(.42,.52,.68,1); bg.inputs[1].default_value=.65
sun=bpy.data.lights.new('s','SUN'); sun.energy=3.4; sun.color=(1,.86,.68); sun.angle=.02
so=bpy.data.objects.new('s',sun); sc.collection.objects.link(so)
so.rotation_euler=(math.radians(58),0,math.radians(-42))
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co
def aim(tx,ty,tz,az,el,scale):
    a,e=math.radians(az),math.radians(el)
    d=Vector((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    t=Vector((tx,ty,tz)); co.location=t+d*900; co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
    cam.ortho_scale=scale; cam.clip_end=3000
sc.render.engine='CYCLES'; sc.cycles.use_denoising=True; sc.cycles.max_bounces=4
sc.view_settings.view_transform='Standard'; sc.view_settings.exposure=-0.12
def render(name,W,H,spp,*view):
    aim(*view); sc.render.resolution_x=W; sc.render.resolution_y=H; sc.cycles.samples=spp
    sc.render.filepath='/home/claude/g/'+name; bpy.ops.render.render(write_still=True)
views={'main':(2200,1500,16,0,-215,10,-47,40,800),'draft2':(1200,820,8,0,-215,10,-47,40,800),'top':(1800,1200,12,-10,-225,0,-90,80,900),'hero':(1600,1000,16,25,-10,20,-32,34,500),'side':(1600,1000,16,0,130,15,-48,34,300),
       'front':(1600,900,16,0,140,25,0,20,300),'draft':(1200,750,10,0,112,10,28,38,345)}
for v in sys.argv[1:]:
    if v=='export':
        bpy.ops.wm.save_as_mainfile(filepath='/mnt/user-data/outputs/kharkiv_center.blend',compress=True)
        bpy.ops.export_scene.gltf(filepath='/mnt/user-data/outputs/kharkiv_center.glb')
    else: render(v+'.png',*views[v]) if v!='labels' else None

# label positions for the annotated map
import json
from bpy_extras.object_utils import world_to_camera_view as w2c
pts={'Держпром':(0,150,70),'Главный корпус ХНУ им. Каразина':(150,-85,85),'Северный корпус ХНУ':(188,62,55),'Гостиница «Харьков»':(-148,-70,54),'Площадь Свободы':(0,-270,2),'Сад Шевченко':(-175,-330,10),'Харьковская ОГА':(0,-572,36),'Бывшая военная академия':(100,-290,32),'Дворец детского творчества':(-98,-478,26),'ул. Сумская':(-190,-622,1),'пр. Науки':(-240,13,1)}
if 'labels' in sys.argv:
    aim(*views['top'][3:]); bpy.context.view_layer.update(); out={}
    for k,p in pts.items():
        v=w2c(sc,co,Vector(p)); out[k]=(v.x*1800,(1-v.y)*1200)
    json.dump(out,open('/home/claude/g/labels.json','w'),ensure_ascii=False)
