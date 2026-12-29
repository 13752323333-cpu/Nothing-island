"""Check the two editable fairy figures and portable skin/shape-key exports.

blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- Build/Travelers/Muguet/Muguet-Full.blend Build/Travelers/Rowan/Rowan-Full.blend
"""
from collections import Counter
from pathlib import Path
import json
import math
import sys

import bpy
import numpy as np
from mathutils import Matrix
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from verify_muguet import coordinates, check_face, face_surface
from traveler_studio import palm_axes
from traveler_game import components

BODY_QUADS = 9928
NAIL_VERTICES = 2*9*9


def turn(rig,label,axis,degrees):
    bone = rig.pose.bones[label]
    rest = bone.bone.matrix_local.to_3x3()
    bone.rotation_mode = 'QUATERNION'
    bone.rotation_quaternion = (rest.inverted() @ Matrix.Rotation(math.radians(degrees),3,axis) @ rest).to_quaternion()


def moving_parts(rig,step):
    for suffix,s in (('.L',1),('.R',-1)):
        turn(rig,'UpperArm'+suffix,'Y',-22*s*max(step,0))
        turn(rig,'Forearm'+suffix,'X',-27*abs(step))
        turn(rig,'Thigh'+suffix,'X',-20*s*step)
        turn(rig,'Shin'+suffix,'X',26*max(step*s,0))
        turn(rig,'Foot'+suffix,'X',-11*step)
        turn(rig,'Forewing'+suffix,'Z',s*18*step)
        turn(rig,'Hindwing'+suffix,'Z',s*18*step)
        hinge,_,_ = palm_axes(rig,suffix)
        for k,digit in enumerate(('Index','Middle','Ring','Little')):
            # Exercise a relaxed palm, the start of a grip, and release.
            curl = (5.+k)*step
            for joint,factor in (('',.64),('Mid',1.36),('Tip',.68)):
                bone=rig.pose.bones[digit+joint+suffix]
                axes=bone.bone.matrix_local.to_3x3()
                bend=Matrix.Rotation(math.radians(curl*factor),3,hinge)
                bone.rotation_quaternion=(axes.inverted() @ bend @ axes).to_quaternion()
        turn(rig,'ThumbTip'+suffix,hinge,3*step)
        for k,digit in enumerate(('Hallux','Second','Third','Fourth','Fifth')):
            turn(rig,digit+suffix,'X',(1.+.21*k)*step)
    bpy.context.view_layer.update()


def check_triangulation(xyz,faces):
    # The FBX and GLB importers may select different diagonals. Test the
    # two fixed splits and both length choices, as well as Blender's tessellation.
    v = np.array(faces)
    a = np.sum((xyz[v[:,0]]-xyz[v[:,2]])**2,axis=1)
    b = np.sum((xyz[v[:,1]]-xyz[v[:,3]])**2,axis=1)
    for policy,flip in (('first',np.zeros(len(v),bool)),('second',np.ones(len(v),bool)),
                        ('short',a>b),('long',a<=b)):
        rows = np.where(flip[:,None],np.roll(v,1,axis=1),v)
        triangles = rows[:,[0,1,2,0,2,3]].reshape(-1,3)
        assert_no_hits(xyz,triangles,triangles,policy)


def assert_no_hits(xyz,triangles,welded,pose):
    tree = BVHTree.FromPolygons(xyz.tolist(),triangles.tolist(),all_triangles=True)
    pairs = np.asarray(tree.overlap(tree),dtype=int).reshape(-1,2)
    i,j = pairs[pairs[:,0]<pairs[:,1]].T
    share = np.any(welded[i,:,None]==welded[j,None,:],axis=(1,2))
    assert share.all(), ('Intersecting triangles',pose,i[~share][:3],j[~share][:3])
    return tree


def verify_nails(body,ids):
    """Measure both sides of each nail against the actual triangulated skin in mm."""
    mesh = body.data
    mesh.calc_loop_triangles()
    skin = set(ids)
    points = [v.co*1000 for v in mesh.vertices]
    triangles = [tuple(t.vertices) for t in mesh.loop_triangles if t.vertices[0] in skin]
    tree = BVHTree.FromPolygons(points,triangles,all_triangles=True)
    def height(i):
        hit,normal,_,_ = tree.find_nearest(points[i])
        return (points[i]-hit).dot(normal)
    expected = {d+s for s in ('.L','.R') for d in ('ThumbTip','IndexTip','MiddleTip',
                'RingTip','LittleTip','Hallux','Second','Third','Fourth','Fifth')}
    for part in components(body):
        if len(part)!=NAIL_VERTICES:
            continue
        indices = sorted(part)
        centre = mesh.vertices[indices[40]]
        bone = body.vertex_groups[max(centre.groups,key=lambda g:g.weight).group].name
        assert bone in expected, ('Unexpected nail',bone)
        expected.remove(bone)
        top,back = np.array([height(i) for i in indices]).reshape(2,9,9)
        rim = np.r_[top[0],top[-1],top[1:-1,0],top[1:-1,-1]]
        assert -.27<rim.min() and rim.max()<-.02, ('Exposed nail edge',bone,rim.max())
        assert .24<top[4,4]<=top.max()<.49, ('Nail height',bone,top.max())
        assert (top-back).min()>.08 and back.max()<.07, ('Reversed nail',bone)
    assert not expected, ('Missing nails',expected)
    print('All 20 nail rims, crowns and inner shells verified',flush=True)


