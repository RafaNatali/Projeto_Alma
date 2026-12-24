# Logo do Alma, versão 2: só as letras, com os A em forma de delta aberto embaixo, e アルマ em verde.
from PIL import Image, ImageDraw, ImageFont
S=4; W,H=1200,460; VERDE=(116,232,196)
im=Image.new('L',(W*S,H*S),0); d=ImageDraw.Draw(im)
P=lambda pts,v=255:d.polygon([(x*S,y*S) for x,y in pts],fill=v)
T,B=130,410
def delta(x,w):
    """Delta sem a linha de baixo: duas pernas que se encontram no topo."""
    topo=80; t=82; m=x+w/2
    P([(x,B),(m-topo/2,T),(m+topo/2,T),(x+w,B),(x+w-t,B),(m,T+78),(x+t,B)])
delta(40,306)
x=364; P([(x,T),(x+80,T),(x+80,B-72),(x+190,B-72),(x+166,B),(x,B)])
x=572; w=300; P([(x,B),(x,T),(x+88,T),(x+w/2,T+135),(x+w-88,T),(x+w,T),(x+w,B),(x+w-76,B),(x+w-76,T+118),(x+w/2+20,B-62),(x+w/2-20,B-62),(x+76,T+118),(x+76,B)])
delta(890,306)
letras=im.resize((W*2,H*2),Image.LANCZOS)
v=Image.new('L',(W*S,H*S),0); q=ImageDraw.Draw(v); f=ImageFont.truetype('f/MPLUS1.ttf',84*S); f.set_variation_by_axes([800])
passo=150
for i,c in enumerate('アルマ'): q.text(((W/2+18+(i-1)*passo)*S,60*S),c,font=f,fill=255,anchor='mm')
v=v.resize((W*2,H*2),Image.LANCZOS)
out=Image.new('RGBA',letras.size,(255,255,255,0)); out.putalpha(letras)
g=Image.new('RGBA',letras.size,VERDE+(0,)); g.putalpha(v); out.alpha_composite(g)
# quem fica transparente guarda a cor vizinha, para a borda não clarear
px=out.load()
for y in range(0,230):
    for x in range(out.width):
        r,gg,b,a=px[x,y]
        if a==0: px[x,y]=VERDE+(0,)
out=out.crop((40,0,W*2,H*2)); out.save('Logo_Alma.png'); print(out.size)
b=Image.open('../f31/titulo.png').convert('RGB').resize((1280,720)); b=Image.new('RGB',(1280,720),(6,14,14)); l=out.resize((620,int(620*out.height/out.width)),Image.LANCZOS); b.paste(l,(330,160),l); b.save('ver2.png')
