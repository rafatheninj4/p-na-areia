"""
Modelos do cenário do Pé na Areia, 100% por código (nada baixado, nenhuma marca).

Uso:  python Tools/Blender/ambiente/modelos.py [Nome ...]   (python com bpy, ou blender -b --python ... --)
Saída: Assets/Art/Ambiente/Modelos/<Nome>.fbx. O nome do material de cada parte é o nome que o Unity
       procura em Assets/Editor/MateriaisCenario.cs.
Prévia: python Tools/Blender/ambiente/previa.py
"""
import bpy, math, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from malha import Malha, rot, base
from texturas import altura_bola, ruido, suave

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SAIDA = os.path.join(RAIZ, "Assets", "Art", "Ambiente", "Modelos")
Z = np.array([0, 0, 1.0])


# ------------------------------------------------------------------ jogo

def bola():
    """Esfera de cubo com gomos estufados e sulco de costura; UV no atlas 3 x 2 de texturas.bola()."""
    m = Malha(); K = 22; r = .11; mat = "Bola"
    t = np.tan(np.linspace(-math.pi / 4, math.pi / 4, K + 1))
    for k in range(6):
        a, b = np.meshgrid(t, t); o = np.ones_like(a)
        d = np.stack([(o, a, b), (-o, -a, b), (-a, o, b), (a, -o, b), (-b, a, o), (b, a, -o)][k], -1)
        d /= np.linalg.norm(d, axis=-1, keepdims=True); dist, _ = altura_bola(d)
        P = d * (r * (1 - .020 * np.exp(-dist / .045)))[..., None]
        e = .5 / 512; c, l = k % 3, k // 3
        m.grade(P, lambda i, j: ((c + e + (1 - 2 * e) * j / K) / 3, (1 - l + e + (1 - 2 * e) * i / K) / 2), mat)
    return m


def poste_rede():
    """Poste da rede (z = altura): tubo de alumínio, protetor acolchoado com cadarço, catraca, base e tampa."""
    m = Malha(); H = 2.45
    m.giro([(0, -.02), (.16, -.02), (.16, .012), (.15, .02), (.05, .02)], "Metal", 20)
    m.tubo([(0, 0, 0), (0, 0, H)], .045, "Metal", 20)
    m.giro([(.045, H - .05), (.056, H - .045), (.056, H + .005), (.045, H + .022), (0, H + .028)], "Borracha", 20)
    p = [(.050, .10), (.098, .105), (.112, .125)]
    for i in range(7):
        z = .125 + i * .25; p += [(.114, z + .02), (.118, z + .125), (.114, z + .23)]
    p += [(.112, 1.875), (.098, 1.895), (.050, 1.90)]
    m.giro(p, "PadPoste", 24, voltas=2, esc=.36)
    for i in range(7):    # costuras horizontais do acolchoado
        z = .125 + i * .25; m.giro([(.1125, z - .004), (.1175, z), (.1125, z + .004)], "FitaBranca", 24)
    for i in range(12):   # cadarço atrás
        z = .2 + i * .135
        for s in (-1, 1): m.tubo([(s * .022, .1185, z), (-s * .022, .1185, z + .06)], .0035, "FitaBranca", 5)
    m.tubo([(0, -.045, H - .12), (0, -.075, H - .12)], .009, "Metal", 8)
    m.caixa((0, -.075, 2.02), (.07, .055, .11), "Metal", chanfro=.008); m.tubo([(-.055, -.09, 2.02), (.055, -.09, 2.02)], .022, "Metal", 14)
    m.tubo([(.05, -.09, 2.02), (.075, -.10, 2.05), (.075, -.17, 2.16)], .007, "Metal", 8); m.tubo([(.075, -.165, 2.15), (.075, -.20, 2.21)], .013, "Borracha", 10)
    return m


def antena():
    """Antena de fibra: 10 faixas vermelhas e brancas, 1,80 m, com as presilhas (z = 0 na base da rede)."""
    m = Malha(); s = .18
    for i in range(10):
        m.tubo([(0, 0, i * s), (0, 0, (i + 1) * s)], .006, "AntenaVermelha" if i % 2 else "FitaBranca", 10, tampa=False)
    m.giro([(.006, 10 * s), (.007, 10 * s + .004), (0, 10 * s + .010)], "AntenaVermelha", 10)
    for z in (.06, .94): m.caixa((0, 0, z), (.026, .022, .075), "Borracha", chanfro=.004)
    return m


def refletor():
    """Torre de luz da quadra, 9 m: poste cônico, travessa, quatro projetores com aletas e caixa elétrica."""
    m = Malha(); H = 9.0
    m.caixa((0, 0, .10), (.62, .62, .28), "Concreto", chanfro=.03); m.giro([(.17, .24), (.17, .27), (.09, .275)], "MetalPintado", 16)
    for a in range(4): m.tubo([(.13 * math.cos(a * 1.571 + .785), .13 * math.sin(a * 1.571 + .785), z) for z in (.26, .32)], .014, "Metal", 6)
    m.tubo([(0, 0, .27), (0, 0, 3), (0, 0, 6), (0, 0, H)], [.095, .082, .068, .055], "MetalPintado", 16)
    m.caixa((0, -.12, 1.5), (.24, .14, .36), "MetalPintado", chanfro=.012); m.tubo([(0, -.10, 1.32), (0, -.095, .3)], .013, "Borracha", 6)
    m.caixa((0, 0, H - .12), (2.1, .09, .09), "MetalPintado", chanfro=.01); m.caixa((0, 0, H - .62), (1.5, .07, .07), "MetalPintado", chanfro=.01)
    for s in (-1, 1): m.tubo([(0, 0, H - 1.3), (s * .7, 0, H - .64)], .02, "MetalPintado", 6)
    for x, z in ((-.78, H + .12), (-.27, H + .12), (.27, H + .12), (.78, H + .12)):
        R = rot((1, 0, 0), 38); c = np.array([x, -.12, z])
        m.caixa(c, (.40, .10, .32), "MetalPintado", R, .018, mats={"-y": "Lampada"})
        for k in range(7): m.caixa(c + R @ np.array([-.165 + k * .055, .085, 0]), (.010, .075, .27), "Metal", R)
        for q, t in (((0, -.058, .152), (.40, .03, .02)), ((0, -.058, -.152), (.40, .03, .02)), ((.192, -.058, 0), (.02, .03, .32)), ((-.192, -.058, 0), (.02, .03, .32))):
            m.caixa(c + R @ np.array(q), t, "Metal", R)
        for s in (-1, 1): m.caixa(c + np.array([s * .212, .03, -.10]), (.012, .05, .26), "Metal")
    return m


