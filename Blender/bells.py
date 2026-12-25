"""Lily of the valley. Mesh builders share the character's +Y drawing space."""
def atelier(curve,stroke):
    V=Vector
    def piping(col,pts,r=.2,steps=1,n=5,taper=False):
        stroke(col,[(*p,r*(.1 if taper and i in (0,len(pts)-1) else 1)) for i,p in enumerate(pts)],N=n,steps=steps)
    def silk(controls,col,steps=3,rim=None,gloss=False):
        # Flat oval cross-sections stay parallel to the curved ribbon.
        rows=list(curve(controls,steps));a=V((1,0,0));last=None
        hi=[];edge=[]
        for i,(x,y,z,w,d) in enumerate(rows):
            p=V((x,y,z))
            axis=(V(rows[min(len(rows)-1,i+1)][:3])-V(rows[max(i-1,0)][:3])).normalized()
            a=(a-axis*axis.dot(a)).normalized()
            if a.length<.1:a=axis.orthogonal().normalized()
            b=a.cross(axis)
            if i==0 and b.y<0:a.negate();b.negate()
            hi.append(p+.31*w*a+.953*d*b)
            edge.append(p-.78*w*a+.64*d*b)
            start=len(verts)
            for j in range(10):
                u=tau*j/10
                verts.append(p+max(.015,w)*cos(u)*a+max(.015,d)*sin(u)*b)
                if last is not None:
                    k=(j+1)%10
                    face((last+j,start+j,start+k,last+k),col)
            if last is None:face(range(start,start+10),col)
            last=start
        face(reversed(range(last,last+10)),col)
        if rim:piping(rim,hi,.113,1,4,True)
        if gloss:piping('BFB1B4',edge,.077,1,4,True)
    def sprig(col,base,end,width,bend=(0,0,0),vein=None):
        p,q=V(base),V(end);arc=V(bend)
        d=(q-p).normalized();side=d.cross(V((0,1,0))).normalized()
        if side.length<.1:side=V((1,0,0))
        mid=[]
        for j in range(8):
            t=j/7;f=sin(pi*t)**.78
            c=p.lerp(q,t)+arc*f
            mid.append(c)
            a=len(verts)
            for k in (-1,0,1):verts.append(c+(width*f+.009)*k*side+V((0,-.29*width*f*abs(k),0)))
            if j:
                for k in (0,1):face((a-3+k,a+k,a+k+1,a-2+k),col)
        if vein:piping(vein,mid,.105,1,4,True)
    def bow(p,w):
        p=V(p)
        for s in (-1,1):
            def pt(x,y,z):return p+V((s*x,y,z))*w
            path=[pt(0,0,0),pt(.47,-.095,.42),pt(.97,.04,.56),pt(1.05,.04,.29),pt(.61,.09,.18),pt(0,.1,0)]
            stroke('A6AB65',[(*q,w*r,w*.069) for q,r in zip(path,[.07,.134,.185,.15,.13,.063])],N=7,steps=3)
            piping('F0DC92',path,.125,3,4)
            silk([(*pt(.05,.04,0),.085*w,.046*w),(*pt(.29,.13,-.54),.14*w,.055*w),
                  (*pt(.65,.12,-1.06-.19*s),.19*w,.043*w),(*pt(.72,.15,-1.25-.19*s),.19*w,.043*w)],'9DA468',2,'E9D89D')
        ball('BDB974',p+V((0,.12*w,0)),(.205*w,.16*w,.17*w),10)
    def lily(top,scale=1,lean=0):
        p=V(top)
        for row,(h,r) in enumerate([(0,.28),(.46,1.21),(1.64,1.98),(3.05,2.14),(3.85,1.91),(4.48,2.12),(4.72,2.54)]):
            for j in range(30):
                u=tau*j/30;d=r*(1+.036*cos(5*u));ix=len(verts)
                v=p+V((d*sin(u)+lean*h,d*cos(u),-h+(.35*cos(5*u)+.15*sin(u))*blend01((h-3)/1.8)))*scale
                verts.append(v)
                if row:
                    k=ix+1 if j<29 else ix-29
                    face((ix-30,k-30,k,ix),'FFFAEB' if row>1 else 'F2E0C8')
        for j in range(3):
            u=tau*j/3
            ball('EDB659',p+V((.56*sin(u)+4.4*lean,.56*cos(u),-4.48))*scale,(.28*scale,.3*scale,.63*scale),8)
        for j in range(4):
            u=j*pi/2
            sprig('94A56A',p+V((0,0,.5)),p+scale*V((1.5*sin(u),1.5*cos(u),-1.2)),.55*scale)
    return piping,silk,sprig,bow,lily

