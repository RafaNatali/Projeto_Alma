# Arena de treino pela prancha C20: galpão de concreto com mezaninos, treliças, claraboias e galeria de observação.
# Tudo já no lugar do mundo. As estações (pista, plataformas, dash, cobertura) têm as medidas exatas dos colisores do treino.
import os, sys, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import *
bpy.ops.wm.read_factory_settings(use_empty=True)
CC = material("Treino_Concreto", (.27, .31, .33), 10); PI = material("Treino_Piso", (.13, .175, .20), 16); ME = material("Treino_Metal", (.12, .15, .17), 4); LU = material("Treino_Luz", (.85, .95, 1), 1, 6)
CE = material("Treino_Claraboia", (.7, .88, 1), 6, 3); VI = material("Treino_Vidro", (.25, .72, .8), 1, 1.2); AM = material("Treino_Amarelo", (.80, .50, .08), 4); AL = material("Treino_Alerta", (1, .25, .05), 1, 5); FX = material("Treino_Faixa", (.8, .55, .05), 2); FE = material("Treino_Feixe", (.5, .7, .8), 1)
mods, cols = [], []
def novo(n): m = Modulo("Treino_" + n); mods.append(m); return m
def col(x, y, z): cols.append({"c": [round((k[0]+k[1])/2, 3) for k in (x, y, z)], "t": [round(k[1]-k[0], 3) for k in (x, y, z)]})
def solido(m, x, y, z, mat=CC, ch=.2, **k): m.bloco(x, y, z, mat, ch, **k); col(x, y, z)
W, H, PX = 119, 36, 105                       # meia largura, altura, linha dos pilares

# ---- piso com anéis de distância
m = novo("Piso")
for i in range(12):
    for j in range(12): a, b = -120 + 20*i, -120 + 20*j; m.quad([(a, 0, b), (a+20, 0, b), (a+20, 0, b+20), (a, 0, b+20)], PI, (0, 1, 0))
def fita(r0, r1, a0, a1, n, y=.03):
    for i in range(n):
        a, b = math.radians(a0 + (a1-a0)*i/n), math.radians(a0 + (a1-a0)*(i+1)/n)
        m.quad([(r*math.sin(t), y, r*math.cos(t)) for r, t in ((r0, a), (r1, a), (r1, b), (r0, b))], AM, (0, 1, 0))
def texto(t, x, z, tam, ang):
    c = bpy.data.curves.new("t", "FONT"); c.body = t; c.size = tam; c.align_x = "CENTER"; c.align_y = "CENTER"; c.font = bpy.data.fonts.load(os.environ["FONTE"], check_existing=True); c.resolution_u = 2
    o = bpy.data.objects.new("t", c); me = bpy.data.meshes.new_from_object(o); s, k = math.sin(math.radians(ang)), math.cos(math.radians(ang)); b = len(m.v)
    m.v += [Vector((x + v.co.x*k + v.co.y*s, .035, z - v.co.x*s + v.co.y*k)) for v in me.vertices]
    for p in me.polygons:
        f = [b + i for i in p.vertices]; n = (m.v[f[1]]-m.v[f[0]]).cross(m.v[f[2]]-m.v[f[0]]); m.f.append((f if n.y > 0 else f[::-1], AM, None))
    bpy.data.objects.remove(o)
for r in (25, 50, 75, 100):
    ab = math.degrees(5.2/r); cortes = [math.degrees(0) + 38, 142, 218, 322]           # vão para o número
    for a, b in zip(cortes, cortes[1:] + [cortes[0] + 360]): fita(r - .32, r + .32, a + ab, b - ab, max(6, int(r*(b-a)/260)))
    for a in cortes: t = math.radians(a); texto("%d m" % r, r*math.sin(t), r*math.cos(t), 5.2, a if math.cos(t) > 0 else a + 180)
