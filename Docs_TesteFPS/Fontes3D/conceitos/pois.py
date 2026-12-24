# Pontos de interesse da arena, pela prancha C17. Medidas da prancha, em metros. Pivô no chão, no centro.
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import *
bpy.ops.wm.read_factory_settings(use_empty=True)
CINZA = material("POI_Cinza", (.33, .36, .37)); GRAFITE = material("POI_Grafite", (.08, .095, .11)); COBRE = material("POI_Cobre", (.55, .24, .08)); CLARO = material("POI_Claro", (.62, .64, .63))
AMBAR = material("POI_Ambar", (1, .5, .1), 1, 5); CIANO = material("POI_Ciano", (.3, .9, 1), 1, 5); VERDE = material("POI_Verde", (.1, 1, .3), 1, 4)
FAIXA = material("POI_Faixa", (.8, .6, .1), 1.2); TELA = material("POI_Tela", (1, .25, .08), 1, 2); PEDRA = material("POI_Pedra", (.13, .14, .16), 3); NEF = material("Neferium_Cristal", (.004, .004, .006), 2); VERDE_M = material("POI_Oliva", (.22, .26, .22)); SC = material("POI_SC08", (.8, .8, .75), 1)
mods = []
def novo(n): m = Modulo("POI_" + n); mods.append(m); return m

# ---- Jazida: cristais de Neferium rasgando placas de rocha
m = novo("Jazida"); rnd = random.Random(8)
def cristal(x, z, r, h, tx, tz, n=6):
    b, t, p = [], [], Vector((x + tx, h, z + tz)); g = rnd.uniform(0, 60); k = .62
    for i in range(n):
        a = math.radians(g + i*360/n); q = r * rnd.uniform(.82, 1.12); b.append(Vector((x + q*.72*math.cos(a), -.1, z + q*.72*math.sin(a)))); t.append(Vector((x + tx*k + q*math.cos(a), h*(k + rnd.uniform(-.08, .1)), z + tz*k + q*math.sin(a))))
    m.casco(b + t + [p], NEF)
cristal(0, 0, .85, 5.0, .1, 0)
for x, z, r, h, tx, tz in ((-1.0, .2, .55, 3.5, -.75, .1), (1.05, .1, .55, 3.3, .85, .1), (.45, .95, .42, 2.7, .3, .55), (-.55, -.9, .45, 2.9, -.3, -.6), (.6, -.85, .4, 2.4, .5, -.5), (-.6, 1.0, .34, 1.9, -.4, .6), (1.6, .75, .26, 1.4, .5, .4), (-1.65, -.35, .28, 1.5, -.5, -.2), (.05, 1.5, .24, 1.2, .05, .4), (-1.4, .9, .2, 1.1, -.35, .3)): cristal(x, z, r, h, tx, tz)
for i in range(13):
    a = i*2*math.pi/13 + rnd.uniform(-.1, .1); d = rnd.uniform(1.5, 2.25); s = rnd.uniform(.55, .9); y = rnd.uniform(.22, .42); q = rot(rnd.uniform(-12, 12), math.degrees(-a), rnd.uniform(-10, 10)); c = Vector((d*math.cos(a), y*.6, d*math.sin(a)))
    m.casco([c + q @ Vector((sx*s*.75*rnd.uniform(.75, 1), sy*y, sz*s*rnd.uniform(.75, 1))) for sx in (1, -1) for sy in (1, -1) for sz in (1, -1)], PEDRA)
for i in range(9):
    a = rnd.uniform(0, 6.28); d = rnd.uniform(2.6, 3.4); s = rnd.uniform(.12, .28); m.casco([Vector((d*math.cos(a), s*.3, d*math.sin(a))) + Vector((sx*s*rnd.uniform(.5, 1), sy*s*.6, sz*s*rnd.uniform(.5, 1))) for sx in (1, -1) for sy in (1, -1) for sz in (1, -1)], PEDRA)

