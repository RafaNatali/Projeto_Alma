# Biblioteca do pátio S01. Tudo em coordenadas da UNITY (x direita, y cima, z frente), em metros.
# Três materiais: Patio_Concreto, Patio_Metal, Patio_Escuro. UV em escala constante (metros por repetição em UVM).
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Vector, Matrix, Euler
AQUI = os.path.dirname(os.path.abspath(__file__)); FONTES = os.path.dirname(AQUI)
PROJETO = os.path.abspath(os.path.join(FONTES, "..", ".."))
SAIDA = os.environ.get("PATIO_SAIDA") or os.path.join(PROJETO, "Assets", "TesteFPS", "Modelos", "Patio")
ORIG = os.path.join(FONTES, "originais")
C, M, E, PISO, S01 = range(5)
NOMES = ["Patio_Concreto", "Patio_Metal", "Patio_Escuro", "Patio_Piso", "Patio_S01"]
UVM = [10.0, 4.0, 4.0, 32.0, 1.0]
TRAS, BAIXO = (0, 0, -1), (0, -1, 0)
rot = lambda rx=0, ry=0, rz=0: Euler([math.radians(a) for a in (rx, ry, rz)], "XYZ").to_matrix()
pb = lambda p: Vector((-p[0], -p[2], p[1]))            # Unity -> Blender
_cache = {}


def pronta(arq):
    """Lê uma peça pronta: (vértices em eixos da Unity, faces, material de cada face)."""
    if arq in _cache: return _cache[arq]
    antes = set(bpy.data.objects)
    cam = next(os.path.join(ORIG, arq + e) for e in (".glb", ".gltf") if os.path.exists(os.path.join(ORIG, arq + e)))
    bpy.ops.import_scene.gltf(filepath=cam); bpy.context.view_layer.update()
    vs, fs, ms = [], [], []
    for o in [o for o in bpy.data.objects if o not in antes and o.type == "MESH"]:
        b = len(vs); W = o.matrix_world; inv = W.to_3x3().determinant() < 0
        vs += [(-(W @ v.co).x, (W @ v.co).z, -(W @ v.co).y) for v in o.data.vertices]
        for p in o.data.polygons:
            f = [b + i for i in p.vertices]; fs.append(f if inv else f[::-1])
            ms.append(o.data.materials[p.material_index].name.split(".0")[0] if o.data.materials else "")
    for o in [o for o in bpy.data.objects if o not in antes]: bpy.data.objects.remove(o)
    _cache[arq] = (np.array(vs), fs, ms); return _cache[arq]


