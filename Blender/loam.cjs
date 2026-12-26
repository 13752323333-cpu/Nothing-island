// node Blender/loam.cjs  (Node 22.2 or later)
// Periodic, linear data for 2.35 metres of woodland loam. RG = tangent
// normal, B = cavity and grain, A = exposed mineral. No source images.
const fs = require('node:fs'), path = require('node:path'), zlib = require('node:zlib')
const N=1024, size=N*N, wrap=N-1
const {hypot,min,max,cos,sin,sqrt,floor}=Math
let seed=61907
function random(){
  seed=(Math.imul(seed,1664525)+1013904223)>>>0
  return seed/4294967296
}
const clamp=x=>max(0,min(1,x)), mix=(a,b,t)=>a+t*(b-a), ease=t=>t*t*(3-2*t)
const cell=(x,y)=>(x&wrap)+(y&wrap)*N
const base=new Float32Array(size), height=base.slice(), stone=base.slice(), hue=base.slice()
for(const [n,strength] of [[5,1],[13,.82],[32,.52],[64,.34],[128,.26],[256,.16],[512,.108],[1024,.076]]){
  const grid=Float32Array.from({length:n*n},()=>random()-.5)
  for(let y=0;y<N;y++)for(let x=0;x<N;x++){
    let u=n*x/N,v=n*y/N,a=floor(u),b=floor(v)
    let t=ease(u-a),w=ease(v-b)
    const next=(a+1)%n,row=b*n,last=(b+1)%n*n
    const value=mix(mix(grid[row+a],grid[row+next],t),mix(grid[last+a],grid[last+next],t),w)
    base[cell(x,y)]+=strength*value
  }
}
for(let i=0;i<size;i++){
  height[i]=base[i]*3.1+(random()-.5)*.23
  hue[i]=.49+base[i]*.27+(random()-.5)*.18
}
// Subangular grains sit in little darker sockets. Pieces of dried stems use
// the same height field so they can catch the low raking light.
for(let k=0;k<9400;k++){
  const x0=floor(random()*N),y0=floor(random()*N)
  const needle=k<840
  if(!needle && base[cell(x0,y0)]<-.05 && random()<.73)continue
  const length=needle?6+random()*22:1+random()**6*9
  const width=needle?.52+random()*.81:length*(.38+.61*random())
  const a=random()*Math.PI*2,c=cos(a),s=sin(a),r=Math.ceil(length*1.4)
  const pigment=random(),slope=(random()-.5)*.63
  for(let y=-r;y<=r;y++)for(let x=-r;x<=r;x++){
    const u=(x*c+y*s)/length,v=(y*c-x*s)/width+slope*u*u,p=cell(x+x0,y+y0)
    const d=needle?hypot(u,v):sqrt(.38*(u*u+v*v)+.62*max(u*u,v*v,(.71*u-.72*v)**2))+.16*(base[p]-base[cell(x0,y0)])
    if(d>1.26)continue
    const interior=ease(clamp((1-d)*4)),rim=max(0,1-Math.abs(1-d)*4)
    const elevation=needle?.38:width*.29
    height[p]+=elevation*(interior*(.47+.56*(1-d)+slope*u)-rim*.06)
    hue[p]=mix(hue[p],.34+.46*pigment+.12*base[p],interior)-.11*rim
    stone[p]=max(stone[p],interior*(needle?.35:.46+.54*pigment))
  }
}
const row=N*4+1,bytes=Buffer.alloc(N*row)
for(let y=0;y<N;y++)for(let x=0;x<N;x++){
  const p=cell(x,y),o=(N-1-y)*row+x*4+1
  const a=height[cell(x-1,y)],b=height[cell(x+1,y)],c=height[cell(x,y-1)],d=height[cell(x,y+1)]
  const u=(a-b)*.64,v=(c-d)*.64,scale=.5/hypot(u,v,1)
  bytes[o]=Math.round((.5+u*scale)*255)
  bytes[o+1]=Math.round((.5+v*scale)*255)
  bytes[o+2]=Math.round(255*clamp(hue[p]+.39*(height[p]-(a+b+c+d)*.25)))
  bytes[o+3]=Math.round(stone[p]*255)
}
function int(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(id,data){
  const body=Buffer.concat([Buffer.from(id),data])
  return Buffer.concat([int(data.length),body,int(zlib.crc32(body))])
}
const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
  chunk('IHDR',Buffer.concat([int(N),int(N),Buffer.from([8,6,0,0,0])])),
  chunk('IDAT',zlib.deflateSync(bytes)),chunk('IEND',Buffer.alloc(0))])
fs.writeFileSync(path.join(__dirname,'../Assets/Resources/Loam.png'),png)
