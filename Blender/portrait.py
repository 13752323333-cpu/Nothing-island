"""Blender -b --factory-startup --python Blender/portrait.py -- PROJECT_OUTPUT_DIRECTORY [quick|sheet]
Poseable editorial model using exactly the meshes of the player. No reference sprites.
"""
from pathlib import Path
import sys
BASE=Path(__file__).resolve().parent
exec((BASE/'create.py').read_text(encoding='utf8').split("cream='FFF6D9'")[0])
PETAL_STUDIO=True
exec((BASE/'petal.py').read_text(encoding='utf8'))
exec((BASE/'faerie.py').read_text(encoding='utf8'))
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
dest=Path(args[0]) if args else BASE
dest.mkdir(exist_ok=True,parents=True)
mode=args[1] if len(args)>1 else 'sheet'
print('BODY',len(library),'meshes',sum(len(obj.data.polygons) for obj,_ in library.values()),'polygons',flush=True)
exec((BASE/'petal_rig.py').read_text(encoding='utf8'))
rig=bind()
unity_hero(dest/'LumenSkin.bytes')
def pose(index,t=0,drift=None):
    # The first four marker frames follow a full stride, followed by the
    # outstretched hand, lift, glide and seated pose on the supplied sheet.
    still=drift is None
    if drift is None:
        drift=[0,0,.52,1,0,0,1,0][index]
        t=[.3,.74,1.31,1.73,.45,.14,.63,0][index]
    breath=sin(t*pi)
    beat=sin(t*3*pi)
    rest=index==7
    bend={5:-9,6:-46,7:-5}.get(index,-1-14*drift)
    tip={5:7,6:41,7:1,4:6-bend}.get(index,2.5-bend+1.25*breath)
    angles={'Lumen':(bend,0,0),'BreezeHead':(tip,0,0),'Petals':(0,0,0),'Folded':(0,0,0)}
    for s,k in [(1,'R'),(-1,'L')]:
        leg=(1-3*drift,-5-3*drift,-19-6*drift)
        arm=(-6-24*drift+1.75*breath+s*4*sin(pi*t),12-4*drift+3*s*breath,-5,19+9*drift)
        wing=24+9*drift+(14+8*drift)*beat
        rake=-1.5-bend
        if still and index<4:
            step=s*cos(index*pi/2)
            trail=max(0,s*sin(index*pi/2))
            leg=(27*step+12*trail,-4-30*trail,-3-17*trail)
            arm=(-26*step-8,10+9*trail,-5,11)
            bend=-2
            angles['Lumen']=(bend,0,0)
            tip=2.4
            wing=14+3*breath
            rake=-2
        if index==4:
            arm=(-29,12,2,22) if s==1 else (94+breath,8,6,12)
        if index in (5,6):
            leg=(0,-8,-22) if index==5 else (-5,-5,-42)
            arm=(-25,10,-3,20) if index==5 else (-14,10,-3,20)
            wing=56+22*beat if index==5 else 23+12*beat
            rake=-13 if index==5 else 47
        if rest:
            arm=(31,99,-82,4);leg=(138,-90,-43) if s==1 else (134,-86,-43)
            wing=21;rake=-3
        angles['Sleeve'+k]=(arm[0],-s*(arm[3]-5.5),0)
        angles['Elbow'+k]=(arm[1],0,0)
        angles['Palm'+k]=(arm[2],0,0)
        angles['Step'+k]=(leg[0],0,0)
        angles['Calf'+k]=(leg[1],0,0)
        angles['Bare'+k]=(leg[2],0,0)
        angles['Veil'+k]=(rake,0,s*wing)
    attention=sin(t*pi*.5)
    angles['BreezeHead']=(tip,3.8*attention+(-7 if rest else 5 if index==4 else 0),5.5*attention)
    if rest:
        for s,k in [(-1,'L'),(1,'R')]:
            angles['Elbow'+k]=(99,0,21*s)
    parts['Smile'].scale=(1+.12*attention,1+.2*attention,1)
    blink=blend01((.115-abs(t%4-2.53))/.097)
    parts['Gaze'].scale=(1,1-.96*blink,1) if blink<.8 else (.00001,)*3
    parts['Lids'].scale=(1,)*3 if blink>=.8 else (.00001,)*3
    pose_rig(angles,index,.002 if rest else .036+.01*breath)

