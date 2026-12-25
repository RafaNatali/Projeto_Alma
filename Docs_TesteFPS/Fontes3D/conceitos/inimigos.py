# Inimigos comuns (C07 a C12), torreta e bomba (C06) e itens do chão (C16). Medidas em metros, mesmos tamanhos e pivôs dos modelos antigos.
# blender -b -P inimigos.py -- [ver pasta]
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from corpo import *
RISCO[0] = .022

O, E, K, F = "#596050", "#3B4036", "#7A8270", "#2B3038"           # oliva, oliva escuro, oliva claro, junta
FE, FC, VERM, AMB, BOB, ESC, CZ = "#3A4048", "#6F757D", "#FF3B2F", "#D89B3C", "#FF7A1A", "#A5AAB0", "#5B6068"


def perfil(p, zy, w, cor, ch=.03, painel=0, topo=1.0, x=0, em=0):
    ys = [a[1] for a in zy]; a, b = min(ys), max(ys); placa(p, [(x + s*w/2*(1 + (topo-1)*(y-a)/max(b-a, 1e-6)), y, z) for z, y in zy for s in (1, -1)], cor, ch, em, painel)
def cx(p, c, t, cor, ch=.02, painel=0, em=0, **k): placa(p, bloco(c, t, **k), cor, ch, em, painel)
def zil(p, c, z0, z1, r0, r1, n, cor, em=0): cil(p, (c[0], c[1], z0), (c[0], c[1], z1), r0, r1, n, cor, em)
def faixa(p, x0, x1, y0, y1, n, d=(0, 0, -1), f=None, incl=1):
    """Listras de perigo projetadas na chapa."""
    f = f or (lambda x, y: (x, y, 0)); L = (x1-x0)/(n*2)
    for k in range(n): a = x0 + k*2*L; p.decalque([f(a, y0), f(a+L, y0), f(a+L*(1+incl), y1), f(a+L*incl, y1)], d, AMB)
def olho(p, c, r, d=(0, 0, 1), prof=.10):
    d = V(*d).normalized(); c = V(*c); cil(p, c - d*prof, c + d*r*.25, r*1.35, r*1.30, 10, F); cil(p, c + d*r*.2, c + d*r*.55, r, r*.55, 10, VERM, 1)
def vulcan(p, c, z0, z1, r=.10):
    for k in range(6): a = k*math.pi/3; zil(p, (c[0]+math.cos(a)*r*.62, c[1]+math.sin(a)*r*.62), z0, z1, r*.30, r*.30, 5, FE)
    zil(p, c, z0 + (z1-z0)*.80, z0 + (z1-z0)*.90, r*1.05, r*1.05, 8, F)
def fan(p, c, eixo, r, h, n=12):
    """Turbina com duto, cubo e pás."""
    c, d = V(*c), V(*eixo).normalized(); p.anel(c, d, r, r*.80, h, n, O, F, .88); cil(p, c - d*h*.45, c - d*h*.40, r*.72, r*.72, n, PRETO); cil(p, c - d*h*.2, c + d*h*.30, r*.26, r*.16, 8, CZ)
    u = d.cross(V(0, 0, 1) if abs(d.z) < .9 else V(0, 1, 0)).normalized(); w = d.cross(u)
    for k in range(8): a = k*math.pi/4; e = u*math.cos(a) + w*math.sin(a); t = d.cross(e); p.folha([c + e*r*.22 + t*r*.05, c + e*r*.80 + t*r*.15, c + e*r*.80 - t*r*.10 - d*h*.15, c + e*r*.22 - t*r*.07 - d*h*.12], CZ, 0, d)


def drone_t12():
    p = Peca("Drone_T12"); b = lambda pts, cor, **k: placa(p, S(pts), cor, .025, **k)
    b([(.58, -.02, 1.02), (.68, -.32, .92), (.66, -.34, -.60), (.48, -.18, -.92), (.70, -.02, .25), (.70, .02, -.70), (.34, .42, -.02), (.36, .46, -.70), (.32, .34, -.92)], O, painel=.06)
    b([(.17, .02, 1.05), (.16, .30, .50), (.20, .50, .02), (.18, .20, .20), (.17, -.04, .60)], K)                      # corcova do sensor
    b([(.14, -.06, 1.08), (.14, -.30, 1.0), (.14, -.30, .6), (.14, -.02, .7)], F); olho(p, (0, .08, 1.02), .085)
    for s in (1, -1):
        cx(p, (s*.24, .47, -.42), (.26, .05, .42), K, .012); cx(p, (s*.34, .02, -.93), (.22, .32, .06), F, .01, r=(-12, 0, 0))   # escotilha e exaustor
        for k in range(3): cx(p, (s*.34, -.06 + k*.08, -.965), (.18, .03, .03), CZ, 0)
        cil(p, (s*.60, .12, -.38), (s*.84, .16, -.38), .10, .10, 8, FE); fan(p, (s*.98, .18, -.38), (0, .62, .78), .33, .34)
        cil(p, (s*.28, .44, -.62), (s*.40, .88, -.92), .014, .008, 5, F); cil(p, (s*.28, .44, -.62), (s*.30, .52, -.67), .035, .03, 6, FE)      # antena
        for z in (.10, -.38): cil(p, (s*.40, -.30, z), (s*.52, -.56, z - .05), .042, .036, 6, FE)
        perfil(p, [(.42, -.55), (.42, -.61), (-.52, -.55), (-.52, -.61), (.60, -.49), (.56, -.47)], .11, F, .008, x=s*.53)      # patim
        faixa(p, .22 if s > 0 else -.58, .52 if s > 0 else -.28, 0, 1, 4, (0, -1, 0), lambda x, y: (x, 0, .72 + y*.14), s)
    cx(p, (0, -.42, .55), (.24, .18, .34), FE, .02); vulcan(p, (0, -.46), .66, 1.06, .085); return [p]


