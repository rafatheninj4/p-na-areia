"""
Gente na praia: os atletas novos (Piloto_M e Piloto_F) em versão leve (~5 mil triângulos), posados por código e sem esqueleto.
Cada pessoa usa uma textura só, já com tom de pele, roupa e cabelo pintados; as cores estão em LOOKS.
Uso: python Tools/Blender/ambiente/torcida.py [Nome ...]  ->  Modelos/Banhista<Nome>.fbx e Texturas/Banhista<corpo>_<n>.jpg
"""
import bpy, bmesh, math, os, sys      # bpy primeiro: é ele que traz o bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from modelos import SAIDA, RAIZ
from texturas import SAIDA as TEX
BASE = os.path.join(RAIZ, "Assets", "Art", "Characters", "Base")
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
LADO = 1024
TRIS = {"corpo": 3300, "cabeca": 1900}


def dobrar(rig, osso, *giros):
    """Gira o osso em eixos do mundo, em volta da própria cabeça. giros: (eixo, graus)."""
    pb = rig.pose.bones["mixamorig:" + osso]
    for eixo, g in giros:
        m = rig.matrix_world @ pb.matrix; c = m.translation
        pb.matrix = rig.matrix_world.inverted() @ Matrix.Translation(c) @ Matrix.Rotation(math.radians(g), 4, eixo) @ Matrix.Translation(-c) @ m
        bpy.context.view_layer.update()


def bracos(rig, desce=38, frente=0, cot=12):
    """Os atletas novos já nascem de braços baixos: `desce` conta a partir dos 45 graus."""
    for s, l in ((1, "Left"), (-1, "Right")):
        dobrar(rig, l + "Arm", (Y, s * (desce - 32)), (X, -frente)); dobrar(rig, l + "ForeArm", (X, -cot))


def em_pe(r):
    bracos(r, 34, 4, 14); dobrar(r, "Hips", (Y, 3)); dobrar(r, "RightUpLeg", (Y, -6), (X, -10)); dobrar(r, "RightLeg", (X, 16)); dobrar(r, "LeftUpLeg", (Y, 6)); dobrar(r, "Head", (Z, 22))

def cintura(r):
    for s, l in ((1, "Left"), (-1, "Right")): dobrar(r, l + "Arm", (Y, s * 14), (X, 18)); dobrar(r, l + "ForeArm", (Z, -s * 25), (Y, s * 78), (X, -12))
    dobrar(r, "LeftUpLeg", (Y, 5)); dobrar(r, "RightUpLeg", (Y, -5)); dobrar(r, "Head", (X, -4), (Z, -14))

def vibrando(r):
    for s, l in ((1, "Left"), (-1, "Right")): dobrar(r, l + "Shoulder", (Y, -s * 14)); dobrar(r, l + "Arm", (Y, -s * (62 if s > 0 else 50)), (X, -14)); dobrar(r, l + "ForeArm", (Y, -s * (74 if s > 0 else 92)))
    dobrar(r, "Spine1", (X, 7)); dobrar(r, "Head", (X, 8)); dobrar(r, "LeftUpLeg", (X, -8)); dobrar(r, "LeftLeg", (X, 16))

def andando(r):
    bracos(r, 38, 0, 22); dobrar(r, "LeftArm", (X, 24)); dobrar(r, "RightArm", (X, -26)); dobrar(r, "LeftUpLeg", (X, -24), (Y, 7)); dobrar(r, "LeftLeg", (X, 8)); dobrar(r, "RightUpLeg", (X, 18), (Y, -7)); dobrar(r, "RightLeg", (X, 26)); dobrar(r, "RightFoot", (X, 14)); dobrar(r, "Spine", (X, -3))

