# Separa a malha única do mecha em cinco, sem reexportar: mexe só na malha dentro do FBX.
# Ossos, pose de repouso, animações e material ficam idênticos aos do original.
# blender -b --factory-startup -P separar_mecha.py
import os, struct, copy, numpy as np, array
from io_scene_fbx import parse_fbx, encode_bin

AQUI = os.path.dirname(os.path.abspath(__file__)); PROJ = os.path.abspath(os.path.join(AQUI, "..", ".."))
ENTRA = os.path.join(PROJ, "Assets", "TesteFPS", "Modelo", "Mecha_OrbitalFrame_Unity.fbx")      # só leitura
SAI = os.path.join(PROJ, "Assets", "TesteFPS", "Modelos", "Pecas", "Mecha_OrbitalFrame_Partes.fbx")
PARTES = {"Sensores_Padrao": ["Head"], "Nucleo_Padrao": ["Chest", "Shoulder_L", "Shoulder_R"],
          "Asas_Padrao": [w + l for l in ("_L", "_R") for w in ("Wing", "WingFin1", "WingFin2", "WingFin3", "WingFin4")],
          "Pernas_Padrao": ["LowerLeg_L", "LowerLeg_R"]}
E = parse_fbx.FBXElem
raiz, versao = parse_fbx.parse(ENTRA)
um = lambda e, i: next(x for x in e.elems if x.id == i)
obj, con, defs = um(raiz, b"Objects"), um(raiz, b"Connections"), um(raiz, b"Definitions")
geo = um(obj, b"Geometry"); mod = next(e for e in obj.elems if e.id == b"Model" and e.props[2] == b"Mesh")
pele = next(e for e in obj.elems if e.id == b"Deformer" and e.props[2] == b"Skin")
cl = [e for e in obj.elems if e.id == b"Deformer" and e.props[2] == b"Cluster"]
osso = lambda c: c.props[1].split(b"\0")[0].decode()
V = np.array(um(geo, b"Vertices").props[0]).reshape(-1, 3)
I = np.array(um(geo, b"PolygonVertexIndex").props[0])
N = np.array(um(um(geo, b"LayerElementNormal"), b"Normals").props[0]).reshape(-1, 3)
SM = np.array(um(um(geo, b"LayerElementSmoothing"), b"Smoothing").props[0])
dono = np.array([""] * len(V), dtype=object)
for c in cl:
    if any(x.id == b"Indexes" for x in c.elems): dono[list(um(c, b"Indexes").props[0])] = osso(c)
fim = np.where(I < 0)[0]; ini = np.r_[0, fim[:-1] + 1]; reg = np.where(I < 0, -I - 1, I)
parte_v = np.array(["Mecha_Blockout"] * len(V), dtype=object)
for nome, ossos in PARTES.items(): parte_v[np.isin(dono, ossos)] = nome
parte_f = parte_v[reg[ini]]
for a, b, p in zip(ini, fim, parte_f): assert all(parte_v[reg[a:b+1]] == p)      # nenhuma face atravessa duas partes
ids = {e.props[0] for e in obj.elems if e.props}; prox = [900000001]


def novo():
    while prox[0] in ids: prox[0] += 1
    ids.add(prox[0]); return prox[0]


def fatia(nome, g, cs):
    """Deixa na geometria g e nos clusters cs só o que pertence à parte."""
    fs = np.where(parte_f == nome)[0]
    laco = np.concatenate([np.arange(ini[f], fim[f] + 1) for f in fs])
    usados = np.unique(reg[laco]); mapa = -np.ones(len(V), int); mapa[usados] = np.arange(len(usados))
    ni = mapa[reg[laco]]; ni = np.where(I[laco] < 0, -ni - 1, ni)
    um(g, b"Vertices").props[0] = array.array("d", V[usados].ravel())
    um(g, b"PolygonVertexIndex").props[0] = array.array(parse_fbx.data_types.ARRAY_INT32, ni.tolist())
    um(um(g, b"LayerElementNormal"), b"Normals").props[0] = array.array("d", N[laco].ravel())
    um(um(g, b"LayerElementSmoothing"), b"Smoothing").props[0] = array.array(parse_fbx.data_types.ARRAY_INT32, SM[fs].tolist())
    g.elems[:] = [e for e in g.elems if e.id != b"Edges"]            # lista opcional; quem importa refaz
    for c in cs:
        if not any(x.id == b"Indexes" for x in c.elems): continue
        ix, w = um(c, b"Indexes"), um(c, b"Weights")
        a, b = np.array(ix.props[0]), np.array(w.props[0]); k = mapa[a] >= 0
        if k.any():
            ix.props[0] = array.array(parse_fbx.data_types.ARRAY_INT32, mapa[a[k]].tolist()); w.props[0] = array.array("d", b[k].tolist())
        else: c.elems[:] = [x for x in c.elems if x.id not in (b"Indexes", b"Weights")]
    print("%-16s vertices %6d  triangulos %6d" % (nome, len(usados), sum(fim[f] - ini[f] - 1 for f in fs)))


for nome in PARTES:
    g, m, s, cs = (copy.deepcopy(x) for x in (geo, mod, pele, cl))
    troca = {geo.props[0]: novo(), mod.props[0]: novo(), pele.props[0]: novo(), **{c.props[0]: novo() for c in cl}}
    for e in (g, m, s, *cs): e.props[0] = troca[e.props[0]]
    g.props[1] = nome.encode() + b"_Mesh\0\1Geometry"; m.props[1] = nome.encode() + b"\0\1Model"
    fatia(nome, g, cs); obj.elems.extend([g, m, s, *cs])
    for c in list(con.elems):
        a, b = c.props[1], c.props[2]
        if a in troca or b in troca:                                 # inclui osso -> cluster e material -> modelo
            n = copy.deepcopy(c); n.props[1], n.props[2] = troca.get(a, a), troca.get(b, b); con.elems.append(n)
    pose = um(obj, b"Pose"); no = next(e for e in pose.elems if e.id == b"PoseNode" and um(e, b"Node").props[0] == mod.props[0])
    n = copy.deepcopy(no); um(n, b"Node").props[0] = troca[mod.props[0]]; pose.elems.append(n); um(pose, b"NbPoseNodes").props[0] += 1
fatia("Mecha_Blockout", geo, cl)
tot = 0
for t in defs.elems:
    if t.id == b"ObjectType":
        if t.props[0] != b"GlobalSettings": um(t, b"Count").props[0] = sum(e.id == t.props[0] for e in obj.elems)
        tot += um(t, b"Count").props[0]
um(defs, b"Count").props[0] = tot


def grava(e):
    """Elemento lido -> elemento que o gravador do Blender aceita."""
    r = encode_bin.FBXElem(e.id)
    for t, v in zip(e.props_type, e.props):
        t = chr(t)
        if t in "YIFDL": r.props_type.append(ord(t)); r.props.append(struct.pack({"Y": "<h", "I": "<i", "F": "<f", "D": "<d", "L": "<q"}[t], v))
        elif t == "C": r.props_type.append(ord(t)); r.props.append(v if isinstance(v, bytes) else bytes([int(v)]))
        elif t == "S": r.add_string(v)
        elif t == "R": r.add_bytes(v)
        else: {"d": r.add_float64_array, "f": r.add_float32_array, "i": r.add_int32_array, "l": r.add_int64_array}[t](v)
    r.elems = [grava(x) for x in e.elems]
    return r


os.makedirs(os.path.dirname(SAI), exist_ok=True)
encode_bin.write(SAI, grava(raiz), versao)
