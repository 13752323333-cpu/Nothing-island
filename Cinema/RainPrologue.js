// The Third Knock • procedural animation, drawn in 1600 x 900 design units.
const W=1600,H=900,canvas=document.createElement("canvas");
canvas.width=W;canvas.height=H;
let c=canvas.getContext("2d",{alpha:false}), T=0, seed=123;
const {sin,cos,PI,sqrt,pow,abs}=Math, tau=PI*2, gold="#ffdf91",mint="#adedde";
function rnd(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296}
function range(a,b){return a+(b-a)*rnd()}
function unit(x){return Math.min(1,Math.max(0,x))}
function f(a,b,t=T){let u=unit((t-a)/(b-a));return u*u*(3-2*u)}
function layer(x,y,a=0,s=1,k=s){c.save();c.translate(x,y);c.rotate(a);c.scale(s,k)}
function end(){c.restore()}
function alpha(a){c.globalAlpha*=unit(a)}
function stops(g,colors){colors.forEach((v,k)=>g.addColorStop(k/(colors.length-1),v));return g}
function grad(y,h,...colors){return stops(c.createLinearGradient(0,y,0,h),colors)}
function fill(col,x=0,y=0,w=W,h=H){c.fillStyle=col;c.fillRect(x,y,w,h)}
function oval(x,y,w,h,col,a=0){c.fillStyle=col;c.beginPath();c.ellipse(x,y,w,h,a,0,tau);c.fill()}
function path(d,col,edge,width=1){
    let p=new Path2D(d);
    if(col){c.fillStyle=col;c.fill(p)}
    if(edge){c.lineWidth=width;c.strokeStyle=edge;c.stroke(p)}
    return p
}
function ring(x,y,w,h,edge,width=1,angle=0){
    c.strokeStyle=edge;c.lineWidth=width;c.beginPath();c.ellipse(x,y,w,h,angle,0,tau);c.stroke()
}
function glow(x,y,r,col,opacity=1){
    c.save();alpha(opacity);c.translate(x,y);
    c.globalCompositeOperation="lighter";
    let g=c.createRadialGradient(0,0,0,0,0,r);
    for(let j=0;j<6;j++)g.addColorStop(j/5,col+Math.round(249*(1-j/5)**2.7).toString(16).padStart(2,"0"));
    fill(g,-r,-r,2*r,2*r);end()
}
function spark(x,y,r,col=gold,sharp=false){
    glow(x,y,r*7,col,.36);oval(x,y,r,r*.83,col);
    if(sharp){oval(x,y,r*.18,4*r,"#fffceda8");oval(x,y,3*r,r*.16,"#fff6c998")}
}
function dust(n,x,y,w,h,size=2,col=gold,speed=1){
    for(let j=0;j<n;j++){
        let u=range(0,tau),d=range(.2,1),a=rnd()*w,b=rnd()*h;
        let q=u+T*speed;
        layer(x+a+29*sin(q*.5)*d,y+((b+2*h-T*9*speed*d)%h)+17*sin(q*.8));
        alpha(.54+.4*sin(q*1.32));spark(0,0,size*d,col,j%12==0);end()
    }
}
function beam(x,y,w,l,a,tint){
    layer(x,y,a);
    let g=grad(0,l,tint,"#65e5f000");
    path(`M0 0L${w} 0L${1.95*w} ${l}L${-.26*w} ${l}Z`,g);end()
}
function leaf(x,y,size,a,col,lit){
    layer(x,y,a,size);
    path("M0 0 Q-.22 -.61 .08 -1 Q.48 -.41 0 0",col);
    if(lit)path("M0 0 Q.11 -.58 .08 -1 Q.46 -.49 0 0",lit);
    end()
}
function fern(x,y,l,a,col,lit){
    layer(x,y,a,l/185);
    path("M0 0Q-30 -110 30 -182",null,col,2.1);
    for(let i=1;i<=15;i++){
        let u=i/16,v=1-u,dx=-60*u*v+30*u*u,dy=-220*u*v-182*u*u;
        for(let s of [-1,1])leaf(dx,dy,Math.sin(u**.6*3)*51,s*(1.46-u*.71)+u*.55,col,lit)
    }end()
}
function bough(x,y,l,sgn,ink){
    layer(x,y,0,sgn,1);
    path(`M0 0 Q-16 ${l*.35} 18 ${l*.54} T22 ${l}`,null,ink,2);
    for(let j=1;j<l/17;j++){
        let u=j*17/l;
        leaf(8-10*sin(u*6),17*j,range(22,43)*(1-.44*u),PI+(j%2?.78:-.81),ink,"#6bad8e32")
    }end()
}
const cache={};
function plate(id,draw){
    if(!cache[id]){
        let off=document.createElement('canvas'),orig=c;
        off.width=2000;off.height=1150;
        c=off.getContext("2d");c.translate(200,125);draw();cache[id]=off;c=orig
    }
    c.drawImage(cache[id],-200,-125)
}
function woods(depth){
    seed=391+depth;
    let trunk=["#164556","#0d3343","#081d2e"][depth],rim=["#2a6371","#1d5359","#14394a"][depth];
    for(let i=0;i<16;i++){
        let x=i*132-130+range(-64,64);
        if(depth===2 && x>272 && x<1330)continue;
        layer(x,785,range(-.14,.14),range(.65,1.34)*(1+.2*depth),1);
        let width=range(12,36)*(1+.58*depth);
        c.lineCap="round";
        for(let s of [1,-1]){
            let d=`M0 37 C${range(-65,65)} -256 -33 -496 12 -998 M-10 -457 Q${s*67} -630 ${s*150} -695 T${s*250} -839`;
            path(d,null,rim,width+3);path(d,null,trunk,width)
        }
        for(let j=0;j<8;j++){
            let u=range(-.48,.48)*width;
            path(`M${u} 0 Q${u-20} -220 ${u-15} -513 T${u+15} -950`,null,"#a0edc914",range(.6,2.4))
        }
        for(let j=0;j<85;j++){
            let u=range(-175,175),v=range(-940,-637)+Math.abs(u)*.46;
            oval(u,v,range(11,57),range(4,25),j%7?trunk:rim,range(-.6,.6))
        }
        if(i%2===0)bough(96,-722,range(126,432),1,trunk);
        end()
    }
    for(let j=0;j<370;j++){
        let x=range(-205,1810),y=675+56*sin(.013*x)+range(-54,148);
        oval(x,y,range(35,132),range(13,52),trunk);fern(x,y,range(37,132),range(-1.4,1.4),trunk,rim)
    }
    fill(trunk,-200,771,2000,330)
}
function grove(u){
    fill(grad(-100,950,"#07192d","#226375","#68b59d","#102e42"),-200,-135,2080,1200);
    glow(1030,232,620,"#67dc9c",.59);
    for(let i=0;i<3;i++){
        layer(26*u*i,5*u*i);alpha([.48,.66,.95][i]);plate("woods"+i,()=>woods(i));end()
    }
    for(let i=0;i<6;i++)beam(1080+65*i+13*sin(T*.48+i),-45,24+i*16,1035,.62+i*.036,"#b2fbc03a");
    glow(1150,150,445,"#f6ca6e",.32)
}
function foreground(u){
    layer(-142*u,0);
    plate("leaves",()=>{
        seed=1848;
        for(let j=0;j<3;j++)for(let i=0;i<96;i++){
            let x=range(-200,1840),y=835+81*sin(.006*x-3)-.00037*(x-800)**2+j*68;
            fern(x,y,range(91,261),range(-1.5,1.5),["#124147","#0d2c34","#061825"][j],["#2b7769","#123f47","#0a2931"][j]);
            for(let k=0;k<5;k++)leaf(x,y,range(65,170),range(-1.6,1.6),["#235448","#0b2b35","#061724"][j],"#5fc0a71c")
        }
        for(let j=0;j<300;j++){
            let x=range(-150,1780),y=22+.00035*(x-800)**2+range(-120,10);
            leaf(x,y,range(50,147),range(1.67,4.6),"#091f2a","#143948")
        }
    });end()
}
function rain(rate,yRate,ink=false){
    seed=572;
    for(let i=0;i<rate;i++){
        let d=range(.3,1.17),a=range(0,1750),b=range(0,1160);
        let u=unit((T-19.1)/3.5);
        let drift=3.5*(u**3-.5*u**4)+Math.max(T-22.6,0);
        let y=(b+1160*60+(T*yRate-(yRate===521?809*drift:0))*d)%1160-120,x=a-50-y*.083;
        c.save();alpha((ink?.83:.44)*d);
        oval(x,y,ink?2.7*d:.78*d,d*(ink?5.6:19),ink?"#2c193e":"#cfeeea",.084);
        if(ink)oval(x-1,y+8*d,1.4*d,d*12,"#5324488b",.084);end()
    }
}
function door(){
    let t=T/4.8;
    layer(800,450,0,1+t*.3);c.translate(-800,-450);
    grove(t);layer(808-51*t,402,0,.9);
    for(let i of [-1,1]){
        layer(i*349,0);
        fill(grad(-151,135,"#f19145","#ffefae","#ffa952"),-48,-126,96,246);
        for(let a of [-49,0,49])fill("#142731",a-4,-137,8,266);
        for(let a of [-126,-41,43,119])fill("#15232e",-55,a,110,8);
        glow(0,4,341,"#ff913c",.66);end()
    }
    let d="M-229 332L-229 -62 Q-228 -248 0 -337 Q228 -248 229 -62L229 332Z";
    let outline=path(d,grad(-330,335,"#253940","#1e2d35","#101c24"),"#102330",65);
    path(d,null,"#ad874a",3);
    layer(0,0);c.clip(outline);seed=813;
    for(let i=-7;i<8;i++){
        let x=i*38;
        fill("#0c1520",x,-338,3,690);fill("#af896938",x+3,-338,2,690);
        for(let j=0;j<19;j++){
            let a=x+range(0,38);
            path(`M${a} -340 q${range(-23,27)} 166 0 357 t0 328`,null,"#b5846518",range(.4,2.4))
        }
    }
    end();
    for(let s of [1,-1]){
        layer(0,0,0,s,1);
        path("M0 -300 Q183 -216 191 -66L191 312 M0 -290 Q176 -209 184 -65L184 308",null,"#b9995d",2);
        path("M0 -208 C122 -187 56 -39 134 -78 C178 -110 67 -164 65 -83 Q67 -19 150 18 M44 -184 Q146 -155 143 -63",null,"#b79459",2);
        for(let j=0;j<14;j++)leaf(21+9*j,-271+j*8,18+4*sin(j),j%2?2.94:1.24,"#a18951");
        for(let i=0;i<6;i++){
            let y=66+i*39;
            path(`M158 ${y}l7 -11 7 11 -7 11Z`,"#836c47")
        }
        bough(244,-226,range(226,450),1,"#214538");end()
    }
    fill("#ffcc71",-224,300,448,4);glow(0,298,228,"#ea8435",.48);
    let knock=0;
    for(let t0 of [.86,1.86]){
        let q=T-t0;if(q<0)continue;
        knock+=Math.exp(-6*q)*sin(14*q);
        layer(0,38);alpha(.88*(1-f(0,.92,q)));ring(0,0,47+q*151,47+q*151,gold,1.8);end()
    }
    ring(0,20,80,80,"#b99156",1.6);ring(0,20,85,85,"#a8824e",1);
    layer(0,-36,knock*.26,1,1-.35*knock);
    ring(0,60,56,60,"#0c1823",14);ring(0,57,56,60,"#c18b4c",10);ring(0,55,55,59,gold,2);
    oval(0,0,24,24,"#99643a");ring(0,0,21,21,gold,2);spark(0,0,6,gold,true);end();end();
    foreground(t);end();rain(447,565);
    seed=34;dust(140,-10,0,1700,887,2);
}
function boat(x,y,s){
    layer(x,y,.035*sin(T*2.1),s);
    glow(0,-21,236,"#ffc566",.74);
    path("M-150 -50 L-56 -21 L36 -103 L94 -26 L146 -53 L91 16 L-87 16 Z","#f9e6b4",gold,2);
    path("M36 -103 L6 -9 L94 -26Z","#d48a53");path("M-150 -50 L6 -9 L-87 16 Z","#f2b767");
    path("M-86 16L146 -53L91 16 Z","#e4a155",gold,1.5);path("M-47 6L138 -50",null,"#fff4c9",2);
    for(let i=0;i<4;i++)path(`M${25-i*8} ${-78+i*13}l-7 9`,null,"#996549",1.5);
    end()
}
function pond(y,wave=0){
    seed=753;
    for(let j=0;j<173;j++){
        let x=range(-130,1690)+12*sin(T*1.5+j),dy=rnd(),w=(1.4-dy)*range(6,76);
        let a=dy*45;oval(x,y+a+wave*sin(x*.013+T),w,range(.41,1.93),j%4?"#95e3d567":"#ffd76e75")
    }
}
function ocean(){
    let u=(T-4.8)/6;
    fill(grad(0,910,"#11354d","#348c8f","#094461","#05102b","#020d23"));
    glow(682,169,465,"#88efbd",.46);
    for(let j=0;j<12;j++)beam(480+j*87,173,range(25,134),905,.44+.15*sin(T*.55+j),"#87fdd449");
    let x=635+213*u;
    boat(x,161+5*sin(T*2.25),.75);
    pond(171,5);
    for(let j=0;j<45;j++){
        let q=(T*.33+j/45)%1;
        spark(x+sin(j+q*7)*q*212,182+416*q,1+2*(1-q),gold,j%7===0)
    }
    layer(490+528*u,497-60*u+12*cos(2*T),-.065+.042*sin(T),1.02);
    let tail=sin(T*1.44)*53;
    path(`M-236 -24 Q-342 ${tail-4} -407 ${tail-122} Q-414 ${tail-200} -528 ${tail-216} Q-520 ${tail-156} -484 ${tail-119} Q-550 ${tail-102} -603 ${tail-148} Q-573 ${tail-30} -445 ${tail-90} Q-390 ${tail+27} -220 35Z`, "#10344c","#61b8b8",2);
    let whale=path("M-296 -36 C-106 -65 115 -196 337 -79 Q473 -8 307 76 Q123 174 -145 56 Q-201 32 -282 13 Z",grad(-115,116,"#287287","#0c3b57","#071c39"),"#82c3c7",2);
    layer(0,0);c.clip(whale);
    path("M-180 15Q104 110 403 -8L404 168L-132 168Z",grad(25,136,"#b1c6ad","#39728a","#18465c"));
    for(let i=0;i<16;i++)path(`M${320-i*26} ${10+i*3}q${-62+i} 93 -202 94`,null,"#24617e",1.6);
    seed=715;
    for(let j=0;j<183;j++){let a=range(-280,386);oval(a,-40-40*cos(.008*(a-96))+range(-15,25),range(1,5),1.6,"#91e4e67a",-.3)}
    end();
    path("M-181 -42 Q-191 -75 -236 -82 Q-223 -39 -201 -28", "#14445c");
    path("M42 26 Q-16 116 -191 154 Q-170 107 -55 30",grad(20,170,"#123f5a","#092338","#174862"),"#8fcdce",1.7);
    path("M217 10 Q342 5 390 -18",null,"#b5d9b5",1.2);
    oval(222,-4,12,7,"#051528");spark(225,-5,3.4,gold,true);
    end();
    seed=78;
    for(let j=0;j<48;j++){
        let a=range(65,1600)-T*(9+j%5),b=range(232,708),k=range(4,17);
        layer(a,b+8*sin(T+j),0,k,k*.48);
        path("M0 0Q1 -1 2 0Q1 1 0 0L-.6 .7V-.7Z","#6bc9c38a");end()
    }
    for(let j=0;j<77;j++){
        let x=range(0,1600),y=798-((T*range(16,62)+range(0,712))%688),r=range(1,8);
        ring(x+7*sin(T+j),y,r,r,"#a9fbf869",.93)
    }
    dust(142,0,60,1600,816,1.9,"#84efff");
}
function island(x,y,s,j){
    layer(x,y,0,s);
    let hill=path("M-126 0 Q-77 -78 -12 -57Q32 -98 96 -25L133 4Q35 49 -126 0",grad(-58,21,"#28726c","#0c3040","#091d32"),"#68acab",1.2);
    for(let n=0;n<17;n++){
        let x=range(-88,83),y=-42+abs(x)*.29,w=range(6,15),h=range(26,108);
        path(`M${x} ${y-h}l${w} ${h+5}h${-2*w}Z`,"#103443")
    }
    for(let i=0;i<4;i++){let a=range(-77,77);fill("#ffc66d",a,-13,3,6);glow(a,-10,22,"#ffa135",.7)}
    glow(0,-52,91,"#f6b365",.62);spark(0,-52,6,gold,true);end()
}
function islands(){
    let t=(T-10.8)/5.4;
    fill(grad(0,900,"#0b2547","#309297","#ffdc9a","#1a6875","#0a203b"));
    glow(813,357,534,"#ffc16a",.72);oval(817,339,104,104,"#fff5c7");
    seed=276;
    for(let j=0;j<38;j++){
        let x=range(0,1790)-t*94,y=range(146,443);oval(x,y,range(53,239),range(7,24),"#ffeda94d",-.045)
    }
    for(let j=0;j<7;j++){
        let [x,y,s]=[[684,446,.57],[1024,459,.64],[360,512,.88],[1327,529,.86],[823,572,1.08],[142,702,1.5],[1459,762,1.81]][j];
        x+=t*(815-x)*s*.12;y+=s*s*t*22;
        island(x,y,s,j);
        for(let k=0;k<46;k++){
            let h=rnd()**2*157;
            oval(x+range(-116,116)*s+sin(T*2.1+k)*5,y+18*s+h,range(4,42),range(.5,2.1),k%4?"#0a33475c":"#ffe59e75")
        }
        for(let k=0;k<52;k++){
            let u=(k/52+T*.22)%1;
            let vx=804+(x-804)*(1-u**1.42)+26*sin(6*u+j)*u;
            let vy=y-52*s-u*(y-135)+(u**2)*(-162);
            layer(vx,vy);alpha(f(0,.26,t)*sin(u*PI));spark(0,0,k%12?1.88:4,k%4?gold:"#fffee6");end()
        }
    }
    seed=62;dust(219,0,224,1650,702,2.5)
}
function fringe(x,y,l,sgn){
    layer(x,y,0,sgn,1);
    let ex=sin(T*.82+x)*15;
    path(`M0 0 Q-6 86 ${ex} ${l}`,null,"#eeb26d",2.1);
    layer(ex,l,sin(T*.82+x)*.11);
    path("M0 -4 C-4 10 -24 26 0 42 C24 26 4 10 0 -4Z","#f4be68",gold,1.7);
    glow(0,26,72,"#ffc446",.83);spark(0,28,4,gold,true);end();end()
}
function tower(){
    let tilt=f(16.2,24),dark=f(19.1,22.6),poison=f(22.4,26.8);
    fill(grad(0,925,"#061633","#386682","#82c1b2","#fbc27d"));
    seed=38;
    glow(937,244,570,"#ffdb8c",.57);
    for(let i=0;i<185;i++){
        let x=range(-10,1750)+20*sin(i+T*.28),y=range(288,1041)+108*sin(x*.006+4);
        oval(x,y,range(60,271),range(6,65),"#fff2dc31")
    }
    layer(0,0);alpha(dark);fill(grad(0,900,"#030820","#1e2346","#723b64"));end();
    glow(738,321,461,"#37ccc6",.44);
    layer(800+52*sin(.51*T),383+57*tilt,-.042+sin(T*1.8)*.049*(1-dark),.69+.38*tilt);
    for(let s of [-1,1]){
        layer(0,-305,0,s,1);path("M0 -18 C99 -177 362 -40 510 -360",null,"#493639",11);
        path("M0 -20 C95 -180 362 -42 510 -367",null,gold,2.4);end()
    }
    ring(0,-322,45,56,"#b17544",15);ring(0,-322,46,55,gold,3);
    for(let j=-3;j<=3;j++){
        let x=j*127,y=-163+abs(j)*25;
        path(`M0 -269 Q${x*.61} -312 ${x} ${y}`,null,"#953e32",7);
        path(`M0 -271 Q${x*.61} -316 ${x} ${y}`,null,gold,2);
        fringe(x,y,189-43*abs(j),1)
    }
    let d="M0 -277 C-246 -271 -131 35 -281 143 Q-308 182 0 198 Q308 182 281 143 C131 35 246 -271 0 -277 Z";
    let b=path(d,stops(c.createLinearGradient(-240,-140,257,63),["#faab65","#577775","#123542","#112f42","#925644"]),gold,4);
    layer(0,0);c.clip(b);
    for(let j=-6;j<=6;j++){
        layer(j*57,11,0,1,1);
        path("M0 -115C-4 -52 -67 -15 0 54 C67 -15 4 -52 0 -115 M0 -64 L10 -7L0 22L-10 -7Z",null,"#ebb174",2.2);
        oval(0,-5,4,8,gold);end()
    }
    for(let j of [-199,-188,-138,-133,54,66,93,100,129,151])ring(0,j-29,431,46,"#ffd998",j===93?7:2);
    for(let j=0;j<1100;j++)oval(range(-240,245),range(-244,160),rnd()*2,range(.4,1.4),"#fad59540");
    end();
    oval(0,169,285,38,"#161735");ring(0,169,284,38,"#ffb669",5);ring(0,172,276,34,"#a46b49",3);
    layer(0,140,.27*sin(T*1.8)*(1-dark));
    fill("#bc7545",-13,7,26,111);oval(0,111,40,37,"#f7b35d");ring(0,111,34,33,gold,2);
    glow(0,111,265,"#ffa33b",1-dark);end();
    layer(0,0);alpha(dark);
    for(let j=0;j<4;j++){
        let y=j*15-39;
        let d=`M-730 ${y-137}C-302 ${y-285} -197 ${y+83} 105 ${y+34}S321 ${y-102} 755 ${y+114}`;
        path(d,null,"#54192e",12);path(d,null,"#d84236",7);path(d,null,"#ff957f",1)
    }
    end();
    for(let i=0;i<85;i++){
        let u=(i*.618+T*.29)%1,h=range(70,297),x=range(-225,225);
        layer(x+sin(u*4+i)*27,170+u*h);
        alpha(Math.min(1,poison*2)*sin(u*PI));oval(0,0,range(2,12),range(9,45),"#170e2d");end()
    }
    end();
    seed=122;dust(193,0,0,W,H,2.8,gold);rain(312,521,dark>.58)
}
function bunny(){
    layer(856,531,0,.92);
    let scared=1-f(30,33);
    let breathe=1+.019*sin(T*5);
    oval(111,-1,34,35,"#98c3b6");
    oval(22,-14,99,87,grad(-92,83,"#e1e6cf","#90adb0","#416571"),.33);
    oval(69,31,57,43,"#759295");oval(-37,60,45,19,"#89abad");
    layer(-68,-87+scared*22,-.11-.34*scared,breathe);
    for(let s of [1,-1]){
        layer(s*18,-35,.38*s+scared*.56+.065*sin(T*5+s));
        path("M-14 0C-37 -89 -14 -179 7 -175 C36 -166 26 -47 8 0Z",grad(-188,0,"#fff4cd","#90b3b4"),"#f6e3ad",1.6);
        path("M-6 -13Q-17 -172 7 -159Q23 -152 3 -22Z","#c2877a");end()
    }
    oval(0,0,68,66,grad(-62,68,"#fffbd9","#b7cfbf","#618591"));
    oval(-49,17,35,29,"#cbd9c3");oval(-81,6,7,5,"#38293b");
    oval(-27,-7,9,13,"#0a1723");oval(-30,-11,3,4,"#fffde4");end();
    for(let j=0;j<4;j++){
        let a=sin(T*2+j)*16;
        path(`M-253 ${65+a}Q-144 ${84-a} -76 ${29+a} C-54 ${6+a} 60 ${129-a} 233 ${a-25}`,null,j%2?"#190e2c":"#4e2249",j*2+2)
    }
    end()
}
function feng(x,y,r){
    glow(x,y,r*108,"#ffb347",.82);glow(x,y,r*46,"#ffca52",.77);
    layer(x,y,.31,r);
    for(let s of [-1,1]){
        layer(0,0,.53*sin(17*T)*s,s,1);
        path("M0 0 Q6 -26 41 -27 Q33 -2 0 0Q22 -2 31 7 Q19 16 0 0","#ffe69d9c","#fff5bb",1.45);
        path("M0 0L37 -24M0 0L29 7",null,"#fffcdf",1);end()
    }
    oval(0,0,4,10,"#fffce3");end()
}
function home(){
    let u=f(26.8,33),river=T>=33;
    layer(800,450,0,river?1.03+.075*f(33,40):1.11-.12*u);c.translate(-800,-450);
    grove(river?-.6+.64*f(33,40):u);
    if(!river){
        fill(grad(0,930,"#170e3e91","#29103374","#020e17ad"));
        for(let i=0;i<3;i++){
            let x=255+605*i;
            glow(x,480,240,"#c13967",.29)
        }
        rain(218,-155,true);bunny()
    }else{
        fill(grad(535,918,"#224f58","#071629"),-80,538,1780,534);
        for(let i=0;i<1250;i++){
            let x=range(-90,1680),y=range(544,960);
            oval(x+sin(i+T)*8,y,range(2,46),range(.33,1.54),Math.abs(x-805)<range(0,342)?"#e4ffbf54":"#93ead428")
        }
        let x=615+(T-33)*40,y=594+5*sin(T*2.4);
        boat(x,y,1.04);
        for(let i=1;i<17;i++){
            let u=((i/16+T*.18)%1);
            layer(x,622);alpha((1-u)*.71);ring(0,0,60+u*320,5+u*47,gold,1.8);end()
        }
    }
    foreground(river?-.5+.45*f(33,40):u);
    let gx=river?832+147*cos(T*1.51):452+184*u,gy=river?444-f(33,38)*270+35*sin(3*T):350+48*sin(T*1.73)+42*u;
    if(river)gx+=f(34,37)*216;
    seed=519;dust(218,-10,0,1690,948,2.8);
    for(let j=0;j<104;j++){
        let a=j/104;layer(gx-a*561,gy+71*(sin(T*2-a*8)-sin(T*2))+a*86+range(-12,12));
        alpha((1-a)**1.2);spark(0,0,range(.4,3.6));end()
    }feng(gx,gy,1+.2*sin(T*3));end()
}
function glyphs(s,y,size,color,font='STSong'){
    c.font=size+'px "'+font+'", "SimSun", serif';c.textAlign="center";c.textBaseline="middle";
    c.shadowColor="#08111e";c.shadowBlur=12;c.shadowOffsetY=2;
    c.fillStyle=color;c.fillText(s,800,y);c.shadowBlur=0;c.shadowOffsetY=0
}
const lines=[
[.46,4.38,"门外……有人吗？"],
[5,10.55,"在空灵岛，没说完的话，会沉进海里。"],
[11,15.95,"七片海把它们送到云上的雨钟。"],
[16.32,19.96,"钟一响，话就化作雨，落回窗前。"],
[20.35,23.18,"有一夜，钟声停了。"],
[23.42,26.62,"话积在钟里，慢慢洇成了墨。"],
[27,32.67,"墨雨倒灌七海，缠住了岛上的生灵。"],
[33.12,36.93,"我叫风。跟着这点光，去看看那只小兔吧。"]
];
function frame(t){
    T=t;seed=91;fill("#071024");
    if(t<4.8)door();else if(t<10.8)ocean();else if(t<16.2)islands();else if(t<26.8)tower();else home();
    let vignette=c.createRadialGradient(800,401,290,800,420,895);
    vignette.addColorStop(0,"#00082000");vignette.addColorStop(1,"#000819ae");fill(vignette);
    fill(grad(638,858,"#03081700","#040d1ee6"),0,638,W,263);
    // Dry etched border and two points of light at either end of the inscription.
    fill("#040d19",0,0,W,53);fill("#040d19",0,847,W,53);
    for(let [inAt,outAt,words] of lines){
        if(t<inAt||t>outAt)continue;
        layer(0,0);alpha(f(inAt,inAt+.36)*f(outAt,outAt-.39));
        glyphs(words,775,37,"#fff6de","Microsoft YaHei");
        let l=words.length*18.5+50;
        for(let s of [-1,1]){let x=800+l*s;path(`M${x} 775h${s*55}`,null,"#f4ca7668",1);spark(x,775,2.85,gold,true)}
        end()
    }
    if(t>=36.8){
        layer(0,0);alpha(f(36.8,37.77));
        fill(grad(0,982,"#020718ae","#0928368f","#020b19a9"));
        glow(800,381,341,"#e1a345",.19);
        glyphs("空  灵  岛",341,108,"#fff0bf");
        glyphs("第    三    声",455,32,"#f6deaa");
        for(let s of [-1,1]){
            layer(800,457,0,s,1);
            path("M142 0h144 M172 0Q226 -19 320 0Q235 9 198 0",null,"#ffeea99c",1);
            spark(144,0,3,gold,true);end()
        }end()
    }
    let dim=1-f(0,.6)*f(40,39.14);
    for(let cut of [4.8,10.8,16.2,26.8,33])dim=Math.max(dim,1-f(0,.49,abs(t-cut)));
    layer(0,0);alpha(dim);fill("#040d19");end()
}
function capture(t,width){
    frame(t);
    let out=cache["preview"];
    if(!out||out.width!==width){
        out=document.createElement("canvas");out.width=width;out.height=width*9/16;cache.preview=out
    }
    out.getContext("2d").drawImage(canvas,0,0,width,out.height);
    return out.toDataURL("image/jpeg",.96).split(",")[1];
}
