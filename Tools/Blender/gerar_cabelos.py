"""
Mechas de cabelo geradas por código por cima dos cabelos do MakeHuman (que sozinhos parecem um capacete).

Uso:  blender -b --python Tools/Blender/gerar_cabelos.py [-- Cabelo_M_Short02 ...]
      (ou python com o módulo bpy do PyPI)

Para cada Assets/Art/Characters/Hair/Cabelo_<id>_<nome>.fbx:
  1. a textura de fios (cabelo_mechas.png) é desenhada por código: centenas de fios com raiz escura,
     brilho variado, ondulação e ponta afinando no alfa;
  2. o cabelo original vira a "base" (volume e cor por baixo);
  3. centenas de mechas (tiras finas com a textura de fios) nascem na superfície da base e caminham
     sobre ela seguindo um penteado (curto: do redemoinho para fora; rabo/trança: para o prendedor e
     depois para baixo; afro: curtinhas, levantadas e em todas as direções);
  4. cada mecha herda os pesos do esqueleto do ponto da base mais próximo e usa a normal da base
     (luz suave, sem cara de papel);
  5. o FBX é reexportado com a base e as mechas, no mesmo esqueleto.
A base original fica guardada em ArtSource/Characters/Hair/ para o script poder rodar de novo.
"""
import bpy, bmesh, os, sys, math, random, shutil
import numpy as np
import zlib
from PIL import Image
from mathutils import Vector
from mathutils.geometry import barycentric_transform, intersect_point_tri
from mathutils.bvhtree import BVHTree

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
HAIR = os.path.join(RAIZ, "Assets", "Art", "Characters", "Hair")
TEX_DIR = os.path.join(HAIR, "Texturas")
FONTE = os.path.join(RAIZ, "ArtSource", "Characters", "Hair")
TEX = os.path.join(TEX_DIR, "cabelo_mechas.png")
VARIANTES = 4

# penteado: tipo de fluxo, quantidade de mechas, comprimento (m), largura (m), quanto levanta da base (m)
ESTILOS = {
    "Short01":    dict(fluxo="curto", n=760, comp=(0.036, 0.062), larg=(0.006, 0.010), sobe=0.0030),
    "Short02":    dict(fluxo="curto", n=800, comp=(0.044, 0.076), larg=(0.006, 0.010), sobe=0.0035),
    "Short04":    dict(fluxo="curto", n=760, comp=(0.024, 0.042), larg=(0.005, 0.008), sobe=0.0022),
    "Afro01":     dict(fluxo="afro", n=1700, comp=(0.014, 0.024), larg=(0.005, 0.008), sobe=0.009),
    "Ponytail01": dict(fluxo="rabo", n=1000, comp=(0.065, 0.115), larg=(0.006, 0.010), sobe=0.0025),
    "Braid01":    dict(fluxo="rabo", n=1000, comp=(0.060, 0.105), larg=(0.006, 0.010), sobe=0.0025),
    "Bob02":      dict(fluxo="chanel", n=1000, comp=(0.080, 0.140), larg=(0.007, 0.012), sobe=0.0030),
}


def log(*a):
    print("[cabelos]", *a, flush=True)


# ----------------------------------------------------------------------------- textura de fios

COR_MEDIA = np.array([66, 45, 32], np.float32) / 255       # castanho escuro; AtletaVisual.CorMediaCabelo usa o mesmo valor para tingir


