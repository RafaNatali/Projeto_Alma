# Arena Órbita O01, concept C28: cemitério de colônias. Sem chão. Origem = centro da área de combate, que vai a 105 x 58 x 105 m.
# "Perto_*" são os destroços com colisão. "Longe_*" é só cenário. blender -b -P orbita.py
import os, sys; A0 = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [A0, os.path.join(A0, "..", "patio")]
from base import *
import patio_lib, numpy as np
bpy.ops.wm.read_factory_settings(use_empty=True)
patio_lib.SAIDA = os.path.join(PROJETO, "Assets", "TesteFPS", "Modelos", "Orbita"); LONGE = False
CA = material("Orbita_Casco", (.42, .44, .46), 9); ES = material("Orbita_Escuro", (.07, .08, .10), 6); PR = material("Orbita_Predio", (.24, .26, .29), 10); ESP = material("Orbita_Espelho", (.62, .66, .70), 30)
FE = material("Orbita_Ferro", (.17, .18, .20), 5); JN = material("Orbita_Janela", (1, .74, .42), 1, 3); RO = material("Orbita_Rocha", (.20, .19, .19), 12); CL = material("Orbita_CascoLonge", (.40, .42, .45), 60)
rnd = random.Random(28); mods = []
def novo(n): m = Modulo("Orbita_" + n); mods.append(m); return m
def poe(m, p, r=(0, 0, 0), i=0):
    """Gira e leva para o lugar tudo que foi feito desde o vértice i."""
    R = rot(*r); m.v[i:] = [R @ Vector(v) + Vector(p) for v in m.v[i:]]
def caixa(m, c, t, mat, r=(0, 0, 0)): R = rot(*r); m.casco([R @ Vector((sx*t[0]/2, sy*t[1]/2, sz*t[2]/2)) + Vector(c) for sx in (1, -1) for sy in (1, -1) for sz in (1, -1)], mat)


