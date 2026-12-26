"""Muguet | measured orthographic bust. Coordinates in plate pixels (X, depth, row).
blender -b --factory-startup -t 10 -P muguet.py -- Build/Muguet [--final] [--references front.png right.png]
"""
import bpy, bmesh, numpy as np, math, sys, os, json, time
from pathlib import Path
from math import sin,cos,sqrt,exp,pi,tau,radians,atan2
from mathutils import Vector as V, Matrix
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]).resolve();out.mkdir(exist_ok=True,parents=True)
final='--final' in args
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
def group(name):
    c=bpy.data.collections.new(name);scene.collection.children.link(c);return c
game=group("01  |  Muguet  •  game mesh")
studio=group("02  |  Portrait studio")
paths=group("03  |  Bevels and guides")
clay=group("04  |  High sculpt")
paths.hide_render=paths.hide_viewport=True
clay.hide_render=clay.hide_viewport=True
unit=.0015
def vec(p):return V((p[0]*unit,(p[1]-632)*unit,(473-p[2])*unit))
def lin(h):
    if isinstance(h,str):h=int(h,16)
    return np.array([(((h>>i&255)/255+.055)/1.055)**2.4 for i in (16,8,0)])
def mix(a,b,x):return a+(b-a)*max(0,min(1,x))
def node(tree,kind,x=0,y=0):
    n=tree.nodes.new('ShaderNode'+kind);n.location=(x,y);return n
mats=[]
for i,name in enumerate(['Peony  •  skin','Peridot  •  eyes','Moonmilk  •  hair','Meadow  •  silk & amber']):
    ma=bpy.data.materials.new(name);ma.use_nodes=True;tr=ma.node_tree
    bs=tr.nodes.get("Principled BSDF")
    a=node(tr,'VertexColor',-650,300);a.layer_name='Tint'
    tr.links.new(a.outputs[0],bs.inputs['Base Color'])
    t=node(tr,'VertexColor',-900,-130);t.layer_name='Finish'
    split=node(tr,'SeparateColor',-630,-110)
    tr.links.new(t.outputs[0],split.inputs[0])
    for j,prop in enumerate(['Roughness','Metallic','Emission Strength']):tr.links.new(split.outputs[j],bs.inputs[prop])
    tr.links.new(a.outputs[0],bs.inputs["Emission Color"])
    bs.inputs['Specular IOR Level'].default_value=[.24,.39,.34,.31][i]
    if i==0:
        bs.inputs['Subsurface Weight'].default_value=.075;bs.inputs['Subsurface Scale'].default_value=.004
    if i==2:
        bs.inputs['Anisotropic'].default_value=.47
    if i==3:
        bs.inputs['Sheen Weight'].default_value=.13
    mats.append(ma)
B=[[] for _ in mats]
class Part:
    def __init__(self,k,name):
        self.name=name;self.k=k;self.v=[];self.col=[];self.prop=[];self.fs=[];self.uv=[];self.seams=[];self.keys={}
        B[k].append(self)
    def pt(self,p,c,finish=None):
        self.v.append(vec(p));self.col.append(lin(c) if isinstance(c,(str,int)) else c)
        self.prop.append(finish or [(.54,0,.09),(.39,0,.13),(.43,0,.06),(.53,0,.055)][self.k])
        return len(self.v)-1
    def strip(self,r,t=True,rev=False):
        m=len(r[0]);n=len(r)
        for i in range(n-1):
            for j in range(m if t else m-1):
                f=(r[i][j],r[i][(j+1)%m],r[i+1][(j+1)%m],r[i+1][j])
                self.fs.append(f[::-1] if rev else f)
            if t:self.seams.append((r[i][0],r[i+1][0]))
    def build(self):
        me=bpy.data.meshes.new(self.name);me.from_pydata(self.v,[],self.fs);me.update()
        o=bpy.data.objects.new(self.name,me);game.objects.link(o);me.materials.append(mats[self.k]);self.o=o
        for nm,arr in [('Tint',self.col),('Finish',self.prop)]:
            a=me.color_attributes.new(name=nm,type='FLOAT_COLOR',domain='POINT')
            a.data.foreach_set("color",np.column_stack((arr,np.ones(len(arr)))).astype('f').ravel())
        if self.k==2:
            attr=me.attributes.new(name='Fibre',type='FLOAT_VECTOR',domain='POINT')
            for i,data in enumerate(attr.data):
                angle=tau*(i%self.steps)/self.steps if hasattr(self,'steps') else 0
                data.vector=(cos(angle),sin(angle),i/len(self.v)*.046)
        seam={tuple(sorted(pair)) for pair in self.seams}
        for e in me.edges:
            if e.key in seam:e.use_seam=True
        bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        bm.to_mesh(me);bm.free();me.update()
        for p in me.polygons:p.use_smooth=True
        if self.keys:
            o.shape_key_add(name='Basis')
            for nm,vs in self.keys.items():
                key=o.shape_key_add(name=nm,from_mix=False);key.value=0.
                for idx,v in vs.items():key.data[idx].co=v
        return o
def G(x,a):return exp(-(x/a)**2)
def row(x,tab):
    return tuple(float(np.interp(x,*[list(q) for q in (list(zip(*tab))[0],a)])) for a in list(zip(*tab))[1:])
def interp(controls,t):
    x=min(.999999,max(t,0))*(len(controls)-1)
    i=int(x);s=x-i
    a,b,c,d=(np.asarray(controls[max(0,min(len(controls)-1,i+j))],float) for j in [-1,0,1,2])
    return b+.5*s*(c-a+s*(2*a-5*b+4*c-d+s*(3*(b-c)+d-a)))
def orb(k,name,p,r,c,m=12,n=8,finish=None):
    q=Part(k,name);rows=[]
    for i in range(n+1):
        a=(i/n-.5)*(pi-.018);ids=[]
        for j in range(m):
            b=tau*j/m;nx=sin(b)*cos(a);ny=-cos(b)*cos(a);nz=sin(a)
            ids.append(q.pt((p[0]+r[0]*nx,p[1]+r[1]*ny,p[2]+r[2]*nz),c(nx,ny,nz) if callable(c) else c,finish))
        rows.append(ids)
    q.strip(rows,rev=True);return q
# Lateral skull widths, depth at the centreline, ear plane, occiput
profile=[(160,5,621,637,644),(170,34,593,638,675),(190,56,572,639,693),
(216,68,559,638,704),(240,70,557,635,706),(253,69,559,633,704),
(265,68,562,630,700),(275,67,562,629,693),(283,66,560,625,686),
(294,64,557,621,677),(303,61,557,617,664),(311,57,557,613,655),
(319,50,558,609,646),(326,41,561,604,634),(332,31,564,597,620),
(338,20,566,588,608),(342,10,569,579,589),(343.6,2,573,577,581)]
def surface(x,z):
    w,d,mid,back=row(z,profile);ab=abs(x)
    y=d+(mid-d)*(1-sqrt(max(0,1-min(.9999,ab/w)**2)))**1.13
    y+=4*G(ab-33,16)*G(z-272,14)-2.3*G(ab-32,20)*G(z-295,12)
    y-=1.8*G(ab-29,19)*G(z-249,8)
    y-=G(x,5.8)*(6.15*G(z-295.6,4.85)+3.7*G(z-289,9.2))
    y-=1.9*G(ab-5.2,3)*G(z-298,2.7)
    y+=.85*G(x,6)*G(z-302,2.2)-1.8*G(x,11)*G(z-315,4)
    return y
