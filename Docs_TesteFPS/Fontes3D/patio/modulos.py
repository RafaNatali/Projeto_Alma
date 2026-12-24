# Módulos do pátio S01. blender -b --factory-startup -P modulos.py
# Paredes: 20 x 24 m, a face mais saliente fica em z=0 e tudo recua para trás (z negativo), fora da área jogável.
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from patio_lib import *
bpy.ops.wm.read_factory_settings(use_empty=True)
R = -1.2                                   # plano principal da parede
mods = []
def novo(n): m = Modulo("Patio_" + n); mods.append(m); return m
def contraforte(m, x, larg, alt, z=0.0, ch=.25):
    m.bloco((x - larg/2, x + larg/2), (0, alt), (R - .6, z), C, ch, (BAIXO, TRAS))
def beiral(m, x, y, h, z, desce=.5):       # faixa saliente com a barriga inclinada
    m.perfil(x, [(y, R), (y + desce, z), (y + h - .15, z), (y + h, z - .15), (y + h, R - .4), (y, R - .4)], C, (TRAS,))
def fundo(m):                              # costas e topo fechados: a parede faz sombra e não deixa passar luz
    m.quad([(-10, 0, -5.3), (10, 0, -5.3), (10, 22.6, -5.3), (-10, 22.6, -5.3)], C, (0, 0, -1)); m.quad([(-10, 22.6, -5.3), (10, 22.6, -5.3), (10, 22.6, R), (-10, 22.6, R)], C, (0, 1, 0))
    for x in (-10, 10): m.quad([(x, 0, -5.3), (x, 0, R), (x, 22.6, R), (x, 22.6, -5.3)], C, (-x, 0, 0)); m.quad([(x, 0, -5.3), (x, 0, R), (x, 22.6, R), (x, 22.6, -5.3)], C, (x, 0, 0))
def coroa(m, alt=24.0):
    beiral(m, (-10, 10), alt - 1.5, 1.5, R + .55)
def rodape(m, x0, x1): m.perfil((x0, x1), [(0, R + .5), (.9, R + .5), (1.3, R), (0, R)], C, (BAIXO, TRAS))
def respiro(m, x, y, l, a, z=R): m.usar("MegaKit_Prop_Vent_Big", (x, y, z + .09), (l, a, .22), (0, 0, 0), M, antes=(90, 0, 0), sem=(TRAS,))

# ---- A: contraforte, fenda com treliça e painel alto liso (recebe o número S01)
m = novo("Parede_A")
m.painel((-10, 10), (0, 22.8), R, [(-5.5, 8, 5.2, 8.2, 2.0, E)])
contraforte(m, -8.2, 3, 24); contraforte(m, 9.2, 1.6, 20.5, -.45)
beiral(m, (-6.7, 8.4), 8.5, 1.7, -.25, .9); rodape(m, -6.7, 8.4)
m.bloco((-6.2, 7.9), (10.8, 21.4), (R - .1, R + .35), C, .18, (TRAS,)); coroa(m)
m.usar("MegaKit_Column_MetalSupport", (1.25, 6.7, R - .7), (13.4, 2.9, .25), mat=M, antes=(90, 0, 90), sem=(TRAS,))
respiro(m, 4.6, 3.1, 4.4, 2.0); m.bloco((-6, -4.6), (1.6, 4.4), (R, R + .35), M, .06, (TRAS,))

# ---- B: volume alto saliente sobre três vãos escuros
m = novo("Parede_B")
m.painel((-10, 10), (0, 11), R - .8, [(-9.2, -3.6, 0, 7.2, 3.2, E), (-2.8, 2.8, 0, 7.2, 3.2, E), (3.6, 9.2, 0, 7.2, 3.2, E)])
for a, b in ((-10, -.12), (.12, 10)):
    m.perfil((a, b), [(8.3, R - .9), (10.3, -.1), (20.3, -.1), (20.9, -.6), (20.9, R - .9)], C, (TRAS,))
