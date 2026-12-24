# Lote 3: Rastejador, Artilharia, Blindado (chão, origem nos pés).
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from alma_lib import *


def chao(p):
    lo = min(v.y for v in p.v); zs = [v.z for v in p.v]; d = V(0, lo, (min(zs)+max(zs))/2)
    p.v = [v - d for v in p.v]; return [p]


def rastejador():
    # besouro baixo: casca do tanque achatada, olho da frente, seis pernas curtas
    p = Peca("Rastejador")
    usar(p, TANQUE, 7, (0, .50, -.06), (.92, .46, 1.35), cor=OLIVA, mapa={"Tank_Main2": (OLIVA_ES, 0)}, molda=lambda x, y, z: (x*(1-.16*z), y, z))
    usar(p, TANQUE, 14, (0, .32, .06), (.62, .26, 1.25), (0, 0, 180), GRAFITE)
    usar(p, RICHIE, 12, (0, .44, .68), (.40, .40, .20), cor=OLIVA_ES, mapa=OLHO_R)
    for e in (False, True):
        usar(p, ROBERT, 43, (.24, .22, .82), (.10, .13, .42), (8, -10, 0), GRAFITE, al="z", esp=e)   # mandíbulas
        usar(p, ROSS, 73, (.26, .74, -.42), (.09, .26, .52), (0, 0, -16), OLIVA_ES, esp=e)
        for z, g in ((.42, -32), (-.06, 0), (-.54, 32)):
            q = rot(0, g, 0); c = V(.36, .42, z)
            usar(p, ROSS, 59, tuple(c + q @ V(.17, .06, 0)), (.17, .46, .20), (0, g, 62), OLIVA_CL if g == 0 else OLIVA, esp=e)   # coxa
            usar(p, ROBERT, 43, tuple(c + q @ V(.42, -.18, 0)), (.13, .52, .13), (0, g, 14), GRAFITE, al="y", esp=e)              # garra
    return chao(p)


def esteiras(p, L, A, C, x, larg, n_rodas=3):
    """Esteiras do tanque: o contorno dos 52 elos vira um casco só; as rodas ficam, simplificadas."""
    il = PP.carregar(TANQUE)
    elos = [s for s in il if s.tris == 12 and s.c.x > .7 and s.c.y < .75]
    pts = [v for s in elos for v in s.v]
    lo = V(*[min(v[i] for v in pts) for i in range(3)]); hi = V(*[max(v[i] for v in pts) for i in range(3)])
    for s in (1, -1):
        p.casco([(s*(x + ((v.x-lo.x)/(hi.x-lo.x) - .5)*larg), (v.y-lo.y)/(hi.y-lo.y)*A, ((v.z-lo.z)/(hi.z-lo.z) - .5)*C) for v in pts], GRAFITE)
    for e in (False, True):
        for k in range(n_rodas):
            z = (k - (n_rodas-1)/2) * C*.29
            usar(p, TANQUE, 17, (x + larg*.5, A*.46, z), (A*.64, .10, A*.64), (0, 0, 90), GRAF_CL, dec=.8, esp=e)   # calota: a escotilha do tanque


def artilharia():
    # morteiro enorme apontado para cima, plataforma baixa com sapatas
    p = Peca("Artilharia")
    esteiras(p, 0, .95, 3.1, 1.12, .62)
    usar(p, TANQUE, 7, (0, .95, -.05), (1.75, .85, 3.2), cor=OLIVA, mapa={"Tank_Main2": (OLIVA_ES, 0)})
    dois(p, TANQUE, 9, (1.12, 1.08, 0), t=(.70, .50, 3.0), cor=OLIVA_ES)
    usar(p, TANQUE, 15, (0, 1.42, -.50), (1.5, .22, 1.5), cor=OLIVA_ES)
    q = rot(-52, 0, 0); c = V(0, 1.75, -.55)
    usar(p, TANQUE, 6, tuple(c + q @ V(0, 0, 1.15)), (.88, .88, 2.75), (-52, 0, 0), OLIVA_CL, mapa={"Tank_Main": (GRAF_CL, 0)})   # tubo
    usar(p, TANQUE, 14, tuple(c + q @ V(0, 0, -.35)), (.95, .85, 1.2), (-52, 0, 0), OLIVA)                                       # culatra
    for e in (False, True):
        usar(p, RICHIE, 9, (.66, 1.95, -.45), (.24, 1.15, .85), (-20, 0, 0), OLIVA, mapa={"Material.001": (GRAFITE, 0)}, dec=.65, esp=e)   # munhão
        usar(p, ROSS, 63, (1.22, .22, 1.72), (.62, .44, .62), cor=OLIVA_ES, esp=e)                                               # sapata da frente
    fenda(p, (0, 1.04, 1.47), (.95, .20), (-10, 0, 0))
    return chao(p)


