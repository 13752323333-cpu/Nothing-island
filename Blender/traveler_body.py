"""Continuous fairy surface, from the neck to the fingertips and soles.

The pearly mantle, limbs and digits share their border vertices.
The standing pose is built in the same design coordinates as muguet.py.
"""
from math import cos, sin, pi, tau, sqrt, radians, asin
from collections import Counter

from mathutils import Vector as V
import numpy as np
import muguet as m
from muguet import G, ease_span, lin, mix, unit
from traveler_game import JAW_WIDTH, JAW_DEPTH

GROUND = 1105
BOY = '--male' in m.args
PALM = (193.7, 607)
FOOT = (62, 637)
TOE_ANGLE = radians(6)
# Expose the relaxed thumb in front view. The wrist ring and the
# thumb, nails and finger bones all share this turn of the forearm.
PALM_U = .933 if BOY else .954
PALM_V = sqrt(1.-PALM_U**2)
ANKLE = (0,635,1079)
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


# Cross sections in portrait coordinates, from the neck to the heel.
# Width and depth are independent. Keep the first and last sections fixed
# where the head, wrists and feet attach to the continuous surface.
#               row, half-width scale, depth scale, vertical correction
SECTIONS = (
    (305,1.,1.,0.), (349,.986,.977,-4.), (383,.986,.979,-14.),
    (408,.992,1.015,-14.), (450,1.026,1.03,-12.),
    (490,1.027,1.057,-10.), (524,.965,1.053,-8.),
    (553,.956,.984,-7.), (594,.951,.949,-4.),
    (624,.95,.929,-2.), (665,.962,.912,0.), (715,.974,.946,0.),
    (764,.975,.972,0.), (830,.949,.968,0.), (913,.923,.944,0.),
    (966,.908,.925,0.), (1015,.907*.982,.907,0.)
) if BOY else (
    (305,1.,1.,0.), (349,.897,.898,-4.), (383,.883,.908,-13.),
    (408,.881,.952,-14.), (450,.885,.962,-12.),
    (490,.893,.957,-11.), (524,.907,.97,-10.),
    (552,.981,.931,-9.), (593,1.029,.952,-6.),
    (624,1.053,.962,-4.), (666,1.067,.946,-1.), (715,1.043,.964,0.),
    (764,.975,.993,0.), (830,.895,.974,0.), (912,.879,.944,0.),
    (966,.839,.886,0.), (1015,.858*.959,.858,0.)
)


def section(z):
    if z <= SECTIONS[0][0]:
        return SECTIONS[0][1:]
    for (a,x,y,h),(b,u,v,w) in zip(SECTIONS,SECTIONS[1:]):
        if z <= b:
            t = (z-a)/(b-a)
            return mix(x,u,t),mix(y,v,t),mix(h,w,t)
    return SECTIONS[-1][1:]


def fit_arm(x,y,z):
    """Anchor the shoulder to the chest, then roll the hand from the wrist."""
    s = 1 if x>0 else -1
    shoulder,depth,lift = section(408)
    reach = max(0.,z-408)
    scale = .907 if BOY else .858
    shorten = .024 if BOY else .053
    palm = ease_span((z-608)/60)
    forearm = ease_span(reach/216)
    # Keep the centreline independent of thickness and preserve the
    # connection at both ends of the arm, including the forearm twist.
    axis = 84+103*reach/260
    wrist = 198 if BOY else 179.5
    high = 598 if BOY else 587
    radius = mix(shoulder,scale,forearm)
    u = (abs(x)-axis)*radius+84*shoulder+(wrist-84*shoulder)*reach/260
    base = 408+lift-shorten*(408+lift-342)
    v = base+(z-408)*(high-base)/260
    # Rotate the palm, its nails and all the finger joints together.
    # Blending ends at the wrist so the fingertip pads remain rounded.
    a = radians(20.8 if BOY else 22.3)
    dx = scale*(abs(x)-187-.039*(z-668))
    dz = .957*(1-shorten)*(z-668)
    u = mix(u,wrist+dx*cos(a)+dz*sin(a),palm)
    v = mix(v,high+dz*cos(a)-dx*sin(a),palm)
    y = 632+(y-632)*mix(depth,scale,palm)-depth*3.4*G(408-463,69)*(1-forearm)
    return V((s*u,y,v))


def scale_body(p, arm=False):
    """Apply one fitting map to body, clothing, fingernails and rig."""
    x,y,z = p
    if arm:
        return fit_arm(x,y,z)
    width,depth,adjust = section(z)
    # Ease the free petals into a bell. The garment and the underlying
    # surface share the same transform until they leave the body.
    excess = max(0.,abs(x)-85)
    # Stop the garment taper above the feet so it cannot squeeze the
    # outer toes and their nail beds when the forefoot turns outward.
    flare = ease_span((z-512)/88)*(1.-ease_span((z-963)/52))
    x = x*width-(1 if x>0 else -1)*excess*(.088 if BOY else .268)*flare
    y -= 3.4*G(z-463,69)-2.6*G(z-606,69)
    y += (2.5*G(z-602,31)-3.9*G(z-626,14)+2.7*G(abs(x)-39,22)*G(z-626,19))*ease_span((y-647)/41)
    y = 632+(y-632)*depth
    z += adjust-5.5*ease_span((z-440)/178)*(1-ease_span((z-650)/420))
    z -= (.024 if BOY else .053)*max(0,z-342)
    z += (.059 if BOY else .084)*max(0,z-649)
    return V((x,y,z))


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
    return {'Shin'+tag:1.}


