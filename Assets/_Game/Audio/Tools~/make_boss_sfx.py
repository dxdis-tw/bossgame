# Boss 音效合成（12-07 D）：用合成的層＋專案裡現有的音效（Pixabay 授權可改、D 自己做的 DuelTrial）加工
import numpy as np, scipy.signal as ss, scipy.io.wavfile as wf, os
SR=44100; rng=np.random.default_rng(7)
SRC='/home/claude/work/sfx/src/'; OUT='/home/claude/work/sfx/out/'
def load(n):
    _,x=wf.read(SRC+n+'.wav'); return x.astype(np.float64)
def t(d): return np.arange(int(d*SR))/SR
def noise(d): return rng.standard_normal(int(d*SR))
def bp(x,lo,hi,o=4): return ss.sosfilt(ss.butter(o,[lo,hi],'band',fs=SR,output='sos'),x)
def lp(x,f,o=4): return ss.sosfilt(ss.butter(o,f,'low',fs=SR,output='sos'),x)
def hp(x,f,o=4): return ss.sosfilt(ss.butter(o,f,'high',fs=SR,output='sos'),x)
def env(n,a,d,curve=4.0):
    tt=np.arange(n)/SR; e=np.minimum(1,tt/max(a,1e-4)); return e*np.exp(-curve*np.maximum(0,tt-a)/max(d,1e-4))
def adsr(n,a,hold,r):
    tt=np.arange(n)/SR; e=np.clip(tt/max(a,1e-4),0,1); e*=np.where(tt<a+hold,1,np.exp(-(tt-a-hold)/max(r,1e-4))); return e
def pitch(x,f):  # 變速（音高和長度一起變）
    n=int(len(x)/f); return ss.resample(x,n)
def pad(x,n): return np.pad(x,(0,max(0,n-len(x))))[:n]
def mix(n,*layers):
    y=np.zeros(n)
    for x,g,off in layers:
        o=int(off*SR); x=x[:max(0,n-o)]; y[o:o+len(x)]+=g*x
    return y
def reverb(x,dur=.8,wet=.25,bright=6000):
    x=fade(x,0.0,.06)
    ir=noise(dur)*np.exp(-np.arange(int(dur*SR))/SR*(6.9/dur)); ir=lp(ir,bright,2); ir/=np.sqrt(np.sum(ir**2))
    w=ss.fftconvolve(x,ir)[:len(x)+int(dur*SR)]; d=np.pad(x,(0,len(w)-len(x)))
    return d*(1-wet*.5)+w*wet
def partials(d,freqs,decays,amps=None,vib=0.0):
    tt=t(d); y=np.zeros(len(tt))
    for i,f in enumerate(freqs):
        a=1 if amps is None else amps[i]; ph=rng.uniform(0,6.28)
        fm=f*(1+vib*np.sin(2*np.pi*(5+i)*tt))
        y+=a*np.sin(2*np.pi*np.cumsum(fm)/SR+ph)*np.exp(-tt/decays[i])
    return y
def sweep(d,f0,f1,shape='exp'):
    tt=t(d); f=f0*(f1/f0)**(tt/d) if shape=='exp' else f0+(f1-f0)*tt/d
    return np.sin(2*np.pi*np.cumsum(f)/SR), f
def crackle(d,rate,lo=1500,hi=6000):
    n=int(d*SR); x=np.zeros(n); k=rng.poisson(rate*d)
    for p in rng.integers(0,n,k): x[p]=rng.uniform(.3,1)*rng.choice([-1,1])
    return bp(x,lo,hi,2)
def fade(x,fi=.003,fo=.03):
    n=len(x); a=int(fi*SR); b=int(fo*SR); x=x.copy()
    if a: x[:a]*=np.linspace(0,1,a)
    if b: x[-b:]*=np.linspace(1,0,b)
    return x
def save(name,x,peak_db=-1.0):
    x=fade(x); x=x/np.max(np.abs(x))*10**(peak_db/20)
    wf.write(OUT+name+'.wav',SR,(x*32767).astype(np.int16)); print(name,round(len(x)/SR,2),'s')

swing=load('sfx_sword_swing'); heavy=load('sfx_sword_heavy'); boom=load('sfx_phase2'); chime=load('GuardChime')
stone=load('StoneRelease'); snap=load('SilverSnap'); gate=load('sfx_gate')

