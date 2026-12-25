# Céu da órbita: vácuo quase preto com estrelas, uma faixa fraca de poeira e o sol. blender -b -P orbita_ceu.py
import bpy, os, numpy as np, math
AQUI = os.path.dirname(os.path.abspath(__file__)); SAI = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "Assets", "TesteFPS", "Texturas", "Orbita_Ceu.png")); os.makedirs(os.path.dirname(SAI), exist_ok=True)
W, H = 4096, 2048; r = np.random.default_rng(28); im = np.zeros((H, W, 3), np.float32) + np.array((5, 6, 8))/255
lat = ((np.arange(H) + .5)/H - .5)*math.pi; lon = ((np.arange(W) + .5)/W)*2*math.pi - math.pi; LO, LA = np.meshgrid(lon, lat); D = np.stack((np.cos(LA)*np.sin(LO), np.sin(LA), np.cos(LA)*np.cos(LO)), -1)
n = np.array((.35, .80, -.48)); n /= np.linalg.norm(n); d = D @ n                      # faixa de poeira, cinza, bem fraca
def ruido(f):
    g = r.random((f + 2, 2*f + 1)); g[:, -1] = g[:, 0]; y = (LA/math.pi + .5)*f; x = (LO/(2*math.pi) + .5)*2*f; i, j = y.astype(int), np.minimum(x.astype(int), 2*f - 1); a, b = y - i, x - j; a, b = a*a*(3-2*a), b*b*(3-2*b)
    return (g[i, j]*(1-b) + g[i, j+1]*b)*(1-a) + (g[i+1, j]*(1-b) + g[i+1, j+1]*b)*a
q = sum(ruido(k)*w for k, w in ((6, .5), (14, .28), (34, .15), (80, .07))); im += (np.exp(-(d/.20)**2)*np.clip(q - .30, 0, 1)*.045)[..., None]*np.array((.95, .97, 1.0))
N = 15000; z = r.uniform(-1, 1, N); a = r.uniform(-math.pi, math.pi, N); y = ((np.arcsin(z)/math.pi + .5)*H).astype(int).clip(1, H-2); x = ((a/(2*math.pi) + .5)*W).astype(int) % W; b = r.pareto(1.7, N)*.10 + .06
for i in range(N):
    c = np.array(((1, .88, .74), (1, 1, 1), (.80, .90, 1))[r.integers(3)])*min(b[i], 1); im[y[i], x[i]] = np.maximum(im[y[i], x[i]], c)
    if b[i] > .45:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): im[y[i] + dy, (x[i] + dx) % W] = np.maximum(im[y[i] + dy, (x[i] + dx) % W], c*.45)
# o sol, no lado oposto da luz da cena (34, -38). A conta da longitude é a do Skybox/Panoramic da Unity.
s = np.array((.510, .559, -.653)); s /= np.linalg.norm(s); U = np.stack((np.cos(LA)*np.cos(LO), np.sin(LA), -np.cos(LA)*np.sin(LO)), -1); g = np.degrees(np.arccos(np.clip(U @ s, -1, 1)))
im += (np.clip((1.5 - g)/.15, 0, 1) + .35*np.exp(-g/1.6) + .05*np.exp(-g/9))[..., None]
o = np.ones((H, W, 4), np.float32); o[..., :3] = im.clip(0, 1); p = bpy.data.images.new("c", W, H); p.pixels = o.ravel(); p.filepath_raw = SAI; p.file_format = "PNG"; p.save()
