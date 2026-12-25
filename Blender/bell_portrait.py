"""Render the posed model on a branch or make a neutral 3D inspection still.
blender -b Blender/Player/Petal.blend -P Blender/bell_portrait.py -- Build/Bells 1600 forest
"""
import bpy,sys,math,random
from math import sin,cos,pi,tau,radians
from pathlib import Path
from mathutils import Vector as V, Matrix, Euler
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]).resolve();out.mkdir(exist_ok=True,parents=True)
px=int(args[1]);mode=args[2]
scene=bpy.context.scene
rig=next(o for o in scene.objects if o.type=='ARMATURE')
bones=rig.pose.bones
scene.frame_set({'walk':105,'reach':109,'fly':111,'rest':112}.get(mode,1))
forest=mode=='forest'
perch=mode in ('forest','perch')
def rotate(n,angles):
    b=bones[n];basis=b.bone.matrix_local.to_3x3()
    r=Euler(tuple(map(radians,angles)),'XYZ').to_matrix()
    b.rotation_quaternion=(basis.transposed()@r@basis).to_quaternion()
if perch:
    rig.animation_data_clear()
    for b in bones:
        b.rotation_quaternion=(1,0,0,0)
        b.location=(0,0,0)
        b.scale=(.00001,)*3 if b.name in ('Petals','Lids') else (1,1,1)
    rotate('Lumen',(0,0,-14))
    rotate('BreezeHead',(16,14,-15))
    for s,k in [(-1,'L'),(1,'R')]:
        rotate('Step'+k,(91.5+1.1*s,-1*s,1*s))
        rotate('Calf'+k,(-96+1*s,1*s,0))
        rotate('Bare'+k,(-12,0,0))
        rotate('Veil'+k,(2,0,s*(26+11*s)))
    bones['Gaze'].location=bones['Gaze'].bone.matrix_local.to_3x3().transposed()@V((.0024,.0007,.0004))
    rotate('SleeveR',(78,-8,-26))
    rotate('ElbowR',(83,0,0))
    rotate('PalmR',(29,5,-14))
    rotate('SleeveL',(-16,18,0))
    rotate('ElbowL',(20,1,0))
    rotate('PalmL',(11,56,0))
    # Drape the same hem across the lap. The in-game tucked pose instead
    # gathers high over raised knees. This is a separate portrait study.
    for p,v in zip(bpy.data.objects['Petals'].data.vertices,bpy.data.objects['Folded'].data.vertices):
        x,y,z=p.co/.006
        t=max(0,min(1,(155-z)/76))
        q=max(0,min(1,(y+10)/30))
        q=q*q*(3-2*q)
        v.co=.006*V((x*(1+.54*t),y*(1.08+.37*t)+q*(42*t+5*sin(pi*t)),
              z+(155-z)*(.14+.482*q)+q*(11*sin(pi*t)-3*t**4)+5*sin(t*pi)))
    # Relax three fingers while keeping the index extended.
    skin=bpy.data.objects['Skin']
    for v in skin.data.vertices:
        x,y,z=v.co/.006
        if 23<x<48 and 74<z<97:
            # Separate the index in the unrolled palm frame; curl the other digits.
            a=.8*min(1,(112-z)/21)
            b=-(x-27-.098*(187-z))*sin(a)+(y-1)*cos(a)
            bend=min(1,max(0,(96-z)/14.8))
            f=min(1,max(0,(5.08-b)/1.31))
            arc=bend*3.91
            v.co+=.006*V((-2.85*(1-cos(arc))*f, -2.91*(1-cos(arc))*f,(bend*14.8-sin(arc)*3.78)*f))
    bpy.context.view_layer.update()
    print('Pose:',[(n,tuple(round(x/.006,2) for x in bones[n].head)) for n in ['ElbowR','PalmR','PalmL','CalfL','BareL','BreezeHead']])
scene.render.engine='CYCLES'
scene.render.use_compositing=False
scene.render.use_sequencer=False
scene.render.resolution_percentage=100
scene.render.resolution_x=round(px*(.8 if perch else 1))
scene.render.resolution_y=px
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGB'
scene.render.film_transparent=False
scene.cycles.samples=8 if px<=1000 else (48 if forest else 38)
scene.cycles.use_denoising=True
scene.cycles.max_bounces=3
scene.cycles.diffuse_bounces=1
scene.cycles.transparent_max_bounces=12
scene.cycles.use_adaptive_sampling=True
for ob in scene.objects:
    if ob.type=='LIGHT':ob.hide_render=True
