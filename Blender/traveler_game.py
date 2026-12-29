"""Make the Unity version of each traveler from the packed character and GLB.

blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_game.py -- Build/Travelers Assets/Resources/Travelers
"""
import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector
from mathutils.kdtree import KDTree

# Shared bind-space ellipse where the cervical surface meets the skull.
JAW_WIDTH = 31.6
JAW_DEPTH = 31.8

MAPS = ('Face', 'Iris', 'Hair', 'Body', 'Wing')
NAMES = ('Muguet','Rowan')


def pigment_maps(path, target):
    # The GLB already contains the correctly packed RGBA hair and membrane.
    raw = path.read_bytes()
    length = int.from_bytes(raw[12:16],'little')
    meta = json.loads(raw[20:20+length])
    for name, material in zip(MAPS,meta['materials']):
        slot = material['pbrMetallicRoughness']['baseColorTexture']['index']
        image = meta['images'][meta['textures'][slot]['source']]
        assert image['mimeType']=='image/png'
        view = meta['bufferViews'][image['bufferView']]
        offset = 28+length+view.get('byteOffset',0)
        png = raw[offset:offset+view['byteLength']]
        assert png.startswith(b'\x89PNG\r\n\x1a\n')
        if name in ('Hair','Wing'):
            assert png[25]==6, name
        (target/(name+'.png')).write_bytes(png)


def components(obj):
    adj = [[] for _ in obj.data.vertices]
    for edge in obj.data.edges:
        a,b = edge.vertices
        adj[a].append(b)
        adj[b].append(a)
    done = set()
    for i in range(len(adj)):
        if i in done:
            continue
        queue = [i]
        done.add(i)
        for j in queue:
            for k in adj[j]:
                if k not in done:
                    queue.append(k)
                    done.add(k)
        yield queue


def expressions(face,eyes,ground):
    # The modeled brows are separate islands of the continuous head object.
    # Keep their endpoints quiet and let the inner arch lift first.
    unit = .0015
    brows = face.shape_key_add(name='Curious',from_mix=False)
    count = 0
    for ids in components(face):
        if len(ids)>250:
            continue
        rows = [ground-brows.data[i].co.z/unit for i in ids]
        if min(rows)>234 and max(rows)<254:
            count+=1
            for i in ids:
                p = brows.data[i].co
                u = min(1.,max(0.,(abs(p.x)/unit-13)/37))
                p.z+=unit*(3.3-2.5*u*u)
                p.y+=unit*(.16-.27*u)
    assert count==2, count
    # Mirror the shaped glints and iris along the cornea. Simply negating
    # the first target would also reverse the convergence and depth offsets.
    right = eyes.data.shape_keys.key_blocks['Side glance']
    left = eyes.shape_key_add(name='Other glance',from_mix=False)
    tree = KDTree(len(eyes.data.vertices))
    moving = []
    for i,v in enumerate(eyes.data.vertices):
        if abs(right.data[i].co.x-v.co.x)>1.e-6:
            tree.insert(v.co,i)
            moving.append(i)
    tree.balance()
    for i in moving:
        v = eyes.data.vertices[i].co
        _,j,_ = tree.find(Vector((-v.x,v.y,v.z)))
        d = right.data[j].co-eyes.data.vertices[j].co
        left.data[i].co += Vector((-d.x,d.y,d.z))
    assert len(moving)>500


def loose_hair(hair,body,ground):
    """Let the front locks and the small bow move together over the collar."""
    unit = .0015
    def ease(t):
        t = min(1.,max(0.,t))
        return t*t*(3.-2.*t)
    for obj in (hair,body):
        head = obj.vertex_groups['Head']
        chest = obj.vertex_groups.get('Chest') or obj.vertex_groups.new(name='Chest')
        if not obj.data.shape_keys:
            obj.shape_key_add(name='Basis',from_mix=False)
        key = obj.shape_key_add(name='Gather locks',from_mix=False)
        count = 0
        for ids in components(obj):
            if obj==body and len(ids)>100:
                continue
            for i in ids:
                p = key.data[i].co
                x,y,z = p.x/unit,632+p.y/unit,ground-p.z/unit
                if obj==hair and y>635:
                    # As the head tips back the inner waves slide up against
                    # the nape and the outer tips clear the trailing elbow.
                    nape = ease((z-273)/43)*ease((397-z)/54)*ease((y-655)/35)
                    nape *= ease((87-abs(x))/49)
                    p.y -= unit*11*nape
                    p.z += unit*7*nape
                    p.y += unit*9*ease((abs(x)-89)/24)*ease((z-369)/54)
                    continue
                if z<316 or y>635:
                    continue
                if not any(g.group==head.index and g.weight>.99 for g in obj.data.vertices[i].groups):
                    continue
                # The upper part still turns with the head. At the shoulders
                # the tip follows the chest, with the same field on the bow.
                w = .962*ease((z-312)/66)
                head.add([i],1-w,'REPLACE')
                chest.add([i],w,'REPLACE')
                slide = ease((z-316)/52)
                p.x -= unit*(20 if x>0 else -29)*slide
                p.y -= unit*6*slide
                count+=1
        assert count>120,(obj.name,count)
        print('Collar clearance',obj.name,count,flush=True)