def skin(x,z):
    c=mix(lin('ffe0cd'),lin('ff8e83'),G(abs(x)-38,21)*G(z-299,10)*.91)
    c=mix(c,lin('ff9792'),G(x,8)*G(z-296.5,5)*.55)
    c=mix(c,lin('c67768'),G(abs(x)-34,20)*G(z-264,10)*.75)
    c=mix(c,lin('f28c86'),G(x,15)*G(z-318,6)*.62)
    return c
head=Part(0,"01 • Rosy cheeks / continuous orbit and oral loops")
zs=[160,164,170,180,192,206,220,231,239,246,250,255,260,265,270,275,280,285,290,293,295,297,299,301,303,306,309,312,315,318,321,324,327,330,333,336,338,340,342,343.6]
# A paired window in the quad grid is bridged by nested eyelid rings.
grid={};holes=[(-12,-4,10,18),(4,12,10,18),(-4,4,25,32)]
def skip(j,i,v=False):
    return any(a<j<b and u<i<l for a,b,u,l in holes)
for i,z in enumerate(zs):
    w,d,mid,back=row(z,profile)
    for j in range(-20,40):
        if skip(j,i):continue
        if j<=20:
            angle=j*pi/40
            x=w*sin(angle)-7*G(z-273,21)*G(abs(j)-4,2.6)*sin(j*pi/8)
            y=surface(x,z) if abs(j)<20 else mid
            color=skin(x,z)
        else:
            x=w*cos((j-20)*pi/20);y=mid+(back-mid)*sin((j-20)*pi/20);color='f7c8b1'
        grid[j,i]=head.pt((x,y,z),color,(.54-.07*G(z-295,6)*G(x,9),0,.055))
for i in range(len(zs)-1):
    for j in range(-20,40):
        if skip(j+.5,i+.5):continue
        n=j+1 if j<39 else -20
        head.fs.append(tuple(grid[key] for key in [(j,i),(j,i+1),(n,i+1),(n,i)]))
        if i in (6,38):head.seams.append((grid[j,i],grid[n,i]))
        if j in (16,-16,30):head.seams.append((grid[j,i],grid[j,i+1]))
for i in (0,len(zs)-1):
    ring=[grid[j,i] for j in range(-20,40)]
    for j in range(29):head.fs.append((ring[j],ring[j+1],ring[-j-2],ring[-j-1]))
def loop(window):
    a,b,u,l=window
    return [grid[j,u] for j in range(a,b)]+[grid[b,i] for i in range(u,l)]+[grid[j,l] for j in range(b,a,-1)]+[grid[a,i] for i in range(l,u,-1)]
def oval(q):
    a=cos(q);b=sin(q);return a,b*(1-.18*abs(a)**3)
def socket(x,z):
    return 583.6+.36*(abs(x)-32)-sqrt(max(1,21**2-((abs(x)-32)*.95)**2-((z-275)*1.02)**2))
def lid(s,a):
    u,v=oval(a);x=s*(32+16.3*u)
    z=275.3+(14.8 if v<0 else 12.5)*v-1.8*u
    return x,socket(x,z)-.48,z
for s,window in zip([-1,1],holes[:2]):
    rings=[loop(window)]
    for h,t in enumerate([.18,.38,.59,.77,.91,1,1.08]):
        ring=[]
        for j,idx in enumerate(rings[0]):
            q=tau*j/32-3*pi/4
            if s<0:q=pi-q
            x,y,z=lid(s,q);p=head.v[idx];x0=p.x/unit;z0=473-p.z/unit
            xx=x+(x0-x)*(1-t);zz=z+(z0-z)*(1-t)
            yy=mix(surface(xx,zz),y,t**2)-1.5*G(t-.81,.13)
            yy=max(-1e6,min(yy,socket(xx,zz)-.14)) if t>.6 else yy
            if h==6:yy=y+2
            c=mix(skin(xx,zz),lin('b86a60'),t**6*.72)
            k=head.pt((xx,yy,zz),c);ring.append(k)
            if h<6:
                shut=277-1.5*cos(q)+1.45*sin(q)**2
                newz=mix(zz,shut,t**1.3)
                head.keys.setdefault('Blink',{})[k]=vec((xx,min(yy,socket(xx,newz)-1.38),newz))
            else:head.keys['Blink'][k]=vec((xx,yy,shut))
        rings.append(ring)
    head.strip(rings)
    for j,k in enumerate(rings[-1]):head.seams.append((k,rings[-1][j-1]))

rings=[loop(holes[-1])]
for h,t in enumerate([.18,.39,.62,.82,.94,1,1.04,1.12,1.21,1.35]):
    ring=[]
    for j,idx in enumerate(rings[0]):
        q=tau*(j-4)/30-pi/2;u=cos(q);v=sin(q)
        x=13.5*u;z=313.7-1.2*u*u+(1.02*v if v<0 else 11.45*v**1.86)
        x0=head.v[idx].x/unit;z0=473-head.v[idx].z/unit
        xx=mix(x0,x,t);zz=mix(z0,z,t)
        yy=surface(xx,zz)-1.95*G(t-.81,.22)
        c=mix(skin(xx,zz),lin('c45655'),.62*G(t-.95,.23))
        if h>=6:
            xx=x*[.99,1.04,1.08,.89][h-6];yy=[556.9,560.7,566,569][h-6]+u*u*1.9
            zz=z+(h-6)*.42*v;c=['9e413e','70232a','541222','420c19'][h-6]
        jx=head.pt((xx,yy,zz),c,(.46 if t>.55 else .54,0,.095))
        head.keys.setdefault('Soft smile',{})[jx]=vec((xx,yy,mix(zz,315.2-2.5*u*u+v*.65,t**1.35)))
        ring.append(jx)
    rings.append(ring)
head.strip(rings)
for j,k in enumerate(rings[6]):head.seams.append((k,rings[6][j-1]))
for j in range(14):head.fs.append(tuple(rings[-1][a] for a in [j,j+1,-j-2,-j-1]))
orb(0,'Tongue',(0,565.45,324.1),(10.65,3.1,4.6),'e8676d',16,6,(.43,0,.25))
orb(0,'Upper incisors',(0,561,311.98),(12.9,2.85,2.7),'fff3e6',16,6,(.39,0,.24))
def stroke(k,name,controls,c,n=6,l=12,finish=None,axis=(0,1,0),editable=False,hair=False):
    part=Part(k,name);part.steps=n;rings=[];iscurve=editable
    if iscurve:guide(controls,name)
    old=None
    for i in range(l+1):
        t=i/l
        x,y,z,r,d=interp(controls,t)
        tangent=V((interp(controls,t+.002)-interp(controls,t-.002))[:3]).normalized()
        u=V(axis).cross(tangent).normalized()
        if old and u.dot(old)<0:u=-u
        old=u;v=tangent.cross(u).normalized()
        ring=[]
        for j in range(n):
            a=j*tau/n+pi/2
            pt=V((x,y,z))+u*(max(.025,r)*cos(a))+v*(max(.025,d)*sin(a))
            col=c(t,a,pt) if callable(c) else c
            ring.append(part.pt(pt,col,finish))
        rings.append(ring)
    part.strip(rings);return part
