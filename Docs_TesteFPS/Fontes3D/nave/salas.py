# ---- ala do piloto PL-04 e sala de ordens OR-05, encostadas na parede do fundo ----
def room(x0,x1,code,mat='Hub_PisoOficina'):
    yb=11.3; yf=9.3; slab(x0,x1,yf,yb,.03,mat,.05); box(((x0+x1)/2,yb+.03,.62),(x1-x0,.08,1.24),'Hub_Parede')
    for x in(x0,x1): box((x,yb-.35,.62),(.07,.8,1.24),'Hub_Aco'); box((x,yb-.75,.62),(.1,.1,1.24),'Hub_Escuro')
    box(((x0+x1)/2,yb-.12,1.27),(x1-x0+.14,.34,.07),'Hub_Escuro'); box(((x0+x1)/2,yb-.22,1.225),(x1-x0-.3,.06,.03),'Hub_Luz')
    hazard((x0,yf-.06),(x1,yf-.06),.1,.006); text(code,((x0+x1)/2,yf-.42,.007),.46,0)
    return yb,yf
# PILOTO: armários, traje de voo no suporte iluminado, simulador e beliche
x0,x1=-8.6,-5.4; yb,yf=room(x0,x1,"PL-04")
for i in range(5):
    x=x0+.3+i*.22; box((x,yb-.14,.33),(.2,.22,.6),'Hub_Aco',bev=.012); box((x,yb-.258,.33),(.17,.015,.54),'Hub_Laranja' if i==3 else 'Hub_Claro')
    for k in range(3): box((x,yb-.268,.5+k*.03),(.1,.008,.01),'Hub_Escuro')
    box((x+.06,yb-.27,.32),(.012,.015,.07),'Hub_Escuro'); ball((x,yb-.16,.70),.062,'Hub_Branco' if i!=3 else 'Hub_Laranja',10); box((x,yb-.215,.70),(.07,.03,.035),'Hub_Escuro',bev=.01)
sx=x0+1.72 # traje de voo
cyl((sx,yb-.32,.03),(sx,yb-.32,.09),.2,'Hub_Escuro',18); cyl((sx,yb-.32,.09),(sx,yb-.32,.1),.165,'Hub_Tela',18); person((sx,yb-.32,.1),math.pi,'pe','Hub_Laranja','Hub_Branco','Hub_Escuro',.62)
box((sx,yb-.06,.55),(.44,.05,.9),'Hub_Escuro',bev=.02)
for s in(-1,1): box((sx+s*.2,yb-.1,.55),(.022,.03,.84),'Hub_Tela')
cyl((sx,yb-.32,.98),(sx,yb-.32,1.04),.2,'Hub_Escuro',18)
bx=x0+2.62 # beliche
for z in(.2,.62): box((bx,yb-.24,z),(.86,.36,.05),'Hub_Aco',bev=.012); box((bx,yb-.24,z+.045),(.82,.32,.05),'Hub_Macacao',bev=.015); box((bx-.32,yb-.24,z+.085),(.15,.24,.05),'Hub_Branco',bev=.015); box((bx+.12,yb-.24,z+.075),(.5,.34,.03),'Hub_Verde' if z<.4 else 'Hub_Vermelho',bev=.01)
for a in(-.43,.43):
    for b in(-.42,-.06): box((bx+a,yb+b,.45),(.035,.035,.9),'Hub_Escuro')
for k in range(4): box((bx+.43,yb-.45,.12+k*.16),(.03,.02,.02),'Hub_Amarelo'); 
box((bx,yb-.05,.52),(.5,.02,.2),'Hub_Caixa'); [box((bx-.17+i*.11,yb-.065,.52),(.08,.008,.11),m) for i,m in enumerate(['Hub_Branco','Hub_Laranja','Hub_Claro','Hub_Verde'])]
px,py=x0+.72,yf+.55 # simulador de voo: assento reclinado com telas em arco
cyl((px,py,.03),(px,py,.1),.3,'Hub_Escuro',20); cyl((px,py,.1),(px,py,.115),.27,'Hub_Amarelo',20); cyl((px,py,.1),(px,py,.22),.09,'Hub_Aco',12)
box((px,py-.02,.25),(.24,.26,.06),'Hub_Escuro',(math.radians(8),0,0),.02); box((px,py-.2,.42),(.23,.06,.36),'Hub_Escuro',(math.radians(18),0,0),.02); box((px,py-.245,.6),(.14,.05,.1),'Hub_Vermelho',(math.radians(18),0,0),.02)
for a in(-50,0,50):
    t=math.radians(a); c=V((px+math.sin(t)*.36,py+math.cos(t)*.36,.52)); box(c,(.29,.03,.22),'Hub_Escuro',(math.radians(-10),0,-t),.01); box(c-V((math.sin(t)*.02,math.cos(t)*.02,0)),(.26,.012,.19),'Hub_Tela',(math.radians(-10),0,-t))
    bar(c-V((0,0,.1)),V((px+math.sin(t)*.26,py+math.cos(t)*.26,.1)),.025,'Hub_Aco')
