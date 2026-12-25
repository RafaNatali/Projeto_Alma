# Inimigos que só existem na órbita: cinco comuns, dois minibosses e dois chefes. Metros, centro na origem, frente em +Z.
# São máquinas de manutenção e desmonte das colônias. Sem cel shading, sem contorno e sem faixas de luz: só o olho acende.
# blender -b -P inimigos_espaco.py -- [ver pasta] [nomes]
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from inimigos import *

P1, P2, P3 = "#6E7468", "#4A4F47", "#8E9384"                 # verde acinzentado das máquinas de órbita


def b(p, pts, cor, ch=.025, **k): placa(p, S(pts), cor, ch, **k)
def garra(p, o, d, comp, larg, esp, n=(0, 1, 0), cor=FE):
    """Dedo de garra em duas partes, dobrado para dentro."""
    o, d = V(*o), V(*d).normalized(); dentro = V(-o.x, -o.y, 0).normalized() if V(o.x, o.y, 0).length > .01 else V(0, 1, 0); m = o + d*comp*.55 - dentro*comp*.18
    placa(p, lamina(o, m, larg, esp, n, .8), cor, .01); placa(p, lamina(m, m + d*comp*.50 + dentro*comp*.30, larg*.8, esp, n, .1), FC, .008)


def remora():
    p = Peca("Remora"); b(p, [(.20, .16, .55), (.34, .05, .10), (.34, -.12, .05), (.18, -.24, .40), (.22, .30, -.10), (.16, .22, -.70), (.16, -.10, -.72), (.10, .02, .78)], P1, painel=.05); b(p, [(.10, .32, .12), (.08, .40, -.20), (.08, .30, -.62), (.14, .24, -.10)], P3); olho(p, (0, .06, .78), .11, prof=.16)
    for s in (1, -1):
        garra(p, (s*.24, -.04, .44), (s*.10, 0, 1), .75, .14, .07); garra(p, (s*.14, -.24, .30), (s*.10, -.15, 1), .62, .11, .06)
        placa(p, lamina((s*.30, .06, -.20), (s*.92, .26, -.74), .34, .05, (0, 1, .2), .4), P2, .012); cil(p, (s*.20, .04, -.70), (s*.22, .04, -.98), .11, .15, 8, FE); cil(p, (s*.215, .04, -.95), (s*.22, .04, -.99), .09, .09, 8, BOB, 1)
    return [p]


def zenite():
    """Disco com três braços de propulsão: feito para ficar parado em cima ou embaixo do alvo."""
    p = Peca("Zenite"); zil(p, (0, 0), -.42, -.10, .42, .86, 12, P2); zil(p, (0, 0), -.10, .14, .86, .82, 12, P1); zil(p, (0, 0), .14, .40, .82, .40, 12, P3); zil(p, (0, 0), .38, .52, .30, .26, 10, F)
    for k in range(3):
        a = math.radians(90 + 120*k); c, h = math.cos(a), math.sin(a); u = V(c, h, 0); t = V(-h, c, 0); z = V(0, 0, 1)
        placa(p, [u*r + t*w*s + z*q for r, w, q in ((.70, .16, .10), (.70, .16, -.16), (1.42, .10, .02), (1.42, .10, -.18)) for s in (1, -1)], P2, .02, painel=.04); fan(p, tuple(u*1.62 + z*-.08), (0, 0, 1), .34, .30); a2 = a + math.pi/3; olho(p, (math.cos(a2)*.46, math.sin(a2)*.46, .32), .085, (math.cos(a2)*.4, math.sin(a2)*.4, 1))
        q = V(math.cos(a2), math.sin(a2), 0); cil(p, q*.70 + z*.02, q*.70 + z*.62, .075, .06, 8, FE); cil(p, q*.70 + z*.58, q*.70 + z*.70, .085, .085, 8, F); cil(p, q*.70 + z*.695, q*.70 + z*.706, .045, .045, 8, PRETO)
    zil(p, (0, 0), .50, 1.02, .10, .08, 8, FE); zil(p, (0, 0), .98, 1.12, .12, .12, 8, F); zil(p, (0, 0), 1.115, 1.126, .06, .06, 8, PRETO); return [p]


