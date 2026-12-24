import bpy,math,random
from mathutils import Vector as V,Matrix as M,Euler
random.seed(4)
OUT="C:/Users/rafan/AppData/Local/Temp/claude/s/974945628514/scratchpad/hub/"
bpy.ops.wm.read_factory_settings(use_empty=True)
COL=dict(Hub_Aco=(.16,.22,.24),Hub_Parede=(.13,.19,.21),Hub_Piso=(.24,.29,.30),Hub_PisoOficina=(.36,.29,.22),Hub_Escuro=(.045,.06,.07),Hub_Amarelo=(.72,.50,.13),Hub_Ferrugem=(.33,.17,.11),Hub_Luz=(1,.6,.25),Hub_Tela=(.35,.95,.85),Hub_Caixa=(.50,.37,.22),Hub_Vermelho=(.55,.15,.10),Hub_Verde=(.23,.30,.24),Hub_Branco=(.72,.75,.74),Hub_Macacao=(.17,.25,.31),Hub_Laranja=(.62,.27,.10),Hub_Pele=(.75,.52,.38),Hub_Cabelo=(.10,.06,.05),Hub_Claro=(.45,.50,.50))
mats={}
for n,c in COL.items():
    m=bpy.data.materials.new(n); m.diffuse_color=(*c,1); mats[n]=m
names=list(COL); 
class Mesh:
    def __init__(s,name): s.name=name; s.v=[]; s.f=[]; s.m=[]
    def add(s,vs,fs,mat):
        k=len(s.v); s.v+=[tuple(p) for p in vs]; s.f+=[tuple(i+k for i in f) for f in fs]; s.m+=[names.index(mat)]*len(fs)
    def done(s):
        me=bpy.data.meshes.new(s.name); me.from_pydata(s.v,[],s.f)
        for n in names: me.materials.append(mats[n])
        for p,i in zip(me.polygons,s.m): p.material_index=i
        uv=me.uv_layers.new(name="UVMap")
        for p in me.polygons:
            n=p.normal; a=max(range(3),key=lambda i:abs(n[i]))
            for li in p.loop_indices:
                c=me.vertices[me.loops[li].vertex_index].co; uv.data[li].uv=((c.y,c.z) if a==0 else (c.x,c.z) if a==1 else (c.x,c.y))
        o=bpy.data.objects.new(s.name,me); bpy.context.collection.objects.link(o); 
        for p in me.polygons: p.use_smooth=False
        return o
H=Mesh("Nave"); cur=H
def box(c,s,mat,rot=(0,0,0),bev=0):
    c=V(c); r=Euler(rot).to_matrix(); hx,hy,hz=[k/2 for k in s]
    if bev:
        b=min(bev,hx*.9,hy*.9,hz*.9); pts=[]
        for z,i in((-hz,b),(-hz+b,0),(hz-b,0),(hz,b)): pts+=[(-hx+i,-hy+i,z),(hx-i,-hy+i,z),(hx-i,hy-i,z),(-hx+i,hy-i,z)]
        f=[(3,2,1,0),(12,13,14,15)]+[(4*l+i,4*l+(i+1)%4,4*l+4+(i+1)%4,4*l+4+i) for l in range(3) for i in range(4)]
    else:
        pts=[(x*hx,y*hy,z*hz) for z in(-1,1) for x,y in((-1,-1),(1,-1),(1,1),(-1,1))]; f=[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)]
    cur.add([c+r@V(p) for p in pts],f,mat)
def cyl(a,b,r,mat,n=10,r2=None):
    a,b=V(a),V(b); d=(b-a); q=d.to_track_quat('Z','Y').to_matrix(); r2=r if r2 is None else r2
    pts=[a+q@V((math.cos(t*2*math.pi/n)*r,math.sin(t*2*math.pi/n)*r,0)) for t in range(n)]+[b+q@V((math.cos(t*2*math.pi/n)*r2,math.sin(t*2*math.pi/n)*r2,0)) for t in range(n)]
    cur.add(pts,[tuple(range(n))[::-1],tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],mat)
def bar(a,b,w,mat): 
    a,b=V(a),V(b); d=b-a; q=d.to_track_quat('Z','Y').to_euler(); box((a+b)/2,(w,w,d.length),mat,q)
def path(ps,r,mat,n=8):
    for a,b in zip(ps,ps[1:]): cyl(a,b,r,mat,n)
    for p in ps[1:-1]: ball(p,r*1.02,mat)
def ball(c,r,mat,n=8,sz=1):
    c=V(c); pts=[]; R=5
    for i in range(R+1):
        t=math.pi*i/R
        for j in range(n): pts.append(c+V((math.sin(t)*math.cos(2*math.pi*j/n)*r,math.sin(t)*math.sin(2*math.pi*j/n)*r,math.cos(t)*r*sz)))
    cur.add(pts,[(i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n) for i in range(R) for j in range(n)],mat)