m.painel((-10, 10), (20, 24), R, [(-8.5, 8.5, 21.4, 22.5, 1.2, E)])
m.bloco((-10, 10), (23.2, 24), (R - .4, R + .4), C, .15, (TRAS,))
for x in (-3.2, 3.2): m.usar("MegaKit_Column_Simple", (x, 4.2, R - .35), (1.0, 8.4, 1.1), mat=M, antes=(0, 90, 0), sem=(TRAS,))
for i in range(6): m.bloco((-9.2, -3.6), (.15 + i*1.18, 1.2 + i*1.18), (R - 2.6, R - 2.35), M, 0, (TRAS, BAIXO))      # portão de aço fechado
m.bloco((3.6, 9.2), (5.6, 5.95), (R - 1.6, R - 1.2), M, 0, (TRAS,)); m.bloco((-9, 9), (13.2, 13.5), (-.2, 0), M, .05, (TRAS,))
m.usar("MegaKit_Prop_Vent_Wide", (-5, 17.6, -.02), (5.5, 1.1, .2), mat=M, antes=(90, 0, 0), sem=(TRAS,))
m.usar("MegaKit_Prop_Vent_Wide", (5, 17.6, -.02), (5.5, 1.1, .2), mat=M, antes=(90, 0, 0), sem=(TRAS,))

# ---- C: três pilastras, janela-fenda alta e nicho baixo
m = novo("Parede_C")
m.painel((-10, 10), (0, 22.8), R, [(-5.6, -1.6, 14.6, 16.2, 1.6, E), (1.6, 5.6, 14.6, 16.2, 1.6, E), (1.9, 5.3, 0, 5.4, 2.6, E)])
contraforte(m, -7.4, 2.4, 24); contraforte(m, 0, 2.4, 21.6, -.2); contraforte(m, 7.4, 2.4, 24)
for a, b in ((-6.1, -1.3), (1.3, 6.1)):
    m.bloco((a, b), (7.6, 13.2), (R - .1, R + .3), C, .15, (TRAS,)); beiral(m, (a, b), 16.6, .8, -.6, .3)
beiral(m, (1.3, 6.1), 5.5, .9, -.4, .4); rodape(m, -6.1, -1.3); coroa(m)
respiro(m, -3.7, 4.2, 3.6, 1.8); m.bloco((-9.9, -8.7), (9.5, 10.1), (R, R + .3), M, .05, (TRAS,)); m.bloco((8.7, 9.9), (9.5, 10.1), (R, R + .3), M, .05, (TRAS,))

# ---- Porta: vão grande com portal de concreto e a porta pronta do MegaKit
m = novo("Parede_Porta")
m.painel((-10, 10), (0, 22.8), R, [(-5, 5, 0, 10, 2.6, E)])
contraforte(m, -8.6, 2.2, 24); contraforte(m, 8.6, 2.2, 24)
for s in (-1, 1): m.bloco((min(s*4.9, s*6.6), max(s*4.9, s*6.6)), (0, 10.2), (R - .4, -.35), C, .2, (BAIXO, TRAS))
m.perfil((-7.2, 7.2), [(9.6, R), (10.4, -.05), (12.3, -.05), (12.9, -.6), (12.9, R - .2), (9.6, R - .2)], C, (TRAS,))
m.usar("MegaKit_Door_Frame_Square", (0, 5, R - 1.5), (10, 10, 1.0), mat=M, sem=(TRAS,))
m.usar("MegaKit_Door_Simple", (0, 4.2, R - 1.65), (6.2, 8.6, .3), mat=M, sem=(TRAS,), mapa={"MI_Trim_03_Dark": E})
m.bloco((-5.4, 5.4), (14.6, 21), (R - .1, R + .35), C, .18, (TRAS,)); coroa(m)
m.usar("MegaKit_Prop_Vent_Wide", (0, 11.4, 0), (6, .9, .14), mat=M, antes=(90, 0, 0), sem=(TRAS,))

# ---- Canto: torre que fecha o encontro de duas paredes. Pivô no centro; fica em (±82, ±82)
m = novo("Canto")
m.bloco((-3, 3), (0, 15.2), (-3, 3), C, .4); m.bloco((-2.8, 2.8), (15.2, 15.7), (-2.8, 2.8), E, 0); m.bloco((-3, 3), (15.7, 26), (-3, 3), C, .4)
m.bloco((-3.3, 3.3), (0, 1.2), (-3.3, 3.3), C, .3); m.bloco((-2.2, 2.2), (26, 27.2), (-2.2, 2.2), M, .2)

