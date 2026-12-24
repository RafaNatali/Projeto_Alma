# Lote 4: Vanguarda (5,5 m) e Comandante (7,5 m). Partes separadas por osso, pivô na articulação,
# hierarquia de esqueleto humanoide. E = esquerda do robô (x negativo na Unity), D = direita.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from alma_lib import *

# articulações do Ross original (lado x < 0)
J0 = dict(Quadril=(0, 3.66, -.40), Tronco=(0, 4.20, -.29), Peito=(0, 4.75, -.26), Cabeca=(0, 5.80, -.19),
          Braco=(-.81, 5.37, -.24), Antebraco=(-.99, 4.25, -.25), Mao=(-1.14, 3.27, -.27),
          Coxa=(-.55, 3.58, -.30), Canela=(-.59, 1.95, -.23), Pe=(-.61, .44, -.47))
# peças do Ross em cada osso: (armadura, junta, miolo)
ROSS_P = dict(Quadril=([53], [], []), Tronco=([31, 32], [], []), Peito=([28, 21, 23, 24], [], []), Cabeca=([42, 75, 77, 76, 33], [], []),
              Braco=([61, 50], [10], [1]), Antebraco=([59, 49], [9], [0]), Mao=([72, 81], [8], [36, 37, 38, 39, 40, 41, 65, 66, 67]),
              Coxa=([29, 34, 52], [13], [5]), Canela=([26, 51], [12], [4]), Pe=([63, 73, 74], [11], []))
PAI = dict(Tronco="Quadril", Peito="Tronco", Cabeca="Peito", Braco="Peito", Antebraco="Braco", Mao="Antebraco", Coxa="Quadril", Canela="Coxa", Pe="Canela")


def esqueleto(J1, S, cores, pula=()):
    """Monta as partes: cada osso é escalado em volta da junta original e levado para a junta nova."""
    P = {}
    for o in ("Quadril", "Tronco", "Peito", "Cabeca", "Braco", "Antebraco", "Mao", "Coxa", "Canela", "Pe"):
        dup = J0[o][0] != 0
        for suf in (("E", "D") if dup else ("",)):
            j = V(*J1[o]); j.x *= -1 if suf == "D" else 1
            pai = PAI.get(o); pai = pai + (suf if pai and J0[pai][0] != 0 else "") if pai else None
            p = P[o + suf] = Peca(o + suf, j, pai)
            s = S[o]
            for tipo, ids in enumerate(ROSS_P[o]):
                for n in ids:
                    if n in pula: continue
                    q = PP.carregar(ROSS)[n]
                    c = tuple(J1[o][i] + (q.c[i] - J0[o][i]) * s[i] for i in range(3))
                    cor = cores.get(n, (cores["armadura"], cores["junta"], cores["miolo"])[tipo])
                    if n in (21, 23, 24, 49, 50, 51, 52, 74, 76, 31, 32): cor = cores.get(n, GRAFITE)
                    usar(p, ROSS, n, c, tuple(q.t[i]*s[i] for i in range(3)), cor=cor, esp=(suf == "D"),
                         mapa={"Material.003": (OLHO, 1)} if n == 33 else None, dec=(1, .55, .36)[tipo])
        if o == "Peito":                                  # a placa do Ross é torta; espelhada, o peitoral fecha
            q = PP.carregar(ROSS)[28]; s = S[o]
            c = [J1[o][i] + (q.c[i] - J0[o][i]) * s[i] for i in range(3)]
            usar(P["Peito"], ROSS, 28, (c[0], c[1], c[2] - .025), tuple(q.t[i]*s[i] for i in range(3)), cor=cores[28], esp=True)
    return P