def wire(k,name,coords,r,c,n=5,l=10,finish=None,axis=(0,1,0)):
    return stroke(k,name,[(*p,r,r) for p in coords],c,n,l,finish,axis)
for s in [-1,1]:
    # Curved sclera, a separate annular iris with limbal ring, pupil and two glints
    q=Part(1,'Sclera');rings=[]
    for r in [.012,.45,.83,1.06,1.19]:
        ring=[]
        for j in range(32):
            a=tau*j/32;x,y,z=lid(s,a);x=s*32+(x-s*32)*r;z=275+(z-275)*r
            ring.append(q.pt((x,socket(x,z)+max(0,r-1)*9,z),mix(lin('fff4e4'),lin('cc9286'),.4*r**2+.3*max(0,-sin(a))),(.47,0,.25)))
        rings.append(ring)
    q.strip(rings,rev=s<0)
    q=Part(1,'Iris • Peridot');rings=[]
    for r in [.005,.29,.34,.37,.48,.72,.84,.93,.995]:
        ring=[]
        for j in range(28):
            a=tau*j/28;x=31.1*s+11.67*r*cos(a);z=275.4+12.4*r*sin(a)
            f=.41+.52*sin(a)*r
            c=mix(lin('142d26'),lin('8ea94f'),max(0,f)**1.32)
            c=mix(c,lin('ffdf72'),(f-.54)*2.1)
            if .36<r<.91:c*=1+.13*sin(19*a)*cos(4*a)
            if r>.9:c*=.37
            if r<.36:c=lin('180f1a')
            ring.append(q.pt((x,socket(x,z)-.48-.55*(1-r**2),z),c,(.35,0,.32)))
        rings.append(ring)
    q.strip(rings)
    for dx,dz,r in [(-4,-5,2.35),(4,3,.94),(-2,6,.46)]:
        x=s*31+dx;z=275+dz
        orb(1,'Corneal light',(x,socket(x,z)-1.05,z),(r,.47,r),'fffef3',8,4,(.19,0,1))
    for h in [0,1,2]:
        controls=[]
        for j in range(11):
            t=j/10;q=pi+pi*t if h!=1 else pi-pi*t
            x,y,z=lid(s,q)
            if h==2:z-=4.6*sin(pi*t);y=surface(x,z)-1.16
            r=(.28+1.83*sin(pi*t*.86)**1.1 if not h else .09+.41*t if h==1 else .3*sin(pi*t))
            controls.append((x,y-1.72,z,r,r*.68))
        p=stroke(0,['Chestnut lashes','Waterline','Eyelid crease'][h],controls,['482328','93544b','ac6555'][h],6,16)
        p.keys['Blink']={j:vec((v.x/unit,socket(v.x/unit,277)-2.9,277-1.5*(abs(v.x/unit)-32)/16+1.6*(1-((abs(v.x/unit)-32)/16)**2)+.64*sin(j%6*pi/3))) for j,v in enumerate(p.v)}
    for i in [0,1,2]:
        x,y,z=lid(s,pi*(1.77+.06*i))
        lash=stroke(0,'Silk lash',[(x,y-1,z,1,1),(x+3*s,y,z-1.1,.72,.58),(x+s*(5.3+i*.4),y+.3,z-3,.02,.02)],'482328',5,4)
        lash.keys['Blink']={j:v+V((0,-unit,(z-277)*unit)) for j,v in enumerate(lash.v)}
    stroke(0,'Soft brow',[(s*x,surface(x,z)-.85,z,r,.62*r) for x,z,r in [(15,245,.21),(23,242,1.25),(33,240.8,1.19),(43,242,.83),(49,244,.04)]],'926557',6,12)
    wire(0,'Nostril',[(s*x,surface(x,z)-.39,z) for x,z in [(2.8,298.85),(4.1,298.75),(5.8,298.1)]],.35,'c17668',4,4)
    # Rolled helix, warm concha, antihelix
    ear=Part(0,'Bell ear');rings=[]
    contours=[(61,269),(69,266),(77,264),(91,263),(105,263),(116,263),(111,269),(99,279),(87,289),(73,297),(62,302),(58,291)]
    for h,(r,offset,col) in enumerate([(0.01,6,'f2b399'),(.57,4,'f5bea4'),(.94,2,'f8b699'),(1,0,'ffcfb2'),(.97,-3,'ffddc6'),(.86,-5,'ffe0ca'),(.75,-4,'f8b092'),(.68,-1,'c87766'),(.42,.6,'dd8976'),(.008,1,'9d544a')]):
        ring=[]
        for j in range(20):
            t=j*len(contours)/20;i=int(t)
            x,z=np.asarray(contours[i])*(1-t+i)+np.asarray(contours[(i+1)%len(contours)])*(t-i)
            x=79+r*(x-79);z=278+r*(z-278)
            ring.append(ear.pt((s*x,621+1.18*(x-61)+offset,z),mix(lin(col),lin('ffaba2'),max(0,x-95)/30)))
        rings.append(ring)
    ear.strip(rings,rev=s>0)
    for i,v in enumerate(rings[3]):ear.seams.append((v,rings[3][i-1]))
    stroke(0,'Antihelix',[(s*x,621+1.18*(x-61)-1.9,z,r,r) for x,z,r in [(63,293,.8),(72,287,2.5),(78,278,1.86),(94,270,.2)]],'ffb9a0',6,8)

for part in B[1]:
    part.keys['Blink']={i:v+V((0,12*unit,0)) for i,v in enumerate(part.v)}

nose_id=grid[0,20]

# The profile splines stay in the file, next to their sampled game ribbons.
def profile_curve():
    d=bpy.data.curves.new('Oval bevel','CURVE');d.dimensions='2D'
    s=d.splines.new('BEZIER');s.bezier_points.add(3);s.use_cyclic_u=True
    for i,p in enumerate(s.bezier_points):
        p.co=(unit*cos(i*pi/2),.47*unit*sin(i*pi/2),0);p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new('Section • silk',d);paths.objects.link(o);return o
section=profile_curve()
def guide(controls,name):
    d=bpy.data.curves.new(name,'CURVE');d.dimensions='3D';d.resolution_u=6;d.bevel_mode='OBJECT';d.bevel_object=section
    s=d.splines.new('BEZIER');s.bezier_points.add(len(controls)-1)
    for p,(x,y,z,r,b) in zip(s.bezier_points,controls):
        p.co=vec((x,y,z));p.radius=r;p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new('Guide • '+name,d);paths.objects.link(o)