# ---- Blocos para subir. A caixa de colisão é a medida nominal exata
def bloco_alto(nome, lx, ly, lz, cortes):
    m = novo(nome); y0 = 0; X, Z = lx/2, lz/2
    for y in cortes + [ly - .35]:
        m.bloco((-X, X), (y0, y - .12), (-Z, Z), C, .22, (BAIXO,)); m.bloco((-X + .3, X - .3), (y - .4, y + .1), (-Z + .3, Z - .3), E, 0, (BAIXO, (0, 1, 0))); y0 = y
    m.bloco((-X, X), (ly - .35, ly), (-Z, Z), M, .1, (BAIXO,)); return m            # borda de metal: mostra a altura do topo
m = bloco_alto("Bloco_4", 10, 4, 8, [2.3]); 
for s in (0, 180): m.usar("MegaKit_Prop_Vent_Big", tuple(rot(0, s, 0) @ Vector((2.2, 1.15, 4.04))), (3.4, 1.4, .16), (0, s, 0), antes=(90, 0, 0))
m = bloco_alto("Bloco_8", 8, 8, 8, [2.6, 5.4])
for s in (0, 90, 180, 270): m.usar("MegaKit_Prop_Vent_Big" if s % 180 else "MegaKit_Prop_Vent_Wide", tuple(rot(0, s, 0) @ Vector((0, 4 if s % 180 else 6.6, 4.04))), (4.4, 1.7 if s % 180 else .8, .16), (0, s, 0), antes=(90, 0, 0))
m.usar("MegaKit_Door_Simple", (-1.6, 1.3, 4.0), (1.5, 2.4, .2), mapa={"MI_Trim_03_Dark": E})

# ---- Cobertura baixa: duas barreiras da Kenney, uma quebrada, presas por uma base
m = novo("Cobertura")
m.usar("Kenney_detail-barrier-strong-type-a", (-1.5, .72, 0), (3.0, 1.36, 1.3), mat=C, sem=(BAIXO,))
m.usar("Kenney_detail-barrier-strong-damaged", (1.5, .72, 0), (3.0, 1.36, 1.3), mat=C, sem=(BAIXO,))
m.bloco((-3.05, 3.05), (0, .16), (-.75, .75), M, .05); m.bloco((-.14, .14), (.1, 1.45), (-.6, .6), M, .08)
for x in (-2.7, 2.7): m.bloco((x - .1, x + .1), (.1, .75), (-.72, .72), M, .05)

# ---- Pilar de 14 m com sapata; a viga apoia em cima
m = novo("Pilar")
m.bloco((-1.6, 1.6), (0, 1.4), (-1.6, 1.6), C, .3); m.bloco((-1.1, 1.1), (1.4, 12.4), (-1.1, 1.1), C, .2)
m.usar("MegaKit_Column_Large_Straight", (0, 6.9, 1.15), (1.5, 11, .8), sem=(TRAS,)); m.usar("MegaKit_Column_Large_Straight", (0, 6.9, -1.15), (1.5, 11, .8), (0, 180, 0))
m.perfil((-1.5, 1.5), [(12.2, -1.1), (12.2, 1.1), (13.2, 1.7), (14, 1.7), (14, -1.7), (13.2, -1.7)], C)

# ---- Viga superior de 32 m: duas vigas I da Kenney, treliça do MegaKit e canos
m = novo("Viga")
for z in (-1.1, 1.1): m.usar("Kenney_detail-beam", (0, 1.0, z), (32, 2.0, .7), antes=(0, 90, 0))
for i in range(4): m.usar("MegaKit_Column_MetalSupport", (-12 + i*8, .25, 0), (8, .15, 1.9), antes=(0, 90, 0), dec=.5)
m.bloco((-16, 16), (1.95, 2.1), (-1.5, 1.5), E, 0, ()); m.tubo([(-16, 1.2, 0), (16, 1.2, 0)], .3, 8, M); m.tubo([(-16, .7, .5), (16, .7, .5)], .14, 6, E)

# ---- Canos verticais com cotovelos para dentro da parede. Pivô no plano da parede, na base
m = novo("Canos")
def cano(x, y0, y1, d, z):
    m.usar("Kenney_pipe", (x, (y0+y1)/2, z), (d, y1 - y0, d), sem=((0, 1, 0), BAIXO))
    k = d * .5
    for y, s in ((y1, 1), (y0, -1)): m.tubo([(x, y - s*.3, z), (x, y, z), (x, y + s*k*.75, z - k*.2), (x, y + s*k*1.3, z - k*.75), (x, y + s*k*1.5, z - k*1.5), (x, y + s*k*1.5, z - k*1.5 - 1.0)], d*.46, 8, M)
    n = max(2, int((y1 - y0) / 5))
    for i in range(n): m.usar("Kenney_pipe-ring", (x, y0 + (i + .5)*(y1 - y0)/n, z), (d*1.35, d*.8, d*1.35), sem=((0, 1, 0), BAIXO))
