# Texturas das peças novas (pontos de interesse, treino, alvos, contêineres e colônia da Lua), em poucos tons pintados.
# uso: python -I tex.py PASTA_DOS_DOWNLOADS PASTA_TEXTURAS FONTE
import sys, os, types
aqui = os.path.dirname(os.path.abspath(__file__)); D, T, FONTE = sys.argv[1:4]
cod = open(os.environ["TEXPY"], encoding="utf-8").read().split('if "parede" in QUAIS')[0]; sys.argv = ["x", D, T, "nada"]; exec(cod)
from PIL import Image, ImageDraw, ImageFont
CN, LN = "Cenario/", "Lua/"
# --- metal pintado: claro e neutro, a cor vem do material
n = 1024
f = norma(median_filter(g(ler("dl_blue_metal_plate/Diffuse.jpg", n), 1.6), 7, mode="wrap"), 90); esc = norma(gaussian_filter(ler("dl_concrete_wall_006/Diffuse.jpg", n), (34, 4), mode="wrap"), 120); nu = norma(ruido(n, 4, 5) + .5*ruido(n, 11, 6))
t = .6 + .07*np.clip(f, -2, 2) + .10*np.clip(esc, -2, 2) + .06*nu; t = .82*tons(t, 5) + .18*t
cor = rampa(t, ["#A9ADB0", "#C4C8CA", "#DADDDD", "#EEF0EF"]); j = np.minimum(dist_linha(n, 2, 0), dist_linha(n, 2, 1))
cor *= (1 - .30*(1 - passo(1.5, 4, j)))[..., None]; falha = passo(1.5, 1.9, norma(ruido(n, 40, 8) + .6*ruido(n, 90, 9)) + .5*np.clip(f, -1, 2)) * passo(.45, .7, ruido(n, 6, 10)); cor = cor*(1 - .42*falha[..., None])
gravar(CN + "Pintura_Cor.png", cor); gravar(CN + "Pintura_Normal.png", normal(g(-1.6*(1 - passo(1.5, 5, j)) - .7*falha + .08*f, .8), .8))
# --- concreto neutro do hangar de treino, com escorridos
n = 2048; fo = ler("dl_concrete_wall_009/Diffuse.jpg"); fi = norma(median_filter(g(fo, 2.2), 9, mode="wrap"), 120); man = norma(gaussian_filter(ler("dl_concrete_wall_006/Diffuse.jpg"), (55, 5), mode="wrap"), 260); nu = norma(ruido(n, 5, 13) + .6*ruido(n, 12, 14))
t = .55 + .07*np.clip(fi, -2, 2) + .13*np.clip(man, -2.2, 2) + .07*nu; t = .8*tons(t, 6) + .2*t; cor = rampa(t, ["#4C5557", "#5B6567", "#69746F", "#7A8482"]); j = np.minimum(dist_linha(n, 2, 0), dist_linha(n, 2, 1))
ferr = passo(1.1, 1.9, man)[..., None]*passo(.5, .75, ruido(n, 4, 15))[..., None]; cor = cor*(1 - .35*ferr) + .35*ferr*hexa("#5E4A3B"); cor *= (1 - .36*(1 - passo(3, 6, j)))[..., None]
gravar(CN + "Treino_Concreto_Cor.png", cor); gravar(CN + "Treino_Concreto_Normal.png", normal(g(-2.2*(1 - passo(2, 8, j)) + .1*fi, .8), .9))
# --- faixa de perigo
n = 512; y, x = np.mgrid[0:n, 0:n]/n; s = ((x + y)*2) % 1; e = passo(.0, .012, s)*passo(.5, .488, s); sj = norma(ruido(n, 7, 20) + .6*ruido(n, 23, 21)); de = passo(1.2, 1.7, sj); cor = (e[..., None]*hexa("#D99A2B") + (1 - e[..., None])*hexa("#1A1D1F"))*(1 + .05*tons(np.clip(.5 + .2*sj, 0, 1), 4))[..., None]; cor = cor*(1 - .55*de[..., None]) + .55*de[..., None]*hexa("#4A4F50"); gravar(CN + "Faixa_Cor.png", cor)
# --- letreiros
def letra(tx, wh, tam, nome, fundo, frente, borda=None):
    W, H = wh; im = Image.new("RGB", (W, H), fundo); d = ImageDraw.Draw(im); fo = ImageFont.truetype(FONTE, tam)
    if borda: d.rectangle((14, 14, W - 15, H - 15), outline=borda, width=5); [d.line((30, H - 40 - i*14, 30 + (W - 60)*(.35 + .3*((i*7) % 3)/2), H - 40 - i*14), fill=borda, width=4) for i in range(3)]; d.line((0, 0, 0, 0))
    d.text((W/2, H*(.42 if borda else .5)), tx, font=fo, fill=frente, anchor="mm"); im.save(os.path.join(T, CN + nome)); print(nome)
