# Texturas do pátio S01: fotos CC0 (Poly Haven e ambientCG) achatadas em poucos tons e na paleta fria.
# uso: python -I texturas.py PASTA_DOS_DOWNLOADS PASTA_DE_SAIDA [parede chao metal s01 ceu]
import sys, os
import numpy as np, cv2
from scipy.ndimage import gaussian_filter, median_filter, map_coordinates
D, SAI = sys.argv[1], sys.argv[2]
QUAIS = sys.argv[3:] or ["parede", "chao", "metal", "s01", "ceu"]
os.makedirs(SAI, exist_ok=True)
rng = np.random.default_rng(7)


def ler(p, n=2048, cor=False):
    i = cv2.imdecode(np.fromfile(os.path.join(D, p), np.uint8), cv2.IMREAD_COLOR if cor else cv2.IMREAD_GRAYSCALE)
    i = cv2.resize(i, (n, n), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
    return i[..., ::-1] if cor else i


def gravar(nome, a):
    a = np.clip(a * 255 + .5, 0, 255).astype(np.uint8)
    if a.ndim == 3: a = a[..., [2, 1, 0, 3]] if a.shape[2] == 4 else a[..., ::-1]
    cv2.imencode(".png", a, [cv2.IMWRITE_PNG_COMPRESSION, 9])[1].tofile(os.path.join(SAI, nome)); print(nome, a.shape)


g = lambda a, s: gaussian_filter(a, s, mode="wrap")
hexa = lambda h: np.array([int(h[i:i+2], 16) / 255 for i in (1, 3, 5)], np.float32)
passo = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def norma(a, s=0):
    """Tira a variação grande (s) e deixa média 0 e desvio 1."""
    if s: a = a - g(a, s)
    return (a - a.mean()) / (a.std() + 1e-6)


def ruido(n, celulas, sem):
    """Ruído suave que se repete sem emenda."""
    r = np.random.default_rng(sem).random((celulas, celulas)).astype(np.float32)
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) * celulas / n
    return map_coordinates(r, [y, x], order=3, mode="grid-wrap")


def tons(t, n, macio=.35):
    """Reduz a n tons, com a borda entre eles um pouco macia (pintura, não foto)."""
    t = np.clip(t, 0, 1) * n; b = np.floor(t); f = t - b
    return (b + passo(.5 - macio, .5 + macio, f)) / n


def rampa(t, cores):
    c = np.stack([hexa(h) for h in cores]); p = np.linspace(0, 1, len(cores))
    return np.stack([np.interp(t, p, c[:, k]) for k in range(3)], -1).astype(np.float32)