# A seamless four-second preview. Keep the separate pose library outside playback.
scene.render.fps=24
scene.frame_start=1;scene.frame_end=96
for i in range(97):
    t=i/24
    pose(0,t,.5-.5*cos(t*pi/2))
    key(i+1)
stills=105
for i,n in enumerate(('Step left','Passing','Step right','Recovery','Reach','Rise','Glide','Rest')):
    pose(i);key(stills+i)
    scene.timeline_markers.new(n,frame=stills+i)
scene.frame_set(1)
def link(nt,a,b):nt.links.new(a,b)
# Broad two-tone, diffuse-only paint. Evaluate the same world-space light
# direction and facing terms as the character's Shader Graph custom function.
def colour_paint(code,material):
    nt=material.node_tree
    nodes=nt.nodes
    nodes.clear()
    def make(typ,x,y):
        node=nodes.new('ShaderNode'+typ);node.location=(x,y);return node
    def wire(a,b):nt.links.new(a,b)
    def connect(src,dst):
        if isinstance(src,bpy.types.NodeSocket):wire(src,dst)
        else:dst.default_value=src
    def calc(op,a,b,x,y):
        m=make('Math',x,y);m.operation=op
        connect(a,m.inputs[0]);connect(b,m.inputs[1]);return m.outputs[0]
    def dot(a,b,y):
        m=make('VectorMath',-930,y);m.operation='DOT_PRODUCT'
        connect(a,m.inputs[0]);connect(b,m.inputs[1]);return m.outputs['Value']
    def ramp(value,start,end,x,y):
        m=make('MapRange',x,y);m.interpolation_type='SMOOTHSTEP'
        connect(value,m.inputs[0]);m.inputs[1].default_value=start;m.inputs[2].default_value=end
        return m.outputs[0]
    def mix(t,a,b,x,y):
        m=make('MixRGB',x,y);connect(t,m.inputs[0]);connect(a,m.inputs[1]);connect(b,m.inputs[2])
        return m.outputs[0]
    geo=make('NewGeometry',-1160,100)
    f=dot(geo.outputs['Normal'],geo.outputs['Incoming'],-170)
    k=dot(geo.outputs['Normal'],(.419,.52,.744),200)
    pixel=make('Emission',630,140)
    output=make('OutputMaterial',1080,140)
    col=tuple((i/255)**2.2 for i in rgb(code))+(1,)
    if code in ('77A9BC','689FAE','FFFFFD'):
        if code=='FFFFFD':
            pixel.inputs[0].default_value=(.94,.94,.98,1);pixel.inputs[1].default_value=1.23
            wire(pixel.outputs[0],output.inputs[0]);return
        tr=make('BsdfTransparent',630,-70);m=make('MixShader',860,140)
        m.inputs[0].default_value= .38
        pixel.inputs[0].default_value=(.69,.72,.78,1)
        wire(tr.outputs[0],m.inputs[1]);wire(pixel.outputs[0],m.inputs[2]);wire(m.outputs[0],output.inputs[0])
        material.diffuse_color=(.5,.88,1,.22)
        return
    shadow=tuple(t*c for t,c in zip(col,(.68,.665,.75,1)))
    band=ramp(k,-.16,.22,-530,310)
    diffuse=mix(band,shadow,col,-265,300)
    halo=calc('MULTIPLY',ramp(f,.46,.06,-540,-90),ramp(k,.19,-.54,-540,100),-280,0)
    ink=ramp(f,.16,.04,-255,-220)
    lit=mix(calc('MULTIPLY',halo,.58,-60,5),diffuse,(.95,.975,1,1),145,240)
    finish=mix(ink,lit,(.45,.355,.315,1),376,180)
    if min(rgb(code))<158:finish=mix(band,shadow,col,200,-50)
    if code in ('FFFEFD','FFFEFC'):
        attr=make('Attribute',-840,-460);attr.attribute_name='Opal'
        soft=ramp(k,-.62,.92,-520,505)
        shade=mix(soft,(.62,.62,.62,1),(1.027,1.027,1.027,1),-270,520)
        mul=make('MixRGB',0,520);mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1
        wire(attr.outputs['Color'],mul.inputs[1]);wire(shade,mul.inputs[2])
        finish=mul.outputs[0]
    if code in ('FFF2DF','FFF6ED','FFF1DA','E7B89A','FFF4DC'):
        attr=make('Attribute',-100,-380);attr.attribute_name='Bloom'
        finish=mix(attr.outputs['Fac'],finish,(1,.515,.455,1),430,-122)
    connect(finish,pixel.inputs[0])
    wire(pixel.outputs[0],output.inputs[0])
