# As 17 armas novas: 9 de tiro e 8 corpo a corpo. Mesmas peças e mesma origem de armas.py (mão na origem, ponta em +Z).
# blender -b -P armas_novas.py -- [ver pasta]
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from armas import *

LAR = "#E89A3C"


# ---------------------------------------------------------------- armas de tiro
def rifle_triade():
    p = Peca("Corpo"); punho(p); corpo_rifle(p, T, .092, -.150, .330); coronha(p, T); pente(p, .200, ACO_E, .22, .130, .030); trilho(p, -.04, .32, .258); alcas(p, 0, .74, .262)
    perfil(p, [(.330, .262), (.640, .262), (.330, .110), (.640, .110)], .096, T, .009, painel=.012); guarda(p, .360, .600, FERRO, .090, .084, .050)
    for y in (.232, .186, .140): cz(p, .640, .840, .015, .014, FERRO, y, 0, 8); boca(p, .90, .019, .070, ACO_E, y, 0, 8)      # três canos em pé
    perfil(p, [(.700, .262), (.745, .262), (.700, .112), (.745, .112)], .050, T, .006)
    for s in (1, -1): placa(p, bloco((s*.049, .186, .480), (.004, .070, .014), r=(30, 0, 0)), LAR, 0); placa(p, bloco((s*.049, .186, .510), (.004, .070, .014), r=(30, 0, 0)), LAR, 0)
    return p, (0, .186, .905)


def rifle_rojao():
    p = Peca("Corpo"); punho(p, MARROM); perfil(p, [(-.160, .245), (.300, .280), (.340, .240), (.340, .100), (.040, .062), (-.150, .110)], .110, OLV, .010, painel=.014); coronha(p, OLV, MARROM, -.150, -.400); trilho(p, -.02, .26, .280); alcas(p, 0, .24, .292)
    cil(p, (-.075, .010, .180), (.075, .010, .180), .115, .115, 14, ACO); cil(p, (-.082, .010, .180), (.082, .010, .180), .070, .070, 12, FERRO)      # tambor de granadas
    for k in range(6): a = k*math.pi/3; cil(p, (-.080, .010 + math.sin(a)*.090, .180 + math.cos(a)*.090), (.080, .010 + math.sin(a)*.090, .180 + math.cos(a)*.090), .014, .014, 6, LATAO)
    cz(p, .340, .700, .062, .062, ACO_E, .185, n=12); cz(p, .690, .800, .078, .078, FERRO, .185, n=12); cz(p, .796, .803, .056, .056, PRETO, .185, n=12); furos(p, .36, .68, .185, .124, 4, .014, .060); bomba_mao(p, .38, .58, MARROM, .110, .110); return p, (0, .185, .805)


def fuzil_corrente():
    p = Peca("Corpo"); punho(p); corpo_rifle(p, ACO, .094, -.150, .330); coronha(p, ACO, FERRO); pente(p, .200, FERRO, .20, .120, .020); trilho(p, -.04, .30, .258); alcas(p, 0, .28, .270)
    for s in (1, -1): perfil(p, [(.330, .245), (.900, .205), (.330, .115), (.900, .150)], .022, FERRO, .004, x=s*.040)                # duas hastes
    for k in range(6): z = .390 + k*.085; r = .066 - k*.005; cz(p, z, z+.034, r, r, LATAO, Y, n=12); cz(p, z+.034, z+.050, r*.7, r*.7, PRETO, Y, n=10)      # bobinas
    cz(p, .34, .94, .016, .016, CIANO, Y, 0, 8, 1)
    for s in (1, -1): perfil(p, [(.880, .205), (.985, .190), (.880, .150), (.985, .172)], .026, ACO, .004, x=s*.040)
    return p, (0, Y, .975)


def metralhadora_brasa():
    p = Peca("Corpo"); y = .195; punho(p, MARROM); perfil(p, [(-.14, .270), (.22, .300), (.36, .275), (.36, .100), (.06, .062), (-.14, .115)], .130, ACO_E, .012, painel=.016); cabo_tras(p, -.31, .18); alca(p, .06, .30, .29, .09)
    for k in range(3): cz(p, .36, .96, .021, .021, FERRO, y + math.sin(2.09*k + 1.57)*.034, math.cos(2.09*k + 1.57)*.034, 8)
    for k in range(6): z = .42 + k*.080; cz(p, z, z+.026, .080, .080, "#8A3B22" if k > 2 else ACO, y, n=12)                      # aletas que esquentam
    cz(p, .94, 1.04, .064, .070, FERRO, y, n=12); cz(p, 1.036, 1.044, .046, .046, "#FF7A1A", y, n=12, em=1)
    cil(p, (.085, .010, .150), (-.085, .010, .150), .100, .100, 14, MARROM); cil(p, (.092, .010, .150), (-.092, .010, .150), .054, .054, 10, FERRO); cinta(p, -.070, .15, .19, -.06, 10); return p, (0, y, 1.045)


