# Monta as peças no mecha (Partes.fbx) como a Unity faria: malha com posição e rotação zero embaixo do osso.
# blender -b -P ver_pecas.py -- PASTA [clipe quadro]
import sys, os
F = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, F); ARG = sys.argv[sys.argv.index("--")+1:]
sys.argv = ["x", "--", ARG[0]]
exec(open(os.path.join(F, "renderizar.py"), encoding="utf8").read().split("PX_M =")[0])
from mecha_lib import OSSO
from mathutils import Matrix
D = os.path.join(L.PROJETO, "Assets", "TesteFPS", "Modelos", "Pecas"); CLIPE = ARG[1] if len(ARG) > 1 else None
ESPACOS = {"Sensores": (1.80, .85), "Nucleo": (1.45, 1.05), "Asas": (1.55, 1.35), "Pernas": (.38, .95)}
C = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))      # eixos do FBX -> Blender


def cinza():
    m = bpy.data.materials.new("cinza"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs[0].default_value = (.20, .22, .25, 1); b.inputs[2].default_value = .9; return m


def mecha(tira):
    L.limpar(); bpy.ops.import_scene.fbx(filepath=os.path.join(D, "Mecha_OrbitalFrame_Partes.fbx"), use_anim=bool(CLIPE))
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); m = cinza()
    for o in list(bpy.data.objects):
        if o.type == "MESH":
            if o.name.split("_")[0] in tira: bpy.data.objects.remove(o)
            else: o.data.materials.clear(); o.data.materials.append(m)
    if CLIPE:
        a = next(a for a in bpy.data.actions if a.name.endswith(CLIPE)); arm.animation_data.action = a
        if a.slots: arm.animation_data.action_slot = a.slots[0]
        bpy.context.scene.frame_set(int(ARG[2]))
    else: arm.data.pose_position = "REST"
    bpy.context.view_layer.update(); return arm


def poe(arm, nome, conf=True):
    vista = bpy.data.materials.get("Vista")
    if not vista: vista = L.material(); vista.name = "Vista"          # antes de importar, senão o nome coincide com o do FBX
    antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(D, nome + ".fbx"), colors_type="LINEAR"); tot = 0; ex = []
    for o in [o for o in bpy.data.objects if o not in antes]:
        if o.type != "MESH": continue
        osso = o.name.split(".")[0]; o.data.color_attributes[0].name = "Col"; o.data.materials.clear(); o.data.materials.append(vista)
        assert o.location.length < 1e-6
        pb_ = arm.pose.bones[osso]; mov = arm.matrix_world @ pb_.matrix @ pb_.bone.matrix_local.inverted()    # quanto o osso andou desde o repouso
        M = C @ OSSO[osso] @ C.inverted() @ o.matrix_world.copy()        # o importador gira o objeto para o eixo do Blender
        o.parent = None; o.matrix_world = mov @ M
        t = sum(len(p.vertices)-2 for p in o.data.polygons); tot += t
        ex += [M @ v.co for v in o.data.vertices]
    if conf:
        e = np.array([v[:] for v in ex]); print("  %-18s tris %5d  tamanho %.2f x %.2f x %.2f  ossos %s" % (nome, tot, *(np.ptp(e, 0)[[0, 2, 1]]), ",".join(sorted(o.name.split(".")[0] for o in bpy.data.objects if o not in antes and o.type == "MESH"))))


RAR = ("Comum", "Raro", "Lendario")
if not CLIPE:
    for esp, (y, z) in ESPACOS.items():
        lin = []
        for r in RAR:
            arm = mecha([esp]); poe(arm, esp + "_" + r); cru(os.path.join(D, esp + "_" + r + ".fbx")); s, c = cena(); al = Vector((0, 0, y))
            lin.append(np.concatenate([foto(s, c, al, d, z, 560) for d in ((-.7, -1, .3), (0, -1, 0), (0, 1, .05), (.8, 1, .35), (-1, 0, 0))], 1))
        salvar(np.concatenate(lin[::-1], 0), "Pecas_" + esp + ".png")
q = []
for r in RAR:
    arm = mecha(list(ESPACOS)); [poe(arm, e + "_" + r, False) for e in ESPACOS]; s, c = cena(); al = Vector((0, 0, 1.0))
    q.append(np.concatenate([foto(s, c, al, d, 2.35, 760, 760) for d in ((-.7, -1, .25), (.7, 1, .35))], 0))
salvar(np.concatenate(q, 1), "Mecha_%s.png" % (CLIPE or "Montado"))