# ------------------------------------------------------------------ vegetação

def coqueiro(seed, H, curva):
    m = Malha(); rng = np.random.default_rng(seed); n = 16; pts, ra = [], []
    for i in range(n + 1):
        t = i / n; pts.append((curva * t ** 1.8 + .05 * math.sin(t * 7 + seed), .12 * math.sin(t * 4 + seed), H * t - .15))
        ra.append(.115 + .05 * (1 - t) + .17 * math.exp(-t * 16) + .006 * (i % 2))
    m.tubo(pts, ra, "Tronco", 12, tampa=False, esc=1.9, voltas=1)
    topo = np.array(pts[-1]) + np.array([0, 0, .05])
    m.giro([(.12, -.35), (.20, -.10), (.19, .12), (.10, .30), (0, .42)], "Bainha", 10, topo)
    nf = 26
    for i in range(nf):
        az = i * 137.5 + rng.uniform(-10, 10); q = i / (nf - 1)      # q=0 novas (em pé), 1 velhas (caídas)
        elev = math.radians(78 - 105 * q ** 1.15 + rng.uniform(-6, 6)); C = (2.9 + 1.0 * math.sin(math.pi * min(1, q + .15))) * rng.uniform(.92, 1.05)
        seg = 9; queda = math.radians(62 + 26 * q); p = topo + np.array([0, 0, .12]); L = []
        a = math.radians(az); h = np.array([math.cos(a), math.sin(a), 0]); lado = np.array([-math.sin(a), math.cos(a), 0]); tw = rng.uniform(-.35, .35)
        for k in range(seg + 1):
            t = k / seg; e = elev - queda * t ** 1.35; d = h * math.cos(e) + Z * math.sin(e); nrm = -h * math.sin(e) + Z * math.cos(e)
            l2 = lado * math.cos(tw * t) + nrm * math.sin(tw * t); n2 = np.cross(d, l2) * (1 if np.cross(d, l2)[2] > 0 or True else -1)
            w = .62; cai = .20 + .38 * q + .18 * t
            L.append([p - l2 * w * .86 - nrm * w * cai * 1.15, p - l2 * w * .48 - nrm * w * cai * .30, p, p + l2 * w * .48 - nrm * w * cai * .30, p + l2 * w * .86 - nrm * w * cai * 1.15])
            p = p + d * (C / seg)
        m.grade(L, lambda i_, j: (i_ / seg, (0, .24, .5, .76, 1)[j]), "FolhaSeca" if q > .93 else "Folha")
    for i in range(9):
        a = i * 2.2 + rng.uniform(0, .5); r = .23 + .05 * rng.random(); c = topo + np.array([r * math.cos(a), r * math.sin(a), -.16 - .16 * rng.random()])
        R = rot((math.cos(a + 1.57), math.sin(a + 1.57), 0), rng.uniform(-25, 25)); s = rng.uniform(.9, 1.12)
        m.giro([(0, -.145 * s), (.07 * s, -.11 * s), (.105 * s, -.02 * s), (.09 * s, .07 * s), (.035 * s, .125 * s), (0, .13 * s)], "Coco", 9, c, R=R)
        m.tubo([topo + np.array([0, 0, .02]), c + np.array([0, 0, .11])], .012, "Bainha", 4, tampa=False)
    return m


def restinga(seed):
    """Moita rasteira de restinga: folhas finas em tufos."""
    m = Malha(); rng = np.random.default_rng(seed)
    for _ in range(230):
        r = .55 * math.sqrt(rng.random()); a = rng.uniform(0, 6.283); p = np.array([r * math.cos(a), r * math.sin(a), -.02])
        h = rng.uniform(.18, .42) * (1.15 - r * .6); b = rng.uniform(0, 6.283); inc = rng.uniform(.1, .55); d = np.array([math.cos(b), math.sin(b), 0]); l = np.array([-d[1], d[0], 0]) * rng.uniform(.005, .010)
        L = [[p + d * inc * h * t ** 2 + Z * h * (t - .25 * t ** 3) - l * (1 - t ** 2), p + d * inc * h * t ** 2 + Z * h * (t - .25 * t ** 3) + l * (1 - t ** 2) + Z * .0001] for t in (0, .5, 1)]
        m.grade(L, lambda i, j: (j, i / 2), "Capim")
    return m


# ------------------------------------------------------------------ coisas de praia