def atirador():
    p = Peca("Atirador"); b = lambda pts, cor, **k: placa(p, S(pts), cor, .025, **k)
    b([(.17, .18, 1.10), (.25, .06, 1.10), (.25, -.10, 1.10), (.15, -.22, 1.08), (.33, .12, -.20), (.36, -.06, -.25), (.20, -.24, -.20), (.15, .28, .20), (.17, .34, -.30)], O, painel=.05)
    b([(.17, .33, -.24), (.35, .10, -.20), (.33, -.08, -.25), (.18, -.22, -.25), (.08, .20, -1.34), (.12, .06, -1.34), (.07, -.02, -1.30), (.10, .34, -.55)], O, painel=.05)
    b([(.10, .36, .08), (.09, .42, -.12), (.09, .40, -.52), (.13, .28, .18), (.13, .28, -.60)], K); zil(p, (0, -.02), 1.06, 1.20, .235, .225, 12, F); zil(p, (0, -.02), 1.19, 1.24, .165, .15, 12, FE); zil(p, (0, -.02), 1.23, 1.28, .135, .07, 12, VERM, 1)
    zil(p, (0, .08), -1.42, -1.30, .085, .10, 8, FE)
    for s in (1, -1):
        for a, c, l in (((.14, .26, -.62), (.70, 1.02, -1.28), .36), ((.22, .14, -.30), (.58, .66, -.74), .22), ((.16, -.12, -.52), (.68, -.92, -1.12), .30)):
            placa(p, lamina((s*a[0], *a[1:]), (s*c[0], *c[1:]), l, .045, (1, -.65 if a[1] > 0 else .65, 0) if s > 0 else (-1, -.65 if a[1] > 0 else .65, 0), .5), O if l > .3 else E, .010)
        cil(p, (s*.30, 0, -.36), (s*.52, 0, -.36), .07, .07, 6, FE); cx(p, (s*.60, 0, -.34), (.22, .26, .54), O, .035, .05); cx(p, (s*.60, 0, -.05), (.14, .16, .05), PRETO, 0); zil(p, (s*.60, 0), -.76, -.60, .10, .08, 8, FE)
        cx(p, (s*.345, .02, .06), (.03, .12, .22), PRETO, 0); faixa(p, 0, .26, -.05, .12, 3, (-s, 0, 0), lambda x, y: (0, y, .60 + x))
    cx(p, (0, -.30, -.10), (.16, .16, .30), FE, .015); perfil(p, [(.18, -.36), (.18, -.58), (-.62, -.40), (-.62, -.56), (-.40, -.64), (.0, -.64)], .24, K, .025, .04)      # canhão que recua no trilho
    zil(p, (0, -.47), .16, .50, .085, .085, 10, F); zil(p, (0, -.47), .48, 1.34, .058, .055, 8, FE); zil(p, (0, -.47), 1.22, 1.40, .078, .078, 8, F); zil(p, (0, -.47), 1.395, 1.405, .045, .045, 8, PRETO); return [p]


def pesado():
    p = Peca("Pesado"); b = lambda pts, cor, ch=.04, **k: placa(p, S(pts), cor, ch, **k)
    b([(.80, .10, .55), (.80, -.70, .50), (.80, .55, .0), (.80, .55, -.90), (.70, -.72, -.90), (.70, .40, -1.10)], E, painel=.09)
    b([(.72, .02, .70), (.92, -.52, 1.30), (.86, -.84, 1.42), (.86, -.88, .40), (.80, .16, .30), (.60, -.60, 1.48)], O, painel=.09)      # queixo de aríete
    b([(.44, .40, .72), (.62, .16, .74), (.56, -.06, .84), (.44, .78, .30), (.62, .60, -.30), (.62, .10, -.10), (.36, .44, .86)], O, painel=.06)
    b([(.50, .18, .92), (.50, .28, .88), (.18, .16, 1.0), (.18, .27, .96), (.40, .2, .5)], PRETO, 0); placa(p, S([(.42, .20, .945), (.42, .255, .925), (.10, .19, 1.02), (.10, .25, .99), (.30, .22, .8)]), VERM, 0, 1)
    b([(.56, .30, .96), (.56, .42, .72), (.14, .30, 1.08), (.14, .46, .80)], K, .015)
    faixa(p, -.70, .70, 0, 1, 6, (0, -.7, -1), lambda x, y: (x, -.55 + y*.22, 1.3 - y*.10))
    for s in (1, -1):
        w = lambda pts, cor, **k: placa(p, [(s*x, y, z) for x, y, z in pts], cor, .04, **k)
        w([(.72, -.10, .60), (.72, .78, .22), (.78, .88, .10), (.78, .88, -.70), (.72, .46, -1.05), (.72, -.10, -.9), (1.52, -.10, .58), (1.52, .76, .18), (1.44, .88, .06), (1.44, .88, -.68), (1.52, .46, -1.0), (1.52, -.10, -.9)], O, painel=.09)       # ombro alto
        w([(.80, .02, .74), (1.48, .02, .70), (.80, -.66, .60), (1.44, -.66, .56), (.80, .02, -.9), (1.48, .02, -.9), (.80, -.66, -.8), (1.44, -.66, -.8)], O, painel=.08)
        w([(1.44, .26, .34), (1.44, -.46, .34), (1.44, .26, -.60), (1.44, -.46, -.60), (1.90, .12, .18), (1.90, -.34, .18), (1.90, .12, -.46), (1.90, -.34, -.46)], K, painel=.07)
        for y in (.02, -.22): zil(p, (s*1.68, y), .20, .66, .065, .055, 6, FE); zil(p, (s*1.68, y), .56, .70, .08, .08, 6, F)
        for y in (.46, .02): cx(p, (s*1.02, y, -1.10), (.46, .36, .70), O, .035, .06); cx(p, (s*1.02, y, -1.46), (.36, .26, .05), PRETO, 0)
        for z in (.30, -.62): cil(p, (s*1.10, -.60, z), (s*1.16, -.86, z), .20, .20, 8, F); cil(p, (s*1.15, -.84, z), (s*1.24, -1.22, z), .20, .32, 10, FC); cil(p, (s*1.238, -1.205, z), (s*1.243, -1.225, z), .24, .24, 10, PRETO)
        cx(p, (s*.62, -.74, 1.42), (.10, .26, .10), E, .015); cx(p, (s*.34, .66, .0), (.16, .10, .28), E, .015); cx(p, (s*1.12, .72, .29), (.08, .14, .06), F, 0)
    engorda(p, (0, 0, 0), (1.02, 1, 1.22)); return [p]


