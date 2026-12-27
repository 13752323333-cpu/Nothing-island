"""The full-length travelers' portrait pass, in the original sculpt coordinates.

Transform all samples of a feature together, including the closed lid, oral
contact and moving eyes. The standalone Muguet 14 portrait stays independent.
"""
from math import cos, sin, tau, pi
from mathutils import Vector as V
import muguet as m
from muguet import B, G, ease_span as smooth, lin, mix, vec
from traveler_body import design


def cut(male):
    """Fit the jawlines and the complete orbit in each facial expression."""
    eye = 273.4 if male else 275.3
    axis = 34.7 if male else 33.8
    shift = -1.99 if male else -.93
    inset = .924 if male else .97
    drop = 1.28 if male else 1.25
    narrow = .103 if male else .056
    span = .952 if male else .973
    target = m.iris_x+shift-(.11 if male else .075)
    def fit(v,iris):
        x,y,z = design(v)
        a = abs(x)
        side = -1 if x<0 else 1
        face = smooth((635-y)/38)
        # A fuller cheekbone rolls into a short round chin. Ease the convex
        # underside back towards the neck in profile without flattening the lips.
        x *= 1-face*smooth((a-16)/19)*(
            (.028 if male else .016)*G(z-308,24)+.037*G(z-326,8))
        x *= 1+.055*G(z-338,4.5)*G(a-13,10)
        y += (1.84*G(z-338,9.8)-1.41*G(z-330,7.2))*G(a,19)*face
        z += 1.36*G(x,12)*G(z-343,5.8)
        z -= (2.25 if male else 2.75)*smooth((z-309)/34)*smooth((648-y)/54)
        z -= (3.55 if male else 1.18)*smooth((z-298)/14)*smooth((646-y)/45)
        x *= 1.-(.032 if male else .026)*G(z-317,14)*smooth((a-21)/19)*face
        y -= 1.43*G(a-36,16)*G(z-294,10)*face
        # Lip volume, the valley above the chin and a shallower vermilion.
        lips = smooth((32-a)/15)*smooth((607-y)/26)
        x *= 1-(.067 if male else .037)*G(z-316,12)*lips
        z += (.32-.143*(z-313.5))*G(z-317,11)*lips
        y += (1.33*G(z-311.4,4.8)-1.18*G(z-319,3.16))*G(x,9)*lips
        # Soften the nasal tip and saddle in the profile. Preserve the small
        # highlight and the transition from the bridge to the inner canthus.
        y += ((1.98 if male else 2.25)*G(z-294,5.95)-.87*G(z-288,7.6))*G(x,6.8)*face
        y -= 1.13*G(z-279,13.5)*G(x,12)*face
        # Keep a slightly rounder, more open eye for Muguet. Rowan's
        # shorter aperture and inset centres soften the wide-eyed stare.
        # Map the entire socket, both lid margins and the blink keys together.
        u = (a-axis)/17.5
        h = z-eye
        orbit = smooth((32-abs(h))/14)*smooth((a-1)/14)*smooth((69-a)/14)*face
        # Shape the actual opening under the lid. A round inner return
        # hugs the cornea, while the outer arcs converge on a diagonal.
        nasal = smooth((-u-.34)/.64)
        temple = smooth((u-.48)/.47)
        tail = smooth((u-.81)/.36)
        dz = drop+(.38-.27*u)*u-narrow*h-(2.21 if male else .32)*tail
        dx = shift+(inset-1)*(a-axis)
        dx += (.67 if male else .98)*nasal-1.38*tail
        if not iris:
            dx += temple*(.32*G(h+4,4.3)-.64*G(h-1.91,4.72))
            dx += nasal*(.87*G(h-1,5.2)-.78*G(h-5,3.1))
            dz += .85*nasal*G(h,4.5)-.28*temple*G(h,4.5)
        # The iris is a little nearer the nose than the lid centre. Conform
        # the re-centred cap to the depth of the sclera even on side glances.
        if iris:
            delta = target+(a-m.iris_x)*span-a-dx
            y += .347*delta+.012*delta*(2*(a-32)+delta)
            dx += delta
        x += side*dx*orbit
        z += dz*orbit
        return vec((x,y,z))
    for part in B[0]+B[1]:
        if part.name in ('Bell ear','Tragus'):
            # Soften the spear-like tip, let the helix sweep back, and cup
            # the ear rather than widening the front silhouette.
            for i,p in enumerate(part.v):
                x,y,z = design(p)
                t = smooth((abs(x)-59)/72)
                part.v[i] = vec((x*(1-.055*t), y+6.4*t, z+4.8*t+2.75*sin(pi*t)))
                rim = G(z-275,4.6)
                shade = G(abs(x)-79,27)*G(z-288,13.7)
                tone = mix(part.col[i],lin('f5aa88'),.19*t)
                part.col[i] = tone*(.82-.537*shade+.09*rim)
            continue
        if part.name=='Neck':
            continue
        iris = part.name in ('Iris • Peridot','Corneal light')
        part.v = [fit(p,iris) for p in part.v]
        for label,key in part.keys.items():
            part.keys[label] = {i:fit(p,iris) for i,p in key.items()}
    # Keep the model-space fibre bake centred on the fitted cap.
    m.iris_x = target
    m.iris_z += drop
    m.iris_rx *= span
    m.iris_rz *= 1.-narrow


