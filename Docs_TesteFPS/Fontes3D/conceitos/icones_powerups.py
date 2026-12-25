# Ícones dos 22 powerups novos e das 5 habilidades de mísseis: silhuetas brancas de 256x256 desenhadas por conta, sem imagem de fora.
# blender -b -P icones_powerups.py
import bpy, os, math, numpy as np
SAI = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "TesteFPS", "UI", "Icones"))
N = 1024; Yg, Xg = np.mgrid[0:N, 0:N]; X = (Xg + .5)/N*2 - 1; Y = 1 - (Yg + .5)/N*2


class I:
    """Tela de -1 a 1. cor 1 pinta, cor 0 apaga."""
    def __init__(s): s.m = np.zeros((N, N), bool)
    def p(s, d, c=1): s.m[d] = bool(c); return s
    def circ(s, x, y, r, c=1): return s.p(np.hypot(X-x, Y-y) < r, c)
    def aro(s, x, y, r, e, a0=-180, a1=180, c=1): t = np.degrees(np.arctan2(Y-y, X-x)); return s.p((abs(np.hypot(X-x, Y-y) - r) < e/2) & (((t - a0) % 360) <= a1 - a0), c)
    def pol(s, pts, c=1):
        d = np.zeros((N, N), bool); n = len(pts)
        for i in range(n):
            (x0, y0), (x1, y1) = pts[i], pts[(i+1) % n]
            if y0 == y1: continue
            d ^= ((y0 > Y) != (y1 > Y)) & (X < (x1-x0)*(Y-y0)/(y1-y0) + x0)
        return s.p(d, c)
    def lin(s, a, b, e, c=1, ponta=True):
        a, b = np.array(a, float), np.array(b, float); v = b - a; L = v @ v; t = ((X-a[0])*v[0] + (Y-a[1])*v[1])/L; f = np.clip(t, 0, 1); d = np.hypot(X - a[0] - f*v[0], Y - a[1] - f*v[1]) < e/2; return s.p(d if ponta else d & (t >= 0) & (t <= 1), c)
    def cam(s, pts, e, c=1): [s.lin(a, b, e, c) for a, b in zip(pts, pts[1:])]; return s
    def ret(s, x0, y0, x1, y1, c=1): return s.p((X > x0) & (X < x1) & (Y > y0) & (Y < y1), c)
    def seta(s, a, b, e, h=.2):
        a, b = np.array(a, float), np.array(b, float); d = (b-a)/np.linalg.norm(b-a); n = np.array((-d[1], d[0])); s.lin(a, b - d*h*.8, e, 1, False); return s.pol([tuple(b), tuple(b - d*h*1.2 + n*h*.8), tuple(b - d*h*1.2 - n*h*.8)])
    def bala(s, x, y, w, h): s.p((abs(X-x) < w) & (Y > y - h) & (Y < y + h*.25)); s.p((Y >= y + h*.25) & (abs(X-x) < w*np.sqrt(np.clip(1 - ((Y - y - h*.25)/(h*.75))**2, 0, 1)))); return s.ret(x - w, y - h*.70, x + w, y - h*.58, 0)
    def raio(s, x, y, k, c=1): return s.pol([(x + a*k, y + b*k) for a, b in ((.15, 1), (-.55, -.12), (-.05, -.12), (-.20, -1), (.55, .20), (.05, .20), (.42, 1))], c)
    def missil(s, x, y, ang, k):
        t = math.radians(ang); d = (math.cos(t), math.sin(t)); n = (-d[1], d[0]); q = lambda u, v: (x + (d[0]*u + n[0]*v)*k, y + (d[1]*u + n[1]*v)*k)
        s.pol([q(1, 0), q(.72, .17), q(.45, .22), q(-.55, .22), q(-.55, -.22), q(.45, -.22), q(.72, -.17)]); [s.pol([q(-.15, v*.22), q(-.55, v*.60), q(-.80, v*.60), q(-.60, v*.22)]) for v in (1, -1)]; s.pol([q(-.62, .16), q(-1, 0), q(-.62, -.16)]); return s.lin(q(.40, .24), q(.40, -.24), .06*k/.8, 0)


D = {}
def ic(f): D[f.__name__] = f; return f
@ic
def P_Lubrificante(i): i.pol([(.25, .92), (-.14, .16), (.64, .16)]); i.circ(.25, -.10, .43); i.aro(.25, -.10, .28, .08, 180, 260, 0); [i.lin((-.9 + k*.12, .30 - k*.36), (-.36, .30 - k*.36), .12) for k in range(3)]
@ic
def P_BateriaDeBolso(i): i.ret(-.50, -.88, .50, .66); i.ret(-.22, .66, .22, .88); i.raio(0, -.10, .56, 0)
@ic
def P_LenteDeAumento(i): i.lin((.18, -.18), (.78, -.78), .26); i.circ(-.18, .20, .66); i.circ(-.18, .20, .50, 0); i.lin((-.18, .52), (-.18, -.12), .09); i.lin((-.50, .20), (.14, .20), .09)
@ic
def P_SucataBoa(i):
    for k in range(8): a = k*math.pi/4; i.lin((-.25, .22), (-.25 + math.cos(a)*.62, .22 + math.sin(a)*.62), .20, 1, False)
    i.circ(-.25, .22, .48); i.circ(-.25, .22, .20, 0); q = lambda r: [(.48 + r*math.cos(k*math.pi/3), -.48 + r*math.sin(k*math.pi/3)) for k in range(6)]; i.pol(q(.50), 0); i.pol(q(.42)); i.circ(.48, -.48, .19, 0)
