# As 17 armas dos concepts C04, C05 e C06, a torreta e a bomba.
# Origem = empunhadura, cano em +Z, vazio "Cano" na ponta. Mesmo tamanho das armas antigas: a mira e a mão não mudam.
# blender -b -P armas.py -- [ver pasta]
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from corpo import *

OLV, OLV_E, MARROM, ACO, ACO_E, LATAO, FERRO, AREIA = "#6B7359", "#525A45", "#6E5240", "#6F757D", "#4E545C", "#C09A4A", "#3A4048", "#9A958B"
Y = .175                                                    # altura do cano


def perfil(p, zy, w, cor, ch=.006, painel=0, topo=1.0, x=0):
    """Silhueta de lado (z, y) com espessura w. topo = largura relativa na parte de cima."""
    ys = [a[1] for a in zy]; a, b = min(ys), max(ys); placa(p, [(x + s*w/2*(1 + (topo-1)*(y-a)/max(b-a, 1e-6)), y, z) for z, y in zy for s in (1, -1)], cor, ch, painel=painel)


def cz(p, z0, z1, r0, r1, cor, y=Y, x=0, n=10, em=0): cil(p, (x, y, z0), (x, y, z1), r0, r1, n, cor, em)
def punho(p, cor=FERRO):
    perfil(p, [(.045, .070), (-.050, .070), (-.020, -.150), (-.105, -.150), (-.110, -.120), (-.010, -.130)], .062, cor, .010)
    for k in range(3): perfil(p, [(-.030 - k*.018, .000 - k*.040), (.020 - k*.018, .000 - k*.040), (-.034 - k*.018, -.012 - k*.040), (.016 - k*.018, -.012 - k*.040)], .068, PRETO, 0)
    perfil(p, [(.050, .010), (.120, .030), (.120, .018), (.050, -.004)], .020, cor, .002); perfil(p, [(.112, .070), (.126, .070), (.112, .016), (.126, .020)], .020, cor, .002); perfil(p, [(.070, .070), (.084, .070), (.076, .020), (.086, .024)], .012, PRETO, 0)     # guarda-mato e gatilho


def pente(p, z=.200, cor=ACO_E, comp=.24, larg=.110, inc=.040):
    perfil(p, [(z-larg/2, .080), (z+larg/2, .080), (z-larg/2+inc, .080-comp), (z+larg/2+inc, .080-comp+.018)], .058, cor, .007)
    for k in (-.028, 0, .028): perfil(p, [(z+k-.004, .050), (z+k+.006, .050), (z+k-.004+inc*.8, .105-comp), (z+k+.006+inc*.8, .105-comp)], .064, PRETO, 0)


def coronha(p, cor, apoio=FERRO, z=-.150, fim=-.420):
    """Coronha vazada: barra de cima, chapa de ombro e diagonal."""
    perfil(p, [(z, .215), (z, .160), (fim+.03, .225), (fim+.03, .165)], .056, cor, .006); perfil(p, [(fim+.045, .235), (fim, .235), (fim, -.020), (fim+.045, .010)], .064, cor, .007)
    perfil(p, [(z+.005, .165), (z-.050, .165), (fim+.05, .015), (fim+.05, .055)], .040, cor, .005); perfil(p, [(z-.040, .245), (z-.060, .212), (fim+.05, .250), (fim+.04, .215)], .066, apoio, .006)
    perfil(p, [(fim+.004, .240), (fim-.014, .236), (fim-.014, -.024), (fim+.004, -.026)], .070, PRETO, .004)


def trilho(p, z0, z1, y, cor=FERRO):
    perfil(p, [(z0, y), (z1, y), (z0, y+.014), (z1, y+.014)], .040, cor, .002); n = int((z1-z0)/.034)
    for k in range(n): a = z0 + .008 + k*(z1-z0-.01)/n; perfil(p, [(a, y+.012), (a+.017, y+.012), (a, y+.026), (a+.017, y+.026)], .044, cor, 0)


