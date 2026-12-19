"""
Acabamento dos atletas por código (técnica "tudo sai do código": nada baixado, cada detalhe é gerado).

Roda DEPOIS do gerar_atletas.py (ou direto nos FBX que já estão no repositório) e não precisa do MPFB:
  "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" -b --python Tools/Blender/acabar_atletas.py
  (ou, com o módulo bpy do PyPI:  python Tools/Blender/acabar_atletas.py)

O que faz em cada Assets/Art/Characters/Base/Atleta_<M|F>.fbx:
  1. Pele neutra: a textura do MakeHuman vira uma base clara e sem tom próprio, guardando só o detalhe
     (sombra dos olhos, lábios, mamilos, dobras). O tom de pele vem do jogo (TonsDePele.Multiplicadores),
     então os 8 tons ficam naturais. Antes, o tom escuro era aplicado por cima de uma textura que já era
     escura e o resultado ficava chapado.
  2. Detalhe procedural assado: manchas suaves e poros (ruído no espaço do objeto, sem costura de UV)
     são assados em pele_<id>_albedo.png e pele_<id>_normal.png (2048 px).
  3. Uniforme gerado a partir do próprio corpo: as faces da região do top/biquíni/sunga são copiadas do
     corpo, afastadas alguns milímetros e ganham espessura. Sem buracos, veste exatamente o corpo e herda
     os pesos do esqueleto, então acompanha qualquer animação.
  4. Exporta de volta o mesmo FBX (mesmos nomes de objetos e materiais que o Unity espera).
"""
import bpy, bmesh, os, sys, math
import numpy as np
from mathutils import Vector

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BASE = os.path.join(RAIZ, "Assets", "Art", "Characters", "Base")
RES = 2048

# Tom mais claro da paleta do jogo (multiplicador 0xFFFFFF). Os outros tons multiplicam esta base.
PELE_BASE = np.array([0.95, 0.80, 0.69])

# Formato do uniforme por corpo. Medidas em metros, relativas aos pontos achados no corpo.
UNIFORMES = {
    "F": {"top": True, "baixo": {"cintura": 0.020, "corte_frente": 1.15, "corte_tras": 0.55}},
    "M": {"top": False, "baixo": {"cintura": 0.060, "corte_frente": 0.55, "corte_tras": 0.35}},
}


def log(*a):
    print("[acabar]", *a, flush=True)


# ----------------------------------------------------------------------------- cena

def importar(caminho):
    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=caminho)
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    corpo = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("_Corpo"))
    return rig, corpo


def ativar(obj):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def osso(rig, nome):
    return rig.matrix_world @ rig.data.bones["mixamorig:" + nome].head_local


# ----------------------------------------------------------------------------- pele

