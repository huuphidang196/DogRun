"""
Ghép hoạt ảnh chó từ các tờ ChatGPT vẽ.

    python build.py            làm cả bảy con
    python build.py leader     chỉ làm một con (leader listener tracker alarm sleeper patrol clever)

Mỗi tờ trong sheets/ có tên <động tác>_<con>.png, 8 khung (4 cột x 2 hàng), nền tím phẳng #FF00FF.
Kết quả: out/Dog_<Con>.png + .json (rồi chạy menu Unity "Tools > Village Natural > 23") và ảnh xem trước xem/bo_<con>.png.
Cần: numpy, scipy, pillow, opencv-python.
"""
import json, os, sys
import cv2
import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__)) + "/"
DOGS = ["leader", "listener", "tracker", "alarm", "sleeper", "patrol", "clever"]

# ============================================================ xử lý ảnh
def pre(x): y=x.copy(); y[...,:3]*=y[...,3:]; return y
def unpre(x): y=x.copy(); y[...,:3]/=np.maximum(y[...,3:],1e-4); return y.clip(0,1)
def resize(x,w,h):
    y=pre(x); return unpre(np.dstack([np.asarray(Image.fromarray(y[...,i].astype(np.float32),"F").resize((int(w),int(h)),Image.LANCZOS)) for i in range(4)]))
def blank(w,h): return np.zeros((int(h),int(w),4),np.float32)
def over(dst,src,x,y):
    x,y=int(round(x)),int(round(y)); H,W=dst.shape[:2]; h,w=src.shape[:2]; x0,y0=max(0,x),max(0,y); x1,y1=min(W,x+w),min(H,y+h)
    if x1<=x0 or y1<=y0: return dst
    s=src[y0-y:y1-y,x0-x:x1-x]; d=dst[y0:y1,x0:x1]; a=s[...,3:]; oa=a+d[...,3:]*(1-a); d[...,:3]=np.where(oa>1e-4,(s[...,:3]*a+d[...,:3]*d[...,3:]*(1-a))/np.maximum(oa,1e-4),0); d[...,3:]=oa; return dst
def bleed(x,n=6):                             # keo mau vien ra vung trong suot de khi thu nho khong bi vien den
    m=x[...,3]>.02; i=nd.distance_transform_edt(~m,return_distances=False,return_indices=True); y=x.copy(); y[...,:3]=x[...,:3][i[0],i[1]]; y[...,3]=x[...,3]; return y
def save(x,p): Image.fromarray((bleed(x)*255+.5).clip(0,255).astype(np.uint8),"RGBA").save(p,optimize=True)

# ============================================================ tách nền tím, chia 8 ô, đo cỡ đầu
def keyed(path):
    c=np.asarray(Image.open(path).convert("RGB")).astype(np.float32)/255; H,W=c.shape[:2]; k=np.minimum(c[...,0],c[...,2])-c[...,1]; mg=k>.55; l,n=nd.label(mg); z=nd.sum(mg,l,range(1,n+1)); edge=set(np.unique(np.r_[l[0],l[-1],l[:,0],l[:,-1]]))
    bg=np.isin(l,[i+1 for i,v in enumerate(z) if (i+1) in edge or v>70]); zone=nd.binary_dilation(bg,iterations=4)          # chi tach nen o vung noi voi nen (hoac lo ho giua chan)
    a=np.where(zone,np.clip(1-(k-.12)/.62,0,1),1); a[a<.05]=0; a[bg&(k>.7)]=0; fg=(c-(1-a[...,None])*np.array([1,0,1],np.float32))/np.maximum(a[...,None],1e-3); fg=fg.clip(0,1)
    s=np.clip(np.minimum(fg[...,0],fg[...,2])-fg[...,1]-.06,0,None); s*=(nd.binary_dilation(bg,iterations=7)|(k>.10)); fg[...,0]-=s*.9; fg[...,2]-=s        # khu anh tim o vien va dom tim lot trong mieng
    return np.dstack([fg.clip(0,1),a]).astype(np.float32)
