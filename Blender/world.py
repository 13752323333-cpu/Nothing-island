# x, height, z, walkable radius, grove, meadow, light locations
spec=[
 (0,0,0,25,'Elder','147464',[(1.46,-6),(-5,4),(3,17)]),
 (-47,5,39,18,'Elder','22777B',[(2,-9),(-7,2),(5,8)]),
 (9,9,73,22,'Maple','D4BA65',[(1,-13),(7,2),(-6,11)]),
 (52,2,29,18,'Cherry','87BD92',[(-9,-4),(6,-6),(4,10)]),
 (38,12,-31,16,'Laurel','85C88A',[(-7,6),(-5,-6),(5,-1)]),
 (-36,7,-43,19,'Maple','D2BD6B',[(8,6),(1,-6),(-7,5)])]
scale=math.sqrt(10)
spec=[(x*scale,y,z*scale,r*scale,n,c,[(u*scale,v*scale) for u,v in drops]) for x,y,z,r,n,c,drops in spec]
props=[];islands=[];seeds=[]
def basin(x,z):
    return max(0,min(1,(1.23-math.hypot(x/7.55,(z+13)/9.2))/.47))
def ground(x,z,r):
    h=.56*cos(x*.21+z*.09)+.43*sin(z*.32-x*.13)+.8*sin(.15*x)*sin(.19*z)-1.24*(math.hypot(x,z)/r)**7
    h+=.98*sin(x*.076)*cos(z*.127)+.76*sin(.081*z-.056*x)
    if i==0:
        d=math.hypot(x/7.55,(z+13)/9.2)
        w=max(0,min(1,(1.28-d)/.56))
        h=h*(1-w)+(-1.34+.142*cos(x*.51)+.1*sin(z))*w
        if abs(x)>4:
            rim=min(1,(abs(x)-4)/1.91)*max(0,min(1,(3.55-abs(z+13))/1.95))*max(0,min(1,(10.9-abs(x))/3))
            h=h*(1-rim)+(.44+.096*sin(x))*rim
    return h
def prop(n,x,y,z,s=1,r=0,h=None):
    props.append(dict(n=n,x=x,y=y,z=z,s=s,r=r,h=h if h else s))
def mix(a,b,t):
    t=max(0,min(1,t))
    return ''.join('%02X'%(round((i*(1-t)+j*t)/5)*5) for i,j in zip(rgb(a),rgb(b)))
