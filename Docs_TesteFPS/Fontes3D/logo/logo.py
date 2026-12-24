# Logo do Alma: letras próprias, pesadas e condensadas, e o emblema: um cristal dentro de um casco aberto.
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np, math
S=4; W,H=1200,760
def tela(): return Image.new('L',(W*S,H*S),0)
im=tela(); d=ImageDraw.Draw(im)
P=lambda pts,v=255:d.polygon([(x*S,y*S) for x,y in pts],fill=v)
def linha(pts,l,v=255):
    for a,b in zip(pts,pts[1:]):
        dx,dy=b[0]-a[0],b[1]-a[1]; k=l/2/math.hypot(dx,dy); P([(a[0]-dy*k,a[1]+dx*k),(b[0]-dy*k,b[1]+dx*k),(b[0]+dy*k,b[1]-dx*k),(a[0]+dy*k,a[1]-dx*k)],v)
    for x,y in pts[1:-1]: d.ellipse([(x-l/2)*S,(y-l/2)*S,(x+l/2)*S,(y+l/2)*S],fill=v)
T,B=95,375; h=B-T
def A(x,w,lado):
    """A sem barra inteira: um corte em diagonal separa a perna."""
    c=w*.30; t=74; P([(x,B),(x+c,T),(x+w-c,T),(x+w,B),(x+w-t,B),(x+w-t-17,B-70),(x+t+17,B-70),(x+t,B)])
    P([(x+t+27,B-118),(x+w/2-3,T+50),(x+w/2+3,T+50),(x+w-t-27,B-118)],0)
    if lado>0: P([(x+w-t-34,B-70),(x+w-t-14,B-70),(x+w+4,B-152),(x+w-16,B-152)],0)
    else: P([(x+t+34,B-70),(x+t+14,B-70),(x-4,B-152),(x+16,B-152)],0)
A(60,268,-1)
x=352; P([(x,T),(x+80,T),(x+80,B-72),(x+196,B-72),(x+172,B),(x,B)])
x=572; w=300; P([(x,B),(x,T),(x+88,T),(x+w/2,T+135),(x+w-88,T),(x+w,T),(x+w,B),(x+w-76,B),(x+w-76,T+118),(x+w/2+20,B-62),(x+w/2-20,B-62),(x+76,T+118),(x+76,B)])
A(892,248,1)
# subtítulo espaçado
f=ImageFont.truetype('f/antonio_Antonio.ttf',34*S); f.set_variation_by_axes([600]); t='COMBATE DE MECHA SOB CONTRATO'
ws=[f.getlength(c) for c in t]; g=(1080*S-sum(ws))/(len(t)-1); x=60*S
for c,q in zip(t,ws): d.text((x,64*S),c,font=f,fill=255,anchor='ls'); x+=q+g
# casco: trapézio aberto embaixo, com o cristal atravessando
y0=412; cx=600
linha([(cx-62,700),(330,700),(68,y0),(1132,y0),(870,700),(cx+62,700)],9)
P([(40,y0-4.5),(100,y0-4.5),(100,y0+4.5),(49,y0+4.5)]); P([(1160,y0-4.5),(1100,y0-4.5),(1100,y0+4.5),(1151,y0+4.5)])
# linhas de nível cada vez mais curtas dos dois lados do cristal
for i in range(6):
    y=446+i*40; e=68+(y-y0)*.91+46; r=cx-(112-abs(y-560)*.30)-10; v=[255,205,160,120,88,60][i]
    for s in (1,-1):
        a,b=cx+s*(cx-e),cx+s*(cx-r); P([(a,y),(b,y),(b+s*0,y+13),(a-s*12,y+13)],v)
# cristal de seis lados, com facetas
C=[(cx,430),(cx+66,520),(cx+54,640),(cx,742),(cx-54,640),(cx-66,520)]
P([(cx+(a-cx)*1.32,585+(b-585)*1.16) for a,b in C],0); P(C)
P([(cx,470),(cx+34,532),(cx+4,560)],0); P([(cx+42,540),(cx+34,632),(cx+6,694),(cx+6,574)],0); P([(cx-6,574),(cx-6,694),(cx-16,672),(cx-14,580)],120)
im=im.resize((W*2,H*2),Image.LANCZOS)
out=Image.new('RGBA',im.size,(255,255,255,0)); out.putalpha(im); out.save('Logo_Alma.png')
em=im.crop((0,2*400,W*2,H*2)); o=Image.new('RGBA',em.size,(255,255,255,0)); o.putalpha(em); o.save('Emblema_Alma.png')
# fundo: ruído borrado a partir do centro, preto esverdeado
r=np.random.default_rng(4); w,h=1920,1080; n=np.zeros((h,w),np.float32)
for k,a in ((6,.35),(14,.6),(34,.8),(90,1)):
    q=r.random((h//k+2,w//k+2)); q=np.where(q>.72,q,q*.35); n+=a*np.asarray(Image.fromarray((q*255).astype('uint8')).resize((w,h),Image.NEAREST if k<30 else Image.BILINEAR),np.float32)/255
im2=Image.fromarray((n/n.max()*255).astype('uint8')); ac=np.zeros((h,w),np.float32)
for i in range(28):
    z=1+i*.011; c=im2.resize((int(w*z),int(h*z)),Image.BILINEAR); x,y=(c.width-w)//2,(c.height-h)//2; ac+=np.asarray(c.crop((x,y,x+w,y+h)),np.float32)
ac/=28*255; yy,xx=np.mgrid[0:h,0:w]; v=np.exp(-((yy-h/2)/(h*.26))**2)*(.35+.65*np.abs(xx-w/2)/(w/2))+.10
ac=np.clip((ac-.22)*2.1,0,1)*v
rgb=np.stack([ac*62+4,ac*118+9,ac*104+10],-1)+r.normal(0,1.4,(h,w,1)); Image.fromarray(np.clip(rgb,0,255).astype('uint8')).save('Fundo_Titulo.png')
b=Image.open('Fundo_Titulo.png').convert('RGBA'); l=out.resize((1000,633),Image.LANCZOS); b.alpha_composite(l,(460,150)); b.convert('RGB').resize((1280,720)).save('ver.png')
