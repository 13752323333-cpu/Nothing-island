"""Make a local 720p combat reel from InkReel.Controls and InkReel.Film.
Requires Python 3, numpy and imageio-ffmpeg with libass. Use a Windows host
with KaiTi and Microsoft YaHei. Only the game's own foley and wind are mixed.
"""
from pathlib import Path
import argparse
import math
import subprocess as sp
import tempfile
import wave

import imageio_ffmpeg
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
FRAMES = ROOT / "Build" / "Photos"
FOLEY = ROOT / "Assets" / "Resources" / "Sound" / "Foley"


def sequence(specified, prefix):
    if specified:
        return specified.resolve(strict=True)
    choices = [p for p in FRAMES.glob(prefix + "-*") if (p / "00000.jpg").is_file()]
    if not choices:
        raise FileNotFoundError("No " + prefix + " film in " + str(FRAMES))
    return max(choices)


def check_frames(folder, count):
    expected = [f"{i:05d}.jpg" for i in range(count)]
    if sorted(p.name for p in folder.glob("*.jpg")) != expected:
        raise ValueError(f"Expected {count} consecutive frames in {folder}")


def make_reel(base, controls, folder, out):
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    controls_n = 462
    check_frames(controls, controls_n)
    rows = []
    frames = controls_n
    for row in (folder / "timeline.tsv").read_text(encoding="utf-8-sig").splitlines():
        act, start, count, prepare, fire, first, spell, shore = map(int, row.split())
        if frames != start + controls_n or not 0 <= prepare <= fire < count:
            raise ValueError("Invalid timing in " + row)
        rows.append((act, frames, count, prepare, fire, first, spell, shore))
        frames += count
    if len(rows) != 25:
        raise ValueError("Export all 25 cues with InkReel.Film")
    check_frames(folder, frames - controls_n)
    captions(base, rows)
    mxf = soundtrack(base, rows, frames)
    encode(ff, base, controls, folder, out, mxf, controls_n, frames)