def rastejador():
    p = Peca("Rastejador"); b = lambda pts, cor, ch=.018, **k: placa(p, S([(x*1.24, .34 + (y-.34)*1.16, z*1.04) for x, y, z in pts]), cor, ch, **k)      # casco largo e baixo como no C10
    b([(.10, .36, .62), (.24, .34, .38), (.30, .34, -.50), (.12, .36, -.72), (.24, .22, .30), (.22, .22, -.40)], F)
    b([(.12, .42, .72), (.26, .42, .44), (.15, .62, .46), (.10, .54, .66), (.32, .44, .12), (.20, .74, .14)], O, painel=.04)
    b([(.33, .44, .16), (.21, .75, .16), (.36, .43, -.34), (.22, .80, -.10), (.20, .78, -.40), (.10, .87, .0), (.09, .86, -.32)], O, painel=.045)
    b([(.35, .44, -.32), (.20, .77, -.38), (.24, .42, -.78), (.12, .60, -.80), (.09, .80, -.45), (.10, .42, -.92)], O, painel=.04)
    olho(p, (0, .45, .75), .072, prof=.06)
    for s in (1, -1):
        cx(p, (s*.34, .705, -.42), (.06, .14, .30), F, .008, r=(0, 0, s*32)); [cx(p, (s*.365, .705, -.52 + k*.07), (.05, .13, .025), K, 0, r=(0, 0, s*32)) for k in range(4)]
        faixa(p, .03 if s > 0 else -.22, .22 if s > 0 else -.03, 0, 1, 3, (0, -1, 0), lambda x, y: (x*.86 + s*.04, 0, .52 + y*.05), 0)
        placa(p, lamina((s*.13, .34, .60), (s*.30, .24, .78), .07, .06, (0, 1, 0), .8), FC, 0)               # mandíbula serrilhada
        placa(p, lamina((s*.30, .24, .74), (s*.13, .18, .94), .09, .05, (0, 1, 0), .15), FC, 0)
        for k in range(3): placa(p, lamina((s*(.26-k*.045), .22-k*.012, .775+k*.05), (s*(.205-k*.045), .21-k*.012, .755+k*.05), .035, .03, (0, 1, 0), .2), FC, 0)
        for z, gz in ((.34, .22), (-.06, 0), (-.44, -.24)):
            a, k, j, f = V(s*.27, .33, z), V(s*.40, .34, z + gz*.35), V(s*.62, .52, z + gz*.8), V(s*.76, .07, z + gz*1.25); lado = (0, 0, 1) if not gz else V(0, 0, 1) - V(1, 0, 0)*gz*s
            cil(p, a, k, .055, .055, 6, F); cil(p, k + V(0, 0, .055), k - V(0, 0, .055), .062, .062, 8, FE); placa(p, lamina(k, j, .18, .15, lado, .9), O, 0); cil(p, j + V(0, 0, .06), j - V(0, 0, .06), .055, .055, 8, FE)
            placa(p, lamina(j + V(0, .08, 0), f, .20, .16, lado, .60), O, .014); placa(p, bloco(f + V(s*.015, -.035, 0), (.21, .08, .18), topo=(.55, .6)), E, 0)
    return [p]


def esteira(p, x, w, z0, z1, h, cor=F, nr=5):
    """Lagarta: laço escuro com sapatas e rodas."""
    s = 1 if x > 0 else -1; perfil(p, [(z0, h*.62), (z0+h*.30, h), (z1-h*.30, h), (z1, h*.62), (z1-h*.45, 0), (z0+h*.45, 0)], w, cor, .03, x=x)
    n = int((z1-z0-h*.9)/.17)
    for k in range(n): cx(p, (x, .010, z0 + h*.45 + (k+.5)*(z1-z0-h*.9)/n), (w*1.05, .06, .085), CZ, 0)
    for k in range(3): cx(p, (x, h*(.12+.22*k), z1 - h*(.38-.165*k)), (w*1.05, .06, .07), CZ, 0, r=(-54, 0, 0))
    for k in range(nr): z = z0 + h*.52 + k*(z1-z0-h*1.04)/(nr-1); cil(p, (x + s*w*.42, h*.30, z), (x + s*w*.58, h*.30, z), h*.22, h*.20, 8, CZ)
    for z in (z0+h*.42, z1-h*.42): cil(p, (x + s*w*.42, h*.60, z), (x + s*w*.60, h*.60, z), h*.24, h*.22, 8, FC)