def alcas(p, z0, z1, y):
    perfil(p, [(z0-.030, y), (z0+.030, y), (z0-.012, y+.050), (z0+.020, y+.050)], .036, FERRO, .004); cil(p, (-.024, y+.034, z0), (.024, y+.034, z0), .016, .016, 8, ACO_E); perfil(p, [(z1-.018, y), (z1+.018, y), (z1-.006, y+.052), (z1+.006, y+.052)], .016, FERRO, .002)


def corpo_rifle(p, cor, w=.088, z0=-.160, z1=.330, alto=.262):
    perfil(p, [(z0, .235), (z0+.04, alto), (z1, alto), (z1, .110), (z1-.05, .062), (.040, .062), (z0+.02, .110), (z0, .150)], w, cor, .009, painel=.012, topo=.86)
    for s in (1, -1): placa(p, bloco((s*w*.47, .198, .140), (.008, .036, .130)), PRETO, .002); placa(p, bloco((s*w*.50, .200, .110), (.008, .018, .060)), ACO, .002); cil(p, (s*w*.48, .120, .020), (s*w*.53, .120, .020), .014, .014, 8, FERRO)


def furos(p, z0, z1, y, w, n, r=.013, comp=.05):
    for s in (1, -1):
        for k in range(n):
            z = z0 + (k+.5)*(z1-z0)/n; placa(p, [(s*(w/2 + d), y + a, z + b) for d in (-.004, .0025) for a, b in ((r, -comp/2+r), (r, comp/2-r), (-r, -comp/2+r), (-r, comp/2-r), (0, comp/2), (0, -comp/2))], PRETO, 0)


def boca(p, z, r=.026, comp=.110, cor=FERRO, y=Y, x=0, n=10):
    cz(p, z-comp, z, r*.86, r, cor, y, x, n); cz(p, z-.004, z+.002, r*.62, r*.62, PRETO, y, x, n)
    for k in range(3):
        for s in (1, -1): placa(p, bloco((x + s*r*.92, y, z - comp*(.25 + k*.24)), (r*.22, r*.70, comp*.13)), PRETO, 0)


def guarda(p, z0, z1, cor, y=.105, w=.080, h=.060):
    perfil(p, [(z0, y+h/2), (z1, y+h/2), (z0+.015, y-h/2), (z1-.030, y-h/2)], w, cor, .008)
    for k in range(5): a = z0 + .03 + k*(z1-z0-.06)/5; perfil(p, [(a, y+h*.2), (a+.014, y+h*.2), (a+.008, y-h*.55), (a+.022, y-h*.55)], w*1.05, PRETO, 0)


# ---------------------------------------------------------------- C04: rifles
def rifle_padrao():
    p = Peca("Corpo"); punho(p); corpo_rifle(p, T); coronha(p, T); pente(p); trilho(p, -.06, .70, .258); alcas(p, -.02, .68, .270)
    perfil(p, [(.330, .250), (.700, .250), (.330, .140), (.700, .140), (.33, .120), (.68, .126)], .078, T, .008, painel=.010); furos(p, .36, .68, .215, .078, 4); furos(p, .36, .68, .172, .078, 4); guarda(p, .360, .640, FERRO)
    cz(p, .700, .860, .020, .018, FERRO); cz(p, .690, .740, .014, .014, ACO_E, .235); boca(p, .94); return p, (0, Y, .945)