for k in range(4): a = 90*k; t = math.radians(a); d, n = Vector((math.sin(t), 0, math.cos(t))), Vector((math.cos(t), 0, -math.sin(t))); m.quad([d*6 - n*.15 + Vector((0, .03, 0)), d*6 + n*.15 + Vector((0, .03, 0)), d*22 + n*.15 + Vector((0, .03, 0)), d*22 - n*.15 + Vector((0, .03, 0))], AM, (0, 1, 0))
fita(5.7, 6.0, 0, 360, 32)

# ---- casca: paredes com painéis, pilares e dois mezaninos de cada lado
def parede(m, eixo, s, de, ate, passo, y0=0):
    """Painéis de concreto com junta escura entre eles."""
    n = round((ate - de) / passo)
    for i in range(n):
        for a, b, ch in ((y0, 11.8, .12), (12, 23.8, .12), (24, H, .12)):
            u = (de + i*passo + .1, de + (i+1)*passo - .1); w = (s*W, s*(W + 1.2)); w = (min(w), max(w))
            m.bloco(*((w, (a, b), u) if eixo == "x" else (u, (a, b), w)), CC, ch, ())
    f = (s*(W + .5), s*(W + 1.4)); f = (min(f), max(f)); m.bloco(*((f, (0, H), (de, ate)) if eixo == "x" else ((de, ate), (0, H), f)), E, 0, ())
for s, nome in ((-1, "Lado_O"), (1, "Lado_L")):
    m = novo(nome); parede(m, "x", s, -W, W, 14)
    for i in range(8):
        z = -105 + 30*i; x = (min(s*(PX - 1.7), s*(PX + 1.7)), max(s*(PX - 1.7), s*(PX + 1.7)))
        solido(m, x, (0, H), (z - 1.7, z + 1.7), CC, .35); m.bloco((x[0] - .3, x[1] + .3), (0, 1.6), (z - 2, z + 2), CC, .3); m.bloco((x[0] - .02, x[1] + .02), (1.62, 2.5), (z - 1.72, z + 1.72), FX if i % 2 else CC, .3)
        for y in (9, 18): m.perfil((z - .7, z + .7), [(0, 0)], CC) if False else m.casco([(s*(PX + a), y - b, z + c) for a, b in ((1.5, 3.4), (1.5, 1.2), (6, 1.2)) for c in (-.8, .8)], CC)
    for y in (9, 18):
        lx = (min(s*(PX - 2.4), s*W), max(s*(PX - 2.4), s*W)); solido(m, lx, (y - 1.2, y), (-W, W), CC, .15, sem=()); bx = s*(PX - 2.35)
        m.bloco((min(bx, bx - s*.06), max(bx, bx - s*.06)), (y - .75, y - .5), (-W, W), AM, 0, ())
        for i in range(17): a = -W + 14*i; grade(m, (s*(PX - 2.1), y, a), (s*(PX - 2.1), y, min(a + 14, W)), ME, 1.3, 3.5) if not (i in (3, 8, 13)) else None
        for i in range(16):                                                                   # luminárias embaixo do mezanino
            z = -112 + 15*i; m.bloco((min(s*108, s*110), max(s*108, s*110)), (y - 1.6, y - 1.35), (z - 2.4, z + 2.4), LU, .04, ()); m.bloco((min(s*107.8, s*110.2), max(s*107.8, s*110.2)), (y - 1.4, y - 1.2), (z - 2.6, z + 2.6), ME, 0, ())
        for k, d in ((0, .35), (1.1, .22), (1.7, .14)): m.tubo([(s*(W - 1.2 - k), y - 2.2, -W), (s*(W - 1.2 - k), y - 2.2, W)], d, 8, ME)
    for i in range(3):                                                                        # degraus até o mezanino
        z = -40 + 45*i
        for k, h in enumerate((3, 6)): solido(m, (min(s*(PX - 3 - 5*(1 - k) - 5), s*(PX - 3 - 5*(1 - k))), max(s*(PX - 3 - 5*(1 - k) - 5), s*(PX - 3 - 5*(1 - k)))), (0, h), (z - 4, z + 4), CC, .2)
    for i in range(4): z = -75 + 60*i; m.bloco((min(s*(W-.1), s*(W-.6)), max(s*(W-.1), s*(W-.6))), (24.5, 25.3), (z - .5, z + .5), AL, .1, ())