cano(-1.0, 2.2, 19.2, 1.0, .7); cano(.35, 6.0, 20.6, .7, .55)
m.usar("Kenney_pipe-large-valve", (-1.0, 3.6, .7), (1.7, 1.5, 1.7), antes=(0, 0, 90), dec=.6)
m.usar("sHdMpk2YD4", (1.3, 11, .2), (.9, 18, .3), mat=E, antes=(0, 0, 90), dec=.8, sem=(TRAS,))
for y in (5.2, 11.5, 17.6): m.bloco((-1.75, 1.8), (y, y + .3), (-.05, .28), M, .05, (TRAS,))

# ---- Cabos pendurados: vão de 24 m entre dois pontos na mesma altura (pivô no meio, na altura dos pontos)
m = novo("Cabos"); rnd = random.Random(4)
for z, f, r, dx in ((-.5, 3.2, .16, 0), (0, 4.4, .11, .6), (.45, 2.3, .13, -.4), (.2, 5.4, .07, 1.2)):
    m.tubo([(-12 + 24*i/14, -f*(1 - ((i - 7)/7)**2) + .12*math.sin(i*1.7 + dx), z + dx*.25*math.sin(math.pi*i/14)) for i in range(15)], r, 5, E)
for x in (-12, 12): m.bloco((x - .35, x + .35), (-.35, .35), (-.9, .9), M, .08, ())
for x, y in ((-5, -2.85), (4.2, -3.2)): m.bloco((x - .12, x + .12), (y - .95, y + .75), (-.65, .65), M, .05, ())

# ---- Contêiner (Quaternius) e entulho junto das paredes
m = novo("Conteiner"); m.usar("dQXRtm5GbO", (0, 2.1, 0), (8.6, 4.2, 4.2), mat=M, dec=.75, sem=(BAIXO,))
m = novo("Entulho"); rnd = random.Random(11)
m.usar("WrIiMMxyEP", (.6, .2, .2), (4.2, .5, 3.4), (0, 24, 0), M)
for i in range(13):
    a, d, s = rnd.uniform(0, 6.28), rnd.uniform(.5, 2.7), rnd.uniform(.35, 1.0)
    c = Vector((math.cos(a)*d*1.2, s*.18, math.sin(a)*d*.8)); q = rot(rnd.uniform(-25, 25), rnd.uniform(0, 360), rnd.uniform(-25, 25))
    m.casco([c + q @ Vector((sx*s*rnd.uniform(.5, .9), sy*s*.3, sz*s*rnd.uniform(.4, .7))) for sx in (1, -1) for sy in (1, -1) for sz in (1, -1)], C)

# ---- Piso 200 x 200 m (passa por baixo das paredes) e o número S01 (12 x 6 m, plano, com transparência)
m = novo("Piso")
for i in range(10):
    for j in range(10): a, b = -100 + 20*i, -100 + 20*j; m.quad([(a, 0, b), (a+20, 0, b), (a+20, 0, b+20), (a, 0, b+20)], PISO, (0, 1, 0))
m = novo("Numero_S01"); m.quad([(6, 0, 0), (-6, 0, 0), (-6, 6, 0), (6, 6, 0)], S01, (0, 0, 1), [(0, 0), (1, 0), (1, 1), (0, 1)])

for k in mods:
    if "Parede" in k.nome: fundo(k)
obs = []
for k in mods:
    o = k.malha(); exportar(o); obs.append(o)
    v = [(-p.co.x, p.co.z, -p.co.y) for p in o.data.vertices]; lo, hi = [min(q[i] for q in v) for i in range(3)], [max(q[i] for q in v) for i in range(3)]
    print(f"## {k.nome:20s} tris {len(o.data.polygons):5d}  x[{lo[0]:.2f},{hi[0]:.2f}] y[{lo[1]:.2f},{hi[1]:.2f}] z[{lo[2]:.2f},{hi[2]:.2f}]  {[s.name for s in o.data.materials]}")
for i, o in enumerate(obs): o.location = ((i % 5) * 28, (i // 5) * 28, 0) if "Piso" not in o.name else (0, 0, -1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AQUI, "Patio_modulos.blend"), compress=True)