# ---- Coletor: torre treliçada, base giratória e parábola com bobinas
m = novo("Coletor")
torre(m, 1.55, .95, .35, 3.7, 2, CINZA, .26, .13)
for x in (1, -1):
    for z in (1, -1):
        m.bloco((x*1.6 - .5, x*1.6 + .5), (0, .3), (z*1.6 - .5, z*1.6 + .5), GRAFITE, .08); cilindro(m, .3, .2, .3, .6, CINZA, 8, (x*1.55, 0, z*1.55))
        for a, b in ((.34, .34), (-.34, .34), (.34, -.34), (-.34, -.34)): cilindro(m, .07, .07, .3, .38, CLARO, 6, (x*1.6 + a, 0, z*1.6 + b))
cilindro(m, .32, .32, .3, 3.8, GRAFITE, 10); cilindro(m, 1.35, 1.5, 3.7, 3.95, GRAFITE, 20); cilindro(m, 1.5, 1.5, 3.95, 4.2, CINZA, 20); cilindro(m, .85, .75, 4.2, 4.6, GRAFITE, 16)
for i in range(10): a = i*math.pi/5; m.bloco((1.44*math.sin(a) - .12, 1.44*math.sin(a) + .12), (3.98, 4.26), (1.44*math.cos(a) - .12, 1.44*math.cos(a) + .12), CLARO, .03)
for x, k in ((-1.25, AMBAR), (1.25, CIANO)): cilindro(m, .13, .13, 4.2, 4.3, GRAFITE, 8, (x, 0, .3)); cilindro(m, .1, .06, 4.3, 4.55, k, 8, (x, 0, .3))
for s in (1, -1): m.casco([(s*x, y, z) for x in (.34, .56) for y, z in ((4.5, -.5), (4.5, .5), (5.45, -.3), (5.45, .25))], CINZA); cilindro(m, .2, .2, .3, .68, CLARO, 10, (0, 5.2, 0), rot(0, 0, -90*s))
D = rot(48, 0, 0); O = Vector((0, 5.35, .1)); W = lambda r, a, h: O + D @ Vector((r*math.sin(a), h, r*math.cos(a)))
par = lambda r: .35 + .2*r*r; n = 24; rs = [.3, .8, 1.3, 1.75, 2.1]
for i in range(n):
    a, b = 2*math.pi*i/n, 2*math.pi*(i+1)/n
    for r0, r1 in zip(rs, rs[1:]):
        q = [W(r0, a, par(r0)), W(r1, a, par(r1)), W(r1, b, par(r1)), W(r0, b, par(r0))]; m.quad(q, CLARO, D @ Vector((-math.sin(a)*.5, 1, -math.cos(a)*.5)))
        q = [p - D @ Vector((0, .09, 0)) for p in q]; m.quad(q, CINZA, D @ Vector((0, -1, 0)))
    barra(m, W(2.1, a, par(2.1)), W(2.1, b, par(2.1)), .14, CINZA)
    if i % 3 == 0: barra(m, W(.4, a, par(.4) - .14), W(2.05, a, par(2.05) - .14), .1, GRAFITE)
for r, e in ((1.0, .1), (1.13, .1), (1.26, .1), (1.39, .1)): m.tubo([W(r, 2*math.pi*i/20, par(r) + .12) for i in range(21)], e*.72, 6, COBRE)
for i in range(6): a = i*math.pi/3; barra(m, W(.92, a, par(.92) + .16), W(1.48, a, par(1.48) + .16), .13, GRAFITE)
cilindro(m, .4, .3, -.45, .5, GRAFITE, 12, O, D); cilindro(m, .13, .09, .4, 2.0, CINZA, 8, O, D); cilindro(m, .2, .16, 2.0, 2.3, CLARO, 10, O, D); cilindro(m, .09, .04, 2.3, 2.5, AMBAR, 8, O, D)
for i in range(3): a = i*2*math.pi/3; barra(m, W(1.55, a, par(1.55)), O + D @ Vector((0, 1.95, 0)), .06, GRAFITE)
m.tubo([(-.5, 4.3, -.5), (-.9, 4.8, -.9), (-.7, 5.4, -1.0), (-.2, 5.5, -.6)], .1, 6, COBRE)

