# Troca a malha do mecha dentro do FBX pelo corpo do concept C01, sem reexportar: ossos, pose e animações ficam idênticos.
# Cada peça nova fica presa em um osso só. As mãos continuam as do modelo original.
# blender -b --factory-startup -P veste_mecha.py
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from corpo import *
import array, numpy as np
from io_scene_fbx import encode_bin
import types
SAI = os.path.join(PROJETO, "Assets", "TesteFPS", "Modelos", "Pecas", "Mecha_OrbitalFrame_Partes.fbx")
um = lambda e, i: next(x for x in e.elems if x.id == i)
raiz, versao = parse_fbx.parse(SAI); obj, con = um(raiz, b"Objects"), um(raiz, b"Connections")
liga = [(c.props[1], c.props[2]) for c in con.elems if c.id == b"C"]; por = {e.props[0]: e for e in obj.elems if e.props}
INT, E = parse_fbx.data_types.ARRAY_INT32, parse_fbx.FBXElem


def maos():
    """Mãos do modelo original, na cor do chassi."""
    r, _ = parse_fbx.parse(MECHA); o = um(r, b"Objects"); g = um(o, b"Geometry"); v = np.array(um(g, b"Vertices").props[0]).reshape(-1, 3); idx = um(g, b"PolygonVertexIndex").props[0]
    faces, f = [], []
    for i in idx:
        f.append(i if i >= 0 else -i-1)
        if i < 0: faces.append(f); f = []
    res = []
    for e in o.elems:
        if e.id == b"Deformer" and e.props[2] == b"Cluster" and e.props[1].split(b"\0")[0] in (b"Hand_L", b"Hand_R"):
            p = Peca(e.props[1].split(b"\0")[0].decode()); us = {k: n for n, k in enumerate(um(e, b"Indexes").props[0])}
            p.v = [V(-v[k][0], v[k][2], -v[k][1]) for k in us]
            for f in faces:
                if f[0] in us:
                    q = [us[k] for k in reversed(f)]; n = (p.v[q[1]]-p.v[q[0]]).cross(p.v[q[2]]-p.v[q[0]]).normalized(); p.f.append((q, [min(1, x*(1.25 + .25*n.y)) for x in srgb(D)], 0))
            res.append(p)
    return res


def troca(nome, pecas):
    mod = next(e for e in obj.elems if e.id == b"Model" and e.props[1].split(b"\0")[0] == nome.encode()); m = mod.props[0]
    geo = next(por[a] for a, b in liga if b == m and a in por and por[a].id == b"Geometry"); pele = next(por[a] for a, b in liga if b == geo.props[0] and por[a].id == b"Deformer")
    cl = {por[a].props[1].split(b"\0")[0].decode(): por[a] for a, b in liga if b == pele.props[0] and por[a].id == b"Deformer"}
    v, idx, nor, cor, dono, k = [], [], [], [], {}, 0
    for p in pecas:
        ini = k
        for f, c, em in p.f:                                    # cada face com vértices próprios: luz chapada
            pts = [p.v[i] for i in reversed(f)]; w = [pb(q) for q in pts]; n = Vector()
            for i in range(len(w)): n += w[i].cross(w[(i+1) % len(w)])
            if n.length < 1e-12: continue
            n.normalize()
            for i in range(1, len(w)-1):
                for q in (w[0], w[i], w[i+1]): v += [*q]; nor += [*n]; cor += (*linear(c), em)
                idx += [k, k+1, -(k+2)-1]; k += 3
        dono.setdefault(p.nome, []).extend(range(ini, k))
    um(geo, b"Vertices").props[0] = array.array("d", v); um(geo, b"PolygonVertexIndex").props[0] = array.array(INT, idx)
    um(um(geo, b"LayerElementNormal"), b"Normals").props[0] = array.array("d", nor); um(um(geo, b"LayerElementSmoothing"), b"Smoothing").props[0] = array.array(INT, [0]*(k//3))
    S_, I_, C_ = ord("S"), ord("I"), ord("d")
    el = lambda i, p, t, f=(): E(i, list(p), bytearray(t), list(f))
    geo.elems[:] = [e for e in geo.elems if e.id not in (b"Edges", b"LayerElementColor")]
    camada = um(geo, b"Layer"); camada.elems[:] = [e for e in camada.elems if e.id != b"LayerElement" or um(e, b"Type").props[0] != b"LayerElementColor"]
    geo.elems.insert(geo.elems.index(camada), el(b"LayerElementColor", [0], [I_], [el(b"Version", [101], [I_]), el(b"Name", [b"Col"], [S_]), el(b"MappingInformationType", [b"ByPolygonVertex"], [S_]), el(b"ReferenceInformationType", [b"Direct"], [S_]), el(b"Colors", [array.array("d", cor)], [C_])]))
    camada.elems.append(el(b"LayerElement", [], [], [el(b"Type", [b"LayerElementColor"], [S_]), el(b"TypedIndex", [0], [I_])]))
    for o, c in cl.items():
        c.elems[:] = [x for x in c.elems if x.id not in (b"Indexes", b"Weights")]
        if o in dono:
            i = next(n for n, x in enumerate(c.elems) if x.id == b"Transform"); c.elems[i:i] = [el(b"Indexes", [array.array(INT, dono[o])], [ord("i")]), el(b"Weights", [array.array("d", [1.0]*len(dono[o]))], [C_])]
    falta = set(dono) - set(cl); print("%-16s triangulos %5d ossos %s %s" % (nome, k//3, len(dono), "FALTA " + str(falta) if falta else "")); assert not falta


DOBRA[0], GRANDE[0] = .42, 6
for nome, f in BASE.items(): troca(nome, f() + (maos() if nome == "Mecha_Blockout" else []))


def grava(e):
    r = encode_bin.FBXElem(e.id)
    for t, v in zip(e.props_type, e.props):
        t = chr(t)
        if t in "YIFDL": r.props_type.append(ord(t)); r.props.append(__import__("struct").pack({"Y": "<h", "I": "<i", "F": "<f", "D": "<d", "L": "<q"}[t], v))
        elif t == "C": r.props_type.append(ord(t)); r.props.append(v if isinstance(v, bytes) else bytes([int(v)]))
        elif t == "S": r.add_string(v)
        elif t == "R": r.add_bytes(v)
        else: {"d": r.add_float64_array, "f": r.add_float32_array, "i": r.add_int32_array, "l": r.add_int64_array}[t](v)
    r.elems = [grava(x) for x in e.elems]; return r


encode_bin.write(SAI, grava(raiz), versao)
