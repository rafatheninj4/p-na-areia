"""
Realce do corpo dos atletas, usado por acabar_atletas.py: músculos esculpidos por código, linhas finas no mapa normal,
cor de pele que varia (joelhos, cotovelos, sol nos ombros, areia nos pés) e mapa de brilho do suor.

Cada músculo é uma marca: um ponto na superfície achado a partir dos ossos, um eixo, um comprimento, uma largura e uma altura em mm.
Mudar o físico é mudar os números de MARCAS.
"""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

F, T, L, M, C = Vector((0, -1, 0)), Vector((0, 1, 0)), Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 0, 1))   # frente, trás, lado, meio, cima

# segmento, t, direção a partir do osso, eixo (None = o do osso), comprimento e largura (m), altura (mm) no homem e na mulher
MEMBROS = [
    ("braco", .10, L + C * .5, None, .050, .042, 7.0, 2.5), ("braco", .40, L, None, .018, .035, -3.0, -1.2),
    ("braco", .56, F, None, .052, .027, 7.0, 2.2), ("braco", .46, T, None, .060, .030, 6.0, 2.0),
    ("antebraco", .22, F + L * .6, None, .050, .026, 4.0, 1.2), ("antebraco", .25, T, None, .055, .024, 3.0, .8),
    ("coxa", .42, F, None, .115, .040, 7.0, 4.0), ("coxa", .55, L + F * .3, None, .090, .030, 6.0, 3.0), ("coxa", .80, F * .8 + M, None, .034, .022, 8.5, 4.0),
    ("coxa", .62, F + L * .75, None, .100, .009, -2.6, -1.0), ("coxa", .89, F, None, .012, .030, -3.5, -1.6), ("coxa", .52, T + L * .4, None, .100, .028, 5.0, 3.0), ("coxa", .52, T + M * .4, None, .100, .026, 5.0, 2.5),
    ("canela", .27, T + M * .55, None, .055, .027, 8.0, 4.5), ("canela", .24, T + L * .55, None, .050, .025, 7.0, 3.5), ("canela", .36, T, None, .055, .008, -2.8, -1.4), ("canela", .30, F + L * .5, None, .080, .016, 2.6, 1.2),
]
# altura (0 = quadril, 1 = pescoço), x em m, direção, eixo, comprimento, largura, altura no homem e na mulher
TRONCO = [
    (.735, .078, F, L, .050, .046, 9.0, 0), (.74, 0, F, C, .060, .015, -3.6, -1.0), (.612, .080, F, L + C * .38, .046, .017, -4.4, 0),
    (.55, .150, L + T * .5, C, .080, .040, 6.0, 2.0), (.60, .125, L + F * .9, C, .016, .030, 2.5, .8), (.52, .122, L + F * .9, C, .016, .030, 2.5, .8),
    (.30, .030, T, C, .110, .018, 5.5, 3.2), (.62, .035, T, C, .090, .020, 4.0, 1.5), (.40, 0, T, C, .170, .010, -6.0, -3.5), (.80, .085, T, L + C * .3, .045, .030, 4.0, 1.5),
    (.52, .035, F, C, .022, .023, 3.2, .9), (.415, .036, F, C, .023, .024, 3.4, 1.0), (.305, .035, F, C, .022, .023, 3.0, .9), (.16, .030, F, C, .035, .022, 2.2, .8),
    (.40, 0, F, C, .110, .011, -2.6, -1.4), (.468, .034, F, L + C * .30, .026, .010, -1.9, -.4), (.360, .034, F, L + C * .16, .026, .010, -1.9, -.4), (.250, .033, F, L + C * .06, .025, .010, -1.5, -.3),
    (.34, .074, F + L * .15, C + L * -.12, .095, .015, -3.0, -1.6), (.08, .105, F + L * .5, M * .8 + C * -.6, .050, .016, -4.0, -1.6),
    (-.10, .080, T, C, .055, .052, 7.0, 6.0), (.985, .060, F, L, .055, .007, 3.2, 2.4), (.945, .060, F, L, .050, .011, -3.0, -1.8), (1.0, .065, T + C * .6, L, .045, .024, 5.0, 1.5),
]