class Modulo:
    def __init__(self, nome): self.nome, self.v, self.f = nome, [], []       # f = (índices, material, uv própria ou None)

    def _bm(self, bm, mat, sem=()):
        bm.normal_update(); bm.verts.index_update(); b = len(self.v); self.v += [v.co.copy() for v in bm.verts]
        for f in bm.faces:
            if not any(f.normal.dot(Vector(d)) > .97 for d in sem): self.f.append(([b + v.index for v in f.verts], mat, None))
        bm.free()

    def casco(self, pts, mat=C, sem=()):
        """Sólido convexo em volta dos pontos."""
        bm = bmesh.new(); [bm.verts.new(p) for p in pts]
        r = bmesh.ops.convex_hull(bm, input=bm.verts)
        bmesh.ops.delete(bm, geom=list({g for g in r["geom_interior"] + r["geom_unused"] if isinstance(g, bmesh.types.BMVert)}), context="VERTS")
        bmesh.ops.dissolve_limit(bm, angle_limit=.01, verts=bm.verts, edges=bm.edges)
        cen = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
        for f in bm.faces:
            f.normal_update()
            if f.normal.dot(f.calc_center_median() - cen) < 0: f.normal_flip()
        self._bm(bm, mat, sem)

    def bloco(self, x, y, z, mat=C, ch=0, sem=(BAIXO,), chx=True, r=None, em=(0, 0, 0)):
        """Caixa de x[0] a x[1] etc., com as arestas de cima e verticais chanfradas (ch)."""
        c = Vector(((x[0]+x[1])/2, (y[0]+y[1])/2, (z[0]+z[1])/2)); a, b, d = (x[1]-x[0])/2, (y[1]-y[0])/2, (z[1]-z[0])/2
        pts = []
        for sx in (1, -1):
            for sz in (1, -1):
                if ch:
                    for px, pz in (((a, d - ch), (a - ch, d)) if chx else ((a, d - ch), (a, d - ch))): pts += [(sx*px, -b, sz*pz), (sx*px, b - ch, sz*pz)]
                    if not chx: pts += [(sx*a, -b, sz*d), (sx*a, b - ch, sz*d)]
                    pts.append((sx*(a - (ch if chx else 0)), b, sz*(d - ch)))
                else: pts += [(sx*a, -b, sz*d), (sx*a, b, sz*d)]
        R = rot(*r) if r else Matrix.Identity(3)
        self.casco([R @ Vector(p) + c + Vector(em) for p in pts], mat, [R @ Vector(s) for s in sem])

    def perfil(self, x, pts, mat=C, sem=()):
        """Perfil (y, z) esticado em x: beirais e volumes inclinados."""
        self.casco([(k, y, z) for k in x for y, z in pts], mat, sem)

    def quad(self, pts, mat, frente, uv=None):
        """Um quadrilátero que encara 'frente'. Na Unity (mão esquerda) a ordem é horária vista de frente."""
        p = [Vector(q) for q in pts]; b = len(self.v); idx = [b + i for i in range(4)]
        if (p[1] - p[0]).cross(p[2] - p[0]).dot(Vector(frente)) < 0: idx.reverse(); uv = uv[::-1] if uv else None
        self.v += p; self.f.append((idx, mat, uv))

    def painel(self, x, y, z, furos=(), mat=C):
        """Parede plana que encara +Z, com furos (x0, x1, y0, y1, fundo, material do fundo)."""
        xs = sorted({*x, *[k for f in furos for k in f[:2]]}); ys = sorted({*y, *[k for f in furos for k in f[2:4]]})
        for a, b in zip(xs, xs[1:]):
            for c, d in zip(ys, ys[1:]):
                if any(f[0] <= a and b <= f[1] and f[2] <= c and d <= f[3] for f in furos): continue
                self.quad([(a, c, z), (b, c, z), (b, d, z), (a, d, z)], mat, (0, 0, 1))
        for (a, b, c, d, fu, mf) in furos:
            q = z - fu
            self.quad([(a, c, q), (b, c, q), (b, d, q), (a, d, q)], mf, (0, 0, 1))
            self.quad([(a, c, q), (a, d, q), (a, d, z), (a, c, z)], mat, (1, 0, 0))
            self.quad([(b, c, q), (b, d, q), (b, d, z), (b, c, z)], mat, (-1, 0, 0))
            self.quad([(a, d, q), (b, d, q), (b, d, z), (a, d, z)], mat, (0, -1, 0))
            if c > y[0] + .01: self.quad([(a, c, q), (b, c, q), (b, c, z), (a, c, z)], mat, (0, 1, 0))

    def tubo(self, pts, r, n=6, mat=E, pontas=False):
        """Cano ou cabo que segue uma linha de pontos."""
        P = [Vector(p) for p in pts]; aros = []; u = None
        for i, p in enumerate(P):
            d = (P[min(i+1, len(P)-1)] - P[max(i-1, 0)]).normalized()
            if u is None: u = d.cross(Vector((0, 1, 0))) if abs(d.y) < .95 else d.cross(Vector((1, 0, 0)))
            u = (u - d * u.dot(d)).normalized(); w = d.cross(u)            # mesma orientação de um aro para o outro, sem torcer
            b = len(self.v); self.v += [p + (u*math.cos(2*math.pi*k/n) + w*math.sin(2*math.pi*k/n))*r for k in range(n)]; aros.append(b)
        for i in range(len(P) - 1):
            for k in range(n):
                f = [aros[i]+k, aros[i]+(k+1) % n, aros[i+1]+(k+1) % n, aros[i+1]+k]
                nrm = (self.v[f[1]]-self.v[f[0]]).cross(self.v[f[2]]-self.v[f[0]]); m = sum((self.v[j] for j in f), Vector())/4 - (P[i]+P[i+1])/2
                self.f.append((f if nrm.dot(m) > 0 else f[::-1], mat, None))

    def usar(self, arq, c, t, r=(0, 0, 0), mat=M, mapa=None, antes=(0, 0, 0), dec=1.0, sem=(), fora=()):
        """Coloca uma peça pronta com centro c e tamanho t (número = maior lado; None = mantém a proporção de outro eixo)."""
        vs, fs, ms = pronta(arq); vs = vs @ np.array(rot(*antes)).T; lo, hi = vs.min(0), vs.max(0); d = np.maximum(hi - lo, 1e-6)
        if isinstance(t, (int, float)): k = np.array([t / d.max()] * 3)
        else:
            k = np.array([a / b if a else 0 for a, b in zip(t, d)]); k[k == 0] = k[k > 0].min()
        vs = (vs - (lo + hi) / 2) * k; fs = [f for f, m in zip(fs, ms) if m not in fora]; ms = [m for m in ms if m not in fora]
        if dec < 1: vs, fs, ms = reduzir(vs, fs, ms, dec)
        vs = [Vector(v) for v in vs @ np.array(rot(*r)).T + np.array(c)]; b = len(self.v); self.v += vs
        for f, m in zip(fs, ms):
            n = sum((vs[f[i]].cross(vs[f[(i+1) % len(f)]]) for i in range(len(f))), Vector())
            if n.length < 1e-9 or any(n.normalized().dot(Vector(s)) > .97 for s in sem): continue
            self.f.append(([b + i for i in f], (mapa or {}).get(m, mat), None))

    @property
    def tris(self): return sum(len(f[0]) - 2 for f in self.f)

    def malha(self):
        """Cria o objeto: UV por projeção em escala constante, arestas duras só onde o ângulo pede."""
        me = bpy.data.meshes.new(self.nome); me.from_pydata([pb(v) for v in self.v], [], [f[0][::-1] for f in self.f])
        usados = sorted({f[1] for f in self.f})
        for k in usados: me.materials.append(bpy.data.materials.get(NOMES[k]) or bpy.data.materials.new(NOMES[k]))
        uv = me.uv_layers.new(name="UVMap")
        for poly, (idx, mat, propria) in zip(me.polygons, self.f):
            poly.material_index = usados.index(mat); poly.use_smooth = True
            vs = [Vector(self.v[i]) for i in idx]; n = sum((vs[i].cross(vs[(i+1) % len(vs)]) for i in range(len(vs))), Vector())
            n = n.normalized() if n.length > 1e-9 else Vector((0, 1, 0))
            if abs(n.y) > .85: dr, ci = Vector((1, 0, 0)), Vector((0, 0, 1))
            else:
                dr = Vector((-n.z, 0, n.x)).normalized(); ci = Vector((0, 1, 0)) - n * n.y; ci.normalize()
            q = dict(zip(idx, propria)) if propria else {i: (v.dot(dr) / UVM[mat], v.dot(ci) / UVM[mat]) for i, v in zip(idx, vs)}
            for li in poly.loop_indices: uv.data[li].uv = q[me.loops[li].vertex_index]
        bm = bmesh.new(); bm.from_mesh(me)
        soltos = [f for f in bm.faces if f.calc_area() < 1e-7]; bmesh.ops.delete(bm, geom=soltos, context="FACES")
        for m in range(len(usados)):                    # junta vértices repetidos das peças prontas (só metal e escuro)
            if usados[m] in (M, E): bmesh.ops.remove_doubles(bm, verts=list({v for f in bm.faces if f.material_index == m for v in f.verts}), dist=.002)
        bm.normal_update()
        for e in bm.edges:
            lim = math.radians(50 if all(usados[f.material_index] in (M, E) for f in e.link_faces) else 25)
            e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(4) < lim
        bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(self.nome, me); bpy.context.collection.objects.link(ob); return ob


