# Base das arenas novas: a biblioteca do pátio com mais materiais, formas redondas, treliças e grades.
import os, sys, math, random
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import bpy, patio_lib as L
from patio_lib import *
CORES = {"Patio_Concreto": (.30, .34, .35), "Patio_Metal": (.22, .27, .29), "Patio_Escuro": (.03, .04, .05), "Patio_Piso": (.12, .15, .16), "Patio_S01": (.8, .8, .75)}
BRILHO = {}
def material(nome, cor, uv=4.0, brilho=0):
    """Devolve o número do material novo."""
    NOMES.append(nome); UVM.append(uv); CORES[nome] = cor
    if brilho: BRILHO[nome] = brilho
    return len(NOMES) - 1
def anel(m, r0, r1, y0, y1, mat, n=24, a0=0, a1=360, em=(0, 0, 0)):
    """Setor de anel com volume (arco de a0 a a1 graus)."""
    k = max(1, round(n * (a1 - a0) / 360))
    for i in range(k):
        a, b = math.radians(a0 + (a1-a0)*i/k), math.radians(a0 + (a1-a0)*(i+1)/k)
        m.casco([(em[0]+r*math.sin(t), em[1]+y, em[2]+r*math.cos(t)) for r in (max(r0, .001), r1) for t in (a, b) for y in (y0, y1)], mat)
def cilindro(m, r0, r1, y0, y1, mat, n=12, em=(0, 0, 0), R=None):
    R = R or Matrix.Identity(3)
    m.casco([R @ Vector((r*math.sin(2*math.pi*i/n), y, r*math.cos(2*math.pi*i/n))) + Vector(em) for r, y in ((r0, y0), (r1, y1)) for i in range(n)], mat)
def barra(m, a, b, l, mat):
    """Perfil quadrado de a até b."""
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.cross(Vector((0, 1, 0)) if abs(d.y) < .95 else Vector((1, 0, 0))).normalized(); w = d.cross(u)
    m.casco([p + u*sx*l/2 + w*sz*l/2 for p in (a, b) for sx in (1, -1) for sz in (1, -1)], mat)
def torre(m, base, topo, y0, y1, n, mat, l=.18, d=.1):
    """Torre treliçada de quatro pernas, em X."""
    q = lambda k: base + (topo - base) * k / n
    y = lambda k: y0 + (y1 - y0) * k / n
    cs = [(1, 1), (1, -1), (-1, -1), (-1, 1)]
    for i, (a, b) in enumerate(cs):
        barra(m, (a*base, y0, b*base), (a*topo, y1, b*topo), l, mat); c, e = cs[(i+1) % 4]
        for k in range(n):
            barra(m, (a*q(k), y(k), b*q(k)), (c*q(k+1), y(k+1), e*q(k+1)), d, mat); barra(m, (c*q(k), y(k), e*q(k)), (a*q(k+1), y(k+1), b*q(k+1)), d, mat)
            barra(m, (a*q(k+1), y(k+1), b*q(k+1)), (c*q(k+1), y(k+1), e*q(k+1)), d, mat)
def grade(m, a, b, mat, alt=1.2, passo=3.0):
    """Guarda-corpo entre dois pontos."""
    a, b = Vector(a), Vector(b); n = max(1, round((b - a).length / passo)); up = Vector((0, 1, 0))
    for h in (alt, alt*.55): barra(m, a + up*h, b + up*h, .09, mat)
    for i in range(n + 1): p = a.lerp(b, i / n); barra(m, p, p + up*alt, .1, mat)
def trelica(m, a, b, alt, mat, n, l=.3, d=.16):
    """Viga em treliça: dois banzos e diagonais. a e b no banzo de baixo."""
    a, b = Vector(a), Vector(b); up = Vector((0, alt, 0)); barra(m, a, b, l, mat); barra(m, a + up, b + up, l, mat)
    for i in range(n):
        p, q = a.lerp(b, i/n), a.lerp(b, (i+1)/n); c = p.lerp(q, .5)
        barra(m, p, c + up, d, mat); barra(m, c + up, q, d, mat)
def caixa_uv(m, pts, mat, frente): m.quad(pts, mat, frente, [(0, 0), (1, 0), (1, 1), (0, 1)])
def ver(obs, arq, cam, alvo, fov=45, res=(1100, 760), sol=(50, 0, 30), forca=3.0, mundo=.6):
    """Foto rápida para conferir (Eevee)."""
    sc = bpy.context.scene
    for m in bpy.data.materials:
        if m.name not in CORES: continue
        m.use_nodes = True; b = m.node_tree.nodes.get("Principled BSDF"); b.inputs["Base Color"].default_value = (*CORES[m.name], 1); b.inputs["Roughness"].default_value = .8
        if m.name in BRILHO: b.inputs["Emission Color"].default_value = (*CORES[m.name], 1); b.inputs["Emission Strength"].default_value = BRILHO[m.name]
    for o in sc.objects: o.hide_render = o.type == "MESH" and o not in obs
    if "sol" not in bpy.data.objects:
        l = bpy.data.lights.new("sol", "SUN"); o = bpy.data.objects.new("sol", l); sc.collection.objects.link(o)
        c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(c); sc.camera = c
        w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    s = bpy.data.objects["sol"]; s.data.energy = forca; s.rotation_euler = [math.radians(k) for k in sol]
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.35, .45, .5, 1); sc.world.node_tree.nodes["Background"].inputs[1].default_value = mundo
    c = bpy.data.objects["cam"]; c.location = pb(cam); c.data.angle = math.radians(fov); c.data.clip_end = 2000
    c.rotation_euler = (pb(alvo) - pb(cam)).to_track_quat("-Z", "Y").to_euler()
    sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = res; sc.view_settings.view_transform = "Standard"; sc.render.filepath = arq; bpy.ops.render.render(write_still=True)
def medir(o):
    v = [(-p.co.x, p.co.z, -p.co.y) for p in o.data.vertices]; print("## %-22s tris %6d " % (o.name, len(o.data.polygons)) + " ".join("%s[%.1f,%.1f]" % ("xyz"[i], min(q[i] for q in v), max(q[i] for q in v)) for i in range(3)), [s.name for s in o.data.materials])