def split(path,cols=4,rows=2):
    x=keyed(path); H,W=x.shape[:2]; l,n=nd.label(x[...,3]>.25,structure=np.ones((3,3))); sl=nd.find_objects(l); z=nd.sum(np.ones_like(l),l,range(1,n+1)); main=sorted([i for i in range(n) if z[i]>6000],key=lambda i:-z[i])
    cell=lambda s:(min(rows-1,int((s[0].start+s[0].stop)/2/(H/rows))),min(cols-1,int((s[1].start+s[1].stop)/2/(W/cols)))); own={}
    for i in range(n):
        if z[i]<12: continue
        own.setdefault(cell(sl[i]),[]).append(i+1)
    F=[]; al=nd.grey_dilation(l,size=(5,5))
    for r in range(rows):
        for q in range(cols):
            ids=own.get((r,q),[]); m=np.isin(al,ids); big=[i for i in ids if z[i-1]>6000]; y=x.copy(); y[~m]=0; F.append(dict(img=y,ids=ids,main=np.isin(l,big),row=r,col=q,area=float(sum(z[i-1] for i in big))))
    return F,(H,W)
def head(F,tpl,T0,rng=(.86,1.16),step=.02,rots=range(-28,29,7)):
    # do ti le dau so voi mau (o do phan giai 1/3)
    out=[]; tp=cv2.resize(tpl,None,fx=1/3,fy=1/3,interpolation=cv2.INTER_AREA)
    for f in F:
        ys,xs=np.where(f["main"]); y0,y1,x0,x1=max(0,ys.min()-9),ys.max()+9,max(0,xs.min()-9),xs.max()+9; im=f["img"][y0:y1,x0:x1]; im=cv2.resize(im[...,:3]*im[...,3:]+(1-im[...,3:]),None,fx=1/3,fy=1/3,interpolation=cv2.INTER_AREA); best=(9e9,)
        for s in np.arange(rng[0],rng[1]+1e-6,step):
            for r in rots:
                h,w=tp.shape[:2]; M=cv2.getRotationMatrix2D((w/2,h/2),r,s); cs,sn=abs(M[0,0]),abs(M[0,1]); W,H=int(h*sn+w*cs),int(h*cs+w*sn); M[0,2]+=W/2-w/2; M[1,2]+=H/2-h/2; t=cv2.warpAffine(tp,M,(W,H)); m=(t[...,3]>.9).astype(np.float32)
                if H>=im.shape[0] or W>=im.shape[1] or m.sum()<30: continue
                q=cv2.matchTemplate(im.astype(np.float32),t[...,:3].astype(np.float32),cv2.TM_SQDIFF,mask=np.dstack([m]*3))/m.sum(); i=np.unravel_index(np.nanargmin(q),q.shape); v=float(q[i])
                if v<best[0]: best=(v,float(s),r,(i[1]+W/2)*3+x0,(i[0]+H/2)*3+y0)
        out.append(best)
    return out
def strip(ims,path,z=1,ground=None,bg=(150,200,95),cols=8):
    h=max(i.shape[0] for i in ims); w=max(i.shape[1] for i in ims); r=(len(ims)+cols-1)//cols; o=np.zeros((h*r,w*cols,3),np.float32)+np.array(bg,np.float32)/255
    for k,i in enumerate(ims): y,x=k//cols*h,k%cols*w; q=o[y:y+i.shape[0],x:x+i.shape[1]]; q[:]=q*(1-i[...,3:])+i[...,:3]*i[...,3:]; 
    if ground is not None:
        for k in range(r): o[k*h+ground]=(.3,.45,.15)
    im=Image.fromarray((o*255).clip(0,255).astype(np.uint8)); im=im.resize((int(im.width*z),int(im.height*z)),Image.LANCZOS) if z!=1 else im; im.save(path); return im.size

