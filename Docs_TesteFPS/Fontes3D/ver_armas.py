# Reimporta as armas, confere e renderiza lado, 3/4, frente e costas. blender -b -P ver_armas.py -- PASTA
import sys, os
F = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, F); args0 = sys.argv[sys.argv.index("--")+1:]
sys.argv = ["x", "--", args0[0]]
exec(open(os.path.join(F, "renderizar.py"), encoding="utf8").read().split("PX_M =")[0])
D = os.path.join(L.PROJETO, "Assets", "TesteFPS", "Modelos", "Armas"); linhas = []
for n in ("Rifle_Padrao", "Metralhadora", "Escopeta", "Canhao_Precisao", "Fuzil_NFS"):
    L.limpar(); print("==", n); cru(os.path.join(D, n + ".fbx")); bpy.ops.import_scene.fbx(filepath=os.path.join(D, n + ".fbx"), colors_type="LINEAR")
    o = next(o for o in bpy.data.objects if o.type == "MESH"); k = bpy.data.objects["Cano"].matrix_world.translation
    for m in list(bpy.data.materials): bpy.data.materials.remove(m)
    o.data.materials.clear(); o.data.materials.append(L.material()); o.data.color_attributes[0].name = "Col"
    P = np.array([(o.matrix_world @ v.co)[:] for v in o.data.vertices]); lo, hi = P.min(0), P.max(0)
    print("  tris", sum(len(p.vertices)-2 for p in o.data.polygons), "tamanho X %.2f Y %.2f Z %.2f" % (hi[0]-lo[0], hi[2]-lo[2], hi[1]-lo[1]), "z de %.2f a %.2f" % (-hi[1], -lo[1]), "Cano (%.2f, %.3f, %.3f)" % (-k.x, k.z, -k.y), "uv", len(o.data.uv_layers))
    s, c = cena(); al = Vector((lo + hi) / 2)
    linhas.append(np.concatenate([foto(s, c, al, (-1, 0, 0), 2.35, 900, 420), foto(s, c, al, (-.8, -1, .45), 1.9, 560, 420), foto(s, c, al, (.55, 1, .5), 1.9, 560, 420)], 1))
salvar(np.concatenate(linhas[::-1], 0), "Armas.png")
