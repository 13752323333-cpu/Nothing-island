"""Build a portable listening room from the same mastered clips Unity uses."""
from pathlib import Path
import json, re, subprocess as sp, wave, shutil, sys
from imageio_ffmpeg import get_ffmpeg_exe

ff=get_ffmpeg_exe()
bank=Path('Assets/Resources/Sound')
dest=Path(sys.argv[1] if len(sys.argv)>1 else 'Build/IslandSound')
dest.mkdir(parents=True,exist_ok=True)
# Use the journal's own east-to-north order for all eighteen outer shores.
rim=Path('Assets/Scripts/RimSurface.cs').read_text(encoding='utf8')
shores=re.findall(r'"([^"]+)"',re.search(r'string\[\]\s+Names\s*=\s*\{([^}]+)\}',rim)[1])
assert len(shores)==len(set(shores))==18
groups=[
('七座岛','雾杉岛 白桦岛 榕树岛 樱雨岛 红杉岛 枯海岛 藏潮岛','听得见吗 半封秋天 榕根系两岸 松开手的那刻 等你一起走 月下的另一面 藏在苇间','Fir Birch Banyan Cherry Redwood Mirage Cove'),
('七片海','候潮海 回声阶海 双生海沟 落英海 长灯海 镜渊 深苇海','第一次屏息 纸背的字 两股暖流 钥匙落下 留灯的人 同一片月光 门外的世界','Tide0 Tide1 Tide2 Tide3 Tide4 Tide5 Tide6'),
('云海','听风台 绯花屿 落泉岛 星轨庭 自由飞行','解开风绳 花瓣圆舞 等一场雨 遥远的引力 随云鳐远行','Wind Petal Spring Orbit Drift'),
('悬空花园','低空一庭 低空二庭 低空三庭 低空四庭 低空五庭 低空六庭 低空七庭','谷上微风 废水道的倒影 翎羽 白石上的影子 蜜色黄昏 常春藤 云边的泉眼','G0 G1 G2 G3 G4 G5 G6'),
('高空花庭','晨露庭 金穗庭 碧波庭 晚霞庭 星砂庭 紫藤庭 月白庭','日光落进玻璃 飞过麦浪 水平线之外 晚风的指尖 远方来信 一夜紫藤 回声里的家','G7 G8 G9 G10 G11 G12 G13'),
('十八远屿',' '.join(shores),'第一束光 顺流 没有寄出的画 山脊上的信号 青苔绒毯 静静靠岸 风筝与山 留在指尖 穿云 天边的灯 折纸船 逆光的花 落日余温 夜航图 心事沉入海底 一枚月牙 快到家了 重逢之前',' '.join(f'Rim{i}' for i in range(len(shores)))),
('环境声','树林 湖畔 浅溪 叠瀑 深海 高空 夜色 雨幕','林梢的风 水拍石岸 白桦溪流 落水飞沫 水下暗流 高空气流 草虫 叶上雨','Boughs Lapping Brook Cascade Abyss Thermal Crickets Shower')]
effects=dict(zip('Finch Frog Swift Flap Nose Fawn Hare Owl Fox Bee Whales Shoal Wings Ripple Splash Bubbles Leaves Grass Bark Rock Litter Paper Axle Cloth Keys Drops Clock Ceramic Fire String Quill Swoop Chop'.split(),
                 '蓝尾雀 苔蛙 雨燕 振翅 刺猬 幼鹿 小兔 月眼鸮 赤尾狐 蜜蜂 鲸鸣 鱼群 大翼 涟漪 入水 气泡 拂叶 草地 木板 石面 落叶 翻页 木轴 衣料 钥匙 水滴 钟机 瓷器 火苗 拨弦 书写 掠风 采摘'.split()))
effects.update(Stroke='水下划动',Oar='船桨',Shutter='相机快门',Drum='小雷鼓',Twig='枯枝',Thunder='远雷',
               Soil='泥土小径',Rigging='帆索',Bamboo='竹风铃',Chimes='铜风铃',Hoof='鹿蹄')
