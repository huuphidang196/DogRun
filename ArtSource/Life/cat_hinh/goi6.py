import sys,json; sys.path.insert(0,"C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad/life"); from cat import *
V=90
pack("Life_People_5",actor("lf_tre_dung",4,3,[("teo_dung",[0,1,2,3],2.22),("na_dung",[4,5,6,7],2.16),("bom_dung",[8,9,10,11],2.22)],V),V,2048,1024)
p="E:/Make/Learn_Unity/Dog Run/ArtSource/Life/layout.json"; j=json.load(open(p,encoding="utf-8")); j["sheets"]=[s for s in j["sheets"] if not s["path"].endswith("Life_People_5.png")]+sheets; json.dump(j,open(p,"w",encoding="utf-8"),ensure_ascii=False,indent=1); print(len(j["sheets"]),"to")