# ============================================================ canh cỡ, mặt đất, thân
# khuôn đầu lấy từ khung 3 của tờ run (x0, y0, x1, y1): BOX = mặt, FULL = cả tai, HARD = vật cứng dùng khi tai che mặt
BOX=dict(leader=(222,68,338,128),listener=(222,60,352,136),tracker=(290,80,382,190),alarm=(248,64,354,126),sleeper=(246,58,392,150),patrol=(182,4,328,132),clever=(198,68,336,146))
FULL=dict(leader=(160,0,342,190),listener=(165,0,357,150),tracker=(240,66,382,194),alarm=(195,10,357,172),sleeper=(180,4,397,205),patrol=(160,0,328,162),clever=(194,18,347,170))
HARD=dict(tracker=(138,80,218,150))      # vat cung (tui tren lung) de do co khi tai che mat
FORCE={("clever","idle"):.92,("clever","walk"):1.01,("clever","attack"):1.02,("clever","search"):1.03,("clever","jump"):1.0,("tracker","idle"):1.06,("tracker","walk"):1.06,("tracker","search"):1.04}      # chan dai hon thi dau nho hon mot chut: chia deu cho than deu co
# cỡ của từng con trong game (nhân vào ảnh gốc). Muốn con nào to nhỏ hơn thì sửa số này
SIZE=dict(leader=.560,listener=.530,tracker=.560,alarm=.570,sleeper=.530,patrol=.560,clever=.525)      # bang co than trong tranh goc
_T={}; _STAND={}
def sheet(dog,act): return HERE+f"sheets/{act}_{dog}.png"
def tpl(dog):
    if dog not in _T:
        F,_=split(sheet(dog,"run")); f=F[2]; ys,xs=np.where(f["main"]); x0,y0=xs.min(),ys.min(); cut=lambda q:f["img"][y0+q[1]:y0+q[3],x0+q[0]:x0+q[2]].copy(); t=(cut(BOX[dog]),cut(FULL[dog]),cut(HARD[dog]) if dog in HARD else None); 
        _T[dog]=(t,SIZE[dog],F)
    return _T[dog]
def mh(f): ys=np.where(f["main"].any(1))[0]; return ys.max()-ys.min()
def fixscale(dog,act,F,k):
    # dang dung cua dong tac rieng, choang phai cao bang dang dung tho, khong thi chuyen dong tac bi phong to thu nho
    if act=="idle": _STAND[dog]=(mh(F[0])*k,mh(F[2])*k); return 1.0
    if dog not in _STAND or act not in("special","stun"): return 1.0
    h=mh(F[7 if dog=="sleeper" and act=="special" else 0])*k if act=="special" else (mh(F[0])+mh(F[7]))/2*k; want=_STAND[dog][0] if act=="special" else _STAND[dog][1]; r=h/want; return float(np.clip(r,.88,1.14))
def align(dog,act,verbose=True):
    (t,tf,th),K,runF=tpl(dog); t=th if th is not None and act!="run" else tf if act in("stun","idle","special") else t; F=runF if act=="run" else split(sheet(dog,act))[0]
    if act in("sleep",) or (act=="special" and dog=="sleeper"): H=[(0,1.0,0,0,0)]*len(F); s=1.0
    else:
        H=head(F,t,None,rng=(.84,1.16),step=.04,rots=range(-36,37,12)) if act!="run" else [(0,1.0,0,0,0)]*8; good=sorted(H,key=lambda h:h[0])[:5]; s=float(np.median([h[1] for h in good])) if act!="run" else 1.0
        if act!="run": H=head(F,t,None,rng=(s-.06,s+.061),step=.02,rots=range(-36,37,9)); good=sorted(H,key=lambda h:h[0])[:6]; s=float(np.median([h[1] for h in good]))
    s=FORCE.get((dog,act),s); s*=fixscale(dog,act,F,K/s); k=K/s; G={}; out=[]
    for r in {f["row"] for f in F}: G[r]=max(np.where(f["main"])[0].max() for f in F if f["row"]==r)
    for i,f in enumerate(F):
        m=f["main"]; ys,xs=np.where(m); bot=ys.max(); g=G[f["row"]]; g=bot if g-bot<9 or act in("idle","sleep") else g; cx=float(xs.mean())
        if act in("idle","sleep"): foot=m[bot-26:bot+1].any(0); fx=np.where(foot)[0]; cx=(fx.min()+fx.max())/2
        ys2,xs2=np.where(f["img"][...,3]>.02); y0,y1,x0,x1=ys2.min(),ys2.max()+1,xs2.min(),xs2.max()+1; im=resize(f["img"][y0:y1,x0:x1],max(1,round((x1-x0)*k)),max(1,round((y1-y0)*k))); out.append(dict(img=im.astype(np.float32),px=(cx-x0)*k,py=(g-y0)*k,air=(g-bot)*k,head=(H[i][3]-cx)*k if H[i][3] else 0,err=H[i][0],hs=H[i][1],rot=H[i][2]))
    if verbose: print(f"{act:7}{dog:9} ti le to {s:.2f} -> x{k:.3f}  dau tung khung:"," ".join(f"{h[1]:.2f}/{h[2]:+d}" for h in H),"| cach dat:"," ".join(f"{o['air']:.0f}" for o in out),"| rong",[o["img"].shape[1] for o in out])
    return out
