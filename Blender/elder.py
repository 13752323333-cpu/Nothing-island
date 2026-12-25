"""Parametric bole, flared roots and understory. Python 3 + NumPy.
Run grove.py to bake all LODs and the island surface data. Seed zero retains
the approved original placement, including the local slope of its terrain.
"""
from pathlib import Path
import json, struct, random, math
import numpy as np
from archive_mesh import open_mesh
from math import cos, sin, pi, tau, sqrt, exp, radians

assets=Path(__file__).resolve().parent.parent/'Assets/Resources'
out=assets/'OldElder'
out.mkdir(exist_ok=True)
tree,=[p for p in json.loads((assets/'Isles.json').read_text())['props']
       if p['n']=='Elder' and abs(p['x']+8.01558)<.01 and abs(p['z']-12.31979)<.01]

def build(family=0):
    rng=random.Random(264+family*781)
    U=rng.uniform
    V=lambda *x:np.array(x,dtype=float)
    unit=lambda x:x/max(np.linalg.norm(x),1e-10)
    Z=V(0,0,1)
    def vec(a):return V(cos(a),sin(a),0)
    def blend(a,b,t):return a+(b-a)*t
    def smooth(x):
        t=np.clip(x,0,1)
        return t*t*(3-2*t)
    def path(keys,u):
        k=min(int(u),len(keys)-2)
        a,b,c,d=keys[max(0,k-1)],keys[k],keys[k+1],keys[min(k+2,len(keys)-1)]
        t=u-k
        return b+.5*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)))

    # Intersect the real triangulation (including its linear interpolation) instead of
    # sampling the analytic floor. Even the smallest fallen leaf needs a stable seat.
    east=unit(V(5.05,5.78))
    basis=np.array([[east[0],east[1],0],[east[1],-east[0],0],[0,0,1.]])
    with open_mesh(assets) as fp:
        for _ in range(struct.unpack('<I',fp.read(4))[0]):
            name,n,m=struct.unpack('<16sII',fp.read(24))
            if name.strip(b'\0')==b'Field0':
                p=np.frombuffer(fp.read(n*16),'<f4').reshape(-1,4)[:,[0,2,1]]
                idx=np.frombuffer(fp.read(m*4),'<i4').reshape(-1,3)
                scene=((p-[tree['x'],tree['z'],tree['y']]) @ basis)[idx]
                tri=scene[np.max(abs(scene.mean(1)[:,:2]),axis=1)<7]
                break
            fp.seek(n*16+m*4,1)
    A=tri[:,0];B,C=(tri[:,1:]-A[:,None,:]).transpose(1,0,2)
    inv=1/(B[:,0]*C[:,1]-B[:,1]*C[:,0])
    def floor(p):
        if family:return 0.
        x=p[0]-A[:,0];y=p[1]-A[:,1]
        u=(x*C[:,1]-y*C[:,0])*inv
        v=(y*B[:,0]-x*B[:,1])*inv
        i=np.flatnonzero((u>=-1e-6)&(v>=-1e-6)&(u+v<=1.000001))[0]
        return A[i,2]+u[i]*B[i,2]+v[i]*C[i,2]
    def bed(x,y):
        return V(x,y,floor((x,y)))

    verts=[]; indices=[]; parts=[]; groups={}; quality=[]; weld={}; stamps=[]
    # A colour of zero in the type channel selects longitudinal PBR bark. The
    # remaining materials share the same draw, carrying painted diffuse values.
    WOOD=0; LEAF=1; ROCK=2; CAP=3; STEM=4; VINE=5
    def color(c):
        return np.array(list(bytes.fromhex(c)),float)/255 if isinstance(c,str) else np.array(c)
    def mesh(label,p,ids,kind,tint,uv=None,normals=None,join=False):
        off=len(verts)
        p=np.array(p); ids=np.asarray(ids).reshape(-1,3)
        tris=p[ids]
        e1,e2=(tris[:,1:]-tris[:,:1]).transpose(1,0,2)
        n=np.cross(e1,e2)
        size=np.linalg.norm(n,axis=1)
        if min(size)<1.e-10: raise ValueError(label)
        if normals is None:
            normals=np.zeros_like(p)
            for j in range(3):np.add.at(normals,ids[:,j],n/size[:,None])
        if uv is None: uv=np.zeros((len(p),2))
        if kind==WOOD:
            # Monitor the singular values of UV-to-surface mapping on the actual triangles.
            lens=np.linalg.norm(e1,axis=1)
            F=np.zeros((len(n),2,2))
            F[:,0,0]=lens;F[:,1,0]=(e1*e2).sum(1)/lens;F[:,1,1]=size/lens
            M=np.linalg.solve(F,uv[ids[:,1:]]-uv[ids[:,:1]])
            sv=np.linalg.svd(M,compute_uv=False)
            quality.extend(zip(sv[:,0]/sv[:,1],size*.5,[label]*len(n),sv[:,0],sv[:,1]))
        c=np.broadcast_to(color(tint),(len(p),3)).copy()
        if kind==WOOD:c[:,0]=0
        for i,P in enumerate(p):
            if join:weld.setdefault(tuple(P.round(5)),[]).append(len(verts))
            verts.append([P,normals[i],uv[i],c[i],kind])
        parts.append((label,off,len(p),kind,ids))
        indices.extend(ids+off)
        groups[label]=groups.get(label,0)+len(ids)

    def chart(grid,phase):
        # Least squares integration of orthonormal tangent frames. Fit the real
        # length of each face in both chart axes, including sweep and taper.
        h,w,_=grid.shape
        p=grid.reshape(-1,3)
        j=(np.arange(h-1)[:,None]*w+np.arange(w-1)).flatten()
        ids=np.stack([np.array([j,j+w,j+1]).T,np.array([j+1,j+w,j+w+1]).T],1).reshape(-1,3)
        a,b,c=p[ids].transpose(1,0,2)
        def norm(q):return q/np.maximum(1e-8,np.linalg.norm(q,axis=1)[:,None])
        N=norm(np.cross(b-a,c-a))
        along=norm(np.where((np.arange(len(a))%2==0)[:,None],b-a,c-a))
        across=norm(np.cross(N,along))
        # Align grain to the mean section direction without allowing long sections
        # to outweigh the narrow tips of a fork.
        # U runs left to right. V runs down the bole and out along each root.
        horizontal=norm(np.where((np.arange(len(a))%2==0)[:,None],c-a,c-b))
        u=norm(horizontal+across);v=np.cross(u,N)
        L=np.zeros((len(p),len(p)));rhs=np.zeros((len(p),2))
        for i in range(3):
            left,right=ids[:,i],ids[:,(i+1)%3]
            d=p[right]-p[left]
            weight=np.maximum(.0001,(d*d).sum(1))**(-.78)
            target=np.stack([(d*u).sum(1),(d*v).sum(1)],1)*weight[:,None]
            for x,y,s in [(left,right,-1),(right,left,1)]:
                np.add.at(L,(x,x),weight);np.add.at(L,(x,y),-weight);np.add.at(rhs,x,s*target)
        L[0,0]+=1
        uv=np.linalg.solve(L,rhs)
        # Local / global isometry relaxation. Solve the best small rotation of each
        # triangle, then integrate those rotated frames back to shared chart vertices.
        E=np.stack([b-a,c-a],1)
        T=E @ np.stack([u,v],2)
        W=np.linalg.inv(T) @ np.array([[-1.,1.,0.],[-1.,0.,1.]])
        weight=np.sqrt(abs(np.linalg.det(T)))[:,None,None]
        K=W.transpose(0,2,1)*weight
        A=np.zeros_like(L)
        np.add.at(A,(ids[:,:,None],ids[:,None,:]),K@W)
        A[0,0]+=1
        Ainv=np.linalg.inv(A)
        for _ in range(18):
            J=W@uv[ids]
            x=J[:,0,0]+J[:,1,1];y=J[:,0,1]-J[:,1,0]
            Q=np.stack([x,y,-y,x],1).reshape(-1,2,2)/np.maximum(1e-8,np.hypot(x,y))[:,None,None]
            rhs.fill(0)
            np.add.at(rhs,ids,K@Q)
            uv=Ainv@rhs
        return p,ids,uv-uv[w//2]+phase
    def barkstrip(label,g,phase):
        p,ids,uv=chart(np.asarray(g),phase)
        if label=="limbs":ids=ids[:,::-1]
        mesh(label,p,ids,WOOD,[1,1,1],uv,join=True)

    # Asymmetric sectors. Flutes grow continuously into the root fans.
    angles=np.radians([6,65,128,186,236,300])
    widths=[.50,.49,.46,.52,.40,.43]
    lengths=[3.95,4.07,3.52,3.63,3.02,3.25]
    bends=[[.04,-.08,.08,.47,.43,.16,.21],[-.07,-.17,.02,.28,.21,-.13,-.21],
           [.03,.12,.09,-.08,-.25,-.24,-.05],[.0,-.21,-.30,-.23,.01,.31,.36],
           [.04,.18,.11,-.07,-.23,-.14,.1],[-.03,-.13,-.02,.21,.23,-.03,-.22]]
    heights=[.57,.67,.52,.64,.50,.55]
    count=[6,5,7,6,6,5,7,6,5][family]
    curl,twist,height=0,0,1
    burial=[.66,.60,.54,.62,.68,.61]
    if family:
        # Separate streams keep changes to vines and stones out of the root generator.
        profile=random.Random(43+family*59)
        sample=profile.uniform
        angles=np.array([tau*i/count+sample(-.083,.083) for i in range(count)])
        widths=[sample(.385,.495)*sqrt(6/count) for _ in angles]
        lengths=[sample(3.18,4.26) for _ in angles]
        heights=[sample(.465,.73) for _ in angles]
        burial=[sample(.525,.722) for _ in angles]
        bends=[]
        for i in range(count):
            wave=sample(.13,.29);phase=sample(0,tau)
            bends.append([wave*sin(.99*j+phase)*min(.28+j*.32,1) for j in range(7)])
        curl=sample(-.23,.24)
        twist=sample(-.076,.06)
        height=sample(.89,1.10)
    def centre(h):
        return V(-.27*sin(h*.96)+.058*h+.052*sin(h*1.86),.15*sin(h*.72)+.05*sin(h*1.7)+curl*sin((h-2.66)*.97),h)
    def girth(h):
        return 1.075-.055*h+.065*sin(h*1.19+1)+.03*sin(2.7*h)
    def outer(a,h):
        a+=.081*h+.092*sin(.92*h)+twist*(h-2.66)
        r=girth(h)*(1+.071*cos(5*a-.64*h)+.028*sin(11*a-1.06*h)+.033*sin(3*a+.3*h))
        return centre(h)+r*vec(a)
    def axis(i,t):
        a=angles[i]; F=vec(a);R=vec(a+pi/2)
        return F*blend(1.58,lengths[i],t)+R*path(np.array(bends[i]),6*t)
    def fan(i,t):
        c=axis(i,t);f=unit(axis(i,min(t+.032,1))-axis(i,max(t-.032,0)))
        side=np.cross(Z,f)
        w=widths[i]*(1-.772*t)*(1+.09*sin(t*12))
        h=heights[i]*(1-.91*t)**1.42*(1+.13*sin(t*13+i))
        return c,side,w,h
    def root(i,t,s):
        c,side,w,h=fan(i,t)
        p=c+side*w*sin(s*1.48)
        cap=cos(s*1.48)
        p[2]=floor(p)+h*cap-.108*(1-cap)-.247*smooth((t-burial[i])/.28)
        return p
    def sector(i,s):
        a=angles[i]; prev=angles[i-1]-(tau if i==0 else 0)
        nxt=angles[(i+1)%count]+(tau if i==count-1 else 0)
        return a+s*(nxt-a if s>=0 else a-prev)/2
    def bridge(i,s):
        a=sector(i,s);p=outer(a,2.66)
        # All neighbouring sectors share the exact same valley vertex.
        q=vec(a+.145)*(1.04+.121*cos(pi*s)+.038*sin(5*a))+V(-.08,.13,1.6+.14*cos(pi*s))
        g=vec(a+.032)*(1.11+.21*cos(pi*s))+V(-.027,.07,0)
        g[2]=floor(g)+.45+.583*cos(s*pi*.96)
        c=root(i,0,s)
        return np.array([outer(a,3.12),p,q,g,c,root(i,.075,s)])
    sectors=[]; offsetUV={}
    for i in range(count):
        samples=np.linspace(-1,1,9)
        lines=[]
        for s in samples:
            a=sector(i,s)
            trunk=[outer(a,h) for h in [13.55,12.65,11.71,10.63,9.6,8.74,7.87,7.11,6.45,5.92,5.44,5,4.55,4.13,3.76,3.43,3.12]]
            keys=bridge(i,s)
            shared=keys.copy()
            shared[4]=keys[3]+(keys[3]-keys[2])*.24
            for t in [1,1.27,1.55,1.8,2,2.33,2.67,3,3.4,3.73]:
                v=path(keys,t)
                if t<=3:
                    v=blend(v,path(shared,t),smooth((abs(s)-.74)/.26))
                trunk.append(v)
            trunk.extend(root(i,t,s) for t in np.linspace(0,1,18))
            lines.append(trunk)
        grid=np.array(lines).transpose(1,0,2)
        sectors.append((grid,len(verts)))
        barkstrip('bole and roots',grid,V(i*.893,.57*i))
        assert max(p[2]-floor(p) for p in grid[-1])<0
        # Lateral forks taper below the sampled ground, with an occasional smaller spur.
        for j in range(2 if (i+family)%count in [0,count-1] and count<7 else 1):
            t0=[.29,.44,.36,.43,.37,.34,.327][(i+family)%7]+.23*j
            sign=(1 if i%2==0 else -1)*(-1 if j else 1)
            c,side,w,h=fan(i,t0)
            F=vec(angles[i]);R=side*sign
            l=U(.78,1.16)*(1-.28*j)
            if i==2:l*=.68
            def branch(t):
                return c+R*(.28*w+l*(t*(.94 if i==1 else .68)+.108*sin(t*5.91)))+F*(l*((.85 if i==1 else 1.22)*t+.044*sin(t*10)))
            grid=[]
            for t in np.linspace(0,1,11):
                z=branch(t);off=np.cross(Z,unit(branch(t+.02)-branch(t-.02)))
                r=w*.65*(1-.84*t)
                row=[]
                for s in np.linspace(-1,1,7):
                    p=z+off*r*sin(s*1.52)
                    p[2]=floor(p)+(h*.66*(1-t)**1.23+.028)*cos(s*1.52)-.07*s*s-.218*smooth((t-.59)/.33)
                    row.append(p)
                grid.append(row)
            barkstrip('forks',grid,V(i,j))
            assert all(p[2]<floor(p) for p in grid[-1])


    # Offset bark charts bridge the six UV cuts over the full visible bole. Each
    # shared edge samples the identical second UV on both sides, with a soft band.
    for i,(g,start) in enumerate(sectors):
        right,other=sectors[(i+1)%count]
        rows=25
        assert np.allclose(g[:rows,-1],right[:rows,0])
        overlap=np.concatenate((g[:rows,4:8],right[:rows,:5]),axis=1)
        _,_,uv=chart(overlap,V(.253*i,.481*i+.17))
        for row in range(rows):
            for x in range(5):
                weight=smooth((x-1)/3)*smooth((rows-row)/2)
                for k,j in [(start+row*9+x+4,x),(other+row*9+4-x,8-x)]:
                    verts[k][3][0]=weight
                    offsetUV[k]=uv[row*9+j]

    def tube(label,pts,rad,k,kind,tint):
        pts=np.asarray(pts);rows=[]
        axis=V(1,0,0)
        for i,(p,r) in enumerate(zip(pts,rad)):
            direction=unit(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)])
            b=unit(np.cross(direction,axis));axis=unit(np.cross(b,direction))
            rows.append([p+r*(axis*cos(tau*j/k)+b*sin(tau*j/k)) for j in range(k+1)])
        if kind==WOOD:
            barkstrip(label,rows,V(U(0,2),U(0,2)))
        else:
            ids=[]
            for i in range(len(pts)-1):
                for j in range(k):
                    t=i*(k+1)+j
                    ids.extend([(t,t+1,t+k+1),(t+1,t+k+2,t+k+1)])
            mesh(label,np.vstack(rows),ids,kind,tint,join=True)

    def foliage_card(anchor,shoot,side,tile,brightness):
        tip=anchor+shoot
        points=[anchor-side,anchor+side,tip+side,tip-side]
        x=tile%2;y=tile//2
        uv=np.array([(x,y+1),(x+1,y+1),(x+1,y),(x,y)],float)*.5+[2,0]
        tone=color(['388155','43875D','428754','67954E'][tile])*brightness
        mesh('sprig',points,[(0,1,2),(0,2,3)],LEAF,
             [tone*.71,tone*.69,tone*1.23,tone*1.12],uv=uv)
    def lobe(label,mid,scale,tint,k=7,n=3,kind=LEAF):
        pts=[mid-Z*scale[2]];normals=[-Z];idx=[];cm=[color(tint)*.56]
        off=U(0,tau)
        for i in range(n):
            lat=pi*((i+1)/(n+1)-.5)
            for j in range(k):
                ang=tau*j/k+off+i*.23
                normal=vec(ang)*cos(lat)+Z*sin(lat)
                pts.append(mid+scale*normal*U(.85,1.14))
                normals.append(unit(normal/scale))
                cm.append(color(tint)*(.93+.34*sin(lat)+U(-.1,.1)))
                t=i*k+j+1;tn=i*k+(j+1)%k+1
                if not i:idx.append((0,tn,t))
                else:idx.extend([(t-k,tn-k,t),(tn-k,tn,t)])
                if i==n-1:idx.append((t,tn,n*k+1))
        pts.append(mid+Z*scale[2]);normals.append(Z);cm.append(color(tint)*1.35)
        mesh(label,pts,idx,kind,cm,normals=normals)
        if label=='crown':
            # A few silhouettes growing from the lobe itself. Use the actual
            # surface vertices, including their asymmetry, to bury the roots.
            for h in range(3):
                j=1+((h+1)%3+1)*k+int(h*k/3)
                radial=unit(pts[j]-mid)
                start=pts[j]-radial*.35
                shoot=unit(radial+Z*(.29+.23*cos(off+h))+.36*vec(off+2*h))
                flank=unit(np.cross(shoot,unit(Z*.64+vec(off+1.75*h))))
                foliage_card(start,shoot*(1.14+.16*sin(off*3+h)),flank*.59,(h+int(off*5))%4,1.12)
    def leaf(label,p,q,w,c,side,arch=.02,fold=.015):
        m=(p+q)*.5+Z*arch
        if label in ['vines','litter']:
            a=unit(side)*w
            l=p+(q-p)*.30+Z*arch
            r=p+(q-p)*.62+Z*arch*.7
            tint=color(c)
            pts=[p,l-a,r-a*.84,m+Z*fold,r+a*.84,l+a,q]
            mesh(label,pts,[(0,1,3),(1,2,3),(3,2,6),(3,6,4),(3,4,5),(3,5,0)],LEAF,
                 [tint*.56,tint*.76,tint*.94,tint*1.17,tint*.88,tint*.71,tint*1.21])
            return
        side=unit(side)*w
        tint=color(c)
        pts=[p,m-side,m+Z*fold,m+side,q]
        mesh(label,pts,[(0,1,2),(2,1,4),(2,4,3),(0,2,3)],LEAF,
             [tint*.55,tint*.89,tint*1.15,tint*.95,tint*1.28])
    for i in range(8 if count==7 else 9):
        a=i*2.399+1.48+family*.47;d=vec(a);off=vec(a+pi/2)
        z=5.67+.57*i+(U(-.43,.4) if family else 0)
        c=centre(z)
        reach=U(3.32,4.88)*(1+.13*sin(family*1.79))
        keys=np.array([c,c+d*.89+Z*.69,c+d*1.78+off*.4+Z*1.09,
                       c+d*(reach-.78)+off*.33+Z*1.61,c+d*reach+Z*2.57])
        tube('limbs',[path(keys,k/2) for k in range(9)],
             [.55,.55,.46,.40,.33,.26,.20,.145,.09],8,WOOD,None)
        for j in range(4):
            loc=keys[-1]+off*U(-1.06,1.06)+d*U(-1.1,.3)+Z*(j*.55-.45)
            lobe('crown',loc,V(U(1.61,2.68),U(1.52,2.69),U(.83,1.35)),
                 ['104C48','145E4D','237652','44895A'][j],8,4)
        for j in range(6):
            pos=keys[-1]+off*U(-1,1)-Z*.63+d*U(.25,1.35)
            end=pos+d*U(.61,1.22)-Z*U(.51,1.06)+off*U(-.7,.7)
            # Replace the four large opaque facets by two boughs at different
            # angles. Keep the same four triangles and the same random stream.
            for k in range(2):
                direction=unit(d*.76+off*((j-2.5)*.49)+Z*(.22*sin(2*j+i)-.34))
                attachPoint=pos+direction*(.5+.13*(j%3))+Z*(.68*k-.23)
                shoot=(end-pos)*(.68 if k==0 else .39)+direction*(.91+.23*k)
                shoot+=Z*(.41*k+.11)+off*((k-.5)*.61)
                sprigSide=unit(np.cross(shoot,Z if not k else unit(Z*.45+d)))
                sprigSide*=min(.98,.47*np.linalg.norm(shoot))
                foliage_card(attachPoint,shoot,sprigSide,(j+2*k+i+family)%4,1.)
    lobe('crown',centre(13.4),V(2.92,2.67,1.6),'45865A',9,4)

    # Pendant stems dip away from the trunk. Foliage has a folded ridge and a warm tip.
    for i,(a,start,end,n) in enumerate([(2.4,6.82,1.32,16),(2.03,5.52,2.68,10),
            (.67,6.97,1.92,15),(.36,5.28,2.81,10),(4.31,6.39,1.54,13),(5.54,7.63,2.08,14)]):
        if family:
            a+=U(-.6,.6)+family*.66;end+=U(-.36,.91);start+=U(-.26,.34)
        def tendril(t):
            z=blend(start,end,t)
            ang=a+.14*sin(t*5+2*i)
            p=centre(z)+vec(ang)*(girth(z)+.38+.22*sin(t*5+i)+.19*sin(t*9-i))
            p+=vec(ang+pi/2)*(.094*sin(10*t+i))
            return blend(centre(z),p,smooth(t*6))
        tube('vines',[tendril(k/n) for k in range(n+1)],np.linspace(.029,.007,n+1),5,VINE,'395F40')
        for j in range(2,n+1):
            p=tendril(j/n)
            d=vec(a+(-1)**j*1.13+.45*sin(3*j))
            size=U(.19,.36)*(1-.32*j/n)
            leaf('vines',p,p+(d-Z*.81)*size,.36*size,rng.choice(['53A84D','499445','88AD49','247749']),
                 vec(a+1.57)+Z*.94,.026,.035)

    # Terrain clusters. Stamps are baked only for this tree and stored with its mesh.
    def stamp(p,size,opacity):
        stamps.append((p[0],p[1],size,opacity))
    def fern(x,y,length,n):
        p=bed(x,y)-Z*.037
        stamp(p,.36*length,.72)
        for i in range(n):
            a=i*2.4+y
            d=vec(a);side=vec(a+pi/2)
            l=length*U(.72,1.14)
            angle=i/n
            def mid(t):
                return p+l*(d*(t*(.92-.54*angle))+Z*((1.23+.41*angle)*t-.91*t*t)+side*(.106*t*t))
            c=color(rng.choice(['239C69','329A57','498D43','25825D','538F35']))
            pts=[];idx=[];colors=[]
            for j in range(6):
                t=j/5
                pos=mid(t)
                w=l*(.011-.006*t)
                pts.extend([pos+side*w,pos-side*w]);colors.extend([c*(.64+.73*t)]*2)
                if j:idx.extend([(2*j-2,2*j-1,2*j),(2*j-1,2*j+1,2*j)])
            mesh('ferns',pts,idx,LEAF,colors)
            for j in range(5):
                t=.16+.155*j
                r=(.17-.102*t)*sin(pi*t)**.54
                for sign in [-1,1]:
                    center=mid(t)
                    tip=mid(t+.16)+l*r*sign*side+Z*l*.042
                    along=unit(mid(t+.05)-center)
                    m=blend(center,tip,.39)
                    w=l*(.055-.023*t)
                    petal=c*(.69+.55*t)*U(.88,1.15)
                    mesh('ferns',[center,m-along*w,tip,m+along*w],[(0,1,2),(0,2,3)],LEAF,
                         [petal*.63,petal*.92,petal*1.42,petal])
            leaf('ferns',mid(.88),mid(1.12),l*.036,c*1.24,side,.018,.012)
    for f in [(-1.47,.67,1.05,8),(-2.19,1.69,.94,7),(-.31,1.41,1.02,8),
              (1.58,1.12,1.22,9),(2.57,.91,.82,6),(1.88,2.45,.55,6),
              (-.85,-1.43,.9,6),(1.16,-1.28,.78,6),(-1.17,2.21,.46,5),(.74,1.47,.67,5),(-2.33,.2,.83,6)]:
        if not family:fern(*f)
        else:
            d=vec(U(-.28,.28)+math.atan2(f[1],f[0])+family*.44)*U(1.57,2.71)
            fern(*d[:2],f[2]*U(.81,1.17),max(4,f[3]-rng.randrange(1,3)))
    def mushroom(p,h,g):
        d=vec(U(0,tau))*.12*h
        stamp(p,h*.46,.91)
        stamp(p+V(-.24,.05,0)*h,h*.61,.56)
        tube('mushrooms',[p-Z*.046,p+Z*h*.43+d*.3,p+Z*h*.79+d],[.093*h,.068*h,.05*h],6,STEM,'F4E3C1')
        c=color(['EF903C','E76F27','F4AC4B'][g%3])
        tone=color('FFEB99');pts=[];idx=[];cm=[];k=8
        for j,(w,t,clr) in enumerate([(.083,.656,tone*.69),(.43,.688,tone),(.427,.79,c*.925),(.28,.97,c*1.07)]):
            for b in range(k):
                a=tau*b/k
                q=vec(a)*w*h
                pts.append(p+d+Z*(h*t+q[0]*.15+.009*sin(3*a))+q);cm.append(clr)
                m=j*k+b;n=j*k+(b+1)%k
                if j:idx.extend([(m-k,n-k,m),(n-k,n,m)])
                if j==3:idx.append((m,n,4*k))
        pts.append(p+d+Z*(h*1.05));cm.append(c*1.19)
        mesh('mushrooms',pts,idx,CAP,cm)
    for x,y,l in [(-.26,1.89,.471),(.63,2.67,.278),(2.28,1.17,.45),(-1.52,-.64,.38)]:
        if family:
            angle=math.atan2(y,x)+family*.86+U(-.32,.32)
            x,y=(vec(angle)*U(1.72,2.69))[:2]
            l*=U(.78,1.23)
        for i,(dx,dy,s) in enumerate([(0,0,1),(-.49,.27,.58),(.45,.26,.4)]):
            mushroom(bed(x+dx*l,y+dy*l),s*l,i)
    for x,y,r in [(-1.72,1.24,.32),(1.85,1.46,.36),(-.98,2.16,.23),(-2.72,.54,.34),
                  (2.11,2.17,.22),(-1.2,-1.47,.35),(2.29,-.81,.28)]:
        if family:x,y=(vec(math.atan2(y,x)+family*1.27)*U(1.65,2.86))[:2]
        for i in range(5):
            p=bed(x+U(-.52,.52),y+U(-.36,.36))
            size=r*U(.31,1.1)
            lobe('pebbles',p,V(1,.76,U(.43,.9))*size,rng.choice(['446262','526365','676461','395151']),6,2,ROCK)
            stamp(p,size*1.53,.93)
    for i in range(58):
        a=U(0,tau);d=vec(a);r=U(1.55,3.45)
        p=bed(*(r*d)[:2])+Z*.016
        f=vec(U(0,tau));l=U(.107,.32)
        q=p+f*l;q[2]=floor(q)+.018
        leaf('litter',p,q,l*.223,rng.choice(['CC7E33','D28E39','85A43B','85722F','CAAB4E','778B43']),np.cross(Z,f),.012,.019)
        stamp((p+q)/2,l*.42,.44)

    assert len(indices)<15000

    # Build a soft contact field. The mask uses X/Z world offsets, +/- 5 metres.
    # Sampling the flares themselves keeps the dark margin on the curved forks.
    if family:basis=np.diag([1.,-1.,1.])
    N=256
    pixels=np.zeros((N,N))
    def occlude(x,y,r,o):
        x,y=(V(x,y)@basis[:2,:2]*.1+.5)*N-.5
        k=max(1.,r*N/10)
        a,b=max(0,int(x-2*k)),min(N,int(x+2*k)+1)
        c,d=max(0,int(y-2*k)),min(N,int(y+2*k)+1)
        if a>=b or c>=d:return
        t=pixels[c:d,a:b]
        np.maximum(t,o*np.exp(-1.3*((np.arange(a,b)-x)**2+(np.arange(c,d)[:,None]-y)**2)/k**2),out=t)
    occlude(0,0,1.33,.86)
    for i in range(count):
        for t in np.linspace(0,.755,60):
            c,side,w,h=fan(i,t)
            occlude(*c[:2],w*1.6+.09,.82*(1-.39*t)*(1-smooth((t-.57)/.20)))
    for p,_,_,_,kind in verts:
        if kind==WOOD and p[2]<1.54:
            h=p[2]-floor(p)
            if h>-.03:occlude(*p[:2],.126+max(0,h)*.46,(.68-.31*max(0,h))*smooth((h+.03)/.085))
    pixels*=.84
    for stamp_ in stamps:occlude(*stamp_)
    for _ in range(5):
        pixels=(pixels*4+sum(np.roll(pixels,d,axis=a) for d in [-1,1] for a in [0,1]))/8
    # Smooth the UV duplicates on sector boundaries, keeping texture islands separate.
    for links in weld.values():
        n=sum(verts[k][1] for k in links)
        for k in links:verts[k][1]=n
    a=0 if family else radians(tree['r'])
    inverse=np.array([[cos(a),0,sin(a)],[0,1,0],[-sin(a),0,cos(a)]])
    rot=basis[:,[0,2,1]]@inverse
    lengths=V(tree['s'],tree['h'],tree['s'])
    lengths[1]/=height
    quality.sort(reverse=True)
    print('Bark anisotropy p50 / p95 / worst:',np.percentile([q[0] for q in quality],[50,95,100]))
    assert quality[0][0]<2.4,quality[0]
    vertex=np.empty(len(verts),dtype=[('data','<f4',10),('tint','u1',4)])
    for k,(p,normal,uv,c,kind) in enumerate(verts):
        assert np.linalg.norm(normal)>.00001
        vertex['data'][k]=[*((p@rot)/lengths),*unit((normal@rot)*lengths),*uv,*offsetUV.get(k,uv)]
        vertex['tint'][k]=[*np.clip(c*255+.5,0,255).astype('uint8'),kind]
    return vertex,np.array(indices,'<u2'),parts,np.rint(pixels*255).astype('uint8'),count