def captions(base, rows):
    font = 'Microsoft YaHei'
    # Captions sit below the guard ring. White, gold and celadon use the HUD palette.
    head=f"""[Script Info]
Title: 空灵岛   四式风轮
ScriptType: v4.00+
PlayResX: 1280
PlayResY: 720
ScaledBorderAndShadow: yes
WrapStyle: 2
[V4+ Styles]
Format: Name,Fontname,Fontsize,PrimaryColour,SecondaryColour,OutlineColour,BackColour,Bold,Italic,Underline,StrikeOut,ScaleX,ScaleY,Spacing,Angle,BorderStyle,Outline,Shadow,Alignment,MarginL,MarginR,MarginV,Encoding
Style: Title,KaiTi,50,&H00DDFAFF,&H00FFFFFF,&H50101610,&H7F080D08,0,0,0,0,100,100,2,0,1,0.8,1.2,7,0,0,0,1
Style: Caption,{font},26,&H00E5F6FF,&H00FFFFFF,&H4F080808,&H9F040404,0,0,0,0,100,100,0.4,0,1,0.5,1,7,0,0,0,1
Style: Kind,{font},24,&H0093DAFF,&H00FFFFFF,&H66090702,&H99020303,0,0,0,0,100,100,2,0,1,0.5,1,9,0,0,0,1
Style: Index,{font},20,&H00D7F6CB,&H00FFFFFF,&H50101610,&H8F030403,0,0,0,0,100,100,0.6,0,1,0.4,0.4,9,0,0,0,1
Style: Rule,{font},22,&H00EEEFFF,&H00FFFFFF,&H50100A05,&H72030303,0,0,0,0,100,100,0.3,0,1,1.8,1.4,7,0,0,0,1
Style: Hint,KaiTi,38,&H00A1E8FF,&H00FFFFFF,&H50100A04,&H7F030303,0,0,0,0,100,100,1,0,1,1.8,1.4,7,0,0,0,1
[Events]
Format: Layer,Start,End,Style,Name,MarginL,MarginR,MarginV,Effect,Text
"""
    names=['','双星','回风','凝霜','花雨','凝露','点莲','净莲','引雷','纸鹤','鲸潮','蝶眠','烛羽','星瀑','竹屏']
    teachers=['','雾杉岛   苔青','白桦岛   沈简','榕树岛   陶伯','樱雨岛   阿棠','枯海岛   陆婆婆','藏潮岛   闻榫','红杉岛   洪九','雾杉岛   苔青','白桦岛   沈简','榕树岛   陶伯','樱雨岛   阿棠','红杉岛   洪九','枯海岛   陆婆婆','藏潮岛   闻榫']
    moves=['','两束追光','弹回飞刺，护住周身','冻住墨影与飞刺','五瓣花光分头追击','回复心光，短暂护身','聚起一瓣莲光','积满莲光后用轮盘施展','落雷击散三层墨，打断蓄势','三鹤包抄，分头追击','冲散飞刺，荡开群墨','安睡三秒，留意在途的飞刺','六秒内下一次左键普攻化为重击','五颗流星追落','两片竹叶，各挡一次伤害']
    actions={
        -8: ('掠水','铃光触水    ·    涟漪从落点荡开','野外'),
        -3: ('三响','左键三连    ·    起涟、回澜、合流','轻击'),
        -4: ('破势','烛羽  →  左键     ·    下一击破势','重击'),
        -5: ('全反击','墨刺近身时按 F    ·    精准格挡后再点左键','格挡'),
        -6: ('碎霜','凝霜  →  左键     ·    震散两层墨','连招'),
        -7: ('霜风','凝霜  →  回风     ·    震开所有暴露的墨影','连招'),
        -10: ('雷池','鲸潮  →  引雷     ·    雷光传向其余墨影','合式'),
        -11: ('鹤归','回风  →  纸鹤     ·    回复一点心光','合式'),
        -12: ('焰花','花雨  →  烛羽     ·    烧尽场上的飞刺','合式'),
        -13: ('星蝶','蝶眠  →  星瀑     ·    额外凝聚两瓣莲光','合式'),
        -14: ('青篱','凝露  →  竹屏     ·    多生出一片竹叶','合式')
    }

    def stamp(f):
        t=round(f*100/30)
        return f'0:{t//6000:02d}:{t//100%60:02d}.{t%100:02d}'

    def caption(s,e,kind,name,x,y):
        nonlocal head
        head+=f'Dialogue: 0,{stamp(s)},{stamp(e)},{kind},,0,0,0,,{{\\fad(83,107)\\pos({x},{y})}}{name}\n'

    def overlay(s,e,title,detail):
        caption(s,e,'Hint',title,37,534)
        caption(s,e,'Rule',detail,38,589)
    overlay(0,51,'四式轮盘','按住右键选招    流速 18%')
    overlay(51,90,'引雷','松开施展    回中取消')
    overlay(90,127,'精准格挡','临近命中时按下 F')
    overlay(127,165,'全反击','精准格挡后再点左键')
    overlay(165,210,'闪避','WASD  +  V')
    for index,(name,style) in enumerate(zip(['听松','寄风','分潮','归燕','暮钟','月弦','照竹'],['剑','折扇','长枪','双刃','重锤','长弓','灵杖'])):
        start=210+index*36
        overlay(start,start+36,name+'  ·  '+style,'左键普攻')
    for n,(act,s,d,*_) in enumerate(rows):
        title,note,kind=actions[act] if act<0 else (names[act],teachers[act]+'     ·    '+moves[act],'终式' if act==7 else '正卷' if act<7 else '续卷')
        caption(s,s+d,'Title',title,51,593)
        caption(s,s+d,'Caption',note,55,652)
        caption(s,s+d,'Kind','空灵岛   /   '+kind,1228,613)
        caption(s,s+d,'Index',f'{n+1:02d}    —    {len(rows)}',1227,655)
    ass=base/'titles.ass'
    ass.write_text(head,encoding='utf-8-sig')