# ---- Terminal: totem com tela inclinada (+25%)
m = novo("Terminal")
m.perfil((-1.05, 1.05), [(0.12, -.9), (0.12, .75), (1.25, .8), (1.45, .35), (1.45, -.9)], GRAFITE); m.perfil((-1.05, 1.05), [(1.4, -.9), (1.4, .32), (2.75, .02), (2.75, -.9)], GRAFITE); m.perfil((-1.05, 1.05), [(2.7, -.9), (2.7, .5), (2.95, .62), (3.2, .3), (3.2, -.55), (2.9, -.9)], GRAFITE)
m.bloco((-1.25, 1.25), (0, .2), (-1.0, 1.0), CINZA, .06)
for s in (1, -1):
    m.casco([(s*x, y, z) for x in (.98, 1.16) for y, z in ((.2, -.85), (.2, .82), (1.3, .95), (1.55, .55), (2.75, .3), (3.25, .55), (3.25, -.5), (2.9, -.88))], CINZA)
    for y in (.75, 1.9): m.bloco((min(s*1.14, s*1.42), max(s*1.14, s*1.42)), (y - .4, y + .4), (-.65, .15), GRAFITE, .06, ())
    m.tubo([(s*1.6, 0, .95), (s*1.6, .95, .95), (s*1.6, 1.1, .8), (s*1.6, 1.1, -.4), (s*1.45, 1.1, -.55), (s*1.1, 1.1, -.55)], .075, 8, CLARO); cilindro(m, .16, .16, 0, .08, CINZA, 8, (s*1.6, 0, .95))
m.casco([(x, y, z) for x in (-.98, .98) for y, z in ((1.3, .75), (1.3, 1.18), (1.42, 1.2), (1.62, .35))], CINZA)
f = Vector((0, .33, 1.3)).normalized(); caixa_uv(m, [(.86, 1.62, .32), (-.86, 1.62, .32), (-.86, 2.62, .1), (.86, 2.62, .1)], TELA, tuple(f))
for i in range(9):
    for j in range(3): x = -.78 + i*.145; y = 1.44 + j*.055; z = 1.08 - j*.26; m.bloco((x, x + .11), (y, y + .05), (z - .17, z), CLARO if (i + j) % 5 else AMBAR, .01)
m.bloco((.62, .85), (1.45, 1.62), (.6, 1.05), AMBAR, .02)
for i in range(5): m.bloco((-.55, .55), (.35 + i*.13, .41 + i*.13), (.76, .83), CINZA, 0, ())
for s in (1, -1): m.casco([(s*x, y, z) for x in (.55, .8) for y, z in ((0, .8), (0, 1.2), (.35, .85), (.35, .8))], CINZA)
cilindro(m, .1, .07, 3.2, 3.45, AMBAR, 8, (.75, 0, -.2)); m.tubo([(-.7, 3.2, -.4), (-.7, 4.1, -.4)], .03, 5, CLARO)

# ---- Extração: mastro treliçado sobre um anel verde aceso
m = novo("Extracao")
cilindro(m, 2.5, 2.35, 0, .18, GRAFITE, 28); anel(m, 1.7, 2.2, .18, .3, VERDE, 28); anel(m, 2.2, 2.5, .0, .36, CINZA, 28); anel(m, 1.35, 1.7, .1, .34, CINZA, 28)
for i in range(6): a = 60*i; anel(m, 1.65, 2.62, 0, .46, GRAFITE, 24, a - 7, a + 7)
torre(m, .95, .34, .2, 7.6, 7, CINZA, .17, .075)
for x in (1, -1):
    for z in (1, -1): m.bloco((x*.95 - .22, x*.95 + .22), (.15, .5), (z*.95 - .22, z*.95 + .22), GRAFITE, .05); m.casco([(x*(.8 + a), y, z*(.8 + b)) for a in (-.02, .1) for b in (-.02, .1) for y in (2.2, 3.1)], FAIXA)
cilindro(m, .13, .13, .2, 8.4, GRAFITE, 8); m.bloco((-.62, .62), (7.55, 7.7), (-.62, .62), CINZA, .04, ()); m.bloco((-.5, .5), (8.3, 8.4), (-.5, .5), CINZA, .03, ())
for i in range(4):
    R4 = rot(0, 90*i, 0); b = R4 @ Vector((0, 0, .85)); barra(m, (0, 7.9, 0), tuple(b + Vector((0, 7.9, 0))), .07, CINZA); m.casco([R4 @ Vector((x, y, z)) for x in (-.17, .17) for y in (7.3, 8.7) for z in (.82, .98)], CLARO)
    if i % 2: m.casco([R4 @ Vector((x, y, z)) for x in (-.13, .13) for y in (5.4, 6.6) for z in (.62, .75)], CLARO); barra(m, (0, 6, 0), tuple(R4 @ Vector((0, 0, .65)) + Vector((0, 6, 0))), .06, CINZA)
