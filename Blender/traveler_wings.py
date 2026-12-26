"""Veined, adjustable leaf wings. Geometry and UVs are generated in model space."""
from math import sin, cos, pi, tau

import bpy
import numpy as np
from mathutils import Vector as V

import muguet as m
from muguet import vec, lin, G
from traveler_body import side

def socket(male):
    return 676 if male else 673


LENGTH_STEPS = 56
WIDTH_STEPS = 16


def point(s, upper, t, v):
    # Two curved leaves unfold from a common socket behind each shoulder blade.
    # The axis sweeps both back and out. Their widths are measured across the
    # axis in the plane of each leaf, with gently rolled edges and a cambered rib.
    f = sin(pi*t)
    fullness = f**.865*(.96+.18*t) + .0085
    breadth = (69 if upper else 54)*fullness
    lane = v*breadth
    if upper:
        h = 109*t+39*f-12*t**7
        z = 410-h-lane
        advance = 361*t-.163*lane+9*f
        spread = 282*t-.24*lane
    else:
        h = 124*t+17*f-5*t**7
        z = 415+h-lane
        advance = 324*t+.19*lane-6*f
        spread = 242*t+.26*lane
    arch = (1.-v*v)*f
    crease = 2.8*G(v-.106*sin(t*tau),.23)*f
    x = 21+spread+13*arch+crease+3.84*f*sin(tau*t+.51*v)
    y = 666+(socket('--male' in m.args)-666)*(1-t)+advance-7*arch-crease-.031*lane
    z += 3.3*arch*sin(t*tau)+2.1*f*v*sin(4*tau*t)
    return V((s*x,y,z))


def wing_bone(s,upper):
    return ('Forewing' if upper else 'Hindwing')+side(s)


def materials(male,save):
    # Generate a subtle opalescent gradient and a separate transparency map.
    # Actual vein topology, contour and specular highlights remain three-dimensional.
    w,h = 1024,512
    v,t = np.mgrid[-1:1:h*1j,0:1:w*1j].astype('f')
    cool = lin('aad3ca' if male else 'bad0d7')
    warm = lin('e1eaca' if male else 'f4f1ec')
    k = (.48+.29*np.cos(v*3.93+t*5.18)+.19*np.sin(6.14*t-v))[:,:,None]
    rgb = cool*(1-k) + warm*k
    rgb *= (1-.23*np.sin(t*np.pi)**2+.15*np.abs(v)**3)[:,:,None]
    opacity = .235+.13*np.abs(v)**3+.18*t**6+.13*(1-t)**7
    opacity += .045*(.5+.5*np.sin(4.64*t+v*5.5))**3
    rgb += np.cos(t*127.-v*11.)[:,:,None]*.008
    def image(name,pixels,linear):
        im = bpy.data.images.new(name,width=w,height=h,alpha=False,float_buffer=False)
        if linear:
            im.colorspace_settings.name='Non-Color'
        rgba = np.ones((h,w,4),dtype='f')
        rgba[:,:,:3] = np.clip(pixels,0,1)
        im.pixels.foreach_set(rgba.ravel())
        im.update()
        if save:
            im.file_format='PNG'
            im.filepath_raw = str(m.out/'Maps'/(name+'.png'))
            im.save()
            im.pack()
            im.filepath = '//Maps/'+name+'.png'
        return im
    ma = bpy.data.materials.new('Dew • membrane')
    ma.use_nodes = True
    tr = ma.node_tree
    bs = tr.nodes.get('Principled BSDF')
    bes = m.node(tr,'TexImage',-430,420)
    bes.label='Albedo'
    bes.image = image('Wing_Color',rgb,False)
    alpha = m.node(tr,'TexImage',-430,84)
    alpha.label='Wing opacity'
    alpha.image = image('Wing_Opacity',opacity[:,:,None],True)
    for tex in (bes,alpha):
        tex.extension = 'EXTEND'
    tr.links.new(bes.outputs[0],bs.inputs['Base Color'])
    tr.links.new(alpha.outputs[0],bs.inputs['Alpha'])
    tr.links.new(bes.outputs[0],bs.inputs['Emission Color'])
    bs.inputs['Roughness'].default_value = .31
    bs.inputs['Metallic'].default_value = .138
    bs.inputs['IOR'].default_value = 1.39
    bs.inputs['Coat Weight'].default_value = .16
    bs.inputs['Coat Roughness'].default_value = .17
    bs.inputs['Thin Film Thickness'].default_value = 118.
    bs.inputs['Emission Strength'].default_value = .24
    ma.diffuse_color = (.62,.82,.8,.36)
    tr.nodes.active = bes
    veins = bpy.data.materials.new('Frost • leaf veins')
    veins.use_nodes=True
    bs = veins.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = (*lin('fff3d4' if male else 'fff9ed'),1)
    bs.inputs['Roughness'].default_value = .31
    bs.inputs['Metallic'].default_value = .39
    bs.inputs['Emission Color'].default_value = (*lin('fff9e6'),1)
    bs.inputs['Emission Strength'].default_value = .315
    return ma,veins


