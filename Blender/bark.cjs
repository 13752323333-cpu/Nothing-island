// Run node Blender/bark.cjs. A single, periodic 2.4 m bark relief supplies all PBR maps.
// X and Y wrap during synthesis and differentiation. No photos or image inputs.
const fs=require('node:fs'), zlib=require('node:zlib'), path=require('node:path')
const dir=path.join(__dirname,'../Assets/Resources/OldElder')
fs.mkdirSync(dir,{recursive:true})
const N=1024, M=N*N, {abs,sin,cos,exp,pow,floor,min,max,hypot,PI}=Math
const clamp=x=>max(0,min(1,x)), mix=(a,b,k)=>a+(b-a)*k
function smooth(a,b,x){let t=clamp((x-a)/(b-a));return t*t*(3-2*t)}
function hash(i,j,k){
  let h=Math.imul(16777619,i)+Math.imul(j,1836311903)+Math.imul(k,93563)|0
  h=Math.imul(h^(h>>>16),0x7feb352d)
  h=Math.imul(h^(h>>>15),0x846ca68b)
  return ((h^(h>>>16))>>>0)/4294967296
}
const mod=(a,n)=>(a%n+n)%n
function noise(x,y,n,m,s=1){
  x*=n;y*=m
  let a=floor(x),b=floor(y),p=smooth(0,1,x-a),q=smooth(0,1,y-b)
  a=mod(a,n);b=mod(b,m)
  let c=(a+1)%n,d=(b+1)%m
  return mix(mix(hash(a,b,s),hash(c,b,s),p),mix(hash(a,d,s),hash(c,d,s),p),q)-.5
}
// Distance to the second nearest cell boundary of an elongated bark plate.
function fissure(x,y,w,h,s) {
  x*=w;y*=h
  let best=1e6,next=best,key=0
  for(let j=floor(y)-1;j<=floor(y)+1;j++)for(let i=floor(x)-1;i<=floor(x)+1;i++){
    let a=mod(i,w),b=mod(j,h)
    let u=hash(a,b,s),v=hash(a,b,s+109)
    let dx=x-i-.12-.76*u,dy=y-j-.12-.76*v
    let val=dx*dx+dy*dy
    if(val<best){next=best;best=val;key=u}
    else if(val<next)next=val
  }
  return [Math.sqrt(next)-Math.sqrt(best),key]
}
const H=new Float32Array(M), base=Buffer.alloc(3*M), normal=Buffer.alloc(3*M), orm=Buffer.alloc(3*M)
const knots=[[.31,.29,.042,.076],[.74,.82,.03,.044],[.95,.47,.019,.039]]
function put(buf,p,a,b,c){
  buf[p*3]=Math.round(clamp(a)*255)
  buf[p*3+1]=Math.round(clamp(b)*255)
  buf[p*3+2]=Math.round(clamp(c)*255)
}
const delta=x=>x-floor(x+.5)
for(let j=0;j<N;j++)for(let i=0;i<N;i++){
  let p=j*N+i,x=(i+.5)/N,y=(j+.5)/N
  let grain=noise(x,y,298,112,16),fleck=noise(x,y,626,591,12)
  let X=x+.059*noise(x,y,6,3)+.019*noise(x,y,17,7)+.0072*noise(x,y,61,22)+.0026*grain
  let Y=y+.013*noise(x,y,9,7,22)+.0025*grain
  let knot=0,rings=0,lip=0
  for(let [u,v,w,h] of knots){
    let a=delta(x-u)/w,b=delta(y-v)/h
    if(abs(a)>3.6 || abs(b)>4.5)continue
    a+=.13*b+.078*sin(b*3)
    let r=hypot(a,b)+.057*noise(x,y,44,31)+.024*grain
    let k=1-smooth(.18,1.53,r)
    X-=w*1.24*a*exp(-.88*a*a-.49*b*b)
    knot+=k
    rings+=k*(.61*sin(26*r+.23*sin(b*11))+.29*sin(49*r)-.75*exp(-12*r*r))
    lip+=exp(-125*(r-.86)**2)-.98*exp(-123*(r-.68)**2)
  }
  let [g,c]=fissure(X,Y,14,3,19),[m,d]=fissure(X+.003*grain,Y,33,6,13)
  let fracture=(1-smooth(.008,.117,g))*smooth(-.33,.092,noise(x,y,17,9,8)+.18)*(1-knot)
  let thread=(1-smooth(0,.119,m))*smooth(-.33,.16,noise(x,y,32,13,4))*(1-knot)
  let crevice=(1-smooth(.015,.44,g))*(1-knot)
  let fibre=noise(X,Y,97,9,3)+.48*noise(X,Y,211,21,18)+.24*grain
  let streak=noise(X,Y,22,4,36)+.29*noise(x,y,56,48,31)
  let shade=.075*noise(x,y,5,4,7)+.072*(c-.5)+.044*(d-.5)+.071*fibre+.069*streak
  H[p]=.0035*fibre+.0022*streak+.0032*(c-.5)-.0048*fracture-.0021*thread-.0042*crevice+
       .00062*fleck+.00098*grain+.0022*rings+.0032*lip
  let l=shade+.02*fleck+.018*grain-.094*fracture-.038*thread-.043*crevice+.044*rings+.055*lip
  put(base,p,.369+l,.295+.91*l,.248+.78*l)
  let rough=.793-.11*fibre+.036*grain+.066*fracture+.054*crevice
  let ao=1-.44*fracture-.21*thread-.089*crevice-.078*max(0,-rings)
  let moss=.5+.46*noise(x,y,6,6,52)+.31*noise(x,y,13,13,63)+.26*noise(x,y,30,30,92)
     +.21*noise(x,y,77,77,2)+.19*noise(x,y,164,164,21)+.16*fleck
  put(orm,p,ao,rough,moss)
}
for(let y=0;y<N;y++)for(let x=0;x<N;x++){
  let p=y*N+x
  let dx=(H[y*N+mod(x-1,N)]-H[y*N+mod(x+1,N)])*N/4.8
  let dy=(H[mod(y-1,N)*N+x]-H[mod(y+1,N)*N+x])*N/4.8
  let r=.5/hypot(dx,dy,1)
  put(normal,p,.5+dx*r,.5+dy*r,.5+r)
}
function int(n){let b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(id,data){
  let body=Buffer.concat([Buffer.from(id),data])
  return Buffer.concat([int(data.length),body,int(zlib.crc32(body))])
}
function exportMap(name,b){
  let row=3*N,bytes=Buffer.alloc(M*3+N)
  for(let i=0;i<N;i++)b.copy(bytes,(N-1-i)*(row+1)+1,i*row,i*row+row)
  const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([int(N),int(N),Buffer.from([8,2,0,0,0])])),
    chunk('IDAT',zlib.deflateSync(bytes)),chunk('IEND',Buffer.alloc(0))])
  fs.writeFileSync(path.join(dir,name+'.png'),png)
}
exportMap('BarkColor',base)
exportMap('BarkNormal',normal)
exportMap('BarkMask',orm)

