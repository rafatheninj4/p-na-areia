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
from mathutils import Vector
from mathutils.bvhtree import BVHTree

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
HAIR = os.path.join(RAIZ, "Assets", "Art", "Characters", "Hair")
TEX_DIR = os.path.join(HAIR, "Texturas")
FONTE = os.path.join(RAIZ, "ArtSource", "Characters", "Hair")
TEX = os.path.join(TEX_DIR, "cabelo_mechas.png")
VARIANTES = 4

# penteado: tipo de fluxo, quantidade de mechas, comprimento (m), largura (m), quanto levanta da base (m)
ESTILOS = {
    "Short01":    dict(fluxo="curto", n=520, comp=(0.030, 0.050), larg=(0.010, 0.016), sobe=0.004),
    "Short02":    dict(fluxo="curto", n=560, comp=(0.035, 0.060), larg=(0.010, 0.016), sobe=0.005),
    "Short04":    dict(fluxo="curto", n=480, comp=(0.022, 0.038), larg=(0.008, 0.013), sobe=0.003),
    "Afro01":     dict(fluxo="afro", n=900, comp=(0.018, 0.030), larg=(0.010, 0.018), sobe=0.010),
    "Ponytail01": dict(fluxo="rabo", n=750, comp=(0.050, 0.090), larg=(0.010, 0.016), sobe=0.003),
    "Braid01":    dict(fluxo="rabo", n=700, comp=(0.045, 0.080), larg=(0.009, 0.014), sobe=0.003),
    "Bob02":      dict(fluxo="chanel", n=750, comp=(0.060, 0.110), larg=(0.012, 0.020), sobe=0.004),
}


def log(*a):
    print("[cabelos]", *a, flush=True)


# ----------------------------------------------------------------------------- textura de fios

def desenhar_textura(caminho, seed=7):
    """Atlas com 4 variações de mecha lado a lado. Raiz em cima (v=1), ponta embaixo (v=0)."""
    rng = np.random.default_rng(seed)
    L, A = 256, 1024
    img = np.zeros((A, L * VARIANTES, 4), dtype=np.float32)
    ys = np.arange(A)
    for var in range(VARIANTES):
        cor = np.zeros((A, L, 3), np.float32)
        alfa = np.zeros((A, L), np.float32)
        densidade = [110, 150, 90, 130][var]
        for _ in range(densidade):
            x0 = rng.uniform(8, L - 8)
            larg = rng.uniform(0.8, 2.6)
            comp = rng.uniform(0.55, 1.0)
            onda_a, onda_f, fase = rng.uniform(0, 3.5), rng.uniform(1, 4) * 2 * math.pi / A, rng.uniform(0, 6.3)
            brilho = rng.uniform(0.6, 1.45)
            fim = int(A * comp)
            yy = ys[:fim]
            t = yy / max(fim - 1, 1)
            xc = x0 + onda_a * np.sin(yy * onda_f + fase) + (t ** 2) * rng.uniform(-6, 6)
            # alfa: cheio na raiz, afina nos últimos 30 %
            a_long = np.clip((1 - t) / 0.3, 0, 1) ** 0.8
            for dx in range(-3, 4):
                xi = np.clip(np.round(xc + dx).astype(int), 0, L - 1)
                peso = np.clip(1 - np.abs(xc + dx - np.round(xc + dx) - dx * 0 + 0) * 0 - np.abs(dx) / (larg + 0.5), 0, 1)
                a = a_long * peso
                tom = brilho * (0.75 + 0.25 * t)       # raiz mais escura
                novo = np.maximum(alfa[yy, xi], a)
                mistura = np.where(a > alfa[yy, xi], 1.0, 0.35)
                for c in range(3):
                    cor[yy, xi, c] = cor[yy, xi, c] * (1 - mistura * a) + tom * mistura * a
                alfa[yy, xi] = novo
        base = np.array([0.105, 0.072, 0.050], np.float32)   # castanho escuro; o jogo pode tingir
        rgb = np.clip(cor * base[None, None, :] / np.maximum(alfa[..., None], 1e-3), 0, 1)
        rgb = np.where(alfa[..., None] > 0.01, rgb, base[None, None, :])
        img[:, var * L:(var + 1) * L, :3] = rgb
        img[:, var * L:(var + 1) * L, 3] = alfa
    os.makedirs(os.path.dirname(caminho), exist_ok=True)
    im = bpy.data.images.new("cabelo_mechas", L * VARIANTES, A, alpha=True)
    im.pixels.foreach_set(img[::-1].ravel())   # Blender guarda de baixo para cima: raiz fica em v=1
    im.filepath_raw = caminho
    im.file_format = "PNG"
    im.save()
    log("textura", caminho)


# ----------------------------------------------------------------------------- mechas

def amostrar(bm, n, centro, rng):
    """Pontos na superfície externa da base, proporcional à área."""
    faces = [f for f in bm.faces if f.normal.dot((f.calc_center_median() - centro).normalized()) > 0.15]
    areas = np.array([f.calc_area() for f in faces])
    escolha = rng.choice(len(faces), size=n, p=areas / areas.sum())
    pts = []
    for i in escolha:
        f = faces[i]
        vs = [v.co for v in f.verts]
        a, b = sorted(rng.random(2))
        tri = (vs[0], vs[1 + int(rng.integers(0, len(vs) - 2))], vs[2 + int(rng.integers(0, len(vs) - 2)) if len(vs) > 3 else 2])
        p = tri[0] * a + tri[1] * (b - a) + tri[2] * (1 - b)
        pts.append((p, f.normal.copy()))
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


def gerar_mechas(base, estilo, M, rng):
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new()
    bm.from_mesh(base.data)
    bm.transform(base.matrix_world)
    bm.normal_update()
    bvh = BVHTree.FromBMesh(bm)
    centro = M["cabeca"]
    raizes = amostrar(bm, estilo["n"], centro, rng)

    saida = bmesh.new()
    uv = saida.loops.layers.uv.new("UVMap")
    normais = []
    S = 5
    for p, n in raizes:
        comp = rng.uniform(*estilo["comp"])
        larg = rng.uniform(*estilo["larg"])
        var = int(rng.integers(0, VARIANTES))
        torcao = rng.normal(0, 0.35 if estilo["fluxo"] != "afro" else 1.0)
        caminho = []
        q, nq = p.copy(), n.copy()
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
            w = larg * (1 - 0.45 * i / S)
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
    rng = np.random.default_rng(abs(hash(nome_fbx)) % 2**32)
    img = bpy.data.images.load(TEX, check_existing=True)
    mat = material_mechas(img)
    M = medidas(rig)
    mechas = gerar_mechas(base, estilo, M, rng)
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
    desenhar_textura(TEX)
    for n in nomes:
        processar(n, None, None)
    log("FIM_OK")
