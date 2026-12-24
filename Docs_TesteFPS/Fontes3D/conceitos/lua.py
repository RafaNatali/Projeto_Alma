# Fundo do menu: colônia da Lua dentro de uma cratera, vista do alto. O mecha paira perto da origem, a 0 m; o chão fica a uns -75 m.
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import *
import numpy as np
bpy.ops.wm.read_factory_settings(use_empty=True)
SO = material("Lua_Solo", (.30, .31, .33), 90); PD = material("Lua_Predio", (.16, .19, .21), 14); DO = material("Lua_Domo", (.34, .42, .45), 20); LZ = material("Lua_Luz", (1, .82, .5), 1, 5); LC = material("Lua_LuzFria", (.5, .95, 1), 1, 4); RO = material("Lua_Rocha", (.03, .035, .04), 20)
rnd = random.Random(12); r = np.random.default_rng(5)
CID = (70, 300, 165)                                            # x, z e raio da cratera da cidade
crat = [(-190, 190, 62, 20), (240, 170, 45, 14), (-60, 120, 26, 8), (-330, 420, 95, 26), (330, 520, 110, 30), (30, 95, 14, 4), (-120, 330, 22, 6), (150, 150, 18, 5), (-20, 560, 60, 16)] + [(rnd.uniform(-650, 650), rnd.uniform(20, 800), rnd.uniform(5, 18), 0) for _ in range(60)]
def ruido(x, z, esc):
    t = ruido.g; u, v = x/esc + 40, z/esc + 40; i, j = np.floor(u).astype(int) % 63, np.floor(v).astype(int) % 63; f, g = u % 1, v % 1; f, g = f*f*(3-2*f), g*g*(3-2*g)
    return (t[i, j]*(1-f) + t[i+1, j]*f)*(1-g) + (t[i, j+1]*(1-f) + t[i+1, j+1]*f)*g
ruido.g = r.random((64, 64))
def altura(x, z):
    h = np.full_like(x, -78.0) + 16*(ruido(x, z, 170) - .5) + 7*(ruido(x, z, 60) - .5) + 2.6*(ruido(x, z, 22) - .5) + 1.2*(ruido(x, z, 9) - .5)
    h += 95*np.clip((z - 640)/260, 0, 1)**1.4*(.35 + ruido(x, z, 210))                      # serra no horizonte
    for cx, cz, R, p in crat:
        p = p or R*.28; d = np.hypot(x - cx, z - cz)/R; h += np.where(d < 1, p*(d**2.4 - 1), 0) + p*.42*np.exp(-((d - 1)/.22)**2)*(.7 + .6*ruido(x, z, 24))
    cx, cz, R = CID; d = np.hypot(x - cx, z - cz)/R; k = np.clip((1.12 - d)/.16, 0, 1); k = k*k*(3 - 2*k); h = h*(1 - k) + -92*k + 11*np.exp(-((d - 1.16)/.13)**2)*(.55 + .9*ruido(x, z, 40))
    return h
m = Modulo("Lua_Terreno"); N = 230; xs = np.linspace(-1, 1, N); xs = np.sign(xs)*np.abs(xs)**1.25*760; zs = -60 + np.linspace(0, 1, N)**1.35*980
X, Z = np.meshgrid(xs, zs, indexing="ij"); H = altura(X, Z)
m.v = [Vector((X[i, j], H[i, j], Z[i, j])) for i in range(N) for j in range(N)]
for i in range(N-1):
    for j in range(N-1): a = i*N + j; m.f.append(([a, a+1, a+N+1, a+N], SO, None))
ob = [m]; m = Modulo("Lua_Colonia"); cx, cz, R = CID; y = -92; ob.append(m)
def domo(x, z, rr, mat=DO, k=.62):
    n = max(16, int(rr/.9)); a = 8
    for i in range(a):
        t0, t1 = i*math.pi/2/a, (i+1)*math.pi/2/a; cilindro(m, rr*math.cos(t0), max(.05, rr*math.cos(t1)), y + 1 + rr*k*math.sin(t0), y + 1 + rr*k*math.sin(t1), mat, n, (x, 0, z))
    cilindro(m, rr*1.1, rr*1.06, y, y + 1.6, PD, n, (x, 0, z)); anel(m, rr*1.1, rr*1.13, y + .5, y + .9, LC, n, em=(x, 0, z))
