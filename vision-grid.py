"""Синхронное сравнение девяти видов одного игрового сеанса."""
import argparse
from pathlib import Path
import subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont

parser=argparse.ArgumentParser()
parser.add_argument('folder',type=Path)
parser.add_argument('--start',type=float,default=0)
parser.add_argument('--end',type=float)
parser.add_argument('--preview',action='store_true')
args=parser.parse_args()
folder=args.folder
frames={int(p.stem):p for p in folder.glob('[0-9]*.jpg')}
first=max(min(frames),round(24*args.start))
end=min(max(frames)+1,round(24*args.end)) if args.end else max(frames)+1
assert end>first
duration=(end-first)/24
W,H=1920,1200
w,h=616,346
bg='#0b1018'
accent='#64e7cc'
layout=Image.new('RGBA',(W,H),bg)
draw=ImageDraw.Draw(layout)
def font(size,bold=False):
    return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial'+(' Bold' if bold else '')+'.ttf',size)
draw.text((24,13),'Drag’N Wash',font=font(31,True),fill=accent)
draw.text((244,14),'Как меняется восприятие игры',font=font(29,True),fill='white')
draw.text((W-24,20),'Условные симуляции. Реальное восприятие индивидуально.',font=font(21),fill='#becad7',anchor='ra')
labels=['Сниженная острота зрения','Туннельное зрение','Потеря центрального зрения',
        'Сниженная контрастность','Обычное изображение','Скотомы • слепые пятна',
        'Левосторонняя гемианопсия','Дейтеранопия • восприятие цвета','Полная слепота • только звук']
y,x=np.mgrid[:h,:w]
x=(x-w/2)/h
y=(y-h/2)/h
def spot(a,b,r,feather=.3):
    t=np.clip((1-np.hypot(x-a,y-b)/r)/feather,0,1)
    return t*t*(3-2*t)
masks={1:1-spot(0,0,.32),2:spot(0,0,.31),
       5:np.maximum.reduce([spot(-.26,-.11,.135),spot(.14,.1,.18),spot(.36,-.22,.09),spot(-.46,.24,.08)]),
       6:np.clip(.5-x*90,0,1),8:np.ones_like(x)}
for i,label in enumerate(labels):
    left=20+(i%3)*632
    top=92+(i//3)*380
    if i==4:draw.rounded_rectangle((left-3,top-3,left+w+2,top+h+2),radius=6,fill=accent)
    draw.text((left,top-31),label,font=font(23,True),fill=accent if i==4 else '#f1f5fa')
    tile=Image.new('RGBA',(w,h),(0,0,0,0))
    if i in masks:tile.putalpha(Image.fromarray(np.uint8(255*masks[i])))
    layout.paste(tile,(left,top))
layout.save(folder/'layout.png')
# Machado et al. (2009), deuteranopia, severity 1, in linear RGB.
matrix=np.array([[.367322,.860646,-.227968],[.280085,.672501,.047413],[-.011820,.042940,.968881]])
b,g,r=np.mgrid[0:1:33j,0:1:33j,0:1:33j]
rgb=np.stack((r,g,b),axis=-1).reshape(-1,3)
linear=np.where(rgb<=.04045,rgb/12.92,((rgb+.055)/1.055)**2.4)
out=np.clip(linear@matrix.T,0,1)
np.savetxt(folder/'color.cube',np.where(out<=.0031308,12.92*out,1.055*out**(1/2.4)-.055),
           fmt='%.7f',header='LUT_3D_SIZE 33',comments='')
output=Path('WashAccess — зрение 3x3.mp4').resolve()
filters=[
    f'[0:v]scale={w}:{h}:flags=lanczos,setsar=1,format=yuv420p,split=9'+''.join(f'[s{i}]' for i in range(9)),
    '[s0]gblur=sigma=5:steps=3[v0]',
    '[s3]eq=contrast=0.22:saturation=0.30:brightness=0.06[v3]',
    '[s7]format=rgb24,lut3d=file=color.cube,format=yuv420p[v7]',
    ''.join(f'[v{i}]' if i in (0,3,7) else f'[s{i}]' for i in range(9))+
    'xstack=inputs=9:layout='+'|'.join(f'{i%3*632}_{i//3*380}' for i in range(9))+
    f':fill=black,pad={W}:{H}:20:92[video]',
    '[video][1:v]overlay=0:0:format=auto,format=yuv420p[grid]']
cmd=['ffmpeg','-hide_banner','-loglevel','error','-y','-f','image2pipe','-framerate','24','-vcodec','mjpeg','-i','pipe:0','-i','layout.png']
if not args.preview:
    rate,channels=map(int,(folder/'audio.txt').read_text().split())
    assert channels and (folder/'audio.f32').stat().st_size>0
    audio=np.memmap(folder/'audio.f32',dtype='<f4',mode='r')
    clip=audio[round(first*rate/24)*channels:round(end*rate/24)*channels]
    assert len(clip)>rate*channels*duration*.95, 'Аудиодорожка короче видео'
    assert np.isfinite(clip).all() and np.max(np.abs(clip))>.0001, 'Нет сигнала в записи Unity'
    print(f'Длительность: {duration:.2f} с. Пик сигнала: {np.max(np.abs(clip)):.3f}. Кадров: {len(frames)}')
    cmd+=['-f','f32le','-ar',str(rate),'-ac',str(channels),'-ss',str(first/24),'-i','audio.f32']
cmd+=['-filter_complex',';'.join(filters),'-map','[grid]']
if args.preview:
    cmd+=['-frames:v','1','preview.png']
    end=first+1
else:
    cmd+=['-map','2:a','-af',f'apad,afade=t=in:d=0.25,afade=t=out:st={max(0,duration-.45)}:d=0.45',
          '-t',str(duration),'-c:a','aac','-b:a','192k','-c:v','libx264','-crf','17','-preset','veryfast','-movflags','+faststart',str(output)]
with subprocess.Popen(cmd,cwd=folder,stdin=subprocess.PIPE) as p:
    prev=frames[max(i for i in frames if i<=first)]
    for i in range(first,end):
        prev=frames.get(i,prev)
        p.stdin.write(prev.read_bytes())
    p.stdin.close()
    if p.wait():raise SystemExit('Ошибка кодирования')
