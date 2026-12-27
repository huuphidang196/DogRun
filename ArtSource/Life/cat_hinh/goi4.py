import sys; sys.path.insert(0,"C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/life"); from cat import *
for n,f,W in (("nen_dieu","Nen_Troi",1024),("panel_bove","Panel_Bo_Ve",1200)):
    im=Image.open(A+n+"/result.png").convert("RGBA"); im=im.resize((W,round(W*im.height/im.width)),Image.LANCZOS); single(f,np.asarray(im).astype(np.float32)/255,100)
Q=icons("lf_da",4,3,["soi_0","soi_1","soi_2","","quan","mui_ten_trai","mui_ten_phai","ic_tay_chi","ic_ro","ic_bong_da","ic_vong_ngam","ic_dong_xu"],200)
Q+=icons("lf_bosung",3,2,["lop_lan","ic_mu_cau","ic_xo_ca","ic_tat_qc","bao_thoc","ic_hai_chong_xu"],230)
pack("Life_Stones",Q,100,1024,1024)
# chan dung: cung co voi bo chan dung cu (cao 464 px, mep nguc sat day)
R=[]
for x,n in zip(cells("lf_chandung",3,2),["por_me","por_bo","por_co_giao","por_do_choi","por_me_lo","por_co_giao_nghiem"]):
    b=bbox(x[...,3]); y=x[b[1]:b[3],b[0]:b[2]]; h,w=y.shape[:2]; s=min(440/h,440/w); R.append((n,shrink(y,round(w*s),round(h*s)),.5,0.))
pack("Life_Portraits",R,100,2048,2048)
V=90
E1=actor("lf_tre",4,3,[("teo",[0,1,2,3],2.15),("na",[4,5,6,7],2.2),("bom",[8,9,10,11],2.15)],V)+actor("lf_bay_di",4,2,[("ong_bay",[4,5,6,7,0,1,2,3],2.35)],V)
pack("Life_People_3",E1,V,2048,2048)
E2=props("lf_dat",4,2,[("o_ga",.72),("dat_am",.78),("dat_am_giun",.95),("chieu",.8),("bay_mo",1.45),("bay_sap",1.25),("co_dich",2.6),("bo_rau",.95)],V)
pack("Life_Props_3",E2,V,1024,1024)
W2=props("lf_cuoi",2,2,[None,None,("gia_dieu",2.3),("ghe_lon",2.0)],V)
x=despeck(key("lf_o_quan")); b=bbox(x[...,3]); y=x[b[1]:b[3],b[0]:b[2]]; h,w=y.shape[:2]; W2.append(("ban_o_quan",shrink(y,297,round(h*297/w*.82)),.5,.5))
pack("Life_Props_4",W2,V,1024,1024)
X2=icons("lf_cuoi",2,2,["ic_xoai","","",""],150); pack("Life_Icons_3",X2,100,512,512)