letra("+25%", (512, 304), 170, "POI_Tela.png", (18, 5, 2), (255, 120, 40), (170, 48, 14)); letra("SC-08", (512, 256), 190, "POI_SC08.png", (38, 44, 48), (206, 208, 198))
# --- painel de luz (claraboia) e vidro da sala de controle
n = 512; dx, dy = dist_linha(n, 3, 0), dist_linha(n, 1, 1); q = passo(8, 14, np.minimum(dx, dy)); nu = .85 + .15*ruido(n, 5, 30); gravar(CN + "Claraboia_Luz.png", q[..., None]*nu[..., None]*hexa("#DDF1F6") + (1 - q[..., None])*hexa("#1C2529"))
y, x = np.mgrid[0:n, 0:n]/n; am = np.zeros((n, n)); r = np.random.default_rng(3)
for i in range(16): u, w, h = r.random(), .03 + .08*r.random(), .06 + .22*r.random(); am = np.maximum(am, ((np.abs((x - u + .5) % 1 - .5) < w) & (y > .86 - h)).astype(float))
tt = passo(.0, .06, np.abs(((x*2 + .1) % 1) - .5))*0 + (np.abs(y - .12) < .014)*(((x*6) % 1) < .7); gravar(CN + "Vidro_Luz.png", np.clip((.42 + .3*(1 - y))[..., None]*hexa("#7FD9E0")*(1 - .62*am[..., None]) + tt[..., None]*.8, 0, 1))
# --- Lua: solo em guache
n = 2048; k = lambda c, s: norma(ruido(n, c, s)); h = .9*k(5, 41) + .7*k(11, 42) + .5*k(26, 43) + .38*k(60, 44) + .28*k(140, 45) + .16*k(300, 46); rr = np.random.default_rng(8); yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
for i in range(260):
    cx, cy = rr.integers(0, n, 2); R = 5 + 60*rr.random()**4; b = int(R*1.7); ix, iy = np.arange(cx - b, cx + b) % n, np.arange(cy - b, cy + b) % n; gx, gy = np.meshgrid(np.arange(-b, b), np.arange(-b, b)); d = np.hypot(gx, gy)/R; h[np.ix_(iy, ix)] += (np.where(d < 1, 1.5*(d**2 - 1), 0) + .7*np.exp(-((d - 1)/.2)**2))*min(1.6, R/22)
luzl = g(h, 1.2) - np.roll(g(h, 1.2), (5, 5), (0, 1)); t = np.clip(.5 + .055*norma(h) + .15*np.clip(norma(luzl), -2.2, 2.2), 0, 1); t = .8*tons(t, 7) + .2*t
gravar(LN + "Lua_Solo_Cor.png", rampa(t, ["#4E5357", "#6B7074", "#898D8F", "#A9ACAB"])); gravar(LN + "Lua_Solo_Normal.png", normal(g(h, 1), 1.5))
# --- janelas da cidade
n = 512; c = 28; r = np.random.default_rng(4); L = np.zeros((n, n, 3), np.float32); B = np.full((n, n), .55, np.float32); p = n//c
for i in range(c):
    for q in range(c):
        a, b = i*n//c, q*n//c; B[a:a + p, b:b + p] -= .1*r.random()
        if r.random() < .3: L[a + 5:a + p - 5, b + 3:b + p - 4] = (hexa("#FFC777") if r.random() < .72 else hexa("#9BEFF5"))*(.35 + .65*r.random())
gravar(LN + "Lua_Predio_Cor.png", np.repeat(B[..., None], 3, 2)*hexa("#9FB0B6")); gravar(LN + "Lua_Predio_Luz.png", L)