// Seamless brush dabs for the larger leaf clusters: height, value, accents.
const canopy=Buffer.alloc(M*3)
for(let y=0;y<N;y++)for(let x=0;x<N;x++){
  let px=x/N,py=y/N
  let mass=noise(px,py,8,8,97)*.64+noise(px,py,16,16,58)*.35
  put(canopy,y*N+x,.28+.4*mass,.22+.4*mass,0)
}
for(let n=0;n<165;n++){
  let centerX=hash(n,71,6),centerY=hash(n,24,68)
  let baseAngle=hash(n,10,93)*2*PI
  let value=hash(n,51,88)
  for(let j=0;j<11;j++){
    let angle=baseAngle+j*2.40+.56*hash(n,j,64)
    let width=9+10*hash(n,j,11),length=width*(1.68+.72*hash(n,j,42))
    let dx=cos(angle),dy=sin(angle)
    let x0=floor(centerX*N+dx*(21+54*hash(n,j,9)))
    let y0=floor(centerY*N+dy*(22+42*hash(n,j,10)))
    let reach=Math.ceil(length+3)
    for(let y=-reach;y<=reach;y++)for(let x=-reach;x<=reach;x++){
      let l=(x*dx+y*dy)/length
      if(abs(l)>1)continue
      let b=(y*dx-x*dy)/width+.28*l*l
      let edge=(1-l*l)*(.91-.31*l)-abs(b)
      if(edge<=0)continue
      let p=(mod(y0+y,N)*N+mod(x0+x,N))*3
      let tip=(l+1)*.5
      let alpha=smooth(0,.13,edge)
      let vein=exp(-b*b*100)*.12
      let light=.22+.40*value+.16*tip+.12*(b>.0)+vein
      canopy[p]=mix(canopy[p],255*clamp(light),alpha)
      canopy[p+1]=mix(canopy[p+1],255*(.22+.4*value+.27*tip),alpha)
      canopy[p+2]=mix(canopy[p+2],255*clamp(.57*tip+.4*value),alpha)
    }
  }
}
exportMap('Canopy',canopy)
