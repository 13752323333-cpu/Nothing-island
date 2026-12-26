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
    """Fit two softer jawlines while preserving the portrait's open eyes."""
    eye = 273.4 if male else 275.3
    def fit(v):
        x,y,z = design(v)
        a = abs(x)
        side = -1 if x<0 else 1
        face = smooth((635-y)/38)
        # A fuller cheekbone rolls into a short round chin. Ease the convex
        # underside back towards the neck in profile without flattening the lips.
        x *= 1-face*smooth((a-16)/19)*(
            (.055 if male else .046)*G(z-308,24)+.047*G(z-326,8))
        x *= 1+.055*G(z-338,4.5)*G(a-13,10)
        y += (1.84*G(z-338,9.8)-1.41*G(z-330,7.2))*G(a,19)*face
        z += 1.36*G(x,12)*G(z-343,5.8)
        z -= (2.25 if male else 2.75)*smooth((z-309)/34)*smooth((648-y)/54)
        y -= 1.43*G(a-36,16)*G(z-294,10)*face
        # Lip volume, the valley above the chin and a shallower vermilion.
        lips = smooth((32-a)/15)*smooth((607-y)/26)
        x *= 1-(.082 if male else .058)*G(z-316,12)*lips
        z += (.32-.143*(z-313.5))*G(z-317,11)*lips
        y += (1.33*G(z-311.4,4.8)-1.18*G(z-319,3.16))*G(x,9)*lips
        # Soften the nasal tip and saddle in the profile. Preserve the small
        # highlight and the transition from the bridge to the inner canthus.
        y += ((2.63 if male else 2.99)*G(z-294,5.95)-.87*G(z-288,7.6))*G(x,6.8)*face
        y -= 1.13*G(z-279,13.5)*G(x,12)*face
        # Lift the outer corner slightly. Both eyelids and the globe use this
        # mapping, so the lathed iris never detaches during a blink.
        orbit = G(z-eye,22)*smooth((a-3)/12)*smooth((67-a)/14)*face
        x += side*.011*(a-33)*orbit
        z -= .014*(a-33)*orbit
        return vec((x,y,z))
    for part in B[0]+B[1]:
        if part.name in ('Bell ear','Tragus'):
            # Soften the spear-like tip, let the helix sweep back, and cup
            # the ear rather than widening the front silhouette.
            for i,p in enumerate(part.v):
                x,y,z = design(p)
                t = smooth((abs(x)-59)/72)
                part.v[i] = vec((x*(1-.055*t), y+6.4*t, z+4.8*t+2.75*sin(pi*t)))
                part.col[i] = mix(part.col[i],lin('f6c5a5'),.24*t)
            continue
        if part.name=='Neck':
            continue
        part.v = [fit(p) for p in part.v]
        for label,key in part.keys.items():
            part.keys[label] = {i:fit(p) for i,p in key.items()}


def gaze(male):
    # Preserve the original portrait's aperture, pupil boundary, highlights
    # and pale lower arc. Let the shaded top of the iris pick up the sky.
    for part in B[1]:
        if part.name!='Iris • Peridot':
            continue
        for i,p in enumerate(part.v):
            ring = i//48
            v = (design(p).z-m.iris_z)/m.iris_rz
            c = part.col[i]
            if 5<=ring<=9:
                c += lin('a3c6d5')*(.049 if male else .043)*G(v+.53,.18)
                c = mix(c,lin('a2cc69' if male else '94b867'),.075*G(v-.31,.19))
            part.col[i] = c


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
                blush = G(a-40,17.8)*G(z-294,10)
                c = mix(c,lin('fd7668' if male else 'ff8e8c'),(.30 if male else .39)*blush)
                c = mix(c,lin('ffb797'),.29*G(a-3,3.1)*G(z-300,1.8))
                c = mix(c,lin('ffd3bd'),.25*G(x,4.7)*G(z-295,4.3))
                c = mix(c,lin('ffe6ce'),.22*G(a-15,12)*G(z-295,8))
                c *= 1-.29*G(z-231-14*G(a,12),21)-.17*G(a-58,11)*G(z-277,37)
                c *= 1-.11*G(a-40,19)*G(z-254,9)
                c *= 1-.18*G(z-334+.48*a,6)
                if abs(x)<15 and 321<z<329 and y<563:
                    c += lin('ffd3bd')*.16*G(x+2.5,4.2)*G(z-325,2)
                part.col[i] = c
        elif part.name=='Nostril':
            part.col = [lin('d7967d')]*len(part.v)
        elif part.name=='Soft brow':
            for i,p in enumerate(part.v):
                x,y,z = design(p)
                # Taper the ends into the temple. Rowan has straighter brows.
                p.z -= m.unit*((1.28 if male else 1.54)-.51*G(abs(x)-36,12))
                p.y += m.unit*(m.surface(x,473-p.z/m.unit)-m.surface(x,z)-.23)
                part.col[i] = mix(lin('997969'),lin('6f5047'),G(abs(x)-30,14)*(.5 if male else .28))
        elif part.name=='Tongue':
            part.col = [mix(c,lin('e78f85'),.21) for c in part.col]


def refine(male):
    gaze(male)
    cut(male)
    porcelain(male)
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
    path = [(s*x,y,z,w,d) for x,y,z,w,d in path]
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
