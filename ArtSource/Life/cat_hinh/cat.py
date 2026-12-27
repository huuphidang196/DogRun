# cat.py: tach nen, cat o, thu nho, dong goi thanh to hinh + layout.json cho menu 28
import sys,json,os; import numpy as np; from PIL import Image, ImageFilter
S="C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/"; A=S+"art/out/"; P="E:/Make/Learn_Unity/Dog Run/"; D="Assets/_Data/Sprites/9.Life/"
def key(name):
    c=np.asarray(Image.open(A+name+"/result.png").convert("RGB")).astype(np.float32)/255; k=np.minimum(c[...,0],c[...,2])-c[...,1]
    core=Image.fromarray(((k>.72)*255).astype(np.uint8)); near=np.asarray(core.filter(ImageFilter.MaxFilter(9)))>0        # chi xoa vien sat vung tim dam, mau hong ben trong giu nguyen
    a=np.ones(k.shape,np.float32); soft=np.clip(1-(k-.05)/.80,0,1); a[near]=soft[near]; a[a<.06]=0; a[a>.95]=1
    fg=np.where((a<1)[...,None],(c-(1-a[...,None])*np.array([1,0,1],np.float32))/np.maximum(a[...,None],1e-3),c).clip(0,1)
    s=np.clip(np.minimum(fg[...,0],fg[...,2])-fg[...,1]-.03,0,None)*near; fg[...,0]-=s*.9; fg[...,2]-=s; return np.dstack([fg.clip(0,1),a]).astype(np.float32)
def pil(x): return Image.fromarray((x.clip(0,1)*255+.5).astype(np.uint8),"RGBA")
def shrink(x,w,h):
    y=x.copy(); y[...,:3]*=y[...,3:]; im=[Image.fromarray(y[...,i]).resize((w,h),Image.LANCZOS) for i in range(4)]; z=np.dstack([np.asarray(i) for i in im]); a=z[...,3:].clip(0,1); z=np.dstack([(z[...,:3]/np.maximum(a,1e-3)).clip(0,1),a]); z[a[...,0]<.02]=0; return z
def bbox(a,t=.12):
    r=np.where((a>t).any(1))[0]; c=np.where((a>t).any(0))[0]; return None if len(r)==0 else (c[0],r[0],c[-1]+1,r[-1]+1)