def satin(t,a,p):
    c=mix(lin('6b626e'),lin('f6f3ef'),.5+.27*cos(a*2+pi)+.12*sin(4*a+.3*t)+.11*cos(5*a+t))
    c=mix(c,lin('a0d2b5'),.48*min(1,max(0,(p.z-407)/66)))
    return c*(1-.24*G(t,.115)+.095*G(t-.46,.16))
def lock(points,s=1,n=10,l=19,label="Moon silk",axis=(0,1,0)):
    return stroke(2,label,[(x*s,y,z,r,d) for x,y,z,r,d in points],satin,n,l,editable=True,axis=axis)
# Cap, then fluted arcs from the parting down both temples.
cap=orb(2,'Crown',(0,636,233),(73,77,82),'bcb3b0',28,15)
for i,v in enumerate(cap.v):
    h=v.z/unit-240
    if h>0:
        v.y-=unit*16*(h/82)**2
        if v.y<0:v.z+=unit*7.1*G(h-73,19)*G(v.x/unit,40)
    cap.col[i]=lin("c6bdbb")*(1+.11*sin(i%28*9))
for s in [-1,1]:
    for j in range(5):
        t=j/4
        lock([(s*1,594+55*t,156.5,5,4),(s*44,577+117*t,172+11*t,17,14),
              (s*(67+8*sin(pi*t)),581+120*t,217,15,15),
              (s*(61+6*t),597+107*t,249,14,12),(s*(63-10*t),629+66*t,261+39*t,1,1)],1,8,12,'Crown sweep',(s*.86,.14,-.41))
    for j in range(6):
        t=j/5;edge=sin(pi*t)
        lock([(10+48*t,697-55*t,190+38*t,10,13),
              (16+38*t,702-41*t,259,18,14),
              (23+38*t,699-38*t,315+10*t,16,14),
              (33+64*t,720-41*t,363+11*sin(6*t),23,17),
              (47+64*t,735-56*t,410+10*cos(j*2),21-8*t,16),
              (28+84*t,724-58*t,468,19-10*t,15),
              (20+72*t,653-82*t,494+13*sin(j),.09,.1)],s,8,17,'Long wave')
    lock([(51,616,213,5,5),(66,604,257,6,6),(64,606,305,7,6),(76,588,351,5,5),(87,562,387,2,2),(82,568,419,.04,.04)],s,7,16,'Ear wisp')
    lock([(28,583,173,9,8),(50,568,211,15,12),(63,579,253,8,8),(63,584,287,6,6),(58,591,319,7,4),(40,587,342,.06,.07)],s,8,18,'Temple')
    lock([(63,579,214,4,4),(61,573,255,6,5),(60,573,287,5,4),(48,576,302,.1,.1)],s,6,12,'Cheek')
    for j in range(2):
        lock([(62,615+j*17,198,1,1),(83,642+j*12,250,1.35,1.28),(85+9*j,688,304,1.4,1.4),(108+12*j,647,342,1.15,1.08),(124+13*j,651,394,.09,.09)],s,5,15,'Flyaway')
    lock([(6,583,162,2,2),(33,551,183,14,11),(51,550,217,13,8),(61,579,247,8,6),(74,605,260,.06,.08)],s,8,17,'Parted fringe')
    lock([(3,584,161,2,2),(22,550,182,13,9),(32,545,214,13,8),(42,548,244,8,6),(54,562,259,.04,.04)],s,8,16,'Soft fringe')
    lock([(5,580,163,2,3),(31,546,173,3,3),(52,545,197,2,2),(64,567,226,.1,.1)],s,5,9,'Filament')
lock([(-3,581,158,3,2),(-15,548,182,13,8),(-20,543,213,13,7),(-28,546,235,8,6),(-41,553,252,.04,.04)])
lock([(-3,578,158,2,1),(-10,551,182,15,10),(-9,540,217,16,9),(-3,541,245,13,8),(12,548,266,.08,.04)],l=19)
lock([(0,592,158,2,1),(10,548,182,9,9),(16,536,211,12,8),(21,541,232,8,7),(35,551,246,.09,.09)])
lock([(-1,580,160,1,1),(-11,535,198,1,.8),(-6,533,232,.85,.6),(10,546,260,.1,.06)],n=5,l=16)
lock([(-1,591,158,2,2),(-8,586,143,3,2),(-2,588,132,2.2,2),(10,595,130,1.8,1.4),(20,605,136,.07,.1)],l=23,label='Ahoge')
lock([(-21,599,167,1,1),(-51,583,182,2.4,2),(-81,600,188,1.58,1.3),(-91,617,178,.09,.09)],n=6)
lock([(-58,627,282,4,4),(-60,594,330,7,5),(-53,565,369,6,5),(-49,548,403,5,4),(-57,544,417,3,2),(-72,553,425,.04,.02)],l=22,n=10)
lock([(-49,626,295,3,3),(-57,584,355,2.7,2),(-45,555,392,2.1,2),(-46,546,406,.05,.06)],n=6)
for j in range(3):
    controls=[]
    for i in range(31):
        t=i/30;a=t*tau*2.52+j*tau/3
        x=58-4*(1-t)+5*sin(pi*t)+7.7*cos(a)*(1.35-.55*t)
        y=644-101*t+4.5*sin(2*a)*(1.3-.45*t)
        controls.append((x,y,292+127*t,8.2-3*t,7-2*t))
    lock(controls,n=7,l=47,label='Three strand plait')
lock([(58,543,416,4,3),(61,538,429,9,7),(58,541,448,10,7),(67,545,464,5,4),(77,552,470,.01,.1)])
lock([(59,545,419,4,3),(53,538,437,5,3),(56,536,454,4,3),(64,545,467,.01,.01)],n=6,l=13)

for s in (1,-1):
    lock([(3,596,159,6,6),(33,577,173,13,11),(55,571,209,13,10),(62,584,241,9,8),(69,617,260,.2,.1)],s,9,16,'Over ear')
    lock([(2,592,160,4,4),(26,578,167,7,4),(51,562,204,7,6),(58,575,232,5,4),(72,610,257,4,3),(80,639,258,.04,.05)],s,7,16,'Feathering')
    lock([(56,642,296,4,3),(69,658,323,6,6),(85,684,350,5,6),(107,700,381,7,6),(121,704,424,4,3),(109,688,458,.08,.1)],s,8,17,'Nape curl')
    lock([(58,633,300,3,3),(66,642,346,5,4),(87,666,387,5,5),(103,680,420,3,2),(110,685,456,.06,.06)],s,7,13,'Nape curl')
    for j in range(2):
        lock([(s*(j+2),600,157,1,1),(s*(24+8*j),539+8*j,180,1,1),(s*(38+9*j),537+11*j,215,1.25,1),(s*(44+10*j),553+9*j,247,.05,.08)],1,5,11,'Filament')

for s in [-1,1]:
    lock([(48,586,213,6,3),(66,596,250,9,6),(66,603,273,7,6),(66,601,300,9,5),(55,598,316,.04,.04)],s,7,17,'Side locks')
    lock([(12,598,163,1,1),(43,598,170,9,7),(63,606,208,11,9),(65,614,238,8,5),(67,638,259,.04,.05)],s,7,16,'Feathering')
    lock([(18,676,276,6,5),(31,685,315,22,16),(36,682,364,22,21),(46,685,406,15,17),(59,695,485,.1,.2)],s,7,14,'Under hair')