def rifle_batedor():
    p = Peca("Corpo"); punho(p, AREIA); corpo_rifle(p, FERRO, .080, -.130, .270); pente(p, .170, ACO, .18, .100, .030); trilho(p, -.05, .60, .258); alcas(p, .02, .575, .270); perfil(p, [(-.13, .200), (-.13, .185), (-.38, .215), (-.38, .200)], .034, FERRO, .003); perfil(p, [(-.13, .130), (-.13, .115), (-.38, .020), (-.38, .035)], .034, FERRO, .003); perfil(p, [(-.360, .235), (-.400, .235), (-.390, -.010), (-.360, .010)], .056, FERRO, .006)
    perfil(p, [(.270, .250), (.600, .250), (.270, .125), (.600, .125)], .070, ACO_E, .008)
    for s in (1, -1):                                          # treliça clara por cima
        for k in range(4): a = .285 + k*.078; placa(p, lamina((s*.038, .240, a), (s*.038, .140, a+.070), .012, .008, (1, 0, 0), 1), T, 0); placa(p, lamina((s*.038, .140, a), (s*.038, .240, a+.070), .012, .008, (1, 0, 0), 1), T, 0)
    cz(p, .600, .740, .017, .016, ACO); boca(p, .82, .024, .10); perfil(p, [(.40, .125), (.45, .125), (.40, .05), (.435, .05)], .034, FERRO, .005); return p, (0, Y, .825)


def rifle_martelo():
    p = Peca("Corpo"); punho(p, MARROM); corpo_rifle(p, ACO, .104, -.170, .330, .285); coronha(p, ACO, MARROM, -.160, -.440); pente(p, .200, FERRO, .27, .135, .030); trilho(p, -.02, .32, .282); alcas(p, 0, .73, .285)
    perfil(p, [(.330, .280), (.760, .280), (.330, .110), (.760, .110)], .112, ACO, .012, painel=.012)
    for y in (.245, .200, .155): furos(p, .35, .74, y, .112, 6, .013, .048)
    guarda(p, .360, .640, FERRO, .092, .096); cz(p, .760, .900, .026, .024, FERRO); perfil(p, [(.900, .215), (1.02, .215), (.900, .135), (1.02, .135)], .084, FERRO, .010); furos(p, .905, 1.01, Y, .084, 2, .020, .042); cz(p, 1.012, 1.024, .022, .022, PRETO); return p, (0, Y, 1.03)


def rifle_aurora():
    p = Peca("Corpo"); punho(p); corpo_rifle(p, T, .092, -.150, .400); coronha(p, T); pente(p); trilho(p, -.04, .30, .258); alcas(p, 0, .86, .262)
    perfil(p, [(.300, .286), (.900, .286), (.300, .262), (.900, .262)], .036, FERRO, .003); placa(p, bloco((0, .288, .620), (.028, .012, .500)), CIANO, 0, 1)      # fita de luz
    for s in (1, -1): placa(p, bloco((s*.047, .245, .260), (.004, .010, .160)), CIANO, 0, 1)
    for x, y in ((0, .240), (-.034, .165), (.034, .165)): cz(p, .400, .950, .024, .024, ACO_E, y, x, 8); boca(p, 1.00, .026, .07, FERRO, y, x)
    perfil(p, [(.840, .278), (.890, .278), (.840, .130), (.890, .130)], .120, T, .010); guarda(p, .420, .700, FERRO, .118, .080, .044); return p, (0, .19, 1.005)


def fuzil_nfs():
    p = Peca("Corpo"); punho(p); corpo_rifle(p, T, .094, -.160, .340, .255); coronha(p, T); pente(p); cz(p, .330, .520, .052, .050, FERRO)
    for k in range(5): cz(p, .345 + k*.034, .360 + k*.034, .058, .058, PRETO)
    perfil(p, [(-.10, .255), (-.07, .330), (.30, .330), (.40, .270), (-.05, .300), (.28, .300)][:4], .040, T, .006); perfil(p, [(-.03, .262), (.26, .262), (.0, .312), (.25, .312)], .044, PRETO, 0); trilho(p, -.03, .27, .328)
    for s in (1, -1):                                          # dois garfos que se fecham na ponta
        y = lambda d: Y + s*d
        perfil(p, [(.340, y(.045)), (.340, y(.105)), (.540, y(.178)), (.760, y(.170)), (.560, y(.108)), (.480, y(.060))], .084, T, .007, painel=.012); perfil(p, [(.640, y(.176)), (.640, y(.112)), (.780, y(.160)), (1.02, y(.062)), (1.02, y(.046)), (.800, y(.074))], .070, T, .006, painel=.010); perfil(p, [(.700, y(.106)), (.980, y(.052)), (.720, y(.092)), (.960, y(.044))], .034, FERRO, .002)
    b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=2, radius=.072)
    for v in b.verts: v.co += V(0, Y, .640)
    p._junta(b, NEFERIUM, 0, tom=False)                        # esfera de vazio
    for k in range(20):                                        # anel de contenção de pé e anel deitado
        a, c = 2*math.pi*k/20, 2*math.pi*(k+1)/20
        placa(p, [(math.cos(t)*r, Y + math.sin(t)*r, .640 + h) for t in (a, c) for r in (.098, .112) for h in (-.007, .007)], BORDA, 0, 1)
    return p, (0, Y, 1.03)


