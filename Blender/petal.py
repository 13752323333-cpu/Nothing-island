"""Character-only sculpt and costumes. Coordinates in drawing units, +Y forward.
Executed in the same namespace as faerie.py and create.py by portrait.py.
"""
import bmesh
from mathutils import Matrix
from math import exp
exec((BASE/'bells.py').read_text(encoding='utf8'))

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
    skin='FFF6ED'
    kit=atelier(curve,stroke)
    make_skin(stroke,lathe,ovoid)
    bell_clothes(curve,stroke,kit)
    # Shared functors for the mantle and the four rows of petal panels.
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
                if col in (0,5) and row<10:paints[n]=('F2E7E2',True)
                elif row<4:paints[n]=('F3ECE3',True)
        for v in (-1,1):
            seam('F6E9D8',[fn(k/12,v) for k in range(4,13)],.193)
        seam('F2E5C7',[fn(k/10,0) for k in range(2,9)],.19)
        track_swing(tag,i,fn(0,0),fn(1,0))
    bell_cape(stroke,sheet,kit)
    def fit(tag,transform):
        verts[:]=[transform(p) for p in verts]
        swings[tag]=[(i,j,transform(a),transform(b)) for i,j,a,b in swings[tag]]
    def cloth(p):
        x,y,z=p
        scale=1.055+.065*blend01((z-88)/55)
        center=4*blend01((z-154)/47)-2*blend01((156-z)/33)
        return V((x*scale*(1-.153*blend01((z-88)/34)),center+(y-center)*scale,z))
    finish('Lumen')
    # Four rings of fabric meet at the waist. Leaf fans overlap
    # in the direction of the wind, progressively longer towards the back.
    def lining(t,v):
        a=v*pi;d=14.82+12.7*t+sin(t*pi)*.83
        return V((d*sin(a),-5*t*t+.88*d*cos(a),155-t*(61-4*cos(a))+1.1*t*cos(a*12)))
    sheet(lining,pearl,16,72)
    for layer,(n,top,drop,flare) in enumerate([(14,154,78,46),(13,155,67,45),(12,156,54,41),(11,155,41,37)]):
        for j in range(n):
            a=tau*(j+.43*layer)/n
            length=drop-8*cos(a)+3*sin(3.58*j+layer)
            def leaf(t,v):
                u=sin(pi*t)
                b=a+.13*t+.26*t*sin(a)+v*pi/n*(1.08+.43*u)*(1-.961*t**9)
                d=15.05+(flare-15.25-3.1*cos(a)+1.7*sin(j*2.3))*t+(3.55+layer*1.37-2.63*v*v)*u
                d+=layer*1.16*blend01(t/.61)
                return V((d*sin(b),-8*t*t+.917*d*cos(b),top-length*t+u*(2.27*v*v+.85*v)+3.36*t**6+2.48*t**4*v*v))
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

    # Work in drawing space. Only the face is shortened, so the ear,
    # fringe, blink and smile pivots all retain the original bind pose.
    sections=[(215,22.7,1.2,1.9),(215.7,21.8,6.5,7.9),(217.5,19.6,11.9,13.6),
              (220,15.7,16.6,19.1),(224,10.5,21.8,25.63),(228,7.4,25.9,30.3),
              (234,5.3,29.95,33.62),(242,4.6,32.34,34.74),(251,4.2,33.2,35.89),
              (260,3.9,32.41,36.33),(269,2.3,30.4,34.43),(279,0,23.6,27.1),
              (286,0,12.5,15),(289,0,1.82,2.31)]
    profile=list(curve(sections,9))
    def section(z):
        j=next((i for i in range(1,len(profile)) if profile[i][0]>=z),len(profile)-1)
        lo,hi=profile[j-1:j+1]
        f=clamp01((z-lo[0])/(hi[0]-lo[0]))
        _,y,rx,ry=(l+f*(h-l) for l,h in zip(lo,hi))
        # Use a single elliptical arc from chin to cheek, blending into
        # the temples above eye level. The pole keeps a tiny closed cap.
        t=clamp01((244-z)/29.012)
        arc=32.87*math.sqrt(1-t*t)
        rx+=blend01((251-z)/8)*(arc-rx)
        return z,y,rx,ry
    def bell(x,width):
        return exp(-(x/width)**2)
    def mix(a,b,f):
        f=clamp01(f)
        return tuple(x+(y-x)*f for x,y in zip(a,b))
    def paint_mesh(name,colors):
        # Smooth albedo is carried by the same vertices in Blender, glTF and Unity.
        me=library[name][0].data
        tint=me.color_attributes.new(name='Opal',type='FLOAT_COLOR',domain='POINT')
        me.color_attributes.active_color=tint
        for i,entry in enumerate(tint.data):
            c=colors.get(i,(255,255,255))
            entry.color=tuple((x/255)**2.2 for x in c)+(1.,)
    # A wider opening with a gently dipped outer corner. Forward and
    # inverse maps keep the orbit, cornea, tear line and socket in register.
    eyeA=.455
    eyeW=.252
    eyeH=6.16
    def lid_mid(u):
        return 243.04+.29*u-.53*u*u-.48*u**3
    def lid_span(u):
        return eyeH*(1-.155*min(1.54,u*u))*(1+.075*u)
    def lid_z(u,v):
        return lid_mid(u)+v*lid_span(u)-.37*max(0.,v)**2
    def eye_uv(a,z):
        u=(abs(a)-eyeA)/eyeW
        v=(z-lid_mid(u))/max(2.,lid_span(u))
        if 0<v<1.7:
            v=2*v/(1+math.sqrt(max(.02,1-1.48*v/max(2.,lid_span(u)))))
        return u,v
    def opening(u,v):
        return math.hypot(u,v)
    def bow(a):
        return 226.56+.93*(a/.151)**2+.045*a/.151
    def face_point(z,a,relief=0,orbit=True):
        _,y,rx,ry=section(z)
        # A small bridge, round tip, wing of the nostril and shallow philtrum.
        ridge=.93*bell(z-241.46,6.32)*bell(a,.123)
        tip=2.17*bell(z-235.97,2.39)*bell(a,.096)
        alae=.37*bell(z-234.91,1.24)*bell(abs(a)-.089,.052)
        groove=-.091*bell(z-233.16,1.33)*bell(a,.083)
        cheek=1.24*bell(z-232.02,5.46)*bell(abs(a)-.618,.33)
        brow=.67*bell(z-254.67,3.85)*bell(abs(a)-.55,.345)
        u,v=eye_uv(a,z)
        r=opening(u,v)
        socket=(-2.08*bell(r,.899)+.316*bell(r-1.036,.155)) if orbit else 0
        # Crossfade back into the unchanged head beyond the socket.
        if orbit:
            prevU=(abs(a)-.505)/.208
            prevR=math.hypot(prevU,(z-243.1-.58*prevU)/8.72)
            rest=-2.08*bell(prevR,.899)+.316*bell(prevR-1.036,.155)
            socket+=blend01((r-1.22)/.64)*(rest-socket)
        # Rounded vermilion rolls on either side of a fine, curved mouth seam.
        d=z-bow(a)
        width=bell((a/.145)**2,1)
        top=bell(d-.52-.24*bell(abs(a)-.058,.037),.592)
        bottom=bell(d+.78,.753)
        lips=width*(.772*top+.92*bottom-.085*bell(d,.266))
        chin=.81*bell(z-220.23,2.79)*bell(a,.416)-.11*bell(z-223.61,1.55)*bell(a,.194)
        lift=relief+socket
        z+=3.47*blend01((234.24-z)/19.24)
        # Extend the lower third, keeping the eye sockets and the bones still.
        drop=6.42
        # Hold the approved jaw and cheek profile independent of the new eye.
        oldU=(abs(a)-.505)/.208
        oldR=math.hypot(oldU,(z-243.1-.58*oldU)/8.72)
        w=blend01((oldR-1.36)/.60)
        z-=w*(drop*blend01((240.2-z)/21.73)+1.02*bell(z-235.8,4.17)*bell(a,.18))
        # Half width at each height, measured from the tip of the chin.
        # Interpolating squared radii keeps a round tip and continuous tangents.
        height=z-(218.47-drop)
        guides=[(0,0,10.6),(1.55,4.14,2*4.14*1.84),
                (6.4,12.36,2*12.36*1.55),(12,20.10,2*20.10*1.225),
                (17,25.19,2*25.19*.8),(23,28.50,2*28.50*.333),
                (31,30.53,2*30.53*.185),(39,31.84,2*31.84*.08),
                (50,32.32,0)]
        (za,ra,da),(zb,rb,db)=next(((p,q) for p,q in zip(guides,guides[1:]) if height<=q[0]),guides[-2:])
        t=clamp01((height-za)/(zb-za))
        r2=ra*ra+(rb*rb-ra*ra)*t*t*(3-2*t)+(zb-za)*t*(1-t)*((1-t)*da-t*db)
        silhouette=math.sqrt(max(.18,r2))
        contour=abs(sin(a))
        side=blend01((contour-.712)/.288)
        side+=(1.-side)*blend01((231-z)/9)*blend01(contour/.91)
        rx+=w*blend01((268-z)/12)*side*(silhouette-rx)
        return V(((rx+lift)*sin(a),y+(ry+lift)*cos(a)+ridge+tip+alae+groove+
                  cheek+brow+lips+chin,z))
    def complexion(z,a):
        # Rose across the upper cheeks falls off into the ivory base.
        tint=.315*bell(z-235.7,4.7)*bell(abs(a)-.604,.322)
        tint+=.16*bell(z-235.9,3.17)*bell(a,.154)
        return mix((255,231,215),(255,118,123),tint)
    porcelain='FFFEFD'
    colors={}
    def vertex(a,z):
        idx=len(verts)
        verts.append(face_point(z,a))
        colors[idx]=complexion(z,a)
        return idx
    # Remove three windows from the lathed grid. Stitch each boundary into
    # concentric quads so the socket and lip loops share edges with the cheek.
    count=128
    step=tau/count
    windows=[(-17,-3,232,255),(3,17,232,255),(-8,8,222,231)]
    grid={}
    heights=sorted(list(range(215,290))+[215.1,215.27,215.54,215.78,216.35,216.68,
                   217.5,218.5,219.5,220.5,221.5]+[j+.5 for j in range(232,240)])
    for z in heights:
        for k in range(-64,64):
            if not any(l<k<h and b<z<t for l,h,b,t in windows):
                grid[k,z]=vertex(k*step,z)
    for z,above in zip(heights,heights[1:]):
        for k in range(-64,64):
            if any(l<=k<h and b<=z<t for l,h,b,t in windows):continue
            j=-64 if k==63 else k+1
            face((grid[k,z],grid[k,above],grid[j,above],grid[j,z]),porcelain)
    for z,sign in [(215,1),(289,-1)]:
        face([grid[k,z] for k in list(range(-64,64))[::sign]],porcelain)
    for l,h,b,t in windows:
        span=[z for z in heights if b<=z<=t]
        outer=[(k,b) for k in range(l,h)]+[(h,z) for z in span[:-1]]
        outer+=[(k,t) for k in range(h,l,-1)]+[(l,z) for z in span[:0:-1]]
        last=[grid[key] for key in outer]
        eye=b>231
        side=-1 if h<0 else 1
        ca,cz=(side*eyeA,243.1) if eye else (0,226.56)
        # Project to a feature ellipse then distribute the remaining rings
        # across the recess. Concentrate samples around the rounded eyelid.
        def loop(k,z,amount,r):
            x=(k*step-ca)/(eyeW if eye else .213)
            y=(z-cz)/(eyeH if eye else 2.81)
            size=math.hypot(x,y)
            a=ca+(eyeW if eye else .213)*r*x/size
            v=cz+(eyeH if eye else 2.81)*r*y/size
            if eye:v=lid_z(side*r*x/size,r*y/size)
            else:v+=(bow(a)-cz)*.54
            return vertex(k*step+(a-k*step)*amount,z+(v-z)*amount)
        layers=[(i/4,1.148 if eye else .982) for i in range(1,5)]
        layers+=[(1,r) for r in ((1.11,1.06,1.02,.98,.94,.89,.83,.74,.63,.51,.39,.27,.14)
                 if eye else (.94,.84,.74,.65,.56,.47,.39,.31,.24,.17,.11,.052))]
        for amount,r in layers:
            row=[loop(k,z,amount,r) for k,z in outer]
            for j in range(len(row)):face((last[j-1],row[j-1],row[j],last[j]),porcelain)
            last=row
        center=vertex(ca,cz)
        for j in range(len(last)):face((last[j-1],center,last[j]),porcelain)
    # Tapered warm eyebrows follow the curvature above the orbit.
    for s in (-1,1):
        points=[]
        for i in range(12):
            u=i/11
            a=s*(.288+.421*u)
            z=255.31+2.37*sin(pi*u)**.88+.46*u
            points.append((*face_point(z,a,.19),.068+.533*sin(pi*u)**.76))
        stroke('B29076',points,N=8,steps=2)

    # Ears have a curled ivory rim and a recessed warm pinna, swept back far beyond the jaw.
    for s in [-1,1]:
        def shell(t,v):
            crest=238.1+2.7*sin(pi*t)+10.31*t
            half=6.6*(1-t)**.82*(1+.57*sin(pi*t))
            return V((s*(24.9+31.82*t**.86+1.9*sin(pi*t)+1.77*v*v*(1-t)),1.1-25*t,crest+v*half))
        for j in range(23):
            for k in range(13):
                q=len(verts);verts.append(shell(j/22,k/6-1))
                if k*j:face((q-14,q-13,q,q-1),'E49E92' if 2<k<10 and 1<j<18 else 'FFF1DA')
        for v in [-1,1]:
            stroke(skin,[tuple(shell(t/10,v))+(1.26*(1-t/10)+.11,) for t in range(11)],N=9,steps=2)
        thread('FFF4DC',[shell(t/10,-.45+.061*t) for t in range(10)],.66)
        ovoid(skin,(s*25.92,-1.8,233.3),(2.36,5.81,3.71))
    bell_hair(curve,stroke,kit)
    fit('BreezeHead',head_point)
    finish('BreezeHead',(0,5,215),'Lumen')
    paint_mesh('BreezeHead',colors)
    colors={}
    def orbit(s,u,v,depth):
        return face_point(lid_z(u,v),s*(eyeA+eyeW*u),depth,False)
    spread=.73
    def cornea(s,u,v,d=0):
        depth=1.58+5.8*(math.sqrt(max(0,1-spread**2*(u*u+v*v)))-1)
        return orbit(s,u,v,depth+d)
    def iris_paint(p,u,v):
        x=(abs(p.x)-13.11)/5.66
        y=(p.z-243.0)/6.62
        r=math.hypot(x,y)
        glass=blend01((.38-y)/1.18)
        tone=mix((43,63,58),(238,221,111),glass)
        tone=mix(tone,(255,240,151),.39*bell(r-.783,.138)*blend01((-y-.15)/.66))
        tone=mix(tone,(255,234,145),.29*bell(r-.722,.195)*(.5+.5*cos(24*math.atan2(y,x)))*glass)
        tone=mix(tone,(74,79,49),blend01((r-.772)/.162))
        pupil=math.hypot(x/.537,(y-.064)/.653)
        tone=mix(tone,(33,44,45),blend01((1.13-pupil)/.375))
        tone=mix(tone,(126,178,195),.32*bell(y-.375,.247)*bell(x,.9))
        white=mix((251,246,242),(190,172,172),.62*blend01((v-.09)/.72))
        return mix(tone,white,blend01((r-.952)/.102))
    for s in (-1,1):
        shellCode='FFFEFC'
        pole=len(verts)
        verts.append(cornea(s,0,0))
        colors[pole]=iris_paint(verts[-1],0,0)
        row=[]
        def shell_face(ids):
            face(ids if s==1 else ids[::-1],shellCode)
        seg=80
        for i in range(1,44):
            angle=i*.024 if i<=38 else .912+(pi-.912)*(i-38)/6
            radius=sin(angle)/spread
            last=row;row=[]
            for k in range(seg):
                a=k*tau/seg;u=radius*cos(a);v=radius*sin(a)
                row.append(len(verts))
                point=orbit(s,u,v,1.58+5.8*(cos(angle)-1))
                colors[len(verts)]=iris_paint(point,u,v) if i<=38 else (250,239,231)
                verts.append(point)
            for k in range(seg):
                if not last:shell_face((pole,row[k],row[k-1]))
                else:shell_face((last[k-1],last[k],row[k],row[k-1]))
        rear=len(verts);verts.append(orbit(s,0,0,-10.02))
        colors[rear]=(248,231,214)
        for k in range(seg):shell_face((row[k-1],row[k],rear))
        def margin(t,r=1,up=1,d=.14):
            u,v=-cos(t)*r,sin(t)*r*up
            return face_point(lid_z(u,v),s*(eyeA+eyeW*u),d)
        def line(code,begin,end,side,r,depth,radius,bias):
            points=[]
            for j in range(29):
                f=j/28
                t=pi*(begin+(end-begin)*f)
                p=margin(t,r,side,depth)
                points.append((*p,.022+radius*sin(pi*f)**.64*(1+bias*(2*f-1))))
            stroke(code,points,hint=(0,1,0),N=7,steps=1)
        line('F7E8D9',0,1,1,1.048,.157,.393,.13)
        line('FBEEDF',0,1,-1,1.018,.085,.221,.2)
        line('E6D4C7',.238,.738,1,1.25,.043,.065,.08)
        line('623C2F',.017,.988,1,.992,.522,.481,.56)
        line('937F79',.612,.98,-1,.991,.217,.104,.37)
        for t0,sweep,rise,width in [(.715,.114,.66,.182),(.793,.114,.26,.125)]:
            p=margin(pi*t0,.992,1,.498)
            q=p+V((s*1.39*sweep/.114,-.59,rise))
            m=p.lerp(q,.52);m.z-=.14
            stroke('633F33',[(*p,width),(*m,width*.68),(*q,.014)],hint=(0,1,0),N=7,steps=4)
        # Two small window reflections fitted to the curvature of each cornea.
        for u,v,r,c in [(-.185+.252*s,.34,.896,'FFFFFD'),(-.194-.295*s,-.52,.379,'FFF8F2')]:
            base=len(verts)
            verts.append(cornea(s,u,v,.121))
            for row in range(1,5):
                for j in range(28):
                    f=row/4;t=tau*j/28
                    verts.append(cornea(s,u+r*f*cos(t)/8.04,v+r*f*sin(t)/6.04,.065+.056*(1-f*f)))
                    k=base+1+(row-1)*28+j
                    h=base+1+(row-1)*28+(j+1)%28
                    ids=(base,h,k) if row==1 else (k-28,h-28,h,k)
                    face(ids if s>0 else ids[::-1],c)
    verts[:]=[head_point(p) for p in verts]
    finish('Gaze',head_point((0,35,243.1)),'BreezeHead')
    paint_mesh('Gaze',colors)
    for s in (-1,1):
        def lid(t):
            return face_point(241.4+.82*t*t+.12*t,s*(eyeA+eyeW*t),.34)
        thread('645055',[lid(i/10) for i in range(-10,11)],.332)
    verts[:]=[head_point(p) for p in verts]
    finish('Lids',head_point((0,35,241.4)),'BreezeHead')
    # Open, curved smile with a recessed coral centre and a fine upper edge.
    def lip(t,v):
        a=t*.167
        u=math.sqrt(max(.0001,1-t*t))
        return face_point(bow(a)+.95-.21*t*t+u*(v*2.68-.45),a,1.16+.28*u)
    for j in range(33):
        t=sin(pi*(j/32-.5))
        for k in range(15):
            v=k/7-1;ix=len(verts)
            verts.append(lip(t,v))
            if k*j:face((ix-16,ix-15,ix,ix-1),'A54F45' if v>.39 or abs(t)>.95 else 'EC8B7C' if v<.03 else 'D76B62')
    kit[0]('8D4F41',[lip(sin(pi*(j/24-.5)),1) for j in range(25)],.185,1,6,True)

    verts[:]=[head_point(p) for p in verts]
    finish('Smile',head_point((0,38,226.56)),'BreezeHead')
    for s,k in [(-1,'L'),(1,'R')]:
        for n,p,parent in [('Sleeve',(21*s,1,188),'Lumen'),('Elbow',(28.82*s,0,148),'Sleeve'+k),
                           ('Palm',(34.84*s,1,107),'Elbow'+k),('Step',(10*s,-2,119),'Lumen'),
                           ('Calf',(10*s,1,64),'Step'+k),('Bare',(10*s,-2,7),'Calf'+k)]:
            FAE_PARTS[n+k]=(parent,V(p)*FAE_UNIT)
        bell_wing(k,s,sheet,stroke)
        finish('Veil'+k,(s*11,-12,186),'Lumen')
