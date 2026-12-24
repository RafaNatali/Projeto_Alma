# Lote 1: Drone_T12, Atirador, Pesado (voam, origem no centro do volume).
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from alma_lib import *


def centrar(p):
    lo = [min(v[i] for v in p.v) for i in range(3)]; hi = [max(v[i] for v in p.v) for i in range(3)]
    d = Vector([(a+b)/2 for a, b in zip(lo, hi)]); p.v = [v - d for v in p.v]
    return [p]


def drone():
    p = Peca("Drone_T12")
    # nariz mais estreito e barriga que sobe para a frente, como no conceito 05
    nariz = lambda x, y, z: (x*(1 - .34*max(0, z+.15)), y + (.16*max(0, z) if y < 0 else 0), z)
    usar(p, TANQUE, 14, (0, .04, 0), (1.10, .74, 1.75), cor=OLIVA, molda=nariz)          # cunha da fuselagem
    usar(p, TANQUE, 14, (0, -.27, .05), (.84, .36, 1.45), (0, 0, 180), OLIVA_ES, molda=lambda x, y, z: (x*(1-.3*max(0, z)), y-.10*max(0, z), z))
    usar(p, TANQUE, 15, (0, .40, -.38), (.66, .10, .74), cor=OLIVA_CL)
    fenda(p, (0, -.08, .90), (.52, .15))
    for e in (False, True):
        usar(p, RICHIE, 15, (.60, .04, -.10), (.34, .24, .30), cor=GRAFITE, esp=e)       # braço da turbina
        turbina(p, (.90, .06, -.10), .60, .34, (0, 0, -10), e)
        usar(p, ROBERT, 43, (.27, -.58, .40), (.13, .22, .80), (8, 0, 0), GRAFITE, al="z", esp=e)    # garras: ataca por contato
        usar(p, ROSS, 68, (.32, .74, -.74), (.09, .80, .09), (-28, 0, -8), GRAFITE, dec=.6, esp=e)   # antenas
        usar(p, ROSS, 73, (.50, .26, -.88), (.10, .34, .52), (0, 0, -24), OLIVA_ES, esp=e)            # aletas
    for s in (1, -1):
        for k in range(3):
            z = .14 + k*.17
            p.decalque([(s*.24, 0, z), (s*.38, 0, z-.08), (s*.38, 0, z), (s*.24, 0, z+.08)], (0, -1, 0), AVISO)
    return centrar(p)


def atirador():
    p = Peca("Atirador")
    usar(p, RICHIE, 8, (0, .10, -.35), (.78, .86, .95), cor=OLIVA)                     # corpo estreito
    usar(p, RICHIE, 12, (0, .20, .16), (.62, .62, .26), cor=OLIVA_ES, mapa=OLHO_R)     # luneta: o olho
    usar(p, TANQUE, 6, (0, -.40, .55), (.36, .36, 1.95), cor=GRAF_CL, mapa={"Tank_Main": (GRAFITE, 0)})  # canhão
    usar(p, TANQUE, 14, (0, -.36, -.45), (.46, .40, .85), (180, 0, 0), GRAFITE)       # culatra
    dois(p, RICHIE, 9, (.72, .95, -.62), t=(.34, 1.45, .80), r=(-14, 0, -34), cor=OLIVA, mapa={"Material.001": (GRAFITE, 0)})   # lâminas em V
    usar(p, RICHIE, 9, (0, -.98, -.62), (.20, 1.0, .62), (194, 0, 0), OLIVA_ES)        # quilha
    dois(p, RICHIE, 15, (.46, .06, -.42), t=(.24, .40, .50), cor=GRAFITE)
    usar(p, RICHIE, 0, (0, .16, -1.02), (.72, .34, .42), cor=GRAFITE, dec=.55)
    return centrar(p)


def pesado():
    p = Peca("Pesado")
    usar(p, TANQUE, 7, (0, .0, -.05), (2.5, 1.75, 2.9), cor=OLIVA, mapa={"Tank_Main2": (OLIVA_ES, 0)})   # casco largo
    usar(p, TANQUE, 15, (0, .88, -.25), (1.9, .32, 1.7), cor=OLIVA_CL)
    usar(p, TANQUE, 14, (0, -.62, .72), (1.9, .95, 1.5), (0, 0, 180), OLIVA_ES)        # queixo de aríete
    fenda(p, (0, .22, 1.33), (1.25, .24), (-14, 0, 0))
    for e in (False, True):
        usar(p, RICHIE, 14, (1.30, .56, -.10), (.95, 1.25, 1.85), cor=OLIVA_CL, mapa={"Material.001": (OLIVA_ES, 0)}, esp=e)  # ombros
        for z in (.72, -.92):
            usar(p, RICHIE, 15, (1.36, -.22, z), (.60, .42, .46), cor=GRAFITE, esp=e)     # suporte
            usar(p, TANQUE, 6, (1.66, -.42, z), (.66, .66, 1.35), (90, 0, 0), GRAFITE, mapa={"Tank_Main2": (GRAF_CL, 0)}, dec=.62, esp=e)  # propulsores
    usar(p, RICHIE, 0, (0, .98, -1.0), (1.15, .42, .80), (55, 0, 0), GRAFITE, dec=.6)   # escapes
    for k in (-1.5, -.5, .5, 1.5):
        x = k*.34
        p.decalque([(x-.13, -.42, 0), (x+.03, -.42, 0), (x+.13, -.62, 0), (x-.03, -.62, 0)], (0, 0, -1), AVISO)
    return centrar(p)


for f in (drone, atirador, pesado):
    limpar(); PP._cache.clear(); ps = f(); construir(ps); print(ps[0].nome, "tris", ps[0].tris); exportar(ps[0].nome)