for code,material in mats.items():colour_paint(code,material)
world=bpy.data.worlds.new("Pine dusk");scene.world=world;world.use_nodes=True
nt=world.node_tree;nt.nodes.clear()
def node(n):return nt.nodes.new('ShaderNode'+n)
a=node('Background');a.inputs[0].default_value=(.48,.567,.74,1);a.inputs[1].default_value=.59
b=node('Background')
geo=node('TexCoord');sep=node('SeparateXYZ')
link(nt,geo.outputs['Window'],sep.inputs[0])
ramp=node('ValToRGB')
ramp.color_ramp.elements[0].color=(.003,.018,.029,1)
ramp.color_ramp.elements[1].color=(.009,.054,.078,1)
ramp.color_ramp.elements.new(.49).color=(.029,.142,.148,1)
link(nt,sep.outputs[1],ramp.inputs[0]);link(nt,ramp.outputs[0],b.inputs[0])
path=node('LightPath');mix=node('MixShader');link(nt,path.outputs[0],mix.inputs[0])
link(nt,a.outputs[0],mix.inputs[1]);link(nt,b.outputs[0],mix.inputs[2]);link(nt,mix.outputs[0],node('OutputWorld').inputs[0])
def light(name,p,col,power,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=col;d.shape='DISK';d.size=size
    o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=p
    o.rotation_euler=(Vector((0,0,1.1))-o.location).to_track_quat('-Z','Y').to_euler()
light('Cream skylight',(2.8,3.5,5),(1,.89,.757),316,3.66)
light('Frost outline',(-3,-2.55,3.51),(.59,.93,1),411,3.2)
light('Softbox',(4.25,-2,1.8),(.84,.91,1),90,3.35)
cam=bpy.data.objects.new('Portrait',bpy.data.cameras.new('Portrait'));scene.collection.objects.link(cam);scene.camera=cam
def camera(x,y,z,span,angle=0):
    a=rad(angle)
    cam.data.type='ORTHO';cam.data.ortho_scale=span
    cam.location=Vector((x,y,z))+Vector((cos(a),sin(a),0))*9
    cam.rotation_euler=(pi/2,0,pi/2+a)
camera(0,-.115,.963,2.26,58)
scene.render.engine='CYCLES'
scene.cycles.samples=5 if mode=='quick' else 14
scene.cycles.max_bounces=3;scene.cycles.transparent_max_bounces=11
scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=.43
scene.render.resolution_x=scene.render.resolution_y=820 if mode=='quick' else 1500
scene.render.image_settings.file_format='PNG'
scene.render.filepath='//Lumen.png'
def render(name):
    scene.render.filepath=str(dest/(name+'.png'))
    bpy.ops.render.render(write_still=True)
scene.render.image_settings.color_mode='RGB'
scene.render.resolution_x=scene.render.resolution_y=840 if mode=='check' else 1800
scene.cycles.samples=3 if mode=='check' else 14
scene.render.use_persistent_data=True
scene.frame_set(1)
scene.view_settings.view_transform='Standard'
scene.view_settings.look='None'
scene.view_settings.exposure=0
camera(0,0,.906,2.16,90)
for screen in bpy.data.screens:
    for ar in screen.areas:
        if ar.type=='VIEW_3D':
            ar.spaces.active.region_3d.view_perspective='CAMERA'
            ar.spaces.active.overlay.show_overlays=False
            ar.spaces.active.shading.color_type='MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=str(dest/'Petal.blend'),compress=True)
if mode not in ('build','rig'):
    for name,angle,y in [('Front',90,0),('Side',0,-.436),('Back',-90,0)]:
        camera(0,y,.906,2.16,angle)
        render('Petal-'+name)
    if mode=='sheet':
        scene.render.resolution_x=scene.render.resolution_y=1152
        camera(0,.04,.119,.53,59)
        render('Petal-Feet')
    if mode=='check':
        camera(0,.04,1.471,.786,66)
        render('Face')
        for name,frame,angle in [('Wave',109,39),('Sit',112,29),('Glide',111,21)]:
            scene.frame_set(frame)
            camera(0,0,.76 if frame==112 else .99,2.95 if frame==111 else 2.48,angle)
            render(name)