def canvas(o,W=300,H=250,PX=150,GY=225):
    c=blank(W,H); over(c,o["img"],PX-o["px"],GY-o["py"]); return c

# ============================================================ ghép thành một ảnh + json
SPT=dict(leader=.75,listener=1.3,tracker=1.6,alarm=.95,sleeper=1.3,patrol=2.0,clever=1.1); ACT=["idle","walk","run","attack","stun","search","special"]; FEET=79
ORDER={("tracker","idle"):[1,2,3,3,4,5,6,5],("sleeper","sleep"):[0,1,2,3,4,5,7,7]}      # khung 1 va 8 cua to nay dat chan khac cho: bo, tho bang sau khung giua
def step(fr):
    # quang duong ban chan dang dat lui lai sau moi khung (don vi 1/100)
    c=[]
    for o in fr:
        a=o["img"][...,3]>.5; g=int(round(o["py"])); r=a[max(0,g-7):g+1]; xs=np.where(r.any(0))[0]; c.append((xs.mean()-o["px"]) if len(xs) and o["air"]<3 else None)
    return c
def build(dog,acts=None,preview=True):
    N=dog.capitalize(); A=(acts or ACT)+(["jump"] if dog in("leader","clever") and not acts else [])+(["sleep"] if dog=="sleeper" and not acts else []); clips=[]; items=[]; rows=[]; info={}
    for act in A:
        p=sheet(dog,act)
        if not os.path.exists(p): print("  thieu",act,dog); continue
        fr=align(dog,act); info[act]=step(fr); ids=[]
        od=ORDER.get((dog,act)) or list(range(len(fr))); at={}      # khung khong dung thi khong ghep vao anh
        for q in od:
            if q not in at: at[q]=len(items); items.append(fr[q])
            ids.append(at[q])
        clips.append(dict(name=act.capitalize()+"_"+N,loop=act not in("special","jump"),length=1.0,frames=ids)); rows.append([canvas(o) for o in fr])
    L=dict(idle=1.7,walk=.8,search=.7,attack=1.0,stun=1.2,special=SPT[dog],jump=.5,sleep=2.6); s=info["run"]; st=[a-b for a,b in ((s[1],s[2]),(s[5],s[6])) if a is not None and b is not None]; stride=float(np.mean(st))*8/100 if st else 3.6; stride=min(4.4,max(3.0,stride))
    for c in clips: a=c["name"].split("_")[0].lower(); c["length"]=round(stride/7.5,3) if a=="run" else L[a]
    TW=2048; P=2; order=sorted(range(len(items)),key=lambda i:(-items[i]["img"].shape[0],-items[i]["img"].shape[1])); pos={}; sh=[]; y=P
    for i in order:
        h,w=items[i]["img"].shape[:2]
        for q in sh:
            if q[1]>=h and q[2]+w+P<=TW: pos[i]=(q[2],q[0]); q[2]+=w+P; break
        else: sh.append([y,h,P+w+P]); pos[i]=(P,y); y+=h+P
    TH=(y+3)//4*4; o=blank(TW,TH); out=[]
    for i,t in enumerate(items):
        x,yy=pos[i]; im=t["img"]; h,w=im.shape[:2]; o[yy:yy+h,x:x+w]=im; out.append(dict(x=int(x),y=int(TH-yy-h),w=int(w),h=int(h),px=round(t["px"]/w,5),py=round(1-(t["py"]-FEET)/h,5)))
    save(o,HERE+f"out/Dog_{N}.png"); json.dump(dict(dog=N,width=TW,height=TH,stride=round(stride,2),clips=clips,frames=out),open(HERE+f"out/Dog_{N}.json","w")); print(N,len(items),"khung",TW,TH,"sai chan chay %.2f"%stride,"buoc",[None if v is None else round(v) for v in s])
    if preview: strip([f for r in rows for f in r],HERE+f"xem/bo_{dog}.png",z=.72,ground=225)

if __name__ == "__main__":
    os.makedirs(HERE + "out", exist_ok=True); os.makedirs(HERE + "xem", exist_ok=True)
    for d in sys.argv[1:] or DOGS: build(d)
