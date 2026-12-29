"""Prepare the selected Sound takes. Python 3, numpy and imageio-ffmpeg.
Run from the project root with the path to the private WAV directory.
A second output directory may be supplied for review. Never writes to the masters.
"""
from pathlib import Path
import sys, subprocess, wave, re
import numpy as np
from imageio_ffmpeg import get_ffmpeg_exe

ff = get_ffmpeg_exe()
root = Path('Assets/Resources/Sound')
rate = 48000
score = 'Fir Birch Banyan Cherry Redwood Mirage Cove Wind Petal Spring Orbit Drift'.split()
score += ['G'+str(i) for i in range(14)]
score += ['Tide'+str(i) for i in range(7)]
score += ['Rim'+str(i) for i in range(18)]
loops = 'Boughs Lapping Brook Cascade Abyss Thermal Crickets Shower'.split()
stereo = {'Boughs', 'Abyss', 'Thermal', 'Crickets', 'Shower'}

def pcm(name, channels=2):
    raw = subprocess.check_output([ff, '-loglevel','error','-i',str(masters/(name+'.wav')),
        '-af','highpass=f=32', '-ac',str(channels), '-ar',str(rate), '-f','f32le','-'])
    return np.frombuffer(raw,dtype='<f4').reshape(-1,channels).copy()

def db(x):
    return 20*np.log10(np.maximum(x,1e-8))

def loudness(x):
    proc = subprocess.run([ff,'-hide_banner','-f','f32le','-ar',str(rate),'-ac',str(x.shape[1]),
        '-i','-','-af','ebur128=framelog=verbose','-f','null','-'],input=x.astype('<f4').tobytes(),stderr=subprocess.PIPE,check=True)
    return float(re.findall(rb'I:\s+([-0-9.]+) LUFS',proc.stderr)[-1])