for s in(-1,1): box((px+s*.16,py+.02,.34),(.05,.24,.04),'Hub_Aco',bev=.01); cyl((px+s*.16,py+.11,.36),(px+s*.16,py+.12,.45),.014,'Hub_Claro',6)
bnx=x0+2.1; box((bnx,yf+.55,.19),(.8,.2,.04),'Hub_Caixa',bev=.01); [box((bnx+s*.32,yf+.55,.1),(.04,.16,.16),'Hub_Escuro') for s in(-1,1)]; ball((bnx+.24,yf+.55,.265),.062,'Hub_Branco',10); box((bnx+.24,yf+.495,.265),(.07,.03,.035),'Hub_Escuro',bev=.01)
# ORDENS: painel grande de contratos, mesa de mapa e balcão
x0,x1=-4.3,-1.25; yb,yf=room(x0,x1,"OR-05",'Hub_Piso'); cx=(x0+x1)/2
box((cx+.1,yb-.07,.74),(2.5,.06,.82),'Hub_Escuro',bev=.02)
ms=['Hub_Tela','Hub_Aco','Hub_Tela','Hub_Luz','Hub_Aco','Hub_Tela']
for r in range(3):
    for c in range(6):
        x=cx-.92+c*.4; z=.98-r*.25; m=ms[(c*2+r*3)%6]; box((x,yb-.108,z),(.35,.012,.2),'Hub_Aco'); box((x,yb-.118,z+.075),(.35,.008,.035),m)
        for k in range(2): box((x-.05,yb-.118,z+.02-k*.04),(.2,.008,.012),'Hub_Claro')
        if m=='Hub_Luz': box((x+.12,yb-.12,z-.06),(.06,.008,.05),'Hub_Vermelho')
mx,my=cx-.35,yf+.85 # mesa redonda com o mapa
cyl((mx,my,.03),(mx,my,.09),.3,'Hub_Escuro',20); cyl((mx,my,.09),(mx,my,.24),.2,'Hub_Aco',14); cyl((mx,my,.24),(mx,my,.31),.42,'Hub_Escuro',28); cyl((mx,my,.31),(mx,my,.318),.37,'Hub_Tela',28); cyl((mx,my,.316),(mx,my,.322),.33,'Hub_Escuro',28)
ball((mx,my,.39),.05,'Hub_Luz',10)
for rr,a,sz in((.13,.6,.02),(.2,2.6,.03),(.28,4.4,.042),(.3,1.3,.025)):
    n=36
    for k in range(n): t=2*math.pi*k/n; u=2*math.pi*(k+1)/n; cyl((mx+rr*math.cos(t),my+rr*math.sin(t),.385),(mx+rr*math.cos(u),my+rr*math.sin(u),.385),.003,'Hub_Tela',4)
    ball((mx+rr*math.cos(a),my+rr*math.sin(a),.385),sz,'Hub_Claro',9)
dx=cx+.95 # balcão
box((dx,yf+.75,.17),(.75,.3,.3),'Hub_Aco',bev=.02); box((dx,yf+.75,.335),(.82,.36,.03),'Hub_Escuro',bev=.01); box((dx-.15,yf+.83,.44),(.26,.03,.17),'Hub_Escuro',(math.radians(-12),0,0)); box((dx-.15,yf+.81,.44),(.23,.01,.14),'Hub_Tela',(math.radians(-12),0,0))
for i in range(4): box((dx+.2+i*.012,yf+.72,.355+i*.012),(.13,.17,.01),['Hub_Branco','Hub_Caixa','Hub_Branco','Hub_Laranja'][i],(0,0,i*.12))
crate(x0+.35,yb-.4,.03,.3); crate(x0+.33,yb-.42,.33,.22,'Hub_Verde'); crate(x1-.3,yb-.4,.03,.26,'Hub_Verde')
