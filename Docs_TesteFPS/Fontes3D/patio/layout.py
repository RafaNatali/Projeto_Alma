# Monta e confere o layout.json da arena S01. uso: python -I layout.py PASTA_DE_SAIDA
# Coordenadas da Unity. rotY em graus (positivo gira +Z para +X). A caixa de colisão é local ao modelo.
import json, math, os, sys
CX = {"Bloco_8": ([8, 8, 8], [0, 4, 0]), "Bloco_4": ([10, 4, 8], [0, 2, 0]), "Cobertura": ([6.1, 1.45, 1.5], [0, .725, 0]),
      "Conteiner": ([8.6, 4.2, 4.2], [0, 2.1, 0]), "Pilar": ([3.2, 14, 3.2], [0, 7, 0]), "Canto": ([6, 26, 6], [0, 13, 0]),
      "Viga": ([32, 2.1, 3], [0, 1.05, 0]), "Piso": ([200, 1, 200], [0, -.5, 0])}
for p in "ABC": CX["Parede_" + p] = ([20, 24, 4], [0, 12, -2])
CX["Parede_Porta"] = CX["Parede_A"]
itens = []
def por(m, x, y, z, r=0, col=True):
    t, c = CX.get(m, (None, None)) if col else (None, None)
    itens.append({"modelo": "Patio_" + m, "pos": [round(x, 3), round(y, 3), round(z, 3)], "rotY": r % 360, "escala": 1,
                  "colisor": "caixa" if t else "nenhum", "tamanhoCaixa": t or [0, 0, 0], "centroCaixa": c or [0, 0, 0]})
def local(x, z, r, dx, dz):                 # ponto (dx, dz) do modelo -> mundo
    a = math.radians(r); return x + dx*math.cos(a) + dz*math.sin(a), z - dx*math.sin(a) + dz*math.cos(a)

por("Piso", 0, 0, 0)
# ---- perímetro: N olha para -Z, S para +Z, L para -X, O para +X. "*" = número S01, "|" = canos
lados = {"N": (180, "C| B A* Porta A B C A|"), "S": (0, "A C| B Porta C A B C"), "L": (270, "B A C Porta| B C| A B"), "O": (90, "C B A* C Porta B A| C|")}
for l, (r, seq) in lados.items():
    for i, p in enumerate(seq.split()):
        k = -70 + 20*i; x, z = {"N": (k, 80), "S": (k, -80), "L": (80, k), "O": (-80, k)}[l]
        n = p.strip("*|"); por("Parede_" + n, x, 0, z, r)
        if "*" in p: q = local(x, z, r, .85, -.80); por("Numero_S01", q[0], 13.1, q[1], r)
        if "|" in p: q = local(x, z, r, 5.2 if n == "A" else 3.4 if n == "C" else 7, -1.25); por("Canos", q[0], 0, q[1], r)
for sx in (1, -1):
    for sz in (1, -1): por("Canto", 82*sx, 0, 82*sz); por("Cabos", 71*sx, 21.5, 71*sz, 45 if sx*sz > 0 else 315, False)
# ---- dois pórticos (pilares contam como obstáculo; a viga passa a 14 m)
for cx, cz, r in ((0, 27, 0), (47, -57, 0)):
    for s in (-14, 14): q = local(cx, cz, r, s, 0); por("Pilar", q[0], 0, q[1], r)
    por("Viga", cx, 14, cz, r); por("Cabos", cx, 13.8, cz, r, False)
# ---- blocos, contêineres e coberturas
for m, x, z, r in [("Bloco_8", -43, 38, 0), ("Bloco_8", 45, -24, 90), ("Bloco_8", -16, -52, 0),
                   ("Bloco_4", 40, 41, 0), ("Bloco_4", -55, -8, 90), ("Bloco_4", 14, -33, 0), ("Bloco_4", -42, -45, 0), ("Bloco_4", 8, 58, 90),
                   ("Conteiner", -20, 60, 25), ("Conteiner", 59, 14, 100), ("Conteiner", 8, -60, 80),
                   ("Cobertura", 27, 5, 70), ("Cobertura", -27, 10, 330), ("Cobertura", -17, -25, 20), ("Cobertura", -59, 60, 45), ("Cobertura", 62, -5, 0), ("Cobertura", -62, -30, 60)]:
    por(m, x, 0, z, r)
for x, z, r in ((-73, 20, 80), (30, 75, 10), (74, -44, 260), (-30, -75, 190), (75, 60, 120)): por("Entulho", x, 0, z, r)
# ---- torres atrás das paredes, só para a silhueta (o pé fica escondido)
for x, y, z in ((-34, 9, 90), (-27, 4, 92), (22, 6, 91), (58, 12, 93), (90, 7, 38), (91, 13, 31), (92, 5, -30), (-90, 10, 44), (-92, 5, -12), (-91, 14, -19), (-40, 7, -91), (12, 12, -92), (19, 5, -90), (54, 8, -91)): por("Canto", x, y, z, 0, False)

# ---- conferência das regras
def cantos(i):
    t, c = i["tamanhoCaixa"], i["centroCaixa"]; x, _, z = i["pos"]
    return [local(x, z, i["rotY"], c[0] + a*t[0]/2, c[2] + b*t[2]/2) for a, b in ((1, 1), (1, -1), (-1, -1), (-1, 1))]
def pseg(p, a, b):
    dx, dz = b[0]-a[0], b[1]-a[1]; t = max(0, min(1, ((p[0]-a[0])*dx + (p[1]-a[1])*dz) / (dx*dx + dz*dz))); return math.dist(p, (a[0]+t*dx, a[1]+t*dz))
def dist(A, B): return min(min(pseg(p, Q[k], Q[(k+1) % 4]) for p in P for k in range(4)) for P, Q in ((A, B), (B, A)))
ob = [i for i in itens if i["colisor"] == "caixa" and i["pos"][1] < 1 and max(abs(i["pos"][0]), abs(i["pos"][2])) < 79 and "Piso" not in i["modelo"]]
print("obstáculos na área:", len(ob), "| itens:", len(itens)); ruim = 0; menor = 99
for a, i in enumerate(ob):
    Q = cantos(i); d0 = min(pseg((0, 0), Q[k], Q[(k+1) % 4]) for k in range(4)); par = 80 - max(max(abs(p[0]), abs(p[1])) for p in Q)
    v = [("nascimento", d0, 15), ("parede", par, 12)] + [(j["modelo"] + str(j["pos"]), dist(Q, cantos(j)), 12) for j in ob[a+1:]]
    for n, d, lim in v:
        if n != "nascimento": menor = min(menor, d)
        if d < lim: ruim += 1; print(f"  FORA DA REGRA {i['modelo']}{i['pos']} x {n}: {d:.1f} < {lim}")
print("menor corredor: %.1f m | problemas: %d" % (menor, ruim))
s = "[\n" + ",\n".join("  " + json.dumps(i, ensure_ascii=False) for i in itens) + "\n]\n"
open(os.path.join(sys.argv[1], "layout.json"), "w", encoding="utf-8", newline="\n").write(s)
sys.exit(bool(ruim))