def chassi(p, L, larg, h, topo, cor=O):
    """Casco de tanque: corpo, para-lamas, olho de fenda e faixas."""
    placa(p, S([(larg*.52, h*.35, L*.86), (larg*.52, h*.95, L*.98), (larg*.50, topo, L*.55), (larg*.52, h*.40, -L*.95), (larg*.50, topo, -L*.92), (larg*.60, h*1.02, L*.60), (larg*.60, h*1.02, -L*.9)]), cor, .04, painel=.09)
    for s in (1, -1):
        perfil(p, [(L*1.04, h*.86), (L*.80, h*1.22), (-L*.92, h*1.22), (-L*1.02, h*.90), (-L*.86, h*.98), (L*.76, h*.98)], larg*.50, cor, .03, .08, x=s*larg*.77)
        perfil(p, [(L*.70, h*1.05), (L*.55, h*.62), (-L*.70, h*.62), (-L*.86, h*1.05)], .07, cor, .02, .07, x=s*larg*1.03)      # saia lateral
        faixa(p, larg*.58 if s > 0 else -larg*.98, larg*.98 if s > 0 else -larg*.58, 0, 1, 4, (0, -.6, -1), lambda x, y: (x, h*(.94+.18*y), L*(.98-.13*y)), s)


def artilharia(bat=False):
    p = Peca("Bateria" if bat else "Artilharia"); h, L = .92, 1.72
    for s in (1, -1): esteira(p, s*1.12, .58, -L, L, h)
    chassi(p, L, 1.34, h, 1.42); b = lambda pts, cor, ch=.035, **k: placa(p, S(pts), cor, ch, **k)
    b([(.62, 1.30, 1.10), (.62, 1.52, .78), (.62, 1.52, -.2), (.62, 1.3, -.2), (.40, 1.24, 1.38)], O, painel=.06); cx(p, (0, 1.365, 1.20), (.98, .16, .16), PRETO, 0, r=(-40, 0, 0)); cx(p, (0, 1.385, 1.235), (.82, .075, .14), VERM, 0, em=1, r=(-40, 0, 0))
    if not bat:
        for s in (1, -1):
            cil(p, (s*.52, .62, 1.45), (s*.52, .22, 1.80), .05, .05, 6, FC); cx(p, (s*.52, .14, 1.80), (.36, .34, .08), E, .015, r=(35, 0, 0))      # pás de recuo
            placa(p, [(s*x, y, z) for x, y, z in [(.36, 1.45, .45), (.36, 1.45, -.75), (.36, 2.34, .02), (.36, 2.34, -.42), (.78, 1.45, .52), (.78, 1.45, -.80), (.60, 2.38, .04), (.60, 2.38, -.44)]], O, .035, painel=.08)
            cil(p, (s*.34, 2.16, -.18), (s*.72, 2.16, -.18), .20, .20, 10, CZ); cil(p, (s*.90, 1.32, -.95), (s*.90, 1.32, -1.55), .15, .15, 8, E)
        c, d = V(0, 2.16, -.18), V(0, math.sin(math.radians(52)), math.cos(math.radians(52))); n = V(0, d.z, -d.y); a = lambda t, u=0, x=0: c + d*t + n*u + V(x, 0, 0)
        cil(p, a(-.62), a(.70), .28, .25, 10, O); cil(p, a(.62), a(1.12), .20, .19, 10, E); cil(p, a(1.05), a(2.30), .15, .14, 10, O); cil(p, a(2.02), a(2.36), .19, .19, 10, F); cil(p, a(2.35), a(2.365), .13, .13, 10, PRETO)
        for u in (.33, -.33): cil(p, a(-.35, u), a(.78, u), .085, .085, 8, O); cil(p, a(.70, u), a(.90, u), .055, .055, 6, FC)
        for k in range(8): e = k*math.pi/4; q = lambda t: a(t, math.sin(e)*.185, math.cos(e)*.185); [cil(p, q(t), q(t) + (n*math.sin(e) + V(math.cos(e), 0, 0))*.016, .030, .030, 5, PRETO) for t in (.80, .94)]
        cx(p, a(-.80), (.46, .50, .50), FE, .03, .06, r=(-52, 0, 0)); return [p]
    cil(p, (0, 1.42, -.30), (0, 1.60, -.30), .80, .80, 14, F)                                                 # torre de dois canos
    b([(.78, 1.56, .45), (.86, 1.56, -.95), (.66, 2.28, .10), (.70, 2.28, -.86), (.55, 1.62, .66), (.50, 2.05, .56)], O, painel=.10); b([(.42, 2.26, .0), (.42, 2.26, -.7), (.34, 2.40, -.08), (.34, 2.40, -.62)], K)
    for s in (1, -1):
        zil(p, (s*.24, 1.96), .35, 1.20, .17, .15, 10, E); zil(p, (s*.24, 1.96), 1.1, 2.0, .11, .10, 10, O); zil(p, (s*.24, 1.96), 1.80, 2.10, .145, .145, 10, F); zil(p, (s*.24, 1.96), 2.095, 2.105, .09, .09, 10, PRETO); zil(p, (s*.44, 1.74), .4, .95, .06, .06, 6, FC)
        cil(p, (s*.50, 2.27, -.55), (s*.50, 2.34, -.55), .14, .14, 8, F); cil(p, (s*.50, 2.34, -.55), (s*.50, 2.54, -.55), .115, .08, 8, "#FFA62B", 1); cil(p, (s*.28, 2.38, -.75), (s*.34, 3.35, -.85), .018, .010, 5, F)
        cx(p, (s*.88, 1.92, -.35), (.10, .40, .60), K, .02, r=(0, 0, s*12))
        for z in (1.0, -.2, -1.1): cil(p, (s*1.20, 1.20, z-.35), (s*1.20, 1.20, z+.35), .12, .12, 8, E)
    return [p]


