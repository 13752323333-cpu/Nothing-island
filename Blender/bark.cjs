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

// One repeating canopy and four isolated boughs. Linear R = pigment and
// occlusion, G = folded surface + veins, B = blade coverage for both passes.
// The two maps share the same curved venation, tooth and tip construction.
const canopy=Buffer.alloc(M*3),sprigs=Buffer.alloc(M*3)
function dab(dst,x,y,v,g,a){
  let i=(mod(y,N)*N+mod(x,N))*3
  dst[i]=mix(dst[i],255*clamp(v),a)
  dst[i+1]=mix(dst[i+1],255*clamp(g),a)
  dst[i+2]=mix(dst[i+2],255,a)
}
function stem(dst,x,y,X,Y,w){
  let dx=X-x,dy=Y-y,d=hypot(dx,dy)
  for(let t=0;t<=d;t+=.6){
    let px=x+dx*t/d,py=y+dy*t/d,r=w*(1-.62*t/d)
    for(let j=floor(py-r);j<=py+r+1;j++)for(let i=floor(px-r);i<=px+r+1;i++)
      dab(dst,i,j,.29,.24,clamp(r+.55-hypot(i-px,j-py)))
  }
}
function blade(dst,x,y,angle,l,w,seed,light){
  const dx=cos(angle),dy=sin(angle),bend=2*hash(seed,47,9)-1
  const reach=1.48*w+2,X=x+dx*l,Y=y+dy*l
  const roll=.28*(hash(seed,13,72)-.5),veins=5+floor(hash(seed,3,6)*3)
  for(let j=floor(min(y,Y)-reach);j<=max(y,Y)+reach;j++){
    for(let i=floor(min(x,X)-reach);i<=max(x,X)+reach;i++){
      let t=((i-x)*dx+(j-y)*dy)/l
      if(t<=0||t>=1)continue
      let side=((j-y)*dx-(i-x)*dy)/w-.42*bend*sin(PI*t)
      let form=pow(sin(PI*pow(t,.82)),.78)*(1.08-.25*t)
      let cut=.024*sin(t*113+.6*side)+.018*sin(t*41+seed)
      let distance=(form+cut-abs(side))*w
      if(distance<-.6)continue
      let b=abs(side)/max(.025,form),s=side<0?-1:1
      let rib=exp(-abs(side)*w*1.21)*(1-.68*t)
      let v=(t-.12*abs(side)-.062*side*side)*veins+.12*s
      let net=exp(-abs(v-Math.round(v))*l/veins*1.55)*(1-clamp(b))*(1-t*.42)
      let wrinkle=.038*cos(v*PI*2)+.018*sin(t*104+side*7)
      let rim=exp(-max(0,distance)*.96)
      let shade=.28+light*.39+.23*t+.13*(1-b)+s*roll+wrinkle+.18*rib+.1*net+.14*rim
      let relief=.44+.14*s+.076*sin(t*5+seed)+.24*rib+.18*net+wrinkle+.13*rim
      dab(dst,i,j,shade,relief,smooth(-.52,.58,distance))
    }
  }
}
function spray(dst,x,y,angle,len,n,size,key,tone){
  let dx=cos(angle),dy=sin(angle)
  stem(dst,x,y,x+dx*len,y+dy*len,.028*len)
  for(let k=0;k<=n;k++){
    let t=.14+.86*k/n,seed=key*541+k
    let a=angle+(k===n?0:((k%2)*2-1)*(.81+.54*hash(seed,1,36)-.35*t))
    let l=size*(.76+.28*hash(seed,77,11))*(1-.18*t)
    let w=l*(.196+.079*hash(seed,7,39))
    blade(dst,x+dx*len*t,y+dy*len*t,a,l,w,seed,tone+.31*hash(seed,2,38)+.17*t)
  }
}
for(let n=0;n<238;n++){
  let x=N*hash(n,23,9),y=N*hash(n,2,19),a=2*PI*hash(n,93,88)
  spray(canopy,x,y,a,84+hash(n,3,6)*51,8,53+hash(n,45,67)*21,n,.38*hash(n,7,8)-.13)
}
for(let k=0;k<4;k++){
  let x=256+(k%2)*512,y=488+floor(k/2)*512
  let a=-PI/2+.28*(hash(k,72,8)-.5)
  stem(sprigs,x,y,x+cos(a)*359,y+sin(a)*359,5.7)
  for(let j=0;j<7;j++){
    let s=j%2?1:-1,t=.13+j*.124
    let dir=a+s*(1.20-.45*t+.25*(hash(k,j,7)-.5))
    spray(sprigs,x+cos(a)*359*t,y+sin(a)*359*t,dir,146-56*t,7,78-15*t,10*k+j,.07+.28*t)
  }
  spray(sprigs,x+cos(a)*303,y+sin(a)*303,a,108,6,61,10*k+9,.36)
}
exportMap('Canopy',canopy)
exportMap('Sprigs',sprigs)

// Forest floor. R is humus/grit relief, G is the leaf/pebble mask,
// B mixes oxidised leaf litter with the cooler mineral flecks.
const floorMap=Buffer.alloc(3*M)
for(let y=0;y<N;y++)for(let x=0;x<N;x++){
  let u=x/N,v=y/N
  let h=.48+.29*noise(u,v,13,13,49)+.27*noise(u,v,43,43,48)
      +.39*noise(u,v,122,122,47)+.29*noise(u,v,271,271,11)+.28*(hash(x,y,90)-.5)
  put(floorMap,y*N+x,h,0,0)
}
for(let n=0;n<3400;n++){
  let leaf=n%15===0, twig=n%9===1
  let angle=hash(n,1,65)*PI*2,dx=cos(angle),dy=sin(angle)
  let l=leaf?8+hash(n,74,27)*13:twig?7+13*hash(n,23,23):1+hash(n,71,73)**3*6
  let w=l*(leaf?.38:twig?.075:.47+.39*hash(n,50,39))
  let cx=floor(hash(n,7,41)*N),cy=floor(hash(n,29,8)*N)
  let shade=hash(n,23,8),r=Math.ceil(l)+3
  for(let y=-r;y<=r;y++)for(let x=-r;x<=r;x++){
    let p=(mod(y+cy,N)*N+mod(x+cx,N))*3
    let a=(x*dx+y*dy)/l,b=(y*dx-x*dy)/w+(leaf?.32*a*a:0)
    let f=leaf?abs(a)**1.38+abs(b)**1.24:a*a+b*b
    if(f>1.45)continue
    if(f>1){floorMap[p]*=.76+.24*smooth(1,1.45,f);continue}
    let light=leaf?.50+.12*(b>0)+.17*exp(-b*b*160)+.10*a:.44+.23*(.81-f)+.16*b
    floorMap[p]=255*clamp(light+.33*(shade-.53)+.24*(hash(x,y,92)-.5))
    floorMap[p+1]=floor(235*smooth(1,.73,f))
    floorMap[p+2]=leaf?245:twig?162:25
  }
}
exportMap('Litter',floorMap)
