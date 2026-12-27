# Chữ XÃ LỆ THỦY trên biển cổng ở màn mở đầu, uốn theo khung biển. Chạy bằng Python có numpy, scipy, pillow, opencv.
import numpy as np
from PIL import Image
from scipy import ndimage as nd
def key(p):                                   # nen magenta -> trong suot, khu vien tim
    im=p if isinstance(p,Image.Image) else Image.open(p); c=np.asarray(im.convert("RGB")).astype(np.float32)/255; k=np.minimum(c[...,0],c[...,2])-c[...,1]; a=np.clip(1-(k-.30)/.55,0,1); a[a<.04]=0; fg=(c-(1-a[...,None])*np.array([1,0,1],np.float32))/np.maximum(a[...,None],1e-3); fg=fg.clip(0,1); s=np.clip(np.minimum(fg[...,0],fg[...,2])-fg[...,1]-.10,0,None); fg[...,0]-=s*.75; fg[...,2]-=s*.75; return despeck(np.dstack([fg,a]))
def despeck(x,n=60):
    l,c=nd.label(x[...,3]>.08); 
    if c==0: return x
    z=nd.sum(np.ones_like(l),l,range(1,c+1)); bad=np.isin(l,[i+1 for i,v in enumerate(z) if v<n]); x=x.copy(); x[bad]=0; return x
def bbox(x,t=.15): ys,xs=np.where(x[...,3]>t); return xs.min(),ys.min(),xs.max()+1,ys.max()+1
def trim(x,p=2): a,b,c,d=bbox(x); return x[max(0,b-p):d+p,max(0,a-p):c+p]
def pre(x): y=x.copy(); y[...,:3]*=y[...,3:]; return y
def unpre(x): y=x.copy(); y[...,:3]/=np.maximum(y[...,3:],1e-4); return y.clip(0,1)
def resize(x,w,h):
    y=pre(x); return unpre(np.dstack([np.asarray(Image.fromarray(y[...,i].astype(np.float32),"F").resize((int(w),int(h)),Image.LANCZOS)) for i in range(4)]))
def scale(x,k): return resize(x,max(1,round(x.shape[1]*k)),max(1,round(x.shape[0]*k)))
def fit(x,w,h): return scale(x,min(w/x.shape[1],h/x.shape[0]))
def blank(w,h): return np.zeros((int(h),int(w),4),np.float32)
def over(dst,src,x,y):
    x,y=int(round(x)),int(round(y)); H,W=dst.shape[:2]; h,w=src.shape[:2]; x0,y0=max(0,x),max(0,y); x1,y1=min(W,x+w),min(H,y+h)
    if x1<=x0 or y1<=y0: return dst
    s=src[y0-y:y1-y,x0-x:x1-x]; d=dst[y0:y1,x0:x1]; a=s[...,3:]; oa=a+d[...,3:]*(1-a); d[...,:3]=np.where(oa>1e-4,(s[...,:3]*a+d[...,:3]*d[...,3:]*(1-a))/np.maximum(oa,1e-4),0); d[...,3:]=oa; return dst
def bleed(x,n=6):                             # keo mau vien ra vung trong suot de khi thu nho khong bi vien den
    m=x[...,3]>.02; i=nd.distance_transform_edt(~m,return_distances=False,return_indices=True); y=x.copy(); y[...,:3]=x[...,:3][i[0],i[1]]; y[...,3]=x[...,3]; return y
def save(x,p): Image.fromarray((bleed(x)*255+.5).clip(0,255).astype(np.uint8),"RGBA").save(p,optimize=True)
def load(p): return np.asarray(Image.open(p).convert("RGBA")).astype(np.float32)/255

import cv2; S=""; import numpy as np; from PIL import ImageDraw,ImageFont; from scipy.interpolate import LinearNDInterpolator
P="E:/Make/Learn_Unity/Dog Run/"; K=4; X0,Y0,X1,Y1=1250,384,1498,470
# mep trong cua khung (toa do hinh nen 1672x941)
top=np.polyfit([1263,1290,1310,1350,1390,1430,1460,1484],[418,405.5,400.5,394.6,393.2,395.8,401,408.5],4); bot=np.polyfit([1274,1290,1330,1360,1385,1410,1440,1469],[457.5,454.2,445.8,442.2,441,442,446.3,451.5],4)
def grid(n=161,m=41):
    u,v=np.meshgrid(np.linspace(0,1,n),np.linspace(0,1,m)); tx=1263+(1484-1263)*u; ty=np.polyval(top,tx); bx=1274+(1469-1274)*u; by=np.polyval(bot,bx); return u,v,tx+(bx-tx)*v,ty+(by-ty)*v