def blindado(bast=False):
    p = Peca("Bastiao" if bast else "Blindado"); h, L = .92, 1.55; b = lambda pts, cor, ch=.04, **k: placa(p, S(pts), cor, ch, **k); m = lambda s, pts: [(s*x, y, z) for x, y, z in pts]
    for s in (1, -1): esteira(p, s*1.16, .62, -L, L, h)
    chassi(p, L, 1.40, h, 1.32); cil(p, (0, 1.30, -.42), (0, 1.52, -.42), .60, .60, 12, F)
    b([(.62, 1.52, .20), (.66, 1.50, -1.10), (.78, 1.90, .22), (.86, 1.95, -1.20), (.62, 2.42, .02), (.66, 2.48, -1.05)], O, painel=.10)
    for s in (1, -1):
        placa(p, m(s, [(.76, 1.62, -.30), (.80, 1.62, -.72), (.74, 2.36, -.30), (.76, 2.36, -.72), (.78, 1.80, -.08), (.86, 1.80, -.94), (.72, 2.18, -.08), (.80, 2.18, -.94), (1.02, 1.78, -.36), (1.02, 1.78, -.68), (.98, 2.20, -.36), (.98, 2.20, -.68)]), K, .03, painel=.06)
        cil(p, (s*.46, 2.40, -.88), (s*.46, 2.90, -.88), .11, .11, 8, FE); cil(p, (s*.46, 2.86, -.88), (s*.46, 3.12, -1.06), .10, .11, 8, E); cx(p, (s*.40, 1.95, -1.17), (.40, .60, .10), E, .02)
        q = [V(s*1.00, 1.18, .62), V(s*1.00, 1.74, .18), V(s*.74, 2.10, .92)]                                 # braço que segura o escudo
        for a, c, w in ((q[0], q[1], .26), (q[1], q[2], .22)): placa(p, lamina(a, c, w, .18, (1, 0, 0), .9), O, .025); cil(p, a + V(.13, 0, 0), a - V(.13, 0, 0), .15, .15, 8, FE)
        cil(p, q[2] + V(.12, 0, 0), q[2] - V(.12, 0, 0), .12, .12, 8, FE); cil(p, (s*.40, 2.30, .08), (s*.42, 2.74, .74), .065, .055, 6, FC)
        if bast:                                                                                                                  # trilho lateral com escudo menor na ponta
            cil(p, (s*1.10, 1.30, -.30), (s*1.62, 1.52, -.10), .13, .13, 8, FE); cil(p, (s*1.50, 1.52, -.10), (s*1.84, 1.52, .10), .10, .10, 8, FC); cil(p, (s*1.58, 1.40, -.08), (s*1.58, 1.64, -.08), .17, .17, 8, F)
            placa(p, m(s, [(1.84, .78, .42), (1.84, .78, -.20), (1.84, 2.26, .42), (1.84, 2.26, -.20), (1.84, 1.10, .72), (1.84, 1.10, -.50), (1.84, 1.94, .72), (1.84, 1.94, -.50), (2.02, .92, .34), (2.02, .92, -.12), (2.02, 2.12, .34), (2.02, 2.12, -.12), (2.02, 1.14, .58), (2.02, 1.14, -.36), (2.02, 1.90, .58), (2.02, 1.90, -.36)]), O, .03, painel=.09)
            for k in range(4): cx(p, (s*1.80, 1.28 + k*.16, .10), (.06, .07, .46), BOB, 0, em=1)
    f = lambda y: .92 + (y-1.05)*(-.0) - (y-1.0)*.26 + .34                                                     # escudo claro inclinado
    b([(x, y, f(y) + dz + (0 if x > .55 else .17*(dz > 0))) for x, y in ((.50, 1.00), (.80, 1.30), (.80, 3.62), (.56, 3.94), (.42, 1.04), (.42, 3.90)) for dz in (0, .14)], ESC, painel=.09)
    b([(.42, 3.26, f(3.26)+.33), (.42, 3.42, f(3.42)+.33), (.42, 3.26, f(3.26)+.1), (.42, 3.42, f(3.42)+.1)], FE, .015); b([(.36, 3.30, f(3.30)+.355), (.36, 3.38, f(3.38)+.355), (.36, 3.34, f(3.34)+.1)], VERM, 0, em=1)
    for s in (1, -1):
        for x, y in ((.46, 1.20), (.68, 1.46), (.68, 3.46), (.50, 3.76)): cil(p, (s*x, y, f(y)+.10), (s*x, y, f(y)+.20 - (.02 if x > .6 else 0)), .045, .04, 6, CZ)
    cil(p, (.2, 2.45, -.5), (.2, 3.10, -.5), .016, .010, 5, F); engorda(p, (0, 0, 0), (1.18, 1, 1.22)); return [p]


def gerador():
    """Gerador do Bastião: tambor oitavado com bobinas laranja. Raio perto de 0,43, como o engrama que ele substitui."""
    p = Peca("Gerador"); R = lambda r, x: [(x, math.cos(math.pi/8 + k*math.pi/4)*r, math.sin(math.pi/8 + k*math.pi/4)*r) for k in range(8)]
    cil(p, (-.26, 0, 0), (.26, 0, 0), .24, .24, 10, F)
    for k in range(7): x = -.18 + k*.06; cil(p, (x-.018, 0, 0), (x+.018, 0, 0), .285, .285, 12, BOB if k % 2 else "#9A4A1E", 1 if k % 2 else 0)
    for s in (1, -1): placa(p, R(.36, s*.22) + R(.36, s*.36) + R(.26, s*.43), O, .012, painel=.03); cx(p, (s*.432, 0, 0), (.02, .30, .07), BOB, 0, em=1)
    for a in (0, 90, 180, 270): q = rot(a, 0, 0); placa(p, [q @ v for v in bloco((0, .34, 0), (.52, .07, .16))], O, .012); placa(p, [q @ v for v in bloco((0, .38, 0), (.30, .02, .05))], BOB, 0, 1)
    for s in (1, -1): cx(p, (s*.16, -.42, 0), (.09, .14, .22), FE, .012)
    return [p]