# Shoulder mantle. The two front edges flare apart beneath the clasp.
def drape(t,u):
    a=t*(pi-.29*u)+.29*u;f=cos(a)
    w=37+95*u**.59
    depth=62+29*u
    pleat=(1.7*sin(11*a-.5*u)+sin(19*a+u))*u
    x=(w+pleat)*sin(a)
    y=627-(depth+pleat)*f
    z=362+35*max(0,f)**3*(1-u)+u*(72+43*(1-abs(sin(a))**.77)+10*max(f,0)) + 3*sin(a*8+.55)*u
    if u<.14:z+=u*6
    return V((x,y,z))
def piping(points,r,c='d8bb74',l=18,n=4):
    return wire(3,'Couching',points,r,c,n,l,(.41,.38,.067),axis=(0,1,.01))
def leaf(k,name,p0,p1,width,col,axis,fold=1.5):
    v=V(p1)-V(p0);N=V(axis).normalized();u=N.cross(v).normalized()
    part=Part(k,name);grid=[]
    for j in range(7):
        f=j/6;w=(.022+.97*sin(pi*f)**.8)*width
        strip=[]
        for i in [-1,0,1]:
            p=V(p0)+v*f+u*i*w+N*(sin(pi*f)*fold*(1.8-abs(i)))
            strip.append(part.pt(p,lin(col)*(.84+.27*f+.19*(i==0))))
        grid.append(strip)
    part.strip(grid,False,True)
    part.shell=.39
    return part
def bell(p,r,tilt=0):
    part=Part(3,'Convallaria');rows=[]
    for i,(h,rad) in enumerate([(-1,.1),(-.85,.54),(-.43,.95),(.12,1),(.57,.77),(.85,1)]):
        ring=[]
        for j in range(12):
            a=tau*j/12
            z=(h-.2*(j%2)*(i==5))*r
            ring.append(part.pt(V(p)+V((rad*cos(a)*r+z*tilt,rad*sin(a)*r,z)),mix(lin('dfdfbf'),lin('fffcef'),i/4)))
        rows.append(ring)
    part.strip(rows,True,True);part.shell=.32
    orb(3,'Pollen',V(p)+V((r*tilt,0,r*.65)),(r*.36,)*3,'fbda89',6,4)
for p,r,t in [((86,566,229),9.4,.12),((98,573,225),5.8,-.18),((95,574,250),8.3,.31),((112,597,216),3.6,.12)]:
    wire(3,'Bent stem',[(76,601,258),(79,581,218),(p[0]-5,p[1],p[2]-r-5),(p[0],p[1],p[2]-r*.8)],.89,'73863e',5,9)
    bell(p,r,t)
for p0,p1,w,c in [((74,595,246),(101,587,185),9,'869b39'),((72,592,247),(86,577,205),6,'5c772d'),((76,587,252),(121,602,238),8,'729447'),((78,584,243),(107,607,209),5,'445d2d')]:
    leaf(3,'Lily lance',p0,p1,w,c,(.6,-1,0),3)
# Neck to shoulders
def torso(k,name,rows,col,n=28):
    part=Part(k,name);grid=[]
    for i,(z,x,y,mid) in enumerate(rows):
        ring=[]
        for j in range(n):
            t=tau*j/n+pi
            ring.append(part.pt((x*sin(t),mid-y*cos(t),z),col))
        grid.append(ring)
    part.strip(grid,rev=True)
torso(0,'Neck',[(304,27,31,627),(330,23,29,624),(347,22,26,622),(359,23,28,620),(369,27,32,618),(376,31,31,621),(387,43,35,623),(408,56,37,625)],'ffceb5')
torso(3,'Bodice',[(379,32,32,620),(405,59,47,627),(446,84,61,625),(482,92,72,624)],'f8e8cd')
for s in (1,-1):
    orb(3,'Linen sleeve',(s*84,630,479),(36,53,58),'f8e8d7',12,8)
    q=Part(3,'Cashmere');grid=[]
    for i in range(10):
        r=[]
        for j in range(25):
            p=drape(j/24,(i/9)**1.31);p.x*=s
            r.append(q.pt(p,lin('74884d')*(.93+.18*sin(j/24*32+i*.15)+.04*cos(i)),(.46,.03,.03)))
        grid.append(r)
    q.strip(grid,False,rev=s>0)
    def hand(t,u,r=1.4):
        p=drape(t,u);p.x*=s;p.y-=r;p.z-=.4
        return p
    for u,width in [(1,1.21),(.964,.49)]:piping([hand(t/39,u) for t in range(40)],width,l=34)
    for f in [0,.009]:piping([hand(f,i/13) for i in range(14)],.84 if f==0 else .45,l=15)
    for j in range(8):
        t=.021+j*.039;u=.947
        p0=hand(t,u);p1=hand(t+.037,u-.035);p2=hand(t+.06,u-.008)
        piping([p0,p1,p2],.47,l=6)
        for h in [-1,1]:
            p3=hand(t+.026+h*.016,u-.095)
            leaf(3,'Thread leaf',p1,p3,1.68,'c5c283',(0,-1,-.25),.44).shell=0
    for j in range(4):
        p=hand(.016,.2+.17*j)
        piping([p,p+V((5*s,0,-6)),p+V((7*s,0,-3)),p+V((5*s,0,-2))],.51,l=6)
    for j in range(9):
        t=j/25
        p=hand(t,0,1.)
        piping([p,p+V((2*s,1,-4)),p+V((4*s,1,-4)),hand(t+.037,0)],1.2,'fce9c5',6)
    leaf(3,'Velvet bow',(59,535,418),(59+20*s,532,412),6.6,'768747',(0,-1,0))
    leaf(3,'Tied ribbon',(59,534,417),(59+14*s,531,432),3.8,'8c9e60',(0,-1,0))
    wire(3,'Placket',[(s*7,576,407),(s*8,564,446),(s*9,552,481)],.85,'d3b584',4,9)
orb(3,'Knot',(59,530,417),(4,4,4),'919854',8,3)
for j in range(3):orb(3,'Button',(0,567-5*j,433+15*j),(2,2,2.5),'e9d6ab',7,5,(.31,.29,.04))
for j,(r,y) in enumerate([(10,559),(8.1,553),(6.96,549)]):
    jewel=orb(3,['Filigree','Setting','Honey amber'][j],(0,y,413),(r,6,r*1.4),['b07a26','f2c057','ef9814'][j],13,8,(.21,.62 if j!=2 else .18,.35 if j==2 else .04))
    for i,p in enumerate(jewel.v):p.x*=1-.35*(p.z/unit-60)/14
orb(3,'Glint',(-2,543,410),(1.75,1,3.5),'fff6c1',8,5,(.16,.03,.92))

def obj(name,data,col=studio):
    o=bpy.data.objects.new(name,data);col.objects.link(o);return o
def track(o,p):
    o.rotation_euler=(vec(p)-o.location).to_track_quat('-Z','Y').to_euler()