# ---- fundo norte: galeria de observação envidraçada
m = novo("Norte"); parede(m, "z", 1, -W, W, 14)
gx, gz = 46, W - 9; solido(m, (-gx, gx), (14, 15.6), (gz, W), CC, .3, sem=()); solido(m, (-gx, gx), (22, 24), (gz, W), CC, .3, sem=()); col((-gx, gx), (15.6, 22), (gz, W))
m.bloco((-gx + 1, gx - 1), (15.6, 22), (W - .4, W), VI, 0, ())
for i in range(9): x = -gx + i*2*gx/8; m.bloco((x - .3, x + .3), (15.6, 22), (gz, gz + .5), ME, 0, ())
for s in (1, -1): m.bloco((min(s*gx, s*(gx - .6)), max(s*gx, s*(gx - .6))), (15.6, 22), (gz, W), CC, 0, ()); m.casco([(s*x, y, z) for x in (30, 33) for y, z in ((14, gz + 1), (14, W), (7, W))], CC)
m.bloco((-gx + .5, gx - .5), (18.6, 18.8), (gz + .05, gz + .3), ME, 0, ()); m.bloco((-gx, gx), (15.6, 16.8), (gz + .1, gz + .4), ME, 0, ())
rnd = random.Random(3)
for i in range(18):                                                                           # mesas e gente em silhueta
    x = -gx + 3 + i*(2*gx - 6)/17; h = rnd.uniform(1.1, 1.9); m.bloco((x - 1.1, x + 1.1), (15.6, 15.6 + h), (gz + 3, gz + 4), E, 0, ())
    if i % 3 == 1: cilindro(m, .3, .25, 15.6, 17.1, E, 7, (x + 1.5, 0, gz + 1.7)); cilindro(m, .16, .14, 17.1, 17.5, E, 7, (x + 1.5, 0, gz + 1.7))
for i in range(8): x = -40 + i*80/7; m.bloco((x - 3, x + 3), (21.6, 21.75), (gz + 4, gz + 4.6), LU, 0, ())
for x in (-62, 62): m.bloco((x - .6, x + .6), (13, 14), (W - .7, W - .1), AL, .1, ())
solido(m, (-102, 102), (7.8, 9), (W - 6, W), CC, .15, sem=()); grade(m, (-102, 9, W - 5.7), (102, 9, W - 5.7), ME, 1.3, 4)

# ---- fundo sul: portão de mecha
m = novo("Sul"); parede(m, "z", -1, -W, -21, 14); parede(m, "z", -1, 21, W, 14)
for a, b, ch in ((26, H, .2),): m.bloco((-21, 21), (a, b), (-W - 1.2, -W), CC, ch, ())
for s in (1, -1): solido(m, (min(s*18, s*22), max(s*18, s*22)), (0, 27), (-W - 1, -W + 2.5), CC, .4); m.bloco((min(s*17.6, s*18.1), max(s*17.6, s*18.1)), (0, 25), (-W, -W + 2.2), FX, 0, ())
solido(m, (-22, 22), (25, 29), (-W - 1, -W + 2.5), CC, .4, sem=())
for s in (1, -1):
    m.bloco((min(s*.1, s*17.8), max(s*.1, s*17.8)), (0, 25), (-W - .6, -W + .5), ME, .15, ())
    for y in (2.2, 12.4, 22.6): m.bloco((min(s*.6, s*17.2), max(s*.6, s*17.2)), (y - .5, y + .5), (-W + .5, -W + 1), CC, .1, ())
    for a, b in (((s*1, 2.2, -W + .8), (s*17, 12.4, -W + .8)), ((s*17, 2.2, -W + .8), (s*1, 12.4, -W + .8)), ((s*1, 12.4, -W + .8), (s*17, 22.6, -W + .8)), ((s*17, 12.4, -W + .8), (s*1, 22.6, -W + .8))): barra(m, a, b, .7, CC)
    m.bloco((min(s*24, s*26), max(s*24, s*26)), (4, 6.5), (-W, -W + .5), AL if s > 0 else LU, .1, ())
