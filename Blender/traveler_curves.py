"""Continuous brows, cheeks and vermilion for the full-size traveler head."""
from math import sin, cos, tau, exp, log1p
import numpy as np
from mathutils import Vector as V
import muguet as m
from muguet import B, G, lin, mix, vec, ease_span as smooth
from traveler_body import design


def boundary(part,rows):
    # Reuse the existing edges: one strip connects the rectangular window
    # on the face to the first loop of each feature.
    boundary={}
    ring=set(rows)
    for f in part.fs:
        if f[2] in ring and f[3] in ring and f[0] not in ring:
            boundary[f[3]]=f[0]
    return [boundary[i] for i in rows]


def cheek(v):
    x,y,z=design(v)
    a=abs(x)
    front=smooth((626-y)/43)
    # Let the chin round over after the lip, instead of creating a ledge.
    z+=4.4*smooth((z-296)/42)*smooth((650-y)/77)
    # Make room for the smile on the cheek, maintaining a monotone arc.
    x*=1+.568*G(z-317,14.25)*smooth((42-a)/26)*front
    z-=1.61*G(a-14,6)*G(z-317,8)*front
    a=abs(x)
    z+=2.89*G(a-34,19)*G(z-290,9.3)*front
    y-=front*(1.23*G(a-34,20)*G(z-275,18)+8.93*G(a-53,9.52)*G(z-274,16))
    # Use a single smooth surface through the apple of the cheek.
    transition=smooth((a-3)/13)
    outer=smooth((46-a)/11)*smooth((333-z)/14)
    region=smooth((z-281)/11)*transition
    chin=smooth((z-301)/6)
    field=max(chin,region)*front*outer
    y=mix(y,face_depth(x,z),field)
    y-=3.75*G(z-333,8.91)*G(a,27)*smooth((611-y)/33)
    # Round the underside rather than pinching the end of the jaw.
    z+=.95*G(a-8,18)*G(z-336,5.76)*front
    return vec((x,y,z))


def face_depth(x,z):
    q=z-310
    r=x*x
    upper=557.2+.016*(z-297)**2+r*(.0035+.00000276*r)
    lower=555.92+.127*q+.0081*q*q+2.71*smooth((z-321)/14)
    lower+=r*(.00784+.00014*q+.00000398*r+.00081*smooth((z-313)/15))
    return mix(upper,lower,smooth((z-295)/12))


# Front, three-quarter and side support lines of the lower face.
# Each ring stores height, transverse radius, centre depth, depth at
# the widest point, rear depth. Surface position stays continuous through
# the turn under the jaw. The inner six loops at the lips stay independent.
MANDIBLE=(
    (293.,61.27,557.5,623.,678.),
    (295.,60.76,557.3,622.,675.),
    (297.,60.12,557.3,621.,672.),
    (299.,59.50,557.1,620.,669.),
    (301.,58.82,556.8,618.8,666.),
    (303.,58.07,556.5,617.6,663.),
    (306.4,56.70,556.1,615.4,659.),
    (309.55,55.16,556.,613.5,655.),
    (312.7,53.35,556.1,611.4,652.),
    (315.85,51.20,556.6,609.1,649.),
    (319.,48.72,557.4,606.9,646.),
    (322.2,45.85,558.5,604.6,643.),
    (325.4,42.52,559.86,602.1,639.),
    (328.84,38.58,561.6,599.6,634.4),
    (332.17,33.93,563.25,596.8,628.9),
    (335.76,28.41,564.57,593.6,622.5),
    (339.06,22.58,565.52,590.2,615.72),
    (342.11,16.91,566.61,586.7,607.7),
    (344.48,11.74,567.97,583.2,599.1),
    (346.02,7.02,569.95,579.9,589.7),
    (346.94,1.07,574.2,576.45,578.7)
)