effects.update(Mantle='月冠水母收伞',Dart='琥珀蝶鱼转向',Dorsal='双尾海马振鳍',Ray='飞花鳐展翼',
               Turtle='灯背海龟划水',Fluke='星纹鲸摆尾',Reed='苇叶鱼甩尾')
effects.update(InkCrag='裂岳狻猊',InkGale='逐岚鸮',InkReef='沉潮鲛',
               BladeCast='听松出剑',LanceCast='分潮突刺',TwinCast='归燕合斩',MaulCast='暮钟挥锤',
               ArrowCast='月弦离弦',FanCast='寄风展扇',CaneCast='照竹鸣杖',
               ShieldClasp='格挡',TrueClasp='精准格挡',ShellRupture='墨甲碎裂',SharpHit='击中墨影',MaulHit='重锤命中')
near=[
('林间生灵','Finch Swift Flap Owl Frog Bee Hare Nose Fox Fawn Hoof'),
('海洋生灵','Mantle Dart Dorsal Ray Turtle Fluke Reed Shoal Whales'),
('脚步与草木','Grass Leaves Litter Twig Bark Rock Soil Chop'),
('风雨与行舟','Wings Swoop Thunder Drops Splash Bubbles Stroke Ripple Oar Rigging'),
('手边的物件','Cloth Paper Quill Keys Shutter Ceramic Clock Axle Fire String Drum Bamboo Chimes'),
('巨墨与交锋','InkCrag InkGale InkReef BladeCast LanceCast TwinCast MaulCast ArrowCast FanCast CaneCast SharpHit MaulHit ShieldClasp TrueClasp ShellRupture')]
order=[key for _,ids in near for key in ids.split()]
assert len(order)==len(set(order)) and set(order)==set(effects)
def render(source):
    name=source.stem
    wav=dest/(name+'.wav')
    mp3=dest/(name+'.mp3')
    if not wav.exists() or wav.stat().st_mtime<source.stat().st_mtime:
        if source.suffix=='.wav':shutil.copy2(source,wav)
        else:sp.run([ff,'-loglevel','error','-y','-i',str(source),'-c:a','pcm_s16le',str(wav)],check=True)
    with wave.open(str(wav)) as a:
        seconds=a.getnframes()/a.getframerate()
    if not mp3.exists() or mp3.stat().st_mtime<wav.stat().st_mtime:
        sp.run([ff,'-loglevel','error','-y','-i',str(wav),'-c:a','libmp3lame','-q:a','2',str(mp3)],check=True)
    result=sp.check_output([ff,'-loglevel','error','-i',str(mp3),'-ar','8000','-ac','1','-f','s16le','-'])
    assert abs(len(result)/16000-seconds)<.08,(name,seconds)
    return seconds
tracks=[]
for g,(title,places,names,ids) in enumerate(groups):
    for i,(place,name,asset) in enumerate(zip(places.split(),names.split(),ids.split(),strict=True)):
        seconds=render(bank/('World' if g==len(groups)-1 else 'Score')/(asset+'.ogg'))
        tracks.append([g,place,name,asset,seconds])
    print('group',g,len(tracks),flush=True)
for g,(_,ids) in enumerate(near,len(groups)):
    for key in ids.split():
        for i,f in enumerate(sorted((bank/'Foley').glob(key+'[0-9]*.wav'))):
            tracks.append([g,effects[key],'第 '+str(i+1)+' 种',f.stem,render(f)])
assert len(tracks)==len({t[3] for t in tracks})==len(list(bank.rglob('*.ogg')))+len(list(bank.rglob('*.wav')))
print(len(tracks),'clips')
template=Path(__file__).with_name('album.html').read_text(encoding='utf8')
data=json.dumps(dict(names=[g[0] for g in groups+near],tracks=tracks),ensure_ascii=False)
(dest/'index.html').write_text(template.replace('/*DATA*/null',data),encoding='utf8')