def normal(h, forca):
    """Altura -> normal no padrão OpenGL (Y para cima), o da Unity."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * forca; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * forca
    v = np.stack([-dx, dy, np.ones_like(h)], -1); v /= np.linalg.norm(v, axis=-1, keepdims=True)
    return v * .5 + .5


def dist_linha(n, partes, eixo):
    """Distância em pixels até a junta mais próxima."""
    p = n / partes; c = np.arange(n, dtype=np.float32) % p; d = np.minimum(c, p - c)
    return np.broadcast_to(d[None, :] if eixo == 0 else d[:, None], (n, n))


if "parede" in QUAIS:                                  # 10 m por repetição, formas de 5 m
    n = 2048
    dsp = ler("dl_concrete_wall_008/Displacement.jpg"); foto = ler("dl_concrete_wall_008/Diffuse.jpg")
    # as juntas da foto vão para 0 e 5 m
    px = lambda e: int(np.argmin(sum(np.roll(g(foto, 1.5).mean(e), k)[:n//2] for k in (0, n//2))))
    ox, oy = px(0), px(1); print("juntas da foto", ox, oy)
    foto, dsp = [np.roll(a, (-oy, -ox), (0, 1)) for a in (foto, dsp)]
    manchas = norma(gaussian_filter(ler("dl_concrete_wall_006/Diffuse.jpg"), (40, 5), mode="wrap"), 260)
    fino = norma(median_filter(g(foto, 2.2), 9, mode="wrap"), 120)
    nuvem = norma(ruido(n, 5, 3) + .6 * ruido(n, 11, 4))
    t = .52 + .085 * np.clip(fino, -2.2, 2.2) + .10 * np.clip(manchas, -2, 2) + .07 * nuvem
    painel = rng.uniform(-.05, .05, (2, 2)); t += np.kron(painel, np.ones((n//2, n//2)))
    t = .8 * tons(t, 6) + .2 * t
    cor = rampa(t, ["#425A5D", "#4B6467", "#546D70", "#5D777A"])
    j = np.minimum(dist_linha(n, 2, 0), dist_linha(n, 2, 1))
    cor *= (1 - .34 * (1 - passo(3, 6, j)))[..., None]
    cor *= (1 + .07 * (1 - passo(0, 4, np.abs(j - 9))))[..., None]      # filete claro ao lado da junta
    gravar("Patio_Concreto_Cor.png", cor)
    h = .5 * g(norma(dsp, 60), 1.6) * .25 - 2.2 * (1 - passo(2, 8, j))
    gravar("Patio_Concreto_Normal.png", normal(g(h, .8), .9))

if "chao" in QUAIS:                                    # 32 m por repetição, placas de 4 m
    n = 2048; pl = 8
    azul = lambda a, v: np.tile(cv2.resize(a, (n // v, n // v), interpolation=cv2.INTER_AREA), (v, v))
    gasto = norma(azul(ler("dl_brushed_concrete/Diffuse.jpg"), 2), 80)
    risco = norma(azul(g(ler("dl_concrete_floor_worn_001/Diffuse.jpg"), 2), 4), 40)
    alt = azul(ler("dl_cracked_concrete/Displacement.jpg"), 2)
    fundo = g(alt, 16) - median_filter(g(alt, 1.2), 5, mode="wrap"); q = np.quantile(fundo, .95)
    fenda = passo(q * .8, q * 1.3, fundo)
    onde = passo(.64, .74, .75 * ruido(n, 7, 21) + .25 * ruido(n, 17, 22) + .07)
    fenda = fenda * onde
    j = np.minimum(dist_linha(n, pl, 0), dist_linha(n, pl, 1))
    junta = 1 - passo(1.0, 2.8, j)
    nuvem = norma(ruido(n, 4, 31) + .5 * ruido(n, 9, 32))
    placa = np.kron(rng.uniform(-.13, .13, (pl, pl)), np.ones((n // pl, n // pl)))
    t = .52 + .05 * np.clip(median_filter(gasto, 7, mode="wrap"), -2, 2) + .02 * np.clip(risco, -2, 2) + .08 * nuvem + placa
    t = .7 * tons(t, 6) + .3 * t
    cor = rampa(t, ["#5E7274", "#667B7D", "#6E8385", "#768B8D"])
    # água: manchas grandes, com a borda quebrada e presa às fendas e juntas
    a = .62 * ruido(n, 5, 44) + .26 * ruido(n, 13, 45) + .12 * ruido(n, 37, 46) + .05 * junta + .05 * fenda - .03 * passo(0, 30, j)
    lim = np.quantile(a, .87)
    agua, molhado = passo(lim - .004, lim + .010, a), passo(lim - .055, lim + .01, a)
    cor *= (1 - .30 * junta)[..., None]; cor *= (1 - .20 * fenda)[..., None]
    cor *= (1 - .13 * tons(molhado, 2, .3))[..., None]
    cor = cor * (1 - agua[..., None]) + agua[..., None] * (.35 * cor + .65 * hexa("#3E5358"))
    gravar("Patio_Chao_Cor.png", cor)
    h = .10 * g(gasto, 1.2) - 1.5 * junta - 1.7 * g(fenda, .7)
    gravar("Patio_Chao_Normal.png", normal(h * (1 - .97 * agua), .8))
    ao = 1 - .45 * np.maximum(junta, fenda) * (1 - agua)
    liso = .16 + .22 * molhado * (1 - agua) + (.93 - .16) * agua
    gravar("Patio_Chao_Poca.png", np.stack([np.zeros_like(ao), ao, agua, liso], -1))

if "metal" in QUAIS:                                   # 4 m por repetição
    n = 1024
    f = norma(median_filter(g(ler("dl_blue_metal_plate/Diffuse.jpg", n), 1.6), 7, mode="wrap"), 90)
    esc = norma(gaussian_filter(ler("dl_concrete_wall_006/Diffuse.jpg", n), (30, 4), mode="wrap"), 120)
    t = .5 + .08 * np.clip(f, -2.2, 2.2) + .09 * np.clip(esc, -2, 2)
    gravar("Patio_Metal_Cor.png", rampa(.8 * tons(t, 5) + .2 * t, ["#202D31", "#28373C", "#304147", "#3A4D53"]))

if "s01" in QUAIS:                                     # placa de 12 x 6 m, com transparência
    W, H, e = 1024, 512, 4
    m = np.zeros((H * e, W * e), np.uint8); L = 62 * e
    P = lambda x, y: (int(x * e), int(y * e))
    def curva(pts, fech=False):
        cv2.polylines(m, [np.array([P(*p) for p in pts], np.int32)], fech, 255, L, cv2.LINE_AA)
    arco = lambda cx, cy, rx, ry, a, b: [(cx + rx * np.cos(np.radians(k)), cy + ry * np.sin(np.radians(k))) for k in np.linspace(a, b, 24)]
    x0, x1, y0, y1, r = 130, 290, 85, 427, 60; ym = (y0 + y1) / 2
    curva(arco(x1 - r, y0 + r, r, r, 0, -90) + arco(x0 + r, y0 + r, r, r, -90, -180) + arco(x0 + r, ym - r, r, r, 180, 90)
          + arco(x1 - r, ym + r, r, r, -90, 0) + arco(x1 - r, y1 - r, r, r, 0, 90) + arco(x0 + r, y1 - r, r, r, 90, 180))
    x0, x1 = 430, 590; r = 70
    curva(arco(x1 - r, y0 + r, r, r, 0, -90) + arco(x0 + r, y0 + r, r, r, -90, -180) + arco(x0 + r, y1 - r, r, r, 180, 90) + arco(x1 - r, y1 - r, r, r, 90, 0), True)
    cv2.fillPoly(m, [np.array([P(*p) for p in [(800, 54), (862, 54), (862, 458), (800, 458)]], np.int32)], 255)
    cv2.fillPoly(m, [np.array([P(*p) for p in [(800, 54), (800, 130), (735, 165), (735, 105)]], np.int32)], 255)
    for x in (210, 510): cv2.rectangle(m, P(x - 9, 0), P(x + 9, 512), 0, -1)            # pontes do estêncil
    cv2.rectangle(m, P(700, 247), P(900, 265), 0, -1)
    m = cv2.resize(m, (W, H), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
    c = lambda p: cv2.resize(ler(p), (W, W), interpolation=cv2.INTER_AREA)[:H]
    gasto = norma(g(c("dl_concrete_wall_006/Diffuse.jpg"), 1.4), 60) + .7 * norma(c("dl_brushed_concrete/Diffuse.jpg"), 30)
    falha = passo(1.15, 1.75, gasto + .55 * norma(ruido(W, 6, 9)[:H]))
    fendas = ler("dl_cracked_concrete/Displacement.jpg", W)[:H]; falha = np.maximum(falha, passo(.05, .10, g(fendas, 9) - fendas))
    alfa = m * (1 - .85 * falha) * .86
    gravar("Patio_S01.png", np.dstack([np.broadcast_to(hexa("#B4C3C1"), (H, W, 3)), alfa]))

if "ceu" in QUAIS:
    # A outra face da colônia vista do chão de um cilindro (raio 1, eixo em Z da Unity).
    # Orientação do shader Skybox/Panoramic: centro da imagem = +X, um quarto = +Z.
    ss = 2; W, H = 4096 * ss, 2048 * ss
    fac = [ler(f"dl_{a}/{a}_1K-JPG_Emission.jpg", 512, True) for a in ("Facade012", "Facade013", "Facade010", "Facade015")]
    fac = [np.clip(f / np.quantile(f.max(-1), .985), 0, 1) for f in fac]; fac[2] = fac[2] * .45                  # a fachada 010 é clara demais
    mips = [[cv2.resize(f, (k, k), interpolation=cv2.INTER_AREA) * m for f in fac] for k, m in ((512, 1), (256, 1.15), (128, 1.35), (64, 1.6), (32, 1.8))]
    dens = np.clip(.5 + .33 * norma(ruido(1024, 9, 71) + .5 * ruido(1024, 27, 72)), 0, 1)
    CEL, OBS = np.radians(12.), .985; saida = np.zeros((2048, 4096, 3), np.float32)
    faixa = 128 * ss
    for y0 in range(0, H, faixa):
        y, x = np.mgrid[y0:y0 + faixa, 0:W].astype(np.float32)
        lon = (.5 - (x + .5) / W) * 2 * np.pi; lat = (.5 - (y + .5) / H) * np.pi
        dx, dy, dz = np.cos(lat) * np.cos(lon), np.sin(lat), np.cos(lat) * np.sin(lon)
        A = np.maximum(dx * dx + dy * dy, 1e-6)
        T = (OBS * dy + np.sqrt((OBS * dy) ** 2 + A * (1 - OBS ** 2))) / A
        ang, zz = np.arctan2(T * dx, -OBS + T * dy), T * dz
        neb = np.exp(-(np.maximum(T - 1.2, 0) / 3.4) ** 1.2)                 # névoa com a distância
        inc = np.maximum((T * dx) * dx + (-OBS + T * dy) * dy, .05)          # face vista de lado
        pix = T * (np.pi / H) / np.maximum(inc, .08)                          # tamanho do pixel na parede
        def linhas(p, larg, forca):
            r = 0
            for c, afin in ((ang, T * np.pi / H / inc), (zz, T * np.pi / H / inc)):
                d = np.abs((c / p + .5) % 1 - .5) * p; l = np.maximum(larg, 1.1 * afin)
                r = np.maximum(r, np.exp(-(d / l) ** 2) * larg / l + .30 * np.exp(-d / (larg * 4)) * np.minimum(1, larg * 4 / l))
            return r * forca
        u, v = ang / CEL, zz / CEL; cu, cv = np.floor(u).astype(int), np.floor(v).astype(int)
        esc = ((cu * 73856093) ^ (cv * 19349663)) & 1023; qual = esc % 4
        fu, fv = u - cu, v - cv; vira = (esc >> 4) & 1; fu, fv = np.where(vira, fv, fu), np.where(vira, fu, fv)
        niv = np.clip(np.round(np.log2(np.maximum(pix / CEL * 512, 1))), 0, 4).astype(int)
        luz = np.zeros(dx.shape + (3,), np.float32)
        for k in range(5):
            for q in range(4):
                s = (niv == k) & (qual == q)
                if s.any():
                    f = mips[k][q]; r = f.shape[0]; luz[s] = f[(fv[s] * r).astype(int) % r, (fu[s] * r).astype(int) % r]
        den = map_coordinates(dens, [(zz / (2 * np.pi) * 1024 * 1.3) % 1024, (ang / (2 * np.pi) * 1024) % 1024], order=1, mode="grid-wrap")
        luz = luz.mean(-1, keepdims=True) * .55 * hexa("#BFE9E6") + luz * .45 * hexa("#FFF0D8")   # quase tudo frio, um pouco de âmbar
        quadra = passo(.03, .07, np.minimum(np.minimum(fu, 1 - fu), np.minimum(fv, 1 - fv)))
        base = rampa(np.clip(.30 + .5 * den, 0, 1), ["#0E2F3A", "#1A4C59", "#2A6774"])
        c = base + luz * (.18 + .85 * den)[..., None] * quadra[..., None] * 1.05
        c += linhas(CEL, .0038, .68)[..., None] * hexa("#8FEAF0") + linhas(CEL / 4, .0016, .20)[..., None] * hexa("#6FCBD6")
        nb = hexa("#6FA3AC") * (.80 + .2 * neb[..., None])
        c = c * neb[..., None] + nb * (1 - neb[..., None])
        hor = passo(np.radians(17), np.radians(-1), lat)[..., None] * .85     # neblina junto ao horizonte
        c = c * (1 - hor) + hexa("#6B949B") * hor
        baixo = passo(np.radians(0), np.radians(-14), lat)[..., None]; c = c * (1 - baixo) + hexa("#4E6B70") * baixo
        saida[y0 // ss:(y0 + faixa) // ss] = cv2.resize(np.clip(c, 0, 1.2).astype(np.float32), (4096, faixa // ss), interpolation=cv2.INTER_AREA)
    gravar("Patio_Ceu.png", saida)
