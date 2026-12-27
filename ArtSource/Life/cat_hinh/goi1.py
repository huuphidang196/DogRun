import sys; sys.path.insert(0,"C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/life"); from cat import *
from scipy import ndimage
def sach(items,names,cut=.05):     # bo manh vun cua hinh ben canh: chi giu cac khoi lon hon cut khoi lon nhat
    o=[]
    for n,x,px,py in items:
        if n in names:
            lab,k=ndimage.label(x[...,3]>.1,structure=np.ones((3,3))); a=ndimage.sum(np.ones(lab.shape),lab,range(1,k+1)); keep=[i+1 for i in range(k) if a[i]>=cut*max(a)]
            m=ndimage.binary_dilation(np.isin(lab,keep),iterations=2); x=x.copy(); x[...,3]*=m; b=bbox(x[...,3]); x=x[b[1]:b[3],b[0]:b[2]]
        o.append((n,x,px,py))
    return o
I=[]
I+=icons("lf_monan",4,3,["mon_chao_ca","mon_com_rang","mon_canh_bi","mon_che_bi","ic_cap_long","ic_mam_co","ic_hanh","ic_banh_chung","ic_kem","ic_keo_keo","ic_hop_banh","ic_banh_trung_thu"],196)
I+=icons("lf_doan",4,3,["ic_thu","ic_bai_kiem_tra","ic_den_dau","ic_pin","ic_dai","ic_xo_nuoc","ic_lop_xe","ic_de","ic_lon_long_vit","ic_qua_cau","ic_giun","ic_vong_gai"],196)
I+=icons("lf_dobn",4,3,["ic_cap_sach","ic_mo_trau","ic_den_sao","ic_xuong","ic_trong_boi","ui_rom","ic_ghe_go","ic_chia_khoa","ic_gio_rau","ic_dau_chan","ic_bay","ic_qua"],196)
I+=icons("lf_ca",4,3,["ca_ro","ca_diec","ca_long_tong","ca_chach","ca_chep","ca_loc","ca_tre","ca_chep_vang","ca_co","luon","ic_dep_uot","ic_moi"],220)
I+=icons("lf_ui1",4,3,["ui_noi","ui_so","ui_gio_hang","ui_quang_cao","ui_khoa","ui_dong_ho","ui_nong","ui_sao","ui_sao_trong","ui_tim","ui_tim_trong","ui_dau_chan"],180)
I=sach(I,{"ic_bai_kiem_tra","ic_den_dau"}); pack("Life_Icons_1",I,100)
J=[]
J+=icons("lf_kyniem1",4,3,["kn_bi_ve","kn_tat_lon","kn_o_an_quan","kn_cuon_day","kn_nhay_day","kn_da_bong","kn_thoc","kn_long_ga","kn_ve_tau","kn_thuyen_giay","kn_dom_dom","kn_chong_chong"],200)
J+=icons("lf_kyniem2",4,3,["kn_anh_leader","kn_anh_gia_dinh","kn_anh_tau","kn_bu_nhin","kn_phim_bai","kn_li_xi","kn_sao_la","kn_dep_cu","kn_hu_xu","kn_hoa_sen","kn_bang_den","kn_trang"],200)
J+=icons("lf_ui2",4,2,["ui_giay","ui_khung_anh","ui_nut_go","ui_the_gia","ui_bang_dinh_xanh","ui_bang_dinh_vang","ui_dau_sap","ui_huy_hieu"],236)
J+=icons("lf_them",4,3,["ic_ong_len","ic_ong_xuong","ic_dom_dom","ic_chuon_chuon","ic_giot_mua","ic_toe_nuoc","ic_mo_hoi","ic_cup","ic_choi","ic_den_long","ic_mui_ten_go","ic_thu_bay"],170)
J+=icons("lf_dep",4,2,["dep_to_ong","dep_lao","guoc_moc","dep_nhua","dep_rau","dep_tet","dep_sao","dep_ech"],190)
J+=icons("lf_the",3,2,["the_lua","the_sen","the_mai","the_sao","the_khoa","the_trang"],280)
J=sach(J,{"ic_dom_dom","kn_chong_chong","ic_ong_len","ic_ong_xuong"}); pack("Life_Icons_2",J,100)