def sentado(r):
    mulher = "_F_" in r.name                                                 # o short largo do homem pede a mão mais alta, sobre a coxa
    dobrar(r, "Hips", (X, -17))                                              # tronco reclinado na lona
    for s, l in ((1, "Left"), (-1, "Right")): dobrar(r, l + "UpLeg", (X, -68 + s * 2), (Y, s * 4)); dobrar(r, l + "Leg", (X, 39 - s * 2)); dobrar(r, l + "Foot", (X, -6)); dobrar(r, l + "Arm", (Y, s * (30 if mulher else 4)), (X, -4 if mulher else -14)); dobrar(r, l + "ForeArm", (X, -22 if mulher else -26), (Z, -s * (14 if mulher else 4)))
    dobrar(r, "Head", (X, 14), (Z, 12))
    z = lambda osso: (r.matrix_world @ r.pose.bones["mixamorig:" + osso].head).z
    for l in ("Left", "Right"):                                               # calcanhar na areia: abre ou fecha o joelho (o quadril fica a 30,5 cm do chão)
        for _ in range(8):
            falta = z("Hips") - .305 + .075 - z(l + "Foot")
            if abs(falta) < .006: break
            dobrar(r, l + "Leg", (X, -math.degrees(falta / .42)))

def de_brucos(r):
    alvo = lambda osso: (r.matrix_world @ r.pose.bones["mixamorig:" + osso].head).y
    peito = alvo("Spine2") - .085                                             # plano da canga (na pose em pé, a frente é -y)
    for s, l in ((1, "Left"), (-1, "Right")):
        dobrar(r, l + "Shoulder", (Y, -s * 12)); dobrar(r, l + "Arm", (Y, -s * 78)); dobrar(r, l + "ForeArm", (Y, -s * 88))
        for osso, ponta in (("Arm", "ForeArm"), ("ForeArm", "Hand")):         # cotovelo e mão encostam na canga
            for _ in range(6):
                falta = alvo(l + ponta) - peito
                if abs(falta) < .006: break
                dobrar(r, l + osso, (X, math.degrees(falta / .27)))
        dobrar(r, l + "UpLeg", (X, -5)); dobrar(r, l + "Foot", (X, 55))
    dobrar(r, "Head", (Z, 60))



# nome: corpo (M/F = sexo; 1 = cabelo do atleta, 2 = boné), pose, tipo de apoio
GENTE = {"PeF": ("F1", em_pe, "chao"), "PeM": ("M2", cintura, "chao"), "VibraM": ("M1", vibrando, "chao"), "VibraF": ("F2", vibrando, "chao"),
         "AndaM": ("M2", andando, "chao"), "AndaF": ("F1", andando, "chao"), "SentaF": ("F2", sentado, "cadeira"), "SentaM": ("M1", sentado, "cadeira"), "DeitaF": ("F1", de_brucos, "canga")}

# tom de pele (TonsDePele em Aparencia.cs), camisa, estampa da camisa, bermuda, barra da bermuda, cabelo, boné
LOOKS = [
    (2, "F4F1E8", "F4F1E8", "1F3F73", "1F3F73", "5A3A22", "C8452E"),
    (4, "F0B429", "F7F2E4", "20242B", "F0B429", "1A1412", "F4F1E8"),
    (6, "E8604C", "E8604C", "F4F1E8", "F4F1E8", "14100F", "1F3F73"),
    (3, "F4F1E8", "F4F1E8", "2F9E8F", "2F9E8F", "2A1B12", "20242B"),
    (5, "8FC7E8", "8FC7E8", "E07B39", "F4F1E8", "1E1512", "2F9E8F"),
]
TONS = ["F6E6DA", "EED3BD", "E0BC9A", "C99A72", "A87650", "8A5A3A", "6E4429", "55331F"]
LISTRAS = {3: "1F3F73"}                                                       # visual com camisa listrada: cor da listra
CINTURA = {"M": 1.05, "F": 1.04}                                             # altura que separa a camisa da bermuda
CRANIO = {"M": ((0, .012, 1.692), (.089, .112, .122)), "F": ((0, -.012, 1.622), (.087, .106, .118))}


def linear(h):
    c = np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255
    return np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)


def imagem(arq, cor):
    from PIL import Image
    a = np.asarray(Image.open(arq).convert("RGB").resize((LADO, LADO), Image.LANCZOS), np.float32) / 255
    return np.where(a > .04045, ((a + .055) / 1.055) ** 2.4, a / 12.92) if cor else a