def glint(part):
    """Reshape the reflection on the curved cap, in every expression."""
    main = len(part.v)>80
    def shine(points):
        middle = sum(points,V((0,0,0)))/len(points)
        for p in points:
            x,y,z = design(p)
            scale = .847 if main else .68
            a = x+(scale-1)*(x-middle.x/m.unit)
            if not main and 473-middle.z/m.unit<m.iris_z-4:
                a += .98
            b = z+(scale-1)*(z-473+middle.z/m.unit)+(.64 if main else .74)
            p[:] = vec((a,y+m.cornea(a,b)-m.cornea(x,z),b))
    shine(part.v)
    for key in part.keys.values():
        shine(key.values())
    for i,c in enumerate(part.col):
        part.col[i] = mix(c,lin('fffef4'),.79 if main else .24)


def gaze(male):
    """Layer the iris from the shaded limbus through to the lit lower arc."""
    # Use the rings of the corneal cap, independent of the head's proportions.
    # Keeping the pupil on whole rings avoids a jagged edge on side glances.
    green = lin('70b435' if male else '629054')
    honey = lin('bcf350' if male else 'e4db85')
    still = lin('24351a' if male else '243532')
    for part in B[1]:
        if part.name=='Corneal light':
            glint(part)
        elif part.name=='Sclera':
            for i,p in enumerate(part.v):
                v = (design(p).z-m.iris_z)/m.iris_rz
                u = (abs(design(p).x)-m.iris_x)/17.49
                shade = .45*smooth((.17-v)/.88)+.17*smooth((u-.43)/.54)
                part.col[i] = mix(part.col[i],lin('965445'),shade)
        elif part.name=='Iris • Peridot':
            for i,p in enumerate(part.v):
                ring,j = divmod(i,48)
                angle = tau*j/48
                v = (design(p).z-m.iris_z)/m.iris_rz
                if ring<4:
                    c = mix(lin('192219'),still,.25+.47*v)
                    c += lin('89a796')*.086*G(v+.19,.197)
                    c = mix(c,green,.215*smooth((v-.061)/.401))
                else:
                    c = mix(still,green,smooth((v+.36)/.86))
                    c = mix(c,honey,.82*smooth((v-.21)/.61))
                    c *= 1+.111*sin(11*angle+.12*ring)+.097*sin(19*angle+.26*ring)
                    # A narrow amber collar and outer olive ring frame the
                    # fibres. The upper arc reflects the cool sky under the lid.
                    c += lin('ecb95e')*.165*G(ring-5.5,1.13)*G(v-.42,.29)
                    c += lin('afcfcc')*(.065 if male else .086)*G(ring-7,1.92)*G(v+.54,.19)
                    if ring==4:
                        c = mix(c,still,.86 if male else .55)
                    if ring>=9:
                        edge = mix(lin('20191a'),lin('46462d'),smooth((v+.42)/1.42))
                        c = mix(c,edge,(.275,.94,1.)[ring-9])
                        c = mix(c,honey,.254*smooth((v-.24)/.66))
                part.col[i] = c
                part.prop[i] = (.18,0,.176+.169*max(0.,v))


