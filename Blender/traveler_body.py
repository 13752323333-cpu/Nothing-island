"""Continuous fairy surface, from the neck to the fingertips and soles.

The pearly mantle, limbs and digits share their border vertices.
The standing pose is built in the same design coordinates as muguet.py.
"""
from math import cos, sin, pi, tau, sqrt, radians
from collections import Counter

from mathutils import Vector as V
import numpy as np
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
    a = radians(17 if BOY else 20)
    dx = scale*(abs(x)-187-.046*(z-668))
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
    x = x*width-(1 if x>0 else -1)*excess*(.088 if BOY else .268)*ease_span((z-512)/88)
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
    pad = (.635-.0032*(height-24))*ease_span((90-height-.08*rear)/68)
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
    return V((s*(PALM[0]-7.65*entry+.53*u+.848*v), PALM[1]+2.93*entry+.848*u-.53*v,z))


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
                # The opaque, sleeveless base layer stays on the body when
                # either garment is swapped, including at the arm openings.
                pearl = ease_span((zz-366+3*cos(4*a))/18)
                shade = .98-.79*G(z-333,26)
                woven = self.lining*(.92+.061*cos(8*a+.004*z))
                woven = mix(woven,lin('e3edcf'),.62*G(z-385,7))
                col = mix(self.tone*shade,woven,pearl)
                idx = self.vertex(p,col,weights,(.51+.13*pearl,0,.065),1.-pearl)
                r.append(idx)
            if grid:
                prev = grid[-1]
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
            grid.append(r)
        self.cap(grid[0], (0,627,304), self.tone, {'Head':1})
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
        for i,(cx,cy,z,w,d,tilt) in enumerate(rows):
            ring = []
            # Keep softness through the elbow and taper only into the wrist.
            roll = G(z-536,44)
            w *= 1.+(.17 if self.male else .143)*roll-.069*G(z-636,35)
            d *= 1.+.1*roll-.034*G(z-636,35)
            for j in range(24):
                a = tau*(j-4-2.34*ease_span((z-593)/73))/24
                px = cx + 13*ease_span((z-535)/131)
                inner = max(0.,-cos(a))**2
                armpit = (12.4,11.9,5.3,1.77)[i]*inner if i<4 else 0.
                under = (3.2,3.5,.2,0.)[i]*inner if i<4 else 0.
                p = (s*(px + w*cos(a)+armpit), cy+d*sin(a),
                     z-tilt*cos(a)-under + sin(a)*G(z-555,19)*1.9)
                weights = arm_weights(p[2],s)
                ring.append(self.flesh(p,weights,.18*G(z-556,18)+.13*G(z-662,14),1.-.09*G(i,2)))
            self.bridge(rim, ring)
            if self.male and z<=475:
                self.panels[1].extend(self.base.fs[-len(ring):])
            if i == len(rows)-1:
                self.seam(ring)
            rim = ring
        first = len(self.base.v)
        self.hand(s,rim)
        self.detail.update(rim)
        self.detail.update(range(first,len(self.base.v)))
        for i in [*rim,*range(first,len(self.base.v))]:
            x,y,z=self.point(i)
            ref=hand_point(s,0,0,z)
            dx,dy=s*(x-ref.x),y-ref.y
            self.guides[i]=(.53*dx+.848*dy,.848*dx-.53*dy,z)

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
        # A rounded rectangular bed rides the actual last phalanx. The rim
        # sinks back into the skin, leaving no floating bead at the tip.
        part = m.Part(3,name)
        part.follows = {follow:1.}
        part.shell = .21
        grid = []
        for t in (0.,.064,.16,.32,.55,.74,.85,.92,1.):
            row = []
            for j in range(9):
                s = (j-4)/4
                u = s*(.96+.04*sin(pi*t))
                q = t+(.11-.19*t)*s*s
                edge = ease_span((abs(s)-.69)/.31)+ease_span((.13-t)/.13)+ease_span((t-.87)/.13)
                rise = .205+.134*(1-s*s)-.337*min(1.,edge)
                if toe:
                    rise = .96*rise-.074*min(1.,edge)
                tint = mix(lin('e69b8b' if self.male else 'f0ab9f'),lin('ffdfd4'),.29+.47*t)
                tint = mix(tint,lin('fff3df'),.68*ease_span((q-.827)/.123))
                tint = mix(tint,lin('ffead8'),.44*G(q-.151,.12)*G(s,.62))
                tint *= 1.-.155*edge
                row.append(part.pt(surface(u,q,rise),tint,(.368,.012,.062)))
            grid.append(row)
        part.strip(grid,False)

    def hand(self, s, rim):
        label = 'Hand'+side(s)
        w = {label:1.}
        # Knuckle and pad rows above and below the thumb socket remain a
        # single continuous quad patch. The two hands mirror in design space.
        rows = [(674,13.37,10.15,-.55), (679.5,15.2,9.88,-.66),(685,16.43,9.61,-.53),
                (690,16.86,9.26,-.36),(695,17.6,8.56,.24),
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
                ridge = max(G(u-q,3.35) for q in (-12.1,-2.35,7.22,16.58))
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
                    v += (.48+.61*G(z-706.5,4.3))*ridge*ease_span((z-681)/20)
                    v -= .34*G(z-677,2.4)
                pos = hand_point(s,u,v,zz)
                if n == 0:
                    pos = self.point(rim[j]).lerp(pos,.79)
                flush = .084+.255*ridge*G(z-708,5)+.094*G(z-684,6)
                ring.append(self.flesh(pos,arm_weights(z,s),flush+.38*crease,1.-.31*crease))
            for j in range(24):
                if 1<=n<=4 and j>=20:
                    continue
                k = (j+1)%24
                self.base.fs.append((rim[j],rim[k],ring[k],ring[j]))
            self.base.seams.append((rim[12],ring[12]))
            grid.append(ring)
            rim = ring
        thumb = (grid[0][20:]+[r[0] for r in grid[:5]]+
                 grid[4][23:19:-1]+[r[20] for r in grid[3:0:-1]])
        socket = set(thumb)
        self.seam(thumb)
        # The thumb sweeps out of the palm and turns towards the index.
        def thumb_point(t):
            return V((-27.76-15.35*t+4.22*t*t,-2.77-9.5*t+3.14*t*t,689.44+27.94*t-1.23*sin(pi*t)))
        def thumb_surface(t,a,extra=0.):
            tangent = (thumb_point(t+.01)-thumb_point(t-.01)).normalized()
            radial = tangent.cross(V((0,1,0))).normalized()
            back = radial.cross(tangent).normalized()
            r = thumb_radius(t)
            p = thumb_point(t)+radial*((r+extra)*cos(a))+back*((.914*r+extra)*sin(a))
            return hand_point(s,*p)
        def thumb_radius(t):
            return radius_at(t,((0.,6.92),(.22,6.24),(.36,5.93),(.453,5.64),(.51,5.95),
                               (.59,5.76),(.71,5.36),(.81,5.12),(.88,4.66),(.95,3.5),(.984,2.12),(1.,0)))
        bone,tip = 'Thumb'+side(s),'ThumbTip'+side(s)
        joint = hand_point(s,*thumb_point(.47))
        self.joints[bone] = (label,hand_point(s,-15,-4,687),joint)
        self.joints[tip] = (bone,joint,hand_point(s,*thumb_point(1)))
        for t in (0.,.15,.26,.36,.433,.47,.51,.57,.67,.76,.84,.88,.92,.95,.984):
            ring = []
            weights = blend(label,bone,.4+t*3.8) if t<.28 else blend(bone,tip,(t-.34)/.25)
            for j in range(16):
                a = tau*(j-2)/16
                crease = G(t-.47,.029)*max(0.,-sin(a))**2
                p = thumb_surface(t,a,-.34*crease)
                ring.append(self.flesh(p,weights,.16+.22*t*t+.19*crease,1.-.2*crease))
            self.bridge(thumb,ring)
            if t==0.:
                socket.update(ring)
            thumb = ring
        self.soften(socket,.44,3)
        self.cap(thumb,hand_point(s,*thumb_point(1.)),lin('ffbcae'),{tip:1})
        self.nail('Pearl nail',lambda u,t,r:thumb_surface(.61+.34*t,1.115+.631*u,r),tip)
        top = rim[:9]
        bottom = rim[20:11:-1]
        ends = {0:[rim[0]]+rim[23:19:-1], 4:rim[8:13]}
        roots = split_roots(self.base,4,top,bottom,ends,lambda a,b,t:self.divide(a,b,t,w))
        webs = set(r for root in roots for r in root)
        for k,root in enumerate(roots):
            self.seam(root)
            u0 = (-11.92,-2.44,7.2,16.67)[k]
            length = (38.86,43.53,40.09,30.34)[k]*(1.01 if self.male else 1.)
            z0 = (710.1,709.55,709.2,706.66)[k]
            spread = (-5.93,-1.18,4.65,10.17)[k]
            rad = (4.2,4.31,4.02,3.5)[k]*(1.034 if self.male else 1.)
            section = ((0.,1.05),(.12,.992),(.25,.94),(.395,.925),(.464,.998),
                       (.55,.93),(.66,.841),(.734,.875),(.81,.818),(.88,.819),
                       (.92,.757),(.956,.621),(.986,.374),(1.,0.))
            def centre(t):
                flex = (-.37,.11,.25,.66)[k]*sin(pi*t)
                return u0+spread*(t**.936)+flex,.31-(4.47+.5*k)*t*t-.44*k,z0+length*t
            bone,middle,tip = [FINGERS[k]+joint+side(s) for joint in ('','Mid','Tip')]
            for child,parent,a,b in ((bone,label,0,.463),(middle,bone,.463,.738),(tip,middle,.738,1.)):
                self.joints[child] = (parent,hand_point(s,*centre(a)),hand_point(s,*centre(b)))
            def finger(t,a,rise=0.):
                u,v,z = centre(t)
                cc = cos(a)
                r = rad*radius_at(t,section)
                crease = (G(t-.456,.023)+.82*G(t-.735,.021))*max(0.,-cc)**2
                pad = .49*G(t-.879,.092)*max(0.,-cc)
                knuckle = .31*G(t-.45,.07)+.17*G(t-.723,.043)
                dep = .954*r+pad-.39*crease+knuckle*max(0.,cc)
                return hand_point(s,u+(r+rise)*sin(a),v+(dep+rise)*cc,z+.17*r*cc*t)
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
                    line = (G(t-.456,.021)+.77*G(t-.735,.018))*(.58-.42*cos(a))
                    pink = .126+.44*t**3+.22*G(t-.46,.09)+.36*line
                    ring.append(self.flesh(finger(t,a),weights,pink,1.-.17*line))
                self.bridge(root,ring)
                root = ring
            self.cap(root,hand_point(s,*centre(1.)),lin('ffc5b3'),{tip:1})
            self.nail('Pearl nail',lambda u,t,r:finger(.767+.191*t,.719*u,r),tip)
        self.soften(webs,.356,3)

    def leg(self, s, rim):
        start = len(self.base.v)
        self.seam(rim)
        rows = [(41,637,652,39.7,52), (42.3,637,666,40,50)]
        rows += [(43.3,636,681,39,46),(45,634,710,36,40), (47,631,743,33,36),
                 (48,628,772,30,32)]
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
            # Give each leg its own centreline and volume. Preserve the
            # negative space between the knees and the narrow ankle socket.
            cx += (2.6 if self.male else 3.55)*G(z-686,53)
            w *= 1.+(.022 if self.male else .056)*G(z-821,108)
            d *= 1.+(.04 if self.male else .056)*G(z-823,54)
            for j in range(32):
                a = tau*(j-4)/32
                f = cos(a)
                ankle = G(z-1040-4*sin(a),6.3)*sin(a)**6
                tibia = G(z-914,76)*G(sin(a)-.1,.33)*max(0.,f)
                patella = G(z-828,15)*max(0.,f)**6
                muscle = 1.37*sin(a)*G(z-906+21*sin(a),35)
                x = cx+(w+3.05*ankle+muscle)*sin(a)
                x += 1.14*G(z-665,23)*max(0.,-sin(a))**3
                achilles = 1.4*G(z-1025,23)*G(sin(a),.31)*max(0.,-f)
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
            self.bridge(rim,ring)
            if self.male and z<=743:
                self.panels[2].extend(self.base.fs[-len(ring):])
            if i == len(rows)-1:
                self.seam(ring)
            rim = ring
        first = len(self.base.v)
        self.foot(s,rim)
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

    def foot(self, s, ankle):
        label = 'Foot'+side(s)
        w = {label:1}
        # Transverse stations from the heel to the five toe roots.
        # centre X, Y, top, sole height, medial width, lateral width
        rows = [(1,674,1082,1090,5.1,6), (1,671.5,1074,1097,11,12),
                (1,667.5,1066,1102.1,14.7,15.5), (1,662,1061,1104.4,17.2,17.8),
                (1,654,1056,1105,18.8,19), (1,646,1054,1105,18.8,19.4),
                (1,637,1051,1104.75,18.9,20), (1,627,1052,1103,19.3,20.7),
                (.6,618,1055,1100.5,19.2,21.5), (0,609,1060,1099.3,19.5,23),
                (0,602,1065,1100.7,21.2,24), (-.5,593,1070,1103.4,24,25.3),
                (-1,584,1075.5,1104.74,26.6,27.5), (-1,575,1080,1105,28.8,29.6),
                (-.7,569,1083.3,1104.5,29.6,29.4), (0,564,1086.5,1102.9,29.1,28.5),
                (0,559,1088.1,1101.57,27.6,27.6)]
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
                arch = 7.6*G(y-605,23)*max(0.,-u)**.84*(1-v)
                arch -= 2.58*G(y-610,22)*max(0.,u)*(1-v)
                tendon = max(G(x-q,2.61) for q in (-14,-5,3,11,18))
                arch += .79*G(y-584,18)*tendon*max(0.,v)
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
        self.cap(grid[0],foot_point(s,1,675.1,1086),lin('fdb7a4'),w)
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
        self.soften([*ankle,*intermediate,*hole],.32,3)
        rim = grid[-1]
        top = rim[-5:] + rim[:6]
        bottom = rim[19:8:-1]
        ends = {0:rim[23:18:-1], 5:rim[5:10]}
        pad = {'Toes'+side(s):1.}
        roots = split_roots(self.base,5,top,bottom,ends,lambda a,b,t:self.divide(a,b,t,pad))
        webs = set(r for root in roots for r in root)
        for k,root in enumerate(roots):
            self.seam(root)
            x0 = (-19.6,-7.05,3.9,13.95,22.55)[k]
            y0 = (558.93,558.53,559.1,560.8,562.55)[k]
            z0 = (1095.6,1096.21,1096.55,1096.97,1097.36)[k]
            length = (25.2,23.38,20.1,17.31,13.88)[k]
            spread = (-.98,-.36,.35,.97,1.57)[k]
            rx = (7.02,5.34,5.02,4.64,4.09)[k]
            rz = (6.94,5.93,5.53,5.04,4.5)[k]
            section = ((0.,1.),(.14,.946),(.26,.946),(.38,1.004),(.54,.964),(.68,1.),
                       (.79,.979),(.88,.864),(.94,.684),(.975,.455),(.992,.261),(1.,0.))
            def centre(t):
                return (x0+spread*t,y0-length*t,
                        z0+1.04*t+.96*sin(pi*t)-.82*sin(2*pi*t)-.49*G(t-.95,.12))
            def digit(t,a,extra=0.):
                x,y,z = centre(t)
                scale = radius_at(t,section)
                r = rx*scale+extra
                curve = cos(a)
                pulp = .95*G(t-.745,.15)*max(0.,-curve)
                crease = .41*G(t-.445,.042)*abs(curve)
                height = rz*scale+extra+pulp-crease
                return foot_point(s,x+r*sin(a),y,min(GROUND,z-height*curve))
            bone = TOES[k]+side(s)
            self.joints[bone] = ('Toes'+side(s),foot_point(s,*centre(0)),foot_point(s,*centre(1)))
            for t in (.104,.181,.26,.332,.398,.445,.493,.552,.655,.739,
                      .819,.88,.924,.954,.975,.992):
                ring = []
                for j in range(12):
                    a = tau*(j-1)/12
                    fold = G(t-.445,.037)*cos(a)**2
                    tint = .173+.358*t*t+.294*max(0.,-cos(a))+.211*fold
                    ring.append(self.flesh(digit(t,a),blend('Toes'+side(s),bone,t*2.75),tint,1.-.153*fold))
                self.bridge(root,ring)
                root = ring
            self.cap(root,foot_point(s,*centre(1.)),lin('ffbeaa'),{bone:1})
            self.nail('Petal nail',lambda u,t,r:digit(.545+.375*t,.663*u,r),bone,True)
        self.soften(webs,.358,3)