def verify_limbs(path):
    """Check the post-import, post-skinning vertices sampled by TravelerAnatomy."""
    with path.open('rb') as stream:
        version = stream.read(4)
        assert version in (b'KLI1', b'KLI2')
        # KLI2 adds four samples of each of seven casts, grounded and airborne.
        samples = 252 if version==b'KLI2' else 196
        count,n = np.fromfile(stream,'<i4',2)
        assert 0<count<1_000_000 and 0<n<6_000_000 and n%3==0
        faces = np.fromfile(stream,'<i4',n).reshape(-1,3)
        assert faces.min()>=0 and faces.max()<count
        limb = np.fromfile(stream,'?',count)
        tags = set()
        for index in range(samples):
            size = int.from_bytes(stream.read(4),'little')
            assert 0<size<80
            tag = stream.read(size).decode('ascii')
            assert tag not in tags
            tags.add(tag)
            xyz = np.fromfile(stream,'<f4',3*count).reshape(count,3)*1000
            assert np.isfinite(xyz).all()
            if index==0:
                # Weld only for adjacency tests. Preserve the actual sampled
                # triangles, excluding separate nail beds embedded in the skin.
                assert tag=='RestBones'
                keys,ids = np.unique(np.rint(xyz*100),axis=0,return_inverse=True)
                surface = ids.reshape(-1)[faces]
                parent = np.arange(len(keys))
                def root(a):
                    while a!=parent[a]:
                        parent[a] = parent[parent[a]]
                        a = parent[a]
                    return a
                for a,b,c in surface:
                    first = root(a)
                    parent[root(b)] = parent[root(c)] = first
                sets = np.array([root(i) for i in range(len(parent))])
                sizes = np.bincount(sets)
                body = sizes.argmax()
                assert sizes[body]==BODY_QUADS+2, 'Lost body seam'
                # Keep the digit coverage check. Test the entire connected
                # surface as well, including the wider shoulders, elbows and
                # knees, against the same animation samples.
                labels = sets[surface[:,0]]
                use = labels==body
                triangles,welded = faces[use],surface[use]
                digits = np.any(limb[triangles],axis=1).sum()
                assert len(triangles)==2*BODY_QUADS and digits>11000
                # Use the welded component IDs only for grouping. Measure
                # contact on the same skinned triangles that Unity renders.
                plates = sizes[labels]==NAIL_VERTICES
                nails,owners = faces[plates].tolist(),labels[plates]
                assert len(set(owners))==20, ('Imported nail count',len(set(owners)))
            skin = assert_no_hits(xyz,triangles,welded,(path.stem,tag))
            nail_tree = BVHTree.FromPolygons(xyz.tolist(),nails,all_triangles=True)
            contact = {owners[j] for i,j in skin.overlap(nail_tree)}
            assert len(contact)==20, ('Lost nail contact',path.stem,tag,set(owners)-contact)
        assert not stream.read(1)
        print(path.stem,len(triangles),'body triangles including',digits,
              'on hands and feet, all 20 nails seated in',len(tags),'Unity poses',flush=True)


def verify_pointed_feet(rig,body,faces):
    # Keep the real-time linear blend and the studio dual-quaternion
    # deformation within the same heel silhouette at the flight extremes.
    skin = next(mod for mod in body.modifiers if mod.type=='ARMATURE')
    original = skin.use_deform_preserve_volume
    def sample():
        bpy.context.view_layer.update()
        graph = bpy.context.evaluated_depsgraph_get()
        return coordinates(body.evaluated_get(graph).data.vertices)*1000
    rest = sample()
    mask = rest[:,2]<150
    widest = 0.
    for dq in (False,True):
        skin.use_deform_preserve_volume = dq
        for angle in (36,54,60):
            for suffix in ('.L','.R'):
                turn(rig,'Foot'+suffix,'X',angle)
                turn(rig,'Toes'+suffix,'X',5)
            pose = sample()
            for s in (-1,1):
                leg = mask & (rest[:,0]*s>0)
                heel = leg & (rest[:,1]>25) & (rest[:,2]<70)
                ball = leg & (rest[:,1]<-75) & (rest[:,2]<35)
                tibia = leg & (rest[:,2]>118)
                protrude = pose[heel,1].max()-pose[tibia,1].max()
                reach = (pose[heel,1].max()-pose[tibia,1].min())/np.ptp(pose[tibia,1])
                point = rest[ball,2].min()-pose[ball,2].min()
                # A single-frame spike at the back of the heel is easy to
                # miss in front views. Compare it with the unposed shin.
                assert 16<protrude<41 and 1.3<reach<1.89 and point>50,(dq,angle,protrude,reach,point)
                widest = max(widest,reach)
            bvh = BVHTree.FromPolygons(pose.tolist(),faces)
            hits = [(i,j) for i,j in bvh.overlap(bvh) if i<j and set(faces[i]).isdisjoint(faces[j])]
            assert not hits, ('Pointed foot intersection',angle,dq,hits[:3])
    for suffix in ('.L','.R'):
        turn(rig,'Foot'+suffix,'X',0)
        turn(rig,'Toes'+suffix,'X',0)
    print('Pointed heels: 36, 54, 60 degrees, linear and dual quaternion bends verified, peak ratio',round(float(widest),3),flush=True)
    skin.use_deform_preserve_volume = original
    bpy.context.view_layer.update()


def test_deformation(meshes,rig):
    # Inspect the actual continuous neck-to-toes topology. Deliberate overlaps
    # of flower petals, clothing hems, nails and wing sockets are excluded.
    face,eyes,hair,body,wings,top,bottom = meshes
    core = body.data.attributes['Dressed surface'].data
    faces = [tuple(p.vertices) for p in body.data.polygons if core[p.vertices[0]].value>.5]
    edges = Counter(tuple(sorted((u,v))) for f in faces for u,v in zip(f,f[1:]+f[:1]))
    ids = sorted({x for f in faces for x in f})
    assert len(faces)==BODY_QUADS and len(ids)-len(edges)+len(faces)==2
    assert set(edges.values())=={2}, 'Open or non-manifold body seam'
    # Exhaustively walk the designated core, not just the joined object.
    connected = {ids[0]}
    adj = {i:set() for i in ids}
    for i,j in edges:
        adj[i].add(j)
        adj[j].add(i)
    queue = [ids[0]]
    while queue:
        neighbors = adj[queue.pop()] - connected
        queue.extend(neighbors)
        connected.update(neighbors)
    assert len(ids)==len(connected), 'Disconnected body parts'
    verify_nails(body,ids)
    coords = coordinates(body.data.vertices)
    check_triangulation(coords*1000,faces)
    assert abs(coords[ids,2].min())<1e-5
    for sign in (-1,1):
        side = coords[ids]
        sole = side[side[:,0]*sign>0,2]
        assert (sole<.0006).sum()>=8
    for o in meshes:
        for mod in o.modifiers:
            if mod.type!='ARMATURE':
                mod.show_viewport=False
    verify_pointed_feet(rig,body,faces)
    hair_bvh = BVHTree.FromPolygons((coordinates(hair.data.vertices)*1000).tolist(),
                                     [tuple(p.vertices) for p in hair.data.polygons])
    wing_faces = [tuple(p.vertices) for p in wings.data.polygons]
    steps = [0,.1,.2,.3,.4,.5,.6,.7,.8,.9,1.,1.3,1.6,2.,2.5,-1.]
    first = None
    for step in steps:
        moving_parts(rig,step)
        graph = bpy.context.evaluated_depsgraph_get()
        xyz = coordinates(body.evaluated_get(graph).data.vertices)*1000
        wing_coords = coordinates(wings.evaluated_get(graph).data.vertices)*1000
        if first is None:
            first = xyz.copy()
        elif step==1.:
            assert (np.linalg.norm(first[ids]-xyz[ids],axis=1)>20).sum()>500
        skin_bvh = BVHTree.FromPolygons(xyz.tolist(),faces)
        hits = [(i,j) for i,j in skin_bvh.overlap(skin_bvh) if i<j and set(faces[i]).isdisjoint(faces[j])]
        assert not hits, ('Body intersection',step,hits[:3])
        wing_bvh = BVHTree.FromPolygons(wing_coords.tolist(),wing_faces)
        assert not wing_bvh.overlap(hair_bvh), ('Wings touch hair',step)
        assert not wing_bvh.overlap(skin_bvh), ('Wings intersect limbs',step)
    print('Closed body:',len(connected),'vertices,',len(faces),'quads,',len(steps),'poses verified',flush=True)