def porcelain(male):
    for part in B[0]:
        if part is m.head:
            for i,p in enumerate(part.v):
                x,y,z = design(p)
                a = abs(x)
                if y>627:
                    continue
                c = part.col[i]
                # Local colour carries the contact shadows of the fringe,
                # under-eye roll and chin through to the real-time albedo.
                # Carry the peach midtone into the jaw and the centre of the
                # face without flattening the shadows along the hairline.
                blush = G(a-38,17.9)*G(z-296,12.1)
                tint = lin('ffb18b' if male else 'ffbc99')
                c = mix(c,tint,.126*G(z-292,42))
                c *= 1.+lin('fffdfc')*.028*G(z-294,28)
                c[1:] *= (.858,.756)
                c = mix(c,lin('ff6c55' if male else 'ff7061'),(.391 if male else .491)*blush)
                c = mix(c,lin('ffd4bb'),.153*G(a-14,10)*G(z-294,7))
                # A small bounced highlight sits just above the warm nostril
                # shadow. Keeping them separate gives the nose real relief.
                nose = G(x,6.15)*G(z-295.9,6.4)
                c = mix(c,lin('f08868' if male else 'ff9a85'),(.495 if male else .37)*nose)
                c *= 1.-(.46 if male else .21)*G(x-2.3,3.15)*G(z-297.4,5.1)
                c = mix(c,lin('c86957'),.38*G(x,4.63)*G(z-298.1,2.9))
                c = mix(c,lin('ad6551'),.45*G(a-2.,1.93)*G(z-299.95,1.92))
                c = mix(c,lin('ffae8f'),.41*G(x,3.96)*G(z-293.1,3.64))
                c *= 1.-(.203 if male else .082)*G(x-1.32,3.8)*G(z-295.8,3.7)
                c += lin('ffb68b')*.82*G(x+1.9,1.57)*G(z-294.4,1.91)
                c *= 1-.442*G(z-237-14*G(a,12),20)-.241*G(a-58,12)*G(z-277,37)
                c *= 1-.11*G(a-37,22)*G(z-254,9)
                lid = G(a-32,17)*G(z-264-.018*(a-32)**2,4.2)
                c = mix(c,lin('954e39'),.28*lid)
                c = mix(c,lin('c8725e'),.16*G(a-31,14)*G(z-291,2.7))
                c *= 1-.185*G(z-335+.48*a,6.6)
                c *= 1-.39*G(a-35,15)*G(z-319,13)
                c *= 1-.81*G(x,14)*G(z-(311.4 if male else 314),4.3)*smooth((y-554)/6)
                if abs(x)<15 and 321<z<329 and y<563:
                    c += lin('ffd3bd')*.16*G(x+2.5,4.2)*G(z-325,2)
                part.col[i] = c
        elif part.name=='Nostril':
            part.col = [lin('b4786a')]*len(part.v)
        elif part.name in ('Chestnut lashes','Waterline'):
            lid_margin(part, male)
        elif part.name=='Soft brow':
            for i,p in enumerate(part.v):
                x,y,z = design(p)
                # Taper the ends into the temple. Rowan has straighter brows.
                p.z -= m.unit*((4.24 if male else 2.5)-.51*G(abs(x)-36,12))
                p.y += m.unit*(m.surface(x,473-p.z/m.unit)-m.surface(x,z)-.23)
                part.col[i] = mix(lin('997969'),lin('6f5047'),G(abs(x)-30,14)*(.5 if male else .28))
        elif part.name=='Tongue':
            part.col = [mix(c,lin('a62c39'),.34) for c in part.col]
        elif part.name=='Silk lash':
            part.col = [lin('3d201b')]*len(part.v)
            root = sum(part.v[:7],V())/7
            fan = smooth((abs(root.x)/m.unit-38)/9)
            for points in (part.v,part.keys['Blink']):
                # Shorten the spine, retaining the natural taper of each ring.
                base = sum((points[k] for k in range(7)),V())/7
                for i in range(0,len(points),7):
                    centre = sum((points[i+k] for k in range(7)),V())/7
                    aim = V((mix(base.x,centre.x,.57+.16*fan),
                             mix(base.y,centre.y,.51),
                             mix(base.z,centre.z,.69)-m.unit*(.41+.49*fan)*i/56))
                    for k in range(i,i+7):
                        points[k] = aim + (points[k]-centre)*.81


