# Pátio S01, segunda versão (pranchas C18 e C19): poucas estruturas grandes, plataformas em vários níveis, ruas largas e livres.
# Os objetos pequenos ficam em conjuntos encostados nas estruturas. Tudo no lugar do mundo, 400 x 400 m. Cada degrau tem até 6 m.
import os, sys, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import *
bpy.ops.wm.read_factory_settings(use_empty=True)
CO = C; ME = M; LU = material("Patio_Luz", (1, .55, .15), 1, 6); FX = material("Patio_Faixa", (.75, .5, .06), 2); AM = material("Patio_Amarelo", (.72, .5, .12), 4); BR = material("Patio_Branco", (.62, .68, .66), 4); LF = material("Patio_LuzFria", (.6, .95, 1), 1, 4)
CT = material("Patio_Conteiner", (.17, .27, .29), 4); CT2 = material("Patio_Conteiner_Ambar", (.42, .24, .08), 4)
mods, cols = [], []
def novo(n): m = Modulo("S01_" + n); mods.append(m); return m
def col(x, y, z): cols.append({"c": [round((k[0]+k[1])/2, 3) for k in (x, y, z)], "t": [round(k[1]-k[0], 3) for k in (x, y, z)]})
def massa(m, x, y, z, passo=6.0, beira=True, faixa=False, luz=True):
    """Bloco grande de concreto: camadas com junta escura, pé alargado, beirada metálica e luz âmbar."""
    col(x, y, z); h = y[1] - y[0]; n = max(1, round(h / passo)); a = y[0]
    for i in range(n):
        b = y[0] + h*(i + 1)/n; m.bloco(x, (a, b - (.14 if i < n - 1 else 0)), z, CO, .28, (BAIXO,)); a = b
        if i < n - 1: m.bloco((x[0] + .2, x[1] - .2), (b - .16, b + .02), (z[0] + .2, z[1] - .2), E, 0, (BAIXO, (0, 1, 0)))
    if y[0] < .1: m.bloco((x[0] - .45, x[1] + .45), (0, 1.1), (z[0] - .45, z[1] + .45), CO, .35, (BAIXO,))
    if beira: m.bloco((x[0] - .1, x[1] + .1), (y[1] - .75, y[1] - .35), (z[0] - .1, z[1] + .1), ME, .04, (BAIXO,))
    lados = [((x[0] - .02, z[0], x[0] - .02, z[1]), (-1, 0)), ((x[1] + .02, z[0], x[1] + .02, z[1]), (1, 0)), ((x[0], z[0] - .02, x[1], z[0] - .02), (0, -1)), ((x[0], z[1] + .02, x[1], z[1] + .02), (0, 1))]
    for (u0, v0, u1, v1), (nx, nz) in lados:
        L_ = math.hypot(u1 - u0, v1 - v0); k = max(1, round(L_ / 9))
        for i in range(k + 1):                                    # contrafortes
            t = (i + .0) / k; u, v = u0 + (u1 - u0)*t, v0 + (v1 - v0)*t
            if 0 < i < k and h > 5: m.casco([(u + nx*p + (-nz)*q, yy, v + nz*p + nx*q) for q in (-.55, .55) for yy, p in ((y[0], 0), (y[0], .95), (y[1] - 1.4, .4), (y[1] - .9, 0))], CO)
        if luz and h > 5:
            for i in range(k): t = (i + .5)/k; u, v = u0 + (u1 - u0)*t, v0 + (v1 - v0)*t; m.casco([(u + nx*p - nz*q, yy, v + nz*p + nx*q) for q in (-.75, .75) for yy, p in ((y[1] - 1.75, 0), (y[1] - 1.75, .3), (y[1] - 1.45, .38), (y[1] - 1.3, 0))], LU); m.casco([(u + nx*p - nz*q, yy, v + nz*p + nx*q) for q in (-.95, .95) for yy, p in ((y[1] - 1.3, 0), (y[1] - 1.42, .5), (y[1] - 1.2, .5), (y[1] - 1.1, 0))], ME)
    if faixa:
        for u, s in ((x[0], 1), (x[1], -1)):
            for v, t in ((z[0], 1), (z[1], -1)): m.bloco((min(u - s*.03, u + s*1.2), max(u - s*.03, u + s*1.2)), (y[0] + 1.2, y[0] + 2.6), (min(v - t*.03, v + t*1.2), max(v - t*.03, v + t*1.2)), FX, 0, (BAIXO, (0, 1, 0)))
