"""Construtor de malhas por código: junta tubos, caixas chanfradas, perfis girados e panos numa malha só, com UV em metros."""
import math
import numpy as np


def base(dir_):
    """Dois eixos perpendiculares a dir_."""
    d = np.asarray(dir_, float); d = d / np.linalg.norm(d)
    a = np.array([0, 0, 1.0]) if abs(d[2]) < .95 else np.array([1.0, 0, 0])
    u = np.cross(a, d); u /= np.linalg.norm(u)
    return u, np.cross(d, u), d


def rot(eixo, graus):
    a = math.radians(graus); c, s = math.cos(a), math.sin(a)
    x, y, z = np.asarray(eixo, float) / np.linalg.norm(eixo)
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s],
                     [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s],
                     [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])


class Malha:
    """Coordenadas do Blender (z para cima, frente = -y). Cada face leva material, UV e se é suave."""

    def __init__(self):
        self.v, self.f, self.uv, self.m, self.s = [], [], [], [], []
        self.mats = []

    def mat(self, nome):
        if nome not in self.mats: self.mats.append(nome)
        return self.mats.index(nome)

    def pontos(self, ps):
        i = len(self.v); self.v.extend([tuple(map(float, p)) for p in ps]); return i

    def face(self, idx, uvs, mat, suave=False):
        self.f.append(tuple(idx)); self.uv.append([tuple(u) for u in uvs]); self.m.append(self.mat(mat)); self.s.append(suave)

    def grade(self, P, UV, mat, suave=True, fecha_u=False):
        """Grade de pontos P[i][j]. Faces com a normal para du x dv."""
        P = np.asarray(P, float); n, m = P.shape[:2]; i0 = self.pontos(P.reshape(-1, 3))
        for i in range(n - 1):
            for j in range(m if fecha_u else m - 1):
                k = (j + 1) % m
                uv = [UV(i, j), UV(i, j + 1), UV(i + 1, j + 1), UV(i + 1, j)]
                self.face([i0 + i * m + j, i0 + i * m + k, i0 + (i + 1) * m + k, i0 + (i + 1) * m + j], uv, mat, suave)

    def tubo(self, pts, raios, mat, lados=8, tampa=True, esc=1.0, voltas=1, suave=True):
        pts = [np.asarray(p, float) for p in pts]
        if np.isscalar(raios): raios = [raios] * len(pts)
        comp = np.concatenate([[0], np.cumsum([np.linalg.norm(b - a) for a, b in zip(pts, pts[1:])])])
        aneis = []; u0 = None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)])
            u, v, d = base(d)
            if u0 is not None:
                u = u0 - d * (u0 @ d); u /= np.linalg.norm(u); v = np.cross(d, u)
            u0 = u
            aneis.append([p + raios[i] * (math.cos(t) * u + math.sin(t) * v) for t in np.arange(lados) * 2 * math.pi / lados])
        self.grade(aneis, lambda i, j: (j / lados * voltas, comp[i] / esc), mat, suave, True)
        if tampa:
            for anel, inv in ((aneis[0], True), (aneis[-1], False)):
                i = self.pontos(anel); idx = list(range(i, i + lados))
                self.face(idx[::-1] if inv else idx, [(.5 + .1 * math.cos(k), .5 + .1 * math.sin(k)) for k in range(lados)], mat, False)

    def caixa(self, c, t, mat, R=None, chanfro=0.0, esc=1.0, mats=None):
        """Caixa centrada em c com tamanho t; chanfro arredonda as quinas; UV em metros / esc. mats: por eixo/lado, ex. {'+z': 'X'}."""
        c = np.asarray(c, float); h = np.asarray(t, float) / 2; R = np.eye(3) if R is None else R
        b = min(chanfro, h.min() * .95); mats = mats or {}
        def cor(eixo, s): return mats.get(("+" if s > 0 else "-") + "xyz"[eixo], mat)
        P = lambda q: c + R @ np.asarray(q)
        for e in range(3):
            a, d = (e + 1) % 3, (e + 2) % 3
            for s in (-1, 1):
                q = []
                for sa, sd in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    x = np.zeros(3); x[e] = s * h[e]; x[a] = sa * (h[a] - b); x[d] = sd * (h[d] - b); q.append(x)
                if s < 0: q = q[::-1]
                if e == 0: uv = [(x[1] / esc, x[2] / esc) for x in q]
                elif e == 1: uv = [(x[0] / esc, x[2] / esc) for x in q]
                else: uv = [(x[0] / esc, x[1] / esc) for x in q]
                i = self.pontos([P(x) for x in q]); self.face(range(i, i + 4), uv, cor(e, s))
        if b > 0:
            for e in range(3):
                a, d = (e + 1) % 3, (e + 2) % 3
                for sa in (-1, 1):
                    for sd in (-1, 1):
                        q = []
                        for se, k in ((-1, 0), (1, 0), (1, 1), (-1, 1)):
                            x = np.zeros(3); x[e] = se * (h[e] - b); x[a] = sa * (h[a] - (b if k else 0)); x[d] = sd * (h[d] - (0 if k else b)); q.append(x)
                        if sa * sd < 0: q = q[::-1]
                        q = q[::-1]
                        i = self.pontos([P(x) for x in q]); self.face(range(i, i + 4), [(x[e] / esc, (x[a] + x[d]) / esc) for x in q], mat)
            for sx in (-1, 1):
                for sy in (-1, 1):
                    for sz in (-1, 1):
                        s = np.array([sx, sy, sz]); q = [s * (h - b * (1 - np.eye(3)[k])) for k in range(3)]
                        if sx * sy * sz < 0: q = q[::-1]
                        i = self.pontos([P(x) for x in q]); self.face(range(i, i + 3), [(0, 0), (.01, 0), (0, .01)], mat)

    def giro(self, perfil, mat, lados=16, centro=(0, 0, 0), esc=1.0, voltas=1, R=None, suave=True):
        """Perfil [(raio, z)] girado em volta de z, de baixo para cima com a normal para fora."""
        R = np.eye(3) if R is None else R; c = np.asarray(centro, float)
        comp = np.concatenate([[0], np.cumsum([math.dist(a, b) for a, b in zip(perfil, perfil[1:])])])
        an = [[c + R @ np.array([r * math.cos(t), r * math.sin(t), z]) for t in np.arange(lados) * 2 * math.pi / lados] for r, z in perfil]
        self.grade(an, lambda i, j: (j / lados * voltas, comp[i] / esc), mat, suave, True)

    def quad(self, q, mat, uv=((0, 0), (1, 0), (1, 1), (0, 1)), suave=False):
        i = self.pontos(q); self.face(range(i, i + 4), uv, mat, suave)

    def junta(self, o, R=None, d=(0, 0, 0), esc=1.0, troca=None):
        R = np.eye(3) if R is None else R; i = len(self.v)
        self.v.extend([tuple(R @ (np.array(p) * esc) + np.asarray(d, float)) for p in o.v])
        for f, uv, m, s in zip(o.f, o.uv, o.m, o.s):
            nome = o.mats[m]; self.face([k + i for k in f], uv, (troca or {}).get(nome, nome), s)

    def tris(self): return sum(len(f) - 2 for f in self.f)

    def para_blender(self, nome):
        import bpy
        me = bpy.data.meshes.new(nome); me.from_pydata(self.v, [], self.f)
        for m in self.mats: me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
        me.polygons.foreach_set("material_index", self.m); me.polygons.foreach_set("use_smooth", self.s)
        uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", [c for f in self.uv for u in f for c in u])
        me.update(); me.validate(clean_customdata=False)
        import bmesh
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(ob)
        return ob
