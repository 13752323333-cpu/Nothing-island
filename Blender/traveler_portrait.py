"""The full-length travelers' portrait pass, in the original sculpt coordinates.

Transform all samples of a feature together, including the closed lid, oral
contact and moving eyes. The standalone Muguet 14 portrait stays independent.
"""
from math import cos, sin, tau, pi, tanh
from mathutils import Vector as V
import muguet as m
from muguet import B, G, ease_span as smooth, lin, mix, vec
from traveler_body import design
from traveler_curves import refine_skin


def ear_fold(part):
    """Subdivide the inside of the cup, retaining the silhouette and helix."""
    assert len(part.v)==11*40 and not part.keys
    def support(data):
        out=[]
        for row in range(11):
            out.extend(data[40*row:40*(row+1)])
            if 5<=row<10:
                # Midpoint of the radial arc. At the centre use a straight
                # last segment so the two sides of the cup never cross.
                for i in range(row*40,row*40+40):
                    u,v=data[i],data[i+40]
                    q=(u+v)*.5
                    if row<9:
                        q+=(u+v-data[i-40]-data[i+80])*.05
                    out.append(q)
        return out
    part.v=support(part.v)
    part.col=support(part.col)
    part.prop=[tuple(a) for a in support([V(a) for a in part.prop])]
    part.fs.clear()
    part.seams.clear()
    rows=[list(range(i,i+40)) for i in range(0,len(part.v),40)]
    part.strip(rows,rev=part.v[0].x>0)
    for j,k in enumerate(rows[3]):
        part.seams.append((k,rows[3][j-1]))
    # The Y-shaped inner fold rises from the concha. Both arms soften
    # before reaching the rolled rim or the point of the ear.
    for i in range(6*40,len(part.v)):
        x,y,z=design(part.v[i])
        a=abs(x)
        weight=smooth((i//40-5)/3)
        branch=G(z-282+.34*(a-86),2.35)*G(a-92,11.9)
        root=G(z-282-.37*(a-86),2.63)*G(a-82,10.6)
        hollow=G(z-290,7.9)*G(a-74,8.4)
        ridge=weight*max(branch,root)
        part.v[i]=vec((x,y-1.68*ridge+.41*hollow*weight,z))
        c=mix(part.col[i],lin('d88770'),weight*(.21+.12*hollow))
        part.col[i]=mix(c,lin('ffb89b'),.42*ridge)


def cut(male):
    """Fit the jawlines and the complete orbit in each facial expression."""
    eye = 273.4 if male else 275.3
    axis = 34.7 if male else 33.8
    shift = .69 if male else 1.92
    inset = 1.012 if male else 1.052
    drop = -.08 if male else .46
    narrow = .037 if male else -.027
    span = 1.006 if male else 1.05
    target = m.iris_x+shift-(.39 if male else .193)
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
        # Follow the base of the jaw back to the ear. Keep a rounded
        # pad under the chin when its silhouette passes in front of the neck.
        lower = smooth((z-298)/34)
        hinge = smooth((y-571)/57)*smooth((662-y)/27)
        z -= (3.72 if male else 3.43)*lower*hinge
        tip = smooth((z-322)/16)*smooth((602-y)/28)
        y += (2.01 if male else 1.71)*tip
        z += (.79*G(a-20,9)-2.14*G(a,12)-.82)*tip
        x *= 1+lower*(.033*G(a-21,10)-.018*G(a-38,13))*smooth((636-y)/35)
        y += 1.16*G(a-32,18)*G(z-311,13)*smooth((606-y)/29)*smooth((z-295)/11)
        # Lip volume, the valley above the chin and a shallower vermilion.
        lips = smooth((32-a)/15)*smooth((607-y)/26)
        x *= 1-(.067 if male else .037)*G(z-316,12)*lips
        z += (.32-.143*(z-313.5))*G(z-317,11)*lips
        # Bring the corners up as the lips meet, retaining lip contact
        # and the same curvature in the smile and its resting shape.
        z += (.21*G(a,5.9)-1.16*G(a-11.78,5.8))*G(z-315,7.3)*lips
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
        dz = drop+(.38-.27*u)*u-narrow*h-(1.97 if male else .14)*tail
        corner = (-.19 if male else .65)*temple+.57*nasal
        corner += (.28 if male else .69)*smooth((h+6)/16)
        corner -= (.34 if male else .61)*G(u-.914,.229)*G(h+7.,5.2)
        dz += corner*smooth((18.2-h)/10.2)
        dx = shift+(inset-1)*(a-axis)
        dx += (.62 if male else 1.52)*nasal-1.09*tail
        if not iris:
            dx += temple*(.24*G(h+4.,3.1)-.87*G(h-3.73,5.2))
            dx += nasal*((.79 if male else 1.31)*G(h-1,6.1)-.29*G(h-5,3.1)-.57*G(h+6,3.6))
            dz += .55*nasal*G(h,4.5)-.24*temple*G(h,4.5)
        # The iris is a little nearer the nose than the lid centre. Conform
        # the re-centred cap to the depth of the sclera even on side glances.
        if iris:
            dz -= (.25 if male else .57)+(.045 if male else .036)*h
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
                rim = G(z-275,4.6)
                shade = G(abs(x)-79,27)*G(z-288,13.7)
                tone = mix(part.col[i],lin('f5aa88'),.19*t)
                part.col[i] = tone*(.855-.416*shade+.085*rim)
                if part.name=='Bell ear':
                    z += (.27 if male else 2.31)*t+(1.66 if male else 2.36)*sin(pi*t)-(2.87 if male else .42)*G(z-299,17)
                    part.v[i] = vec((x*(1-.067*t),y+6.4*t,z))
                else:
                    # A bent tube pinches on the inner turn. Sweep horizontal
                    # sections instead, with both ends inside the cheek.
                    t = (i//8)/10
                    angle = (i%8)*tau/8+pi/2
                    arc = sin(pi*t)
                    r = .095+1.94*arc**1.16*(1.1-.25*t)
                    u = (56.1+2.1*t+6.36*arc)*(1 if x>0 else -1)
                    depth = 640.6+1.4*t+2.82*arc
                    z = 276.+13.42*t-(2.87 if male else .42)*G(t-1.73,1.26)
                    part.v[i] = vec((u+r*cos(angle),depth+1.2*r*sin(angle),z))
                    part.col[i] = mix(part.col[i],lin('e39b80'),.36)
            if part.name=='Bell ear':
                ear_fold(part)
            continue
        if part.name=='Neck':
            continue
        iris = part.name in ('Iris • Peridot','Corneal light')
        part.v = [fit(p,iris) for p in part.v]
        for label,key in part.keys.items():
            part.keys[label] = {i:fit(p,iris) for i,p in key.items()}
    # Keep the model-space fibre bake centred on the fitted cap.
    m.iris_x = target
    m.iris_z += drop-(.25 if male else .57)
    m.iris_rx *= span
    m.iris_rz *= 1.-narrow-(.045 if male else .036)


def glint(part):
    """Reshape the reflection on the curved cap, in every expression."""
    main = len(part.v)>80
    def shine(points):
        middle = sum(points,V((0,0,0)))/len(points)
        for p in points:
            x,y,z = design(p)
            scale = .995 if main else .651
            a = x+(scale-1)*(x-middle.x/m.unit)+.171*(z-473+middle.z/m.unit)
            if not main and 473-middle.z/m.unit<m.iris_z-4:
                a += .98
            b = z+(scale-1)*(z-473+middle.z/m.unit)+(.31 if main else .84)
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
    green = lin('75a03d' if male else '63885a')
    honey = lin('cde765' if male else 'e6d88c')
    still = lin('27341a' if male else '2b3830')
    for part in B[1]:
        if part.name=='Corneal light':
            glint(part)
        elif part.name=='Sclera':
            for i,p in enumerate(part.v):
                v = (design(p).z-m.iris_z)/m.iris_rz
                u = (abs(design(p).x)-m.iris_x)/17.49
                shade = .238*smooth((.17-v)/.88)+.123*smooth((u-.43)/.54)
                c = mix(mix(part.col[i],lin('fff8ed'),.32),lin('a06652'),shade)
                # Pearly transition from the inner white to the skin.
                part.col[i] = mix(c,lin('fff3dc'),.54*smooth((-u-.36)/.43)*smooth((v+.84)/.77))
        elif part.name=='Iris • Peridot':
            for i,p in enumerate(part.v):
                ring,j = divmod(i,48)
                angle = tau*j/48
                v = (design(p).z-m.iris_z)/m.iris_rz
                if ring<4:
                    c = mix(lin('1b2019'),still,.31+.52*v)
                    c += lin('89a796')*.105*G(v+.19,.25)
                    c = mix(c,green,.103*smooth((v-.061)/.401))
                else:
                    c = mix(still,green,smooth((v+.36)/.86))
                    c = mix(c,honey,.95*smooth((v-.24)/.52))
                    # Vary the length of the fine fibres. Keep the dark
                    # pupil and outer ring continuous on the moving cap.
                    streak = sin(11*angle+.13*ring+.6*sin(3*angle))
                    grain = sin(19*angle+.17*ring+.72*sin(7*angle))
                    c *= 1+(.069*streak+.049*grain)*G(ring-7.4,3.2)
                    c += lin('ffeab2')*.095*G(v-.72,.22)*G(ring-8.,1.35)
                    # A narrow amber collar and outer olive ring frame the
                    # fibres. The upper arc reflects the cool sky under the lid.
                    c += lin('ecb95e')*.19*G(ring-5.5,1.13)*G(v-.42,.29)
                    c += lin('afcfcc')*(.065 if male else .086)*G(ring-7,1.92)*G(v+.54,.19)
                    if ring==4:
                        c = mix(c,still,.613 if male else .242)
                    if ring>=9:
                        edge = mix(lin('20191a'),lin('46462d'),smooth((v+.42)/1.42))
                        c = mix(c,edge,(.415,.964,1.)[ring-9])
                        c = mix(c,honey,.195*smooth((v-.24)/.66))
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
                blush = G(a-38,18.2)*G(z-297,13.5)
                tint = lin('ffb18b' if male else 'ffbc99')
                c = mix(c,tint,.126*G(z-292,42))
                c *= 1.+lin('fffdfc')*.028*G(z-294,28)
                c[1:] *= (.901,.848)
                c = mix(c,lin('ff806b' if male else 'ff8376'),(.268 if male else .31)*blush)
                c = mix(c,lin('ffd4bb'),.153*G(a-14,10)*G(z-294,7))
                # A small bounced highlight sits just above the warm nostril
                # shadow. Keeping them separate gives the nose real relief.
                nose = G(x,6.15)*G(z-295.9,6.4)
                c = mix(c,lin('f08868' if male else 'ff9a85'),(.477 if male else .229)*nose)
                c *= 1.-(.289 if male else .19)*G(x-2.3,3.15)*G(z-297.4,5.1)
                c = mix(c,lin('c86957'),.38*G(x,4.63)*G(z-298.1,2.9))
                c = mix(c,lin('ad6551'),.265*G(a-2.,2.13)*G(z-299.95,2.17))
                c = mix(c,lin('ffae8f'),.41*G(x,3.96)*G(z-293.1,3.64))
                c *= 1.-(.118 if male else .08)*G(x-1.32,3.8)*G(z-295.8,3.7)
                c += lin('ffcfac')*1.16*G(x+1.31,1.72)*G(z-294.4,2.23)
                c *= 1-.358*G(z-237-14*G(a,12),20)-.241*G(a-58,12)*G(z-277,37)
                c *= 1-.11*G(a-37,22)*G(z-254,9)
                lid = G(a-32,17)*G(z-264-.018*(a-32)**2,4.2)
                c = mix(c,lin('954e39'),.28*lid)
                c = mix(c,lin('c8725e'),.057*G(a-32,16)*G(z-291,3.84))
                inner = G(a-19.1,7.6)*G(z-279,10.1)
                c = mix(c,lin('fff1d9'),(.54 if male else .814)*inner)
                # Shade the underside in depth. A dark patch painted on the
                # side of the cheek reads as a dent whenever the face turns.
                jaw = smooth((z-297)/18)*smooth((a-12)/17)
                jaw = max(jaw, smooth((z-306)/21)*smooth((y-564)/20))
                c = mix(c,lin('ffc7a7' if male else 'ffccae'),.49*jaw)
                c *= 1-.198*smooth((z-326+.43*a)/14)*smooth((y-562)/24)
                c *= 1-.22*G(x,14)*G(z-(311.4 if male else 314),4.3)*smooth((y-554)/6)
                if abs(x)<15 and 321<z<329 and y<563:
                    c += lin('ffd3bd')*.085*G(x+2.5,4.2)*G(z-325,2)
                part.col[i] = c
        elif part.name=='Lower lash':
            part.col = [mix(c,lin('e1a885'),.56) for c in part.col]
        elif part.name=='Nostril':
            part.col = [lin('b4786a')]*len(part.v)
        elif part.name in ('Chestnut lashes','Waterline'):
            lid_margin(part, male)
        elif part.name=='Soft brow':
            for i,p in enumerate(part.v):
                x,y,z = design(p)
                # Taper the ends into the temple. Rowan has straighter brows.
                p.z -= m.unit*((2.11 if male else .43)-.36*G(abs(x)-32,13))
                p.y += m.unit*(m.surface(x,473-p.z/m.unit)-m.surface(x,z)-.72)
                part.col[i] = mix(lin('a99481'),lin('987768'),G(abs(x)-30,14)*(.63 if male else .54))
        elif part.name=='Tongue':
            part.col = [mix(c,lin('a62c39'),.34) for c in part.col]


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
            pigment = mix(lin('f5cbb0'),lin('24100d'),smooth((t+.092)/.27))
            width = .649+.125*smooth(t/.34)+.48*roll
        else:
            roll = smooth((t-.706)/.245)
            pigment = mix(mix(lin('ffefd5'),lin('edb49a'),smooth((t-.19)/.56)),lin('42211b'),roll)
            width = .56+2.1*roll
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
                end = 2.9 if male else 2.57
                outer = end-(.204 if upper else .399)*j+.32*G(j,2.24)
                inner = 1.19+(.064 if upper else -.156)*j+.33*smooth(j/4)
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
            u = (a-(34.88 if male else 35.41))/17.62
            z0 = (277.45 if male else 279.63)-(.94 if male else .58)*u-1.71*u*u
            # Centre the upper band on the closed skin seam; the
            # lower band rolls under it without opening a bright slit.
            z0 += (.63 if male else 1.19)-(2.03 if male else 1.91)*u*u
            z0 += (.047 if male else .116)*u
            z0 -= (.37 if male else .158)*G(a-26.,6.1)*smooth((a-19.)/4)
            h = z-(274.39 if male else 276.25)
            depth = y0+.61*(y-y0-.0102*h*h)+.91*smooth(h/8)
            closed[i] = vec((x,depth,z0+.62+.027*h+.00034*h**3))
        B[0].remove(bottom)


def refine(male):
    # Join the margins themselves to form the temporal corner.
    B[0][:] = [p for p in B[0] if p.name!='Silk lash']
    gaze(male)
    # A reflection is already modelled on each cornea. Reduce the broad
    # studio reflection over the pupil so it retains its forest-green core.
    m.mats[1].node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value = .106
    cut(male)
    porcelain(male)
    join_lids(male)
    refine_skin(male)
    hairline(male)
    frame_face(male)
    if not male:
        falling_silver()
        waves()


def frame_face(male):
    # Follow the projection of the final brow. Carry the flyaway cards
    # through the same field as their parent locks, including the tips.
    for part in B[2]:
        if not male and part.name=='Three strand plait':
            for p in part.v:
                x,y,z = design(p)
                # Thicken the braid around its sloping centre line. It
                # hangs below the ear before rolling over the shoulder.
                fold = G(z-333.,42.)
                axis = 649.-.94*(z-322.)
                p.y += m.unit*fold*(.42*(y-axis)-8.8+17.8*smooth((z-328)/27))
                p.z -= m.unit*fold*10.4
                p.x += m.unit*fold*(x-61.)*.195
        if male and part.name=='Nape curl':
            for p in part.v:
                x,y,z = design(p)
                sweep = smooth((z-259)/57)*G(abs(x)-51.,24.)
                p.y -= m.unit*sweep*10.72
                p.z -= m.unit*sweep*5.67
        above_eye = male and part.name=='Cheek sweep' and max(design(p).z for p in part.v)<280
        for p in part.v:
            x,y,z = design(p)
            if part.name in ('Parted fringe','Soft fringe','Veil • fringe','Moon silk'):
                # Tuck the fine ends into the temple instead of grazing
                # the cheek, where the alpha test can expose a white speck.
                if part.name=='Veil • fringe':
                    p.y += m.unit*9.1*smooth((z-267)/24)*smooth((abs(x)-32)/10)
                f = smooth((z-201)/42)*smooth((284-z)/17)*smooth((593-y)/31)
                p.y -= m.unit*f*((5.2 if male else 9.4)*G(x,21.)+2.1)
                t = f*smooth((z-231)/31)*G(x-9.5,17)
                p.x -= m.unit*t*(.64 if male else 2.28)
                p.z -= m.unit*t*(2.15 if male else 5.29)
            elif part.name in ('Cheek','Cheek sweep','Temple','Side locks'):
                # Keep the cheek wisps just outside the orbit, so a
                # profile view still shows both the iris and the canthus.
                f = smooth((z-226)/36)*smooth((350-z)/31)*smooth((652-y)/38)
                edge = smooth((z-271)/24)*smooth((326-z)/20)
                lift = 4.5*G(z-258,23)+2.3*G(z-285,18)
                if part.name=='Cheek':
                    lift += (2.1 if male else 2.9)*G(z-285,11)
                    p.x *= 1.+f*edge*G(abs(x)-47.,9.5)*(.013 if male else .088)
                elif part.name=='Cheek sweep':
                    if y<594:
                        p.x *= 1.+f*edge*.046
                    lift += 4.1*edge*G(y-600,13)
                    if above_eye:
                        # This short wisp belongs over the temple. Keep its
                        # end behind the far edge of the eye in profile.
                        lift -= 16.1*G(z-271.,21.)
                elif part.name=='Temple':
                    lift += 2.42*edge
                    if male:
                        # Keep the temple lock outside the round of the
                        # cheek all the way to its visible, tapered tip.
                        turn = smooth((z-269.)/22.)
                        p.x += m.unit*turn*(5.16 if x>0 else -5.16)
                        p.y += m.unit*turn*3.24
                    else:
                        p.z -= m.unit*2.31*smooth((z-318)/20)
                        p.x *= 1.-.027*smooth((z-307)/29)
                p.y -= m.unit*f*lift


def hairline(male):
    for part in B[2]:
        for i,p in enumerate(part.v):
            x,y,z = design(p)
            # Soften the exposed root parting behind the forelock, and
            # graduate the hair from bright silver to a cool inner shadow.
            if part.name=='Crown • lining':
                p.z += m.unit*5.4*G(z-158,24)*G(y-640,74)
                p.y += m.unit*3.2*G(y-705,18)*G(z-222,50)
            if part.name in ('Parted fringe','Soft fringe'):
                p.z += m.unit*1.84*G(z-252,23)*G(x,18)
            if part.name=='Veil • fringe':
                continue
            col = part.col[i]
            low = smooth((z-238)/82)*smooth((y-596)/67)
            col = mix(col,lin('837e87'),.24*low)
            part.col[i] = col*(1.036-.094*G(z-151,19)-(.082 if male else .024)*G(z-213,63))
    if not male:
        for part in B[2]:
            if part.name not in ('Crown • lining','Nape curl','Combed mantle','Crown sweep','Crown accent'):
                continue
            for p in part.v:
                x,y,z=design(p)
                p.z-=m.unit*(3.1 if part.name=='Crown • lining' else 4.7)*G(z-151,29)*G(y-633,69)
                p.y-=m.unit*6.3*G(z-227,36)*smooth((y-680)/50)
    # Tapered surface strands break up the broad fringe in the game mesh.
    for s in (-1,1):
        m.ribbon('Crown accent',[(5,591,151,.05,.08),(23,555,168,1.61,.65),
                 (31,540,186,1.5,.73),(36,536,211,1.21,.57),(39,541,226,1.06,.46),
                 (51,558,244+s*2,.45,.23),(55,573,251+s*2,.035,.035)],s,1.24,23)
        m.ribbon('Cheek sweep',[(58,588,226,.08,.05),(66,594,244,1.65,.64),
                 (68,609,266,1.64,.72),(61,602,284,1.36,.59),
                 (50,581,298 if male else 304,.036,.05)],s,1.19,20)
    m.ribbon('Soft fringe',[(-5,582,157,.05,.03),(-11,546,178,1.24,.32),
             (-13,533,195,1.58,.62),(-10,532,220,1.16,.49),(-3,538,240,.86,.43),
             (8,552,258,.05,.03)],1,1.21,24)


def falling_silver():
    """The outer twelve nape locks run down the back of the head.
    The inner locks narrow between the wing roots. The temple pair
    passes in front of the hinges and joins the shoulder waves.
    """
    for s in (-1,1):
        # x, depth, row, half width across the back, half depth.
        # Stagger the bends so the edge separates into distinct curls.
        lanes = [
            [(6,706,191,.3,.3),(9,726,218,16,7),(9,727,253,17,8),
             (8,726,283,16,9),(6,727,311,12,10),(6,735,336,10,9),
             (5,755,360,9,10),(5,760,382,8,9),(6,751,403,7,8),
             (6,737,429,6,6),(7,743,450,4,3),(8,752,457,.1,.1)],
            [(30,693,196,.3,.3),(36,714,226,18,9),(33,718,251,17,9),
             (32,719,280,18,9),(23,713,309,16,12),(14,716,333,10,13),
             (10,734,358,8,12),(9,743,380,7,10),(9,732,408,6,9),
             (8,718,426,5,7),(10,715,446,3,5),(9,724,465,.1,.1)],
            [(51,678,206,.2,.2),(57,697,232,17,10),(56,707,260,17,11),
             (48,703,285,19,12),(38,700,309,15,11),(29,695,333,16,10),
             (13,702,354,9,11),(9,715,381,7,12),(9,711,401,6,10),
             (10,696,423,4,7),(9,699,437,.1,.1)],
            [(47,649,211,.2,.2),(54,668,241,9,12),(60,679,268,13,13),
             (64,681,296,14,12),(66,676,323,15,12),(72,675,345,13,11),
             (89,686,370,14,14),(97,689,392,12,13),(93,689,413,9,8),
             (83,677,434,5,6),(85,675,452,.1,.1)],
            [(26,705,217,.1,.1),(28,723,245,6,4),(25,730,276,5,3),
             (22,742,300,3,2.6),(11,757,315,2.6,2.7),(6,753,338,2,2.3),
             (6,742,353,1.6,1.7),(8,738,361,.12,.1)],
            [(11,714,209,.1,.1),(15,729,238,5,4),(21,728,274,4,3),
             (19,726,296,4,3),(13,738,321,3,3),(8,757,342,3,3.2),
             (6,768,362,2.5,2.8),(5,769,385,2,2.5),(4,760,402,1.5,1.8),
             (6,750,414,.08,.1)]]
        for j,points in enumerate(lanes):
            path=[]
            for x,y,z,w,d in points:
                bend=smooth((z-235)/98)
                y+=s*bend*(3.4*sin(z*.046+j*2.13)+(4 if j==4 else 0))
                z+=s*bend*(6.2*cos(j*2.31)+3.2*sin(z*.039))
                path.append((s*x,y,z,w,d))
            part=m.Part(2,'Long wave')
            part.steps=12
            part.influences=[]
            m.guide(path,part.name)
            rows=[]
            for i in range(25):
                t=i/24
                x,y,z,w,d=m.flowing(path,t)
                anchor=V((x,y,z))
                axis=V((m.flowing(path,t+.001)-m.flowing(path,t-.001))[:3]).normalized()
                twist=s*(.27*sin(7*t+1.38*j)+.18)*smooth((346-z)/37)
                across=V((cos(twist),-sin(twist),0))
                back=axis.cross(across).normalized()
                across=back.cross(axis)
                ring=[]
                carry=smooth((z-266)/(98 if j==3 else 67))
                for k in range(part.steps):
                    a=tau*k/part.steps
                    u=cos(a)
                    p=anchor+across*(w*u)+back*(d*(sin(a)-.27*u*u))
                    if j!=3:
                        # Roll the back locks into the channel between
                        # the leading edges of the folded wings.
                        tuck=smooth((p.y+p.z-1016)/36)
                        limit=3.1+8.6*smooth((p.z-305)/66)
                        limit-=3.1*G(p.z-407,18)*smooth((p.y-734)/40)
                        p.x=mix(p.x,limit*tanh(p.x/(1.2*limit)),tuck)
                    bright=(.945,.81,.81,.953,1.13,1.06)[j]
                    col=mix(m.satin(t,a,p)*bright,lin('c9c8c4'),.12)
                    col*=1.-.18*u*u-.09*G(z-312,29)
                    ring.append(part.pt(p,col,(.345,0,.052)))
                    part.influences.append({'Head':1-carry,'Chest':carry})
                rows.append(ring)
            part.strip(rows)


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
            b = 36+55*u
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
            path=[(x,y-7*smooth((z-324)/35)*(1-u)**3,z,w,d) for x,y,z,w,d in path]
            wave(s,path,phi,.95+.087*sin(phi))
        for j in range(3):
            k = j+(.4 if s<0 else -.1)
            wave(s,[(58,682,268,.05,.04),(66+5*k,674,289,3,1.6),
                    (71+5*k,667,315,4,1.43),(89+4*k,668,343+6*k,3.1,1.28),
                    (104+4*k,674,376+4*k,2.63,1.09),(98+6*k,683,401+9*k,2.1,.84),
                    (105+9*k,676,420+10*k,.96,.46),(123+6*k,669,432+10*k,.04,.02)],
                 1.81*k,1.12,8)
        # A slender tip follows the helix into the plait.
        m.ribbon('Cheek sweep',[(65,621,249,.12,.1),(69,631,271,2.8,1.25),
                 (68,633,294,3.67,1.21),(63,628,311,3.32,.91),
                 (56,620,324,2.35,.88),(47,609,334,.08,.04)],s,.9,23)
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