# ---------------------------------------------------------------- C05: metralhadoras e escopetas
def rotativo(p, x, y, z0, z1, r=.060, n=6, cor=ACO_E):
    for k in range(n): a = 2*math.pi*k/n; cz(p, z0, z1, r*.30, r*.30, cor, y + math.sin(a)*r*.68, x + math.cos(a)*r*.68, 6); cz(p, z1-.002, z1+.003, r*.19, r*.19, PRETO, y + math.sin(a)*r*.68, x + math.cos(a)*r*.68, 6)
    cz(p, z0, z1-.03, r*.32, r*.32, PRETO, y, x, 6)
    for f in (.04, .48, .93): z = z0 + (z1-z0)*f; cz(p, z-.018, z+.018, r*1.08, r*1.08, ACO, y, x, 12)


def alca(p, z0, z1, y, h=.10):
    cil(p, (0, y+h, z0+.02), (0, y+h, z1-.02), .018, .018, 8, MARROM)
    for z, d in ((z0, .03), (z1, -.03)): perfil(p, [(z-.012, y), (z+.012, y), (z+d-.012, y+h+.012), (z+d+.012, y+h+.012)], .030, FERRO, .003)


def cabo_tras(p, z=-.30, y=.17):
    perfil(p, [(-.12, y+.03), (-.12, y-.03), (z, y+.02), (z, y-.03)], .070, FERRO, .006); perfil(p, [(z+.01, y+.09), (z-.03, y+.09), (z-.05, y-.09), (z-.01, y-.10)], .036, MARROM, .008)
    for s in (y+.085, y-.090): perfil(p, [(z+.05, s+.012), (z-.04, s+.012), (z+.05, s-.010), (z-.05, s-.010)], .030, FERRO, .003)


def cinta(p, x, z, y0, y1, n=14):
    """Fita de munição pendurada em curva, da arma até o tambor."""
    for k in range(n): t = k/(n-1); c = V(x - .135*math.sin(math.pi*t), y0 + (y1-y0)*t, z); r = (0, 0, 65*math.cos(math.pi*t)); placa(p, bloco(c, (.020, .024, .100), r=r), LATAO, .003); placa(p, bloco(c, (.024, .012, .030), r=r), FERRO, 0)


def metralhadora():
    p = Peca("Corpo"); y = .20; punho(p, FERRO); rotativo(p, 0, y, .33, 1.15, .078, 6); perfil(p, [(-.13, .28), (.18, .31), (.33, .29), (.33, .10), (.06, .06), (-.13, .12)], .150, ACO, .012, painel=.016); alca(p, .10, .34, .30); cabo_tras(p, -.30, .19)
    cil(p, (.02, .00, .16), (.16, .00, .16), .085, .085, 14, ACO); cil(p, (.158, .00, .16), (.168, .00, .16), .060, .060, 14, ACO_E); cinta(p, -.075, .16, .20, -.10); return p, (0, y, 1.16)