def bell_hair(curve,stroke,kit):
    V=Vector
    piping,silk,sprig,bow,lily=kit
    snow='FFF9F3'; flax='F3E8E3';silver='E6DBDA';dove='D5CBCD';shine='FFFCF4'
    def lock(pts,c,tag=True,rim=shine,detail=False):
        base=len(verts);silk(pts,c,3 if len(pts)<7 else 2,rim,detail)
        if tag:track_swing('BreezeHead',base,pts[0][:3],pts[-1][:3])
    # Swept cap with a high hairline, lower at the temples and nape.
    for i in range(20):
        for j in range(64):
            a=tau*j/64;u=.004+(1.92-.745*cos(a)-.205*cos(2*a))*i/19
            x=36.9*sin(a)*sin(u);y=1+41.1*cos(a)*sin(u)
            k=len(verts);verts.append(V((x,y,253+42.6*cos(u))))
            if i:
                l=k+1 if j<63 else k-63
                face((k-64,l-64,l,k),silver)
    # Crown locks follow great circles, curving out to the shoulder.
    for side in [-1,1]:
        for j in range(12):
            ang=.82+j*.218
            end=1.91-.48*cos(ang)+.064*sin(j*3)
            pts=[]
            for i in range(8):
                t=i/7;u=.06+t*end
                a=ang+.18*sin(t*pi)+.13*t
                x=side*(37.6*sin(a)*sin(u)+1.6*t)
                y=1+42.25*cos(a)*sin(u);z=253+43.7*cos(u)
                w=(.15+sin(pi*t)**.66)*(5.26+.54*sin(8*j))
                pts.append((x,y,z,w,2.7*sin(pi*t)+.165))
            lock(pts,[flax,snow,silver,flax][(j+int(side))%4],False,shine,j%3==0)
        for j in range(11):
            a=.385+j*.248
            v=sin(j*2.48+side);f=cos(j*1.39+side)
            x=side*(8+29*sin(a)); y=-32+19*cos(a);length=102+15*v+9*cos(a)
            points=[(side*18,y*.62,273,2.7,3.1),
                    (x*.86,y,255,6.2,5.4),(x,y-5,232,7.55,5),
                    (x+side*(5+6*v),y-6+6*f,210,6.9,4.6),
                    (x+side*(10+6*f),y-10+5*v,188,6.22,3.4),
                    (x+side*(16+5*v),y-16+6*f,184-.236*length+3*v,5.1,2.86),
                    (x+side*(21+12*f),y-23-6*v,212-length*.702,3.2,1.58),
                    (x+side*(13+12*f),y-20-8*v,212-length*.86,1.51,.82),
                    (x+side*(18+11*f),y-16,212-length,.015,.015)]
            lock(points,[silver,flax,dove,snow,silver][j%5],True,shine,j%2==0)
            if j%3==0:
                start=len(verts)
                pts=[(px+side*(5+6*sin(i*1.39)),py+4,pz+3*sin(i)) for i,(px,py,pz,w,d) in enumerate(points)]
                piping(shine,pts,.24,4,5,True)
                track_swing('BreezeHead',start,pts[0],pts[-1])
    for j in range(-4,5):
        x=j*5.4;f=sin(j*2.61);sg=1 if j>0 else -1
        pts=[(x*.5,-21,280,2.6,3.2),(x*.81,-34,258,6.8,4.2),
             (x+2*f,-37-3*f,235,7.9,4.65),(x-3*f,-37-3*f,208,7.8,4.3),
             (x+3*f,-40-3*f,183+8*f,6.4,3.71),(x+sg*8,-49-6*f,155+8*f,5.23,2.93),
             (x+sg*4,-53,134+9*f,3.16,1.7),(x+sg*13,-50,122+8*f,.05,.06)]
        lock(pts,[dove,flax,silver,snow][j%4],True,shine)
    # A low asymmetric fringe, with thin glints following individual locks.
    for s in [-1,1]:
        for j in range(7):
            x=1+4.66*j;f=sin(j*3.1+s)
            reach=253.85+4.27*sin(j*.91-.67*s)-max(0,j-4)*6.4
            hx=s*x
            pts=[(-4+s*1.3,8,295.4,1.32,.91),(-4+.39*hx,26,289.9-j*.55,4.1,2.1),
                 (.60*hx-4,38-j*1.13,277.5+f,4.53,2.44),
                 (.78*hx-2.8,42.5-j*j*.338,266+f,3.77,2.31),
                 (hx+.95+1.7*s,42.1-j*j*.413,(reach+265)/2,2.39,1.67),
                 (hx+4.2,40.4-j*j*.425,reach,.031,.022)]
            lock(pts,[flax,snow,flax,silver][(j+int(s))%4],True,shine,True)
        for j in range(3):
            x=30.7+j*3.62
            lock([(s*22,24,281,3,2.2),(s*(x-3),26-j*5,264,4,2.5),
                (s*x,23-j*5,244,3.74,2.37),(s*(x-2.4),22-j*5,228,3.24,1.69),
                (s*(x+3),23-j*6,219-6*j,2.18,.96),(s*(x+6),24-2*j,207-j*7,1.25,.68),
                (s*(x+1.3),27-2*j,202-j*7,.02,.02)],(flax,snow,silver)[j],True,shine,True)
        for j in range(3):
            piping(shine,[(s*2,9,293),(s*(15+j*2.1),13,298-j*2),
                (s*(33+j*2),5,285-j*4),(s*(39+j*2),4,256+j*4),
                (s*(43+2*j),-6,239+j*4),(s*(57+2*j),-15,227+j*4),(s*(57+2*j),-28,234+2*j)],.18,5,4,True)
    # Loose short strands over the forehead, and curled wisps over each ear.
    for s in (-1,1):
        for k in range(5):
            x=3.3+4.85*k
            pts=[(-4,19,294),(s*(x*.6-5),36,284),(s*(x*.82-4),45-k*k*.38,270),
                 (s*(x+1),43.8-k*k*.42,259.5-2*sin(k)),(s*(x+9),40.5-k*k*.41,256-2.36*k)]
            piping(shine if k%2==0 else 'E1CFBE',pts,.153,5,4,True)
        for k in [0,1]:
            piping('FFF7E9',[(s*19,33,277),(s*32,26,260),(s*36,25,244),(s*30,27,227),
                  (s*(34+k*4),31,217),(s*41,31,218+k),(s*42,23,226)],.219,5,5,True)
    for j in range(3):
        piping(shine,[(-4,15,293),(-8+j*5,14,303+j*1.6),(2+j*7,13,310-2*j),(15+j*7,12,305-3*j),(13+j*8,6,298-4*j)],.239,5,5,True)
    # Three interwoven locks over the character's left shoulder.
    def braid(t,a):
        return V((-30.5-3.5*sin(5*t)-5*t+3.16*cos(a),13+12*sin(t*pi*.78)+1.5*t+2.15*sin(a),247-72*t))
    first=len(verts)
    for k in range(3):
        pts=[(*braid(i/40,k*tau/3+6.1*pi*i/40),2.73-.76*i/40,2.51-.68*i/40) for i in range(41)]
        silk(pts,[flax,snow,silver][k],1,shine,True)
    tip=braid(1,0)-V((3.16,0,0))
    for j in range(3):
        silk([(*tip,1.68,1.4),(*tip+V((-2-j,1,-7)),2.61,1.55),(*tip+V((-10-2*j,0,-12)),2,1),(*tip+V((-11,1,-18-2*j)),.04,.04)],(flax,snow,silver)[j],3,shine)
    bow(tip+V((0,3,0)),6.4)
    track_swing('BreezeHead',first,braid(0,0),tip)
    # Lily of the valley with bent stems and two hanging bells.
    for i,(x,y,z) in enumerate([(-46,23,294),(-53,23,271),(-36,24,289),(-48,22,281)]):
        sprig(['8B9C4B','ACB969','7E9043','6B8543'][i],(-31,25,268),(x,y,z),3.4,(-1,3,2),'ECDE90')
    for pts in [[(-30,26,264),(-42,25,280),(-52,24,283),(-54,25,279)],[(-34,24,267),(-36,23,277),(-29,25,281),(-27,25,278)]]:
        piping('9BA751',pts,.37,5,6,True)
    for x,y,z,d in [(-31,30,276,2.02),(-39.8,26.5,267,1.86)]:
        piping('738741',[(-31,25,268),(x+3,y-1,z+3),(x,y,z)],.52,4)
        lily((x,y,z),d,-.22)

