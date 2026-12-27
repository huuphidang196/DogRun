import sys; sys.path.insert(0,"C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/life"); from cat import *
V=90
A1=actor("lf_ngong",4,2,[("ngong",[0,1,2,3,4,5,6,7],1.35)],V)+actor("lf_trau",4,2,[("trau",[3,0,1,2,4,5,6,7],2.25)],V)+actor("lf_gachoi",4,2,[("ga_choi",[0,1,2,3,4,5,6,7],1.45)],V)+actor("lf_ga_vit",4,2,[("ga_mai",[0,1,2,3],1.0),("vit",[4,5,6,7],1.0)],V)+actor("lf_nghe_chon",4,2,[("nghe",[0,1,2,3],1.5),("chon",[5,6,7,4],.62)],V)+actor("lf_chocon_se",4,2,[("cho_con",[1,0,2,3],.85),("se",[4,5,6,7],.62)],V)
pack("Life_Animals",A1,V)
A2=actor("lf_me",3,2,[("me",[0,1,2,3,4,5],2.35)],V)+actor("lf_bo",3,2,[("bo",[0,2,3,4,5],2.5)],V)+actor("lf_cogiao",4,2,[("co_giao",[0,1,2,3,4,5,6,7],2.4)],V)+actor("lf_xekem",3,2,[("xe_kem",[0,1,2,3,4,5],2.75)],V)+actor("lf_dochoi",3,2,[("do_choi",[0,2,3,4],3.0)],V)
pack("Life_People_1",A2,V)
k=cells("lf_khach",4,3); C=[]
for g in range(6): C+=actor("lf_khach",4,3,[("khach_%d"%g,[g*2,g*2+1],1.85)],V)
C+=actor("lf_nhay",4,2,[("nhay_nu",[0,1,2,3],2.5),("nhay_nam",[4,5,6,7],2.5)],110)+actor("lf_thumon",3,2,[("thu_mon",[0,1,2,3,4,5],2.4)],110)
pack("Life_People_2",C,V)