def corrimao(m, x, z, y, vaos=()):
    """Guarda-corpo em volta do topo; vaos = lados sem grade (o, l, s, n)."""
    q = .45; P = {"o": ((x[0]+q, z[0]+q), (x[0]+q, z[1]-q)), "l": ((x[1]-q, z[0]+q), (x[1]-q, z[1]-q)), "s": ((x[0]+q, z[0]+q), (x[1]-q, z[0]+q)), "n": ((x[0]+q, z[1]-q), (x[1]-q, z[1]-q))}
    for k, (a, b) in P.items():
        if k not in vaos: grade(m, (a[0], y, a[1]), (b[0], y, b[1]), ME, 1.25, 3.2)
def laje(m, x, z, h, e=1.3, pil=((0, 0), (0, 1), (1, 0), (1, 1)), l=2.4):
    """Plataforma sobre pilares, com passagem livre embaixo."""
    col(x, (h - e, h), z); m.bloco(x, (h - e, h), z, CO, .2); m.bloco((x[0] - .08, x[1] + .08), (h - .7, h - .35), (z[0] - .08, z[1] + .08), ME, .03, (BAIXO, (0, 1, 0)))
    for a, b in pil:
        u, v = x[0] + l/2 + .4 + a*(x[1] - x[0] - l - .8), z[0] + l/2 + .4 + b*(z[1] - z[0] - l - .8); col((u - l/2, u + l/2), (0, h - e), (v - l/2, v + l/2)); m.bloco((u - l/2, u + l/2), (0, h - e), (v - l/2, v + l/2), CO, .3); m.bloco((u - l*.7, u + l*.7), (0, 1.3), (v - l*.7, v + l*.7), CO, .3); m.bloco((u - l/2 - .03, u + l/2 + .03), (1.4, 2.6), (v - l/2 - .03, v + l/2 + .03), FX, .3, (BAIXO, (0, 1, 0))); m.bloco((u - l*.7, u + l*.7), (h - e - 1, h - e), (v - l*.7, v + l*.7), CO, .3)
    n = max(1, round((z[1] - z[0]) / 9))
    for i in range(n + 1): w = z[0] + .8 + (z[1] - z[0] - 1.6)*i/n; m.bloco((x[0] + .5, x[1] - .5), (h - e - .7, h - e), (w - .3, w + .3), ME, .05)
    for i in range(n): w = z[0] + (z[1] - z[0])*(i + .5)/n; m.bloco(((x[0]+x[1])/2 - 1.6, (x[0]+x[1])/2 + 1.6), (h - e - .3, h - e - .05), (w - .3, w + .3), LU, .03)
def ponte(m, a, b, h, l, grades=True):
    """Passarela reta (em x ou em z) com treliça embaixo."""
    x, z = ((min(a[0], b[0]), max(a[0], b[0])), (a[1] - l/2, a[1] + l/2)) if a[1] == b[1] else ((a[0] - l/2, a[0] + l/2), (min(a[1], b[1]), max(a[1], b[1])))
    col(x, (h - .8, h), z); m.bloco(x, (h - .8, h), z, CO, .1); emx = a[1] == b[1]; n = max(2, round((x[1]-x[0] if emx else z[1]-z[0]) / 4))
    for s in (-1, 1):
        o = s*(l/2 - .4); p, q = ((x[0], h - 3, a[1] + o), (x[1], h - 3, a[1] + o)) if emx else ((a[0] + o, h - 3, z[0]), (a[0] + o, h - 3, z[1])); trelica(m, p, q, 2.3, ME, n, .3, .18)
        if grades: p, q = [(k[0], h, k[2]) for k in (p, q)]; grade(m, p, q, ME, 1.25, 3.2)
