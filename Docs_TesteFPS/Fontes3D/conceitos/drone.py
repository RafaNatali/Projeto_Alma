# Drone de treino da prancha C20: corpo pequeno, quatro hélices em anéis, garras e um olho vermelho.
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base import *
bpy.ops.wm.read_factory_settings(use_empty=True)
CA = material("Alvo_Casco", (.055, .085, .10), 2); JU = material("Alvo_Junta", (.012, .016, .02), 2); PL = material("Alvo_Placa", (.11, .15, .17), 2); VI = material("Alvo_Visor", (1, .12, .05), 1, 5); VM = material("Alvo_Marca", (.35, .05, .035), 2)
m = Modulo("Treino_Drone")
m.casco([(sx*x, y, z) for x, y, z in ((.3, .2, .42), (.42, .0, .5), (.26, -.24, .4), (.32, .22, -.42), (.42, 0, -.55), (.26, -.22, -.42)) for sx in (1, -1)], CA)
m.casco([(sx*x, y, z) for x, y, z in ((.22, .2, .28), (.16, .32, .1), (.16, .3, -.3), (.24, .2, -.4)) for sx in (1, -1)], PL)
cilindro(m, .17, .15, 0, .12, JU, 14, (0, -.04, .47), rot(90, 0, 0)); cilindro(m, .11, .07, .12, .16, VI, 14, (0, -.04, .47), rot(90, 0, 0))
for sx in (1, -1):
    for sz in (1, -1):
        c = (sx*.98, .22, sz*.78); barra(m, (sx*.3, .08, sz*.3), (c[0], .16, c[2]), .11, CA); cilindro(m, .11, .09, 0, .16, JU, 10, (c[0], .12, c[2]))
        anel(m, .5, .57, .16, .27, PL, 24, em=(c[0], 0, c[2])); m.bloco((c[0] - .5, c[0] + .5), (.25, .27), (c[2] - .05, c[2] + .05), JU, 0, ()); m.bloco((c[0] - .05, c[0] + .05), (.25, .27), (c[2] - .5, c[2] + .5), JU, 0, ())
        m.bloco((c[0] + sx*.42, c[0] + sx*.6), (.18, .25), (c[2] - .08, c[2] + .08), VM, 0, ())
    m.tubo([(sx*.24, -.16, .1), (sx*.42, -.42, .14), (sx*.36, -.66, .2)], .05, 6, JU); m.tubo([(sx*.24, -.16, -.2), (sx*.42, -.42, -.24), (sx*.36, -.66, -.3)], .05, 6, JU); m.bloco((sx*.36 - .05, sx*.36 + .05), (-.7, -.62), (-.42, .34), PL, .02, ())
o = m.malha(); exportar(o); medir(o); CORES.update({"Alvo_Casco": (.12, .17, .2), "Alvo_Placa": (.2, .26, .3)}); ver([o], AQUI + "/ver/drone.png", (2, 1.2, 3), (0, 0, 0), 40, (900, 600), (45, 0, 160), 3, 1)