class Wings:
    def __init__(self,male,save):
        self.vertices = []
        self.faces = []
        self.uvs = []
        self.indices = []
        self.groups = {}
        for s in (1,-1):
            for upper in (True,False):
                start = len(self.vertices)
                self.leaf(s,upper)
                self.groups[wing_bone(s,upper)] = list(range(start,len(self.vertices)))
        data = bpy.data.meshes.new('Four leaves')
        data.from_pydata(self.vertices,[],self.faces)
        data.update()
        self.obj = m.obj('05 | Leaf wings',data,m.game)
        for mat in materials(male,save):
            data.materials.append(mat)
        uv = data.uv_layers.new(name='Wing')
        for p,index in zip(data.polygons,self.indices):
            p.material_index = index
            p.use_smooth = True
            for j in p.loop_indices:
                uv.data[j].uv = self.uvs[data.loops[j].vertex_index]
        for bone,ids in self.groups.items():
            self.obj.vertex_groups.new(name=bone).add(ids,1,'REPLACE')

    def vertex(self,p,u,v):
        self.vertices.append(vec(p))
        self.uvs.append((u,v))
        return len(self.vertices)-1

    def quad(self,v,index):
        self.faces.append(v)
        self.indices.append(index)

    def vein(self,coords,radius,sides=5,start=.91,end=.26):
        hint = V((0,0,1))
        total = len(coords)-1
        for j,p in enumerate(coords):
            u = j/total
            tangent = (coords[min(j+1,total)]-coords[max(j-1,0)]).normalized()
            width = hint.cross(tangent).normalized()
            hint = tangent.cross(width).normalized()
            r = radius*((1-u)*start+end*u+.137*sin(pi*u))
            ring = []
            for i in range(sides):
                a = tau*i/sides
                ring.append(self.vertex(p+r*(cos(a)*width+sin(a)*hint),u,i/sides))
            if j:
                for i in range(sides):
                    self.quad((last[i-1],last[i],ring[i],ring[i-1]),1)
            last = ring

    def leaf(self,s,upper):
        def sample(t,v):
            return point(s,upper,t,v)
        for j in range(LENGTH_STEPS+1):
            t = j/LENGTH_STEPS
            ring = []
            for k in range(WIDTH_STEPS+1):
                f = k/WIDTH_STEPS
                ring.append(self.vertex(sample(t,2*f-1),t,f))
            if j:
                for k in range(WIDTH_STEPS):
                    face = (last[k],ring[k],ring[k+1],last[k+1])
                    self.quad(face if s>0 else face[::-1],0)
            last = ring
        def mid(t):
            return .106*sin(t*tau)
        for edge in (-1,1,0):
            path = [sample(j/LENGTH_STEPS,edge or mid(j/LENGTH_STEPS)) for j in range(LENGTH_STEPS+1)]
            self.vein(path,1.21 if edge else 1.64,6,1.26,.51)
        for k in range(7):
            for sign in (-1,1):
                a = .047+.114*k+.021*sign+(.012 if not upper else 0.)
                span = .169+.018*cos(.52+3.7*k)
                def branch(t):
                    z = a+span*t
                    v = mid(z)*(1-t**1.32)+sign*t**1.32
                    return sample(z,v)
                self.vein([branch(j/12) for j in range(13)],.863,5,.97,.43)
                # Fork to the next section, rejoining the continuous rim.
                def fork(t):
                    z = a+.49*span+t*(.51*span+.065)
                    f = .49**1.32+(1-.49**1.32)*t**1.56
                    v = mid(z)*(1-f)+sign*f
                    return sample(z,v)
                self.vein([fork(j/9) for j in range(10)],.523,4,.9,.43)
                if k < 6:
                    pts = [branch(.77),sample(a+.159,sign*.67),fork(.47)]
                    self.vein(pts,.43,4,.75,.88)