def luz(x, yy, z, s, mat): m.casco([(x + a*s, yy + b*s, z + c*s) for a in (1, -1) for b in (1, -1) for c in (1, -1)], mat)
domo(cx, cz, 38); gd = [(0, 0, 44)]
for i, (a, d, q) in enumerate([(20, 78, 15), (95, 72, 17), (150, 88, 12), (205, 76, 16), (262, 80, 14), (320, 84, 13), (55, 108, 9), (180, 112, 9), (290, 114, 8)]): t = math.radians(a); u, v = d*math.sin(t), d*math.cos(t); domo(cx + u, cz + v, q); gd.append((u, v, q*1.25))
for e in (50, 96, 128): anel(m, e - .45, e + .45, y, y + .4, LZ, 64, em=(cx, 0, cz))
for k in range(12):
    t = math.radians(30*k); c, s = math.cos(t), math.sin(t); barra(m, (cx + 40*s, y + .3, cz + 40*c), (cx + 134*s, y + .3, cz + 134*c), .28, LZ)
for i in range(3000):
    d = R*.9*math.sqrt(rnd.random()); t = rnd.uniform(0, 6.283); u, v = d*math.sin(t), d*math.cos(t); s = rnd.uniform(.9, 2.7)
    if any(math.hypot(u - a, v - b) < q + s for a, b, q in gd) or min(abs(d - e) for e in (50, 96, 128)) < s + 1 or min(abs((math.degrees(t) - 30*k + 15) % 360 - 15)*math.pi/180*d for k in range(12)) < s: continue
    h = rnd.uniform(1.5, 5) if rnd.random() < .82 else rnd.uniform(8, 21)*(1.15 - d/R); w = rnd.uniform(.9, 2.6); m.bloco((cx + u - s, cx + u + s), (y, y + h), (cz + v - w, cz + v + w), PD, 0, (BAIXO,))
    if h > 8 or rnd.random() < .3: luz(cx + u + rnd.uniform(-s, s), y + h + .25, cz + v - w, .22, LZ if rnd.random() < .8 else LC)
for i in range(420):                                             # estradas e postos fora da cratera
    k = rnd.choice((15, 105, 195, 255, 330)); t = math.radians(k + rnd.gauss(0, 9)); d = R*1.35 + abs(rnd.gauss(0, 120)); u, v = cx + d*math.sin(t), cz + d*math.cos(t)
    if v < 175: continue
    luz(u, float(altura(np.array([u]), np.array([v]))[0]) + .8, v, rnd.uniform(.3, .6), LZ if rnd.random() < .85 else LC)
for k in (15, 105, 195, 255, 330):
    t = math.radians(k); p = None
    for i in range(26):
        d = R*1.3 + i*11; u, v = cx + d*math.sin(t + .1*math.sin(i*.35)), cz + d*math.cos(t + .1*math.sin(i*.35)); q = (u, float(altura(np.array([u]), np.array([v]))[0]) + .7, v)
        if p and v > 190 and i % 3: barra(m, p, q, .32, LZ)
        p = q
m = Modulo("Lua_Penhasco"); ob.append(m)                         # rochas escuras em primeiro plano, à direita
for i in range(34):
    t = i/33; x = 17 + 38*t + rnd.uniform(-3, 3); z = 14 + rnd.uniform(-6, 16); h = -16 + 13*t + rnd.uniform(-3, 4) + (9 if i in (17, 24) else 0); s = rnd.uniform(3, 6.5)
    m.casco([(x + s*math.cos(a)*q, yy, z + s*math.sin(a)*q) for yy, q in ((-60, 1.7), (h - 9, 1.05), (h - 3, .6)) for a in [rnd.uniform(-.3, .3) + k*math.pi/3 for k in range(6)]] + [(x + rnd.uniform(-1.4, 1.4), h, z + rnd.uniform(-1, 1))], RO)
obs = []
for k in ob: o = k.malha(); (setattr(o.data, "name", o.name)); [setattr(p, "use_smooth", o.name == "Lua_Terreno") for p in o.data.polygons]; exportar(o); medir(o); obs.append(o)
ver(obs, AQUI + "/ver/lua.png", (0, 3.5, -13), (3, -6, 30), 60, (1500, 850), (72, 0, -120), 2.2, .05)
bpy.ops.wm.save_as_mainfile(filepath=AQUI + "/Lua.blend", compress=True)