def metralhadora_diluvio():
    p = Peca("Corpo"); y = .20; punho(p, FERRO)
    for s in (1, -1): rotativo(p, s*.088, y, .34, 1.12, .070, 6)
    perfil(p, [(-.12, .28), (.30, .30), (.36, .27), (.36, .12), (.06, .07), (-.12, .12)], .260, ACO, .012, painel=.018); cabo_tras(p, -.29, .19); alca(p, .06, .30, .29, .08)
    for k in range(6): placa(p, bloco((.150, .235 - k*.022, .06), (.080, .012, .240)), OLV if k % 2 else OLV_E, .003)
    placa(p, bloco((.150, .180, .06), (.066, .140, .225)), OLV_E, .006); cil(p, (0, -.01, .10), (0, -.01, .30), .070, .070, 12, OLV); return p, (0, y, 1.13)


def metralhadora_rolo():
    p = Peca("Corpo"); punho(p, MARROM); perfil(p, [(-.15, .245), (.38, .265), (.38, .100), (.04, .062), (-.15, .120)], .096, ACO, .010, painel=.014); cabo_tras(p, -.31, .18); alca(p, .08, .33, .25, .10)
    cil(p, (-.085, .020, .230), (.085, .020, .230), .150, .150, 18, ACO); cil(p, (-.096, .020, .230), (.096, .020, .230), .112, .112, 18, ACO_E); cil(p, (-.102, .020, .230), (.102, .020, .230), .040, .040, 10, ACO)
    for k in range(6): a = k*math.pi/3; cil(p, (-.100, .020 + math.sin(a)*.128, .230 + math.cos(a)*.128), (.100, .020 + math.sin(a)*.128, .230 + math.cos(a)*.128), .010, .010, 6, FERRO)
    cz(p, .38, .92, .050, .046, ACO, n=12); furos(p, .42, .90, Y, .092, 5, .011, .070); cz(p, .92, .98, .034, .034, FERRO); boca(p, 1.12, .042, .14); cz(p, .38, .86, .020, .020, ACO_E, .100); cz(p, .82, .90, .028, .028, FERRO, .100); return p, (0, Y, 1.125)


def metralhadora_vespa():
    p = Peca("Corpo"); punho(p, MARROM); corpo_rifle(p, ACO, .090, -.150, .330); trilho(p, -.04, .30, .258); alcas(p, .0, .26, .272); coronha(p, OLV, OLV_E, -.150, -.400); cil(p, (-.060, .000, .210), (.060, .000, .210), .100, .100, 14, ACO_E); cil(p, (-.066, .000, .210), (.066, .000, .210), .060, .060, 14, FERRO)
    perfil(p, [(.260, .280), (.420, .300), (.820, .240), (.880, .200), (.860, .140), (.330, .130)], .104, AREIA, .010, painel=.016, topo=.6); perfil(p, [(.500, .150), (.560, .150), (.600, .100), (.660, .100)], .110, OLV_E, .004); cz(p, .33, .78, .026, .026, ACO_E, .100); cz(p, .76, .86, .032, .032, FERRO, .100); cz(p, .860, .980, .024, .024, FERRO, .190); boca(p, 1.06, .030, .12, y=.190); return p, (0, .19, 1.065)


def base_escopeta(p, cor=ACO, w=.088, cabo=MARROM, apoio=OLV):
    punho(p, cabo); perfil(p, [(-.150, .215), (-.08, .255), (.200, .262), (.200, .080), (.040, .062), (-.130, .110)], w, cor, .009, painel=.013); perfil(p, [(-.140, .200), (-.140, .140), (-.240, .215), (-.240, .165)], .050, FERRO, .005); perfil(p, [(-.230, .235), (-.230, .165), (-.420, .240), (-.420, .165)], .064, apoio, .008); perfil(p, [(-.375, .245), (-.430, .245), (-.430, -.010), (-.390, .010)], .060, FERRO, .007); perfil(p, [(-.150, .150), (-.180, .150), (-.390, .020), (-.390, .055)], .034, FERRO, .004); trilho(p, -.05, .18, .258)


