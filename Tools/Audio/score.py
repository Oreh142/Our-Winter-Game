"""Cloud Call Signs / 48 measures in D minor. Original composition for Vysota State Farm."""
from dsp import *

# Bass, shell voicing (low to high). The lead floats over the held 7ths and 9ths.
chords={
    'd': (38,[53,57,60,64]), 'b':(34,[53,57,62,65]), 'f':(41,[53,57,60,64]),
    'fa':(33,[53,57,60,65]), 'ce':(40,[52,55,60,62]), 'c':(36,[52,55,60,62]),
    'c7':(36,[53,55,58,62]), 'g':(31,[50,53,57,58]), 'A':(33,[52,55,57,61]),
    'as':(33,[52,55,57,62]), 'a':(33,[52,55,60,64]), 'e':(40,[50,55,58,62]),
    'df':(41,[53,57,60,62]), 'da':(33,[50,53,57,64]), 'bg':(31,[53,58,62,65]),
    'd6':(38,[53,57,59,62]), 'gm':(43,[53,58,62,69]), 'ba':(34,[53,57,60,62])
}
harmony=[
    'd b fa c d fa g as',
    'd ba fa c e df b A',
    'f ce d a b fa g c7',
    'gm da b d6 bg df e as',
    'd b fa c d fa g A',
    'b a g da e ba as A'
]
# Occasional breath marks, pickups crossing bar lines, harmony slipping under held notes.
lead=[
 ['.5:69 1.5:72 2:76', '1:74 2.5:69 3:65','0:72 2:69 3:67','0:64 3.5:67',
  '0:69 1:72 1.5:76 3:77','0:72 2:69','0:70 1.5:69 2:67 3:65','0:64 2:62'],
 ['0:65 .75:69 1.5:72 3:76','0:74 1.75:72 2:69 3.5:65','0:69 1:72 2:77','0:76 1.5:74 3:72',
  '0:70 1:67 2.5:64 3:67','0:69 2:65 3:62','0:65 1.5:69 3:70','0:69 1.5:64 2:61 3.5:64'],
 ['0:69 1:72 2:76 3:79','0:79 1.5:76 2:74 3:72','0:77 1:76 2:74 3.5:69','0:72 1.5:69 2:67',
  '0:65 1:69 2:74 3:77','0:76 1:72 2:69 2.5:67 3:65','0:70 1.5:69 2:67 3:62','0:65 1.5:67 3:70'],
 ['2:74','1:69 2:65','0:62 3.5:69','0:71 1.5:69 2:65',
  '.5:70 2.5:69','0:65 1.5:62','0:64 2:67 3:70','0:69 2:64 3.5:67'],
 ['0:69 1.5:72 2:76 3.5:77','0:74 1.5:72 2.5:69 3:65','0:72 2:69 2.75:67 3:65','0:64 1.5:62 2:60 3:64',
  '0:65 1:69 1.5:72 2:76 3:77','0:81 1:79 1.5:77 2:72','0:74 1:70 2:69 3:67','0:64 1.5:67 2:69 3:73'],
 ['0:74 1:72 2:69 3:65','0:64 2.5:60 3:64','0:65 1:67 2.5:62','1:65 2:69',
  '0:70 1.5:67 2:64','0:65 2:62','0:64 2:62','0:61 1.5:64']
]
beat=.75
duration=48*4*beat
out=np.zeros((round(sr*duration),2),dtype='f')
def time(b):
    return b*beat+.035*np.sin(tau*b/8)+.06*np.sin(tau*b/32)
def note(at,n,timbre,level,pan=0,length=2):
    f=hz(n)*R(.9985,1.0015)
    if timbre=='felt':
        t=T(3.8)
        # A felt-covered tine, a second slightly lower string and the mechanical action.
        tone=tau*f*t+.009*np.sin(tau*4.5*t)+.08*(1-np.exp(-65*t))
        attack=decay(t,.004,.02)
        a=(1-np.exp(-t/.008))*np.exp(-t*R(.8,1.2))
        x=.7*np.sin(tone+.27*np.sin(tone*2.003)*np.exp(-4*t))
        x+=.36*np.sin(tone*R(.9952,.9972))
        x+=.21*np.sin(2.002*tone)*np.exp(-1.8*t)+.13*np.sin(3.007*tone)*np.exp(-3*t)
        x=x*a*shape(t,.012,.52)+.038*noise(t,310,1850)*attack
    if timbre=='pad':
        t=T(length+2.1)
        offset=R(0,tau)
        ph=tau*f*t+.16*sine(.23,t,offset)+.027*sine(4.5,t)
        x=.48*np.sin(ph)+.34*np.sin(ph*.995+offset)+.33*np.sin(ph*1.0045-offset)
        x+=.19*np.sin(2*ph+offset)+.12*np.sin(3.001*ph-offset)+.065*np.sin(4*ph+offset)
        x*=shape(t,R(.73,1.25),2.1)*(.84+.16*sine(.42,t,offset))
    if timbre=='bass':
        t=T(length+.9)
        ph=tau*f*t+.055*sine(3,t)
        x=np.sin(ph)+.49*np.sin(2*ph)*np.exp(-.55*t)+.25*np.sin(3*ph+.4)*np.exp(-.9*t)
        x*=shape(t,.105,.95)*np.exp(-.32*t)
    if timbre=='reed':
        t=T(length+.85)
        ph=tau*f*t+.12*sine(4.1,t)*np.minimum(1,t*1.5)+.21*sine(.54,t)
        x=np.sin(ph)+.23*np.sin(2*ph)+.095*np.sin(3*ph)-.10*np.sin(4*ph)
        x*=shape(t,.29,.87)*(.83+.17*sine(1.8,t))
    if timbre=='chime':
        t=T(3.6)
        ph=tau*f*t+.05*sine(5.3,t)
        x=(np.sin(ph)+.18*np.sin(2.756*ph)*np.exp(-3*t)+.12*np.sin(3.992*ph)*np.exp(-1.8*t))
        x*=decay(t,.005,.85)*shape(t,.013,.55)
    mix(out,x,time(at)+R(-.027,.026),level*R(.92,1.06),pan,True)
