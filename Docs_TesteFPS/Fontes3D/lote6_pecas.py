# Lote 6: as 12 peças do mecha. Tudo é montado nas coordenadas do mecha em repouso (Unity, metros do FBX)
# e, no fim, cada malha vai para o eixo do osso dela. L = esquerda do robô = x negativo.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mecha_lib import *

RP = {"Material.001": (CHASSI, 0), "Material.002": (TITANIO, 0), "Material.003": (CHASSI, 0)}
FRENTE = (0, 0, 0)


def par(nome):
    return Peca(nome + "_L"), Peca(nome + "_R")


def nos_dois(ps, arq, n, c, t, r=(0, 0, 0), cor=TITANIO, **k):
    """Mesma peça na malha _L e, espelhada, na _R."""
    usar(ps[0], arq, n, c, t, r, cor, **k); usar(ps[1], arq, n, c, t, r, cor, esp=True, **k)


def luz2(ps, c, t, r=(0, 0, 0), **k):
    luz(ps[0], c, t, r, **k); luz(ps[1], c, t, r, esp=True, **k)


# ---------------------------------------------------------------- Sensores (Head)
def cabeca(p, casca, queixo):
    usar(p, ROSS, 76, (0, 1.645, -.005), (.12, .12, .12), cor=CHASSI)                  # encaixe no pescoço
    usar(p, ROSS, 42, (0, 1.760, -.005), (.215, .235, .245), cor=casca)
    for e in (False, True): usar(p, ROSS, 75, (-.062, 1.685, .070), (.095, .135, .125), cor=queixo, esp=e)


def viseira(p, cor, em):
    usar(p, TORRE, 5, (0, 1.752, .108), (.180, .062, .05), cor=PRETO, antes=(0, 0, 90))
    for e in (False, True): usar(p, TORRE, 5, (-.043, 1.755, .130), (.078, .026, .03), (0, -14, -8), cor, antes=(0, 0, 90), em=em, esp=e, dec=.7)


def sensores_comum():
    p = Peca("Head"); cabeca(p, TITANIO, CHASSI); viseira(p, "#5E8C96", 0)
    for e in (False, True):
        usar(p, TANQUE, 17, (-.122, 1.755, -.01), (.085, .035, .085), (0, 0, 90), CHASSI, esp=e)
        usar(p, TANQUE, 18, (-.130, 1.795, -.03), (.022, .13, .05), (-10, 0, 0), TITANIO, esp=e)     # orelhas curtas
    usar(p, TANQUE, 14, (0, 1.878, -.01), (.085, .035, .19), cor=CINZA)
    return [p]


def sensores_raro():
    p = Peca("Head"); cabeca(p, TITANIO, TITANIO); viseira(p, CIANO, 1)
    for e in (False, True):
        usar(p, RICHIE, 13, (-.130, 1.765, -.015), (.055, .115, .15), cor=CHASSI, mapa={"Material.001": (TITANIO, 0)}, esp=e)
        usar(p, RICHIE, 9, (-.152, 1.945, -.075), (.024, .34, .075), (-14, 0, 9), TITANIO, mapa={"Material.001": (CHASSI, 0)}, esp=e)   # duas lâminas altas, como a coruja do conceito
        luz(p, (-.156, 1.77, .0), (.016, .07, .012), (0, -90, 0), esp=e)
    usar(p, NAVE, 3, (0, 1.885, .0), (.075, .06, .23), cor=CHASSI); luz(p, (0, 1.868, .098), (.03, .035, .03), (-25, 0, 0))
    return [p]


