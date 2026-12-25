"""Character-only sculpt and costumes. Coordinates in drawing units, +Y forward.
Executed in the same namespace as faerie.py and create.py by portrait.py.
"""
import bmesh
from mathutils import Matrix
from math import exp

# Preserve the source vertex ranges for the panel, its edge trim and veins.
# The same treatment keeps fine hairs attached to the larger locks.
swings={n:[] for n in ('Lumen','Petals','BreezeHead','Folded')}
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
    lathe(c,[(108,-2,9,7),(113,-2,16,11.7),(123,-2,19.3,13.4),(136,-1,17,12),
             (154,0,12.6,10.3),(168,1,14.9,11.4),(181,2,17.8,12.4),
             (188,2,21.7,10.5),(192,2.6,19,9.6),(197,3.6,10.5,8.1),
             (201,4,7.9,7.6),(211,5.5,7.25,7.35),(222,6.1,9.1,9.2),(227,6.5,6,6)])
    for s in [-1,1]:
        def limb(rows,n=18):
            stroke(c,[(s*x,y,z,w,d) for x,y,z,w,d in rows],N=n,steps=4)
        firstArm=len(verts)
        limb([(15,2,190,4,5),(20.6,1,188,6.63,7.04),(22.3,1,179,6.21,6.7),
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
              (10.3,-2.25,45,6.94,7.62),(10.1,-2.82,34,6.02,6.54),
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
    apply('DECIMATE',ratio=min(1,28300/max(1,len(ob.data.polygons)*2)))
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
        v.co*=FAE_UNIT
    for f in ob.data.polygons:f.material_index=0;f.use_smooth=True
    ob.data.update()
    library['Skin']=(ob,swatches)
    print('One connected skin',len(ob.data.vertices),'vertices',len(ob.data.polygons),'faces',flush=True)

def couture(finish,lathe,thread,ovoid,stroke):
    ivory='FFF2CE';gold='E5BB70';pale='F9D999'
    V=Vector
    garment="Lumen"
    def panel(at,c,w=.29,n=16):
        first=len(verts)
        for i in range(n+1):
            for j in range(9):
                q=len(verts);verts.append(at(i/n,j/4-1))
                if i and j:face((q-10,q-9,q,q-1),c)
        for edge in (-1,1):
            thread(gold,[at(i/10,edge) for i in range(3,11)],w)
        thread(pale,[at(i/10,0) for i in range(2,10)],w*.69)
        track_swing(garment,first,at(0,0),at(1,0))
    # Seamless high collar lining. Six overlapping, folded leaves sweep over it.
    lathe('F6E6BE',[(117,-2,21,16),(136,-1,18.1,13.6),(154,0,14.1,11.91),(169,1,16.2,12.7),
                      (181,2,18.6,13.56),(189,2,19,12.03),(196,3,12.8,9.9),(199,4,9.27,8.58)])
    for j in range(8):
        a=j*tau/8
        def leaf(t,v):
            b=a+.56*(1-t)+v*(.35+.19*sin(pi*t))*(1-.94*t**5)
            w=sin(pi*t)
            radius=10+6.4*t+5.5*w+(.88-2.17*v*v)*w
            return V((sin(b)*radius*1.13,3.77*(1-t)+cos(b)*radius*.91,
                      199-49*t+2.7*v*w-1.93*sin(1.9*j)*t))
        panel(leaf,['FFF6D9','FFF0C9','FFFAE0'][j%3],.24)
    for j in range(9):
        a=j*tau/9
        def collar(t,v):
            u=sin(t*pi)
            b=a+.16*t+.45*v*(1-t*.82+.22*u)
            d=8.4+10.8*t+u*(2.15-1.6*v*v)
            return V((1.14*d*sin(b),4-1.7*t+.81*d*cos(b),201-15*t+1.3*u*v-2.5*t*cos(3*a)))
        panel(collar,'FFF8DB' if j%2==0 else 'FFEDBA',.24,10)
    for h in (154,157):
        path=[(15.33*sin(i*tau/32),.65+12.95*cos(i*tau/32),h+1.33*sin(2*i*tau/32)) for i in range(33)]
        thread(gold,path,.68)
    for i in range(5):
        a=i*tau/5
        ovoid('FFE5A0',(3.12*sin(a),17.15,156+3.12*cos(a)),(1.53,1.24,1.95),10)
    ovoid('D49743',(0,18.42,156),(2.12,1.75,2.12))
    finish('Lumen')
    garment='Petals'
    # Staggered, turned hems and unequal tips give each tier its own silhouette.
    for row,(count,top,drop,radius,width) in enumerate([(12,154,66,45,14.4),(11,155,53,43,14.82),(9,156,37,36,14.5)]):
        for j in range(count):
            a=(j+.42*row+.15)*tau/count
            length=drop+6.7*sin(j*2.73+row*1.48)-5.4*cos(a)
            flare=radius-3*cos(a)+3.77*sin(3.58*j+row)
            tw=.19*sin(a+.86+row)
            def skirt(t,v):
                u=sin(pi*t);e=sin(pi*t*.83)
                b=a+tw*t+.12*u
                w=width*(.28*(1-t)+.99*max(0,u)**.64)
                curl=(3.6+3.2*sin(j*4.7+row))*t**5
                radial=14+(flare-14)*(.68*t+.32*t*t)+(3.78+row*1.37)*u+curl+(1.82-3.6*v*v)*u
                return V((radial*sin(b)+w*v*cos(b),.5-6*t*t+radial*cos(b)-w*v*sin(b),
                          top-length*t+2.8*v*v*u+curl*.85+v*e*2.1*sin(j)))
            panel(skirt,['FFF1CB','FFFADE','FFF4D4','FFEBC0','FFF9E2'][(j+row)%5],.32 if row==0 else .27)
    hem=[V(p) for p in verts];pf=faces.copy();pc=paints.copy()
    finish('Petals',(0,0,145),'Lumen')
    def tucked(p):
        x,y,z=p
        frontness=clamp01(.5+y*.015)
        fold=clamp01((155-z)/60)
        return V((x*(1+.16*fold),y+19*fold*frontness,z+fold*(14+45*frontness**2)))
    verts.extend(tucked(p) for p in hem)
    swings['Folded']=[(a,b,tucked(root),tucked(tip)) for a,b,root,tip in swings['Petals']]
    faces.extend(pf);paints.extend(pc)
    finish('Folded',(0,0,145),'Lumen')

def moon_hair(lathe,stroke,thread):
    # Vary the depth and trailing angle of each lock. The middle layer sweeps
    # round the nape while lifted ends float free of the cool shadow cap.
    snow='F7FAFF';light='EFF5FF';silver='DFE8FD';blue='CFDBF4'
    lathe(blue,[(227,-12,9,10),(234,-11,23,22),(246,-8,31,30),(263,-5,34,38),
        (277,-6,31.5,40),(289,-6,24,30),(297,-7,12,17),(300,-9,2,3)])
    for s in (-1,1):
        def lock(points,c,glow=True):
            first=len(verts)
            stroke(c,[(s*x,y,z,w,d) for x,y,z,w,d in points],N=13,steps=5)
            if glow:
                thread('FAFCFF',[(s*(x+w*.59),y,z+d*.72) for x,y,z,w,d in points[1:]],.32)
            track_swing('BreezeHead',first,(s*points[0][0],*points[0][1:3]),(s*points[-1][0],*points[-1][1:3]))
        # Lower fan, visible above the ears in profile.
        for i in range(6):
            h=245+6.5*i; f=sin(i*4.2+.4*s)
            lock([(13,23,h+6,2,2),(26,14,h+9,7.3,6.1),(33,-9,h+2,7.8,7),
                  (31,-35,h-6+4*f,7.7,5.5),(24+i,-51-2*i,h-8+4*f,4.8,3.6),
                  (20+6*f,-62-i*2.4,h-4+4*f,2,1.67),(17+8*f,-70-i*2.1,h+1+7*f,.035,.035)],
                  [blue,light,silver,light,snow,silver][i])
        # Locks turn inwards from the temples to avoid a straight rear part.
        for i in range(6):
            x=3.8+5.29*i; h=232+4.7*sin(i*4.36)+4*i
            lock([(x*.42,-20,283,4.1,5),(x*.86,-36,269,8.9,9.6),
                  (x,-42.4,251+i*2.25,6.79,8),(x-2,-51,h+4,4.61,4.29),
                  (x-5,-59-5.46*cos(i*3.7),h+1.51,2.95,2.6),(x-9,-65-3.7*sin(i),h+4,.025,.025)],
                  [silver,light,blue,light,silver,snow][i])
        for i in range(5):
            q=i*5.9;f=cos(3.84*i+.3*s)
            lock([(1,27,280,2,3),(8+.55*q,19,293-.23*q,8.33,7.61),(10+.88*q,-8,294-.59*q,9.02,8.3),
                  (7+q,-39,283-.58*q,8.14,6.79),(3+q,-56,282-.63*q+f*3.4,5.41,4.18),
                  (q,-69+f*3,284-.44*q+f*4,2.33,2.04),(q-5,-78+f*4,291-.38*q+f*6,.023,.023)],
                  [light,snow,silver,snow,light][i])
        # Asymmetric side-part and pointed forelocks high above the eyes.
        for i in range(4):
            shift=i*5.64
            lock([(-s*3,8,291,3,3),(-s*4+shift*.56,24,292-.5*shift,6.16,6.86),
                  (shift+1,36,285-.9*shift,6.14,6.39),
                  (shift+7,40.4-6.1*i/3,275-.48*shift,4.25,4.91),
                  (shift+11,40-9.4*i/3,266-.52*shift,1.45,1.96),
                  (shift+16,37-13*i/3,261-.46*shift+2.95*s,.03,.03)],
                  (silver,light,snow,light)[i],False)
        for i in range(3):
            h=269+7*i
            lock([(5,10,290,1.6,2),(21,25,h+4,5.79,6.77),(31.74,20,h-7,5.85,6.38),
                  (35,12,h-16,4.85,4.9),(34,4,h-22,2.31,2.78),(29,-8,h-25,.03,.03)],(light,snow,silver)[i],False)
        for j in range(4):
            h=294-j*4.9;first=len(verts)
            thread('F9FAFF',[(s*4,19,h-1),(s*(9+j*4),-8,h+9),(s*(11+j*5),-36,h+2),
                   (s*(9+j*6),-60,h-5),(s*(6+j*6),-78,h+2),(s*(4+j*6),-82,h+9)],.48)
            track_swing('BreezeHead',first,(s*4,19,h-1),(s*(4+j*6),-82,h+9))
    # Offset the occipital locks to break up the part at the back.
    for j in range(7):
        first=len(verts)
        x=(j-3)*6.39;h=270+5.46*sin(j*2.5);f=cos(2.6*j)
        stroke([silver,snow,light][j%3],[(x*.56,-31,288,4,5),(x*.92,-48,h+7,7.75,6.8),
              (x,-59,h-3,7.64,6.1),(x-4,-66,h-8+f*4,6.56,5.42),
              (x-7,-71,h-6+f*5,3.45,3.02),(x-10,-80+4*f,h+2+f*4,.02,.02)],N=12)
        track_swing('BreezeHead',first,(x*.56,-31,288),(x-10,-80+4*f,h+2+f*4))
    for j in range(3):
        first=len(verts)
        h=297+j*2.16
        stroke(snow,[(0,5,289,1.7),(-3,0,h,2.67),(2,-12,h+2.6,2.1),(7,-24,h+1.7,1.6),
                     (7,-35,h+4,.91),(3,-40,h+7,.02)],N=9)
        track_swing('BreezeHead',first,(0,5,289),(3,-40,h+7))
