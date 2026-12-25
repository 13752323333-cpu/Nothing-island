"""Blender 5.x, run in background with --factory-startup. Models face +Y."""
import bpy, math, random, struct
from math import sin, cos, pi, tau
from mathutils import Vector, Quaternion
from pathlib import Path
BASE=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
random.seed(82)
scene=bpy.context.scene
library={}
verts=[]; faces=[]; paints=[]; mats={}
def rgb(c): return tuple(bytes.fromhex(c))
def mat(c):
    if c not in mats:
        m=bpy.data.materials.new('ink.'+c)
        val=tuple((i/255)**2.2 for i in rgb(c))+(1,)
        m.diffuse_color=val
        m.use_nodes=True
        next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=val
        mats[c]=m
    return mats[c]
def face(ids,c,s=True):
    faces.append(tuple(ids));paints.append((c,s))
def save(name,pos):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    inks=list(dict.fromkeys(c for c,_ in paints))
    for c in inks:mesh.materials.append(mat(c))
    for f,(c,smooth) in zip(mesh.polygons,paints):
        f.material_index=inks.index(c);f.use_smooth=smooth
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj);obj.location=pos
    library[name]=(obj,inks)
    verts.clear();faces.clear();paints.clear()
def loft(c,rings,n=14, rot=None,o=(0,0,0),smooth=True):
    start=len(verts)
    for j,(x,y,z,rx,ry) in enumerate(rings):
        for i in range(n):
            a=tau*i/n
            p=Vector((x+rx*cos(a),y+ry*sin(a),z))
            verts.append((rot@p if rot else p)+Vector(o))
            if j:
                a=start+j*n+i; b=start+j*n+(i+1)%n
                face((a-n,b-n,b,a),c,smooth)
    k=len(verts)-n
    face(reversed(range(start,start+n)),c,False);face(range(k,k+n),c,False)