def bomba_mao(p, z0, z1, cor, y=.085, w=.104): guarda(p, z0, z1, cor, y, w, .086)


def escopeta():
    p = Peca("Corpo"); base_escopeta(p)
    for s in (1, -1): cz(p, .200, .700, .036, .036, ACO_E, .205, s*.037, 10); cz(p, .690, .704, .042, .042, FERRO, .205, s*.037, 10); cz(p, .698, .708, .027, .027, PRETO, .205, s*.037, 10)
    cz(p, .200, .620, .032, .032, ACO_E, .120); cz(p, .610, .660, .038, .038, FERRO, .120); bomba_mao(p, .28, .52, MARROM); perfil(p, [(.20, .238), (.69, .238), (.20, .248), (.69, .248)], .014, FERRO, 0)
    for s in (1, -1):
        for k in range(4): z = -.05 + k*.050; cil(p, (s*.058, .235, z), (s*.058, .165, z), .019, .019, 8, "#A9432F"); cil(p, (s*.058, .170, z), (s*.058, .140, z), .021, .021, 8, LATAO)
    return p, (0, .205, .71)


def escopeta_avalanche():
    p = Peca("Corpo"); base_escopeta(p); cil(p, (0, .160, .070), (0, .160, .235), .100, .100, 12, ACO)
    for k in range(6): a = math.pi/6 + k*math.pi/3; cil(p, (math.cos(a)*.070, .160 + math.sin(a)*.070, .066), (math.cos(a)*.070, .160 + math.sin(a)*.070, .240), .031, .031, 8, ACO_E)
    cz(p, .235, .600, .050, .050, ACO_E, .205, n=12); bomba_mao(p, .32, .55, OLV); cz(p, .235, .600, .030, .030, ACO_E, .110); perfil(p, [(.560, .270), (.680, .280), (.760, .262), (.740, .150), (.640, .090), (.560, .110)], .130, ACO, .012, painel=.014)
    for s in (1, -1): placa(p, bloco((s*.066, .185, .650), (.004, .060, .014), r=(35, 0, 0)), "#E89A3C", 0)
    cz(p, .745, .766, .042, .042, PRETO, .205, n=12); return p, (0, .205, .77)


def escopeta_dupla():
    p = Peca("Corpo"); base_escopeta(p, w=.120); perfil(p, [(.180, .275), (.700, .275), (.180, .115), (.700, .115)], .130, ACO, .012, painel=.014); perfil(p, [(.680, .290), (.770, .290), (.680, .100), (.770, .100)], .180, ACO, .020)
    for sx in (1, -1):
        for sy in (1, -1): cz(p, .765, .778, .037, .037, ACO_E, .195 + sy*.044, sx*.044, 12); cz(p, .772, .782, .028, .028, PRETO, .195 + sy*.044, sx*.044, 12)
    for s in (1, -1):
        for k in range(3): placa(p, bloco((s*.066, .205, .56 + k*.030), (.004, .050, .012), r=(30, 0, 0)), "#E89A3C", 0)
    bomba_mao(p, .28, .50, OLV, .080, .120); return p, (0, .195, .785)


def escopeta_rajada():
    p = Peca("Corpo"); base_escopeta(p, AREIA); pente(p, .130, ACO_E, .27, .130, .010); perfil(p, [(.200, .255), (.600, .250), (.200, .140), (.600, .145)], .080, AREIA, .008, painel=.012); furos(p, .22, .59, .205, .080, 6, .012, .045); bomba_mao(p, .30, .52, OLV, .100, .092); cz(p, .600, .660, .030, .030, FERRO, .195); boca(p, .78, .038, .13, y=.195); cz(p, .55, .68, .026, .026, ACO_E, .115); trilho(p, .18, .58, .250); return p, (0, .195, .785)


