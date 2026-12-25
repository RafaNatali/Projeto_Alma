# Mecha do concept C01: placas com quina chanfrada e linha de painel, montadas nas medidas do esqueleto de hoje.
# Coordenadas da Unity (x = direita do robô, y = cima, z = frente), 0,1 = 1 metro no jogo. Escreve-se o lado direito; o esquerdo é espelhado.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from mecha_lib import *

T, D, C, G = TITANIO, CHASSI, "#7B7F88", "#454B56"      # titânio, chassi escuro, cinza dos pés, junta


GRANDE = [4.5]     # quantas vezes maior que a borda a face precisa ser para ganhar linha
DOBRA = [.22]      # ângulo até onde faces vizinhas viram uma só (no mecha é maior: placas mais lisas)
RISCO = [.0028]      # largura da linha de painel (os inimigos são feitos em metros e usam uma maior)
FIO = {}      # cor da casca -> cor das quinas (as peças lendárias são pretas com um fio claro)


def placa(p, pts, cor, ch=.005, em=0, painel=0, tom=True):
    """Sólido convexo com quinas chanfradas mais claras. painel = distância da linha de painel até a borda (0 = sem)."""
    bm = bmesh.new()
    for q in pts: bm.verts.new(q)
    r = bmesh.ops.convex_hull(bm, input=bm.verts)
    lixo = [g for g in r["geom_interior"] + r["geom_unused"] if isinstance(g, bmesh.types.BMVert)]
    bmesh.ops.delete(bm, geom=list(set(lixo)), context="VERTS")
    bmesh.ops.dissolve_limit(bm, angle_limit=DOBRA[0], verts=bm.verts, edges=bm.edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    claras = set()
    if ch:
        curta = min(e.calc_length() for e in bm.edges)
        q = [e for e in bm.edges if not FIO.get(cor) or e.calc_face_angle(3) > .75]           # nas pretas, fio claro só nas quinas vivas
        if FIO.get(cor): ch = min(ch, .0028)
        r = bmesh.ops.bevel(bm, geom=q, offset=min(ch, curta*.3), segments=1, affect="EDGES", profile=.5, clamp_overlap=True)
        claras = set(r["faces"])
    risco = set()
    if painel:
        for f in [f for f in bm.faces if f not in claras and f.calc_area() > (painel*GRANDE[0])**2 and min(e.calc_length() for e in f.edges) > painel*1.2]:
            bmesh.ops.inset_individual(bm, faces=[f], thickness=painel, use_even_offset=True)
            r = bmesh.ops.inset_individual(bm, faces=[f], thickness=RISCO[0], depth=-RISCO[0]*.43, use_even_offset=True); risco |= set(r["faces"])
    bm.normal_update(); bm.verts.index_update(); base = len(p.v); p.v += [v.co.copy() for v in bm.verts]; q = srgb(cor); fio = FIO.get(cor)
    for f in bm.faces:
        if f.calc_area() < 1e-9: continue
        k = 1 if em or not tom else (1 + .10*f.normal.y + .03*f.normal.z)*(1.14 if f in claras else .50 if f in risco else 1)
        if fio and f in claras: p.f.append(([base + v.index for v in f.verts], srgb(fio), 0)); continue
        p.f.append(([base + v.index for v in f.verts], [min(1, x*k) for x in q], em))
    bm.free()


def S(pts): return [V(*q) for q in pts] + [V(-q[0], q[1], q[2]) for q in pts]
def bloco(c, t, topo=(1, 1), base=(1, 1), r=(0, 0, 0)):
    """Oito cantos de uma caixa que afunila: topo e base = escala em x e z."""
    R = rot(*r); return [R @ V(sx*t[0]/2*e[0], sy*t[1]/2, sz*t[2]/2*e[1]) + V(*c) for sy, e in ((1, topo), (-1, base)) for sx in (1, -1) for sz in (1, -1)]
def lamina(a, b, larg, esp, n, ponta=.35, corte=0, meio=1.0):
    """Lâmina de a até b. n = lado chato; larg = largura na raiz; ponta = largura no fim; meio = largura no meio."""
    a, b, n = V(*a), V(*b), V(*n); d = (b-a).normalized(); n = (n - d*n.dot(d)).normalized(); w = d.cross(n); L = (b-a).length; r = []
    for k, l, e in ((0, larg*.7, 1), (.25, larg*meio, 1), (.75, larg*(.55+.45*ponta), .8), (1, larg*ponta, .5)):
        for s in (1, -1):
            c = a + d*(L*k + (corte*larg if k == 1 and s > 0 else 0)) + w*(s*l/2)
            r += [c + n*esp*e/2*(1 if abs(s) else 0), c - n*esp*e/2]
    return r
def cil(p, a, b, r0, r1, n, cor, em=0): p.tubo(a, b, r0, r1, n, cor, em)
def aceso(p, pts, cor=CIANO, moldura=None):
    if moldura: placa(p, moldura, PRETO, .002)
    placa(p, pts, cor, 0, 1)


def espelha(p):
    q = Peca(p.nome[:-2] + "_L"); q.v = [V(-v[0], v[1], v[2]) for v in p.v]; q.f = [(list(reversed(f[0])), f[1], f[2]) for f in p.f]; return q
def engorda(p, c, f):
    """Aumenta a peça a partir do centro c."""
    p.v = [V(*(c[i] + (v[i]-c[i])*f[i] for i in range(3))) for v in p.v]; return p
def pares(*ps): return [x for p in ps for x in (p, espelha(p))]


# ------------------------------------------------------------------ cabeça
def pescoco(p, cor=D): cil(p, (0, 1.545, -.005), (0, 1.66, .004), .042, .036, 8, cor)


def elmo(p, casca=T, queixo=T, escuro=D, olho=CIANO, em=1, testa=True):
    placa(p, S([(.050, 1.660, -.055), (.062, 1.660, .030), (.076, 1.735, -.082), (.076, 1.735, .055), (.074, 1.790, -.088), (.070, 1.795, .072), (.046, 1.842, -.070), (.040, 1.846, .042), (0, 1.856, -.030)]), casca, .006, painel=.010)
    placa(p, S([(.050, 1.722, .040), (.060, 1.768, .040), (.060, 1.724, .072), (.060, 1.770, .084), (.012, 1.772, .103), (.012, 1.716, .098)]), PRETO, .003)   # rosto escuro
    for e in (1, -1):                                                                                      # olhos inclinados
        placa(p, [(e*.006, 1.732, .110), (e*.008, 1.748, .110), (e*.060, 1.748, .084), (e*.062, 1.772, .080), (e*.010, 1.738, .094), (e*.058, 1.758, .070)], olho, 0, em)
        placa(p, [(e*.014, 1.640, .088), (e*.060, 1.660, .020), (e*.073, 1.738, .022), (e*.071, 1.742, .068), (e*.016, 1.722, .105), (e*.050, 1.650, .055), (e*.040, 1.728, .097), (e*.014, 1.690, .070)], queixo, .004)     # bochecha
        cil(p, (e*.070, 1.745, -.010), (e*.094, 1.745, -.010), .034, .030, 8, escuro); placa(p, bloco((e*.096, 1.745, -.010), (.010, .044, .044), r=(45, 0, 0)), casca, .003)
    placa(p, S([(.016, 1.716, .098), (.022, 1.655, .092), (.010, 1.632, .098), (.012, 1.690, .112), (.018, 1.660, .060)]), queixo, .004)                            # queixo em ponta
    placa(p, S([(.030, 1.772, .092), (.060, 1.790, .070), (.024, 1.842, .058), (.012, 1.768, .108), (.010, 1.800, .104)]), casca, .004)                            # pala
    if testa:
        placa(p, S([(.020, 1.795, .092), (.020, 1.835, .076), (.010, 1.850, .066), (.010, 1.783, .100), (.012, 1.815, .070)]), escuro, .003)
        aceso(p, S([(.012, 1.800, .102), (.012, 1.828, .090), (.004, 1.838, .084), (.004, 1.791, .106), (.006, 1.815, .080)]), olho)


def cabe(p, em=False):
    """Encaixa a cabeça no pescoço: um pouco maior e mais baixa do que foi desenhada."""
    engorda(p, (0, 1.640, 0), (1.12, 1.08, 1.10)); p.v = [v + V(0, -.034, .006) for v in p.v]; pescoco(p); return p


def antena(p, a, b, larg, cor=T, esp=.012):
    for e in (1, -1): placa(p, lamina((e*a[0], *a[1:]), (e*b[0], *b[1:]), larg, esp, (1, .2, 0), .25), cor, .002)


def cabeca():
    p = Peca("Head"); elmo(p)
    antena(p, (.090, 1.755, -.020), (.128, 1.945, -.100), .034)
    placa(p, S([(.010, 1.850, .040), (.006, 1.880, -.010), (.010, 1.850, -.075), (.004, 1.872, -.050)]), T, .002)
    return [cabe(p)]


# ------------------------------------------------------------------ tronco e ombros
def tronco(p, casca=T, escuro=D, luz_=CIANO, em=1, frente=True):
    placa(p, S([(.120, 1.545, -.105), (.120, 1.545, .050), (.150, 1.430, -.100), (.140, 1.420, .070), (.115, 1.320, -.085), (.108, 1.310, .078)]), escuro, .008, painel=.014)
    if frente:
        for e in (1, -1):
            placa(p, [(e*.012, 1.548, .085), (e*.150, 1.560, .020), (e*.172, 1.505, .010), (e*.168, 1.440, .062), (e*.020, 1.500, .165), (e*.060, 1.452, .172), (e*.150, 1.470, .100), (e*.060, 1.545, -.01), (e*.140, 1.450, .020)], casca, .006, painel=.012)   # peitoral
            placa(p, [(e*.052, 1.452, .160), (e*.166, 1.442, .070), (e*.158, 1.392, .075), (e*.056, 1.384, .158), (e*.05, 1.42, .08), (e*.15, 1.42, .03)], PRETO, .003)       # entrada de ar
            for y in (1.436, 1.418): aceso(p, [(e*.070, y, .160), (e*.150, y-.004, .092), (e*.070, y-.007, .161), (e*.150, y-.011, .093), (e*.072, y-.004, .140), (e*.146, y-.008, .080)], luz_) if em else None
            placa(p, [(e*.050, 1.386, .165), (e*.162, 1.392, .080), (e*.130, 1.350, .070), (e*.040, 1.350, .145), (e*.06, 1.37, .06), (e*.13, 1.37, .02)], casca, .005)     # lábio de baixo
            placa(p, [(e*.040, 1.545, .055), (e*.105, 1.560, .020), (e*.092, 1.625, -.030), (e*.060, 1.615, .018), (e*.100, 1.560, -.080), (e*.082, 1.620, -.070), (e*.070, 1.550, -.05)], casca, .005)       # gola
        placa(p, S([(.034, 1.545, .090), (.058, 1.455, .182), (.030, 1.420, .215), (.030, 1.330, .160), (.008, 1.300, .140), (.040, 1.40, .080), (.012, 1.500, .165)]), casca, .006, painel=.011)       # proa do peito


def mochila(p, casca=T, escuro=D):
    placa(p, S([(.070, 1.560, -.090), (.085, 1.540, -.170), (.092, 1.400, -.165), (.050, 1.330, -.130), (.090, 1.380, -.080)]), escuro, .007, painel=.013)
    placa(p, S([(.028, 1.575, -.100), (.036, 1.545, -.196), (.034, 1.450, -.200), (.016, 1.370, -.165)]), casca, .005, painel=.009)
    for e in (1, -1):
        cil(p, (e*.066, 1.425, -.150), (e*.074, 1.372, -.205), .026, .036, 8, G); cil(p, (e*.072, 1.385, -.192), (e*.0745, 1.369, -.208), .028, .028, 8, PRETO)


def nucleo_peito():
    p = Peca("Chest"); tronco(p); return peitudo(p)


def peitudo(p, casca=T, escuro=D):
    """Alarga o peito como no C01 (a mochila entra depois, sem esticar)."""
    engorda(p, (0, 1.470, 0), (1.13, 1.08, 1.16)); mochila(p, casca, escuro); return p


def junta_ombro(q, escuro=D):
    cil(q, (.120, 1.475, 0), (.255, 1.440, 0), .050, .056, 8, escuro); cil(q, (.265, 1.425, -.066), (.265, 1.425, .066), .048, .048, 10, G)


def ombreira(q, casca=T, escuro=D, ponta=.455, baixo=None):
    placa(q, [(.150, 1.600, -.066), (.146, 1.597, .062), (.300, 1.665, -.070), (.295, 1.662, .060), (ponta, 1.655, -.025), (ponta, 1.650, .010), (.395, 1.560, -.085), (.390, 1.556, .078), (.225, 1.520, -.104), (.218, 1.515, .100), (.172, 1.525, -.092), (.168, 1.522, .088)], casca, .007, painel=.014)
    placa(q, [(.225, 1.548, -.088), (.220, 1.545, .084), (.375, 1.560, -.074), (.370, 1.556, .068), (.356, 1.440, -.070), (.351, 1.437, .066), (.262, 1.430, -.074), (.257, 1.428, .070)], baixo or casca, .006, painel=.013)
    for z in (.086, -.092): placa(q, bloco((.300, 1.548, z), (.075, .018, .012), r=(0, 0, 8)), escuro, .002)
    placa(q, bloco((.332, 1.655, -.004), (.070, .014, .050), r=(0, 0, -4)), escuro, .002)


def nucleo():
    q = Peca("Shoulder_R"); junta_ombro(q); ombreira(q); return [nucleo_peito(), *pares(q)]


# ------------------------------------------------------------------ asas: duas lâminas para cima e duas para baixo
def asa_raiz(w, casca=T, escuro=D):
    cil(w, (.080, 1.500, -.110), (.150, 1.520, -.175), .036, .042, 8, escuro)
    placa(w, bloco((.152, 1.515, -.185), (.070, .110, .070), (.8, .8), (.7, .8), (0, 35, -12)), casca, .005, painel=.010)


def asas():
    w, a, b = Peca("Wing_R"), Peca("WingFin1_R"), Peca("WingFin4_R"); asa_raiz(w)
    placa(a, lamina((.150, 1.500, -.185), (.270, 1.985, -.320), .112, .024, (.62, -.1, .78), .20, .6, 1.05), T, .004, painel=.014)
    placa(a, lamina((.158, 1.530, -.200), (.222, 1.800, -.275), .042, .036, (.62, -.1, .78), .5), D, .003)
    placa(b, lamina((.160, 1.470, -.190), (.395, 1.075, -.405), .092, .022, (.8, .35, .35), .22, .5, 1.05), T, .004, painel=.013)
    placa(b, lamina((.170, 1.450, -.200), (.280, 1.270, -.300), .040, .034, (.8, .35, .35), .5), D, .003)
    return pares(w, a, b)


# ------------------------------------------------------------------ braços
def bracos():
    u, l = Peca("UpperArm_R"), Peca("LowerArm_R")
    cil(u, (.272, 1.420, 0), (.314, 1.190, 0), .030, .030, 8, D)
    placa(u, [(.238, 1.400, -.044), (.238, 1.400, .044), (.322, 1.390, -.040), (.322, 1.390, .040), (.262, 1.262, -.048), (.262, 1.262, .048), (.350, 1.262, -.044), (.350, 1.262, .044), (.285, 1.225, -.034), (.285, 1.225, .034), (.340, 1.225, -.03), (.340, 1.225, .03)], T, .006, painel=.013)
    cil(l, (.282, 1.180, 0), (.352, 1.180, 0), .037, .037, 10, G); cil(l, (.276, 1.180, 0), (.358, 1.180, 0), .020, .020, 8, D)
    cil(l, (.318, 1.170, 0), (.366, .950, .012), .030, .028, 8, D)
    placa(l, [(.322, 1.200, -.052), (.372, 1.215, -.030), (.374, 1.210, .022), (.330, 1.140, .056), (.300, 1.130, -.050), (.396, 1.110, -.036), (.396, 1.105, .034), (.352, .985, .056), (.340, .975, -.040), (.408, .990, -.026), (.408, .985, .040)], T, .006, painel=.013)
    placa(l, [(.288, 1.120, -.020), (.288, 1.120, .034), (.312, 1.130, .050), (.310, 1.125, -.040), (.330, .990, -.022), (.326, .985, .042), (.345, .985, .05), (.345, .985, -.03)], T, .005)
    placa(l, bloco((.345, 1.060, .058), (.022, .110, .012), r=(-3, 0, 12)), PRETO, .002)
    placa(l, bloco((.366, .962, .012), (.090, .036, .092), (.92, .92), (1, 1), (0, 0, 12)), T, .006)
    engorda(u, (.296, 0, 0), (1.12, 1, 1.15)); engorda(l, (.350, 0, 0), (1.12, 1, 1.12)); return pares(u, l)


# ------------------------------------------------------------------ barriga, quadril e coxas
def barriga():
    p = Peca("Spine"); n = Peca("Neck"); cil(n, (0, 1.500, -.005), (0, 1.590, .002), .044, .040, 8, D)
    for k, (y, x, z) in enumerate(((1.315, .124, .086), (1.258, .106, .078), (1.202, .094, .072), (1.150, .098, .074))):
        placa(p, S([(x, y+.026, -z*.85), (x, y+.026, z*.55), (x*.45, y+.026, z), (x*.94, y-.026, -z*.85), (x*.94, y-.026, z*.55), (x*.42, y-.026, z*.96)]), D if k % 2 else G, .005)
    for e in (1, -1): cil(p, (e*.094, 1.340, .056), (e*.066, 1.130, .062), .013, .013, 6, PRETO)
    return [p, n]


def quadril():
    p = Peca("Hips"); b = Peca("HipBinder_R")
    placa(p, S([(.110, 1.120, -.075), (.110, 1.120, .065), (.120, 1.050, -.075), (.115, 1.045, .070), (.060, .960, -.050), (.055, .955, .055)]), D, .007, painel=.013)
    cil(p, (-.150, 1.015, 0), (.150, 1.015, 0), .044, .044, 10, G)
    placa(p, S([(.040, 1.165, .080), (.030, 1.120, .118), (.052, 1.070, .098), (.026, .935, .090), (.008, .915, .082), (.034, 1.080, .050), (.012, .960, .108)]), T, .006, painel=.011)                      # placa central em ponta
    for e in (1, -1):
        placa(p, [(e*.044, 1.150, .078), (e*.128, 1.180, .045), (e*.150, 1.130, .040), (e*.140, 1.080, .062), (e*.056, 1.085, .096), (e*.12, 1.12, 0), (e*.05, 1.12, .04)], T, .005, painel=.010)      # cinto
        placa(p, [(e*.060, 1.090, .096), (e*.138, 1.090, .066), (e*.146, 1.000, .082), (e*.110, .925, .096), (e*.066, .990, .106), (e*.062, 1.080, .078), (e*.13, 1.02, .066), (e*.108, .94, .082)], T, .005, painel=.010)   # saia da frente
        placa(p, [(e*.016, 1.150, -.080), (e*.120, 1.150, -.070), (e*.110, 1.000, -.112), (e*.060, .905, -.130), (e*.018, .960, -.122), (e*.02, 1.12, -.06), (e*.11, 1.1, -.06), (e*.055, .92, -.112)], T, .005, painel=.011)   # saia de trás
    cil(b, (.135, 1.050, -.012), (.180, 1.045, -.014), .034, .034, 8, G)
    placa(b, [(.160, 1.145, -.040), (.160, 1.145, .030), (.200, 1.110, -.055), (.200, 1.110, .040), (.235, .960, -.075), (.240, .960, .030), (.205, .960, -.070), (.205, .960, .026), (.262, .775, -.085), (.246, .775, -.080), (.262, .800, -.055)], T, .006, painel=.013)
    placa(b, bloco((.225, 1.010, -.014), (.012, .090, .022), r=(0, 0, 13)), PRETO, .002)
    return [p, *pares(b)]


def coxas():
    u = Peca("UpperLeg_R")
    cil(u, (.137, 1.010, 0), (.155, .600, .008), .048, .042, 8, D)
    placa(u, [(.092, .975, -.046), (.092, .975, .048), (.186, 1.000, -.046), (.186, 1.000, .046), (.066, .835, -.082), (.078, .835, .092), (.224, .850, -.074), (.214, .850, .084), (.112, .650, -.046), (.114, .640, .064), (.200, .655, -.044), (.198, .645, .062)], T, .008, painel=.017)
    placa(u, bloco((.2175, .800, .002), (.010, .110, .040), r=(0, 0, 6)), PRETO, .002)
    engorda(u, (.140, 0, 0), (1.16, 1, 1.16)); return pares(u)


# ------------------------------------------------------------------ canelas (peça trocável), pés e esporas
def joelho(l, escuro=D):
    cil(l, (.096, .578, .004), (.214, .578, .004), .046, .046, 12, G); cil(l, (.090, .578, .004), (.220, .578, .004), .026, .026, 8, escuro)


def canela(l, casca=T, escuro=D, luz_=CIANO, em=1):
    cil(l, (.156, .560, 0), (.160, .190, .010), .040, .034, 8, escuro)
    placa(l, [(.112, .530, .058), (.200, .530, .058), (.104, .630, .058), (.208, .630, .058), (.126, .715, .068), (.188, .715, .068), (.130, .590, .112), (.182, .590, .112), (.146, .735, .082), (.170, .735, .082)], casca, .005, painel=.010)   # joelheira
    placa(l, [(.098, .530, -.040), (.216, .530, -.040), (.104, .545, .060), (.208, .545, .060), (.074, .455, -.086), (.246, .455, -.086), (.084, .450, .066), (.232, .450, .066), (.138, .535, .104), (.176, .535, .104), (.148, .250, .066), (.172, .250, .066), (.118, .240, -.036), (.204, .240, -.036), (.114, .240, .036), (.206, .240, .036), (.092, .350, -.064), (.226, .350, -.064)], casca, .008, painel=.016)
    for x in (.244, .076): placa(l, bloco((x, .435, .004), (.014, .120, .034), r=(-6, 0, 0)), PRETO, .002)
    if em: aceso(l, bloco((.252, .435, .006), (.004, .090, .012), r=(-6, 0, 0)), luz_)
    placa(l, lamina((.160, .470, -.060), (.166, .300, -.165), .070, .022, (0, .3, 1), .15), casca, .004)                                  # aleta de trás
    placa(l, [(.092, .270, -.052), (.230, .270, -.052), (.092, .262, .048), (.230, .262, .048), (.110, .200, -.040), (.212, .200, -.040), (.124, .195, .088), (.198, .195, .088), (.16, .262, .084), (.086, .305, -.030), (.236, .305, -.030)], casca, .007, painel=.013)             # tornozeleira


def perna_larga(l): return engorda(l, (.152, 0, 0), (1.18, 1, 1.18))


def pernas():
    l = Peca("LowerLeg_R"); joelho(l); canela(l); return pares(perna_larga(l))


def pes():
    f, h = Peca("Foot_R"), Peca("HeelSpur_R")
    cil(f, (.128, .165, .010), (.192, .165, .010), .036, .036, 10, G)
    placa(f, [(.118, .150, -.030), (.202, .150, -.030), (.122, .165, .040), (.198, .165, .040), (.112, .060, -.050), (.208, .060, -.050), (.116, .080, .090), (.204, .080, .090), (.140, .060, .165), (.180, .060, .165)], T, .006, painel=.012)
    placa(f, [(.108, .062, -.050), (.212, .062, -.050), (.104, .070, .060), (.216, .070, .060), (.112, 0, -.045), (.208, 0, -.045), (.108, 0, .080), (.212, 0, .080), (.150, 0, .275), (.170, 0, .275), (.142, .048, .235), (.178, .048, .235), (.108, .066, .110), (.212, .066, .110)], C, .006, painel=.012)
    placa(h, lamina((.160, .235, -.040), (.160, .012, -.125), .046, .026, (1, 0, 0), .3), C, .004)
    engorda(f, (.160, 0, -.02), (1.22, 1.08, 1.16)); engorda(h, (.160, 0, -.03), (1.2, 1, 1.15)); return pares(f, h)


BASE = {"Sensores_Padrao": cabeca, "Nucleo_Padrao": nucleo, "Asas_Padrao": asas, "Pernas_Padrao": pernas,
        "Mecha_Blockout": lambda: [*bracos(), *barriga(), *quadril(), *coxas(), *pes()]}