def hang(a,b,drop,r,mat,k=10):
    a,b=V(a),V(b); path([a.lerp(b,i/k)-V((0,0,drop*4*(i/k)*(1-i/k))) for i in range(k+1)],r,mat,6)
def rail(ps,z,mat='Hub_Amarelo',h=.36,skip=()):
    for s,(a,b) in enumerate(zip(ps,ps[1:])):
        if s in skip: continue
        a=V((*a,z)); b=V((*b,z)); L=(b-a).length; n=max(1,round(L/.55))
        for zz in(h,h*.52): bar(a+V((0,0,zz)),b+V((0,0,zz)),.026,mat)
        for i in range(n+1): bar(a.lerp(b,i/n),a.lerp(b,i/n)+V((0,0,h)),.026,mat)
def truss(a,b,h,mat='Hub_Ferrugem',w=.16,n=12):
    a,b=V(a),V(b); d=(b-a); up=V((0,0,h))
    box((a+b)/2+up/2,(w,d.length,.07) if abs(d.y)>abs(d.x) else (d.length,w,.07),mat); box((a+b)/2-up/2,(w,d.length,.07) if abs(d.y)>abs(d.x) else (d.length,w,.07),mat)
    for i in range(n): p,q=a.lerp(b,i/n),a.lerp(b,(i+1)/n); bar(p+up/2*(1 if i%2 else -1),q+up/2*(-1 if i%2 else 1),.05,mat); bar(p-up/2,p+up/2,.04,mat)
def text(t,c,size,rotz,mat='Hub_Branco',wall=None):
    cu=bpy.data.curves.new("t",'FONT'); cu.body=t; cu.size=size; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.font=FONT; cu.resolution_u=3
    o=bpy.data.objects.new("t",cu); bpy.context.collection.objects.link(o); bpy.context.view_layer.update(); me=o.to_mesh(); r=(Euler((0,0,rotz)) if wall is None else Euler(wall)).to_matrix()
    cur.add([V(c)+r@v.co for v in me.vertices],[tuple(p.vertices) for p in me.polygons],mat); bpy.data.objects.remove(o)
def hazard(a,b,w,z):
    a,b=V((*a,z)),V((*b,z)); d=b-a; L=d.length; d/=L; s=V((-d.y,d.x,0))*w/2; n=int(L/(w*1.1)); st=L/n
    cur.add([a-s,b-s,b+s,a+s],[(0,1,2,3)],'Hub_Escuro')
    for i in range(n): p=a+d*st*i+V((0,0,.004)); cur.add([p-s,p-s+d*st*.5,p+s+d*st*.5+d*0,p+s] if 0 else [p-s,p-s+d*st*.5,p+s+d*st*.95,p+s+d*st*.45],[(0,1,2,3)],'Hub_Amarelo')
def line(a,b,w,z,mat='Hub_Branco'):
    a,b=V((*a,z)),V((*b,z)); d=(b-a).normalized(); s=V((-d.y,d.x,0))*w/2; cur.add([a-s,b-s,b+s,a+s],[(0,1,2,3)],mat)
import glob
FONT=bpy.data.fonts.load("C:/Windows/Fonts/ariblk.ttf")
def person(c,yaw,pose='pe',suit='Hub_Macacao',hair='Hub_Cabelo',vest=None,h=.42):
    k=h/1.75; R=M.Rotation(yaw,3,'Z'); c=V(c)
    def P(x,y,z): return c+R@(V((x,y,z))*k)     # frente = +y
    def limb(a,b,r1,r2,m): cyl(P(*a),P(*b),r1*k,m,7,r2*k)
    sit=pose=='sentado'; lean=.28 if pose in('bancada','solda') else .0; z0=-.42 if sit else 0
    hip=(0,0,.92+z0); 
    for s in(-1,1):
        if sit: limb((s*.1,0,.5),(s*.12,.42,.5),.09,.075,suit); limb((s*.12,.42,.5),(s*.12,.4,.06),.07,.05,suit); f=(s*.12,.46,.05)
        else: limb((s*.1,0,.92),(s*.13,.02,.48),.10,.075,suit); limb((s*.13,.02,.48),(s*.14,0,.06),.075,.055,suit); f=(s*.14,.05,.05)
        box(P(*f),(.11*k,.26*k,.10*k),'Hub_Escuro',(0,0,yaw))
    top=(0,lean,1.42+z0-lean*.25); limb(hip,top,.17,.2,suit); 
    if vest: limb((0,lean*.35,1.08+z0),(0,lean*.97,1.41+z0-lean*.25),.195,.215,vest)
    ball(P(0,lean*1.0,1.44+z0-lean*.25),.19*k,vest or suit,8,.5)
    hd=(0,lean*1.35+.02,1.64+z0-lean*.35); limb(top,hd,.06,.06,'Hub_Pele'); ball(P(*hd),.125*k,'Hub_Pele',9,1.15); ball(P(hd[0],hd[1]-.03,hd[2]+.035),.135*k,hair,9,1.05)
    for s in(-1,1):
        sh=(s*.23,lean,1.40+z0-lean*.25)
        if pose=='pe': el,ha=(s*.29,lean-.02,1.12),(s*.27,.1,.87)
        elif pose=='aponta' and s>0: el,ha=(s*.32,.2,1.3),(s*.25,.5,1.42)
        elif pose=='aponta': el,ha=(s*.33,-.05,1.12),(s*.17,.13,1.02)
        else: el,ha=(s*.30,lean+.16,1.13+z0),(s*.12,lean+.42,1.12+z0)
        limb(sh,el,.07,.055,suit); limb(el,ha,.055,.045,suit); ball(P(*ha),.055*k,'Hub_Pele',6)
