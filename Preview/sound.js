// The preview uses the authored island positions, before Unity's terrain expansion.
// Leave the packed recordings compressed until a listener needs them.
function createIslandAudio(ctx){
 const effects=ctx.createGain(),music=ctx.createGain(),world=ctx.createGain(),scoreBus=ctx.createGain();
 effects.connect(ctx.destination);world.connect(effects);scoreBus.connect(music);music.connect(ctx.destination);
 const levels=()=>{
  effects.gain.setTargetAtTime(Number($('worldLevel').value)/100,ctx.currentTime,.025);
  music.gain.setTargetAtTime(Number($('scoreLevel').value)/100,ctx.currentTime,.025);
 };
 effects.gain.value=Number($('worldLevel').value)/100;
 music.gain.value=Number($('scoreLevel').value)/100;
 const clips=new Map(),failed=new Set(),beds=new Map(),next=new Map(),lastTake=new Map();
 // At the bridge several animals and the water are already within earshot.
 // Let their first calls arrive separately and avoid clockwork repetition.
 for(const [key,delay] of Object.entries({Swift:1.4,Drops:2.7,Frog:4.2,Nose:6.1,Leaves:1.8}))
  next.set(key,ctx.currentTime+delay);
 const far=chart.props.filter(a=>a.isle<0&&a.n==='Field1');
 const objects=chart.props.filter(a=>['Sails','Chimes','Halo'].includes(a.n));
 const shoreSongs=['Fir','Birch','Banyan','Cherry','Redwood','Mirage'];
 const cells=new Map();
 const cell=(i,j)=>i*10000+j;
 for(const a of chart.props){
  if(!['Stone','Fern','Sedge','Elder','Laurel','Maple','Cherry'].includes(a.n))continue;
  const index=cell(Math.floor(a.x/5),Math.floor(a.z/5));
  if(!cells.has(index))cells.set(index,[]);
  cells.get(index).push(a);
 }
 async function decode(key,take=0){
  if(failed.has(key))return null;
  try{
   const packed=atob(clipBank[key][take]),bytes=new Uint8Array(packed.length);
   for(let i=0;i<bytes.length;i++)bytes[i]=packed.charCodeAt(i);
   return await ctx.decodeAudioData(bytes.buffer);
  }catch(e){failed.add(key);console.warn('无法解码音频',key,e);return null}
 }
 function small(key,take=0){
  const id=key+take;
  if(!clips.has(id))clips.set(id,decode(key,take));
  return clips.get(id);
 }
 function start(buffer,bus,loop,gain,rate=1,pan=null){
  const source=ctx.createBufferSource(),level=ctx.createGain();
  source.buffer=buffer;source.loop=loop;source.playbackRate.value=rate;
  level.gain.value=gain;
  let stereo;
  if(pan!==null){
   stereo=ctx.createStereoPanner();stereo.pan.value=pan;
   source.connect(stereo).connect(level);
  }else source.connect(level);
  level.connect(bus);source.start();
  source.onended=()=>{source.disconnect();stereo?.disconnect();level.disconnect()};
  return {source,gain:level.gain,pan:stereo?.pan};
 }
 const distance=q=>hypot(q[0]-x,q[1]-y,q[2]-z);
 const pan=q=>clamp(((q[0]-x)*r[0]+(q[2]-z)*r[2])/max(4,distance(q)),-.9,.9);
 const range=(q,radius)=>clamp((radius-distance(q))/(radius-2),0,1);
 let count=0;
 function emit(key,volume,gap,point=null,radius=15,rate=1){
  const now=ctx.currentTime;
  if(menu||quiet||ctx.state!=='running'||count>=10||(next.get(key)||0)>now)return;
  if(point)volume*=range(point,radius);
  if(volume<.004)return;
  next.set(key,now+gap*(gap>3?.83+.39*Math.random():1));
  const n=clipBank[key].length;
  let pick=Math.floor(Math.random()*n);
  if(pick===lastTake.get(key)&&n>1)pick=(pick+1)%n;
  lastTake.set(key,pick);count++;
  small(key,pick).then(buffer=>{
   if(!buffer||menu||quiet||ctx.currentTime-now>.65){count--;return}
   const v=start(buffer,world,false,volume*(.88+.12*Math.random()),
       rate*(.95+.1*Math.random()),point?pan(point):null);
   v.source.addEventListener('ended',()=>count--,{once:true});
  });
 }
 function bed(key,volume,point=null,rate=1){
  if(!beds.has(key)){
   if(volume<=.0001||failed.has(key))return;
   beds.set(key,null);
   small(key).then(buffer=>{
    if(buffer)beds.set(key,start(buffer,world,true,0,rate,point?pan(point):null));
   });
   return;
  }
  const v=beds.get(key);
  if(!v)return;
  if(!volume&&v.gain.value<.0001){v.source.stop();beds.delete(key);return}
  v.gain.setTargetAtTime(volume,ctx.currentTime,.21);
  v.source.playbackRate.setTargetAtTime(rate,ctx.currentTime,.19);
  if(v.pan&&point)v.pan.setTargetAtTime(pan(point),ctx.currentTime,.08);
 }
 // Schedule both halves of the transition on the audio clock. A slow
 // WebGL frame must never stretch a fade or hold a silent source open.
 const fadeIn=Float32Array.from({length:129},(_,i)=>sin(i*PI/256));
 const fadeOut=fadeIn.slice().reverse();
 let candidate='',since=0,pending=false,current=null,until=0;
 function score(key){
  const now=ctx.currentTime;
  scoreBus.gain.setTargetAtTime(.39*(menu?.59:rest?.81:1),now,.18);
  if(key!==candidate){candidate=key;since=now}
  if(pending||key===current?.key||now<until||failed.has(key)||current&&now-since<.72)return;
  pending=true;
  decode(key).then(buffer=>{
   pending=false;
   if(!buffer||candidate!==key)return;
   const when=ctx.currentTime+.015,length=current?2.63:1.16;
   const incoming=start(buffer,scoreBus,true,0);
   incoming.gain.setValueCurveAtTime(fadeIn,when,length);
   if(current){
    current.gain.setValueCurveAtTime(fadeOut,when,length);
    current.source.stop(when+length+.005);
   }
   current={key,...incoming};
   until=when+length+.01;
  });
 }
 let foot=null,path=0,leafTime=1.8,scenery=0,tree=null,brush=null,stone=false;
 function nearby(){
  tree=brush=null;stone=false;
  const i=Math.floor(x/5),j=Math.floor(z/5);
  let shortest=14,contact=1;
  for(let a=i-2;a<=i+2;a++)for(let b=j-2;b<=j+2;b++){
   const patch=cells.get(cell(a,b));if(!patch)continue;
   for(const o of patch){
    if(o.isle>=0&&o.isle!==resident)continue;
    const d=hypot(o.x-x,o.z-z);
    if(o.n==='Stone'){if(d<.68*o.s+.19&&abs(y-o.y)<.9)stone=true;continue}
    if(o.n==='Fern'||o.n==='Sedge'){
     if(abs(y-o.y)<.9*o.h+.24&&d<contact){contact=d;brush=[o.x,o.y,o.z]}
    }else{
     const crown=[o.x,o.y+4.5*o.h,o.z],dist=distance(crown);
     if(dist<shortest){shortest=dist;tree=crown}
    }
   }
  }
 }
 function motion(wet,speed,dt){
  if(foot){
   const d=hypot(x-foot.x,y-foot.y,z-foot.z);
   if(rest!==foot.rest)emit('Cloth',.15,.22);
   if(wet!==foot.wet)emit(wet?'Splash':'Ripple',.29,.24);
   if(wet!==foot.wet||d>4)path=0;else path+=d;
   if(!onGround&&!wet){
    if(Math.floor(t*1.5)!==Math.floor((t-dt)*1.5))emit('Wings',.095,.41,null,12,1.15);
   }else if(!rest&&(path>1.66||!foot.ground)){
    const wood=isle===0&&abs(x)<=6.74&&abs(z+13)<1.29+.014*x*x;
    const key=wet?'Ripple':wood?'Bark':stone?'Rock':isle===1||isle===3?'Litter':'Grass';
    emit(key,foot.ground?.143:.231,.114);
    path=0;
   }
   if(brush&&speed>1&&!wet)emit('Leaves',.135,.42,brush,10);
  }
  foot={x,y,z,rest,wet,ground:onGround};
 }
 function step(dt){
  if(quiet||ctx.state!=='running')return;
  const speed=hypot(vx,vz),altitude=y-floor(x,z)[0];
  const land=isle>=0&&altitude<16;
  const rim=land?-1:far.findIndex(a=>y>a.y-2&&y<a.y+16&&hypot(x-a.x,z-a.z)<a.s*chart.islands[1].s);
  score(land?shoreSongs[isle]:rim>=0?'Rim'+rim:'Drift');
  world.gain.setTargetAtTime(menu?.26:rest?.67:1,ctx.currentTime,.24);
  scenery-=dt;
  if(scenery<=0){scenery=.095;nearby()}
  const breeze=clamp((speed+abs(vy))/23,0,1);
  const radius=hypot(x/7.55,(z+13)/9.2),scale=max(1,radius);
  const water=[x/scale,-.665,(z+13)/scale-13];
  const falls=[6.54,.23,-11.8];
  const wet=isle===0&&y<-.56&&radius<1.08;
  bed('Thermal',(land?.048:.13)+.24*breeze,null,.88+.23*breeze);
  bed('Boughs',land?.16:tree?.119:0);
  bed('Crickets',land||rim>=0?.045+.046*(.5-.5*cos(t*.021)):0);
  bed('Lapping',.193*range(water,24),water);
  bed('Cascade',.215*range(falls,37),falls);
  if(menu)return;
  motion(wet,speed,dt);
  if(tree&&(leafTime-=dt)<=0){emit('Leaves',.106,1,tree,18,.86);leafTime=4+Math.random()*6}
  if(distance(water)<5)emit('Drops',.085,5.4,water,13);
  for(const o of objects){
   const sails=o.n==='Sails';
   const at=[o.x,o.y+(sails?0:2*o.h),o.z];
   if(distance(at)<21)emit(sails?'Axle':o.n==='Chimes'?'Chimes':'String',.144,sails?6.9:8.4,at,22,sails?.8:1);
  }
 }
 function animal(name,at){
  if(name==='Swift'){
   emit('Swift',.18,6.9,at,35);
   emit('Flap',.131,1.58,at,13);
  }else if(name==='MossFrog')emit('Frog',.114,8.2,at,14);
  else if(name==='Bramble')emit('Nose',.089,10.3,at,7);
  else if(name==='DewSnail')emit('Leaves',.034,6.2,at,4,.71);
 }
 function reset(){foot=null;path=scenery=0}
 return {step,animal,levels,effects,reset};
}