def guarda_sol(fechado=False):
    """Guarda-sol de praia: 8 gomos de lona com barriga entre as varetas, saia, varetas, mastro e parafuso de areia."""
    m = Malha(); g = 8; sub = 6; R, H, F = 1.12, 2.12, .40; n = g * sub; incl = rot((1, .3, 0), 7)
    m.tubo([(0, 0, -.1), (0, 0, H + .02)], .0165, "MetalPintado", 10); m.giro([(.0, H + .10), (.012, H + .08), (.02, H + .03), (.018, H)][::-1], "PlasticoBranco", 10)
    m.giro([(.10, -.03), (.06, .03), (.022, .06), (.022, .32), (.027, .33), (.017, .36)], "PlasticoBranco", 12)
    if fechado:
        an = []
        for i in range(12):
            t = i / 11; an.append([(( .03 + .085 * math.sin(math.pi * t ** .8) ** .8 + .018 * math.cos(g * j * 2 * math.pi / n)) * math.cos(j * 2 * math.pi / n), (.03 + .085 * math.sin(math.pi * t ** .8) ** .8 + .018 * math.cos(g * j * 2 * math.pi / n)) * math.sin(j * 2 * math.pi / n), H - 1.2 + 1.2 * t) for j in range(n)])
        m.grade(an, lambda i, j: (j / n * 4, i / 11), "LonaA", True, True); return m
    P = []; anel = 7
    for i in range(anel + 1):
        t = i / anel; L = []
        for j in range(n):
            th = j * 2 * math.pi / n; f = (j % sub) / sub; b = math.sin(math.pi * f)
            r = R * t * (1 - .045 * b * t); z = H - F * t ** 1.65 - .035 * b * t ** 1.5; L.append((r * math.cos(th), r * math.sin(th), z))
        P.append(L)
    P = np.array(P)
    for k in range(g):
        idx = [(k * sub + s) % n for s in range(sub + 1)]; q = P[::-1][:, idx]; c = "LonaA" if k % 2 else "LonaB"
        m.grade(q, lambda i, j: (P[anel - i][idx[j]][0], P[anel - i][idx[j]][1]), c)
        # saia ondulada
        bo = P[anel][idx]; s0 = np.array([bo * [1.006, 1.006, 1] - [0, 0, .11 + .025 * math.sin(math.pi * f / sub * 1)] for f, bo in enumerate(bo)])
        m.grade([s0, bo], lambda i, j: (j * .15, i * .12), c)
        a = k * 2 * math.pi / g; m.tubo([(0, 0, H - .03)] + [(R * t * math.cos(a), R * t * math.sin(a), H - F * t ** 1.65 - .012) for t in (.35, .7, 1)], .0035, "Metal", 4)
        m.tubo([(.018 * math.cos(a), .018 * math.sin(a), H - .52), (R * .5 * math.cos(a), R * .5 * math.sin(a), H - F * .5 ** 1.65 - .012)], .003, "Metal", 4)
    m.giro([(.018, H - .56), (.03, H - .55), (.03, H - .50), (.018, H - .49)], "PlasticoBranco", 10)
    o = Malha(); o.junta(m, incl); return o


def cadeira():
    """Cadeira de praia dobrável de alumínio, com braço de plástico e lona afundada."""
    m = Malha(); r = .0115; w = .27
    for s in (-1, 1):
        x = s * w
        m.tubo([(x, -.27, .02), (x, -.24, .235), (x, .16, .175)], r, "Metal", 8); m.tubo([(x, .10, .14), (x, .22, .52), (x * .98, .36, .86), (x * .82, .375, .895)], r, "Metal", 8)
        m.tubo([(x * 1.06, .27, .02), (x * 1.06, -.12, .41)], r, "Metal", 8); m.tubo([(x * 1.06, -.22, .02), (x * 1.06, .22, .42)], r, "Metal", 8)
        m.caixa((x * 1.10, .02, .425), (.045, .46, .022), "PlasticoBranco", rot((1, 0, 0), 2), .009)
    for y, z in ((-.27, .02), (.27, .02)): m.tubo([(-w * 1.06, y, z), (w * 1.06, y, z)], r, "Metal", 8)
    m.tubo([(-w * .82, .375, .895), (w * .82, .375, .895)], r, "Metal", 8); m.tubo([(-w, -.24, .235), (w, -.24, .235)], r, "Metal", 8)
    linha = [(-.245, .245), (-.12, .20), (.02, .165), (.13, .165), (.175, .26), (.225, .45), (.29, .66), (.365, .87)]
    P = [[(x * w * .97, y + .018 * (1 - x * x) * (1 if i > 3 else 0), z - .030 * (1 - x * x) * (1 if 0 < i < 4 else 0)) for x in np.linspace(-1, 1, 7)] for i, (y, z) in enumerate(linha)]
    cp = np.concatenate([[0], np.cumsum([math.dist(a, b) for a, b in zip(linha, linha[1:])])])
    m.grade(P, lambda i, j: (j / 6 * .55, cp[i]), "LonaListra"); m.grade((np.array(P) - [0, 0, .004])[:, ::-1], lambda i, j: (j / 6 * .55, cp[i]), "LonaListra")
    return m


def mesa_isopor():
    """Caixa térmica com tampa e alça, com um coco verde de canudo em cima."""
    m = Malha()
    m.caixa((0, 0, .17), (.50, .34, .32), "PlasticoAzul", chanfro=.022); m.caixa((0, 0, .355), (.52, .36, .055), "PlasticoBranco", chanfro=.018)
    for s in (-1, 1): m.caixa((s * .262, 0, .23), (.02, .15, .035), "PlasticoBranco", chanfro=.006)
    m.giro([(0, .385), (.07, .40), (.105, .47), (.10, .54), (.065, .592), (.035, .597)], "Coco", 14, (.1, .02, 0)); m.giro([(.035, .597), (.03, .585), (0, .583)], "PlasticoBranco", 14, (.1, .02, 0))
    m.tubo([(.1, .02, .57), (.09, 0, .70), (.06, -.03, .735)], .004, "AntenaVermelha", 6)
    return m


