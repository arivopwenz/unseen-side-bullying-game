#!/bin/bash
# bash run.sh <skrip.py> <nama karakter...>   (maksimal 3 Blender sekaligus)
cd "$(dirname "$0")"; export TMP="$(cygpath -w "$PWD/tmp")" TEMP="$(cygpath -w "$PWD/tmp")"
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; s=$1; shift; N=("$@")
[ -f mulut.png ] || python -c "
from PIL import Image,ImageDraw,ImageFilter
im=Image.new('RGB',(512,512),(74,18,24)); d=ImageDraw.Draw(im)
d.ellipse((60,300,452,700),fill=(214,84,88)); d.ellipse((110,330,402,640),fill=(226,106,106))
d.rounded_rectangle((22,-60,490,118),40,fill=(255,250,244)); im.filter(ImageFilter.GaussianBlur(2)).save('mulut.png')"
for k in 0 1 2; do L=(); for i in "${!N[@]}"; do [ $((i%3)) = $k ] && L+=("${N[$i]}"); done
  [ ${#L[@]} -gt 0 ] && ("$B" -b --factory-startup -P $s -- "${L[@]}" > tmp/log$k.txt 2>&1) & done; wait
for k in 0 1 2; do [ -f tmp/log$k.txt ] && grep -E "DONE|Error|Traceback|line [0-9]+" tmp/log$k.txt; rm -f tmp/log$k.txt; done
if [ $s = try.py ]; then for n in "${N[@]}"; do python - "$n" <<< "
import sys
from PIL import Image,ImageDraw,ImageFont
n=sys.argv[1]; L='diam,kedip,setengah,bicara A,kaget O,bicara E,senang,marah,sedih,senyum'.split(','); f=ImageFont.truetype('arial.ttf',20); S=Image.new('RGB',(5*424,2*424))
for i,t in enumerate(L):
    im=Image.open(f'try/{n}_{i}.png').convert('RGB'); ImageDraw.Draw(im).text((6,4),n+' '+t,fill=(200,0,200),font=f); S.paste(im,((i%5)*424,(i//5)*424))
S.save(f'try/{n}.jpg',quality=88)"; done; fi
