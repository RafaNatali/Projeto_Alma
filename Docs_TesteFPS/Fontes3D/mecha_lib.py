# Ajudas para as peças do mecha: matrizes de repouso dos ossos, placas embutidas e exportação no eixo do osso.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import alma_lib as AL
from alma_lib import *
from io_scene_fbx import parse_fbx

NAVE, GATLING, ESPING, SNIPER, RAIO, SMG, BLASTER = "Jqfed124pQ", "T8ofhRSenf", "RGtBoJNn3N", "VU7QiZYae0", "Nl8qWErOw2", "NHYaHnTNIM", "Kenney_blaster-d"
NEFERIUM, BORDA, CINZA = "#020204", "#F2F5F7", "#4A515C"
MECHA = os.path.join(PROJETO, "Assets", "TesteFPS", "Modelo", "Mecha_OrbitalFrame_Unity.fbx")


def repouso():
    """{osso: matriz de repouso} lida do próprio FBX (eixos do arquivo: Y para cima, metros)."""
    r, _ = parse_fbx.parse(MECHA); d = {}
    ob = next(e for e in r.elems if e.id == b"Objects")
    for e in ob.elems:
        if e.id == b"Deformer" and e.props[2] == b"Cluster":
            m = next(x for x in e.elems if x.id == b"TransformLink").props[0]
            d[e.props[1].split(b"\0")[0].decode()] = Matrix([m[i:i+4] for i in range(0, 16, 4)]).transposed()
    return d


OSSO = repouso()
flip = lambda v: V(-v[0], v[1], v[2])                        # eixos do FBX <-> eixos da Unity


def ponto(osso, p=(0, 0, 0)):
    """Ponto local do osso -> coordenadas do mecha (Unity)."""
    return flip(OSSO[osso] @ flip(p))


def eixo(osso):
    return (ponto(osso, (0, 1, 0)) - ponto(osso)).normalized()


def no_osso(p):
    """Leva a peça das coordenadas do mecha para as do osso (posição e rotação zero embaixo dele)."""
    inv = OSSO[p.nome].inverted()
    p.v = [flip(inv @ flip(v)) for v in p.v]


def euler(x, y, z):
    e = Matrix((x, y, z)).transposed().to_euler("XYZ"); return tuple(math.degrees(a) for a in e)


def placas(p, i0, cor, em=0, esc=.80, h=.004, amin=2e-4, dire=None, i1=None):
    """Põe uma placa menor sobre cada face grande e convexa criada depois de i0: a face original vira a borda."""
    for f in list(p.f[i0:i1]):
        vs = [p.v[i] for i in f[0]]; k = len(vs); c = sum(vs, Vector()) / k; n = Vector()
        for i in range(k): n += (vs[i] - c).cross(vs[(i+1) % k] - c)
        if n.length / 2 < amin: continue
        n.normalize()
        if dire and n.dot(Vector(dire).normalized()) < .25: continue
        if any((vs[(i+1) % k] - vs[i]).cross(vs[(i+2) % k] - vs[(i+1) % k]).dot(n) < -1e-7 for i in range(k)): continue
        a, b = [c + (v - c)*(esc + .06) + n*h*.2 for v in vs], [c + (v - c)*esc + n*h for v in vs]
        base = len(p.v); p.v += a + b; q = srgb(cor)
        if not em: q = [min(1, x*(1 + .15*n.y)) for x in q]
        p.f.append(([base + k + i for i in range(k)], q, em))
        for i in range(k): j = (i+1) % k; p.f.append(([base+i, base+j, base+k+j, base+k+i], q, em))


def luz(p, c, t, r=(0, 0, 0), cor=CIANO, em=1, esp=False, deitada=False):
    """Risco de luz: a cápsula da torre do Quaternius, em moldura escura. t = (largura, altura, espessura)."""
    a = (0, 0, 90) if deitada else (0, 0, 0); q = rot(*r) @ V(0, 0, 1)
    m = min(t[0], t[1])*.45
    usar(p, TORRE, 5, c, (t[0] + m, t[1] + m, t[2]), r, PRETO, antes=a, esp=esp, dec=.6)
    usar(p, TORRE, 5, V(*c) + q*t[2]*.35, (t[0], t[1], t[2]*.6), r, cor, antes=a, em=em, esp=esp, dec=.6)


def salvar_modelo(nome, pecas, pasta, vazios=None):
    AL.SAIDA = os.path.join(PROJETO, "Assets", "TesteFPS", "Modelos", pasta)
    R, _ = construir(pecas, raiz=nome)
    for n, c in (vazios or {}).items():
        o = bpy.data.objects.new(n, None); o.empty_display_size = .05; bpy.context.collection.objects.link(o); o.parent = R; o.location = pb(V(*c))
    print("%-20s tris %5d  %s" % (nome, sum(p.tris for p in pecas), {p.nome: p.tris for p in pecas})); exportar(nome)


def zera():
    limpar(); PP._cache.clear()
