"""Continuous fairy surface, from the neck to the fingertips and soles.

The pearly mantle, limbs and digits share their border vertices.
The standing pose is built in the same design coordinates as muguet.py.
"""
from math import cos, sin, pi, tau, sqrt, radians
from collections import Counter

from mathutils import Vector as V
import muguet as m
from muguet import G, ease_span, lin, mix, unit

GROUND = 1105
BOY = '--male' in m.args
PALM = (196, 607)
FOOT = (62, 637)
TOE_ANGLE = radians(8)
FINGERS = ('Index', 'Middle', 'Ring', 'Little')
TOES = ('Hallux', 'Second', 'Third', 'Fourth', 'Fifth')
GOLD = 'e5c17b'
SALMON = 'ed9d89'
CLOTH = (.78, 0., .038)
DERMIS = (.5, 0., .07)
THREAD = (.445, .58, .049)

def side(s):
    return '.L' if s > 0 else '.R'


def design(v):
    return V((v.x / unit, 632 + v.y / unit, 473 - v.z / unit))


def scale_body(p, arm=False):
    """Map a full-scale maquette into the portrait, about 3.6 heads tall."""
    x, y, z = p
    if arm:
        shorten = max(0.,z-437)
        z -= .191*shorten
        x -= (1 if x>0 else -1)*.077*shorten
    a = ease_span((z-320)/64)
    k = 1-(.208 if BOY else .266)*a
    return V((x*k,632+(y-632)*k,z-(.284 if BOY else .336)*max(0,z-342)))


SOLE = scale_body((0,632,GROUND)).z


def blend(first, second, t):
    t = ease_span(t)
    if t < .0001:
        return {first: 1.}
    if t > .9999:
        return {second: 1.}
    return {first: 1 - t, second: t}


def torso_weights(z):
    if z < 352:
        return blend('Head', 'Neck', (z - 318) / 34)
    if z < 396:
        return blend('Neck', 'Chest', (z - 352) / 44)
    if z < 497:
        return {'Chest': 1.}
    if z < 551:
        return blend('Chest', 'Spine', (z - 497) / 54)
    return blend('Spine', 'Hips', (z - 551) / 48)


def arm_weights(z, s):
    tag = side(s)
    if z < 454:
        return blend('Clavicle' + tag, 'UpperArm' + tag, (z - 388) / 66)
    if z < 620:
        return blend('UpperArm' + tag, 'Forearm' + tag, (z - 525) / 59)
    return blend('Forearm' + tag, 'Hand' + tag, (z - 648) / 39)


def leg_weights(z, s):
    tag = side(s)
    if z < 720:
        return blend('Hips', 'Thigh' + tag, (z - 557) / 155)
    if z < 970:
        return blend('Thigh' + tag, 'Shin' + tag, (z - 788) / 84)
    return blend('Shin' + tag, 'Foot' + tag, (z - 1033) / 43)


def hand_point(s, u, v, z):
    # Palm plane is oblique to the leg. Positive v is the back of the hand.
    return V((s * (PALM[0] + .53*u + .848*v), PALM[1] + .848*u - .53*v, z))


def foot_point(s, x, y, z):
    a = TOE_ANGLE
    return V((s * (FOOT[0] + x*cos(a) - (y-FOOT[1])*sin(a)),
              FOOT[1] + x*sin(a) + (y-FOOT[1])*cos(a), z))


def link_loops(part, a, b):
    assert len(a) == len(b)
    part.strip([a, b])


def split_roots(part, across, top, bottom, dividers, create):
    """Divide an oval hand or forefoot into closed, edge-sharing digit roots."""
    result = []
    for k in range(across+1):
        if k not in dividers:
            a, b = top[2*k], bottom[2*k]
            dividers[k] = [a] + [create(a, b, j/4) for j in (1, 2, 3)] + [b]
        if k == 0:
            continue
        rim = (top[2*k-2:2*k] + dividers[k][:-1] +
               [bottom[2*k], bottom[2*k-1]] + dividers[k-1][:0:-1])
        assert len(rim) == 12 and len(set(rim)) == 12
        result.append(rim)
    return result


