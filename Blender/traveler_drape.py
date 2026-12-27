"""Pose corrections for the two separate clothes, in units relative to Hips."""
import numpy as np

UNIT = .0015


def ease(t):
    t = np.clip(t,0.,1.)
    return t*t*(3.-2.*t)


def fold(points,top,male):
    """Map the flat flower to the lap as the knees rise. The reverse petals
    follow the seat. A mid-way target carries the cloth around the legs."""
    x,f,z = points.T
    drop = -z
    radius = np.maximum(.01,np.hypot(.78*x,f))
    a = f/radius
    front,back = np.maximum(a,0.),np.maximum(-a,0.)
    posed = points.copy()
    if top:
        # Shorten the front panel at the crease, leaving the back and the
        # shoulder weights alone. The free tails fan out over the side seams.
        t = ease((drop+94)/104)
        w = ease((drop+80)/65)
        posed[:,0] += t*x*(.11+.14*w)
        posed[:,1] += t*(front*(43 if male else 17)+a*7)
        posed[:,2] += t*((71 if male else 47)*front+14)+w*(drop+16)*.31
        return posed,None
    # Longitudinal stations along the flower, from waist to petal tips.
    # Section centres and radii preserve a hollow volume under the lap.
    h = [-116,-86,-65,-40,0,40,85,130,181,225]
    def curve(*keys):
        return np.interp(drop,h,keys)
    w = ease((drop+107)/50)
    nominal = curve(37,39,42,49,66,72,79,85,94,99)
    ribs = radius-nominal
    center = curve(0,0,0,3,17,43,83,127,178,217)
    up = curve(116,86,65,40,3,-18,-23,-18,-7,-6)
    ahead = curve(37,42,57,84,126,162,200,242,282,317)
    crest = curve(116,86,70,70,81,92,103,110,119,123)
    behind = curve(-37,-42,-46,-50,-58,-58,-47,-18,25,65)
    tail = curve(116,86,65,40,-1,-42,-80,-102,-113,-101)
    # The front flattens onto the thighs. Retain the ridges between
    # individual petals and keep the sides outside the flexed knees.
    roundness = np.sqrt(np.maximum(0.,1.-a*a))
    lift = front*(1.+.32*(1.-front))
    f2 = center+front*(ahead-center)+back*(behind-center)
    f2 += ribs*(a*.35+roundness*.12)
    z2 = up+lift*(crest-up)+back*(tail-up)+a*.47*ribs
    follow = ease((drop+46)/171)
    x2 = x*(1.+.306*ease((drop+70)/95)-.16*follow)+.065*follow*f2
    # Lift the side petals with the wider thigh as the knee comes up.
    cradle = ease((drop+74)/43)*(1.-follow)
    x2 += .048*x*cradle
    z2 += 6.8*follow*front+4.7*front*ease((drop+105)/39)*(1.-follow)
    z2 += (11.2*front+4.7*roundness)*cradle
    posed[:,0] += w*(x2-x)
    posed[:,1] += w*(f2-f)
    posed[:,2] += w*(z2-z)
    mid = (points+posed)*.5
    mid[:,1] += 48*ease((drop+42)/160)*(.45+.55*front)
    mid[:,2] -= 16*follow
    return posed,mid


def seated_skin(ob,local,origin,basis,male):
    # Round the hip crease on the inside of a deep bend. With linear skinning
    # alone, a 100-degree rotation folds the front rows back on themselves.
    # Trace a circular arc tangent to the trunk and the raised thigh. Apply
    # its difference in the bind pose, using each vertex's real bone weights.
    x,f,z = local.T
    d = -z
    angle = np.deg2rad(105 if male else 103)
    radius = 69. if male else 67.
    span = radius*np.tan(angle*.5)
    t = np.clip(.5+.5*d/span,0.,1.)
    phi = angle*t
    influences = {group.index for group in ob.vertex_groups if group.name.startswith('Thigh.')}
    weight = np.zeros(len(local))
    ids = np.flatnonzero((np.abs(d)<span)&(np.abs(x)<91)&(f>0))
    for i in ids:
        weight[i] = sum(a.weight for a in ob.data.vertices[int(i)].groups if a.group in influences)
    c = 1.-weight*(1.-np.cos(angle))
    s = weight*np.sin(angle)
    y1 = radius-(radius-f)*np.cos(phi)
    d1 = -span+(radius-f)*np.sin(phi)
    k = ease(f/34)*ease((span-np.abs(d))/22)*ease((91-np.abs(x))/8)
    g = c*c+s*s
    posed = local.copy()
    posed[:,1] += k*((c*y1-s*d1)/g-f)
    posed[:,2] -= k*((s*y1+c*d1)/g-d)
    if not ob.data.shape_keys:
        ob.shape_key_add(name='Basis',from_mix=False)
    key = ob.shape_key_add(name='Seated hips',from_mix=False)
    key.data.foreach_set('co',(origin+basis*posed).astype('f').ravel())
    key.value = 0.


def bind(meshes,rig,male):
    origin = np.array(rig.data.bones['Hips'].head_local)
    basis = np.array([UNIT,-UNIT,UNIT])
    for ob in (meshes[3],*meshes[5:]):
        top = ob==meshes[5]
        vertices = np.empty(len(ob.data.vertices)*3,dtype='f')
        ob.data.vertices.foreach_get('co',vertices)
        local = (vertices.reshape(-1,3)-origin)/basis
        # The wearer and the two detachable clothes all use linear blend
        # skinning, matching the imported Unity rig during extreme bends.
        for mod in ob.modifiers:
            if mod.type=='ARMATURE':
                mod.use_deform_preserve_volume = False
        if ob==meshes[3] or (male and not top):
            seated_skin(ob,local,origin,basis,male)
            ob.data.update()
            continue
        for name,points in zip(('Lap fold','Half fold'),fold(local,top,male)):
            if points is None:
                continue
            if not ob.data.shape_keys:
                ob.shape_key_add(name='Basis',from_mix=False)
            key = ob.data.shape_keys.key_blocks.get(name) or ob.shape_key_add(name=name,from_mix=False)
            key.data.foreach_set('co',(origin+basis*points).astype('f').ravel())
            key.value = 0.
        ob.data.update()
