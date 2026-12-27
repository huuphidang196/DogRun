from khoa import *
t=full(A+"cay_da/result.png",300); a,b,c,d=bbox(t); print("cay",a,b,c,d); PPU=1238/16.5; out("Cay_Da",t[b:d,a:c],PPU,ox=a,oy=b)
d6=full(A+"do_da/result.png"); H,W=d6.shape[0]//2,d6.shape[1]//3
def cell(i): return trim(d6[i//3*H:(i//3+1)*H,i%3*W:(i%3+1)*W],1)
for i,(n,w) in enumerate((("Gieng_Lang",2.9),("Quan_Nuoc_Che",3.3),("Ghe_Da",2.7),("Bang_Tin_Lang",2.9),("Xe_Kem",2.7))): p=cell(i); p=scale(p,w*110/p.shape[1]); out(n,p,110)
L=cell(5); m=L[...,3]>.4; print("den",L.shape)      # ba chiec den, moi chiec co day treo: cat ngay duoi thanh tre
Image.fromarray((over(np.dstack([np.full(L.shape[:2],.3),np.full(L.shape[:2],.55),np.full(L.shape[:2],.3),np.ones(L.shape[:2])]).astype(np.float32),L,0,0) is None) and np.zeros((1,1),np.uint8) or np.zeros((1,1),np.uint8)) if False else None
save(L,S+"qc/den.png"); xong("cay.json")
bg=blank(1300,1200); bg[...,:3]=(.42,.62,.95); bg[...,3]=1; over(bg,scale(load(O+"Cay_Da.png"),.8),10,10); x=1010; y=10
for n in("Gieng_Lang","Ghe_Da","Bang_Tin_Lang"): p=load(O+n+".png"); over(bg,scale(p,.85),x,y); y+=int(p.shape[0]*.85)+14
over(bg,load(O+"Quan_Nuoc_Che.png"),20,940); over(bg,load(O+"Xe_Kem.png"),420,940); over(bg,scale(L,.7),760,960)
Image.fromarray((bg[...,:3].clip(0,1)*255).astype(np.uint8)).save(S+"qc/cay_da_tach.png")