# ---- medidas (Z para cima; câmera olha de (-x,-y) para (+x,+y)) ----
WX0,WX1,WY0,WY1,WZ=4.7,10.0,-.9,3.5,-1.35       # oficina
BX0,BX1,BY0,BY1,BZ=1.6,5.2,5.0,10.2,-.75        # berço do mecha
X1,Y1=11.4,11.9; X0,Y0=-10,-11; T=.16
def slab(x0,x1,y0,y1,z,mat='Hub_Piso',t=T): box(((x0+x1)/2,(y0+y1)/2,z-t/2),(x1-x0,y1-y0,t),mat)
# convés em volta dos dois vãos
slab(X0,X1,BY1,Y1,0); slab(X0,BX0,WY1,BY1,0); slab(BX1,X1,WY1,BY1,0); slab(BX0,BX1,WY1,BY0,0); slab(X0,WX0,Y0,WY1,0); slab(WX1,X1,WY0-.1,WY1,0)
for x in [k*1.55+X0 for k in range(12)]:
    for y0,y1 in((Y0,Y1),):
        pass
def seam(a,b): line(a,b,.018,.003,'Hub_Escuro')
for k in range(16):
    x=X0+k*1.5
    for y0,y1,xa,xb in((BY1,Y1,X0,X1),(WY1,BY1,X0,BX0),(WY1,BY1,BX1,X1),(WY1,BY0,BX0,BX1),(Y0,WY1,X0,WX0),(WY0,WY1,WX1,X1)):
        if xa<x<xb: seam((x,y0),(x,y1))
for k in range(17):
    y=Y0+k*1.5
    for x0,x1,ya,yb in((X0,X1,BY1,Y1),(X0,BX0,WY1,BY1),(BX1,X1,WY1,BY1),(X0,WX0,Y0,WY1),(WX1,X1,WY0,WY1)):
        if ya<y<yb: seam((x0,y),(x1,y))
# paredes do fundo com nervuras
def wall(axis,pos,a,b,z0,z1,mat='Hub_Parede',step=1.55,rib=True):
    c=(a+b)/2
    box((pos,c,(z0+z1)/2) if axis=='x' else (c,pos,(z0+z1)/2),(.2,b-a,z1-z0) if axis=='x' else (b-a,.2,z1-z0),mat)
    if not rib: return
    k=a+step/2
    while k<b:
        box((pos-.16,k,(z0+z1)/2) if axis=='x' else (k,pos-.16,(z0+z1)/2),(.16,.14,z1-z0),'Hub_Aco'); k+=step
    for zz in(z0+.12,z0+(z1-z0)*.5,z1-.3): box((pos-.13,c,zz) if axis=='x' else (c,pos-.13,zz),(.1,b-a,.1) if axis=='x' else (b-a,.1,.1),'Hub_Aco')
wall('y',Y1,X0,X1,0,6.5); wall('x',X1,Y0,Y1,0,6.5)
for z,r in((1.0,.14),(1.4,.1),(3.0,.17)): cyl((X0,Y1-.36,z),(8.3,Y1-.36,z),r,'Hub_Ferrugem' if z>1.2 else 'Hub_Aco',12)
for x in(-2,1.2,4.4,7.4):
    for z,r in((1.0,.14),(1.4,.1),(3.0,.17)): cyl((x-.05,Y1-.36,z),(x+.05,Y1-.36,z),r*1.25,'Hub_Escuro',12)
# colunas grandes
for x,y in((BX1+.75,Y1-.6),(-.6,Y1-.6),(X1-.6,3.9)):
    box((x,y,3.2),(.42,.42,6.4),'Hub_Aco',bev=.05); 
    for s in(-1,1): box((x+s*.17,y-.24,3.2),(.07,.07,6.4),'Hub_Ferrugem')
    box((x,y,.15),(.8,.8,.3),'Hub_Escuro',bev=.06)