def lamina_orbital():
    """Projétil da Sombra: meia-lua preta com fio aceso. Voa com a barriga para a frente."""
    p = Peca("Lamina"); n = 10; f = lambda t: (math.sin(t)*.50, math.cos(t)*.34 - .16); g = lambda t: (math.sin(t)*.42, math.cos(t)*.14 - .10)
    ts = [-1.45 + 2.9*k/n for k in range(n+1)]
    for a, b_ in zip(ts, ts[1:]):
        A, B, C_, D_ = f(a), f(b_), g(a), g(b_); mid = lambda u, v, k: (u[0]+(v[0]-u[0])*k, u[1]+(v[1]-u[1])*k); m1, m2 = mid(A, C_, .28), mid(B, D_, .28)
        placa(p, [(q[0], h, q[1]) for q in (m1, m2, C_, D_) for h in (.05, -.05)], "#020204", 0, tom=False); placa(p, [(m1[0], .045, m1[1]), (m2[0], .045, m2[1]), (m1[0], -.045, m1[1]), (m2[0], -.045, m2[1]), (A[0], 0, A[1]), (B[0], 0, B[1])], "#C44DFF", 0, 1)
    return [p]


def torreta():
    antes = RISCO[0]; RISCO[0] = .004      # é pequena: a linha de painel dos inimigos ficaria grossa nela
    p = Peca("Torreta"); b = lambda pts, cor, ch=.010, **k: placa(p, S(pts), cor, ch, **k)
    cx(p, (0, .035, 0), (.26, .07, .22), F, .010); [cx(p, (s*.085, .02, 0), (.05, .05, .28), FE, .006) for s in (1, -1)]; cx(p, (0, .115, 0), (.40, .09, .16), F, .014)
    for s in (1, -1): placa(p, [(s*x, y, z) for x, y, z in ((.19, .08, .07), (.19, .08, -.07), (.25, .08, .07), (.25, .08, -.07), (.215, .34, .045), (.215, .34, -.045), (.27, .34, .045), (.27, .34, -.045))], FE, .010); cil(p, (s*.20, .31, 0), (s*.29, .31, 0), .062, .062, 10, FE); cil(p, (s*.285, .31, 0), (s*.30, .31, 0), .035, .035, 8, F)
    b([(.17, .24, .52), (.18, .36, .50), (.12, .42, .34), (.195, .22, -.10), (.195, .36, -.16), (.13, .48, .02), (.13, .47, -.14), (.17, .18, .30), (.12, .30, -.19)], T, painel=.022)
    b([(.145, .235, .53), (.145, .345, .53), (.145, .235, .3), (.145, .345, .3)], F, .006); zil(p, (.045, .29), .50, .545, .052, .050, 12, FE); zil(p, (.045, .29), .54, .555, .038, .030, 12, CIANO, 1)
    for y in (.315, .275): cx(p, (-.075, y, .533), (.09, .012, .012), CIANO, 0, em=1)
    for s in (1, -1):
        for z in (-.06, -.11): cx(p, (s*.17, .38, z), (.05, .05, .012), F, 0, r=(18, 0, 0))
    zil(p, (0, .19), .20, .74, .030, .028, 8, FE); zil(p, (0, .19), .62, .74, .040, .040, 8, F); RISCO[0] = antes; return [p]


def bomba():
    p = Peca("Bomba"); z = lambda a, c, r0, r1, cor, em=0: zil(p, (0, 0), a, c, r0, r1, 10, cor, em)
    z(-.36, .22, .25, .25, O); z(.22, .32, .252, .252, AMB); z(.32, .62, .25, .15, O); z(.62, .74, .11, .045, VERM, 1); z(.60, .64, .155, .13, F); z(-.80, -.36, .11, .25, E); z(-.94, -.80, .10, .10, F); z(-.40, -.34, .258, .258, F)
    for k in range(4): q = rot(0, 0, 45 + 90*k); placa(p, [q @ V(*v) for v in ((-.016, .10, -.42), (.016, .10, -.42), (-.012, .46, -.72), (.012, .46, -.72), (-.012, .46, -.96), (.012, .46, -.96), (-.016, .08, -.92), (.016, .08, -.92))], O, .006)
    cx(p, (0, .245, -.05), (.05, .05, .20), F, .006); return [p]


def aro(p, c, u, w, r, larg, esp, a0, a1, n, cor, em=1, afina=False):
    """Arco de anel chato, em segmentos."""
    c, u, w = V(*c), V(*u).normalized(), V(*w).normalized(); d = u.cross(w)
    for k in range(n):
        a, b = a0 + (a1-a0)*k/n, a0 + (a1-a0)*(k+1)/n; fa = lambda t: max(.12, math.sin(math.pi*(t-a0)/(a1-a0))) if afina else 1; e = lambda t, s, h: c + (u*math.cos(t) + w*math.sin(t))*(r + s*larg/2*fa(t)) + d*h*esp/2
        placa(p, [e(t, s, h) for t in (a, b) for s in (1, -1) for h in (1, -1)], cor, 0, em, tom=False)


def alma():
    p = Peca("Alma"); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=.36); p._junta(bm, "#020204", 0, tom=False)
    aro(p, (0, 0, 0), (1, .22, 0), (0, .10, 1), .53, .075, .022, 0, 2*math.pi, 14, CIANO); aro(p, (0, 0, 0), (.35, 1, .2), (-.3, -.1, 1), .46, .05, .02, -.6, 1.9, 7, "#D9FBFF", afina=True); return [p]