def light(name,p,r,energy,color):
    data=bpy.data.lights.new(name,'AREA');data.shape='DISK';data.size=r*unit;data.energy=energy;data.color=color
    o=obj(name,data);o.location=vec(p);track(o,(0,626,274))
light("Pearl key",(-273,275,-90),390,6.3,(1,.88,.79))
light("Skylight",(326,330,261),380,3.5,(.76,.86,1))
light("Frost edge",(145,888,34),278,9,(.85,.93,1))
light("Under chin",(-132,308,505),380,1.4,(1,.78,.65))
scene.world=bpy.data.worlds.new("Grey atelier")
scene.world.color=(.135,.147,.18)
scene.render.engine='CYCLES';scene.cycles.samples=5
scene.cycles.use_denoising=True;scene.cycles.max_bounces=4
scene.render.image_settings.file_format='PNG'
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=.07
scene.render.resolution_percentage=100;scene.render.film_transparent=False
scene.world.use_nodes=True
tr=scene.world.node_tree
bg=tr.nodes.get("Background");lp=node(tr,"LightPath",-800,70);mixn=node(tr,"MixRGB",-450,140)
mixn.inputs[1].default_value=(.22,.24,.29,1);mixn.inputs[2].default_value=(.043,.052,.062,1)
tr.links.new(lp.outputs[0],mixn.inputs[0]);tr.links.new(mixn.outputs[0],bg.inputs[0])
cameras=[]
for angle,nm in [(0,'Front'),(38,'Oblique'),(90,'Profile')]:
    ca=bpy.data.cameras.new(nm);ca.type='ORTHO';ca.ortho_scale=353*unit;ca.clip_start=.01
    o=obj(nm,ca)
    o.location=vec((1400*sin(radians(angle)),632-1400*cos(radians(angle)),299));track(o,(0,632,299))
    cameras.append(o)
scene.camera=cameras[0]
scene.tool_settings.use_snap=True
scene.tool_settings.snap_elements={'FACE'}
def render(i,name,height=600,samples=6):
    scene.camera=cameras[i]
    scene.render.resolution_x=int(height*.728)//2*2;scene.render.resolution_y=height
    scene.cycles.samples=samples
    scene.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)
def build():
    for bucket in B:
        for part in bucket:part.build()
    counts=[sum(len(p.o.data.polygons)*2 for p in bucket) for bucket in B]
    print('BUDGET',counts,sum(counts),flush=True)
    bpy.context.view_layer.update()

def select(*objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
def finish_mesh():
    # Shell hems are applied only on the game copy. Preserve editable source petals.
    for part in B[3]:
        if not getattr(part,'shell',0):continue
        o=part.o;o.modifiers.new("Turned edge","SOLIDIFY").thickness=part.shell*unit
        count=len(o.data.vertices)
        proto=o.copy();proto.data=o.data.copy();paths.objects.link(proto)
        select(o);bpy.ops.object.modifier_apply(modifier=o.modifiers[0].name)
        for e in o.data.edges:
            if min(e.vertices)<count<=max(e.vertices):e.use_seam=True
            if e.vertices[0]<count and e.vertices[1]<count:e.use_seam=e.is_loose or e.use_seam
        # Separate inner and outer faces along the solidified rim.
        for f in o.data.polygons:
            if min(f.vertices)<count<=max(f.vertices):
                for i in f.loop_indices:o.data.edges[o.data.loops[i].edge_index].use_seam=True
    low=[]
    for i,parts in enumerate(B):
        o=parts[0].o;select(*(p.o for p in parts));bpy.ops.object.join()
        o.name=['01 | Face & neck','02 | Olivine eyes','03 | Silver hair','04 | Mantle & bells'][i]
        low.append(o)
    print('JOINED',[(o.name,len(o.data.polygons)*2,len(o.data.materials)) for o in low],flush=True)
    return low
def unwrap(o):
    select(o);me=o.data
    me.uv_layers.new(name='Portrait')
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.unwrap(method='ANGLE_BASED',margin=.0007)
    if o==low[0]:
        import bmesh
        bm=bmesh.from_edit_mesh(me);uv=bm.loops.layers.uv.active
        for f in bm.faces:
            if f.index>=len(head.fs):continue
            center=f.calc_center_median()
            # Scale the whole front island uniformly, including its eyelid loops.
            if f.index in portrait_quads:
                for lp in f.loops:lp[uv].uv*=2.6
        bmesh.update_edit_mesh(me)
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True,margin_method='FRACTION',margin=.0025,shape_method='AABB')
    bpy.ops.object.mode_set(mode='OBJECT')
    print("UV",o.name,len(me.uv_layers.active.data),flush=True)
def high_mesh(o,k):
    select(o)
    h=o.copy();h.data=o.data.copy();game.objects.link(h);h.name='Sculpt • '+o.name
    if h.data.shape_keys:h.shape_key_clear()
    sub=h.modifiers.new('Porcelain smoothing','SUBSURF');sub.levels=2;sub.render_levels=2;sub.uv_smooth='NONE'
    select(h);bpy.ops.object.modifier_apply(modifier=sub.name)
    me=h.data
    if k in (0,2,3):
        verts=me.vertices
        xyz=np.empty(len(verts)*3,'f');nor=xyz.copy()
        verts.foreach_get("co",xyz);verts.foreach_get("normal",nor)
        xyz=xyz.reshape(-1,3);nor=nor.reshape(-1,3)
        X,Y,Z=(xyz/unit).T
        if k==2:
            f=(X*.84+Y*.52+1.9*np.sin(.082*Z)+.003*np.abs(Z-106)**1.4)
            bump=.082*np.sin(f*3.7)+.034*np.cos(f*6.3)
        elif k==3:bump=.044*np.sin(X*3.6+Y)*np.cos(Z*4.3)
        else:bump=.008*np.sin(X*7+Y)*np.cos(Z*6)
        xyz+=nor*(unit*bump[:,None])
        verts.foreach_set("co",xyz.ravel());me.update()
    if k==0:
        # Reproject a fraction of the cheek & jaw cage, excluding the mouth, lids and lashes.
        group=o.vertex_groups.new(name="Jaw projection")
        ids=[v.index for v in o.data.vertices if v.index<len(head.v) and abs(v.co.x)>unit*22 and v.co.z<unit*182 and v.co.y<0]
        group.add(ids,.18,'REPLACE')
        mod=o.modifiers.new('Cheek wrap','SHRINKWRAP');mod.target=h;mod.vertex_group=group.name
        dg=bpy.context.evaluated_depsgraph_get();dg.update()
        ev=o.evaluated_get(dg)
        changes=[(i,ev.data.vertices[i].co-o.data.vertices[i].co) for i in ids]
        o.modifiers.remove(mod)
        for i,delta in changes:
            for kb in o.data.shape_keys.key_blocks:kb.data[i].co+=delta
            o.data.vertices[i].co=o.data.shape_keys.key_blocks[0].data[i].co
        o.data.update()
    return h