def smooth(t):
    t=min(1.,max(0.,t))
    return t*t*(3.-2.*t)


def shade_throat(face,body,ground):
    """Fade the separate skin materials through the same junction.

    The upper neck follows an ellipse projected onto the underside of the
    jaw (Body.throat). Mark that actual curve in bind space. The transition
    follows the vertices as the character turns or nods.
    """
    from math import cos, sin, tau, exp
    from mathutils.bvhtree import BVHTree
    unit=.0015
    surface=BVHTree.FromPolygons([v.co for v in face.data.vertices],
                                  [p.vertices[:] for p in face.data.polygons])

    seam=KDTree(144)
    for i in range(144):
        a=tau*i/144
        start=Vector((JAW_WIDTH*sin(a),-9.-JAW_DEPTH*cos(a),ground-368))*unit
        hit=surface.ray_cast(start,(0,0,1),108*unit)[0]
        assert hit is not None
        seam.insert(hit,i)
    seam.balance()
    for part,width in ((face,15.),(body,18.)):
        mesh=part.data
        layer=mesh.color_attributes.new(name='Throat',type='FLOAT_COLOR',domain='POINT')
        layer.data.foreach_set('color',[0.,0.,0.,0.]*len(layer.data))
        count=0
        for i in max(components(part),key=len):
            p=mesh.vertices[i].co
            hit,_,dist=seam.find(p)
            if dist>55.*unit:
                continue
            nape=min(1.,max(0.,.5+(hit.y/unit+9.)/(2.*JAW_DEPTH)))
            weight=1.-smooth((dist/unit-4.)/width)
            y=632.+p.y/unit
            z=ground-p.z/unit
            # Diffuse shadow under the helix, spreading down the neck.
            ear=.91*exp(-((y-635.)/14.)**2-((z-310.+.36*(y-635.))/14.)**2)
            ear*=smooth((z-293.)/10.)
            if part==face:
                # Reflected light along the round of the mandible.
                pad=exp(-((z-318.+.29*(y-596.))/17.5)**2)
                fill=pad*smooth((y-568.)/23.)*smooth((629.-y)/24.)
                fill*=smooth((dist/unit-2.)/10.)*smooth((z-288.)/13.)
            else:
                # Round off the cast shadow on the front of the throat.
                # The end of the falloff lies just above the collar.
                under=(1.-smooth((nape-.025)/.205))*smooth((z-335.)/6.)
                weight=max(weight,under*(1.-smooth((z-348.7)/9.7)))
                fill=under*min(1.,max(0.,(z-340.8)/16.2))
                # Let the shading open towards the back of the throat.
                light=smooth((y-601.)/28.)*smooth((z-321.)/14.)
                fill=max(fill,.39*light)
                weight=max(weight,light*.68*smooth((351.-z)/14.))
            if max(weight,ear,fill)<.003:
                continue
            # Meet with the same value on both sides of the seam,
            # even when the jaw is viewed from below.
            fill*=smooth((dist/unit-3.4)/8.)
            # Reserve green=1 for Unity's white fallback.
            layer.data[i].color=(fill,ear,nape,weight)
            count+=1
        assert 100<count<4800,(part.name,count)
        print('Throat shade',part.name,count,flush=True)