def despeck(x,cut=60):          # bo dom le nho hon cut pixel
    from collections import deque; a=x[...,3]>.12; h,w=a.shape; seen=np.zeros_like(a); 
    small=Image.fromarray((a*255).astype(np.uint8)); f=4; g=np.asarray(small.resize((w//f,h//f),Image.BOX))>20; gh,gw=g.shape; lab=np.zeros(g.shape,int); n=0; keep=np.zeros(g.shape,bool)
    for y0,x0 in zip(*np.where(g)):
        if lab[y0,x0]: continue
        n+=1; q=deque([(y0,x0)]); lab[y0,x0]=n; pts=[]
        while q:
            y,x1=q.popleft(); pts.append((y,x1))
            for yy,xx in ((y+1,x1),(y-1,x1),(y,x1+1),(y,x1-1)):
                if 0<=yy<gh and 0<=xx<gw and g[yy,xx] and not lab[yy,xx]: lab[yy,xx]=n; q.append((yy,xx))
        if len(pts)*f*f>=cut:
            for y,x1 in pts: keep[y,x1]=True
    m=np.asarray(Image.fromarray((keep*255).astype(np.uint8)).resize((w,h),Image.NEAREST).filter(ImageFilter.MaxFilter(5)))>0; x[...,3]*=m; return x
def border(x,f=4):       # bo manh nho cua o ben canh lan sang (cham mep o va be hon 8% hinh chinh)
    from collections import deque; h,w=x.shape[:2]; g=np.asarray(Image.fromarray(((x[...,3]>.12)*255).astype(np.uint8)).resize((w//f,h//f),Image.BOX))>20; gh,gw=g.shape; lab=np.zeros(g.shape,int); L=[]
    for y0,x0 in zip(*np.where(g)):
        if lab[y0,x0]: continue
        n=len(L)+1; q=deque([(y0,x0)]); lab[y0,x0]=n; c=0; e=False
        while q:
            y,k=q.popleft(); c+=1; e|=y<=1 or k<=1 or y>=gh-2 or k>=gw-2
            for yy in (y-1,y,y+1):
                for kk in (k-1,k,k+1):
                    if 0<=yy<gh and 0<=kk<gw and g[yy,kk] and not lab[yy,kk]: lab[yy,kk]=n; q.append((yy,kk))
        L.append((c,e))
    if not L: return x
    big=max(c for c,e in L); bad=[i+1 for i,(c,e) in enumerate(L) if e and c<big*.08]
    if not bad: return x
    m=np.asarray(Image.fromarray((np.isin(lab,bad)*255).astype(np.uint8)).resize((w,h),Image.NEAREST).filter(ImageFilter.MaxFilter(9)))>0; x=x.copy(); x[...,3][m]=0; return x
def cells(name,c,r): x=despeck(key(name)); h,w=x.shape[:2]; return [border(x[round(j*h/r):round((j+1)*h/r),round(i*w/c):round((i+1)*w/c)].copy()) for j in range(r) for i in range(c)]
def icons(name,c,r,names,size):
    o=[]
    for x,n in zip(cells(name,c,r),names):
        if not n: continue
        b=bbox(x[...,3]); y=x[b[1]:b[3],b[0]:b[2]]; h,w=y.shape[:2]; s=size/max(w,h); y=shrink(y,max(1,round(w*s)),max(1,round(h*s))); o.append((n,y,.5,.5))
    return o
def props(name,c,r,items,ppu):  # items: (ten, cao unit); diem neo o day
    o=[]
    for x,it in zip(cells(name,c,r),items):
        if not it: continue
        n,H=it; b=bbox(x[...,3]); y=x[b[1]:b[3],b[0]:b[2]]; h,w=y.shape[:2]; s=H*ppu/h; o.append((n,shrink(y,max(1,round(w*s)),max(1,round(h*s))),.5,0.))
    return o
def actor(name,c,r,groups,ppu): # groups: (ten, [o...], cao unit cua khung dau): moi khung cung co, cung diem neo day
    cs=cells(name,c,r); o=[]
    for n,idx,H in groups:
        fr=[cs[i] for i in idx]; bs=[bbox(f[...,3]) for f in fr]; x0=min(b[0] for b in bs); x1=max(b[2] for b in bs); y0=min(b[1] for b in bs); y1=max(b[3] for b in bs); base=bs[0]; mid=(base[0]+base[2])/2; half=max(mid-x0,x1-mid); s=H*ppu/(base[3]-base[1])
        X0,X1=int(np.floor(mid-half)),int(np.ceil(mid+half))
        for k,f in enumerate(fr):
            pad=np.zeros((y1-y0,X1-X0,4),np.float32); a0,a1=max(0,X0),min(f.shape[1],X1); pad[:,a0-X0:a1-X0]=f[y0:y1,a0:a1]; o.append((n+"_"+str(k),shrink(pad,round(pad.shape[1]*s),round(pad.shape[0]*s)),.5,0.))
    return o
sheets=[]
def pack(file,items,ppu,W=2048,H=2048,gap=4):
    it=sorted(items,key=lambda i:-i[1].shape[0]); im=np.zeros((H,W,4),np.float32); x=y=gap; row=0; sp=[]; top=0
    for n,p,px,py in it:
        h,w=p.shape[:2]
        if x+w+gap>W: x=gap; y+=row+gap; row=0
        assert y+h+gap<=H,(file,"day",n,y+h); im[y:y+h,x:x+w]=p; sp.append(dict(name=n,x=float(x),y=float(y),w=float(w),h=float(h),px=float(px),py=float(py))); x+=w+gap; row=max(row,h); top=max(top,y+h+gap)
    top=(top+3)//4*4; im=im[:top]
    for s in sp: s["y"]=float(top-s["y"]-s["h"])
    os.makedirs(P+D,exist_ok=True); pil(im).save(P+D+file+".png"); sheets.append(dict(path=D+file+".png",ppu=float(ppu),sprites=sp)); print(file,W,"x",top,len(sp),"hinh")
def single(file,x,ppu): h,w=x.shape[:2]; w4,h4=w//4*4,h//4*4; pil(x[:h4,:w4]).save(P+D+file+".png"); sheets.append(dict(path=D+file+".png",ppu=float(ppu),sprites=[])); print(file,w4,h4)
def done(f): json.dump(dict(sheets=sheets),open(f,"w"),indent=1)