for m in bpy.data.materials:
    if not m.name.startswith('ink.'):continue
    code=m.name[4:]
    if code in ('77A9BC','689FAE','FFFFFD'):continue
    nt=m.node_tree;nt.nodes.clear()
    surface=nt.nodes.new('ShaderNodeBsdfDiffuse')
    if code in ('FFFEFD','FFFEFC'):
        tint=nt.nodes.new('ShaderNodeVertexColor')
        tint.layer_name='Opal'
        nt.links.new(tint.outputs['Color'],surface.inputs['Color'])
    else:surface.inputs['Color'].default_value=m.diffuse_color
    nt.links.new(surface.outputs[0],nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
cam=scene.camera
cam.data.type='ORTHO'
cam.data.ortho_scale=1.83 if perch else 2.16
focus=V((0,.05,1.016)) if perch else V((0,0,.93))
cam.location=focus+V((0,5,1.52 if perch else .39))
if mode=='fly':cam.location=focus+V((4,3,1));cam.data.ortho_scale=2.79
if mode=='rest':cam.location=focus+V((2,4,.86));cam.data.ortho_scale=2.03;focus.z=.683
if mode=='back':cam.location=focus+V((.68,-5,.45))
if mode=='face':
    tr=rig.matrix_world@bones['BreezeHead'].matrix@bones['BreezeHead'].bone.matrix_local.inverted()
    focus=tr@V((0,0,1.406));cam.location=focus+tr.to_3x3()@V((0,5,0))
    cam.data.ortho_scale=.872
cam.rotation_euler=(focus-cam.location).to_track_quat('-Z','Y').to_euler()
world=scene.world.node_tree
world.nodes.clear()
def node(kind):return world.nodes.new('ShaderNode'+kind)
mix=node('MixShader')
world.links.new(node('LightPath').outputs['Is Camera Ray'],mix.inputs[0])
for i,color in enumerate([((.281,.293,.398,1) if forest else (.47,.49,.55,1)),(.058,.107,.124,1)]):
    bg=node('Background');bg.inputs[0].default_value=color
    world.links.new(bg.outputs[0],mix.inputs[i+1])
world.links.new(mix.outputs[0],node('OutputWorld').inputs[0])
def light(name,position,power,size,tint,kind='AREA'):
    ld=bpy.data.lights.new(name,kind)
    ld.energy=power;ld.color=tint
    if kind=='AREA':ld.shape='DISK';ld.size=size
    else:ld.shadow_soft_size=size
    obj=bpy.data.objects.new(name,ld);scene.collection.objects.link(obj)
    obj.location=position;obj.rotation_euler=(focus-obj.location).to_track_quat('-Z','Y').to_euler()
light('Window',(1.5,2.8,2.96),89,3.1,(1,.932,.838))
light('Sun',(1.7,-1.45,2.76),391 if forest else 63,1.62,(1,.709,.415))
light('Sky',(-2,-1.5,2.2),53,2.3,(.59,.84,1.))

# Translucent interference tint varies over the membranes and with the view.
for code in ('77A9BC','689FAE','FFFFFD'):
    m=bpy.data.materials.get('ink.'+code)
    if not m:continue
    nt=m.node_tree;nt.nodes.clear()
    def make(k):return nt.nodes.new('ShaderNode'+k)
    def wire(a,b):nt.links.new(a,b)
    outm=make('OutputMaterial')
    emit=make('Emission')
    if code=='FFFFFD':
        emit.inputs[0].default_value=(1,.879,.603,1)
        emit.inputs[1].default_value=1.42
        wire(emit.outputs[0],outm.inputs[0])
        continue
    tex=make('TexNoise');tex.inputs['Scale'].default_value=3.2;tex.inputs['Detail'].default_value=2
    cr=make('ValToRGB');ramp=cr.color_ramp
    ramp.elements[0].position=.22;ramp.elements[0].color=(.56,.83,.91,1)
    ramp.elements[1].position=.83;ramp.elements[1].color=(.99,.79,.39,1)
    for pos,val in [(.39,(.268,.66,.738,1)),(.57,(.674,.562,.923,1)),(.7,(.978,.697,.717,1))]:
        ramp.elements.new(pos).color=val
    wire(tex.outputs['Fac'],cr.inputs[0]);wire(cr.outputs[0],emit.inputs[0])
    mix=make('MixShader');mix.inputs[0].default_value=.284
    wire(make('BsdfTransparent').outputs[0],mix.inputs[1]);wire(emit.outputs[0],mix.inputs[2])
    wire(mix.outputs[0],outm.inputs[0])

# The branch, insect and forest are display props only. No reference image is
# sampled or included in the player, the game resources or the portrait.
if forest:
    rng=random.Random(6629)
    rand=rng.uniform
    choose=rng.choice
    # Reuse the same surface and blossom primitives in a separate collection.
    base=Path(__file__).resolve().parent
    source=(base/'create.py').read_text(encoding='utf8')
    def blend01(x):
        x=max(0,min(1,x))
        return x*x*(3-2*x)
    tools=dict(blend01=blend01,scene=scene,V=V,Vector=V,math=math,pi=pi,tau=tau,sin=sin,cos=cos,bpy=bpy)
    exec(source[source.index('library={}'):source.index("cream='FFF6D9'")],tools)
    helpers=(base/'faerie.py').read_text(encoding='utf8')
    import textwrap
    exec(textwrap.dedent(helpers[helpers.index('    def curve('):helpers.index('    if studio:')]),tools)
    exec((base/'bells.py').read_text(encoding='utf8'),tools)
    stem,silk,sprig,bow,bell=tools['atelier'](tools['curve'],tools['stroke'])
    ball=tools['ball'];twig=tools['stroke']
    def bake(label):
        tools['save'](label,(0,0,0))
        obj=tools['library'][label][0];obj.scale=(.006,)*3
    def glow(code,intensity):
        m=tools['mat'](code);p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        p.inputs['Emission Color'].default_value=m.diffuse_color
        p.inputs['Emission Strength'].default_value=intensity
    def pigment(code,scale,amount):
        m=tools['mat'](code);nt=m.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
        noise=nt.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value=scale;noise.inputs['Detail'].default_value=5
        noise.inputs['Roughness'].default_value=.76
        ramp=nt.nodes.new('ShaderNodeValToRGB')
        for j,f in [(0,.22),(1,1.61)]:
            ramp.color_ramp.elements[j].position=.29+.42*j
            ramp.color_ramp.elements[j].color=tuple(f*c for c in m.diffuse_color[:3])+(1,)
        nt.links.new(noise.outputs['Fac'],ramp.inputs[0]);nt.links.new(ramp.outputs[0],p.inputs['Base Color'])
        bump=nt.nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value=amount;bump.inputs['Distance'].default_value=.046
        nt.links.new(noise.outputs['Fac'],bump.inputs['Height']);nt.links.new(bump.outputs[0],p.inputs['Normal'])
    # Trunk and mossy bough.
    bark='68503C'
    pigment(bark,13,.72)
    moss=['6A872D','90A63D','536823','94A63C','BAC152']
    for c in moss:pigment(c,88,.49)
    def branch(x):
        return V((x,-6+3.5*sin(x/22),92+1.81*sin(x/26)+.038*x))
    def thick(x):return 14+.018*abs(x)+2.1*cos(x/24)
    twig(bark,[(*branch(i),thick(i)) for i in range(-180,181,20)],hint=(0,0,1),N=28,steps=4)
    for j in range(15):
        a=j*.198-.9
        pts=[]
        for x in range(-160,161,8):
            v=a+.14*sin(x/15+j)
            pts.append((*branch(x)+V((0,cos(v),sin(v)))*(thick(x)+.07),rand(.5,1.52)))
        twig(choose(['5C4333','886D47',bark]),pts,N=6,steps=2)
    twig(bark,[(-136,0,-45,35),(-122,3,25,31),(-126,-5,76,32),(-146,0,133,22),(-178,3,255,15)],N=20)
    twig(bark,[(165,-28,64,21),(126,-42,124,18),(128,-46,215,12),(101,-43,280,8),(62,-31,355,5)],N=18)
    for i in range(1000):
        x=rand(-137,137);a=rand(-.37,2.54);r=rand(1.26,4)
        if abs(x)<37 and a<.39:continue
        p=branch(x)+V((0,cos(a),sin(a)))*(thick(x)+rand(-1.68,.3))
        ball(choose(moss[:4]),p,(r*1.75,r*.88,r*.87),8)
        for j in range(2):
            start=p+V((rand(-4,4),0,1.5))
            q=start+V((rand(-3,3),rand(1,3),rand(.9,4)))
            sprig(choose(moss),start,q,rand(.2,.94),(.42,.47,0))
    for i in range(23):
        x=choose([-1,1])*rand(58,135);u=rand(.18,1)
        p=branch(x)+V((0,cos(u),sin(u)))*(thick(x)+4)
        ball('E0A43D',p,(.71,.71,.71),8)
        for j in range(5):
            a=j*tau/5
            q=V((1.85*cos(a),.6*abs(sin(a)),1.85*sin(a)))
            sprig('FFFCED',p,p+q,.81,(0,.55,0))
    for j in range(16):
        x=choose([-1,1])*rand(48,142)
        p=branch(x)+V((0,thick(x)+1,9));u=rand(0,5)
        path=[p+V((3*sin(u+i*.69),2.4*sin(i*.52),-i*rand(4,4.45))) for i in range(rng.randint(6,15))]
        stem('799343',path,.32,3,5,True)
        for i,q in enumerate(path):
            sprig(choose(moss),q,q+V((5.5*(-1)**i,1,-4.9)),1.86,(1.5*(-1)**i,1.31,0))
    bake('Branch • velvet moss')
    # Bloom clusters on either side of the seated figure.
    for sign,x,z,size in [(1,105,111,1.),(-1,-97,107,.62),(1,118,106,.68)]:
        for j in range(8):
            p=(x,0,z-5)
            sprig(choose(moss),p,(x+rand(-27,23),rand(-6,11),z+rand(16,51)*size),rand(2.2,6),(rand(-8,8),6,6),'C7CE70')
        for j in range(5):
            v=(j-2)*9*size;h=(63-8*j)*size
            top=V((x+v,rand(2,9),z+h))
            stem('92A738',[(x,2,z-5),(x+v*.29+sign*9,6,z+.7*h),(x+v+sign*5,4,z+h+5),top],.69*size,5)
            bell(top,2.39*size,-.09*sign)
    # Firefly balanced just over the outstretched fingertip.
    skin=bpy.data.objects['Skin'].evaluated_get(bpy.context.evaluated_depsgraph_get())
    points=[skin.matrix_world@v.co/.006 for v in skin.data.vertices]
    tip=max((p for p in points if p.x>44 and p.y>13),key=lambda p:p.z)
    fly=tip+V((-.42,1.06,4.36))
    print('Finger',tuple(tip))
    ball('FFD43D',fly+V((2.5,0,.25)),(2.85,1.21,1.32),16)
    ball('673408',fly,(1.68,1.32,1.42),16)
    ball('4A2C18',fly+V((-1.74,.02,.58)),(1.25,1.02,1.16),12)
    ball('FFF69C',fly+V((-2.13,.98,.91)),.341,8)
    for sign in [-1,1]:
        stem('6B4514',[fly,fly+V((1.24*sign,.44,-1.31)),tip+V((1.38*sign,0,.18))],.15,3)
        stem('6B4514',[fly+V((-1,0,.54)),fly+V((-3,sign,1.7)),fly+V((-4.76,2*sign,1.85))],.113,3)
        sprig('FFE990',fly,fly+V((7.86,3*sign,4.4+2.86*sign)),1.23,(1,0,.95),'FFF6CE')
    glow('FFD43D',7.5);glow('FFE990',1.22)
    light('Firefly',fly*.006,.15,.044,(1,.56,.112),'POINT')
    bake('Lily and firefly')
    # Forest depth and backlit canopy.
    far=['203F4F','27425C','45677B','57889F','456583','718997']
    for j,col in enumerate(far):
        glow(col,.31+.127*j)
    for j in range(55):
        x=rand(-185,185);d=rand(-520,-155);w=rand(5,21)
        tint=far[min(5,max(0,int((-d-132)/72)))]
        path=[(x+sin(i*1.09+j)*9,d,i*80-246,w*(1.6-.119*i)) for i in range(11)]
        twig(tint,path,N=9,steps=2)
        for k in range(3):
            q=V(choose(path[2:7])[:3])
            stem(tint,[q,q+V((rand(-52,52),1,48)),q+V((rand(-64,64),-3,139))],w*.19,2)
        for k in range(16):
            loc=V((x+rand(-28,28),d+rand(-30,30),rand(-160,390)))
            ball(choose(far),loc,(rand(2,9),2,rand(1,4)),6)
    for j in range(14):
        x=rand(-149,149);z=rand(276,343)
        p=V((x,5,z))
        if abs(x)<43:continue
        for i in range(13):
            q=p+V((rand(-19,19),rand(-28,5),rand(-16,15)))
            sprig(choose(moss),q,q+V((rand(-14,16),4,rand(-10,8))),rand(2,5),(1,2,2))
    for j in range(123):
        p=V((rand(-153,153),rand(-225,-82),rand(-80,302)))
        ball(choose(['FFE98B','FFF5DB','FAFFA7']),p,rand(.17,.83),8)
    glow('FFE98B',2.95);glow('FFF5DB',1.51);glow('FAFFA7',1.1)
    bake('Far woodland')
    light('Break in the canopy',(.86,.15,1.89),21,.56,(1,.759,.4))
    light('Edge',(-.54,-.68,1.61),51,.55,(.66,.785,1))
    cam.data.dof.use_dof=True;cam.data.dof.focus_distance=(focus-cam.location).length-.218
    cam.data.dof.aperture_fstop=13.6
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.view_settings.exposure=.51
scene.render.filepath=str(out/(mode+str(px)+'.png'))
bpy.ops.render.render(write_still=True)