def amostrar(img, uv):
    n = img.shape[0]; x = np.clip((uv[:, 0] % 1) * n - .5, 0, n - 1.001); y = np.clip((1 - uv[:, 1] % 1) * n - .5, 0, n - 1.001)
    i, j = x.astype(int), y.astype(int); fx, fy = (x - i)[:, None], (y - j)[:, None]
    return (img[j, i] * (1 - fx) + img[j, i + 1] * fx) * (1 - fy) + (img[j + 1, i] * (1 - fx) + img[j + 1, i + 1] * fx) * fy


def bone(corpo):
    """Boné: calota sobre o crânio e aba curva para a frente (-y)."""
    c, r = map(np.array, CRANIO[corpo]); bm = bmesh.new(); N, A = 28, 7; anel = []
    alt = np.array([1, 1, .80])                                               # mais baixo que o crânio + cabelo: não vira capacete
    for a in range(A):
        t = a / A * math.pi / 2; e = math.cos(t) ** .75; f = math.sin(t)
        anel.append([bm.verts.new(c + r * 1.11 * alt * np.array([e * math.sin(2 * math.pi * i / N), -e * math.cos(2 * math.pi * i / N), f]) + (0, 0, .034 + .010 * math.cos(2 * math.pi * i / N) * math.cos(t))) for i in range(N)])
    topo = bm.verts.new(c + r * 1.11 * alt * np.array([0, 0, 1]) + (0, 0, .034))
    for a in range(A - 1):
        for i in range(N): bm.faces.new([anel[a][i], anel[a][(i + 1) % N], anel[a + 1][(i + 1) % N], anel[a + 1][i]])
    for i in range(N): bm.faces.new([anel[-1][i], anel[-1][(i + 1) % N], topo])
    M, K = 13, 4; aba = [[], []]
    for lado, dz in ((0, .004), (1, -.004)):
        for k in range(K):
            linha = []
            for m in range(M):
                u = (m / (M - 1) - .5) * 2; f = k / (K - 1); ang = u * 1.12
                p = c + r * 1.10 * np.array([math.sin(ang), -math.cos(ang), 0]) + (0, 0, .040 + .010 * math.cos(ang))
                linha.append(bm.verts.new(p + np.array([math.sin(ang) * .012 * f, -f * .112 * math.sqrt(max(0, 1 - u * u * .92)), -f * .016 - .020 * u * u * f + dz * (1 - f * .4)])))
            aba[lado].append(linha)
        for k in range(K - 1):
            for m in range(M - 1): q = [aba[lado][k][m], aba[lado][k][m + 1], aba[lado][k + 1][m + 1], aba[lado][k + 1][m]]; bm.faces.new(q[::-1] if lado == 0 else q)
    for m in range(M - 1): bm.faces.new([aba[0][-1][m], aba[0][-1][m + 1], aba[1][-1][m + 1], aba[1][-1][m]])
    for f in bm.faces: f.smooth = True
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("Bone"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("Bone", me); bpy.context.scene.collection.objects.link(o)
    o.vertex_groups.new(name="mixamorig:Head").add(list(range(len(me.vertices))), 1, "REPLACE"); return o


def ativar(*obs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]


def leve(qual):
    """Abre o atleta, põe o boné se pedir, simplifica, abre as UVs e assa as texturas. Deixa na cena só o esqueleto e a malha leve."""
    g = qual[0]; bpy.ops.wm.read_homefile(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(BASE, f"Piloto_{g}.fbx"))
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE"); alta = next(o for o in bpy.data.objects if o.type == "MESH")
    for m in list(alta.modifiers): alta.modifiers.remove(m)
    mw = alta.matrix_world.copy(); alta.parent = None; alta.data.transform(mw); alta.matrix_world = Matrix(); me = alta.data
    cor = {n: imagem(os.path.join(BASE, f"Piloto_{g}.fbm", n + "_cor.png"), True) for n in ("Corpo", "Cabeca")}; masc = {n: imagem(os.path.join(BASE, f"Piloto_{g}.fbm", n + "_mascara.png"), False) for n in ("Corpo", "Cabeca")}
    from scipy.ndimage import maximum_filter, minimum_filter, gaussian_filter
    for n, m in masc.items(): T = m[..., 1]; borda = gaussian_filter((maximum_filter(T, 9) - minimum_filter(T, 9)) * (minimum_filter(m[..., 0] + T, 5) > .8), 1.5); masc[n] = np.dstack([m, borda])     # 4º canal: contorno da estampa
    me.calc_loop_triangles(); nv, nt = len(me.vertices), len(me.loop_triangles)
    co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    tri = np.empty(nt * 3, int); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(-1, 3)
    lac = np.empty(nt * 3, int); me.loop_triangles.foreach_get("loops", lac); lac = lac.reshape(-1, 3)
    mat = np.empty(nt, int); me.loop_triangles.foreach_get("material_index", mat); uv = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    nomes = [m.name.split(".")[0] for m in me.materials]
    if qual[1] == "2":                                                        # cabelo achatado para caber no boné
        c, r = map(np.array, CRANIO[g]); d = (co - c) / r; e = np.linalg.norm(d, axis=1); cabeca = np.zeros(nv, bool); cabeca[tri[mat == nomes.index("Cabeca")]] = True
        mexe = cabeca & (e > 1) & ((co[:, 2] > c[2] + .035) | ((co[:, 1] > .05) & (co[:, 2] > c[2] - .05))); novo = c + d / e[:, None] * (1 + .06 * np.minimum(e - 1, .4))[:, None] * r
        co[mexe] = novo[mexe]; alto = mexe & (co[:, 2] > c[2] + .05); co[alto, 2] = c[2] + .05 + (co[alto, 2] - c[2] - .05) * .80; me.vertices.foreach_set("co", co.ravel()); me.update()
    arvore = BVHTree.FromPolygons([tuple(p) for p in co], [tuple(int(i) for i in t) for t in tri])
    partes = []
    for k, n in enumerate(nomes):                                             # corpo e cabeça simplificados à parte: o rosto guarda mais detalhe
        o = alta.copy(); o.data = me.copy(); bpy.context.scene.collection.objects.link(o); bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != k], context="FACES"); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0003); bm.to_mesh(o.data); q = sum(len(f.verts) - 2 for f in bm.faces); bm.free()
        d = o.modifiers.new("d", "DECIMATE"); d.ratio = min(1, TRIS[n.lower()] / q); ativar(o); bpy.ops.object.modifier_apply(modifier="d"); partes.append(o)
    bpy.data.objects.remove(alta); nb = 0
    if qual[1] == "2": b = bone(g); nb = len(b.data.vertices); partes.append(b)
    ativar(*partes); bpy.ops.object.join(); o = partes[0]; m2 = o.data; m2.materials.clear(); m2.materials.append(bpy.data.materials.new("Banhista" + qual))
    for p in m2.polygons: p.material_index = 0; p.use_smooth = True
    while m2.uv_layers: m2.uv_layers.remove(m2.uv_layers[0])
    m2.uv_layers.new(name="UVMap"); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.004); bpy.ops.object.mode_set(mode="OBJECT")
    # assar: cada ponto da textura nova busca o ponto mais perto na malha original
    m2.calc_loop_triangles(); L2 = m2.uv_layers.active.data; pos = np.zeros((LADO, LADO, 3), np.float32); tem = np.zeros((LADO, LADO), np.int8); limite = len(m2.vertices) - nb
    for t in m2.loop_triangles:
        q = np.array([L2[i].uv for i in t.loops]) * LADO; q[:, 1] = LADO - q[:, 1]; P = np.array([m2.vertices[i].co for i in t.vertices]); x0, y0 = np.maximum(np.floor(q.min(0) - 1).astype(int), 0); x1, y1 = np.minimum(np.ceil(q.max(0) + 1).astype(int), LADO - 1)
        yy, xx = np.mgrid[y0:y1 + 1, x0:x1 + 1]; a, b, c = q; det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9: continue
        px, py = xx + .5 - a[0], yy + .5 - a[1]; u = (px * (c[1] - a[1]) - (c[0] - a[0]) * py) / det; v = ((b[0] - a[0]) * py - px * (b[1] - a[1])) / det; w = 1 - u - v
        ok = (u > -.02) & (v > -.02) & (w > -.02)
        pos[yy[ok], xx[ok]] = np.stack([w[ok], u[ok], v[ok]], 1) @ P; tem[yy[ok], xx[ok]] = 2 if t.vertices[0] >= limite else 1
    yy, xx = np.nonzero(tem == 1); p = pos[yy, xx]; achado = [arvore.find_nearest(Vector(q)) for q in p]; f = np.array([a[2] for a in achado]); h = np.array([a[0] for a in achado])
    A, B, C = (co[tri[f, i]] for i in range(3)); v0, v1, v2 = B - A, C - A, h - A; d00, d01, d11, d20, d21 = ((i * j).sum(1) for i, j in ((v0, v0), (v0, v1), (v1, v1), (v2, v0), (v2, v1))); den = d00 * d11 - d01 * d01 + 1e-20
    v = np.clip((d11 * d20 - d01 * d21) / den, 0, 1); w = np.clip((d00 * d21 - d01 * d20) / den, 0, 1); u = 1 - v - w; st = uv[lac[f, 0]] * u[:, None] + uv[lac[f, 1]] * v[:, None] + uv[lac[f, 2]] * w[:, None]
    C0, M0 = np.zeros((len(p), 3), np.float32), np.zeros((len(p), 4), np.float32)
    for k, n in enumerate(nomes): s = mat[f] == k; C0[s], M0[s] = amostrar(cor[n], st[s]), amostrar(masc[n], st[s])
    pintar(qual, C0, M0, p, mat[f] == nomes.index("Cabeca"), tem, yy, xx, pos)
    o.parent = rig; mod = o.modifiers.new("a", "ARMATURE"); mod.object = rig; return rig, o