def bell_cape(stroke,sheet,kit):
    V=Vector
    piping,silk,sprig,bow,lily=kit
    # Box pleats below the collar, a tied waist, and a scalloped lace yoke.
    def gather(t):return blend01((t-.245)/.31)
    def chemise(t,v):
        a=pi*v
        d=8.65+12*blend01(t*4)-3.8*gather(t)+6.3*t**5
        d+=.86*sin(14*a+.43*sin(pi*t))*gather(t)+.4*sin(24*a)*t
        return V((1.16*d*sin(a),4-5*t+d*.87*cos(a),198-70*t+1.31*sin(10*a)*t))
    sheet(chemise,'F2E5DD',18,80)
    for k in range(13):
        a=k*2/13-1
        points=[chemise(t,a+.014*sin(t*4+k)) for t in [i*.07+.19 for i in range(12)]]
        piping('FDF5EA',points,.38,1,5,True)
    for t in (.527,.56):
        piping('D6B775',[chemise(t,i/48) for i in range(-48,49)],.4)
    def ruff(t,v):
        a=pi*v;d=8.82+3.12*t+.75*sin(a*24+t)
        return V((1.06*d*sin(a),4+.91*d*cos(a),200.8-4.7*t-.7*cos(24*a)))
    sheet(ruff,'FFF7E9',4,120)
    piping('F1D5AA',[ruff(0,i/68) for i in range(-68,69)],.165)
    # Mantle opens into a V, held by the amber setting.
    for s in (-1,1):
        def panel(t,v):
            q=(v+1)*.5;a=pi*q
            d=11.6+22.4*math.sin(1.49*t)+2.3*sin(5*a+1.1*t)*t*t
            x=s*(d*1.09*sin(a)+16.6*t*t*(1-q)**4)
            z=197.3-t**1.4*(30.7+10.4*sin(a)**2+9.2*q)+3.35*sin(5*a+1)*t**3
            y=3.8-3*t+(.825*d)*cos(a)+3.65*t*(1-q)**3
            return V((x,y,z))
        first=len(verts)
        sheet(panel,'7F9873' if s==1 else '829778',16,42)
        for t in (.959,1.):
            piping('DBBC7C' if t<1 else 'FFE6AA',[panel(t,i/30) for i in range(-30,31)],.164 if t<1 else .29)
        piping('FCE5A9',[panel(i/24,-1) for i in range(25)],.286)
        def stitch(t,v):
            p=panel(t,v)
            return p+V((s*.19*sin(pi*(v+1)/2),-.23*sin(v*pi/2),.066))
        piping('E6CE91',[stitch(.885+.022*sin(i*.47),i/52-1) for i in range(59)],.171)
        for j in range(10):
            v=-.975+j*.096;t=.885-.019*cos(j*2.51)
            sprig('EFDBA1',stitch(t,v),stitch(t-.142+.038*(j%2),v+.046),.86,(s*.23,.38,.05))
        piping('E6CC8A',[stitch(.08+i*.053,-.95-.02*cos(i*.49)) for i in range(15)],.152)
        for j in range(4):
            t=.36+j*.121
            sprig('FDE5AB',stitch(t,-.958),stitch(t-.074,-.899),.71,(0,.42,.27))
        track_swing('Lumen',first,panel(.02,0),panel(1,0))
    # Pear cut stone, faceted bezel and a pendant skirt.
    def gem(t,v):
        a=pi*v;r=(1.02-.28*cos(pi*t))*sin(pi*t)**.73
        return V((3.86*r*sin(a),18.1+2.91*r*cos(a),199.5-11.3*t))
    sheet(gem,'C27D1B',14,24)
    outline=[gem(i/24,-.5) for i in range(25)]+[gem(i/24,.5) for i in range(23,-1,-1)]
    piping('F0C56B',outline,.59,1,7)
    ball('F5AF27',(0,20.16,192.8),(2.7,1.29,3.22),12)
    ball('FFDB4E',(-.17,21.19,191.6),(1.86,.48,1.4),12)
    ball('FFFDEC',(1.11,21.54,194.5),(.71,.28,1.13),10)
    ball('FFF9E3',(-1.55,21.12,191.75),.4,8)
    for s in [-1,1]:
        silk([(s*1.3,18.1,189,.5,.32),(s*2,22.6,179,2.66,.76),
              (s*4,23.2,168,3.2,1.12),(s*7.5,25.7,153,4.3,1.37),
              (s*12,26.5,141,2.6,1.1),(s*17,26.7,136,.04,.028)],'FFF8EE',3,'FFFAF1')