solido(m, (-102, -24), (7.8, 9), (-W, -W + 6), CC, .15, sem=()); solido(m, (24, 102), (7.8, 9), (-W, -W + 6), CC, .15, sem=())
for a, b in ((-102, -24), (24, 102)): grade(m, (a, 9, -W + 5.7), (b, 9, -W + 5.7), ME, 1.3, 4)

# ---- teto: placas, duas claraboias, treliças e lâmpadas
m = novo("Teto"); K = 36; L2 = 5.5
for a, b in ((-W - 1, -K - L2), (-K + L2, K - L2), (K + L2, W + 1)):
    n = max(2, round((b - a) / 14))
    for i in range(n):
        for j in range(8): u, v, z = a + (b-a)*i/n, a + (b-a)*(i+1)/n, -W + j*2*W/8; m.bloco((u + .08, v - .08), (H, H + 1), (z + .08, z + 2*W/8 - .08), CC, 0, ((0, 1, 0),))
    m.quad([(a, H + 1, -W), (b, H + 1, -W), (b, H + 1, W), (a, H + 1, W)], E, (0, -1, 0))
for s in (1, -1):
    m.quad([(s*K - L2, H + 2.2, -W), (s*K + L2, H + 2.2, -W), (s*K + L2, H + 2.2, W), (s*K - L2, H + 2.2, W)], CE, (0, -1, 0))
    for t in (1, -1): x = s*K + t*L2; m.bloco((x - .3, x + .3), (H - .6, H + 2.2), (-W, W), CC, 0, ())
    for i in range(34): z = -W + i*2*W/33; m.bloco((s*K - L2, s*K + L2), (H + 1.7, H + 2), (z - .12, z + .12), ME, 0, ())
    m.bloco((s*K - .15, s*K + .15), (H + 1.7, H + 2), (-W, W), ME, 0, ())
m = novo("Trelicas")
for i in range(8):
    z = -105 + 30*i
    for d in (-1, 1): trelica(m, (-PX, 30.4, z + d), (PX, 30.4, z + d), 4.6, ME, 15, .45, .26)
    for k in range(6): x = -87.5 + 35*k; m.bloco((x - 3.2, x + 3.2), (29.5, 29.75), (z - .35, z + .35), LU, .03, ()); m.bloco((x - 3.4, x + 3.4), (29.75, 30.1), (z - .5, z + .5), ME, 0, ())
for x in (-70, 0, 70): trelica(m, (x, 30.6, -W), (x, 30.6, W), 4, ME, 24, .3, .18)
for x, d in ((-14, .5), (-12.6, .35), (16, .4)): m.tubo([(x, 33, -W), (x, 33, W)], d, 8, ME)
m = novo("Feixes")
for s in (1, -1):
    for i in range(7):                                                                        # luz fria descendo inclinada
        z = -90 + 30*i; a, b = 3.2, 9; x0, x1 = s*K, s*K - 16
        for q in ([(x0, H + 1.5, z - a), (x0, H + 1.5, z + a), (x1, .3, z + b), (x1, .3, z - b)], [(x0 - a, H + 1.5, z), (x0 + a, H + 1.5, z), (x1 + b, .3, z), (x1 - b, .3, z)]): m.quad(q, FE, (1, 0, .3), [(0, 1), (1, 1), (1, 0), (0, 0)])