def check_jaw(mesh):
    """Measure the actual cheek, chin tip and profile below the mouth.

    Sample horizontal intersections of the connected facial skin. The
    reference frame is the chin itself, so file units and rig origins can
    differ. Teeth, hair, ears and the neck cannot mask a step in this test.
    """
    loops = np.asarray(face_surface(mesh))
    edges = np.stack((loops,np.roll(loops,-1,axis=1)),axis=-1).reshape(-1,2)
    edge = np.unique(np.sort(edges,axis=1),axis=0)
    ids = np.unique(loops)
    keys = mesh.shape_keys.key_blocks
    rest = coordinates(keys[0].data).astype(float)
    smile = coordinates(keys['Open smile'].data).astype(float)
    base = rest[ids,2].min()
    unit = np.ptp(rest[ids,0])/140.
    # Use the nose tip as an independent vertical datum. The rounded
    # pad is now closer to the lip, while the lip itself keeps its height.
    nose = rest[ids[np.argmin(rest[ids,1])]]
    assert 47.5 < (nose[2]-base)/unit < 48.8, 'Chin height'
    # Trace the bottom of the jaw from the pad back towards the throat,
    # including the shallow rise at the end of the visible side profile.
    a,b = rest[edge[:,0]],rest[edge[:,1]]
    underside = []
    for y in nose[1]+np.arange(28.,51.,2.)*unit:
        use = (a[:,1]>y)!=(b[:,1]>y)
        start = a[use]
        d = b[use]-start
        line = start[:,2]+(y-start[:,1])*d[:,2]/d[:,1]
        underside.append((line.min()-base)/unit)
    assert min(underside)<.08 and 2.3<underside[-1]<2.9, underside
    assert np.min(np.diff(underside[1:]))>0 and np.max(np.diff(underside))<.42, underside
    # Follow the hidden return towards the ears too. The front view and
    # chin pad alone cannot detect a wide shelf over the side of the neck.
    floor, spans = [], []
    for y in nose[1]+np.arange(54.,83.,4.)*unit:
        use = (a[:,1]>y)!=(b[:,1]>y)
        start = a[use]
        d = b[use]-start
        cut = start + d*((y-start[:,1])/d[:,1])[:,None]
        height = (cut[:,2]-base)/unit
        floor.append(height.min())
        spans.append(np.ptp(cut[height<22.,0])/unit)
    assert min(np.diff(floor))>.5 and max(np.diff(floor))<4., ('jaw return',floor)
    assert 15.<floor[-1]<18.5 and .4<spans[-1]/spans[1]<.56, ('jaw taper',spans,floor)
    assert np.all(np.diff(spans[3:])<0.), ('jaw flare',spans)
    # Sample every 2.8 units below the lower lip, opening out to
    # three-unit intervals above it along the fuller cheek.
    heights = np.r_[np.linspace(2.,16.,6),np.arange(19.,43.1,3.)]
    for t in (0,.5,.94,1.):
        pts = (rest+(smile-rest)*t)/unit
        pts[:,2] -= base/unit
        p,q = pts[edge[:,0]],pts[edge[:,1]]
        widths,depths = [],[]
        for z in heights:
            use = (p[:,2]>z)!=(q[:,2]>z)
            first = p[use]
            step = q[use]-first
            cut = first + step*((z-first[:,2])/step[:,2])[:,None]
            widths.append(np.ptp(cut[:,0])*.5)
            depths.append(cut[:,1].min())
        widths,depths = np.array(widths),np.array(depths)
        # Neither a pointed tip nor a broad shelf should appear below
        # the mouth. Check the transition in profile as well as the front.
        assert 8.4 < widths[0] < 12.2 and 34. < widths[5] < 39.8, widths
        # The cheek fills out above the corner of the mouth without
        # broadening the chin. Compare rows 31 and 16 above the chin.
        assert 13.05 < widths[10]-widths[5] < 14.95, ('cheek contour',widths)
        # Both heads share this front taper. Keep the intermediate
        # stations within approximately one pixel at portrait scale.
        targets = np.array([9.8,21.4,31.8,40.5,46.6,50.9,54.])
        assert np.max(abs(widths[:13:2]-targets))<1.28, ('facial outline',widths)
        assert min(np.diff(widths))>.34, widths
        assert max(np.diff(widths,2))<.22, ('step along jaw',widths)
        assert max(abs(np.diff(depths[1:6],2)))<.58, ('chin profile',depths)
        if t==.94:
            # In a side view of the default smile, the outline switches
            # from the upper lip to the near mouth corner. A discontinuity
            # here can be missed by the coarser jaw sections above.
            profile=[]
            for z in np.arange(16.,36.):
                use = (p[:,2]>z)!=(q[:,2]>z)
                first = p[use]
                d = q[use]-first
                profile.append((first[:,1]+d[:,1]*(z-first[:,2])/d[:,2]).min())
            # At contact the lip deliberately turns more quickly than
            # the chin or philtrum. Check its height, setback and radius
            # separately, so a straight ramp cannot pass this test.
            profile = np.asarray(profile)
            advance = -np.diff(profile)
            assert max(abs(advance[:9]))<.94 and max(abs(advance[14:]))<.94
            assert 26 <= 16+np.argmax(advance) <= 28, ('lip height',profile)
            assert 1.21 < advance.max() < 1.69, ('lip roll',profile)
            assert max(abs(np.diff(advance)))<.91, ('lip edge',profile)
            offsets = profile[3:19:3]-profile[9]
            target = np.array([2.18,.35,0.,-3.35,-5.1,-4.9])
            assert max(abs(offsets-target))<.73, ('mouth and chin',offsets)
        if not t:
            reference = widths
        else:
            assert max(abs(reference-widths))<.12, 'Smile distorts the jaw contour'
    # Trace parallel sections just above the open upper lip. A smooth
    # profile along the centre can hide a horizontal groove on both sides.
    pts=(rest+.94*(smile-rest))/unit
    pts[:,2]-=base/unit
    p,q=pts[edge[:,0]],pts[edge[:,1]]
    bands=[]
    for height in np.arange(33.,42.,1.):
        crossing=(p[:,2]>height)!=(q[:,2]>height)
        a=p[crossing]
        d=q[crossing]-a
        cut=a+d*((height-a[:,2])/d[:,2])[:,None]
        cut=cut[cut[:,1]<-45.]
        cut=cut[np.argsort(cut[:,0])]
        bands.append(np.interp([-24,-20,-16,-12,12,16,20,24],cut[:,0],cut[:,1]))
    bands=np.array(bands)
    assert np.ptp(bands,axis=0).max()<2.65, ('shelf above lip',bands)
    assert np.max(abs(np.diff(bands,2,axis=0)))<.31, ('crease above lip',bands)
    # At these two oblique views the cheek and chin should form one
    # arc. Trace both sides. A larger turn exposes the lip edge in the
    # silhouette, which is checked independently in the sweep below.
    x,y,z=pts.T
    y=y-(nose[1]/unit+10.)
    for yaw,pitch in ((48.,17.),(40.,21.)):
        a,b=np.radians([yaw,pitch])
        for side in (-1.,1.):
            u=side*x*np.cos(a)+y*np.sin(a)
            h=z*np.cos(b)+(y*np.cos(a)-side*x*np.sin(a))*np.sin(b)
            lines=np.column_stack((u,h))
            p,q=lines[edge[:,0]],lines[edge[:,1]]
            outline=[]
            for level in np.arange(12.,62.,2.5):
                mask=(p[:,1]>level)!=(q[:,1]>level)
                start=p[mask]
                d=q[mask]-start
                outline.append((start[:,0]+(level-start[:,1])*d[:,0]/d[:,1]).min())
            bend=np.diff(outline,2)
            assert bend.min()>-.13 and bend.max()<.61, ('oblique cheek',yaw,side,bend)
    # At partial opening the outline transfers from the middle of the
    # upper lip to the visible corner. Check the entire handoff, including
    # shapes that don't occur at the endpoints or the default smile.
    heights = np.arange(15.,36.01,.2)
    lo,hi = heights[[0,-1]]
    span = np.column_stack((rest[:,2],smile[:,2]))[edge]
    oral = edge[(span.max(axis=(1,2))>=base+lo*unit)&
                (span.min(axis=(1,2))<=base+hi*unit)]
    for t in np.linspace(0.,1.,21):
        pts = rest+(smile-rest)*t
        p,q = pts[oral[:,0]],pts[oral[:,1]]
        trace=[]
        for z in base+heights*unit:
            mask = (p[:,2]>z)!=(q[:,2]>z)
            a = p[mask]
            d = q[mask]-a
            trace.append((a[:,1]+(z-a[:,2])*d[:,1]/d[:,2]).min()/unit)
        trace = np.asarray(trace)
        assert np.max(abs(np.diff(trace)))<.52, ('lip step',t)
        advance = trace[:-5]-trace[5:]
        # Retain the tighter slope below and above the lip. The short
        # contact roll must be present without a second notch.
        rise = heights[:-5]
        outside = (rise<24.)|(rise>29.9)
        assert max(abs(advance[outside]))<1.1, ('fold outside lip',t)
        assert 25.2 <= rise[advance.argmax()] <= 28.9, ('shifted crease',t)
        assert 1.06 < advance.max() < 1.77, ('missing or pinched lip',t)
        assert min(advance)>-.61, ('overhanging profile',t)
    print('Cheek and jaw checked at rest, half, default and full smile. Lip sweep checked at 21 positions.',flush=True)