class Marcas:
    def __init__(self, rig, corpo, gid):
        o = lambda n: rig.matrix_world @ rig.data.bones["mixamorig:" + n].head_local
        mw = corpo.matrix_world; vs = [mw @ v.co for v in corpo.data.vertices]
        bvh = BVHTree.FromPolygons(vs, [tuple(p.vertices) for p in corpo.data.polygons])
        self.o = o; self.gid = gid; col = 0 if gid == "M" else 1
        seg = {"braco": ("Arm", "ForeArm"), "antebraco": ("ForeArm", "Hand"), "coxa": ("UpLeg", "Leg"), "canela": ("Leg", "Foot")}
        hz, nz = o("Hips").z, o("Neck").z; self.alt = nz - hz; yc = o("Spine1").y
        self.itens = []
        for s in (1, -1):
            E = Vector((s, 1, 1)); lado = "Left" if s > 0 else "Right"
            def por(p, d, eixo, sl, sw, amp):
                d = d.normalized(); hit = bvh.ray_cast(p, d, .35)[0]
                if hit is None: return
                # raio de dentro para fora: pega a última superfície
                q = hit; 
                eixo = (eixo - d * eixo.dot(d)); eixo = eixo.normalized() if eixo.length > 1e-4 else C
                if amp: self.itens.append((np.array(q), np.array(eixo), np.array(d), sl, sw, amp / 1000))
            for nome, t, d, _, sl, sw, *amp in MEMBROS:
                a, b = (o(lado + n) for n in seg[nome]); por(a.lerp(b, t), d * E, b - a, sl, sw, amp[col])
            for i, (z, x, d, eixo, sl, sw, *amp) in enumerate(TRONCO):
                z += .008 * math.sin(i * 2.3 + s * 1.7)      # ninguém é simétrico
                if x == 0 and s < 0: continue
                por(Vector((x * s, yc, hz + z * self.alt)), d * E, eixo * E, sl, sw, amp[col])

    def altura(self, P, N, fino=False):
        """Relevo em metros nos pontos P (n,3) com normais N. fino: só os sulcos e cristas estreitos, mais marcados."""
        h = np.zeros(len(P), np.float32)
        for c, a, d, sl, sw, amp in self.itens:
            if fino and sw > .0175: continue
            v = P - c; perto = np.einsum("ij,ij->i", v, v) < (3.2 * max(sl, sw)) ** 2
            if not perto.any(): continue
            v = v[perto]; al = v @ a; ac2 = np.einsum("ij,ij->i", v, v) - al ** 2; k = .8 if fino else 1.0; amp = amp * .55 if fino else amp
            h[perto] += amp * np.exp(-(al / sl) ** 2 - ac2 / (sw * k) ** 2) * np.clip(.25 + 1.5 * (N[perto] @ d), 0, 1)
        return h


def esculpir(rig, corpo, gid, log):
    m = Marcas(rig, corpo, gid); me = corpo.data; mw = corpo.matrix_world; R = np.array(mw.to_3x3()); esc = mw.to_scale().x
    P = np.array([mw @ v.co for v in me.vertices]); N = np.array([(mw.to_3x3() @ v.normal).normalized() for v in me.vertices]); h = m.altura(P, N)
    # suaviza o deslocamento na própria malha, para não marcar os vértices
    viz = [[] for _ in P]
    for e in me.edges: a, b = e.vertices; viz[a].append(b); viz[b].append(a)
    for _ in range(2): h = np.array([.5 * h[i] + .5 * h[v].mean() if v else h[i] for i, v in enumerate(viz)])
    Q = P + N * h[:, None]; inv = mw.inverted()
    for v, q in zip(me.vertices, Q): v.co = inv @ Vector(q)
    me.update(); log("músculos", gid, len(m.itens), "marcas, até", round(float(h.max()) * 1000, 1), "mm")
    return m