@ic
def P_PolvoraSeca(i): i.circ(-.16, -.22, .62); i.lin((.18, .24), (.32, .40), .28); i.cam([(.32, .40), (.46, .60), (.62, .62)], .09); [i.lin((.70 + .10*math.cos(a), .66 + .10*math.sin(a)), (.70 + .25*math.cos(a), .66 + .25*math.sin(a)), .07) for a in [k*math.pi/4 for k in range(8)]]; i.aro(-.16, -.22, .42, .09, 110, 190, 0)
@ic
def P_GatilhoDuplo(i): i.bala(-.38, 0, .28, .85); i.bala(.38, 0, .28, .85)
@ic
def P_Elastico(i): i.lin((-.92, -.80), (.92, -.80), .14); i.cam([(-.85, .55), (-.40, -.55), (.05, .35)], .13); i.seta((.02, .30), (.10, .35), .01, .01); i.cam([(.05, .35), (.36, -.55)], .13); i.seta((.36, -.55), (.80, .80), .13, .26)
@ic
def P_CascaGrossa(i):
    e = lambda k: [(-.74*k, .62*k), (0, .90*k), (.74*k, .62*k), (.66*k, -.20*k), (0, -.92*k), (-.66*k, -.20*k)]
    i.pol(e(1)); i.pol(e(.80), 0); i.pol(e(.68)); i.pol(e(.46), 0); i.pol(e(.34))
@ic
def P_ImaPotente(i): i.aro(0, -.12, .50, .34, 180, 360); i.ret(-.67, -.14, -.33, .40); i.ret(.33, -.14, .67, .40); i.ret(-.7, .40, .7, .50, 0); i.ret(-.67, .50, -.33, .70); i.ret(.33, .50, .67, .70); [i.lin((s*.50 + d, .78), (s*.50 + d*1.6, .94), .06) for s in (1, -1) for d in (-.16, 0, .16)]
@ic
def P_Refluxo(i):
    for k in range(6):
        a = k*math.pi/3 + math.pi/6; u = np.array((math.cos(a), math.sin(a))); i.lin((0, 0), u*.88, .12)
        for s in (1, -1): b = a + s*math.pi/4; [i.lin(u*r, u*r + np.array((math.cos(b), math.sin(b)))*l, .10) for r, l in ((.38, .24), (.60, .22))]
@ic
def P_OndaDeChoque(i): i.circ(0, 0, .18); i.aro(0, 0, .40, .12); i.aro(0, 0, .82, .14, 22, 68); i.aro(0, 0, .82, .14, 112, 158); i.aro(0, 0, .82, .14, 202, 248); i.aro(0, 0, .82, .14, 292, 338); [i.seta((.52*x, .52*y), (.94*x, .94*y), .11, .18) for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1))]
@ic
def P_TempoMorto(i): i.ret(-.62, .72, .62, .90); i.ret(-.62, -.90, .62, -.72); i.pol([(-.50, .72), (.50, .72), (.50, .50), (.08, 0), (.50, -.50), (.50, -.72), (-.50, -.72), (-.50, -.50), (-.08, 0), (-.50, .50)]); i.pol([(-.36, .64), (.36, .64), (.30, .40), (-.30, .40)], 0); i.pol([(-.32, -.40), (0, -.10), (.32, -.40), (.30, -.50), (0, -.24), (-.30, -.50)], 0)
@ic
def P_SalvaExtra(i): i.missil(-.16, -.16, 45, .95); i.ret(.36, -.62, .92, -.46); i.ret(.56, -.82, .72, -.26)
@ic
def P_RedomaCortaBalas(i): i.p((np.hypot(X, Y + .55) < .92) & (Y > -.55)); i.p((np.hypot(X, Y + .55) < .74) & (Y > -.55), 0); i.ret(-.96, -.72, .96, -.55); i.pol([(-.16, -.55), (.16, -.55), (.10, -.05), (-.10, -.05)]); i.circ(0, .02, .15); [i.lin((x*1.0, y), (x*1.3, y + .24), .10) for x, y in ((-.62, .42), (.62, .42))]; i.lin((0, .60), (0, .90), .10)
@ic
def P_ChuvaDeMorteiros(i):
    for x, y in ((-.55, .10), (0, .42), (.55, .10)): i.p(np.hypot((X-x)/.20, (Y-y)/.30) < 1); i.pol([(x - .20, y + .46), (x + .20, y + .46), (x + .06, y + .18), (x - .06, y + .18)])
    i.ret(-.92, -.88, .92, -.74); [i.pol([(x - .20, -.74), (x, -.32), (x + .20, -.74)]) for x in (-.55, 0, .55)]