def check_gaze(face,eyes):
    """Cast rays through both moving irises. The iris should stay over
    the white, visible through open lids, and hidden by a full blink."""
    def poses(mesh):
        keys = mesh.shape_keys.key_blocks
        base = coordinates(keys[0].data).astype(float)*1000
        return base,{k.name:coordinates(k.data)*1000-base for k in keys[1:]}
    skin,change = poses(face)
    base,deltas = poses(eyes)
    # Only the two caps and their catchlights move for sideways glances.
    slide = abs(deltas['Side glance'][:,0])>1.e-4
    patches = [tuple(f.vertices) for f in eyes.polygons]
    white = [p for p in patches if not slide[p[0]]]
    core = [tuple(f.vertices) for f in face.polygons]
    assert len(white)==2*(6*32+15)
    ids=[]
    for sign in (-1,1):
        moving = np.flatnonzero(slide & (base[:,0]*sign>0))
        # Use connectivity to exclude the four highlight discs.
        adj = {i:set() for i in moving}
        for e in eyes.edges:
            i,j=e.vertices
            if i in adj:
                adj[i].add(j)
                adj[j].add(i)
        parts=[]
        while adj:
            part=set()
            todo={next(iter(adj))}
            while todo:
                a=todo.pop()
                part.add(a)
                todo.update(adj.pop(a)-part)
            parts.append(sorted(part))
        iris=max(parts,key=len)
        assert len(iris)==576
        ids.append(iris)
    def reaches(points,mask):
        return np.array([mask.ray_cast(v,(0,-1,0))[0] is None for v in points])
    looks = [np.zeros_like(base)]
    for side in ('Side glance','Other glance'):
        if side in deltas:
            looks.extend(deltas[side]*t for t in (.25,.5,.75,1.))
    for t in (0.,.25,.5,.75,1.):
        shell=base+t*deltas['Blink']
        screen=BVHTree.FromPolygons((skin+t*change['Blink']).tolist(),core)
        sclera=BVHTree.FromPolygons(shell.tolist(),white)
        for j,motion in enumerate(looks if t<1 else looks[:1]):
            for indices in ids:
                pts=(shell+(1.-t)*motion)[indices]
                mid=pts[:,(0,2)].mean(axis=0)
                size=np.ptp(pts[:,(0,2)],axis=0)
                radial=np.linalg.norm((pts[:,(0,2)]-mid)*2./size,axis=1)
                at_center=radial<.33
                visible=reaches(pts,screen)
                clean=reaches(pts,sclera)
                assert np.all(clean[visible]), ('White occludes the iris',t,j)
                if t<=.25:
                    assert np.all(visible[at_center]), ('Pupil occluded',t,j)
                elif t==1.:
                    assert not np.any(visible), 'Iris exposed at full closure'
        if t==1.:
            # Check the catchlights and whites too, not just the pupil.
            assert not np.any(reaches(shell,screen)), 'Incomplete blink'
    print('Iris coverage and closure verified',len(looks),'gazes',flush=True)