# ---------------------------------------------------------------- C06: precisão
def luneta(p, z=.14, y=.330, L=.30, r=.036):
    cz(p, z-L*.30, z+L*.30, r*.72, r*.72, FERRO, y); cz(p, z+L*.24, z+L*.55, r*.8, r*1.15, FERRO, y, n=12); cz(p, z+L*.545, z+L*.56, r*.95, r*.95, CIANO, y, n=12, em=1); cz(p, z-L*.5, z-L*.24, r, r*.8, FERRO, y, n=12); cil(p, (0, y, z), (0, y+.055, z), .018, .018, 8, FERRO); cil(p, (.0, y, z), (.052, y, z), .016, .016, 8, FERRO)
    for d in (-.07, .07): perfil(p, [(z+d-.016, .255), (z+d+.016, .255), (z+d-.012, y), (z+d+.012, y)], .034, FERRO, .003)


def corpo_preciso(p, cor=T, w=.100, coronha_=True):
    punho(p, FERRO); perfil(p, [(-.170, .225), (-.06, .268), (.360, .268), (.400, .230), (.400, .110), (.300, .062), (.03, .062), (-.150, .120)], w, cor, .010, painel=.014, topo=.82)
    if coronha_: coronha(p, cor, FERRO, -.160, -.470)
    for s in (1, -1): placa(p, bloco((s*w*.47, .185, .230), (.010, .050, .170)), FERRO, .003); placa(p, bloco((s*w*.52, .185, .230), (.006, .020, .140)), ACO, .002)


def dentes(p, z0, z1, y, h=.016, cor=ACO_E, n=9, w=.060):
    """Trilho magnético com dentes."""
    for k in range(n): a = z0 + (z1-z0)*k/n; perfil(p, [(a, y+h), (a+(z1-z0)/n*.55, y+h), (a, y-h), (a+(z1-z0)/n*.55, y-h)], w, cor, 0)


def canhao_precisao():
    p = Peca("Corpo"); corpo_preciso(p, coronha_=False); perfil(p, [(-.150, .235), (-.300, .260), (-.470, .240), (-.480, .010), (-.380, .020), (-.300, .120), (-.150, .140)], .096, T, .012, painel=.016); perfil(p, [(-.465, .245), (-.500, .240), (-.500, 0), (-.470, 0)], .104, FERRO, .006)
    for y in (.252, .098): perfil(p, [(.380, y+.030), (1.230, y+.022), (.380, y-.026), (1.230, y-.022)], .098, T, .010, painel=.012)
    for s in (1, -1): placa(p, bloco((s*.028, Y, .800), (.008, .052, .800)), CIANO, 0, 1)
    dentes(p, .42, 1.20, .215, .012); dentes(p, .42, 1.20, .135, .012); cz(p, .39, 1.24, .022, .022, PRETO); cz(p, 1.22, 1.32, .046, .046, FERRO); cz(p, 1.30, 1.50, .080, .080, ACO_E, n=12); furos(p, 1.31, 1.48, Y, .158, 3, .034, .040); cz(p, 1.495, 1.506, .050, .050, PRETO, n=12)
    luneta(p); cil(p, (.03, .17, -.19), (.05, -.10, -.26), .011, .011, 6, PRETO); cil(p, (-.01, .17, -.21), (.0, -.12, -.30), .011, .011, 6, PRETO); return p, (0, Y, 1.51)


def precisao_agulha():
    p = Peca("Corpo"); corpo_preciso(p, w=.076); pente(p, .200, FERRO, .13, .120, .010); luneta(p, .12, .315, .20, .026); perfil(p, [(.380, .250), (1.250, .200), (.380, .130), (1.250, .160)], .052, T, .007, painel=.008); perfil(p, [(.42, .185), (1.23, .186), (.42, .170), (1.23, .174)], .056, PRETO, 0)
    for k in range(6): a = .36 + k*.085; h = .062*(1-k/6.5); perfil(p, [(a, .130), (a+.014, .130), (a+.055, .130-h), (a+.069, .130-h)], .026, T, .002)
    perfil(p, [(.34, .064), (.36, .050), (.92, .128), (.92, .142)], .026, T, .002); cz(p, 1.24, 1.40, .018, .016, FERRO, .18); boca(p, 1.56, .024, .18, y=.18); return p, (0, .18, 1.565)


