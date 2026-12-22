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
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import realce_corpo

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BASE = os.path.join(RAIZ, "Assets", "Art", "Characters", "Base")
ORIGEM = os.path.join(RAIZ, "ArtSource", "Characters", "Base")   # saída do gerar_atletas.py, guardada para refazer do zero
RES = 2048

# Tom mais claro da paleta do jogo (multiplicador 0xFFFFFF). Os outros tons multiplicam esta base.
PELE_BASE = np.array([0.95, 0.80, 0.69])

# Formato do uniforme por corpo. Medidas em metros, relativas aos pontos achados no corpo.
UNIFORMES = {
    "F": {"top": True, "baixo": {"cintura": 0.020, "corte_frente": 1.15, "corte_tras": 0.55}},
    "M": {"top": False, "short": {"cintura": 0.045, "perna": 0.40}},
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


def assar_vetor(corpo, mat, saida, img, soma, escala):
    """Assa um vetor do mundo (posição ou normal) por texel, codificado em 0..1."""
    nt, L = mat.node_tree, mat.node_tree.links
    geo = nt.nodes.new("ShaderNodeNewGeometry"); ma = nt.nodes.new("ShaderNodeVectorMath"); ma.operation = "MULTIPLY_ADD"
    ma.inputs[1].default_value = (escala,) * 3; ma.inputs[2].default_value = (soma,) * 3
    em = nt.nodes.new("ShaderNodeEmission"); out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    L.new(geo.outputs[saida], ma.inputs[0]); L.new(ma.outputs[0], em.inputs["Color"]); L.new(em.outputs[0], out.inputs["Surface"])
    assar(corpo, "EMIT", img, mat)
    for n in (geo, ma, em): nt.nodes.remove(n)
    a = pixels(img)[..., :3]
    return np.where((a.sum(-1) > 0)[..., None], (a - soma) / escala, 0)


def acabar_pele(corpo, gid, pasta_tex, marcas):
    origem = textura_pele(corpo)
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

    dados = lambda n: bpy.data.images.new(n, RES, RES, alpha=False, float_buffer=True, is_data=True)
    pos = assar_vetor(corpo, mat, "Position", dados("pos"), 2.0, 0.25 * 1.0)
    nor = assar_vetor(corpo, mat, "Normal", dados("nor"), 2.0, 1.0)
    pa, pn = pixels(albedo), pixels(normal)
    pa[..., :3], pn[..., :3], bri = realce_corpo.mapas(marcas, pos, nor, pa[..., :3].copy(), pn[..., :3].copy(), log)
    albedo.pixels.foreach_set(pa.ravel()); normal.pixels.foreach_set(pn.ravel())
    # Brilho no formato do URP: metálico no vermelho (0), suavidade no alfa.
    brilho = bpy.data.images.new(f"pele_{gid}_brilho", RES, RES, alpha=True, is_data=True)
    pb = np.zeros((RES, RES, 4), np.float32); pb[..., 3] = bri; brilho.pixels.foreach_set(pb.ravel()); brilho.scale(1024, 1024)
    for img in (albedo, normal, brilho):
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
        return 0.5 * (faixa + alca + math.sqrt((faixa - alca) ** 2 + 0.028 ** 2)) - 0.006   # união com canto arredondado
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


def regiao_short(P, rig, f):
    """Short de praia: da cintura até uma fração da coxa, igual em volta da perna."""
    a, b = osso(rig, "LeftUpLeg"), osso(rig, "LeftLeg")
    barra = a.z + (b.z - a.z) * f["perna"]
    P["barra"], P["cos"] = barra, P["quadril"].z + f["cintura"]

    def campo(co):
        c = angulo(co, P)
        return min(P["cos"] + 0.012 * (1 - c) - co.z, co.z - barra, 0.27 - abs(co.x))
    return campo


def folga_short(P):
    """Quanto o tecido do short se afasta do corpo: justo no cós, solto e com dobras na barra."""
    q = P["quadril"]

    def folga(co, n):
        k = min(1.0, max(0.0, (P["cos"] - 0.03 - co.z) / max(0.01, P["cos"] - 0.03 - P["barra"])))
        lado = 1.0 if co.x > 0 else -1.0
        dentro = max(0.0, -n.x * lado)                     # entre as pernas: quase sem folga
        a = math.atan2(co.x - lado * 0.10, -(co.y - q.y))
        dobra = math.sin(a * 5 + co.z * 26 + lado) * 0.0062 + math.sin(a * 9 - co.z * 41 + 2 * lado) * 0.0034
        return 0.005 + (0.003 + 0.017 * k ** 0.8 + dobra * (0.35 + k)) * (1 - 0.8 * dentro)
    return folga


def cortar(bm, campo, mw):
    """Corta a malha exatamente na linha campo = 0: borda e faixas ficam lisas, sem degrau de face."""
    val = {v: campo(mw @ v.co) for v in bm.verts}
    for v, x in val.items():
        if abs(x) < 1e-5: val[v] = 1e-5
    novos = set()
    for e in [e for e in bm.edges if val[e.verts[0]] * val[e.verts[1]] < 0]:
        a, b = e.verts
        if val[a] * val[b] >= 0: continue                   # um dos lados já foi puxado para a linha
        k = val[a] / (val[a] - val[b])
        if k < 0.02 or k > 0.98:                            # perto demais do vértice: puxa o vértice para a linha
            v = a if k < 0.02 else b
            v.co = a.co.lerp(b.co, k); val[v] = 0.0; novos.add(v); continue
        _, v = bmesh.utils.edge_split(e, a, k); val[v] = 0.0; novos.add(v)
    for f in list(bm.faces):
        na = [v for v in f.verts if v in novos]
        if len(na) > 2:                                      # vértices puxados: fica o par que separa os dois lados
            vs = list(f.verts); n = len(vs)
            def separa(a, b):
                i, j = sorted((vs.index(a), vs.index(b))); d, g = vs[i + 1:j], vs[j + 1:] + vs[:i]
                return d and g and len({val[v] > 0 for v in d if v not in novos}) < 2 and len({val[v] > 0 for v in g if v not in novos}) < 2
            na = next(([a, b] for i, a in enumerate(na) for b in na[i + 1:] if separa(a, b)), [])
        if len(na) == 2 and not any(e.other_vert(na[0]) is na[1] for e in na[0].link_edges):
            sinais = {val[v] > 0 for v in f.verts if v not in novos}
            if len(sinais) == 2: bmesh.utils.face_split(f, na[0], na[1])
    bm.verts.index_update(); bm.normal_update()


def gerar_peca(corpo, P, nome, campo, afastar, espessura, cor, alisar=4, faixas=()):
    """Copia do corpo as faces onde o campo é positivo, com borda limpa.
    afastar: metros ou função (ponto, normal). faixas: cada uma é uma tupla de campos;
    onde todos são positivos entra o material de detalhe (branco, sem a cor da dupla)."""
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
    cortar(bm, campo, mw)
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
    for _ in range(2):
        novos = {}
        for v in bm.verts:
            viz = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
            if v.is_boundary and len(viz) == 2:
                novos[v] = v.co * 0.5 + (viz[0].co + viz[1].co) * 0.25
        for v, co in novos.items():
            v.co = co
    # 5) Tecido não marca cada detalhe da pele: alisa por dentro (a borda fica onde está).
    miolo = [v for v in bm.verts if not v.is_boundary and v.link_faces]
    for _ in range(alisar):
        bmesh.ops.smooth_vert(bm, verts=miolo, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()
    if callable(afastar):
        nm = mw.to_3x3(); d = {v: afastar(mw @ v.co, (nm @ v.normal).normalized()) for v in bm.verts}
        for _ in range(2): d = {v: 0.5 * x + 0.5 * sum(d[e.other_vert(v)] for e in v.link_edges) / max(1, len(v.link_edges)) for v, x in d.items()}
        for v, x in d.items(): v.co += v.normal * x
        for _ in range(2): bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary], factor=0.4, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    else:
        for v in bm.verts: v.co += v.normal * afastar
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
    # Faixas de detalhe (cós, vivos, listra lateral) e UV em metros para a trama do tecido.
    bm = bmesh.new(); bm.from_mesh(nova)
    for faixa in faixas:
        for lado in faixa: cortar(bm, lado, mw)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        c = mw @ f.calc_center_median(); f.material_index = 1 if any(all(x(c) > 0 for x in fx) for fx in faixas) else 0
        t0 = math.atan2(c.x, -(c.y - P["quadril"].y))
        for l in f.loops:
            q = mw @ l.vert.co; t = math.atan2(q.x, -(q.y - P["quadril"].y)); t += 2 * math.pi * round((t0 - t) / (2 * math.pi))
            l[uv].uv = (t * 0.16 / 0.10, q.z / 0.10)
    bm.to_mesh(nova); bm.free()
    bpy.ops.object.modifier_apply(modifier="Espessura")
    for p in nova.polygons:
        p.use_smooth = True

    mat = bpy.data.materials.new("Uniforme_Primaria")
    mat.use_nodes = True
    b = mat.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = cor
    b.inputs["Roughness"].default_value = 0.6
    indices = [f.material_index for f in nova.polygons]
    nova.materials.clear(); nova.materials.append(mat)
    if faixas:
        det = bpy.data.materials.get("Detalhe_Branco") or bpy.data.materials.new("Detalhe_Branco")
        det.use_nodes = True; det.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.86, 0.86, 0.84, 1)
        nova.materials.append(det)
        nova.polygons.foreach_set("material_index", indices)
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
        bz = P["busto"].z
        elastico = (lambda co: bz - 0.052 - co.z,)
        pecas.append(gerar_peca(corpo, P, "Uniforme_Top", regiao_top(P), 0.005, 0.0025, branco, faixas=[elastico]))
    if "short" in forma:
        campo = regiao_short(P, rig, forma["short"]); q = P["quadril"]
        cos = (lambda co: co.z - (P["cos"] + 0.012 * (1 - angulo(co, P)) - 0.030),)
        listra = (lambda co: co.y - q.y + 0.006, lambda co: q.y + 0.026 - co.y, lambda co: abs(co.x) - 0.115)
        barra = (lambda co: P["barra"] + 0.012 - co.z,)
        pecas.append(gerar_peca(corpo, P, "Uniforme_Baixo", campo, folga_short(P), 0.0022, branco, alisar=9, faixas=[cos, listra, barra]))
    else:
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


