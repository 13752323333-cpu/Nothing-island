# Original forest courier. Blender +Y is the direction of travel.
snow='FFFEFA'; ice='D2F7FF'; sky='A7D9E8'; sun='FFD078'
def twig(c,p,q,r=.01):tube(c,p,q,r,.003,6)
def bez_leaf(a,b,w,c,fold=.18):
    a,b=Vector(a),Vector(b)
    vec=b-a
    across=vec.cross(Vector((0,0,1)))
    if across.length<.0001:across=Vector((1,0,0))
    across.normalize()
    rows=[]
    for i in range(7):
        t=i/6
        mid=a+vec*t+Vector((0,0,sin(t*pi)*fold))
        edge=across*(w*sin(pi*t)**.72)
        rows.append((mid-edge,mid+edge))
    cloth(c,rows)
def curl(c,p,q,t,r):
    tube(c,p,q,r,.76*r,9);tube(c,q,t,r*.76,.004,9)

exec((BASE/'faerie.py').read_text(encoding='utf8'))
# Moss frog. The two hind legs fold on landing.
ball('73B954',(0,0,.201),(.276,.282,.196))
ball('E8F09F',(0,.055,.133),(.255,.262,.114))
ball('93D66A',(0,.134,.279),(.297,.213,.172))
for s in [-1,1]:
    ball('529F58',(s*.219,-.123,.122),(.159,.208,.123))
    ball('BFE386',(s*.236,.189,.047),(.089,.135,.051))
    ball('AFE057',(s*.143,.193,.384),(.101,.091,.112))
    ball('172A32',(s*.143,.258,.391),.075)
    ball(snow,(s*.126,.313,.427),.023,8)
    for i in range(3):
        ball('FBCA5B',(s*(.234+(i-1)*.048),.31+.04*(i%2),.042),.031,8)
bez_leaf((0,.034,.43),(.165,-.22,.517),.086,'F1C053',.056)
save('MossFrog',(3,-3,0))
# Snail with a gilt spiral on each side
ball('6ABBA7',(0,0,.133),(.164,.498,.126))
tube('82D1B7',(0,.218,.127),(0,.408,.328),.148,.113)
ball('EBA049',(0,-.08,.337),(.227,.311,.307),18)
for s in [-1,1]:
    twig('B6EDAC',(s*.044,.377,.339),(s*.111,.466,.557),.028)
    ball(ink,(s*.111,.466,.557),.048)
    ball(snow,(s*.12,.494,.578),.014,8)
    def spiral(a):
        r=.024+.0187*a
        return (s*.232*math.sqrt(max(.03,1-(r/.314)**2)),-.08+r*cos(a),.337+r*sin(a))
    for j in range(37):tube('9B4B2D',spiral(j*.345),spiral((j+1)*.345),.017,n=5)
save('DewSnail',(4,-3,0))
ball('C2925A',(0,0,.273),(.305,.448,.252))
ball('64434C',(0,-.11,.34),(.331,.376,.291))
tube('FFD89E',(0,.195,.277),(0,.626,.198),.242,.043,14)
ball('3C313B',(0,.612,.21),.061)
for j in range(10):
    a=j*tau/10
    for h in range(5):
        b=a+h*.291;r=.286*sin(.36+h*.374)
        x,y=r*cos(b),r*sin(b)-.103
        z=.353+.252*cos(.36+h*.374)
        tube(['91605A','C08249','714744'][j%3],(x,y,z),(x*1.36,y*1.23-.138,z+.164-.025*h),.101,.001,6)
for s in [-1,1]:
    ball(ink,(s*.158,.347,.326),.044)
    ball(snow,(s*.168,.373,.35),.014,8)
    ball('DCA172',(s*.205,.23,.446),(.074,.036,.094))
    for q in [-1,1]:ball('A66549',(s*.187,q*.218,.074),(.076,.109,.081))
save('Bramble',(5,-3,0))
# Luminous fungal colonies and forest floor plants
for n,cap,edge in [('Honeycap','F38B25','FFED94'),('Mistcap','26CFD1','BEFFF7')]:
    for j,(x,y,h) in enumerate([(0,0,.967),(-.426,.158,.622),(.38,.218,.596),(.203,-.214,.326)]):
        tube('BBE8C9',(x,y,-.074),(x+.039,y,h*.78),.096*h,.048*h,9)
        loft(edge,[(x,y,h*.623,.154*h,.154*h),(x,y,h*.7,.434*h,.434*h),(x,y,h*.768,.423*h,.423*h)],14)
        loft(cap,[(x,y,h*.751,.444*h,.444*h),(x,y,h*.89,.344*h,.344*h),(x,y,h,.162*h,.162*h),(x,y,h*1.038,.041*h,.041*h)],14)
        for k in range(8):
            a=k*tau/8
            ball(edge,(x+h*.345*sin(a),y+h*.345*cos(a),h*.88),h*(.057-.009*(k%3)),6)
    save(n,(7 if n=='Honeycap' else 9,-3,0))
for i in range(11):
    a=i*2.4
    d=Vector((sin(a),cos(a),0));cross=Vector((cos(a),-sin(a),0))
    def frond(t):return d*(t*.92)+Vector((0,0,t*(.84+.11*(i%3))-.57*t*t+.048))
    for j in range(6):
        u=j/6
        twig('69BA75',frond(u),frond(u+.167),.018)
        for s in [-1,1]:
            bez_leaf(frond(u),frond(u+.19)+s*cross*(.22-.156*u),.054*(1-.36*u),['208F7F','6BBB6E','4AA578'][i%3],.056)
save('Fern',(11,-3,0))
# Old growth: fluted bole, exposed roots, high boughs, hanging vines.
bark='194052'
loft(bark,[(0,0,-.87,1.36,1.15),(.106,0,.5,1.11,.93),(-.206,0,2.3,.73,.73),(.124,0,4.3,.656,.56),(.61,.184,6.5,.43,.42),(.38,0,10.1,.249,.22)],13,smooth=False)
for j in range(9):
    a=j*tau/9
    d=Vector((cos(a),sin(a),0));up=Vector((0,0,1))
    tube('215260',d*.36+up*2.83,d*.973+up*.372,.266,.377,7)
    tube('286055',d*.951+up*.372,d*(2.1+.46*(j%3))-up*.31,.391,.049,7)
    h=4.98+.473*j
    joint=d*2.19+up*(h+.67)
    tube(bark,up*(h-.47)+Vector((.365,0,0)),joint,.445,.22,8)
    tube('17485A',joint,d*3.39+up*(h+1.902),.24,.063,7)
    for k in range(3):
        midpoint=d*(3.05+.6*cos(k*1.355))+up*(h+1.902+.695*k)
        ball(['10515A','156856','30855C'][k],midpoint,(2.34,2.17,1.063),10,smooth=False)
        for m in range(4):
            b=2.4*m+a
            ball(['114A58','267057','438F5D'][k],midpoint+Vector((1.65*cos(b),1.73*sin(b),.12*sin(m))),(.975,.98,.642),8,smooth=False)
    for k in range(2):
        root=joint+d*(.4+k*.62)+up*(.659+k*.54)
        length=1.62+1.435*sin(2.39*j+k)**2
        twig('428570',root,root-up*length,.028)
        for m in range(8):
            p=root-up*(m*.125*length)
            bez_leaf(p,p+Vector((.195*(-1)**m,.145*cos(m),-.288)),.092,['5CAC6A','388B60','83BD66'][m%3],.042)
save('Elder',(15,12,0))
