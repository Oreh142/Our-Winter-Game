"""Foley, coarse field recordings synthesized from noise and resonant modes; no imports."""
from dsp import *
def layer(n,stereo=False):
    t=T(n)
    return t,np.zeros((len(t),2) if stereo else (len(t),),dtype='f')
def bell(f,sec):
    t=T(sec)
    x=t*0
    for ratio,a,tau in [(1,.8,.42),(1.005,.28,.24),(2.013,.34,.23),(2.745,.18,.15),(3.8,.17,.16),(5.08,.06,.12)]:
        x+=a*sine(f*ratio,t)*decay(t,.004,sec*tau)
    return x*shape(t,.003,.14)
def strike(f,d,sec=.22):
    t=T(sec)
    x=sine(f,t)*decay(t,.001,d)+.38*sine(f*1.68,t)*decay(t,.001,d*.61)
    x+=.24*noise(t,185,1500)*decay(t,.002,d*.47)
    return x*shape(t,.002,.044)
def chirp(f0,f1,sec):
    t=T(sec)
    ff=f0+(f1-f0)*np.sin((t/sec)*pi*.5)+15*sine(17,t)
    return (glide(ff)+.27*glide(ff*2))*shape(t,sec*.22,sec*.55)
for night in [False,True]:
    t,out=layer(49,True)
    bed=noise(t,93,705)*.50+noise(t,57,192)*.46+noise(t,300,1520)*.15
    for j in range(2):
        motion=1+.24*sine(.13,t,j*.6)+.21*sine(.081,t,2+j*.4)+.16*sine(.33,t,4)
        out[:,j]+=.26*(bed+noise(t,75,380)*.27)*motion
        out[:,j]+=.045*noise(t,670,3730)*(1+.66*sine(.072,t,2+j)+.16*sine(.34,t))
        out[:,j]+=.038*sine(146.83,t,.21*sine(.47,t)+j*.51)*motion
    for i in range(17):
        q=T(R(.75,2.4))
        foliage=shape(q,R(.21,.44),q[-1]*.59)*noise(q,850,5140)
        foliage*=.7+.15*sine(11,q)+.19*sine(7.55,q)
        mix(out,foliage,R(0,47),R(.035,.085),R(-.9,.9))
    if not night:
        for start in [3.8,10.3,11.1,23.2,33.8,39.5]:
            pan=R(-.87,.87)
            f=R(1330,2180)
            mix(out,chirp(f,f*1.41,.14),start,.14,pan)
            mix(out,chirp(f*1.38,f*.76,.235),start+.19,.12,pan)
            if R(0,1)>.4: mix(out,chirp(f*.89,f*1.05,.09),start+.54,.07,pan)
        for start in [6.2,22,43]:
            mix(out,bell(R(392,410),2.1),start,.16,-.52)
            mix(out,bell(R(537,560),1.6),start+R(.13,.53),.092,-.52)
    else:
        for start,f,pan in [(2.5,3610,-.74),(8.9,3390,.37),(25.1,3150,.8),(40.2,3720,-.6)]:
            for i in range(6):
                for j in range(3):
                    wave=chirp(f,f+R(35,134),.054)
                    mix(out,wave,start+i*.58+j*.08,.074*R(.45,1),pan)
        for start in [7.3,27,38.8]:
            pan=R(-.83,.73)
            for j in range(2):
                q=T(.88)
                f=365-21*j+8*sine(1.12,q)+4*sine(3.4,q)
                mix(out,(glide(f)+.14*glide(2.003*f))*shape(q,.16,.57),start+j*1.18,.23,pan)
        out[:,0]+=sine(73.42,t)*.17*(1+.28*sine(.12,t))
        out[:,1]+=sine(73.66,t)*.17*(1+.28*sine(.12,t))
    save('NightAir' if night else 'FieldAir',blend_last(room(out,1.75,.17)),.11,loop=True)

# Half-speed mechanical ostinato heard only when a giant reaches the platform.
t,out=layer(24,True)
for bar in range(8):
    f=hz([26,26,34,33,26,26,31,33][bar])
    for k,level in [(0,1),(1.125,.53),(1.50,.71),(2.625,.34)]:
        q=T(1.48)
        stomp=glide(f*1.44+114*np.exp(-29*q))*decay(q,.009,.19)
        stomp+=.44*glide(f*3+5*np.exp(-2*q))*decay(q,.012,.26)
        stomp+=.26*noise(q,75,283)*decay(q,.004,.078)
        mix(out,stomp,bar*3+k,level,.03,True)
        mix(out,strike(f*5,.066),bar*3+k+.04,.16,R(-.5,.5),True)
    q=T(3.55)
    hiss=noise(q,78,540)*shape(q,2.4,.9)*(.68+.29*sine(4/3,q))
    mix(out,hiss,bar*3-.57,.12,-.45 if bar%2==0 else .45,True)
    mix(out,(sine(f*2,q)+.4*sine(f*3,q)+.26*sine(f*4.01,q))*shape(q,.44,.87),bar*3-.12,.3,.01,True)
    mix(out,bell(f*4,3),bar*3+2.25,.14,.57,True)
