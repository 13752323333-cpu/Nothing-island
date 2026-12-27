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

def shots(name,windows):
    x=pcm(name,1)
    for i,(start,end) in enumerate(windows):
        s=x[round(start*rate):round(end*rate)].copy()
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
if __name__=='__main__':
    if len(sys.argv)<2:
        raise SystemExit('Usage: python Audio/prepare.py MASTERS [OUTPUT [NAME ...]]')
    masters=Path(sys.argv[1])
    if len(sys.argv)>2: root=Path(sys.argv[2])
    selection=sys.argv[3:] or score+loops+list(cuts)
    for name in selection:
        if name in cuts: shots(name,cuts[name])
        else: loop(name,name in score)
