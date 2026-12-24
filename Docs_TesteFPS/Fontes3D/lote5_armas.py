# Lote 5: armas principais. Origem = empunhadura, cano em +Z, vazio "Cano" na ponta.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mecha_lib import *


def monta(p, arq, cores, g, esc, giro, larg=1.0, dec=None, em=()):
    """Traz peças de um arquivo mantendo o arranjo original: g = ponto da empunhadura, giro em Y (90 ou 180)."""
    R = rot(0, giro, 0)
    for n, cor in cores.items():
        q = PP.carregar(arq)[n]; c = (R @ (q.c - V(*g))) * esc; t = R @ q.t
        m = cor if isinstance(cor, dict) else None
        usar(p, arq, n, (c.x*larg, c.y, c.z), (abs(t.x)*esc*larg, t.y*esc, abs(t.z)*esc), cor=GRAFITE if m else cor, mapa=m,
             antes=(0, giro, 0), dec=(dec or {}).get(n, 1), em=1 if n in em else 0)


LADO = euler((0, 1, 0), (0, 0, 1), (1, 0, 0))          # deita o risco de luz na lateral, ao longo do cano


def rifle():
    p = Peca("Corpo")                                        # a arma de hoje, na mesma escala do prefab (1,5)
    monta(p, BLASTER, {4: CINZA, 5: TITANIO, 11: TITANIO, 0: CHASSI, 3: PRETO, 1: CHASSI, 2: PRETO, 6: CHASSI, 8: CHASSI, 10: PRETO,
                       14: PRETO, 12: TITANIO, 13: TITANIO, 15: PRETO, 16: PRETO, 7: TITANIO, 9: TITANIO}, (0, -.07, .17), 1.5, 180)
    return p, (0, .20, .94)


def metralhadora():
    p = Peca("Corpo"); e = .42; d = V(0, .225 - 1.33*e, .30)
    pos = lambda q: q.c*e + d
    il = PP.carregar(GATLING)
    for n in range(5, 11): usar(p, GATLING, n, pos(il[n]), tuple(il[n].t*e), cor=GRAF_CL, dec=.62)
    for n, cor in ((11, CINZA), (45, TITANIO), (46, TITANIO)): usar(p, GATLING, n, pos(il[n]), tuple(il[n].t*e), cor=cor)
    usar(p, TANQUE, 17, (0, .225, 1.02), (.16, .05, .16), (90, 0, 0), PRETO, dec=.6)               # eixo dos canos
    usar(p, TANQUE, 14, (0, .435, .14), (.24, .08, .40), cor=TITANIO)                               # tampa
    usar(p, BLASTER, 1, (0, .515, .16), (.07, .10, .36), cor=CHASSI)                                 # alça
    usar(p, GATLING, 51, (.0, -.14, .30), (.30, .24, .26), cor=TITANIO); usar(p, GATLING, 61, (0, -.01, .30), (.31, .06, .27), cor=CHASSI)
    usar(p, TANQUE, 18, (.165, .04, .27), (.07, .26, .14), (0, 0, 0), GRAF_CL)                      # fita de munição
    usar(p, BLASTER, 3, (0, -.10, -.01), (.10, .26, .16), cor=PRETO, antes=(0, 180, 0))
    usar(p, BLASTER, 8, (0, .19, -.20), (.07, .16, .28), cor=CHASSI, antes=(0, 180, 0)); usar(p, BLASTER, 6, (0, .16, -.35), (.13, .30, .08), cor=PRETO, antes=(0, 180, 0))
    return p, (0, .225, 1.16)