def metralhadora_enxame():
    p = Peca("Corpo"); y = .190; punho(p, FERRO); perfil(p, [(-.14, .270), (.30, .300), (.38, .260), (.38, .110), (.05, .062), (-.14, .120)], .150, T, .012, painel=.016); cabo_tras(p, -.30, .18); alca(p, .04, .26, .29, .08)
    for k in range(7):                                         # colmeia de canos
        a = k*math.pi/3; r = 0 if k == 6 else .062; x, h = math.cos(a)*r, y + math.sin(a)*r; cz(p, .38, .860, .027, .027, ACO_E, h, x, 6); cz(p, .855, .864, .017, .017, CIANO, h, x, 6, 1)
    for z in (.44, .64, .82): cz(p, z, z+.036, .104, .104, T, y, n=6)
    for s in (1, -1): placa(p, bloco((s*.078, .235, .120), (.010, .030, .180)), CIANO, 0, 1); placa(p, lamina((s*.070, .270, -.060), (s*.150, .400, -.160), .060, .014, (0, .4, 1), .4), T, .003)      # antenas de guia
    cil(p, (0, -.01, .08), (0, -.01, .30), .076, .076, 10, FERRO); return p, (0, y, .870)


def escopeta_quique():
    p = Peca("Corpo"); base_escopeta(p, OLV, .096, MARROM, MARROM); perfil(p, [(.190, .262), (.560, .255), (.190, .130), (.560, .140)], .104, ACO, .010, painel=.012); bomba_mao(p, .28, .50, MARROM)
    for k in range(3): cz(p, .560 + k*.045, .590 + k*.045, .066 + k*.006, .066 + k*.006, "#C9573A", .200, n=12); cz(p, .590 + k*.045, .606 + k*.045, .056, .056, PRETO, .200, n=12)     # anéis de borracha
    cz(p, .690, .740, .072, .080, ACO_E, .200, n=12); cz(p, .736, .744, .058, .058, PRETO, .200, n=12)
    for k in range(4): cil(p, (.056, .232 - k*.040, .02), (.086, .232 - k*.040, .02), .017, .017, 8, "#C9573A")
    return p, (0, .200, .745)


def escopeta_estilhaco():
    p = Peca("Corpo"); base_escopeta(p, ACO_E, .120, FERRO, ACO); perfil(p, [(.180, .285), (.640, .300), (.180, .105), (.640, .090)], .140, ACO, .012, painel=.016); perfil(p, [(.620, .310), (.720, .322), (.620, .080), (.720, .066)], .200, FERRO, .014)      # boca larga
    for x in (-.060, 0, .060):
        for h in (.250, .195, .140): cz(p, .715, .726, .026, .026, PRETO, h, x, 6); cz(p, .715, .728, .012, .012, "#FF7A1A", h, x, 6, 1)
    bomba_mao(p, .26, .48, FERRO, .076, .130)
    for s in (1, -1):
        for k in range(3): placa(p, bloco((s*.072, .200, .50 + k*.034), (.004, .080, .014), r=(30, 0, 0)), LAR, 0)
    return p, (0, .195, .732)


def precisao_farol():
    p = Peca("Corpo"); corpo_preciso(p); pente(p, .200, FERRO, .14, .120, .010); luneta(p, .12, .335, .34, .042); perfil(p, [(.380, .262), (1.120, .236), (.380, .116), (1.120, .136)], .088, T, .009, painel=.012); guarda(p, .420, .680, FERRO, .092, .082, .050)
    for k in range(4): z = .56 + k*.150; placa(p, bloco((0, .252 - k*.006, z), (.034, .014, .090)), CIANO, 0, 1)
    cz(p, 1.12, 1.30, .026, .024, FERRO)
    for r, z in ((.062, 1.30), (.074, 1.36), (.062, 1.42)): p.anel((0, Y, z), (0, 0, 1), r, r*.72, .030, 14, ACO, PRETO)       # anéis da lente
    for a in range(3): q = 2.09*a + .52; cil(p, (math.cos(q)*.058, Y + math.sin(q)*.058, 1.27), (math.cos(q)*.058, Y + math.sin(q)*.058, 1.44), .009, .009, 6, FERRO)
    cz(p, 1.34, 1.40, .030, .020, CIANO, em=1); return p, (0, Y, 1.44)


