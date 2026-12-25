# As 20 peças trocáveis dos concepts C02 (cabeças e núcleos) e C03 (asas e pernas).
# blender -b -P pecas.py -- [ver pasta]   sem "ver", exporta os FBX para o jogo
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from corpo import *

CINZA_P, AZUL, NEVE, VOID, PEDRA, TEAL, AREIA = "#9AA6B2", "#5C9DFF", "#E6E9EC", "#07080C", "#6C727A", "#7C8F93", "#9A958B"
FIO[VOID] = BORDA


# ---------------------------------------------------------------- C02 A: cabeças
def cabeca_de(casca, queixo, faz, **k):
    p = Peca("Head"); elmo(p, casca, queixo, **k); faz(p); return [cabe(p)]


def viseira_larga(p, cor, em, alt=.022):
    placa(p, S([(.070, 1.742, .050), (.070, 1.742+alt+.016, .050), (.030, 1.738, .110), (.030, 1.746+alt+.012, .108), (.060, 1.745, .02), (.01, 1.75, .06)]), PRETO, .002)
    for e in (1, -1): placa(p, [(e*.004, 1.750, .114), (e*.004, 1.750+alt, .113), (e*.031, 1.748, .114), (e*.031, 1.748+alt, .112), (e*.066, 1.752, .062), (e*.066, 1.750+alt, .061), (e*.02, 1.755, .08), (e*.055, 1.755, .05)], cor, 0, em)


def s_comum():
    def f(p):
        viseira_larga(p, "#3F5B66", 0); placa(p, S([(.022, 1.800, .092), (.022, 1.845, .068), (.018, 1.858, .020), (.022, 1.82, .02)]), CINZA_P, .004); aceso(p, S([(.010, 1.812, .098), (.010, 1.828, .090), (.008, 1.82, .08)]), CIANO, S([(.015, 1.806, .098), (.015, 1.834, .088), (.012, 1.82, .07)]))
    return cabeca_de(CINZA_P, CINZA_P, f, testa=False)


def s_raro():
    def f(p):
        antena(p, (.090, 1.760, -.020), (.158, 2.015, -.110), .046, AZUL, .016); antena(p, (.092, 1.750, .000), (.128, 1.905, -.030), .024, NEVE, .010)
        placa(p, S([(.012, 1.850, .040), (.010, 1.888, -.020), (.012, 1.850, -.085), (.006, 1.880, -.060)]), NEVE, .003)
    return cabeca_de(AZUL, AZUL, f)


def aro(p, c, r0, r1, h, n, cor, em, inclina=0):
    """Anel chato deitado, aceso dos dois lados."""
    for i in range(n):
        a, b = 2*math.pi*i/n, 2*math.pi*(i+1)/n; R = rot(inclina, 0, 0)
        pts = [R @ V(math.sin(t)*r, y, math.cos(t)*r) + V(*c) for t in (a, b) for r in (r0, r1) for y in (-h/2, h/2)]; placa(p, pts, cor, 0, em)


def s_lendario():
    def f(p):
        aro(p, (0, 1.935, -.020), .118, .140, .010, 24, BORDA, 1, -8); placa(p, S([(.014, 1.848, .050), (.010, 1.892, -.020), (.014, 1.848, -.085), (.008, 1.880, -.070)]), VOID, .003)
        for e in (1, -1): placa(p, [(e*.080, 1.700, .045), (e*.084, 1.735, .030), (e*.080, 1.660, .025), (e*.080, 1.700, .035)], BORDA, 0, 1)
    return cabeca_de(VOID, VOID, f, olho=BORDA, escuro=PRETO, testa=False)


def s_coruja():
    def f(p):
        viseira_larga(p, CIANO, 1, .010); antena(p, (.086, 1.760, -.010), (.122, 1.990, -.060), .070, CINZA_P, .020); antena(p, (.092, 1.800, -.012), (.118, 1.950, -.045), .030, D, .026)
        placa(p, S([(.016, 1.846, .050), (.010, 1.872, -.020), (.016, 1.846, -.080)]), CINZA_P, .003)
    return cabeca_de(CINZA_P, NEVE, f, testa=False)


def s_oraculo():
    def f(p):
        placa(p, S([(.082, 1.760, -.095), (.082, 1.760, .050), (.088, 1.800, -.030), (.074, 1.835, -.090), (.070, 1.835, .050), (.046, 1.885, -.070), (.042, 1.885, .020), (.030, 1.780, .108), (.024, 1.850, .078)]), T, .006, painel=.010)      # domo facetado
        for e in (1, -1):
            for k in range(3): placa(p, bloco((e*.079, 1.722 - k*.016, .030), (.010, .007, .040)), PRETO, 0)
    return cabeca_de(T, T, f, testa=False)


