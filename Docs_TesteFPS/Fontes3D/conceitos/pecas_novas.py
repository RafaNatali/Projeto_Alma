# As 20 peças novas do mecha, cinco por espaço. Mesmas medidas e mesmos ossos de pecas.py.
# blender -b -P pecas_novas.py -- [ver pasta]
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pecas import *

GRAFITE_P, COBRE, GELO, FERRUGEM, OLIVA_P, MAR, VINHO, LAR = "#3F4650", "#B87445", "#BFD8E2", "#8E4A33", "#6B7359", "#3E6E7E", "#6E2F3A", "#FF9A3C"


# ---------------------------------------------------------------- cabeças
def s_corvo():
    def f(p):
        viseira_larga(p, CIANO, 1, .006); placa(p, S([(.030, 1.815, .100), (.016, 1.780, .178), (.030, 1.860, .040), (.012, 1.800, .172)]), GRAFITE_P, .004)      # bico
        for k in range(3): antena(p, (.080, 1.800 - k*.030, -.040), (.110 + k*.012, 1.900 - k*.050, -.190), .040, GRAFITE_P, .012)
    return cabeca_de(GRAFITE_P, CINZA_P, f, testa=False)


def s_forja():
    def f(p):
        placa(p, S([(.086, 1.700, .060), (.090, 1.800, .040), (.070, 1.690, .110), (.066, 1.810, .100), (.088, 1.740, -.050)]), FERRUGEM, .006, painel=.010)      # máscara de solda
        placa(p, S([(.050, 1.758, .116), (.050, 1.786, .112), (.01, 1.758, .120), (.01, 1.786, .116)]), PRETO, 0); placa(p, S([(.044, 1.765, .118), (.044, 1.778, .116), (.01, 1.765, .122), (.01, 1.778, .120)]), LAR, 0, 1)
        for e in (1, -1): cil(p, (e*.085, 1.770, -.030), (e*.112, 1.770, -.030), .034, .030, 10, G)
    return cabeca_de(PEDRA, FERRUGEM, f, testa=False)


def s_sonar():
    def f(p):
        cil(p, (0, 1.858, -.030), (0, 1.880, -.030), .066, .074, 14, G); cil(p, (0, 1.878, -.030), (0, 1.905, -.030), .084, .060, 14, MAR); cil(p, (0, 1.904, -.030), (0, 1.930, -.030), .012, .008, 6, NEVE)      # prato giratório
        for e in (1, -1): cil(p, (e*.084, 1.750, -.010), (e*.110, 1.750, -.010), .040, .034, 12, MAR); cil(p, (e*.109, 1.750, -.010), (e*.113, 1.750, -.010), .022, .022, 10, CIANO, 1)
    return cabeca_de(MAR, NEVE, f)


def s_gaviao():
    def f(p):
        cil(p, (.070, 1.800, .010), (.070, 1.800, .130), .026, .030, 10, G); cil(p, (.070, 1.800, .128), (.070, 1.800, .134), .023, .023, 10, CIANO, 1)      # luneta de um lado
        placa(p, S([(.026, 1.838, .080), (.018, 1.900, -.060), (.026, 1.840, -.090), (.012, 1.905, -.150)]), AREIA, .004); antena(p, (-.090, 1.760, -.010), (-.120, 1.960, -.120), .050, AREIA, .014)
    return cabeca_de(AREIA, GRAFITE_P, f)


def s_medusa():
    def f(p):
        for k in range(7):                                     # tentáculos de sensor para trás
            a = math.radians(-60 + 20*k); o = V(math.sin(a)*.070, 1.840 - abs(math.sin(a))*.030, -.050); m = V(math.sin(a)*.150, 1.930 - abs(math.sin(a))*.110, -.160); cil(p, o, m, .012, .009, 6, VOID); cil(p, m, m + V(math.sin(a)*.030, -.060, -.090), .009, .004, 6, BORDA, 1)
        for e in (1, -1): placa(p, [(e*.020, 1.790, .108), (e*.062, 1.810, .070), (e*.020, 1.797, .106), (e*.062, 1.818, .068), (e*.04, 1.8, .06)], BORDA, 0, 1)
    return cabeca_de(VOID, VINHO, f, olho=BORDA, escuro=PRETO, testa=False)