def mandible(head,male):
    # Follow the meridians of the portrait grid. Leave the eye socket
    # and the centre of the nose on the current game model.
    index=0
    for row,h in enumerate(m.zs):
        for meridian in range(-20,40):
            if m.skip(meridian,row):
                continue
            i=index
            index+=1
            if row<19:
                continue
            z,r,y0,side,rear=MANDIBLE[row-19]
            if male:
                r-=1.42*G(z-311,19)+2.06*G(z-332,13.2)
                z-=2.17*smooth((z-309)/36)
            else:
                r-=.82*G(z-303.5,10.6)+1.04*G(z-337,7.8)
            # Ease the fuller cheek into the same rounded chin. Only
            # the transverse radius changes, not the profile or lip depth.
            r*=1.-(.052 if male else .059)*G(z-311,22.4)
            px,py,pz=design(head.v[i])
            w=smooth((h-289)/14)
            if meridian<=20:
                # Give the lip window enough room without displacing
                # the cheek's widest point towards the camera.
                angle=meridian*tau/80
                spread=.267*G(z-319,16)
                angle+=spread*sin(2*angle)
                x=r*sin(angle)
                y=y0+(side-y0)*(1-cos(angle))**1.075
                z-=1.26*G(abs(meridian)-4,2.52)*G(z-317,6.2)
                keep=smooth((abs(px)-4)/18)
                y=mix(py,y,max(keep,smooth((h-301)/8)))
                z=mix(pz,z,max(keep,smooth((h-301)/8)))
            else:
                angle=(meridian-20)*tau/40
                x=r*cos(angle)
                y=side+(rear-side)*sin(angle)
            head.v[i]=head.v[i].lerp(vec((x,y,z)),w)
            # A warm occlusion gradient rolls beneath the jaw into
            # the nape. Avoid baking a hard edge on the cheek itself.
            shade=smooth((y-571)/39)*smooth((z-314+.42*(y-602))/17)
            head.col[i]*=1.-.245*w*shade


def even_jaw(head,features):
    # Relax the turn into the jaw where the front grid meets the neck.
    keep={}
    for i,p in enumerate(head.v):
        x,y,z=design(p)
        weight=smooth((z-291)/17)*smooth((abs(x)-9)/17)*smooth((647-y)/30)
        if weight>.01 and i not in features:
            keep[i]=[weight,set()]
    for face in head.fs:
        for j,i in enumerate(face):
            if i in keep:
                keep[i][1].update((face[j-1],face[(j+1)%4]))
    for _ in range(4):
        update={}
        for i,(w,adj) in keep.items():
            mean=sum((head.v[k] for k in sorted(adj)),V())/len(adj)
            update[i]=head.v[i].lerp(mean,.394*w)
        for i,p in update.items():
            head.v[i]=p


