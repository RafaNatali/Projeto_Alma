# Lote 2: Caixa, Engrama, Alma, Torreta. Paleta do jogador (titânio, chassi, ciano) para não parecer inimigo.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from alma_lib import *


def caixa():
    # caixa de campo deitada (não é um cubo), com trincos claros nos quatro lados
    p = Peca("Caixa"); L, A, P = 1.6, 1.05, 1.10; k = .885
    il = PP.carregar(CAIXA_P)
    for n in range(9):
        s = il[n]; cor = "#A3A69F" if n == 4 else CHASSI
        # cantos mantêm a proporção e vão para os cantos novos
        if n == 4: usar(p, CAIXA_P, 4, (0, A/2, 0), (L*.93, A*.93, P*.93), cor=cor)
        else:
            t = .38; c = [math.copysign(d/2 - t/2, v) for d, v in zip((L, A, P), s.c)]
            usar(p, CAIXA_P, n, (c[0], c[1] + A/2, c[2]), (t, t, t), cor=cor)
    for g, d, l in ((0, P/2, .46), (180, P/2, .46), (90, L/2, .28), (270, L/2, .28)):
        q = rot(0, g, 0)
        usar(p, CAIXA_P, 9, tuple(q @ V(0, .60, d - .03)), (l, .15, .08), (0, g, 0), CIANO, em=1)
        for sx in (1, -1):
            usar(p, CAIXA_P, 10, tuple(q @ V(sx*(l/2 + .06), .58, d - .03)), (.10, .34, .12), (0, g, 0), CHASSI)
    for sx in (1, -1):                                 # alças da tampa, da peça de cinta do original
        usar(p, CAIXA_P, 11, (sx*.30, A*.965, 0), (.13, .09, P*.90), cor=CHASSI)
    usar(p, CAIXA_P, 9, (0, A*.965, 0), (.34, .50, .06), (-90, 0, 0), CIANO, em=1)
    return p


def engrama():
    # a gema pronta vira o núcleo aceso; cada faceta ganha uma placa escura menor, e a luz vaza pelas arestas
    p = Peca("Engrama")
    usar(p, GEMA, 0, (0, 0, 0), (.70, .84, .70), (0, 22.5, 0), "#F2F6F8", em=1)
    nucleo = [([p.v[i].copy() for i in f[0]], f) for f in p.f]
    for vs, f in nucleo:
        c = sum(vs, Vector()) / len(vs); n = Vector()
        for i in range(len(vs)): n += vs[i].cross(vs[(i+1) % len(vs)])
        area = n.length / 2; n.normalize()
        if area < .05: continue                        # só as facetas grandes
        base = [c + (v - c)*.74 for v in vs]
        p.casco([v + n*.002 for v in base] + [c + (v - c)*.90 + n*.035 for v in base], CHASSI if n.y > 0 else GRAFITE, sem=[-n])
    return p


def alma():
    p = Peca("Alma"); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=.5)
    p._junta(bm, "#020204", 0, tom=False)
    return p


def torreta():
    p = Peca("Torreta"); e = 1.08
    ds = (0, -.14, -.01)
    g = {4: CHASSI, 11: CHASSI, 13: TITANIO, 18: TITANIO, 23: TITANIO, 26: TITANIO, 9: CHASSI, 10: CHASSI, 7: TITANIO, 8: TITANIO,
         5: GRAFITE, 6: GRAFITE, 32: (CIANO, 1)}
    grupo(p, TORRE, g, e, ds)
    dois(p, TORRE, 3, (.30, .345, .655), t=(.105, .105, .17), cor=GRAFITE)   # cano mais grosso que o original
    usar(p, TANQUE, 17, (0, .03, 0), (.36, .06, .34), cor=CHASSI)       # base
    usar(p, TANQUE, 17, (0, .08, 0), (.27, .06, .26), cor=TITANIO)
    return p


for f in (caixa, engrama, alma, torreta):
    limpar(); PP._cache.clear(); p = f(); construir([p]); print(p.nome, "tris", p.tris); exportar(p.nome)
