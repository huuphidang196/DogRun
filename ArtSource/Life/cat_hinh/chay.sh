S="C:/Users/ASUS/AppData/Local/Temp/claude/s/821902673733/scratchpad"; PY="$S/audio/venv/Scripts/python.exe"
for i in ${@:-1 2 3 4 5}; do echo "exec(open(r'$S/life/goi$i.py',encoding='utf8').read()); done(r'$S/life/out/l$i.json')" > "$S/life/r$i.py"; "$PY" "$S/life/r$i.py" > "$S/life/out/log$i.txt" 2>&1 & done; wait
"$PY" -c "
import json,os; S=r'$S/life/out/'; a=[]
for i in (1,2,3,4,5): a+=json.load(open(S+'l%d.json'%i))['sheets']
D='E:/Make/Learn_Unity/Dog Run/ArtSource/Life'; os.makedirs(D,exist_ok=True); json.dump(dict(sheets=a),open(D+'/layout.json','w'),indent=1); print(len(a),'to,',sum(len(x['sprites']) or 1 for x in a),'hinh')"