def engrama():
    """Tudo em cinza claro e branco: a cor da raridade vem do código."""
    p = Peca("Engrama"); ponta = [V(.27, 0, 0), V(-.27, 0, 0), V(0, .34, 0), V(0, -.34, 0), V(0, 0, .27), V(0, 0, -.27)]; placa(p, ponta, "#F4F7F8", .014, 1)
    for sx in (1, -1):
        for sy in (1, -1):
            d = V(sx*.78, sy*.62, 0).normalized(); t = V(-d.y, d.x, 0); c = d*.40; q = [c + t*.17, c - t*.17, c + V(0, 0, .19), c - V(0, 0, .19)]
            placa(p, q + [c + d*.10] + [v*.94 - d*.02 for v in q], CHASSI, .010); cil(p, d*.24, d*.39, .030, .045, 6, "#8A929A"); placa(p, [c + d*.105 + v for v in (t*.05, -t*.05, V(0, 0, .06), V(0, 0, -.06), d*.015)], "#F4F7F8", 0, 1)
    return [p]


def caixa():
    p = Peca("Caixa"); L, A, P = 1.60, 1.04, 1.12
    cx(p, (0, A*.36, 0), (L*.95, A*.68, P*.93), T, .025, .05); cx(p, (0, A*.72, 0), (L*.96, .07, P*.94), F, .006); cx(p, (0, A*.865, 0), (L*.95, A*.23, P*.93), T, .025, .05, topo=(.97, .93))
    for s in (1, -1): placa(p, bloco((0, A*.36, s*P*.472), (L*.40, A*.70, .05)), T, .010); cx(p, (0, A*.72, s*P*.485), (L*.27, .11, .07), F, .014); cx(p, (0, A*.72, s*P*.52), (L*.19, .035, .03), CIANO, 0, em=1)
    cx(p, (0, A*.985, 0), (L*.40, .04, P*.88), T, .010)
    for sx in (1, -1):
        for sz in (1, -1):
            for y in (.10, A-.10): cx(p, (sx*(L/2-.09), y, sz*(P/2-.09)), (.24, .22, .24), F, .040)
            cx(p, (sx*.40, A*.70, sz*P*.49), (.11, .30, .07), FE, .012); cx(p, (sx*.40, A*.80, sz*P*.51), (.08, .09, .05), CZ, .008)
        cx(p, (sx*L*.478, A*.45, 0), (.03, .26, .40), FE, .008); cx(p, (sx*L*.50, A*.42, 0), (.05, .05, .26), FC, .010)
        for k in range(3): cx(p, (sx*L*.478, A*(.14 + k*.055), -.24), (.02, .025, .18), F, 0)
    return [p]


def powerup(lend=False):
    """Cápsula de 1,5 m. Janelas em branco aceso: a cor vem do material de cada raridade."""
    p = Peca("Powerup_Lendario" if lend else "Powerup"); c = V(0, 0, 0); casca = PRETO if lend else T
    y = lambda a, b, r0, r1, n, cor, em=0: cil(p, (0, a, 0), (0, b, 0), r0, r1, n, cor, em)
    y(-.50, .50, .27, .27, 16, "#FFFFFF", 1)
    for k in range(8): a = k*math.pi/4 + math.pi/8; q = rot(0, math.degrees(a), 0); placa(p, [q @ v for v in bloco((0, 0, .285), (.105, 1.0, .07))], casca, .010)
    for s in (1, -1):
        placa(p, [(math.cos(k*math.pi/4+math.pi/8)*r, s*h, math.sin(k*math.pi/4+math.pi/8)*r) for k in range(8) for r, h in ((.335, .40), (.335, .47), (.30, .38))], casca, .010)
        y(s*.46, s*.52, .33, .37, 8, F) if s > 0 else y(-.52, -.46, .37, .33, 8, F); placa(p, [(math.cos(k*math.pi/4+math.pi/8)*r, s*h, math.sin(k*math.pi/4+math.pi/8)*r) for k in range(8) for r, h in ((.385, .53), (.385, .64), (.30, .75))], casca, .014)
        for k in range(8): a = k*45; q = rot(0, a, 0); placa(p, [q @ v for v in bloco((0, s*.585, .375), (.10, .17, .06))], F if k % 2 else CZ, .008)
    return [p]


def missil():
    """Míssil do mecha: titânio com faixa âmbar e ponta ciano. 1 m de comprimento, aponta para +Z."""
    p = Peca("Missil"); z = lambda a, c, r0, r1, cor, em=0: zil(p, (0, 0), a, c, r0, r1, 10, cor, em)
    z(-.34, .20, .085, .085, T); z(.20, .24, .087, .087, AMB); z(.24, .38, .085, .070, T); z(.38, .50, .070, .018, F); z(.34, .37, .078, .076, CIANO, 1); z(-.42, -.34, .072, .085, F); z(-.50, -.42, .078, .055, FE); z(-.12, -.08, .088, .088, F)
    for k in range(4):
        q = rot(0, 0, 45 + 90*k); placa(p, [q @ V(*v) for v in ((-.007, .07, -.20), (.007, .07, -.20), (-.005, .21, -.36), (.005, .21, -.36), (-.005, .21, -.47), (.005, .21, -.47), (-.007, .07, -.42), (.007, .07, -.42))], F, .003); placa(p, [q @ V(*v) for v in ((-.005, .07, .14), (.005, .07, .14), (-.004, .14, .04), (.004, .14, .04), (-.004, .14, .0), (.004, .14, .0), (-.005, .07, .0), (.005, .07, .0))], T, 0)
    return [p]