def level(x,target,oneshot=False):
    # Normalize by integrated level for beds and active 60 ms energy for short transients.
    if oneshot:
        n=min(len(x),rate*60//1000)
        energy=np.cumsum(np.r_[0.,np.mean(x*x,axis=1)],dtype=np.float64)
        rms=db(np.sqrt(np.max(energy[n:]-energy[:-n])/n))
    else:
        rms=loudness(x)
    gain=target-rms
    # Round only transient outliers. Avoid turning down a whole forest
    # recording to accommodate a single drop hitting a leaf.
    scaled=x*(10**(gain/20))
    if oneshot:
        return scaled*min(1,.78/abs(scaled).max())
    cap=.50
    mag=abs(scaled)
    over=mag>cap
    scaled[over]=np.sign(scaled[over])*(cap+.28*np.tanh((mag[over]-cap)/.28))
    return scaled

def loop(name,music):
    x=pcm(name,2 if music or name in stereo else 1)
    # Trim any dead pre/post-roll before crossfading. Rotate through the overlap
    # so the wrap is between two originally consecutive PCM samples.
    if music:
        active=np.flatnonzero(np.max(np.abs(x),axis=1)>np.max(abs(x))*.004)
        x=x[max(0,active[0]-rate//8):active[-1]+rate//4]
        # Shorten two mid-piece silences without touching the release or
        # the next attack. Only splice at the original room-noise floor.
        rests={'Mirage':(60.9,65.0),'Orbit':(58.7,61.3)}
        if name in rests:
            left,right=[round(t*rate) for t in rests[name]]
            width=round(rate*.035)
            assert np.max(abs(x[left:right+width]))<.001, name
            a=np.linspace(0,1,width,dtype='f')[:,None]
            x[left:left+width]=(1-a)*x[left:left+width]+a*x[right:right+width]
            x=np.concatenate([x[:left+width],x[right+width:]])
    n=int(rate*(1.15 if music else 2.1))
    a=np.linspace(0,np.pi/2,n,dtype='f',endpoint=True)[:,None]
    x[:n]=x[-n:]*np.cos(a)+x[:n]*np.sin(a)
    x=level(x[:-n],-20 if music else -22)
    out=root/('Score' if music else 'World')/(name+'.ogg')
    out.parent.mkdir(exist_ok=True,parents=True)
    subprocess.run([ff,'-v','error','-y','-f','f32le','-ar',str(rate),'-ac',str(x.shape[1]),
        '-i','-','-map_metadata','-1','-c:a','libvorbis','-q:a','8' if music else '6',str(out)],
        input=x.astype('<f4').tobytes(),check=True)
    print(name, 'seconds %.2f LUFS %.1f peak %.1f'%(len(x)/rate,loudness(x),db(abs(x).max())),flush=True)

# Pairs of close-miked takes. Each layer has two source intervals (seconds),
# playback speed, relative weight and onset delay (seconds). Trim the quiet
# gaps before aligning transients. Never use cast sounds as contact receipts.
combat={
    'InkCrag': [('Crag',(0,1.32),(1.82,3.49),.86,1,0)],
    'InkGale': [('Gale',(0,1.25),(1.81,3.25),.78,1,0)],
    'InkReef': [('Reef',(0,1.32),(1.83,3.57),.94,1,0)],
    'BladeCast': [('Edge',(.08,.68),(1.26,1.93),.71,1,0),
                  ('Weight',(2.47,3.39),(3.72,4.71),1,.32,0)],
    'LanceCast': [('Edge',(2.49,3.25),(3.73,4.65),.98,.88,.036),
                  ('Willow',(.12,.94),(2.01,2.85),.68,.53,0)],
    'TwinCast': [('Weight',(0,.69),(1.21,1.89),1,1,0)],
    'MaulCast': [('Weight',(2.43,3.45),(3.66,4.76),.81,1,0)],
    'ArrowCast': [('Yew',(0,1.14),(1.59,2.95),.92,1,0),
                  ('Edge',(.08,.68),(1.26,1.93),.95,.31,.044)],
    'FanCast': [('Ranged',(.10,.72),(3.64,4.4),.71,.75,.02),
                ('Weight',(0,.69),(1.22,1.8),.71,.75,0)],
    'CaneCast': [('Willow',(.1,.95),(2,2.86),.78,.79,0),
                 ('Willow',(.1,.95),(.1,.95),.61,.42,.047)],
    'ShieldClasp': [('Guard',(0,1.02),(1.57,2.92),.72,1,0),
                    ('Contact',(2.43,3.52),(3.69,4.74),1,.65,0)],
    'TrueClasp': [('Impact',(0,.85),(0,.9),1,1,0),
                  ('Guard',(0,1.02),(1.57,2.92),.97,.58,.027)],
    'ShellRupture': [('Impact',(1.22,2.12),(2.42,3.36),.66,1,0),
                     ('Contact',(2.45,3.45),(3.68,4.65),.87,.62,0),
                     ('Impact',(2.47,3.4),(3.73,4.73),.9,.47,.121)],
    'SharpHit': [('Contact',(0,.78),(1.18,2),.78,1,0),
                 ('Guard',(1.62,2.83),(0,.96),.93,.29,.012)],
    'MaulHit': [('Contact',(2.46,3.51),(3.73,4.68),.71,1,0),
                ('Contact',(1.17,2),(.03,.8),.58,.41,.02)]
}

def combat_take(name,index):
    layers=[]
    for master,left,right,speed,gain,delay in combat[name]:
        a,b=(left,right)[index]
        x=pcm(master,1)[round(a*rate):round(b*rate),0]
        peak=np.max(abs(x))
        assert peak>.001, (name,master,index)
        active=np.flatnonzero(abs(x)>.018*peak)
        x=x[max(0,active[0]-480):active[-1]+3840]
        x=np.interp(np.arange(0,len(x),speed),np.arange(len(x)),x)
        x[:120]*=np.linspace(0,1,120)
        x[-1440:]*=np.linspace(1,0,1440)
        layer=level(x[:,None],-14,True)[:,0]
        layers.append(np.pad(layer*gain,(round(delay*rate),0)))
    y=np.zeros(max(map(len,layers)))
    for layer in layers:y[:len(layer)]+=layer
    # Give the hollow bamboo a short resonant tail excited by the strike.
    # The staff never uses a monster call, even in the distance.
    if name=='CaneCast':
        t=np.arange(round(rate*.34))/rate
        impulse=sum(np.sin(2*np.pi*f*t) for f in (681,1267,2164))*np.exp(-t*17)
        n=len(y)+len(t)-1
        tail=np.fft.irfft(np.fft.rfft(y,n)*np.fft.rfft(impulse,n),n)
        y=np.pad(y,(0,len(t)-1))+.38*level(tail[:,None],-14,True)[:,0]
    if name=='ShieldClasp':
        # Leave the high metallic ring to the perfect block.
        y=np.convolve(y,np.hanning(19)/9,mode='same')
    # Align the moving edge with the anticipation, before collision. The
    # hammer has a deliberately later swing than the two short blades.
    limits={'BladeCast':.104,'LanceCast':.091,'TwinCast':.068,'MaulCast':.15,
            'FanCast':.1,'CaneCast':.1,'TrueClasp':.05,'ShieldClasp':.06,
            'SharpHit':.04,'MaulHit':.052,'ShellRupture':.058}
    if name in limits:
        amplitude=np.abs(y)
        first=np.argmax(amplitude>=.15*max(amplitude))
        peak=np.argmax(np.convolve(y*y,np.ones(384),mode='same'))
        skip=max(0,min(first-240,peak-round(rate*limits[name])))
        y=y[skip:]
        y[:288]*=np.linspace(0,1,288)
    return np.tanh(1.6*y[:,None])

def shots(name,windows):
    x=None if name in combat else pcm(name,1)
    for i,(start,end) in enumerate(windows):
        s=combat_take(name,i) if name in combat else x[round(start*rate):round(end*rate)].copy()
        assert len(s)>rate*.04 and np.max(abs(s))>1e-5, name
        # Keep the attack responsive and preserve the tail after the last audible sample.
        nz=np.flatnonzero(abs(s[:,0])>np.max(abs(s))*.027)
        s=s[max(0,nz[0]-576):nz[-1]+4800]
        s[:180]*=np.linspace(0,1,180)[:,None]
        n=min(len(s)//4,round(.068*rate))
        s[-n:]*=np.linspace(1,0,n)[:,None]
        s=level(s,-16,True)
        out=root/'Foley'/(name+str(i)+'.wav')
        out.parent.mkdir(exist_ok=True,parents=True)
        with wave.open(str(out),'wb') as w:
            w.setparams((1,2,rate,0,'NONE','not compressed'))
            w.writeframes(np.rint(s*32767).astype('<i2').tobytes())

cuts = {
    # Motion in the water, kept separate from the whale voices and shoal.
    'Mantle':[(0,.57),(1.58,2.45),(3.18,3.91),(4.78,5.56)],
    'Dart':[(.01,1.43),(1.56,2.88),(3.81,5.3)],
    'Dorsal':[(.88,2.04),(4.21,5.84),(7.88,8.85)],
    'Ray':[(.06,2.21),(6.09,8.36)],
    'Turtle':[(.04,1.08),(2.63,3.84),(6.57,7.62)],
    'Fluke':[(.17,2.38),(4.37,6.78)],
    'Reed':[(.26,.91),(3.19,4.03),(7.02,7.83)],
    'Thunder':[(4.5,11.56)],
    'Stroke':[(0,1.35),(3.69,4.91),(7.31,8.47)],
    'Oar':[(.65,2.15),(4.46,5.77),(8.05,9.55)],
    'Shutter':[(0,.57)], 'Drum':[(0,1.22)],
    'Twig':[(.96,2.07),(3.35,4.56)],
    'Soil':[(.01,.45),(1.18,1.72),(2.32,2.66),(3.27,3.76),(4.35,4.79),(6.34,6.79),(7.34,7.84)],
    'Rigging':[(.16,2.49),(3.72,6.79)],
    'Bamboo':[(.24,2.55),(2.88,4.25),(4.57,5.75),(6.79,8.65)],
    'Chimes':[(.29,2.34),(2.37,4.22),(4.24,7.6)],
    'Hoof':[(.63,1.27),(2.23,2.72),(3.54,4.13),(5.12,5.81),(6.51,7.18)],
    'Axle':[(3.4,4.93)], 'Clock':[(.12,1.18),(2.13,3.13)],
    'Ceramic':[(.54,1.62),(3.71,4.63)],
    'Fire':[(1.57,3.14),(4.29,5.91),(6.19,7.77),(11.8,13.04)],
    'String':[(0,4.57)], 'Quill':[(.67,1.74),(1.72,2.76),(4.22,5.33),(5.36,6.22)],
    'Swoop':[(.33,1.15)],
    'Chop':[(.03,.48),(1.06,1.56),(1.64,2.05),(2.06,2.74),(4.46,4.93)],
    'Finch':[(.02,1.72),(3.82,5.32),(6.24,7.72)],
    'Swift':[(.06,1.34),(3.77,5.22)],
    'Frog':[(0,.85)], 'Flap':[(0,.62),(2.69,3.43),(5.5,6.45)],
    'Nose':[(.06,.65),(1.68,2.45),(3.08,3.75)],
    'Fawn':[(.5,1.86)], 'Hare':[(2.26,3.41),(3.85,4.74),(4.76,5.67)],
    'Fox':[(.63,1.43),(3.68,4.76),(5.65,6.64)],
    'Owl':[(.7,2.48),(4.25,6.04)],
    'Bee':[(1.44,5.72)], 'Whales':[(.49,3.82),(5.71,9.44)], 'Shoal':[(0,1.12)],
    'Wings':[(.12,1.04),(1.88,2.99),(3.94,5.13),(6,7.04)],
    'Bubbles':[(1.05,3.1)], 'Splash':[(.94,3.45)],
    'Ripple':[(0,1.12),(2.36,3.95),(5.86,7.26)],
    'Leaves':[(.22,1.15),(1.27,2.12),(3.55,4.81),(7,8.29)],
    'Grass':[(1.32,1.94),(2.46,3.14),(3.52,4.17),(4.49,5.12),(5.56,6.17),(6.66,7.28)],
    'Bark':[(.26,.84),(1.17,1.8),(2.24,2.91),(3.3,4),(4.24,4.87)],
    'Rock':[(.4,.9),(1.41,2),(2.5,3),(4.72,5.33),(5.8,6.3)],
    'Litter':[(.13,.66),(.8,1.4),(2.24,2.78),(2.88,3.41),(4.16,4.7),(5.47,6.05)],
    'Paper':[(1.89,3.47),(4.29,5.7)],
    'Cloth':[(.28,1.41),(2.68,3.46),(3.62,4.43),(5.14,6.29)],
    'Keys':[(.18,.76),(1.64,2.43),(3.79,4.37),(6.05,6.74)],
    'Drops':[(.91,1.52),(2.91,3.52),(4.91,5.52),(6.92,7.61),(7.92,8.62)],
}
# The two named takes appear in the bank and the listening room just like
# the single-source cuts. Their first layer supplies the reference ranges.
cuts.update({name:layers[0][1:3] for name,layers in combat.items()})

if __name__=='__main__':
    if len(sys.argv)<2:
        raise SystemExit('Usage: python Audio/prepare.py MASTERS [OUTPUT [NAME ...]]')
    masters=Path(sys.argv[1])
    if len(sys.argv)>2: root=Path(sys.argv[2])
    selection=sys.argv[3:] or score+loops+list(cuts)
    for name in selection:
        if name in cuts: shots(name,cuts[name])
        else: loop(name,name in score)
