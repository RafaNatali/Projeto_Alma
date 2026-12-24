# Biblioteca de modelagem low poly do Projeto Alma (horda).
# Tudo é escrito em coordenadas da UNITY: x = direita, y = cima, z = frente (metros).
# A conversão para o Blender (frente em -Y, cima em +Z) acontece só no fim, em construir().
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Euler
from mathutils.bvhtree import BVHTree

AQUI = os.path.dirname(os.path.abspath(__file__))
PROJETO = os.path.abspath(os.path.join(AQUI, "..", ".."))
SAIDA = os.path.join(PROJETO, "Assets", "TesteFPS", "Modelos", "Horda")

# Paleta em sRGB (tirada dos conceitos 05_Enemy_Minion e 06_Enemy_Soldier)
OLIVA    = "#585E51"
OLIVA_CL = "#727867"
OLIVA_ES = "#3B4039"
GRAFITE  = "#24282A"
GRAF_CL  = "#3D4345"
PRETO    = "#101314"
ESCUDO   = "#A9AD9C"
AVISO    = "#B98A34"   # faixa de perigo, fosca, não emite
OLHO     = "#FF3B2F"
TITANIO  = "#D8D6CF"   # paleta do jogador
CHASSI   = "#2B3038"
CIANO    = "#88E5F2"


def srgb(h):
    h = h.lstrip("#")
    return [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]


def linear(c):
    return [v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c]


def V(*a):
    return Vector(a)


def rot(rx=0, ry=0, rz=0):
    return Euler((math.radians(rx), math.radians(ry), math.radians(rz)), "XYZ").to_matrix()


