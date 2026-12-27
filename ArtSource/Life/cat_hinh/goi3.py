import sys; sys.path.insert(0,"C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/life"); from cat import *
V=90
B=props("lf_san1",3,2,[("san_xich_du",2.9),("san_be_ca",2.0),("san_chuong_ga",2.3),("san_ghe_tre",1.7),("san_gian_bau",2.8),("san_nha_cho",2.0)],V)+props("lf_san2",3,2,[("san_bap_benh",1.4),("san_den_sao",3.3),("san_chong_chong",2.8),("san_chau_hoa",2.1),("san_vong",1.75),("san_chuong_gio",2.3)],V)+props("lf_quan",3,2,[("quan_ban",1.45),("quan_noi",1.9),("quan_quat",1.95),("quan_tu",2.0),("quan_tivi",2.3),("quan_den",2.5)],V)
def khu_tim(p):      # kinh, hoi nuoc bi am tim: keo ve trang xanh nhat
    m=np.clip((np.minimum(p[...,0],p[...,2])-p[...,1]-.03)/.12,0,1)*(p[...,3]>0); g=p[...,1:2]; k=np.dstack([g+.30*(1-g),g+.38*(1-g),g+.42*(1-g)]); q=p.copy(); q[...,:3]=p[...,:3]*(1-m[...,None])+k*m[...,None]; return q
B=[(n,khu_tim(p) if n in ("quan_tu","quan_noi") else p,x,y) for n,p,x,y in B]
pack("Life_Props_1",B,V)
C=props("lf_tet",3,2,[("tet_dao",2.7),("tet_quat",2.2),("tet_neu",3.6),("tet_ban",1.6),("tet_noi",2.0),("tet_lan",1.8)],V)+props("lf_trungthu",3,2,[("tt_cong",3.2),("tt_trang",3.1),("tt_ban",1.6),("tt_trong",2.0),("tt_ca",2.1),("tt_ong_dia",1.8)],V)+props("lf_kho",3,2,[("to_ong",1.9),("chuong_vit",1.6),("lo_rao",2.1),("bien_go",2.1),("chong_lop",1.5),("man_chieu",3.4)],V)
pack("Life_Props_2",C,V)
G=icons("lf_lon",4,2,["lon_chong","lon_dung","lon_nghieng","lon_nam","lon_bay","lon_bui","lon_dep",""],250)+icons("lf_dieu",4,2,["dieu_to","dieu_en","dieu_cot","dieu_giong","dieu_may","dieu_gio","dieu_cuon","dieu_vong"],290)+icons("lf_bia",4,1,["bia_he","bia_trung_thu","bia_tet","bia_cho"],380)
pack("Life_Games",G,100)
x=despeck(key("lf_so")); b=bbox(x[...,3]); y=x[b[1]:b[3],b[0]:b[2]]; h,w=y.shape[:2]; single("So_Ky_Niem",shrink(y,1500,round(h*1500/w)),100)
x=despeck(key("lf_thu")); b=bbox(x[...,3]); y=x[b[1]:b[3],b[0]:b[2]]; h,w=y.shape[:2]; single("La_Thu",shrink(y,round(w*1000/h),1000),100)
for n,f,W in (("nen_dinh","Nen_San_Dinh",1440),("nen_oanquan","Nen_O_An_Quan",1536),("nen_nhay","Nen_Goc_Da",1440),("nen_bong","Nen_San_Bong",1440)):
    im=Image.open(A+n+"/result.png").convert("RGBA"); im=im.resize((W,round(W*im.height/im.width)),Image.LANCZOS); single(f,np.asarray(im).astype(np.float32)/255,100)