def bell_clothes(curve,stroke,kit):
    # Sleeves and boots are skinned to the same arm and leg joints as the body.
    V=Vector
    piping,silk,sprig,bow,lily=kit
    skin,inks=library['Skin'];me=skin.data
    bloom=me.color_attributes['Bloom']
    warmth=[v.color[:] for v in bloom.data]
    # House the toe pads inside the leather, leaving the previous sole plane.
    for v in me.vertices:
        x,y,z=v.co/FAE_UNIT
        if z<35:
            ease=blend01((11-z)/9)
            sock=blend01((35-z)/5)
            cx=math.copysign(10,x)
            v.co.x=(cx+(x-cx)*(1-.21*sock-.26*ease))*FAE_UNIT
            v.co.y=(y*(1-.29*ease)-.17*sock)*FAE_UNIT
            v.co.z=(z+4.15*ease)*FAE_UNIT
    # Stockings share the original continuous knee and ankle surface.
    verts.extend(v.co/FAE_UNIT for v in me.vertices)
    for p in me.polygons:
        x,y,z=p.center/FAE_UNIT
        face(p.vertices[:],'F6EDF0' if z<125 and abs(x)<22 else inks[p.material_index])
    def mark(i,mode,s):
        for j in range(i,len(verts)):garments[j]=(mode,s)
    def grid(fn,c,m,n):
        for j in range(m+1):
            for k in range(n):
                i=len(verts);verts.append(fn(j/m,tau*k/n))
                if j:
                    l=i+1 if k<n-1 else i-n+1
                    face((i-n,l-n,l,i),c)
    for s in (-1,1):
        first=len(verts)
        def puff(t,a):
            z=190-80*t
            x=20.8+14.53*t+1.94*sin(t*pi)
            r=6.9+4.5*sin(pi*t)**.86+2.9*blend01((t-.53)/.27)-9.25*blend01((t-.865)/.135)
            r+=1.1*sin(9*a+1.7*t)+.53*cos(15*a-.88*t)
            return V((s*(x+.895*r*sin(a)),.88+r*cos(a),z+.97*sin(8*a)*t))
        grid(puff,'F8EEE5',24,48)
        def cuff(t,a):
            d=5.2+3.1*t*t+.61*sin(13*a-.44*t)
            return V((s*(35.23+d*sin(a)),1+d*cos(a),113-8*t+.94*t*cos(13*a)))
        grid(cuff,'FFFAF0',7,52)
        for t in [0,.39,.975]:
            piping('D4BC8C',[cuff(t,tau*i/64) for i in range(65)],.206,1,4)
        def embroider(t,a):
            return puff(t,a)+V((s*.34*sin(a),.45*cos(a),0))
        for b in (-.07,1.23):
            piping('C7A864',[embroider(.42+i*.018,b+.097*sin(.365*i)) for i in range(30)],.225)
            for i in range(6):
                t=.53+i*.072
                sprig('D7B67B',embroider(t,b+.097*sin(20*(t-.42))),embroider(t-.054,b+(-1)**i*.32),.865,(s*.15,.67,0))
        mark(first,'sleeve',s)
        first=len(verts)
        def boot(x,y,z):return V((s*(10+x),y,z))
        def oval(levels,col):
            rings=[(*boot(x,y,z),w,d) for z,x,y,w,d in levels]
            loft(col,rings,24)
        oval([(-5.3,0,7,7.47,16.5),(-5.35,0,7,8.51,17.4),(-4.55,0,7,8.81,17.7),
              (-2.5,0,7,8.79,17.5),(-1.6,0,7,8.21,17.24)],'765747')
        oval([(-2.6,0,7,8.98,17.8),(-1.84,0,7,9.03,17.85),(-1.34,0,7,8.81,17.66)],'C1A36D')
        oval([(-1.65,0,7,8.75,17.59),(.45,0,7,8.86,17.48),(3.16,0,6.2,8.36,16.72),
              (5.59,0,4,7.68,14.28),(7.4,0,1.08,6.9,10.61),(10.9,0,-1.6,6.61,7.65),
              (16,0,-2.3,6.17,7.46),(24,0,-2.4,6.96,8),(31,0,-2.2,7.75,8.57),(34,0,-1.97,8.3,9.2)],'71825E')
        def shaft(t,a):
            r=7.74+.83*t
            return boot(r*sin(a),-2+1.09*r*cos(a),30+5.5*t+1.88*sin(3*a)*t)
        grid(shaft,'879267',4,32)
        piping('E5CD8E',[shaft(1,tau*i/48) for i in range(49)],.305)
        for e in [-1,1]:
            piping('CAB372',[boot(4.39*e,13,5),boot(4.05*e,5.49,11),boot(4.39*e,4.8,19),boot(4.89*e,5.7,30),boot(5.68*e,5,35)],.31,3)
            for i in range(5):
                z=9.6+i*4
                ball('BA9655',boot(e*3.82,5.48+abs(i-2)*.5,z),.73,7)
                piping('F2DB9C',[boot(3.83*e,5.65+abs(i-2)*.5,z),boot(0,6.5+abs(i-2)*.56,z+2),boot(-3.83*e,5.6+abs(i-1)*.49,z+4)],.434,2)
        bow(boot(0,7.25,30),6.42)
        mark(first,'boot',s)
    mesh=bpy.data.meshes.new('Snowdrop knit and leather')
    mesh.from_pydata(verts,[],faces)
    inks=list(dict.fromkeys(c for c,_ in paints))
    for c in inks:mesh.materials.append(mat(c))
    for p,(code,smooth) in zip(mesh.polygons,paints):
        p.material_index=inks.index(code);p.use_smooth=smooth
    for v in mesh.vertices:v.co*=FAE_UNIT
    attr=mesh.color_attributes.new(name='Bloom',type='FLOAT_COLOR',domain='POINT')
    for j,c in enumerate(warmth):attr.data[j].color=c
    mesh.update();skin.data=mesh;library['Skin']=(skin,inks)
    bpy.data.meshes.remove(me)
    verts.clear();faces.clear();paints.clear()
