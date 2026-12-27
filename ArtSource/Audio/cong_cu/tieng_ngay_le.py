# tieng ngay le: phao hoa phia xa, trong mua lan
import sys; sys.path.insert(0,r"C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/audio/py")
from sfx import *
def fireworks():
    for i,(f,c) in enumerate([(62,1.),(54,.7),(70,1.25)]):
        n=int(2.2*SR); t=np.arange(n)/SR; boom=np.sin(2*np.pi*(f*t+18*(1-np.exp(-t*14))/14))*np.exp(-t*5.5); body=flt(rng.normal(size=n),40,420)*np.exp(-t*6.5)
        crack=np.zeros(n)                                              # tieng lep bep luc tan
        for k in range(int(70*c)):
            p=int((.28+.95*rng.random()**1.2)*SR); m=int(.006*SR); q=min(n-p,m)
            if q>0: crack[p:p+q]+=rng.normal(size=q)*np.exp(-np.arange(q)/(.0016*SR))*rng.uniform(.25,1)
        x=norm(boom)*1.+norm(body)*.75+flt(norm(crack),900,5200)*.16; e=np.zeros(n); d=int(.19*SR); e[d:]=x[:-d]*.32; x=flt(x+e,35,3600)          # xa nen mat tieng cao, co tieng vong
        x*=np.minimum(1,t/.004); save(f"firework_{i+1}",x*np.minimum(1,(n/SR-t)/.3),.8)
def liondrum():
    def dum(v,f=88): return put(.6,(0,tone([f*1.5,f],.5,(1,.45,.2),.002,.13),1.),(0,noise(.05,120,1400,.001,.014),.6))*v
    def tak(v): return put(.18,(0,tone([420,300],.1,(1,.5,.35),.001,.018),.7),(0,noise(.03,900,5200,.0005,.007),.8))*v
    def xeng(v): 
        n=int(.7*SR); t=np.arange(n)/SR; z=sum(np.sin(2*np.pi*f*t+k)*np.exp(-t*(5+k)) for k,f in enumerate((2210,2890,3470,4310,5230,6470))); return norm(z+flt(rng.normal(size=n),3000,9500)*np.exp(-t*9)*1.6)*v
    q=.19                                                                # tung tung xeng, tung tung xeng, tung xeng tung xeng
    for i,p in enumerate(["D.D.X...D.D.X...","D.tDX.t.D.D.XtX."]):
        parts=[]
        for k,ch in enumerate(p):
            if ch=="D": parts.append((k*q*.5,dum(1. if k%8==0 else .8),1.))
            if ch=="t": parts.append((k*q*.5,tak(.5),1.))
            if ch=="X": parts.append((k*q*.5,dum(.55),1.)); parts.append((k*q*.5,xeng(.34),1.))
        save(f"lion_drum_{i+1}",put(8*q+.7,*parts),.85)
if __name__=="__main__": fireworks(); liondrum()