# 1 金焰火球：發射（空氣感的火焰呼一聲＋細碎星光）
d=.6; n=int(d*SR)
whoosh=bp(noise(d),900,5500,2)*env(n,.012,.16,3.5)
fwoomp=lp(noise(d),380,4)*env(n,.004,.08,4)
shimmer=partials(d,[1568,2093,2637,3136],[.18,.15,.12,.10],[1,.8,.6,.4],vib=.004)
x=mix(n,(whoosh,.9,0),(fwoomp,1.4,0),(shimmer*np.minimum(1,t(d)/.02),.22,.01),(crackle(.35,90),.5,.02),(pad(pitch(swing,1.35),n),.35,0))
save('sfx_moonfire_fire_gold',reverb(x,.5,.22))

# 2 血月火球：發射（較低、較粗的火焰咆哮＋不和諧的音）
d=.7; n=int(d*SR)
roar=np.tanh(2.5*bp(noise(d),180,1600,2))*env(n,.01,.22,3.2)
thump=lp(noise(d),250,4)*env(n,.003,.1,4)
dis=partials(d,[740,784,1109],[.2,.2,.15],[1,.8,.5])
x=mix(n,(roar,.9,0),(thump,1.6,0),(dis*np.minimum(1,t(d)/.02),.15,.01),(crackle(.45,160,800,4000),.7,.02),(pad(pitch(swing,1.05),n),.3,0))
save('sfx_moonfire_fire_red',reverb(x,.5,.2,4500))

# 3 金焰碎成新月（打中東西）：玻璃般的碎光＋輕輕的悶響
def shatter(d,base,dark=False):
    n=int(d*SR); fr=rng.uniform(base,base*3.2,14); dc=rng.uniform(.06,.3,14)
    glass=partials(d,fr,dc,rng.uniform(.3,1,14))
    burst=bp(noise(d),2500 if not dark else 1200,9000 if not dark else 5000,2)*env(n,.001,.03,4)
    th=np.sin(2*np.pi*(90 if not dark else 65)*t(d))*env(n,.002,.09,4)
    x=mix(n,(glass,.35,0),(burst,1.0,0),(th,1.0 if not dark else 1.5,0),(crackle(.25,120),.4,.01))
    if dark: x=np.tanh(1.6*x)
    return reverb(x,.8,.3,7000 if not dark else 4500)
save('sfx_moonfire_break_gold',shatter(.7,2200))
save('sfx_moonfire_break_red',shatter(.75,1100,True))

# 4 彈開時刀上閃新月：清亮的鈴聲＋往上飄的星光（跟玩家的彈刀聲疊在一起）
d=1.0; n=int(d*SR)
up,_=sweep(.35,1800,4200); up=pad(up*env(len(up),.01,.12,3),n)
bells=partials(d,[2349,2793,3520,4699],[.35,.3,.22,.18],[1,.7,.5,.35])
x=mix(n,(pad(pitch(chime,1.25),n),.8,0),(bells,.35,0),(up,.18,.02),(crackle(.3,70,3000,9000),.35,.03))
save('sfx_moonfire_parry',reverb(x,1.0,.35,9000))

# 5 Boss 揮刀：比玩家的刀低沉、拖得長一點的破風聲
d=.75; n=int(d*SR)
air=bp(noise(d),250,2200,2)*adsr(n,.09,.05,.12)
x=mix(n,(pad(pitch(swing,.78),n),1.0,0),(air,.55,0),(pad(pitch(snap,1.6),n)*np.exp(-t(d)/.12),.15,.08))
save('sfx_boss_slash',reverb(x,.45,.18))

# 6 Boss 重斬（跳砍落地、開場第二刀爆開）：重刀＋低頻爆＋碎石
d=1.2; n=int(d*SR)
low=lp(boom,220,4)
x=mix(n,(pad(pitch(heavy,.85),n),1.0,0),(pad(low,n),.9,.03),(pad(stone,n),.45,.05))
save('sfx_boss_slash_heavy',reverb(x,.7,.2,5000))