build()
low=finish_mesh()
counts=[sum(len(p.vertices)-2 for p in o.data.polygons) for o in low]
print('RESULT',counts,sum(counts),flush=True)
portrait_quads=set()
nose=nose_id
links={}
for i,f in enumerate(head.fs):
    for j,v in enumerate(f):links.setdefault(tuple(sorted((v,f[j-1]))),[]).append(i)
seams={tuple(sorted(e)) for e in head.seams}
todo=[i for i,f in enumerate(head.fs) if nose in f]
while todo:
    i=todo.pop()
    if i in portrait_quads:continue
    portrait_quads.add(i);f=head.fs[i]
    for j,v in enumerate(f):
        edge=tuple(sorted((v,f[j-1])))
        if edge not in seams:todo.extend(links[edge])
print('Portrait UV',len(portrait_quads),flush=True)
for o in low:unwrap(o)
high=[high_mesh(o,k) for k,o in enumerate(low)]
for o in high:
    game.objects.unlink(o);clay.objects.link(o)
select(low[0])
scene.camera=cameras[0]
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Atelier.blend'),compress=True)

# Bake directly in Blender, with the high surfaces and their matching UVs.
def inp(tree,name,rgb,x,y):
    n=node(tree,'TexImage',x,y);n.label=name;n.image=rgb;return n
def bake():
    clay.hide_viewport=False;clay.hide_render=False
    maps=out/'Maps';maps.mkdir(exist_ok=True)
    scene.render.bake.use_clear=True
    scene.cycles.samples=1
    scene.cycles.max_bounces=1
    scene.render.bake.margin=8 if final else 3
    scene.render.bake.margin_type='EXTEND'
    names=['Skin','Iris','Silk','Mantle']
    for o in low:o.hide_render=True
    for k,(o,h) in enumerate(zip(low,high)):
        prefix=names[k]
        sz=([2048,1024,2048,2048] if final else [512]*4)[k]
        print('BAKE',prefix,sz,flush=True)
        orig=mats[k]
        ma=orig.copy();tr=ma.node_tree
        h.data.materials[0]=ma
        target=node(tr,'TexImage',-1350,-750)
        emission=node(tr,'Emission',460,300)
        tr.links.new(emission.outputs[0],tr.nodes.get("Material Output").inputs[0])
        def paint(slot,output=None,normal=False):
            name=prefix+'_'+slot
            im=bpy.data.images.new(name,width=sz,height=sz,alpha=False,float_buffer=False)
            if slot!='Color':im.colorspace_settings.name='Non-Color'
            im.file_format='PNG';im.filepath_raw=str(maps/(name+'.png'))
            target.image=im;tr.nodes.active=target
            if normal:
                dest=node(orig.node_tree,'TexImage',-1350,-780);dest.image=im
                orig.node_tree.nodes.active=dest
                select(o,h);o.hide_render=False
                bpy.ops.object.bake(type='NORMAL',use_selected_to_active=True,normal_space='TANGENT',cage_extrusion=unit*.59,max_ray_distance=unit*1.85)
                orig.node_tree.nodes.remove(dest)
                o.hide_render=True
            else:
                select(h);tr.links.new(output,emission.inputs[0])
                bpy.ops.object.bake(type='EMIT',use_selected_to_active=False)
            im.save();im.pack()
            print(name,flush=True)
            return im
        tint=next(n for n in tr.nodes if n.type=='VERTEX_COLOR' and n.layer_name=='Tint')
        finish=next(n for n in tr.nodes if n.type=='VERTEX_COLOR' and n.layer_name=='Finish')
        co=node(tr,'TexCoord')
        noise=node(tr,'TexNoise');noise.inputs['Scale'].default_value=66;noise.inputs['Detail'].default_value=3
        tr.links.new(co.outputs['Object'],noise.inputs[0])
        if k==2:
            fibre=node(tr,'Attribute');fibre.attribute_name='Fibre'
            tr.links.new(fibre.outputs['Vector'],noise.inputs[0]);noise.inputs['Scale'].default_value=17
            contrast=node(tr,'MapRange');contrast.inputs['From Min'].default_value=.25;contrast.inputs['From Max'].default_value=.75
            tr.links.new(noise.outputs[0],contrast.inputs[0])
        woven=node(tr,'MixRGB');woven.blend_type='OVERLAY'
        woven.inputs[0].default_value=[.028,.04,.31,.21][k]
        tr.links.new(tint.outputs[0],woven.inputs[1]);tr.links.new(contrast.outputs[0] if k==2 else noise.outputs[0],woven.inputs[2])
        color=paint('Color',woven.outputs[0])
        if k==2:
            rough=node(tr,'MixRGB');rough.blend_type='MULTIPLY';rough.inputs[0].default_value=.26
            tr.links.new(finish.outputs[0],rough.inputs[1]);tr.links.new(contrast.outputs[0],rough.inputs[2])
        controls=paint('Surface',rough.outputs[0] if k==2 else finish.outputs[0])
        # A high-poly pointiness pass captures the bell rims and recessed lids.
        geo=node(tr,'NewGeometry')
        edge=node(tr,'MapRange');edge.inputs['From Min'].default_value=.41;edge.inputs['From Max'].default_value=.59
        tr.links.new(geo.outputs['Pointiness'],edge.inputs[0])
        curve=paint('Curvature',edge.outputs[0])
        ao=node(tr,'AmbientOcclusion');ao.samples=24 if final else 3;ao.inputs['Distance'].default_value=.026
        occ=paint('AO',ao.outputs['AO'])
        normal=paint('Normal',normal=True)
        h.data.materials[0]=orig;bpy.data.materials.remove(ma)
        tr=orig.node_tree;bs=tr.nodes.get('Principled BSDF')
        for n in list(tr.nodes):
            if n!=bs and n.type!='OUTPUT_MATERIAL':tr.nodes.remove(n)
        bs.location=(210,280);tr.nodes.get('Material Output').location=(600,280)
        alb=inp(tr,'Albedo',color,-1050,570)
        aoin=inp(tr,'Occlusion',occ,-1050,230);inp(tr,'Curvature',curve,-1050,-810)
        controls=inp(tr,'Roughness / metal / glow',controls,-1050,-115)
        nor=inp(tr,'Tangent normals',normal,-1050,-460)
        bump=node(tr,'NormalMap',-300,-535);bump.inputs['Strength'].default_value=[.13,.05,.102,.14][k]
        tr.links.new(nor.outputs[0],bump.inputs[1]);tr.links.new(bump.outputs[0],bs.inputs['Normal'])
        split=node(tr,'SeparateColor',-640,-80);tr.links.new(controls.outputs[0],split.inputs[0])
        for channel,prop in enumerate(['Roughness','Metallic','Emission Strength']):tr.links.new(split.outputs[channel],bs.inputs[prop])
        tr.links.new(alb.outputs[0],bs.inputs['Emission Color'])
        mult=node(tr,'MixRGB',-640,490);mult.blend_type='MULTIPLY';mult.inputs[0].default_value=[.23,.17,.33,.32][k]
        tr.links.new(alb.outputs[0],mult.inputs[1]);tr.links.new(aoin.outputs[0],mult.inputs[2])
        tr.links.new(mult.outputs[0],bs.inputs['Base Color'])
        if k==2:
            power=node(tr,'Math',-410,-282);power.operation='MULTIPLY';power.inputs[1].default_value=1.37
            tr.links.new(split.outputs[0],power.inputs[0]);tr.links.new(power.outputs[0],bs.inputs['Anisotropic'])
        if k==3:
            isgem=node(tr,'Math',-400,-322);isgem.operation='GREATER_THAN';isgem.inputs[1].default_value=.28
            tr.links.new(split.outputs[2],isgem.inputs[0])
            amount=node(tr,'Math',-170,-345);amount.operation='MULTIPLY';amount.inputs[1].default_value=.46
            tr.links.new(isgem.outputs[0],amount.inputs[0]);tr.links.new(amount.outputs[0],bs.inputs['Transmission Weight'])
            bs.inputs['IOR'].default_value=1.54
    clay.hide_render=True;clay.hide_viewport=True
    for o in low:o.hide_render=False
    scene.cycles.max_bounces=5
    select(low[0])
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Muguet.blend'),compress=True)
bake()
def setup():
    # Row measurements stay visible in front and profile. Rectified crops
    # (240 x 356 starting at row 117) remain private in the working scene.
    refs=bpy.data.collections.new('05 | Fitting • orthographic only')
    scene.collection.children.link(refs);refs.hide_render=True
    from math import pi
    for nm,z in [('Crown',151),('Brow',241),('Canthus',274),('Tip',295.5),('Smile',313),('Chin',343.6)]:
        v=bpy.data.objects.new(nm,None);refs.objects.link(v)
        v.empty_display_type='PLAIN_AXES';v.empty_display_size=.009
        v.location=(0,0,(473-z)*unit);v.show_name=True;v.hide_render=True
    if '--references' in args:
        j=args.index('--references')
        for i,file in enumerate(args[j+1:j+3]):
            e=bpy.data.objects.new(['Front • 0.40','Profile • 0.40'][i],None)
            refs.objects.link(e);e.empty_display_type='IMAGE';e.data=bpy.data.images.load(str(Path(file).resolve()))
            e.color=(1,1,1,.4);e.use_empty_image_alpha=True;e.show_empty_image_orthographic=True
            e.show_empty_image_perspective=False;e.show_empty_image_only_axis_aligned=True
            e.empty_image_depth='FRONT';e.empty_display_size=max(e.data.size)*unit*(356/e.data.size[1])
            e.rotation_euler=(pi/2,0,pi/2*i);e.location=(0,(5 if i else 0)*unit,(473-295)*unit)
            e.hide_render=True
    refs.hide_viewport='--references' not in args
    for a in bpy.context.screen.areas:
        if a.type=='VIEW_3D':
            sp=a.spaces.active
            sp.region_3d.view_perspective='CAMERA'
            sp.region_3d.view_camera_zoom=13
            sp.overlay.show_overlays=False
            sp.shading.type='SOLID';sp.shading.color_type='TEXTURE'
            sp.shading.light='STUDIO';sp.shading.show_specular_highlight=False
            sp.shading.show_cavity=True
    for ma in mats:
        tr=ma.node_tree;tr.nodes.active=next(n for n in tr.nodes if n.label=='Albedo')
    scene.camera=cameras[0];scene.render.resolution_x=1310;scene.render.resolution_y=1800;scene.cycles.samples=48
    scene.render.filepath='//Front.png'
    scene['Asset']='Muguet | Bust / portrait study'
    scene['Low triangles']=sum(len(f.vertices)-2 for o in low for f in o.data.polygons)
    scene['Sculpt triangles']=sum(len(f.vertices)-2 for o in high for f in o.data.polygons)
    assert scene['Low triangles']==38420 and all(len(f.vertices)==4 for o in low for f in o.data.polygons)
    print('AUDIT',scene['Low triangles'],scene['Sculpt triangles'],len(mats),flush=True)
    for o in low+high:
        assert all(math.isfinite(c) for v in o.data.vertices for c in v.co)
        assert o.scale[:]==(1,1,1) and max(abs(x) for x in o.rotation_euler)==0
    for im in bpy.data.images:
        if im.packed_file:im.filepath='//Maps/'+im.name+'.png'
    select(*low)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Muguet.blend'),compress=True)
