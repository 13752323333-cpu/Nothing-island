# A living root crossing a spring, modelled in Blender Z-up, origin at water course.
# The same arch equation is used by the controllers and floor sampler.
def deck(x):
    return 1.16+.087*cos(1.1*x)-.019*x*x
def bed(x,z):
    return -.76+.17*sin(.85*x+z)*cos(.84*z)
def width(x):
    return 1.29+.014*x*x
def drape(p,length,scale):
    x,y,z=p
    q=Vector(p)
    for i in range(9):
        r=Vector((x+.062*cos(i*.94),y+.043*sin(i*1.53),z-length*(i+1)/9))
        tube('38583F',q,r,.014*scale,n=5)
        v=r+Vector(((-1)**i*.142*scale,-.04,-.21*scale))
        bez_leaf(r,v,.072*scale,['638F36','92AC46','26664F','AEC74D'][i%4],.04)
        q=r
rng=random.Random(37251)
rand=rng.uniform
# Twisted striations follow the arch. No disconnected cylinders along the top.
for branch in range(14):
    y0=(branch/13-.5)*2.02
    for j in range(75):
        x=-7+j*14/74
        y=y0*width(x)+.058*sin(x*2+branch)
        z=deck(x)-.354-rand(0,.033)-.055*abs(y0)
        z-=max(0,abs(x)-4.8)**1.71*.37
        idx=len(verts)
        for k in range(11):
            a=tau*k/11+j*.068
            verts.append((x,y+.289*cos(a),z+.327*sin(a)))
            if j:
                q=idx+(k+1)%11;p=idx+k
                face((p-11,q-11,q,p),['153843','1C4142','423D30','5B5539','293539'][int(k*.94+j*.015+branch)%5])
# Continuous moss-backed walking surface.
for j in range(89):
    x=-6.78+13.56*j/88
    for k in range(19):
        v=k/9-1; y=v*width(x)
        z=deck(x)-.065*v*v+rand(-.019,.022)-max(0,abs(x)-5.63)*.18
        idx=len(verts)
        verts.append((x,y,z))
        if k and j:
            bright=-3.7<x<1.1
            face((idx-20,idx-19,idx,idx-1),rng.choice(['C7CF3D','E8E771','97BC39','B8D055'] if bright else ['467944','769A37','2D6545','75932F']))
for j in range(680):
    x=rand(-6.25,6.25);y=rng.choice([-1,1])*rand(.76,1.091)*width(x);z=deck(x)-.092
    h=rand(.052,.174)
    c=rng.choice(['82AD38','C9E24F','CBE552','90B442','357249'] if -4<x<1 else ['63962D','7E9529','2A7045','48954B'])
    bez_leaf((x,y,z),(x+rand(-.14,.14),y+rand(-.14,.14),z+h),h*.37,c,h*.3)
    if j%22==0:drape((x,-width(x),z),rand(.43,1.39),rand(.58,.96))
for side in [-1,1]:
    for i in range(6):
        start=Vector((side*(3.18+.13*i),-.47-.147*i,deck(3.18+.13*i)-.23))
        bend=Vector((side*(4.78+.19*i),-1.16-.09*i,.14+.06*i))
        tail=Vector((side*(3.56+.43*i),-1.22-.246*i,-1.22))
        last=start
        for j in range(1,11):
            t=j/10
            pt=start*(1-t)**2+2*t*(1-t)*bend+tail*t*t
            tube(['396453','233C38','544D31'][i%3],last,pt,.237-j*.012,.209-j*.011,8);last=pt
save('RootSpan',(0,-13,0))
# Bog plants, pads, banks and two cataracts.
for i in range(20):
    x=rand(-5.1,5.1);y=rand(-4.77,4.26)
    if abs(y)<1.78:continue
    for j in range(3):
        a=rand(0,tau);r=rand(.096,.288)
        ball(rng.choice(['397966','68954E','78AC45']),(x+.46*cos(a),y+.43*sin(a),-.637), (r,.74*r,.023),8)
save('Pads',(0,-13,0))
# Rippling lake and a strip of water flowing over each ledge.
for j in range(123):
    for k in range(113):
        x=(j-61)*.137;y=(k-56)*.167
        i=len(verts);verts.append((x,y,-.665))
        if k and j:face((i-114,i-113,i,i-1),'217C80')
save('Pool',(0,-13,0))
for j in range(26):
    z=rand(-6.3,6.5);x=rng.choice([-1,1])*rand(5.35,7.6)
    r=rand(.55,1.42)
    ball('24414A',(x,z,-.67),(r,r*.84,r*.77),10,smooth=False)
    ball(rng.choice(['1B6351','246550','68953D']),(x,z,-.54+r*.35),(r*.9,r*.83,r*.51),10)
for j in range(3):
    x=6.32+j*.68;y=.21+j*1.19;h=.02+j*.85
    for k in [-1,0,1]:
        ball('1C444E',(x+k*1.02,y,h-1.03),(.93,1.12,1.137),12,smooth=False)
        if k:ball('598431',(x+k*1.02,y,h-.26),(.84,.84,.52),10)
save('Banks',(0,-13,0))
for j in range(3):
    x=6.32+j*.68;y=.21+j*1.19;h=.02+j*.85
    for k in range(32):
        u=k/31;dx=(u-.5)*(1.66-.21*j)
        rows=[]
        for i in range(12):
            t=i/11
            rows.append((x+dx-(.49*t+.22*t*t),y+.534-1.35*t+sin(u*32)*.051,h-.988*t**4+.026*sin(u*74)))
        base=len(verts);verts.extend(rows)
        if k:
            for i in range(1,12):
                q=base+i;face((q-13,q-12,q,q-1),rng.choice(['BCEDEA','84CED8','49A6B3','7CC8C7']))
save('Cascade',(0,-13,0))

# Reusable clumps of fine sedges and wild flowers.
for j in range(33):
    a=rand(0,tau);d=rand(.036,.57);x=d*cos(a);y=d*sin(a);h=rand(.13,.47)
    for k in range(4):
        v=rand(0,tau);w=rand(.024,.062);r=rand(.081,.32)
        p=Vector((x,y,-.033));cross=Vector((w*cos(v),w*sin(v),0))
        rows=[]
        for t in [0,.45,.81,1]:
            mid=p+Vector((-sin(v)*r*t*t,cos(v)*r*t*t,h*(1.54*t-.58*t*t)))
            rows.append((mid-cross*(1-t),mid+cross*(1-t)))
        cloth(rng.choice(['3E8562','7CB550','488F4A','82AE48','B9C952']),rows)
    if j%5==0:
        twig('83BB69',(x,y,0),(x,y,h+.11),.012)
        for k in range(5):
            a=k*tau/5
            bez_leaf((x,y,h+.11),(x+.083*cos(a),y+.083*sin(a),h+.148),.033,'FAE79D',.024)
save('Sedge',(7,2,0))
# Small silhouette tree used in distant forests.
tube('194258',(0,0,-.35),(.22,0,7.93),.91,.31,7)
for k in range(5):
    a=k*tau/5
    ball(['295E4C','235757','287358'][k%3],(2.87*cos(a),2.87*sin(a),7.41+k*.771),(3.44,3.19,2.02),6,smooth=False)
save('Thicket',(12,17,0))
