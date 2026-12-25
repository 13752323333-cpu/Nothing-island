"""Bake the first island's instanced elders, terrain heights and contact atlas.
Run Python 3 with NumPy after generating the map. This is an offline tool.
"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS','1')
import gzip,json,struct,random,math,io
import numpy as np
from archive_mesh import open_mesh
from elder import build,assets,out,tree

def reduced(parts,far):
    # Sample the original parametric grids, keeping common seams, the trunk
    # centreline, branch attachments and the outer lobes of each crown.
    indices=[]
    for label,start,length,kind,faces in parts:
        def add(i,j,k):
            indices.append((start+i,start+j,start+k))
        def strip(cols,rows,x):
            for i,j in zip(rows,rows[1:]):
                for a,b in zip(x,x[1:]):
                    add(i*cols+a,j*cols+a,i*cols+b)
                    add(i*cols+b,j*cols+a,j*cols+b)
        def rings(n,slices,rows,closed=True):
            for k,b in enumerate(slices):
                a=slices[k-1]
                if closed:
                    add(0,1+rows[0]*n+b,1+rows[0]*n+a)
                    add(1+rows[-1]*n+a,1+rows[-1]*n+b,length-1)
                for i,j in zip(rows,rows[1:]):
                    add(1+i*n+a,1+i*n+b,1+j*n+a)
                    add(1+i*n+b,1+j*n+b,1+j*n+a)
        if label=='bole and roots':
            strip(9,[0,4,8,12,16,19,21,24,29,39] if far else
                  [0,2,4,6,8,10,12,14,16,17,19,21,22,24,26,28,30,32,34,36,39,43],
                  [0,4,8] if far else [0,2,4,6,8])
        elif label=='limbs':
            strip(9,[0,4,8] if far else [0,2,4,6,8],[0,3,6,8] if far else [0,2,4,6,8])
        elif label=='crown' and length>10:
            rings((length-2)//4,[0,1,3,5,6] if far else [0,1,3,4,6,7],[1,2] if far else [0,2,3])
        elif not far:
            if label=='sprig':add(0,1,2);add(0,2,3)
            elif label=='forks':strip(7,[0,3,6,9],[0,3,6])
            elif label=='vines':
                if kind==5:strip(6,sorted(set(list(range(0,length//6,4))+[length//6-1])),[0,2,4,5])
                else:add(0,1,6);add(0,6,5)
            elif label=='mushrooms':
                if kind==3:
                    for a in range(0,8,2):add(8+a,8+(a+2)%8,length-1)
                else:strip(7,[0,2],[0,2,4,6])
            elif label=='ferns' and length==12:
                strip(2,[0,3,5],[0,1])
            elif label=='pebbles':
                rings(6,[0,2,4],[1])
    return np.array(indices,dtype='<u2')

def write_mesh(dst,data,idx):
    idx=idx.reshape(-1)
    assert idx.size<=45000 and idx.max()<len(data)
    dst.write(struct.pack('<II',len(data),idx.size))
    dst.write(data.tobytes())
    dst.write(idx.astype('<u2').tobytes())

def height_grid(n):
    # Rasterize the exported mesh rather than guessing the height of a root.
    with open_mesh(assets) as f:
        for _ in range(struct.unpack('<I',f.read(4))[0]):
            name,nv,ni=struct.unpack('<16sII',f.read(24))
            if name.strip(b'\0')!=b'Field0':
                f.seek(nv*16+ni*4,1);continue
            xyz=np.frombuffer(f.read(nv*16),'<f4').reshape(-1,4)[:,[0,2,1]].astype(float)
            xyz[:,:2]=(xyz[:,:2]/160+.5)*n-.5
            triangles=xyz[np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)]
            break
    grid=np.full((n,n),np.nan,dtype='f')
    for p,q,r in triangles:
        x,y,z=p
        x0,x1=math.ceil(min(x,q[0],r[0])),math.floor(max(x,q[0],r[0]))+1
        y0,y1=math.ceil(min(y,q[1],r[1])),math.floor(max(y,q[1],r[1]))+1
        if x0>=x1 or y0>=y1:continue
        b,c=q-p,r-p
        inv=1/(b[0]*c[1]-b[1]*c[0])
        dx=np.arange(x0,x1)-x;dy=np.arange(y0,y1)[:,None]-y
        u=(dx*c[1]-dy*c[0])*inv;v=(dy*b[0]-dx*b[1])*inv
        sel=(u>=-1e-7)&(v>=-1e-7)&(u+v<=1.0000001)
        grid[y0:y1,x0:x1][sel]=(z+u*b[2]+v*c[2])[sel]
    # Extend the edge for bilinear samples next to the rim.
    for _ in range(6):
        for a in [0,1]:
            for k in [-1,1]:
                grid=np.where(np.isnan(grid),np.roll(grid,k,axis=a),grid)
    return np.nan_to_num(grid).astype('<f2')

def main():
    chart=json.loads((assets/'Isles.json').read_text())
    trees=[t for t in chart['props'] if t['isle']==0 and t['n']=='Elder']
    count=9
    file=io.BytesIO()
    file.write(struct.pack('<4sIIII',b'GRV3',count,len(trees),1024,2048))
    contact=np.zeros((2048,2048),'u1')
    templates=[];rootcounts=[]
    for i in range(count):
        data,faces,parts,mask,roots=build(i)
        templates.append(mask);rootcounts.append(roots)
        if i==0:
            ref=struct.pack('<4sIII',b'ELD2',len(data),faces.size,256)+data.tobytes()+faces.tobytes()+mask.tobytes()
            if not (out/'Elder.bytes').exists() or (out/'Elder.bytes').read_bytes()!=ref:
                (out/'Elder.bytes').write_bytes(ref)
        else:write_mesh(file,data,faces)
        sizes=[len(faces)]
        for far in (False,True):
            idx=reduced(parts,far)
            unique,remap=np.unique(idx,return_inverse=True)
            write_mesh(file,data[unique],remap)
            sizes.append(len(idx))
        print('Form',i,'roots',roots,'triangles',sizes)
    assigned=[];profiles=set()
    for t in trees:
        x,z,s=t['x'],t['z'],t['s']
        rng=random.Random((round(x*1000)*73856093)^(round(z*1000)*19349663))
        U=rng.uniform
        ref=t==tree
        # Prefer a form that has not been seen nearby. World positions, not
        # runtime object-pool indices, determine all fine variation.
        nearest=[min([math.hypot(x-a,z-b) for a,b,g in assigned if g==i]+[1000]) for i in range(1,count)]
        group=0 if ref else max(range(1,count),key=lambda i:min(nearest[i-1],24)+U(0,3))
        assigned.append((x,z,group))
        girth=U(.88,1.14)
        if math.hypot(x,z)>74:girth=min(girth,(78.91-math.hypot(x,z))*1.27884/(4.32*s))
        width,depth=girth*U(.92,1.08),girth*U(.92,1.08)
        tilt=U(0,math.tau);lean=U(.36,1.41)
        wave=U(.065,.147);phase=U(.15,6.2)
        # The damp creek favours moss. Exposed ridges have drier bark.
        moisture=U(-.059,.064)+.038*max(0,1-math.hypot(x,z+13)/29)-.015*t['y']
        profile=(width,depth,lean*math.cos(tilt),lean*math.sin(tilt),phase,moisture,wave,s)
        if ref:profile=(1,1,0,0,0,0,0,0)
        profiles.add(profile)
        file.write(struct.pack('<ffI8f',x,z,group,*profile))
        c=math.cos(math.radians(t['r']));d=math.sin(math.radians(t['r']))
        lo,hi=max(0,int((x+73)*12.8)),min(2048,int((x+87)*12.8)+1)
        bottom,top=max(0,int((z+73)*12.8)),min(2048,int((z+87)*12.8)+1)
        dx=(np.arange(lo,hi)+.5)/12.8-80-x
        dz=(np.arange(bottom,top)[:,None]+.5)/12.8-80-z
        if ref:
            a,b=np.broadcast_arrays(dx,dz)
        else:
            a=(c*dx-d*dz)*tree['s']/(s*width)
            b=(d*dx+c*dz)*tree['s']/(s*depth)
            direction=np.arctan2(b,a)
            # Invert the same radial phase used by the vertex shader.
            stretch=1+wave*np.sin(3*direction+phase)
            a=a/stretch;b=b/stretch
        u=np.clip(((a*.1+.5)*256).astype(int),0,255)
        v=np.clip(((b*.1+.5)*256).astype(int),0,255)
        patch=contact[bottom:top,lo:hi]
        np.maximum(patch,templates[group][v,u],out=patch)
    assert len(profiles)==len(trees)
    file.write(height_grid(1024).tobytes())
    file.write(contact.tobytes())
    with (out/'Grove.bytes').open('wb') as dst:
        with gzip.GzipFile(filename='',mode='wb',fileobj=dst,mtime=0,compresslevel=5) as gz:gz.write(file.getbuffer())
    print('Placements',len(assigned),'unique',len(profiles),'by root count',
          {r:sum(rootcounts[i]==r for _,_,i in assigned) for r in [5,6,7]})
    print('Closest repeated form',min(math.hypot(x-a,z-b) for x,z,i in assigned for a,b,j in assigned if i==j and x!=a))
if __name__=='__main__':main()