# ---- vão do berço ----
slab(BX0-.1,BX1+.1,BY0-.1,BY1+.1,BZ,'Hub_Aco')
for a,b in(((BX0,BY0),(BX0,BY1)),((BX1,BY0),(BX1,BY1)),((BX0,BY1),(BX1,BY1)),((BX0,BY0),(BX1,BY0))):
    cx,cy=(a[0]+b[0])/2,(a[1]+b[1])/2; box((cx,cy,(BZ-T)/2-.0),(max(.12,b[0]-a[0]),max(.12,b[1]-a[1]),-BZ-T),'Hub_Escuro')
for i in range(6): box((BX1-.09,BY0+.5+i*.85,-.42),(.06,.36,.07),'Hub_Luz')
for i in range(3): box((BX0+.7+i*1.1,BY1-.09,-.42),(.4,.06,.07),'Hub_Luz')
for i in range(7): box((BX0+.35+i*.48,(BY0+BY1)/2,BZ+.012),(.36,BY1-BY0-.5,.02),'Hub_Escuro')
hz=.16
for a,b in(((BX0-.2,BY0-.2),(BX1+.2,BY0-.2)),((BX0-.2,BY1+.2),(BX1+.2,BY1+.2)),((BX0-.2,BY0-.3),(BX0-.2,BY1+.3)),((BX1+.2,BY0-.3),(BX1+.2,BY1+.3))): hazard(a,b,hz,.006)
rail([(BX0-.06,BY0-.06),(BX0-.06,BY1+.06),(BX1+.06,BY1+.06),(BX1+.06,BY0-.06)],0); rail([(BX1+.06,BY0-.06),(BX0+2.3,BY0-.06)],0); rail([(BX0+1.2,BY0-.06),(BX0-.06,BY0-.06)],0)
o=.62
for a,b in(((BX0-o,BY0-o),(BX1+o,BY0-o)),((BX0-o,BY0-o),(BX0-o,BY1+o)),((BX1+o,BY0-o),(BX1+o,BY1+o)),((BX0-o,BY1+o),(BX1+o,BY1+o))): line(a,b,.055,.005)
text("BAY-01",(BX0+1.15,BY0-1.12,.007),.72,0)
# berço inclinado: apoio do mecha. Ângulo ANG a partir da horizontal, cabeça para +y
ANG=math.radians(33); foot=V(((BX0+BX1)/2,BY0+.75,BZ+.28)); d=V((0,math.cos(ANG),math.sin(ANG))); nrm=V((0,-math.sin(ANG),math.cos(ANG))); L=4.0; e=(ANG,0,0)
def on(x,t,n): return foot+V((x,0,0))+d*t+nrm*n
for s in(-1,1): box(on(s*.42,L/2,-.20),(.16,L,.2),'Hub_Escuro',e,.03); box(on(s*.62,L/2,-.12),(.07,L,.1),'Hub_Amarelo',e)
for t in(.35,1.1,1.9,2.7,3.5): box(on(0,t,-.14),(1.2,.22,.12),'Hub_Aco',e,.03)
box(on(0,2.45,-.07),(.95,1.0,.1),'Hub_Claro',e,.03); box(on(0,3.45,-.07),(.6,.5,.1),'Hub_Claro',e,.03)
for s in(-1,1):
    for t in(1.4,3.3): p=on(s*.42,t,-.28); q=V((p.x,p.y+.15,BZ)); cyl(q,p,.11,'Hub_Aco',10); cyl(q.lerp(p,.4),p,.065,'Hub_Claro',10); box(q+V((0,0,.06)),(.42,.42,.12),'Hub_Escuro',bev=.03)
    # braços mecânicos amarelos
    b=V(((BX0+BX1)/2+s*1.42,BY0+3.0,BZ)); box(b+V((0,0,.2)),(.5,.6,.4),'Hub_Amarelo',bev=.05); cyl(b+V((0,0,.4)),b+V((0,0,.62)),.2,'Hub_Escuro',12)
    e1=b+V((s*.12,-.25,1.75)); w=b+V((-s*.55,.15,2.35)); h1=b+V((-s*.86,.1,1.95))
    for p,q,ww in((b+V((0,0,.6)),e1,.2),(e1,w,.16),(w,h1,.1)): bar(p,q,ww,'Hub_Amarelo')
    for p,r in((b+V((0,0,.62)),.2),(e1,.17),(w,.13)): cyl(p+V((-.16,0,0)),p+V((.16,0,0)),r,'Hub_Escuro',12)
    bar(b+V((s*.1,.2,.7)),e1+V((0,.12,-.2)),.05,'Hub_Claro'); cyl(h1,h1+V((0,0,-.12)),.05,'Hub_Escuro'); hang(e1,w+V((0,.1,0)),.3,.022,'Hub_Escuro')