u,v,x,y=grid(); pts=np.c_[x.ravel(),y.ravel()]; fu=LinearNDInterpolator(pts,u.ravel()); fv=LinearNDInterpolator(pts,v.ravel())
gx,gy=np.meshgrid((np.arange((X1-X0)*K)+.5)/K+X0,(np.arange((Y1-Y0)*K)+.5)/K+Y0); U=np.nan_to_num(fu(gx,gy),nan=-1).astype(np.float32); V=np.nan_to_num(fv(gx,gy),nan=-1).astype(np.float32)
W,H=2400,520      # ti le dung bang chieu dai / chieu cao khung bien
def text(font,size,s="XÃ LỆ THỦY",track=10,word=60):
    # ve rong tay roi dat phan muc vao chinh giua chieu cao khung, chua le tren duoi bang nhau
    f=ImageFont.truetype(font,size); im=Image.new("L",(W,H*2),0); d=ImageDraw.Draw(im); w=sum((f.getlength(c)+track) if c!=" " else word for c in s)-track; x=(W-w)/2
    for c in s:
        if c==" ": x+=word; continue
        d.text((x,H*.6),c,font=f,fill=255); x+=f.getlength(c)+track
    m=np.asarray(im).astype(np.float32)/255; ys=np.where(m.max(1)>.1)[0]; h=ys[-1]-ys[0]; print("muc cao",h,"/",H,"rong",round(w),"/",W); y=ys[0]-(H-h)//2; o=np.zeros((H,W),np.float32); src=m[max(0,y):y+H]; o[:src.shape[0]]=src; return o
def warp(m): return (V<.99)*(V>.01)* cv2.remap(m,U*W-.5,V*H-.5,cv2.INTER_AREA if False else cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT,borderValue=0)
def make(font,size,out,**k):
    m=text(font,size,**k); m=cv2.GaussianBlur(m,(0,0),1.2); a=warp(m); r=lambda t,px:cv2.dilate(t,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(px*2+1,px*2+1)))
    edge=cv2.GaussianBlur(r(a,5),(0,0),.8); hi=np.roll(np.roll(edge,5,0),2,1)*(1-edge); t=np.clip((gy-Y0-20)/44,0,1)[...,None].astype(np.float32); fill=np.array((.80,.27,.13),np.float32)*(1-t)+np.array((.62,.17,.09),np.float32)*t; line=np.array((.30,.11,.06),np.float32); shine=np.array((1,.97,.84),np.float32)
    o=np.zeros(a.shape+(4,),np.float32); 
    def lay(c,al): 
        nonlocal o; al=al[...,None]; oa=al+o[...,3:]*(1-al); o[...,:3]=np.where(oa>1e-4,(c*al+o[...,:3]*o[...,3:]*(1-al))/np.maximum(oa,1e-4),0); o[...,3:]=oa
    lay(shine,hi*.9); lay(line,edge); lay(fill,a); g=np.clip(a-np.roll(a,4,0),0,1)*a; lay(np.array((1,.62,.40),np.float32),g*.75); save(o.clip(0,1),out); return o
def preview(o,name):
    bg=np.asarray(Image.open(P+"Assets/_Data/Sprites/5.Story/Begin_BG.png").convert("RGB")).astype(np.float32)/255; c=cv2.resize(bg[330:560,1180:1580],None,fx=K,fy=K,interpolation=cv2.INTER_CUBIC).clip(0,1); y,x=(Y0-330)*K,(X0-1180)*K; q=c[y:y+o.shape[0],x:x+o.shape[1]]; q[:]=q*(1-o[...,3:])+o[...,:3]*o[...,3:]; return Image.fromarray((c*255).astype(np.uint8)).resize((800,460),Image.LANCZOS)

if __name__=="__main__": make(P+"Assets/Baloo2_ExtraBold_Unity_Package/Fonts/Baloo2-ExtraBold.ttf",400,P+"Assets/_Data/Sprites/5.Story/Begin_Gate_Sign.png",track=22,word=112)
