# hinh cac ngay le: lf_le1, lf_le2, lf_lan, lf_lich, tranh_giao_thua
import sys,json; sys.path.insert(0,"C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/life"); from cat import *; from scipy import ndimage
I=icons("lf_le1",4,3,["ic_thiep","ic_lich","ic_ao_moi","ic_tre","ic_troi_nuoc","ic_banh_giay","ic_hong_do","ic_hong_trang","ic_bo_hoa","ic_com_ruou","ic_la_thuoc","ic_co_sao"],200)
C=cells("lf_le2",4,2)
def crop(x): b=bbox(x[...,3]); return x[b[1]:b[3],b[0]:b[2]]
def fit(x,s): h,w=x.shape[:2]; k=s/max(w,h); return shrink(x,max(1,round(w*k)),max(1,round(h*k)))
def region(name,x0,y0,x1,y1):      # hinh lan sang o ben canh: cat theo khung rieng, chi giu khoi lon nhat va cac manh gan no
    x=despeck(key(name))[y0:y1,x0:x1].copy(); return x
R=region("lf_le1",287,850,612,1190); I=[q for q in I if q[0]!="ic_com_ruou"]+[("ic_com_ruou",fit(crop(R),200),.5,.5)]
V3=region("lf_le2",912,195,1240,535); G=C[5].copy(); G[...,0]=np.minimum(G[...,0],G[...,1]*1.02)
I+=[("ic_phao_hoa",fit(crop(C[4]),196),.5,.5),("phao_vang",fit(crop(V3),300),.5,.5),("phao_do",fit(crop(C[4]),290),.5,.5),("phao_xanh",fit(crop(G),290),.5,.5),("dau_do",fit(crop(C[7]),180),.5,.5)]
x=C[6]; lab,n=ndimage.label(x[...,3]>.1,structure=np.ones((3,3))); sz=ndimage.sum(np.ones(lab.shape),lab,range(1,n+1)); big=sorted([i+1 for i in range(n) if sz[i]>300],key=lambda i:-sz[i-1]); print("canh dao",len(big))
for k,i in enumerate(big[1:4]): m=ndimage.binary_dilation(lab==i,iterations=2); y=x.copy(); y[...,3]*=m; I.append(("canh_dao_"+str(k),fit(crop(y),56),.5,.5))
pack("Life_Holiday_1",I,100,2048,1024)
V=90; pack("Life_Holiday_2",actor("lf_lan",4,2,[("lan",[0,1,2,3,4,5,6,7],2.5)],V)+actor("lf_le2",4,2,[("ca_tren",[0,1,2],1.6)],V)+[("co_dung",fit(crop(cells("lf_le1",4,3)[11]),round(2.2*V)),.12,0.)],V,2048,1024)
x=despeck(key("lf_lich")); y=crop(x); h,w=y.shape[:2]; single("Lich_Bloc",shrink(y,800,round(h*800/w)),100)
im=Image.open(A+"tranh_giao_thua/result.png").convert("RGB").resize((1200,800),Image.LANCZOS); single("Tranh_Giao_Thua",np.dstack([np.asarray(im).astype(np.float32)/255,np.ones((800,1200),np.float32)]),100)
p=P+"ArtSource/Life/layout.json"; j=json.load(open(p,encoding="utf-8")); new={s["path"] for s in sheets}; j["sheets"]=[s for s in j["sheets"] if s["path"] not in new]+sheets; json.dump(j,open(p,"w",encoding="utf-8"),ensure_ascii=False,indent=1); print(len(j["sheets"]),"to")
bg=Image.new("RGB",(2048,1500),(120,165,110)); a=Image.open(P+D+"Life_Holiday_1.png"); bg.paste(a,(0,0),a); b=Image.open(P+D+"Life_Holiday_2.png"); bg.paste(b,(0,a.height+6),b); bg.crop((0,0,2048,a.height+b.height+10)).save(P+"Temp/Shots/le1.jpg",quality=92)