def desenhar_textura(caminho, seed=7):
    """Atlas com 4 variações de mecha lado a lado. Raiz em cima (v=1), ponta embaixo (v=0)."""
    rng = np.random.default_rng(seed)
    L, A = 256, 1024
    img = np.zeros((A, L * VARIANTES, 4), dtype=np.float32)
    yy, xx = np.mgrid[0:A, 0:L].astype(np.float32)
    for var in range(VARIANTES):
        tom, alfa = np.full((A, L), .7, np.float32), np.zeros((A, L), np.float32)
        tufos = rng.uniform(26, L - 26, 5)                                     # os fios se juntam em tufos na ponta
        for k in range([125, 150, 110, 140][var]):
            x0 = rng.uniform(12, L - 12); borda = abs(x0 / L - .5) * 2           # fio da beirada nasce mais tarde e acaba antes
            ini, fim = A * (rng.uniform(0, .07) + .10 * borda ** 3), A * (rng.uniform(.62, 1.0) - .22 * borda ** 2)
            t = np.clip((yy[:, 0] - ini) / (fim - ini), 0, 1); dentro = (yy[:, 0] >= ini) & (yy[:, 0] <= fim)
            alvo = tufos[np.argmin(np.abs(tufos - x0))]
            xc = x0 + rng.uniform(0, 3) * np.sin(yy[:, 0] * rng.uniform(1, 3) * 2 * math.pi / A + rng.uniform(0, 6.3)) + (alvo - x0) * .55 * t ** 2.5
            meia = rng.uniform(2.0, 4.4) * np.clip((1 - t) / .45, 0, 1) ** .6 * np.clip(t / .03, 0, 1) * dentro
            d = np.abs(xx - xc[:, None]); a = np.clip(meia[:, None] - d + .5, 0, 1)
            brilho = rng.choice([rng.uniform(.45, .8), rng.uniform(.8, 1.15), rng.uniform(1.15, 1.75)], p=[.35, .45, .20])
            luz = brilho * (.86 + .20 * t[:, None]) * (1 - .35 * np.clip(d / np.maximum(meia[:, None], .5), 0, 1) ** 2)
            tom = tom * (1 - a) + luz * a; alfa = np.maximum(alfa, a)
        tom /= tom[alfa > .5].mean()
        quente = np.clip(tom[..., None], .3, 2.2) ** np.array([1.05, 1.0, .92])   # fio claro puxa para o dourado
        img[:, var * L:(var + 1) * L, :3] = np.clip(COR_MEDIA * quente, 0, 1)
        img[:, var * L:(var + 1) * L, 3] = alfa
    os.makedirs(os.path.dirname(caminho), exist_ok=True)
    Image.fromarray((img * 255 + .5).astype(np.uint8)).save(caminho)
    log("textura", caminho)


def igualar_base(nome_fbx):
    """
    As texturas do MakeHuman vão do quase preto ao cinza claro: guarda a original em ArtSource e deixa a do jogo na cor das mechas.
    Devolve o alfa (de baixo para cima, como a UV) para as mechas só nascerem onde há cabelo.
    """
    jogo = os.path.join(HAIR, nome_fbx + ".fbm"); fonte = os.path.join(FONTE, nome_fbx + ".fbm"); os.makedirs(fonte, exist_ok=True)
    arq = next(f for f in os.listdir(jogo) if f.endswith("_diffuse.png")); original = os.path.join(fonte, arq)
    if not os.path.isfile(original): shutil.copy2(os.path.join(jogo, arq), original)
    a = np.asarray(Image.open(original).convert("RGBA").resize((1024, 1024), Image.LANCZOS)).astype(np.float32) / 255
    lum = a[..., :3].mean(-1); cheio = a[..., 3] > .5; rel = (lum - lum[cheio].mean()) / (lum[cheio].std() + 1e-4)
    a[..., :3] = np.clip(COR_MEDIA * (.86 + .20 * np.clip(rel, -2, 2.5))[..., None], 0, 1)      # um pouco mais escura: é a sombra entre as mechas
    Image.fromarray((a * 255 + .5).astype(np.uint8)).save(os.path.join(jogo, arq))
    return a[::-1, :, 3]


# ----------------------------------------------------------------------------- mechas

def tem_cabelo(f, p, uv, alfa):
    """A textura da base é opaca no ponto p da face f? (a malha do MakeHuman tem abas transparentes na testa e na têmpora)"""
    ls = f.loops
    for k in range(1, len(ls) - 1):
        q = barycentric_transform(p, ls[0].vert.co, ls[k].vert.co, ls[k + 1].vert.co, *(l[uv].uv.to_3d() for l in (ls[0], ls[k], ls[k + 1])))
        if k == len(ls) - 2 or intersect_point_tri(p, ls[0].vert.co, ls[k].vert.co, ls[k + 1].vert.co): break
    A = alfa.shape[0]; x, y = int((q.x % 1) * A) % A, int((q.y % 1) * A) % A
    return alfa[max(y - 6, 0):y + 7, max(x - 6, 0):x + 7].mean() > .5


