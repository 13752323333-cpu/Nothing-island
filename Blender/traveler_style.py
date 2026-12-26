"""Shared tailoring and botanical ornament for the full figures."""
from math import sin, cos, pi, tau
from mathutils import Vector as V

import bpy
import numpy as np

import muguet as m
from muguet import B, Part, unit, G, lin, mix, ease_span, vec
from traveler_wings import socket
from traveler_body import design, side, GOLD, CLOTH, THREAD, torso_weights

def textile(name, grid, colour, finish=CLOTH, closed=True, weights=None, thickness=0.):
    part = Part(3,name)
    rows = []
    if weights:
        part.influences = []
    for i,line in enumerate(grid):
        row = []
        for j,p in enumerate(line):
            u = i/(len(grid)-1)
            v = j/(len(line)-int(not closed))
            tint = colour(u,v,p) if callable(colour) else colour
            row.append(part.pt(p,tint,finish))
            if weights:
                part.influences.append(weights(p))
        rows.append(row)
    part.strip(rows,closed)
    if thickness:
        part.shell = thickness
    return part


def cord(points, r=1., col=GOLD, finish=THREAD, n=6, label='Braid', weights=None):
    # Use a stable section for trim that turns all the way around a hem.
    points = [V(p) for p in points]
    closed = (points[0]-points[-1]).length<.01
    if closed:
        points = points[:-1]
    previous = None
    grid = []
    for j,p in enumerate(points):
        a = points[j-1] if j or closed else p
        b = points[(j+1)%len(points)] if j<len(points)-1 or closed else p
        axis = (b-a).normalized()
        hint = V((0,0,1)) if abs(axis.z)<.92 else V((0,1,0))
        cross = (previous if previous is not None else hint).cross(axis).normalized()
        normal = axis.cross(cross).normalized()
        previous = normal
        grid.append([p+r*(normal*cos(tau*i/n)+cross*sin(tau*i/n)) for i in range(n)])
    if closed:
        # Share start and end vertices at the nearest rotation of the section.
        shift = min(range(n),key=lambda j:(grid[-1][0]-grid[0][j]).length)
    obj = textile(label,grid,col,finish,weights=weights)
    if closed:
        ring = list(range(len(obj.v)-n,len(obj.v)))
        dest = [(i+shift)%n for i in range(n)]
        obj.strip([ring,dest])
        obj.seams.extend(zip(dest,dest[1:]+dest[:1]))
    return obj


def trim(path, r=1., tint=GOLD, steps=48, **kw):
    return cord([path(i/steps) for i in range(steps+1)],r,tint,**kw)


