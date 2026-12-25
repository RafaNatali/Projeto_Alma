# blender -b -P ver_corpo.py -- saida.png [Sensores=nome Nucleo=nome ...]: folha com frente, 3/4, lado e costas
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from corpo import *
import numpy as np
def folha(listas, saida, fundo="#D5D8DC", vistas=((0, .05, 1), (.62, .12, 1), (1, .05, 0), (-.55, .15, -1)), esc=2.15, larg=560, alt=900, meio=.98):
    ims = []
    for ps in listas:
        zera2 = [o for o in bpy.data.objects]
        for o in zera2: bpy.data.objects.remove(o)
        construir(ps, raiz="m"); s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE" if bpy.app.version >= (5, 0) else "BLENDER_EEVEE_NEXT"; s.eevee.taa_render_samples = 16; s.view_settings.view_transform = "Standard"
        w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (*linear(srgb(fundo)), 1)
        L = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); L.data.energy = 2.0; w.node_tree.nodes["Background"].inputs[1].default_value = .75; L.rotation_euler = (math.radians(48), 0, math.radians(-38)); s.collection.objects.link(L)
        c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(c); s.camera = c; c.data.type = "ORTHO"; c.data.ortho_scale = esc; s.render.resolution_x, s.render.resolution_y = larg, alt
        lin = []
        for v in vistas:
            d = pb(V(*v)).normalized(); c.location = pb(V(0, meio, 0)) + d*20; c.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
            f = saida + ".tmp.png"; s.render.filepath = f; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f); lin.append(np.array(im.pixels[:], np.float32).reshape(alt, larg, 4)); bpy.data.images.remove(im)
        ims.append(np.concatenate(lin, 1))
    a = np.concatenate(ims[::-1], 0); im = bpy.data.images.new("x", a.shape[1], a.shape[0]); im.pixels = a.ravel(); im.filepath_raw = saida; im.file_format = "PNG"; im.save(); os.remove(saida + ".tmp.png")
if __name__ == "__main__":
    DOBRA[0], GRANDE[0] = .42, 6
    zera(); ps = [p for f in BASE.values() for p in f()]; print("TRIS", sum(p.tris for p in ps), {k: sum(p.tris for p in f()) for k, f in BASE.items()})
    folha([ps], sys.argv[sys.argv.index("--")+1])