# ---------------------------------------------------------------- C02 B: núcleos e ombros
def grade(p, cor=G):
    """Persianas na entrada de ar, no lugar da luz."""
    for e in (1, -1):
        for k in range(3): placa(p, [(e*.064, 1.444-k*.018, .166), (e*.156, 1.440-k*.018, .086), (e*.064, 1.434-k*.018, .172), (e*.156, 1.430-k*.018, .092), (e*.07, 1.439-k*.018, .13), (e*.15, 1.435-k*.018, .06)], cor, .0015)


def nucleo_de(casca, detalhe=None, luzes=False, ponta=.455, baixo=None, costas=None):
    p = Peca("Chest"); q = Peca("Shoulder_R"); tronco(p, casca, em=1 if luzes else 0); junta_ombro(q); ombreira(q, casca, ponta=ponta, baixo=baixo)
    if not luzes: grade(p)
    if detalhe: detalhe(p, q)
    peitudo(p, costas or casca); return [p, *pares(q)]


def n_comum(): return nucleo_de(CINZA_P, ponta=.420)


def n_raro():
    def f(p, q):
        for e in (1, -1):
            placa(p, bloco((e*.122, 1.578, .000), (.052, .060, .100), (.85, .7)), AZUL, .005, painel=.009); placa(p, bloco((e*.122, 1.584, .048), (.034, .030, .012)), PRETO, .001)
            placa(p, [(e*.036, 1.470, .182), (e*.052, 1.452, .176), (e*.034, 1.335, .164), (e*.046, 1.345, .150), (e*.03, 1.40, .15)], NEVE, .003)
        aceso(p, S([(.010, 1.425, .222), (.010, 1.380, .206), (.007, 1.40, .19)]), CIANO, S([(.016, 1.435, .220), (.016, 1.370, .200), (.012, 1.40, .18)]))
        placa(q, bloco((.300, 1.672, -.004), (.150, .018, .110), (.8, .8), r=(0, 0, 2)), NEVE, .004)
    return nucleo_de(AZUL, f, ponta=.475, baixo=NEVE)


def hexagono(p, c, r, prof, cor, em=0, ch=0, giro=0):
    placa(p, [V(math.sin(a)*r, math.cos(a)*r, z) + V(*c) for a in [math.radians(60*i + giro) for i in range(6)] for z in (-prof/2, prof/2)], cor, ch, em)


def n_lendario():
    def f(p, q):
        for r, z, c, em in ((.066, .196, BORDA, 1), (.056, .204, VOID, 0), (.044, .212, BORDA, 1), (.037, .220, NEFERIUM, 0)): hexagono(p, (0, 1.420, z), r, .030, c, em)      # o Neferium preso no peito
        for e in (1, -1):
            placa(p, [(e*.050, 1.562, .040), (e*.108, 1.578, .010), (e*.094, 1.640, -.040), (e*.062, 1.632, .006), (e*.102, 1.575, -.085), (e*.084, 1.636, -.080)], BORDA, .004)
            aceso(p, [(e*.072, 1.436, .172), (e*.150, 1.430, .102), (e*.072, 1.424, .174), (e*.150, 1.420, .104), (e*.08, 1.43, .14)], BORDA)
    return nucleo_de(VOID, f, ponta=.470, costas=VOID)


def bocal(p, c, r, luz_, casca):
    d = V(0, 0, 1); c = V(*c); cil(p, c - d*.03, c + d*.006, r*1.10, r, 14, casca); cil(p, c, c + d*.010, r*.80, r*.80, 14, luz_, 1); cil(p, c, c + d*.013, r*.62, r*.62, 14, PRETO); cil(p, c, c + d*.016, r*.40, r*.40, 14, luz_, 1); cil(p, c, c + d*.019, r*.26, r*.26, 14, PRETO)


def n_pulsar():
    def f(p, q):
        bocal(p, (0, 1.425, .212), .062, CIANO, G)
        for e in (1, -1): bocal(p, (e*.112, 1.425, .140), .034, CIANO, G); bocal(p, (e*.112, 1.530, .072), .018, CIANO, G)
    return nucleo_de(TEAL, f, ponta=.440)