# ---------------------------------------------------------------- núcleos
def n_brisa():
    def f(p, q):
        for e in (1, -1): cil(p, (e*.085, 1.450, .110), (e*.090, 1.450, .180), .040, .046, 12, G); cil(p, (e*.090, 1.450, .176), (e*.090, 1.450, .184), .036, .036, 12, PRETO); [placa(p, bloco((e*.090, 1.450, .184), (.066, .010, .006), r=(0, 0, 60*k)), NEVE, 0) for k in range(3)]
    return nucleo_de(GELO, f, ponta=.400)


def n_bigorna():
    def f(p, q):
        placa(p, S([(.120, 1.500, .110), (.090, 1.360, .170), (.030, 1.510, .180), (.030, 1.350, .205), (.110, 1.360, .090)]), FERRUGEM, .008, painel=.014); placa(q, bloco((.330, 1.640, -.004), (.170, .060, .170), (.8, .8)), FERRUGEM, .008, painel=.014)
        for x in (.27, .33, .39): cil(q, (x, 1.665, .040), (x, 1.678, .040), .010, .010, 6, G)
    return nucleo_de(PEDRA, f, ponta=.480)


def n_glacial():
    def f(p, q):
        for e in (1, -1):
            for k in range(4): placa(p, bloco((e*(.050 + k*.030), 1.560 + k*.004, -.060), (.012, .100, .130), r=(0, 0, -e*8*k)), GELO, .002)      # aletas de gelo nas costas
            aceso(p, [(e*.066, 1.450, .165), (e*.146, 1.440, .098), (e*.066, 1.420, .168), (e*.146, 1.412, .100), (e*.08, 1.43, .13)], CIANO)
        placa(q, bloco((.310, 1.665, -.004), (.120, .030, .090), (.7, .7)), NEVE, .004)
    return nucleo_de(MAR, f, ponta=.440, baixo=GELO)


def n_dinamo():
    def f(p, q):
        c = V(0, 1.420, .180); cil(p, c - V(.075, 0, 0), c + V(.075, 0, 0), .050, .050, 14, G)
        for k in range(5): x = -.060 + k*.030; cil(p, (x - .009, 1.420, .180), (x + .009, 1.420, .180), .058, .058, 14, COBRE)      # bobina deitada no peito
        for e in (1, -1): cil(p, (e*.075, 1.420, .180), (e*.084, 1.420, .180), .030, .030, 10, CIANO, 1); cil(q, (.300, 1.640, .050), (.300, 1.640, -.060), .028, .028, 10, COBRE) if e > 0 else None
    return nucleo_de(NEVE, f, ponta=.430)


def n_binario():
    def f(p, q):
        for e, em_ in ((1, "#FF7A1A"), (-1, CIANO)):              # duas estrelas, uma quente e outra fria
            bocal(p, (e*.058, 1.420, .196), .046, em_, G)
        placa(p, S([(.110, 1.560, .070), (.060, 1.500, .170), (.110, 1.480, .120), (.030, 1.540, .120)]), VOID, .005); placa(q, lamina((.330, 1.620, 0), (.420, 1.740, -.060), .090, .024, (0, 0, 1), .3), BORDA, .003)
    return nucleo_de(VOID, f, ponta=.485, costas=VOID)


# ---------------------------------------------------------------- asas
def leque(casca, dados, larg=.06, esp=.014, ponta=None):
    w = Peca("Wing_R"); asa_raiz(w, casca); r = [w]
    for n, fim, l in dados:
        f = w if n == "1b" else Peca("WingFin%s_R" % n); o = V(.160, 1.500, -.195); m = V(*fim); placa(f, lamina(o, m, larg*l, esp, (.5, .1, .85), .30, .4, 1.1), casca, .003, painel=.013)
        if ponta: placa(f, lamina(o + (m-o)*.70, o + (m-o)*1.02, larg*l*.62, esp*1.2, (.5, .1, .85), .45), ponta, .002)
        if f is not w: r.append(f)
    return pares(*r)


def a_libelula(): return leque(GELO, (("1", (.560, 1.860, -.330), 1.1), ("2", (.680, 1.640, -.330), 1.2), ("3", (.640, 1.330, -.330), 1.1), ("4", (.440, 1.130, -.330), 1.0)), .070, .008, CIANO and MAR)