@ic
def P_Adrenalina(i): i.circ(-.38, .28, .46); i.circ(.38, .28, .46); i.pol([(-.80, .10), (.80, .10), (0, -.90)]); i.cam([(-.95, .02), (-.34, .02), (-.16, .46), (.10, -.42), (.28, .02), (.95, .02)], .13, 0)
@ic
def P_OficinaDeCampo(i): i.lin((-.55, -.55), (.40, .40), .26); i.circ(.52, .52, .40); i.pol([(.46, .46), (.62, 1.1), (1.1, .62)], 0); i.circ(-.58, -.58, .32); i.circ(-.58, -.58, .13, 0)
@ic
def P_TrevoDeMetal(i):
    for a in range(4): t = math.radians(45 + 90*a); u = np.array((math.cos(t), math.sin(t))); v = np.array((-u[1], u[0])); i.circ(*(u*.50 + v*.19 + (0, .12)), .28); i.circ(*(u*.50 - v*.19 + (0, .12)), .28); i.pol([(0, .12), tuple(u*.62 + v*.43 + (0, .12)), tuple(u*.62 - v*.43 + (0, .12))])
    i.lin((0, .12), (0, -.0), .06, 0); i.cam([(0, -.05), (.06, -.50), (.26, -.92)], .13); [i.lin((0, .12), (.55*x, .12 + .55*y), .05, 0) for x, y in ((1, 1), (-1, 1), (1, -1), (-1, -1))]
@ic
def P_Tempestade(i): i.circ(-.42, .38, .36); i.circ(.05, .54, .40); i.circ(.48, .34, .32); i.ret(-.44, .02, .50, .40); i.raio(-.42, -.46, .42); i.raio(.10, -.38, .50); i.raio(.60, -.46, .40)
@ic
def P_BuracoNegro(i): i.p((np.hypot(X*.9 + Y*.25, (Y - X*.28)*3.0) < .92)); i.p((np.hypot(X*.9 + Y*.25, (Y - X*.28)*3.6) < .70), 0); i.circ(0, 0, .50); i.circ(0, 0, .38, 0); i.p((np.hypot(X*.9 + Y*.25, (Y - X*.28)*3.0) < .92) & (np.hypot(X*.9 + Y*.25, (Y - X*.28)*3.6) > .70) & (Y - X*.28 < 0)); i.circ(-.60, .70, .07); i.circ(.66, -.62, .07); i.circ(.72, .72, .05)
@ic
def P_PacoteDuplo(i):
    for x, y, s in ((.30, .34, .54), (-.28, -.30, .60)): i.ret(x - s - .06, y - s*.9 - .06, x + s + .06, y + s*.9 + .06, 0); i.ret(x - s, y - s*.9, x + s, y + s*.9); i.ret(x - s, y + s*.34, x + s, y + s*.44, 0); i.ret(x - s*.18, y + s*.10, x + s*.18, y + s*.60, 0); i.ret(x - s*.10, y + s*.18, x + s*.10, y + s*.52)
@ic
def P_Frenesi(i): [i.pol([(-.95 + k*.46, .90 - k*.06), (-.61 + k*.46, .20), (-.49 + k*.46, -.90 + k*.10), (-.75 + k*.46, .10)]) for k in range(4)]
@ic
def M_Torpedo(i): i.missil(.04, .04, 45, 1.08)
@ic
def M_Chuva(i): [i.aro(x - .30, .10, .30, .11, 20, 180) for x in (-.30, .25, .80)]; [i.missil(x, -.42, -90, .46) for x in (-.36, .19, .74)]; i.lin((-.94, -.92), (.94, -.92), .10)
@ic
def M_Fragmentacao(i): i.missil(-.52, -.52, 45, .52); [i.missil(-.05 + .62*math.cos(math.radians(a)), -.05 + .62*math.sin(math.radians(a)), a, .34) for a in (-30, 8, 45, 82, 120)]
@ic
def M_Plasma(i): i.circ(0, 0, .40); i.circ(.10, .10, .16, 0); i.aro(0, 0, .62, .10, 15, 105); i.aro(0, 0, .62, .10, 135, 225); i.aro(0, 0, .62, .10, 255, 345); i.aro(0, 0, .84, .08, 60, 160); i.aro(0, 0, .84, .08, 180, 280); i.aro(0, 0, .84, .08, 300, 400)
@ic
def M_Supressao(i): i.aro(0, 0, .80, .14); i.raio(0, 0, .62); [i.lin((x*.62, y*.62), (x*.98, y*.98), .13) for x, y in ((1, 0), (-1, 0))]


for n, f in D.items():
    i = I(); f(i); a = np.ones((256, 256, 4), np.float32); a[..., 3] = i.m.reshape(256, 4, 256, 4).mean((1, 3))[::-1]; im = bpy.data.images.new(n, 256, 256, alpha=True); im.pixels = a.ravel(); im.filepath_raw = os.path.join(SAI, n + ".png"); im.file_format = "PNG"; im.save()
print("ICONES", len(D))
