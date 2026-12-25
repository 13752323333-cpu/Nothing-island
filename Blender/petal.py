"""Character-only sculpt and costumes. Coordinates in drawing units, +Y forward.
Executed in the same namespace as faerie.py and create.py by portrait.py.
"""
import bmesh
from mathutils import Matrix
from math import exp

# Preserve the source vertex ranges for the panel, its edge trim and veins.
# The same treatment keeps fine hairs attached to the larger locks.
swings={n:[] for n in ('Lumen','Petals','BreezeHead','Folded','VeilL','VeilR')}
def track_swing(name,first,start,end):
    swings[name].append((first,len(verts),Vector(start),Vector(end)))

def clamp01(v):
    return min(1.,max(0.,v))

def blend01(x):
    x=clamp01(x)
    return x*x*(3-2*x)

def make_skin(stroke,lathe,ovoid):
    # Closed overlapping sculpt volumes are fused at drawing scale. Keep the
    # fingers, the arch and the toe pads resolvable before reducing flat regions.
    c='FFF3E4'
    trunk=[(108,-2,9,7),(113,-2,16,11.7),(123,-2,19.6,13.5),(136,-1,17,12),
             (154,0,13.3,10.8),(168,1,14.9,11.4),(181,2,18.1,12.9),
             (188,2,21.7,10.5),(192,2.6,19,9.6),(197,3.6,10.5,8.1),
             (201,4,7,7.1),(211,5.5,6.23,6.65),(218,6.1,7.2,7.8),(223,6.5,5,5)]
    def fill(z):
        return 1.12-.055*blend01((z-193)/18)
    lathe(c,[(z,y,w*fill(z),d*fill(z)) for z,y,w,d in trunk])
    for s in [-1,1]:
        def limb(rows,n=18):
            shaped=[]
            for x,y,z,w,d in rows:
                # Ease into the palm and ankle. Enlarge the outer thigh without
                # bridging the inner surfaces when remeshing the standing pose.
                f=1+.12*(blend01((z-94)/13) if x>20 else blend01((z-3)/13))
                if x<20 and z>70:
                    x+=.12*w*blend01((z-70)/25)*(1-blend01((z-104)/12))
                shaped.append((s*x,y,z,w*f,d*f))
            stroke(c,shaped,N=n,steps=4)
        firstArm=len(verts)
        limb([(15,2,190,4,5),(20.6,1,188,6.43,6.91),(22.3,1,179,5.91,6.57),
              (24,-.15,160,4.58,4.98),(25,0,148,4.37,4.7),(25.5,-.1,140,5.06,5.15),
              (26.5,.4,129,4.36,4.65),(27,1,113,3.03,3.16),(27,1,107,2.88,3.2),
              (27.35,1.8,102,2.56,4.96),(27.35,1.8,96,2.24,5.18),(27.2,1.9,93,1.73,4.63)])
        for i in range(4):
            y=5.89-2.68*i
            reach=[80.2,78.95,80.8,84.3][i]
            fan=(1.53-i)*1.85
            a=1.22-i*.073
            limb([(27.4,y,96,1.42,1.46),(27.35,y+.26*fan,92,a+.1,a+.08),
                  (27.24,y+.71*fan,86+i*.48,a,a),(26.43,y+fan,reach+1.34,a*.84,a*.88),
                  (26.07,y+fan,reach,.56,.56)],12)
        limb([(27.1,5.7,103,1.62,1.83),(26.3,7.18,100,1.56,1.69),(25.3,9.48,96,1.36,1.4),
              (24.6,10.93,92.1,1.17,1.21),(24.3,11.26,90.95,.52,.52)],12)
        # Sculpt in a relaxed A pose to keep palms well clear of thighs.
        for i in range(firstArm,len(verts)):
            x,y,z=verts[i]
            u=blend01((112-z)/21)*.8
            side=1 if x>0 else -1
            a=abs(x)-27;b=y-1
            verts[i]=(side*(27+a*cos(u)-b*sin(u)+.098*max(0,187-z)),1+b*cos(u)+a*sin(u),z)
        limb([(9.8,-2,127,8,9),(10.2,-2,118,10.8,11.8),(10.4,-1.3,102,9.85,10.75),
              (10.4,.46,81,7.11,7.89),(10.34,1,64,6.32,6.85),(10.35,.25,58,6.15,6.65),
              (10.3,-2.25,46,7.25,7.83),(10.1,-2.82,33,5.93,6.35),
              (10,-2.6,18,4.13,4.72),(10,-2.17,8,4.17,4.59),(10,-3,3,4.3,4.5),(10,-3,-1,3.3,3.6)],24)
        # Heel, asymmetric raised arch, sloping instep and wide metatarsal pad.
        # Keep the toe box lower than the metatarsals for a readable barefoot profile.
        limb([(10,-9,1.1,1.6,2.9),(10,-6.5,.48,5,5.83),(10,-2,1.4,5.19,6.47),
              (10,4,1.55,4.57,5.22),(10.35,9,.3,5.16,4.11),(10.15,13,-1.56,6.62,3.38),
              (10,16,-2.32,7.47,3.03),(10.2,19,-2.63,6.45,2.36),(10.2,20.22,-2.75,4.32,1.63)],22)
        for i,(x,end,w) in enumerate([(4.63,28.4,1.84),(8.43,27.68,1.39),(11.42,26.12,1.28),(14.26,24.41,1.13),(16.85,22.51,1)]):
            z=-3.44+.19*i
            limb([(x+(2-i)*.72,16.16,-2.8,w+.35,w+.45),(x+(2-i)*.29,19.35,z,w*.94,w),
                  (x,21.22,z-.14,w*.88,w*.91),(x-.17,end-1.25,z,w,w*1.03),
                  (x-.22,end,z+.31,.51,.62)],12)
    save("Skin",(0,0,0))
    ob=library['Skin'][0]
    bpy.context.view_layer.objects.active=ob
    ob.select_set(True)
    ob.data.remesh_voxel_size=.47
    ob.data.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    def apply(kind,**values):
        mod=ob.modifiers.new(kind,kind)
        for k,v in values.items():setattr(mod,k,v)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    apply('SMOOTH',factor=.59,iterations=5)
    apply('DECIMATE',ratio=min(1,24000/max(1,len(ob.data.polygons)*2)))
    apply('SMOOTH',factor=.34,iterations=2)
    bm=bmesh.new();bm.from_mesh(ob.data)
    # Discard detached micro-islands caused by coincident volume end caps.
    visited=set()
    for v in bm.verts:
        if v in visited: continue
        group={v};queue=[v]
        while queue:
            a=queue.pop()
            for e in a.link_edges:
                q=e.other_vert(a)
                if q not in group:group.add(q);queue.append(q)
        visited.update(group)
        if len(group)<len(bm.verts)*.5:
            assert len(group)<100, len(group)
            bmesh.ops.delete(bm,geom=list(group),context='VERTS')
    assert all(e.is_manifold for e in bm.edges)
    bm.normal_update();bm.to_mesh(ob.data);bm.free()
    ob.data.update()
    ob.select_set(False)
    # Peach tint rolls off gradually at elbows, knuckles, knees and toes.
    swatches=['FFF2DF']
    ob.data.materials.clear()
    ob.data.materials.append(mat(swatches[0]))
    bloom=ob.data.color_attributes.new(name="Bloom",type="FLOAT_COLOR",domain="POINT")
    for v in ob.data.vertices:
        x,y,z=v.co;x=abs(x)
        blush=max(.73*exp(-((z-64)/8.1)**2-((y-7)/8)**2),
                  .57*exp(-((z-148)/7.5)**2)*clamp01((x-18)/6),
                  .91*clamp01((99-z)/17)*clamp01((x-21)/4)*clamp01((z-72)/6),
                  .76*clamp01((y-14)/12)*clamp01((8-z)/7),
                  .18*exp(-((z-5)/6)**2))
        bloom.data[v.index].color=(blush,blush,blush,1)
        # Slight stagger and inward curl at the fingertips in the relaxed hand.
        if x>23.5 and 74<z<97:
            t=blend01((96-z)/19)
            v.co.x-=math.copysign(t*t*(2.45+.11*(4-y)),v.co.x)
            v.co.y-=t*t*(1.63+.11*(4-y))
            v.co.z+=.93*t*t
        v.co*=FAE_UNIT
    # A continuous dark underlayer follows the thigh weights when the
    # player folds her legs. It ends well inside the standing skirt.
    swatches.append('F3E9DD')
    ob.data.materials.append(mat(swatches[-1]))
    ob.data.update()
    for f in ob.data.polygons:
        x,y,z=f.center/FAE_UNIT
        f.material_index=int(85<z<138 and abs(x)<23.5)
        f.use_smooth=True
    ob.data.update()
    library['Skin']=(ob,swatches)
    print('One connected skin',len(ob.data.vertices),'vertices',len(ob.data.polygons),'faces',flush=True)