def ball(c,p,r,n=12,rot=None,smooth=True):
    if type(r)!=tuple:r=(r,r,r)
    rr=[]
    for i in range(n//2+1):
        a=pi*(i/(n//2)-.5)*.997
        rr.append((0,0,r[2]*sin(a),r[0]*cos(a),r[1]*cos(a)))
    loft(c,rr,n,rot,p,smooth)
def tube(c,p,q,r,t=None,n=10):
    d=Vector(q)-Vector(p)
    if not d.length:return
    t=r if t is None else t
    loft(c,[(0,0,0,r,r),(0,0,d.length,t,t)],n,d.to_track_quat('Z','Y'),p)
def beam(c,p,q,r,t=None):
    tube(c,p,q,r,t,4)
def ring(c,p,R,r,normal=(0,0,1),n=24):
    rot=Vector(normal).to_track_quat('Z','Y')
    def v(a):return Vector(p)+rot@Vector((R*cos(a),R*sin(a),0))
    for j in range(n):tube(c,v(tau*j/n),v(tau*(j+1)/n),r,n=6)
def cloth(c,rows):
    base=len(verts)
    for j,row in enumerate(rows):
        verts.extend(row)
        if j:
            a=base+2*j
            face((a-2,a-1,a+1,a),c)
cream='FFF6D9'; white='FFFEF3'; peach='F49C79';red='DE553D'; golden='F7AD39';ink='34334B';blue='246584';aqua='43B7B2';umber='854742';dusk='473554';wood='9D6250'
# A little courier hare carrying a seed satchel, with movable ears, paws and scarf.
ball('F5BB63',(0,0,.62),(.36,.3,.42),18)
loft('EF8938',[(0,0,.3,.37,.32),(0,0,.38,.4,.34),(0,0,.87,.34,.27)],24)
loft(golden,[(0,0,.33,.382,.336),(0,0,.37,.405,.35)],24)
ball(white,(0,0,1.22),(.49,.413,.456),24)
for side in (-1,1):
    x=side*.18
    ball(ink,(x,.384,1.225),(.039,.033,.063))
    ball(white,(x-.009,.41,1.247),.011,8)
    ball(peach,(side*.27,.336,1.134),(.077,.033,.034))
    tube(umber,(side*.18,-.215,.87),(side*.225,-.3,.52),.043)
ball(umber,(0,.419,1.164),(.031,.02,.02))
ball(white,(0,-.307,.33),(.13,.11,.119))
ball('197688',(0,-.31,.638),(.29,.133,.243),16)
ball('46B9AE',(0,-.35,.724),(.286,.114,.137),16)
ball(golden,(0,-.474,.655),(.056,.026,.056))
ball(red,(0,0,.925),(.457,.392,.138),22)
ball('FF8552',(0,-.015,.966),(.451,.385,.095),22)
ball(red,(.308,-.259,.938),.129)
ball(golden,(0,.384,.872),.082)
save('Hare',(0,0,0))
for side,suffix in [(-1,'L'),(1,'R')]:
    a=Quaternion((0,1,0),side*.24)
    ball(white,(side*.084,0,.28),(.124,.098,.414),18,a)
    ball('FEB09A',(side*.1,.06,.347),(.077,.047,.281),14,a)
    if side==1:
        tube(aqua,(.028,0,.109),(.056,0,.181),.129)
        ball(golden,(.16,-.056,.147),.047)
    save('Ear'+suffix,(side*.178,0,1.51))
    ball('FFCF75',(side*.043,0,-.088),(.111,.12,.18))
    ball(cream,(side*.057,0,-.244),(.103,.103,.115))
    save('Arm'+suffix,(side*.327,0,.787))
    ball(cream,(0,0,-.114),(.14,.119,.176))
    ball('82464A',(0,.04,-.227),(.138,.178,.112))
    save('Boot'+suffix,(side*.164,0,.35))
for k in range(2):
    for j in range(12):
        def ends(i):
            t=i/12
            x=t*(.52-.5*k)+.065*sin(5*t)
            y=-(1.13-.3*k)*t
            z=-.25*t+.154*sin(6*t)-.109*k
            return [(x-.069,y,z+.046),(x+.069,y,z-.046)]
        cloth('FFE49A' if j in (9,10) else red,[ends(j),ends(j+1)])
save('Ribbon',(.32,-.313,.93))
# Kite made from curved, ribbed leaf panels
for side in (-1,1):
    def edge(u,v):
        return (side*u*2.19,.89-u*1.35-v*1.55*(1-u**2)**.65,.29*sin(u*pi)+.135*cos(v*pi)-.2*u)
    for j in range(10):
        for k in range(6):
            a,b=j/10,(j+1)/10
            d,e=k/6,(k+1)/6
            cloth(golden if j in (0,8) or k==5 else ['218D96','49C0B0','87DCC1','FFF3BF'][min(3,j//3)],[(edge(a,d),edge(b,d)),(edge(a,e),edge(b,e))])
        tube(cream,edge(j/10,0),edge((j+1)/10,0),.034)
    for a in [.2,.4,.6,.8]:
        tube(cream,edge(a,0),edge(a,1),.019)
    tube(umber,(0,0,-.46),edge(.6,.5),.028)
    ball(golden,edge(1,0),.073)
save('Kite',(0,0,2.51))
# Sculpted blossom canopies and old branches
for name,colors in [('Cherry',['E77B92','F28A95','FFAFAC','FFC5AC','FFD2B7']),('Maple',['D97439','EA8B3D','F5983D','FFB542','FFCE60']),('Laurel',['258782','329B86','54BA84','79CD82','ADDF81'])]:
    tube(dusk,(0,0,-.36),(-.24,0,1.85),.43,.225)
    tube(wood,(-.24,0,1.7),(.32,.13,3.65),.255,.11)
    for j in range(7):
        a=tau*j/7
        q=(cos(a)*1.38,sin(a)*1.38,2.36+.23*(j%3))
        v=(q[0]*1.33,q[1]*1.33,q[2]+.76)
        tube(umber,(-.18,0,1.63+j*.12),q,.173,.093)
        tube(wood,q,v,.107,.058)
        for k in range(5):
            b=a+2.4*k
            p=(v[0]+.684*cos(b),v[1]+.642*sin(b),v[2]+.31*k)
            ball(colors[min(k,4)],p,(1.22,1.12,.774),10,smooth=False)
        if name=='Cherry':
            for k in range(4):
                b=a+k*.125
                x,y=2.6*cos(b),2.6*sin(b)
                h=1.55+random.random()*1.6
                tube('D97978',(x,y,3.53),(x,y,h),.012,n=5)
                for m in range(4):ball(colors[m%4],(x,y,h+m*.211),(.087,.087,.157),6)
    for k in range(9):
        ball(colors[min(4,k//2+1)],(.73*cos(2.4*k),.73*sin(2.4*k),4.3+.191*k),(1.57,1.49,.87),10,smooth=False)
    save(name,(-10+['Cherry','Maple','Laurel'].index(name)*8,10,0))

# Lighthouse mill, four hand-stitched sails
loft('FFF0CC',[(0,0,-.45,2.3,2.3),(0,0,1,2.29,2.29),(0,0,7.58,1.52,1.52)],24)
for z,r,c in [(0,2.38,wood),(1,2.36,'E2AE77'),(6,1.83,umber),(6.23,1.79,golden),(7.26,1.74,red)]:
    tube(c,(0,0,z),(0,0,z+.16),r)
loft(blue,[(0,0,7.34,2.25,2.25),(0,0,7.78,1.77,1.77),(0,0,9.32,.37,.37),(0,0,9.87,.06,.06)],16)
ring(aqua,(0,0,7.43),2.19,.118)
ball(golden,(0,0,9.92),.237)
tube(wood,(0,0,9.8),(0,0,11),.045)
cloth(red,[((0,0,11),(0,0,10.27)),((1.95,0,10.58),(1.97,0,10.59))])
for j in range(8):
    a=tau*j/8
    x,y=1.89*sin(a),1.89*cos(a)
    tube(blue,(x,y,3.77),(x,y,4.8),.34)
    ball(blue,(x,y,4.82),.343)
    tube(wood,(x,y,3.73),(x,y,3.84),.446)
ball(umber,(0,-2.14,.83),(.77,.273,1.48))
for x in (-.93,.93):
    beam(wood,(x,-2.18,0),(x,-2.18,2.38),.12)
    ball(golden,(x,-2.28,1.73),.196)
save('Mill',(9,0,0))
for i in range(4):
    a=i*pi/2+.34
    def vane(r,s):return (r*cos(a)-s*sin(a),0,r*sin(a)+s*cos(a))
    beam(wood,vane(0,0),vane(5.64,0),.148,.093)
    for k in range(9):
        r=1.16+k*.49
        cloth('F8AE4A' if k in (0,7) else cream,[(vane(r,0),vane(r,.45+.16*r)),(vane(r+.49,0),vane(r+.49,.45+.16*(r+.49)))])
        beam(wood,vane(r,0),vane(r,.45+.16*r),.027)
    beam(wood,vane(1.16,.636),vane(5.57,1.34),.038)
ball(red,(0,0,0),.53)
ball(golden,(0,-.363,0),.32)
save('Sails',(9,-2.47,6.59))
# Wind bells
for x in (-1.69,1.69):
    tube(umber,(x,0,-.39),(x,0,5.08),.221,.161)
    for z,c in [(0,blue),(.37,golden),(3.65,golden),(4.56,red)]:tube(c,(x,0,z),(x,0,z+.24),.26)
beam(wood,(-2.15,0,3.83),(2.15,0,3.83),.191)
for i in range(-5,5):
    beam(blue,(i*.59,0,4.76+.034*i*i),((i+1)*.59,0,4.76+.034*(i+1)**2),.33)
    beam(golden,(i*.59,-.23,4.62+.034*i*i),((i+1)*.59,-.23,4.62+.034*(i+1)**2),.055)
for x in (-.96,0,.96):
    tube(umber,(x,0,4),(x,0,3.43),.03)
    loft(golden,[(x,0,2.75,.393,.393),(x,0,3.09,.26,.26),(x,0,3.44,.17,.17)])
    ball(red,(x,0,2.69),.114)
    cloth(red,[((x-.083,0,2.69),(x+.083,0,2.69)),((x-.048,-.14,1.91),(x+.14,-.14,1.83))])
save('Chimes',(-6,0,0))
# Sky compass
for j in range(3):
    tube(['40617E','48B7B6','F5C06B'][j],(0,0,j*.23-.2),(0,0,j*.23+.05),2.5-j*.33,n=28)
ring(golden,(0,0,3.73),3.36,.18,(0,1,0),56)
ring(cream,(0,0,3.73),2.98,.048,(0,1,0),56)
for j in range(12):
    a=j*tau/12
    ball(cream,(3.36*cos(a),0,3.73+3.36*sin(a)),.215)
    tube(blue,(3.53*cos(a),0,3.73+3.53*sin(a)),(4.09*cos(a),0,3.73+4.09*sin(a)),.166,.006)
save('Halo',(-15,0,0))
ball('FFFDCA',(0,0,0),(.29,.29,.377))
for i in range(4):
    a=tau*i/4
    ball('FBA438',(.29*cos(a),.29*sin(a),-.043),(.109,.092,.31),8,Quaternion((sin(a),-cos(a),0),.58))
tube(golden,(0,0,-.189),(0,0,-.71),.083,.012)
ball(white,(0,0,.556),.074,8)
save('Seed',(2,0,1))
ball('606489',(0,0,0),(1.12,1.36,.62),8,smooth=False)
save('Basalt',(6,0,0))
ball('D1CCBC',(0,0,0),(1.12,1.36,.51),10, smooth=False)
save('Stone',(4,0,0))
ball('FFFAE6',(0,0,0),(.073,.05,.038),6)
save('Petal',(2,0,2))
for i in range(12):
    ball('FFF9E9',((i%4-1.5)*2.83,sin(i*2.4)*2,random.uniform(-.5,1.72)),(3.82,3.36,random.uniform(1.55,3.6)),14)
save('Cloud',(0,26,0))
# White, long-tailed swifts
ball(cream,(0,0,0),(.1,.49,.115),10)
for d in (-1,1):
    cloth(white,[((0,.21,0),(0,-.25,0)),((d*.53,.18,.19),(d*.57,-.21,.146)),((d*1.18,-.32,.087),(d*1.17,-.39,.074))])
    tube(white,(0,-.32,0),(d*.25,-.93,.123),.072,.006)
save('Swift',(2,0,3))
# Tiny custom, indexed vertex-colour mesh archive shared by the Unity and WebGL players.
import json, zlib
out=BASE.parent/'Assets'/'Resources'
def export():
    with (out/'Meadow.bytes').open('wb') as f:
        f.write(struct.pack('<I',len(library)))
        for name,(obj,inks) in library.items():
            me=obj.data;me.calc_loop_triangles()
            data=bytearray();indices=[];mapping={}
            for t in me.loop_triangles:
                for ix in t.vertices:
                    v=me.vertices[ix]
                    normal=v.normal if t.use_smooth else t.normal
                    key=(ix,t.material_index,tuple(round(c*32) for c in normal))
                    if key not in mapping:
                        mapping[key]=len(mapping)
                        x,y,z=v.co
                        c=rgb(inks[t.material_index])
                        k=.48*normal.x+.33*normal.y+.81*normal.z
                        if name.startswith('Field') or name=='Seed':k=.83
                        if name.startswith('Grass'):k=.91 if z>0 else .52
                        shade=.74+.29*max(-.63,k)
                        col=tuple(max(0,min(255,round(c[j]*shade+max(0,1-shade)*[0,23,74][j]))) for j in range(3))
                        data+=struct.pack('<fff4B',x,z,y,*col,255)
                    indices.append(mapping[key])
            f.write(struct.pack('<16sII',name.encode(),len(mapping),len(indices)))
            f.write(data);f.write(struct.pack('<%dI'%len(indices),*indices))
    print(len(library),'models,', (out/'Meadow.bytes').stat().st_size,'bytes')
exec((BASE/'world.py').read_text(encoding='utf8'))
export()
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Meadow.blend'),compress=True)
