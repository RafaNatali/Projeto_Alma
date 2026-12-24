# Passo 1 dos ícones das armas: grava as faces vistas de lado. blender -b -P icones_1_exporta.py -- faces.json ; depois icones_2_desenha.py
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from armas import *
R = {}
for n, f in ARMAS.items():
    zera(); p, _ = f(); L = []
    for idx, cor, em in p.f:
        q = [p.v[i] for i in idx]; nx = sum((q[i].y*q[(i+1) % len(q)].z - q[i].z*q[(i+1) % len(q)].y) for i in range(len(q)))
        if nx <= 0: continue                                    # só as faces viradas para a direita do robô
        L.append([max(v.x for v in q), [[v.z, v.y] for v in q], .3*cor[0]+.6*cor[1]+.1*cor[2], em])
    R[arquivo(n)] = sorted(L, key=lambda a: a[0])
json.dump(R, open(sys.argv[sys.argv.index("--")+1], "w"))