for x, z, h in ((0, 0, 10.0), (.38, .38, 9.3), (-.38, -.38, 9.0)): m.tubo([(x, 8.3, z), (x, h, z)], .035, 5, CLARO)
for x, z, k in ((.45, -.45, AMBAR), (-.45, .45, VERDE), (0, .02, VERDE)): cilindro(m, .09, .06, 8.4, 8.65, k, 8, (x, 0, z))

# ---- Contêiner de suprimentos SC-08
m = novo("Conteiner"); X, Y, Z = 2.0, 2.8, 1.25
m.bloco((-X + .06, X - .06), (.16, Y - .1), (-Z + .07, Z - .07), VERDE_M)
for s in (1, -1):
    for i in range(17): x = -X + .22 + i*(2*X - .44)/16; m.bloco((x - .065, x + .065), (.22, Y - .16), (min(s*(Z - .08), s*Z), max(s*(Z - .08), s*Z)), VERDE_M, .02)
    for z in (Z,): m.bloco((-X, X), (.08, .26), (min(s*(Z - .12), s*Z*1.02), max(s*(Z - .12), s*Z*1.02)), GRAFITE, .02, ()); m.bloco((-X, X), (Y - .2, Y), (min(s*(Z - .12), s*Z*1.02), max(s*(Z - .12), s*Z*1.02)), CINZA, .02, ())
    for t in (1, -1): m.bloco((min(s*(X - .14), s*X*1.01), max(s*(X - .14), s*X*1.01)), (0, Y + .02), (min(t*(Z - .14), t*Z*1.03), max(t*(Z - .14), t*Z*1.03)), CINZA, .02)
    m.casco([(x, y, s*z) for x in (.25, .55) for y in (.2, Y - .1) for z in (Z - .05, Z + .035)], FAIXA); m.casco([(x, y, s*z) for x in (-X + .15, X - .15) for y in (1.1, 1.3) for z in (Z - .05, Z + .03)], FAIXA)
    q = [(.75*s, 1.9, s*(Z + .04)), (1.7*s, 1.9, s*(Z + .04)), (1.7*s, 2.38, s*(Z + .04)), (.75*s, 2.38, s*(Z + .04))]; caixa_uv(m, q[::-1] if False else [(1.7*s, 1.9, s*(Z+.04)), (.75*s, 1.9, s*(Z+.04)), (.75*s, 2.38, s*(Z+.04)), (1.7*s, 2.38, s*(Z+.04))], SC, (0, 0, s))
for i in range(13): x = -X + .3 + i*(2*X - .6)/12; m.bloco((x - .08, x + .08), (Y - .12, Y - .02), (-Z + .1, Z - .1), VERDE_M, .02)
m.casco([(x, y, z) for x in (.25, .55) for y in (Y - .05, Y + .01) for z in (-Z, Z)], FAIXA)
for t in (1, -1):
    m.bloco((-X - .02, -X + .08), (.26, Y - .22), (min(t*.03, t*(Z - .14)), max(t*.03, t*(Z - .14))), VERDE_M, .02, ())
    for k in (.3, .75): m.tubo([(-X - .07, .3, t*k), (-X - .07, Y - .28, t*k)], .035, 6, CLARO); m.bloco((-X - .13, -X), (1.05, 1.2), (t*k - .16, t*k + .16), GRAFITE, .02, ())
    for y in (.5, 1.4, 2.3): m.bloco((-X - .08, -X), (y - .08, y + .08), (t*(Z - .18) - .09, t*(Z - .18) + .09), GRAFITE, .01, ())

obs = []
for k in mods: o = k.malha(); exportar(o); medir(o); obs.append(o)
for i, o in enumerate(obs): o.location = pb(((i - 2) * -6.5, 0, 0))
ver(obs, AQUI + "/ver/pois.png", (-4, 6, 26), (0, 3.8, 0), 62, (1500, 800))
bpy.ops.wm.save_as_mainfile(filepath=AQUI + "/POIs.blend", compress=True)