def silo(m, x, z, r, h):
    q = r*.924
    for k in range(4): R4 = 45*k; cols.append({"c": [x, h/2, z], "t": [round(2*q, 3), h, round(2*r*.383, 3)], "r": R4})
    n = 8; y = 0; cilindro(m, r + .8, r + .3, 0, 1.4, CO, 16, (x, 0, z), rot(0, 11.25, 0))
    while y < h - .1: t = min(h, y + 5.5); cilindro(m, r, r, y, t - .16, CO, 16, (x, 0, z), rot(0, 11.25, 0)); cilindro(m, r - .15, r - .15, t - .2, t + .02, E, 16, (x, 0, z), rot(0, 11.25, 0)) if t < h else None; y = t
    cilindro(m, r + .15, r + .15, h - .8, h - .35, ME, 16, (x, 0, z), rot(0, 11.25, 0)); cilindro(m, r, r, h - .3, h, CO, 16, (x, 0, z), rot(0, 11.25, 0))
    for i in range(n): a = 2*math.pi*i/n; c, s = math.cos(a), math.sin(a); m.casco([(x + (r + p)*s + q*c, yy, z + (r + p)*c - q*s) for q in (-.5, .5) for yy, p in ((0, .9), (h - 3, .25), (h - 2.4, -.1), (0, -.1))], CO); a += math.pi/n; c, s = math.cos(a), math.sin(a); m.casco([(x + (r + p)*s + q*c, yy, z + (r + p)*c - q*s) for q in (-.7, .7) for yy in (h - 1.7, h - 1.3) for p in (-.2, .22)], LU)
def conteiner(m, x, y, z, ry, mat):
    R = rot(0, ry, 0); t = Vector((x, y, z)); f = lambda a, b, c: t + R @ Vector((a, b, c)); X, Y, Z = 6.1, 4.2, 2.1
    b = lambda u, v, w, k, s=(): m.casco([f(p, q, r) for p in u for q in v for r in w], k)
    b((-X + .1, X - .1), (.15, Y - .12), (-Z + .12, Z - .12), mat)
    for s in (1, -1):
        for i in range(15): u = -X + .55 + i*(2*X - 1.1)/14; b((u - .2, u + .2), (.3, Y - .3), (s*(Z - .13), s*Z), mat)
        for yy in (0, Y - .3): b((-X, X), (yy, yy + .3), (s*(Z - .2), s*Z*1.02), ME)
        for r in (1, -1): b((s*(X - .25), s*X*1.01), (0, Y), (r*(Z - .25), r*Z*1.03), ME)
        b((s*(X - .1), s*(X + .06)), (.3, Y - .3), (-.06, .06), E)
        for r in (-1.2, -.5, .5, 1.2): b((X, X + .1), (.3, Y - .3), (r - .05, r + .05), BR)
    cols.append({"c": [x, y + Y/2, z], "t": [2*X, Y, 2*Z], "r": ry})
def caixa(m, x, z, s, ry, y=0):
    R = rot(0, ry, 0); m.casco([Vector((x, y, z)) + R @ Vector((a*s*k, b, c*s*k)) for a in (1, -1) for c in (1, -1) for b, k in ((0, .94), (.12*s, 1), (1.88*s, 1), (2*s, .94))], ME)
    for a in (1, -1): m.casco([Vector((x, y, z)) + R @ Vector((a*s*q, b, c*s*.25)) for q in (.98, 1.05) for b in (.5*s, 1.4*s) for c in (1, -1)], AM)