# ---- vão da oficina ----
slab(WX0-.1,WX1+.1,WY0-.1,WY1+.1,WZ,'Hub_PisoOficina')
box((WX1+.06,(WY0+WY1)/2,(WZ-T)/2),(.12,WY1-WY0,-WZ-T),'Hub_Parede'); box(((WX0+WX1)/2,WY1+.06,(WZ-T)/2),(WX1-WX0,.12,-WZ-T),'Hub_Parede'); box((WX0-.06,(WY0+WY1)/2,(WZ-T)/2),(.12,WY1-WY0,-WZ-T),'Hub_Escuro')
for i in range(5): box((WX1-.03,WY0+.5+i*.85,-.65),(.06,.08,1.1),'Hub_Ferrugem')
for i in range(6): box((WX0+.4+i*.9,WY1-.03,-.65),(.08,.06,1.1),'Hub_Ferrugem')
rail([(WX0-.06,WY1-1.2),(WX0-.06,WY1+.06),(WX1+.06,WY1+.06),(WX1+.06,WY0-.06)],0); box(((WX0+WX1)/2,WY0-.12,WZ-.3),(WX1-WX0+.3,.1,.5),'Hub_Escuro')
for a,b in(((WX0-.2,WY0-.2),(WX0-.2,WY1+.3)),((WX0-.3,WY1+.2),(WX1+.3,WY1+.2)),((WX1+.2,WY0),(WX1+.2,WY1+.3))): hazard(a,b,hz,.006)
fz=WZ+.006
for a,b in(((WX0+.45,WY0+.0),(WX0+.45,WY1-1.0)),((WX0+.45,WY1-1.0),(WX1-1.1,WY1-1.0)),((WX1-1.1,WY1-1.0),(WX1-1.1,WY0+.0))): line(a,b,.05,fz,'Hub_Amarelo')
text("WK-02",(WX0+1.75,WY0+1.55,fz+.002),.5,0)
def bench(x,y,rot=0,w=1.15,dp=.5,h=.36,tools=7):
    R=M.Rotation(rot,3,'Z'); g=lambda a,b,c:V((x,y,WZ))+R@V((a,b,c)); e=(0,0,rot)
    box(g(0,0,h),(w,dp,.045),'Hub_Claro',e); box(g(0,0,.12),(w*.92,dp*.86,.03),'Hub_Aco',e)
    for a in(-1,1):
        for b in(-1,1): box(g(a*(w/2-.04),b*(dp/2-.04),h/2),(.05,.05,h),'Hub_Aco',e)
    box(g(-w*.25,0,.2),(w*.3,dp*.7,.14),'Hub_Vermelho',e)
    for i in range(tools):
        a,b=random.uniform(-w*.44,w*.44),random.uniform(-dp*.38,dp*.38); q=random.random(); m=random.choice(['Hub_Escuro','Hub_Branco','Hub_Amarelo','Hub_Aco'])
        if q<.4: box(g(a,b,h+.05),(.09,.07,.06),m,(0,0,rot+random.random()*3),.01)
        elif q<.75: cyl(g(a,b,h+.03),g(a+.1*random.random(),b+.09,h+.03),.013,m,6)
        else: cyl(g(a,b,h+.02),g(a,b,h+.11),.035,m,8)
bench(WX0+3.25,WY0+2.6,.0,1.35,.55); bench(WX0+3.0,WY0+.95,.0,1.25,.55); bench(WX1-.38,WY0+2.0,math.pi/2,1.7,.5,tools=9); bench(WX1-1.9,WY1-.38,0,1.6,.45,tools=9)
# suporte do engrama na bancada da frente
eg=V((WX0+3.25,WY0+2.6,WZ+.385)); cyl(eg,eg+V((0,0,.05)),.17,'Hub_Escuro',14); cyl(eg+V((0,0,.05)),eg+V((0,0,.065)),.13,'Hub_Tela',14)
# painel de ferramentas
box((WX1-.02,WY0+2.0,WZ+.78),(.05,1.6,.5),'Hub_Caixa')
for i in range(16): box((WX1-.055,WY0+1.28+i*.096,WZ+.62+random.random()*.3),(.02,.03,random.uniform(.1,.24)),random.choice(['Hub_Escuro','Hub_Claro','Hub_Vermelho']))
box((WX1-.12,WY0+2.0,WZ+1.1),(.12,1.4,.05),'Hub_Luz'); box((WX1-1.9,WY1-.12,WZ+1.08),(1.2,.12,.05),'Hub_Luz'); box((WX0+.12,WY1-1.3,WZ+1.0),(.05,.8,.06),'Hub_Luz')
def drawers(x,y,n,m,s=.34,rot=0):
    box((x,y,WZ+n*.075+.03),(s,s*.95,n*.15),m,(0,0,rot),.015)
    for i in range(n): box((x-s*.52,y,WZ+.1+i*.15),(.02,s*.8,.1),m); box((x-s*.55,y,WZ+.13+i*.15),(.02,s*.4,.015),'Hub_Escuro'); box((x,y-s*.5,WZ+.1+i*.15),(s*.8,.02,.1),m); box((x,y-s*.53,WZ+.13+i*.15),(s*.4,.02,.015),'Hub_Escuro')