def lid_margin(part, male):
    """Follow the sculpted lid. Both arcs end on the same cross section."""
    upper = part.name=='Chestnut lashes'
    for i in range(0,len(part.v),8):
        centre = sum(part.v[i:i+8],V())/8
        x,y,z = design(centre)
        side = -1 if x<0 else 1
        j = 32-i//8
        t = 1.-j/32
        if upper:
            roll = smooth((t-.58)/.30)
            pigment = mix(lin('dfac95'),lin('291513'),smooth((t-.04)/.222))
            width = .74+.21*smooth(t/.34)+.334*roll
        else:
            roll = smooth((t-.706)/.245)
            pigment = mix(lin('e8b79a'),lin('42211b'),roll)
            width = 1.+3.98*roll
        for k in range(8):
            p = part.v[i+k]
            # Dark at the roots, soft chestnut where the rounded return
            # meets the cheek. Mirror the colour with the lower half-ring.
            angle = tau*k/8+pi/2
            radial = side*(1 if upper else -1)*cos(angle)
            edge = smooth((radial+.63)/1.57)*smooth((6-j)/5)
            col = mix(lin('331916'),pigment,smooth(j/4))
            part.col[i+k] = mix(col,lin('884236'),(.222 if upper else .344)*edge)
            p[:] = centre+(p-centre)*width
            p.y -= (.52 if upper else 1.46)*m.unit*roll
            if j<7:
                end = 3.19 if male else 2.67
                outer = end-(.204 if upper else .399)*j+.32*G(j,2.24)
                inner = 1.48+(.062 if upper else -.196)*j+.67*smooth(j/4)
                dx = max(.35,outer)*radial if radial>0 else inner*radial
                tip = vec((x+side*dx,y-1.86+1.12*dx+1.32*sin(angle),z))
                p[:] = mix(p,tip,smooth((7-j)/5))