def canhao_eclipse():
    p = Peca("Corpo"); VO, OU = "#0A0B10", "#F2F5F7"; FIO[VO] = OU; corpo_preciso(p, VO, .118, False); perfil(p, [(-.150, .250), (-.360, .280), (-.480, .240), (-.480, .010), (-.360, .020), (-.300, .110), (-.150, .130)], .110, VO, .012); perfil(p, [(-.465, .250), (-.500, .245), (-.500, 0), (-.470, 0)], .114, FERRO, .006)
    for s in (1, -1): perfil(p, [(.360, Y+s*.050), (.360, Y+s*.120), (.760, Y+s*.170), (1.240, Y+s*.110), (1.240, Y+s*.070), (.760, Y+s*.090)], .110, VO, .010)
    for s in (1, -1): perfil(p, [(.480, .215), (1.120, .205), (.480, .135), (1.120, .145)], .018, FERRO, .003, x=s*.058)
    b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=2, radius=.066)
    for v in b.verts: v.co += V(0, Y, .780)
    p._junta(b, NEFERIUM, 0, tom=False)
    for k in range(24):                                        # coroa do eclipse
        a, c = 2*math.pi*k/24, 2*math.pi*(k+1)/24
        placa(p, [(math.cos(t)*r, Y + math.sin(t)*r, .780 + h) for t in (a, c) for r in (.080, .094) for h in (-.006, .006)], OU, 0, 1)
        placa(p, [(math.cos(t)*r, Y + math.sin(t)*r, 1.250 + h) for t in (a, c) for r in (.050, .066) for h in (-.012, .012)], OU, 0, 1)
    cz(p, .84, 1.24, .022, .022, PRETO); luneta(p, .10, .340, .28, .036); return p, (0, Y, 1.27)


# ---------------------------------------------------------------- corpo a corpo
def cabo(p, z0, z1, cor=FERRO, r=.030, y=0):
    cz(p, z0, z1, r, r, cor, y, n=8)
    for k in range(int((z1-z0)/.05)): cz(p, z0 + .010 + k*.05, z0 + .030 + k*.05, r*1.14, r*1.14, PRETO, y, n=8)


def espada_alvorada():
    p = Peca("Corpo"); cabo(p, -.200, .110); cz(p, -.245, -.200, .040, .046, ACO, 0, n=8); perfil(p, [(.100, .150), (.170, .110), (.170, -.110), (.100, -.150), (.140, 0)], .076, T, .010, painel=.010); perfil(p, [(.150, .075), (.300, .060), (.300, -.060), (.150, -.075)], .058, FERRO, .008)
    perfil(p, [(.280, .085), (1.300, .070), (1.560, -.060), (1.300, -.050), (.280, -.055)], .034, T, .008, painel=.016)
    perfil(p, [(.300, -.054), (1.310, -.050), (1.560, -.062), (1.310, -.080), (.300, -.086)], .016, CIANO, 0, em=0) if False else placa(p, [(x, y, z) for z, y in ((.300, -.056), (1.320, -.050), (1.565, -.062), (1.320, -.084), (.300, -.088)) for x in (.006, -.006)], CIANO, 0, 1)      # fio aceso
    for k in range(3): placa(p, bloco((0, .020, .420 + k*.17), (.040, .022, .100)), PRETO, 0)
    return p, (0, 0, 1.55)


def serra_desmanche():
    p = Peca("Corpo"); punho(p, MARROM); perfil(p, [(-.160, .250), (.220, .270), (.300, .200), (.300, .070), (.040, .055), (-.160, .090)], .150, "#B4632E", .014, painel=.016); alca(p, -.02, .22, .260, .10); cil(p, (.075, .165, .02), (.115, .165, .02), .060, .060, 12, FERRO); cil(p, (-.075, .165, .02), (-.120, .165, .02), .050, .040, 10, ACO_E)
    perfil(p, [(.260, .235), (1.260, .235), (1.350, .165), (1.260, .095), (.260, .095)], .030, ACO, .006, painel=.018)
    for k in range(13):                                        # dentes em volta da barra
        z = .33 + k*.075
        for s in (1, -1): perfil(p, [(z, Y-.01 + s*.068), (z+.050, Y-.01 + s*.068), (z+.052, Y-.01 + s*.112)], .034, FERRO, .002)
    for a in (-50, -15, 20, 55): q = math.radians(a); z, y = 1.262 + math.cos(q)*.085, .165 + math.sin(q)*.085; cil(p, (0, y, z), (0, y + math.sin(q)*.045, z + math.cos(q)*.045), .024, .004, 5, FERRO)
    for k in range(4): placa(p, bloco((0, .165, .42 + k*.20), (.036, .040, .090)), PRETO, 0)
    return p, (0, .165, 1.38)