def amostrar(bm, n, centro, rng, alfa):
    """Pontos na superfície externa da base, proporcional à área, só onde a textura tem cabelo."""
    uv = bm.loops.layers.uv.active
    faces = [f for f in bm.faces if f.normal.dot((f.calc_center_median() - centro).normalized()) > 0.15]
    areas = np.array([f.calc_area() for f in faces])
    escolha = rng.choice(len(faces), size=n * 3, p=areas / areas.sum())
    pts = []
    for i in escolha:
        f = faces[i]
        vs = [v.co for v in f.verts]
        a, b = sorted(rng.random(2))
        tri = (vs[0], vs[1 + int(rng.integers(0, len(vs) - 2))], vs[2 + int(rng.integers(0, len(vs) - 2)) if len(vs) > 3 else 2])
        p = tri[0] * a + tri[1] * (b - a) + tri[2] * (1 - b)
        if not tem_cabelo(f, p, uv, alfa): continue
        pts.append((p, f.normal.copy()))
        if len(pts) == n: break
    return pts


def direcao(estilo, p, n, M, rng):
    g = Vector((0, 0, -1))
    if estilo == "curto":
        d = (p - M["redemoinho"]) + g * 0.04
        if p.y < M["testa_y"] + 0.03 and p.z > M["testa_z"]:   # franja penteada para a frente/lado
            d = Vector((0.4, -1, -0.3))
    elif estilo == "chanel":
        d = (p - M["redemoinho"]) * 0.5 + g * 0.12
    elif estilo == "rabo":
        if p.z > M["prendedor"].z - 0.01 and (p - M["prendedor"]).length > 0.035 and p.y < M["prendedor"].y + 0.01:
            d = M["prendedor"] - p          # puxado para o prendedor
        else:
            d = g + Vector((0, 0.15, 0))   # rabo cai
    else:  # afro
        d = Vector(rng.normal(0, 1, 3)) + n * 0.8
    d = d - n * d.dot(n)
    if d.length < 1e-5:
        d = Vector((0, 0, -1)) - n * n.z
    return d.normalized()


def gerar_mechas(base, estilo, M, rng, alfa):
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new()
    bm.from_mesh(base.data)
    bm.transform(base.matrix_world)
    bm.normal_update()
    bvh = BVHTree.FromBMesh(bm)
    centro = M["cabeca"]
    raizes = amostrar(bm, estilo["n"], centro, rng, alfa)
    bm.faces.ensure_lookup_table(); uv_base = bm.loops.layers.uv.active

    saida = bmesh.new()
    uv = saida.loops.layers.uv.new("UVMap")
    normais = []
    S = 3 if estilo["fluxo"] == "afro" else 5
    for p, n in raizes:
        comp = rng.uniform(*estilo["comp"])
        larg = rng.uniform(*estilo["larg"])
        var = int(rng.integers(0, VARIANTES))
        torcao = rng.normal(0, 0.18 if estilo["fluxo"] != "afro" else 1.0)
        caminho = []
        q, nq = p.copy(), n.copy()
        # A mecha não passa da beirada do cabelo: encurta até a ponta cair em cima dele (só no curto; no comprido a ponta sobra mesmo).
        if estilo["fluxo"] in ("curto", "rabo"):
            for _ in range(4):
                fim = bvh.find_nearest(p + direcao(estilo["fluxo"], p, n, M, rng) * comp * .8)
                if fim[0] is None or tem_cabelo(bm.faces[fim[2]], fim[0], uv_base, alfa): break
                comp *= .62
        passo = comp / S
        for i in range(S + 1):
            t = i / S
            sobe = estilo["sobe"] * (0.6 + 0.8 * math.sin(math.pi * min(t * 1.2, 1)))
            if estilo["fluxo"] == "afro":
                sobe = estilo["sobe"] * (0.5 + t)
            caminho.append((q + nq * sobe, nq.copy()))
            d = direcao(estilo["fluxo"], q, nq, M, rng)
            prox = q + d * passo
            hit = bvh.find_nearest(prox)
            if hit[0] is not None and (hit[0] - prox).length < 0.03:
                q, nq = hit[0], hit[1].normalized()
                if nq.dot((q - centro).normalized()) < 0:
                    nq = -nq
            else:
                q = prox   # passou da base (ponta do rabo): segue reto
        linhas = []
        for i, (c, nn) in enumerate(caminho):
            tang = (caminho[min(i + 1, S)][0] - caminho[max(i - 1, 0)][0]).normalized()
            lado = tang.cross(nn).normalized()
            lado = (lado * math.cos(torcao) + nn * math.sin(torcao)).normalized()
            w = larg * np.interp(i / S, (0, .2, .6, .8, 1), (.70, 1, .92, .75, .45))         # nasce e acaba fina: sem canto quadrado
            a = saida.verts.new(c - lado * w / 2)
            b = saida.verts.new(c + lado * w / 2)
            normais += [nn, nn]
            linhas.append((a, b))
        u0, u1 = var / VARIANTES + 0.01, (var + 1) / VARIANTES - 0.01
        for i in range(S):
            (a0, b0), (a1, b1) = linhas[i], linhas[i + 1]
            f = saida.faces.new((a0, b0, b1, a1))
            v0, v1 = 1 - i / S, 1 - (i + 1) / S
            for loop, (uu, vv) in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                loop[uv].uv = (uu, vv)
    me = bpy.data.meshes.new(base.name + "_Mechas")
    saida.to_mesh(me)
    saida.free()
    bm.free()
    obj = bpy.data.objects.new(base.name + "_Mechas", me)
    bpy.context.collection.objects.link(obj)
    for p in me.polygons:
        p.use_smooth = True
    me.normals_split_custom_set_from_vertices([tuple(n) for n in normais])
    # pesos do ponto da base mais próximo
    obj.parent = base.parent
    obj.matrix_parent_inverse = base.parent.matrix_world.inverted()
    kd_bm = [(base.matrix_world @ v.co, v) for v in base.data.vertices]
    from mathutils.kdtree import KDTree
    kd = KDTree(len(kd_bm))
    for i, (co, _) in enumerate(kd_bm):
        kd.insert(co, i)
    kd.balance()
    grupos = {g.index: g.name for g in base.vertex_groups}
    for g in base.vertex_groups:
        obj.vertex_groups.new(name=g.name)
    for v in me.vertices:
        _, i, _ = kd.find(v.co)
        for g in kd_bm[i][1].groups:
            if g.weight > 0.01:
                obj.vertex_groups[grupos[g.group]].add([v.index], g.weight, "REPLACE")
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = base.parent
    return obj