def pulse(b,vol):
    t=T(.68)
    x=glide(62+42*np.exp(-32*t))*decay(t,.008,.117)
    mix(out,x,time(b)+.015,vol,0,True)
def brush(b,vol):
    t=T(.43)
    x=noise(t,350,3200)*decay(t,.025,.053)*shape(t,.02,.15)
    mix(out,x,time(b)+R(-.013,.035),vol,R(-.42,.42),True)

for page,line in enumerate(harmony):
    for bar,label in enumerate(line.split()):
        b=page*32+bar*4
        bass,shell=chords[label]
        level=[.7,.88,1,.63,.96,.65][page]
        for i,n in enumerate(shell):
            note(b+R(-.21,.16),n,'pad',level*.18,-.61+.38*i,3)
        note(b,bass,'bass',.54*level)
        if page in [1,2,4] or (page==0 and bar>=4):
            note(b+2.5,bass+12,'bass',.23*level,length=.6)
            note(b+.5,shell[1],'felt',.26,-.32)
            note(b+1.5,shell[2],'felt',.25,-.25)
            note(b+2,shell[0],'felt',.32,-.32)
            note(b+3.5,shell[(bar%3)+1],'felt',.23,-.31)
        elif page!=3:
            note(b+.02,shell[0],'felt',.38,-.14)
            note(b+1.5,shell[2],'felt',.20,-.33)
        for tok in lead[page][bar].split():
            k,m=tok.split(':')
            beatIndex=float(k)
            note(b+beatIndex,int(m),'felt',(.72 if beatIndex==0 else .61)*(.86+.15*level),.13)
        if page in [1,2,4]:
            pulse(b,.26)
            if bar!=7:
                pulse(b+2.5,.19)
                brush(b+1,.093)
                brush(b+3,.12)
            if page in [2,4]:
                for j in range(4): brush(b+j+.5,.046)
        if page in [2,3,4]:
            note(b,shell[(bar%3)],'reed',.163,-.43,1.38)
            note(b+2,shell[1 if bar%2==0 else 3],'reed',.15,-.35,1.21)
        if page in [0,2,4,5] and bar in [1,3,6]:
            note(b+2.5,shell[-1]+12,'chime',.128,.63)
            note(b+3,shell[1]+12,'chime',.106,.47)
        if page==3:
            note(b+.4,shell[0]+12,'chime',.16,.25)
            note(b+1.75,shell[1]+12,'chime',.134,.37)
            note(b+2.25,shell[3]+12,'chime',.128,.42)
print('notes ready',flush=True)
# Tape echo and chamber. Circular convolution carries the final chord into the opening.
for offset,amount in [(.5625,.115),(1.125,.062),(1.6875,.025)]:
    out+=amount*np.roll(out[:,::-1],round(sr*offset),axis=0)
out=room(out,3.7,.286,True)
t=T(duration)
for channel in range(2):
    delay=sr*(.00064*sine(41/duration,t)+.00011*sine(379/duration,t)+.000038*sine(773/duration,t,channel))
    at=np.arange(len(t))+delay
    ix=np.floor(at).astype('i')
    frac=(at-ix).astype('f')
    x=out[:,channel]
    out[:,channel]=x[ix%len(x)]*(1-frac)+x[(ix+1)%len(x)]*frac
    out[:,channel]+=.0027*noise(t,200,5600)
def tape(x):
    n=sr
    a=np.concatenate((x[-n:],x),axis=0)
    return fl(fl(a,lo=38),hi=5350)[n:]
out=tape(out)
save('Signals',out,.145,.82,True)