# ---- pista de tiro
def mureta(m, c, t, faixa=False):
    """Divisória de concreto com pé largo, dentro da caixa do colisor."""
    x, y, z = c; a, b, d = t[0]/2, t[1], t[2]/2; deitada = a > d; y0 = y - b/2; l, e = (a, d) if deitada else (d, a)
    P = lambda u, v, w: (x + u, y0 + v, z + w) if deitada else (x + w, y0 + v, z + u)
    m.casco([P(u, v, w) for u in (-l, l) for v, w in ((0, -e), (0, e), (b*.16, e), (b*.16, -e), (b*.42, e*.62), (b*.42, -e*.62))], CC); m.casco([P(u, v, w) for u in (-l + .05, l - .05) for v, w in ((b*.42, -e*.62), (b*.42, e*.62), (b - .06, e*.5), (b - .06, -e*.5), (b, e*.36), (b, -e*.36))], CC)
    for u in (-l*.5, l*.5): m.casco([P(u + p, v, w) for p in (-.35, .35) for v in (0, b*.12) for w in (-e*1.02, e*1.02)], E)
m = novo("Pista")
for s in (1, -1):
    for z in (10, 30, 50, 70, 90): mureta(m, (s*24, .6, z), (1, 1.2, 10))
for z in (17, 37, 57, 77): m.quad([(-17, .04, z - .18), (17, .04, z - .18), (17, .04, z + .18), (-17, .04, z + .18)], AM, (0, 1, 0))
def para_choque(m, x, z, l, h, e):
    m.bloco((x - l/2, x + l/2), (0, h), (z - e/2, z + e/2), CC, .25); n = max(2, round(l / 6))
    for i in range(n + 1): u = x - l/2 + .5 + i*(l - 1)/n; m.casco([(u + a, y, z - e/2 - f) for a in (-.35, .35) for y, f in ((0, 0), (0, .9), (h*.6, .3), (h - .4, 0))], CC)
    m.bloco((x - l/2 + .3, x + l/2 - .3), (h - .9, h - .5), (z - e/2 - .06, z), AM, 0, ())
para_choque(m, 0, 96, 46, 10, 2)

# ---- plataformas de altura: blocos com degraus, como na prancha
m = novo("Altura"); ox, oz = -66, 30
def plataforma(x, z, lx, lz, h, juntas=()):
    y0 = 0
    for y in list(juntas) + [h]: m.bloco((x - lx/2, x + lx/2), (y0, y - (.0 if y == h else .1)), (z - lz/2, z + lz/2), CC, .18, (BAIXO,)); y0 = y; (m.bloco((x - lx/2 + .15, x + lx/2 - .15), (y - .12, y + .02), (z - lz/2 + .15, z + lz/2 - .15), E, 0, ()) if y != h else None)
    m.bloco((x - lx/2 - .03, x + lx/2 + .03), (h - .45, h - .2), (z - lz/2 - .03, z + lz/2 + .03), AM, 0, ((0, 1, 0), BAIXO))
plataforma(ox, oz, 20, 15, 2); plataforma(ox, oz + 15, 20, 15, 4.5, (2.2,)); plataforma(ox, oz + 30, 20, 15, 8, (2.6, 5.3)); plataforma(ox, oz + 45, 20, 15, 12, (4, 8)); plataforma(ox - 24, oz + 20, 8, 8, 18, (4.5, 9, 13.5))
def degraus(x, l, z0, y0, z1, y1, n):
    for i in range(n): a = z0 + (z1 - z0)*i/n; m.bloco((x - l/2, x + l/2), (y0 - (2 if y0 > 1 else 0), y0 + (y1 - y0)*(i + 1)/n), (a, z1), CC, .05, (BAIXO,))
degraus(ox - 6, 6, oz - 15.6, 0, oz - 7.5, 2, 6); degraus(ox - 6, 6, oz - 1.6, 2, oz + 7.5, 4.5, 7)

# ---- grupo para mísseis: palco baixo
m = novo("Misseis"); x, z = 62, 42
m.bloco((x - 17, x + 17), (0, .5), (z - 13, z + 13), CC, .12); m.bloco((x - 17.02, x + 17.02), (.18, .32), (z - 13.02, z + 13.02), AM, 0, ((0, 1, 0), BAIXO))
for i in range(3): m.bloco((x - 6 + i, x + 6 - i), (0, .16*(i + 1)), (z - 14.5 + i*.5, z - 12.9), CC, .02)
para_choque(m, x, z + 15, 34, 9, 2)

