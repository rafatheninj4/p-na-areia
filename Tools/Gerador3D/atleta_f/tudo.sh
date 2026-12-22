cd /opt/tsg/f; PY=/opt/bpyenv/v/bin/python; ../v/bin/python s/pintar.py 2>&1 | tail -4; $PY s/monta.py 2>&1 | grep -iE "error|Trace"; $PY s/esqueleto.py 2>&1 | grep -iE "error|Trace|sem peso"
$PY s/pose.py $PWD/p2.jpg pose 18 >/dev/null 2>&1 & $PY s/pose.py $PWD/p3.jpg pose 18 perto >/dev/null 2>&1 & $PY s/pose.py $PWD/g80.jpg base 80 >/dev/null 2>&1 & $PY s/pose.py $PWD/g180.jpg base 180 >/dev/null 2>&1 & wait
../v/bin/python -c "
from PIL import Image
o=Image.new('RGB',(4000,1400))
for i,f in enumerate(('p2','p3','g80','g180')):
    a=Image.open(f+'.jpg').resize((1400,1400) if f=='p3' else (1000,1400)); a=a.crop((200,0,1200,1400)) if f=='p3' else a; o.paste(a,(i*1000,0))
o.resize((2400,840)).save('p23.jpg',quality=92)"