drawers(WX1-.28,WY1-.32,5,'Hub_Vermelho'); drawers(WX1-.3,WY0+.75,4,'Hub_Vermelho'); drawers(WX1-.7,WY0+.35,3,'Hub_Laranja'); drawers(WX1-3.5,WY1-.3,6,'Hub_Verde',.36)
# máquina de solda e prensa
mx,my=WX0+.85,WY1-.5; box((mx,my,WZ+.3),(.7,.55,.6),'Hub_Aco',bev=.04); box((mx,my+.1,WZ+.75),(.5,.35,.35),'Hub_Escuro',bev=.04); cyl((mx+.05,my-.35,WZ+.42),(mx+.05,my-.05,WZ+.42),.16,'Hub_Claro',14); box((mx+.25,my-.29,WZ+.5),(.12,.02,.1),'Hub_Tela'); hang((mx-.2,my,WZ+.9),(mx-.4,WY1-.05,WZ+1.0),.15,.03,'Hub_Escuro')
for i in range(3): cyl((mx+.6+i*.17,WY1-.18,WZ),(mx+.6+i*.17,WY1-.18,WZ+.55),.07,['Hub_Verde','Hub_Laranja','Hub_Claro'][i],10); cyl((mx+.6+i*.17,WY1-.18,WZ+.55),(mx+.6+i*.17,WY1-.18,WZ+.62),.03,'Hub_Escuro',8)
# estante
def shelf(x,y,z,w=.9,dp=.32,h=1.0,n=4):
    for a in(-1,1):
        for b in(-1,1): box((x+a*w/2,y+b*dp/2,z+h/2),(.035,.035,h),'Hub_Aco')
    for i in range(n):
        zz=z+.06+i*(h-.1)/(n-1); box((x,y,zz),(w,dp,.025),'Hub_Aco')
        k=-w/2+.1
        while k<w/2-.05 and i<n-1: s=random.uniform(.08,.17); box((x+k,y,zz+s/2+.01),(s*.9,s*1.2,s),random.choice(['Hub_Caixa','Hub_Verde','Hub_Vermelho','Hub_Escuro','Hub_Claro'])); k+=s+.03
shelf(WX0+.55,WY0+.3,WZ); shelf(-.2,BY1+1.7,0,1.2,.4,1.2); 0
def crate(x,y,z,s,m='Hub_Caixa',r=0):
    box((x,y,z+s/2),(s*1.15,s,s),m,(0,0,r)); 
    for zz in(.12,.88): box((x,y,z+s*zz),(s*1.19,s*1.04,s*.07),'Hub_Escuro' if m!='Hub_Caixa' else 'Hub_Ferrugem',(0,0,r))