garments={}

def bell_wing(k,s,sheet,stroke):
    V=Vector
    for upper in (True,False):
        first=len(verts)
        def wing(t,v):
            u=sin(pi*t)**.77
            d=t*(115 if upper else 86)+v*u*(8 if upper else -6)
            a=(64*t+9*sin(pi*t) if upper else -33*t+5*sin(pi*t))
            h=a+v*u*(22.5 if upper else 15.3)
            return V((s*(11+.404*d+4*u*(1-v*v)), -12-d,186+h))
        sheet(wing,'77A9BC' if upper else '689FAE',36,10)
        def vein(points,r):
            stroke('FFFFFD',[(*p,r*(.39 if j in (0,len(points)-1) else 1)) for j,p in enumerate(points)],N=4,steps=1)
        def mid(t):return .205*sin(t*tau+.2)
        for v in [-1,0,1]:
            vein([wing(i/36,v or mid(i/36)) for i in range(37)],.323 if v else .345)
        for i in range(7):
            for edge in [-1,1]:
                t=.043+i*.114+.031*edge
                def branch(q):
                    return wing(t+(.168+.021*cos(3.6*i))*q,mid(t)*(1-q**1.37)+edge*q**1.37)
                vein([branch(j/12) for j in range(13)],.177)
                vein([branch(.59),wing(t+.129,.53*edge),wing(t+.182,.62*edge),wing(t+.21,edge)],.112)
        track_swing('Veil'+k,first,wing(0,0),wing(1,0))
