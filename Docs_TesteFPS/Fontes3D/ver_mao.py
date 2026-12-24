# Arma na mão do mecha, na pose Mecha_Mira_Rifle, usando a posição do Arma_R do prefab. blender -b -P ver_mao.py -- PASTA
import sys, os
F = os.path.dirname(os.path.abspath(__file__)); P0 = sys.argv[sys.argv.index("--")+1]
sys.argv = ["x", "--", P0, "Mecha_Mira_Rifle", "12"]
exec(open(os.path.join(F, "ver_pecas.py"), encoding="utf8").read().split("\nRAR = ")[0])
from mathutils import Quaternion
S = Matrix.Diagonal((-1, 1, 1, 1)); A = os.path.join(L.PROJETO, "Assets", "TesteFPS", "Modelos", "Armas")
M = Matrix.LocRotScale((.028699, .456418, -.08626), Quaternion((-.698009, .698008, .113067, .113067)), (.60606,)*3) @ Matrix.Translation((0, -.105, -.255))
lin = []
for n, r in (("Rifle_Padrao", "Comum"), ("Metralhadora", "Raro"), ("Escopeta", "Raro"), ("Canhao_Precisao", "Raro"), ("Fuzil_NFS", "Lendario")):
    arm = mecha(list(ESPACOS)); [poe(arm, e + "_" + r, False) for e in ESPACOS]; antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(A, n + ".fbx"), colors_type="LINEAR"); o = next(o for o in bpy.data.objects if o not in antes and o.type == "MESH")
    o.data.color_attributes[0].name = "Col"; o.data.materials.clear(); o.data.materials.append(bpy.data.materials["Vista"])
    b = arm.pose.bones["LowerArm_R"]; mov = arm.matrix_world @ b.matrix @ b.bone.matrix_local.inverted(); X = o.matrix_world.copy(); o.parent = None
    o.matrix_world = mov @ C @ OSSO["LowerArm_R"] @ S @ M @ S @ C.inverted() @ X
    bpy.context.view_layer.update(); g = o.matrix_world.translation; h = arm.matrix_world @ arm.pose.bones["Hand_R"].head; print(n, "distancia empunhadura-mao %.3f" % (g - h).length)
    s, c = cena(); al = Vector((0, -.35, 1.15)); lin.append(np.concatenate([foto(s, c, al, d, 2.5, 560, 560) for d in ((.9, -1, .3), (1, .9, .4))], 0))
salvar(np.concatenate(lin, 1), "Armas_na_mao.png")
