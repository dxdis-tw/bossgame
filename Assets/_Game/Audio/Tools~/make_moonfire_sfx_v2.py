exec(open('make_sfx.py').read().split("swing=load('sfx_sword_swing')")[0])
swing=load('sfx_sword_swing')
def flicker(n,rate=14,depth=.5):
    m=lp(noise(n/SR+.1),rate,2)[:n]; m=m/np.max(np.abs(m)); return 1-depth/2+depth/2*m
def pops(d,rate,lo=600,hi=5000,dec=.004):
    n=int(d*SR); x=np.zeros(n); k=rng.poisson(rate*d)
    for p in rng.integers(0,n,k):
        L=int(rng.uniform(.002,.012)*SR); b=rng.standard_normal(L)*np.exp(-np.arange(L)/SR/dec)*rng.uniform(.4,1)
        x[p:p+L]+=b[:n-p]
    return bp(x,lo,hi,2)
def ignite(d,lo0,hi0,lo1,hi1,n):
    # 點燃：帶通從低掃到高的「呼」
    nz=noise(d); y=np.zeros(n); B=1024
    for i in range(0,n,B):
        u=min(1,(i/SR)/.12); lo=lo0+(lo1-lo0)*u; hi=hi0+(hi1-hi0)*u
        seg=nz[max(0,i-B):i+B]; f=bp(seg,lo,hi,2); y[i:i+min(B,n-i)]=f[-min(B,n-i)-(0 if i<B else B):][:min(B,n-i)] if i>=B else f[:min(B,n-i)]
    return y
def comp(x,drive=2.2):
    return np.tanh(drive*x/np.max(np.abs(x)))
def firelaunch(d,dark):
    n=int(d*SR); tt=t(d)
    body=bp(noise(d),140 if dark else 220,1800 if dark else 3200,2)*flicker(n,16,.7)*adsr(n,.02,.12,.22 if dark else .17)
    low=lp(noise(d),160 if dark else 220,4)*env(n,.006,.14,3)
    ig=ignite(d,200,900,900,5000 if not dark else 3000,n)*env(n,.01,.1,3)
    cr=pops(d*.8,140 if dark else 110,500 if dark else 900,4500)
    x=mix(n,(body,1.0,0),(low,1.6 if dark else 1.2,0),(ig,.8,0),(cr,1.1,.03),(pad(pitch(swing,1.1 if not dark else .9),n),.25,0))
    if not dark: x+= .06*partials(d,[1568,2349],[.12,.1])*np.minimum(1,tt/.02)  # 一點點月光感
    y=comp(x,2.6 if dark else 2.2)*np.clip((d-tt)/.32,0,1)**1.6  # 自然地慢慢熄掉
    return reverb(y,.45,.15,6000)
save('sfx_moonfire_fire_gold',firelaunch(.65,False))
save('sfx_moonfire_fire_red',firelaunch(.75,True))
def firebreak(d,dark):
    n=int(d*SR)
    poof=bp(noise(d),150 if dark else 250,2600 if dark else 4000,2)*flicker(n,20,.6)*env(n,.003,.12,3)
    thump=np.sin(2*np.pi*(60 if dark else 80)*t(d))*env(n,.002,.1,4)+lp(noise(d),200,4)*env(n,.002,.08,4)
    embers=pops(d,90,1200,6000)*np.exp(-t(d)/.3)
    glass=partials(d,rng.uniform(2000 if not dark else 1100,6000 if not dark else 3500,6),rng.uniform(.05,.18,6))
    x=mix(n,(poof,1.0,0),(thump,1.6 if dark else 1.3,0),(embers,1.0,.04),(glass,.12,0))
    return reverb(comp(x,2.6 if dark else 2.2),.7,.22,6500)
save('sfx_moonfire_break_gold',firebreak(.8,False))
save('sfx_moonfire_break_red',firebreak(.85,True))