def sensores_lendario():
    p = Peca("Head"); i = len(p.f); cabeca(p, BORDA, NEFERIUM); placas(p, i, NEFERIUM, esc=.80, h=.004, amin=6e-4)
    viseira(p, BORDA, 1)
    usar(p, TUBO_K, 0, (0, 1.80, -.135), (.44, .022, .44), (90, 0, 0), BORDA, em=1, dec=.7,       # auréola: o Olho de Auditoria
         molda=lambda x, y, z: (x*(1.55 if math.hypot(x, z) < .17 else 1), y, z*(1.55 if math.hypot(x, z) < .17 else 1)))
    usar(p, TANQUE, 18, (0, 1.80, -.115), (.06, .06, .06), cor=PRETO)
    for a in (-48, 0, 48):                                                                        # três marcas presas na auréola
        r = math.radians(a); usar(p, RICHIE, 9, (math.sin(r)*.245, 1.80 + math.cos(r)*.245, -.135), (.022, .15, .055), (0, 0, -a), NEFERIUM, mapa={"Material.001": (BORDA, 0)})
    for e in (False, True): usar(p, RICHIE, 13, (-.122, 1.755, -.01), (.045, .11, .13), cor=NEFERIUM, mapa={"Material.001": (BORDA, 0)}, esp=e)
    return [p]


# ---------------------------------------------------------------- Núcleo (Chest, Shoulder_L, Shoulder_R)
def tronco(p, casca, junta, larg=1.0, d=1.0):
    usar(p, ROSS, 21, (0, 1.425, -.015), (.33*larg, .35, .31), cor=junta, dec=d)
    for e in (False, True): usar(p, ROSS, 28, (-.048*larg, 1.395, .115 - (.004 if e else 0)), (.285*larg, .275, .165), cor=casca, esp=e)
    usar(p, ROSS, 32, (0, 1.275, 0), (.25, .13, .22), cor=GRAFITE, dec=d); usar(p, ROSS, 76, (0, 1.545, -.01), (.16, .10, .15), cor=junta)
    usar(p, TANQUE, 14, (0, 1.44, -.155), (.24, .24, .09), (0, 180, 0), junta)


def ombros(ps, casca):
    nos_dois(ps, ROSS, 10, (-.235, 1.435, 0), (.24, .17, .16), cor=CHASSI, dec=.3)
    nos_dois(ps, ROSS, 20, (-.290, 1.475, 0), (.235, .205, .265), cor=casca)


def nucleo_comum():
    p = Peca("Chest"); s = par("Shoulder"); tronco(p, TITANIO, CHASSI); ombros(s, TITANIO)
    usar(p, TANQUE, 15, (0, 1.42, .172), (.10, .05, .09), (90, 0, 0), CINZA)
    nos_dois(s, TANQUE, 15, (-.405, 1.455, 0), (.13, .018, .17), (0, 0, 80), CINZA)
    return [p, *s]


def nucleo_raro():
    p = Peca("Chest"); s = par("Shoulder"); tronco(p, TITANIO, CHASSI, 1.06, .8); ombros(s, CHASSI)
    for e in (False, True):
        usar(p, NAVE, 5, (-.100, 1.475, .125), (.115, .085, .17), (12, 0, 0), CHASSI, esp=e)                   # entradas de ar no peito
        usar(p, RICHIE, 9, (-.085, 1.60, -.075), (.022, .15, .15), (-12, 0, 22), TITANIO, dec=.6, mapa={"Material.001": (CHASSI, 0)}, esp=e)   # gola
    luz(p, (0, 1.440, .182), (.036, .15, .03))                                                            # um só risco no centro
    nos_dois(s, RICHIE, 13, (-.335, 1.490, 0), (.185, .235, .32), (0, 0, 10), cor=TITANIO, mapa={"Material.001": (CHASSI, 0)})       # ombreira grande
    luz2(s, (-.422, 1.515, .0), (.022, .17, .014), euler((0, 1, 0), (0, 0, -1), (-1, 0, 0)))
    nos_dois(s, TANQUE, 14, (-.345, 1.612, 0), (.13, .035, .27), (0, 0, 12), cor=TITANIO)
    return [p, *s]


