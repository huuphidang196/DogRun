# tach nen, cat, canh cac hinh ben cau do ChatGPT ve
import sys; S="C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/"; sys.path.insert(0,S); sys.path.insert(0,S+"an"); sys.argv=["x"]
import numpy as np, json; from img import *; from PIL import Image
A=S+"art/out/"; O=S+"ben/out/"
def full(path):      # tach nen o moi noi (luoi, khe nan tre): anh khong co mau tim nao
    c=np.asarray(Image.open(path).convert("RGB")).astype(np.float32)/255; k=np.minimum(c[...,0],c[...,2])-c[...,1]; a=np.clip(1-(k-.05)/.80,0,1); a[a<.06]=0; a[a>.95]=1
    fg=(c-(1-a[...,None])*np.array([1,0,1],np.float32))/np.maximum(a[...,None],1e-3); fg=fg.clip(0,1); s=np.clip(np.minimum(fg[...,0],fg[...,2])-fg[...,1]-.03,0,None); fg[...,0]-=s*.9; fg[...,2]-=s; return despeck(np.dstack([fg.clip(0,1),a]).astype(np.float32),80)
def even(x): h,w=x.shape[:2]; o=blank((w+3)//4*4,(h+3)//4*4); o[:h,:w]=x; return o
meta={}
def out(name,x,ppu,**k): x=even(x); save(x,O+name+".png"); meta[name]=dict(w=x.shape[1],h=x.shape[0],ppu=ppu,**{a:float(b) for a,b in k.items()}); print(name,x.shape[1],x.shape[0],"-> %.2f x %.2f o"%(x.shape[1]/ppu,x.shape[0]/ppu))
san=full(A+"ben_san2/result.png"); a,b,c,d=bbox(san); m=san[b:d,a:c].copy(); m[428:,:100]=0; out("Ben_San",m,86,ox=a,oy=b)      # bo cot dau tien: dau loi ra nam sat tren bo dat
ch=trim(full(A+"ben_choi/result.png"),1); ch=scale(ch,4.6*110/ch.shape[1]); n=ch[200:325,125:270]; w=((n[...,0]-n[...,1])>.08)&(n[...,2]>.45); n[...,1]=np.where(w,n[...,1]+(n[...,0]-n[...,1])*.45,n[...,1]); n[...,2]=np.where(w,n[...,2]*.93,n[...,2]); out("Ben_Choi",ch,110)      # luoi: bo am hong con sot cua nen tim
do=full(A+"ben_do/result.png"); h,w=do.shape[0]//2,do.shape[1]//3
for i,(n,W) in enumerate((("Ben_Thuyen_Nan",3.5),("Ben_Gio_Ca",.78),("Ben_Nom",.86),("Ben_Met_Ca",1.15),("Ben_Chum",.95),("Ben_Gia_Can",1.35))):
    p=trim(do[i//3*h:(i//3+1)*h,i%3*w:(i%3+1)*w],1); p=scale(p,W*110/p.shape[1]); out(n,p,110)
def cau(name,src,ppu):      # sau khung cung khung hinh, canh theo mep trai chan ghe
    on=full(A+src+"/result.png"); H,W=on.shape[0]/3,on.shape[1]/2; fr=[on[round(r*H):round((r+1)*H),round(q*W):round((q+1)*W)] for r in range(3) for q in range(2)]
    def stool(f): m=f[...,3]>.5; ys=np.where(m[:, :330].any(1))[0]; g=ys.max(); xs=np.where(m[g-60:g-4,:230].any(0))[0]; return xs.min(),g
    k=110/ppu; L=[(f,)+stool(f) for f in fr]; left=max(x-bbox(f)[0] for f,x,g in L)+4; right=max(bbox(f)[2]-x for f,x,g in L)+4; up=max(g-bbox(f)[1] for f,x,g in L)+4; dn=max(bbox(f)[3]-g for f,x,g in L)+4
    cw,chh=int(np.ceil((left+right)*k)),int(np.ceil((up+dn)*k)); cw+=(-cw)%4; chh+=(-chh)%4; sheet=blank(cw*2,chh*3)
    for i,(f,x,g) in enumerate(L):
        t=resize(f,round(f.shape[1]*k),round(f.shape[0]*k)); cell=blank(cw,chh); over(cell,t,(left-x)*k,(up-g)*k); sheet[i//2*chh:(i//2+1)*chh,i%2*cw:(i%2+1)*cw]=cell
    out(name,sheet,110,cw=cw,ch=chh,px=left*k/cw,py=1-up*k/chh)      # pivot = mep trai chan ghe, sat dat
cau("Ong_Cau_Ca","chu_tu",164); cau("Anh_Cau_Ao_Sen","ong_cau",152)
r=np.asarray(Image.open(A+"gon_nuoc/result.png").convert("L")).astype(np.float32)/255; H,W=r.shape; q=int(W/4); R=[]
for i in range(8):
    y0,x0=round(i//4*H/2),round(i%4*W/4); g=r[y0:y0+round(H/2),x0:x0+q]; g=np.clip((g-.03)*1.25,0,1); R.append(np.dstack([np.full_like(g,.95),np.full_like(g,.99),np.ones_like(g),g*.85]))
k=100/205; w2,h2=int(R[0].shape[1]*k),int(R[0].shape[0]*k); cx=[]
for g in R: ys,xs=np.where(g[...,3]>.12); cx.append(((xs.min()+xs.max())/2,(ys.min()+ys.max())/2))
CW,CH=204,92; sh=blank(CW*4,CH*2)
for i,g in enumerate(R): t=resize(g,w2,h2); c=blank(CW,CH); over(c,t,CW/2-cx[i][0]*k,CH/2-cx[i][1]*k); sh[i//4*CH:(i//4+1)*CH,i%4*CW:(i%4+1)*CW]=c
out("Gon_Nuoc",sh,100,cw=CW,ch=CH); json.dump(meta,open(O+"meta.json","w"),indent=1)
bg=blank(1500,900); bg[...,:3]=(.16,.70,.92); bg[...,3]=1; x=10
for n in("Ben_Choi","Ben_Thuyen_Nan","Ben_Gio_Ca","Ben_Nom","Ben_Met_Ca","Ben_Chum","Ben_Gia_Can"): t=load(O+n+".png"); over(bg,t,x,330-t.shape[0] if n!="Ben_Choi" else 10); x+=t.shape[1]+12
over(bg,scale(load(O+"Ong_Cau_Ca.png"),.62),10,490); over(bg,load(O+"Gon_Nuoc.png"),660,600)
Image.fromarray((bg[...,:3]*255).astype(np.uint8)).save(S+"qc/ben_do_nghe.png")