def check_lid_rims(mesh):
    """Test the two closed lash strips at both ends of the blink and in between."""
    keys = mesh.shape_keys.key_blocks
    rest = coordinates(keys[0].data)
    closed = coordinates(keys['Blink'].data)
    neighbors = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a,b = edge.vertices
        neighbors[a].add(b)
        neighbors[b].add(a)
    pending = set(range(len(neighbors)))
    sides = set()
    margins,tufts,ears = [],[],[]
    while pending:
        seed = pending.pop()
        found,todo = {seed},[seed]
        while todo:
            more = neighbors[todo.pop()]-found
            found.update(more)
            todo.extend(more)
        pending.difference_update(found)
        if len(found) in (40*16,8*11):
            ears.append(found)
        if len(found)==6*8:
            strand = sorted(found)
            if np.linalg.norm((closed-rest)[strand],axis=1).max()>.001:
                tufts.append(strand)
        # Each margin has 32 spans with eight vertices per ring. The
        # upper and lower arcs now share both end loops.
        if len(found)!=2*32*8:
            continue
        ids = sorted(found)
        if np.linalg.norm((closed-rest)[ids],axis=1).max()<.001:
            continue
        index = {v:i for i,v in enumerate(ids)}
        faces = [tuple(index[v] for v in f.vertices) for f in mesh.polygons if f.vertices[0] in found]
        assert len(faces)==len(ids) and all(len(neighbors[v])==4 for v in ids)
        sides.add(np.sign(rest[ids,0].mean()))
        margins.extend(ids)
        # A game exporter can choose either diagonal of each control quad.
        for split in (((0,1,2),(0,2,3)),((0,1,3),(1,2,3))):
            triangles = [tuple(f[i] for i in tri) for f in faces for tri in split]
            for t in np.linspace(0.,1.,101):
                points = (rest[ids]*(1.-t)+closed[ids]*t)*1000
                tree = BVHTree.FromPolygons(points.tolist(),triangles,all_triangles=True)
                for i,j in tree.overlap(tree):
                    if i<j and set(triangles[i]).isdisjoint(triangles[j]):
                        raise ValueError(f'Lid folds at blink={t:.2f}, triangles {i}/{j}')
    assert sides=={-1,1}, 'Missing a continuous eyelid rim'
    print('Both eyelids, 101 blink samples, both triangulations verified',flush=True)

    # Check each individual ear shell and tragus. Their roots intentionally
    # go through the surface of the head, so keep the islands separate.
    assert sorted(map(len,ears))==[88,88,640,640]
    for ear in ears:
        ids = sorted(ear)
        index = {v:i for i,v in enumerate(ids)}
        faces = [tuple(index[v] for v in f.vertices) for f in mesh.polygons if f.vertices[0] in ear]
        check_triangulation(rest[ids]*1000,faces)

    # Check the actual tapered lashes as well as the two rims. Even a small
    # overlap of the last pair can turn into a wedge partway through a blink.
    assert len(tufts) in (6,18)
    mesh.calc_loop_triangles()
    def triangles(ids):
        index = {v:i for i,v in enumerate(ids)}
        return [tuple(index[v] for v in f.vertices) for f in mesh.loop_triangles if f.vertices[0] in index]
    hairs = [v for strand in tufts for v in strand]
    strip = triangles(margins)
    strands = triangles(hairs)
    for t in np.linspace(0.,1.,101):
        def surface(ids,faces):
            xyz = (rest[ids]*(1.-t)+closed[ids]*t)*1000
            return BVHTree.FromPolygons(xyz.tolist(),faces,all_triangles=True)
        lashes = surface(hairs,strands)
        lid = surface(margins,strip)
        assert len({strands[i][0]//48 for i,j in lashes.overlap(lid)})==len(tufts), ('Loose lash',t)
        for i,j in lashes.overlap(lashes):
            assert strands[i][0]//48==strands[j][0]//48, ('Crossed lashes',t,i,j)
    print('Both ears and',len(tufts),'lashes checked through the blink',flush=True)


def inventory(objects,gltf=False):
    meshes = sorted([o for o in objects if o.type=='MESH'],key=lambda o:o.name)
    rigs = [o for o in objects if o.type=='ARMATURE']
    assert len(rigs)==1 and len(meshes)==7, [o.name for o in objects]
    rig = rigs[0]
    assert len(rig.data.bones)==66
    bones = set(rig.data.bones.keys())
    for suffix in ('.L','.R'):
        for name in ('Foot','Toes','Hand','Index','Middle','Ring','Little','Thumb','Hallux','Second',
                     'Third','Fourth','Fifth','Forewing','Hindwing','Petal','ThumbTip',
                     'IndexMid','IndexTip','MiddleMid','MiddleTip','RingMid','RingTip','LittleMid','LittleTip'):
            assert name+suffix in bones
    slots = {ma.name for obj in meshes for ma in obj.data.materials}
    assert len(slots)==6,slots
    summary = {}
    for obj in meshes:
        mesh = obj.data
        if '--draft' not in sys.argv:
            expected_uvs=1
            if gltf and obj in (meshes[0],meshes[3]):
                expected_uvs=4
            assert len(mesh.uv_layers)==expected_uvs, (obj.name,len(mesh.uv_layers))
        assert all(len(p.vertices)==(3 if gltf else 4) for p in mesh.polygons)
        assert any(mod.type=='ARMATURE' and mod.object==rig for mod in obj.modifiers)
        groups = [g.name for g in obj.vertex_groups]
        assert all(g in bones for g in groups), (obj.name,groups)
        count = Counter()
        for v in mesh.vertices:
            assert 1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<1.e-4, (obj.name,v.index)
            count.update(groups[g.group] for g in v.groups if g.weight>.01)
        vertices = coordinates(mesh.vertices)
        if mesh.uv_layers.active:
            uv = coordinates(mesh.uv_layers.active.data,'uv',2)
            assert uv.min()>=-.002 and uv.max()<=1.002,(obj.name,uv.min(),uv.max())
        keys = []
        if mesh.shape_keys:
            for key in mesh.shape_keys.key_blocks[1:]:
                expected = .94 if key.name=='Open smile' else 0.
                assert abs(key.value-expected)<1.e-5, (key.name,key.value)
                co = coordinates(key.data)
                assert np.linalg.norm(co-vertices,axis=1).max()>1.e-6,key.name
                keys.append(key.name)
        if obj==meshes[3]:
            for suffix in ('.L','.R'):
                for part in ('Hand','Foot','Thumb','Little','Hallux','Fifth','Thigh','Shin','Forearm'):
                    assert count[part+suffix]>25, (part,suffix)
        if obj==meshes[4]:
            assert len(count)==4
        if obj==meshes[5]:
            assert count['Chest']>25, count
        if obj==meshes[6]:
            assert count['Hips']>25, count
            for suffix in ('.L','.R'):
                assert max(count['Thigh'+suffix],count['Petal'+suffix])>25, count
        mat = mesh.materials[0]
        bs = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        if obj in (meshes[2],meshes[4]):
            assert bs.inputs['Alpha'].is_linked, obj.name
        # Homogeneous coordinate transform includes any importer unit conversion.
        world = vertices @ np.array(obj.matrix_world.to_3x3()).T + np.array(obj.matrix_world.translation)
        summary[obj.name[:2]] = (len(vertices),len(mesh.polygons),set(keys),set(count.keys()),
                                 np.array([world.min(axis=0),world.max(axis=0)]))
    assert {'Open smile','Blink'}<=summary['01'][2]
    assert {'Blink','Side glance'}<=summary['02'][2]
    print('Rig',len(bones),'bones,',len(slots),'materials,',sum((1 if gltf else 2)*r[1] for r in summary.values()),'tris',flush=True)
    return meshes,rig,summary


def controls(meshes,rig):
    face,eyes,hair,body,wings,top,bottom = meshes
    for ob in meshes:
        for m in ob.modifiers:
            if m.type!='ARMATURE':
                m.show_viewport = False
    def position(ob):
        bpy.context.view_layer.update()
        target = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        return coordinates(target.data.vertices) @ np.array(target.matrix_world.to_3x3()).T
    start = position(wings)
    for name in ('Forewing.L','Hindwing.L','Forewing.R','Hindwing.R'):
        g = wings.vertex_groups[name].index
        subset = np.array([any(u.group==g and u.weight>.99 for u in v.groups)
                           for v in wings.data.vertices])
        turn(rig,name,'Z',13.)
        delta = np.linalg.norm(position(wings)-start,axis=1)
        assert np.max(delta[~subset])<1e-5 and np.median(delta[subset])>.02, (name,delta.max())
        turn(rig,name,'Z',0.)
    for ob in (face,eyes):
        start = position(ob)
        sliders = ob.data.shape_keys.key_blocks[1:]
        original = [s.value for s in sliders]
        for s in sliders:
            s.value = .78
        delta = np.linalg.norm(position(ob)-start,axis=1)
        assert (delta>1.e-4).sum()>100, ob.name
        for s,value in zip(sliders,original):
            s.value = value
        assert np.allclose(position(ob),start,atol=2.e-6)
    for garment in (top,bottom):
        start = position(garment)
        turn(rig,'Hips','X',6)
        assert (np.linalg.norm(position(garment)-start,axis=1)>.001).sum()>100, garment.name
        turn(rig,'Hips','X',0)
        assert np.allclose(position(garment),start,atol=2.e-6)
    start = position(body)
    moving_parts(rig,.91)
    assert (np.linalg.norm(position(body)-start,axis=1)>.01).sum()>500
    moving_parts(rig,0.)
    assert np.allclose(position(body),start,atol=2.e-6)


def check_extremities(mesh):
    weight,kind=coordinates(mesh.uv_layers[1].data,'uv',2).T
    assert weight.min()>=0. and weight.max()<=1.
    assert ((weight>.05)&(weight<.95)).sum()>100, 'Missing wrist or ankle falloff'
    assert np.all(np.isin(kind,[2.,3.])), 'Incorrect skin lighting flags'
    nails=kind==3.
    corners=6 if len(mesh.polygons[0].vertices)==3 else 4
    assert nails.sum()==20*(NAIL_VERTICES-2)*corners, ('Nail UVs',nails.sum())
    assert np.all(weight[nails]>.999), 'Nail on wrong joint'


def read_glb(path,summary):
    data = path.read_bytes()
    assert data[:4]==b'glTF' and int.from_bytes(data[8:12],'little')==len(data)
    assert not any(t in data.lower().replace(b'\\',b'/') for t in (b':/users/',b'appdata/',b'/home/'))
    info = json.loads(data[20:20+int.from_bytes(data[12:16],'little')])
    assert len(info['meshes'])==7 and len(info['images'])==9
    assert len(info['skins'])==1 and len(info['skins'][0]['joints'])==66
    assert all('uri' not in item for item in info['images']+info['buffers'])
    slots={n['mesh']:n['name'][:2] for n in info['nodes'] if 'mesh' in n}
    for index,mesh in enumerate(info['meshes']):
        for p in mesh['primitives']:
            expected={'POSITION','NORMAL','TEXCOORD_0','JOINTS_0','WEIGHTS_0'}
            if slots[index] in ('01','04'):
                expected.update(('TEXCOORD_1','TEXCOORD_2','TEXCOORD_3'))
            assert set(p['attributes'])==expected
    assert all(i.get('alphaMode')=='BLEND' for i in info['materials'] if 'hair' in i['name'] or 'membrane' in i['name'])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    # Ignore the display-only bone widget that Blender generates on import.
    objects = [o for o in bpy.context.scene.objects if o.type=='ARMATURE' or o.name[:2] in summary]
    meshes,rig,restored = inventory(objects,gltf=True)
    # Round-trip through the importer to detect missing or swapped
    # light channels, including the enamel values above one.
    for part in (meshes[0],meshes[3]):
        layers=part.data.uv_layers
        light=np.hstack([coordinates(uv.data,'uv',2) for uv in list(layers)[-2:]])
        assert light.min()>=0. and light.max()<=1. and light[:,1].max()<.96
        assert np.count_nonzero(light[:,3]>.9)>60 and (light[:,3]==0).mean()>.8
    check_extremities(meshes[3].data)
    weight,tone=coordinates(meshes[0].data.uv_layers[1].data,'uv',2).T
    assert np.count_nonzero((weight>.9)&(tone>1.))>300 and (weight==0).mean()>.85
    for name,record in restored.items():
        original = summary[name]
        assert record[1]==2*original[1] and record[2:4]==original[2:4],(name,record,original)
        assert np.allclose(record[4],original[4],atol=3.e-5), (name,record[4],original[4])
    textures = [i for i in bpy.data.images if i.packed_file]
    assert len(textures)==9 and all(min(i.size)>=512 for i in textures)
    wing = next(i for i in textures if 'Wing_Opacity' in i.name)
    rgba = np.empty(len(wing.pixels),'f')
    wing.pixels.foreach_get(rgba)
    alpha = rgba[3::4]
    assert .2<alpha.min()<.3 and .48<alpha.max()<.6
    controls(meshes,rig)
    print(path.name,'GLB indices, skin, motion, bounds, morphs and embedded RGBA verified',flush=True)


def verify(path):
    path = path.resolve()
    bpy.ops.wm.open_mainfile(filepath=str(path))
    scene = bpy.context.scene
    models = next(c for c in scene.collection.children if c.name.startswith('01 |'))
    meshes,rig,summary = inventory(models.objects)
    assert sum(r[1]*2 for r in summary.values())==scene['Low triangles']
    assert scene['Portrait strands']>140
    # At rest the portrait fibres already carry the same translation as
    # the scalp. A stale parent inverse adds the sole offset a second time.
    fibres = [ob for ob in scene.objects if ob.type=='CURVES']
    assert fibres and all(ob.parent_bone=='Head' for ob in fibres)
    for ob in fibres:
        assert (ob.matrix_world.translation-ob.matrix_basis.translation).length < 1.e-5, ob.name
    # Both toes and heels need some breathing room in the close-up.
    camera = scene.objects['Feet']
    n = camera.matrix_world.inverted()
    xyz = coordinates(meshes[3].data.vertices)
    feet = xyz[xyz[:,2]<.04]
    points = feet @ np.array(n.to_3x3()).T + np.array(n.translation)
    frame = points[:,:2]/np.array([1.67,1])/camera.data.ortho_scale+.5
    assert frame.min()>.04 and frame.max()<.96, (frame.min(axis=0),frame.max(axis=0))
    if '--draft' not in sys.argv:
        packed = [i for i in bpy.data.images if i.packed_file]
        assert len(packed)>=23, [i.name for i in packed]
        for im in packed:
            expected = {'Skin':(2048,2048),'Iris':(1024,1024),'Silk':(2048,2048),
                        'Mantle':(4096,4096),'Wing':(1024,512)}
            assert tuple(im.size)==expected[im.name.split('_')[0]],(im.name,im.size[:])
    check_face(meshes[0].data)
    check_jaw(meshes[0].data)
    check_lid_rims(meshes[0].data)
    check_gaze(meshes[0].data,meshes[1].data)
    controls(meshes,rig)
    test_deformation(meshes,rig)
    if '--draft' in sys.argv or '--source-only' in sys.argv:
        return
    asset = path.with_suffix('.fbx')
    data = asset.read_bytes()
    assert data.count(b'\x89PNG\r\n\x1a\n')==11
    assert not any(t in data.lower().replace(b'\\',b'/') for t in (b':/users/',b'appdata/',b'/home/',b'reference.png'))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(asset),use_image_search=False)
    meshes,rig,imported = inventory(bpy.context.scene.objects)
    images = {n.image for o in meshes for mat in o.data.materials for n in mat.node_tree.nodes
              if n.type=='TEX_IMAGE' and n.image}
    assert len(images)==11 and all(min(im.size)>=512 for im in images), [(i.name,i.size[:]) for i in images]
    check_face(meshes[0].data)
    check_jaw(meshes[0].data)
    check_lid_rims(meshes[0].data)
    check_gaze(meshes[0].data,meshes[1].data)
    controls(meshes,rig)
    assert summary.keys()==imported.keys()
    for name,record in imported.items():
        assert record[:4]==summary[name][:4],(name,record,summary[name])
        assert np.allclose(record[4],summary[name][4],atol=3.e-5),(name,record[4],summary[name][4])
    print(asset.name,'FBX geometry counts, bounds, deformation groups, UVs, expressions and textures verified',flush=True)
    if '--glb' in sys.argv:
        read_glb(path.with_suffix('.glb'),summary)


def verify_game(asset,folder):
    # Read the FBXs back independently. Compare the actual cages, including
    # vertex order, polygon winding, UV seams, skeleton and digit weights.
    slots = ('Face','Iris','Hair','Body','Wings','Top','Bottom')
    def load(path):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(path.resolve()),use_image_search=False,colors_type='LINEAR')
        parts = [o for o in bpy.context.scene.objects if o.type=='MESH']
        rig, = [o for o in bpy.context.scene.objects if o.type=='ARMATURE']
        joints = {b.name:(b.parent.name if b.parent else None,np.array(rig.matrix_world @ b.matrix_local))
                  for b in rig.data.bones}
        assert len(joints)==66
        return joints,parts

    def surface(obj):
        mesh = obj.data
        indices = np.empty(len(mesh.loops),dtype=np.int32)
        mesh.loops.foreach_get('vertex_index',indices)
        ends = np.empty(len(mesh.polygons),dtype=np.int32)
        mesh.polygons.foreach_get('loop_total',ends)
        uv = np.empty(len(mesh.loops)*2,dtype=np.float32)
        mesh.uv_layers.active.data.foreach_get('uv',uv)
        return (coordinates(mesh.vertices).copy(),np.array(obj.matrix_world),indices,ends,uv)

    def digits(obj):
        names = [g.name for g in obj.vertex_groups]
        keys = ('Hand','Thumb','Index','Middle','Ring','Little','Foot','Toes','Hallux','Second','Third','Fourth','Fifth')
        return {(v.index,names[g.group]):g.weight for v in obj.data.vertices
                for g in v.groups if names[g.group].startswith(keys) and g.weight>0}

    joints,full = load(asset)
    assert len(full)==len(slots)
    full.sort(key=lambda o:o.name)
    master = {s:surface(o) for s,o in zip(slots,full)}
    weights = digits(full[3])
    assert len(weights)>4000
    name = asset.name.split('-')[0]
    total = 0
    for f,members in [('Figure',slots[:5]),('Top',slots[5:6]),('Bottom',slots[6:])]:
        bind,parts = load(folder/name/(f+'.fbx'))
        assert joints.keys()==bind.keys() and sorted(o.name for o in parts)==sorted(members)
        for key,(parent,matrix) in joints.items():
            assert parent==bind[key][0] and np.allclose(matrix,bind[key][1],atol=2e-6),(name,f,key)
        for o in parts:
            a,b = master[o.name],surface(o)
            assert all(np.array_equal(a[i],b[i]) for i in (2,3)),(name,o.name,'faces')
            for i,label in ((0,'vertices'),(1,'matrix'),(4,'UV')):
                assert np.allclose(a[i],b[i],rtol=0,atol=2.e-6),(name,o.name,label)
            total += len(b[0])
            if o.name in ('Face','Body'):
                # Check the same vertex channels consumed by Traveler.shader.
                # A missing mask reads as white on some graphics backends.
                shade = o.data.color_attributes['Throat']
                mask = coordinates(shade.data,'color',4)
                assert mask.min()>=0. and mask.max()<=1. and mask[:,1].max()<.96
                assert np.all((mask>.7).sum(axis=0)>8), (name,o.name,'weak jaw shading')
                assert (mask[:,3]==0).mean()>.82, (name,o.name,'neck mask spread')
            if o.name=='Face':
                # Only the face uses a second channel for oral bounce.
                # The original UV map must remain the first layer.
                assert len(o.data.uv_layers)==2, (name,'missing smile UVs')
                uv=coordinates(o.data.uv_layers[1].data,'uv',2)
                mask,tone=uv.T
                assert 0<=mask.min() and mask.max()<=1 and 0<=tone.min() and tone.max()<=2
                assert (mask==0).mean()>.85 and (mask>.9).sum()>2000
                assert ((mask>.9)&(tone>1.)).sum()>300, 'Missing enamel gradient'
                assert ((mask>.9)&(tone<.2)).sum()>300, 'Missing mouth shadow'
                smile = o.data.shape_keys.key_blocks['Open smile']
                assert abs(smile.value-.94)<1.e-5, smile.value
                check_jaw(o.data)
                check_lid_rims(o.data)
                check_gaze(o.data,next(p for p in parts if p.name=='Iris').data)
            if o.name=='Body':
                assert len(o.data.uv_layers)==2,(name,'missing hand and foot UVs')
                check_extremities(o.data)
                live = digits(o)
                assert weights.keys()==live.keys()
                assert max(abs(w-live[k]) for k,w in weights.items())<.00001
    raw = asset.with_suffix('.glb').read_bytes()
    size = int.from_bytes(raw[12:16],'little')
    meta = json.loads(raw[20:20+size])
    for part,ma in zip(('Face','Iris','Hair','Body','Wing'),meta['materials']):
        index = ma['pbrMetallicRoughness']['baseColorTexture']['index']
        image = meta['images'][meta['textures'][index]['source']]
        view = meta['bufferViews'][image['bufferView']]
        start = 28+size+view.get('byteOffset',0)
        assert raw[start:start+view['byteLength']]==(folder/name/(part+'.png')).read_bytes(),(name,part)
    print(name,'Unity split matches full model:',total,'vertices,',len(weights),
          'hand and foot weights, all faces, UVs, 66 bind poses and 5 original GLB maps',flush=True)