def prancha():
    m = Malha(); L, W = 2.05, .27; n, k = 18, 9; T, B = [], []
    for i in range(n + 1):
        t = i / n; w = W * (math.sin(math.pi * (t * .94 + .03)) ** .55) * (1 - .18 * t); z = L * t; r = .10 * t ** 4 + .02 * (1 - t) ** 3
        T.append([(w * x, -r - .030 * math.sqrt(max(0, 1 - x ** 4)) * math.sin(math.pi * (t * .9 + .05)) ** .4, z) for x in np.linspace(-1, 1, k)]); B.append([(w * x, -r + .016 * (1 - x ** 4), z) for x in np.linspace(1, -1, k)])
    m.grade(T, lambda i, j: (j / 8, i / n), "PranchaA"); m.grade(B, lambda i, j: (j / 8, i / n), "PlasticoBranco")
    for x, s in ((0, 1), (-.12, .7), (.12, .7)): m.caixa((x, .05, .20), (.007, .09 * s, .11 * s), "Borracha", rot((1, 0, 0), 25), .003)
    return m


def quiosque():
    """Quiosque de orla: deck, balcão de madeira, colunas de eucalipto, telhado de palha em duas camadas, banquetas e lousa."""
    m = Malha()
    m.caixa((0, 0, .12), (6.4, 6.4, .24), "Madeira", chanfro=.02, esc=1.2)
    for i in range(8):
        a = math.radians(22.5 + 45 * i); m.tubo([(2.75 * math.cos(a), 2.75 * math.sin(a), .2), (2.68 * math.cos(a), 2.68 * math.sin(a), 2.75)], [.085, .07], "Tronco", 10)
    for i in range(8):
        a, b = math.radians(22.5 + 45 * i), math.radians(67.5 + 45 * i); m.tubo([(2.7 * math.cos(a), 2.7 * math.sin(a), 2.62), (2.7 * math.cos(b), 2.7 * math.sin(b), 2.62)], .055, "Tronco", 8)
        m.tubo([(2.7 * math.cos(a), 2.7 * math.sin(a), 2.62), (0, 0, 4.55)], .045, "Tronco", 6)
        # balcão octogonal
        ra, c = 1.75, .5 * (a + b); comp = 2 * ra * math.tan(math.pi / 8); R = rot(Z, math.degrees(c) + 90); p = ra * np.array([math.cos(c), math.sin(c), 0])
        if i != 1:
            m.caixa(p + [0, 0, .74], (comp, .09, 1.0), "Madeira", R, .008, 1.0); m.caixa(p * 1.06 + [0, 0, 1.27], (comp * 1.14, .48, .06), "MadeiraClara", R, .014, 1.2)
    for raio, zb, zt, bz in ((3.75, 2.32, 4.35, .10), (1.95, 3.50, 5.0, .09)):
        an = [[(raio * (1 - t) * (1 + .02 * math.sin(j * 5)) * math.cos(j * 2 * math.pi / 40), raio * (1 - t) * (1 + .02 * math.sin(j * 5)) * math.sin(j * 2 * math.pi / 40), zb + (zt - zb) * (t ** .92) + (.05 * math.sin(j * 7) if t == 0 else 0)) for j in range(40)] for t in (0, .02, .2, .4, .6, .8, .97)]
        m.grade(an, lambda i, j: (j / 40 * 12 * raio / 3.75, i * .30), "Palha", True, True)
        m.grade([[(x, y, z - bz) for x, y, z in reversed(an[k])] for k in (0, 2, 4, 6)], lambda i, j: (j / 40 * 10, i), "Palha", True, True)
        m.grade([[(x, y, z - bz) for x, y, z in an[0]], an[0]], lambda i, j: (j / 40 * 12, i * .12), "Palha", False, True)
    m.giro([(.24, 4.85), (.28, 4.98), (.10, 5.22), (0, 5.30)], "Palha", 14)
    # prateleira central com garrafas e copos
    m.caixa((0, 0, .74), (1.1, .7, 1.0), "Madeira", chanfro=.01); m.caixa((0, 0, 1.9), (1.2, .36, .04), "MadeiraClara"); m.caixa((0, 0, 1.55), (1.2, .36, .04), "MadeiraClara")
    for s in (-1, 1): m.caixa((s * .58, 0, 1.6), (.05, .36, .8), "Madeira")
    rng = np.random.default_rng(1)
    for z in (1.57, 1.92):
        for i in range(9):
            x = -.48 + i * .12; h = rng.uniform(.2, .27); m.giro([(0, 0), (.032, 0), (.034, .02), (.034, h * .6), (.012, h * .78), (.013, h), (0, h)], ("VidroVerde", "VidroAmbar", "PlasticoBranco")[rng.integers(3)], 8, (x, rng.uniform(-.08, .08), z))
    for i in range(6):
        a = math.radians(200 + i * 28); c = np.array([2.38 * math.cos(a), 2.38 * math.sin(a), 0])
        m.giro([(0, .78), (.17, .78), (.185, .80), (.185, .825), (.165, .84), (0, .84)], "MadeiraClara", 16, c); m.giro([(.17, .24), (.17, .26), (.03, .29)], "Metal", 14, c); m.tubo([c + [0, 0, .26], c + [0, 0, .79]], .022, "Metal", 8)
    for i in range(7):    # cocos no balcão
        c = np.array([-1.5 + .21 * i, -1.83, 1.30]); 
        if i in (2, 3, 5): m.giro([(0, 0), (.06, .012), (.095, .08), (.09, .14), (.05, .19), (0, .195)], "Coco", 12, c)
    m.caixa((-2.7, -3.0, .85), (.62, .035, .95), "Lousa", rot((1, 0, 0), -10), .008); m.caixa((-2.7, -2.82, .8), (.62, .03, .95), "Madeira", rot((1, 0, 0), 10), .008)
    return m