def aster(finish,curve,stroke,thread,ovoid,lathe):
    """Pearl sprite in +Y profile, in the 6 mm drawing units of the player rig."""
    V=Vector
    skin='FFF6ED';iris='251919'
    make_skin(stroke,lathe,ovoid)
    # One wrap of pearl cloth under the loose leaf tips; the roots share
    # the bodice silhouette and only the outer edges are free to flutter.
    snow='FFFDF7';cream='FFF9EC';milk='FFFDF4';pearl='F4EDE4';fawn='DEC496'
    def sheet(fn,c,n=12,m=6):
        for i in range(n+1):
            for j in range(m+1):
                q=len(verts);verts.append(fn(i/n,2*j/m-1))
                if i and j:face((q-m-2,q-m-1,q,q-1),c)
    def seam(c,pts,r=.26):
        stroke(c,[(*v,r*(.23 if i in (0,len(pts)-1) else 1)) for i,v in enumerate(pts)],N=4,steps=2)
    def petal(tag,fn,c):
        i=len(verts)
        # Cool fold shadows along the short edges, pearl ridges in the middle.
        sheet(fn,c,12,6)
        for row in range(12):
            for col in range(6):
                n=len(paints)-72+row*6+col
                if col in (0,5) and row<10:paints[n]=('E9E0D6',True)
                elif row<4:paints[n]=('F3ECE3',True)
        for v in (-1,1):
            seam(fawn,[fn(k/12,v) for k in range(4,13)],.31)
        seam('F2E5C7',[fn(k/10,0) for k in range(2,9)],.19)
        track_swing(tag,i,fn(0,0),fn(1,0))
    lathe(cream,[(118,-2,21,15.2),(136,-1,18.6,13.7),(154,0,14.6,12.14),
                 (169,1,16.28,13.14),(181,2,19.56,14.41),(188,2,21.5,12.52),
                 (195,3,15.8,10.7),(199,4,8.37,8.32)])
    for j in range(10):
        a=j*tau/10
        def mantle(t,v):
            u=sin(pi*t)
            b=a+.11*t+v*(.325+.14*u)*(1-.986*t**5)
            d=8.45+6.7*t+(6.23-.94*v*v)*u
            return V((1.19*d*sin(b),4*(1-t)+.92*d*cos(b),199-(46+4*cos(4*a))*t+u*v))
        petal('Lumen',mantle,[cream,snow,milk][j%3])
    for j in range(8):
        a=tau*(j+.5)/8
        def collar(t,v):
            d=8.61+12.5*t+2.9*sin(pi*t)
            b=a+v*.415*(1+.25*sin(pi*t))*(1-.96*t**3)
            return V((1.16*d*sin(b),4-2*t+d*.81*cos(b),199-(14+4*cos(2*a))*t))
        petal('Lumen',collar,milk)
    def fit(tag,transform):
        verts[:]=[transform(p) for p in verts]
        swings[tag]=[(i,j,transform(a),transform(b)) for i,j,a,b in swings[tag]]
    def cloth(p):
        x,y,z=p
        scale=1.055+.065*blend01((z-88)/55)
        center=4*blend01((z-154)/47)-2*blend01((156-z)/33)
        return V((x*scale,center+(y-center)*scale,z))
    fit('Lumen',cloth)
    finish('Lumen')
    # Two complete rings of fabric meet at the waist. Leaf fans overlap
    # in the direction of the wind, progressively longer towards the back.
    def lining(t,v):
        a=v*pi;d=14.8+15*t+sin(t*pi)*1.5
        return V((d*sin(a),-5*t*t+.88*d*cos(a),155-t*(61-4*cos(a))+1.1*t*cos(a*12)))
    sheet(lining,pearl,16,72)
    for layer,(n,top,drop,flare) in enumerate([(13,154,69,39),(12,155,56,38),(10,156,39,34)]):
        for j in range(n):
            a=tau*(j+.43*layer)/n
            length=drop-6*cos(a)+3*sin(3.58*j+layer)
            def leaf(t,v):
                u=sin(pi*t)
                b=a+.13*t+.26*t*sin(a)+v*pi/n*(1.08+.43*u)*(1-.992*t**4)
                d=15.05+(flare-15.25-3.1*cos(a)+1.7*sin(j*2.3))*t+(3.55+layer*1.37-2.63*v*v)*u
                return V((d*sin(b),-8*t*t+.917*d*cos(b),top-length*t+u*(2.27*v*v+.85*v)+2.4*t**6))
            petal('Petals',leaf,[milk,'FFFCF6',cream,snow][(j+layer)%4])
    fit('Petals',cloth)
    hem=list(map(V,verts));pf=faces.copy();pc=paints.copy()
    finish('Petals',(0,0,145),'Lumen')
    def tucked(p):
        x,y,z=p
        u=clamp01((155-z)/64)
        front=blend01((y+6*u*u+2)/19)
        return V((x*(1+.08*u),y+front*(22*u+3*sin(pi*u)),
                  max(106,155-47*u+front*(26*u+30*sin(pi*u)-11*blend01((abs(x)-13)/22)))))
    verts.extend(tucked(p) for p in hem)
    swings['Folded']=[(a,b,tucked(root),tucked(tip)) for a,b,root,tip in swings['Petals']]
    faces.extend(pf);paints.extend(pc)
    finish('Folded',(0,0,145),'Lumen')

    # Chin to crown is one quarter of the standing silhouette. All detail
    # meshes and all strand sockets share the same sculpt-space conversion.
    def head_point(p):
        x,y,z=p
        return V((x*.88,5+(y-5)*.86,209+(z-215)*.8))

    # Plump cheeks, narrow chin. Sample between the actual profile rings so
    # the iris, cheek colour and smile stay on the face even in profile.
    sections=[(215,22.1,2.55,4.2),(216.15,20.9,10.4,9.6),(219,16.7,18.5,17.5),(224,11.3,26.35,26.2),
              (232,7.2,32.1,32.96),(242,5.1,33.3,34.5),(252,4.6,32.8,34.7),
              (263,3.7,31.5,35.1),(273,1.1,29,32),(282,0,21,25),(288,0,3,5)]
    rings=list(curve(sections,5))
    def front(z,a,relief=0):
        j=next((i for i in range(1,len(rings)) if rings[i][0]>=z),len(rings)-1)
        lo,hi=rings[j-1:j+1]
        t=(z-lo[0])/(hi[0]-lo[0])
        _,y,rx,ry=[l+t*(h-l) for l,h in zip(lo,hi)]
        nose=1.89*math.exp(-((z-235.7)/3.05)**2-(a/.126)**2)
        cheek=1.32*math.exp(-((z-232.5)/5.4)**2-((abs(a)-.655)/.3)**2)
        return V(((rx+relief)*sin(a),y+(ry+relief)*cos(a)+nose+cheek,z))
    base=len(verts)
    for j,(z,y,rx,ry) in enumerate(rings):
        for k in range(80):
            a=(k-40)*tau/80;verts.append(front(z,a))
            if j:
                l=base+j*80+k;r=base+j*80+(k+1)%80
                c=skin
                face((l-80,l,r,r-80),c)

    def feature(a,z,depth):
        return front(z,s*a,depth)
    for s in (-1,1):
        for a,z,r in [(.613,232.7,.37),(.704,233.35,.31),(.77,232.85,.19)]:
            ovoid('FFEDDA',feature(a,z,.24),r,8)
        thread('A78879',[feature(.304,255.1,.47),feature(.413,257.6,.62),
                            feature(.565,257.8,.61),feature(.698,256.2,.43)],.63)
    # Ears have a curled ivory rim and a recessed warm pinna, swept back far beyond the jaw.
    for s in [-1,1]:
        def shell(t,v):
            crest=234.8+1.7*sin(pi*t)+6.22*t
            half=6.54*(1-t)**.69*(1+.57*sin(pi*t))
            return V((s*(27+26*t**.77+4.96*sin(pi*t)+2.68*v*v*(1-t)),-.7-78*t,crest+v*half))
        for j in range(23):
            for k in range(13):
                q=len(verts);verts.append(shell(j/22,k/6-1))
                if k*j:face((q-14,q-13,q,q-1),'EFC1A1' if 2<k<10 and 1<j<18 else 'FFF1DA')
        for v in [-1,1]:
            stroke(skin,[tuple(shell(t/10,v))+(2.06*(1-t/10)+.2,) for t in range(11)],N=9,steps=2)
        thread('FFF4DC',[shell(t/10,-.45+.061*t) for t in range(10)],1.09)
        ovoid(skin,(s*29.3,-1.3,232.9),(3.21,6.21,4.91))
    moon_hair(lathe,stroke,thread)
    fit('BreezeHead',head_point)
    finish('BreezeHead',(0,5,215),'Lumen')
    for s in (-1,1):
        # Dark limbal ring, raised cornea and warm lower iris.
        def cornea(u,v,d=0):
            return feature(.515+.201*u+.009*v,243.1+8.89*v,.49+1.38*(1-u*u-v*v)+d)
        base=len(verts)
        verts.append(cornea(0,0))
        for j in range(1,13):
            for i in range(40):
                t=tau*i/40
                verts.append(cornea(j/12*cos(t),j/12*sin(t)))
                l=base+1+(j-1)*40+i;h=base+1+(j-1)*40+(i+1)%40
                v=sin(t+pi/40)*(j-.5)/12
                # Keep the pupil edge circular, taper colour toward both corners.
                band=round(max(0,-sin(t+pi/40))*6)
                c=iris if j==12 else '1B1314' if j<8 or v>0 else ('221716','2C1B18','39221D','46281F','583223','623A26','76472C')[band]
                face((base,l,h) if j==1 else (l-40,l,h,h-40),c)
        thread('B57A48',[cornea(.785*sin(t*.14),-.785*cos(t*.14),.16) for t in range(-4,5)],.36)
        # Lid crease just above the dark lash. Both follow the blink.
        thread('C89980',[feature(.515+.206*cos(t*pi/16),243.6+10.24*sin(t*pi/16),.53)
                         for t in range(2,15)],.345)
        thread('382523',[cornea(cos(t*pi/12),sin(t*pi/12),.24) for t in range(13)],.84)
        thread('382523',[cornea(.78,.59,.26),feature(.746,248,.71),feature(.818,249.94,.52)],.66)
        for u,v,r,c in [(-.305,.38,1.77,'FFFFFE'),(.36,-.43,.94,'FFF2DF')]:
            ovoid(c,cornea(u,v,.13),(r,r,r*1.09),12)
    verts[:]=[head_point(p) for p in verts]
    finish('Gaze',head_point((0,35,243.1)),'BreezeHead')
    # A separate arced lash closes over each eye. Anchor it to the same
    # sampled cheek curve so a closed eye is still rounded in profile.
    for s in (-1,1):
        def lid(t):return feature(.528+.222*t,241.4+1.86*t*t+.51*t,.58)
        thread('412F35',[lid(i/8) for i in range(-8,9)],.56)
        thread('382523',[lid(.65),lid(.89),feature(.806,245.4,.61)],.34)
    verts[:]=[head_point(p) for p in verts]
    finish('Lids',head_point((0,35,241.4)),'BreezeHead')
    def smile(t):
        return front(226.56+1.51*t*t+.16*t,.161*t,.43)
    thread('9F6966',[smile(i/5) for i in range(-5,6)],.51)
    thread('FFBAA6',[front(225.76+.47*t*t,.092*t,.36) for t in [-1,-.5,0,.5,1]],.31)
    verts[:]=[head_point(p) for p in verts]
    finish('Smile',head_point((0,38,226.56)),'BreezeHead')
    for s,k in [(-1,'L'),(1,'R')]:
        for n,p,parent in [('Sleeve',(21*s,1,188),'Lumen'),('Elbow',(28.82*s,0,148),'Sleeve'+k),
                           ('Palm',(34.84*s,1,107),'Elbow'+k),('Step',(10*s,-2,119),'Lumen'),
                           ('Calf',(10*s,1,64),'Step'+k),('Bare',(10*s,-2,7),'Calf'+k)]:
            FAE_PARTS[n+k]=(parent,V(p)*FAE_UNIT)
        # The broad leading margin and finer branches all live on the
        # curved wing surface, so veins never float off a moving membrane.
        for upper in (True,False):
            start=len(verts)
            def wing(t,v):
                u=sin(pi*t)
                if upper:
                    d=204*t
                    h=43*t-8*sin(2*pi*t)*t+9*u+v*(30*u**.96+2*sin(tau*t))
                else:
                    d=181*t
                    h=-57*t-4*u+7*sin(2*pi*t)*t+v*(23.5*u**.90+2.6*sin(tau*t))
                return V((s*(11+t*4+u*(13-5*v*v)), -12-d,186+h))
            sheet(wing,'77A9BC' if upper else '689FAE',36,10)
            def vein(pts,r):
                stroke('FFFFFD',[(*p,r*(.47 if j in (0,len(pts)-1) else 1)) for j,p in enumerate(pts)],N=5,steps=1)
            def mid(t):return .18*sin(t*tau-.41)
            for v in (-1,0,1):
                vein([wing(j/32,v or mid(j/32)) for j in range(33)],.69 if v else .59)
            for j in range(6):
                for edge in (-1,1):
                    t=.033+.127*j+.028*edge
                    def fork(u):
                        return wing(t+(.175+.016*edge+.03*cos(j*2))*u,mid(t)*(1-u**1.6)+edge*u**1.6)
                    vein([fork(i/9) for i in range(10)],.29)
                    vein([fork(.53),wing(t+.15,.52*edge),wing(t+.225,.68*edge),wing(t+.261,edge)],.19)
            track_swing('Veil'+k,start,wing(0,0),wing(1,0))
        finish('Veil'+k,(s*11,-12,186),'Lumen')