def soundtrack(base, rows, frames):
    # Mix the game's existing foley and ambience at the cue timestamps.
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    foley = FOLEY
    rate = 48000
    buf=np.zeros((frames*1600,2),dtype=np.float64)

    def read(name):
        with wave.open(str(foley/(name+'.wav')),'rb') as w:
            if w.getnchannels()!=1 or w.getframerate()!=rate or w.getsampwidth()!=2:
                raise ValueError("Unexpected foley format for " + name)
            return np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype('f8')/32768.

    def fx(name,frame,level,pitch=1,pan=0,dur=2):
        start=int(round(frame*1600))
        if start>=len(buf):return
        a=read(name)
        a=np.interp(np.arange(0,len(a)-1,pitch),np.arange(len(a)),a)
        a=a[:min(int(dur*rate),len(buf)-start)]
        if len(a)<80:return
        edge=min(len(a)//3,int(rate*.28))
        a[-edge:]*=np.linspace(1,0,edge)**1.37
        a[:45]*=np.linspace(0,1,45)
        peak=max(.024,np.max(np.abs(a)))
        span=max(1,min(len(a)//2,int(rate*.068)))
        a*=min(.54/peak,level/max(.001,np.max(np.sqrt((a[:len(a)//span*span].reshape(-1,span)**2).mean(axis=1)))))
        buf[start:start+len(a)]+=a[:,None]*[math.sqrt(1-pan),math.sqrt(1+pan)]

    def cast(i,t):
        if i==0:
            fx('Swoop0',t,.13,1.14)
        elif i<=7:
            fx('Drops1' if i==5 else 'String0',t,.104,[1,1.37,.94,.78,1.53,1.14,1.22,1.14][i],dur=1.72)
            if i in (1,2,4,7):fx('Swoop0',t,.089,.94,-.12)
            if i==3:fx('Chimes2',t+2,.055,1.4,-.29)
            if i==5:fx('Drops3',t+4,.079,1.22,-.22)
            if i==7:fx('Chimes1',t+7,.105,.95,.09)
        else:
            key=['Thunder0','Paper0','Whales0','Wings2','Fire1','Chimes0','Bamboo1'][i-8]
            fx(key,t,.128,1.28 if i==12 else 1,.04,2 if i!=8 else 2.5)
            fx('Splash0' if i==10 else 'Swoop0',t,.084,1.46 if i==9 else .82,-.02)
            if i in (11,9):
                for k in range(2):fx('Wings1' if i==11 else 'Paper1',t+5+k*6,.054,1.02+.27*k,(-1)**k*.56)
            if i==13:
                for k in range(4):fx('Dart'+str(k%3),t+4+2*k,.046,1.16+.12*k,.48-k*.32)
            if i==14:fx('Leaves2',t+3,.062,1.28,.24)
    fx('Chimes1',12,.064,.8)
    fx('Chimes2',26,.06,1.2)
    cast(8,51)
    fx('String0',106,.078,1.05)
    fx('Chimes1',110,.116,1.5)
    fx('Swoop0',128,.15,.68)
    fx('Chimes0',132,.114,1.16)
    fx('Swoop0',184,.128,1.46,.19)
    for i,timbre in enumerate(('String0','Paper0','Bamboo1','Chimes0','Drum0','Dart0','Leaves2')):
        start=213+i*36
        fx(timbre,start,.12,1.07/[.94,1.08,1.12,.74,1.46,1.16,1.07][i])
        fx('Swoop0',start,.092,1.37)
        fx('Chimes0',start+7,.04,1.11,0,.52)
    for act,offset,_,start,fire,first,skill,_ in rows:
        hit=offset+fire
        if act==-3:
            for k in range(3):
                fx('Swoop0',offset+start+17*k,.125,[1.37,1.18,.98][k],-.28+.27*k)
                fx('Chimes0',offset+start+7+17*k,.069,1.13+.11*k,0,.6)
        elif act==-4:
            cast(12,offset+start)
            fx('Swoop0',hit,.155,.71)
            fx('Flap1',hit,.099,.71,.31)
        elif act==-8:
            fx('Swoop0',hit,.093,1.37)
            fx('Ripple1',hit+6,.154,1.23,-.38)
            fx('Drops3',hit+12,.065,1.02,-.31)
        elif act==-5:
            fx('String0',offset+start,.113,1.31,0,1.31)
            fx('Swoop0',hit,.14,.78)
            fx('Chimes0',hit+6,.124,1.18)
            fx('Wings3',hit+13,.056,.84,.23)
        else:
            if first:cast(first,offset+start)
            cast(skill,hit)
            if act in (-6,-7) or act<=-10:fx('Chimes1',hit+2,.097,1.39,.29)
            if skill in (1,4,7,8,9,13):fx('Dart0',hit+(5 if skill==8 else 11),.067,1.26,-.09,.44)
    base_audio=foley.parent/'World/Boughs.ogg'
    wind=sp.check_output([ff,'-loglevel','error','-stream_loop','-1','-i',str(base_audio),'-t',str(frames/30+.1),'-ar','48000','-ac','2','-f','f32le','-'])
    wind=np.frombuffer(wind,dtype='<f4').reshape(-1,2)[:len(buf)]
    buf+=wind*(.009/max(.0001,np.sqrt(np.mean(wind**2))))
    buf[:12000]*=np.linspace(0,1,12000)[:,None]
    buf[-25500:]*=np.linspace(1,0,25500)[:,None]
    mix=np.tanh(buf*1.43)*.94
    if not np.isfinite(mix).all():raise ValueError('Invalid audio mix')
    mxf=base/'mix.wav'
    with wave.open(str(mxf),'wb') as w:
        w.setnchannels(2)
        w.setframerate(48000)
        w.setsampwidth(2)
        w.writeframes((mix*32767).astype('<i2').tobytes())
    return mxf


def encode(ff, base, controls, folder, out, mxf, controls_n, frames):
    vidfilter = (
        "color=black@1:s=1280x190:r=30,format=rgba,"
        "geq=r='4':g='12':b='14':a='164*pow(Y/190,1.25)'[g];"
        "[0:v]scale=1280:720:flags=lanczos,setsar=1,format=yuv420p[c];"
        "[1:v]setsar=1,format=yuv420p[s];[c][s]concat=n=2:v=1:a=0[w];"
        f"[w][g]overlay=0:530:shortest=1:enable='gte(t,{controls_n/30})',"
        f"ass=titles.ass,fade=in:n=5,fade=out:s={frames-9}:n=9[v]"
    )
    # Reserve headroom for AAC on high transients and check the decoded stream.
    sound = base / "effects.m4a"
    sp.check_call([ff, "-v", "error", "-nostdin", "-n", "-i", str(mxf),
                   "-af", "aresample=48000:flags=res:cutoff=0.73:filter_size=96:osf=s16,volume=0.96",
                   "-c:a", "aac", "-b:a", "320k", "-aac_coder", "fast", "-cutoff", "19100", str(sound)])
    samples = sp.check_output([ff, "-v", "error", "-nostdin", "-i", str(sound),
                               "-af", "aresample=192000", "-f", "f32le", "-"])
    peak = np.max(np.abs(np.frombuffer(samples, dtype="<f4")))
    if not 0.01 < peak < 0.9:
        raise ValueError(f"Unexpected peak after encoding {peak}")
    sp.check_call([ff, "-v", "error", "-nostdin", "-n", "-filter_complex_threads", "4",
                   "-framerate", "30", "-i", str(controls / "%05d.jpg"),
                   "-framerate", "30", "-i", str(folder / "%05d.jpg"), "-i", str(sound),
                   "-filter_complex", vidfilter, "-map", "[v]", "-map", "2:a",
                   "-c:v", "libx264", "-threads", "4", "-crf", "17", "-preset", "fast",
                   "-pix_fmt", "yuv420p", "-t", str(frames / 30), "-c:a", "copy",
                   "-movflags", "+faststart", "-metadata", "title=空灵岛 | 四式风轮", str(out)], cwd=base)
    print(f"{frames} frames, {frames / 30:.2f}s, {20 * np.log10(peak):.1f} dBTP, {out}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--controls", type=Path, help="InkReel.Controls output directory")
    parser.add_argument("--skills", type=Path, help="InkReel.Film output directory")
    parser.add_argument("--output", type=Path, help="new .mp4 path, defaults to Build/Photos")
    args = parser.parse_args()
    controls = sequence(args.controls, "Wheel")
    skills = sequence(args.skills, "Scrolls")
    out = (args.output or FRAMES / ("Combat-" + skills.name + ".mp4")).resolve()
    if out.suffix.lower() != ".mp4" or out.exists():
        parser.error("Choose an unused .mp4 path")
    out.parent.mkdir(exist_ok=True, parents=True)
    with tempfile.TemporaryDirectory(dir=out.parent, prefix="reel-") as scratch:
        make_reel(Path(scratch), controls, skills, out)


if __name__ == "__main__":
    main()