def n_supernova():
    def f(p, q):
        c = V(0, 1.420, .200); cil(p, c - V(0, 0, .05), c + V(0, 0, .035), .058, .050, 12, G); cil(p, c, c + V(0, 0, .037), .040, .040, 12, PRETO); cil(p, c, c + V(0, 0, .039), .020, .020, 10, "#FF7A1A", 1)
        for e in (1, -1):
            for k in range(3): placa(p, lamina((e*(.070 + k*.030), 1.540, -.120 - k*.010), (e*(.090 + k*.045), 1.740 - k*.035, -.200), .075, .012, (1, .1, 0), .6, .3), AREIA, .002)     # aletas do radiador
        placa(q, lamina((.290, 1.640, -.050), (.330, 1.780, -.130), .070, .020, (1, 0, 0), .5, .3), AREIA, .003)
    return nucleo_de(AREIA, f, ponta=.450)


# ---------------------------------------------------------------- C03: asas
def tubeira(p, a, b, r=.030): cil(p, a, b, r*.8, r*1.1, 10, G); a, b = V(*a), V(*b); cil(p, a + (b-a)*.7, b + (b-a)*.05, r*.85, r*.9, 10, PRETO)


def a_comum():
    w = Peca("Wing_R"); cil(w, (.080, 1.500, -.110), (.150, 1.490, -.200), .034, .038, 8, D)
    placa(w, [(.118, 1.640, -.170), (.118, 1.640, -.250), (.205, 1.620, -.160), (.205, 1.620, -.255), (.112, 1.500, -.150), (.112, 1.500, -.290), (.225, 1.500, -.140), (.225, 1.500, -.295), (.130, 1.360, -.180), (.130, 1.360, -.260), (.205, 1.360, -.175), (.205, 1.360, -.262)], CINZA_P, .008, painel=.014)
    placa(w, bloco((.165, 1.625, -.205), (.050, .030, .050)), D, .003); placa(w, bloco((.228, 1.500, -.215), (.012, .080, .080), r=(45, 0, 0)), G, .003); tubeira(w, (.168, 1.365, -.225), (.175, 1.290, -.250), .040)
    return pares(w)


def par_laminas(casca, ponta, cima, baixo, larg=(.10, .10), esp=.024):
    """Lâmina de cima no osso 1 e asa de baixo no osso 4, com o bordo de outra cor."""
    a, b = Peca("WingFin1_R"), Peca("WingFin4_R")
    placa(a, lamina((.150, 1.490, -.185), cima, larg[0], esp, (1, -.1, .35), .22, .6), casca, .004, painel=.014)
    placa(b, lamina((.160, 1.480, -.190), baixo, larg[1], esp, (.45, .35, .8), .30, .5, 1.1), casca, .004, painel=.015)
    m = V(*cima); o = V(.150, 1.490, -.185); placa(a, lamina(o + (m-o)*.80, o + (m-o)*1.02, larg[0]*.52, esp*1.15, (1, -.1, .35), .5, .5), ponta, .002)
    m = V(*baixo); o = V(.160, 1.480, -.190); placa(b, lamina(o + (m-o)*.72, o + (m-o)*1.02, larg[1]*.72, esp*1.15, (.45, .35, .8), .55, .4), ponta, .002)
    return a, b


def a_raro():
    w = Peca("Wing_R"); asa_raiz(w, AZUL); a, b = par_laminas(AZUL, NEVE, (.300, 1.880, -.330), (.560, 1.130, -.400), (.100, .160), .026)
    placa(w, [(.110, 1.560, -.180), (.190, 1.550, -.180), (.112, 1.420, -.160), (.196, 1.420, -.160), (.120, 1.440, -.270), (.186, 1.440, -.270), (.130, 1.540, -.250), (.176, 1.540, -.250)], AZUL, .006, painel=.012); placa(w, bloco((.153, 1.470, -.272), (.050, .050, .014), r=(18, 0, 0)), NEVE, .003); tubeira(w, (.153, 1.415, -.225), (.160, 1.345, -.262), .034)
    return pares(w, a, b)


def a_falcao():
    w = Peca("Wing_R"); asa_raiz(w, NEVE); a, b = par_laminas(NEVE, CINZA_P, (.330, 1.900, -.300), (.680, 1.180, -.360), (.075, .130), .018)
    tubeira(w, (.150, 1.430, -.220), (.156, 1.350, -.265), .028); return pares(w, a, b)