def material_mechas(img):
    m = bpy.data.materials.new("Cabelo_Mechas")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(t.outputs["Alpha"], b.inputs["Alpha"])
    b.inputs["Roughness"].default_value = 0.45
    m.blend_method = "CLIP" if hasattr(m, "blend_method") else None
    return m


def medidas(rig):
    def osso(n):
        return rig.matrix_world @ rig.data.bones["mixamorig:" + n].head_local
    cab = osso("Head")
    olho = osso("LeftEye")
    return {
        "cabeca": Vector((0, cab.y + 0.01, olho.z)),
        "redemoinho": Vector((0.015, cab.y + 0.03, olho.z + 0.11)),
        "testa_y": olho.y, "testa_z": olho.z + 0.035,
        "prendedor": Vector((0, cab.y + 0.085, olho.z + 0.03)),
    }


def processar(nome_fbx, img, mat):
    fbx = os.path.join(HAIR, nome_fbx + ".fbx")
    fonte = os.path.join(FONTE, nome_fbx + ".fbx")
    os.makedirs(FONTE, exist_ok=True)
    if not os.path.isfile(fonte):
        shutil.copy2(fbx, fonte)          # guarda a base original do MakeHuman
    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fonte)
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    base = next(o for o in bpy.data.objects if o.type == "MESH")
    estilo_nome = nome_fbx.split("_")[-1]
    estilo = ESTILOS[estilo_nome]
    rng = np.random.default_rng(zlib.crc32(nome_fbx.encode()))
    img = bpy.data.images.load(TEX, check_existing=True)
    mat = material_mechas(img)
    alfa = igualar_base(nome_fbx)
    for i in bpy.data.images:                       # a base passa a apontar para a textura do jogo
        if i.name.split(".")[0].endswith("_diffuse"): i.filepath = os.path.join(HAIR, nome_fbx + ".fbm", os.path.basename(i.filepath.replace("\\", "/")))
    M = medidas(rig)
    mechas = gerar_mechas(base, estilo, M, rng, alfa)
    mechas.data.materials.append(mat)
    # a base fica um tico para dentro, para as mechas cobrirem
    for v in base.data.vertices:
        v.co -= v.normal * 0.0015
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (rig, base, mechas))
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=fbx, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
        path_mode="RELATIVE", embed_textures=False, use_armature_deform_only=True,
    )
    log(nome_fbx, len(mechas.data.polygons) * 2, "triângulos de mechas")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    nomes = args or sorted(f[:-4] for f in os.listdir(HAIR) if f.startswith("Cabelo_") and f.endswith(".fbx"))
    if not args or not os.path.isfile(TEX): desenhar_textura(TEX)
    for n in nomes:
        processar(n, None, None)
    log("FIM_OK")