# ---- pista de dash: pilares, arco e setas no chão
m = novo("Dash"); ox, oz = 48, -24
for x, z in ((11, -52), (5, -39), (5, -13), (-5, 0), (5, -65), (-11, -65), (-5, -26), (11, -26), (11, 0), (-11, -39), (-5, -52), (-11, -13)):
    x, z = ox + x, oz + z; m.bloco((x - 1.5, x + 1.5), (0, .9), (z - 1.5, z + 1.5), CC, .12); m.bloco((x - 1.2, x + 1.2), (.9, 6.2), (z - 1.2, z + 1.2), CC, .2); m.bloco((x - 1.23, x + 1.23), (1.5, 2.5), (z - 1.23, z + 1.23), FX, .2, ()); m.bloco((x - 1.5, x + 1.5), (6.2, 7), (z - 1.5, z + 1.5), CC, .15, ())
for s in (1, -1): m.bloco((ox + s*9 - 1, ox + s*9 + 1), (0, 9), (oz + 7, oz + 9), CC, .2); m.bloco((ox + s*9 - 1.05, ox + s*9 + 1.05), (1, 3), (oz + 6.95, oz + 9.05), FX, 0, ())
m.bloco((ox - 10, ox + 10), (9, 11), (oz + 7, oz + 9), CC, .2, ()); m.bloco((ox - 4, ox + 4), (9.5, 10.4), (oz + 9, oz + 9.12), LU, 0, ())
for i in range(9):
    z = oz + 2 - i*8.5
    for s in (1, -1): m.quad([(ox, .04, z - 1.6), (ox, .04, z - .8), (ox + s*2.2, .04, z + .8), (ox + s*2.2, .04, z)], AM, (0, 1, 0))

# ---- cobertura
m = novo("Cobertura"); ox, oz = -60, -52
for x, h, z in ((-6, 2, -8), (6, 1.5, 0), (-18, 1.5, 0), (18, 2, -8)): mureta(m, (ox + x, h/2, oz + z), (7, h, 1.2))
for x, z in ((10, 8), (-6, 6)): x += ox; z += oz; m.bloco((x - 1.5, x + 1.5), (0, 1), (z - 1.5, z + 1.5), CC, .12); m.bloco((x - 1.25, x + 1.25), (1, 7), (z - 1.25, z + 1.25), CC, .25); m.bloco((x - 1.5, x + 1.5), (7, 8), (z - 1.5, z + 1.5), CC, .15, ())

# ---- painel do botão de combate
m = novo("Botao"); x, z = -17, 12.2
m.bloco((x - 3, x + 3), (0, .6), (z - 1.7, z + 1.7), CC, .12); m.bloco((x - 2.5, x + 2.5), (.6, 6.2), (z - .6, z + .6), ME, .15); m.bloco((x - 2.5, x + 2.5), (6.2, 6.55), (z - .6, z + .6), LU, .04, ())
for s in (1, -1): m.bloco((x + s*2.55 - .18, x + s*2.55 + .18), (.6, 6.7), (z - .75, z + .75), CC, .08); m.casco([(x + s*a, y, z + b) for a in (2.3, 2.8) for y, b in ((.6, .6), (.6, 1.5), (2.6, .6))], CC)

obs = []; os.makedirs(SAIDA, exist_ok=True)
for k in mods: o = k.malha(); exportar(o); medir(o); obs.append(o)
json.dump(cols, open(os.path.join(SAIDA, "treino_colisores.json"), "w")); print("## colisores", len(cols))
ver(obs, AQUI + "/ver/treino1.png", (-14, 7, -62), (12, 9, 60), 75, (1500, 850), (38, 0, 60), 1.2, .9)
ver(obs, AQUI + "/ver/treino2.png", (95, 21, 40), (-60, 6, 20), 80, (1500, 850), (38, 0, 60), 1.2, .9)
bpy.ops.wm.save_as_mainfile(filepath=AQUI + "/Treino.blend", compress=True)