def studio_throat(face,body,ground):
    """Carry the game's mandible falloff into the studio's indirect fill."""
    shade_throat(face,body,ground)
    for part in (face,body):
        mesh=part.data
        amount=mesh.attributes.new(name='Throat light',type='FLOAT',domain='POINT')
        field=mesh.color_attributes['Throat']
        for sample,strength in zip(field.data,amount.data):
            fill,ear,nape,join=sample.color
            value=(1.+.27*nape)*(1.-.48*ear)
            if part==body:
                value+=1.54*fill
            sample.color=(value*.315,value*.144,value*.091,1.)
            strength.value=join
        tree=mesh.materials[0].node_tree
        bs=tree.nodes['Principled BSDF']
        out=tree.nodes['Material Output']
        factor=tree.nodes.new('ShaderNodeAttribute')
        factor.attribute_name='Throat light'
        factor.location=(226,718)
        source=tree.nodes.new('ShaderNodeAttribute')
        source.attribute_name='Throat'
        source.location=(226,946)
        source.label='Mandible and neck'
        fill=tree.nodes.new('ShaderNodeEmission')
        fill.location=(451,930)
        blend=tree.nodes.new('ShaderNodeMixShader')
        blend.location=(696,524)
        out.location=(940,360)
        # Keep the studio fill on the two adjoining skin surfaces.
        # It should never spill onto the costume or the adjacent locks.
        path=tree.nodes.new('ShaderNodeLightPath')
        path.location=(202,1600)
        weight=tree.nodes.new('ShaderNodeMath')
        weight.operation='MULTIPLY'
        weight.location=(464,714)
        tree.links.new(path.outputs['Is Camera Ray'],weight.inputs[0])
        tree.links.new(factor.outputs['Fac'],weight.inputs[1])
        tree.links.new(weight.outputs[0],blend.inputs[0])
        tree.links.new(source.outputs['Color'],fill.inputs[0])
        tree.links.new(bs.outputs[0],blend.inputs[1])
        tree.links.new(fill.outputs[0],blend.inputs[2])
        tree.links.new(blend.outputs[0],out.inputs['Surface'])
        tree.nodes.active=next(n for n in tree.nodes if n.label=='Albedo')


def smile_levels(face,ground,male):
    """Bake a soft value ramp across the three moving oral surfaces.
    Use the open shape to measure depth. The second UV set follows the
    same vertices at contact, during a smile and in a turned pose.
    """
    from math import exp
    mesh=face.data
    opened=mesh.shape_keys.key_blocks['Open smile'].data
    def local(i):
        p=opened[i].co/.0015
        return abs(p.x),632.+p.y,ground-p.z

    # The closed seam on the vermilion bounds the interior. Flood from
    # the back wall, stopping before the first exterior skin ring.
    pieces=list(components(face))
    skin=max(pieces,key=len)
    neighbors=[[] for _ in mesh.vertices]
    rim=set()
    for edge in mesh.edges:
        a,b=edge.vertices
        neighbors[a].append(b)
        neighbors[b].append(a)
        if edge.use_seam:
            rim.update((a,b))
    center=Vector((0,-66,ground-319))
    back=min(skin,key=lambda i:(opened[i].co/.0015-center).length_squared)
    inner=set()
    pending=[back]
    while pending:
        i=pending.pop()
        if i not in inner:
            inner.add(i)
            if i not in rim:
                pending.extend(neighbors[i])
    assert 64<=len(inner & rim)<90 and 500<len(inner)<700, (len(inner),len(inner & rim))
    levels={}
    def warmth(x,z):
        height=(z-(314.2 if male else 315.7))/(9.1 if male else 9.55)
        return max(0.,min(1.,height))*(.70+.30*exp(-(x/11.4)**2))
    for i in inner:
        x,y,z=local(i)
        levels[i]=(.66 if i in rim and y<557. else .996,warmth(x,z))
    # Feather the short crease where the upper lip turns away in profile.
    for i in skin:
        x,y,z=local(i)
        if i not in inner and 12.<x<21. and 546.<y<562. and 310.<z<324.:
            line=315.6 if male else 318.3
            falloff=((x-16.1)/1.55)**2+((y-551.9)/5.1)**2+((z-line)/1.24)**2
            levels[i]=(.11*exp(-falloff),.12)
    surfaces=0
    for piece in pieces:
        x,y,z=local(piece[0])
        if piece is skin or x>=14. or not (549.<y<569. and 310.<z<329.):
            continue
        surfaces+=1
        tooth=max(local(i)[2] for i in piece)<318.
        for i in piece:
            x,y,z=local(i)
            # Reserve [1,2] for the small pool of light on the enamel.
            value=1.+exp(-(x/7.12)**2) if tooth else warmth(x,z)
            levels[i]=(.993,value)
    assert surfaces==2,surfaces
    return levels