def reduzir(vs, fs, ms, razao):
    nomes = sorted(set(ms)); me = bpy.data.meshes.new("t"); me.from_pydata([tuple(v) for v in vs], [], fs)
    for n in nomes: me.materials.append(None)
    for p, m in zip(me.polygons, ms): p.material_index = nomes.index(m)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.001); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new("t", me); bpy.context.collection.objects.link(ob); md = ob.modifiers.new("d", "DECIMATE"); md.ratio = razao
    bpy.context.view_layer.update(); r = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    out = np.array([v.co for v in r.vertices]), [list(p.vertices) for p in r.polygons], [nomes[min(p.material_index, len(nomes)-1)] for p in r.polygons]
    bpy.data.objects.remove(ob); return out


def exportar(ob):
    """FBX com Y para cima gravado na malha (mesma técnica da alma_lib: o exportador não gira nada)."""
    import io_scene_fbx
    os.makedirs(SAIDA, exist_ok=True); arq = os.path.join(SAIDA, ob.name + ".fbx"); m = ob.data; copia = m.copy()
    copia.transform(Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0))).to_4x4()); ob.data = copia
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects: o.select_set(o == ob)
    orig = io_scene_fbx.axis_conversion; io_scene_fbx.axis_conversion = lambda **k: Matrix.Identity(3)
    try:
        bpy.ops.export_scene.fbx(filepath=arq, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
            axis_forward="-Z", axis_up="Y", bake_space_transform=False, mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False,
            bake_anim=False, path_mode="STRIP", use_custom_props=False)
    finally: io_scene_fbx.axis_conversion = orig
    ob.data = m; bpy.data.meshes.remove(copia)
