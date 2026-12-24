# Passo 2: desenha as silhuetas brancas de 256x256 na diagonal. python icones_2_desenha.py faces.json pasta
import sys, json, math
from PIL import Image, ImageDraw
A = math.radians(40)
for n, L in json.load(open(sys.argv[1])).items():
    gira = lambda p: (p[0]*math.cos(A) - p[1]*math.sin(A), p[0]*math.sin(A) + p[1]*math.cos(A))
    F = [([gira(q) for q in f[1]], f[2], f[3]) for f in L]; xs = [q[0] for f in F for q in f[0]]; ys = [q[1] for f in F for q in f[0]]
    S = 1024; e = S*.92/max(max(xs)-min(xs), max(ys)-min(ys)); cx, cy = (max(xs)+min(xs))/2, (max(ys)+min(ys))/2
    m = Image.new("L", (S, S), 0); d = ImageDraw.Draw(m)
    for q, lum, em in F: d.polygon([(S/2 + (x-cx)*e, S/2 - (y-cy)*e) for x, y in q], fill=0 if lum < .10 else 255 if em or lum > .16 else 255)
    m = m.resize((256, 256), Image.LANCZOS); im = Image.new("RGBA", (256, 256), (255, 255, 255, 0)); im.putalpha(m); im.save("%s/%s.png" % (sys.argv[2], n))