def verify_studio(path):
    from traveler_studio import check_pose
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()))
    sc = bpy.context.scene
    assert len([im for im in bpy.data.images if im.packed_file])==46
    assert not len(bpy.data.libraries)
    duo = []
    for c in sc.collection.children:
        if not c.name.endswith('• figure'):
            continue
        arm = next(o for o in c.objects if o.type=='ARMATURE')
        figures = sorted((o for o in c.objects if o.type=='MESH'),key=lambda o:o.name)
        assert len(figures)==7 and all(o.parent==arm for o in figures)
        assert figures[0].data.shape_keys.key_blocks['Open smile'].value>.7
        duo.append((arm,figures))
    assert len(duo)==2
    check_pose(duo)
    print('Studio reload verified, 2 posed armatures and 46 packed images',flush=True)


def verify_turn(path):
    """Test all keys and both silhouettes, including the angle at loop closure."""
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()))
    scene = bpy.context.scene
    camera = scene.camera
    v = scene.render
    total = scene.frame_end
    assert total==192 and v.fps==24 and len([i for i in bpy.data.images if i.packed_file])==46
    assert not len(bpy.data.libraries)
    rigs = sorted([o for o in scene.objects if o.type=='ARMATURE'],key=lambda o:o.name)
    assert len(rigs)==2
    waves = []
    for rig in rigs:
        meshes = sorted((o for o in rig.children if o.type=='MESH'),key=lambda o:o.name)
        assert len(meshes)==7
        vertices = np.vstack([coordinates(o.data.vertices) for o in meshes])
        keys = [o.data.shape_keys.key_blocks for o in meshes[:2]]
        waves.append((vertices,keys))
    margin = 1.
    begin = None
    shut = [False,False]
    for frame in range(1,total+2):
        scene.frame_set(frame)
        state = []
        for i,rig in enumerate(rigs):
            points,keys = waves[i]
            assert abs(keys[0]['Blink'].value-keys[1]['Blink'].value)<1.e-5
            shut[i] |= keys[0]['Blink'].value>.99
            m = camera.matrix_world.inverted() @ rig.matrix_world
            xy = points @ np.array(m.to_3x3(),dtype='f')[:2].T + np.array(m.translation[:2],dtype='f')
            xy[:,0] *= (1 if i else -1)*v.resolution_y/v.resolution_x
            xy /= camera.data.ortho_scale
            margin = min(margin,xy[:,0].min(),.5-np.abs(xy).max())
            state.extend([*rig.location,*rig.rotation_euler.to_quaternion().to_matrix()[0],
                          keys[0]['Open smile'].value,keys[0]['Blink'].value])
        if frame==1:
            begin = state
        if frame==total+1:
            assert np.allclose(state,begin,atol=1.e-5), 'Turntable loop discontinuity'
    assert margin>.015 and all(shut), (margin,shut)
    print('192 frames, both blinks, loop and camera clearances verified',round(float(margin),4),flush=True)
    if '--movie' in sys.argv:
        clip = bpy.data.movieclips.load(str(path.resolve().with_suffix('.mp4')))
        assert clip.frame_duration==total and tuple(clip.size)==(v.resolution_x,v.resolution_y)
        assert abs(clip.fps-v.fps)<.01
        print('Turn.mp4',tuple(clip.size),clip.frame_duration,'frames at',clip.fps,'fps',flush=True)


if __name__=='__main__':
    args = sys.argv[sys.argv.index('--')+1:]
    games = [Path(arg.split('=',1)[1]) for arg in args if arg.startswith('--game=')]
    models = [Path(arg) for arg in args if arg.endswith('-Full.fbx')]
    if games or models:
        assert len(games)==1 and models, 'Supply --game=... and one or more -Full.fbx files'
        for model in models:
            verify_game(model,games[0])
    for arg in args:
        if Path(arg).suffix=='.limbs':
            verify_limbs(Path(arg))
        elif Path(arg).name=='Travelers.blend':
            verify_studio(Path(arg))
        elif Path(arg).name=='Turn.blend':
            verify_turn(Path(arg))
        elif not arg.startswith('--') and not arg.endswith('-Full.fbx'):
            verify(Path(arg))
