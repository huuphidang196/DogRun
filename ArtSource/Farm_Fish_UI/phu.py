from khoa import *; from scipy import ndimage as nd
G="E:/Make/Learn_Unity/Dog Run/Assets/_Data/Sprites/4.Village_Asset_04/"
# --- ba cu ban nuoc: 6 khung, canh theo ghe
t=full(A+"ba_cu/result.png"); H,W=t.shape[0]//2,t.shape[1]//3; fr=[t[r*H:(r+1)*H,c*W:(c+1)*W] for r in range(2) for c in range(3)]
def stool(f): m=f[...,3]>.5; g=np.where(m.any(1))[0].max(); xs=np.where(m[g-60:g-20].any(0))[0]; return (xs.min()+xs.max())/2,g
L=[(f,)+stool(f) for f in fr]; print([(round(x),g) for f,x,g in L]); k=110/277
l=max(x-bbox(f)[0] for f,x,g in L)+4; r=max(bbox(f)[2]-x for f,x,g in L)+4; u=max(g-bbox(f)[1] for f,x,g in L)+4; d=4; half=max(l,r); cw=int(np.ceil(2*half*k)); ch=int(np.ceil((u+d)*k)); cw+=(-cw)%4; ch+=(-ch)%4; sh=blank(cw*3,ch*2)
for i,(f,x,g) in enumerate(L): z=resize(f,round(f.shape[1]*k),round(f.shape[0]*k)); c=blank(cw,ch); over(c,z,cw/2-x*k,(u-g)*k); sh[i//3*ch:(i//3+1)*ch,i%3*cw:(i%3+1)*cw]=c
out("Ba_Ban_Nuoc",sh,110,cw=cw,ch=ch,px=.5,py=1-u*k/ch)
# --- den long: ba chiec rieng, pivot o dinh day treo
L6=full(A+"do_da/result.png"); H,W=L6.shape[0]//2,L6.shape[1]//3; e=trim(L6[H:,2*W:],1); print("den",e.shape)
for n,(x0,x1),w in (("Den_Vang",(0,117),.92),("Den_Sao",(118,299),1.25),("Den_Do",(300,e.shape[1]),.92)):
    c=e[45:,x0:x1].copy(); lab,_=nd.label(c[...,3]>.3); ids=np.bincount(lab.ravel()); ids[0]=0; keep=lab==ids.argmax(); keep=nd.binary_dilation(keep,iterations=2); c[~keep]=0; c=trim(c,1); c=scale(c,w*110/c.shape[1]); top=np.where(c[:6,:,3].max(0)>.3)[0]; out(n,c,110,px=float(top.mean()/c.shape[1]))
# --- san gach goc da: dung dung mau gach san co cua lang, chi cat hinh san
src=np.asarray(Image.open(G+"Vivid_Scene7/Ground_Materials_Vivid.png").convert("RGB")).astype(np.float32)/255; print("vat lieu",src.shape); q=src.shape[1]//4; br=src[:q,2*q:3*q]
P=64; RX,RY=9.9,4.9; w,h=int((RX*2+3.4)*P)//4*4,int((RY*2+3)*P)//4*4; Y,X=np.mgrid[0:h,0:w].astype(np.float32); x=(X-w/2)/P; y=(h/2-Y)/P
u=((x-10)*.156)%1; v=((y-.6)*.156)%1; tex=np.stack([nd.map_coordinates(br[...,i],[(1-v)*(q-1),u*(q-1)],order=1,mode="grid-wrap") for i in range(3)],-1)
rng=np.random.default_rng(7); noise=sum(a*nd.zoom(rng.standard_normal((int(h/s)+3,int(w/s)+3)),s,order=3)[:h,:w] for a,s in ((.26,150),(.2,70),(.08,30)))
dist=((np.abs(x/RX)**2.5+np.abs(y/RY)**2.5)**(1/2.5)-1)*RY+noise+.25; el=tex@np.array([.3,.59,.11],np.float32); s=dist+(.5-el)*1.3; a=np.clip((.28-s)/.38,0,1); a=a*a*(3-2*a)*.97; out("San_Goc_Da",np.dstack([tex,a]).astype(np.float32),P)
# --- khung chon o ruong: bon goc, chung mot to, pivot la tam o
f=full(A+"khung_o/result.png"); k=3.86*110/1012; cx,cy=(121+1133)/2,(137+1118)/2; g=resize(f,round(f.shape[1]*k),round(f.shape[0]*k)); g=even(g); out("Khung_O_Ruong",g,110,cx=cx*k,cy=cy*k)
b=np.asarray(Image.open(A+"khung_sang/result.png").convert("L")).astype(np.float32)/255; b=nd.gaussian_filter(b,7); b=b/b.max(); a=np.clip((b-.004)/.9,0,1)**.5; n=int(1254/975*3.62*64); n+=(-n)%4; out("Khung_Sang",resize(np.dstack([np.ones_like(a)]*3+[a]).astype(np.float32),n,n),64)
# --- bang cau ca
t=full(A+"bang_cau/result.png",60); z=.68
for n,(x0,y0,x1,y1),s in (("Bang_Cho",(0,25,1672,300),z),("Bang_Can",(0,312,1672,596),z),("Phao_Cho",(30,605,425,930),.56),("Phao_Can",(445,640,870,930),.56),("Ca_Nhay",(905,605,1335,930),.56),("Cham_Than",(1420,620,1590,920),.56)): p=trim(t[y0:y1,x0:x1],1); out(n,scale(p,s),100)
xong("phu.json")
bg=blank(1500,1300); bg[...,:3]=(.55,.75,.45); bg[...,3]=1; over(bg,scale(load(O+"San_Goc_Da.png"),.75),20,10); over(bg,load(O+"Khung_Sang.png"),1080,20); over(bg,scale(load(O+"Khung_O_Ruong.png"),.62),1080,20); over(bg,scale(load(O+"Ba_Ban_Nuoc.png"),1),20,600); X=700
for n in("Den_Vang","Den_Sao","Den_Do"): p=load(O+n+".png"); over(bg,p,X,620); X+=p.shape[1]+20
over(bg,load(O+"Bang_Cho.png"),20,1000-20); over(bg,load(O+"Bang_Can.png"),20,1160); X=1150
for n in("Phao_Cho","Phao_Can","Cham_Than"): p=load(O+n+".png"); over(bg,p,1160,X-450); X+=p.shape[0]+12
over(bg,load(O+"Ca_Nhay.png"),1240,1090); Image.fromarray((bg[...,:3].clip(0,1)*255).astype(np.uint8)).save(S+"qc/phu_tach.png")