def path(x,z):return abs(x-1.47*sin(z*.32))
U=random.uniform
for i,(X,Y,Z,R,grove,grass,drops) in enumerate(spec):
    islands.append(dict(x=X,y=Y,z=Z,s=R))
    for x,z in drops:
        f=ground(x,z,R)
        if i==0 and basin(x,z)>0:f=max(f,-.69)
        seeds.append(dict(x=X+x,y=Y+f+1.06,z=Z+z))
    def place(n,x,z,s=1,r=0,h=None,add=0):
        prop(n,x+X,Y+ground(x,z,R)+add,z+Z,s,r,h)
    if i==0:
        for model in ['RootSpan','Pool','Cascade','Banks','Pads']:prop(model,0,0,-13)
        place('Mill',-16,18,1.19,-12)
        prop('Sails',-15.39,ground(-16,18,R)+7.84,15.13,1.19,-12)
    elif i==2:place('Halo',0,1,1.64)
    elif i==4:place('Mill',3,4,.77);place('Sails',3,2.1,.77,add=5.075+ground(3,4,R)-ground(3,2.1,R))
    else:place('Chimes',0,2,1.37)
    trees=[(-11,-6,1.18),(9,-2,1.64),(13,4,.89),(9,13,.88),(-17,7,1.15),(-6,16,.93),(-14,-13,.8),(14,-13,1.12),(5,-18,.53)] if i==0 else [(-8,-3,1.26),(8,4,1.39),(-8,7,.77),(8,-7,.72)]
    if i==0:
        trees=[(-6,-13,1.36),(6,-10,1.24),(-6,-4,1.08),(7,-1,1.42),(-13,1,1.38),(14,-8,1.24),
               (-15,-12,1.44),(-10,-18,1.22),(10,-18,1.27),(-19,3,1.16),(16,6,1.43),
               (-11,14,1.19),(9,14,1.29),(-5,19,1.53),(1,21,1.22),(16,13,1.38),(-19,-6,1.2)]
    if i==1:trees += [(-12,-8,1.19),(1,13,1.44),(13,-2,1.07),(-3,10,1.2)]
    trees=[(x*1.73,z*1.73,s) for x,z,s in trees if i!=0 or math.hypot(x*1.73,z*1.73+13)>12]
    if i==0:trees+=[(-7.77,-12.54,1.24),(8.85,-11.73,1.28),(-5,1,1.24),(6,3,1.4)]
    flora=random.Random(290+i)
    for j in range(int(R*R*.075)):
        a=flora.random()*tau;rad=R*math.sqrt(flora.random())*.967
        x,z=rad*cos(a),rad*sin(a)
        if path(x,z)<3.1 or (not i and (math.hypot(x,z+13)<12.8 or math.hypot(x+16,z-18)<7)):continue
        if any(math.hypot(x-dx,z-dz)<3.8 for dx,dz in drops):continue
        if any((x-dx)**2+(z-dz)**2 < (7.4 if i<2 else 6)**2 for dx,dz,_ in trees):continue
        trees.append((x,z,flora.uniform(.75,1.56)))
    for x,z,s in trees:
        place(grove,x,z,s,U(0,360))
    for j in range(169):
        a=U(0,tau);rad=R*U(.52,1.01)
        x,z=rad*cos(a),rad*sin(a)
        if path(x,z)>3.4:
            s=U(.22,1.41)
            place('Stone',x,z,s,U(0,360),s*U(.63,1.6),-.22)
    # Concentric triangulated top with pale winding paths and baked contact shadows
    N=241;M=int(R*1.36)
    verts.append((0,0,ground(0,0,R)))
    treegrid={}
    for xx,zz,s in trees:
        for a in range(int(xx//9)-1,int(xx//9)+2):
            for b in range(int(zz//9)-1,int(zz//9)+2):
                treegrid.setdefault((a,b),[]).append((xx,zz,s))
    def paint(x,z):
        shade=.49+.24*sin(.72*x+.51*z)+.17*sin(z*.56)+U(-.06,.06)
        c=mix(grass,'CAE572' if i!=2 else 'FFE28A',shade)
        if path(x,z)<1.17+U(-.15,.15) and abs(z)<R*.87:c=mix('F5DDA1','DEBD72',shade)
        if i<2:
            c=mix(grass,'72BB77',shade*.6)
            if path(x,z)<1.28+.104*cos(x*8+z*3) and abs(z)<R*.87:c=mix('397B6F','8EAF69',shade*.84)
        for xx,zz,s in treegrid.get((int(x//9),int(z//9)),()):
            d=math.hypot(x-xx+s*.78,z-zz+s*.92)/s
            if d<3.3:
                c=mix(c,'0C3B4C' if i<2 else '267D7D',min(.72,(3.3-d)*.61))
        return c
    for j in range(1,M+1):
        for m in range(N):
            a=m*tau/N;d=R*j/M
            x,z=d*cos(a),d*sin(a)
            verts.append((x,z,ground(x,z,R)))
            p=1+(j-1)*N+m;q=1+(j-1)*N+(m+1)%N
            if j==1:face((0,p,q),paint(x,z))
            else:face((p-N,p,q,q-N),paint(x,z))
    save('Field'+str(i),(X,Z,Y));prop('Field'+str(i),X,Y,Z)
    # Tapered stone strata, mint turf and hanging roots
    for j,(scale,dy) in enumerate([(1,0),(1.014,-.57),(.995,-1.55),(.926,-3.6),(.72,-7.6),(.46,-11.6),(.22,-15.4),(.013,-18)]):
        for m in range(N):
            a=m*tau/N;d=R*scale*(1+U(-.067,.067)*min(1,j*.4))
            x,z=R*cos(a),R*sin(a)
            verts.append((d*cos(a),d*sin(a),ground(x,z,R)+dy+U(-.72,.72)*j*.4))
            p=j*N+m;q=j*N+(m+1)%N
            c=['','81B16C','4E9475','899499','697791','556589','485381','454E77'][j]
            if j:face((p,q,q-N,p-N),mix(c,'302F65',U(0,.19)),False)
    save('Rock'+str(i),(X,Z,Y));prop('Rock'+str(i),X,Y,Z)
    for j in range(23):
        a=U(0,tau);d=R*U(.61,.97)
        prop('Basalt',X+d*cos(a),Y-U(7,10),Z+d*sin(a),U(1,2.8),U(0,360),U(5,10))
    # Wind blades and clusters of five-petalled alpine daisies
    for j in range(int(R*R*1.18)):
        a=U(0,tau);d=R*math.sqrt(random.random())
        x,z=d*cos(a),d*sin(a)
        if (not i and basin(x,z)>.01) or (path(x,z)<1.18 and abs(z)<R*.88):continue
        y=ground(x,z,R)-.064
        ht=U(.093,.44)
        for k in range(3):
            q=U(-.124,.124);idx=len(verts)
            verts.extend([(x+q-.043,z+q,y),(x+q+.043,z+q,y),(x+q*2+.072,z+q,y+ht*U(.73,1.14))])
            face((idx,idx+1,idx+2),random.choice([grass,'CAE970','8CC854','86D578','C5DF79']) if i not in (2,5) else random.choice(['FEDA87','D4AE58','F2C461']))
        if random.random()<.22+.135*sin(.61*x+.33*z):
            c=random.choice([cream,white,white,'FFF8D0','FFBD52','FDA29A','FFF78F','E6CBFE'])
            h=y+ht+.094;sz=U(.061,.162)
            idx=len(verts)
            verts.extend([(x-.016,z,y),(x+.016,z,y),(x,z,h)])
            face((idx,idx+1,idx+2),'6ABC59')
            idx=len(verts);verts.append((x,z,h))
            for k in range(10):
                a=tau*k/10;r=sz*(1 if k%2 else .52)
                verts.append((x+r*cos(a),z+r*sin(a),h+r*(.62+.37*sin(a))))
                face((idx,idx+k+1,idx+(k+1)%10+1),c)
    if i<2:
        paints[:]=[({'CAE970':'4CA267','8CC854':'359560','86D578':'30967B','C5DF79':'64B96B',
                   'FFF6D9':'74E6C6','FFFEF3':'76D6D2','FFF8D0':'7CC3C4','E6CBFE':'CEAFF5'}.get(col,col),sm) for col,sm in paints]
    save('Grass'+str(i),(X,Z,Y));prop('Grass'+str(i),X,Y,Z)
    # Separate random stream keeps the legacy seed locations and terrain stable.
    rng=random.Random(i+281)
    for j in range(int(R*R*(.24 if i<2 else .143))):
        a=rng.uniform(0,tau);d=R*rng.uniform(.19,.91)
        x,z=d*cos(a),d*sin(a)
        if path(x,z)<1.58 or (not i and math.hypot(x,z+13)<11.63):continue
        n=['Fern','Mistcap','Sedge','Honeycap','Sedge','Fern','Sedge','Sedge','Sedge','Sedge'][j%10]
        place(n,x,z,rng.uniform(.52,1.39),rng.uniform(0,360))
    if i==0:
        for x,z,n,s in [(-4.4,-12.33,'Honeycap',.37),(1.12,-12.41,'Honeycap',.31),
                         (-5.12,-12.72,'Fern',.76),(5.2,-12.6,'Fern',.67),(-5.64,-14.84,'Honeycap',.79),
                         (6.36,-11.4,'Mistcap',.54),(-4.77,-13.94,'Sedge',.71),(4.85,-13.83,'Sedge',.7)]:
            prop(n,x,deck(x)-.043,z,s)
        for j in range(81):
            x=rng.choice([-1,1])*rng.uniform(5.87,8.1);z=rng.uniform(-19,-7)
            if x>0 and z>-13.34:continue
            prop(rng.choice(['Fern','Sedge','Fern','Sedge','Fern','Honeycap']),x,max(-.37,ground(x,z,R)),z,rng.uniform(.39,.94),rng.random()*360)
    for a in props:
        if 'isle' not in a:a['isle']=i
for j in range(176):
    a=U(0,tau);d=U(34,483);s=U(1.9,5.1)
    top=U(-17,-7) if d<340 else U(-8,20)
    h=s*U(.52,1.52)
    prop('Cloud',d*cos(a),top-5.35*h,d*sin(a),s,U(0,360),h)
for j in range(18):
    a=tau*j/18;d=U(332,429)
    x,z=d*cos(a),d*sin(a);y=U(-16,19);s=U(.23,.65)
    for n in ['Field1','Rock1']:prop(n,x,y,z,s,0,s*U(1.1,1.6))
    prop('Laurel',x,y,z,s*2.15)
for a in props:a.setdefault('isle',-1)
(out/'Isles.json').write_text(json.dumps(dict(islands=islands,props=props,seeds=seeds),separators=(',',':')),encoding='utf8')