def nucleo_lendario():
    p = Peca("Chest"); s = par("Shoulder"); tronco(p, NEFERIUM, NEFERIUM, 1.02, .7)
    for e in (False, True):                                                            # riscos claros que convergem no núcleo
        usar(p, TORRE, 5, (-.098, 1.480, .150), (.017, .125, .05), (0, 0, 52), BORDA, em=1, esp=e, dec=.25)
        usar(p, TORRE, 5, (-.085, 1.335, .155), (.014, .105, .05), (14, 0, -48), BORDA, em=1, esp=e, dec=.25)
    usar(p, TANQUE, 17, (0, 1.415, .175), (.150, .05, .150), (90, 0, 0), PRETO)
    i = len(p.f); usar(p, GEMA, 0, (0, 1.415, .205), (.115, .135, .085), (0, 22.5, 0), BORDA, em=1); placas(p, i, NEFERIUM, esc=.76, h=.005, amin=1e-4)   # núcleo de Neferium
    for q, e in ((s[0], False), (s[1], True)):
        usar(q, ROSS, 10, (-.235, 1.435, 0), (.24, .17, .16), cor=CHASSI, dec=.25, esp=e)
        i = len(q.f); usar(q, ROSS, 20, (-.290, 1.475, 0), (.225, .20, .255), cor=BORDA, esp=e); placas(q, i, NEFERIUM, esc=.88, h=.004, amin=7e-3)
        usar(q, TANQUE, 15, (-.398, 1.455, 0), (.15, .03, .20), (0, 0, 80), NEFERIUM, esp=e)                       # fecha a ponta do ombro
        for k in range(2):                                                                                        # duas lâminas em leque por cima do ombro
            usar(q, RICHIE, 9, (-.315 - k*.07, 1.610 - k*.065, -.01), (.020, .20 + k*.05, .17), (0, 0, 26 + k*28), NEFERIUM, dec=.6, mapa={"Material.001": (BORDA, 0)}, esp=e)
    return [p, *s]


# ---------------------------------------------------------------- Asas (Wing e WingFin1..4)
def asas(alcance, larg, casca, junta, linha=None, em=0, quais=(1, 2, 3, 4), curva=0, folga=0.0):
    r = []
    for l, e in (("_L", False), ("_R", True)):
        w = Peca("Wing" + l); r.append(w); a = ponto("Wing_L"); d = eixo("Wing_L")
        leque = eixo("WingFin1_L").cross(eixo("WingFin4_L")).normalized()        # normal do leque
        leque = (leque - d*leque.dot(d)).normalized(); m = euler(leque, d, leque.cross(d))
        c = a + d*.075
        usar(w, TANQUE, 17, a + d*.02, (.075, .10, .075), m, GRAFITE, dec=.6, esp=e)          # junta com o peito
        usar(w, NAVE, 5, c, (.085, .185, .125), m, junta, antes=(-90, 0, 0), esp=e)        # caixa da asa
        usar(w, TANQUE, 15, c + leque*.045*(1 if leque.z < 0 else -1), (.018, .14, .095), m, casca, antes=(0, 0, 90), esp=e)
        for n in quais:
            o = "WingFin%d" % n; q = Peca(o + l); r.append(q)
            o += "_L"; h = ponto(o); y = eixo(o); nz = (leque - y*leque.dot(y)).normalized(); L = alcance[n-1]; g = larg[n-1]
            m2 = euler(nz, y, nz.cross(y)); c2 = h + y*(L/2 - .02 + folga)
            f = (lambda X, Y, Z, L=L: (X, Y, Z*(1 - .35*max(0, Y/L + .1)) + curva*(Y/L + .5)**2))
            usar(q, RICHIE, 9, c2, (.026, L, g), m2, casca, mapa={"Material.001": (junta if linha is None else linha, em)}, esp=e, molda=f)
    return r


def asas_comum():
    return asas((.25, .24, .22, .18), (.085, .075, .07, .06), TITANIO, CHASSI)


def asas_raro():
    r = asas((.44, .40, .33, .26), (.125, .11, .095, .08), TITANIO, CHASSI)
    leque = eixo("WingFin1_L").cross(eixo("WingFin4_L")).normalized(); s = 1 if leque.z < 0 else -1
    for p in r:
        if p.nome[:4] != "Wing" or p.nome[4:7] != "Fin": continue
        o = p.nome[:-1] + "L"; y = eixo(o); nz = (leque - y*leque.dot(y)).normalized()
        for lado in (1, -1):                                                               # filete aceso dos dois lados da lâmina
            z = nz*lado; usar(p, TORRE, 5, ponto(o) + y*{"1": .22, "2": .20, "3": .155, "4": .12}[o[7]] + z*.013, (.016, {"1": .22, "2": .20, "3": .15, "4": .12}[o[7]], .012), euler(y.cross(z), y, z), CIANO, em=1, dec=.3, esp=p.nome.endswith("R"))
    return r