def studio_smile(face,ground,male):
    """Use the studio fill for the same moving aperture as the island."""
    from muguet import lin, mix, ease_span
    colors=face.data.color_attributes['Throat'].data
    fill=face.data.attributes['Throat light'].data
    for i,(weight,value) in smile_levels(face,ground,male).items():
        if value>1.:
            rgb=mix(lin('77332d'),lin('dc9c89'),value-1.)
        else:
            rgb=mix(lin('70272a'),lin('ec8d85'),ease_span((value-.035)/.945))
        colors[i].color=(*rgb,1.)
        fill[i].value=weight


def shade_smile(face,ground,male):
    mesh=face.data
    levels=smile_levels(face,ground,male)
    layer=mesh.uv_layers.new(name='Smile',do_init=False)
    for loop in mesh.loops:
        layer.data[loop.index].uv=levels.get(loop.vertex_index,(0.,0.))
    mesh.uv_layers.active_index=0
    print('Oral lighting',len(levels),flush=True)


def shade_extremities(body):
    """UV2 carries the hand/foot falloff and a separate nail highlight."""
    mesh=body.data
    bones=body.find_armature().data.bones
    ends=set()
    blend={}
    for name in ('Hand.L','Hand.R','Foot.L','Foot.R'):
        root=bones[name]
        ends.update([name]+[b.name for b in root.children_recursive])
        blend[root.parent.name]=root.head_local
    # Every plate has an outer and an inner 9x9 patch. Keep the nail
    # varnish off the fingertip, even where their colour maps look alike.
    nails={i for plate in components(body) if len(plate)==2*9*9 for i in plate}
    assert len(nails)==20*2*9*9
    names=[g.name for g in body.vertex_groups]
    levels=[]
    for v in mesh.vertices:
        weight=0.
        for g in v.groups:
            name=names[g.group]
            if name in ends:
                weight+=g.weight
            elif name in blend:
                # Continue across the wrist/ankle before fading along the
                # forearm or shin. All distances are taken in the rest pose.
                weight+=g.weight*smooth((.173-(v.co-blend[name]).length)/.122)
        # Offset Y by two so a replacement garment's ordinary UVs never
        # activate the additional skin lighting on this shared material.
        levels.append((min(1.,weight),3. if v.index in nails else 2.))
    layer=mesh.uv_layers.new(name='Extremities',do_init=False)
    for loop in mesh.loops:
        layer.data[loop.index].uv=levels[loop.vertex_index]
    mesh.uv_layers.active_index=0


def preview_light(face,body,ground,male):
    """Pack the same bind-space light fields into glTF UV sets for Orbit."""
    shade_smile(face,ground,male)
    shade_extremities(body)
    for obj in (face,body):
        attrs=obj.data.color_attributes
        if 'Throat' in attrs:
            attrs.remove(attrs['Throat'])
    shade_throat(face,body,ground)
    for obj in (face,body):
        mesh=obj.data
        for name,k in (('Bounce',0),('Nape',2)):
            layer=mesh.uv_layers.new(name=name,do_init=False)
            field=mesh.color_attributes['Throat'].data
            for loop in mesh.loops:
                layer.data[loop.index].uv=field[loop.vertex_index].color[k:k+2]
        mesh.uv_layers.active_index=0


def soften_lip_normals(face,ground,male):
    """Keep the exported cheek normals continuous around the moving lip."""
    mesh=face.data
    opened=mesh.shape_keys.key_blocks['Open smile']
    # Only soften the skin outside the aperture. An inner ring pointing
    # into the mouth must not turn up in the portrait light.
    uv=mesh.uv_layers['Smile']
    inside={loop.vertex_index for loop in mesh.loops if uv.data[loop.index].uv.x>.5}
    # Blender keeps the original normals wherever a zero vector is supplied.
    normals=[(0.,0.,0.)]*len(mesh.vertices)
    for i in max(components(face),key=len):
        p=opened.data[i].co/.0015
        x=abs(p.x)
        q=ground-p.z-(315.15 if male else 317.83)
        if i in inside or x>27. or abs(q)>14. or p.y>-66.:
            continue
        # The cheek turns gently outwards at the corner, then under the lip.
        f=smooth((27.-x)/7.)*smooth((14.-abs(q))/7.)
        f*=smooth((-66.-p.y)/6.)*smooth((x-4.)/9.)
        f*=1.-.32*smooth((q-2.)/6.)
        if f>0.:
            n=Vector((p.x*(.0084+.012*smooth((x-12.)/13.)),-1.,-.145-.12*smooth((q+3.)/14.)))
            normals[i]=mesh.vertices[i].normal.lerp(n.normalized(),.93*f).normalized()
    mesh.normals_split_custom_set_from_vertices(normals)


