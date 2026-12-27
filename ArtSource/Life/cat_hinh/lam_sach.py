# Bỏ phần tím còn sót của nền: điểm tím đậm thành trong suốt, viền ám tím thì khử màu
import sys,os,glob; sys.stdout.reconfigure(encoding="utf-8")
from PIL import Image
import numpy as np
from scipy import ndimage as nd
os.chdir("E:/Make/Learn_Unity/Dog Run"); OUT="C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/sach/"
def clean(a,box=None):
    a=a.copy().astype(np.float32); r,g,b,al=a[...,0],a[...,1],a[...,2],a[...,3]; lo=np.minimum(r,b)
    strong=(al>20)&(lo>95)&(g<lo*.5)&(abs(r-b)<95)
    if box is not None: keep=np.zeros(strong.shape,bool); x0,y0,x1,y1=box; keep[y0:y1,x0:x1]=True; strong&=keep
    near=nd.binary_dilation(strong,iterations=3)&~strong; tint=near&(al>0)&(lo>g*1.12)&(abs(r-b)<110)
    if box is not None: tint&=keep
    k=np.clip((lo-g)/np.maximum(lo,1),0,1); na=al.copy(); na[strong]=0; na[tint]=al[tint]*(1-.55*k[tint]); m=np.minimum(lo,g*1.08); r2=np.where(tint,np.minimum(r,m+8),r); b2=np.where(tint,np.minimum(b,m+8),b)
    o=np.stack([r2,g,b2,na],-1); return np.clip(o,0,255).astype(np.uint8),int(strong.sum())
if __name__=="__main__":
    want={}
    for line in open("Temp/ds_hinh.txt",encoding="utf-8"):
        p,n,x,y,w,h,tw,th,c=line.rstrip("\n").split("|")
        if n in sys.argv[1].split(","): want.setdefault(p,[]).append((n,)+tuple(map(int,(x,y,w,h,tw,th))))
    for p,l in want.items():
        a=np.asarray(Image.open(p).convert("RGBA")); o=a
        for n,x,y,w,h,tw,th in l:
            k=a.shape[1]/tw; box=(int(x*k),a.shape[0]-int((y+h)*k),int((x+w)*k),a.shape[0]-int(y*k)); o,c=clean(o,box); print(n,"bo",c,"diem")
        f=OUT+os.path.basename(p); Image.fromarray(o).save(f); print("  ->",f,a.shape[:2])