for a in((WX1-.45,WY0-.0+.15,WZ,.3),(WX0+1.35,WY0+.25,WZ,.32),(WX0+1.75,WY0+.22,WZ,.26),(-.3,BY0-.9,0,.42),(-.8,BY0-.4,0,.5),(-.75,BY0-.45,.5,.34),(BX1+1.1,BY0+.2,0,.45),(BX1+1.6,BY0+.5,0,.36),(WX1+.8,2.2,0,.5),(WX1+.85,1.5,0,.4),(1.2,2.6,0,.44),(.75,2.3,0,.36)): crate(*a,r=random.uniform(-.2,.2))
crate(BX1+1.2,BY0+1.4,0,.5,'Hub_Verde')
for x,y,m in((-.9,8.6,'Hub_Vermelho'),(-.6,8.9,'Hub_Aco'),(-.95,9.05,'Hub_Aco'),(BX1+1.05,9.0,'Hub_Verde')): cyl((x,y,0),(x,y,.46),.15,m,14); cyl((x,y,.2),(x,y,.23),.158,'Hub_Escuro',14); cyl((x,y,.44),(x,y,.47),.155,'Hub_Escuro',14)
# guindaste amarelo da oficina
g=V((WX0+2.2,WY1-.4,WZ)); box(g+V((0,0,.08)),(.45,.45,.16),'Hub_Escuro',bev=.03); box(g+V((0,0,1.15)),(.17,.17,2.3),'Hub_Amarelo'); bar(g+V((0,0,2.2)),g+V((-.35,-1.75,2.2)),.13,'Hub_Amarelo'); bar(g+V((0,0,1.6)),g+V((-.16,-.8,2.15)),.07,'Hub_Amarelo'); tp=g+V((-.32,-1.6,2.1)); box(tp,(.2,.2,.16),'Hub_Escuro',bev=.03)
cyl(tp,tp-V((0,0,.75)),.012,'Hub_Escuro',6); hk=tp-V((0,0,.8)); box(hk,(.1,.1,.12),'Hub_Amarelo',bev=.02); path([hk-V((0,0,.05)),hk-V((0,0,.14)),hk+V((.05,0,-.2)),hk+V((.1,0,-.15))],.017,'Hub_Escuro',6)
# ---- ponte BR-03, no fundo à direita ----
PX0,PY0,PZ=7.25,6.7,1.35
slab(PX0,X1,PY0,Y1,PZ,'Hub_Piso',.22); hazard((PX0+.08,PY0),(PX0+.08,Y1),.12,PZ+.006)
rail([(PX0,Y1-.2),(PX0,PY0+1.1)],PZ); rail([(PX0,PY0),(X1-.1,PY0)],PZ)
wall('y',PY0+.35,PX0+.4,X1,0,PZ-.22,'Hub_Aco',1.1)
box((PX0+1.35,PY0+.2,.42),(.5,.06,.86),'Hub_Claro',bev=.02); box((PX0+1.35,PY0+.15,1.0),(.42,.08,.05),'Hub_Tela'); text("BR-03",(PX0+3.0,PY0+.09,.55),.55,0,wall=(math.pi/2,0,0))
for x,y in((PX0+.15,PY0+.1),(PX0+.15,Y1-1.6)): box((x,y,PZ/2),(.16,.16,PZ),'Hub_Escuro')
# escada
for i in range(8): z=PZ*(i+1)/8; box((PX0-1.5+i*.19,PY0+.55,z-.03),(.22,.7,.04),'Hub_Claro')
for yy in(PY0+.2,PY0+.9): bar((PX0-1.6,yy,0),(PX0,yy,PZ-.05),.07,'Hub_Aco'); bar((PX0-1.6,yy,.36),(PX0,yy,PZ+.36),.03,'Hub_Amarelo'); [bar((PX0-1.6+k*.53,yy,PZ*k/3),(PX0-1.6+k*.53,yy,PZ*k/3+.36),.026,'Hub_Amarelo') for k in range(4)]
def console(x,y,rot):
    R=M.Rotation(rot,3,'Z'); g=lambda a,b,c:V((x,y,PZ))+R@V((a,b,c)); e=(0,0,rot)
    box(g(0,0,.17),(.62,.3,.34),'Hub_Aco',e,.02); box(g(0,-.03,.37),(.6,.3,.04),'Hub_Escuro',(math.radians(18),0,rot))
    for a in(-.2,0,.2): box(g(a,-.05,.4),(.15,.12,.02),random.choice(['Hub_Tela','Hub_Tela','Hub_Luz']),(math.radians(18),0,rot))
    box(g(0,.14,.6),(.56,.05,.32),'Hub_Escuro',(math.radians(-12),0,rot)); box(g(0,.105,.6),(.5,.02,.26),'Hub_Tela',(math.radians(-12),0,rot))