def adagas_gemeas():
    p = Peca("Corpo"); cabo(p, -.120, .100); perfil(p, [(.080, .060), (.200, .080), (.200, -.080), (.080, -.060)], .240, T, .012, painel=.012)
    for s in (1, -1):
        perfil(p, [(.180, .050), (.760, .034), (.960, -.052), (.740, -.046), (.180, -.040)], .024, ACO, .006, x=s*.085, painel=.012)
        placa(p, [(s*.085 + x, y, z) for z, y in ((.200, -.040), (.740, -.046), (.965, -.054), (.740, -.072), (.200, -.066)) for x in (.005, -.005)], CIANO, 0, 1)
        placa(p, lamina((s*.110, 0, .130), (s*.175, .020, -.110), .060, .018, (0, 1, 0), .3), FERRO, .004)
    return p, (0, 0, .95)


def lanca_meteoro():
    p = Peca("Corpo"); cz(p, -.800, 1.180, .024, .024, FERRO, 0, n=8); cabo(p, -.140, .140, MARROM, .030); cz(p, -.880, -.800, .012, .040, ACO, 0, n=8)
    for z in (-.42, .52, .98): cz(p, z, z+.070, .036, .036, T, 0, n=8)
    for s in (1, -1): placa(p, lamina((0, s*.030, 1.170), (0, s*.190, 1.000), .100, .024, (1, 0, 0), .2), T, .005); cil(p, (0, s*.085, 1.000), (0, s*.095, .860), .032, .020, 8, ACO_E); cil(p, (0, s*.096, .866), (0, s*.098, .850), .017, .017, 8, "#FF7A1A", 1)      # propulsores
    perfil(p, [(1.120, .060), (1.260, .095), (1.780, 0), (1.260, -.095), (1.120, -.060)], .040, T, .008, painel=.014); placa(p, [(x, y, z) for z, y in ((1.24, .030), (1.62, 0), (1.24, -.030)) for x in (.024, -.024)], CIANO, 0, 1); return p, (0, 0, 1.77)


def martelo_bigorna():
    p = Peca("Corpo"); cz(p, -.420, 1.060, .030, .030, ACO_E, 0, n=8); cabo(p, -.150, .150, MARROM, .038); cz(p, -.480, -.420, .044, .050, FERRO, 0, n=8); perfil(p, [(.86, .070), (1.00, .110), (1.00, -.110), (.86, -.070)], .110, FERRO, .010)
    perfil(p, [(.980, .270), (1.280, .270), (1.300, .120), (1.300, -.200), (1.260, -.330), (1.000, -.330), (.960, -.200), (.960, .120)], .210, ACO, .018, painel=.022); perfil(p, [(.950, -.300), (1.310, -.300), (1.330, -.390), (.930, -.390)], .250, FERRO, .014)      # face de bater
    perfil(p, [(1.020, .260), (1.240, .260), (1.190, .430), (1.070, .430)], .120, FERRO, .012); cil(p, (0, .420, 1.130), (0, .460, 1.130), .046, .040, 10, PRETO); cil(p, (0, .455, 1.130), (0, .466, 1.130), .030, .030, 10, "#FF7A1A", 1)
    for s in (1, -1):
        for k in range(3): placa(p, bloco((s*.107, -.130 + k*.090, 1.130), (.006, .040, .200)), LAR if k == 1 else PRETO, 0)
    return p, (0, 0, 1.30)


def foice_carga():
    p = Peca("Corpo"); cz(p, -.620, 1.200, .025, .025, FERRO, 0, n=8); cabo(p, -.140, .140, MARROM, .031); cz(p, -.680, -.620, .016, .036, ACO, 0, n=8); perfil(p, [(1.080, .110), (1.300, .090), (1.300, -.090), (1.080, -.070)], .080, T, .010, painel=.012)
    A = [(1.250, .060), (1.330, -.220), (1.270, -.480), (1.080, -.700), (.840, -.830)]; B = [(1.110, -.060), (1.180, -.220), (1.140, -.420), (1.010, -.610), (.830, -.834)]      # lâmina curva em gomos
    for k in range(4): perfil(p, [A[k], A[k+1], B[k], B[k+1]], .030, T, .004); placa(p, [(x, y, z) for z, y in (B[k], B[k+1], (B[k][0]-.022, B[k][1]-.004), (B[k+1][0]-.018, B[k+1][1]+.004)) for x in (.006, -.006)], CIANO, 0, 1)
    perfil(p, [(1.260, .080), (1.420, .200), (1.300, -.020)], .036, ACO, .006); cil(p, (-.050, 0, 1.190), (.050, 0, 1.190), .050, .050, 10, FERRO); return p, (0, -.35, 1.28)