def esconder_pele(corpo, pecas, distancia=0.07, margem=3):
    """Tira a pele que o uniforme cobre, menos uma margem na borda: agachado ou correndo, ela atravessava o pano."""
    from mathutils.bvhtree import BVHTree
    mw = corpo.matrix_world; arvores = []
    for o in pecas:
        b = bmesh.new(); b.from_mesh(o.data); b.transform(o.matrix_world); arvores.append(BVHTree.FromBMesh(b)); b.free()
    bm = bmesh.new(); bm.from_mesh(corpo.data); bm.normal_update(); nm = mw.to_3x3()
    coberta = {f for f in bm.faces if any(t.ray_cast(mw @ f.calc_center_median(), (nm @ f.normal).normalized(), distancia)[0] is not None for t in arvores)}
    for _ in range(margem):
        coberta = {f for f in coberta if all(g in coberta for e in f.edges for g in e.link_faces)}
    bmesh.ops.delete(bm, geom=list(coberta), context="FACES"); bm.to_mesh(corpo.data); bm.free()
    log("pele escondida:", len(coberta), "faces")


def prender_na_cabeca(rig):
    """O MakeHuman exporta olhos, sobrancelhas e cílios sem peso: no jogo eles ficavam parados no ar quando a cabeça mexia."""
    cabeca = next(b.name for b in rig.data.bones if b.name.endswith(":Head"))
    for o in bpy.data.objects:
        if o.type != "MESH" or any(v.groups for v in o.data.vertices): continue
        g = o.vertex_groups.get(cabeca) or o.vertex_groups.new(name=cabeca)
        g.add(range(len(o.data.vertices)), 1.0, "REPLACE")
        log("preso na cabeça:", o.name)


def acabar(gid):
    import shutil
    fbx = os.path.join(BASE, f"Atleta_{gid}.fbx")
    pasta_tex = os.path.join(BASE, f"Atleta_{gid}.fbm")
    rig, corpo = importar(os.path.join(ORIGEM, f"Atleta_{gid}.fbx"))
    # Olhos, sobrancelhas e cílios continuam com as texturas que já estão na pasta do jogo.
    for img in bpy.data.images:
        destino = os.path.join(pasta_tex, os.path.basename(img.filepath))
        if os.path.isfile(destino): img.filepath = destino
    marcas = realce_corpo.esculpir(rig, corpo, gid, log)
    acabar_pele(corpo, gid, pasta_tex, marcas)
    esconder_pele(corpo, acabar_uniforme(rig, corpo, gid))
    prender_na_cabeca(rig)
    exportar(rig, fbx)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    log("triangulos", gid, tris)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["F", "M"]
    for gid in args:
        acabar(gid)
    log("FIM_OK")