def vanguarda():
    J = dict(Quadril=(0, 2.62, 0), Tronco=(0, 3.02, .05), Peito=(0, 3.55, .05), Cabeca=(0, 4.72, .10),
             Braco=(-1.22, 4.40, 0), Antebraco=(-1.42, 3.28, .02), Mao=(-1.55, 2.38, .06),
             Coxa=(-.62, 2.52, .02), Canela=(-.70, 1.42, .10), Pe=(-.74, .40, -.08))
    S = dict(Quadril=(1.35, .85, 1.0), Tronco=(1.6, .85, 1.05), Peito=(1.75, 1.02, 1.12), Cabeca=(1.05, .74, .95),
             Braco=(1.45, .98, 1.35), Antebraco=(1.65, .95, 1.5), Mao=(1.35, .95, 1.3), Coxa=(1.45, .70, 1.25), Canela=(1.55, .69, 1.35), Pe=(1.7, .92, 1.25))
    P = esqueleto(J, S, {"armadura": OLIVA, "junta": GRAF_CL, "miolo": GRAFITE, 28: OLIVA_CL, 42: OLIVA, 75: OLIVA_ES, 77: OLIVA_ES, 53: OLIVA_ES, 34: OLIVA_ES, 63: OLIVA_ES, 73: OLIVA_ES, 59: OLIVA_CL}, pula=(33,))
    # olho único: a lente do Richie na cabeça-bunker do Ross
    usar(P["Cabeca"], RICHIE, 12, (0, 5.02, .50), (.46, .46, .22), cor=PRETO, mapa=OLHO_R)
    usar(P["Cabeca"], ROSS, 68, (.30, 5.60, -.05), (.10, .85, .14), cor=GRAFITE)
    # placa solta no peito, faixas e mochila
    usar(P["Peito"], TANQUE, 14, (0, 4.05, -.80), (1.5, 1.35, .75), (0, 180, 0), OLIVA_ES)
    for x in (-.55, .55): usar(P["Peito"], TANQUE, 6, (x, 3.75, -1.05), (.36, .36, .80), (115, 0, 0), GRAFITE, dec=.55)
    for suf, e in (("E", False), ("D", True)):
        b = P["Braco"+suf]
        usar(b, ROSS, 20, (-1.40, 4.62, 0), (1.15, 1.00, 1.45), cor=OLIVA, esp=e)              # ombreira larga
        usar(b, TANQUE, 15, (-1.98, 4.42, 0), (.85, .14, 1.05), (0, 0, 78), OLIVA_CL, esp=e)    # placa aparafusada
        for z in (-.30, 0, .30): usar(b, ROSS, 72, (-1.62, 5.14, z-.1), (.20, .34, .20), (0, 0, 180), GRAFITE, esp=e)  # lança-fumaça
        usar(P["Antebraco"+suf], TANQUE, 14, (-1.80, 2.88, .02), (.78, .24, 1.10), (90, 90, 0), OLIVA, esp=e)          # placa do antebraço
        usar(P["Canela"+suf], TANQUE, 14, (-.72, 1.30, .46), (.62, .30, .72), (-90, 180, 0), OLIVA_CL, esp=e)          # joelheira
    # canhão no ombro direito (o conceito 06 leva o canhão apoiado)
    k = P["Canhao"] = Peca("Canhao", (.78, 5.00, -.45), "Peito")
    usar(k, TANQUE, 14, (.82, 5.18, -.40), (.55, .55, 1.35), cor=OLIVA_ES)
    usar(k, TANQUE, 6, (.82, 5.16, 1.05), (.40, .40, 1.90), cor=GRAF_CL, mapa={"Tank_Main": (GRAFITE, 0)})
    usar(k, TANQUE, 17, (1.16, 5.10, -.35), (.55, .26, .55), (0, 0, 90), GRAFITE)               # tambor
    usar(k, RICHIE, 15, (.78, 4.88, -.40), (.34, .40, .45), cor=GRAFITE)
    return P