def destroco(k):
    """Pedaço de blindagem solto na explosão. Cabe em 1 m; o jogo encolhe e gira."""
    def f():
        p = Peca("Destroco_%d" % k)
        C = [(-.5, -.35), (-.15, -.5), (.42, -.28), (.5, .1), (.1, .5), (-.38, .3)] if k == 1 else [(-.5, -.12), (.2, -.2), (.5, -.05), (.32, .16), (-.42, .14)] if k == 2 else [(-.4, -.4), (.38, -.46), (.12, .06), (-.08, .5), (-.44, .18)]
        n = len(C); cx = sum(c[0] for c in C)/n; cz = sum(c[1] for c in C)/n; h = (.30, .42, .36)[k-1]
        alto = [V(cx+(x-cx)*.8, h + x*.35, cz+(z-cz)*.8) for x, z in C]; meio = [V(x, x*.35, z) for x, z in C]; baixo = [V(cx+(x-cx)*.86, -h*.6 + x*.35, cz+(z-cz)*.86) for x, z in C]
        i0 = len(p.v); p.v += alto + meio + baixo
        p.f.append((tuple(i0+i for i in reversed(range(n))), srgb(O), 0)); p.f.append((tuple(i0+2*n+i for i in range(n)), srgb(FE), 0))
        for i in range(n):
            j = (i+1) % n; p.f.append(((i0+i, i0+j, i0+n+j, i0+n+i), srgb(E) if i % 2 else srgb(O), 0)); p.f.append(((i0+n+i, i0+n+j, i0+2*n+j, i0+2*n+i), srgb(F), 0))
        return [p]
    return f


RX, OURO = "#C44DFF", "#FFE066"


def halo():
    """Fase 2 da Sombra: oito orbes pretos ligados por um fio de luz. Medidas do esqueleto do mecha, centro na origem."""
    p = Peca("Sombra_Halo"); R = 1.0
    for k in range(8):
        a = math.pi/8 + k*math.pi/4; c = V(math.cos(a)*R, math.sin(a)*R, 0); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=.115); [setattr(v, "co", v.co + c) for v in bm.verts]; p._junta(bm, "#020204", 0, tom=False)
        aro(p, c, (1, 0, 0), (0, 1, 0), .140, .022, .012, 0, 2*math.pi, 16, RX); aro(p, (0, 0, 0), (1, 0, 0), (0, 1, 0), R, .010, .010, a + .16, a + math.pi/4 - .16, 5, "#E7C2FF")
    return [p]


def aneis():
    """Fase 3 da Sombra: três anéis quebrados em volta de um centro aceso."""
    import random
    p = Peca("Sombra_Aneis"); rnd = random.Random(7)
    for r, n, larg in ((.55, 9, .16), (.95, 12, .18), (1.40, 15, .22)):
        for k in range(n):
            if rnd.random() < .12: continue
            a0 = 2*math.pi*k/n + rnd.uniform(.02, .07); a1 = 2*math.pi*(k+1)/n - rnd.uniform(.02, .09); d = rnd.uniform(-.03, .03); z = rnd.uniform(-.05, .05); q = lambda a, rr, h: V(math.cos(a)*rr, math.sin(a)*rr, z + h); m = (a0+a1)/2
            placa(p, [q(a, rr, h) for a in (a0, m, a1) for rr in (r + d - larg/2, r + d + larg/2) for h in (.05, -.05)], "#020204", 0, tom=False)
            for a in (a0, a1): placa(p, [q(a + (.004 if a == a1 else -.004)*s, rr, h) for s in (1, 0) for rr in (r + d - larg*.47, r + d + larg*.47) for h in (.045, -.045)], OURO if a == a0 else RX, 0, 1)
            aro(p, (0, 0, z), (1, 0, 0), (0, 1, 0), r + d - larg/2, .012, .09, a0, a1, 3, RX)
    for k in range(14): a = rnd.uniform(0, 6.28); r = rnd.uniform(.7, 1.6); placa(p, bloco((math.cos(a)*r, math.sin(a)*r, rnd.uniform(-.12, .12)), (.05, .07, .04), r=(rnd.uniform(0, 90),)*3), "#020204", 0, tom=False)
    aro(p, (0, 0, 0), (1, 0, 0), (0, 1, 0), .36, .05, .02, 0, 2*math.pi, 20, OURO); return [p]


TUDO = dict(Drone_T12=drone_t12, Atirador=atirador, Pesado=pesado, Rastejador=rastejador, Artilharia=artilharia, Bateria=lambda: artilharia(True), Blindado=blindado, Bastiao=lambda: blindado(True), Gerador=gerador, Lamina=lamina_orbital, Torreta=torreta, Bomba=bomba, Alma=alma, Engrama=engrama, Caixa=caixa, Powerup=powerup, Powerup_Lendario=lambda: powerup(True), Sombra_Halo=halo, Missil=missil, Destroco_1=destroco(1), Destroco_2=destroco(2), Destroco_3=destroco(3), Sombra_Aneis=aneis)
TAM = dict(Drone_T12=2.9, Atirador=3.1, Pesado=4.2, Rastejador=2.1, Artilharia=4.9, Bateria=4.9, Blindado=4.9, Bastiao=5.0, Torreta=1.05, Caixa=2.1, Bomba=1.9, Powerup=1.7, Powerup_Lendario=1.7, Sombra_Halo=2.5, Sombra_Aneis=3.4)
if __name__ == "__main__":
    from ver_corpo import folha
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []; so = args[2:] if args and args[0] == "ver" else args
    for n, f in TUDO.items():
        if so and n not in so: continue
        zera(); ps = f(); v = [q for p in ps for q in p.v]; m = [[min(q[i] for q in v), max(q[i] for q in v)] for i in range(3)]; print("%-18s tris %5d x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]" % ((n, sum(p.tris for p in ps)) + tuple(a for q in m for a in q)))
        if args and args[0] == "ver": folha([ps], "%s/ini_%s.png" % (args[1], n), vistas=((0, .05, 1), (.75, .45, 1), (1, .05, 0), (-.7, .4, -1)), esc=TAM.get(n, 1.3), larg=420, alt=420, meio=sum(m[1])/2)
        else: salvar_modelo(n, ps, "Horda") if False else (construir(ps), exportar(n))
