"""Build a local offline viewer from two VillagerTurnarounds.Capture directories.

    python Blender/villager_faces.py Build/Before Build/Villagers

Optionally pass --reference path/to/turnaround.png to include the original
832 x 1248 design sheet for private review. Keep that HTML local to Build.
"""
import argparse
import base64
import json
import struct
from pathlib import Path


def png(path, size):
    data = path.read_bytes()
    if data[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(">II", data[16:24]) != size:
        raise ValueError(f"Expected a {size[0]} x {size[1]} PNG at {path}")
    return "data:image/png;base64," + base64.b64encode(data).decode("ascii")


def views(folder):
    return [[png(folder / f"{i:02d}-portrait{j}.png", (768, 1024))
             for j in range(3)] for i in range(1, 8)]


PAGE = """<!doctype html>
<html lang="zh-CN">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none';img-src data:;style-src 'unsafe-inline';script-src 'unsafe-inline'">
<title>空灵岛 · 面部叠图</title>
<style>
:root{color-scheme:dark;--gold:#f5dbab;--muted:#bed0cf;--line:#c7d5cd36;--ink:#1b2a30}
*{box-sizing:border-box}body{margin:0;color:var(--gold);font:15px/1.5 "Microsoft YaHei UI",sans-serif;
background:radial-gradient(ellipse at 30% 40%,#33484f,#17252c 78%);min-height:100vh}
main{width:min(94vw,1130px);margin:auto;display:grid;gap:clamp(20px,4vw,64px);grid-template-columns:minmax(0,1.13fr) minmax(358px,1fr);
align-items:center;min-height:100svh;padding:30px 0}
h1,h2{font-family:SimSun,"Songti SC",serif;margin:0}h1{font-size:clamp(23px,2.4vw,32px);letter-spacing:.1em}
h2{display:inline-block;font-size:35px;letter-spacing:.07em}small{font-size:15px;color:var(--muted);letter-spacing:.12em}
header{display:flex;align-items:center;gap:19px}header:after{content:"";height:1px;background:#f5dbab77;flex:1}
button,input{font:inherit;cursor:pointer}button{color:var(--muted);background:none;border:1px solid transparent;padding:9px 13px;border-radius:4px}
button:hover{color:white;background:#e7e1cf0a}button:focus-visible,input:focus-visible{outline:2px solid var(--gold);outline-offset:3px}
button[aria-pressed=true]{background:#f5dbab17;color:var(--gold);border-color:#e9d09785}
#stage{--back:radial-gradient(#627675,#23363e 73%);isolation:isolate;position:relative;
width:min(100%,65svh);aspect-ratio:3/4;overflow:hidden;margin:auto;box-shadow:0 22px 67px #0003;border:1px solid #dcc59361;
cursor:ew-resize;touch-action:pan-y;user-select:none}
.layer{position:absolute;inset:0;background:var(--back);overflow:hidden;pointer-events:none}
.layer img{position:absolute;width:100%;display:block}
#seam{position:absolute;inset-block:0;border-left:1px solid var(--gold);pointer-events:none;box-shadow:1px 0 5px #13202599}
#seam:after{content:"‹ ›";position:absolute;white-space:nowrap;bottom:7%;left:-19px;
font:bold 21px/36px Georgia;text-align:center;background:#1c303ce0;border:1px solid var(--gold);border-radius:50%;width:36px;height:36px}
#cast{margin:30px 0;display:grid;grid-template-columns:repeat(7,1fr);gap:4px}
#cast button{padding:3px 1px 7px;min-width:0;font-size:clamp(12px,1.15vw,15px);white-space:nowrap}
#cast img{display:block;max-width:100%;aspect-ratio:3/4;margin:0 auto 6px}
.info{display:flex;align-items:baseline;gap:14px;margin-bottom:14px}
#number{font:23px Georgia;color:#f5dbaba6}
.controls{display:flex;flex-wrap:wrap;justify-content:space-between;gap:10px;margin-top:19px}
.group{display:flex;gap:4px;background:#0519223b;padding:3px;border-radius:5px}
.compare{border-top:1px solid var(--line);margin-top:25px;padding-top:16px;display:flex;align-items:center;gap:13px}
.compare button{padding:6px 0;font-size:14px;color:var(--gold)}
input{flex:1;min-width:0;height:22px;accent-color:#edcc94}
#hint{font-size:13px;margin:8px 0 0;color:var(--muted);min-height:20px}
@media(max-width:790px){
main{display:flex;flex-direction:column;justify-content:center;gap:15px;width:94vw;padding:15px 0 25px}
section{width:min(100%,510px);display:flex;flex-direction:column}header{display:none}
#stage{width:min(96%,44svh,max(215px,75svh - 275px))}#cast{order:4;margin:17px 0 0}#cast img{max-height:66px;width:auto}
h2{font-size:24px}.info{margin:0}.controls,.compare{margin-top:9px}.compare{padding-top:6px}
button{font-size:14px;padding:6px 10px}#hint{margin-top:3px}}
@media(max-width:382px){.group{gap:2px}button{padding:5px 7px}#cast{gap:1px}#cast button{font-size:12px}}
</style>
<main>
<div id="stage">
    <div class="layer"><img id="base" alt="精修前"></div>
    <div class="layer" id="top"><img id="after" alt="精修后"></div>
    <div id="seam"></div>
</div>
<section>
<header><h1>空灵岛 · 面部叠图</h1></header>
<nav id="cast" aria-label="村民"></nav>
<div class="info" aria-live="polite"><span id="number"></span><h2 id="name"></h2><small id="job"></small></div>
<div class="controls">
    <div class="group" role="group" id="angle" aria-label="角度"></div>
    <div class="group" role="group" id="mode" aria-label="比较方式"></div>
</div>
<div class="controls">
    <div class="group" role="group" id="origin" aria-label="对照图"></div>
    <button id="half">居中</button>
</div>
<div class="compare">
    <button id="beforeBtn">精修前</button>
    <input type="range" min="0" max="100" value="50" id="slider" aria-label="面部对比">
    <button id="afterBtn">精修后</button>
</div>
<p id="hint"></p>
</section>
</main>
<script>
const [before,after,ref]=__DATA__;
const people=['苔青','沈简','陶伯','阿棠','洪九','陆婆婆','闻榫'];
const jobs=['守苔人','装帧师','老船夫','花匠','铸铃匠','观星人','木匠'];
const $=id=>document.getElementById(id);
const state={cast:0,angle:0,mode:0,origin:0};
const buttons={};
function group(id,labels){
    buttons[id]=labels.map((name,k)=>{
        const el=document.createElement('button');
        if(id==='cast'){
            const icon=new Image();
            icon.alt='';
            icon.src=after[k][0];
            el.append(icon);
        }
        el.append(name);
        el.onclick=()=>{
            state[id]=k;
            if(id==='origin'&&k){state.angle=0;state.mode=1;}
            if(id==='origin'&&(+ $('slider').value===0||+ $('slider').value===100))split(50);
            if(id==='angle'&&k)state.origin=0;
            display();
        };
        $(id).append(el);
        return el;
    });
}
group('cast',people);
group('angle',['正面','斜侧','侧面']);
group('mode',['分屏','叠图']);
group('origin',ref?['前后对比','对原图']:['前后对比']);
if(!ref)$('origin').style.display='none';
function split(value){
    const p=Math.min(100,Math.max(0,Math.round(value)));
    $('slider').value=p;
    $('top').style.clipPath=state.mode?'none':'inset(0 0 0 '+p+'%)';
    $('top').style.opacity=state.mode?1-p/100:1;
    $('seam').style.left=p+'%';
    $('seam').hidden=state.mode||p===0||p===100;
    const label=state.origin?'原图':'精修前';
    $('slider').setAttribute('aria-valuetext',label+' '+p+'%');
    $('hint').textContent=(state.origin?'原图按双眼近似对齐 · ':'拖动面部 · ')+label+' '+p+'%';
}
function display(){
    const {cast:i,angle:a,origin:r}=state;
    for(const [id,list] of Object.entries(buttons))
        list.forEach((el,j)=>el.setAttribute('aria-pressed',String(j===state[id])));
    $('number').textContent='0'+(i+1);
    $('job').textContent=jobs[i];
    $('name').textContent=people[i];
    $('after').src=after[i][a];
    $('base').src=r?ref:before[i][a];
    $('base').alt=$('beforeBtn').textContent=r?'原图':'精修前';
    $('base').removeAttribute('style');
    if(r){
        // Original front-view eye centres. The Unity camera looks at a
        // point 0.042 above the eyes, with an orthographic height of 0.868.
        const [x,y,scale]=[[119.8,186.6,34],[119.8,340.4,31],[119.9,501.2,32],
            [119.9,661.0,48],[119.9,802.4,33],[119.6,961.6,40],[119.7,1115.8,33]][i];
        Object.assign($('base').style,{left:'50%',top:(50+4.2/.868)+'%',
            width:(83200/(.651*scale))+'%',transform:'translate('+(-100*x/832)+'%,'+(-100*y/1248)+'%)'});
    }
    split($('slider').value);
}
function drag(e){
    const box=$('stage').getBoundingClientRect();
    split(100*(e.clientX-box.left)/box.width);
}
$('stage').onpointerdown=e=>{
    if(!e.isPrimary||e.button!==0)return;
    $('stage').setPointerCapture(e.pointerId);
    drag(e);
};
$('stage').onpointermove=e=>{if($('stage').hasPointerCapture(e.pointerId))drag(e);};
$('slider').oninput=e=>split(e.target.value);
$('beforeBtn').onclick=()=>split(100);
$('afterBtn').onclick=()=>split(0);
$('half').onclick=()=>split(50);
document.onkeydown=e=>{if(!e.altKey&&!e.ctrlKey&&!e.metaKey&&/^[1-7]$/.test(e.key))buttons.cast[+e.key-1].click();};
display();
</script>
</html>"""


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("--reference", type=Path)
    args = parser.parse_args()
    reference = png(args.reference, (832, 1248)) if args.reference else None
    data = [views(args.before), views(args.after), reference]
    out = args.after / "面部叠图.html"
    out.write_text(PAGE.replace("__DATA__", json.dumps(data)), encoding="utf-8")
    print(out, out.stat().st_size)
