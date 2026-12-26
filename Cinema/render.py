"""Render the 40 s prologue from the project's original canvas animation.
Python 3, playwright (Chromium or Chrome), numpy, imageio-ffmpeg.
Run from the Unity root. No network, imported artwork or music needed.
"""
from pathlib import Path
from playwright.sync_api import sync_playwright
import base64, os, sys, subprocess, concurrent.futures, wave
import numpy as np
import imageio_ffmpeg
src=Path(__file__).resolve().parent
work=src.parent/"Build"/"RainPrologue"
work.mkdir(parents=True, exist_ok=True)
target=src.parent/"Assets"/"StreamingAssets"/"RainPrologue.mp4"
fps=24
seconds=40
def draw(times,test):
    with sync_playwright() as p:
        opts={} if Path(p.chromium.executable_path).exists() else {"channel":"chrome"}
        b=p.chromium.launch(headless=True,**opts)
        try:
            page=b.new_page()
            page.add_script_tag(content=(src/"RainPrologue.js").read_text(encoding="utf8"))
            for idx in times:
                data=page.evaluate("([t,w])=>capture(t,w)",[idx/fps,640 if test else 1280])
                (work/(("look" if test else "frame")+f"{idx:04}.jpg")).write_bytes(base64.b64decode(data))
        finally:
            b.close()
def render(test):
    if test:
        draw([48,168,330,423,596,728,829,918],True)
    else:
        with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
            for result in [pool.submit(draw,range(i,fps*seconds,4),False) for i in range(4)]:
                result.result()

def sound():
    # Environmental effects only. Two wooden impacts, surf, thunder and
    # a single inharmonic bronze strike. No external recordings.
    hz=48000
    rng=np.random.default_rng(7027)
    t=np.arange(hz*seconds)/hz
    mix=np.zeros((len(t),2))
    def fade(a,b):
        x=np.clip((t-a)/(b-a),0,1)
        return x*x*(3-2*x)
    def noise(freq):
        knots=int(seconds*freq)
        return np.interp(t*freq,np.arange(knots),rng.standard_normal(knots))
    for side in range(2):
        mix[:,side]+=(.013*noise(420)+.022*noise(113)+.008*noise(3100))*(.45+.32*np.cos(t*.89+side*.73)+.3*fade(28,35))
        mix[:,side]+=.026*noise(15200)*(1-fade(4,5.3)+fade(16.5,18)-fade(19.2,20.7))
        mix[:,side]+=(noise(94)*.045+noise(415)*.012)*(fade(4.5,5.4)-fade(10,11.1))
    def emit(start,duration,fn,pan=.5):
        i=int(start*hz)
        x=np.arange(min(int(hz*duration),len(t)-i))/hz
        v=fn(x)*np.minimum(x*670,1)*np.minimum((x[-1]-x)*17,1)
        mix[i:i+len(x)]+=v[:,None]*np.array([np.sqrt(1-pan),np.sqrt(pan)])
    def tap(x):
        return .64*np.exp(-17*x)*(np.sin(1370*x)+.48*np.sin(2691*x)+.24*np.sin(5109*x))+.23*np.exp(-86*x)*rng.standard_normal(len(x))
    for start in [.86,1.86]:
        emit(start,.59,tap,.42)
        emit(start+.12,.75,lambda x:tap(x)*.18,.74)
    for start in [2.65,19.74]:
        rumble=noise(87)*.094+noise(189)*.025
        mix+=(rumble*(fade(start,start+.34)-fade(start+.5,start+2.8)))[:,None]
    def bronze(x):
        partials=[(213,.26,1.2),(438,.22,1.7),(559,.135,1.04),(996,.089,.67),(1894,.072,.28),(3071,.061,.16)]
        return sum(a*np.sin(2*np.pi*f*x)*np.exp(-x/decay) for f,a,decay in partials)
    emit(16.6,4.6,bronze)
    emit(16.88,3.4,lambda x:bronze(x)*.19,.88)
    for at in [5.14,6.42,9.99,11.24,27.25,30.17,33.68,36.84,37.46]:
        emit(at,.58,lambda x:.106*np.exp(-8*x)*np.sin(2*np.pi*(rng.uniform(590,1540)*x+720*x*x)),rng.uniform(.22,.82))
    mix*=(fade(0,.37)*fade(40,38.81))[:,None]
    with wave.open(str(work/"weather.wav"),"wb") as file:
        file.setparams((2,2,hz,0,"NONE","not compressed"))
        file.writeframes((32767*np.tanh(mix)).astype("<i2").tobytes())
def encode():
    sound()
    target.parent.mkdir(exist_ok=True)
    cmd=[imageio_ffmpeg.get_ffmpeg_exe(),"-nostdin","-loglevel","error","-y",
         "-framerate",str(fps),"-i",str(work/"frame%04d.jpg"),"-i",str(work/"weather.wav"),
         "-vf","scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p",
         "-color_primaries","bt709","-colorspace","bt709","-color_trc","bt709",
         "-frames:v",str(fps*seconds),"-c:v","libx264","-crf","24","-preset","slow",
         "-profile:v","baseline","-level:v","3.1","-bf","0","-g","48","-threads","6",
         "-x264-params","colorprim=bt709:transfer=bt709:colormatrix=bt709",
         "-bsf:v","h264_metadata=colour_primaries=1:transfer_characteristics=1:matrix_coefficients=1",
         "-c:a","aac","-b:a","128k","-movflags","+faststart",str(work/"encoded.mp4")]
    subprocess.run(cmd,check=True)
    os.replace(work/"encoded.mp4",target)
    print("Wrote",target,target.stat().st_size)
if __name__=="__main__":
    if "--test" in sys.argv:
        render(True)
    else:
        if "--encode" not in sys.argv:
            render(False)
        encode()
