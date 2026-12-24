# Reimporta os FBX, confere medidas e eixos e renderiza a folha de cada modelo.
# blender -b -P renderizar.py -- PASTA_DE_SAIDA Nome1 Nome2 ...
import bpy, sys, os, math
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import alma_lib as L
from io_scene_fbx import parse_fbx

args = sys.argv[sys.argv.index("--") + 1:]
PASTA, NOMES = args[0], args[1:]
os.makedirs(PASTA, exist_ok=True)


def cru(arq):
    """Lê os números gravados no arquivo, sem passar pelo importador (é o que a Unity vê)."""
    r, _ = parse_fbx.parse(arq)
    achar = lambda e, i: next((x for x in e.elems if x.id == i), None)
    gs = achar(achar(r, b"GlobalSettings"), b"Properties70")
    g = {p.props[0]: p.props[4:] for p in gs.elems}
    ruim = []
    for m in achar(r, b"Objects").elems:
        if m.id == b"Model":
            for p in achar(m, b"Properties70").elems:
                if p.props[0] == b"Lcl Rotation" and any(abs(v) > 1e-3 for v in p.props[4:7]): ruim.append((m.props[1][:20], "rot", p.props[4:7]))
                if p.props[0] == b"Lcl Scaling" and any(abs(v - 1) > 1e-4 for v in p.props[4:7]): ruim.append((m.props[1][:20], "esc", p.props[4:7]))
    print("  cru: UnitScaleFactor", g[b"UnitScaleFactor"], "Up", g[b"UpAxis"], "Front", g[b"FrontAxis"], g[b"FrontAxisSign"], "| rot/escala fora do padrao:", ruim or "nenhuma")
    return r


def cena():
    s = bpy.context.scene
    s.render.engine = "BLENDER_EEVEE_NEXT" if bpy.app.version < (5, 0) else "BLENDER_EEVEE"
    s.eevee.taa_render_samples = 16
    s.view_settings.view_transform = "Standard"
    s.render.image_settings.file_format = "PNG"
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (*L.linear(L.srgb("#8C9FA3")), 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 1
    sol = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN")); sol.data.energy = 2.6
    sol.rotation_euler = (math.radians(48), 0, math.radians(-38)); s.collection.objects.link(sol)
    c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(c); s.camera = c
    c.data.clip_end = 500
    return s, c


def foto(s, c, alvo, dire, esc, px, py=None, orto=True):
    c.data.type = "ORTHO"; c.data.ortho_scale = esc
    d = Vector(dire).normalized()
    c.location = alvo + d * 60
    c.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    s.render.resolution_x, s.render.resolution_y = px, py or px
    f = os.path.join(PASTA, "_tmp.png"); s.render.filepath = f
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(f, check_existing=False)
    a = np.array(im.pixels[:], dtype=np.float32).reshape(im.size[1], im.size[0], 4)
    bpy.data.images.remove(im)
    return a


def salvar(a, nome):
    im = bpy.data.images.new("x", a.shape[1], a.shape[0], alpha=True)
    im.pixels = a.ravel(); im.filepath_raw = os.path.join(PASTA, nome); im.file_format = "PNG"; im.save()


PX_M = 1080 / (2 * 50 * math.tan(math.radians(30)))   # pixels por metro a 50 m (1080p, FOV 60)
fila = []
for n in NOMES:
    L.limpar(); arq = os.path.join(L.SAIDA, n + ".fbx")
    print("==", n, os.path.getsize(arq) // 1024, "KB"); cru(arq)
    bpy.ops.import_scene.fbx(filepath=arq, colors_type="LINEAR")
    ms = [o for o in bpy.data.objects if o.type == "MESH"]
    print("  materiais no FBX:", [m.name for m in bpy.data.materials])
    for m in list(bpy.data.materials): bpy.data.materials.remove(m)   # troca pelo material de visualizacao
    bpy.context.view_layer.update()
    ps, tris, olho = [], 0, []
    for o in ms:
        o.data.materials.clear(); o.data.materials.append(L.material())
        at = o.data.color_attributes[0]; at.name = "Col"
        tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
        for v in o.data.vertices: ps.append(o.matrix_world @ v.co)
        if any(p.use_smooth for p in o.data.polygons) and not all(abs((o.data.corner_normals[l].vector - p.normal).length) < 1e-2 for p in o.data.polygons for l in p.loop_indices): print("  AVISO normal nao plana", o.name)
        for p in o.data.polygons:
            if at.data[p.loop_indices[0]].color[3] > .5: olho.append(o.matrix_world @ p.center)
    lo = Vector([min(p[i] for p in ps) for i in range(3)]); hi = Vector([max(p[i] for p in ps) for i in range(3)])
    # Blender -> Unity: x = -X, y = Z, z = -Y
    print(f"  tris {tris} | malhas {len(ms)} | Unity x[{-hi.x:.2f},{-lo.x:.2f}] y[{lo.z:.2f},{hi.z:.2f}] z[{-hi.y:.2f},{-lo.y:.2f}]"
          f" | tamanho {hi.x-lo.x:.2f} x {hi.z-lo.z:.2f} x {hi.y-lo.y:.2f}")
    if olho:
        m = sum(olho, Vector()) / len(olho); print(f"  emissao: {len(olho)} faces, centro Unity ({-m.x:.2f}, {m.z:.2f}, {-m.y:.2f})")
    if len(ms) > 1: print("  partes:", ", ".join(f"{o.name}({-o.matrix_world.translation.x:.2f},{o.matrix_world.translation.z:.2f},{-o.matrix_world.translation.y:.2f})" for o in ms))
    s, c = cena(); al = (lo + hi) / 2; e = max((hi - lo)) * 1.25
    A = foto(s, c, al, (-.75, -1, .42), e, 620); B = foto(s, c, al, (0, -1, .0), e, 620)
    C = foto(s, c, al, (-1, -.0, .0), e, 620); D = foto(s, c, al, (.7, 1, .5), e, 620)
    q = 206
    P1 = foto(s, c, al, (-.75, -1, .25), q / PX_M, q); P2 = foto(s, c, al, (0, -1, .1), q / PX_M, q)
    fila.append(P1[:, 38:168])
    g = np.repeat(np.repeat(np.concatenate([P2[53:153, 53:153], P1[53:153, 53:153]] if max(hi-lo) < 5 else [P2[:, 53:153][3:203], P1[:, 53:153][3:203]], 0)[:200], 3, 0), 3, 1)
    if g.shape[0] < 620: g = np.pad(g, ((0, 620 - g.shape[0]), (0, 0), (0, 0)), constant_values=1)
    salvar(np.concatenate([np.concatenate([D, C, np.ones((620, 300, 4), np.float32)], 1), np.concatenate([A, B, g[:620]], 1)], 0), n + ".png")
if len(fila) > 1:
    f = np.concatenate(fila, 1); salvar(np.repeat(np.repeat(f, 2, 0), 2, 1), "Fila_50m_" + NOMES[0] + ".png")
