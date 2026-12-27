# tach nen tim, cat, thu nho: dung chung
import sys; S="C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/"; sys.path.insert(0,S); sys.path.insert(0,S+"an")
import numpy as np, json; from img import *; from PIL import Image
A=S+"art/out/"; O=S+"da/out/"; meta={}
def full(path,cut=80):
    c=np.asarray(Image.open(path).convert("RGB")).astype(np.float32)/255; k=np.minimum(c[...,0],c[...,2])-c[...,1]; a=np.clip(1-(k-.05)/.80,0,1); a[a<.06]=0; a[a>.95]=1
    fg=(c-(1-a[...,None])*np.array([1,0,1],np.float32))/np.maximum(a[...,None],1e-3); fg=fg.clip(0,1); s=np.clip(np.minimum(fg[...,0],fg[...,2])-fg[...,1]-.03,0,None); fg[...,0]-=s*.9; fg[...,2]-=s; return despeck(np.dstack([fg.clip(0,1),a]).astype(np.float32),cut)
def even(x): h,w=x.shape[:2]; o=blank((w+3)//4*4,(h+3)//4*4); o[:h,:w]=x; return o
def out(name,x,ppu,**k): x=even(x); save(x,O+name+".png"); meta[name]=dict(w=x.shape[1],h=x.shape[0],ppu=ppu,**{a:float(b) for a,b in k.items()}); print(name,x.shape[1],x.shape[0],"-> %.2f x %.2f o"%(x.shape[1]/ppu,x.shape[0]/ppu))
def xong(f): json.dump(meta,open(O+f,"w"),indent=1)