def grupo(m, x, z, ry, sem):
    """Conjunto compacto: contêineres empilhados, caixas, tambores e canos num raio de 9 m."""
    r = random.Random(sem); R = rot(0, ry, 0); w = lambda a, c: tuple((Vector((x, 0, z)) + R @ Vector((a, 0, c)))[i] for i in (0, 2))
    a = w(0, 0); conteiner(m, a[0], 0, a[1], ry, CT); a = w(.6, 4.6); conteiner(m, a[0], 0, a[1], ry + 4, CT2 if sem % 2 else CT); a = w(-.5, .8); conteiner(m, a[0], 4.2, a[1], ry - 7, CT if sem % 2 else CT2)
    for i in range(3): a = w(-7.8 + r.uniform(-.2, .2), -.8 + i*2.5); caixa(m, a[0], a[1], r.uniform(.8, 1.1), ry + r.uniform(-12, 12))
    a = w(-7.7, .4); caixa(m, a[0], a[1], .75, ry + 20, 2.1); a = w(-7.8, 1.7); cols.append({"c": [a[0], 1.1, a[1]], "t": [2.4, 2.2, 7.4], "r": ry})
    for i in range(5): a = w(7.9 + (i % 2)*1.5, -.6 + i*1.1); cilindro(m, .62, .62, 0, 1.7, AM if i == 2 else ME, 10, (a[0], 0, a[1])); [cilindro(m, .67, .67, yy, yy + .1, E, 10, (a[0], 0, a[1])) for yy in (.5, 1.1)]
    a = w(8.6, 1.6); cols.append({"c": [a[0], .9, a[1]], "t": [2.8, 1.8, 6], "r": ry})

# ---- norte: duas torres-prédio e a ponte
m = novo("Norte")
for s in (-1, 1):
    X_ = lambda a, b: (min(s*a, s*b), max(s*a, s*b)); oe = "l" if s < 0 else "o"
    massa(m, X_(30, 64), (0, 12), (98, 142), faixa=True); massa(m, X_(44, 62), (12, 18), (118, 140)); massa(m, X_(50, 62), (18, 24), (128, 140)); corrimao(m, X_(50, 62), (128, 140), 24, ("s",))
    massa(m, X_(52, 64), (0, 4), (86, 98), 4); massa(m, X_(40, 52), (0, 8), (86, 98), 4)