def rowan():
    """Re-fit every expression, including the lid margin, around a lower brow."""
    outer = [p for p in B[0] if p.name=='Silk lash'][4::5]
    B[0][:] = [p for p in B[0] if p.name not in ('Silk lash','Lower lash') or p in outer]
    def shape(v):
        x,y,z = design(v)
        orbit = G(z-275,28)*G(abs(x)-32,43)*ease_span((628-y)/38)
        z -= (1.91-.046*(z-275.4))*orbit
        z += 1.38*ease_span((z-297)/41)
        x *= 1+.053*G(z-310,28)*ease_span((abs(x)-14)/23)
        x *= 1-.028*ease_span((abs(x)-68)/59)
        x += .9*(1 if x>0 else -1)*orbit*ease_span(abs(x)/14)
        y += .75*G(z-295,12)*G(x,6.7)*ease_span((576-y)/12)
        y -= 1.2*G(z-332,13)*ease_span((614-y)/35)
        y += 1.05*G(z-305,16)*G(x,18)*ease_span((603-y)/46)
        mouth = G(z-314,15)*ease_span((33-abs(x))/20)*ease_span((610-y)/29)
        x *= 1+.153*mouth
        z += (1.13-.163*(z-314))*mouth
        return vec((x,y,z))
    for part in B[0]+B[1]:
        part.v = [shape(v) for v in part.v]
        for key,positions in part.keys.items():
            part.keys[key] = {i:shape(v) for i,v in positions.items()}
        if part.name == 'Soft brow':
            brow = np.array(part.v).reshape(-1,8,3).mean(1)
            for j,p in enumerate(part.v):
                x,y,z = design(p)
                z0 = 473-brow[j//8][2]/unit
                z = 246.5 + (z0-246.5)*.98 - .031*(abs(x)-29) + (z-z0)*1.2
                part.v[j] = vec((x,y-1.37,z))
                part.col[j] = lin('8e7664')
        if part.name == 'Iris • Peridot':
            for j,c in enumerate(part.col):
                x,y,z = design(part.v[j])
                v = (z-m.iris_z+1.91)/(m.iris_rz*1.031)
                # The cap has a fixed number of samples per radial station.
                # Use the ring index so the pupil does not inherit eyelid offsets.
                r = j//48
                colour = mix(lin('122011'),lin('92cd3e'),.33+1.06*v)
                c = mix(c,colour,.835)
                if r<=4:
                    c = lin('1a230e')*(.67+.79*max(0,v))
                if r>=10:
                    c = lin('28331a')
                part.col[j] = c*(.78+.19*G(v-.51,.32))
        if part is m.head:
            for i,c in enumerate(part.col):
                x,y,z = design(part.v[i])
                if 281<z<310 and 17<abs(x)<60:
                    c = mix(c,lin('fa8167'),.345*G(z-294,11)*G(abs(x)-44,15))
                if y < 570 and abs(x)<8:
                    c = mix(c,lin('e18d78'),.31*G(z-300,3.27)*G(x,5.71))
                part.col[i] = c*np.array([1.,.94,.885])
    m.iris_rz *= 1.031
    m.iris_x += .9
    m.iris_z -= 1.91
    # Short silver cut. Keep the skull lining and replace every long-hair guide.
    B[2][:] = [part for part in B[2] if part.name=='Crown • lining']
    base = B[2][0]
    for p in base.v:
        x,y,z = design(p)
        if z>234:
            p.z += .155*(z-234)*unit
        if y>643:
            p.x *= 1.+.095*G(z-279,41)
    for o in list(m.paths.objects):
        if o.name.startswith('Guide •'):
            bpy.data.objects.remove(o,do_unlink=True)
    for s in (1,-1):
        for layer in range(2):
            count = 8 if layer==0 else 7
            for k in range(3,count):
                a0 = .38+(pi-.34)*(k+.47*layer)/(count-1)
                h = 1.59+.521*(1-cos(a0)) + .09*sin(4*k+1.7*s) - .25*layer
                if a0 < 1.64:
                    h -= .32
                elif a0 < 2.34:
                    h += .068
                locks = Part(2,'Nape curl')
                locks.steps = 14
                rows,controls = [],[]
                for i in range(25):
                    u = i/24
                    tilt = a0+.305*sin(pi*u)+.19*layer-.13*cos(a0*3.1)*u*u
                    tilt += .26*G(a0-1.8,.4)*ease_span((u-.51)/.39)
                    az = s*tilt
                    t = .047+(h-.047)*u
                    fall = max(.002,1-u**(3.+.68*(k%3)))
                    breadth = (.38-layer*.096)*fall**.85
                    lift = (5.+layer*4.5)*(.45+.56*sin(pi*u))
                    lift += 2.3*sin(7*u+k*1.876)+3.1*u**6
                    def point(phi,dist):
                        pt = m.dome(phi,t)+dist*m.skin_normal(phi,t)
                        pt.x += s*6.7*sin(a0)*u**7
                        pt.z -= (5.+7*sin(a0))*u**6*layer
                        pt.y += (8+sin(4*a0)*3)*u**6
                        return pt
                    ring = []
                    width = breadth*77*sin(min(pi/2,t))
                    for j in range(locks.steps):
                        a = tau*j/locks.steps-pi/2
                        x,d = m.crescent(a)
                        p = point(az+x*breadth,lift+width*.58*d)
                        tint = m.satin(u,a,p)*(.973+.055*cos(3*k+layer))
                        ring.append(locks.pt(p,tint,(.325,0,.047)))
                    rows.append(ring)
                    if not i%3:
                        controls.append((*point(az,lift),max(width,.03),max(.17*width,.02)))
                locks.strip(rows)
                m.guide(controls,locks.name)
        # Short sideburns, flicks behind the ears and the soft broken fringe.
        m.ribbon('Crown sweep',[(1,606,152,1,.5),(22,583,150,10,4.4),(45,573,161,16,5.5),
                 (60,572,182,17,6.2),(66,579,202,16,5.3),(74,591,222,13,5.6),
                 (81,609,242,7,2.4),(92,636,257,.07,.04)],s,1.022)
        m.ribbon('Crown sweep',[(2,608,154,.4,.1),(25,592,152,8.7,3.8),
                 (48,585,164,14.7,5.4),(66,586,185,16.2,5.5),(77,597,215,16,5.3),
                 (83,621,236,10,3.9),(85,631,250,.08,.04)],s,1.02)
        m.ribbon('Crown sweep',[(1,612,152,1,.5),(33,593,149,12,4.7),(59,597,162,18,5.9),
                 (73,601,185,19,5.7),(80,611,210,17,5.6),(80,620,239,14,4.4),
                 (78,634,252,8,3.4),(83,648,258,.07,.08)],s,.975)
        m.ribbon('Crown sweep',[(1,611,153,1,.7),(34,609,149,14,4.6),(61,622,164,20,6.4),
                 (77,638,191,21,6.5),(81,651,218,20,5.2),(85,665,239,12,4.6),
                 (91,680,252,6,2.4),(95,694,249,.08,.08)],s,1.04)
        m.ribbon('Crown sweep',[(7,622,154,.4,.3),(32,641,152,11,4.4),(54,658,163,16,5.3),
                 (68,675,191,18,6.2),(74,685,222,16,5.1),(76,696,251,12,4.3),
                 (83,709,266,6,2.6),(88,723,267,.06,.06)],s,1.01)
        m.ribbon('Crown sweep',[(1,607,153,3,1.7),(13,586,149,12,4.8),(37,566,158,15,5.7),
                 (53,563,176,15,5.6),(66,568,197,10,4),(79,581,214,.07,.08)],s,1.055)
        m.ribbon('Temple',[(48,566,199,3,1),(58,575,221,9,4),(67,599,237,12,4.2),
                 (69,616,259,10,4.2),(63,611,281,7,3.5),(52,593,298,.1,.1)],s,1.03)
        m.ribbon('Side locks',[(54,576,210,4,1.8),(65,590,235,9.3,4),
                 (71,614,254,10,4.4),(68,622,288,10,3.5),(52,612,305,.1,.1)],s,1.02)
        m.ribbon('Cheek sweep',[(55,571,221,.5,.2),(63,583,241,2.4,1.4),
                 (65,592,261,2.1,1),(61,584,276,.1,.1)],s,1.09,24)
        m.ribbon('Cheek',[(48,574,211,.2,.1),(61,587,232,8.6,4.4),
                 (65,598,250,9.8,4.3),(64,603,270,8.1,3.7),(60,596,285,5.3,2),
                 (50,585,296,.08,.05)],s,1.018,26)
        m.ribbon('Cheek sweep',[(62,595,236,.6,.25),(69,603,262,4.1,1.65),
                 (69,610,279,3.73,1.95),(62,606,299,3,1.21),(51,600,306,.05,.05)],s,1.058,24)
        m.ribbon('Crown accent',[(1,598,156,.1,.1),(24,559,158,3,1.4),
                 (44,545,177,3,1.3),(58,549,194,2,1.3),(69,563,206,.06,.06)],s,1.13)
    meadow_fringe()
    nape(True)
    temple_finish(True)
    for part in B[3]:
        for v in part.v:
            x,y,z = design(v)
            v.x += unit*(.43+3.1*G(x-96,8))
            v.y -= unit*(8.7+10.3*G(x-91,10))
            v.z += unit*(5.4*G(z-240,25)+6.4*G(z-194,13))

def silver_breeze():
    # Keep the silhouette around the face and turn the long plait forward.
    # Lift the back locks above the hinges so they can clear a wing stroke.
    discard = {'Under hair','Loose silk','Long wave','Nape curl'}
    B[2][:] = [p for p in B[2] if p.name not in discard]
    for o in list(m.paths.objects):
        if o.name.split('.')[0] in {'Guide • '+name for name in discard}:
            bpy.data.objects.remove(o,do_unlink=True)
    # The long portrait mantle was fitted over a much broader cape. Replace its
    # back guides with short sweeps rather than compressing their bends.
    old = [p for p in B[2] if p.name=='Combed mantle']
    guides = sorted((o for o in m.paths.objects if o.name.startswith('Guide • Combed mantle')),
                    key=lambda o:o.name)
    assert len(old)==len(guides)
    for part,guide in zip(old,guides):
        if max(design(p).z for p in part.v)>280:
            B[2].remove(part)
            bpy.data.objects.remove(guide,do_unlink=True)
    for s in (-1,1):
        for i,(start,end,extent,width,rise,slip) in enumerate([
                (69,111,2.16,17,5.5,-5),(89,128,2.29,19,6.3,-9),
                (109,143,2.45,18,6.55,-11),(134,158,2.39,18,7.6,-12),
                (152,173,2.53,17,6.2,-9),(172,182,2.42,13,5.2,-4)]):
            m.sweep(s,2,start,end,extent+.057*sin(i*3.8+s),width,rise,slip)
            part = B[2][-1]
            for v in part.v:
                x,y,z = design(v)
                t = ease_span((z-245)/77)
                v.y += unit*t*(4.3*sin(z*.052+2.36*i)+2.1)
                v.x *= 1-.073*t
        m.ribbon('Crown sweep',[(3,605,154,.1,.1),(21,588,151,10,4.45),
                 (42,582,159,15,5.5),(58,581,176,16,5.9),(72,589,198,16,6.1),
                 (76,605,222,14,5.1),(83,629,244,8,2.8),(85,654,251,.07,.1)],s,1.015)
        m.ribbon('Crown accent',[(9,601,150,.04,.02),(41,585,158,2.4,1.3),
                 (60,581,173,2.5,1.2),(74,589,197,2.6,1.17),(79,615,223,.03,.03)],s,1.07,29)
    for part in B[2]:
        for p in part.v:
            x,y,z = design(p)
            if z<270:
                continue
            if part.name=='Crown • lining':
                p.z += unit*.536*max(0,z-270)
                p.y -= unit*9.*ease_span((z-270)/44)
            elif part.name in ('Moon silk','Three strand plait'):
                t = ease_span((z-316)/75)
                p.x *= 1.-.224*t
                p.y += unit*4*t
                p.z += unit*.225*max(0,z-322)
    nape(False)
    temple_finish(False)
    for part in B[3]:
        if part.name=='Knot' or part.name.startswith('Silk bow'):
            for p in part.v:
                x,y,z = design(p)
                p.x *= .776
                p.y += unit*4
                p.z += unit*.225*max(0,z-322)


def blade(name,path,palette,follow,rows=15,cols=9,thickness=.9,glow=.102):
    """Cupped, tapered blade. Both faces turn around the same rounded rim."""
    root,wall,tip,edge = (lin(c) for c in palette)
    panel = Part(3,name)
    panel.influences = []
    grid = []
    for i in range(rows+1):
        t = i/rows
        row = []
        for j in range(cols):
            u = 2*j/(cols-1)-1
            p = path(t,u)
            col = mix(root,wall,ease_span(t/.57))
            col = mix(col,tip,ease_span((t-.64)/.36))
            col = mix(col,edge,.75*(.14+.86*t)*abs(u)**8)
            col *= 1+.092*G(u,.19)-.065*G(abs(u)-.62,.22)
            row.append(panel.pt(p,col,(.55+.16*abs(u),.016+.08*abs(u)**6,glow)))
            panel.influences.append(follow(p))
        grid.append(row)
    panel.strip(grid,False)
    panel.shell = thickness
    return panel


def petal_layers():
    colours = [('dcbf97','fff6dd','fffdf6','ecc778'),
             ('e5cba6','fff9ec','fffdf4','f2d38a'),
             ('dec69c','fff7e5','fffffb','e9c77e')]
    # Overlapping sepals are rooted in a continuous opaque flower cup.
    def cup(t,a):
        r = 51+53*t+4*sin(pi*t)
        d = 39+44*t
        z = 510+162*t-9*t*cos(a)+5*t**6*cos(13*a)+31*t*t*max(0.,-cos(a))**2
        sway = 2.8*max(0.,-cos(a))*G(z-636,42)
        return V((r*sin(a),632-d*cos(a)+8*t+sway,z))
    base = [[cup(i/10,tau*j/78) for j in range(78)] for i in range(11)]
    textile('Corolla • core',base,'e7e2cc',(.63,0,.055),
            weights=petal_weights,thickness=1.2)
    # Stagger the whorls. The outer leaves begin at the heart of the bud,
    # following the trunk before curling away and covering the inner roots.
    layers = [(14,525,209,134),(13,516,182,131),(11,504,157,124)]
    for level,(count,start,length,width) in enumerate(layers):
        for j in range(count):
            a = tau*(j+(level%2)*.52+.08*level)/count
            phase = 1.73*j+level*.94
            start_z = start+8*cos(phase)+4.5*sin(a)
            drop = length-15*cos(a)+5.7*sin(phase)-6*level*.24
            drop += (52-8*level)*max(0.,-cos(a))**1.53
            def path(t,v):
                bulge = sin(pi*t)
                edge = abs(v)
                sway = .12*t+.187*sin(a)*t*t+.05*sin(phase)*bulge
                taper = (.016+.984*(1-t**5.1))**.72
                arc = (.66+.76*sin(pi*t*.87)**.8)*taper
                b = a+sway+v*pi/count*arc
                r = 52+(width-57-4*cos(a))*t-5*(1-ease_span(t/.22))
                r += (9+1.75*level+2.7*sin(phase))*bulge+1.85*level*ease_span(t/.42)
                r += (3.55*G(v,.16)-7.6*v*v+2.35*v)*bulge
                r += (7.2+1.4*level)*t**7
                r += 6.1*t*sin(phase)*edge*bulge
                z = start_z+drop*t+6.3*v*v*bulge+3.8*sin(phase)*v*bulge-2.7*t**6
                r -= 11.6*G(z-555,46)*(.86+.14*cos(a))
                x = r*sin(b)
                y = 632+12*t*t+8.6*t*max(0,-cos(b))-(r*.79+2.2*t)*cos(b)
                y += 2.8*max(0.,-cos(b))*G(z-636,42)
                return V((x,y,z))
            blade('Corolla • '+str(level+1),path,colours[(j+level)%3],
                  petal_weights,rows=13,cols=9,thickness=1.02)
            # The pale midrib emerges gradually from the base of the blade.
            coords = []
            for k in range(8):
                t = .26+.66*k/7
                p = path(t,0)
                p += V((sin(a),-cos(a),-.34))*.43
                coords.append(p)
            cord(coords,.47,'e8cd8a',(.48,.16,.072),
                 n=4,weights=petal_weights,label='Corolla • rib')
    # Flow across the waist, from points staggered between the growing tips
    # of the upright petals. The cross-section gradually unfolds into a fan.
    for j in range(10):
        a = (j+.48)*tau/10
        phase = 2.74*j+.85
        z0 = 436+12*sin(phase)+12*cos(3*a)
        end = 636-13*cos(a)+14*cos(phase)+23*max(0.,-cos(a))**2
        def sepal(t,u):
            z = z0+(end-z0)*t
            flared = ease_span((z-480)/99)
            roll = sin(pi*t)**.93
            spread = (.042+sin(pi*t)**.53)*(.307+.19*flared)
            b = a + spread*u + (.133+.111*sin(a))*flared-.12*(1-flared)*sin(2*a)
            k = max(0.,min(1.,(z-423)/218))
            w,d = m.interp([(66,48),(67,51),(64,50),(61,49),(70,58),
                            (85,72),(100,85),(109,91),(113,95)],k)
            grow = roll*(3.6+2.4*G(u,.21)-6.6*u*u+2.2*u+2.2*sin(phase))
            grow -= 4.1*(1.-ease_span(t/.32))
            grow += 9.5*t**6
            grow += (5+4*cos(a))*G(z-572,49)
            z += roll*(u*u*5+1.75*u*sin(phase))
            return V(((w+grow)*sin(b),632+flared*6-(d+grow)*cos(b),z))
        blade('Corolla • sepal',sepal,colours[j%3],petal_weights,
              rows=20,cols=9,thickness=1.)
        def ridge(t):
            p = sepal(.349+.585*t,0)
            return p+V((sin(a),-cos(a),-.13))*.38
        trim(ridge,.48,'e4c37c',steps=17,n=4,
             weights=petal_weights,label='Corolla • midrib')


def petal_weights(p):
    if p.z < 551:
        return torso_weights(p.z)
    t = ease_span((p.z-563)/175)
    s = 1 if p.x>0 else -1
    x = ease_span(abs(p.x)/58)
    return {'Hips':1-.56*t, 'Petal'+side(s):.28*(1+x)*t,
            'Petal'+side(-s):.28*(1-x)*t}


def heart():
    # Radii of the pearly bud follow the same stations as the central surface.
    def point(a,z,dist=0):
        table = np.array([(369,29,596,654),(385,51,593,666),(396,63,590,674),
                                (414,66,585,678),(433,65,582,679),(451,64,581,680),
                                (474,62,582,679),(501,57,587,677),(524,55,589,675),
                                (546,59,587,676),(572,68,582,683)])
        w,front,back = [np.interp(z,table[:,0],table[:,i]) for i in (1,2,3)]
        return V(((w+dist)*sin(a),(front+back)/2-((back-front)/2+dist)*cos(a),z))
    # Two softly scalloped lines trace the lip of the flower. They belong to
    # the fitted top so the detail leaves the avatar with that item.
    for i,r in enumerate((1.15,.67)):
        def garland(t):
            a = tau*t
            z = 380+4.5*(1+cos(10*a))+i*4.2+5.2*cos(a)
            return point(a,z,3.3)
        trim(garland,r,'e0bb78' if i else 'fff0c6',steps=120,n=5,
             weights=lambda p:torso_weights(p.z),label='Lily • piping')
    tint = ('edd5b0','fffcf3','fff8de','ead095')
    for j in range(10):
        a = j*tau/10
        front = max(cos(a),0)
        def petal(t,v):
            u = sin(pi*t)**.82
            z = 541 - (119+33*front+6*sin(j*2.2))*t + u*(4*v*v+2*v)
            b = a+.21*t*sin(a)+.1*sin(t*pi)+v*.405*(.22+u)*(1-.97*t**7)
            return point(b,z,-2.5+u*(6.7-4*v*v+1.95*G(v,.18))+3.1*t)
        blade('Lily • bud',petal,tint,lambda p:torso_weights(p.z),rows=12,cols=7,thickness=.84)
    # An amber seed and faint stamens are grown directly into the flower.
    for s in (1,-1):
        for j in range(2):
            def vein(t):
                a = s*((.12+j*.26)*sin(pi*t*.93)+.12*t)
                z = 411+104*t+8*j
                return point(a,z,2.6+4.2*sin(pi*t))
            trim(vein,.72 if not j else .47,'e9c677',steps=21,n=4,
                 weights=lambda p:torso_weights(p.z),label='Lily • stamen')
            m.orb(3,'Pollen pearl',vein(.91),(1.64,1.34,2.5),'fff0ad',8,5,THREAD)
    for r,y,col in [(7.6,584,'c7a14b'),(6.2,581,'f9ca5b')]:
        jewel = m.orb(3,'Honey drop',(0,y,409),(r,4.,1.38*r),col,14,8,
                      (.21,.45,.11) if r>7 else (.12,.03,.425))
        for p in jewel.v:
            p.x *= 1-.34*(p.z/unit-64)/11
    m.orb(3,'Spark',(1.2,577,407),(1.,.66,1.7),'fff8da',8,4,(.22,0,.85))


def tailor(body):
    start = len(B[3])
    if body.male:
        sprout()
        mid = len(B[3])
    else:
        heart()
        mid = len(B[3])
        petal_layers()
    for i,part in enumerate(B[3][start:],start):
        part.wardrobe = 1 if i<mid else 2
    # The wings leave the back through a pair of small pearl-coloured bases.
    for s in (-1,1):
        y,z = socket(body.male)-2,413
        for dx,dy,rz,col in ((0,0,15,'c7b07c'),(0,3,12,'fff9dc')):
            foot = m.orb(3,'Wing hinge',(s*(21+dx),y+dy,z),(5.2,8.7,rz),col,12,8,(.34,.19,.065))
            foot.follows = {'Chest':1}
            foot.finished = True


def sprout():
    """Split sage shorts and an ivory shoot ending just above the leg fork."""
    def growth(p):
        if p.z < 551:
            return torso_weights(p.z)
        k = .35*ease_span((p.z-551)/64)
        return {'Hips':1-k,'Petal'+side(1 if p.x>0 else -1):k}
    def shirt(a,t,loft=0):
        w,d = m.interp([(61,44),(68,50),(68,51),(69,52),(72,54),
                        (78,57),(85,62),(89,65),(91,66)],t)
        u = sin(a)
        v = cos(a)
        ripple = t*(1.3*cos(9*a+.35*t)+.75*sin(6*a-.21*t))
        ripple -= 3.8*(1.-ease_span(t/.53))
        h = 601+14.*abs(v)**9-11*u*u+3.5*sin(4*a)
        z = 458+(h-458)*t
        return V(((w+loft+ripple)*u,632+5*t*t-(d+loft+ripple)*v,z))
    grid = [[shirt(tau*j/72,t) for j in range(72)] for t in
            (0,.1,.21,.32,.44,.56,.68,.79,.88,.937,.982,1)]
    def tint(u,v,p):
        base = lin('fff9e2')*(.935+.065*cos(v*tau*7-.008*p.z))
        return mix(base,lin('e9eabe')*(.967+.041*cos(v*tau*9)),.86*ease_span((p.z-535)/76))
    textile('Seedling • shirt',grid,tint,weights=growth,thickness=1.)
    trim(lambda q:shirt(tau*q,.959,1.28),.84,'d3b872',steps=86,weights=growth)
    trim(lambda q:shirt(tau*q,1.,.94),1.18,'f4e6b1',steps=86,weights=growth)
    # Each hip carries one free leaf. Keep the gap between the legs legible.
    for s in (-1,1):
        for k in range(2):
            def hip(t,v):
                a = s*((1.32+.59*k)-.48*t+.37*v*(.034+sin(pi*t)**.68))
                p = shirt(a,.09+.91*t,-4.1+13.7*t+sin(pi*t)*(3.4-5*v*v+2.4*G(v,.15)))
                p.z += (54 if k==0 else 33)*t**2.3+4.8*v*v*sin(pi*t)
                p.x += s*11*t*t
                return p
            blade('Seedling • hip',hip,('dce7bf','c8d89e','e3edc2','e4c57c'),growth)
            trim(lambda t:hip(.27+.64*t,0)+V((s*.12,-.1,-.08)),.62,'efd694',steps=16,n=5,weights=growth)
        # A low V-shaped collar made from two leaves tucked over the shoulders.
        def cap(t,v):
            edge = .028+sin(pi*t)**.71
            c = V(m.interp([(0,584,414),(18,589,404),(41,600,393),
                            (68,612,387),(86,616,393),(102,623,401)],t))
            a = pi*(.67-.78*t)
            c += V((v*4.1,v*(14+10*t)*cos(a),v*12*sin(a)))*edge
            c -= V((0,1.-t,t))*(6+2.8*G(v,.18)-5.6*v*v)*edge
            c.y += 7.*v*v*edge
            c.x *= s
            return c
        def yoke(p):
            k = .31*ease_span((abs(p.x)-45)/55)
            return {'Chest':1-k,'Clavicle'+side(s):k}
        blade('Seedling • shoulder',cap,('89a178','a6c289','d4e2b4','debe73'),yoke,
              rows=20,cols=9,thickness=1.5)
        trim(lambda t:cap(.03+.92*t,0)+V((0,-.82,-.63)),.73,'e8cc85',steps=21,n=5,weights=yoke)
    for r,y,c in ((10.7,582.5,'ba8c43'),(9.2,580.4,'f6d88a'),(7.7,578,'eaa83b')):
        m.orb(3,'Sap',(0,y,412),(r,3.5,.82*r),c,16,10,(.23,.42,.154))
    m.orb(3,'Sunlit',(-2,574.67,409.5),(2.3,.49,1.13),'fff8d7',10,5,(.18,.01,.92))
    # Crossed cords and two small rows of dull-gold eyelets sit just
    # above the fitted panel. Keep them clear of the free hem below.
    for s in (-1,1):
        for j in range(4):
            z = 425+12*j
            y = (579.,577.9,577.4,578.)[j]
            m.orb(3,'Eyelet',(s*10,y,z),(2.1,2.6,2.1),'b18e4f',8,6,THREAD)
            if j<3:
                trim(lambda t:(s*10*(1-2*t),y-1.1-(2.6+.72*s)*sin(pi*t),z+12*t),
                     1.36,'d4af6c' if s==1 else 'b79156',steps=9,n=6,
                     weights=lambda p:torso_weights(p.z),label='Seedling • ties')



def meadow_fringe():
    # One curved cowlick and a pushed centre lock. Part at the eyebrows, ending
    # over the bridge; a slightly higher crest breaks the silhouette on the left.
    m.ribbon('Parted fringe',[(-4,604,152,1,1),(-7,565,163,14,6),
             (-8,547,182,20,7),(-6,540,205,22,7.2),(-4,542,228,19,6.2),
             (0,547,248,12,4.3),(5,552,260,7,2.7),(11,557,267.6,.08,.08)],tone=1.054)
    m.ribbon('Soft fringe',[(-2,592,155,.5,.3),(3,557,171,7,2.4),
             (8,542,188,10,4.6),(11,539,209,11,3.7),(13,543,228,7,2.6),
             (13,549,241,4.8,1.4),(9,554,253,.05,.04)],tone=.996)
    m.ribbon('Soft fringe',[(-8,563,164,.3,.1),(-13,544,185,4.3,1.4),
             (-10,533,203,5.4,2.58),(-4,532.7,222,3.2,1.3),(5,536,234,1.8,.8),
             (13,544,237,.05,.04)],tone=1.118)
    m.ribbon('Soft fringe',[(1,596,154,.2,.1),(7,551,173,3,1.5),
             (14,539,190,4.85,1.98),(14.7,536,211,4.65,2.1),(13,539,227,3.5,1.6),
             (10,544,243,1.69,.66),(13,555,261,.06,.04)],tone=1.037)
    for s in (1,-1):
        m.ribbon('Parted fringe',[(1,604,154,.5,.6),(17,565,163,11,4.4),
                 (29,547,182,16,5.6),(35,547,204,15.7,5.4),(41,552,223,13,4),
                 (46,563,238,9,3.3),(55,578,249+s*4,.07,.04)],s,1.037)
        m.ribbon('Soft fringe',[(8,591,153,.3,.16),(23,557,174,5.8,1.92),
                 (29,544,191,6.7,2.83),(30,544,213,5.8,2.5),(28,550,234,3.8,1.3),
                 (35,557,250+s*3,.07,.06)],s,.964)
        m.ribbon('Over ear',[(2,602,155,.5,.4),(31,573,165,13,6),
                 (49,559,184,16,5.7),(55,559,205,17,5.7),(61,568,228,16,5.1),
                 (70,586,248,11,3.4),(83,605,259,5.5,2.1),(94,626,259,.06,.06)],s,1.01)
    m.ribbon('Crown sweep',[(1,612,154,.3,.1),(-26,589,151,7,3),
             (-51,573,165,10,3.6),(-64,569,180,9,4),(-78,574,190,5,2.7),
             (-89,581,190,3,1.4),(-98,594,186,.07,.04)],tone=1.06)
    m.ribbon('Side locks',[(-45,568,187,2,1),(-64,568,210,10,3.6),
             (-77,581,225,8,3.),(-87,590,236,5,2.),(-103,600,238,.07,.1)],tone=.99)
    m.lock([(0,616,156,1,1),(-8,610,146,5.3,3.7),
            (-12,602,136,7.7,4.9),(-10,597,124,7.7,4.5),(-1,602,116,6.5,3.8),
            (10,611,114,4.2,2.75),(21,625,118,3,1.8),(26,634,125,.08,.06)],
           n=14,l=28,label='Ahoge',axis=(.44,-.83,.17))
    for p in B[2]:
        for i,v in enumerate(p.v):
            x,y,z = design(v)
            # The silver nape fades to pale fern green in the last third.
            shade = .89*ease_span((z-259)/51)*ease_span((y-596)/65)
            if p.name=='Over ear':
                shade += .39*ease_span((z-232)/28)
            p.col[i] = mix(p.col[i]*np.array((1.025,1.032,1.004)),lin('90bc98'),shade)
            if z>269 and y>648:
                v.x *= 1-.18*ease_span((z-269)/59)
                v.y -= unit*11*ease_span((z-275)/44)



def temple_finish(male):
    """Seat the temple hair above the ear and sweep the back toward the nape."""
    for s in (1,-1):
        if not male:
            m.ribbon('Crown sweep',[(5,613,155,.2,.2),(29,598,150,11.4,5),
                    (53,597,166,15,5.9),(71,600,186,19,6.1),(78,610,208,21,6.5),
                    (79,622,229,17,5.3),(83,642,244,8,3.5),(88,665,250,.08,.06)],s,1.029)
            m.ribbon('Crown sweep',[(8,611,151,.3,.21),(34,620,154,13,5.2),
                    (60,635,165,16,5.8),(76,643,192,17,6.2),(82,646,215,15,4.5),
                    (86,656,238,13,4.2),(89,669,250,5,1.8),(91,682,252,.07,.07)],s,.988)
        else:
            m.ribbon('Side locks',[(3,610,153,.2,.1),(41,629,157,15,5.2),
                     (64,655,180,19,6.1),(73,670,209,21,6.8),(76,684,236,18,5.5),
                     (77,694,257,12,5.2),(78,705,269,7,3.2),(82,719,272,.03,.08)],s,1.01)
            m.ribbon('Side locks',[(61,651,225,.1,.1),(73,668,249,11,5),
                     (73,669,266,11,4.3),(71,672,277,10,3.5),
                     (67,678,289,6,3.1),(71,691,297,.1,.1)],s,.91)
    for part in B[2]:
        if part.name not in ('Crown • lining','Nape curl','Combed mantle','Crown sweep'):
            continue
        for v in part.v:
            x,y,z = design(v)
            if part.name=='Crown • lining' and y>631:
                k = ease_span((y-631)/44)
                v.z -= unit*k*10*G(z-157,32)
                v.y -= unit*k*(5.3+11.*ease_span((z-260)/35))
                if male and z>282:
                    v.z += unit*.655*(z-282)
            elif part.name=='Nape curl' and male:
                v.y -= unit*5.9*G(y-729,18)*G(z-220,48)
            if not male and part.name=='Combed mantle':
                v.x *= 1.-.091*G(y-606,23)*G(z-199,39)
            if y>633 and z>241:
                # Roll the inner surface away from the recessed concha.
                v.y += unit*max(0.,664-y)*ease_span((z-241)/22)*ease_span((y-633)/10)
    occiput(male)


def occiput(male):
    # Sweep a second, asymmetric parting across the occipital ridge. The
    # pieces continue from the crown to the tips instead of meeting in a row.
    ends = (271,292,278,298,287,303,283,294,275)
    for k,end in enumerate(ends):
        strand = Part(2,'Nape curl')
        strand.steps = 12
        rows,controls = [],[]
        phase = 2.72*k+.54
        for i in range(31):
            t = i/30
            q = sin(pi*t)
            az = pi+(k-4)*(.17+.061*t)+.094*sin(4.93*t+1.57)+.096*t**3*sin(phase)
            h = .026+(pi*.5-.026+(end-237)/84)*t
            width = (.2+.045*q)*(.95+.08*cos(phase))*(1.-.993*t**6)
            height = 4.+7.65*q+1.71*q*sin(4*t+phase)+2.*t**4
            def place(a,lift):
                p = m.dome(a,h)+m.skin_normal(a,h)*lift
                p.x += 6.1*sin(phase)*t**6
                p.y += 2.*sin(6.*t+phase)*q+6*t**9
                p.z += 3.*q*cos(phase+4*t)
                return p
            w = sin(min(pi/2,h))*width*82
            ring = []
            for j in range(strand.steps):
                b = tau*j/strand.steps-pi/2
                u,d = m.crescent(b)
                p = place(az+width*u,height+w*.87*d)
                colour = m.satin(t,b,p)*(1.01+.072*cos(phase))
                if male:
                    colour = mix(colour,lin('98bf9d'),.48*ease_span((p.z-253)/54))
                ring.append(strand.pt(p,colour,(.34,0,.048)))
            rows.append(ring)
            if not i%3:
                controls.append((*place(az,height),w,.21*w))
        strand.strip(rows,True,True)
        m.guide(controls,strand.name)


def nape(male):
    """Short, tapered silver underlayers clear of the roots of the wings."""
    for layer in range(2):
        count = 13 if not layer else 12
        for k in range(count):
            a = (.207+.048*layer)+(pi-.414-.096*layer)*k/(count-1)
            phase = 2.64*k+1.78*layer
            end = 324+11*sin(a)+8.2*sin(phase)-15*layer
            if not male:
                end -= 7
            lock = Part(2,'Nape curl')
            lock.steps = 12
            controls,grid = [],[]
            for i in range(25):
                t = i/24
                f = sin(pi*t)
                root = 213+9*sin(.76*k+2.94*layer)
                z = root+(end-root)*t
                t0 = ease_span((t-.22)/.78)
                theta = a+.08*f*sin(phase)+(.16 if not male else .19)*t*t*cos(a)
                theta += .035*t0*sin(tau*t+.3*k)
                width = (.23-.043*layer)*(.43+.57*f**.62)*(1-.984*t**(7.1 if male else 6))
                depth = (1+layer*6)*f+4.5*t**4
                depth -= (18+4*layer)*(1.-ease_span(t/(.88-.11*sin(phase))))
                def pt(b,loft):
                    x = (69+6*f-19*t0+2.6*sin(phase)*t+loft)*cos(b)
                    y = 646+(76+4*f-30*t0+loft)*sin(b)+14*t0
                    y += (5.6+3.1*sin(phase))*t**6
                    if not male:
                        y += 3.1*t**4+2.1*t0*sin(phase)
                        x += 4.6*sin(phase)*t**3
                    else:
                        x += (7.5*t**6+4.55*sin(tau*t+phase)*t**3)*cos(a)
                        y -= 21*t0+2.*sin(t*6.22)*t0
                        y += 5.8*t**8+5*sin(phase)*t0-8.6*t**3
                        x += 2.2*t0*cos(a)
                    return V((x,y,z))
                ring = []
                for j in range(lock.steps):
                    angle = tau*j/lock.steps-pi/2
                    u,d = m.crescent(angle)
                    p = pt(theta+width*u,depth+width*36*d)
                    col = mix(m.satin(t,angle,p),lin('78ac8d' if male else 'bdd6cf'),
                              (.89 if male else .38)*ease_span((z-266)/59))
                    ring.append(lock.pt(p,col*(.91+.083*layer),(.35,0,.043)))
                grid.append(ring)
                if i%3==0:
                    controls.append((*pt(theta,depth),width*66,width*13))
            lock.strip(grid)
            m.guide(controls,lock.name)
