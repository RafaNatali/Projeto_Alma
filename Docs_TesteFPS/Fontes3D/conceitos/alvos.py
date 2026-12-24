# Alvos de treino da prancha C20: leve, médio e pesado. Placas rígidas presas aos ossos do boneco que já existe,
# então todas as animações continuam valendo. Sai um JSON por alvo; a Unity monta a malha com os ossos.
import os, sys, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import *
bpy.ops.wm.read_factory_settings(use_empty=True)
CA = material("Alvo_Casco", (.055, .085, .10), 2); JU = material("Alvo_Junta", (.012, .016, .02), 2); PL = material("Alvo_Placa", (.11, .15, .17), 2); VI = material("Alvo_Visor", (1, .12, .05), 1, 5); VM = material("Alvo_Marca", (.35, .05, .035), 2)
V = Vector
def seg(m, a, b, r0, r1, mat, n=8, ax=1, az=1):
    """Tronco de cone facetado entre dois pontos."""
    a, b = V(a), V(b); d = (b - a).normalized(); f = V((0, 0, 1)) if abs(d.z) < .9 else V((0, 1, 0)); u = d.cross(f).normalized(); w = u.cross(d)
    m.casco([p + u*(r*ax*math.cos(2*math.pi*(i+.5)/n)) + w*(r*az*math.sin(2*math.pi*(i+.5)/n)) for p, r in ((a, r0), (b, r1)) for i in range(n)], mat)
def bl(m, c, t, mat, k=.82, ky=None):
    """Caixa com o topo e a base mais estreitos que o meio."""
    x, y, z = c; a, b, d = [q/2 for q in t]; m.casco([(x + sx*a*q, y + yy, z + sz*d*q) for yy, q in ((-b, k), (-b*.35, 1), (b*.35, 1), (b, ky or k)) for sx in (1, -1) for sz in (1, -1)], mat)
# medidas do esqueleto parado: quadril, coluna, peito, pescoço, cabeça, ombro, cotovelo, mão, coxa, joelho, tornozelo
R = {"Leve": dict(q=.65, c=.89, p=1.11, u=1.25, n=1.40, h=1.53, z=.03, o=(.24, 1.35), e=(.45, 1.32), m=(.685, 1.30), f=(.13, .71), j=(.18, .41, .01), t=(.22, .14, -.09), d=(.25, .01, .08), g=.80, cab=.42),
     "Comum": dict(q=1.03, c=1.30, p=1.54, u=1.79, n=2.02, h=2.25, z=.02, o=(.28, 1.96), e=(.67, 1.93), m=(1.11, 1.90), f=(.17, 1.08), j=(.23, .65, .01), t=(.25, .16, -.12), d=(.29, .01, .07), g=1.12, cab=.47),
     "Pesado": dict(q=1.83, c=2.25, p=2.53, u=2.86, n=3.24, h=3.36, z=.07, o=(.45, 3.05), e=(1.00, 2.99), m=(1.47, 2.94), f=(.25, 1.94), j=(.33, 1.21, .02), t=(.40, .27, -.15), d=(.46, .04, .16), g=1.75, cab=.5)}