def a_lendario():
    w = Peca("Wing_R"); asa_raiz(w, VOID, PRETO); r = [w]
    for n, o, m, g in (("1", (.160, 1.560, -.190), (.330, 1.830, -.330), .085), ("4", (.150, 1.560, -.200), (.330, .930, -.400), .130), ("3", (.190, 1.540, -.200), (.460, 1.060, -.370), .095)):
        f = Peca("WingFin%s_R" % n); placa(f, lamina(o, m, g, .024, (.8, .1, .5), .12, .8, 1.15), VOID, .004)
        o, m = V(*o), V(*m); d = (m-o); lado = d.normalized().cross(V(.8, .1, .5)).normalized(); placa(f, lamina(o + d*.35 + lado*g*.45, m + d*.02, g*.18, .026, (.8, .1, .5), .3), BORDA, 0, 1); r.append(f)
    return pares(*r)


def a_serafim():
    w = Peca("Wing_R"); asa_raiz(w, NEVE); r = [w]
    for k, (n, ang, L) in enumerate((("1", 68, .50), ("1b", 40, .52), ("2", 12, .54), ("3", -18, .50), ("4", -48, .46))):
        f = w if n == "1b" else Peca("WingFin%s_R" % n); a = math.radians(ang); d = V(math.cos(a)*.92, math.sin(a), -.38*math.cos(a) - .10).normalized(); o = V(.165, 1.500, -.200) + d*.055
        cil(f, o - d*.04, o + d*.09, .015, .013, 6, D); cil(f, o + V(0, 0, .018), o + V(0, 0, -.018), .020, .020, 8, G)
        placa(f, lamina(o + d*.07, o + d*L, .058, .016, (.35, 0, 1), .45, .45, 1.1), NEVE, .003, painel=.011); placa(f, lamina(o + d*.10, o + d*.24, .026, .024, (.35, 0, 1), .8), CINZA_P, .002)
        if f is not w: r.append(f)
    return pares(*r)


# ---------------------------------------------------------------- C03: pernas
def perna_de(casca, faz=None, **k):
    l = Peca("LowerLeg_R"); joelho(l); canela(l, casca, **k); faz and faz(l); return pares(perna_larga(l))


def p_comum(): return perna_de(CINZA_P, em=0)


def p_raro():
    def f(l):
        placa(l, [(.226, .520, -.050), (.226, .520, .045), (.268, .500, -.055), (.268, .500, .040), (.222, .330, -.065), (.222, .330, .030), (.262, .345, -.070), (.262, .345, .020)], AZUL, .006, painel=.012); tubeira(l, (.245, .345, -.040), (.252, .285, -.070), .026)
        placa(l, [(.130, .515, .082), (.182, .515, .082), (.138, .300, .070), (.176, .300, .070), (.150, .420, .108), (.164, .420, .108)], NEVE, .004); placa(l, bloco((.270, .430, -.005), (.006, .060, .016), r=(-6, 0, 0)), "#E89A3C", 0, 1)
        placa(l, bloco((.156, .655, .100), (.034, .060, .012), r=(12, 0, 0)), NEVE, .003)
    return perna_de(AZUL, f)


def p_lendario():
    l = Peca("LowerLeg_R"); joelho(l, PRETO); cil(l, (.156, .560, 0), (.160, .190, .010), .036, .030, 8, PRETO)
    placa(l, [(.112, .600, .066), (.200, .600, .066), (.156, .800, .060), (.156, .780, .085), (.156, .560, .120), (.124, .540, .070), (.188, .540, .070)], VOID, .005)
    placa(l, [(.104, .540, -.050), (.208, .540, -.050), (.106, .540, .050), (.206, .540, .050), (.090, .450, -.080), (.226, .450, -.080), (.156, .500, .105), (.142, .240, .050), (.174, .240, .050), (.136, .230, -.030), (.180, .230, -.030)], VOID, .006)
    for o, m, g in (((.225, .500, -.010), (.262, .690, -.060), .060), ((.156, .480, -.070), (.160, .620, -.190), .060), ((.156, .380, -.060), (.160, .240, -.170), .060), ((.205, .300, 0), (.250, .200, -.050), .050)): placa(l, lamina(o, m, g, .020, (.4, 0, 1), .1), VOID, .003)
    for e in (1, -1): placa(l, [(.156, .505, .110), (.156, .490, .110), (.156+e*.050, .560, .078), (.156+e*.050, .545, .078), (.156, .50, .09)], BORDA, 0, 1); placa(l, [(.156, .275, .064), (.156, .262, .062), (.156+e*.034, .310, .050), (.156+e*.034, .297, .050), (.156, .27, .04)], BORDA, 0, 1)
    placa(l, [(.106, .245, -.040), (.206, .245, -.040), (.108, .235, .045), (.204, .235, .045), (.128, .200, -.030), (.190, .200, -.030), (.156, .225, .090)], VOID, .005); return pares(perna_larga(l))


