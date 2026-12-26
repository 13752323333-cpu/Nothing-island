"""Muguet | long-lens portrait bust. Coordinates in plate pixels (X, depth, row).
blender -b --factory-startup -t 10 -P muguet.py -- Build/Muguet14 [--final | --study] [--edition 14] [--compact-fbx] [--camera-guides front.png oblique.png right.png]
"""
import shutil, subprocess
import bpy, bmesh, numpy as np, math, sys, os, json, time
from pathlib import Path
from math import sin,cos,sqrt,exp,pi,tau,radians,atan2
from mathutils import Vector as V, Matrix
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]).resolve();out.mkdir(exist_ok=True,parents=True)
final='--final' in args
study='--study' in args
if study and final:raise ValueError('Choose either --study or --final')
edition=int(args[args.index('--edition')+1]) if '--edition' in args else 14
if not 1<=edition<=99:raise ValueError('--edition must be between 1 and 99')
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
def fringe_alpha(tr):
    uv=node(tr,'Attribute',-1960,-1420);uv.attribute_name='Card coordinates'
    components=node(tr,'SeparateXYZ',-1750,-1350)
    tr.links.new(uv.outputs['Vector'],components.inputs[0])
    u,v,mask=components.outputs[:]
    def calc(op,a,b=0):
        n=node(tr,'Math',-1710+155*(len(tr.nodes)%6),-1520-180*(len(tr.nodes)//6));n.operation=op
        for k,value in enumerate((a,b)):
            if isinstance(value,(float,int)):n.inputs[k].default_value=value
            else:tr.links.new(value,n.inputs[k])
        return n.outputs[0]
    # Offset filaments along the card and fade their roots into the fringe.
    phase=calc('ADD',calc('MULTIPLY',v,6.8),calc('MULTIPLY',u,4.1))
    warp=calc('MULTIPLY',calc('SINE',phase),2.25)
    comb=calc('ADD',calc('MULTIPLY',u,31.6),warp)
    fibres=calc('POWER',calc('ADD',.5,calc('MULTIPLY',.5,calc('SINE',comb))),1.84)
    taper=calc('MULTIPLY',calc('SINE',calc('MULTIPLY',u,pi)),calc('MINIMUM',1,calc('MULTIPLY',calc('SUBTRACT',1,v),4.8)))
    root=calc('MINIMUM',1,calc('MAXIMUM',0,calc('MULTIPLY',calc('SUBTRACT',v,.33),2.7)))
    taper=calc('MULTIPLY',root,taper)
    veil=calc('MULTIPLY',taper,calc('ADD',.047,calc('MULTIPLY',fibres,.39)))
    return calc('SUBTRACT',1,calc('MULTIPLY',mask,calc('SUBTRACT',1,veil)))
def ear_scatter(tr,bs):
    # Generated coordinates stay in the undeformed skin's bounding box.
    # Ramp SSS up only outside the cheek, leaving brows and lips unchanged.
    uv=node(tr,'TexCoord',-1540,-1480)
    split=node(tr,'SeparateXYZ',-1320,-1480)
    tr.links.new(uv.outputs['Generated'],split.inputs[0])
    centre=node(tr,'Math',-1090,-1480);centre.operation='SUBTRACT';centre.inputs[1].default_value=.5
    tr.links.new(split.outputs[0],centre.inputs[0])
    offset=node(tr,'Math',-855,-1480);offset.operation='ABSOLUTE'
    tr.links.new(centre.outputs[0],offset.inputs[0])
    ramp=node(tr,'MapRange',-592,-1480);ramp.interpolation_type='SMOOTHERSTEP'
    ramp.inputs['From Min'].default_value=.24;ramp.inputs['From Max'].default_value=.4
    ramp.inputs['To Min'].default_value=.323;ramp.inputs['To Max'].default_value=.452
    tr.links.new(offset.outputs[0],ramp.inputs[0])
    tr.links.new(ramp.outputs[0],bs.inputs['Subsurface Weight'])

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
    bs.inputs['Specular IOR Level'].default_value=[.275,.25,.375,.245][i]
    if i==0:
        ear_scatter(tr,bs)
        bs.inputs['Subsurface Radius'].default_value=(1.48,.542,.31)
        bs.inputs['Subsurface Scale'].default_value=.0104
    if i==2:
        tr.links.new(fringe_alpha(tr),bs.inputs['Alpha'])
        bs.inputs['Anisotropic'].default_value=.955
        axis=node(tr,'Attribute',-470,-540);axis.attribute_name='Strand direction'
        tr.links.new(axis.outputs['Vector'],bs.inputs['Tangent'])
    if i==3:
        bs.inputs['Sheen Weight'].default_value=.19
    mats.append(ma)
B=[[] for _ in mats]
class Part:
    def __init__(self,k,name):
        self.name=name;self.k=k;self.v=[];self.col=[];self.prop=[];self.fs=[];self.uv=[];self.seams=[];self.keys={}
        B[k].append(self)
    def pt(self,p,c,finish=None):
        self.v.append(vec(p));self.col.append(lin(c) if isinstance(c,(str,int)) else c)
        self.prop.append(finish or [(.49,0,.06),(.39,0,.13),(.335,0,.042),(.53,0,.055)][self.k])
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
            cards=me.attributes.new(name='Card coordinates',type='FLOAT_VECTOR',domain='POINT')
            if self.name=='Veil • fringe':
                for j,data in enumerate(cards.data):data.vector=(j%2,(j//2)/12,1)
            direction=me.attributes.new(name='Strand direction',type='FLOAT_VECTOR',domain='POINT')
            n=getattr(self,'steps',28)
            for i,data in enumerate(direction.data):
                a=i-n if i>=n else i
                b=i+n if i+n<len(self.v) else i
                data.vector=(self.v[b]-self.v[a]).normalized()
            attr=me.attributes.new(name='Fibre',type='FLOAT_VECTOR',domain='POINT')
            for i,data in enumerate(attr.data):
                angle=tau*(i%self.steps)/self.steps if hasattr(self,'steps') else 0
                data.vector=(cos(angle),sin(angle),i/len(self.v)*.075)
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
def ease_span(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)

def sample_profile(x,tab):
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
(216,68,555,638,704),(240,70,553.8,635,706),(253,69,556.4,633,704),
(265,67.55,560,630,700),(275,66.76,562.3,629,693),(283,65.71,561.4,625,686),
(294,61.9,557.3,621,677),(303,57.6,557.4,617,664),(311,52,556.9,613,655),
(319,45,558.6,609,646),(326,36.4,561,604,634),(332,29.08,563.6,597,620),
(338,18.7,566.1,588,608),(342,10.0,569,579,589),(343.6,2,573,577,581)]
def surface(x,z):
    w,d,mid,back=sample_profile(z,profile);ab=abs(x)
    y=d+(mid-d)*(1-sqrt(max(0,1-min(.9999,ab/w)**2)))**1.13
    y+=8.62*G(ab-51,12.8)*G(z-273,14.5)+10.1*G(ab-33,18)*G(z-272,15)-1.24*G(ab-32,21)*G(z-296.1,13.2)
    y-=1.66*G(ab-29,19)*G(z-249,8)
    # A low bridge rises into the tip, then softens into the philtrum.
    y-=.65*G(x,10)*G(z-273,12)
    y-=G(x,6.68)*(7.15*G(z-294.28,5.72)+3.75*G(z-291.8,9.4))
    y-=1.76*G(ab-4.85,3.25)*G(z-298.2,3.47)
    y-=2.48*G(x,6.7)*G(z-302,4.9)+1.62*G(x,10)*G(z-310,5.55)
    y+=1.93*G(x,13)*G(z-322,5.18)
    y+=5.23*G(ab-15,10.5)*G(z-315.4,8.83)*ease_span(ab/13)
    return y
def skin(x,z):
    c=mix(lin('ffd4b2'),lin('fb786f'),G(abs(x)-41,20.2)*G(z-297.8,15.9)*.77)
    c=mix(c,lin('e8756b'),G(x,6.15)*G(z-299.35,6.36)*.50)
    c=mix(c,lin('fff0cf')*1.63,G(x+2,3.9)*G(z-293.4,4.1)*.47)
    c=mix(c,lin('b56351'),.35*G(abs(x)-2.74,2.33)*G(z-300.25,2.15))
    c=mix(c,lin('ff9484'),G(abs(x)-36,22)*G(z-261,9.3)*.22)
    c=mix(c,lin('e88780'),G(x,15)*G(z-318,7)*.50)
    c=mix(c,lin('bd6859'),.49*ease_span((z-334+.53*abs(x))/11))
    c=mix(c,lin('bd7c72'),.42*G(x,7.5)*G(z-329.1,1.68))
    c=mix(c,lin('d2897a'),.34*G(abs(x)-50,8)*G(z-284,31))
    return c*(1+.19*G(z-305,68)+.105*G(z-252,18)+.07*G(z-335,9)*G(x,11))
head=Part(0,"01 • Rosy cheeks / continuous orbit and oral loops")
zs=[160,164,170,180,192,206,220,231,239,246,250,255,260,265,270,275,280,285,290,293,295,297,299,301,303,306,309,312,315,318,321,324,327,330,333,336,338,340,342,343.6]
# A paired window in the quad grid is bridged by nested eyelid rings.
grid={};holes=[(-12,-4,10,18),(4,12,10,18),(-4,4,25,33)]
def skip(j,i,v=False):
    return any(a<j<b and u<i<l for a,b,u,l in holes)
for i,z in enumerate(zs):
    w,d,mid,back=sample_profile(z,profile)
    for j in range(-20,40):
        if skip(j,i):continue
        if j<=20:
            angle=j*pi/40
            x=w*sin(angle)-7*G(z-273,21)*G(abs(j)-4,2.6)*sin(j*pi/8)
            x-=1.73*G(z-296,12)*G(abs(j)-1.32,1.3)*sin(j*pi/3)
            y=surface(x,z) if abs(j)<20 else mid
            color=skin(x,z)
        else:
            x=w*cos((j-20)*pi/20);y=mid+(back-mid)*sin((j-20)*pi/20);color='f7c8b1'
        glow=.086+.083*G(z-302,42)+.12*G(z-294,4)*G(x+2.5,4)
        grid[j,i]=head.pt((x,y,z),color,(.51-.14*G(z-294,6)*G(x,8),0,glow))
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
def socket(x,z):
    # A shallow cap under the upper lid turns into a deeper temporal sclera.
    u=abs(x)-32
    return 580.15+.347*u+.012*u*u+.016*max(u,0)**2+.0102*(z-275.3)**2
def closed_lid(x):
    u=(abs(x)-33)/18
    return 276.83-.52*u+1.98*(1-u*u)
def lid(s,a):
    u,v=cos(a),sin(a)
    x=s*(33.86+17.49*u+.44*max(u,0)**3)
    z=275.31+.08*u+(14.48 if v<0 else 12.15)*v*(1-.30*abs(u)**3)
    z-=.69*u*v*v
    return x,socket(x,z)-1.09,z
for s,window in zip([-1,1],holes[:2]):
    rings=[loop(window)]
    for t in [.18,.34,.445,.509,.567,.65,.77,.91,1,1.08]:
        ring=[]
        for j,idx in enumerate(rings[0]):
            q=tau*j/32-3*pi/4
            if s<0:q=pi-q
            x,y,z=lid(s,q);p=head.v[idx];x0=p.x/unit;z0=473-p.z/unit
            xx=x+(x0-x)*(1-t);zz=z+(z0-z)*(1-t)
            # Blend the square orbital window into concentric arches, especially
            # at the outer third where a linear bridge leaves a sharp corner.
            arch=max(0,-sin(q))
            fold=ease_span(t/.49)*ease_span((1-t)/.42)*arch
            zz=mix(zz,z-(1-t)*9.52*arch,fold)
            xx=mix(xx,x+s*cos(q)*(1-t)*4.25,fold*.86)
            yy=mix(surface(xx,zz),y,t**1.5)-1.04*G(t-.81,.145)
            if t>1:
                xx=x-s*cos(q)*.18;zz=z-.18*sin(q);yy=y+2.2
            lower=sin(q)>0
            c=mix(skin(xx,zz),lin('a45655'),t**5*(.57 if lower else .67))
            if lower:
                # A lifted roll above a narrow, feathered warm shadow.
                mask=sin(q)**1.15
                yy-=.39*mask*G(t-.56,.23)
                c=mix(c,lin('ffe0ce'),.29*G(t-.57,.23)*mask)
                c=mix(c,lin('dc9189'),.23*G(t-.33,.21)*mask)
            else:
                # Sculpt the crease in the lid itself so neither the profile
                # nor a half-blink can expose a detached strip of geometry.
                crease=G(t-.509,.046)*arch**3
                yy+=.72*crease-.44*G(t-.662,.115)*arch
                c=mix(c,lin('783b32'),.93*crease)
                c=mix(c,lin('ffe6c3'),.19*G(t-.698,.122)*arch)
            k=head.pt((xx,yy,zz),c,(.51,0,.15));ring.append(k)
            newz=mix(zz,closed_lid(xx)+.046*sin(q),min(t,1)**1.32)
            shut_depth=socket(xx,newz)+(1.2 if t>1 else -1.49)
            newy=mix(surface(xx,newz),shut_depth,min(t,1)**1.55)
            head.keys.setdefault('Blink',{})[k]=vec((xx,newy,newz))
        rings.append(ring)
    head.strip(rings)
    for j,k in enumerate(rings[-1]):head.seams.append((k,rings[-1][j-1]))

# A 32-point oral opening leaves enough room for the lower lip at full smile.
# The contact curve sinks into the cheeks at the corners in the neutral pose.
smile_width=13.87
rings=[loop(holes[-1])]
for h,t in enumerate([.18,.39,.62,.82,.94,1,1.04,1.12,1.21,1.35]):
    ring=[]
    for j,idx in enumerate(rings[0]):
        q=tau*(j-4)/32-pi/2;u=cos(q);v=sin(q)
        x=smile_width*u*(1-.068*max(0,v)**1.7)
        z=313.67-.21*u*u
        z+=2.05*v+.19*G(u,.25) if v<0 else 12.59*v**1.35
        x0=head.v[idx].x/unit;z0=473-head.v[idx].z/unit
        xx=mix(x0,x,t);zz=mix(z0,z,t)
        yy=surface(xx,zz)-(.72+.33*G(xx,3.3)*G(zz-313,1.7))*G(t-.81,.23)
        c=mix(skin(xx,zz),lin('863c40'),.88*G(t-.96,.218))
        if v>0:c=mix(c,lin('d17770'),.52*v*G(t-.71,.22))
        if h>=6:
            xx=x*[.99,1.04,1.08,.89][h-6]
            # The inner wall follows the depth of the lips even at the corners.
            yy=surface(x,z)+[1.69,5.15,8.73,12.56][h-6]
            zz=z+(h-6)*.42*v
            c=mix(lin(['743d41','7d464e','864f53','7f454c'][h-6]),lin('dd8785'),.61*max(0,v))
        jx=head.pt((xx,yy,zz),c,(.46 if t>.55 else .54,0,.34+.16*v if h>=6 else .16))
        # Keep the cavity open for the atlas, then make lip contact the basis.
        tight=min(t,1)
        nx=mix(xx,10.36*u,tight**1.38)
        ny=554.51+.092*nx*nx+1.87*G(t-1,.11)+max(0,h-5)*2.75
        ny+=max(v,0)*(2.31-1.08*G(t-.74,.17))
        nz=317.41-2.03*u*u+v*(.045+max(0,h-5)*.48)
        head.keys.setdefault('Lip contact',{})[jx]=vec((nx,mix(yy,ny,tight**1.65),mix(zz,nz,tight**1.55)))
        ring.append(jx)
    rings.append(ring)
head.strip(rings)
for j,k in enumerate(rings[6]):head.seams.append((k,rings[6][j-1]))
for j in range(15):head.fs.append(tuple(rings[-1][a] for a in [j,j+1,-j-2,-j-1]))
# Separate dental and tongue surfaces follow the arch of the mouth. Retract
# their visible portions into the shallow, closed oral cavity at rest.
tongue=orb(0,'Tongue',(0,568.3,321.99),(10.65,2.18,4.63),
    lambda a,b,c:mix(lin('a25057'),lin('ec928c'),.78+.7*c-.38*a*a),24,10,(.46,0,.43))
incisors=orb(0,'Upper incisors',(0,561.4,311.79),(9.75,1.15,1.22),'ffd5bc',20,8,(.47,0,.09))
for part,rx,cy,cz in [(tongue,10.65,568.3,321.99),(incisors,9.75,561.4,311.79)]:
    contact=part.keys['Lip contact']={}
    lower=part==tongue
    for i,v in enumerate(part.v):
        u=v.x/unit/rx;dy=v.y/unit+632-cy;dz=473-v.z/unit-cz
        v.y+=unit*(2.72 if lower else 4.71)*u*u
        v.z+=unit*(1.49 if lower else -.52)*u*u
        ny=(565.15 if lower else 563.1)+.28*dy+2.42*u*u
        nz=(318.48 if lower else 316.72)+(.065 if lower else .18)*dz-.7*u*u
        contact[i]=vec((u*5.6,ny,nz))
def flowing(controls,t):
    # A uniform cubic spline rounds sharp turns while clamping the root and tip.
    f=max(0,min(1,t))*(len(controls)-1)
    j=min(int(f),len(controls)-2);u=f-j
    a,b,c,d=[np.asarray(controls[min(len(controls)-1,max(0,j+i))],float) for i in (-1,0,1,2)]
    if j==0:a=2*b-c
    if j>=len(controls)-2:d=2*c-b
    return ((1-u)**3*a+(3*u**3-6*u*u+4)*b+(-3*u**3+3*u*u+3*u+1)*c+u**3*d)/6
def stroke(k,name,controls,c,n=6,l=12,finish=None,axis=(0,1,0),editable=False,hair=False):
    part=Part(k,name);part.steps=n;rings=[];iscurve=editable
    if iscurve:guide(controls,name)
    sample=flowing if name in ("Long wave","Nape curl","Under hair") else interp
    old=None
    for i in range(l+1):
        t=i/l
        x,y,z,r,d=sample(controls,t)
        tangent=V((sample(controls,t+.002)-sample(controls,t-.002))[:3]).normalized()
        u=V(axis).cross(tangent).normalized()
        if old and u.dot(old)<0:u=-u
        old=u;v=tangent.cross(u).normalized()
        ring=[]
        for j in range(n):
            a=j*tau/n+pi/2
            if hair:
                # Arc across the width, convex face and shallow hollow on the back.
                # Start on the underside so the UV seam stays underneath the lock.
                a-=pi
                cross_lip,thickness=crescent(a)
                taper=max(.026,1-max(0,(t-.60)/.40)**2*.93)
                if name=='Nape curl':taper=max(taper,1-t**7)
                rr=max(.032,r*taper)
                pt=V((x,y,z))+u*(cross_lip*rr)+v*(thickness*max(.025,min(d*1.25,rr)))
            else:
                pt=V((x,y,z))+u*(max(.025,r)*cos(a))+v*(max(.025,d)*sin(a))
            col=c(t,a,pt) if callable(c) else c
            prop=finish
            if hair:
                inner=G(pt.z-345,33)*G(pt.y-685,26)*G(abs(pt.x)-36,19)
                prop=(.305+.035*cos(4*a+t)+.025*sin(7*t),0,.047+.081*inner)
            ring.append(part.pt(pt,col,prop))
        rings.append(ring)
    part.strip(rings);return part
def wire(k,name,coords,r,c,n=5,l=10,finish=None,axis=(0,1,0)):
    return stroke(k,name,[(*p,r,r) for p in coords],c,n,l,finish,axis)
iris_x,iris_z=31.96,275.21
iris_rx,iris_rz=11.38,13.52
def cornea(x,z):
    r2=((abs(x)-iris_x)/iris_rx)**2+((z-iris_z)/iris_rz)**2
    return socket(x,z)-.53-.56*(1-r2)

def cap_eye(part,rim):
    # A tiny radial opening still shows up as a pinhole on a full-size
    # portrait. Bridge the two halves of the innermost ring with quads.
    for j in range(len(rim)//2-1):
        part.fs.append((rim[j],rim[j+1],rim[-j-2],rim[-j-1]))
    part.seams.extend(zip(rim,rim[1:]+rim[:1]))

for s in [-1,1]:
    # Curved sclera, a separate annular iris with limbal ring, pupil and glints.
    q=Part(1,'Sclera');rings=[]
    for r in [.012,.34,.61,.82,.96,1.06,1.15]:
        ring=[]
        for j in range(32):
            a=tau*j/32;x,y,z=lid(s,a);x=s*32+(x-s*32)*r;z=275+(z-275)*r
            ring.append(q.pt((x,socket(x,z)+max(0,r-1)*10,z),mix(lin('fffaf4'),lin('a4928f'),.41*r**2+.48*max(0,-sin(a))),(.4,0,.29)))
        rings.append(ring)
    q.strip(rings,rev=s<0)
    cap_eye(q,rings[0])
    # Iris and catchlights conform to the same corneal cap. Keep the pupil
    # boundary sharp and let the upper lashes shade the top third of the iris.
    q=Part(1,'Iris • Peridot');rings=[]
    for r in [.056,.21,.305,.375,.422,.491,.575,.69,.797,.88,.94,.998]:
        ring=[]
        for j in range(48):
            a=tau*j/48;u=r*cos(a);v=r*sin(a)
            # Keep the pupil slightly taller than wide.
            v*=1-.028*G(r-.385,.145)
            x=iris_x*s+iris_rx*u;z=iris_z+iris_rz*v
            c=mix(lin('272531'),lin('375448'),(v+.52)*1.84)
            c=mix(c,lin('94b264'),(v+.05)*1.82)
            c=mix(c,lin('f5dda3'),(v-.33)*2.76)
            if .4<r<.92:
                c*=1+.171*sin(11*a+.6*r)+.132*sin(19*a+2*r)
                c+=lin('e9c477')*(.16*G(r-.53,.092)*G(v-.39,.3))
            if r>.88:c=mix(c,lin('223532'),.24 if r<.91 else .93)
            if r<.39:c=mix(lin('292638'),lin('56604e'),(v+.36)*1.37)
            # Sky reflected in the upper cornea, warmer bounced light below.
            c+=lin('9fc0d9')*.103*G(r-.63,.19)*G(v+.54,.23)
            ring.append(q.pt((x,cornea(x,z),z),c,(.18,0,.33+.108*max(0,v))))
        rings.append(ring)
    q.strip(rings)
    cap_eye(q,rings[0])
    for dx,dz,r,steps,rows in [(-4.12,-6.39,2.07,14,8),(-1.13,-6.85,.83,8,5),
                              (3.98,-.59,.67,8,5),(-5.82,3.27,.59,8,5)]:
        x=s*iris_x+dx;z=iris_z+dz
        def glint(nx,ny,nz):
            return mix(lin('9fb5a7'),lin('fffdf3'),min(1,-1.6*ny))
        light=orb(1,'Corneal light',(x,0,z),(r,.44,r*.91),glint,steps,rows,(.19,0,1.25 if dz<-1 else .26))
        for point in light.v:
            point.x+=.36*(point.z-(473-z)*unit)
            point.y+=unit*cornea(point.x/unit,473-point.z/unit)
    # Stroke the edge in the lid's tangent plane, then wrap the whole cross
    # section onto the same cap as the sclera. Keep lashes attached on blink.
    for h in [0,1]:
        controls=[]
        for j in range(17):
            t=j/16;q=pi+pi*t if h!=1 else pi-pi*t
            x,y,z=lid(s,q)
            r=.065+2.05*sin(pi*t*.87)**1.41+.76*t if not h else .04+.31*t**1.8
            if not h:r*=1-.87*ease_span((t-.936)/.064)
            controls.append((x,632,z,r,r*.72))
        p=stroke(0,['Chestnut lashes','Waterline'][h],controls,
                 ['301d1c','ab6559'][h],8,32,(.68,0,.04))
        p.keys['Blink']={}
        for j,pt in enumerate(p.v):
            x=pt.x/unit;z=473-pt.z/unit
            t=(j//8)/32;dy=pt.y/unit
            limit=socket(x,z)-1.88
            if not h:limit-=2.74*sin(pi*t)**1.35
            pt.y=unit*(limit-632+dy)
            shut=closed_lid(x)
            p.keys['Blink'][j]=vec((x,socket(x,shut)-2.1+.62*dy,shut+(.95 if not h else .26)*sin(j%8*pi/4)))
    for angle,length,rise,radius in [(1.588,5.12,-1.09,.83),(1.688,5.69,-1.39,.94),
                                     (1.757,6.63,-1.45,1.22),(1.824,5.48,-.74,1.14),
                                     (1.951,5.76,1.26,1.65)]:
        x,y,z=lid(s,pi*angle)
        root=y-.61-2.74*abs(sin(pi*angle))**1.35
        z-=1.12*abs(sin(pi*angle))
        ctrl=[]
        for t,r in [(0,1),(.34,.78),(.73,.31),(1,.012)]:
            curl=1.84+11.65*G(angle-1.69,.125)-6.23*ease_span((angle-1.84)/.1)
            ctrl.append((x+s*t*length,root-t*curl-.73*sin(pi*t),z+rise*t+.93*sin(pi*t)-.52*t**3,radius*r,radius*r*.8))
        lash=stroke(0,'Silk lash',ctrl,'301d1e',7,8,(.68,0,.04))
        lash.keys['Blink']={j:vec((v.x/unit,socket(x,closed_lid(x))-2.26+(v.y/unit+632-root),
                         closed_lid(x)+.52*(473-v.z/unit-z))) for j,v in enumerate(lash.v)}
    # A short, finer fan at the lower outer corner follows the waterline.
    for angle,length in [(.268,1.87),(.32,1.67),(.38,1.1)]:
        x,y,z=lid(s,pi*angle)
        ctrl=[(x+s*t*length,y-1.05-1.21*t,z+1.27*t,r,r*.77)
              for t,r in [(0,.27),(.52,.17),(1,.03)]]
        lash=stroke(0,'Lower lash',ctrl,'986054',6,5,(.66,0,.06))
        lash.keys['Blink']={j:vec((v.x/unit,socket(x,closed_lid(x))-2.3+(v.y/unit+632-y),
                         closed_lid(x)+.39*(473-v.z/unit-z))) for j,v in enumerate(lash.v)}
    stroke(0,'Soft brow',[(s*x,surface(x,z)-.71,z,r,.62*r) for x,z,r in [(13.4,246.6,.10),(21.7,244.1,1.26),(32,243,1.44),(42,244.2,1.1),(49.2,248,.06)]],'886f63',8,18)
    stroke(0,'Nostril',[(s*x,surface(x,z)+.91,z,r,r) for x,z,r in [
        (1.6,300.24,.04),(2.6,300.09,.39),(3.65,299.7,.29),(4.1,299.39,.03)]],'c58677',6,7)
    # Rolled helix, warm concha, antihelix
    ear=Part(0,'Bell ear');rings=[]
    def ear_depth(x,z):
        return 642.1+.837*(x-60)+2.15*G(x-83,15)+2.45*G(x-107,29)-2.24*G(z-285,10)
    # Full earlobe, rounded scapha and an almost horizontal upper rim.
    contours=[(54,265),(65,262),(78,261),(93,262),(107,263),(116,265),
              (109,271),(98,278),(86,287),(74,296),(61,299),(54,287)]
    for h,(r,offset,col) in enumerate([(0.01,8,'df9b85'),(.57,6.5,'f5bea4'),(.94,2,'f8b699'),
          (1,0,'ffceb0'),(.97,-3,'ffddc6'),(.845,-5.1,'ffd9bb'),(.75,-4.5,'f1a98d'),
          (.70,-1.65,'a35347'),(.55,.05,'ca7562'),(.34,1.1,'edab91'),(.008,1.8,'c88169')]):
        ring=[]
        for j in range(40):
            x,z=interp([contours[-1],*contours,*contours[:2]],(1+j*len(contours)/40)/(len(contours)+2))
            x=79+r*(x-79);z=279+r*(z-279)
            z-=3.45*G(z-263,12)
            z-=2.24*G(z-264,15)*G(x-69,13)+1.97*G(x-110,24)
            z+=2.2*G(z-296,25)*G(x-71,21)+3.45+3.4*G(z-261,20)*G(x-68,23)
            x+=14.65*max(0,(x-75)/41)**1.22
            depth=ear_depth(x,z)+offset*(1.09+.395*G(x-67,18))
            c=mix(lin(col),lin('fa9883'),.34*max(0,x-77)/39)
            if h>=6:
                hollow=G(x-70,11)*G(z-285,11)
                ridge=G(z-274-.49*(x-68),3.9)*G(x-76,14)
                depth+=2.61*hollow-4.81*ridge
                c=mix(c,lin('a24f44'),.83*hollow)
                c=mix(c,lin('fdc2ad'),.77*ridge)
            ring.append(ear.pt((s*x,depth,z),c,(.505,0,.089+.086*G(x-111,23))))
        rings.append(ring)
    ear.strip(rings,rev=s>0)
    for i,v in enumerate(rings[3]):ear.seams.append((v,rings[3][i-1]))
    stroke(0,'Tragus',[(s*x,ear_depth(x,z)-1.4,z,r,r*1.2)
           for x,z,r in [(59,276,.09),(63,281,2.51),(65,285,1.9),(61,289,.14)]],'e99884',8,10)

# The jaw, inner lip loops and both expression targets share a single lift.
# Compress progressively below the nose without shrinking the skull.
def raise_chin(v):
    height=max(0,473-v.z/unit-298)
    x,y=abs(v.x/unit),632+v.y/unit
    # Retain cheek volume to the turn of the jaw; taper into a small round chin.
    side=ease_span((x-16)/17)
    v.x*=1+.075*G(height-29,7)*side-.082*G(height-40,4.8)*G(x-17,11)
    v.x*=1-.061*G(473-v.z/unit-304,11.1)*ease_span((x-35)/16)
    v.z+=unit*1.06*G(473-v.z/unit-302,13.5)*G(x-45,16)*G(y-581,27)
    v.y+=unit*(1.75*G(height-25,5.55)+.91*G(height-34,6))*G(x,13.4)*G(y-561,10)
    v.z+=unit*(.65*(height/45.6)**1.43+.52*G(height-31,7.8)*side)
for part in B[0][:3]:
    for point in part.v:raise_chin(point)
    for coords in part.keys.values():
        for point in coords.values():raise_chin(point)
for part in B[1]:
    part.keys['Blink']={i:v+V((0,3.2*unit,0)) for i,v in enumerate(part.v)}
    if part.name=='Sclera':continue
    # The oblique portrait looks slightly past the camera. Slide the iris
    # and its glints along the curved sclera, with a little convergence.
    glance=part.keys['Side glance']={}
    for i,v in enumerate(part.v):
        x,z=v.x/unit,473-v.z/unit
        dx=-2.34-(.93 if x>0 else -.93)
        dy=socket(x+dx,z-.43)-socket(x,z)
        glance[i]=v+unit*V((dx,dy,.43))

nose_id=grid[0,20]

# The editable section and sampled mesh use the same hollowed lenticular arc.
def crescent(a):
    u=cos(a)
    return u,.216*sin(a)-.33*u*u+.036*u
def profile_curve():
    d=bpy.data.curves.new('Moon blade','CURVE');d.dimensions='2D'
    s=d.splines.new('BEZIER');s.bezier_points.add(11);s.use_cyclic_u=True
    for i,p in enumerate(s.bezier_points):
        u,v=crescent(tau*i/12)
        p.co=(unit*u,unit*v,0)
        p.handle_left_type=p.handle_right_type='VECTOR' if i in (0,6) else 'AUTO'
    o=bpy.data.objects.new('Section • crescent',d);paths.objects.link(o);return o
section=profile_curve()
def guide(controls,name):
    d=bpy.data.curves.new(name,'CURVE');d.dimensions='3D';d.resolution_u=6;d.bevel_mode='OBJECT';d.bevel_object=section
    s=d.splines.new('BEZIER');s.bezier_points.add(len(controls)-1)
    for p,(x,y,z,r,b) in zip(s.bezier_points,controls):
        p.co=vec((x,y,z));p.radius=r;p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new('Guide • '+name,d);paths.objects.link(o)
def satin(t,a,p):
    c=mix(lin('79767c'),lin('dad9d9'),.485+.102*sin(a)+.077*cos(5*a+.43*t)+.042*cos(8*a+t))
    c=mix(c,lin('807d88'),.17*G(p.z-160,47)+.3*G(p.z-340,54))
    c=mix(c,lin('8bb9a6'),.71*max(0,(p.z-352)/105))
    return c*(1-.24*G(t,.15)+.083*G(t-.46,.19))
def lock(points,s=1,n=10,l=19,label="Moon silk",axis=(0,-1,0)):
    braid=label=='Three strand plait'
    # Sample the section and the longitudinal spline separately. Preserve
    # the hollow underside even where a strand turns toward the camera.
    n=max(8,n+3)
    l=round(l*(1.85 if label in ('Ahoge',) else 1.5))
    return stroke(2,label,[(x*s,y,z,r,d) for x,y,z,r,d in points],satin,n,l,editable=True,axis=axis,hair=not braid)
# A continuous underlayer runs from the parting down past the occiput.
# Angle around the skull changes along each ribbon, so the ends interleave.
def dome(phi,t):
    h=min(pi/2,t)
    a=sin(h);b=cos(h)
    down=max(0,t-pi/2)*84
    r=1-.112*(down/84)**1.3
    front=max(0,cos(phi))
    # Bring the lining under the fringe and carry the hairline to the temples.
    y=635-25*b*b-88*a*cos(phi)*r-3.5*G(down-55,25)
    y-=front**2*(10.4*G(t-.79,.55)+2.5*G(t-.43,.26))
    z=237-84*b+down-2*front**2*G(t-.5,.49)
    return V((78.8*r*a*sin(phi),y,z))
def skin_normal(phi,t):
    h=min(pi/2,t)
    return V((sin(phi)*sin(h),-cos(phi)*sin(h),-cos(h))).normalized()
cap=Part(2,'Crown • lining');cap.steps=48
capgrid=[]
for i in range(21):
    ring=[]
    for j in range(cap.steps):
        a=tau*j/cap.steps+pi
        stop=1.28+.58*(1-cos(a))+.31*max(0,-cos(a))-.23*G(cos(a),.32)
        t=.005+stop*i/20
        p=dome(a,t)-(1.7-5.25*G(t,.32))*skin_normal(a,t)
        # Recess the lining just beneath the seam, especially at the temples.
        p.y-=4.6*max(0,cos(a))**4*G(t-.88,.36)
        p.x*=1-.065*G(t-1.68,.47)
        ring.append(cap.pt(p,lin('ada8a7')*(.88+.066*cos(13*a))))
    capgrid.append(ring)
cap.strip(capgrid,True,True)
def sweep(s,j,start,end,extent,width,rise,slip):
    part=Part(2,'Combed mantle');part.steps=12;grid=[];ctrl=[]
    steps=30
    if j>=3:extent+=.16*sin(s*1.2+2.84*j)
    for i in range(steps+1):
        t=i/steps
        h=(.041+.013*j)*(1-t)+t*extent
        tt=t*t*(3-2*t)
        mid=radians(start+(end-start)*tt+slip*sin(pi*t)+s*1.8*sin(j*6+t*5))
        phi=s*mid
        fall=1-t**(3.5+j%3)
        spread=radians(width)*(.87+.22*sin(pi*t))*fall**.93+.0012
        lift=rise*(.47+.58*sin(pi*t))*(1-.54*t**5)+1.45*sin(4*t+j*.72)
        # Carry the crown over the nape. Interleave its taper with the longer waves.
        def mantle(az,depth):
            p=dome(az,h)+skin_normal(az,h)*depth
            k=max(0,min(1,(p.z-229)/73))
            if k and j>=3:
                angle=s*pi-az+.139*sin(p.z*.041+1.98*j)*k
                angle-=s*.21*G(p.z-278,41)*max(0,5-j)*.5
                target=cascade(angle,p.z,depth+7.8+3*sin(4*j+s)+3.2*cos(p.z*.054)+(4.9 if j>=4 else 0))
                p=p.lerp(target,k*k*(3-2*k))
                if j==3:p.y+=13*G(p.z-271,40)
            return p
        row=[]
        for b in range(part.steps):
            angle=tau*b/part.steps-pi/2
            u,v=crescent(angle)
            az=phi+spread*u
            width_here=spread*max(.1,sin(min(h,pi/2)))*80
            p=mantle(az,lift+max(.03,width_here*.59)*v)
            if i==steps:p+=V((s*u*.06,0,.02*u))
            row.append(part.pt(p,satin(t,angle,p)*(.92+.057*sin(j)),(.288+.033*cos(4*angle+j),0,.04)))
        if i%3==0:
            p=mantle(phi,lift)
            ctrl.append((*p,max(.03,width_here),.22*width_here))
        grid.append(row)
    part.strip(grid,True,True);guide(ctrl,'Combed mantle')
# The entire back follows one swept surface. Sections through the shoulder
# change depth and curvature together so the visible ends form a soft wave.
def cascade(a,z,loft=0):
    w=66+37*G(z-400,61)+19*G(z-490,36)
    base=646+37*G(z-400,52)+27*G(z-481,29)
    back=712+41*G(z-395,52)+30*G(z-478,37)
    bend=sin(a*2.7+z*.038)*4.8
    return V(((w+loft)*sin(a)+bend,base+(back-base+loft)*cos(a),z))
for s in [-1,1]:
    for j,params in enumerate([
        (29,79,1.86,17,3,-6),(43,93,1.97,21,5.6,-12),
        (64,105,2.44,16,1.82,-6),(86,131,3.06,24,5.61,-9),
        (115,145,3.68,20,2.25,-19),(140,156,3.27,23,6.2,-8),
        (166,182+4*s,3.58,22,5.3+2.5*s,-4)]):sweep(s,j,*params)
# Overlapping sheets curve across the crown towards the ear. Stagger
# their ends around the pin and taper the ridges into the nape.
for s in (-1,1):
    for j,(start,end,h,breadth,rise) in enumerate([
            (40,88,1.73,14,6.8),(64,105,1.88,16,7.9),
            (85,116,2.05,16,7.3),(104,132,2.34,13,8.7),
            (126,151,2.51,15,6.3),(149,164,2.76,13,7.8)]):
        if j<2:continue
        guide_points=[]
        for i in range(10):
            t=i/9
            phi=s*radians(start+(end-start)*ease_span(t)-4.9*sin(t*pi))
            a=.09+(h-.09)*t
            normal=skin_normal(phi,a)
            weight=sin(t*pi)**.75
            p=dome(phi,a)+normal*(1.4+(rise-2.4)*weight-4*t**7-2.2*G(j-4.4,1.32))
            p.z+=1.9*sin(5*t+j*.9)
            if j==2:p.y+=5.3*G(p.z-254,15)
            guide_points.append((*p,.06+1.18*breadth*weight,.06+4.3*weight))
        axis=(s*sin(radians(start+22)),-cos(radians(start+22)),-.27)
        lock(guide_points,1,9,23,'Crown sweep',axis)
lining=Part(2,'Under hair');lining.steps=15
rows=[]
for i in range(11):
    t=i/10;line=[]
    for j in range(15):
        a=(j-7)*.218
        z=258+t*(194+10*cos(5*a+.6)-9*abs(a)**2)
        p=cascade(a,z,-4.4+1.45*sin(7*a+z*.029))
        line.append(lining.pt(p,mix(lin('a69da1'),lin('dfdad4'),.47+.25*cos(9*a+t)),(.366,0,.245)))
    rows.append(line)
lining.strip(rows,False,True)
for s in [-1,1]:
    for j in range(5):
        a=.091+.322*j
        wave=sin(j*4.7+s*1.41)
        knots=[]
        # Different lengths, widths and offsets let an inner layer show through.
        lead=(7,-2,11,-6,8)[j];curl=(.7,-1.1,1.2,-.86,.93)[j]
        for i,(z,r) in enumerate([(210,5),(250,15),(300,18),(345,21),(381,23),
                                   (417,23),(452,18),(476,10),(497,.03)]):
            t=i/8
            z+=(wave*14+(6,-38,4,-23,-12)[j])*t*t+5*sin(2*j+4*t)
            angle=s*(a+.11*sin(6*t+.58*j+s*.3)+.117*sin(10*t+j*.63)*t)
            loft=lead+4.7*sin(6*t+j*.67)-4*G(z-269,36)
            p=cascade(angle,z,loft)
            p.y-=17*G(z-225,45)
            p.y+=curl*(17*G(z-349,27)-12*G(z-403,32)+9*G(z-460,31))
            p.x+=s*curl*(9*G(z-363,33)-7*G(z-443,28))
            p.y+=14*t**6
            p.x-=s*(6+5*curl)*t**8
            breadth=r*(1+.10*sin(3*j+5*t)+.09*wave)*(1.05,1.02,1.12,.97,1.03)[j]
            knots.append((*p,breadth,max(.025,breadth*.78)))
        lock(knots,1,7 if j<3 else 8,14,'Long wave',(s*sin(a),cos(a),.05))
    # The fine strands follow the shoulder instead of branching out at the ears.
    lock([(66,674,273,1,1),(92,681,302,2.12,1.87),
          (106,692,327,2.49,1.78),(117,714,356,2.66,1.84),
          (116,730,387,1.83,1.42),(103,739,417,.09,.08)],s,5,15,'Loose silk')
lock([(0,605,159,3,3),(-8,580,143,3.1,3.1),(-4,585,132,3.2,3.25),(5,598,128,2.57,2.6),(15,611,131,1.6,1.67),(20,619,136,.07,.1)],n=6,l=23,label='Ahoge')
lock([(-21,599,167,1,1),(-51,583,182,2.4,2),(-81,600,188,1.58,1.3),(-91,617,178,.09,.09)],n=6)
lock([(-58,627,282,4,4),(-64,607,324,7,5),(-62,610,342,6.7,5),
      (-57,593,366,6,5),(-48,582,394,5,4),(-51,581,407,3,2),(-68,585,419,.04,.02)],l=22,n=8)
lock([(-49,626,295,3,3),(-68,610,347,3.3,3),(-60,595,368,3,2.8),(-53,586,389,3.1,2.6),(-68,582,402,.05,.06)],n=6)
for j in range(3):
    controls=[]
    for i in range(31):
        t=i/30;a=t*tau*1.94+.17*sin(t*5)-.09*sin(t*tau)+j*tau/3
        # The upper arc wraps the shoulder. Past the crest the braid hangs free.
        w=(1.177-.564*t)*(1+.1*sin(t*8+j*1.18))
        z=293+124*t
        lead=ease_span((t-.70)/.30)
        cinch=ease_span((t-.84)/.16)
        # Lift the weave over the shoulder seam before gathering all three
        # strands through the centre of the bow. Keep the woven phase.
        x=60-t+5.5*sin(pi*t)**1.24+9.99*cos(a)*w*(1-.70*cinch)
        x+=3.14*G(z-326,19)-1.75*lead-1.73*G(z-374,28)
        y=664-90*t+4.1*sin(2*pi*t)+12.1*sin(pi*t)**2+7.45*sin(2*a)*w*(1-.72*cinch)
        y+=12.8*G(z-294,17)+6.8*G(z-317,20)-9.4*G(z-368,21)-5.6*G(z-357,11)+7.9*lead
        x-=4.7*G(z-293,13)
        z+=G(z-329,20)-1.25*cinch
        controls.append((x,y,z,(9.12+.57*sin(a))*w*(1-.45*cinch),6.1*w*(1-.37*cinch)))
    lock(controls,n=7,l=39,label='Three strand plait')
braid_ends=[]
braid_ends.append(lock([(60,565,415,4,3),(60,561,427,10,7),(57,560,445,8.1,6.7),(59,563,458,3.6,3),(67,569,466,.01,.1)]))
braid_ends.append(lock([(60,566,417,4,3),(53,561,435,5,3),(54,561,449,4,3),(59,564,459,.01,.01)],n=6,l=13))

for s in (1,-1):
    # Silver underlocks frame the neck without pulling the overlying curls flat.
    for inner in (0,1):
        locks=lock([(58,659,274,6,4),(64,647,310,14,7),
                    (57-7*inner,637+inner*5,333,18,8),
                    (63-16*inner+3*s,632+inner*6,355,18,8),
                    (73-12*inner,659,383,16,8),(89-12*inner,694,413,11,5),
                    (78-8*inner,713,448+7*s,.1,.1)],s,6,12,'Nape curl',(.36*s,-1,0))
        for i,c in enumerate(locks.col):
            locks.col[i]=mix(c,lin('dfdad4'),.24)
            locks.prop[i]=(.31,0,.245)
    lock([(58,664,252,6,4),(71,654,299,14,10),(66,649,346,22,14),
          (69,648,360,21,13),(83,683,395,24,19),(101,694,434,13,11),
          (85,703,478,.1,.1)],s,7,16,'Nape curl',(s,.18,0))
    lock([(53,643,262,4,4),(64,642,305,12,8),(64,633,341,13,10),
          (69,642,365,19,13),(86,663,396,17,12),(91,698,442,6,3),
          (81,708,460,.1,.1)],s,7,16,'Nape curl',(s,.34,0))
    lock([(54,664,250,6,5),(70,653,301,15,12),(78,643,324,13,10),
          (85,655,349,18,15),(104,675,374,16,13),(113,682,405,13,9),
          (104,709,428,8,5),(89,716,455,4,3),(76,719,466,.08,.1)],s,8,17,'Nape curl',(s,.16,0))
    lock([(55,651,269,4,3),(69,645,303,10,7),(75,632,327,10,7),
          (74,646,345,10,7),(87,659,358,7,5),(93,674,389,.06,.06)],s,7,13,'Nape curl',(s,.37,0))
# A long crest and two differently phased, thin waves bridge each ear
# to the nape. Their sweep is independent of the combed underlayer.
for s in (-1,1):
    lock([(66,650,244,1.67,1.29),(77,684,281,3.27,2.35),(89,700,315,4.21,3.21),
          (127,718,359,4.87,3.28),(117,739,386,3.68,2.97),(108,751,414,.03,.04)],
          s,7,26,'Loose silk',(.7*s,.55,0))
    lock([(62,678,252,1.42,1.37),(80,680,298,2.27,1.67),(106,702,329,2.34,1.84),
          (119,733,344,2.35,2.23),(113,733,367,1.83,1.22),(124,736,396,.03,.02)],
          s,6,24,'Loose silk',(.44*s,.7,0))
# Thin strands on the far side of the face leave the eyes clear in profile.
for s in (-1,1):
    lock([(65,661,263,.4,.5),(79,679,299,1.14,1.47),(101,684,317,1.15,.97),
          (111,721,341,1.37,1.46),(102,730,352,.05,.05)],s,6,19,'Loose silk')
    if s>0:continue
    lock([(49,573,174,.91,1),(81,596,202,1.25,1.19),(86,597,230,1.45,1.23),
          (85,611,253,.95,.91),(73,630,266,.1,.06)],s,6,26,'Crown accent')
# Wisps stay outside the back silhouette, then fall behind the shoulder.
for s in (-1,1):
    lock([(66,662,248,1,1),(78,682,289,2.2,1.6),(104,696,314,1.91,1.63),
          (119,711,339,2.03,1.76),(95,715,371,1.46,1.32),(86,718,399,.06,.06)],
          s,6,22,'Loose silk',(.7*s,.6,0))
    lock([(63,663,269,.3,.27),(80,675,316,1.52,.89),(116,704,348,2.88,1.97),
          (128,719,377,2.63,1.64),(103,742,428,.07,.09)],
          s,6,21,'Loose silk',(.72*s,.6,0))
# Two interleaved locks join the nape to the shoulder. Their wave crests
# are staggered so that they meet behind the braid without a hard V.
for s in (-1,1):
    for i in range(2):
        offset=4.5*s+i*9
        lock([(55,657,274,4.5,4),(61+i*5,649,304,13,9),
              (62+i*13,650,328+offset,17,9),(56+i*16,665,350+offset,20,10),
              (56+i*23,684,383+offset,20,10),(64+i*20,693,403+offset,18,8),
              (58+i*19,685,438+offset,12,7),(52+i*17,682,460+offset,.05,.04)],
             s,8,21,'Nape curl',(.38*s,-1,0))
    # Fill the dark gap between the neck and the inner locks. The inner
    # surface curves continuously behind the collar, above its back seam.
    lock([(23,676,279,7,6),(36,684,308,18,9),(39,679,337,22,12),
          (35,682,351,23,10),(32,704,377,20,8),(46,715,400,13,7),
          (53,720,422,.05,.04)],s,10,18,'Nape curl',(.12*s,-1,0))
    lock([(72,648,283,4,3),(81,663,314+3*s,9,5),
          (85,681,337+5*s,10,6),(93,691,361+5*s,10,5),
          (95,700,380,9,5),(88,707,405,6,3),(78,712,423,.06,.04)],
         s,7,21,'Nape curl',(.4*s,-1,0))
# Eighteen tapered cards on the outside of the solid fringe.
# Card-local U follows the width, V follows the length. Bake a comb in atlas UV.
def filament_bank(ctrl,s,phase):
    tuft=Part(2,'Veil • fringe');tuft.steps=2;rows=[]
    for i in range(13):
        t=i/12
        x,y,z,r=interp(ctrl,t)
        ring=[]
        for side in (-1,1):
            pt=V((x*s+side*r*.91+1.35*sin(t*6.4+phase)*sin(pi*t),y+side*.41*sin(t*pi+phase),z-side*1.28*sin(pi*t)))
            co=mix(lin('a09697'),lin('e7e2df'),.72+.12*side*sin(1.3*phase))
            ring.append(tuft.pt(pt,co,(.32,0,.047)))
        rows.append(ring)
    tuft.strip(rows,False,True)
for s in (-1,1):
    for h,ctrl in enumerate([
        [(2,591,158,2),(3,549,181,5),(5,537,211,6),(6,537,239,4),(11,547,259+s*4,.15)],
        [(5,588,158,2),(13,549,181,6),(17,537,208,6),(20,539,236,5),(27,548,248+s*2,.15)],
        [(7,592,159,2),(25,553,176,7),(31,538,206,5),(33,541,229,3),(42+s*3,549,245,.1)],
        [(8,592,159,2),(31,551,181,6),(43,542,211,6),(48,547,232,3),(58,561,257,.1)],
        [(2,594,155,2),(16,556,174,5),(21,538,202,6),(16,537,226,3),(8,547,243+s*5,.08)],
        [(10,593,157,2),(33,554,182,5),(46,539,207,5),(57,551,226,4),(68,574,244,.1)],
        [(45,557,210,2),(55,558,239,4),(57,564,268,3),(56,571,289,2),(47,574,301,.08)],
        [(55,572,226,1),(62,568,258,4),(62,571,290,3),(56,577,314,2),(46,580,327,.1)],
        [(2,596,156,2),(31,572,167,5),(54,561,190,5),(67,565,219,3),(77,588,235,.12)]
    ]):filament_bank(ctrl,s,h*.67+s*.38)

# Shape the silhouette in portrait coordinates. Deflect the upper locks and
# their curves together, keeping the part and the little cowlick connected.
def crown(p):
    z=473-p.z/unit
    if p.y<-.094 and z<302:
        p.y+=unit*5.25*G(z-214,52)*min(1,(-p.y/unit-62)/23)
    p.y+=unit*(6.2*G(z-173,30)+9.1*G(z-132,19))
    p.y+=unit*(19.2*G(z-282,43)*G(p.y/unit+53,22)*G(abs(p.x/unit)-59,21))
    if z<320 and p.y < -.013:
        xx=abs(p.x/unit)
        p.y+=unit*(13.3*G(xx-50,14)*G(z-290,28)+1.43*G(xx-50,37)*G(z-174,23))
        p.y+=unit*1.8*G(xx-15,26)*G(z-220,28)
    if z<285:
        # Round the crown in profile, then turn the fringe into the brow.
        depth=p.y/unit
        p.z+=unit*(5.89*G(z-181,32)*G(depth+56,26)+12.4*G(z-173,31)*G(depth-35,37)-1.4*G(z-151,9)*G(depth+21,20))
        p.y+=unit*(8.1*G(depth+1,45)*G(z-192,44)+9.1*G(depth-81,32)*G(z-226,45))
    if z<268:
        depth=p.y/unit
        p.y+=unit*(4.25*G(depth+75,16)*G(z-183,19)-4*G(depth+66,23)*G(z-218,28))
        p.z+=unit*4*G(depth+1,41)*G(z-159,20)
    if z<225:
        # Set the front edge into the crown. Fade the pressure toward the brow.
        p.y+=unit*1.25*G(z-177,19)*G(p.y/unit+80,14)*G(p.x/unit,28)
    if z<234:
        w=min(1,(234-z)/79)
        p.z+=unit*.70*w*w*(3-2*w)
        p.x*=1+.082*G(z-202,36)
    # Carry the front sweep over the temples and down beside the cheek.
    x=abs(p.x/unit)
    depth=p.y/unit
    p.z-=unit*(4.14*G(z-149,21)*G(depth-23,69)-5.82*G(z-135,18)*G(depth+31,32))
    p.x*=1+.024*G(z-237,24)*G(x-71,24)-.025*G(z-217,21)*G(x-79,9)
    if z<300:
        p.y+=unit*11.3*G(z-275,20)*G(depth+49,19)*G(x-61,14)
    p.y-=unit*3.9*G(depth+69,37)*G(z-191,23)
    p.y+=unit*4.5*G(depth+72,21)*G(z-243,21)
    p.y-=unit*3.21*G(depth+65,36)*G(z-167,16)
    p.z-=unit*3.5*G(depth+50,23)*G(z-177,26)*G(x-24,39)
    p.y+=unit*4.17*G(z-188,34)*G(depth+79,25)
    p.y-=unit*5.83*G(z-224,39)*G(depth-86,16)
    p.z+=unit*5.09*G(z-161,35)*G(depth-26,48)
    p.y-=unit*6.28*G(z-207,22)*G(depth+78,27)*G(x-32,31)
    p.z-=unit*1.46*G(z-155,17)*G(x-3,28)
    p.z-=unit*.4*G(z-160,24)*G(depth+18,26)
    if z>248 and depth<0:
        k=G(z-296,26)*G(x-54,13)*G(depth+28,22)
        p.x*=1-.048*k
        p.y-=unit*4.1*k
        p.y+=unit*8.5*G(depth+38,24)*G(z-270,21)*G(x-60,21)
        # Keep small curls beside the jaw rather than crossing the mouth.
        p.x*=1+.028*G(x-47,17)*G(z-314,21)
        p.z-=unit*6.5*G(x-56,13)*G(z-345,17)*G(depth+32,22)
    # Press the front roots into a rounded arc without moving the cowlick.
    if depth<0 and z<194:
        blend=G(z-165,21)*G(depth+47,36)
        p.z-=unit*(10.46*G(depth+62,23)-.55*G(depth+36,21))*blend
        p.y-=unit*2.55*blend
    if z<280 and depth<0:
        # Rest the wispy tips against the forehead in profile.
        p.y+=unit*(10.1*G(z-254,23)*G(depth+81,20)+2.3*G(z-235,12)*G(depth+93,18))
        p.z+=unit*1.7*G(depth+84,15)*G(z-256,20)
        p.z-=unit*3.1*G(z-154,16)*G(x-21,11)*G(depth+42,28)
        p.z-=unit*2.6*G(z-155,13)*G(x-32,16)*G(depth+27,27)
        p.y-=unit*3.6*G(z-183,20)*G(depth+80,23)
        p.y+=unit*2.3*G(z-209,21)*G(depth+91,16)
def lie_over_brow(p,name):
    # Keep the tips tangent to the forehead. A soft depth limit preserves
    # the blade's crescent and avoids a blunt intersection at the hairline.
    if name not in ('Soft fringe','Parted fringe','Moon silk','Veil • fringe'):return
    z=473-p.z/unit
    x=abs(p.x/unit)
    if not (201<z<276 and x<57 and p.y<-.084):return
    weight=ease_span((z-201)/25)*ease_span((57-x)/15)*ease_span((276-z)/9)
    clearance=3.4 if name=='Veil • fringe' else 2.9
    distance=632+p.y/unit-surface(x,z)+clearance
    p.y-=unit*weight*.5*(distance+sqrt(distance*distance+1.3))

for part in B[2]:
    for pt in part.v:
        crown(pt)
        if part.name=='Veil • fringe':
            # Comb the outside cards into the main arc, fading in towards the tips.
            z=473-pt.z/unit
            pt.y+=unit*(2.45*G(z-211,27)+1.52*G(z-242,24))
        lie_over_brow(pt,part.name)
        if part.name=='Ahoge':
            pt.z-=unit*2.36
            pt.y+=unit*4.05
            pt.x-=unit*1.38
for path in paths.objects:
    if path.type=='CURVE' and path.data.dimensions=='3D':
        for spline in path.data.splines:
            for pt in spline.bezier_points:
                co=pt.co.copy();crown(co)
                lie_over_brow(co,path.name.removeprefix('Guide • ').split('.')[0])
                pt.co=co

# Fit the face-framing locks in the same 3-D coordinates as the eyelids and
# cheekbones. Each guide carries half width and depth. Turn the section's
# normal towards the temple rather than flattening it against the camera.
def ribbon(name,points,s=1,tone=1.,steps=36):
    controls=[(x*s,y,z,w,d) for x,y,z,w,d in points]
    guide(controls,name)
    part=Part(2,name)
    thin=max(p[3] for p in points)<4
    part.steps=10 if thin else 18
    section=[]
    for i in range(steps+1):
        t=i/steps
        x,y,z,w,d=flowing(controls,t)
        taper=ease_span((t-.71)/.29)
        w*=1-.46*taper
        d*=1-.56*taper
        tangent=V((flowing(controls,t+.002)-flowing(controls,t-.002))[:3]).normalized()
        outward=V((x/86,-max(.16,(636-y)/81),min(0,(z-228)/87))).normalized()
        across=outward.cross(tangent).normalized()
        normal=tangent.cross(across).normalized()
        ring=[]
        for j in range(part.steps):
            a=tau*j/part.steps-pi/2
            u=cos(a)
            pt=V((x,y,z))+across*(u*w)+normal*(d*(.78*sin(a)-.62*u*u))
            bright=.59+.096*sin(a)+.054*sin(5*a+t)+.028*sin(9*a-1.5*t)
            col=mix(lin('787885'),lin('d5d3d3'),bright)
            col*=tone*(1-.29*G(t,.16)-.15*u**8-.13*G(t-1,.18))
            ring.append(part.pt(pt,col,(.354+.03*cos(3*a),0,.067)))
        section.append(ring)
    part.strip(section)

# The fringe splits to either side of the bridge. A narrow transparent card
# can add flyaways but does not define any of these silhouettes.
ribbon('Parted fringe',[(0,600,157,1,.7),(-6,565,167,11,4),(-11,548,185,17,6),
       (-10,543,208,18,6),(-7,545,232,15,5),(0,553,251,10,3),
       (8,558,262,5,1.4),(14.6,562,266.6,.08,.08)])
ribbon('Soft fringe',[(0,599,157,.1,.1),(7,563,167,7,3),(13,547,187,11,4),
       (14,542,210,11,4),(13,545,232,7,3),(11,554,247,3,1),(12,558,255,.08,.08)],tone=.96)
ribbon('Soft fringe',[(-1,591,157,.1,.1),(-5,558,171,4,1.7),(-6,541,192,5,2.1),
       (-4,536,211,4,1.8),(2,539,227,2,.7),(11,545,239,1.4,.4),(18,550,243,.06,.03)],tone=1.07)
ribbon('Soft fringe',[(-2,588,160,.1,.1),(-16,553,178,6,2),(-21,544,202,7,2.8),
       (-23,545,222,5.1,1.8),(-19,548,244,3,1.25),(-10,551,261,.02,.02)],tone=.92)
for s in (-1,1):
    ribbon('Parted fringe',[(2,598,158,1,.8),(15,565,164,10,4.3),(27,549,181,15.4,5),
           (34,546,204,15.7,5.2),(40,552,224,13.4,4),(46,562,242,9.3,2.7),
           (58,587,260-s*1.61,.09,.08)],s)
    ribbon('Soft fringe',[(4,592,158,.1,.1),(19,556,173,4,2),(26,545,200,6,2.8),
           (30,548,221,4.9,1.8),(34,555,240,3.37,1.2),(42,568,255+s*2,.08,.08)],s,.94)
    ribbon('Over ear',[(4,602,156,1,1),(25,574,161,11,4.1),(44,559,178,16,5.1),
           (53,556,205,17,5.9),(59,568,223,15,5.8),(65,583,238,11,4.5),
           (76,610,255,9.6,2.3),(83,649,262,.08,.06)],s,.94)
    ribbon('Crown sweep',[(2,603,155,.1,.1),(27,587,153,10,4.5),(51,575,171,15,5.7),
           (66,573,198,17,6.7),(73,585,228,14,5),(79,609,246,8,3),(85,635,254,.04,.04)],s)
    ribbon('Crown sweep',[(7,610,154,.2,.1),(39,605,159,9,3),(61,592,176,14,4),
           (73,592,201,16,5.4),(79,610,229,14,6),(80,637,249,8,3),(76,665,254,.04,.04)],s,.95)
    # The short tip turns in above the blush, the longer lock clears the jaw.
    ribbon('Cheek',[(44,565,206,3,1.6),(58,582,230,8,3.5),(64,601,252,8.1,3.5),
           (64,609,274,7.2,3.4),(60,604,290,5,2.1),(55,596,298,3.2,1.7),
           (45.4,580.3,303.5+s*.84,.06,.06)],s,1.1)
    ribbon('Temple',[(49,573,209,4,3),(65,598,236,11,4.7),(69,616,263,12,5.1),
           (67,619,290,13,5.2),(61,615,316,11,4.3),(51,608,332,9.7,2),
           (39,596,341+s*.85,.06,.06)],s,1.025)
    ribbon('Side locks',[(65,591,216,4,2),(71,617,243,10,4),(74,630,268,10,5),
           (73,632,289,10.4,4.6),(66,627,313,7.8,3),(56,616,328,.08,.06)],s,.94)
    ribbon('Cheek sweep',[(59,579,238,1,.7),(67,606,268,2.8,1.3),(63,607,291,2.9,1.3),
           (55,598,308,1.34,.7),(48,590,314,.05,.04)],s,.93,24)
    ribbon('Cheek sweep',[(65,597,239,1,.5),(70,609,274,2.1,.9),(69,607,294,2.35,.82),
           (59,605,318,1.9,.8),(47,595,337,.03,.03)],s,1.05,26)
    ribbon('Crown accent',[(1,598,155,.1,.1),(21,563,162,2.2,.8),(37,548,175,2.7,.95),
           (49,543,194,2.3,.7),(55,545,211,1.6,.6),(62,557,225,.04,.03)],s,1.06)
ribbon('Crown accent',[(26,554,164,.08,.04),(48,553,177,1.6,.74),(63,553,200,1.3,.71),
       (62,553,213,1,.52),(54,549,221,1,.42),(41,544,220,.05,.04)],tone=1.16)


def nape_spread(z):
    # Fullest directly behind the ears. Fade out at the existing outer turn,
    # so the shoulder ends still fit the same camera without clipping.
    near=min(1,max(0,(z-265)/41))
    far=min(1,max(0,(391-z)/50))
    return (1+.148*near*near*(3-2*near)*far*far*(3-2*far))
# Ease each rear ribbon away from the raised embroidery and hem. Keep the
# underside on the outside of the cape even where the wide section curls in.
for part in B[2]:
    if part.name not in ('Long wave','Under hair','Nape curl','Combed mantle'):continue
    for point in part.v:
        z=473-point.z/unit
        grow=max(0,min(1,(z-276)/98))
        side=1 if point.x>0 else -1
        outer=ease_span((abs(point.x)/unit-33)/56)
        wave=4.7*G(z-346-6*side,32)-10.8*G(z-393+5*side,29)+3.3*G(z-438,33)
        point.x*=(1+.087*grow*grow*(3-2*grow))*nape_spread(z)
        point.x+=unit*side*outer*wave
        x=abs(point.x)/unit
        # The rear envelope must not sweep across the curled ear rim.
        if 216<z<348 and x>48:
            depth=ear_depth(x,z)+9
            k=min(1,max(0,(x-48)/12))*min(1,max(0,(z-216)/43))*min(1,max(0,(348-z)/55))
            delta=(depth-632)*unit-point.y
            point.y+=.5*(delta+sqrt(delta*delta+(.0035)**2))*k*k*(3-2*k)
        u=min(1,max(0,(z-360)/104))
        radius=87+57*u
        y=637+(64+31*u)*sqrt(max(.08,1-(x/radius)**2))-14*max(0,min(1,(z-476)/18))
        y+=7*G(x-112,18)*G(z-430,27)
        d=(y-632)*unit-point.y
        blend=min(1,max(0,(z-330)/46))
        # Soft minimum distance retains the folds on the inside of each crescent.
        bias=(6+1.75*(1+sin(x*.084+z*.022)))*unit
        point.y+=(d+sqrt(d*d+bias*bias))*.5*blend*blend*(3-2*blend)
    if part.name in ('Long wave','Nape curl','Combed mantle'):
        # Relax along the length, keeping the crescent section intact. The
        # outer turn and the combed stems no longer make right-angled elbows.
        n=part.steps
        for __ in range(2):
            old=[v.copy() for v in part.v]
            for i in range(n,len(old)-n):
                v=part.v[i];z=473-v.z/unit
                if 215<z<438:
                    u=.23*G(z-315,74)+.172*G(z-383,33)
                    delta=(old[i-n]+old[i+n])*.5-old[i]
                    v.x+=delta.x*u;v.y+=delta.y*u*1.45
# Brush the nape away from the braid. Use a rounded transition into the
# length behind the shoulder instead of clipping the plait under the wave.
for part in B[2]:
    if part.name not in ('Long wave','Nape curl','Combed mantle','Under hair'):continue
    for pt in part.v:
        x,y,z=pt.x/unit,632+pt.y/unit,473-pt.z/unit
        strength=G(z-339,41)*G(y-656,46)*G(x-76,45)
        pt.y+=unit*27.6*strength
        pt.x-=unit*4*strength
        pt.x*=1-.105*G(z-329,35)*G(abs(x)-108,38)
        # In profile the upper locks leave the ear in a shallow S, then
        # curl behind the shoulder before returning towards the collar.
        pt.y+=unit*(6.15*G(z-343,38)-5.6*G(z-406,34))*G(y-712,39)
        pt.y+=unit*G(y-731,28)*(4.1*G(z-381,22)-2.7*G(z-433,25))
for part in B[2]:
    if part.name!='Loose silk':continue
    for pt in part.v:
        z=473-pt.z/unit
        s=1 if pt.x>0 else -1
        pt.x*=1-.148*G(z-384+4*s,37)-.045*G(z-343,22)
        pt.y+=unit*3*G(z-375,39)
# Shoulder mantle. The two front edges flare apart beneath the clasp.
def drape(t,u):
    a=t*(pi-.29*u)+.29*u;f=cos(a)
    w=37+94*u**.57-3.85*G(u,.13)*max(0,f)**.73
    depth=46+45*u**.62
    # Several unequal folds grow out from the clasp and run over the shoulder.
    theta=a+.059*sin(a*3.7+u*2.2)-.12*u
    fall=sin(pi*u*.76)**.82
    pleat=(3.7*sin(theta*10-.72)+1.73*sin(15*theta+.72)+.45*cos(theta*23))*fall
    pleat+=2.6*sin(18*a-1.95*u)*G(u-.11,.22)*sin(2*a)
    pleat+=1.45*sin(11*a+.73)*G(u-.97,.21)
    # Fan of broad valleys radiating from the brooch.
    arc=(t+.018)/(.08+u**.88)
    pleat+=fall*max(0,f)**1.2*(4.3*sin(arc*19+1.2)+2.05*sin(arc*35-.2))
    pleat+=4.7*fall*sin(theta*7+.64*u)
    # Two broad troughs spread out from the clasp. Keep the embroidery
    # and the shoulder contact area on the same underlying surface.
    fold=G(u-.50,.39)*ease_span(u/.16)*max(0,f)**1.6
    pleat+=fold*(5.4*G(a-.31-.19*u,.15)-5.8*G(a-.52-.22*u,.15)
                 +3.35*G(a-.81-.24*u,.21))
    pleat+=6.4*G(a-.61-.27*u,.14)*G(u-.57,.42)-4.3*G(a-.91-.32*u,.13)*G(u-.53,.42)
    x=(w+pleat)*sin(a)
    y=627-(depth+pleat)*f+9.5*G(abs(x)-60,24)*G(u-.84,.25)*max(0,f)
    y+=17*G(x,50)*u**.83+29*G(abs(x)-66,32)*min(1,u*3.6)*max(0,f)**.64
    z=361+34*max(0,f)**2.28*(1-u)+u*(70+51*(1-abs(sin(a))**.77)+10*max(f,0)) + 3*sin(a*8+.55)*u
    z+=u**1.7*(-3.8*G(a-1.38,.61)+8.7*G(a-1.89,.44)+12.4*G(a-.56,.29))
    z-=14*G(u-.19,.21)*G(a-1.53,.79)
    z+=.36*sin(12*theta)*u**1.64+pleat*.32 + u**2*(3-6.7*G(a-1.54,.42)+3.1*G(a-.81,.31))
    # Drop the centre of the lace to the top of the amber mount.
    z+=1.52*G(a,.62)*G(u,.175)-1.75*G(a-1.49,.53)*G(u-.15,.18)
    if u<.14:z+=u*6
    return V((x,y,z))
def piping(points,r,c='cdb981',l=18,n=4):
    return wire(3,'Couching',points,r,c,n,l,(.56,.255,.033),axis=(0,1,.01))
def leaf(k,name,p0,p1,width,col,axis,fold=1.5):
    v=V(p1)-V(p0);N=V(axis).normalized();u=N.cross(v).normalized()
    part=Part(k,name);grid=[]
    lily=name=='Lily lance'
    steps=18 if lily else 6
    for j in range(steps+1):
        f=j/steps;w=(.022+.97*sin(pi*f)**.8)*width
        strip=[]
        for i in ([-1,-.55,-.08,0,.08,.55,1] if lily else [-1,0,1]):
            p=V(p0)+v*f+u*i*w+N*(sin(pi*f)*fold*(1.8-abs(i)))
            c=lin(col)*(.84+.27*f+.19*(i==0))
            if lily:
                p+=N*(1.8*sin(2*pi*f)*i+.27*(i==0)*sin(pi*f))
                c=mix(c,lin('cfda79'),.46*(i==0)*sin(pi*f))
            strip.append(part.pt(p,c))
        grid.append(strip)
    part.strip(grid,False,True)
    part.shell=.39
    return part
def bell(p,r,tilt=0):
    part=Part(3,'Convallaria');rows=[]
    for h,rad in [(-1,.08),(-.95,.34),(-.82,.63),(-.61,.87),(-.35,.98),
                  (-.12,1),(.13,.965),(.37,.86),(.61,.775),(.72,.82),(.79,.94),(.82,1)]:
        ring=[]
        for j in range(36):
            a=tau*j/36
            roll=max(0,h/.82)**3
            scallop=.5+.5*cos(6*a)
            z=(h+(.30*scallop-.12)*roll)*r
            width=rad*r*(1+(.20*scallop-.12)*roll+.019*cos(6*a))
            tint=mix(lin('b3b891'),lin('fffdf1'),min(1,(h+1)*1.31))
            ring.append(part.pt(V(p)+V((width*cos(a)+z*tilt,width*sin(a),z)),tint,(.46,0,.095)))
        rows.append(ring)
    part.strip(rows,True,True);part.shell=.32
    orb(3,'Pollen',V(p)+V((r*tilt,0,r*.65)),(r*.36,)*3,'fbda89',12,6)
for p,r,t in [((84,566,229),9.57,.04),((98,573,225),5.8,-.18),((95,575,248),8.2,.12),((112,597,216),3.6,.12)]:
    wire(3,'Bent stem',[(76,601,258),(79,581,218),(p[0]-5,p[1],p[2]-r-5),(p[0],p[1],p[2]-r*.8)],.89,'73863e',8,24)
    bell(p,r,t)
for p0,p1,w,c in [((74,595,246),(104,588,190),10,'758f37'),((72,592,247),(86,577,205),6,'5c772d'),((76,587,252),(121,602,238),8,'729447'),((78,584,243),(107,607,209),5,'445d2d')]:
    leaf(3,'Lily lance',p0,p1,w,c,(.45,-.89,0),3.7)
# Scale the entire pin around its stem so leaves and pollen stay attached.
lily_pivot=vec((78,658,257))
pin=vec((97,662,227))
for element in B[3]:
    if getattr(element,'shell',0):element.shell*=.9
    for pt in element.v:
        x=pt.x/unit;z=473-pt.z/unit
        pt.y+=unit*(56+.71*(x-85)+5.6*G(z-203,26))
        pt.x+=unit*(6.38-8.5*G(x-113,17))
        pt.y+=unit*(8.1+.27*(x-90))
        pt.x+=unit*6.9*G(x-83,12)*G(z-229,14)
        if element.name=='Lily lance':pt.x+=unit*(6.8*G(z-207,22)-2.8*G(z-237,14))
        pt[:]=lily_pivot+(pt-lily_pivot)*.95+V((.3*unit,2.6*unit,1.8*unit))
        # Rotate the spray around the pin so the first bell clears the temple.
        pt.y+=unit*(7.67+1.87*G(z-247,16)-7.6*G(x-112,12)+3.5*G(x-85,10))
        pt.x+=unit*(2.2+3.66*G(z-244,13)+12.4*G(x-110,9)-.71*G(z-204,15))
        pt.z+=unit*(2.01*G(z-229,18)+5.05*G(z-207,19)+3.9*G(x-113,15))
        if element.name=='Lily lance':pt.y-=unit*6*G(z-240,20)
        pt.x-=unit*(4.65*G(z-236,29)+1.1)
        pt.y-=unit*(4.3*G(z-222,20)+.95)
        # The stem, petals and pollen share the same final attachment.
        pt[:]=lily_pivot+(pt-lily_pivot)*.904+unit*V((3.6,5.3,2.9))
        # Pivot at the centre of the bells so a smaller spray stays above the helix.
        pt[:]=pin+(pt-pin)*1.07+unit*V((-2.46,-10.3,-3.1))
# Remember the boundary before adding clothing. All trim and the brooch
# must follow the same turn into the sternum as the cloth beneath them.
costume_start=len(B[3])
# Neck to shoulders
def torso(k,name,rows,col,n=28):
    part=Part(k,name);grid=[]
    for i,(z,x,y,mid) in enumerate(rows):
        ring=[]
        for j in range(n):
            t=tau*j/n+pi
            px=x*sin(t)
            offset=18*G(abs(px)-62,26)*max(0,cos(t)) if k==3 else 0
            ring.append(part.pt((px,mid-y*cos(t)+offset,z),col))
        grid.append(ring)
    part.strip(grid,rev=True)
torso(0,'Neck',[(304,27,31,627),(330,23,29,624),(347,22,26,622),(358,24,28,620),(367,31,32,618),(376,40,34,621),(387,54,37,623),(408,60,39,625)],'ffceb5')
neck=B[0][-1]
for i,pt in enumerate(neck.v):
    neck.col[i]=mix(neck.col[i],lin('966058'),.95*G(473-pt.z/unit-338,18))
torso(3,'Bodice',[(386,40,33,622),(405,53,46,629),(446,78,59,629),(482,92,72,624)],'f8e8cd')
for s in (1,-1):
    orb(3,'Linen sleeve',(s*84,642,481),(36,44,51),'f8e8d7',12,8)
    q=Part(3,'Cashmere');grid=[]
    for i in range(10):
        r=[]
        for j in range(41):
            p=drape(j/40,(i/9)**1.31);p.x*=s
            r.append(q.pt(p,lin('798f70')*(.935+.076*sin(j/40*32+i*.15)+.024*cos(i)),(.89+.043*sin(.91*j+.42*i),0,.014)))
        grid.append(r)
    q.strip(grid,False,rev=s>0)
    def hand(t,u,r=1.4):
        p=drape(t,u);p.x*=s;p.y-=r;p.z-=.73
        return p
    for u,width in [(1,.65),(.966,.285)]:piping([hand(t/39,u) for t in range(40)],width,l=34)
    for f in [0,.009]:piping([hand(f,i/13) for i in range(14)],.68 if f==0 else .34,l=15)
    for j in range(8):
        t=.018+j*.057;u=.897+.022*sin(j*1.74)
        p0=hand(t,u);p1=hand(t+.03,.882+.024*sin((j+.5)*1.74));p2=hand(t+.057,.897+.022*sin((j+1)*1.74))
        piping([p0,p1,p2],.283,'dcca97',l=8)
        for h in [-1,1]:
            p3=hand(t+.051,u-.045+h*.063)
            leaf(3,'Thread leaf',p1,p3,1.01,'ddcd9f',(0,-1,-.25),.32).shell=0
    for j in range(4):
        p=hand(.026,.27+.16*j)
        piping([p,p+V((5*s,0,-6)),p+V((7*s,0,-3)),p+V((5*s,0,-2))],.37,l=8)
    for j in range(13):
        t=j/36
        p=hand(t,0,1.)
        piping([p,p+V((1.48*s,-1.25,-7.45)),p+V((3.34*s,-.72,-8.23)),hand(t+1/36,0)],1.15,'fff1da',10)
    # The ribbon turns back through the knot. Its upper and lower rims follow
    # different arcs so the loop has an opening and a thin folded edge.
    loop=Part(3,'Silk bow • return');grid=[]
    for j in range(17):
        a=tau*(j%16)/16;u=(1-cos(a))*.5
        row=[]
        for h in (-1,0,1):
            x=60+s*(1.25+19.7*u+1.68*h*u)
            y=553-3.52*sin(a)+.58*h*h+u*.89*s-1.12*u*h
            z=416-(6.6-s*1.05)*u+(1.02+3.34*u)*h-2.24*sin(a)-.82*sin(u*pi)+1.64*u*u
            tint=mix(lin('46582d'),lin('98b966'),.40+.22*sin(a)+.24*h*h)
            row.append(loop.pt((x,y,z),tint,(.59,.01,.046)))
        grid.append(row)
    loop.strip(grid,False,s<0)
    # A returning narrow section gives the streamer a real 0.22 mm edge.
    tail=Part(3,'Silk bow • streamer');grid=[]
    for j in range(13):
        u=j/12
        x=60+s*(1.2+15.9*u+6.26*sin(u*pi)+2.79*sin(u*tau+.25*s)*u)
        z=417+(31-2.15*s)*u+1.3*sin(u*pi)
        y=553-3.26*sin(1.82*pi*u+.16*s)-1.6*sin(u*pi)-1.8*u
        twist=.60*sin(tau*u+.53*s)-.096*s
        width=(2.25+1.95*sin(pi*u*.86))*(1-.32*u)
        row=[]
        for side,front in [(-1,-1),(1,-1),(1,1),(-1,1)]:
            dx=side*width*cos(twist);dy=side*width*sin(twist)+.073*front
            dz=side*(-1.88*cos(pi*u)-.76+u**9*1.6)
            col=mix(lin('587134'),lin('9db768'),.33+.115*side+.18*sin(pi*u))
            row.append(tail.pt((x+s*dx,y+dy,z+dz),col,(.52,.018,.067)))
        grid.append(row)
    tail.strip(grid)
    wire(3,'Placket',[(s*7,576,407),(s*8,564,446),(s*9,552,481)],.85,'d3b584',4,9)
orb(3,'Knot',(60,552.6,416),(2.94,2.81,3.2),'919854',8,3)
for j in range(3):orb(3,'Button',(0,567-5*j,433+15*j),(2,2,2.5),'e9d6ab',7,5,(.31,.29,.04))
for j,(r,y) in enumerate([(9.23,559.9),(8.66,556.9),(8.22,552.2)]):
    def honey(nx,ny,nz):
        if j!=2:return ['926216','c99119'][j]
        # Golden light collects at the base and a deeper amber at the crown.
        return mix(lin('854e0d'),lin('ffe759'),.59-.62*nz+.205*nx)
    jewel=orb(3,['Filigree','Setting','Honey amber'][j],(0,y,410),
              (r,(5.7,4.8,5.83)[j],r*1.37),honey,13,8,
              (.155,.94,.028) if j<2 else (.048,.0,.387))
    for p in jewel.v:p.x*=1-.345*(p.z/unit-63)/14
rim=Part(3,'Rolled gold');grid=[]
for j in range(21):
    a=tau*(j%20)/20;row=[]
    for i in range(4):
        u=tau*i/4;d=.46*cos(u)
        row.append(rim.pt(((8.43+d)*sin(a)*(1-.345*cos(a)),551+.49*sin(u),
                            410-(11.47+d)*cos(a)),'ffe391',(.112,.9,.06)))
    grid.append(row)
rim.strip(grid)
# Two small reflections sit on the domed surface, not on the bezel.
for i,(x,z,dx,dz) in enumerate([(-2.48,406.1,.94,2.37),(3.21,415,.55,.67)]):
    glint=orb(3,'Softbox sparkle',(x,0,z),(dx,.22,dz),'fffddc',8 if not i else 6,5 if not i else 4,(.078,.0,1.52))
    for p in glint.v:
        az=(p.z/unit-63)/11.26
        p.x+=.27*unit*(473-p.z/unit-z)
        ax=p.x/unit/(8.22*(1-.345*az))
        p.y+=unit*(552.2-5.83*sqrt(max(.01,1-ax*ax-az*az))-.12)

def settle_costume(pt):
    x,y,z=pt.x/unit,632+pt.y/unit,473-pt.z/unit
    if z<354 or y>=621:return
    fall=min(1,(z-354)/41)
    fall=fall*fall*(3-2*fall)
    pt.y+=unit*fall*min(1,(621-y)/38)*(13.5*G(x,38)+6*G(x-60,26))
    pt.z+=unit*fall*2.17*G(x,32)
for part in B[3][costume_start:]+[p for p in B[0] if p.name=='Neck']:
    is_bow=part.name.startswith('Silk bow') or part.name=='Knot'
    for pt in part.v:
        settle_costume(pt)
        x,y,z=pt.x/unit,632+pt.y/unit,473-pt.z/unit
        if is_bow:
            # The inner streamer curls away from the lowest fold of the cape.
            pt.x-=2.73*unit
            pt.y+=unit*(23.5-19*ease_span((z-420)/29)*G(x-40,14))
            pt.z-=unit
        else:
            shoulder=G(abs(x)-61,27)*G(z-364,26)*G(y-618,33)
            bodice=ease_span((z-356)/36)*ease_span((635-y)/48)*G(x,36)
            pt.y+=unit*(14.4*bodice+13.6*shoulder)
            pt.z-=unit*(3*bodice+8.8*shoulder-5.4*G(z-366,22)*G(abs(x)-68,42)*G(y-648,21))
for part in B[2]:
    if part.name in ('Moon silk','Three strand plait') and part.v[0].x>0:
        for pt in part.v:
            x,y,z=pt.x/unit,632+pt.y/unit,473-pt.z/unit
            pt.y+=unit*G(x-60,19)*G(z-432,45)*min(1,max(0,(621-y)/38))*4.45
            if part in braid_ends:
                pt.x-=unit*2.73
                pt.y+=unit*(14.9+3*ease_span((z-417)/25))
                pt.z-=unit

def obj(name,data,col=studio):
    o=bpy.data.objects.new(name,data);col.objects.link(o);return o
def track(o,p):
    o.rotation_euler=(vec(p)-o.location).to_track_quat('-Z','Y').to_euler()
def light(name,p,r,energy,color):
    data=bpy.data.lights.new(name,'AREA');data.shape='DISK';data.size=r*unit;data.energy=energy;data.color=color
    o=obj(name,data);o.location=vec(p);track(o,(0,626,274))
for s in (-1,1):
    name='Rose ear '+str(s)
    light(name,(s*132,734,259),63,.195,(1,.329,.222))
    track(bpy.data.objects[name],(s*95,661,276))
light("Pearl key",(-310,306,-119),251,8.19,(1,.865,.744))
light("Skylight",(360,404,244),363,2.52,(1,.838,.745))
light("Frost edge",(152,891,28),135,3.4,(.795,.87,1))
light("Under chin",(-132,308,505),380,1.36,(1,.698,.571))
light("Silk strip",(-80,395,18),415,1.03,(1,.975,.921))
strip=bpy.data.lights["Silk strip"]
strip.shape='RECTANGLE';strip.size_y=38*unit
scene.world=bpy.data.worlds.new("Grey atelier")
scene.world.color=(.16,.15,.15)
scene.render.engine='CYCLES';scene.cycles.samples=5
scene.cycles.use_denoising=True;scene.cycles.max_bounces=4
scene.render.image_settings.file_format='PNG'
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=.07
scene.render.resolution_percentage=100;scene.render.film_transparent=False
scene.world.use_nodes=True
tr=scene.world.node_tree
bg=tr.nodes.get("Background");lp=node(tr,"LightPath",-800,70);mixn=node(tr,"MixRGB",-450,140)
mixn.inputs[1].default_value=(.229,.209,.201,1);mixn.inputs[2].default_value=(.061,.068,.073,1)
tr.links.new(lp.outputs[0],mixn.inputs[0]);tr.links.new(mixn.outputs[0],bg.inputs[0])
cameras=[]
for angle,nm in [(0,'Front'),(15,'Oblique'),(90,'Profile')]:
    ca=bpy.data.cameras.new(nm);ca.type='PERSP';ca.sensor_fit='VERTICAL';ca.sensor_height=36;ca.lens=100;ca.clip_start=.01
    if angle==15:ca.shift_x=.0376
    if angle==90:ca.shift_x=.0175
    ca.shift_y=(-.0005 if angle==0 else .0007 if angle==15 else .0034)
    o=obj(nm,ca)
    distance=353*ca.lens/ca.sensor_height+(42,51,29)[len(cameras)]
    o.location=vec((distance*sin(radians(angle)),632-distance*cos(radians(angle)),299));track(o,(0,632,299))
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
def unwrap(o,portrait_quads):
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
            # Scale the whole front island uniformly, including its eyelid loops.
            if f.index in portrait_quads:
                for lp in f.loops:lp[uv].uv*=2.6
        bmesh.update_edit_mesh(me)
    if o==low[2]:
        # Preserve the wisps when mipmapped: reserve more atlas space per card.
        import bmesh
        bm=bmesh.from_edit_mesh(me);uv=bm.loops.layers.uv.active
        field=bm.verts.layers.float_vector.get('Card coordinates')
        for f in bm.faces:
            if field and f.verts[0][field].z>.5:
                for lp in f.loops:lp[uv].uv*=2.26
        bmesh.update_edit_mesh(me)
    if o==low[3]:
        # The wrists and ankles are complete seam loops. Give the small
        # digits and nail plates more atlas space without splitting islands.
        import bmesh
        bm=bmesh.from_edit_mesh(me);uv=bm.loops.layers.uv.active
        scale=bm.verts.layers.float.get('Detail scale')
        if scale:
            for f in bm.faces:
                factor=min(v[scale] for v in f.verts)
                if factor>1:
                    for lp in f.loops:lp[uv].uv*=factor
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
    if k==0:
        # Model-space accents stay attached to the skin as the head turns.
        # Restrict them to the nose and the blush, away from the oral cavity.
        tint=me.color_attributes['Tint'].data
        finish=me.color_attributes['Finish'].data
        for v in me.vertices:
            x,y,z=v.co.x/unit,632+v.co.y/unit,473-v.co.z/unit
            if not (286<z<306 and y<593):continue
            col=tint[v.index].color
            if abs(x)<12 and y<559:
                wing=G(abs(x)-3,1.82)*G(z-299.95,1.23)
                bridge=G(x+3.1+.36*(z-293),1.08)*G(z-293,2.46)
                shade=G(x-3.8,3.3)*G(z-295.7,4.72)
                for ch in range(3):
                    col[ch]*=1-(.19,.32,.31)[ch]*wing-(.042,.12,.143)[ch]*shade
                values=finish[v.index].color
                values[2]+=.37*bridge
                finish[v.index].color=values
            elif 30<abs(x)<52:
                # Faint, tapered brush marks run diagonally across each cheek.
                f=abs(x)-.38*(z-296)
                blush=sum(G(f-a,.52)*G(z-b,1.88) for a,b in [(36,296),(39.5,296.5),(43,295.5),(46.5,294.7)])
                for ch in (1,2):col[ch]*=1-.17*blush
            tint[v.index].color=col
    if k==1:
        # Vary the iris fibres on the dense surface for the colour bake only.
        # The corneal glints and sclera keep their own finish.
        tint=me.color_attributes['Tint'].data
        finish=me.color_attributes['Finish'].data
        for v in me.vertices:
            if finish[v.index].color[0]>.186:continue
            u=(abs(v.co.x/unit)-iris_x)/iris_rx
            w=(473-v.co.z/unit-iris_z)/iris_rz
            r=sqrt(u*u+w*w)
            if r<.44 or r>1.03:continue
            angle=atan2(w,u)
            fibres=.23*sin(31*angle+2.8*r)+.15*sin(46*angle-2.2*r)+.09*cos(19*angle)
            depth=G(r-.695,.224)*(.38+.62*G(w-.27,.61))
            col=tint[v.index].color
            spark=G(r-.652,.074)*G(w-.35,.31)*max(0,sin(23*angle+3*r))**4
            rim=G(r-.866,.065)*G(w-.63,.23)
            for ch in range(3):
                col[ch]*=1+fibres*depth-.17*rim
                col[ch]+=(.33,.28,.17)[ch]*spark
            tint[v.index].color=col
    if k in (0,2,3):
        verts=me.vertices
        xyz=np.empty(len(verts)*3,'f');nor=xyz.copy()
        verts.foreach_get("co",xyz);verts.foreach_get("normal",nor)
        xyz=xyz.reshape(-1,3);nor=nor.reshape(-1,3)
        X,Y,Z=(xyz/unit).T
        if k==2:
            fibre=np.empty_like(xyz)
            me.attributes['Fibre'].data.foreach_get("vector",fibre.ravel())
            f=np.arctan2(fibre[:,1],fibre[:,0])
            bump=.047*np.sin(f*8+fibre[:,2]*7)+.028*np.cos(f*17)+.011*np.sin(f*13+fibre[:,2]*5.8)
        elif k==3:bump=.041*np.sin(X*4.1+Y*.8)*np.cos(Z*4.2+Y*.6)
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
def prepare_sculpt(checkpoint=True):
    portrait_quads=set()
    links={}
    for i,f in enumerate(head.fs):
        for j,v in enumerate(f):links.setdefault(tuple(sorted((v,f[j-1]))),[]).append(i)
    seams={tuple(sorted(e)) for e in head.seams}
    todo=[i for i,f in enumerate(head.fs) if nose_id in f]
    while todo:
        i=todo.pop()
        if i in portrait_quads:continue
        portrait_quads.add(i);f=head.fs[i]
        for j,v in enumerate(f):
            edge=tuple(sorted((v,f[j-1])))
            if edge not in seams:todo.extend(links[edge])
    print('Portrait UV',len(portrait_quads),flush=True)
    for o in low:unwrap(o,portrait_quads)
    sculpt=[high_mesh(o,k) for k,o in enumerate(low)]
    for o in sculpt:
        game.objects.unlink(o);clay.objects.link(o)
    select(low[0])
    scene.camera=cameras[0]
    bpy.context.preferences.filepaths.save_version=0
    if checkpoint:bpy.ops.wm.save_as_mainfile(filepath=str(out/'Atelier.blend'),compress=True)
    return sculpt

# Bake directly in Blender, with the high surfaces and their matching UVs.
def inp(tree,name,rgb,x,y):
    n=node(tree,'TexImage',x,y);n.label=name;n.image=rgb;return n
def detail_normal(tr,k,base=None):
    # Feed the same fine relief to the high-poly normal bake and the close-up shader.
    if k==2:
        flow=node(tr,'Attribute',-1500,-1700);flow.attribute_name='Fibre'
        grain=node(tr,'TexNoise',-1210,-1700)
        grain.inputs['Scale'].default_value=39.0
        grain.inputs['Detail'].default_value=2.4
        grain.inputs['Roughness'].default_value=.58
        tr.links.new(flow.outputs['Vector'],grain.inputs[0])
        amount=grain.outputs['Fac']
    else:
        coords=node(tr,'TexCoord',-1140,-1150)
        weave=node(tr,'Math',-520,-1100);weave.operation='MULTIPLY'
        for i,axis in enumerate(['X','Z']):
            yarn=node(tr,'TexWave',-830,-1070-360*i)
            yarn.bands_direction=axis;yarn.inputs['Scale'].default_value=238+29*i
            yarn.inputs['Distortion'].default_value=.85
            tr.links.new(coords.outputs['Object'],yarn.inputs[0]);tr.links.new(yarn.outputs[0],weave.inputs[i])
        # The polished clasp and leaf trims share the cloth material.
        finish=node(tr,'Attribute',-840,-1810);finish.attribute_name='Finish'
        channels=node(tr,'SeparateColor',-675,-1890)
        tr.links.new(finish.outputs['Color'],channels.inputs[0])
        mask=node(tr,'Math',-465,-1770);mask.operation='GREATER_THAN';mask.inputs[1].default_value=.7
        tr.links.new(channels.outputs[0],mask.inputs[0])
        weight=node(tr,'Math',-344,-1420);weight.operation='MULTIPLY'
        tr.links.new(weave.outputs[0],weight.inputs[0]);tr.links.new(mask.outputs[0],weight.inputs[1])
        amount=weight.outputs[0]
    relief=node(tr,'Bump',-100,-1330)
    relief.label='Combed filaments' if k==2 else 'Woven linen'
    relief.inputs['Strength'].default_value=(.139 if k==2 else .215) if base else .42
    relief.inputs['Distance'].default_value=.00028 if k==2 else .00024
    tr.links.new(amount,relief.inputs['Height'])
    if base:tr.links.new(base,relief.inputs['Normal'])
    return relief.outputs[0]
def bake(mantle_size=2048,checkpoint=True):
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
        sz=([2048,1024,2048,mantle_size] if final else [512]*4)[k]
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
            tr.links.new(fibre.outputs['Vector'],noise.inputs[0]);noise.inputs['Scale'].default_value=28
            contrast=node(tr,'MapRange');contrast.inputs['From Min'].default_value=.25;contrast.inputs['From Max'].default_value=.75
            tr.links.new(noise.outputs[0],contrast.inputs[0])
        woven=node(tr,'MixRGB');woven.blend_type='OVERLAY'
        woven.inputs[0].default_value=[.026,.04,.161,.236][k]
        tr.links.new(tint.outputs[0],woven.inputs[1]);tr.links.new(contrast.outputs[0] if k==2 else noise.outputs[0],woven.inputs[2])
        color=paint('Color',woven.outputs[0])
        if k==2:
            opacity=paint('Opacity',fringe_alpha(tr))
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
        if k in (2,3):
            bs_high=tr.nodes.get('Principled BSDF')
            tr.links.new(detail_normal(tr,k),bs_high.inputs['Normal'])
            tr.links.new(bs_high.outputs[0],tr.nodes.get('Material Output').inputs[0])
        normal=paint('Normal',normal=True)
        h.data.materials[0]=orig;bpy.data.materials.remove(ma)
        tr=orig.node_tree;bs=tr.nodes.get('Principled BSDF')
        for n in list(tr.nodes):
            if n!=bs and n.type!='OUTPUT_MATERIAL':tr.nodes.remove(n)
        bs.location=(210,280);tr.nodes.get('Material Output').location=(600,280)
        if k==0:ear_scatter(tr,bs)
        alb=inp(tr,'Albedo',color,-1050,570)
        aoin=inp(tr,'Occlusion',occ,-1050,230);inp(tr,'Curvature',curve,-1050,-810)
        controls=inp(tr,'Roughness / metal / glow',controls,-1050,-115)
        nor=inp(tr,'Tangent normals',normal,-1050,-460)
        bump=node(tr,'NormalMap',-300,-535);bump.inputs['Strength'].default_value=[.09,.05,.082,.21][k]
        tr.links.new(nor.outputs[0],bump.inputs[1]);tr.links.new(bump.outputs[0],bs.inputs['Normal'])
        split=node(tr,'SeparateColor',-640,-80);tr.links.new(controls.outputs[0],split.inputs[0])
        for channel,prop in enumerate(['Roughness','Metallic','Emission Strength']):tr.links.new(split.outputs[channel],bs.inputs[prop])
        tr.links.new(alb.outputs[0],bs.inputs['Emission Color'])
        mult=node(tr,'MixRGB',-640,490);mult.blend_type='MULTIPLY';mult.inputs[0].default_value=[.125,.165,.265,.234][k]
        tr.links.new(alb.outputs[0],mult.inputs[1]);tr.links.new(aoin.outputs[0],mult.inputs[2])
        tr.links.new(mult.outputs[0],bs.inputs['Base Color'])
        if k==0:
            # The skin atlas is stored in 8-bit sRGB. Restore some of the
            # warm fill lost to red-channel clipping on the brightest areas.
            warm=node(tr,'MixRGB',-275,740);warm.blend_type='MULTIPLY'
            warm.inputs[0].default_value=1
            warm.inputs[2].default_value=(1.18,1.035,1.018,1)
            tr.links.new(mult.outputs[0],warm.inputs[1])
            tr.links.new(warm.outputs[0],bs.inputs['Base Color'])
        if k==2:
            cutout=inp(tr,'Fringe opacity',opacity,-1060,911)
            tr.links.new(cutout.outputs[0],bs.inputs['Alpha'])
            # Along-lock comb direction keeps the sheen continuous across UV islands.
            axis=node(tr,'Attribute',-1210,-1010);axis.attribute_name='Strand direction'
            axis.label='Comb direction'
            tr.links.new(axis.outputs['Vector'],bs.inputs['Tangent'])
            bs.inputs['Anisotropic'].default_value=.955
            bs.inputs['Anisotropic Rotation'].default_value=.25
            # Soft studio reflection along the fibre tangent. Falls off as the head turns.
            view=node(tr,'NewGeometry',-1810,-870)
            half=node(tr,'VectorMath',-1590,-870);half.operation='ADD'
            half.inputs[1].default_value=(-.21,-.824,.41)
            tr.links.new(view.outputs['Incoming'],half.inputs[0])
            normalise=node(tr,'VectorMath',-1410,-840);normalise.operation='NORMALIZE'
            tr.links.new(half.outputs[0],normalise.inputs[0])
            dot=node(tr,'VectorMath',-990,-845);dot.operation='DOT_PRODUCT'
            world=node(tr,'VectorTransform',-1200,-1340)
            world.vector_type='VECTOR';world.convert_from='OBJECT';world.convert_to='WORLD'
            tr.links.new(axis.outputs['Vector'],world.inputs[0])
            tr.links.new(world.outputs[0],dot.inputs[0])
            tr.links.new(normalise.outputs[0],dot.inputs[1])
            angle=node(tr,'Math',-795,-850);angle.operation='ABSOLUTE'
            tr.links.new(dot.outputs['Value'],angle.inputs[0])
            band=node(tr,'MapRange',-586,-915);band.interpolation_type='SMOOTHERSTEP'
            band.inputs['From Max'].default_value=.244
            band.inputs['To Min'].default_value=.738;band.inputs['To Max'].default_value=.035
            tr.links.new(angle.outputs[0],band.inputs[0])
            sheen=node(tr,'MixRGB',-272,474);sheen.blend_type='ADD';sheen.label='Silk reflection'
            # Put the reflection on individual comb lines. Higher contrast
            # on the comb lines keeps them visible through the soft light band.
            strand=node(tr,'Attribute',-1520,940);strand.attribute_name='Fibre'
            filaments=node(tr,'TexNoise',-1270,940)
            filaments.inputs['Scale'].default_value=39
            filaments.inputs['Detail'].default_value=1.7
            tr.links.new(strand.outputs['Vector'],filaments.inputs[0])
            glints=node(tr,'MapRange',-980,966)
            glints.inputs['From Min'].default_value=.26;glints.inputs['From Max'].default_value=.74
            glints.inputs['To Min'].default_value=.47;glints.inputs['To Max'].default_value=1.5
            tr.links.new(filaments.outputs['Fac'],glints.inputs[0])
            spec=node(tr,'Math',-628,885);spec.operation='MULTIPLY'
            tr.links.new(band.outputs[0],spec.inputs[0])
            tr.links.new(glints.outputs[0],spec.inputs[1])
            tr.links.new(spec.outputs[0],sheen.inputs[0])
            tr.links.new(mult.outputs[0],sheen.inputs[1])
            tr.links.new(mult.outputs[0],sheen.inputs[2])
            tr.links.new(sheen.outputs[0],bs.inputs['Base Color'])
        if k in (2,3):
            tr.links.new(detail_normal(tr,k,bump.outputs[0]),bs.inputs['Normal'])
        if k==3:
            isgem=node(tr,'Math',-400,-322);isgem.operation='COMPARE';isgem.inputs[1].default_value=.515;isgem.inputs[2].default_value=.18
            tr.links.new(split.outputs[2],isgem.inputs[0])
            amount=node(tr,'Math',-170,-345);amount.operation='MULTIPLY';amount.inputs[1].default_value=.74
            tr.links.new(isgem.outputs[0],amount.inputs[0]);tr.links.new(amount.outputs[0],bs.inputs['Transmission Weight'])
            bs.inputs['IOR'].default_value=1.52
            tr.links.new(amount.outputs[0],bs.inputs['Coat Weight'])
            bs.inputs['Coat Roughness'].default_value=.051
    clay.hide_render=True;clay.hide_viewport=True
    for o in low:o.hide_render=False
    scene.cycles.max_bounces=8
    select(low[0])
    if checkpoint:bpy.ops.wm.save_as_mainfile(filepath=str(out/'Muguet.blend'),compress=True)
def camera_backgrounds():
    # Use separate front, oblique and right crops, all registered on the same
    # plate rows. They never become part of the FBX or the render.
    if '--camera-guides' not in args:return
    i=args.index('--camera-guides')+1
    if len(args[i:i+3])!=3:raise ValueError('Three portrait guides required')
    for cam,file in zip(cameras,args[i:i+3]):
        cam.data.show_background_images=True
        guide=cam.data.background_images.new()
        guide.image=bpy.data.images.load(str(Path(file).resolve()),check_existing=True)
        guide.display_depth='FRONT';guide.alpha=.4;guide.frame_method='FIT'
        if '--pack-guides' in args:guide.image.pack()
        print('FITTING',cam.name,cam.data.lens,guide.alpha,guide.image.size[:],flush=True)
def portrait_fibres():
    """Editable, tapered Hair Curves for Cycles, separate from the FBX cage."""
    layer=group("06  |  Portrait flyaways")
    mat=bpy.data.materials.new('Filaments • pearl silver')
    mat.use_nodes=True
    tr=mat.node_tree
    bs=tr.nodes.get("Principled BSDF")
    bs.inputs['Base Color'].default_value=(*lin('cdc9c6'),1)
    bs.inputs['Anisotropic'].default_value=.77
    bs.inputs['Roughness'].default_value=.37
    bs.inputs['Emission Color'].default_value=(*lin('d8d6d3'),1)
    bs.inputs['Emission Strength'].default_value=.15
    rng=np.random.default_rng(8108)
    # Pick the outer edge on each section and ease away from it. Both the
    # silhouette and the hair roots follow the actual deformed game locks.
    def trace(part,normal,start,stop,lift,drift):
        n=part.steps
        rings=np.array(part.v).reshape(-1,n,3)
        normal=np.asarray(normal,float);normal/=np.linalg.norm(normal)
        centre=rings.mean(axis=1)
        edge=np.take_along_axis(rings,np.argmax(rings@normal,axis=1)[:,None,None],axis=1)[:,0]
        local=edge*.86+centre*.14
        lateral=np.cross(normal,(0,0,1))
        phase=rng.uniform(-1.1,1.1)
        points=[]
        for t in np.linspace(0,1,30):
            p=flowing(local,start+(stop-start)*t)
            arc=sin(pi*t*.88)
            p+=unit*(normal*(lift*arc-.7*(1-t))+lateral*drift*(sin(1.6*pi*t+phase)*arc+.6*t))
            points.append(p)
        return points
    for name,locks in [('Fringe',('Soft fringe','Parted fringe','Over ear','Crown sweep','Crown accent')),
                       ('Temples',('Temple','Side locks','Cheek','Cheek sweep')),
                       ('Back',('Nape curl','Loose silk','Long wave'))]:
        strands=[];radii=[]
        for part in B[2]:
            if part.name not in locks:continue
            side=1 if part.v[len(part.v)//2].x>0 else -1
            for j in range(4 if name!='Back' else 2):
                if name=='Back':
                    direction=(side*.92,.64 if part.name=='Long wave' else -.45,0)
                    height=rng.uniform(3,8)
                else:
                    direction=((.22+.26*j)*side,-1+.21*j,.16 if name=='Fringe' else 0)
                    height=rng.uniform(1.3,3.7) if name=='Fringe' else rng.uniform(1.5,4.7)
                path=trace(part,direction,rng.uniform(.10,.42),rng.uniform(.84,1),height,rng.uniform(-4.8,4.8))
                strands.append(path)
                radius=rng.uniform(.105,.204)*unit
                radii.extend(radius*(1-.97*t**1.4) for t in np.linspace(0,1,len(path)))
        data=bpy.data.hair_curves.new(name+' • wisps')
        data.add_curves([len(points) for points in strands])
        data.attributes.new('radius','FLOAT','POINT')
        data.attributes['position'].data.foreach_set('vector',np.vstack(strands).astype('f').ravel())
        data.attributes['radius'].data.foreach_set('value',np.array(radii,'f'))
        data.materials.append(mat)
        strand=obj('Flyaways • '+name,data,layer)
        strand.visible_shadow=False
    scene['Portrait strands']=sum(len(o.data.curves) for o in layer.objects)
    print('PORTRAIT FIBRES',scene['Portrait strands'],flush=True)

def rest_mouth():
    mesh=low[0].data
    keys=mesh.shape_keys.key_blocks
    basis,contact=keys[0],keys['Lip contact']
    # Keep unrelated deltas intact so blinking cannot reopen the lips.
    for i,vertex in enumerate(mesh.vertices):
        opened=basis.data[i].co.copy()
        closed=contact.data[i].co.copy()
        delta=closed-opened
        for key in keys:
            if key!=contact and key!=basis:key.data[i].co+=delta
        basis.data[i].co=vertex.co=closed
        contact.data[i].co=opened
    contact.name='Open smile'
    contact.value=0
    mesh.update()

def prepare_pose():
    rest_mouth()
    portrait_fibres()
    for o in low[:2]:
        soft=o.modifiers.new('Portrait smoothing','SUBSURF')
        soft.levels=1;soft.render_levels=1;soft.uv_smooth='NONE'

def setup():
    prepare_pose()
    camera_backgrounds()
    # Row measurements remain available in front and profile. Rectified crops
    # (240 x 356 starting at row 117) remain private in the working scene.
    refs=bpy.data.collections.new('05 | Fitting • orthographic only')
    scene.collection.children.link(refs);refs.hide_render=True
    from math import pi
    for nm,z in [('Crown',151),('Brow',241),('Canthus',275.3),('Tip',293.8),('Smile',311.5),('Chin',339.4)]:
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
    scene['Asset']=f'Muguet | Lily • portrait {edition:02d}'
    scene['Edition']=edition
    scene['Low triangles']=sum(len(f.vertices)-2 for o in low for f in o.data.polygons)
    scene['Sculpt triangles']=sum(len(f.vertices)-2 for o in high for f in o.data.polygons)
    assert len(low)==4 and all(len(f.vertices)==4 for o in low for f in o.data.polygons)
    print('AUDIT',scene['Low triangles'],scene['Sculpt triangles'],len(mats),flush=True)
    for o in low+high:
        assert all(math.isfinite(c) for v in o.data.vertices for c in v.co)
        assert o.scale[:]==(1,1,1) and max(abs(x) for x in o.rotation_euler)==0
    for im in bpy.data.images:
        if im.packed_file and (out/'Maps'/(im.name+'.png')).exists():im.filepath='//Maps/'+im.name+'.png'
    select(*low)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Muguet.blend'),compress=True)
def compress_embedded_png(im):
    """Recompress the PNG stream for the FBX without decoding or resampling pixels."""
    import zlib
    raw=im.packed_file.data
    if not raw.startswith(b'\x89PNG\r\n\x1a\n'):return
    chunks=[];pos=8
    while pos<len(raw):
        size=int.from_bytes(raw[pos:pos+4],'big')
        end=pos+12+size
        if raw[pos+4:pos+8]==b'IDAT':
            if not chunks:first=pos
            chunks.append(raw[pos+8:end-4])
            last=end
        pos=end
    if not chunks:return
    pixels=zlib.decompress(b''.join(chunks))
    encoded=zlib.compress(pixels,7)
    block=b'IDAT'+encoded
    data=raw[:first]+len(encoded).to_bytes(4,'big')+block+zlib.crc32(block).to_bytes(4,'big')+raw[last:]
    if len(data)<len(raw):
        assert zlib.decompress(encoded)==pixels
        im.pack(data=data,data_len=len(data))

def export():
    if '--compact-fbx' in args:
        # Use a lighter embedded normal pair for the repository asset. This is
        # the disposable scene reloaded for export. The saved maps stay full size.
        for name in ('Silk_Normal','Mantle_Normal'):
            im=bpy.data.images[name]
            if im.size[0]>1536:
                im.scale(1536,1536)
                im.pack()
    # The legacy FBX bridge follows direct sockets. Expose albedo and normal
    # directly and supply separate high-precision PBR channels next to the FBX.
    for ma in mats:
        tr=ma.node_tree;bs=tr.nodes.get("Principled BSDF")
        tex=next(n for n in tr.nodes if n.label=='Albedo')
        tr.links.new(tex.outputs[0],bs.inputs['Base Color'])
        # FBX understands normal maps but cannot follow the overlaid weave bump.
        norm=next(n for n in tr.nodes if n.type=='NORMAL_MAP')
        tr.links.new(norm.outputs[0],bs.inputs['Normal'])
        for tex_node in (tex,next(n for n in tr.nodes if n.label=='Tangent normals')):
            compress_embedded_png(tex_node.image)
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
def limestone():
    mat=bpy.data.materials.new('Sculpt • limestone')
    mat.diffuse_color=(.44,.42,.39,1)
    mat.roughness=.79
    return mat

def portrait_views(height,samples):
    # Match the poses of the original three views in 3D. Keep reference pixels
    # out of the beauty renders and keep the exported neutral pose closed.
    smile=low[0].data.shape_keys.key_blocks['Open smile']
    glance=low[1].data.shape_keys.key_blocks['Side glance']
    try:
        for i,nm in enumerate(['Front','ThreeQuarter','Profile']):
            smile.value=1 if i<2 else 0
            glance.value=1 if i==1 else 0
            render(i,nm,height,samples)
    finally:
        smile.value=0
        glance.value=0

def portrait_study():
    """Fast geometry and expression review before UV packing and PBR baking."""
    prepare_pose()
    configure_device()
    scene.render.use_persistent_data=True
    portrait_views(1059,7)
    for name,blink,smile in [('Rest',0,0),('Partial',.58,.43),('Blink',1,0)]:
        for o in low[:2]:o.data.shape_keys.key_blocks['Blink'].value=blink
        low[0].data.shape_keys.key_blocks['Open smile'].value=smile
        render(0,name,882,6)

def portrait_sheet(sculpt):
    portrait_views(1800 if final else 800,24 if final else 8)
    smile=low[0].data.shape_keys.key_blocks['Open smile']
    for o in scene.objects:
        if o.type=='CURVES':o.hide_render=True
    ink=bpy.data.materials.new('Graphite');ink.diffuse_color=(.016,.02,.024,1)
    smile.value=1
    for o in low:
        if 'Portrait smoothing' in o.modifiers:o.modifiers['Portrait smoothing'].show_render=False
        o.hide_render=False;o.data.materials[0]=sculpt;o.data.materials.append(ink)
        wm=o.modifiers.new('Quad cage','WIREFRAME');wm.use_replace=False;wm.use_even_offset=False
        wm.material_offset=1;wm.thickness=.00052;wm.offset=1;wm.use_boundary=True
    render(0,'Topology',2000 if final else 800,14)
    # Use only the four current renders for the first preview.
    if sys.platform=='win32':
        shell=shutil.which('pwsh') or shutil.which('powershell')
        script=Path(__file__).with_name('MuguetSheet.ps1')
        if shell and script.is_file():
            version='.'.join(map(str,bpy.app.version[:2]))
            subprocess.run([shell,'-NoProfile','-NonInteractive','-File',str(script),
                            '-Directory',str(out),'-Edition',str(edition),
                            '-Triangles',str(scene['Low triangles']),'-Materials',str(len(mats)),
                            '-Blender',version],check=True,creationflags=subprocess.CREATE_NO_WINDOW)
            print('PREVIEW',out/'Muguet.png',flush=True)
        else:
            print('Sheet skipped: MuguetSheet.ps1 and PowerShell are required.',flush=True)

def additional_views(sculpt):
    # Keep the saved portrait camera intact when generating extra views.
    cam=cameras[2]
    prev=cam.matrix_world.copy();scale=cam.data.ortho_scale;cam.data.type='ORTHO'
    for deg,tag in [(142,'RearThreeQuarter'),(180,'Back')]:
        theta=radians(deg)
        cam.location=V((sin(theta)*2.1,-cos(theta)*2.1,(473-316)*unit))
        cam.rotation_euler=(V((0.,0.,(473-316)*unit))-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.ortho_scale=397*unit
        render(2,tag,1400 if final else 800,20 if final else 8)
    cam.matrix_world=prev;cam.data.ortho_scale=scale;cam.data.type='PERSP'
    render(0,'Rest',1500 if final else 800,18 if final else 8)
    low[0].data.shape_keys.key_blocks['Open smile'].value=1
    render(0,'Smile',980 if final else 600,14)
    for o in low:
        if o.data.shape_keys:
            for kb in list(o.data.shape_keys.key_blocks)[1:]:kb.value=0
    for o,h in zip(low,high):
        h.data.materials[0]=sculpt;o.hide_render=True
    for o in scene.objects:
        if o.type=='CURVES':o.hide_render=True
    clay.hide_render=False
    render(1,'Sculpt',1400 if final else 640,20)
    clay.hide_render=True
def load_portrait():
    global scene,game,studio,paths,clay,low,high,cameras,mats
    bpy.ops.wm.open_mainfile(filepath=str(out/'Muguet.blend'))
    scene=bpy.context.scene
    game,studio,paths,clay=sorted(scene.collection.children,key=lambda c:c.name)[:4]
    low=sorted(game.objects,key=lambda o:o.name)
    high=sorted(clay.objects,key=lambda o:o.name)
    cameras=[bpy.data.objects[n] for n in ('Front','Oblique','Profile')]
    mats=[o.data.materials[0] for o in low]

def configure_device():
    if '--optix' in args:
        cycles=bpy.context.preferences.addons['cycles'].preferences
        devices=[dev for dev in cycles.get_devices_for_type('OPTIX') if dev.type=='OPTIX']
        if devices:
            cycles.compute_device_type='OPTIX'
            for dev in cycles.devices:dev.use=dev.type=='OPTIX'
            scene.cycles.device='GPU'
            print('Rendering on',devices[0].name,flush=True)

if __name__=='__main__':
    build()
    low=finish_mesh()
    if study:
        portrait_study()
    else:
        high=prepare_sculpt()
        bake()
        setup()
        configure_device()
        portrait_sheet(limestone())
        # Reopen to remove the temporary wireframe materials and modifiers.
        load_portrait()
        configure_device()
        additional_views(limestone())
        # The FBX exporter edits shader sockets, so it runs on the saved source.
        load_portrait()
        export()