for nome, r in R.items():
    m = Modulo("Alvo_" + nome); ossos = []; g, z = r["g"], r["z"]; L_, P_ = nome == "Leve", nome == "Pesado"; ini = [0]
    def osso(o): ossos.append((o, ini[0], len(m.f))); ini[0] = len(m.f)
    lar = {"Leve": .36, "Comum": .58, "Pesado": 1.18}[nome]                                     # largura do peito
    bl(m, (0, r["q"] + .06*g, z), (lar*.72, .24*g, .26*g), CA, .8); m.casco([(x, y, z + w) for x, y, w in ((-.09*g, r["q"] + .12*g, .15*g), (.09*g, r["q"] + .12*g, .15*g), (-.05*g, r["q"] - .13*g, .11*g), (.05*g, r["q"] - .13*g, .11*g), (0, r["q"], -.05*g))], PL); osso("Hips")
    seg(m, (0, r["q"] + .12*g, z), (0, r["p"], z), .13*g*(1.35 if P_ else 1), .15*g*(1.4 if P_ else 1), JU, 8, 1.1, .85)
    for i in range(3): y = r["q"] + (.2 + .1*i)*g*(.9 if not P_ else .62); bl(m, (0, y, z + .06*g), (lar*(.5 + .07*i), .075*g, .2*g), CA, .9)
    osso("Spine")
    a, b = r["p"] - .02*g, r["n"] + .02*g; pro = {"Leve": .24, "Comum": .36, "Pesado": .74}[nome]
    m.casco([(sx*lar*w/2, a + (b - a)*t, z + d*pro) for t, w, d in ((0, .62, .42), (0, .62, -.42), (.55, 1.0, .56), (.6, 1.0, -.55), (1, .72, .28), (1, .78, -.4)) for sx in (1, -1)], CA)
    for s in (1, -1): m.casco([(s*x, a + (b - a)*t, z + d*pro) for x, t, d in ((.03*g, .38, .5), (.03*g, .86, .44), (lar*.42, .86, .36), (lar*.45, .5, .5), (.03*g, .5, .64), (lar*.36, .52, .62), (.03*g, .8, .56), (lar*.34, .8, .5))], PL)
    m.casco([(sx*lar*w, a + (b - a)*t, z - pro*d) for w, t, d in ((.26, .2, .5), (.26, .95, .45), (.2, .3, .82), (.2, .85, .8)) for sx in (1, -1)], PL); bl(m, (lar*.27, a + (b - a)*.72, z + pro*.52), (.05*g, .035*g, .06*g), VM)
    if P_: [seg(m, (s*.3, b - .25, z - .5), (s*.36, b + .22, z - .62), .13, .1, JU, 8) for s in (1, -1)]
    osso("UpperChest")
    seg(m, (0, r["n"] - .04*g, z), (0, r["h"] + .05, z), .08*g, .075*g, JU); osso("Neck")
    k, h = r["cab"], r["h"]; m.casco([(sx*k*w, h + k*y, z + .02 + k*d) for y, w, d in ((.02, .2, .3), (.02, .24, -.24), (.4, .36, .42), (.42, .38, -.4), (.78, .33, .36), (.8, .34, -.38), (1, .17, .12), (1, .18, -.2)) for sx in (1, -1)], CA)
    m.casco([(sx*k*w, h + k*y, z + .02 + k*d) for y, w, d in ((.44, .29, .34), (.44, .2, .45), (.60, .29, .33), (.60, .2, .44)) for sx in (1, -1)], VI if P_ else JU)
    if not P_: m.casco([(sx*k*.07, h + k*y, z + .02 + k*d) for y in (.48, .56) for d in (.36, .475) for sx in (1, -1)], VI)
    if P_: [m.casco([(s*k*w, h + k*y, z + k*d) for w in (.34, .46) for y, d in ((.1, .1), (.6, .15), (.7, -.2), (.1, -.25))], PL) for s in (1, -1)]
    osso("Head")
    for s, lado in ((1, "Right"), (-1, "Left")):
        O, C_, M_ = V((s*r["o"][0], r["o"][1], z)), V((s*r["e"][0], r["e"][1], z)), V((s*r["m"][0], r["m"][1], z)); e = (C_ - O).normalized(); q = {"Leve": .075, "Comum": .125, "Pesado": .22}[nome]
        seg(m, O, C_, q*.72, q*.68, JU); seg(m, O + e*(C_ - O).length*.32, O + e*(C_ - O).length*.9, q, q*.9, CA)
        w = q*(1.45 if L_ else 2.0 if not P_ else 2.15); c = O + V((s*q*.35, q*.32, 0)); m.casco([c + V((s*x*w, y*w, d*w)) for x, y, d in ((-.55, .55, .6), (-.55, .55, -.6), (.35, .72, .55), (.35, .72, -.55), (1, .1, .5), (1, .1, -.5), (.85, -.5, .42), (.85, -.5, -.42), (-.4, -.45, .72), (-.4, -.45, -.72), (.2, -.2, .85), (.2, -.2, -.85))], CA)
        if not L_: m.casco([c + V((s*x*w, y*w, d*w)) for x, y, d in ((-.35, .74, .4), (-.35, .74, -.4), (.35, .86, .4), (.35, .86, -.4), (.95, .28, .36), (.95, .28, -.36), (-.3, .5, .4), (-.3, .5, -.4), (.8, .1, .3), (.8, .1, -.3))], PL)
        osso(lado + "Arm")
        t = M_ - C_; seg(m, C_ - e*q*.5, C_ + e*q*.5, q*.85, q*.85, JU); seg(m, C_ + t*.1, M_ - t*.06, q*.8, q*1.15, CA); m.casco([C_ + t*u + V((0, y*q, d*q)) for u, y, d in ((.12, .9, .5), (.12, .9, -.5), (.9, 1.35, .6), (.9, 1.35, -.6), (.95, .7, .9), (.95, .7, -.9), (.15, .4, .7), (.15, .4, -.7))], PL); osso(lado + "ForeArm")
        bl(m, tuple(M_ + e*q*.75), (q*1.7, q*1.1, q*1.35), JU, .85); osso(lado + "Hand")
        F, J, T, D_ = V((s*r["f"][0], r["f"][1], z)), V((s*r["j"][0], r["j"][1], r["j"][2])), V((s*r["t"][0], r["t"][1], r["t"][2])), V((s*r["d"][0], r["d"][1], r["d"][2])); q = {"Leve": .10, "Comum": .16, "Pesado": .29}[nome]; t = J - F
        seg(m, F, J, q*.7, q*.6, JU); seg(m, F + t*.02, F + t*.85, q*1.0, q*.86, CA); m.casco([F + t*u + V((x*q, 0, d*q)) for u, x, d in ((.1, .6, .95), (.1, -.6, .95), (.8, .5, .95), (.8, -.5, .95), (.05, .8, .3), (.05, -.8, .3), (.85, .7, .3), (.85, -.7, .3))], PL); osso(lado + "UpLeg")
        t = T - J; bl(m, tuple(J + V((0, 0, q*.45))), (q*1.25, q*1.25, q*1.1), PL, .7); seg(m, J, T, q*.62, q*.5, JU); m.casco([J + t*u + V((x*q, 0, d*q)) for u, x, d in ((.12, .7, .75), (.12, -.7, .75), (.12, .7, -.75), (.12, -.7, -.75), (.45, .85, .8), (.45, -.85, .8), (.4, .85, -1.0), (.4, -.85, -1.0), (.95, .75, .9), (.95, -.75, .9), (.95, .6, -.6), (.95, -.6, -.6))], CA); osso(lado + "Leg")
        L2 = q*1.0; y1 = T.y + q*.25; m.casco([V((T.x + s*.02 + x*L2, y, T.z + d*q)) for x, y, d in ((.75, .0, -1.0), (-.75, .0, -1.0), (.6, y1, -.6), (-.6, y1, -.6), (.8, 0, 1.3), (-.8, 0, 1.3), (.6, y1, .7), (-.6, y1, .7))], CA); osso(lado + "Foot")
        m.casco([V((T.x + s*.03 + x*L2, y, T.z + d*q)) for x, y, d in ((.8, 0, 1.25), (-.8, 0, 1.25), (.62, T.y*.8, 1.25), (-.62, T.y*.8, 1.25), (.6, 0, 2.3), (-.6, 0, 2.3), (.5, T.y*.35, 2.2), (-.5, T.y*.35, 2.2))], PL); osso(lado + "Toes")
    # exporta: um vértice por canto de face, para as quinas ficarem retas
    sai = {"ossos": [o for o, _, _ in ossos], "mats": [], "v": [], "n": [], "uv": [], "b": [], "sub": []}; por = {}
    for i, (_, a0, b0) in enumerate(ossos):
        for f, mat, _ in m.f[a0:b0]: por.setdefault(mat, []).append((i, f))
    for mat, fs in por.items():
        sai["mats"].append(NOMES[mat]); tri = []
        for i, f in fs:
            p = [m.v[j] for j in f]; no = (p[1] - p[0]).cross(p[2] - p[0]).normalized(); base_ = len(sai["b"]); ax = max(range(3), key=lambda k: abs(no[k])); U = [k for k in range(3) if k != ax]
            for q_ in p: sai["v"] += [round(c, 4) for c in q_]; sai["n"] += [round(c, 3) for c in no]; sai["uv"] += [round(q_[U[0]]/2, 3), round(q_[U[1]]/2, 3)]; sai["b"].append(i)
            for k in range(1, len(p) - 1): tri += [base_, base_ + k, base_ + k + 1]
        sai["sub"].append(",".join(map(str, tri)))
    json.dump(sai, open(os.path.join(SAIDA, "Alvo_%s.json" % nome), "w")); mods_ = globals().setdefault("mods_", []); mods_.append(m)
b = Modulo("Treino_Base"); cilindro(b, 1.15, 1.05, 0, .07, JU, 20); anel(b, .82, .92, .07, .085, VM, 20); obs = [k.malha() for k in mods_ + [b]]
exportar(obs[-1]); [medir(o) for o in obs]
for i, o in enumerate(obs[:3]): o.location = pb(((i - 1) * -3.2, 0, 0))
CORES.update({"Alvo_Casco": (.12, .17, .2), "Alvo_Placa": (.2, .26, .3)}); ver(obs[:3], AQUI + "/ver/alvos.png", (2.5, 3, 9), (0, 1.7, 0), 50, (1300, 800), (45, 0, 160), 3, 1)