def posto():
    """Torre de salva-vidas elevada em madeira, com rampa, guarda-corpo, telhado e bandeira."""
    m = Malha(); P = 1.9
    for x in (-1.15, 1.15):
        for y in (-1.15, 1.15): m.tubo([(x * 1.18, y * 1.18, -.2), (x, y, P)], .075, "Tronco", 10)
    for s in (-1, 1):
        m.tubo([(-1.33 * 1, s * 1.33, .25), (1.18, s * 1.18, P - .15)], .035, "Tronco", 6); m.tubo([(s * 1.33, -1.33, .25), (s * 1.18, 1.18, P - .15)], .035, "Tronco", 6)
    m.caixa((0, 0, P + .05), (3.1, 3.1, .10), "MadeiraClara", chanfro=.01, esc=1.2)
    for s in (-1, 1):
        m.caixa((s * .98, .25, P + 1.15), (.08, 1.9, 2.1), "MadeiraAzul", chanfro=.01); 
    m.caixa((0, 1.16, P + 1.15), (1.96, .08, 2.1), "MadeiraAzul", chanfro=.01); m.caixa((0, -.66, P + .55), (1.96, .08, .95), "MadeiraAzul", chanfro=.01); m.caixa((0, -.72, P + 1.05), (2.1, .3, .05), "MadeiraClara", chanfro=.01)
    for s in (-1, 1): m.caixa((s * .95, -.66, P + 1.6), (.09, .09, 1.2), "FitaBranca")
    for s in (-1, 1): m.caixa((0, s * .78 + .1, P + 2.52), (2.7, 1.95, .06), "MadeiraVermelha", rot((1, 0, 0), -s * 24), .01)
    for x in (-1.5, 1.5):
        for y in np.linspace(-1.5, 1.5, 5): m.caixa((x, y, P + .55), (.05, .05, .95), "FitaBranca", chanfro=.006)
        for z in (.55, 1.03): m.caixa((x, 0, P + z), (.045, 3.05, .07), "FitaBranca", chanfro=.006)
    for z in (.55, 1.03):
        m.caixa((0, -1.5, P + z), (3.05, .045, .07), "FitaBranca", chanfro=.006)
    R = rot((1, 0, 0), -29); m.caixa((.75, 3.1, P / 2 + .04), (1.05, 3.95, .06), "MadeiraClara", R, .008)
    for i in range(9): m.caixa(np.array([.75, 3.1, P / 2 + .09]) + R @ np.array([0, -1.75 + i * .43, 0]), (1.0, .05, .03), "Madeira", R)
    m.tubo([(1.35, -1.35, P), (1.35, -1.35, P + 3.6)], .025, "MetalPintado", 8)
    B = [[(1.38 + .9 * t, -1.35 + .07 * math.sin(t * 7), P + 3.55 - .6 * h - .06 * t) for h in (1, .5, 0)] for t in np.linspace(0, 1, 9)]
    m.grade(B, lambda i, j: (i / 8, j / 2), "BandeiraVerde")
    # boia circular na parede
    c = np.array([.5, -.73, P + .55]); N = 20
    for k in range(4):
        pts = [c + .24 * np.array([math.cos(a), 0, math.sin(a)]) for a in np.linspace(k * math.pi / 2, (k + 1) * math.pi / 2, 6)]; m.tubo(pts, .055, "AntenaVermelha" if k % 2 else "FitaBranca", 10)
    return m


def banco():
    m = Malha()
    for x in (-.8, .8): m.caixa((x, 0, .21), (.16, .46, .42), "Concreto", chanfro=.025)
    for i in range(4): m.caixa((0, -.18 + i * .12, .445), (2.0, .10, .045), "Madeira", chanfro=.008)
    for i in range(3): m.caixa((0, .27 + i * .025, .60 + i * .12), (2.0, .035, .10), "Madeira", rot((1, 0, 0), -12), .008)
    for x in (-.8, .8): m.caixa((x, .27, .62), (.05, .03, .50), "Metal", rot((1, 0, 0), -12))
    return m


def lixeira():
    m = Malha(); m.giro([(0, .12), (.20, .12), (.235, .20), (.26, .80), (.275, .82), (.275, .86), (.25, .86), (.24, .82), (.22, .30), (0, .28)], "PlasticoLaranja", 20); m.tubo([(0, .30, 0), (0, .30, 1.05)], .025, "MetalPintado", 8); m.caixa((0, .28, .6), (.10, .05, .06), "Metal"); return m


def poste_orla():
    """Poste de luz do calçadão, 8 m, com braço curvo duplo."""
    m = Malha(); m.giro([(.20, 0), (.20, .06), (.13, .10), (.12, .9), (.09, .95)], "Concreto", 14); m.tubo([(0, 0, .9), (0, 0, 7.2)], [.085, .055], "MetalPintado", 12)
    for s in (-1, 1):
        m.tubo([(0, 0, 6.9), (0, s * .25, 7.55), (0, s * .85, 7.95), (0, s * 1.5, 8.0)], .032, "MetalPintado", 8)
        m.caixa((0, s * 1.75, 7.98), (.22, .62, .09), "MetalPintado", chanfro=.03, mats={"-z": "Lampada"})
    return m