save('Pressure',room(out,2.25,.25,True),.15,loop=True)

# Small interaction cues.
t,out=layer(.13)
mix(out,strike(491,.026),0,.51)
mix(out,strike(315,.021),.024,.33)
save('Click',out,.125)

for k in range(3):
    t,out=layer(.38)
    mix(out,strike(R(88,125),.046),.028,.65)
    out+=.89*noise(t,112,473)*decay(t,.013,.057)
    out+=.31*noise(t,545,2860)*decay(t,.011,.09)
    for i in range(24):
        q=T(.035)
        mix(out,noise(q,430,4200)*shape(q,.005,.029),R(.011,.201),R(.035,.13))
    save('Step'+str(k),out,.116)
t,out=layer(.48)
out+=noise(t,173,3100)*decay(t,.023,.105)*.28
mix(out,strike(192,.067),.034,.68)
mix(out,strike(278,.048),.135,.38)
save('Sow',out,.128)

for fill in [False,True]:
    duration=1.1 if fill else .65
    t,out=layer(duration)
    out+=.092*noise(t,260,2480)*shape(t,.085,duration*.46)
    for i in range(68 if fill else 36):
        q=T(R(.04,.13))
        h=R(295,1920)
        drop=glide(h*(1+q*4))*decay(q,.0025,.019)
        at=R(.01,duration-.11)
        mix(out,drop,at,R(.03,.33))
    if fill:
        mix(out,bell(426,.96),0,.33)
        mix(out,bell(588,.5),.52,.19)
    save('Refill' if fill else 'Pour',room(out,.4,.12),.135)
t,out=layer(.82)
out+=.28*noise(t,382,3640)*decay(t,.03,.077)
mix(out,strike(200,.08),.02,.62)
mix(out,bell(440,.65),.048,.54)
mix(out,bell(660,.54),.179,.37)
save('Gather',out,.145)
t,out=layer(.74)
for at,f in [(0,158),(.17,202),(.32,134)]:
    mix(out,strike(f,.073),at,1)
    mix(out,noise(T(.2),190,3135)*decay(T(.2),.004,.038),at,.23)
save('Build',room(out,.6,.14),.15)
t,out=layer(.72)
for at,f in [(.02,266),(.123,354),(.218,531)]: mix(out,bell(f,.56),at,.68)
save('Craft',out,.133)
t,out=layer(.39)
out+=.49*noise(t,162,1440)*shape(t,.095,.28)
out+=.13*noise(t,1180,3450)*shape(t,.07,.32)
out+=.47*glide(294-458*t)*shape(t,.08,.31)
save('Swing',out,.123)
t,out=layer(.45)
out+=.31*noise(t,77,948)*decay(t,.004,.062)
mix(out,strike(111,.056),.01,.83)
mix(out,bell(318,.41),.02,.29)
save('Impact',out,.179)
t,out=layer(.74)
out=glide(73+110*np.exp(-t*13))*decay(t,.008,.165)+noise(t,74,316)*decay(t,.012,.19)*.44
mix(out,strike(84,.146,.38),.155,.7)
save('Hurt',room(out,.67,.23),.18)

# Rail, warning, daybreak.
t,out=layer(6.4,True)
for j in range(2):
    for f,g in [(314,.6),(372,.52),(467,.47),(622,.13)]:
        env=shape(t,.26,4.45)
        f0=f*(1-.052*np.exp(-19*t)-.045*np.clip((t-1.12)/.83,0,1)+.002*sine(4,t,j*.3))
        out[:,j]+=g*glide(f0)*env
    out[:,j]+=noise(t,53,254)*shape(t,1.73,4.18)*.31
    out[:,j]+=noise(t,417,3453)*shape(t,.27,5.08)*.087
at=.67
for i in range(12):
    for j in range(2):
        mix(out,strike(129+j*25,.083),at+j*.103,.63,np.tanh(at-2)*.8)
    at+=.55-i*.032
save('Depart',room(out,2.4,.32),.15)
t,out=layer(3.6,True)
for f,p in [(107,-.6),(111,.54),(164,.02)]:
    mix(out,glide(f+14*sine(.27,t)-8*t)*shape(t,.59,2.38),0,.51,p)
mix(out,bell(219,3),.18,.65,.23)
save('Warning',room(out,2.8,.36),.164)
t,out=layer(3.2,True)
for i,n in enumerate([57,62,65,69]):
    mix(out,bell(hz(n),2.42),i*.224,.66,i*.3-.49)
save('Clear',room(out,2.1,.28),.138)
t,out=layer(1.46,True)
for j in range(2):
    out[:,j]+=noise(t,92,493)*shape(t,.49,.9)*.31
    out[:,j]+=glide(239+97*sine(1.4,t)+j*3)*shape(t,.38,.91)*.25
save('Intruder',room(out,1.4,.27),.126)