def a_cargueiro():
    w = Peca("Wing_R"); cil(w, (.080, 1.500, -.110), (.160, 1.480, -.210), .044, .048, 8, D)
    for k in range(2): y = 1.590 - k*.200; cil(w, (.215, y + .090, -.250), (.215, y - .090, -.250), .076, .076, 12, OLIVA_P); [cil(w, (.215, y + h + .010, -.250), (.215, y + h - .010, -.250), .082, .082, 12, G) for h in (.060, -.060)]      # tanques
    placa(w, bloco((.150, 1.490, -.240), (.050, .400, .110)), PEDRA, .006, painel=.013); tubeira(w, (.215, 1.310, -.250), (.220, 1.220, -.275), .056); return pares(w)


def a_escudo():
    w = Peca("Wing_R"); asa_raiz(w, PEDRA); a, c = Peca("WingFin1_R"), Peca("WingFin4_R")
    placa(a, [(.170, 1.560, -.200), (.200, 1.860, -.240), (.400, 1.880, -.260), (.500, 1.720, -.250), (.440, 1.560, -.230), (.200, 1.700, -.170), (.400, 1.720, -.190)], PEDRA, .008, painel=.018); placa(c, [(.170, 1.500, -.200), (.440, 1.500, -.230), (.500, 1.340, -.250), (.380, 1.120, -.270), (.200, 1.200, -.240), (.220, 1.360, -.170), (.400, 1.350, -.190)], PEDRA, .008, painel=.018)      # duas metades de um escudo
    for f, y in ((a, 1.735), (c, 1.355)): placa(f, bloco((.320, y, -.178), (.120, .050, .016), r=(0, 0, 0)), LAR, .003)
    tubeira(w, (.150, 1.430, -.220), (.156, 1.340, -.265), .032); return pares(w, a, c)


def a_andorinha(): return leque(AZUL, (("1", (.420, 1.980, -.360), .9), ("4", (.700, 1.280, -.420), 1.3), ("3", (.330, 1.050, -.400), .7)), .090, .016, NEVE)


def a_furacao():
    w = Peca("Wing_R"); asa_raiz(w, VOID, PRETO); r = [w]
    for n, c, R in (("1", (.340, 1.690, -.270), .120), ("4", (.360, 1.340, -.280), .150)):      # turbinas com pás
        f = Peca("WingFin%s_R" % n); c = V(*c); d = V(.15, -.35, -1).normalized(); cil(f, (.160, 1.500, -.195), c, .020, .016, 6, D); f.anel(c, d, R, R*.80, .110, 16, VOID, PRETO, .9); f.anel(c + d*.056, d, R*1.02, R*.90, .010, 16, BORDA); cil(f, c - d*.03, c + d*.04, R*.26, R*.14, 8, BORDA)
        u = d.cross(V(0, 1, 0)).normalized(); v = d.cross(u)
        for k in range(6): a = k*math.pi/3; e = u*math.cos(a) + v*math.sin(a); placa(f, lamina(c + e*R*.2, c + e*R*.80, R*.30, .010, (d + e.cross(d)*.6).normalized(), .7), VOID, .002)
        placa(f, lamina(c + V(.05, 0, 0), c + V(.24, .10 if n == "1" else -.14, -.08), .060, .014, (0, 1, .4), .2), VOID, .003); r.append(f)
    return pares(*r)


# ---------------------------------------------------------------- pernas
def p_gazela():
    l = Peca("LowerLeg_R"); joelho(l); cil(l, (.156, .570, .010), (.158, .190, .010), .034, .024, 8, D)
    placa(l, [(.122, .600, .050), (.192, .600, .050), (.136, .700, .058), (.178, .700, .058), (.120, .520, .080), (.194, .520, .080), (.142, .250, .040), (.174, .250, .040), (.130, .500, -.010), (.184, .500, -.010)], NEVE, .005, painel=.011)
    for x in (.134, .180): cil(l, (x, .500, -.050), (x, .260, -.020), .009, .009, 6, G)
    placa(l, lamina((.158, .440, -.050), (.160, .580, -.150), .050, .018, (1, 0, 0), .2), CINZA_P, .003); return pares(perna_larga(l))