# 7 雷射充能：越來越高、越來越急的嗡鳴（紅線跟著玩家的 0.85 秒＋停住 0.1 秒）
d=.95; n=int(d*SR); tt=t(d)
s,f=sweep(d,260,1500); trem=1+.5*np.sin(2*np.pi*np.cumsum(18+50*(tt/d)**2)/SR)
tone=(s+.4*np.sin(2*np.cumsum(f)*2*np.pi/SR)+.2*np.sign(s))*trem
hiss=hp(noise(d),3000,2)*(tt/d)**2
x=mix(n,(lp(tone,5000,2)*np.minimum(1,tt/.25),.5,0),(hiss,.25,0),(crackle(d,60*(1),2000,7000)*(tt/d)**1.5,.6,0))
save('sfx_laser_charge',reverb(x,.4,.15),-3)

# 8 雷射開火：尖銳的電擊＋光束的轟鳴＋低頻震
d=1.0; n=int(d*SR); tt=t(d)
zap,_=sweep(.18,2600,180); zap=pad(zap*env(len(zap),.001,.08,3),n)
saw=ss.sawtooth(2*np.pi*95*tt)+.6*ss.sawtooth(2*np.pi*190.5*tt)
beam=lp(saw,1800,2)*adsr(n,.005,.12,.22)
band=bp(noise(d),900,4200,2)*adsr(n,.002,.08,.25)
sub=np.sin(2*np.pi*55*tt)*env(n,.003,.35,3)
x=mix(n,(bp(noise(d),3000,12000,2)*env(n,.0005,.02,4),1.0,0),(zap,.7,0),(beam,.45,.005),(band,.7,0),(sub,1.0,0),(crackle(.4,200,1500,6000),.5,.01))
save('sfx_laser_fire',reverb(np.tanh(1.3*x),.8,.22,5000))

# 9 月光大斬：深沉掃過的破風＋清冷的和聲（像月光）＋低頻爆，尾巴拖長
d=2.4; n=int(d*SR); tt=t(d)
blocks=[]; nz=noise(d); y=np.zeros(n); B=2048
for i in range(0,n,B):
    c=200*(12.0)**min(1,(i/SR)/.45); c=min(c,2600); seg=nz[max(0,i-B):i+B]
    yy=bp(seg,max(80,c*.5),min(16000,c*1.8),2)[-min(B,n-i)-B:][:min(B,n-i)] if i>=B else bp(seg,max(80,c*.5),min(16000,c*1.8),2)[:min(B,n-i)]
    y[i:i+len(yy)]=yy
sweepair=y*adsr(n,.18,.15,.5)
chord=partials(d,[440,523.25,659.25,987.77,1318.5,1760],[1.4,1.3,1.1,.9,.7,.5],[1,.8,.8,.5,.4,.25],vib=.003)
chord+=partials(d,[441.5,524.8,661.1],[1.4,1.3,1.1],[.6,.5,.5])  # 稍微走音的第二層＝合唱感
chord*=np.minimum(1,tt/.12)
x=mix(n,(pad(pitch(heavy,.72),n),.9,0),(sweepair,.7,0),(chord,.22,.05),(pad(lp(boom,300,4),n),.8,.02),(crackle(1.2,50,3000,9000)*np.exp(-tt[:int(1.2*SR)]/.5),.3,.1))
save('sfx_moon_slash',reverb(x,1.8,.35,7000))

# 10 拔劍：劍刃刮過石頭慢慢抽出來（金屬共鳴越來越高），2.1 秒
d=2.1; n=int(d*SR); tt=t(d)
grit=noise(d)*(0.6+0.4*np.abs(ss.sosfilt(ss.butter(2,30,'low',fs=SR,output='sos'),noise(d)))*3)
scrape=np.zeros(n)
for f0,q,a in [(1250,18,1),(2650,22,.8),(4100,25,.6),(5900,30,.35)]:
    out=np.zeros(n)
    for i in range(0,n,B):
        f=f0*(1+.12*(i/n)); b,aa=ss.iirpeak(f,q,fs=SR); seg=grit[i:i+B]; out[i:i+len(seg)]=ss.lfilter(b,aa,seg)
    scrape+=a*out
scrape*=adsr(n,.15,1.55,.25)*(0.7+0.3*np.sin(2*np.pi*3.2*tt)**2)
grind=lp(grit,320,4)*adsr(n,.1,1.4,.3)
ring=partials(d,[1975,2960],[.9,.7],[1,.5])*np.clip((tt-1.55)/.05,0,1)
x=mix(n,(scrape,1.0,0),(grind,.6,0),(ring,.12,0))
save('sfx_boss_sword_draw',reverb(x,.9,.25,8000),-2)