def predio(m, w, d, h, andar=3.6, vao=3.2):
    """Bloco de prédio arrancado do chão da colônia: janelas dos quatro lados e ferros soltos nas duas pontas."""
    caixa(m, (0, 0, 0), (w, h, d), PR); caixa(m, (0, h/2 + .6, 0), (w*.7, 1.2, d*.7), FE)
    for lado in range(4):
        L = w if lado % 2 == 0 else d; P = d if lado % 2 == 0 else w; nx = int((L-1.5)/vao); ny = int((h-2)/andar); g = rot(0, 90*lado, 0)
        for i in range(nx):
            for j in range(ny):
                if rnd.random() < .06: continue
                x = (i - (nx-1)/2)*vao; y = (j - (ny-1)/2)*andar; q = [g @ Vector((x + a*vao*.36, y + b*andar*.30, P/2 + .06)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; m.quad(q, JN if rnd.random() < .05 else ES, tuple(g @ Vector((0, 0, 1))))
        for j in range(0, ny + 1, 4): y = (j - ny/2)*andar; m.casco([g @ Vector((sx*(L/2 + .35), y + sy*.35, P/2 + z)) for sx in (1, -1) for sy in (1, -1) for z in (-.3, .35)], FE)
    for k in range(16):                                        # base rasgada
        x, z = rnd.uniform(-w/2, w/2), rnd.uniform(-d/2, d/2); barra(m, (x, -h/2 + .5, z), (x + rnd.uniform(-2, 2), -h/2 - rnd.uniform(2, 6), z + rnd.uniform(-2, 2)), rnd.uniform(.25, .6), FE)
    m.casco([(rnd.uniform(-w/2, w/2)*.95, -h/2 - rnd.uniform(.2, 3.5), rnd.uniform(-d/2, d/2)*.95) for _ in range(10)] + [(sx*w*.48, -h/2 + .3, sz*d*.48) for sx in (1, -1) for sz in (1, -1)], CA)


def casca(m, R, a0, a1, comp, passo=6.0, falta=.10, esp=1.0, mat=None):
    """Pedaço curvo do casco: chapas com frestas, nervuras por dentro e bordas rasgadas."""
    mat = CA if mat is None else mat; na = max(2, round(math.radians(a1-a0)*R/passo)); nz = max(2, round(comp/passo))
    pt = lambda r, i, z: (r*math.sin(math.radians(a0 + (a1-a0)*i/na)), r*math.cos(math.radians(a0 + (a1-a0)*i/na)) - R, z)
    for i in range(na):
        for j in range(nz):
            borda = i in (0, na-1) or j in (0, nz-1)
            if rnd.random() < (falta*3 if borda else falta): continue
            z0, z1 = -comp/2 + comp*j/nz, -comp/2 + comp*(j+1)/nz; f = .03
            m.casco([pt(r, i + (f if k == 0 else 1-f), z) for r in (R, R + esp) for k in (0, 1) for z in (z0 + .15, z1 - .15)], ES if rnd.random() < .07 else mat)
    for j in range(nz + 1):                                    # nervuras
        z = -comp/2 + comp*j/nz
        for i in range(na):
            if rnd.random() < .08: continue
            m.casco([pt(r, i + k, z + s*.35) for r in (R - 1.3, R + .1) for k in (0, 1) for s in (1, -1)], FE)
    for i in range(0, na + 1, 2): a, b = pt(R - .6, i, -comp/2), pt(R - .6, i, comp/2); barra(m, a, b, .7, FE)


def modulo(m, r, comp):
    """Módulo pressurizado furado."""
    n = 16; k = int(comp/6)
    for i in range(k):
        z0, z1 = -comp/2 + comp*i/k, -comp/2 + comp*(i+1)/k
        for a in range(n):
            if rnd.random() < .05: continue
            m.casco([(q*math.sin(2*math.pi*(a+b)/n), q*math.cos(2*math.pi*(a+b)/n), z) for q in (r - .5, r) for b in (.02, .98) for z in (z0 + .1, z1 - .1)], ES if a % 8 == 3 else CA)
        for a in range(n): m.casco([(q*math.sin(2*math.pi*(a+b)/n), q*math.cos(2*math.pi*(a+b)/n), z0 + s*.4) for q in (r - .8, r + .45) for b in (0, 1) for s in (1, -1)], FE)
    cilindro(m, r*.98, r*.55, 0, r*.5, PR, n, (0, 0, comp/2), rot(90)); cilindro(m, r*.5, r*.5, 0, 2.2, FE, 12, (0, 0, comp/2 + r*.5), rot(90))


def pedra(m, c, r):
    m.casco([Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized()*r*rnd.uniform(.72, 1.1) + Vector(c) for _ in range(26)], RO)


# ---- destroços com colisão
m = novo("Perto_Casco1"); casca(m, 62, -34, 34, 54); poe(m, (6, -36, 6), (0, 24, 180))                       # "tigela" embaixo do centro
m = novo("Perto_Casco2"); casca(m, 48, -30, 30, 42); poe(m, (-22, 42, -46), (18, -30, 14))
m = novo("Perto_Casco3"); casca(m, 40, -38, 38, 30); poe(m, (84, 4, 24), (10, 70, 96))
m = novo("Perto_Predio1"); predio(m, 15, 15, 62); poe(m, (-50, -10, 34), (74, 24, 12))
m = novo("Perto_Predio2"); predio(m, 13, 18, 48); poe(m, (54, 18, -44), (28, 10, 58))
m = novo("Perto_Predio3"); predio(m, 11, 11, 34); poe(m, (24, -26, -70), (110, 40, 20))
m = novo("Perto_Predio4"); predio(m, 16, 12, 28); poe(m, (-78, 20, -20), (-20, 60, 34))
m = novo("Perto_Modulo1"); modulo(m, 7, 30); poe(m, (-58, 4, -58), (14, 50, 0))
m = novo("Perto_Modulo2"); modulo(m, 6, 24); poe(m, (62, -26, 44), (-24, -36, 0))
m = novo("Perto_Modulo3"); modulo(m, 5, 18); poe(m, (6, 26, 78), (40, 80, 0))
m = novo("Perto_Anel")                                         # anel de atracação quebrado: dá para voar por dentro
R = 24
for i in range(34):
    if 12 <= i <= 17: continue
    a, b = [2*math.pi*(i + k)/40 for k in (0, 1)]; q = lambda t, r, z: (math.cos(t)*r, math.sin(t)*r, z)
    for r in (R, R + 3.4):
        for z in (-1.7, 1.7): barra(m, q(a, r, z), q(b, r, z), .55, FE)
    barra(m, q(a, R, -1.7), q(b, R + 3.4, -1.7), .3, FE); barra(m, q(a, R, 1.7), q(b, R + 3.4, 1.7), .3, FE); barra(m, q(a, R, -1.7), q(a, R, 1.7), .35, FE); barra(m, q(a, R + 3.4, -1.7), q(a, R + 3.4, 1.7), .35, FE)
    if i % 4 == 0: m.casco([q(t, r, z) for t in (a, b) for r in (R - .3, R + 3.8) for z in (-2.2, 2.2)], CA)
poe(m, (40, 6, 40), (12, -42, 0))
m = novo("Perto_Trelica"); trelica(m, (-34, 0, 0), (34, 0, 0), 5, FE, 12, .6, .34); i0 = len(m.v)
for a, b in (((-34, 0, 5), (34, 0, 5)),): trelica(m, a, b, 5, FE, 12, .6, .34)
for k in range(13): x = -34 + 68*k/12; barra(m, (x, 0, 0), (x, 0, 5), .35, FE); barra(m, (x, 5, 0), (x, 5, 5), .35, FE)
caixa(m, (12, 2.5, 2.5), (9, 6.5, 6.5), CA); caixa(m, (-20, 2.5, 2.5), (6, 6, 6), PR); poe(m, (-14, 30, 44), (20, 34, -16))
m = novo("Perto_Espelhos")                                     # cacos dos espelhos solares
for p, r, s in (((30, 38, -14), (30, 20, 70), 15), ((-84, -14, 40), (70, 10, 20), 13), ((-28, -40, -58), (15, 60, 40), 14), ((78, 32, 4), (80, 30, 10), 12), ((-6, 46, 26), (100, 0, 30), 10)):
    i0 = len(m.v); f = [(rnd.uniform(.55, 1)*s*math.cos(a), rnd.uniform(.55, 1)*s*math.sin(a)*.75) for a in sorted(rnd.uniform(0, 6.28) for _ in range(7))]; m.casco([(x, y, z) for x, y in f for z in (-.16, .16)], ESP); barra(m, (-s*.5, 0, .5), (s*.5, 0, .5), .5, FE); poe(m, p, r, i0)
m = novo("Perto_Pedras")
for p, r in (((-30, -20, -18), 5), ((36, -8, -14), 4.5), ((-10, 14, -84), 7), ((88, -14, -30), 7), ((-92, -4, -44), 6), ((-34, 16, 80), 6), ((44, -40, 6), 6), ((20, -12, 60), 4), ((-46, 34, 10), 5), ((-66, -32, 4), 7)): pedra(m, p, r)
m = novo("Perto_Carga")                                        # contêineres soltos
for i in range(16):
    a, d, y = rnd.uniform(0, 6.28), rnd.uniform(30, 88), rnd.uniform(-36, 36); caixa(m, (d*math.cos(a), y, d*math.sin(a)), (2.6, 2.7, 6.4), rnd.choice((CA, FE, PR)), [rnd.uniform(0, 180) for _ in range(3)])

# ---- cenário distante
def colonia(nome, R, comp, p, r, quebra):
    """Cilindro de O'Neill partido: três faixas de terra, três de vidro, e a ponta aberta mostrando a cidade por dentro."""
    m = novo("Longe_" + nome); na, nz = 48, 22; pt = lambda q, i, z: (q*math.sin(2*math.pi*i/na), q*math.cos(2*math.pi*i/na), z)
    for j in range(nz):
        z0, z1 = comp*j/nz, comp*(j+1)/nz; k = max(0, 1 - j/quebra)
        for i in range(na):
            if rnd.random() < k**1.3*.95 + .02: continue
            vidro = (i // 8) % 2; m.casco([pt(q, i + b, z) for q in (R, R + 5) for b in (.03, .97) for z in (z0 + .5, z1 - .5)], ES if vidro else CL)
            if not vidro and j < quebra + 5:
                for _ in range(3): t = i + rnd.random(); h = rnd.uniform(5, 26); w = rnd.uniform(.12, .3); z = rnd.uniform(z0, z1); m.casco([pt(q, t + b*w, z + s*rnd.uniform(3, 6)) for q in (R - h, R) for b in (1, -1) for s in (1, -1)], PR); rnd.random() < .5 and m.casco([pt(q, t + b*.05, z + s*1.2) for q in (R - h - 1.5, R - h) for b in (1, -1) for s in (1, -1)], JN)
        if j % 2 == 0:
            for i in range(na):
                if rnd.random() < k*.5: continue
                m.casco([pt(q, i + b, z0 + s*2) for q in (R - 6, R + 7) for b in (0, 1) for s in (1, -1)], FE)
    for i in range(0, na, 4): a = rnd.uniform(-.25, .1)*comp*.4; barra(m, pt(R + 2, i, a), pt(R + 2, i, comp), 4.5, FE)
    cilindro(m, R, R*.35, 0, R*.4, CL, na, (0, 0, comp), rot(90)); cilindro(m, R*.12, R*.12, -comp*.25, comp*1.1, FE, 12, (0, 0, 0), rot(90)); poe(m, p, r)
colonia("Colonia1", 130, 420, (150, 60, 330), (-12, 62, 0), 9)
colonia("Colonia2", 95, 330, (-360, -90, 120), (22, -128, 0), 7)
colonia("Colonia3", 70, 260, (60, 190, -520), (10, 150, 0), 12)
m = novo("Longe_Costelas")
for c, R, r in (((-190, 90, 260), 120, (0, 40, 20)), ((260, -120, -160), 150, (60, 20, 0)), ((-120, -170, -230), 110, (80, 0, 30))):
    for z in (0, 34, 68):
        i0 = len(m.v); a0 = rnd.uniform(0, 60); n = 22
        for i in range(n):
            a, b = [math.radians(a0 + 170*(i + k)/n) for k in (0, 1)]; q = lambda t, d: (d*math.cos(t), d*math.sin(t), z)
            barra(m, q(a, R), q(b, R), 2.4, FE); barra(m, q(a, R + 12), q(b, R + 12), 2.4, FE); barra(m, q(a, R), q(b, R + 12), 1.3, FE); barra(m, q(a, R + 12), q(a, R), 1.3, FE)
        poe(m, c, r, i0)
m = novo("Longe_Destrocos")
for i in range(150):
    a, d, y = rnd.uniform(0, 6.283), rnd.uniform(150, 520), rnd.gauss(0, 80); c = (d*math.cos(a), y, d*math.sin(a)); s = rnd.uniform(2, 7)*(1 + d/400); t = rnd.random()
    if t < .4: pedra(m, c, s)
    elif t < .75: caixa(m, c, (s*rnd.uniform(1, 3), s*.2, s*rnd.uniform(1, 2)), rnd.choice((CL, ESP, ES)), [rnd.uniform(0, 180) for _ in range(3)])
    else: caixa(m, c, (s*.8, s*rnd.uniform(2, 4), s*.8), PR, [rnd.uniform(0, 180) for _ in range(3)])
for k, (c, r) in enumerate((((-150, -60, -130), (70, 0, 30)), ((170, 90, -90), (30, 40, 60)), ((-40, 130, 190), (120, 20, 0)))): i0 = len(m.v); predio(m, 22, 22, 90, 5, 5); poe(m, c, r, i0)

obs = []
for k in mods: o = k.malha(); exportar(o); medir(o); obs.append(o)