def simetrico(p, q):
    """Copia para p a metade x < 0 da peça q e o espelho dela (a simplificação deixa os lados diferentes)."""
    for lado in (1, -1):
        for f in q.f:
            vs, novo = [q.v[i] for i in f[0]], []
            for a, b in zip(vs, vs[1:] + vs[:1]):          # corta o polígono no plano x = 0
                if a.x <= 0: novo.append(a.copy())
                if (a.x < 0 < b.x) or (b.x < 0 < a.x): novo.append(a.lerp(b, a.x / (a.x - b.x)))
            if len(novo) < 3 or all(abs(v.x) < 1e-6 for v in novo): continue
            if lado < 0: novo = [V(-v.x, v.y, v.z) for v in reversed(novo)]
            base = len(p.v); p.v += novo
            p.f.append(([base + i for i in range(len(novo))], *f[1:]))


def blindado():
    # escudo claro inteiriço na frente (o visor do próprio escudo vira o olho), motor exposto atrás
    p = Peca("Blindado")
    esteiras(p, 0, 1.05, 3.0, 1.25, .75)
    usar(p, TANQUE, 7, (0, 1.20, -.30), (2.0, 1.35, 3.1), cor=OLIVA, mapa={"Tank_Main2": (OLIVA_ES, 0)})
    dois(p, TANQUE, 9, (1.25, 1.22, -.05), t=(.85, .55, 2.9), cor=OLIVA_ES)
    dois(p, RICHIE, 13, (-1.28, 1.95, -.35), t=(.95, 1.25, 1.75), cor=OLIVA, mapa={"Material.001": (OLIVA_ES, 0)})
    # motor traseiro: os canos duplos do Richie
    usar(p, RICHIE, 0, (0, 1.95, -1.55), (1.45, .75, .95), (25, 0, 0), GRAFITE, dec=.6)
    usar(p, TANQUE, 14, (0, 2.10, .45), (1.55, 1.00, 2.3), cor=OLIVA_CL)                # cabine atrás do escudo
    # escudo: placa do escudo policial em pé, larga; o rasgo de visão do próprio escudo mostra o olho
    q = Peca("meio_escudo")
    usar(q, ESCUDO_P, 0, (0, 1.60, 1.95), (3.9, .60, 2.9), (90, 0, 0), ESCUDO, dec=.62)
    simetrico(p, q)
    usar(p, RICHIE, 15, (0, 2.60, 1.60), (1.95, .50, .62), cor=PRETO)
    usar(p, TORRE, 5, (0, 2.60, 1.92), (1.66, .30, .08), cor=OLHO, em=1, antes=(0, 0, 90))
    for e in (False, True):
        usar(p, TANQUE, 18, (.95, 1.45, 1.35), (.36, .36, 1.00), cor=GRAFITE, esp=e)      # braço que segura o escudo
        p.decalque([((1 if not e else -1)*x, y, 0) for x, y in ((1.15, .55), (1.45, .55), (1.75, .95), (1.45, .95))], (0, 0, -1), AVISO)
    p.v = [v * 1.05 for v in p.v]
    return chao(p)


for f in (rastejador, artilharia, blindado):
    limpar(); PP._cache.clear(); ps = f(); construir(ps); print(ps[0].nome, "tris", ps[0].tris); exportar(ps[0].nome)
