# Ícones das armas novas: silhueta branca de lado, na diagonal, 256x256. Junta os passos icones_1 e icones_2 sem precisar do PIL.
# blender -b -P icones_novos.py
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from armas_novas import *
import numpy as np
A = math.radians(40); SAI = os.path.join(PROJETO, "Assets", "TesteFPS", "UI", "Icones")


def grava(m, arq):
    m = m.reshape(256, 4, 256, 4).mean((1, 3)); a = np.ones((256, 256, 4), np.float32); a[..., 3] = m[::-1]
    im = bpy.data.images.new("i", 256, 256, alpha=True); im.pixels = a.ravel(); im.filepath_raw = arq; im.file_format = "PNG"; im.save()


if __name__ == "__main__":
    for n, f in NOVAS.items():
        zera(); p, _ = f(); L = []
        for idx, cor, em in p.f:
            q = [p.v[i] for i in idx]; nx = sum((q[i].y*q[(i+1) % len(q)].z - q[i].z*q[(i+1) % len(q)].y) for i in range(len(q)))
            if nx > 0: L.append((max(v.x for v in q), [(v.z*math.cos(A) - v.y*math.sin(A), v.z*math.sin(A) + v.y*math.cos(A)) for v in q], .3*cor[0]+.6*cor[1]+.1*cor[2], em))
        L.sort(key=lambda a: a[0]); xs = [q[0] for f in L for q in f[1]]; ys = [q[1] for f in L for q in f[1]]; S = 1024; e = S*.92/max(max(xs)-min(xs), max(ys)-min(ys)); cx, cy = (max(xs)+min(xs))/2, (max(ys)+min(ys))/2
        m = np.zeros((S, S), np.float32)
        for _, q, lum, em in L:
            P = np.array([(S/2 + (x-cx)*e, S/2 - (y-cy)*e) for x, y in q]); x0, y0 = np.floor(P.min(0)).astype(int).clip(0, S-1); x1, y1 = np.ceil(P.max(0)).astype(int).clip(0, S-1); X, Y_ = np.meshgrid(np.arange(x0, x1+1), np.arange(y0, y1+1)); s = np.zeros((len(P),) + X.shape)
            for i in range(len(P)): a, b = P[i], P[(i+1) % len(P)]; s[i] = (b[0]-a[0])*(Y_-a[1]) - (b[1]-a[1])*(X-a[0])
            d = (s >= -20).all(0) | (s <= 20).all(0); m[y0:y1+1, x0:x1+1][d] = 1 if em or lum > .10 or (n == "canhao_eclipse" and lum < .055) else 0
        grava(m, os.path.join(SAI, arquivo(n) + ".png"))