ponte(m, (-30, 120), (30, 120), 12, 11); ponte(m, (-44, 134), (44, 134), 18, 6)
for i, x in enumerate((-22, -8, 8, 22)): m.tubo([(x, 24 - abs(x)*.05, 98 + i)] and [(-40, 17 + i*.4, 100 + i*2), (-20, 14 + i*.4, 100 + i*2), (0, 13 + i*.4, 100 + i*2), (20, 14 + i*.4, 100 + i*2), (40, 17 + i*.4, 100 + i*2)], .22, 6, E)
# ---- leste: pátio elevado, com passagem por baixo
m = novo("Leste"); P6 = [(a, b) for a in (0, .5, 1) for b in (0, 1)] ; laje(m, (98, 154), (-32, 32), 12, 1.4, P6, 3); corrimao(m, (98, 154), (-32, 32), 12, ("o", "l")); massa(m, (86, 98), (0, 4), (-32, -20), 4); massa(m, (86, 98), (0, 8), (-20, -8), 4); massa(m, (154, 164), (0, 6), (16, 30))
massa(m, (126, 142), (12, 18), (-8, 8), faixa=True); massa(m, (142, 154), (12, 24), (-8, 8)); corrimao(m, (142, 154), (-8, 8), 24, ("o",)); laje(m, (104, 122), (44, 62), 6, 1.2); corrimao(m, (104, 122), (44, 62), 6, ("s", "o"))
barra(m, (148, 24, 0), (148, 40, 0), 1.6, ME); trelica(m, (148, 37, 0), (106, 37, 0), 2.4, ME, 10, .5, .28); trelica(m, (148, 37, 0), (166, 37, 0), 2.4, ME, 4, .5, .28); m.bloco((160, 166), (34, 37), (-1.6, 1.6), CO, .2); barra(m, (112, 37, 0), (112, 27, 0), .14, E); m.bloco((110.8, 113.2), (25.6, 27), (-1, 1), AM, .1)
# ---- sul: pirâmide de quatro níveis
m = novo("Sul"); massa(m, (-48, 48), (0, 6), (-164, -100), faixa=True); massa(m, (-34, 34), (6, 12), (-164, -114)); massa(m, (-20, 20), (12, 18), (-164, -130)); massa(m, (-8, 8), (18, 24), (-160, -144)); corrimao(m, (-8, 8), (-160, -144), 24, ("n",))
for s in (1, -1): massa(m, (min(s*24, s*33), max(s*24, s*33)), (12, 16), (-160, -146), 4); [cilindro(m, .9, .9, 6, 12, ME, 12, (s*(38 + 3*i), 0, -158)) or cilindro(m, 1.05, 1.05, 8.6, 9.2, E, 12, (s*(38 + 3*i), 0, -158)) for i in range(3)]
# ---- oeste: silos ligados por passarelas
m = novo("Oeste"); silo(m, -106, -30, 11, 11); silo(m, -140, -6, 12, 16.5); silo(m, -108, 28, 11, 22); massa(m, (-100, -90), (0, 5.5), (-50, -40), 5.5)
def lig(a, ra, b, rb, h):
    """Passarela inclinada no plano, entre dois silos."""
    a, b = Vector((a[0], h, a[1])), Vector((b[0], h, b[1])); d = (b - a).normalized(); a, b = a + d*ra, b - d*rb; n = Vector((d.z, 0, -d.x)); L_ = (b - a).length; m.casco([p + n*s*2.6 + Vector((0, y, 0)) for p in (a - d*1.2, b + d*1.2) for s in (1, -1) for y in (-.7, 0)], CO)
    for s in (1, -1): grade(m, a + n*s*2.3, b + n*s*2.3, ME, 1.25, 3); trelica(m, a + n*s*2.1 - Vector((0, 2.8, 0)), b + n*s*2.1 - Vector((0, 2.8, 0)), 2.1, ME, 7, .28, .17)
    c = (a + b)/2; cols.append({"c": [c.x, h - .35, c.z], "t": [5.2, .7, L_ + 2.4], "r": math.degrees(math.atan2(d.x, d.z))})
lig((-106, -30), 11, (-140, -6), 12, 11); lig((-140, -6), 12, (-108, 28), 11, 16.5)
# ---- cantos: prédios encostados na muralha, que levam à passarela
for sx, nx in ((-1, "O"), (1, "L")):
    for sz, nz in ((-1, "S"), (1, "N")):
        m = novo("Canto_" + nz + nx); X_ = lambda a, b: (min(sx*a, sx*b), max(sx*a, sx*b)); Z_ = lambda a, b: (min(sz*a, sz*b), max(sz*a, sz*b))
        massa(m, X_(146, 194), (0, 12), Z_(160, 194), faixa=True); massa(m, X_(166, 194), (0, 6), Z_(138, 160)); massa(m, X_(172, 194), (12, 17), Z_(172, 194), 5); massa(m, X_(146, 158), (12, 24 if sx*sz > 0 else 18), Z_(182, 194))
        m.quad([(sx*k, y, sz*159.9) for k, y in ((174, 3), (162, 3), (162, 9), (174, 9))] if False else [(sx*150 + dx, y, sz*159.93) for dx, y in ((-6*-sz + (0), 4.5), (6*-sz, 4.5), (6*-sz, 10.5), (-6*-sz, 10.5))][::1], S01, (0, 0, -sz), [(1, 0), (0, 0), (0, 1), (1, 1)]) if False else None
        zz = sz*159.5; e = -sz; cx = sx*160 ; m.quad([(cx - 6*e, 3.6, zz), (cx + 6*e, 3.6, zz), (cx + 6*e, 9.6, zz), (cx - 6*e, 9.6, zz)], S01, (0, 0, -sz), [(1, 0), (0, 0), (0, 1), (1, 1)] if True else None)