def suave(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mapas(m, pos, nor, cor, normal, log):
    """pos, nor: posição e normal do mundo por texel (H,W,3); cor, normal: texturas atuais 0..1. Devolve cor, normal e brilho novos."""
    from scipy import ndimage as nd
    H, W = pos.shape[:2]; ok = np.linalg.norm(nor, axis=-1) > .5; P = pos[ok]; N = nor[ok]; rng = np.random.default_rng(4)
    campo = lambda v: _grade(v, ok, H, W)
    h = m.altura(P, N, fino=True); hh = campo(h)
    # normal no espaço da textura: derivada da altura dividida pelo tamanho do texel em metros
    dPu = np.linalg.norm(np.gradient(pos, axis=1), axis=-1); dPv = np.linalg.norm(np.gradient(pos, axis=0), axis=-1); valido = ok & (dPu < .004) & (dPv < .004) & (dPu > 1e-6) & (dPv > 1e-6)
    gu = np.where(valido, np.gradient(hh, axis=1) / np.maximum(dPu, 1e-6), 0); gv = np.where(valido, np.gradient(hh, axis=0) / np.maximum(dPv, 1e-6), 0)
    n = normal * 2 - 1; n[..., 0] -= np.clip(gu, -.6, .6) * .9; n[..., 1] -= np.clip(gv, -.6, .6) * .9; n /= np.linalg.norm(n, axis=-1, keepdims=True); normal = n * .5 + .5
    # cor
    o = m.o; g = lambda c, r: np.exp(-(np.linalg.norm(P - np.array(c), axis=1) / r) ** 2); verm = np.zeros(len(P)); 
    for s in ("Left", "Right"):
        verm += .9 * g(o(s + "Leg") + F * .05, .055) + .8 * g(o(s + "ForeArm") + T * .035, .04) + .7 * g(o(s + "Foot"), .06) + .5 * g(o(s + "ToeBase"), .07) + .55 * g(o(s + "Hand").lerp(o(s + "ForeArm"), -.55), .055)
        verm += .45 * g(o(s + "Arm") + C * .05, .075) * np.clip(N[:, 2] + .2, 0, 1)
    ruid = nd.gaussian_filter(rng.normal(0, 1, (H, W)), 9, mode="wrap"); ruid /= ruid.std(); fino = nd.gaussian_filter(rng.normal(0, 1, (H, W)), 1.3, mode="wrap"); fino /= fino.std()
    c = cor[ok]; verm = np.clip(verm, 0, 1) * (1 + .25 * ruid[ok]); c = c * (1 - verm[:, None] * np.array([.02, .115, .125]))
    vale = np.clip(-h / .003, 0, 1); c *= 1 - vale[:, None] * np.array([.10, .16, .18])
    # a textura masculina vem de uma pele escura: palmas, solas e lábios sobram quase brancos. Segura o que passa do tom do corpo.
    lum = c.mean(1); med = np.median(lum); teto = med * 1.10; alto_ = lum > med; c[alto_] *= ((med + (teto - med) * np.tanh((lum[alto_] - med) / (teto - med))) / lum[alto_])[:, None]
    # lábios: rosado em volta da boca, com o meio (a linha entre eles) mais escuro
    olho = o("LeftEye"); bz, by = {"M": (.0722, .0265), "F": (.0608, .030)}[m.gid]; dx = P[:, 0] / .0265; dz = (P[:, 2] - (olho.z - bz)) / (.0105 * np.sqrt(np.clip(1 - .75 * dx ** 2, .05, 1)))
    boca = suave(1.25, .75, np.hypot(np.clip(np.abs(dx) - .55, 0, 9) * 2.0, dz)) * (P[:, 1] < olho.y - by + .022)
    tom = c.mean(1, keepdims=True) * np.array([1.10, .78, .74]); tom = tom * (np.clip(lum, .0, med)[:, None] / np.maximum(lum, 1e-3)[:, None] * .5 + .45); c = c * (1 - .72 * boca[:, None]) + tom * .72 * boca[:, None]
    # pintas e sardas discretas
    pint = (fino > 3.35)[ok] & (rng.random(len(P)) < .9) & (P[:, 2] < o("Neck").z); c[pint] *= (.72, .62, .56)
    # areia grudada: sola e dedos cheios, some até o meio da canela; um pouco nos joelhos e antebraços
    tz = o("LeftFoot").z; pe = suave(tz + .17, tz - .05, P[:, 2]); joelho = sum(g(o(s + "Leg") + F * .06, .05) for s in ("Left", "Right")); mao = sum(g(o(s + "Hand"), .07) for s in ("Left", "Right"))
    q = pe * 1.15 + joelho * .45 + mao * .22; areia = suave(.62, 1.0, q + .22 * ruid[ok] + .20 * fino[ok]) * .75
    grao = np.array([.93, .80, .60]) * (1 + .10 * fino[ok])[:, None]; c = c * (1 - areia[:, None]) + grao * areia[:, None]
    nova = cor.copy(); nova[ok] = np.clip(c, 0, 1)
    # areia dá relevo de grão
    a2 = campo(areia); n = normal * 2 - 1; gx = np.gradient(fino, axis=1) * a2 * .5; gy = np.gradient(fino, axis=0) * a2 * .5; n[..., 0] -= gx; n[..., 1] -= gy; n /= np.linalg.norm(n, axis=-1, keepdims=True); normal = n * .5 + .5
    # suor: testa, ombros, peito e costas brilham mais; areia é fosca
    alto = suave(o("Hips").z, o("Neck").z, P[:, 2]); br = .33 + .12 * alto + .05 * np.clip(N[:, 2], 0, 1) + .025 * ruid[ok] + .008 * fino[ok] - .06 * vale; br = np.where(areia > 0, br * (1 - areia) + .08 * areia, br)
    brilho = np.full((H, W), .42, np.float32); brilho[ok] = np.clip(br, .05, .56)
    # sangra as bordas das ilhas de UV
    ind = nd.distance_transform_edt(~ok, return_distances=False, return_indices=True); nova = nova[tuple(ind)]; brilho = brilho[tuple(ind)]
    log("pele realçada", round(float(ok.mean()) * 100), "% da textura usada")
    return nova, normal, brilho


def _grade(v, ok, H, W):
    a = np.zeros((H, W), np.float32); a[ok] = v; return a
