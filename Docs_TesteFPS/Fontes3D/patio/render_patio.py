# Remonta a arena pelo layout.json, importando os FBX finais, confere triângulos e renderiza.
# blender -b --factory-startup -P render_patio.py -- PASTA_MODELOS PASTA_TEXTURAS PASTA_RENDER [vistas]
import bpy, sys, os, json, math
from mathutils import Vector, Matrix
from io_scene_fbx import parse_fbx
MO, TX, SA = sys.argv[sys.argv.index("--") + 1:][:3]; QUAIS = sys.argv[sys.argv.index("--") + 4:]
bpy.ops.wm.read_factory_settings(use_empty=True)
pb = lambda p: Vector((-p[0], -p[2], p[1])); s = bpy.context.scene

def img(n, dados=False):
    i = bpy.data.images.load(os.path.join(TX, n)); i.colorspace_settings.name = "Non-Color" if dados else "sRGB"; return i

def material(nome):
    m = bpy.data.materials.new(nome + "_v"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    def tex(a, d=False): t = n.new("ShaderNodeTexImage"); t.image = img(a, d); return t
    arq = {"Patio_Concreto": "Patio_Concreto_Cor.png", "Patio_Metal": "Patio_Metal_Cor.png", "Patio_Piso": "Patio_Chao_Cor.png", "Patio_S01": "Patio_S01.png"}.get(nome)
    dif = n.new("ShaderNodeBsdfDiffuse"); s2r = n.new("ShaderNodeShaderToRGB"); ram = n.new("ShaderNodeValToRGB"); out = n.new("ShaderNodeOutputMaterial")
    e = ram.color_ramp.elements; ram.color_ramp.interpolation = "EASE"           # 3 faixas, borda quase dura
    e[0].position, e[0].color = 0, (.36, .43, .50, 1); e[1].position, e[1].color = .16, (.36, .43, .50, 1)
    for p, c in ((.20, (.72, .78, .82, 1)), (.52, (.72, .78, .82, 1)), (.57, (1.12, 1.12, 1.08, 1))): x = e.new(p); x.color = c
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    l.new(dif.outputs[0], s2r.inputs[0]); l.new(s2r.outputs[0], ram.inputs[0]); l.new(ram.outputs[0], mul.inputs[6])
    em = n.new("ShaderNodeEmission"); l.new(mul.outputs[2], em.inputs[0]); fim = em
    dif.inputs[0].default_value = (1, 1, 1, 1)
    if arq: t = tex(arq); l.new(t.outputs[0], mul.inputs[7])
    else: mul.inputs[7].default_value = (.006, .011, .014, 1)
    nm = {"Patio_Concreto": "Patio_Concreto_Normal.png", "Patio_Piso": "Patio_Chao_Normal.png"}.get(nome)
    if nm: k = n.new("ShaderNodeNormalMap"); l.new(tex(nm, True).outputs[0], k.inputs[1]); l.new(k.outputs[0], dif.inputs["Normal"])
    if nome == "Patio_Piso":
        g = n.new("ShaderNodeBsdfGlossy"); g.inputs["Roughness"].default_value = .06; pc = tex("Patio_Chao_Poca.png", True); sep = n.new("ShaderNodeSeparateColor"); l.new(pc.outputs[0], sep.inputs[0])
        fr = n.new("ShaderNodeFresnel"); fr.inputs[0].default_value = 1.7; mu = n.new("ShaderNodeMath"); mu.operation = "MULTIPLY"; l.new(sep.outputs[2], mu.inputs[0]); l.new(fr.outputs[0], mu.inputs[1])
        mx = n.new("ShaderNodeMixShader"); l.new(mu.outputs[0], mx.inputs[0]); l.new(em.outputs[0], mx.inputs[1]); l.new(g.outputs[0], mx.inputs[2]); fim = mx
    if nome == "Patio_S01":
        tr = n.new("ShaderNodeBsdfTransparent"); mx = n.new("ShaderNodeMixShader"); l.new(t.outputs[1], mx.inputs[0]); l.new(tr.outputs[0], mx.inputs[1]); l.new(em.outputs[0], mx.inputs[2]); fim = mx
    l.new(fim.outputs[0], out.inputs[0]); return m

mats, malhas, tris = {}, {}, {}
lay = json.load(open(os.path.join(MO, "layout.json"), encoding="utf-8"))
for nome in sorted({i["modelo"] for i in lay}):
    arq = os.path.join(MO, nome + ".fbx"); r, _ = parse_fbx.parse(arq); ach = lambda e, k: next(x for x in e.elems if x.id == k)
    gs = {p.props[0]: p.props[4:] for p in ach(ach(r, b"GlobalSettings"), b"Properties70").elems}
    for mo in ach(r, b"Objects").elems:
        if mo.id == b"Model":
            for p in ach(mo, b"Properties70").elems:
                if (p.props[0] == b"Lcl Rotation" and any(abs(v) > 1e-3 for v in p.props[4:7])) or (p.props[0] == b"Lcl Scaling" and any(abs(v-1) > 1e-4 for v in p.props[4:7])): print("  AVISO giro/escala no FBX", nome, p.props)
    antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=arq); o = next(x for x in bpy.data.objects if x not in antes)
    me = o.data; me.transform(o.matrix_world); tris[nome] = len(me.polygons)
    v = [(-q.co.x, q.co.z, -q.co.y) for q in me.vertices]; print("@@", nome, tris[nome], "tam", [round(max(q[i] for q in v) - min(q[i] for q in v), 2) for i in range(3)], "unid", gs[b"UnitScaleFactor"], "Up", gs[b"UpAxis"], [m.name for m in me.materials])
    for k, m in enumerate(me.materials):
        b = m.name.split(".")[0]; mats.setdefault(b, None); mats[b] = mats[b] or material(b); me.materials[k] = mats[b]
    malhas[nome] = me; bpy.data.objects.remove(o)