def export(name,root,dest):
    source = root/name/(name+'-Full.blend')
    target = dest/name
    target.mkdir(exist_ok=True,parents=True)
    bpy.ops.wm.open_mainfile(filepath=str(source))
    group = next(c for c in bpy.context.scene.collection.children if c.name.startswith('01 |'))
    meshes = sorted((o for o in group.objects if o.type=='MESH'),key=lambda o:o.name)
    rig = next(o for o in group.objects if o.type=='ARMATURE')
    assert len(meshes)==7 and len(rig.data.bones)==66
    ground = bpy.context.scene['Design sole']
    default_smile = meshes[0].data.shape_keys.key_blocks['Open smile'].value
    for piece,key in ((meshes[3],'Seated hips'),(meshes[5],'Lap fold'),
                      (meshes[6],'Seated hips' if name=='Rowan' else 'Lap fold')):
        assert piece.data.shape_keys and key in piece.data.shape_keys.key_blocks, piece.name
    # Supply only the texture-free mesh and material slots to Unity's FBX
    # importer. Unity compresses the five imported pigments for each platform.
    for obj,tag in zip(meshes,('Face','Iris','Hair','Body','Wings','Top','Bottom')):
        obj.name = obj.data.name = tag
        if obj.data.shape_keys:
            for key in obj.data.shape_keys.key_blocks[1:]:
                key.value = 0
        for mod in list(obj.modifiers):
            if mod.type!='ARMATURE':
                obj.modifiers.remove(mod)
        for ma in obj.data.materials:
            ma.node_tree.nodes.clear()
    # Bake helpers are not part of the game mesh. Keep only the
    # narrow material transition on the head and base body.
    for obj in meshes:
        layers=obj.data.color_attributes
        while layers:
            layers.remove(layers[0])
        fill=obj.data.attributes.get('Throat light')
        if fill is not None:
            obj.data.attributes.remove(fill)
    shade_throat(meshes[0],meshes[3],ground)
    shade_smile(meshes[0],ground,name=='Rowan')
    shade_extremities(meshes[3])
    soften_lip_normals(meshes[0],ground,name=='Rowan')
    expressions(meshes[0],meshes[1],ground)
    meshes[0].data.shape_keys.key_blocks['Open smile'].value = default_smile
    if name=='Muguet':
        loose_hair(meshes[2],meshes[3],ground)
    rig.name = 'Traveler'
    rig.data.name = 'TravelRig'
    # Each garment travels with a copy of the reference bind pose. Unity
    # binds only its mesh to the live skeleton, never instantiating this rig.
    for stem,parts in (('Figure',meshes[:5]),('Top',meshes[5:6]),('Bottom',meshes[6:])):
        bpy.ops.object.select_all(action='DESELECT')
        bpy.context.view_layer.objects.active = rig
        for obj in [rig,*parts]:
            obj.select_set(True)
        write_fbx(source,target/(stem+'.fbx'))
    pigment_maps(source.with_suffix('.glb'),target)


def write_fbx(source,out):
    result = bpy.ops.export_scene.fbx(filepath=str(out),use_selection=True,
        object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
        global_scale=1,apply_scale_options='FBX_SCALE_UNITS',use_mesh_modifiers=False,
        add_leaf_bones=False,mesh_smooth_type='FACE',colors_type='LINEAR',bake_anim=False,
        path_mode='STRIP',use_custom_props=False,embed_textures=False)
    assert 'FINISHED' in result
    # The exporter records the source scene's machine-local document URL.
    # Keep all FBX offsets unchanged and strip that metadata.
    raw = out.read_bytes()
    for label in (str(source).encode(),source.as_posix().encode()):
        raw = raw.replace(label,source.name.encode().rjust(len(label),b' '))
    out.write_bytes(raw)
    raw = raw.lower().replace(b'\\',b'/')
    assert not any(p in raw for p in (b':/users/',b'appdata/',b'/home/',b'file://',b'.png'))
    print('Game model',out.parent.name,out.name,out.stat().st_size,'bytes',flush=True)


if __name__=='__main__':
    args = sys.argv[sys.argv.index('--')+1:]
    root,dest = [Path(arg).resolve() for arg in args]
    for name in NAMES:
        export(name,root,dest)
