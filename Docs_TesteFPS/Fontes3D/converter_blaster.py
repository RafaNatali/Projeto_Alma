# Copia a arma atual (Kenney blaster-d) para originais/, trocando a textura por um material por cor.
import bpy, os, numpy as np
A = os.path.dirname(os.path.abspath(__file__)); W = os.path.join(A, "..", "..", "Assets", "TesteFPS", "Kenney", "Weapons")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.abspath(os.path.join(W, "blaster-d.fbx")))
im = bpy.data.images.load(os.path.abspath(os.path.join(W, "Textures", "colormap.png")), check_existing=False)
w, h = im.size; px = np.array(im.pixels[:]).reshape(h, w, 4)
for o in list(bpy.data.objects):
    if o.type != "MESH": continue
    uv = o.data.uv_layers[0].data; o.data.materials.clear(); m = {}
    for p in o.data.polygons:
        u = sum((uv[l].uv for l in p.loop_indices), uv[p.loop_indices[0]].uv * 0) / len(p.loop_indices)
        c = px[int(u.y % 1 * h) % h, int(u.x % 1 * w) % w, :3]; k = "%02X%02X%02X" % tuple(int(v * 255 + .5) for v in c)
        if k not in m:
            mt = bpy.data.materials.get(k) or bpy.data.materials.new(k); mt.diffuse_color = (*c, 1); o.data.materials.append(mt); m[k] = len(m)
        p.material_index = m[k]
    print(o.name, {k: sum(p.material_index == i for p in o.data.polygons) for k, i in m.items()})
bpy.ops.export_scene.gltf(filepath=os.path.join(A, "originais", "Kenney_blaster-d.glb"), export_format="GLB", export_yup=True)