def p_trator():
    def f(l):
        for x in (.062, .254):                                 # esteiras dos dois lados
            placa(l, [(x + s*.020, y, z) for s in (1, -1) for y, z in ((.500, -.030), (.500, .050), (.420, .110), (.230, .120), (.180, .080), (.180, -.070), (.230, -.120), (.420, -.100))], PRETO, .004)
            for k in range(3): cil(l, (x - .024, .250 + k*.090, 0), (x + .024, .250 + k*.090, 0), .034, .034, 10, OLIVA_P)
    return perna_de(OLIVA_P, f, em=0)


def p_ancora():
    def f(l):
        placa(l, [(.090, .590, .060), (.222, .590, .060), (.100, .690, .070), (.212, .690, .070), (.096, .570, .120), (.216, .570, .120)], FERRUGEM, .008, painel=.012)
        for e in (1, -1): placa(l, lamina((.156 + e*.080, .400, -.030), (.156 + e*.120, .170, -.060), .070, .030, (1, 0, 0), .3), FERRUGEM, .005); cil(l, (.156 + e*.080, .420, -.030), (.156 + e*.082, .250, -.030), .018, .018, 8, G)      # estacas laterais
        placa(l, bloco((.156, .380, .095), (.060, .120, .030)), LAR, .004)
    return perna_de(PEDRA, f, em=0)


def p_mola():
    def f(l):
        for x in (.090, .222):
            cil(l, (x, .530, -.060), (x, .230, -.050), .016, .016, 8, NEVE)
            for k in range(7): cil(l, (x, .250 + k*.040, -.054), (x, .268 + k*.040, -.054), .030, .030, 10, COBRE)      # molas
    return perna_de(TEAL, f)


def p_fenix():
    l = Peca("LowerLeg_R"); joelho(l, PRETO); cil(l, (.156, .560, 0), (.160, .190, .010), .036, .030, 8, PRETO); placa(l, [(.108, .600, .060), (.204, .600, .060), (.156, .760, .070), (.106, .500, .086), (.206, .500, .086), (.138, .240, .050), (.176, .240, .050), (.112, .480, -.050), (.200, .480, -.050)], VOID, .006)
    for k in range(3): placa(l, lamina((.156, .520 - k*.090, -.040), (.158 + (k-1)*.030, .660 - k*.110, -.190), .060, .016, (1, 0, 0), .1), VINHO, .003); placa(l, lamina((.156, .530 - k*.090, -.060), (.158 + (k-1)*.030, .650 - k*.110, -.176), .014, .020, (1, 0, 0), .1), LAR, 0, 1)      # penas em brasa
    placa(l, [(.150, .470, .098), (.162, .470, .098), (.150, .300, .078), (.162, .300, .078), (.156, .40, .06)], LAR, 0, 1); return pares(perna_larga(l))


NOVAS = {"Sensores_Corvo": s_corvo, "Sensores_Forja": s_forja, "Sensores_Sonar": s_sonar, "Sensores_Gaviao": s_gaviao, "Sensores_Medusa": s_medusa,
         "Nucleo_Brisa": n_brisa, "Nucleo_Bigorna": n_bigorna, "Nucleo_Glacial": n_glacial, "Nucleo_Dinamo": n_dinamo, "Nucleo_Binario": n_binario,
         "Asas_Libelula": a_libelula, "Asas_Cargueiro": a_cargueiro, "Asas_Escudo": a_escudo, "Asas_Andorinha": a_andorinha, "Asas_Furacao": a_furacao,
         "Pernas_Gazela": p_gazela, "Pernas_Trator": p_trator, "Pernas_Ancora": p_ancora, "Pernas_Mola": p_mola, "Pernas_Fenix": p_fenix}

if __name__ == "__main__":
    DOBRA[0], GRANDE[0] = .42, 6
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    if args and args[0] == "ver":
        from ver_corpo import folha
        n = list(NOVAS); zera(); fixo = BASE["Mecha_Blockout"]()
        for i in range(5): folha([fixo + [p for k in (i, i+5, i+10, i+15) for p in NOVAS[n[k]]()]], "%s/pn_%d.png" % (args[1], i), vistas=((.62, .12, 1), (-.75, .25, -1)), esc=2.0, larg=420, alt=700)
    else:
        for nome, f in NOVAS.items():
            zera(); ps = f()
            for p in ps: no_osso(p)
            salvar_modelo(nome, ps, "Pecas")