def eyes(male):
    head=m.head
    depth=11.56 if male else 11.71
    def forward(p):
        x,y,z=design(p)
        a=abs(x)
        rise=depth-.0108*(a-34)**2+1.29*G(a-30.,9.97)
        return vec((x,y-rise,z))
    for part in B[0]+B[1]:
        if part is head or part.name not in ('Chestnut lashes','Lower lash','Silk lash',
                                              'Sclera','Iris • Peridot','Corneal light'):
            continue
        part.v=[forward(p) for p in part.v]
        for key,data in part.keys.items():
            part.keys[key]={i:forward(p) for i,p in data.items()}
        if part.name=='Sclera':
            for data in (part.v,part.keys['Blink']):
                for i in range(len(part.v)):
                    data[i].y+=m.unit*(.61 if i//32==5 else 2.64 if i//32==6 else 0.)
    # Anchor rim and blink to the moving cornea. The intermediate loops
    # blend out to the cheek without bringing an indentation along.
    blink=head.keys['Blink']
    loops=sorted(blink)
    assert len(loops)==640
    for start in (0,320):
        base=boundary(head,loops[start:start+32])
        for j,idx in enumerate(base):
            strip=loops[start+j:start+320:32]
            skin=design(head.v[idx])
            for points in (head.v,blink):
                targets=[design(forward(points[i])) for i in strip]
                rim=targets[8]
                for h,i in enumerate(strip):
                    c=targets[h]
                    if h<8:
                        # Depth follows the border to the crease. In profile
                        # the lower lid should meet the cheek tangentially.
                        w=(.18,.34,.445,.509,.567,.65,.77,.91)[h]
                        under=smooth((rim.z-274)/9)
                        bend=sin(tau*.5*w)
                        interp=skin.lerp(rim,w)
                        c.x=mix(c.x,interp.x,(.23+.38*under)*bend)
                        c.z+=under*max(0.,skin.z-290)*(1.-w)*.85
                        # Keep the outer lower rows ordered as the smile
                        # rolls over the cheek, even at the last open frame.
                        tuck=under*smooth((abs(rim.x)-32)/11)
                        c.z=mix(c.z,interp.z,.68*tuck)
                        c.y=interp.y-(1.07-.29*under)*bend
                        c.y+=.48*G(w-.509,.062)*smooth((273-rim.z)/9)
                        c.y-=.38*G(w-.77,.17)
                    points[i]=vec(c)


def lips(male):
    head=m.head
    rest=head.keys['Lip contact']
    oral=sorted(rest)
    assert len(oral)==10*32
    base=boundary(head,oral[:32])
    head.return_depth=np.full((len(head.v),1),-6.)
    for i,j in enumerate(oral):
        head.return_depth[j,0]=i//32-5
    for j,idx in enumerate(base):
        q=tau*(j-4)/32-tau/4
        u,v=cos(q),sin(q)
        top=v<0
        mid=G(u,.54)
        arch=1.62*abs(u)**2.47-.51*G(u,.165)+.37*G(abs(u)-.235,.17)
        edge=design(head.v[idx])
        for posed,data in ((False,rest),(True,head.v)):
            width=(15.72 if male else 16.28)+(.73 if male else -.92)*posed
            x=width*u*(1.-(.044 if posed else .009)*max(0.,v)**2)
            if posed:
                # The smile lifts the upper lip slightly. Keep the relaxed
                # landmarks independent of this second shape.
                # A shallow upper arch meets a single rounded lower arc.
                # Ease into the corner on both sides of the contact row.
                z=314.92+(.23 if male else .86)*u**4
                z+=2.81*v+.11*mid if top else (9.59 if male else 12.07)*v**1.23
            else:
                z=317.02-arch+.154*v
            # Keep the upper and lower edges together in depth when
            # closed. The return inside the lips recedes on its own arc.
            landmark=V((x,face_depth(x,z),z))
            for h,i in enumerate(oral[j::32]):
                t=(.18,.39,.62,.82,.94,1.,1.,1.,1.,1.)[h]
                p=edge.lerp(landmark,t)
                p.y+=(.23 if posed else .13)*G(t-1,.089)*abs(v)
                p.y-=((1.09+.24*G(abs(u)-.264,.157)) if top else 1.18)*G(t-.77,.209)*abs(v)**2
                if posed:
                    # At a grazing angle the near corner becomes the
                    # outline. Carry the curve down to the lower lip.
                    corner=(3.28 if male else 2.86)*G(z-315.,6.42)*u*u
                    pad=(1.37 if male else .84)*max(v,0.)**1.68*G(z-326.,4.6)
                    pad+=.88*min(v,0.)**2*G(t-.81,.22)
                    p.y+=(pad-corner)*smooth((t-.21)/.79)
                if not posed:
                    # Follow the same return as the open lip, so the
                    # intermediate profile cannot cave in as it parts.
                    p.y-=(2.31 if male else 2.46)*u*u*smooth((t-.22)/.78)
                    p.y+=.58*v*v*G(t-.81,.22)
                    p.z+=(.542 if top else .65)*v*G(t-.766,.17)
                # Let the mouth corner turn into the cheek. The outer
                # rings stay close in the front view and open out in
                # profile, leaving a short, soft crease as the lips meet.
                if h<5:
                    wrap=G(v,.348)
                    p.x=mix(p.x,x,.46*wrap)
                    p.z=mix(p.z,z-.25*(1-t),(.54 if posed else .72)*wrap)
                    # Ease the corner around the face in depth. It reads
                    # as a short lip line from the side even when smiling.
                    p.y+=.78*G(v,.67)*(1.-smooth((t-.18)/.82))
                if h>5:
                    d=h-5
                    p.y+=2.5*d
                    p.x*=(.978,.952,.917,.801)[d-1]
                    p.z+=.41*d*v
                    # Finish on a planar ellipse. The last quads close the
                    # back wall without folding over during lip contact.
                    roll=(0.,.16,.52,1.)[d-1]
                    p.y=mix(p.y,571.9,roll)
                    p.z=mix(p.z,318.+(6.1 if posed else 2.79)*v,roll)
                    p.x=mix(p.x,13.5*u,roll)
                data[i]=vec(p)
        for h,i in enumerate(oral[j::32][6:]):
            # Grade the cavity from the contact line into the unlit wall.
            head.col[i]=mix(lin('622329'),lin('df766e'),(.15 if top else .966*max(v,0.)**.81)-.085*h)
            head.prop[i]=(.56,0,.27+.175*max(0.,v))
        for h,i in enumerate(oral[j::32][:6]):
            amount=(.012,.049,.133,.34,.53,.81)[h]
            colour=lin(('de806e' if male else 'd66563') if top else ('f79581' if male else 'fe7872'))
            if h==4:
                colour=lin('c97c6e' if top else 'ed9183')
            if h==5:
                colour=lin('8d4941' if top else 'd1887a')
            blend=amount*(.5+.5*abs(v)) if h<=3 else amount
            if h<5:
                blend*=.53 if male else .59
            head.col[i]=mix(mix(head.col[i],lin('ffc4a1'),.39*smooth(h/3.)),colour,blend)
            shade=(.0,.006,.021,.09,.39,.72)[h]*G(v,.25)
            head.col[i]=mix(head.col[i],lin('6d342f'),shade)
            if not top and h==3:
                head.col[i]+=lin('ffe6bb')*(.09 if male else .16)*G(u+.165,.22)
    # Keep the front of the tongue low and broad. The moving upper teeth
    # remain just inside the roof of the oral loop during a full smile.
    for part in B[0]:
        if part.name not in ('Upper incisors','Tongue'):
            continue
        lower=part.name=='Tongue'
        for i,p in enumerate(part.v):
            x,y,z=design(p)
            if lower:
                # Round the front of the tongue into the bottom of the
                # aperture. Do not let a bright rim float above the lip.
                p[:]=vec((x*1.195,y-1.48,z+(3.09 if male else 1.64)+.018*x*x))
                part.col[i]=mix(lin('863c39'),lin('e5827d'),smooth((z-314.94)/5.41)*(.42+.58*G(x,10.42)))
                part.prop[i]=(.56,0,.15)
            else:
                p[:]=vec((x*1.22,y-3.18,z+(2.88 if male else 2.18)+.003*x*x))
                part.col[i]=mix(lin('6d2d2b'),lin('f1c0b1'),.57*G(x,7.1))
        for p in part.keys['Lip contact'].values():
            p.z-=m.unit*1.8
            p.y+=m.unit*.5


def accents(male):
    from mathutils.bvhtree import BVHTree
    # Fit the small paired nostril strokes directly to the final nose.
    skin=BVHTree.FromPolygons([design(p) for p in m.head.v],m.head.fs)
    for part in list(B[0]):
        if part.name=='Nostril':
            for i,p in enumerate(part.v):
                x,y,z=design(p)
                x*=.914
                z+=.47
                hit=skin.ray_cast(V((x,510,z)),V((0,1,0)),80)[0]
                if hit:
                    p[:]=vec((x,hit.y-.041+.084*(y-hit.y)-.23*G(abs(x)-3.,.84)+.37*G(abs(x)-1.74,.78),z))
                    part.col[i]=mix(lin('e89a84'),lin('ad6354'),.33*G(abs(x)-3.15,1.16))
        if part.name!='Chestnut lashes':
            continue
        # Each tapered strand follows its own station on the eyelid.
        # Preserve the order of the tips in front view and during a blink.
        tufts=((23,3.93,1.04,.67),(27,3.62,.71,.75),(30,3.54,.2,.64)) if male else (
            (17,2.52,2.11,.46),(19,3.24,1.93,.57),(21,4.1,1.87,.65),
            (22,5.28,1.51,.79),(24,3.58,1.16,.57),(25,4.56,1.03,.69),
            (27,3.23,.83,.57),(29,4.04,.49,.76),(31,3.67,.17,.57))
        def chestnut(t,angle,p):
            return mix(lin('170d0c'),lin('4c2620'),.51*smooth((t-.48)/.52))
        for j,reach,rise,radius in tufts:
            def section(data):
                return design(sum((data[j*8+i] for i in range(8)),V())/8)
            a=section(part.v)
            b=section(part.keys['Blink'])
            sign=1 if a.x>0 else -1
            f=(j-16)/16.
            # Start just inside the outer half of the rim. Use its own
            # radial direction, including the roll out of the corner.
            offset=V((sign*f,0.,f-1.)).normalized()
            ring=[design(part.v[j*8+k]) for k in range(8)]
            outside=max(ring,key=lambda p:(p-a).dot(offset))
            shoulder=outside-a
            controls=[]
            for t,r in ((0,.84),(.33,.78),(.66,.39),(1,.036)):
                x=a.x+.63*shoulder.x+sign*reach*t
                y=a.y+.63*shoulder.y+.11-(1.69+.54*f)*t-.17*sin(t*tau*.5)+.48*t*t
                z=a.z+.63*shoulder.z-rise*t+.37*sin(t*tau*.5)
                controls.append((x,y,z,r*radius*.76,r*radius*.31))
            lash=m.stroke(0,'Silk lash',controls,chestnut,6,7,(.81,0,.01))
            key=lash.keys['Blink']={}
            for i,p in enumerate(lash.v):
                x,y,z=design(p)
                t=(i//6)/7.
                delta=V((x,y,z))-a-shoulder*.63
                key[i]=vec((b.x+delta.x*.89,b.y+delta.y*.84,b.z+delta.z*.52+(2.62-1.1*f)*t))


def silhouette(male):
    # Carry the bridge forward from the orbit and let the chin track the
    # lower lip. The field applies to the mouth interior, the cornea and
    # every expression, with no change of depth at a feature boundary.
    def shift(p):
        x,y,z=design(p)
        w=smooth((648-y)/68)*smooth((z-214)/40)
        if not w:
            return p
        side=abs(x)
        jaw=smooth((z-281)/32)
        lower=(6.87+1.66*smooth((z-312)/22))*smooth((62-side)/42)
        plane=(7.86+2.37*G(z-295,6.7))*G(x,18.31)
        plane-=3.12*G(side-26.4,18.72)*G(z-275,20.2)
        y-=w*mix(plane,lower,jaw)
        # Follow the gentle change of depth under the lower lid, easing
        # across the temple and the cheekbone without a horizontal shelf.
        r=x*x
        pad=549.18+.01054*r+.00000202*r*r+.0138*(z-305)**2
        pad+=.000335*min(z-310,0.)*max(0.,r-785)
        pad-=(.46 if male else 0.)*smooth((side-27)/19.)
        blend=smooth((side-13)/10)*smooth((49-side)/9)*smooth((z-288)/8)
        blend*=smooth((314-z)/12)*smooth((602-y)/21)
        y=mix(y,pad,.91*blend)
        z+=w*((-.32 if male else 2.29)*G(z-295,10.)*G(x,8.4)
              +(-.64 if male else 1.28)*G(z-317.4,8.8)*G(x,16.)
              +(-.26 if male else .58)*G(z-316.1,6.8)*G(side-15.9,5.4))
        # A short upper lip rolls into the corner before the chin
        # takes over the profile. Apply it to every expression together.
        lip=G(z-313.7,5.82)*1.59-G(z-320.4,4.18)*.35
        bow=smooth((side-14.77)/7.24)*smooth((53.-side)/25.1)
        y-=(lip*smooth((22.-side)/8.)-2.78*bow*G(z-317,14.))*smooth((606.-y)/27)
        # The upper lip projects just past the philtrum. Roll back
        # behind the contact line, then ease out into the chin pad.
        if male:
            ridge=1.14*G(z-306.5,3.81)
            depth=1.7*smooth((z-309.17)/5.9)+.2*G(z-315.12,2.81)
            depth+=1.72*smooth((z-319.6)/7.24)-1.03*smooth((z-325.)/9.7)
            depth-=.154*G(z-329.,3.21)
            # A narrower crease between the two rolls. This also moves
            # the teeth and the lip-contact key through the same field.
            depth+=1.14*G(z-316.56,2.27)-.89*G(z-312.,2.69)-.39*G(z-320.12,2.23)
        else:
            ridge=2.04*G(z-305.55,4.03)+.37*G(z-313.56,4.17)
            depth=.75*G(z-319.44,5.42)+2.72*smooth((z-320.54)/9.68)
            depth+=1.37*G(z-319.74,1.99)-.96*G(z-315.41,2.72)-.56*G(z-323.16,2.38)
        y+=(depth-ridge)*smooth((579.-y)/18.)*smooth((34.-side)/16.)
        z-=(1.94 if male else 1.25)*smooth((z-326)/20)
        # Raise the rounded pad beneath the chin and let the line rise
        # a little faster where it turns into the front of the neck.
        # The lip-contact row and the corners of the smile stay fixed.
        lift=(1.12 if male else 1.03)+.5*smooth((y-574.)/14.)
        z-=lift*smooth((z-322.)/17.)*smooth((616.-y)/19.)
        return vec((x,y,z))
    for part in B[0]+B[1]:
        part.v=[shift(p) for p in part.v]
        for label,points in part.keys.items():
            part.keys[label]={i:shift(p) for i,p in points.items()}

    # Turn the upper cheek towards the viewer in three-quarter view.
    # Fade into the original lower lid, smile corner, and chin. The
    # cross section is fuller at the cheekbone than at the jaw hinge.
    def cheekbone(p):
        x,y,z=design(p)
        a=abs(x)
        if a<=14 or not 287<z<338 or y>=663:
            return p
        support=smooth((663-y)/37)
        fade=smooth((z-287)/12)*smooth((338-z)/15)*smooth((a-14)/16)
        step=G(z-314.,18.8)*fade
        width=(.023 if male else .033)*step*support*smooth((a-22)/31)
        volume=G(z-306.,19.5)*G(a-38.4,18.5)
        depth=(4.22 if male else 4.69)*volume*fade*smooth((619-y)/37)
        depth*=smooth((a-14)/20)
        return vec((x*(1.+width),y-depth,z))
    head=m.head
    head.v=[cheekbone(p) for p in head.v]
    # Broad, camera-independent occlusion where the cheek turns away
    # from the fringe. Keep the centre of the smile and lower lid clear.
    for i,p in enumerate(head.v):
        x,y,z=design(p)
        shade=smooth((y-566)/26)*smooth((z-280)/20)
        brow=G(z-244,21)*G(x,52)*smooth((594-y)/22)
        jaw=smooth((z-318+.31*abs(x))/17)*smooth((y-561)/22)
        head.col[i]*=1.-.211*brow-.26*shade-.197*jaw
        # Bring the skin under the ear into the nape's reflected light.
        hinge=smooth((y-581)/38)*smooth((z-299+.21*(y-614))/19)
        head.col[i]=mix(head.col[i],lin('c18470')*.83,.72*hinge)
        # Model a small pool of warm colour just under the nose.
        # Work after subdivision to keep the tip local to the midline.
        if y<561 and abs(x)<17:
            tip=296.8 if male else 299.1
            head.col[i]=mix(head.col[i],lin('c96755'),.41*G(z-tip,2.46)*G(x,4.08))
            head.col[i]*=1.-.128*G(x-1.68,3.8)*G(z-tip+.63,3.4)
            head.col[i]+=lin('ffe2b3')*.63*G(x+1.77,1.54)*G(z-tip+3.53,1.89)
        # Feather a short crease down the outside lip ring. It remains
        # attached to the mouth as it opens, closes or turns in profile.
        turn=smooth((y-547.4)/3.12)*smooth((565.45-y)/4.8)
        line=(315.91 if male else 319.12)-(1.59 if male else .95)*smooth((y-551.)/10.)
        corner=G(abs(x)-(16.43 if male else 15.92),2.66)*turn
        head.col[i]=mix(head.col[i],lin('5f2622'),.24*corner*G(z-line,1.24)*smooth((17.51-abs(x))/2.5))
        # Pick up reflected light on the roll just under the contact.
        head.col[i]+=lin('ffd9b7')*.022*corner*G(z-line-2.45,1.66)
    for label,points in head.keys.items():
        head.keys[label]={i:cheekbone(p) for i,p in points.items()}

    # Ease the neutral mouth corner around the vermilion. As the lips
    # part, the profile moves from the centre to this corner. A flat row
    # here can create a visible step near one third of the expression.
    contact=head.keys['Lip contact']
    for i,p in enumerate(head.v):
        neutral=contact.get(i,p)
        x,y,z=design(neutral)
        a=abs(x)
        if y>=568 or a>24 or not 306<z<325:
            continue
        inner=G(a-(14.32 if male else 14.89),1.56)
        outer=G(a-(15.81 if male else 16.36),1.11)
        fold=G(z-(314.9 if male else 316.55),1.96)*smooth((568.-y)/9.)
        shift=(.25*inner-.442*outer)*fold
        if abs(shift)>.0001:
            contact[i]=neutral+V((0,shift*m.unit,0))


def taper_jaw(head):
    """Turn the lower cheek under the ear, leaving the chin pad intact."""
    for p in head.v:
        x,y,z=design(p)
        if y<590. or z<291.:
            continue
        start=627.-.89*(z-294.)
        arc=smooth((y-start)/21.)*smooth((y-590.)/16.)
        arc*=smooth((673.-y)/24.)*smooth((z-291.)/23.)
        p.z+=m.unit*6.7*arc
        p.x*=1.-.102*arc


def round_smile(head,male):
    """Carry the lip seam onto the cheek without a hard edge in profile."""
    for i,p in enumerate(head.v):
        x,y,z=design(p)
        a=abs(x)
        if a>=34. or y>580. or not 290.<z<341.:
            continue
        # A shallow arch across the mouth. The underside rolls in
        # before the chin, with the same tangent on the two sides.
        depth=head.return_depth[i]
        q=z-(315.15 if male else 317.83)
        # Broaden the roll as it leaves the corners. A single narrow
        # step across the full width makes two ridges over the smile.
        fade=smooth((a-14.95)/9.5)
        spread=3.06+10.9*fade
        plane=(548.05 if male else 547.48)+.148*(q+4.1)
        plane+=2.82*smooth(.5+q/spread)+.258*log1p(exp(.8*q))
        plane+=.0042*x*x+.019*max(0.,a-13.5)**2
        plane+=fade*(.34+.87*smooth((1.-q)/7.))+.5*smooth((q-5.)/5.7)
        plane+=max(0.,depth)*2.36
        # Let the philtrum turn gradually towards the nose. Blend over
        # a longer distance over the cheeks than on the midline.
        nose=smooth((q+13.5+.32*a)/(8.3+.27*a))
        f=nose*smooth((19.2-q)/9.2)*smooth((34.-a)/12.)
        f*=smooth((580.-y)/12.)*smooth((3.-depth)/2.3)
        p.y=m.unit*(mix(y,plane,f*.978)-632.)
        # Keep the outer contact rings on the same curved surface at
        # rest. A depth step here leaves a bright outline as normals blend.
        neutral=head.keys['Lip contact'].get(i)
        if neutral is not None and depth< -2.:
            blend=smooth((-depth-2.)/3.45)
            neutral.y=mix(neutral.y,p.y-.36*(neutral.z-p.z),blend)


def fair_cheeks(head):
    """Blend the cheek and chin without moving any front-view landmark."""
    p=np.array([design(v) for v in head.v],dtype=np.float64)
    fs=np.asarray(head.fs)
    d=head.return_depth
    def ramp(t):
        t=np.clip(t,0.,1.)
        return t*t*(3.-2.*t)
    # Fair only depth, with a fixed view from the front. Work across
    # the cheek on a sloping projection, so the denser concentric lip
    # loops and steep sides of the chin do not dominate the fit.
    x,y,z=p.T
    x=np.abs(x)
    side=ramp((x-13.)/8.)
    shell=side+(1.-side)*ramp((z-324.)/8.)*ramp(x/14.)
    # The throat is fitted by casting onto the underside of the jaw.
    # Keep its support quads fixed, including the adjacent tangent sample.
    mask=shell*ramp((z-286.)/11.)*ramp((344.-z)/6.)*ramp((584.-y)/10.)
    mask*=ramp((-d-.1)/2.7)
    mask*=np.maximum(ramp((x-15.75)/4.5),ramp((z-324.)/6.))
    sample=(y<608.)&(z>276.)&(d<=-1.)&(x>3.)
    # Area on this chart gives an equal vote to each patch of skin.
    chart=np.column_stack((x+.54*(y-555.),z+.48*(y-555.)))
    a,b=(chart[fs[:,i]]-chart[fs[:,i+2]] for i in range(2))
    area=np.abs(a[:,0]*b[:,1]-b[:,0]*a[:,1])
    area=np.bincount(fs.ravel(),np.repeat(area,4))*sample
    ids=np.flatnonzero(area)
    width=8.
    for i in np.flatnonzero(mask):
        u,v=((chart[ids]-chart[i])/width).T
        w=area[ids]*np.exp(-.5*(u*u+v*v))
        basis=np.stack((np.ones_like(u),u,v,u*u,u*v,v*v))
        gram=basis*w
        c=np.linalg.solve(gram@basis.T,gram@(y[ids]-y[i]))
        offset=c[0]/max(.38,1.-(.54*c[1]+.48*c[2])/width)
        # One displacement across all poses keeps the animation deltas
        # intact. Fade out before the eyelid, nose, lip and jaw seams.
        shift=m.unit*mask[i]*2.8*np.tanh(offset/2.8)
        head.v[i].y+=shift
        for points in head.keys.values():
            if i in points:
                points[i].y+=shift


def refine_skin(male):
    head=m.head
    features=set(head.keys['Blink'])|set(head.keys['Lip contact'])
    for i,p in enumerate(head.v):
        if i not in features:
            head.v[i]=cheek(p)
    mandible(head,male)
    even_jaw(head,features)
    eyes(male)
    lips(male)
    subdivide(head)
    accents(male)
    silhouette(male)
    taper_jaw(head)
    round_smile(head,male)
    fair_cheeks(head)

def subdivide(head):
    """Bake one Catmull-Clark step on the connected facial skin only.
    The original vertex numbers (including the UV flood seed), seam paths,
    and all expression deltas travel through the very same stencil.
    """
    count=len(head.v)
    faces=np.asarray(head.fs,dtype=np.int32)
    assert faces.shape[1]==4
    edges=np.stack([faces,np.roll(faces,-1,axis=1)],axis=2)
    unique,ids,uses=np.unique(np.sort(edges.reshape(-1,2),axis=1),axis=0,
                              return_inverse=True,return_counts=True)
    assert np.all(uses<=2)
    borders=unique[uses==1]
    assert len(borders)==64, (len(borders),np.unique(uses,return_counts=True))
    ids=ids.reshape(faces.shape)
    valence=np.bincount(faces.ravel())[:,None]
    def smooth_field(field):
        a=np.asarray(field,dtype=np.float64)
        centers=a[faces].mean(1)
        sums=np.zeros_like(a)
        spans=a[unique].sum(1)
        for j in range(2):
            np.add.at(sums,unique[:,j],spans)
        for j in range(4):
            np.add.at(sums,faces[:,j],centers)
            np.add.at(spans,ids[:,j],centers)
        moved=(sums/valence+(valence-3.)*a)/valence
        # The two open edges behind the lid turn inwards, under the
        # sclera. Only the outside of a closed fan uses a face stencil.
        ends=np.unique(borders)
        moved[ends]=.75*a[ends]
        for j in range(2):
            np.add.at(moved,borders[:,j],.125*a[borders[:,1-j]])
        spans[uses==1]=a[borders].sum(1)*2.
        return np.vstack([moved,spans*.25,centers])
    original=np.asarray(head.v)
    base=smooth_field(original)
    for label,points in head.keys.items():
        offsets=np.zeros_like(original)
        for i,p in points.items():
            offsets[i]=np.array(p)-original[i]
        delta=smooth_field(offsets)
        head.keys[label]={i:V(p) for i,p in enumerate(base+delta)
                          if np.any(delta[i])}
    head.v=list(map(V,base))
    head.col=list(smooth_field(head.col))
    head.prop=list(smooth_field(head.prop))
    head.return_depth=smooth_field(head.return_depth)[:,0]
    mids={tuple(e):count+i for i,e in enumerate(unique)}
    seams=[]
    for a,b in head.seams:
        c=mids[min(a,b),max(a,b)]
        seams.extend(((a,c),(c,b)))
    head.seams=seams
    head.fs=[(int(f[j]),count+int(e[j]),count+len(unique)+k,count+int(e[j-1]))
             for k,(f,e) in enumerate(zip(faces,ids)) for j in range(4)]