def p_lobo():
    l = Peca("LowerLeg_R"); joelho(l); cil(l, (.156, .570, .020), (.158, .340, -.050), .040, .032, 8, D); cil(l, (.158, .340, -.050), (.160, .190, .012), .032, .034, 8, D)      # canela em dobra
    cil(l, (.110, .335, -.052), (.208, .335, -.052), .042, .042, 12, G); cil(l, (.104, .335, -.052), (.214, .335, -.052), .022, .022, 8, D)
    placa(l, [(.112, .610, .050), (.202, .610, .050), (.126, .690, .066), (.188, .690, .066), (.110, .540, .078), (.204, .540, .078), (.126, .400, .024), (.190, .400, .024), (.108, .520, -.030), (.206, .520, -.030), (.126, .410, -.050), (.190, .410, -.050)], NEVE, .007, painel=.013)
    placa(l, [(.122, .300, -.070), (.196, .300, -.070), (.126, .300, -.010), (.192, .300, -.010), (.128, .210, -.020), (.192, .210, -.020), (.130, .215, .050), (.190, .215, .050)], NEVE, .005, painel=.010)
    for x in (.128, .188): cil(l, (x, .520, -.050), (x, .360, -.090), .010, .010, 6, G)
    placa(l, lamina((.158, .350, -.085), (.160, .440, -.170), .050, .024, (1, 0, 0), .4), NEVE, .003); return pares(perna_larga(l))


def p_colosso():
    def f(l):
        placa(l, [(.080, .600, .050), (.232, .600, .050), (.086, .700, .060), (.226, .700, .060), (.084, .590, .125), (.228, .590, .125), (.096, .690, .115), (.216, .690, .115)], PEDRA, .008, painel=.013); placa(l, bloco((.156, .645, .126), (.050, .036, .010), r=(8, 0, 0)), PRETO, .002)
        placa(l, [(.060, .400, -.090), (.262, .400, -.090), (.062, .400, .090), (.258, .400, .090), (.044, .200, -.105), (.280, .200, -.105), (.046, .190, .115), (.276, .190, .115), (.080, .480, -.070), (.236, .480, -.070), (.084, .480, .080), (.232, .480, .080)], CINZA_P, .009, painel=.018)
        for x in (.272, .050): placa(l, bloco((x, .330, .000), (.030, .120, .100), (.8, .8)), PEDRA, .006, painel=.012)
    return perna_de(CINZA_P, f, em=0)


PECAS = {"Sensores_Comum": s_comum, "Sensores_Raro": s_raro, "Sensores_Lendario": s_lendario, "Sensores_Coruja": s_coruja, "Sensores_Oraculo": s_oraculo,
         "Nucleo_Comum": n_comum, "Nucleo_Raro": n_raro, "Nucleo_Lendario": n_lendario, "Nucleo_Pulsar": n_pulsar, "Nucleo_Supernova": n_supernova,
         "Asas_Comum": a_comum, "Asas_Raro": a_raro, "Asas_Lendario": a_lendario, "Asas_Falcao": a_falcao, "Asas_Serafim": a_serafim,
         "Pernas_Comum": p_comum, "Pernas_Raro": p_raro, "Pernas_Lendario": p_lendario, "Pernas_Lobo": p_lobo, "Pernas_Colosso": p_colosso}

if __name__ == "__main__":
    DOBRA[0], GRANDE[0] = .42, 6
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    if args and args[0] == "ver":
        from ver_corpo import folha
        n = list(PECAS); zera(); fixo = BASE["Mecha_Blockout"]()
        for i, faixa in enumerate(((0, 5, 10, 15), (1, 6, 11, 16), (2, 7, 12, 17), (3, 8, 13, 18), (4, 9, 14, 19))):
            ps = [p for k in faixa for p in PECAS[n[k]]()]; print([n[k] for k in faixa], "TRIS", sum(p.tris for p in ps)); folha([fixo + ps], "%s/pecas_%d.png" % (args[1], i), vistas=((.62, .12, 1), (-.75, .25, -1)), esc=2.0, larg=520, alt=860)
    else:
        for nome, f in PECAS.items():
            zera(); ps = f()
            for p in ps: no_osso(p)
            salvar_modelo(nome, ps, "Pecas")