def esporao():
    p = Peca("Esporao"); b(p, [(.34, .24, .30), (.46, 0, .20), (.34, -.24, .30), (.40, .26, -.70), (.52, 0, -.74), (.40, -.26, -.70), (.22, .12, -1.22), (.22, -.12, -1.22)], P1, painel=.06)
    for k in range(4): z = .28 + k*.42; r = .40 - k*.085; zil(p, (0, 0), z, z + .44, r, r - .10, 8, FC if k % 2 else P3)                        # broca em degraus
    zil(p, (0, 0), 1.94, 2.45, .09, .005, 8, ESC)
    for k in range(6): a = k*math.pi/3; cil(p, (math.cos(a)*.38, math.sin(a)*.38, .30), (math.cos(a+.9)*.12, math.sin(a+.9)*.12, 1.90), .045, .02, 5, F)
    for s in (1, -1):
        olho(p, (s*.34, .20, .26), .075, (s*.5, .3, 1)); placa(p, lamina((s*.42, 0, -.30), (s*1.18, .0, -1.10), .56, .07, (0, 1, 0), .35), P2, .014); cil(p, (s*.40, .0, -.80), (s*.44, .0, -1.50), .19, .25, 10, FE); cil(p, (s*.435, .0, -1.46), (s*.44, .0, -1.52), .17, .17, 10, BOB, 1)
        placa(p, lamina((0, s*.22, -.40), (0, s*.82, -1.05), .46, .06, (1, 0, 0), .35), P2, .014)
    faixa(p, -.30, .30, -.10, .10, 5, (0, -1, 0), lambda x, y: (x, 0, -.35 + y)); return [p]


def ourico():
    p = Peca("Ourico"); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=.82); p._junta(bm, P2, 0)
    for k, (x, y, z) in enumerate([(0, 1, 0), (0, -1, 0), (1, 0, 0), (-1, 0, 0), (0, 0, -1)] + [(sx, sy, sz) for sx in (1, -1) for sy in (1, -1) for sz in (1, -1)]):
        d = V(x, y, z).normalized(); cil(p, d*.72, d*.94, .24, .17, 8, P1); cil(p, d*.92, d*1.42, .095, .012, 6, ESC); 
    for k in range(3): p.anel((0, 0, 0), [(1, 0, 0), (0, 1, 0), (0, 0, 1)][k], .87, .78, .12, 20, F)
    olho(p, (0, 0, .80), .22, prof=.10); return [p]


def faroleiro():
    p = Peca("Faroleiro"); b(p, [(.30, .30, .30), (.38, .05, .34), (.28, -.28, .20), (.34, .30, -.80), (.40, 0, -.90), (.26, -.26, -.80), (.18, .14, -1.20)], P1, painel=.06); b(p, [(.16, .34, .20), (.12, .56, -.10), (.12, .52, -.62), (.20, .30, -.70)], P3, .02)
    zil(p, (0, 0), .20, .56, .24, .20, 10, F); zil(p, (0, 0), .52, 2.30, .085, .070, 8, FE)
    for z in (.95, 1.40, 1.85): zil(p, (0, 0), z, z + .10, .15, .15, 8, P2)
    zil(p, (0, 0), 2.22, 2.44, .13, .13, 8, F); zil(p, (0, 0), 2.435, 2.446, .07, .07, 8, PRETO); zil(p, (0, .56), -.30, .30, .13, .17, 10, FE); olho(p, (0, .56, .32), .15, prof=.08)                          # luneta grande
    for s in (1, -1):
        cil(p, (s*.34, 0, -.40), (s*.74, .08, -.52), .06, .05, 6, FE)
        for k in range(3): placa(p, bloco((s*(.98 + k*.46), .10 + k*.05, -.54), (.42, .035, .74), r=(0, 0, s*6)), "#2C3A52", .012, painel=.05)                  # painéis solares
        cil(p, (s*.22, -.10, -.90), (s*.26, -.12, -1.34), .12, .16, 8, FE); cil(p, (s*.258, -.12, -1.31), (s*.26, -.12, -1.355), .10, .10, 8, BOB, 1)
    return [p]