def calcadao():
    """Trecho de 20 m de calçadão (8 m de largura) com mureta, meio-fio, ciclovia e asfalto. Topo da calçada em z = 0; mar para -y."""
    m = Malha(); L = 20.0
    def faixa(y0, y1, z, mat, esc): m.quad([(-L / 2, y0, z), (L / 2, y0, z), (L / 2, y1, z), (-L / 2, y1, z)], mat, [(-L / 2 / esc, y0 / esc), (L / 2 / esc, y0 / esc), (L / 2 / esc, y1 / esc), (-L / 2 / esc, y1 / esc)])
    faixa(-3.7, 4.0, 0, "Calcadao", 4.0); m.caixa((0, -3.95, -.28), (L, .5, 1.1), "Concreto", chanfro=.03, esc=2)
    m.caixa((0, 4.09, -.10), (L, .18, .26), "Concreto", esc=2); faixa(4.18, 6.9, -.14, "Ciclovia", 3.0); m.caixa((0, 6.98, -.10), (L, .16, .20), "Concreto", esc=2); faixa(7.06, 20.0, -.16, "Asfalto", 3.0)
    for i in range(5): faixa_x = -8 + i * 4; m.quad([(faixa_x, 13.4, -.155), (faixa_x + 2, 13.4, -.155), (faixa_x + 2, 13.55, -.155), (faixa_x, 13.55, -.155)], "FitaBranca")
    m.quad([(-L / 2, 5.5, -.135), (L / 2, 5.5, -.135), (L / 2, 5.6, -.135), (-L / 2, 5.6, -.135)], "FitaAmarela")
    m.caixa((0, 20.1, -.08), (L, .2, .30), "Concreto", esc=2); faixa(20.2, 25.0, .06, "Calcadao", 4.0)
    return m


def carro(tipo=0):
    """Carro genérico de orla (hatch): silhueta suave, vidros, rodas. Só para o fundo."""
    m = Malha(); w = .86; per = [(-2.0, .32), (-2.03, .55), (-1.95, .78), (-1.15, .93), (-.45, 1.38), (.35, 1.46), (1.25, 1.40), (1.80, .98), (1.95, .85), (1.98, .45), (1.92, .32)]
    larg = [.80, .88, .93, .97, .80, .78, .78, .92, .93, .92, .84]
    P = [[(-w * l, y, z), (-w * l * .9, y, z + .02), (0, y, z + .035), (w * l * .9, y, z + .02), (w * l, y, z)] for (y, z), l in zip(per, larg)]
    for i in range(len(P) - 1):
        vid = i in (3, 6); m.grade([P[i], P[i + 1]][::1], lambda a, b: (b, a), "VidroCarro" if vid else "PinturaCarro")
    for s in (-1, 1):
        pol = [(s * w * l, y, z) for (y, z), l in zip(per, larg)]; q = [p for p in pol if p[2] < 1.0]
        i = m.pontos(q if s < 0 else q[::-1]); m.face(range(i, i + len(q)), [(p[1], p[2]) for p in q], "PinturaCarro")
        v = [pol[3], pol[7], pol[6], pol[5], pol[4]]; i = m.pontos(v[::-1] if s < 0 else v); m.face(range(i, i + 5), [(0, 0)] * 5, "VidroCarro")
        for y in (-1.28, 1.25): m.tubo([(s * (w - .16), y, .31), (s * (w + .015), y, .31)], .31, "Borracha", 18); m.tubo([(s * (w - .1), y, .31), (s * (w + .022), y, .31)], .19, "Metal", 12)
        m.caixa((s * .62, -1.98, .66), (.34, .06, .13), "Lampada", chanfro=.02); m.caixa((s * .68, 1.94, .78), (.26, .06, .13), "AntenaVermelha", chanfro=.02)
    return m


def barco():
    """Veleiro para o horizonte (9 m)."""
    m = Malha(); n = 12; C = []
    for i in range(n + 1):
        t = i / n; w = 1.35 * math.sin(math.pi * min(1, .28 + t * .72)) ** .8 * (1 if t < 1 else 0); y = 4.5 - 9 * t; sh = .85 + .35 * t ** 2
        C.append([(-w, y, sh), (-w * .82, y, .25), (0, y, -.45 + .5 * t ** 3), (w * .82, y, .25), (w, y, sh)])
    m.grade(C, lambda i, j: (i, j), "PlasticoBranco"); m.grade([[c[4], (0, c[0][1], c[0][2] + .05), c[0]] for c in C], lambda i, j: (i * .5, j * .5), "MadeiraClara")
    m.caixa((0, .4, 1.25), (1.3, 2.6, .55), "PlasticoBranco", chanfro=.12); m.tubo([(0, -.9, .9), (0, -.9, 11.5)], .06, "Metal", 8); m.tubo([(0, -.85, 1.9), (.35, 3.4, 1.95)], .05, "Metal", 6)
    V = [[(.35 * u * (1 - v) + .55 * math.sin(math.pi * u) * math.sin(math.pi * min(1, v + .25)) * .8, -.8 + 4.1 * u * (1 - v) ** .85, 2.05 + 9.2 * v) for u in np.linspace(0, 1, 7)] for v in np.linspace(0, 1, 11)]
    m.grade(V, lambda i, j: (j / 6 * 4, i / 10 * 9), "Vela")
    J = [[(.45 * math.sin(math.pi * u) * (1 - v), -4.3 + 3.3 * (u * (1 - v) + v), 1.35 + 8.4 * v + .2 * u) for u in np.linspace(0, 1, 6)] for v in np.linspace(0, 1, 9)]
    m.grade(J, lambda i, j: (j / 5 * 3, i / 8 * 8), "Vela"); return m


# ------------------------------------------------------------------ cidade e morros