def moon_hair(lathe,stroke,thread):
    # Vary the depth and trailing angle of each lock. The middle layer sweeps
    # round the nape while lifted ends float free of the cool shadow cap.
    snow='FFFDF9';light='F9F9FB';silver='ECEBF0';blue='DADBE4'
    lathe(blue,[(227,-12,9,10),(234,-11,23,22),(246,-8,31,30),(263,-5,34,38),
        (277,-6,31.5,40),(289,-6,24,30),(297,-7,12,17),(300,-9,2,3)])
    for s in (-1,1):
        def lock(points,c,glow=True):
            first=len(verts)
            stroke(c,[(s*x,y,z,w,d) for x,y,z,w,d in points],N=10,steps=3)
            if glow:
                thread('FFFEFA',[(s*(x+w*.59),y,z+d*.72) for x,y,z,w,d in points[1:]],.32)
            track_swing('BreezeHead',first,(s*points[0][0],*points[0][1:3]),(s*points[-1][0],*points[-1][1:3]))
        # Lower fan, visible above the ears in profile.
        for i in (0,2,3,5):
            h=254+5.43*i; f=sin(i*4.2+.4*s)
            lock([(13,23,h+6,2,2),(26,14,h+9,7.3,6.1),(33,-9,h+2,8.55,7.49),
                  (29,-35,h-5+2*f,8.13,6.05),(24+i,-51-2*i,h-8+4*f,4.8,3.6),
                  (20+6*f,-62-i*2.4,h-4+4*f,2,1.67),(17+8*f,-70-i*2.1,h+1+5*f,.035,.035)],
                  [blue,light,silver,light,snow,silver][i])
        # Locks turn inwards from the temples to avoid a straight rear part.
        for i in (0,2,4):
            x=3.8+5.29*i; h=232+4.7*sin(i*4.36)+4*i
            lock([(x*.42,-20,283,4.1,5),(x*.86,-36,269,8.9,9.6),
                  (x,-42.4,251+i*2.25,6.79,8),(x-2,-51,h+4,4.61,4.29),
                  (x-5,-59-5.46*cos(i*3.7),h+1.51,2.95,2.6),(x-9,-65-3.7*sin(i),h+4,.025,.025)],
                  [silver,light,blue,light,silver,snow][i])
        for i in (0,2,4):
            q=i*5.9;f=cos(3.84*i+.3*s)
            lock([(1,27,280,2,3),(8+.55*q,19,293-.23*q,8.33,7.61),(10+.88*q,-8,294-.59*q,9.02,8.3),
                  (7+q,-39,283-.58*q,8.14,6.79),(3+q,-56,282-.63*q+f*3.4,5.41,4.18),
                  (q,-69+f*3,284-.44*q+f*4,2.33,2.04),(q-5,-78+f*4,291-.38*q+f*6,.023,.023)],
                  [light,snow,silver,snow,light][i])
        # Asymmetric side-part and pointed forelocks high above the eyes.
        for i in (0,1,3):
            shift=i*5.64
            lock([(-s*3,8,291,3,3),(-s*4+shift*.56,24,292-.5*shift,6.16,6.86),
                  (shift+1,36,285-.9*shift,6.14,6.39),
                  (shift+7,40.4-6.1*i/3,275-.48*shift,4.25,4.91),
                  (shift+11,40-9.4*i/3,266-.52*shift,1.45,1.96),
                  (shift+16,37-13*i/3,261-.46*shift+2.95*s,.03,.03)],
                  (silver,light,snow,light)[i],False)
        for i in (0,2):
            h=272+6*i
            lock([(5,10,290,1.6,2),(21,25,h+4,5.79,6.77),(31.74,20,h-7,5.85,6.38),
                  (35,12,h-16,4.85,4.9),(34,4,h-22,2.31,2.78),(29,-8,h-25,.03,.03)],(light,snow,silver)[i],False)
        for j in (1,3):
            h=294-j*4.9;first=len(verts)
            thread('FFFDFC',[(s*4,19,h-1),(s*(9+j*4),-8,h+9),(s*(11+j*5),-36,h+2),
                   (s*(9+j*6),-60,h-5),(s*(6+j*6),-78,h+2),(s*(4+j*6),-82,h+6)],.39)
            track_swing('BreezeHead',first,(s*4,19,h-1),(s*(4+j*6),-82,h+9))
    # Offset the occipital locks to break up the part at the back.
    for j in (0,2,4,6):
        first=len(verts)
        x=(j-3)*6.39;h=270+5.46*sin(j*2.5);f=cos(2.6*j)
        stroke([silver,snow,light][j%3],[(x*.56,-31,288,4,5),(x*.92,-48,h+7,7.75,6.8),
              (x,-59,h-3,8.21,6.7),(x-4,-66,h-8+f*4,6.56,5.42),
              (x-7,-71,h-6+f*5,3.45,3.02),(x-10,-80+4*f,h+2+f*4,.02,.02)],N=10)
        track_swing('BreezeHead',first,(x*.56,-31,288),(x-10,-80+4*f,h+2+f*4))
    first=len(verts)
    h=298.46
    stroke(snow,[(0,5,289,1.7),(-3,0,h,2.67),(2,-12,h+2.6,2.1),(7,-24,h+1.7,1.6),
                 (7,-35,h+3,.91),(3,-40,h+2,.02)],N=9)
    track_swing('BreezeHead',first,(0,5,289),(3,-40,h+7))

    # Feathered side part. The longer lock curls across the central seam.
    for i in (0,1,3):
        h=i*3.6
        first=len(verts)
        pts=[(-11-h*.38,17,290-h*.55,2.6,3.7),(-12+h*.4,33,285+h*.48,5.1,4.2),
             (-9+h*.83,40.4,277+h*.5,4.66,4.1),(-5+h*1.4,41.1,271+h*.48,3.45,3.24),
             (1+h*1.46,39.2-h*.47,268+h*.36,1.68,2.4),(7+h*1.35,36-h*.65,268+h*.42,.04,.04)]
        stroke([snow,light,silver,snow][i],pts,N=10,steps=4)
        thread('FFFEFA',[(x,y+d*.96,z+.3) for x,y,z,w,d in pts],.23)
        track_swing('BreezeHead',first,pts[0][:3],pts[-1][:3])
    for s in (-1,1):
        for j in (0,2,4):
            first=len(verts);h=247+j*6.25
            pts=[(s*24,18,h+17,1,2),(s*33.2,4,h+15,3.3,3.86),
                 (s*36.3,-15,h+5,3.66,3.35),(s*(33.7-j),-32,h+3,2.86,2.68),
                 (s*30,-46-2*j,h+3.5,1.41,1.83),(s*26,-57-j*1.3,h+8+j*.68,.04,.03)]
            stroke([light,snow,snow,silver,snow][j],pts,N=9,steps=3)
            thread('FFFFFC',[(x+s*w*.88,y,z+.74) for x,y,z,w,d in pts],.24)
            track_swing('BreezeHead',first,pts[0][:3],pts[-1][:3])
    assert len(swings['BreezeHead'])==48