def guindaste():
    """Rebocador de estação com duas garras enormes."""
    p = Peca("Guindaste"); B = lambda pts, cor, **k: b(p, pts, cor, .07, **k)
    B([(1.7, 1.0, 1.4), (2.0, .2, 1.6), (1.8, -1.2, 1.2), (1.9, 1.2, -1.6), (2.1, 0, -2.0), (1.7, -1.3, -1.6), (1.2, .7, -2.6), (1.2, -.7, -2.6)], P1, painel=.18); B([(.9, .3, 2.2), (.9, 1.0, 1.7), (.7, 1.7, .8), (.9, 1.7, -.6), (1.0, .2, 1.4), (1.0, 1.0, -1.0)], P3, painel=.12)
    B([(.70, .52, 2.16), (.70, .95, 1.84), (.2, .52, 2.22), (.2, .95, 1.88), (.5, .7, 1.5)], PRETO); olho(p, (.36, .74, 2.08), .15, (0, .4, 1)); olho(p, (-.36, .74, 2.08), .15, (0, .4, 1)); cx(p, (0, -1.35, .2), (1.6, .5, 2.6), F, .06)
    for s in (1, -1):
        cil(p, (s*1.8, 0, .2), (s*2.7, 0, .2), .55, .55, 12, FE); placa(p, bloco((s*3.0, .0, .3), (.9, 1.2, 1.3)), P2, .09, painel=.12); placa(p, lamina((s*3.0, 0, .7), (s*3.4, -.2, 2.9), .85, .70, (0, 1, 0), .8), P1, .06, painel=.10); cil(p, (s*3.4, -.75, 2.9), (s*3.4, .40, 2.9), .42, .42, 10, FE)
        for k in range(3):                                      # garra de três dedos
            a = 2.094*k + .5; o = V(s*3.42 + math.cos(a)*.42, -.2 + math.sin(a)*.42, 3.15); d = V(math.cos(a)*.75, math.sin(a)*.75, 1).normalized(); n = V(-math.sin(a), math.cos(a), 0); m = o + d*1.0; placa(p, lamina(o, m, .42, .24, n, .8), P3, .03); placa(p, lamina(m, m + V(-math.cos(a)*.55, -math.sin(a)*.55, 1.0), .36, .22, n, .1), FC, .03)
        cil(p, (s*1.2, .2, -2.4), (s*1.3, .2, -3.4), .50, .66, 12, FE); cil(p, (s*1.29, .2, -3.3), (s*1.3, .2, -3.44), .48, .48, 12, BOB, 1); faixa(p, -.5, .5, -.18, .18, 4, (-s, 0, 0), lambda x, y: (0, y, x + .3))
        cil(p, (s*.6, 1.6, -.4), (s*.9, 3.0, -1.4), .06, .03, 5, F)
    return [p]


def colmeia():
    """Doca de drones: bloco de alvéolos que solta a cria."""
    p = Peca("Colmeia"); hexa = lambda r, z: [(math.cos(math.pi/3*k)*r, math.sin(math.pi/3*k)*r, z) for k in range(6)]
    placa(p, hexa(2.7, 1.1) + hexa(3.0, .5) + hexa(3.0, -1.0) + hexa(2.0, -2.2), P1, .07, painel=.20)
    for q in range(-2, 3):
        for r in range(-2, 3):
            if abs(q + r) > 2 or (q, r) == (0, 0): continue
            x, y = .88*1.5*q*.62, .88*math.sqrt(3)*(r + q/2)*.62; cil(p, (x, y, .9), (x, y, 1.62), .50, .46, 6, P2 if (q + r) % 2 else P3); cil(p, (x, y, 1.60), (x, y, 1.64), .33, .33, 6, PRETO)
    zil(p, (0, 0), .9, 1.95, .52, .46, 8, F); olho(p, (0, 0, 1.96), .36, prof=.2)
    for k in range(6):
        a = math.pi/3*k + math.pi/6; u = V(math.cos(a), math.sin(a), 0); z = V(0, 0, 1); cil(p, u*2.5 - z*.3, u*3.3 - z*.5, .26, .26, 8, FE); placa(p, lamina(u*3.2 - z*.2, u*4.1 - z*1.9, 1.0, .20, V(-math.sin(a), math.cos(a), 0).cross(V(0, 0, 1)), .5), P2, .05, painel=.12)
    for s in (1, -1): cil(p, (s*.8, 0, -2.0), (s*.8, 0, -3.0), .46, .62, 12, FE); cil(p, (s*.8, 0, -2.92), (s*.8, 0, -3.04), .45, .45, 12, BOB, 1)
    return [p]


def ariete():
    """Locomotiva de demolição: proa em cunha e quatro motores."""
    p = Peca("Ariete"); B = lambda pts, cor, **k: b(p, pts, cor, .09, **k)
    B([(1.9, 1.5, 1.8), (2.2, 0, 2.0), (1.9, -1.5, 1.8), (2.0, 1.7, -3.4), (2.4, 0, -3.6), (2.0, -1.7, -3.4), (1.4, 1.0, -4.4), (1.4, -1.0, -4.4)], P1, painel=.24)
    B([(2.8, .5, 1.9), (2.8, -.5, 1.9), (2.1, 2.1, 1.7), (2.1, -2.1, 1.7), (.25, .9, 5.4), (.25, -.9, 5.4), (1.3, 1.6, 3.4), (1.3, -1.6, 3.4)], P3, painel=.20)                    # cunha
    for k in range(4): h = -1.2 + k*.8; B([(.34, h - .16, 5.35), (.34, h + .16, 5.35), (.05, h, 5.95), (.5, h, 4.9)], ESC)
    B([(1.0, 1.6, 1.2), (.8, 2.6, .5), (.8, 2.6, -1.6), (1.1, 1.6, -2.4)], P2, painel=.14); B([(.60, 1.95, 1.06), (.60, 2.25, .84), (.1, 1.95, 1.12), (.1, 2.25, .90), (.4, 2.1, .4)], PRETO)
    for s in (1, -1):
        olho(p, (s*.34, 2.12, 1.0), .16, (0, .5, 1)); placa(p, bloco((s*2.9, 0, -1.2), (1.0, 2.3, 3.0), (.8, .8)), P2, .10, painel=.18); faixa(p, -1.0, 1.0, -.30, .30, 5, (-s, 0, 0), lambda x, y: (0, y, x - 1.2))
        for h in (1, -1): cil(p, (s*2.5, h*1.25, -2.4), (s*2.6, h*1.35, -5.0), .62, .86, 12, FE); cil(p, (s*2.59, h*1.34, -4.86), (s*2.6, h*1.35, -5.06), .64, .64, 12, BOB, 1); cil(p, (s*2.5, h*1.25, -2.0), (s*2.5, h*1.25, -2.4), .40, .66, 12, P3)
        for k in range(3): cil(p, (s*1.8, 1.3 - k*1.3, 1.2), (s*2.5, 1.0 - k*1.0, 2.2), .12, .12, 6, FC)
    return [p]