def estaca_hidraulica():
    p = Peca("Corpo"); punho(p, FERRO); perfil(p, [(-.360, .270), (.340, .290), (.420, .240), (.420, .080), (.040, .060), (-.360, .090)], .190, ACO, .016, painel=.020); alca(p, .06, .30, .285, .09)
    for s in (1, -1): cil(p, (s*.110, .180, -.340), (s*.110, .180, .300), .034, .034, 10, ACO_E); cil(p, (s*.110, .180, .300), (s*.110, .180, .420), .020, .020, 8, LATAO); placa(p, bloco((s*.098, .110, .020), (.008, .040, .300)), LAR, 0)
    cz(p, .420, .560, .090, .084, FERRO, .175, n=12); cz(p, .560, .980, .046, .046, ACO_E, .175, n=10); cz(p, .980, 1.050, .062, .062, FERRO, .175, n=10); cz(p, 1.050, 1.420, .052, .002, T, .175, n=8)      # estaca
    for k in range(4): cz(p, .60 + k*.09, .63 + k*.09, .056, .056, PRETO, .175, n=10)
    cil(p, (0, .285, -.300), (0, .400, -.330), .034, .030, 8, FERRO); cil(p, (0, .395, -.330), (0, .404, -.332), .020, .020, 8, PRETO); return p, (0, .175, 1.41)


def cabo_reboque():
    p = Peca("Corpo"); cabo(p, -.180, .120, MARROM, .036); cz(p, -.240, -.180, .050, .050, FERRO, 0, n=10); cz(p, .110, .230, .056, .046, T, 0, n=10); cz(p, .225, .236, .034, .034, "#F2F5F7", 0, n=10, em=1)
    for k in range(9):                                         # elos do cabo
        z = .280 + k*.105
        if k % 2: perfil(p, [(z-.060, .030), (z+.060, .030), (z+.060, .014), (z-.060, .014)], .022, ACO_E, .003); perfil(p, [(z-.060, -.030), (z+.060, -.030), (z+.060, -.014), (z-.060, -.014)], .022, ACO_E, .003)
        else:
            for s in (1, -1): placa(p, bloco((s*.022, 0, z), (.016, .022, .124)), ACO, .003)
        placa(p, bloco((0, 0, z), (.012, .012, .110)), "#F2F5F7", 0, 1)
    cz(p, 1.200, 1.300, .050, .066, "#0A0B10", 0, n=8)
    for k in range(3):                                         # garra de três pontas
        a = 2.094*k + 1.57; u = V(math.cos(a), math.sin(a), 0); n = V(-math.sin(a), math.cos(a), 0); z = V(0, 0, 1)
        placa(p, lamina(u*.050 + z*1.280, u*.190 + z*1.400, .070, .034, n, .7), T, .005); placa(p, lamina(u*.185 + z*1.385, u*.050 + z*1.600, .064, .030, n, .1), T, .005)
    return p, (0, 0, 1.58)


NOVAS = {f.__name__: f for f in (rifle_triade, rifle_rojao, fuzil_corrente, metralhadora_brasa, metralhadora_enxame, escopeta_quique, escopeta_estilhaco, precisao_farol, canhao_eclipse, espada_alvorada, serra_desmanche, adagas_gemeas, lanca_meteoro, martelo_bigorna, foice_carga, estaca_hidraulica, cabo_reboque)}


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    if args and args[0] == "ver":
        from ver_corpo import folha
        zera(); ls = []
        for n, f in NOVAS.items(): p, c = f(); print("%-22s tris %5d ponta %.3f" % (n, p.tris, max(v.z for v in p.v))); p.v = [v - V(0, 0, .5) for v in p.v]; ls.append([p])
        for i in range(0, 17, 6): folha(ls[i:i+6], "%s/novas_%d.png" % (args[1], i//6), vistas=((-1, .08, 0), (-.75, .35, .8)), esc=2.7, larg=760, alt=300, meio=.05)
    else:
        for n, f in NOVAS.items(): zera(); p, c = f(); salvar_modelo(arquivo(n), [p], "Armas", {"Cano": c})