def asas_lendario():
    return asas((.56, .50, .42, .34), (.115, .10, .09, .08), NEFERIUM, NEFERIUM, BORDA, 1, curva=-.05, folga=.035)


# ---------------------------------------------------------------- Pernas (LowerLeg_L, LowerLeg_R)
def canela(ps, casca, junta, t=(.165, .43, .185), d=1.0):
    nos_dois(ps, ROSS, 12, (-.157, .575, -.002), (.135, .16, .15), cor=GRAFITE, dec=.6)                 # joelho
    nos_dois(ps, ROSS, 51, (-.160, .385, -.045), (.115, .40, .11), cor=junta, dec=d)
    nos_dois(ps, ROSS, 26, (-.160, .375, .015), t, cor=casca, dec=d)
    nos_dois(ps, ROSS, 11, (-.160, .185, -.005), (.10, .10, .11), cor=GRAFITE, dec=.5)                  # tornozelo
    nos_dois(ps, ROSS, 61, (-.160, .43, -.055), (.13, .30, .11), cor=junta, dec=d)


def pernas_comum():
    s = par("LowerLeg"); canela(s, TITANIO, CHASSI)
    nos_dois(s, TANQUE, 14, (-.158, .580, .075), (.115, .045, .15), (-90, 180, 0), TITANIO)
    return list(s)


def pernas_raro():
    s = par("LowerLeg"); canela(s, TITANIO, CHASSI, (.19, .45, .20))
    nos_dois(s, TANQUE, 14, (-.158, .590, .085), (.135, .055, .20), (-90, 180, 0), TITANIO)
    nos_dois(s, RICHIE, 13, (-.262, .43, -.02), (.075, .27, .17), cor=TITANIO, mapa={"Material.001": (CHASSI, 0)})        # propulsor lateral
    luz2(s, (-.300, .43, -.02), (.024, .13, .012), (0, -90, 0)); luz2(s, (-.160, .43, .108), (.028, .12, .03), (6, 0, 0))
    nos_dois(s, RICHIE, 9, (-.160, .50, -.145), (.026, .34, .11), (18, 0, 0), TITANIO, mapa={"Material.001": (CHASSI, 0)})  # estabilizador
    return list(s)


def pernas_lendario():
    s = par("LowerLeg")
    canela(s, NEFERIUM, NEFERIUM, (.176, .455, .195), d=.45)
    i = [len(q.f) for q in s]; nos_dois(s, ROSS, 26, (-.160, .375, .019), (.18, .46, .20), cor=BORDA)      # casca preta com a borda clara
    for q, k in zip(s, i): placas(q, k, NEFERIUM, esc=.88, h=.004, amin=4.5e-3)
    nos_dois(s, RICHIE, 9, (-.158, .66, .090), (.030, .26, .13), (-6, 90, 0), NEFERIUM, dec=.6, mapa={"Material.001": (BORDA, 0)})     # joelheira alta em ponta
    for k, (x, a) in enumerate(((-.235, 16), (-.160, 0), (-.085, -16))):                                                        # três esporas atrás
        nos_dois(s, RICHIE, 9, (x, .47, -.135 - (.02 if k == 1 else 0)), (.020, .38 if k == 1 else .28, .085), (22, 0, a), NEFERIUM, dec=.6, mapa={"Material.001": (BORDA, 1)})
    return list(s)


TODAS = {"Sensores_Comum": sensores_comum, "Sensores_Raro": sensores_raro, "Sensores_Lendario": sensores_lendario,
         "Nucleo_Comum": nucleo_comum, "Nucleo_Raro": nucleo_raro, "Nucleo_Lendario": nucleo_lendario,
         "Asas_Comum": asas_comum, "Asas_Raro": asas_raro, "Asas_Lendario": asas_lendario,
         "Pernas_Comum": pernas_comum, "Pernas_Raro": pernas_raro, "Pernas_Lendario": pernas_lendario}
for nome, f in TODAS.items():
    zera(); ps = f()
    for p in ps: no_osso(p)
    salvar_modelo(nome, ps, "Pecas")