def join_lids(male):
    """One continuous rim with common normals and a single closed pose."""
    uppers = [p for p in B[0] if p.name=='Chestnut lashes']
    lowers = [p for p in B[0] if p.name=='Waterline']
    assert len(uppers)==len(lowers)==2
    for top,bottom in zip(uppers,lowers):
        n = len(top.v)
        assert n==len(bottom.v)==33*8
        # Reuse the nose and temple rings, reversing the lower arc. Open
        # the UV strip only at the inner corner, away from the dark return.
        guide = [design(sum((top.keys['Blink'][i+k] for k in range(8)),V())/8)
                 for i in range(0,n,8)]
        mapping = [(-k)%8 for k in range(8)]+list(range(n,2*n-16))
        mapping += [n-8+(-k)%8 for k in range(8)]
        for src,dst in [(bottom.v,top.v),(bottom.col,top.col),(bottom.prop,top.prop)]:
            dst.extend(src[8:-8])
        top.fs.extend(tuple(mapping[i] for i in f) for f in bottom.fs)
        top.seams.extend((mapping[a],mapping[b]) for a,b in bottom.seams)
        top.seams.extend((i,(i+1)%8) for i in range(8))
        # Ease the outermost five rings around the turn, including the
        # join itself, so the lower margin rolls into the upper lashes.
        for _ in range(6):
            shifts = {}
            for k in range(8):
                row = list(range(22*8+k,n,8))
                row += [mapping[j*8+(-k)%8] for j in range(31,21,-1)]
                for a,b,c in zip(row,row[1:],row[2:]):
                    strength = .305 if n-24<=b<n or b>=2*n-32 else .173
                    shifts[b] = top.v[b]+strength*(top.v[a]+top.v[c]-2*top.v[b])
            for i,p in shifts.items():
                top.v[i] = p
        # Flatten the aperture towards the sculpted crease. The mapping
        # stays monotone through a blink, preserving the order of the two
        # margins and retaining a thin band of upper lashes at full closure.
        closed = top.keys['Blink']
        for i,p in enumerate(top.v):
            x,y,z = design(p)
            a = abs(x)
            j = next((k for k in range(1,33) if a<=abs(guide[k].x)),32)
            left,right = guide[j-1],guide[j]
            q = (a-abs(left.x))/(abs(right.x)-abs(left.x))
            y0 = mix(left.y,right.y,q)+max(0,a-abs(right.x))
            # A single parabola avoids a change of tangent at the temple
            # when the two curves are only a fraction of a pixel apart.
            u = (a-(32.8 if male else 33.2))/16.5
            z0 = (277.74 if male else 279.94)-(.94 if male else .58)*u-1.71*u*u
            h = z-(274.7 if male else 276.6)
            depth = y0+.61*(y-y0-.0102*h*h)+.91*smooth(h/8)
            closed[i] = vec((x,depth,z0+.62+.027*h+.00034*h**3))
        B[0].remove(bottom)


def refine(male):
    # Join the margins themselves to form the temporal corner.
    if not male:
        ends = [p for p in B[0] if p.name=='Silk lash'][4::5]
        B[0][:] = [p for p in B[0] if p not in ends]
    gaze(male)
    # A reflection is already modelled on each cornea. Reduce the broad
    # studio reflection over the pupil so it retains its forest-green core.
    m.mats[1].node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value = .106
    cut(male)
    porcelain(male)
    join_lids(male)
    hairline(male)
    if not male:
        waves()


def hairline(male):
    for part in B[2]:
        if part.name=='Veil • fringe':
            continue
        for i,p in enumerate(part.v):
            x,y,z = design(p)
            # Soften the exposed root parting behind the forelock, and
            # graduate the hair from bright silver to a cool inner shadow.
            if part.name=='Crown • lining':
                p.z += m.unit*5.4*G(z-158,24)*G(y-640,74)
                p.y += m.unit*3.2*G(y-705,18)*G(z-222,50)
            if part.name in ('Parted fringe','Soft fringe'):
                p.z += m.unit*1.84*G(z-252,23)*G(x,18)
            col = part.col[i]
            low = smooth((z-238)/82)*smooth((y-596)/67)
            col = mix(col,lin('837e87'),.24*low)
            part.col[i] = col*(1.036-.094*G(z-151,19))
    # Tapered surface strands break up the broad fringe in the game mesh.
    for s in (-1,1):
        m.ribbon('Crown accent',[(5,591,151,.05,.08),(23,555,168,1.61,.65),
                 (31,540,186,1.5,.73),(36,536,211,1.21,.57),(39,541,226,1.06,.46),
                 (51,558,244+s*2,.45,.23),(55,573,251+s*2,.035,.035)],s,1.24,23)
        m.ribbon('Cheek sweep',[(58,588,226,.08,.05),(66,594,244,1.65,.64),
                 (68,599,266,1.64,.72),(60,591,284,1.36,.59),
                 (47,585,298 if male else 306,.036,.05)],s,1.19,20)
    m.ribbon('Soft fringe',[(-5,582,157,.05,.03),(-11,546,178,1.24,.32),
             (-13,533,195,1.58,.62),(-10,532,220,1.16,.49),(-3,538,240,.86,.43),
             (8,552,258,.05,.03)],1,1.21,24)


