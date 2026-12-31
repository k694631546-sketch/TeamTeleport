"""Render recorded IMGUI drawing calls with Windows fonts. Not a game screenshot."""
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parent
frame = json.loads((root / 'bin/Release/net8.0/panel-frame.json').read_text(encoding='utf-8'))
ss = 3
window = frame[3]['Box']
margin = 36
width, height = int(window['width']) + margin * 2, int(window['height']) + margin * 2
canvas = Image.new('RGB', (width*ss, height*ss), '#2a4141')
draw = ImageDraw.Draw(canvas, 'RGBA')
for i in range(height*ss):
    tone = i/(height*ss)
    draw.line((0, i, width*ss, i), fill=(int(48-23*tone), int(78-36*tone), int(75-25*tone)))
for item in frame:
    r = item['Box']
    x, y = (r['x'] - window['x'] + margin)*ss, (r['y'] - window['y'] + margin)*ss
    w, h = r['width']*ss, r['height']*ss
    rgba = tuple(round(item['Tint'][k]*255) for k in 'rgba')
    if item['Text'] is None:
        draw.rounded_rectangle((x, y, x+w-1, y+h-1), radius=item['Radius']*ss, fill=rgba)
        continue
    text = item['Text']
    font = ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc' if item['Bold'] else 'C:/Windows/Fonts/msyh.ttc', item['Size']*ss)
    offset, anchor = {'MiddleLeft':(0,'lm'), 'MiddleRight':(w,'rm'), 'MiddleCenter':(w/2,'mm')}[item['Align']]
    if draw.textlength(text, font=font) > w+ss:
        raise ValueError(f'Preview label too wide: {text}')
    draw.text((x+offset, y+h/2), text, font=font, anchor=anchor, fill=rgba)
target = root.parent / 'dist/TeamTeleport-2.0.0-preview.png'
target.parent.mkdir(exist_ok=True)
canvas.resize((width, height), Image.Resampling.LANCZOS).save(target)
print(f'Panel preview: {width}x{height}, {len(frame)} recorded operations')
