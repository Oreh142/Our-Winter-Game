"""Original offline audio for Vysota. No source recordings or sample libraries."""
from pathlib import Path
import numpy as np
import scipy.signal as sig
import soundfile as sf
import subprocess
from math import pi
sr=32000
tau=2*pi
base=Path(__file__).resolve().parent/'Audio'
base.mkdir(exist_ok=True)
rng=np.random.default_rng(92817)
R=rng.uniform
def T(seconds): return np.arange(round(seconds*sr),dtype='f')/sr
def fl(x,lo=0,hi=0,order=2):
    if lo and hi:
        return sig.sosfilt(sig.butter(order,[lo,hi],btype='bandpass',fs=sr,output='sos'),x,axis=0).astype('f')
    return sig.sosfilt(sig.butter(order,lo or hi,btype='highpass' if lo else 'lowpass',fs=sr,output='sos'),x,axis=0).astype('f')
def noise(t,lo=0,hi=0):
    x=rng.standard_normal(t.shape,dtype='f')
    if lo or hi: x=fl(x,lo,hi)
    return x/max(1e-8,np.std(x))
def sine(hz,t,phase=0): return np.sin((tau*hz)*t+phase)
def glide(freq):
    return np.sin(np.cumsum(np.asarray(freq,dtype='d'))*tau/sr).astype('f')
def hz(midi): return 440*2**((midi-69)/12)
def decay(t,attack,sustain):
    return (1-np.exp(-t/attack))*np.exp(-t/sustain)
def shape(t,a,r):
    return np.sin(np.clip(t/a,0,1)*pi*.5)**2*np.sin(np.clip((t[-1]-t)/r,0,1)*pi*.5)**2
def mix(out,x,when=0,gain=1,pan=0,loop=False):
    if out.ndim>1 and x.ndim==1: x=x[:,None]*np.sqrt([[1-pan,1+pan]]).astype('f')
    k=round(when*sr)
    if loop: k=k%len(out)
    if k<0: x=x[-k:]; k=0
    n=min(len(x),len(out)-k)
    if n>0: out[k:k+n]+=x[:n]*gain
    if loop and n<len(x): out[:len(x)-n]+=x[n:]*gain
def room(x,radius=2,wet=.2,loop=False):
    channels=1 if x.ndim==1 else x.shape[1]
    t=T(radius)
    y=x.copy().reshape(len(x),channels)
    for c in range(channels):
        h=noise(t,115,3500)*shape(t,.06,.15)*np.exp(-6*t/radius)
        h/=np.sqrt(h@h)
        a=y[:,c]-np.mean(y[:,c])
        v=sig.oaconvolve(a,h)
        y[:,c]+=v[:len(y)]*wet
        if loop: y[:len(v)-len(y),c]+=v[len(y):]*wet
    return y.reshape(x.shape)
def save(name,x,rms=.115,peak=.83,loop=False):
    x=x-np.mean(x,axis=0)
    if not loop:
        ramp=min(len(x)//4,int(sr*.008))
        x[:ramp]*=np.linspace(0,1,ramp).reshape([-1]+[1]*(x.ndim-1))
        ramp=min(len(x)//4,int(sr*.045))
        x[-ramp:]*=np.linspace(1,0,ramp).reshape([-1]+[1]*(x.ndim-1))
    x*=rms/max(1e-8,np.sqrt(np.mean(x*x)))
    x=peak*np.tanh(x/peak)
    out=base/(name+('.ogg' if loop else '.wav'))
    if loop:
        subprocess.run(['ffmpeg','-nostdin','-loglevel','error','-f','f32le','-ar',str(sr),'-ac',str(1 if x.ndim==1 else x.shape[1]),'-i','pipe:0','-c:a','libvorbis','-q:a','6','-y',str(out)],input=x.astype('<f4').tobytes(),check=True)
    else:
        sf.write(out,x,sr)
    print(name,round(len(x)/sr,3),round(20*np.log10(np.sqrt(np.mean(x*x))),2),'dB RMS',round(np.amax(abs(x)),3),flush=True)
def blend_last(x,seconds=1):
    n=round(seconds*sr)
    y=x[:-n].copy()
    a=np.linspace(0,pi/2,n,dtype='f').reshape([-1]+[1]*(x.ndim-1))
    y[:n]=np.sin(a)*y[:n]+np.cos(a)*x[-n:]
    return y