def pintar(qual, cor, masc, p, cabeca, tem, yy, xx, pos):
    from PIL import Image; from scipy import ndimage
    luz = cor @ np.array([.3, .59, .11]); S, T, pele, contorno = masc.T; c, r = map(np.array, CRANIO[qual[0]]); a = lambda v, i, f: np.clip((v - i) / (f - i), 0, 1)
    face = (p[:, 1] < -.055) & (p[:, 2] < c[2] + .055); cabelo = cabeca * (1 - pele) * (1 - face) * (p[:, 2] > c[2] - .09)
    sat = (cor.max(1) - cor.min(1)) / (cor.max(1) + 1e-6); pulso = (~cabeca) * (1 - np.clip(S + T + pele, 0, 1)) * a(luz, .15, .3) * a(sat, .45, .25) * (abs(p[:, 0]) > .30)
    cima = a(p[:, 2], CINTURA[qual[0]] - .004, CINTURA[qual[0]] + .004)[:, None]; mpele = np.median(cor[(pele > .9) & ~cabeca], 0)
    perto = ndimage.distance_transform_edt(tem == 0, return_distances=False, return_indices=True)
    for n, (tom, camisa, estampa, bermuda, barra, cab, bon) in enumerate(LOOKS):
        fator = linear(TONS[tom]) / linear(TONS[3]); base = cor * (1 - pele[:, None]) + cor * fator * pele[:, None]
        base = base * (1 - pulso[:, None]) + mpele * fator * np.clip(luz / .75, .5, 1.1)[:, None] * pulso[:, None]
        luzp = luz / (.1365 * S + .3796 * T + 1e-4) * (S + T); luzp = luzp + (np.maximum(luzp, .97) - luzp) * np.clip(contorno * 1.6, 0, 1); liso = luzp[:, None] ** .8 * (S + T)[:, None] * .85     # cor única: some a marca da onda
        if n in LISTRAS: faixa = a(np.sin(p[:, 2] * 2 * math.pi / .062), .1, .35)[:, None]; cam = linear(camisa) * (1 - faixa) + linear(LISTRAS[n]) * faixa
        else: cam = None
        tecido = lambda cp, cd: cp * liso if np.array_equal(cp, cd) else cp * .85 * (luz / .1365)[:, None] ** .8 * S[:, None] + cd * .85 * (luz / .3796)[:, None] ** .8 * T[:, None]
        res = base * np.clip(1 - S - T, 0, 1)[:, None] + (tecido(linear(camisa), linear(estampa)) if cam is None else tecido(cam, cam)) * cima + tecido(linear(bermuda), linear(barra)) * (1 - cima)
        k = cabelo[:, None]; res = res * (1 - k) + linear(cab) * np.clip(.55 + 5 * luz, .5, 1.9)[:, None] * k
        img = np.zeros((LADO, LADO, 3)); img[yy, xx] = np.clip(res, 0, 1); by, bx = np.nonzero(tem == 2); q = pos[by, bx]
        img[by, bx] = linear(bon) * .85 * (1 - .25 * (np.abs(np.sin(np.arctan2(q[:, 0], q[:, 1] - c[1]) * 3)) < .05) * (q[:, 2] > c[2] + .06))[:, None]
        img = img[perto[0], perto[1]]; img = np.where(img > .0031308, 1.055 * np.maximum(img, 1e-9) ** (1 / 2.4) - .055, img * 12.92)
        Image.fromarray((np.clip(img, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(TEX, f"Banhista{qual}_{n}.jpg"), quality=90)


def gerar(nome, rig, molde):
    qual, pose, apoio = GENTE[nome]
    for pb in rig.pose.bones: pb.matrix_basis = Matrix()
    bpy.context.view_layer.update(); pose(rig); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(molde.evaluated_get(dg)); me.transform(molde.matrix_world); me.name = "Banhista" + nome; final = bmesh.new(); final.from_mesh(me); uvf = final.loops.layers.uv.active
    canga = "Canga" if apoio == "canga" else None
    if apoio == "canga":
        bmesh.ops.rotate(final, verts=final.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, "X"))     # de costas para cima, cabeça em -y
        co = np.array([v.co for v in final.verts]); c = co.mean(0); tronco = (np.abs(co[:, 0] - c[0]) < .13) & (co[:, 1] > np.percentile(co[:, 1], 30)) & (co[:, 1] < np.percentile(co[:, 1], 75)); bmesh.ops.translate(final, verts=final.verts, vec=(-c[0], -(co[:, 1].min() + co[:, 1].max()) / 2, .050 - np.percentile(co[tronco, 2], 4)))
        N = 9; P = [[final.verts.new(((i / (N - 1) - .5) * 1.05, (j / (N - 1) - .5) * 1.95, .040 + .010 * math.sin(i * 1.9 + j) * math.sin(j * 1.3))) for i in range(N)] for j in range(N)]
        for j in range(N - 1):
            for i in range(N - 1):
                g = final.faces.new([P[j][i], P[j][i + 1], P[j + 1][i + 1], P[j + 1][i]]); g.material_index = 1; g.smooth = True
                for l, (a, b) in zip(g.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uvf].uv = (a / 2, b / 2)
    else:
        z = np.array([v.co.z for v in final.verts]); quad = rig.matrix_world @ rig.pose.bones["mixamorig:Hips"].head
        bmesh.ops.translate(final, verts=final.verts, vec=(-quad.x, -quad.y + (-.03 if apoio == "cadeira" else 0), -z.min() if apoio == "chao" else .305 - quad.z))
    final.to_mesh(me); final.free()
    if canga: me.materials.append(bpy.data.materials.get(canga) or bpy.data.materials.new(canga))
    ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob); ativar(ob); p = os.path.join(SAIDA, me.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
    print("[torcida]", me.name, sum(len(q.vertices) - 2 for q in me.polygons), "triângulos, base z %.2f" % min(v.co.z for v in me.vertices), flush=True)
    bpy.data.objects.remove(ob)


if __name__ == "__main__":
    pedidos = [a for a in sys.argv[1:] if a in GENTE] or list(GENTE)
    for qual in sorted({GENTE[n][0] for n in pedidos}):
        rig, molde = leve(qual)
        for n in pedidos:
            if GENTE[n][0] == qual: gerar(n, rig, molde)