def ankle_weights(s, rear, height):
    # Measure the smoothed instep and heel in the fitted rest pose. Keep the
    # heel pad moving as a rounded unit even when the toes point straight down.
    # The front of the ankle unfolds earlier than the Achilles insertion.
    if height>=92:
        return {'Shin'+side(s):1.}
    instep = ease_span((76-height-.44*rear)/68)
    pad = (.498-.0024*(height-24))*ease_span((75-height-.113*rear)/64)
    amount = mix(instep,pad,ease_span((rear+30)/52))
    amount = mix(1.,amount,ease_span((rear+36)/12))
    suffix = side(s)
    if amount < .0001:
        return {'Shin'+suffix:1.}
    if amount > .9999:
        return {'Foot'+suffix:1.}
    return {'Shin'+suffix:1-amount,'Foot'+suffix:amount}


def radius_at(t,profile):
    for (u,a),(v,b) in zip(profile,profile[1:]):
        if t<=v:
            return mix(a,b,(t-u)/(v-u))
    return profile[-1][1]


def hand_point(s, u, v, z):
    # Palm plane is oblique to the leg. Positive v is the back of the hand.
    entry = 1.-ease_span((z-667)/35)
    if BOY:
        u *= 1.+.043*ease_span((z-668)/22)
    return V((s*(PALM[0]-6.62*entry + PALM_U*u + PALM_V*v), PALM[1]+2.93*entry + PALM_V*u - PALM_U*v,z))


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
        self.base = m.Part(3, 'Traveler • continuous foundation')
        self.base.influences = []
        self.base.skin = []
        self.arms = set()
        self.detail = set()
        self.guides = {}
        self.panels = {1:[],2:[]}
        self.lining = lin('82ac9b' if male else 'aed6c1')
        self.joints = {}
        self.shell = lin('fff9e2' if male else 'fffaea')
        self.sage = lin('95aa82')
        self.tone = lin('ffd0af' if male else 'ffd5b9')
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

    def soften(self, boundary, strength, steps=2):
        # Round the webs by relaxing their rings within the connected skin.
        # Preserve the positions of the first free phalanx and the nail beds.
        adjacent = {i:set() for i in boundary}
        for face in self.base.fs:
            for j,i in enumerate(face):
                if i in adjacent:
                    adjacent[i].update((face[j-1],face[(j+1)%4]))
        for _ in range(steps):
            blend = {}
            for i,neighbours in adjacent.items():
                centre = sum((self.base.v[k] for k in sorted(neighbours)),V())/len(neighbours)
                blend[i] = self.base.v[i].lerp(centre,strength)
            for i,value in blend.items():
                self.base.v[i]=value

    def throat(self,lower):
        """Turn from the underside of the fitted jaw into the neck.

        Sample the actual head, including the differences between the two
        characters. The first strip tucks just inside the jaw and follows
        the head bone. Gradually hand the remaining strips to the neck.
        """
        from mathutils.bvhtree import BVHTree
        head=m.head
        field=BVHTree.FromPolygons([design(p) for p in head.v],head.fs)
        rings=[[] for _ in range(7)]
        for j,idx in enumerate(lower):
            a=tau*j/len(lower)
            c=cos(a)
            end=scale_body(self.point(idx))
            ray=V((JAW_WIDTH*sin(a),-JAW_DEPTH*c,0))
            def cast(q):
                p=V((0,623,368))+ray*q
                return field.ray_cast(p,(0,0,-1),108)
            start,normal,face,_=cast(1.)
            assert start is not None and 282<start.z<348
            # Estimate the inward tangent over a fraction of a quad.
            tangent=(cast(.951)[0]-start)*4.65
            tangent.z=max(-3.,min(tangent.z,(end.z-start.z)*.57))
            first=start+tangent
            last=end+V((-1.35*sin(a),.84*c,-min(11.,(end.z-start.z)*.39)))
            tone=np.mean([head.col[i] for i in head.fs[face]],axis=0)
            for k,t in enumerate((-.105,0.,.165,.321,.5,.683,.85)):
                u=1.-t
                p=start*u**3+3*first*u*u*t+3*last*u*t*t+end*t**3
                # Leave the ends anchoring the curve in the same place.
                centre=ease_span((c-.54)/.44)
                p.y+=.42*centre*ease_span(t/.56)*(1.-ease_span((t-.69)/.47))
                if self.male and t>0:
                    # A shallow rise, then a tighter turn into the throat.
                    rise=ease_span(t/.15)*(1.-ease_span((t-.165)/.19))
                    p.z+=centre*(.84*sin(pi*t)**2-.68*rise)
                if k==0:
                    p.z-=3.1
                elif k==1:
                    p.z-=.24
                # Return the target to the pre-fit coordinates. The
                # common body fitting pass also processes the digits and clothes.
                raw=p.copy()
                for _ in range(9):
                    raw+=p-scale_body(raw)
                assert (scale_body(raw)-p).length<.001
                # Fade through the reflected light under the jaw, then
                # meet the colour of the first torso loop without a band.
                throat=mix(self.tone,lin('ed8f6f'),.47)
                throat*=.179+.106*(1.-c)
                col=mix(tone,throat,ease_span((t+.035)/.61))
                col=mix(col,self.base.col[idx],ease_span((t-.415)/.62))
                weights=blend('Head','Neck',(t-.22)/.78)
                rings[k].append(self.vertex(raw,col,weights,DERMIS,1.))
        self.cap(rings[0],(0,624,296),self.tone,{'Head':1})
        for a,b in zip(rings,rings[1:]+[lower]):
            self.bridge(a,b)
            self.base.seams.append((a[24],b[24]))

    def construct(self):
        # The uppermost rows match the underside of the original portrait.
        neck = next(p for p in m.B[0] if p.name == 'Neck')
        m.B[0].remove(neck)
        # z, half width, front, back. Each armhole omits an 8-by-4 patch.
        rows = [(359,22.3,601.4,650), (372,29,596,654), (385,51,593,666),
                (396,63,590,674), (414,66,585,678), (433,65,582,679),
                (451,64,581,680), (474,62,582,679), (501,57,587,677),
                (524,55,589,675), (546,59,587,676), (572,68,582,683),
                (594,75,580,688), (610,79,579,692), (624,80,580,697)]
        # Row numbers anchor the armholes, hip seams and garment panels.
        grid = {}
        for i, (z, width, front, back) in enumerate(rows,3):
            if self.male:
                # Keep the shirt straight into the hips and ease the two legs apart.
                width += 7.7*G(z-518,46)+2.3*G(z-596,30)
            if i==3:
                    front-=1.53 if self.male else .84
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
                # The neck curves forwards under the chin, higher at
                # the nape. Incline the upper loops to meet the jaw.
                if i==3:
                    zz += 1.46*f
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
                # The opaque, sleeveless base layer stays on the body when
                # either garment is swapped, including at the arm openings.
                pearl = ease_span((zz-366+3*cos(4*a))/18)
                # Carry the warm cast shadow of the chin into the nape.
                # Let it fade before the pale collar and shoulder seam.
                cover = 1.-ease_span((zz-342.+.37*(y-600.))/34.)
                shade = G(zz-352.+.28*(y-600.),20.5)
                nape = mix(self.tone,lin('ee8b6c'),.51*cover)
                nape *= .98-.68*cover-(.162 if self.male else .145)*shade
                woven = self.lining*(.92+.061*cos(8*a+.004*z))
                woven = mix(woven,lin('e3edcf'),.62*G(z-385,7))
                col = mix(nape,woven,pearl)
                idx = self.vertex(p,col,weights,(.51+.13*pearl,0,.065),1.-pearl)
                r.append(idx)
            if grid:
                prev = grid[i-1]
                for j in range(48):
                    if 5 < i <= 9 and 8 <= j%24 < 16:
                        continue
                    k = (j+1)%48
                    self.base.fs.append((prev[j],prev[k],r[k],r[j]))
                    if 5<=i<=14:
                        self.panels[1].append(self.base.fs[-1])
                    if self.male and i>=14:
                        self.panels[2].append(self.base.fs[-1])
                self.base.seams.append((prev[24],r[24]))
            grid[i] = r
        self.throat(grid[3])
        for i in (5,9,13):
            self.seam(grid[i])
        crotch = []
        for j in range(1,8):
            t = j/8
            crotch.append(self.vertex((0,638.5+58.5*cos(pi*t),624+28*sin(pi*t)**.88),
                                      self.lining*.87,
                                      {'Hips':.56,'Thigh.L':.22,'Thigh.R':.22}))
        for s in (1,-1):
            armhole = ([grid[5][s*j] for j in range(8,16)] +
                       [grid[j][s*16] for j in range(5,9)] +
                       [grid[9][s*j] for j in range(16,8,-1)] +
                       [grid[j][s*8] for j in range(9,5,-1)])
            start = len(self.base.v)
            self.arm(s, armhole)
            self.arms.update(range(start,len(self.base.v)))
            thigh = [grid[17][s*j] for j in range(25)] + crotch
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
        cuff = set()
        rows = [(71,633,416,15,28,32),(82,633,421,21,26,28),
                (94,633,434,22.3,24.7,15),(101,633,451,22.9,24.2,9),
                (111,633,475,21.4,23.3,7),(121,633,505,19.4,21,6),
                (130,633,535,17.8,19,5), (134,633,548,17,18,4),
                (136,632,555,16.9,17.5,4), (138,630,563,17.5,18,4),
                (142,627,578,18.7,18.6,4)]
        rows += [(147,625,587,19,19,4), (152,622,601,18.6,18.7,4),
                 (157,619,617,16.3,16,4), (163,616,636,14.5,14,4),
                 (165.7,614.3,644,13.65,13.02,3.5),(167.9,613,650,13.13,12.48,3),
                 (169.55,611.9,656,12.73,12.12,2.7),(171.1,611,661,12.59,12.13,2.4),
                 (172.55,610.5,664.5,12.67,12.31,2.),(174,610,668,12.92,12.57,1.7)]
        for i,(cx,cy,z,w,d,tilt) in enumerate(rows):
            ring = []
            # Keep softness through the elbow and taper only into the wrist.
            roll = G(z-536,44)
            w *= 1.+(.17 if self.male else .143)*roll-.069*G(z-636,35)
            d *= 1.+.1*roll-.034*G(z-636,35)
            for j in range(24):
                a = tau*(j-4)/24-(asin(PALM_U)+.057)*ease_span((z-593)/73)
                px = cx + 13*ease_span((z-535)/131)
                inner = max(0.,-cos(a))**2
                armpit = (12.4,11.9,5.3,1.77)[i]*inner if i<4 else 0.
                under = (3.2,3.5,.2,0.)[i]*inner if i<4 else 0.
                # Offset the two wrist bones slightly along the forearm.
                styloid = .75*G(z-659+2*cos(a),5.4)*abs(cos(a))**5
                p = (s*(px + (w+styloid)*cos(a)+armpit), cy+d*sin(a),
                     z-tilt*cos(a)-under + sin(a)*G(z-555,19)*1.9)
                weights = arm_weights(p[2],s)
                ring.append(self.flesh(p,weights,.18*G(z-556,18)+.13*G(z-662,14),1.-.09*G(i,2)))
            if z>=650:
                cuff.update(ring)
            self.bridge(rim, ring)
            if self.male and z<=475:
                self.panels[1].extend(self.base.fs[-len(ring):])
            if i == len(rows)-1:
                self.seam(ring)
            rim = ring
        first = len(self.base.v)
        self.hand(s,rim,cuff)
        self.detail.update(rim)
        self.detail.update(range(first,len(self.base.v)))
        for i in [*rim,*range(first,len(self.base.v))]:
            x,y,z=self.point(i)
            ref=hand_point(s,0,0,z)
            dx,dy=s*(x-ref.x),y-ref.y
            self.guides[i]=(PALM_U*dx+PALM_V*dy,PALM_V*dx-PALM_U*dy,z)

    def shoulder_weights(self):
        """Spread a shoulder lift across the joined armhole and sleeve."""
        # Interpolate along the quad edges, with the trunk and upper arm
        # as boundaries. Adjacent rows then rotate together at the armpit.
        weights = self.base.influences
        points = np.array([design(p) for p in self.base.v])
        x,_,z = points.T
        quads = np.asarray(self.base.fs)
        pairs = np.column_stack((quads.ravel(),np.roll(quads,-1,axis=1).ravel()))
        edges = pairs[(z[pairs[:,0]]>345)&(z[pairs[:,0]]<454)]
        src,dst = edges.T
        band,counts = np.unique(src,return_counts=True)
        for s in (1,-1):
            collar,arm,fore = [bone+side(s) for bone in ('Clavicle','UpperArm','Forearm')]
            area = band[x[band]*s>0]
            share = np.array([w.get(arm,0.)+w.get(fore,0.) for w in weights])
            for _ in range(64):
                avg = np.bincount(src,share[dst],minlength=len(share))
                avg[band] /= counts
                share[area] = .1*share[area]+.9*avg[area]
            # The front of a deeply flexed elbow needs a long, nearly
            # linear weight ramp to avoid folding back through itself.
            elbow = fit_arm(137,632,555).z
            for i,w in enumerate(weights):
                if collar not in w and arm not in w and fore not in w:
                    continue
                total = sum(w.pop(key,0.) for key in (collar,arm,fore))
                lift = min(total,share[i])
                t = min(1.,max(0.,.5+(z[i]-elbow)/138))
                bend = mix(t,ease_span(t),.08)
                for bone,value in ((collar,total-lift),(arm,lift*(1.-bend)),(fore,lift*bend)):
                    if value>1.e-6:
                        w[bone] = value

    def detail_guides(self):
        mesh = self.base.o.data
        palm = mesh.attributes.new('Palm guide','FLOAT_VECTOR','POINT')
        for i,point in self.guides.items():
            palm.data[i].vector = point
        size = mesh.attributes.new('Detail scale','FLOAT','POINT')
        for i in self.detail:
            size.data[i].value=1.68
        for part in m.B[3]:
            if part.name not in ('Pearl nail','Petal nail'):
                continue
            mesh = part.o.data
            size = mesh.attributes.new('Detail scale','FLOAT','POINT')
            size.data.foreach_set('value',np.full(len(mesh.vertices),2.35,dtype='f'))

    @staticmethod
    def polish(mesh):
        # Follow the hand through the sculpt subdivision. This keeps the
        # curved palm folds continuous even across UV seams and left/right.
        guide = mesh.attributes['Palm guide']
        tint = mesh.color_attributes['Tint']
        raw = np.empty((len(mesh.vertices),3),'f')
        guide.data.foreach_get('vector',raw.ravel())
        mask = (raw[:,2]>673)&(raw[:,2]<708)&(np.abs(raw[:,0])<19.3)
        for index in np.flatnonzero(mask):
            i=int(index)
            x,y,z=map(float,raw[i])
            if y<-2.6:
                thumb = G(x+2+.03*(z-674)**2,1.09)*G(z-686,12.2)
                palm = G(z-695.2+.29*x+.005*x*x,.82)*G(x+1,12.6)
                heart = G(z-699.7-.161*x+.007*x*x,.63)*G(x-5,12.4)
                wrist = G(z-675+.004*x*x,.86)*G(x,9.83)
                fold = min(1.,.78*thumb+.83*palm+.68*heart+.39*wrist)
                flush = G(x+9.35,5)*G(z-685,8)+G(x-12,4.7)*G(z-689,11)
                glow = G(z-704,5.8)*G(x,17)
                fade = ease_span((-y-2.6)/2.87)
                tint_factor = (.28*fold+.24*flush+.13*glow)*fade
                depth = .13*fold*fade
            else:
                streak = G(x-.19*(z-682)+2.64,1.4)+G(x+.17*(z-681)-2.62,1.51)
                tint_factor = .066*G(z-697,12)*streak*ease_span(y/4)
                depth = 0.
            if tint_factor>1.e-4:
                colour = tint.data[i].color
                for k,channel in enumerate((.263,.88,.848)):
                    colour[k] *= 1.-channel*tint_factor
                tint.data[i].color=colour
                if depth:
                    v=mesh.vertices[i]
                    v.co-=v.normal*(unit*depth)
        mesh.update()

    def nail(self, name, surface, follow, toe=False):
        # The cuticle has a fuller arc than the free edge. Keep the corners
        # out of the sidewalls even on the smallest toes.
        part = m.Part(3,name)
        part.follows = {follow:1.}
        part.shell = .255
        part.crown = []
        grid = []
        for t in (0.,.059,.163,.339,.529,.701,.842,.939,1.):
            row = []
            for j in range(9):
                s = (j-4)/4
                u = s*(.81+.19*sin(pi*t)**.62)*(.97+.055*t)
                q = t+(.155-.255*t)*s*s
                # In mm, relative to the actual low-poly surface. The
                # entire edge disappears under the skin on both hands.
                span = (1-s**4)*(1-(2*t-1)**6)
                lift = .38 if toe else .35
                part.crown.append(-.115+span*(lift+.115-.095*s*s))
                tint = mix(lin('ecaa97' if self.male else 'f0afa1'),lin('ffdfd4'),.24+.39*t)
                tint = mix(tint,lin('fff1de'),.55*ease_span((q-.791)/.14))
                tint = mix(tint,lin('ffe8d7'),.47*G(q-.149,.092)*G(s,.64))
                tint = mix(tint,lin('e5a189'),.47*(1-span))
                row.append(part.pt(surface(u,q,.09),tint,(.34,.009,.076)))
            grid.append(row)
        part.strip(grid,False)

    def seat_nails(self):
        """Fit each plate after the skin, knuckles and foot have been shaped."""
        from mathutils.bvhtree import BVHTree
        from mathutils.geometry import barycentric_transform
        skin = self.base.o.data
        skin.calc_loop_triangles()
        coords = [v.co*1000 for v in skin.vertices]
        normals = [v.normal.copy() for v in skin.vertices]
        triangles = [tuple(tri.vertices) for tri in skin.loop_triangles]
        tree = BVHTree.FromPolygons(coords,triangles,all_triangles=True)
        for part in m.B[3]:
            if not hasattr(part,'crown'):
                continue
            mesh = part.o.data
            assert len(mesh.vertices)==len(part.crown)==81
            front = V()
            part.influences = []
            for v,h in zip(mesh.vertices,part.crown):
                point,normal,index,gap = tree.find_nearest(v.co*1000)
                assert gap<1.25,(part.follows,v.index,gap)
                a,b,c = triangles[index]
                up = barycentric_transform(point,coords[a],coords[b],coords[c],
                                             normals[a],normals[b],normals[c]).normalized()
                assert up.dot(normal)>.76
                v.co = (point+up*h)*.001
                front += up
                # The proximal end can cross the last joint's weight ramp.
                # Take the weights at the contact on this exact triangle.
                factors = barycentric_transform(point,coords[a],coords[b],coords[c],
                                                V((1,0,0)),V((0,1,0)),V((0,0,1)))
                weights = Counter()
                for j,t in zip((a,b,c),factors):
                    for bone,value in self.base.influences[j].items():
                        weights[bone] += max(0.,t)*value
                assert weights[next(iter(part.follows))]>.43,(part.follows,weights)
                part.influences.append({b:t for b,t in weights.items() if t>1.e-6})
            mesh.update()
            # The strip is mirrored. A normal recalculation on an open
            # surface can put the solidify shell above the visible nail.
            if mesh.polygons[27].normal.dot(front)<0:
                mesh.flip_normals()
                mesh.update()

    def hand(self, s, rim, cuff):
        label = 'Hand'+side(s)
        w = {label:1.}
        # Knuckle and pad rows above and below the thumb socket remain a
        # single continuous quad patch. The two hands mirror in design space.
        rows = [(674,14.19,11.72,-.56), (679.5,15.63,11.06,-.62),(685,16.39,10.36,-.48),
                (690,16.86,9.62,-.36),(695,17.6,8.56,.24),
                (698.7,17.92,7.81,.53),(700.2,18.04,7.74,.81),
                (701.75,18.2,7.67,1.07),(703.3,18.46,7.44,1.34),
                (706,18.75,7.21,1.85),(708.6,18.82,6.84,2.12),(711,18.64,6.31,2.28)]
        grid = []
        for n,(z,rx,ry,cx) in enumerate(rows):
            ring = []
            for j in range(24):
                if 1<=n<=3 and j>20:
                    ring.append(None)
                    continue
                if j <= 8 or 12 <= j <= 20:
                    t = (j-4)/4 if j<=8 else (16-j)/4
                    u = t*rx
                    v = (1 if j<=8 else -1)*ry*sqrt(1-.59*t*t)
                else:
                    a = pi*(j-8 if j <= 12 else j-20)/4
                    h = 1 if j<=12 else -1
                    u = h*(rx+sin(a)*rx*(.14-.126*ease_span((z-696)/15)))
                    v = h*ry*cos(a)*.634
                u += cx
                # The four metacarpals converge gently towards the wrist.
                fan = .57+.43*ease_span((z-674)/32)
                ridge = max(G(u-q*fan,2.69) for q in (-12.1,-2.35,7.22,16.58))
                zz = z - 1.55 + (1.22*G(u+13,6)-3.02*G(u-16,7))*ease_span((z-688)/23)
                crease = 0.
                if v<0:
                    # Thenar and hypothenar pads frame the central hollow.
                    pad = 2.34*G(u+10.6,6)*G(z-687,10.8)+1.63*G(u-12,5.65)*G(z-690,12)
                    hollow = 1.26*G(u-1,7.8)*G(z-692,10.5)
                    arc = .39*G(z-700.2-.121*u,.92)+.31*G(z-696+.162*u,1.02)
                    arc += .36*G(u+6-.015*(z-686)**2,2)*G(z-687,12)
                    crease = arc*ease_span((abs(v)-3)/3.)
                    v += hollow-pad+.48*crease-.75*ridge*G(z-707.5,3.5)
                else:
                    v += (.57+.88*G(z-706.5,4.1))*ridge*ease_span((z-678)/20)
                    v -= .24*G(z-677,2.85)
                pos = hand_point(s,u,v,zz)
                if n == 0:
                    pos = self.point(rim[j]).lerp(pos,.79)
                flush = .084+.344*ridge*G(z-707,5.15)+.111*G(z-684,6)
                ring.append(self.flesh(pos,arm_weights(z,s),flush+.38*crease,1.-.31*crease))
            for j in range(24):
                if 1<=n<=4 and j>=20:
                    continue
                k = (j+1)%24
                self.base.fs.append((rim[j],rim[k],ring[k],ring[j]))
            self.base.seams.append((rim[12],ring[12]))
            grid.append(ring)
            if n<2:
                cuff.update(i for i in ring if i is not None)
            rim = ring
        web_support = {i for ring in grid for i in ring if i is not None}
        thumb = (grid[0][20:]+[r[0] for r in grid[:5]]+
                 grid[4][23:19:-1]+[r[20] for r in grid[3:0:-1]])
        socket = set(thumb)
        self.seam(thumb)
        # The thumb sweeps out of the palm and turns towards the index.
        def thumb_point(t):
            return V((-24.86-19.67*t+10.47*t*t,-4.76-15.59*t-4.95*t*t,
                      688.34+28.34*t-.47*sin(pi*t)))
        def thumb_surface(t,a,extra=0.):
            tangent = (thumb_point(t+.01)-thumb_point(t-.01)).normalized()
            radial = tangent.cross(V((0,1,0))).normalized()
            back = radial.cross(tangent).normalized()
            r = thumb_radius(t)*(1.-(.032 if self.male else .061)*ease_span(t/.57))
            p = thumb_point(t)+radial*((r+extra)*cos(a))+back*((.914*r+extra)*sin(a))
            return hand_point(s,*p)
        def thumb_radius(t):
            return radius_at(t,((0.,6.58),(.22,6.07),(.36,5.7),(.453,5.39),(.51,5.72),
                               (.59,5.57),(.71,5.24),(.81,4.94),(.88,4.44),(.95,3.24),(.984,1.99),(1.,0)))
        bone,tip = 'Thumb'+side(s),'ThumbTip'+side(s)
        joint = hand_point(s,*thumb_point(.47))
        self.joints[bone] = (label,hand_point(s,-15,-4,687),joint)
        self.joints[tip] = (bone,joint,hand_point(s,*thumb_point(1)))
        for t in (0.,.15,.26,.36,.433,.47,.51,.57,.67,.76,.84,.88,.92,.95,.984):
            ring = []
            weights = blend(label,bone,.118+t*3.55) if t<.28 else blend(bone,tip,(t-.34)/.25)
            for j in range(16):
                a = tau*(j-2)/16
                crease = G(t-.47,.029)*max(0.,-sin(a))**2
                p = thumb_surface(t,a,-.34*crease)
                ring.append(self.flesh(p,weights,.16+.22*t*t+.19*crease,1.-.2*crease))
            self.bridge(thumb,ring)
            if t<.39:
                web_support.update(ring)
            if t==0.:
                socket.update(ring)
            thumb = ring
        self.soften(socket,.59,5)
        self.cap(thumb,hand_point(s,*thumb_point(1.)),lin('ffbcae'),{tip:1})
        self.nail('Pearl nail',lambda u,t,r:thumb_surface(.625+.318*t,.775+.69*u,r),tip)
        top = rim[:9]
        bottom = rim[20:11:-1]
        ends = {0:[rim[0]]+rim[23:19:-1], 4:rim[8:13]}
        roots = split_roots(self.base,4,top,bottom,ends,lambda a,b,t:self.divide(a,b,t,w))
        webs = set(r for root in roots for r in root)
        knuckles = set(webs)
        for k,root in enumerate(roots):
            self.seam(root)
            u0 = (-11.92,-2.44,7.2,16.67)[k]
            length = (37.72,44.37,40.6,32.24)[k]*(1.01 if self.male else 1.)
            z0 = (710.1,709.55,709.2,706.66)[k]
            spread = (-4.8,-.86,2.82,5.74)[k]
            rad = (4.12,4.26,4.03,3.51)[k]*(1.034 if self.male else 1.)
            section = ((0.,1.05),(.12,.992),(.25,.94),(.395,.925),(.464,.998),
                       (.55,.93),(.66,.841),(.734,.875),(.81,.818),(.88,.819),
                       (.92,.757),(.956,.621),(.986,.374),(1.,0.))
            # Follow a relaxed cascade. Each phalanx keeps its length,
            # and the least extended fingers have a little more flexion.
            angles = ((3,12,19),(8,24,34),(14,34,48),(20,43,57))[k]
            directions = [V((-sin(radians(a)),cos(radians(a)))) for a in angles]
            def ease_joint(t,pivot,span):
                q = t-pivot
                if q<=-span:
                    return 0.
                return q if q>=span else (q+span)**2/(4*span)
            def centre(t):
                v0,v1,v2 = directions
                v,z = length*(t*v0+(v1-v0)*ease_joint(t,.463,.092)
                              +(v2-v1)*ease_joint(t,.738,.081))
                flex = (-.4,.09,.25,.53)[k]*sin(pi*t)
                return u0+spread*t+flex,.31-.36*k+v,z0+z
            bone,middle,tip = [FINGERS[k]+joint+side(s) for joint in ('','Mid','Tip')]
            for child,parent,a,b in ((bone,label,0,.463),(middle,bone,.463,.738),(tip,middle,.738,1.)):
                self.joints[child] = (parent,hand_point(s,*centre(a)),hand_point(s,*centre(b)))
            def finger(t,a,rise=0.):
                u,v,z = centre(t)
                cc = cos(a)
                r = rad*radius_at(t,section)
                crease = (G(t-.456,.023)+.82*G(t-.735,.021))*max(0.,-cc)**2
                pad = .55*G(t-.876,.098)*max(0.,-cc)
                knuckle = .36*G(t-.45,.068)+.19*G(t-.723,.047)
                dep = .954*r+pad-.39*crease+knuckle*max(0.,cc)
                # Turn the pads and their nail beds with the local tangent.
                angle = radians(angles[0]+(angles[1]-angles[0])*ease_span((t-.37)/.186)
                                +(angles[2]-angles[1])*ease_span((t-.657)/.162))
                d = (dep+rise)*cc
                return hand_point(s,u+(r+rise)*sin(a),v+d*cos(angle),z+d*sin(angle))
            for t in (.082,.152,.264,.355,.402,.432,.456,.486,.525,.578,.656,.703,
                      .735,.765,.81,.868,.906,.936,.956,.973,.986):
                ring = []
                if t<.31:
                    weights = blend(label,bone,.16+t*4.2)
                elif t<.602:
                    weights = blend(bone,middle,(t-.35)/.226)
                else:
                    weights = blend(middle,tip,(t-.644)/.177)
                for j in range(12):
                    a = tau*(j-1)/12
                    line = (G(t-.455+.019*sin(a)**2,.019)
                            +.78*G(t-.735+.014*sin(a)**2,.017))*(.6-.4*cos(a))
                    pink = .126+.44*t**3+.22*G(t-.46,.09)+.36*line
                    ring.append(self.flesh(finger(t,a),weights,pink,1.-.17*line))
                self.bridge(root,ring)
                if t<.16:
                    knuckles.update(ring)
                root = ring
            self.cap(root,hand_point(s,*centre(1.)),lin('ffc5b3'),{tip:1})
            self.nail('Pearl nail',lambda u,t,r:finger(.766+.184*t,.692*u,r),tip)
        self.soften(webs,.356,3)
        # Distribute the turn out of the thenar pad through the wrist. Keep
        # the distal finger joints and every nail outside the relaxed area.
        self.soften(web_support,.54,4)
        self.soften(knuckles,.481,3)
        self.soften(cuff,.52,4)

    def leg(self, s, rim):
        start = len(self.base.v)
        self.seam(rim)
        ankle_band = set()
        rows = [(41,637,652,39.7,52), (42.3,637,666,40,50)]
        rows += [(43.3,636,681,39,46),(45,634,710,36,40), (47,631,743,33,36),
                 (48,628,772,30,32)]
        rows += [(49.7,626,795,27,28.5), (50.4,623,807,25.8,27),
                 (51,622,818,25.3,27), (51.6,621,827,25,26.5),
                 (52,622,837,24.6,25.5), (52.4,625,850,24.3,24.5),
                 (53.5,630,870,25.5,26), (55.5,635,891,27.4,28.7),
                 (57.3,639,916,28.3,30.6), (59.2,641,938,26.4,28.8),
                 (60.4,641,963,22.8,24.5), (61,639,988,18.3,20),
                 (61.6,637,1010,15.4,17), (62,636,1025,14.92,16.24),
                 (62,635.86,1031,15.17,16.76),(62,636,1037,15.74,17.64),
                 (62,636.4,1041,16.36,18.42),(62,637,1045,16.91,19.62),
                 (62,637,1052,17.86,21.74)]
        for i,(cx,cy,z,w,d) in enumerate(rows):
            ring = []
            # Give each leg its own centreline and volume. Preserve the
            # negative space between the knees and the narrow ankle socket.
            cx += (2.6 if self.male else 3.55)*G(z-686,53)
            w *= 1.+(.022 if self.male else .056)*G(z-821,108)
            d *= 1.+(.04 if self.male else .056)*G(z-823,54)
            for j in range(32):
                a = tau*(j-4)/32
                f = cos(a)
                ankle = G(z-1039-4.15*sin(a),6.28)*sin(a)**6
                tibia = G(z-914,76)*G(sin(a)-.1,.33)*max(0.,f)
                patella = G(z-828,15)*max(0.,f)**6
                muscle = 1.37*sin(a)*G(z-906+21*sin(a),35)
                x = cx+(w+3.18*ankle+muscle)*sin(a)
                x += 1.14*G(z-665,23)*max(0.,-sin(a))**3
                achilles = 2.2*G(z-1026,26)*G(sin(a),.34)*max(0.,-f)
                y = cy-(d+tibia+1.85*patella)*f+achilles
                zz = z - 4*sin(a)*G(z-674,44)
                weights = leg_weights(z,s)
                if z<705 and x<15.:
                    # Match the shared upper seam. The two leg hinges
                    # diverge gradually along the inner thigh.
                    reach = ease_span(x/15.)
                    bend = mix(.44,weights.get('Thigh'+side(s),0),reach)
                    weights = {'Hips':1-bend,'Thigh'+side(s):bend*(.5+.5*reach),
                               'Thigh'+side(-s):bend*(.5-.5*reach)}
                pos = (s*x,y,zz)
                exposed = ease_span((z-691)/17)
                blush = .32*G(z-826,25)*max(0.,f)**2+.424*ankle+.081*G(z-1020,36)
                shade = .998-.069*max(0.,-sin(a))-.06*G(z-858,17)
                skin = mix(self.tone,lin(SALMON),blush)
                cloth = mix(self.lining,lin('e3edcf'),.55*G(z-681,8))
                col = mix(cloth,skin,exposed)*shade
                ring.append(self.vertex(pos,col,weights,(.625-.13*exposed,0,.063),exposed))
            if z>=1025:
                ankle_band.update(ring)
            self.bridge(rim,ring)
            if self.male and z<=743:
                self.panels[2].extend(self.base.fs[-len(ring):])
            if i == len(rows)-1:
                self.seam(ring)
            rim = ring
        first = len(self.base.v)
        self.foot(s,rim,ankle_band)
        # Run the same weight field over the leg, transition loops and foot
        # after rounding the ankle. Leave the forefoot and five digits intact.
        flex = {'Shin'+side(s),'Foot'+side(s)}
        rear_axis = scale_body((0,FOOT[1],GROUND)).y
        for j in range(start,len(self.base.v)):
            if flex.issuperset(self.base.influences[j]):
                _,y,z = scale_body(self.point(j))
                self.base.influences[j] = ankle_weights(s,y-rear_axis,SOLE-z)
        self.detail.update(rim)
        self.detail.update(range(first,len(self.base.v)))

    def foot(self, s, ankle, ankle_band):
        label = 'Foot'+side(s)
        w = {label:1}
        # Transverse stations from the heel to the five toe roots.
        # centre X, Y, top, sole height, medial width, lateral width
        rows = [(1,667.7,1079.45,1088.1,5.1,6), (1,665.25,1073,1095,10.62,11.76),
                (1,662.1,1067,1100.24,14.71,15.35), (1,658,1061,1103.44,16.95,17.38),
                (1,652,1056,1104.9,18,18.7), (1,646,1054,1105,18.7,19.3),
                (1,637,1051,1104.45,18.9,20), (1,627,1052,1102.9,19.3,20.7),
                (.6,618,1055,1101.06,19.2,21.5), (0,609,1061,1100.16,19.5,23),
                (0,602,1066.3,1100.97,21.2,24), (-.5,593,1072,1102.72,24,25.3),
                (-1,584,1077.7,1104.74,26.4,27.34), (-1,575,1081.86,1105,28.45,29.11),
                (-.7,569,1084.56,1104.5,29.25,29.12), (0,564,1087.17,1104.2,28.68,28.34),
                (0,559,1089.58,1103.75,27.78,27.85)]
        # Extra stations along the rounded heel and the medial arch. Keep
        # the original indices on the ankle opening and metatarsal spread.
        heel = [rows[0],(1,666.89,1076.34,1091.65,8.18,8.71),
                rows[1],(1,663.85,1069.92,1097.98,12.94,13.65),
                rows[2],(1,660.16,1063.94,1102.3,16.04,16.6)]
        instep = [(9.5,(0,605.5,1063.6,1100.47,20.11,23.56)),
                  (10.5,(-.24,597.5,1069.46,1101.73,22.52,24.72)),
                  (11.5,(-.75,588.5,1074.9,1103.8,25.19,26.34))]
        stations = sorted([*enumerate(heel,-3), *enumerate(rows[3:],3), *instep])
        grid = []
        for i,(cx,y,top,bottom,inside,outside) in stations:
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
                yy = y+q*(2.24*u+3.58*u*u)+3.08*ease_span((y-647)/19)
                # Lift only the medial border. Keep both contact pads
                # and the outer edge weight-bearing in the neutral pose.
                arch = 6.67*G(y-605,23.9)*max(0.,-u)**.84*(1-v)
                arch -= 1.57*G(y-610,22)*max(0.,u)*(1-v)
                arch += 1.55*G(y-606,18)*max(0.,-v)**2
                x += 1.33*G(y-609,19)*max(0.,-u)**2
                tendon = max(G(x-q,2.61) for q in (-14,-5,3,11,18))
                arch += 1.23*G(y-586,22)*tendon*max(0.,v)
                if v<0:
                    v = -(1-(1-abs(v))**1.56)
                z = (bottom+top)/2 - (bottom-top)*v/2-arch
                z += (1.82*u+.48)*q*max(0.,v)
                pad = G(y-656,18)+G(y-576,13)
                rose = .064+.42*G(y-671,14)+.24*G(y-569,17)+(.11+.47*pad)*max(0.,-v)
                # Roll the ball of the foot across several stations, so the
                # forefoot and web already follow as each toe starts to curl.
                load = blend(label,'Toes'+side(s),(593-y)/28)
                r.append(self.flesh(foot_point(s,x,yy,min(GROUND,z)),load,rose,1.-.057*q*G(y-562,3)))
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
        self.cap(grid[0],foot_point(s,1,671.58,1083.9),lin('fdb7a4'),w)
        heel_cap = grid[:3]
        grid = grid[3:]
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
            intermediate.append(self.flesh(p,w,.15))
        self.bridge(ankle,intermediate)
        self.bridge(intermediate,hole)
        # Ease heel and instep into the ankle without shrinking either
        # bearing surface. Keep a full support ring under the heel and ball.
        ankle_band.update(intermediate)
        ankle_band.update(hole)
        self.soften(ankle_band,.39,4)
        arc = {i for row in heel_cap[1:]+grid[:-1] for i in row
               if i is not None and self.point(i).z<GROUND-.7}
        self.soften(arc,.332,3)
        rim = grid[-1]
        top = rim[-5:] + rim[:6]
        bottom = rim[19:8:-1]
        ends = {0:rim[23:18:-1], 5:rim[5:10]}
        pad = {'Toes'+side(s):1.}
        roots = split_roots(self.base,5,top,bottom,ends,lambda a,b,t:self.divide(a,b,t,pad))
        webs = set(r for root in roots for r in root)
        for k,root in enumerate(roots):
            self.seam(root)
            x0 = (-19.44,-6.94,3.85,13.87,22.65)[k]
            y0 = (558.93,558.53,559.1,560.8,562.55)[k]
            # Follow the ball into the toe pads in a shallow arc. Round off
            # the ends before the nail rim and keep the webs above the sole.
            z0 = (1097.92,1098.9,1099.43,1099.97,1100.38)[k]
            length = (25.8,24.3,21.5,18.1,14.2)[k]
            spread = (-.24,-.08,.025,.18,.26)[k]
            rx = (7.0,5.25,4.95,4.48,3.98)[k]
            rz = (5.96,5.05,4.74,4.27,3.83)[k]
            section = ((0.,1.02),(.14,.991),(.26,.969),(.38,.95),(.54,.907),(.68,.939),
                       (.79,.912),(.88,.823),(.94,.676),(.975,.45),(.992,.257),(1.,0.))
            def centre(t):
                return (x0+spread*t,y0-length*t,
                        z0+.68*t+.31*sin(pi*t)-.48*G(t-.97,.13))
            def digit(t,a,extra=0.):
                x,y,z = centre(t)
                scale = radius_at(t,section)
                r = rx*scale*(1.-.022*G(t-.115,.145))+extra
                curve = cos(a)
                pulp = .69*G(t-.735,.21)*max(0.,-curve)
                crease = .275*G(t-.445,.059)*abs(curve)
                height = rz*scale+extra+pulp-crease+2.22*G(t,.39)*max(0.,curve)
                return foot_point(s,x+r*sin(a),y,min(GROUND,z-height*curve))
            bone = TOES[k]+side(s)
            self.joints[bone] = ('Toes'+side(s),foot_point(s,*centre(0)),foot_point(s,*centre(1)))
            for t in (.104,.181,.26,.332,.398,.445,.493,.552,.655,.739,
                      .819,.88,.924,.954,.975,.992):
                ring = []
                for j in range(12):
                    a = tau*(j-1)/12
                    fold = G(t-.445,.037)*cos(a)**2
                    tint = .146+.295*t*t+.316*max(0.,-cos(a))+.24*fold
                    ring.append(self.flesh(digit(t,a),blend('Toes'+side(s),bone,t*2.75),tint,1.-.153*fold))
                self.bridge(root,ring)
                if t<.2:
                    webs.update(ring)
                root = ring
            self.cap(root,foot_point(s,*centre(1.)),lin('ffbeaa'),{bone:1})
            self.nail('Petal nail',lambda u,t,r:digit(.558+.338*t,(.673 if k==0 else .619)*u,r),bone,True)
        self.soften(webs,.448,3)