def precisao_meridiano():
    p = Peca("Corpo"); corpo_preciso(p); pente(p, .200, FERRO, .16, .150, .010); trilho(p, -.04, .34, .264); alcas(p, 0, .98, .268); perfil(p, [(.380, .268), (1.020, .262), (.380, .110), (1.020, .125)], .092, T, .010, painel=.012)
    for k in range(6): a = .46 + k*.090; perfil(p, [(a, .250), (a+.034, .250), (a, .130), (a+.034, .130)], .112, ACO, .005)       # nervuras do capacitor
    for k in range(3): cil(p, (.050, .225 - k*.022, .10), (.050, .225 - k*.022, .30), .010, .010, 6, LATAO)
    guarda(p, .420, .700, FERRO, .090, .084, .050); cz(p, 1.02, 1.36, .036, .032, FERRO); boca(p, 1.51, .046, .15, ACO_E)
    for s in (1, -1): cil(p, (s*.02, .110, .860), (s*.075, .040, .600), .013, .013, 6, FERRO); placa(p, bloco((s*.078, .036, .585), (.030, .016, .050)), FERRO, .003)
    return p, (0, Y, 1.515)


def precisao_vigia():
    p = Peca("Corpo"); corpo_preciso(p); trilho(p, -.04, .30, .264); alcas(p, 0, 1.22, .262)
    for y in (.245, .105): perfil(p, [(.380, y+.036), (1.300, y+.030), (.380, y-.024), (1.300, y-.028)], .108, T, .010, painel=.012); perfil(p, [(1.260, y+.042), (1.340, y+.038), (1.260, y-.032), (1.340, y-.028)], .116, ACO, .008)
    dentes(p, .42, 1.25, .208, .014, w=.080); dentes(p, .42, 1.25, .142, .014, w=.080); cz(p, .38, .52, .036, .036, FERRO); guarda(p, .420, .660, FERRO, .056, .092, .050)
    placa(p, bloco((.085, .190, .260), (.090, .130, .190)), T, .010, painel=.012)                               # caixa de telemetria com dois olhos
    for y in (.215, .165): cil(p, (.085, y, .350), (.085, y, .364), .022, .022, 10, FERRO); cil(p, (.085, y, .362), (.085, y, .368), .015, .015, 10, CIANO, 1)
    return p, (0, Y, 1.345)




ARMAS = {f.__name__: f for f in (rifle_padrao, rifle_batedor, rifle_martelo, rifle_aurora, fuzil_nfs, metralhadora, metralhadora_diluvio, metralhadora_rolo, metralhadora_vespa, escopeta, escopeta_avalanche, escopeta_dupla, escopeta_rajada, canhao_precisao, precisao_agulha, precisao_meridiano, precisao_vigia)}
def arquivo(n): return "Fuzil_NFS" if n == "fuzil_nfs" else "_".join(x.capitalize() for x in n.split("_"))

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    if args and args[0] == "ver":
        from ver_corpo import folha
        zera(); ls = []
        for n, f in ARMAS.items(): p, c = f(); print("%-22s tris %5d ponta %.3f cano %.3f" % (n, p.tris, max(v.z for v in p.v), c[2])); p.v = [v - V(0, 0, .5) for v in p.v]; ls.append([p])
        for i in range(0, 17, 6): folha(ls[i:i+6], "%s/armas_%d.png" % (args[1], i//6), vistas=((-1, .08, 0), (-.75, .35, .8)), esc=2.1, larg=960, alt=330, meio=.12)
    else:
        for n, f in ARMAS.items(): zera(); p, c = f(); salvar_modelo(arquivo(n), [p], "Armas", {"Cano": c})