def chair(x,y,rot): R=M.Rotation(rot,3,'Z'); cyl((x,y,PZ),(x,y,PZ+.16),.02,'Hub_Escuro',6); box((x,y,PZ+.18),(.18,.18,.04),'Hub_Escuro',(0,0,rot),.01); q=V((x,y,PZ+.32))+R@V((0,-.09,0)); box(q,(.17,.04,.26),'Hub_Escuro',(0,0,rot),.01)
for i in range(5): console(PX0+1.1+i*.68,Y1-.55,0); 
for i in range(5): console(X1-.6,PY0+.9+i*.68,-math.pi/2)
for i in(0,2,3): chair(PX0+1.1+i*.68,Y1-1.05,0)
for i in(1,3): chair(X1-1.1,PY0+.9+i*.68,-math.pi/2)
for i in range(4): box((PX0+1.2+i*.95,Y1-.16,PZ+1.35),(.85,.06,.5),'Hub_Escuro'); box((PX0+1.2+i*.95,Y1-.2,PZ+1.35),(.78,.02,.42),'Hub_Tela' if i%2==0 else 'Hub_Aco')
for i in range(3): box((X1-.2,PY0+1.1+i*1.05,PZ+1.35),(.02,.85,.42),'Hub_Tela' if i!=1 else 'Hub_Aco')
# ---- ponte rolante e cabos ----
truss((-10,9.3,4.6),(X1-.2,9.3,4.6),.42,n=26); 0
t=V((1.4,9.3,4.25)); box(t,(.7,.42,.4),'Hub_Ferrugem',bev=.04); box(t-V((0,0,.28)),(.4,.3,.2),'Hub_Amarelo',bev=.03); hang(t+V((-.3,0,0)),t+V((.3,0,0)),.7,.03,'Hub_Escuro')
t=V((5.9,9.3,4.25)); box(t,(.55,.38,.3),'Hub_Amarelo',bev=.04)
for s in(-.1,.1): cyl(t+V((s,0,0)),t+V((s,0,-1.5)),.012,'Hub_Escuro',6)
box(t-V((0,0,1.55)),(.3,.16,.22),'Hub_Amarelo',bev=.03); h=t-V((0,0,1.66)); path([h,h-V((0,0,.12)),h+V((.09,0,-.22)),h+V((.17,0,-.13))],.03,'Hub_Escuro',6)
hang((-5,9.2,4.6),(1.2,9.2,4.6),.9,.035,'Hub_Escuro',14)
# canos na frente, à esquerda
exec(open(OUT+'salas.py',encoding='utf-8').read())
nave=H.done()
# ---- gente ----
P=Mesh("Tripulacao"); cur=P
person((BX0-.5,BY0-.55,0),math.radians(-10),'aponta','Hub_Macacao','Hub_Ferrugem','Hub_Claro'); person((BX0-.12,BY0-.75,0),math.radians(5),'pe','Hub_Macacao','Hub_Branco','Hub_Branco')
person((BX0+1.75,BY0+.2,BZ),math.radians(20),'aponta','Hub_Macacao'); person((BX1-.35,BY0+1.6,BZ),math.radians(100),'pe','Hub_Macacao','Hub_Caixa')
person((WX0+3.62,WY0+2.05,WZ),math.radians(20),'bancada','Hub_Macacao','Hub_Cabelo','Hub_Laranja')       # olha o engrama
person((WX0+.95,WY1-1.28,WZ),math.radians(0),'solda','Hub_Macacao','Hub_Escuro','Hub_Laranja')              # solda
person((WX0+2.75,WY0+1.5,WZ),math.radians(195),'bancada','Hub_Macacao','Hub_Caixa')                          # faísca na bancada
person((WX1-.85,WY0+2.1,WZ),math.radians(-90),'sentado','Hub_Macacao','Hub_Cabelo','Hub_Laranja'); cyl((WX1-.85,WY0+2.1,WZ),(WX1-.85,WY0+2.1,WZ+.1),.08,'Hub_Escuro',10)
person((PX0+1.4,PY0+1.7,PZ),math.radians(120),'pe','Hub_Macacao'); person((PX0+1.1,PY0+1.95,PZ),math.radians(-50),'pe','Hub_Macacao','Hub_Ferrugem')
exec(open(OUT+'gente.py',encoding='utf-8').read())
P.done()
# marcadores para a Unity
def mark(n,p,rot=(0,0,0)): o=bpy.data.objects.new(n,None); bpy.context.collection.objects.link(o); o.location=p; o.rotation_euler=rot
mark("P_Mecha",on(0,.12,.02)); mark("P_MechaTopo",on(0,3,.02)); mark("P_MechaFrente",on(0,.12,1)); mark("P_Oeste",(0,0,0)); mark("P_Origem",(1,0,0)); mark("P_Camera",V((4.6,5.0,.1))-V((math.sin(math.radians(42)),math.cos(math.radians(42)),-.66)).normalized()*19); mark("P_Engrama",eg+V((0,0,.28))); mark("P_Solda",(WX0+.95+.02,WY1-1.28+.42,WZ+.43)); mark("P_Faisca",(WX0+2.7,WY0+1.06,WZ+.43)); mark("P_LuzOficina",((WX0+WX1)/2+.3,(WY0+WY1)/2,WZ+2.6)); mark("P_LuzBerco",((BX0+BX1)/2-1,BY0+1,5.5)); mark("P_LuzPonte",(PX0+2.2,PY0+2.6,PZ+1.5)); mark("P_Centro",(4.6,5.0,.1)); mark("P_LuzOficina2",(WX1-1.2,WY0+2,WZ+1.0)); mark("P_LuzVao",(BX1-.6,(BY0+BY1)/2,BZ+.6))
exec(open(OUT+'marcas.py',encoding='utf-8').read())
print("tris",sum(len(p.vertices)-2 for o in bpy.data.objects if o.type=='MESH' for p in o.data.polygons))
bpy.ops.export_scene.fbx(filepath=OUT+"Nave_Oficina.fbx",apply_scale_options='FBX_SCALE_ALL',object_types={'EMPTY','MESH'},add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',bake_space_transform=True)
s=bpy.context.scene; s.render.engine='BLENDER_WORKBENCH'; s.display.shading.light='STUDIO'; s.display.shading.color_type='MATERIAL'; s.display.shading.show_cavity=True; s.view_settings.view_transform='Standard'
cam=bpy.data.objects.new("cam",bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera=cam; c=V((4.6,5.0,.1)); dirv=V((math.sin(math.radians(42)),math.cos(math.radians(42)),-.66)).normalized(); cam.location=c-dirv*19; cam.rotation_euler=dirv.to_track_quat('-Z','Y').to_euler(); cam.data.angle=math.radians(38); s.render.resolution_x=1600; s.render.resolution_y=900; s.render.filepath=OUT+"nave.png"; bpy.ops.render.render(write_still=True)