def export():
    # The legacy FBX bridge follows direct sockets. Expose albedo and normal
    # directly and supply separate high-precision PBR channels next to the FBX.
    for ma in mats:
        tr=ma.node_tree;bs=tr.nodes.get("Principled BSDF")
        tex=next(n for n in tr.nodes if n.label=='Albedo')
        tr.links.new(tex.outputs[0],bs.inputs['Base Color'])
    select(*low)
    bpy.ops.export_scene.fbx(filepath=str(out/'Muguet.fbx'),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,global_scale=1,apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False,use_mesh_modifiers=False,bake_anim=False,path_mode='COPY',embed_textures=True,
        use_custom_props=False,mesh_smooth_type='FACE',colors_type='NONE')
    # Remove host-specific exporter paths without shifting FBX binary record offsets.
    f=out/'Muguet.fbx'
    data=f.read_bytes()
    prefix=str(out).encode()
    neutral=b'Muguet'.ljust(len(prefix),b'_')
    if prefix in data:f.write_bytes(data.replace(prefix,neutral))
def portrait():
    for i,nm in enumerate(['Front','ThreeQuarter','Profile']):
        render(i,nm,1800 if final else 800,32 if final else 8)
    for o in low:
        if o.data.shape_keys:
            for kb in list(o.data.shape_keys.key_blocks)[1:]:kb.value=1
    render(0,'Smile',980 if final else 600,14)
    for o in low:
        if o.data.shape_keys:
            for kb in list(o.data.shape_keys.key_blocks)[1:]:kb.value=0
    sculpt=bpy.data.materials.new('Sculpt • limestone');sculpt.diffuse_color=(.44,.42,.39,1)
    sculpt.roughness=.79
    for o,h in zip(low,high):
        h.data.materials[0]=sculpt;o.hide_render=True
    clay.hide_render=False
    render(1,'Sculpt',1400 if final else 640,20)
    clay.hide_render=True
    ink=bpy.data.materials.new('Graphite');ink.diffuse_color=(.016,.02,.024,1)
    for o in low:
        o.hide_render=False;o.data.materials[0]=sculpt;o.data.materials.append(ink)
        wm=o.modifiers.new('Quad cage','WIREFRAME');wm.use_replace=False;wm.use_even_offset=False
        wm.material_offset=1;wm.thickness=.00037;wm.offset=1;wm.use_boundary=True
    render(0,'Topology',2000 if final else 800,14)
setup()
export()
bpy.ops.wm.open_mainfile(filepath=str(out/'Muguet.blend'))
scene=bpy.context.scene
game,studio,paths,clay=sorted(scene.collection.children,key=lambda c:c.name)[:4]
low=sorted(game.objects,key=lambda o:o.name)
high=sorted(clay.objects,key=lambda o:o.name)
cameras=[bpy.data.objects[n] for n in ('Front','Oblique','Profile')]
portrait()