def escopeta():
    p = Peca("Corpo")
    monta(p, ESPING, {0: PRETO, 3: CHASSI, 4: CINZA, 5: TITANIO, 6: CHASSI, 7: CHASSI, 8: CHASSI, 9: PRETO, 10: PRETO},
          (.28, .05, 0), .66, 90, larg=1.95, dec={0: .45, 3: .4})
    for x in (-.072, .072):                                  # duas bocas largas, lado a lado
        usar(p, TUBO_K, 0, (x, .155, .56), (.135, .26, .135), (90, 0, 0), GRAFITE)
        usar(p, TANQUE, 17, (x, .155, .50), (.11, .04, .11), (90, 0, 0), PRETO, dec=.6)
    usar(p, TANQUE, 14, (0, .02, .47), (.24, .10, .30), cor=TITANIO)                                # guarda-mão
    for e in (False, True):
        luz(p, (.107, .20, .28), (.028, .20, .02), LADO, esp=e)
        for k in range(3): usar(p, TANQUE, 18, (.135, .09, .02 + k*.075), (.045, .07, .045), cor=TITANIO, esp=e)   # cartuchos de reserva
    return p, (0, .155, .70)


def canhao():
    p = Peca("Corpo"); g = (.02, .05, 0); e = .86
    monta(p, SNIPER, {0: PRETO, 1: GRAFITE, 2: CHASSI, 3: TITANIO, 4: PRETO, 5: TITANIO, 6: CINZA, 7: CHASSI, 8: CHASSI, 9: TITANIO, 10: PRETO, 12: CHASSI, 13: CHASSI, 14: CINZA},
          g, e, 90, larg=1.35, dec={0: .4, 1: .4, 4: .7, 2: .7})
    for y in (.26, .14):                                     # trilhos que acompanham o cano: marca do canhão
        usar(p, TANQUE, 18, (0, y, 1.18), (.055, .045, .52), cor=CINZA)
    for z in (1.40, 1.47): usar(p, GATLING, 45, (0, .20, z), (.15, .19, .05), cor=CHASSI)           # freio de boca
    usar(p, GATLING, 2, (0, .45, .22), (.12, .13, .44), cor=CHASSI, dec=.5)                         # luneta
    usar(p, TANQUE, 17, (0, .45, .445), (.095, .02, .095), (90, 0, 0), CIANO, em=1, dec=.5)
    for z in (.10, .34): usar(p, GATLING, 64, (0, .37, z), (.06, .09, .06), cor=PRETO)
    for s in (False, True): luz(p, (.108, .20, .55), (.024, .42, .02), LADO, esp=s)
    return p, (0, .205, 1.52)


def fuzil_nfs():
    p = Peca("Corpo"); g = (0, -.10, .02); e = .31
    i0 = len(p.f); monta(p, RAIO, {0: {"Barrel": (CHASSI, 0), "Detail": (BORDA, 0), "Main": (NEFERIUM, 0)}}, g, e, 180, larg=1.15, dec={0: .8})
    monta(p, RAIO, {1: {"Barrel": (NEFERIUM, 0), "Detail": (BORDA, 0), "Main": (NEFERIUM, 0)}}, g, e*1.0, 180, dec={1: .75})
    for x in (-1, 1):                                        # centro do tambor: preto com um aro fino aceso
        usar(p, TANQUE, 17, (x*.218, .32, .245), (.25, .02, .25), (0, 0, 90), BORDA, em=1); usar(p, TANQUE, 17, (x*.226, .32, .245), (.215, .02, .215), (0, 0, 90), NEFERIUM)
    # o Neferium preso entre os dois garfos, com placas pretas e a borda clara acesa
    i1 = len(p.f); usar(p, GEMA, 0, (0, .135, .545), (.17, .19, .17), (0, 0, 0), BORDA, em=1); placas(p, i1, NEFERIUM, esc=.74, h=.006, amin=1e-4)
    for s in (False, True): luz(p, (.092, .245, .80), (.016, .22, .014), LADO, BORDA, esp=s); luz(p, (.092, .02, .80), (.016, .22, .014), LADO, BORDA, esp=s)
    return p, (0, .135, .98)



for nome, f in (("Rifle_Padrao", rifle), ("Metralhadora", metralhadora), ("Escopeta", escopeta), ("Canhao_Precisao", canhao), ("Fuzil_NFS", fuzil_nfs)):
    zera(); p, c = f(); salvar_modelo(nome, [p], "Armas", {"Cano": c})
    print("   ponta z %.3f  Cano z %.3f" % (max(v.z for v in p.v), c[2]))