class Peca:
    """Uma malha feita de sólidos fechados. Cada face guarda cor e emissão."""

    def __init__(self, nome, pivo=(0, 0, 0), pai=None):
        self.nome, self.pivo, self.pai = nome, Vector(pivo), pai
        self.v, self.f = [], []      # f = (indices, cor sRGB, emissão)
        self.rnd = random.Random(sum(map(ord, nome)))

    # ---- base -------------------------------------------------------------
    def _junta(self, bm, cor, em, sem=(), tom=True):
        bm.normal_update()
        base = len(self.v)
        bm.verts.index_update()
        self.v += [v.co.copy() for v in bm.verts]
        jit = 1 + self.rnd.uniform(-0.05, 0.05)
        for f in bm.faces:
            n = f.normal
            if any(n.dot(Vector(d)) > 0.95 for d in sem):
                continue             # face escondida: não gasta triângulo
            c = srgb(cor)
            if not em and tom:       # luz pintada: topo claro, barriga escura
                k = (1 + 0.20 * n.y + 0.05 * n.z) * jit
                c = [min(1, x * k) for x in c]
            self.f.append(([base + v.index for v in f.verts], c, em))
        bm.free()

    def casco(self, pts, cor, em=0, sem=(), tom=True):
        """Sólido convexo que envolve os pontos."""
        bm = bmesh.new()
        for p in pts:
            bm.verts.new(p)
        r = bmesh.ops.convex_hull(bm, input=bm.verts)
        lixo = [g for g in r["geom_interior"] + r["geom_unused"] if isinstance(g, bmesh.types.BMVert)]
        bmesh.ops.delete(bm, geom=list(set(lixo)), context="VERTS")
        bmesh.ops.dissolve_limit(bm, angle_limit=0.01, verts=bm.verts, edges=bm.edges)
        cen = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
        for f in bm.faces:
            f.normal_update()
            if f.normal.dot(f.calc_center_median() - cen) < 0:
                f.normal_flip()
        self._junta(bm, cor, em, sem, tom)

    def caixa(self, c, t, cor, ch=0, topo=(1, 1), base=(1, 1), r=(0, 0, 0), em=0, sem=(), eixo="y", ref=None):
        """Caixa com centro c e tamanho t. ch = chanfro nas arestas paralelas ao eixo.
        topo/base = escala das pontas ao longo do eixo (afunila)."""
        R, c = rot(*r), Vector(c)
        o = {"x": (1, 2, 0), "y": (0, 2, 1), "z": (0, 1, 2)}[eixo]
        a, b, h = t[o[0]] / 2, t[o[1]] / 2, t[o[2]] / 2
        k = min(ch, a * .95, b * .95)
        sec = [(a, b)] if k <= 0 else [(a, b - k), (a - k, b)]
        pts = []
        for lado, e in ((h, topo), (-h, base)):
            for (u, w) in sec:
                for su in (1, -1):
                    for sw in (1, -1):
                        p = [0, 0, 0]
                        p[o[0]], p[o[1]], p[o[2]] = u * su * e[0], w * sw * e[1], lado
                        pts.append(R @ Vector(p) + c)
        self.casco(pts, cor, em, [R @ Vector(s) for s in sem])

    def tubo(self, a, b, r0, r1, n, cor, em=0, tampas=True, fase=0.5, sem=()):
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        u = d.cross(V(0, 1, 0))
        if u.length < 1e-3:
            u = V(1, 0, 0)
        u.normalize(); w = d.cross(u)
        an = [2 * math.pi * (i + fase) / n for i in range(n)]
        A = [a + (u * math.cos(t) + w * math.sin(t)) * r0 for t in an]
        B = [b + (u * math.cos(t) + w * math.sin(t)) * r1 for t in an] if r1 > 1e-4 else [b]
        s = list(sem) + ([] if tampas else [d, -d])
        self.casco(A + B, cor, em, s)

    def anel(self, c, eixo, r_fora, r_dentro, h, n, cor, cor_dentro=None, afina=1.0):
        """Duto oco (turbina, boca de cano). afina = raio da base / raio do topo."""
        c, d = Vector(c), Vector(eixo).normalized()
        u = d.cross(V(0, 0, 1)) if abs(d.z) < .9 else d.cross(V(0, 1, 0))
        u.normalize(); w = d.cross(u)
        def aro(r, y):
            return [c + d * y + (u * math.cos(2*math.pi*(i+.5)/n) + w * math.sin(2*math.pi*(i+.5)/n)) * r for i in range(n)]
        aros = [aro(r_fora, h/2), aro(r_fora*afina, -h/2), aro(r_dentro*afina, -h/2), aro(r_dentro, h/2)]
        for k in range(4):
            bm = bmesh.new()
            P = [bm.verts.new(p) for p in aros[k]]; Q = [bm.verts.new(p) for p in aros[(k+1) % 4]]
            for i in range(n):
                f = bm.faces.new((P[i], P[(i+1) % n], Q[(i+1) % n], Q[i]))
                f.normal_update()
                m = f.calc_center_median() - c
                rad = m - d * m.dot(d)
                alvo = (rad, -d, -rad, d)[k]
                if f.normal.dot(alvo) < 0:
                    f.normal_flip()
            self._junta(bm, (cor_dentro or cor) if k == 2 else cor, 0)

    def folha(self, pts, cor, em=0, frente=None):
        """Polígono solto (uma face só). frente = direção que ele deve encarar."""
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new(p) for p in pts]); f.normal_update()
        if frente and f.normal.dot(Vector(frente)) < 0:
            f.normal_flip()
        self._junta(bm, cor, em, tom=False)

    def decalque(self, pts, dire, cor, em=0, folga=0.012):
        """Projeta um polígono sobre o que já foi modelado (faixa, número)."""
        d = Vector(dire).normalized()
        arv = BVHTree.FromPolygons(self.v, [f[0] for f in self.f])
        ps = []
        for p in pts:
            h = arv.ray_cast(Vector(p) - d * 20, d)
            if h[0] is None:
                print("  AVISO decalque fora da malha:", self.nome, p); return
            ps.append(h[0] - d * folga)
        self.folha(ps, cor, em, -d)

    @property
    def tris(self):
        return sum(len(f[0]) - 2 for f in self.f)


# ---- material de visualização: 3 tons, com emissão pelo alfa -----------------
def material():
    m = bpy.data.materials.get("Horda_Vertice")
    if m:
        return m
    m = bpy.data.materials.new("Horda_Vertice"); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    cor = n.new("ShaderNodeVertexColor"); cor.layer_name = "Col"
    dif = n.new("ShaderNodeBsdfDiffuse"); dif.inputs[0].default_value = (1, 1, 1, 1)
    s2r = n.new("ShaderNodeShaderToRGB")
    ram = n.new("ShaderNodeValToRGB"); ram.color_ramp.interpolation = "CONSTANT"
    e = ram.color_ramp.elements
    e[0].position, e[0].color = 0, (.34, .40, .46, 1)
    e[1].position, e[1].color = .28, (.72, .76, .80, 1)
    x = e.new(.75); x.color = (1.3, 1.28, 1.22, 1)
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    e1 = n.new("ShaderNodeEmission"); e2 = n.new("ShaderNodeEmission"); e2.inputs[1].default_value = 1.6
    mix = n.new("ShaderNodeMixShader"); out = n.new("ShaderNodeOutputMaterial")
    l.new(dif.outputs[0], s2r.inputs[0]); l.new(s2r.outputs[0], ram.inputs[0])
    l.new(ram.outputs[0], mul.inputs[6]); l.new(cor.outputs[0], mul.inputs[7])
    l.new(mul.outputs[2], e1.inputs[0]); l.new(cor.outputs[0], e2.inputs[0])
    l.new(cor.outputs[1], mix.inputs[0]); l.new(e1.outputs[0], mix.inputs[1]); l.new(e2.outputs[0], mix.inputs[2])
    l.new(mix.outputs[0], out.inputs[0])
    return m


