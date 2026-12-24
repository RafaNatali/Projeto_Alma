# Carrega modelos prontos (GLB), solda os vértices e separa as peças soltas.
# Peças são ordenadas de forma fixa, então o número de cada uma não muda entre execuções.
import bpy, bmesh, os
from mathutils import Vector, Matrix

ORIGINAIS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "originais")
_cache = {}


class Solta:
    def __init__(self, verts, faces, mats):
        self.v, self.f, self.m = verts, faces, mats      # coordenadas da UNITY
        self.lo = Vector([min(p[i] for p in verts) for i in range(3)])
        self.hi = Vector([max(p[i] for p in verts) for i in range(3)])
        self.c, self.t = (self.lo + self.hi) / 2, self.hi - self.lo
        self.tris = sum(len(f) - 2 for f in faces)


def carregar(nome, pasta=None, solda=1e-4, plano=0.02, pose=True):
    """Devolve a lista de peças soltas do arquivo nome.glb."""
    k = (nome, solda, plano)
    if k in _cache:
        return _cache[k]
    antes, mats0 = set(bpy.data.objects), set(bpy.data.materials)
    bpy.ops.import_scene.gltf(filepath=os.path.join(pasta or ORIGINAIS, nome + ".glb"))
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        if o.animation_data: o.animation_data_clear()
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new(); nomes = []
    for o in sorted(novos, key=lambda o: o.name):
        if o.type != "MESH" or o.name.startswith("Icosphere"): continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.transform(o.matrix_world)
        base = len(nomes); nomes += [m.name if m else "-" for m in o.data.materials] or ["-"]
        n0 = len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]: f.material_index += base
    tam = max((max(v.co[i] for v in bm.verts) - min(v.co[i] for v in bm.verts)) for i in range(3))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=tam * solda)
    if plano:
        bmesh.ops.dissolve_limit(bm, angle_limit=plano, verts=bm.verts, edges=bm.edges, delimit={"MATERIAL"})
    bm.verts.index_update(); bm.faces.ensure_lookup_table(); bm.normal_update()
    visto, ilhas = set(), []
    for f in bm.faces:
        if f.index in visto: continue
        pilha, fs = [f], []; visto.add(f.index)
        while pilha:
            g = pilha.pop(); fs.append(g)
            for v in g.verts:
                for h in v.link_faces:
                    if h.index not in visto: visto.add(h.index); pilha.append(h)
        mapa, vs = {}, []
        faces = []
        for g in fs:
            idx = []
            for v in g.verts:
                if v.index not in mapa:
                    mapa[v.index] = len(vs); c = v.co; vs.append(Vector((-c.x, c.z, -c.y)))   # Blender -> Unity
                idx.append(mapa[v.index])
            faces.append(list(reversed(idx)))
        ilhas.append(Solta(vs, faces, [nomes[g.material_index] for g in fs]))
    bm.free()
    for o in novos: bpy.data.objects.remove(o)
    for m in [m for m in bpy.data.materials if m not in mats0]: bpy.data.materials.remove(m)   # senão o próximo arquivo ganha nomes com sufixo
    ilhas.sort(key=lambda s: (-s.tris, round(s.c.x, 3), round(s.c.y, 3), round(s.c.z, 3)))
    _cache[k] = ilhas
    return ilhas