# ---- passarela em volta da muralha, a 17 m
m = novo("Passarela"); D0, D1, HP = 193.5, 199.6, 17
for s in (1, -1):
    f = (min(s*D0, s*D1), max(s*D0, s*D1))
    for emx in (True, False):
        g = lambda u, y, w: (u, y, w) if emx else (w, y, u); lim = 193.5 if emx else 193.5; x, z = ((-D1, D1), f) if emx else (f, (-D0, D0)); col(x, (HP - .8, HP), z); m.bloco(x, (HP - .8, HP), z, CO, .1, ()); b = s*(D0 - .05); m.bloco(*((((-D0, D0), (HP - .6, HP - .25), (min(b, b - s*.08), max(b, b - s*.08)))) if emx else (((min(b, b - s*.08), max(b, b - s*.08)), (HP - .6, HP - .25), (-D0, D0)))), AM, 0, ())
        for i in range(20):
            u = -190 + 20*i
            if abs(u) < 172 and i % 5 != 2: grade(m, g(u - 10, HP, s*(D0 + .3)), g(u + 10, HP, s*(D0 + .3)), ME, 1.25, 4)
            m.casco([g(u - 10 + a, y, s*w) for a in (-.5, .5) for y, w in ((HP - .8, D0 + .4), (HP - .8, D1), (HP - 5.5, D1), (HP - 1.8, D0 + .4))], CO)
            m.casco([g(u + a, y, s*w) for a in (-1.1, 1.1) for y in (HP - 1.15, HP - .82) for w in (195.4, 196.2)], LU)
# ---- conjuntos de objetos pequenos, encostados nas estruturas
m = novo("Conjuntos")
for i, (x, z, r) in enumerate(((-73, 126, 90), (73, 112, 90), (142, -44, 0), (108, -20, 90), (-58, -140, 90), (58, -122, 90), (-150, 34, 45), (-96, -4, 80), (176, 124, 90), (-176, -124, 90))): grupo(m, x, z, r, i)
# ---- pinturas do chão
m = novo("Pintura")
def risco(x, z, mat): m.quad([(x[0], .04, z[0]), (x[1], .04, z[0]), (x[1], .04, z[1]), (x[0], .04, z[1])], mat, (0, 1, 0))
for s in (1, -1):
    for i in range(18): risco((s*76 - .2, s*76 + .2), (-176 + i*20, -166 + i*20), BR); risco((-176 + i*20, -166 + i*20), (s*76 - .2, s*76 + .2), BR)
    risco((s*20 - .25, s*20 + .25), (50, 186), AM); risco((s*56 - .25, s*56 + .25), (-96, -50), AM); risco((50, 96), (s*36 - .25, s*36 + .25), AM); risco((-88, -50), (s*36 - .25, s*36 + .25), AM)
def arco(r0, r1, n, mat, a0=0, a1=360):
    for i in range(n): a, b = [math.radians(a0 + (a1 - a0)*(i + k)/n) for k in (0, 1)]; m.quad([(r*math.sin(t), .04, r*math.cos(t)) for r, t in ((r0, a), (r1, a), (r1, b), (r0, b))], mat, (0, 1, 0))
arco(29.6, 30.2, 64, AM)
for k in range(4): arco(24, 24.8, 8, BR, 90*k + 25, 90*k + 65)

obs = []
for k in mods: o = k.malha(); exportar(o); medir(o); obs.append(o)
json.dump(cols, open(os.path.join(SAIDA, "s01_colisores.json"), "w")); print("## colisores", len(cols), "tris", sum(len(o.data.polygons) for o in obs))
bpy.ops.mesh.primitive_plane_add(size=400); ch = bpy.context.object; ch.data.materials.append(bpy.data.materials["Patio_Concreto"])
ver(obs + [ch], AQUI + "/ver/s01_a.png", (150, 210, -260), (0, 0, -5), 62, (1500, 900), (50, 0, 30), 2, .8)
ver(obs + [ch], AQUI + "/ver/s01_b.png", (12, 6, 20), (-20, 12, 130), 75, (1500, 800), (50, 0, 30), 2, .8)
bpy.ops.wm.save_as_mainfile(filepath=AQUI + "/S01.blend", compress=True)