def predio(seed, andares, vaos, janela, parede, estilo):
    """Prédio de orla: embasamento com loja, varandas com laje e vidro (ou janelas corridas), laterais com janelas, cobertura e caixa d'água."""
    m = Malha(); rng = np.random.default_rng(seed); pd = 3.0; bay = 3.4; W = vaos * bay; D = 14.0; T = 4.2; H = T + andares * pd; f = -D / 2; rec = 1.3 if estilo == "varanda" else .0
    m.caixa((0, .4, T / 2), (W - .8, D - .8, T), "RebocoCinza", esc=3)
    for i in range(vaos + 1): m.caixa((-W / 2 + i * bay * .999, f + .15, T / 2), (.42, .42, T), parede, esc=3)
    m.quad([(-W / 2 + .4, f + .78, .1), (W / 2 - .4, f + .78, .1), (W / 2 - .4, f + .78, 3.3), (-W / 2 + .4, f + .78, 3.3)], janela, [(0, .01), (vaos / 4, .01), (vaos / 4, .115), (0, .115)])
    m.caixa((0, f + .2, T - .2), (W + .3, 1.5, .4), parede, chanfro=.03, esc=3)
    # corpo: laterais, fundo e frente recuada
    m.caixa((0, rec / 2, T + andares * pd / 2), (W, D - rec, andares * pd), parede, esc=3)
    y0 = f + rec - .02
    for a in range(andares):
        z = T + a * pd; u0 = rng.integers(4) / 4; v0 = rng.integers(8) / 8
        m.quad([(-W / 2 + .18, y0, z + .15), (W / 2 - .18, y0, z + .15), (W / 2 - .18, y0, z + pd - .35), (-W / 2 + .18, y0, z + pd - .35)], janela, [(u0, v0 + .004), (u0 + vaos / 4, v0 + .004), (u0 + vaos / 4, v0 + .121), (u0, v0 + .121)])
        if estilo == "varanda":
            m.caixa((0, f + rec / 2 - .1, z + .02), (W, rec + .2, .22), parede, esc=3)
            m.caixa((0, f - .14, z + .66), (W - .1, .03, .95), "VidroVaranda"); m.caixa((0, f - .14, z + 1.16), (W, .06, .05), "Metal")
        elif estilo == "faixa":
            m.caixa((0, f - .12, z + .05), (W + .1, .30, 1.05), "RebocoClaro" if parede != "RebocoClaro" else "RebocoCinza", esc=3)
        else:
            m.caixa((0, f - .08, z), (W, .20, .32), parede, esc=3)
        for s in (-1, 1):
            for y in (-2.6, 1.6, 4.6):
                x = s * (W / 2 + .012); q = [(x, y - s * .7, z + 1.0), (x, y + s * .7, z + 1.0), (x, y + s * .7, z + 2.3), (x, y - s * .7, z + 2.3)]
                k = rng.integers(8) / 8; m.quad(q, janela, [(0, k + .01), (.125, k + .01), (.125, k + .115), (0, k + .115)])
    if estilo != "faixa":
        for i in range(vaos + 1):
            if i in (0, vaos) or estilo == "varanda" and i % 2 == 0: m.caixa((-W / 2 + i * bay, f + rec / 2 - .05, T + andares * pd / 2), (.20, rec + .25, andares * pd), parede, esc=3)
    m.caixa((0, 0, H + .45), (W + .1, D + .1, .9), parede, chanfro=.03, esc=3); m.caixa((0, 1.6, H + 2.0), (W * .62, D * .5, 2.6), "RebocoClaro", chanfro=.03, esc=3)
    m.quad([(-W * .28, 1.6 - D * .25 - .02, H + 1.0), (W * .28, 1.6 - D * .25 - .02, H + 1.0), (W * .28, 1.6 - D * .25 - .02, H + 3.0), (-W * .28, 1.6 - D * .25 - .02, H + 3.0)], janela, [(0, .13), (vaos * .56 / 4, .13), (vaos * .56 / 4, .245), (0, .245)])
    m.caixa((W * .18, 3.0, H + 4.1), (3.2, 3.2, 1.8), parede, chanfro=.04, esc=3); m.tubo([(W * .18, 3.0, H + 5), (W * .18, 3.0, H + 9)], .05, "Metal", 5)
    for i in range(3): m.caixa((-W * .3 + i * 1.3, 4.5, H + 1.2), (.9, .7, .7), "Metal", chanfro=.03)
    return m


def relevo(nome, X, Y, nx, ny, altura, seed, corte=.95):
    """Morro: grade de altura com textura própria assada de cima (mata nas partes planas, pedra riscada nas paredes)."""
    from texturas import salvar, mistura
    from scipy import ndimage as nd
    m = Malha(); r1 = ruido(1024, 1.9, 2, 40, seed) - .5; r2 = ruido(1024, 1.3, 10, 90, seed + 1) - .5
    def campo(nx, ny):
        xs, ys = np.linspace(-X, X, nx), np.linspace(-Y, Y, ny); x, y = np.meshgrid(xs, ys); q = [(y + Y) / (2 * max(X, Y)) * 1023, (x + X) / (2 * max(X, Y)) * 1023]
        am = lambda r: nd.map_coordinates(r, q, order=1, mode="nearest")
        h = altura(x, y, am(r1), am(r2)); borda = np.minimum(suave(1, .86, abs(x) / X), suave(1, .8, abs(y) / Y)); return xs, ys, x, y, -6 + (h + 6) * borda
    # textura: 1024 colunas, linha 0 = +y (v = 1)
    W, H = 1024, max(256, int(1024 * Y / X / 256 + .5) * 256); xs, ys, x, y, h = campo(W, H); gx, gy = np.gradient(h, ys, xs); inc = np.hypot(gx, gy)
    fino = ruido(W, 1.0, 8, 300, seed + 2, m=H); medio = ruido(W, 1.7, 3, 30, seed + 3, m=H); risco = ruido(W, .9, 6, 260, seed + 4, aniso=(1, 7), m=H); vale = np.clip((h - nd.gaussian_filter(h, 14)) / 4, -1, 1)
    copa = nd.maximum_filter(fino, 5); mata = mistura((.07, .115, .055), (.25, .33, .14), np.clip(copa * .8 + medio * .35 - .2 + vale * .12, 0, 1))
    pedra = mistura((.20, .185, .175), (.55, .50, .455), np.clip(risco * .7 + medio * .35 + vale * .12, 0, 1))
    t = suave(corte - .28, corte + .35, inc + (medio - .5) * 1.5 + (fino - .5) * .5); c = mistura(mata, pedra, t)
    c = mistura(c, (.50, .45, .38), suave(2.4, .6, h) * .8); salvar(nome + "Cor.jpg", c[::-1], 90)
    xs, ys, x, y, h = campo(nx, ny); i0 = m.pontos(np.stack([x, y, h], -1).reshape(-1, 3)); uv = lambda i, j: (i / (nx - 1), j / (ny - 1))
    for j in range(ny - 1):
        for i in range(nx - 1):
            if h[j:j + 2, i:i + 2].max() < -2: continue
            m.face([i0 + j * nx + i, i0 + j * nx + i + 1, i0 + (j + 1) * nx + i + 1, i0 + (j + 1) * nx + i], [uv(i, j), uv(i + 1, j), uv(i + 1, j + 1), uv(i, j + 1)], nome, True)
    return m