def waves():
    # The long strands split at the nape and end just behind the arms.
    # Leave an open channel down the spine between the two wing sockets.
    for s in (-1,1):
        for strand in range(7):
            u = strand/6
            phi = 2.18*strand+s*.56
            ztip = 426+29*sin(phi)+32*u
            width = 10.5+3.7*cos(phi)
            a = 17+48*u
            b = 50+41*u
            path = [
                (a,681-17*u,244+5*sin(phi),.7,.23),
                (a+1,705-38*u,266,width*.82,5.4),
                (a+5,709-37*u,288,width*1.18,7.65),
                (a+12,700-26*u,312,width*1.31,6.55),
                (b+3.6*sin(phi),678+6*sin(phi),343,width*1.16,6.21),
                (b+9+7*cos(phi),666+17*u+6*sin(phi),367,width,5.22),
                (b+6+7*sin(phi),666+21*u,381+(ztip-410)*.36,width*.92,4.8),
                (b+3+11*cos(phi),666+17*u+5*cos(phi),ztip-27,width*.66,3.85),
                (b+11+16*cos(phi),670+14*u+8*sin(phi),ztip-10,width*.31,1.8),
                (b+13+21*cos(phi),671+12*u+11*sin(phi),ztip,.07,.06)]
            wave(s,path,phi,.95+.087*sin(phi))
        for j in range(3):
            k = j+(.4 if s<0 else -.1)
            wave(s,[(58,682,268,.05,.04),(66+5*k,674,289,3,1.6),
                    (71+5*k,667,315,4,1.43),(89+4*k,668,343+6*k,3.1,1.28),
                    (104+4*k,674,376+4*k,2.63,1.09),(98+6*k,683,401+9*k,2.1,.84),
                    (105+9*k,676,420+10*k,.96,.46),(123+6*k,669,432+10*k,.04,.02)],
                 1.81*k,1.12,8)
    # The loose lock that balances the braid crosses in front of the shoulder.
    m.ribbon('Loose silk',[(61,626,279,.25,.12),(67,625,304,7.1,3.1),
             (61,607,330,9,3.25),(52,583,353,8.1,2.98),(51,576,377,7,2.5),
             (64,573,404,6.3,2.04),(63,577,425,4.2,1.8),(46,586,443,.13,.07)],-1,1.067,30)
    m.ribbon('Cheek sweep',[(63,624,282,.13,.12),(64,607,315,2.68,.96),
             (49,582,343,2.31,.98),(39,573,369,1.8,.82),
             (56,571,396,1.21,.57),(61,577,411,.04,.06)],-1,1.13,26)


def wave(s,path,phase,tone,n=12):
    def trail(x,y,z,w,d):
        outer = smooth((x-84)/27)*smooth((z-357)/65)
        return s*x,y+19.5*outer,z-6.*outer,w,d
    path = [trail(*p) for p in path]
    m.guide(path,'Long wave')
    part = m.Part(2,'Long wave')
    part.steps = n
    part.influences = []
    grid = []
    for i in range(31):
        t = i/30
        centre = m.flowing(path,t)
        x,y,z,w,d = centre
        axis = V((m.flowing(path,t+.002)-m.flowing(path,t-.002))[:3]).normalized()
        angle = s*(.61*sin(6.3*t+phase)+.13)
        front = V((sin(angle),-cos(angle),0))
        cross = front.cross(axis).normalized()
        normal = axis.cross(cross).normalized()
        ring = []
        for j in range(n):
            a = tau*j/n
            p = V((x,y,z))+cross*(cos(a)*w)+normal*(d*(sin(a)-.53*cos(a)**2))
            col = m.satin(t,a,p)*tone
            col = mix(col,lin('dddcd6'),.27+.11*sin(4*a+t))
            ring.append(part.pt(p,col,(.343,0,.053)))
            f = smooth((z-311)/69)
            part.influences.append({'Head':1-f,'Chest':f})
        grid.append(ring)
    part.strip(grid)
