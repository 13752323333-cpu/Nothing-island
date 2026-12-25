"""Sculpted player. Local X is lateral, Y forward, Z up. One drawing unit = 6 mm.
Built using the mesh helpers in create.py. Also shared by the standalone turntable.
"""
FAE_UNIT=.006
FAE_PARTS={}
def make_faerie(studio=False):
    U=FAE_UNIT
    V=Vector
    skin='FFF6ED';warm='FADFCB';frost='FFFDF7';silk='FBF7F0';shade='EBE4E8'
    leaf='FFFAE9';gold='EAC789';glint='FFFFFE';iris='312933'
    def finish(n,origin=(0,0,0),parent=None):
        for j,p in enumerate(verts):verts[j]=(V(p)-V(origin))*U
        save(n,V(origin)*U)
        FAE_PARTS[n]=(parent,V(origin)*U)
    def curve(controls,steps=5):
        pts=list(map(tuple,controls))
        for i in range(len(pts)-1):
            a,b,c,d=pts[max(0,i-1)],pts[i],pts[i+1],pts[min(i+2,len(pts)-1)]
            for k in range(steps):
                t=k/steps
                yield tuple(b0+.5*t*((c0-a0)+t*((2*a0-5*b0+4*c0-d0)+t*(3*(b0-c0)+d0-a0))) for a0,b0,c0,d0 in zip(a,b,c,d))
        yield pts[-1]
    def stroke(c,controls,hint=(1,0,0),N=9,steps=4,edge=None):
        # Swept elliptical cross sections. Parallel-transport their frames along the strand.
        P=list(curve(controls,steps));normal=V(hint);start=len(verts)
        for j,knot in enumerate(P):
            p=V(knot[:3]);a=V(P[max(j-1,0)][:3]);b=V(P[min(j+1,len(P)-1)][:3])
            axis=(b-a).normalized()
            normal=(normal-axis*axis.dot(normal)).normalized()
            if normal.length<.00001:normal=axis.orthogonal().normalized()
            side=axis.cross(normal).normalized()
            for k in range(N):
                t=tau*k/N
                verts.append(p+normal*cos(t)*max(.018,knot[3])+side*sin(t)*max(.018,knot[-1]))
                if j:
                    l=start+N*j+k;r=start+N*j+(k+1)%N
                    face((l-N,r-N,r,l),edge if edge and k in [N//4,3*N//4] else c)
        face(tuple(reversed(range(start,start+N))),c)
        face(tuple(range(len(verts)-N,len(verts))),c)
    def thread(c,path,r=.35):
        stroke(c,[tuple(p)+(r*(.19 if i in (0,len(path)-1) else 1),) for i,p in enumerate(path)],N=5,steps=3)
    def ovoid(c,p,r,n=16):ball(c,p,r,n)
    def lathe(c,sections,N=32):
        loft(c,[(0,y,z,rx,ry) for z,y,rx,ry in curve(sections,4)],N)
    if studio:
        make_skin(stroke,lathe,ovoid)
        couture(finish,lathe,thread,ovoid,stroke)
    else:
        # Waist, soft bodice, neck.
        lathe(skin,[(176,2,9,10),(192,3,13,11),(203,4,8.6,9),(214,6,8,9),(229,7,11,12)])
        lathe(silk,[(110,-2,16,15),(119,-2,23,18),(136,-2,21,16),(156,1,15,13),(172,3,18,14),(184,3,21.4,15),(191,3,20,12),(197,3,10,10)])
        finish("Lumen")
        # Each petal is a cambered double-sided shell, with a warm hairline edge.
        def petal(a,top,drop,radius,w,twist,c,low):
            def at(t,v):
                width=(.35*(1-t)+.92*max(0,sin(t*pi))**.76)*w
                ang=a+twist*t
                radial=V((sin(ang),cos(ang),0));side=V((cos(ang),-sin(ang),0))
                r=13.7+(radius-13.7)*(t*.41+.59*t*t)+4.9*sin(t*pi)
                m=V((0,-.5-(5.8+low)*t**2,top-drop*t))
                return m+radial*(r+sin(t*pi)*(2.55-4.1*v*v))+side*(v*width)+V((0,0,1.36*v*v*sin(pi*t)))
            base=len(verts)
            for j in range(13):
                for k in range(7):
                    p=at(j/12,k/3-1);v=len(verts);verts.append(p)
                    if j and k:face((v-8,v-7,v,v-1),"EBDAB8" if k in (1,6) and j>=8 else c)
            for side in [-1,1]:
                thread(gold,[at(t/12,side) for t in range(6,13)],.29)
            if low<2:thread('F8E6BC',[at(t/12,0) for t in range(4,13,2)],.25)
        for row,(count,top,drop,r,w) in enumerate([(14,151,61,46,12.1),(12,155,50,42,11.65),(10,161,39,34,10)]):
            for j in range(count):
                a=(j+.36*row)*tau/count
                petal(a,top,drop+3.8*sin(j*4.18+row)-4.8*cos(a),r-4.4*cos(a),w,.17*sin(a+.8),[leaf,'FFFFF5','FFF7E2',silk][(row+j)%4],2-row)
        petals=[V(p) for p in verts];pf=faces.copy();pc=paints.copy()
        finish('Petals',(0,0,145),'Lumen')
        for x,y,z in petals:
            frontness=max(0,min(1,.48+y*.015))
            fold=max(0,min(1,(155-z)/60))
            verts.append((x*(1+.16*fold),y+19*fold*frontness,z+fold*(14+45*frontness**2)))
        faces.extend(pf);paints.extend(pc)
        finish('Folded',(0,0,145),'Lumen')
    headBase=len(verts)
    # Plump cheeks, narrow chin. Sample between the actual profile rings so
    # the iris, cheek colour and smile stay on the face even in profile.
    sections=[(215,22,2,3),(216.1,20.7,10,8.7),(219,16,17.8,17.1),(224,10.1,25.1,26.5),
              (232,6.8,30.9,32.7),(242,5.1,33.3,34.5),(252,4.6,32.8,34.7),
              (263,3.7,31.5,35.1),(273,1.1,29,32),(282,0,21,25),(288,0,3,5)]
    rings=list(curve(sections,5))
    def front(z,a,relief=0):
        j=next((i for i in range(1,len(rings)) if rings[i][0]>=z),len(rings)-1)
        lo,hi=rings[j-1:j+1]
        t=(z-lo[0])/(hi[0]-lo[0])
        _,y,rx,ry=[l+t*(h-l) for l,h in zip(lo,hi)]
        nose=1.76*math.exp(-((z-235.7)/3.05)**2-(a/.126)**2)
        cheek=.91*math.exp(-((z-232.5)/5.4)**2-((abs(a)-.655)/.3)**2)
        return V(((rx+relief)*sin(a),y+(ry+relief)*cos(a)+nose+cheek,z))
    base=len(verts)
    for j,(z,y,rx,ry) in enumerate(rings):
        for k in range(80):
            a=(k-40)*tau/80;verts.append(front(z,a))
            if j:
                l=base+j*80+k;r=base+j*80+(k+1)%80
                c=skin
                face((l-80,l,r,r-80),c)
    for s in [-1,1]:
        def feature(a,z,depth):
            return front(z,s*a,depth)
        # Radial cheek glaze. The rings share vertices, avoiding layered coplanar decals.
        base=len(verts)
        verts.append(feature(.705,232.05,.22))
        for j,c in enumerate(('FFA5A1','FFACAA','FFB6AE','FFC2B6','FFCFBF','FFDCCB','FFE5D6','FFF0E5')):
            r=(j+1)/8
            for i in range(28):
                t=tau*i/28
                verts.append(feature(.705+.263*r*cos(t),232.05+3.14*r*sin(t)+.38*r*cos(t),.22))
                l=base+1+j*28+i;h=base+1+j*28+(i+1)%28
                face((base,l,h) if j==0 else (l-28,l,h,h-28),c)
        for a,z,r in [(.635,232.56,.54),(.714,232.86,.39),(.774,232.14,.27)]:
            ovoid('FFEBDC',feature(a,z,.49),(r,r,r*.9),8)
        # Dark limbal ring, raised cornea and warm lower iris.
        def cornea(u,v,d=0):
            return feature(.511+.211*u+.012*v,243.2+8.88*v,.44+1.84*(1-u*u-v*v)+d)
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
                c=iris if j==12 else '191725' if j<8 or v>0 else ('302433','3D2935','4C2F39','60373B','78433D','8F503D','A65F40')[band]
                face((base,l,h) if j==1 else (l-40,l,h,h-40),c)
        thread('EDA774',[cornea(.785*sin(t*.14),-.785*cos(t*.14),.16) for t in range(-4,5)],.36)
        thread('392A36',[cornea(cos(t*pi/12),sin(t*pi/12),.24) for t in range(13)],.84)
        thread('392A36',[cornea(.78,.59,.26),feature(.746,248,.71),feature(.818,249.94,.52)],.66)
        thread('AA7F6E',[feature(.307,256.3,.46),feature(.405,258.24,.61),feature(.542,258.64,.53),feature(.708,257,.46)],.62)
        for u,v,r,c in [(-.31,.375,1.91,'FFFFFE'),(.35,-.42,.89,'FFF2D4'),(.14,.58,.59,'FFFFFE')]:
            ovoid(c,cornea(u,v,.13),(r,r,r*1.09),12)
    def smile(t):
        return front(226.78+2.05*t*t,.198*t,.54)
    thread('A55358',[smile(i/5) for i in range(-5,6)],.67)
    thread('FFBAA6',[front(225.76+.47*t*t,.092*t,.36) for t in [-1,-.5,0,.5,1]],.31)
    # Ears have a curled ivory rim and a recessed warm pinna, swept back far beyond the jaw.
    for s in [-1,1]:
        def shell(t,v):
            crest=236.6+3.13*sin(pi*t)-1.61*t
            half=7.44*(1-t)**.69*(1+.57*sin(pi*t))
            return V((s*(27+28*t**.77+4.96*sin(pi*t)+2.68*v*v*(1-t)),-.7-75*t,crest+v*half))
        for j in range(23):
            for k in range(13):
                q=len(verts);verts.append(shell(j/22,k/6-1))
                if k*j:face((q-14,q-13,q,q-1),'E7B89A' if 2<k<10 and 1<j<18 else 'FFF1DA')
        for v in [-1,1]:
            stroke(skin,[tuple(shell(t/10,v))+(2.06*(1-t/10)+.2,) for t in range(11)],N=9,steps=2)
        thread('FFF4DC',[shell(t/10,-.45+.061*t) for t in range(10)],1.09)
        ovoid(skin,(s*29.3,-1.3,232.9),(3.21,6.21,4.91))
    if studio:
        moon_hair(lathe,stroke,thread)
    else:
        # Wind-combed cap, carved locks and thin separated wisps.
        capStart=len(verts)
        lathe('E8E1E2',[(228,-8,15,12),(236,-10,26,19),(246,-9,28,25),(260,-5,31,33),(274,-5,27,39),(287,-5,21,31),(294,-7,12,15),(295,-7,1,2)])
        for s in (-1,1):
            for i in range(11):
                h=250+3.82*i
                w=29-1.13*i
                tip=h-8.67+3.8*sin(i*1.987)
                p=[(s*(w*.43),31-i*1.24,h+5.5,3.4,3.2),
                   (s*(w+1.22),14-i*.8,h+6.2,8.9,7.1),
                   (s*(w+5.9),-10,h-1.41+3*sin(1.9*i),8.3,6.89),
                   (s*(w+1.6),-38-i*.81,h-8.5+3*sin(1.94*i),6.9,5.1),
                   (s*(w-6.88),-51-i*.6,h-9.4+3*cos(2.7*i),3.41,2.81),
                   (s*(w-11),-62-5.21*sin(i*1.97),tip+3.4,.07,.07)]
                stroke([silk,'FCFAFA','F1EFF2','FFFFFA'][i%4],p,N=12,steps=4)
            for i in range(5):
                h=235+3.28*i
                stroke([shade,frost,'F4F2F2'][i%3],[(s*14,-4,h+19,6),(s*22,-18,h+4,5.9),
                    (s*20,-39,h-2,3.61),(s*15,-53-4*sin(i*2.1),h+2,.13)])
            for i in range(4):
                x=(i-1.68)*6
                stroke(frost,[(s*4,1,281,9),(s*(7+x*.37),24,288+1.37*i,7.5),(s*(12+x*.66),38,279+i,5.8),
                              (s*(14+x*.61),42,270,2.7),(s*(15+x*.48),39.7,258.1+i*1.45,.1)],N=12)
            stroke(silk,[(s*17,28,281,5.8),(s*23,25,268,7.2),(s*30,16,255,4.88),(s*31,11,241,.15)])
            for i in range(8):
                start=268+i*2.2
                stroke([glint,'F8F6F7',frost][i%3],[(s*17,30,start+2,1.5),(s*(31-.64*i),14,start+1,4.73),
                    (s*(34-.72*i),-8,start-6,5.3),(s*(30-.74*i),-31,start-16+1.72*sin(i),4.84),
                    (s*24,-47-1.77*i,start-19,2.39),(s*16,-57-6.9*sin(i*2),start-16+5*cos(i*1.72),.11)],N=11)
            for i in range(3):
                h=269+i*5
                thread(frost,[(s*3,26,h+7),(s*12,39,h+11),(s*17,44.9,h+7),(s*21,47,h-3),(s*22,44,h-7)],.48)
        for j in range(6):
            stroke(glint,[((j-2)*3,19,287,2),((j-2)*4,4,295+j,2.73),((j-2)*5,-21,292+j,2.6),
                          ((j-2)*4,-41-j*4,291+2*sin(j),1.8),((j-2)*5,-54-j*3.6,293+7*sin(j*1.84),.05)])
        # Taper the back of the crown into a rounded silhouette with wind-lifted ends.
        for j in range(capStart,len(verts)):
            x,y,z=verts[j]
            b=min(1,max(0,-y/63))
            r=(z-263)/34
            verts[j]=(x*(1-.071*b),y+b*(14.84*r*r+1.79*cos(z*.46)),z-5.65*b*b+3.5*math.sin(.062*y+.065*z)*b)
        for s in (-1,1):
            for j in range(8):
                h=247+j*5.19
                x=36-.38*j
                stroke([frost,'F2EEF0','FFFAF4',glint][j%4],[(s*(x-12),23,h+4,1.5,2.13),
                    (s*(x-.81),11,h+3,3.15,4.97),(s*(x+2),-8,h-3+2.56*cos(j),3.43,4.82),
                    (s*(x-1.78),-25,h-10+2.66*sin(j),3.17,3.73),
                    (s*(x-5),-41.8-j,h-13+2.3*cos(j),1.3,1.52),(s*(x-7),-51-5.34*cos(j),h-9+2.14*sin(j),.09,.07)],N=11)
            for j in range(5):
                h=263+6.19*j
                thread(glint,[(s*17,28,h+5),(s*34,8,h+4),(s*38,-10,h-5),(s*33,-32,h-15),(s*27,-55,h-12)],.57)
    for j in range(headBase,len(verts)):
        x,y,z=verts[j];verts[j]=(x,y,z-6.4)
    finish('BreezeHead',(0,5,215),'Lumen')
    # Articulation is split at natural pivots so the same meshes work in Blender and Unity.
    for s,k in [(-1,'L'),(1,'R')]:
        if studio:
            for n,p,parent in [('Sleeve',(21*s,1,188),'Lumen'),('Elbow',(28.82*s,0,148),'Sleeve'+k),
                               ('Palm',(34.84*s,1,107),'Elbow'+k),('Step',(10*s,-2,119),'Lumen'),
                               ('Calf',(10*s,1,64),'Step'+k),('Bare',(10*s,-2,7),'Calf'+k)]:
                FAE_PARTS[n+k]=(parent,V(p)*U)
        else:
            def arm(c,p):stroke(c,[(x*s,y,z,r,t) for x,y,z,r,t in p],N=16,steps=4)
            arm(skin,[(18,1,195,2,2),(20,1,192,6.4,7.5),(21,1,186,7.6,8.54),(22,0,174,6.89,7.52),
                      (23,-1,156,5.3,6.35),(23,0,148,5.5,5.84),(23,0,145,3.2,3.5)])
            finish('Sleeve'+k,(s*20,1,188),'Lumen')
            arm(skin,[(23,0,153,2.3,2.75),(23,0,149,5.63,6.2),(23,0,139,6.97,6.8),(24,.5,127,5.81,5.36),
                      (24,1,113,4.36,4.13),(24,1,109,3.49,3.84),(24,1,107,1.81,2.63)])
            finish('Elbow'+k,(s*23,0,149),'Sleeve'+k)
            arm(skin,[(24,1,112,3.65,3.75),(24,1,108,3.34,3.95),(24,2.2,101,2.96,5.4),(24,2.5,96,2.51,4.92)])
            for digit in range(4):
                y=6.5-digit*2.62
                z=85.23+[.91,0,1.5,4.91][digit]
                stroke(skin,[(24*s,y,99,1.5),(24*s,y,95,1.21),(23.47*s,y+(1.5-digit)*.94,z+2,1.01),
                             (22.8*s,y+(1.5-digit)*1.29,z,.27)],N=8)
            stroke(skin,[(24*s,5.11,104,1.92),(23.2*s,8.3,100,1.77),(22.8*s,11.4,96,1.29),(22*s,12.7,94,.31)])
            finish('Palm'+k,(s*24,1,110),'Elbow'+k)
            legX=s*10
            def leg(p):stroke(skin,[(legX,y,z,r,t) for y,z,r,t in p],N=20)
            leg([(-2,131,3,4),(-2,122,12.1,14.16),(-2,105,12.07,13.5),(-.4,86,10.49,11.5),(.78,71,8.15,8.44),(1,65,8.11,8.7),(1,60,3,4)])
            finish('Step'+k,(legX,-2,119),'Lumen')
            leg([(1,72,4,4),(1,66,8.28,8.55),(-.3,57,8.06,8.58),(-2.18,48,8.48,9.31),(-2.8,39,7.24,8.3),(-2,24,5.13,5.7),(-2,12,5.05,5.47),(-2,8,3.42,4.45)])
            finish('Calf'+k,(legX,1,66),'Step'+k)
            stroke(skin,[(legX,-9,5.36,2.2,3.3),(legX,-6,6.32,6.17,6.19),(legX,-.51,7.83,6.4,7.87),
                         (legX,7,5.65,6.16,4.84),(legX,14,4.43,7.84,4.3),(legX,20,3.22,7.31,3.16),(legX,24,3,3.79,2.72)],N=20)
            for i in range(5):ovoid(skin,(legX+s*(2.69*i-5),23.1-.94*i,2.59),(1.97-.16*i,5.67-.49*i,2.1-.16*i),10)
            finish('Bare'+k,(legX,-2,12),'Calf'+k)
        # Curves trace independent upper and lower leaf outlines from the profile.
        for upper in [True,False]:
            def section(t,v):
                u=1-t
                if upper:
                    length=194
                    a=3*u*u*t*26+3*u*t*t*78+t**3*45
                    b=3*u*u*t*(-32)+3*u*t*t*7+t**3*45+17*math.sin(2*pi*t)*t+4.5*sin(t*3*pi)*t
                else:
                    length=177
                    a=3*u*u*t*(-10)+3*u*t*t*9-t**3*65
                    b=3*u*u*t*(-69)+3*u*t*t*(-63)-t**3*65+11.5*math.sin(t*3*pi)*t
                h=a*(1-v)+b*v
                x=11+sin(t*pi)*(v*(1-v)*19+7)+t*(8 if upper else 1)
                return V((s*x,-12-length*t,186+h))
            for j in range(32):
                for l in range(11):
                    q=len(verts);verts.append(section(j/31,l/10))
                    if j and l:face((q-12,q-11,q,q-1),'77A9BC' if upper else '689FAE')
            def vein(p,r):
                stroke('FFFFFD',[tuple(v)+(r*(.49 if j in [0,len(p)-1] else 1),) for j,v in enumerate(p)],N=6,steps=2)
            for v in [0,1]:vein([section(j/17,v) for j in range(18)],.596)
            vein([section(j/18,.48+.071*sin(pi*j/18)) for j in range(19)],.564)
            for j in range(1,7):
                t=j*.123-.033
                for v in [0,1]:
                    stop=min(.996,t+.145+.08*sin(4.7*j+v))
                    start=.48+.071*sin(t*pi)
                    def armature(u):
                        return section(t+(stop-t)*(u+.09*sin(pi*u)),start+(v-start)*u**1.17)
                    vein([armature(i/5) for i in range(6)],.322)
                    if j in (1,2,3,4,5):
                        vein([armature(.54),section(stop-.01,.24 if v==0 else .77),section(min(.99,stop+.061),v)],.249)
        finish('Veil'+k,(s*11,-12,186),'Lumen')
make_faerie(globals().get('PETAL_STUDIO',False))