def pixels(img):
    a = np.empty(img.size[0] * img.size[1] * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(img.size[1], img.size[0], 4)


def textura_pele(corpo):
    mat = corpo.data.materials[0]
    return next(n.image for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image)


def pele_neutra(img_origem, nome):
    """Tira o tom da textura do MakeHuman e deixa só o detalhe, sobre a base clara da paleta."""
    img_origem.scale(RES, RES)
    p = pixels(img_origem)
    rgb, alfa = p[..., :3], p[..., 3]
    lum = rgb @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    valido = (alfa > 0.5) & (lum > 0.02)
    lum_media = float(np.median(lum[valido]))
    detalhe = np.clip((lum / lum_media) ** 0.85, 0.45, 1.25)
    # Vermelho relativo (lábios, mamilos, bochechas) sobrevive à troca de tom.
    verm = (rgb[..., 0] - rgb[..., 1]) / np.maximum(lum, 0.03)
    verm_rel = np.clip(verm - float(np.median(verm[valido])), -0.15, 0.6)
    saida = PELE_BASE[None, None, :] * detalhe[..., None]
    saida[..., 0] += 0.10 * verm_rel
    saida[..., 1] -= 0.06 * verm_rel
    saida[..., 2] -= 0.05 * verm_rel
    saida = np.clip(saida, 0, 1)
    # Fora das ilhas de UV: repete a base, para o mipmap não puxar preto nas bordas.
    saida[~valido] = PELE_BASE
    out = np.concatenate([saida, np.ones_like(alfa)[..., None]], axis=-1).astype(np.float32)
    img = bpy.data.images.new(nome, RES, RES, alpha=False)
    img.pixels.foreach_set(out.ravel())
    return img


def no(nt, tipo, x, y, **entradas):
    n = nt.nodes.new(tipo)
    n.location = (x, y)
    for k, v in entradas.items():
        n.inputs[k].default_value = v
    return n


def material_pele_procedural(corpo, img_neutra):
    """Shader que soma à pele neutra o detalhe gerado por código: manchas e poros no espaço do objeto."""
    mat = corpo.data.materials[0]
    nt = mat.node_tree
    nt.nodes.clear()
    L = nt.links
    coord = no(nt, "ShaderNodeTexCoord", -1400, 0)
    base = nt.nodes.new("ShaderNodeTexImage"); base.image = img_neutra; base.location = (-900, 300)

    # Manchas grandes e suaves (variação natural de cor na pele), ±6 %.
    manchas = no(nt, "ShaderNodeTexNoise", -1100, 100, Scale=9.0, Detail=4.0, Roughness=0.55)
    L.new(coord.outputs["Object"], manchas.inputs["Vector"])
    faixa = nt.nodes.new("ShaderNodeMapRange"); faixa.location = (-900, 100)
    faixa.inputs["To Min"].default_value = 0.94
    faixa.inputs["To Max"].default_value = 1.06
    L.new(manchas.outputs["Fac"], faixa.inputs["Value"])
    mult = nt.nodes.new("ShaderNodeMix"); mult.data_type = "RGBA"; mult.blend_type = "MULTIPLY"
    mult.location = (-600, 250); mult.inputs["Factor"].default_value = 1.0
    L.new(base.outputs["Color"], mult.inputs["A"])
    L.new(faixa.outputs["Result"], mult.inputs["B"])

    # Poros: Voronoi bem fino + ruído de microdobras, viram relevo (bump).
    poros = no(nt, "ShaderNodeTexVoronoi", -1100, -250, Scale=1400.0)
    poros.feature = "DISTANCE_TO_EDGE"
    L.new(coord.outputs["Object"], poros.inputs["Vector"])
    dobras = no(nt, "ShaderNodeTexNoise", -1100, -500, Scale=260.0, Detail=6.0, Roughness=0.6)
    L.new(coord.outputs["Object"], dobras.inputs["Vector"])
    soma = nt.nodes.new("ShaderNodeMath"); soma.operation = "ADD"; soma.location = (-850, -350)
    L.new(poros.outputs["Distance"], soma.inputs[0])
    esc = nt.nodes.new("ShaderNodeMath"); esc.operation = "MULTIPLY"; esc.location = (-850, -500)
    esc.inputs[1].default_value = 0.35
    L.new(dobras.outputs["Fac"], esc.inputs[0])
    L.new(esc.outputs[0], soma.inputs[1])
    bump = no(nt, "ShaderNodeBump", -600, -350, Strength=0.35, Distance=0.0006)
    L.new(soma.outputs[0], bump.inputs["Height"])

    bsdf = no(nt, "ShaderNodeBsdfPrincipled", -300, 100, Roughness=0.55)
    bsdf.inputs["Subsurface Weight"].default_value = 0.15
    bsdf.inputs["Subsurface Radius"].default_value = (1.0, 0.35, 0.2)
    L.new(mult.outputs["Result"], bsdf.inputs["Base Color"])
    L.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    saida = nt.nodes.new("ShaderNodeOutputMaterial"); saida.location = (0, 100)
    L.new(bsdf.outputs["BSDF"], saida.inputs["Surface"])
    return mat, mult, bsdf


def assar(corpo, tipo, img, mat):
    alvo = mat.node_tree.nodes.new("ShaderNodeTexImage")
    alvo.image = img
    for n in mat.node_tree.nodes:
        n.select = False
    alvo.select = True
    mat.node_tree.nodes.active = alvo
    ativar(corpo)
    cena = bpy.context.scene
    cena.render.engine = "CYCLES"
    cena.cycles.device = "CPU"
    cena.cycles.samples = 1
    cena.render.bake.margin = 8
    cena.render.bake.use_selected_to_active = False
    if tipo == "EMIT":
        bpy.ops.object.bake(type="EMIT")
    else:
        cena.render.bake.normal_space = "TANGENT"
        bpy.ops.object.bake(type="NORMAL")
    mat.node_tree.nodes.remove(alvo)


def acabar_pele(corpo, gid, pasta_tex):
    origem = textura_pele(corpo)
    if os.path.basename(origem.filepath).startswith("pele_"):
        log("pele já acabada, mantendo", origem.filepath)
        return None
    caminho_antigo = bpy.path.abspath(origem.filepath)
    neutra = pele_neutra(origem, f"pele_{gid}_neutra")
    mat, mult, bsdf = material_pele_procedural(corpo, neutra)
    nt, L = mat.node_tree, mat.node_tree.links

    # Albedo: liga a cor final numa Emission e assa.
    albedo = bpy.data.images.new(f"pele_{gid}_albedo", RES, RES, alpha=False)
    emis = nt.nodes.new("ShaderNodeEmission")
    L.new(mult.outputs["Result"], emis.inputs["Color"])
    out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    L.new(emis.outputs["Emission"], out.inputs["Surface"])
    log("assando albedo", gid)
    assar(corpo, "EMIT", albedo, mat)
    L.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    nt.nodes.remove(emis)

    normal = bpy.data.images.new(f"pele_{gid}_normal", RES, RES, alpha=False)
    normal.colorspace_settings.name = "Non-Color"
    log("assando normal", gid)
    assar(corpo, "NORMAL", normal, mat)

    for img in (albedo, normal):
        img.filepath_raw = os.path.join(pasta_tex, img.name + ".png")
        img.file_format = "PNG"
        img.save()
        img.filepath = img.filepath_raw

    # Material final, simples, do jeito que o FBX leva para o Unity: textura de cor + mapa normal.
    nt.nodes.clear()
    t_cor = nt.nodes.new("ShaderNodeTexImage"); t_cor.image = albedo; t_cor.location = (-700, 200)
    t_nor = nt.nodes.new("ShaderNodeTexImage"); t_nor.image = normal; t_nor.location = (-700, -150)
    nmap = nt.nodes.new("ShaderNodeNormalMap"); nmap.location = (-400, -150)
    b = no(nt, "ShaderNodeBsdfPrincipled", -150, 100, Roughness=0.55)
    o = nt.nodes.new("ShaderNodeOutputMaterial"); o.location = (200, 100)
    L.new(t_cor.outputs["Color"], b.inputs["Base Color"])
    L.new(t_nor.outputs["Color"], nmap.inputs["Color"])
    L.new(nmap.outputs["Normal"], b.inputs["Normal"])
    L.new(b.outputs["BSDF"], o.inputs["Surface"])
    return caminho_antigo


# ----------------------------------------------------------------------------- uniforme

def pontos_do_corpo(rig, corpo):
    vs = [corpo.matrix_world @ v.co for v in corpo.data.vertices]
    ombro = osso(rig, "LeftArm")
    quadril = osso(rig, "Hips")
    # Busto: ponto mais à frente (menor Y) do tronco entre a cintura e o ombro.
    tronco = [v for v in vs if abs(v.x) < 0.16 and quadril.z + 0.15 < v.z < ombro.z - 0.03]
    busto = min(tronco, key=lambda v: v.y)
    # Virilha: vértice mais baixo do tronco perto do centro.
    perto = [v for v in vs if abs(v.x) < 0.012 and quadril.z - 0.2 < v.z < quadril.z]
    virilha = min(perto, key=lambda v: v.z)
    return {"ombro": ombro, "quadril": quadril, "busto": busto, "virilha": virilha,
            "pescoco": osso(rig, "Neck")}


def angulo(co, P):
    """cos do ângulo em volta do tronco: 1 na frente, -1 nas costas."""
    dx, dy = co.x, -(co.y - P["quadril"].y)
    return dy / max(math.hypot(dx, dy), 1e-6)


def regiao_top(P):
    """Campo com sinal (> 0 dentro): top esportivo. Faixa no busto, mais alta nas costas, e alças."""
    bz, ax = P["busto"].z, P["ombro"].x - 0.012
    alca_x, pesc = 0.085, P["pescoco"].z

    def campo(co):
        c = angulo(co, P)
        baixo = bz - 0.068
        alto = bz + 0.0775 - 0.0225 * c
        faixa = min(co.z - baixo, alto - co.z, ax - abs(co.x))
        alca = min(0.018 - abs(abs(co.x) - alca_x), pesc + 0.02 - co.z, co.z - baixo)
        return max(faixa, alca)
    return campo


def regiao_baixo(P, f):
    vz, qz = P["virilha"].z, P["quadril"].z

    def campo(co):
        c = angulo(co, P)
        t = (c + 1) / 2
        k = f["corte_tras"] + (f["corte_frente"] - f["corte_tras"]) * t
        topo = qz + f["cintura"] + 0.015 * (1 - c)
        corte = vz - 0.012 + k * abs(co.x)
        return min(topo - co.z, co.z - corte, 0.25 - abs(co.x))
    return campo


def laços_de_borda(bm):
    vistos, lacos = set(), []
    for e in bm.edges:
        if not e.is_boundary or e in vistos:
            continue
        laco, atual = [], e
        while atual and atual not in vistos:
            vistos.add(atual); laco.append(atual)
            proxima = None
            for v in atual.verts:
                for e2 in v.link_edges:
                    if e2.is_boundary and e2 not in vistos:
                        proxima = e2; break
                if proxima:
                    break
            atual = proxima
        lacos.append(laco)
    return lacos


def reconstruir_buracos(bm, P, campo, mw):
    """O MakeHuman apaga a pele que fica sob a roupa original (seios, faixa das costas).
    Para a peça nova não herdar esses buracos, a superfície que falta é refeita:
    cada buraco é aberto num mapa (ângulo em volta do tronco, altura), triangulado por dentro
    e cada ponto novo ganha raio, pesos do esqueleto e UV interpolados da borda."""
    from mathutils.geometry import delaunay_2d_cdt
    yc = P["quadril"].y
    deform = bm.verts.layers.deform.active
    uv = bm.loops.layers.uv.active
    for laco in laços_de_borda(bm):
        verts_borda = []
        # ordena a borda
        v0 = laco[0].verts[0]; atual = v0; anterior = None
        arestas = set(laco)
        while True:
            verts_borda.append(atual)
            prox = next((e.other_vert(atual) for e in atual.link_edges if e in arestas and e.other_vert(atual) is not anterior), None)
            anterior, atual = atual, prox
            if atual is None or atual is v0 or len(verts_borda) > len(laco):
                break
        if len(verts_borda) > 200 or len(verts_borda) < 4:
            continue
        mundo = [mw @ v.co for v in verts_borda]
        centro = sum(mundo, Vector()) / len(mundo)
        if campo(centro) < -0.02:
            continue
        phi0 = math.atan2(centro.x, -(centro.y - yc))
        def polar(co):
            t = math.atan2(co.x, -(co.y - yc)) - phi0
            t = (t + math.pi) % (2 * math.pi) - math.pi
            return t, math.hypot(co.x, co.y - yc), co.z
        pol = [polar(c) for c in mundo]
        rm = sum(p[1] for p in pol) / len(pol)
        borda2d = [Vector((t * rm, z)) for t, r, z in pol]
        xs = [p.x for p in borda2d]; zs = [p.y for p in borda2d]
        passo = 0.012
        grade = []
        x = min(xs) + passo / 2
        def dentro_poly(pt):
            c = False
            n = len(borda2d)
            for i in range(n):
                a2, b2 = borda2d[i], borda2d[(i + 1) % n]
                if (a2.y > pt.y) != (b2.y > pt.y):
                    xi = a2.x + (pt.y - a2.y) * (b2.x - a2.x) / (b2.y - a2.y)
                    if pt.x < xi:
                        c = not c
            return c
        while x < max(xs):
            z = min(zs) + passo / 2
            while z < max(zs):
                pt = Vector((x, z))
                if dentro_poly(pt) and min((pt - q).length for q in borda2d) > passo * 0.6:
                    grade.append(pt)
                z += passo
            x += passo
        n = len(borda2d)
        pts = borda2d + grade
        res = delaunay_2d_cdt(pts, [(i, (i + 1) % n) for i in range(n)], [], 2, 1e-6)
        coords, _, faces, orig_verts = res[0], res[1], res[2], res[3]
        # mapeia índice de saída -> BMVert
        mapa = {}
        for i_out, origs in enumerate(orig_verts):
            if origs and origs[0] < n:
                mapa[i_out] = verts_borda[origs[0]]
        inv = mw.inverted()
        for i_out, c2 in enumerate(coords):
            if i_out in mapa:
                continue
            # raio e pesos: média ponderada pelo inverso da distância (no mapa) aos pontos da borda
            pesos_d = [1.0 / max((c2 - q).length, 1e-4) ** 2 for q in borda2d]
            soma = sum(pesos_d)
            r = sum(w * p[1] for w, p in zip(pesos_d, pol)) / soma
            t = c2.x / rm + phi0
            co = Vector((r * math.sin(t), yc - r * math.cos(t), c2.y))
            v = bm.verts.new(inv @ co)
            if deform is not None:
                acum = {}
                for w, vb in zip(pesos_d, verts_borda):
                    for g, peso in vb[deform].items():
                        acum[g] = acum.get(g, 0.0) + w * peso / soma
                for g, peso in acum.items():
                    if peso > 0.002:
                        v[deform][g] = peso
            mapa[i_out] = v
        novas = []
        for f in faces:
            try:
                novas.append(bm.faces.new([mapa[i] for i in f]))
            except ValueError:
                pass
        bmesh.ops.recalc_face_normals(bm, faces=novas)
        # o lado de fora tem que bater com a pele vizinha
        if novas:
            f0 = novas[0]
            cen = mw @ f0.calc_center_median()
            fora = Vector((cen.x, cen.y - yc, 0)).normalized()
            if (mw.to_3x3() @ f0.normal).dot(fora) < 0:
                bmesh.ops.reverse_faces(bm, faces=novas)
        log("buraco refeito", len(verts_borda), "na borda,", len(novas), "faces")


def gerar_peca(corpo, P, nome, campo, afastar, espessura, cor):
    """Copia do corpo as faces onde o campo é positivo, com borda limpa:
    refina a malha perto da borda, corta pelo campo e alisa o contorno."""
    mw = corpo.matrix_world
    bm = bmesh.new()
    bm.from_mesh(corpo.data)
    val = lambda v: campo(mw @ v.co)
    # 1) Refaz a pele que o MakeHuman apagou sob a roupa original e fica só a vizinhança da peça.
    reconstruir_buracos(bm, P, campo, mw)
    longe = [f for f in bm.faces if max(val(v) for v in f.verts) < -0.03]
    bmesh.ops.delete(bm, geom=longe, context="FACES")
    # 2) Refina a malha (os pesos do esqueleto são interpolados junto).
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    # 3) Corta: fica a face cujo centro está dentro.
    fora = [f for f in bm.faces if campo(mw @ f.calc_center_median()) <= 0]
    bmesh.ops.delete(bm, geom=fora, context="FACES")
    # Ilhas pequenas (restos soltos) saem.
    restantes = set(bm.faces)
    ilhas = []
    while restantes:
        semente = restantes.pop(); ilha = {semente}; pilha = [semente]
        while pilha:
            f = pilha.pop()
            for e in f.edges:
                for g in e.link_faces:
                    if g in restantes:
                        restantes.remove(g); ilha.add(g); pilha.append(g)
        ilhas.append(ilha)
    maior = max(len(i) for i in ilhas)
    bmesh.ops.delete(bm, geom=[f for i in ilhas if len(i) < maior * 0.05 for f in i], context="FACES")
    # 4) Alisa o contorno: faces presas por uma aresta só saem; a borda é relaxada.
    for _ in range(3):
        pontas = [f for f in bm.faces if sum(1 for e in f.edges if e.is_boundary) >= len(f.edges) - 1]
        bmesh.ops.delete(bm, geom=pontas, context="FACES")
    for _ in range(6):
        novos = {}
        for v in bm.verts:
            viz = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
            if v.is_boundary and len(viz) == 2:
                novos[v] = v.co * 0.5 + (viz[0].co + viz[1].co) * 0.25
        for v, co in novos.items():
            v.co = co
    # 5) Tecido não marca cada detalhe da pele: alisa por dentro (a borda fica onde está).
    miolo = [v for v in bm.verts if not v.is_boundary and v.link_faces]
    for _ in range(4):
        bmesh.ops.smooth_vert(bm, verts=miolo, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * afastar
    nova = bpy.data.meshes.new(nome)
    bm.to_mesh(nova)
    bm.free()
    obj = bpy.data.objects.new(nome, nova)
    bpy.context.collection.objects.link(obj)
    obj.parent = corpo.parent
    obj.matrix_world = corpo.matrix_world.copy()
    for g in corpo.vertex_groups:
        obj.vertex_groups.new(name=g.name)
    arm = obj.modifiers.new("Armature", "ARMATURE")
    arm.object = corpo.parent
    # Metade dos polígonos já basta para tecido liso (o jogo roda em vídeo integrado).
    dec = obj.modifiers.new("Leve", "DECIMATE")
    dec.ratio = 0.5
    sol = obj.modifiers.new("Espessura", "SOLIDIFY")
    sol.thickness = espessura
    sol.offset = 1.0
    sol.use_even_offset = False   # "even" estoura em vértices degenerados e gera espinhos
    sol.use_rim = True
    ativar(obj)
    for nome_mod in ("Leve", "Espessura"):
        bpy.ops.object.modifier_move_to_index(modifier=nome_mod, index=0 if nome_mod == "Leve" else 1)
    bpy.ops.object.modifier_apply(modifier="Leve")
    bpy.ops.object.modifier_apply(modifier="Espessura")
    for p in nova.polygons:
        p.use_smooth = True

    mat = bpy.data.materials.new("Uniforme_Primaria")
    mat.use_nodes = True
    b = mat.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = cor
    b.inputs["Roughness"].default_value = 0.6
    nova.materials.append(mat)
    log("peça", nome, len(nova.polygons), "faces")
    return obj


def acabar_uniforme(rig, corpo, gid):
    for o in [o for o in bpy.data.objects if o.name.startswith("Uniforme_")]:
        bpy.data.objects.remove(o, do_unlink=True)
    for m in [m for m in bpy.data.materials if m.name.startswith("Uniforme_")]:
        bpy.data.materials.remove(m)
    P = pontos_do_corpo(rig, corpo)
    log("pontos", {k: tuple(round(c, 3) for c in v) for k, v in P.items()})
    forma = UNIFORMES[gid]
    branco = (0.92, 0.92, 0.92, 1.0)   # o jogo tinge com a cor da dupla
    pecas = []
    if forma["top"]:
        pecas.append(gerar_peca(corpo, P, "Uniforme_Top", regiao_top(P), 0.005, 0.0025, branco))
    pecas.append(gerar_peca(corpo, P, "Uniforme_Baixo", regiao_baixo(P, forma["baixo"]), 0.004, 0.0025, branco))
    return pecas


# ----------------------------------------------------------------------------- exportar

def exportar(rig, caminho):
    objs = [rig] + [o for o in bpy.data.objects if o.type == "MESH"]
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=caminho, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False,
        path_mode="RELATIVE", embed_textures=False, use_armature_deform_only=True,
    )
    log("exportado", caminho)


def acabar(gid):
    fbx = os.path.join(BASE, f"Atleta_{gid}.fbx")
    pasta_tex = os.path.join(BASE, f"Atleta_{gid}.fbm")
    rig, corpo = importar(fbx)
    antiga = acabar_pele(corpo, gid, pasta_tex)
    acabar_uniforme(rig, corpo, gid)
    exportar(rig, fbx)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    log("triangulos", gid, tris)
    # A textura antiga do MakeHuman deixa de ser usada.
    for f in ((antiga, antiga + ".meta") if antiga else ()):
        if os.path.isfile(f):
            os.remove(f)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["F", "M"]
    for gid in args:
        acabar(gid)
    log("FIM_OK")