class Body:
    def __init__(self, male):
        self.male = male
        self.base = m.Part(3, 'Traveler • continuous dressed body')
        self.base.influences = []
        self.base.skin = []
        self.arms = set()
        self.joints = {}
        self.shell = lin('fff9e2' if male else 'fffaea')
        self.sage = lin('95aa82')
        self.tone = lin('ffdec4' if male else 'ffe1d1')
        self.construct()

    def vertex(self, pos, tint, weights, finish=CLOTH, skin=0.):
        self.base.influences.append(weights)
        self.base.skin.append(float(skin))
        return self.base.pt(pos, tint, finish)

    def flesh(self, pos, weights, rose=0., shade=1.):
        return self.vertex(pos, shade * mix(self.tone, lin(SALMON), rose), weights, DERMIS, 1)

    def point(self, i):
        return design(self.base.v[i])

    def seam(self, ring):
        self.base.seams.extend(zip(ring, ring[1:] + ring[:1]))

    def bridge(self, rim, ring):
        link_loops(self.base, rim, ring)

    def cap(self, rim, pos, tint, weights, skin=1.):
        # Use a fan of quads around the tip, with no doubled pole vertices.
        assert len(rim) % 2 == 0
        centre = self.vertex(pos, tint, weights, DERMIS if skin else CLOTH, skin)
        for j in range(0, len(rim), 2):
            self.base.fs.append((centre, rim[j], rim[j+1], rim[(j+2) % len(rim)]))
        self.seam(rim)

    def divide(self, a, b, f, weights):
        p = self.point(a).lerp(self.point(b), f)
        return self.flesh(p, weights, .22, .93)

    def construct(self):
        # The uppermost rows match the underside of the original portrait.
        neck = next(p for p in m.B[0] if p.name == 'Neck')
        m.B[0].remove(neck)
        # z, half width, front, back. Each armhole omits an 8-by-4 patch.
        rows = [(305,25,598,657), (329,21,597,650), (346,20,599,647),
                (359,23,599,649), (372,29,596,654), (385,51,593,666),
                (396,63,590,674), (414,66,585,678), (433,65,582,679),
                (451,64,581,680), (474,62,582,679), (501,57,587,677),
                (524,55,589,675), (546,59,587,676), (572,68,582,683),
                (594,75,580,688), (610,79,579,692), (624,80,580,697)]
        grid = []
        for i, (z, width, front, back) in enumerate(rows):
            if self.male:
                # Keep the shirt straight into the hips and ease the two legs apart.
                width += 7.7*G(z-518,46)+2.3*G(z-596,30)
            r = []
            for j in range(48):
                if 5 < i < 9 and 8 < j%24 < 16:
                    r.append(None)
                    continue
                a = tau*j/48
                s = 1 if j <= 24 else -1
                f = cos(a)
                x = width*sin(a)
                y = (front+back)/2 - ((back-front)/2)*f
                zz = z + 8*(1-G(abs(x),39))*G(z-615,24)
                zz -= 4*abs(sin(a))*G(z-392,25)
                weights = torso_weights(zz)
                if zz >= 570:
                    # Share the arc of the hip across several rows above the
                    # leg bifurcation. At the centre both thighs contribute.
                    q = ease_span((zz-557)/155)
                    fwd = .5+.5*ease_span(abs(x)/25)
                    weights = {'Hips':1-q,'Thigh'+side(s):fwd*q,'Thigh'+side(-s):(1.-fwd)*q}
                if abs(x) > 38 and 4 <= i <= 9:
                    weights = blend('Chest', 'Clavicle'+side(s), (abs(x)-38)/32)
                p = (x,y,zz)
                pearl = ease_span((zz-362+10*cos(5*a))/48)
                sheen = 1.-.13*(1-cos(7*a-.008*z))*.5
                shade = .98-.417*G(z-333,20)
                col = mix(self.tone*shade,self.shell*sheen,pearl)
                if self.male:
                    pearl = ease_span((zz-358-38*max(f,0.)**9)/19)
                    col = mix(self.tone*shade,self.shell*sheen,pearl)
                    if z>=572:
                        col = self.sage*(.97+.055*cos(7*a+.032*z))
                idx = self.vertex(p,col,weights,(.51+.13*pearl,0,.065),1.-pearl)
                r.append(idx)
            if grid:
                prev = grid[-1]
                for j in range(48):
                    if 5 < i <= 9 and 8 <= j%24 < 16:
                        continue
                    k = (j+1)%48
                    self.base.fs.append((prev[j],prev[k],r[k],r[j]))
                self.base.seams.append((prev[24],r[24]))
            grid.append(r)
        self.cap(grid[0], (0,627,304), self.tone, {'Head':1})
        for i in (5,9,13):
            self.seam(grid[i])
        crotch = []
        for j in range(1,8):
            t = j/8
            crotch.append(self.vertex((0,638.5+58.5*cos(pi*t),624+28*sin(pi*t)**.88),
                                      (self.sage if self.male else self.shell)*.77,
                                      {'Hips':.56,'Thigh.L':.22,'Thigh.R':.22}))
        for s in (1,-1):
            armhole = ([grid[5][s*j] for j in range(8,16)] +
                       [grid[j][s*16] for j in range(5,9)] +
                       [grid[9][s*j] for j in range(16,8,-1)] +
                       [grid[j][s*8] for j in range(9,5,-1)])
            start = len(self.base.v)
            self.arm(s, armhole)
            self.arms.update(range(start,len(self.base.v)))
            thigh = [grid[-1][s*j] for j in range(25)] + crotch
            self.leg(s, thigh)
        self.check()

    def check(self):
        part = self.base
        assert len(part.v) == len(part.influences) == len(part.skin)
        edges = Counter()
        for f in part.fs:
            assert len(f) == len(set(f)) == 4 and None not in f
            edges.update(tuple(sorted((a,b))) for a,b in zip(f, f[1:]+f[:1]))
        bad = [e for e,count in edges.items() if count != 2]
        assert not bad, bad[:10]
        # A sphere's Euler characteristic also catches unused vertices and holes.
        assert len(part.v) - len(edges) + len(part.fs) == 2
        print('CONTINUOUS BODY', len(part.v), 'vertices', len(part.fs), 'quads', flush=True)

    def arm(self, s, rim):
        self.seam(rim)
        # Continuous deltoid, inside elbow and wrist. Last column tilts the ring.
        rows = [(71,633,416,15,28,32),(82,633,421,21,26,28),
                (94,633,434,22.3,24.7,15),(101,633,451,22.9,24.2,9),
                (111,633,475,21.4,23.3,7),(121,633,505,19.4,21,6),
                (130,633,535,17.8,19,5), (134,633,548,17,18,4),
                (136,632,555,16.9,17.5,4), (138,630,563,17.5,18,4),
                (142,627,578,18.7,18.6,4)]
        rows += [(147,625,587,19,19,4), (152,622,601,18.6,18.7,4),
                 (157,619,617,16.3,16,4), (163,616,636,14.5,14,4),
                 (168,613,650,13,12.3,3), (171,611,661,12.7,11.9,3),
                 (174,610,668,13.6,12.1,3)]
        if self.male:
            rows[2:4] = [(94,633,434,24.7,27.,15),(100,633,447,26,27.4,10),
                         (103,633,455,26.1,27,9),(104,633,458,25.6,26.6,9),
                         (104,633,458.6,22.4,23.1,9),(106,633,463,22.1,23.,9)]
        for i,(cx,cy,z,w,d,tilt) in enumerate(rows):
            ring = []
            for j in range(24):
                a = tau*(j-4)/24
                px = cx + 13*ease_span((z-535)/131)
                inner = max(0.,-cos(a))**2
                armpit = (12.4,11.9,5.3,1.77)[i]*inner if i<4 else 0.
                under = (3.2,3.5,.2,0.)[i]*inner if i<4 else 0.
                p = (s*(px + w*cos(a)+armpit), cy+d*sin(a),
                     z-tilt*cos(a)-under + sin(a)*G(z-555,19)*1.9)
                weights = arm_weights(p[2],s)
                if self.male and z<=458.6:
                    edge = ease_span((z-446)/9)
                    colour = mix(self.shell,lin('c9d7a6'),edge)*(.98+.047*sin(5*a))
                    ring.append(self.vertex(p,colour,weights))
                else:
                    ring.append(self.flesh(p,weights,.18*G(z-556,18)+.13*G(z-662,14),1.-.09*G(i,2)))
            self.bridge(rim, ring)
            if i == len(rows)-1:
                self.seam(ring)
            rim = ring
        self.hand(s, rim)

    def hand(self, s, rim):
        label = 'Hand'+side(s)
        w = {label:1.}
        rows = [(676,14.7,10.9,-1), (685,17.4,10.4,-.8), (696,18,8.5,.2),
                (704,18.8,7.5,1.8), (711,18.7,6.7,2.4)]
        grid = []
        for n,(z,rx,ry,cx) in enumerate(rows):
            ring = []
            for j in range(24):
                if n == 1 and j > 20:
                    ring.append(None)
                    continue
                if j <= 8 or 12 <= j <= 20:
                    t = (j-4)/4 if j<=8 else (16-j)/4
                    u = t*rx
                    v = (1 if j<=8 else -1) * ry*sqrt(1-.61*t*t)
                else:
                    a = pi*(j-8 if j <= 12 else j-20)/4
                    h = 1 if j<=12 else -1
                    u = h*(rx+sin(a)*rx*.14)
                    v = h*ry*cos(a)*.6245
                u += cx
                zz = z - 1.8 + 4*(u/22)**2 + .09*u
                if n == 0:
                    # Rotate into the palm gradually instead of creasing the wrist.
                    pos = hand_point(s,u,v,zz)
                    pos = self.point(rim[j]).lerp(pos,.73)
                else:
                    pos = hand_point(s,u,v,zz)
                ring.append(self.flesh(pos, arm_weights(z,s), .092+.19*G(z-710,6)))
            for j in range(24):
                if n in (1,2) and j>=20:
                    continue
                k = (j+1)%24
                self.base.fs.append((rim[j],rim[k],ring[k],ring[j]))
            self.base.seams.append((rim[12],ring[12]))
            grid.append(ring)
            rim = ring
        thumb = (grid[0][20:]+[grid[0][0],grid[1][0],grid[2][0]]+
                 grid[2][23:19:-1]+[grid[1][20]])
        self.seam(thumb)
        thumb_rows = [(-24.3,-2.6,690,7.1), (-27.9,-4.8,694.3,6.1), (-30,-6.6,699.4,5.8),
                      (-31.4,-8.6,703.7,5.5), (-32.5,-10.1,708,5),(-32.9,-10.5,711,3.9),
                      (-33,-10.9,712.4,2.4)]
        bone = 'Thumb'+side(s)
        self.joints[bone] = (label, hand_point(s,-15,-4,687), hand_point(s,-33,-11,713))
        for i,(u,v,z,r) in enumerate(thumb_rows):
            ring = []
            start = V(thumb_rows[max(i-1,0)][:3])
            end = V(thumb_rows[min(i+1,len(thumb_rows)-1)][:3])
            tangent = (end-start).normalized()
            front = tangent.cross(V((0,1,0))).normalized()
            lateral = front.cross(tangent).normalized()
            for j in range(12):
                a = tau*(j-2)/12
                # The thumb exits through the u-negative side of the palm.
                point = V((u,v,z))+front*(r*cos(a))+lateral*(r*.895*sin(a))
                p = hand_point(s,*point)
                ring.append(self.flesh(p,blend(label,bone,(i+1)/3),.18+.24*G(i-6,2)))
            self.bridge(thumb,ring)
            thumb = ring
        self.cap(thumb,hand_point(s,-33,-11,713.2),lin('ffbba7'),{bone:1})
        nail = m.orb(3,'Pearl nail',(0,632,473),(2.8,.84,3.05),'ffddc8',8,4,(.37,0,.05))
        for j,p in enumerate(nail.v):
            x,y,dz = p/unit
            nail.v[j] = m.vec(hand_point(s,-35.2+.65*x-.19*dz,-8.23+.75*x-.25*dz+y,707.6+dz))
        nail.follows = {bone:1}
        top = rim[:9]
        bottom = rim[20:11:-1]
        ends = {0:[rim[0]]+rim[23:19:-1], 4:rim[8:13]}
        roots = split_roots(self.base,4,top,bottom,ends,lambda a,b,t:self.divide(a,b,t,w))
        for k,root in enumerate(roots):
            self.seam(root)
            u0 = (-12.,-2.45,7.2,16.65)[k]
            length = (33.,37.,34.,26.)[k]
            z0 = (710.3,709.7,710.5,713.7)[k]
            spread = (-5.75,-1.9,1.68,5.5)[k]
            rad = (4.91,4.98,4.55,3.79)[k]
            bone = FINGERS[k]+side(s)
            def centre(t):
                return u0+spread*(t**.84), .4-6.85*t*t-.5*k, z0+length*t
            self.joints[bone] = (label, hand_point(s,*centre(0)), hand_point(s,*centre(1)))
            for t,scale in ((.11,.98),(.27,.95),(.43,.89),(.52,.98),(.61,.92),(.77,.86),
                            (.87,.85),(.94,.74),(.985,.44)):
                u,v,z = centre(t)
                ring = []
                for j in range(12):
                    a = tau*(j-1)/12
                    r = rad*scale
                    pos = hand_point(s,u+r*sin(a),v+r*cos(a),z+.36*r*cos(a)*t)
                    ring.append(self.flesh(pos,blend(label,bone,t*4),.14+.28*t**3+.06*G(t-.52,.11)))
                self.bridge(root,ring)
                root = ring
            self.cap(root,hand_point(s,*centre(1.006)),lin('ffc1ab'),{bone:1})
            # A low, rounded plate follows the slope of the distal phalanx.
            u,v,z = centre(.876)
            plate = m.orb(3, 'Pearl nail', (0,632,473),(rad*.59, .69, length*.088),
                          'ffdfcc',8,4,(.37,0,.05))
            for j,p in enumerate(plate.v):
                x,y,dz = p/unit
                plate.v[j] = m.vec(hand_point(s,u+x,v+rad*.78+y-.36*dz,z+dz+.31*y))
            plate.follows = {bone:1.}

    def leg(self, s, rim):
        self.seam(rim)
        rows = [(41,637,652,39.7,52), (42.3,637,666,40,50)]
        rows += [(43.3,636,681,39,46),(45,634,710,36,40), (47,631,743,33,36),
                 (48,628,772,30,32)]
        if self.male:
            rows[2:5] = [(45,636,680,41.2,49),(47.7,635,708,41.5,46),
                         (48.2,633,722,40.,44),(48.3,632,730,39.,42.8),
                         (48.4,632,733,38.7,42.5),(48.4,632,735,36.7,40.3),
                         (48.4,632,735.5,32.2,34.8),(48.4,632,743,32.6,35)]
        rows += [(49.7,626,795,27,28.5), (50.4,623,807,25.8,27),
                 (51,622,818,25.3,27), (51.6,621,827,25,26.5),
                 (52,622,837,24.6,25.5), (52.4,625,850,24.3,24.5),
                 (53.5,630,870,25.5,26), (55.5,635,891,27.4,28.7),
                 (57.3,639,916,28.3,30.6), (59.2,641,938,26.4,28.8),
                 (60.4,641,963,22.8,24.5), (61,639,988,18.3,20),
                 (61.6,637,1010,15.4,17), (62,636,1025,15,16.4),
                 (62,636,1037,15.5,17.4), (62,637,1045,16.9,18.7),
                 (62,637,1052,17.2,20.7)]
        for i,(cx,cy,z,w,d) in enumerate(rows):
            ring = []
            for j in range(32):
                a = tau*(j-4)/32
                f = cos(a)
                ankle = G(z-1045-4*sin(a),7) * sin(a)**6
                tibia = G(z-914,76)*G(sin(a)-.1,.33)*max(0.,f)
                patella = G(z-828,15)*max(0.,f)**6
                muscle = 1.66*sin(a)*G(z-908+21*sin(a),30)
                x = cx+(w+1.95*ankle+muscle)*sin(a)
                y = cy-(d+tibia+1.85*patella)*f
                zz = z - 4*sin(a)*G(z-674,44)
                weights = leg_weights(z,s)
                pos = (s*x,y,zz)
                exposed = ease_span((z-675)/58)
                blush = .44*G(z-826,24)*max(0.,f)**2+.22*ankle+.065*G(z-1020,36)
                shade = .998-.069*max(0.,-sin(a))-.06*G(z-858,17)
                skin = mix(self.tone,lin(SALMON),blush)
                col = mix(self.shell,skin,exposed)*shade
                if self.male and z<743:
                    exposed = 0.
                    cuff = ease_span((z-722)/7)
                    folds = (1.23*sin(8*a+.016*z)+.43*cos(5*a))*G(z-707,31)*(.7+.3*sin(a))
                    pos = V(pos)+V((s*folds*sin(a),-folds*cos(a),cuff*(1.86*cos(4*a)+1.2*sin(a))))
                    col = mix(self.sage,lin('bbce95'),cuff)*(.94+.064*folds+.04*sin(6*a))
                ring.append(self.vertex(pos,col,weights,(.625-.13*exposed,0,.063),exposed))
            self.bridge(rim,ring)
            if i == len(rows)-1:
                self.seam(ring)
            rim = ring
        self.foot(s,rim)

    def foot(self, s, ankle):
        label = 'Foot'+side(s)
        w = {label:1}
        # Transverse stations from the heel to the five toe roots.
        # centre X, Y, top, sole height, medial width, lateral width
        rows = [(1,676,1081,1091,5,6), (1,673,1072,1098,11,12),
                (1,668,1066,1102,15,16), (1,662,1062,1104.1,17.5,18),
                (1,654,1056,1105,19,19), (1,646,1054,1105,19,19.4),
                (1,637,1051,1104.5,19.2,20), (1,627,1052,1103,19.7,21),
                (.6,618,1054,1101.6,20,22.5), (0,609,1058,1100,20.5,23.7),
                (0,602,1061,1101,21.5,24), (-.5,593,1066,1103.4,24,25),
                (-1,584,1071,1104.6,26,27.5), (-1,575,1076,1105,28.5,29),
                (-.7,569,1080,1104.3,29.4,29), (0,564,1082,1102.5,28.9,28.5),
                (0,559,1083,1101,27.6,27.6)]
        grid = []
        for i,(cx,y,top,bottom,inside,outside) in enumerate(rows):
            r = []
            for j in range(28):
                if 3 < i < 9 and min(j,28-j) < 5:
                    r.append(None)
                    continue
                a = tau*j/28
                u, v = sin(a), cos(a)
                q = ease_span((i-11)/5)
                if min(j,28-j)<=5 or 9<=j<=19:
                    across = (j if j<=5 else j-28) if j<=5 or j>=23 else 14-j
                    # Larger medial toe and progressively smaller outer toes.
                    nodes = [-26.9,-20.,-13.,-7.3,-1.6,3.85,9.3,14.2,19.1,23.35,27.6]
                    uu = nodes[across+5]/29
                    u = mix(u,uu,q)
                    v = mix(v,(1-.34*uu**2)*(1 if v>0 else -1),q)
                else:
                    edge = (j-5 if j<14 else 23-j)*pi/4
                    v = mix(v,.72*cos(edge),q)
                    u = mix(u,(.932+.09*sin(edge))*(1 if u>0 else -1),q)
                x = cx + u*(outside if u>0 else inside)
                yy = y+q*(2.75*u+4.5*u*u)
                arch = 6.85*G(y-605,22)*max(0.,-u)**.82*(1-v)
                if v<0:
                    v = -(1-(1-abs(v))**1.56)
                z = (bottom+top)/2 - (bottom-top)*v/2-arch
                z += (1.2*u+.65)*q*max(0.,v)
                rose = .07+.26*G(y-669,16)+.24*G(y-569,17)+.16*max(0.,-v)
                r.append(self.flesh(foot_point(s,x,yy,z),w,rose))
            if grid:
                last = grid[-1]
                for j in range(28):
                    if 3 < i <= 9 and (j<5 or j>=23):
                        continue
                    k = (j+1)%28
                    self.base.fs.append((last[j],last[k],r[k],r[j]))
                for j in (7,21):
                    self.base.seams.append((last[j],r[j]))
            grid.append(r)
        self.cap(grid[0],foot_point(s,1,676.9,1086),lin('fdb7a4'),w)
        hole = ([grid[9][j] for j in range(5)] + [grid[i][5] for i in range(9,3,-1)]
                +[grid[3][j] for j in range(5,-5,-1)] + [grid[i][-5] for i in range(3,9)]
                + [grid[9][j] for j in range(-5,0)])
        hole = hole[-4:]+hole[:-4]
        self.seam(hole)
        # Form a continuous rounded transition from malleoli to instep.
        intermediate = []
        for j,(a,b) in enumerate(zip(ankle,hole)):
            p = self.point(a).lerp(self.point(b),.53)
            t = tau*(j-4)/32
            p.z += .78+1.6*max(0.,cos(t))
            p.x += s*.68*sin(t)
            intermediate.append(self.flesh(p,blend('Shin'+side(s),label,.77),.13))
        self.bridge(ankle,intermediate)
        self.bridge(intermediate,hole)
        rim = grid[-1]
        top = rim[-5:] + rim[:6]
        bottom = rim[19:8:-1]
        ends = {0:rim[23:18:-1], 5:rim[5:10]}
        roots = split_roots(self.base,5,top,bottom,ends,lambda a,b,t:self.divide(a,b,t,w))
        for k,root in enumerate(roots):
            self.seam(root)
            x0 = (-19.6,-7.05,3.9,13.95,22.55)[k]
            y0 = (559.,558.7,559.6,561.8,564.6)[k]
            z0 = (1094.6,1095.4,1095.7,1096.3,1096.8)[k]
            length = (23.9,23.6,21.2,18.5,14.3)[k]
            spread = (-2.55,-1.18,.22,1.29,2.)[k]
            rx = (7.1,5.42,5.06,4.63,4.07)[k]
            rz = (9.51,8.6,8.33,7.63,7.)[k]
            def centre(t):
                return x0+spread*t, y0-length*t, z0+.74*t+1.37*sin(pi*t)-.57*sin(2*pi*t)
            bone = TOES[k]+side(s)
            self.joints[bone] = ('Toes'+side(s),foot_point(s,*centre(0)),foot_point(s,*centre(1)))
            for t,scale in ((.15,.94),(.29,.93),(.45,1),(.62,.95),(.76,.96),(.87,.88),(.95,.68),(.99,.36)):
                x,y,z = centre(t)
                ring = []
                for j in range(12):
                    a = tau*(j-1)/12
                    pos = foot_point(s,x+rx*scale*sin(a),y,min(GROUND,z-rz*scale*cos(a)))
                    tint = .15+.34*t*t+.15*max(0.,-cos(a))
                    ring.append(self.flesh(pos,blend('Toes'+side(s),bone,t*2.65),tint))
                self.bridge(root,ring)
                root = ring
            self.cap(root,foot_point(s,*centre(1.009)),lin('ffb6a1'),{bone:1})
            # Nails have a convex top and fade to the pink cuticle at the root.
            x,y,z = centre(.735)
            plate = m.orb(3,'Petal nail',(0,632,473),(rx*.665,length*.175,1.32),
                          'ffd1bc',10,5,(.355,0,.047))
            for j,p in enumerate(plate.v):
                u,v,dz = p/unit
                plate.v[j] = m.vec(foot_point(s,x+u,y+v,z-rz*.833-dz+.23*u*u/rx-.067*v))
            plate.follows = {bone:1}