def limpar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def pb(p):                       # Unity -> Blender
    return Vector((-p[0], -p[2], p[1]))


def construir(pecas, raiz=None):
    """Cria os objetos. Com raiz, monta a hierarquia embaixo de um vazio na origem."""
    objs = {}
    R = None
    if raiz:
        R = bpy.data.objects.new(raiz, None); bpy.context.collection.objects.link(R)
    for p in pecas:
        me = bpy.data.meshes.new(p.nome)
        me.from_pydata([pb(v - p.pivo) for v in p.v], [], [list(reversed(f[0])) for f in p.f])
        me.materials.append(material())
        at = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        for poly, f in zip(me.polygons, p.f):
            poly.use_smooth = False
            for li in poly.loop_indices:
                at.data[li].color = (*linear(f[1]), f[2])
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(p.nome, me); bpy.context.collection.objects.link(ob)
        objs[p.nome] = ob
        pai = objs.get(p.pai) if p.pai else R
        pp = next((q.pivo for q in pecas if q.nome == p.pai), Vector((0, 0, 0)))
        if pai:
            ob.parent = pai
        ob.location = pb(p.pivo - pp)
    bpy.context.view_layer.update()
    return R, objs


def exportar(nome):
    """Salva o .blend e exporta o FBX já com os eixos da Unity gravados na malha.
    O 'Apply Transform' do Blender quebra hierarquias, então a troca de eixo é feita aqui:
    malhas e posições vão para o eixo do FBX (Y para cima) e o exportador não gira nada."""
    import io_scene_fbx
    os.makedirs(SAIDA, exist_ok=True)
    arq = os.path.join(SAIDA, nome + ".fbx")
    bpy.context.preferences.filepaths.save_version = 0      # sem cópias .blend1
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AQUI, nome + ".blend"), compress=True)
    G = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0)))          # Blender (x, y, z) -> FBX (x, z, -y)
    for ob in bpy.context.scene.objects:
        if ob.type == "MESH": ob.data.transform(G.to_4x4())
        ob.location = G @ ob.location
    bpy.context.view_layer.update()
    original = io_scene_fbx.axis_conversion
    io_scene_fbx.axis_conversion = lambda **k: Matrix.Identity(3)
    try:
        bpy.ops.export_scene.fbx(
            filepath=arq, use_selection=False, object_types={"MESH", "EMPTY"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
            axis_forward="-Z", axis_up="Y", bake_space_transform=False,
            mesh_smooth_type="FACE", colors_type="LINEAR", use_mesh_modifiers=False,
            add_leaf_bones=False, bake_anim=False, path_mode="STRIP", use_custom_props=False)
    finally:
        io_scene_fbx.axis_conversion = original
    return arq


# ---- montagem com peças de modelos prontos ------------------------------------
import pecas_prontas as PP
import numpy as np

ROSS, TANQUE, RICHIE, ROBERT, TORRE = "mNvWmEA4O4", "Dc4k4CooN3", "BwaLw2Olre", "sbhbhw3Sre", "hThPXDCbwl"
HELICE, TUBO_K = "Kenney_boat-fan", "Kenney_shape-hollow-cylinder"
ESCUDO_P, GEMA, CAIXA_P = "BnPGALOLoK", "PJnKvWluqs", "1dh0EFL5gl"


def _reduzir(vs, fs, ms, razao):
    """Menos triângulos (Decimate, colapso), mantendo o material de cada face."""
    nomes = sorted(set(ms))
    me = bpy.data.meshes.new("t"); me.from_pydata(vs, [], fs)
    for n in nomes: me.materials.append(None)
    for p, m in zip(me.polygons, ms): p.material_index = nomes.index(m)
    ob = bpy.data.objects.new("t", me); bpy.context.collection.objects.link(ob)
    md = ob.modifiers.new("d", "DECIMATE"); md.ratio = razao; md.use_symmetry = False
    bpy.context.view_layer.update()
    r = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    out = [v.co.copy() for v in r.vertices], [list(p.vertices) for p in r.polygons], [nomes[min(p.material_index, len(nomes)-1)] for p in r.polygons]
    bpy.data.objects.remove(ob); return out


def usar(p, arq, n, c, t=None, r=(0, 0, 0), cor=OLIVA, mapa=None, esp=False, dec=1.0, al=None, em=0, sem=(), antes=(0, 0, 0), molda=None):
    """Coloca a peça n do arquivo em p.
    c = centro; t = tamanho (número = maior lado, ou (x,y,z)); r = giro em graus DEPOIS da escala;
    antes = giro antes da escala; al = eixo que recebe o lado mais comprido; esp = espelha em X;
    dec = fração de triângulos; mapa = {material do original: (cor, emissão)}."""
    s = PP.carregar(arq)[n] if isinstance(n, int) else n
    vs = np.array([list(v) for v in s.v]); fs, ms = [list(f) for f in s.f], list(s.m)
    vs = vs - (vs.max(0) + vs.min(0)) / 2
    if al:                                   # endireita peça que veio torta (modelo em pose)
        w, e = np.linalg.eigh(np.cov(vs.T)); e = e[:, ::-1]
        o = {"x": (0, 1, 2), "y": (1, 0, 2), "z": (2, 0, 1)}[al]
        M = np.zeros((3, 3))
        for k in range(3): M[o[k]] = e[:, k] * (1 if e[o[k], k] >= 0 else -1)
        if np.linalg.det(M) < 0: M[o[2]] *= -1
        vs = vs @ M.T
    if any(antes): vs = vs @ np.array(rot(*antes)).T
    vs = vs - (vs.max(0) + vs.min(0)) / 2
    d = vs.max(0) - vs.min(0)
    if t is not None:
        k = np.array([t / d.max()] * 3) if isinstance(t, (int, float)) else np.array([(a / b if a else 1) for a, b in zip(t, np.maximum(d, 1e-6))])
        vs = vs * k
    if molda: vs = np.array([molda(*v) for v in vs])      # ajuste fino de forma, na escala final e antes do giro
    vs = vs @ np.array(rot(*r)).T + np.array(c)
    if esp: vs[:, 0] *= -1; fs = [f[::-1] for f in fs]
    vs = [Vector(v) for v in vs]
    if dec < 1: vs, fs, ms = _reduzir(vs, fs, ms, dec)
    base = len(p.v); p.v += vs; jit = 1 + p.rnd.uniform(-.05, .05)
    for f, m in zip(fs, ms):
        nrm = Vector()
        for i in range(len(f)): nrm += vs[f[i]].cross(vs[f[(i+1) % len(f)]])
        if nrm.length < 1e-9: continue
        nrm.normalize()
        if any(nrm.dot(Vector(q)) > .95 for q in sem): continue
        cc, ee = (mapa or {}).get(m, (cor, em)); cc = srgb(cc)
        if not ee:
            k = (1 + .20 * nrm.y + .05 * nrm.z) * jit; cc = [min(1, x * k) for x in cc]
        p.f.append(([base + i for i in f], cc, ee))


def dois(p, arq, n, c, r=(0, 0, 0), **k):
    """A mesma peça nos dois lados, espelhada em X."""
    for e in (False, True): usar(p, arq, n, c, r=r, esp=e, **k)


def fenda(p, c, t, r=(0, 0, 0)):
    """Olho em fenda: peça arredondada da torre (hThP 5) deitada, com moldura escura."""
    q = rot(*r) @ V(0, 0, 1)
    usar(p, TORRE, 5, c, (t[0]*1.22, t[1]*1.7, .10), r, PRETO, antes=(0, 0, 90))
    usar(p, TORRE, 5, V(*c) + q * .05, (t[0], t[1], .06), r, OLHO, em=1, antes=(0, 0, 90))


OLHO_R = {"Material.003": (OLHO, 1), "Material.001": (PRETO, 0)}


def grupo(p, arq, itens, esc, d=(0, 0, 0), **k):
    """Várias peças do mesmo arquivo nas posições originais. itens = {numero: cor ou (cor, emissão)}."""
    il = PP.carregar(arq)
    for n, q in itens.items():
        cor, em = q if isinstance(q, tuple) else (q, 0)
        s = il[n]; usar(p, arq, n, tuple(s.c[i]*esc + d[i] for i in range(3)), tuple(s.t[i]*esc for i in range(3)), cor=cor, em=em, **k)


def turbina(p, c, diam, alt, r=(0, 0, 0), esp=False):
    """Turbina carenada: cilindro oco da Kenney com a boca alargada + hélice da Kenney."""
    f = lambda x, y, z: (x*k(x, z), y, z*k(x, z))
    k = lambda x, z: 1.55 if math.hypot(x, z) < diam*.34 else 1
    usar(p, TUBO_K, 0, c, (diam, alt, diam), r, OLIVA, esp=esp, molda=f)
    usar(p, HELICE, 1, c, (diam*.80, alt*.35, diam*.80), r, GRAF_CL, esp=esp, antes=(90, 0, 0), dec=.5)
    usar(p, TANQUE, 17, tuple(Vector(c) - rot(*r) @ V(0, alt*.22, 0)), (diam*.84, .04, diam*.84), r, PRETO, esp=esp, dec=.6)