def comandante():
    J = dict(Quadril=(0, 3.70, 0), Tronco=(0, 4.25, .02), Peito=(0, 4.95, .02), Cabeca=(0, 6.50, .12),
             Braco=(-1.62, 6.00, -.02), Antebraco=(-1.95, 4.50, .02), Mao=(-2.12, 3.18, .06),
             Coxa=(-.78, 3.55, 0), Canela=(-.92, 2.02, .10), Pe=(-.98, .52, -.12))
    S = dict(Quadril=(1.6, 1.15, 1.2), Tronco=(1.65, 1.15, 1.2), Peito=(2.0, 1.32, 1.35), Cabeca=(1.25, 1.02, 1.1),
             Braco=(1.6, 1.34, 1.5), Antebraco=(1.9, 1.36, 1.8), Mao=(1.7, 1.3, 1.6), Coxa=(1.65, .98, 1.45), Canela=(1.8, 1.0, 1.6), Pe=(2.0, 1.2, 1.5))
    P = esqueleto(J, S, {"armadura": OLIVA_ES, "junta": GRAF_CL, "miolo": GRAFITE, 28: OLIVA, 42: OLIVA_ES, 75: GRAFITE, 77: GRAFITE, 53: GRAFITE, 63: GRAFITE, 73: GRAFITE, 26: OLIVA}, pula=(33,))
    c = P["Cabeca"]
    # olho em fenda vertical: só ele tem, e não lembra trilho de mono-eye
    usar(c, TORRE, 5, (0, 6.98, .60), (.40, .84, .14), (-8, 0, 0), PRETO)
    usar(c, TORRE, 5, (0, 6.98, .67), (.22, .64, .08), (-8, 0, 0), OLHO, em=1)
    for e in (False, True):                                                                     # elmo fechado em duas lâminas
        usar(c, RICHIE, 9, (-.42, 7.02, .08), (.24, 1.25, 1.10), (-6, 14, 10), OLIVA, mapa={"Material.001": (OLIVA_ES, 0)}, esp=e)
    t = P["Peito"]
    usar(t, RICHIE, 8, (0, 5.75, -.35), (2.5, 1.7, 1.7), cor=OLIVA_ES)
    for e in (False, True):
        usar(t, RICHIE, 9, (-.98, 6.72, -.35), (.30, 1.35, 1.35), (-8, 0, 34), OLIVA, mapa={"Material.001": (OLIVA_ES, 0)}, esp=e)   # gola alta
    # manto: placas compridas penduradas nas costas e nas laterais, em três partes que podem balançar
    placa = dict(cor=OLIVA, mapa={"Material.001": (OLIVA_ES, 0)})
    m = P["MantoC"] = Peca("MantoC", (0, 6.35, -1.15), "Peito")
    for x, L, g in ((-.48, 4.3, -3), (.48, 4.3, 3)):
        usar(m, RICHIE, 9, (x, 6.45 - L/2, -1.42), (.24, L, 1.05), (0, 90, 0), antes=(0, 0, 0), **placa)
    usar(m, TANQUE, 15, (0, 6.35, -1.25), (2.3, .34, .70), cor=GRAFITE)
    for suf, e in (("E", False), ("D", True)):
        m = P["Manto"+suf] = Peca("Manto"+suf, (-1.35 if not e else 1.35, 6.25, -.95), "Peito")
        for x, z, L, gy in ((-1.38, -1.28, 3.9, 66), (-2.05, -.95, 3.4, 44)):
            usar(m, RICHIE, 9, (x, 6.35 - L/2, z), (.24, L, 1.05), (0, gy, 0), esp=e, **placa)
        b = P["Braco"+suf]
        usar(b, RICHIE, 13, (-2.18, 6.18, 0), (1.45, 1.75, 2.25), (0, 0, 14), OLIVA, mapa={"Material.001": (OLIVA_ES, 0)}, esp=e)  # ombro muito largo
        usar(b, TANQUE, 14, (-2.25, 6.95, -.05), (1.10, .30, 2.0), (0, 0, 16), OLIVA_CL, esp=e)
        usar(P["Antebraco"+suf], RICHIE, 13, (-2.18, 3.86, .05), (.80, 1.45, 1.10), (0, 0, 0), OLIVA, mapa={"Material.001": (GRAFITE, 0)}, esp=e)
        usar(P["Coxa"+suf], RICHIE, 9, (-1.32, 2.95, 0), (.26, 1.75, 1.15), (0, 0, -5), OLIVA, mapa={"Material.001": (OLIVA_ES, 0)}, esp=e)   # saiote estreito
        usar(P["Canela"+suf], TANQUE, 14, (-.95, 1.85, .62), (.85, .40, 1.05), (-90, 180, 0), OLIVA_CL, esp=e)
    return P


for nome, f in (("Vanguarda", vanguarda), ("Comandante", comandante)):
    limpar(); PP._cache.clear(); P = f()
    pes = min(v.y for q in ("PeE", "PeD") for v in P[q].v)
    for p in P.values(): p.v = [v - V(0, pes, 0) for v in p.v]; p.pivo = p.pivo - V(0, pes, 0)
    construir(list(P.values()), nome)
    print(nome, "tris", sum(p.tris for p in P.values()), "| topo %.2f" % max(v.y for p in P.values() for v in p.v)); exportar(nome)