for i in lay:
    o = bpy.data.objects.new(i["modelo"], malhas[i["modelo"]]); s.collection.objects.link(o)
    o.matrix_world = Matrix.Translation(pb(i["pos"])) @ Matrix.Rotation(-math.radians(i["rotY"]), 4, "Z")
print("@@ TOTAL", sum(tris[i["modelo"]] for i in lay), "itens", len(lay))
# mecha de escala: caixa clara de 3,5 m
for x, z in ((3, 14), (-26, 6)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pb((x, 1.75, z))); q = bpy.context.object; q.scale = (1.5, 1.2, 3.5); m = bpy.data.materials.new("mecha"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (.68, .67, .62, 1); q.data.materials.append(m)
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; n, l = w.node_tree.nodes, w.node_tree.links; bg = n["Background"]
ev = n.new("ShaderNodeTexEnvironment"); ev.image = img("Patio_Ceu.png"); l.new(ev.outputs[0], bg.inputs[0])
sol = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN")); sol.data.energy = 2.4; sol.data.angle = .02; s.collection.objects.link(sol)
sol.rotation_euler = (-pb((-.45, 1, -.55))).to_track_quat("-Z", "Y").to_euler()
s.render.engine = "BLENDER_EEVEE"; s.eevee.taa_render_samples = 32; s.eevee.use_raytracing = True; s.eevee.ray_tracing_method = "SCREEN"
s.view_settings.view_transform = "Standard"; s.render.image_settings.file_format = "PNG"
c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(c); s.camera = c; c.data.clip_end = 2000
def foto(nome, de, para, fov=75, w=1600, h=900, orto=0):
    if QUAIS and nome not in QUAIS: return
    c.data.type = "ORTHO" if orto else "PERSP"; c.data.ortho_scale = orto or 1; c.data.angle = math.radians(fov); c.location = pb(de)
    c.rotation_euler = (pb(para) - pb(de)).to_track_quat("-Z", "Y").to_euler(); s.render.resolution_x, s.render.resolution_y = w, h
    s.render.filepath = os.path.join(SA, nome + ".png"); bpy.ops.render.render(write_still=True)
foto("1_olhos_mecha", (4, 3.2, -8), (-14, 8, 40)); foto("2_de_cima", (0, 150, 0), (0, 0, .01), w=1300, h=1300, orto=182); foto("3_do_canto", (68, 15.5, -76), (-14, 2, 12), 80)
foto("4_oeste_S01", (-30, 3.2, -2), (-80, 11, 2), 80); foto("5_leste", (20, 3.2, 8), (80, 9, -14), 85); foto("6_perto", (-60, 3.2, 62), (-73, 10, 81), 80); foto("7_bloco", (-32, 4, 22), (-43, 4, 38), 70); foto("8_leste_perto", (58, 5, 40), (80, 9, 22), 80)
if not QUAIS:
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SA, "Patio_arena.blend"), compress=True)