def zelador():
    """Núcleo de manutenção da colônia: uma esfera blindada com três arcos que giram em volta."""
    p = Peca("Zelador"); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=3, radius=3.0); p._junta(bm, P2, 0)
    for sx in (1, -1):
        for sy in (1, -1):
            for f in (1, -1):                                   # oito placas de casca
                q = [V(sx*x, sy*y, f*z).normalized()*r for x, y, z in ((.22, .22, 1), (1, .22, .22), (.22, 1, .22), (.8, .8, .3), (.8, .3, .8), (.3, .8, .8)) for r in (3.0, 3.5)]; placa(p, q, P1, .07, painel=.22)
    zil(p, (0, 0), 2.7, 3.7, 1.25, 1.05, 14, F); zil(p, (0, 0), 3.6, 3.85, 1.15, 1.0, 14, P3); olho(p, (0, 0, 3.86), .72, prof=.3)
    for k in range(6): a = math.pi/3*k; cil(p, (math.cos(a)*1.02, math.sin(a)*1.02, 3.5), (math.cos(a)*1.02, math.sin(a)*1.02, 4.5), .16, .12, 8, FE); cil(p, (math.cos(a)*1.02, math.sin(a)*1.02, 4.42), (math.cos(a)*1.02, math.sin(a)*1.02, 4.56), .19, .19, 8, F)
    for d in ((0, 0, -1), (.9, 0, -.6), (-.9, 0, -.6), (0, .9, -.6), (0, -.9, -.6)): d = V(*d).normalized(); cil(p, d*3.2, d*4.3, .60, .84, 12, FE); cil(p, d*4.2, d*4.34, .62, .62, 12, BOB, 1)
    g = Peca("Giro", pai="Zelador")                             # peça que gira: três arcos com ferramentas
    for k, (r, ex, ab) in enumerate(((5.0, (0, 1, 0), 300), (5.9, (1, .25, 0), 240), (6.8, (.3, .4, 1), 280))):
        e = V(*ex).normalized(); u = e.cross(V(0, 0, 1) if abs(e.z) < .8 else V(1, 0, 0)).normalized(); w = e.cross(u); n = 22; h = lambda a, rr, y: u*math.cos(a)*rr + w*math.sin(a)*rr + e*y
        for i in range(n): a0, a1 = [math.radians(ab*(i + j)/n + k*70) for j in (.02, .98)]; placa(g, [h(a, rr, y) for a in (a0, a1) for rr in (r - .22, r + .22) for y in (-.34, .34)], P3 if i % 4 == 0 else P1, .04)
        for j in range(3): a = math.radians(ab*(j + .5)/3 + k*70); c = h(a, r + .35, 0); d = (c.normalized()); placa(g, bloco(tuple(c), (.9, .9, .9)), P2, .08); cil(g, c + d*.3, c + d*1.25, .20, .05, 6, ESC)
    return [p, g]


NOVOS = dict(Remora=remora, Zenite=zenite, Esporao=esporao, Ourico=ourico, Faroleiro=faroleiro, Guindaste=guindaste, Colmeia=colmeia, Ariete=ariete, Zelador=zelador)
if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []; so = args[2:] if args and args[0] == "ver" else args; todos = []
    for n, f in NOVOS.items():
        if so and n not in so: continue
        zera(); ps = f(); v = [q for p in ps for q in p.v]; r = max(q.length for q in v); print("%-12s tris %5d raio %.2f" % (n, sum(p.tris for p in ps), r))
        if args and args[0] == "ver":
            from ver_corpo import folha
            folha([ps], "%s/esp_%s.png" % (args[1], n), vistas=((0, .05, 1), (.75, .45, 1), (1, .05, 0)), esc=r*2.05, larg=330, alt=330, meio=0)
        else: construir(ps); exportar(n)