def g(x, y, cx, cy, rx, ry, e=2.0): return np.exp(-((np.abs((x - cx) / rx) ** 2 + np.abs((y - cy) / ry) ** 2) ** (e / 2)))


def morro_pao():
    """Pedra alta e arredondada na boca da baía, com um morro baixo emendado."""
    return relevo("MorroPao", 150, 80, 84, 46, lambda x, y, a, b: 168 * g(x, y, 34 + a * 14, 0, 44 + a * 16, 40, 2.9) + 58 * g(x, y, -58, 5 + a * 10, 44, 34, 2.1) + 30 * g(x, y, -6, 0, 108, 56, 3) + a * 26 + b * 9 - 12, 3, 1.25)


def morro_dois():
    """Dois picos vizinhos com a crista descendo para o mar."""
    return relevo("MorroDois", 230, 110, 104, 50, lambda x, y, a, b: 165 * g(x, y, 46 + a * 24, 0, 62, 54, 2.7) + 108 * g(x, y, -44 + a * 20, -6, 50, 44, 2.5) + 66 * g(x, y, 135, 10, 90, 60, 2) + 30 * g(x, y, -10, 0, 190, 80, 4) + a * 34 + b * 8 - 12, 8, 1.35)


def serra():
    return relevo("Serra", 420, 90, 120, 26, lambda x, y, a, b: (92 + 40 * np.sin(x / 71) + 26 * np.sin(x / 33 + 1)) * np.exp(-(y / 52) ** 2) * suave(-420, -300, x) * suave(420, 300, x) + a * 40 + b * 9 - 10, 13, 1.5)


def seta():
    """Marcador de quem você controla: ponta para baixo, lados levemente cavados."""
    m = Malha(); m.giro([(0, 0), (.030, .035), (.062, .085), (.098, .145), (.104, .160), (.094, .170), (0, .158)], "SetaJogador", 20); return m


def ilha():
    return relevo("Ilha", 62, 34, 52, 30, lambda x, y, a, b: 21 * g(x, y, -8, 0, 25, 14, 2.3) + 11 * g(x, y, 24, 2, 18, 11, 2.4) + a * 7 + b * 2.4 - 3.2, 21, .75)


CORES = ["RebocoClaro", "RebocoCreme", "RebocoAreia", "RebocoAzul"]
TUDO = {
    "Bola": bola, "PosteRede": poste_rede, "Antena": antena, "TorreLuz": refletor,
    "CoqueiroA": lambda: coqueiro(1, 8.2, 1.5), "CoqueiroB": lambda: coqueiro(2, 10.2, 2.6), "CoqueiroC": lambda: coqueiro(5, 6.4, .6), "Restinga": lambda: restinga(3),
    "GuardaSol": guarda_sol, "GuardaSolFechado": lambda: guarda_sol(True), "Cadeira": cadeira, "CaixaTermica": mesa_isopor, "Prancha": prancha,
    "Quiosque": quiosque, "PostoSalvaVidas": posto, "Banco": banco, "Lixeira": lixeira, "PosteOrla": poste_orla, "TrechoOrla": calcadao, "Carro": carro, "Veleiro": barco,
    "PredioA": lambda: predio(1, 11, 6, "JanelasA", "RebocoClaro", "varanda"), "PredioB": lambda: predio(2, 13, 4, "JanelasB", "RebocoCinza", "faixa"),
    "PredioC": lambda: predio(3, 9, 7, "JanelasC", "RebocoCreme", "varanda"), "PredioD": lambda: predio(4, 15, 5, "JanelasB", "RebocoAzul", "varanda"), "PredioE": lambda: predio(5, 8, 5, "JanelasA", "RebocoAreia", "janela"),
    "MorroPao": morro_pao, "MorroDois": morro_dois, "Serra": serra, "Ilha": ilha, "Seta": seta,
}


def exportar(nome):
    bpy.ops.wm.read_homefile(use_empty=True)
    m = TUDO[nome](); ob = m.para_blender(nome); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    os.makedirs(SAIDA, exist_ok=True); p = os.path.join(SAIDA, nome + ".fbx")
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", use_tspace=False, path_mode="STRIP", bake_anim=False)
    print(f"[modelos] {nome}: {m.tris()} triângulos, {len(m.mats)} materiais, {os.path.getsize(p) // 1024} KB", flush=True)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [a for a in sys.argv[1:] if not a.startswith("-")]
    for n in args or TUDO: exportar(n)
