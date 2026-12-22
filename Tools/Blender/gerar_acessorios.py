"""
EXPERIMENTAL (não usado no jogo ainda). Acessórios dos atletas gerados por código, sob medida para cada corpo (nada baixado, nada modelado à mão).

Uso:  blender -b --python Tools/Blender/gerar_acessorios.py      (ou python com o módulo bpy)
Saída: Assets/Art/Characters/Acessorios/<Nome>_<M|F>.fbx, no mesmo esqueleto do corpo (como os cabelos).

Cada peça mede o corpo onde vai ficar (perfil da cabeça, do pulso, do tornozelo) e se constrói em volta:
  Oculos        óculos esportivos de lente única envolvente, com hastes até as orelhas
  Viseira       faixa na testa com aba curva (tingida com a cor da dupla)
  Bone          boné de seis gomos com aba e botão (tingido com a cor da dupla)
  Munhequeira   faixa de tecido felpudo no pulso esquerdo (tingida com a cor da dupla)
  Tornozeleira  pulseira de miçangas no tornozelo direito
Materiais que começam com "Uniforme" recebem a cor da dupla no jogo.
"""
import bpy, bmesh, os, sys, math
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BASE = os.path.join(RAIZ, "Assets", "Art", "Characters", "Base")
SAIDA = os.path.join(RAIZ, "Assets", "Art", "Characters", "Acessorios")


def log(*a):
    print("[acessorios]", *a, flush=True)


# ----------------------------------------------------------------------------- medidas do corpo

class Corpo:
    def __init__(self, gid):
        bpy.ops.wm.read_homefile(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=os.path.join(BASE, f"Atleta_{gid}.fbx"))
        self.gid = gid
        self.rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
        self.obj = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("_Corpo"))
        mw = self.obj.matrix_world
        self.vs = [mw @ v.co for v in self.obj.data.vertices]
        self.kd = KDTree(len(self.vs))
        for i, v in enumerate(self.vs):
            self.kd.insert(v, i)
        self.kd.balance()
        self.grupos = {g.index: g.name for g in self.obj.vertex_groups}
        # tira tudo que não é o esqueleto da cena; as peças novas entram sozinhas
        for o in list(bpy.data.objects):
            if o is not self.rig:
                o.hide_set(True)

    def osso(self, nome):
        b = self.rig.data.bones["mixamorig:" + nome]
        return self.rig.matrix_world @ b.head_local, self.rig.matrix_world @ b.tail_local

    def pesos(self, co):
        """Pesos do esqueleto do vértice do corpo mais próximo."""
        _, i, _ = self.kd.find(co)
        v = self.obj.data.vertices[i]
        return {self.grupos[g.group]: g.weight for g in v.groups if g.weight > 0.01}

    def perfil(self, centro, eixo, angulos, faixa=0.006, filtro=None):
        """Raio do corpo em volta de um eixo, por ângulo, numa fatia fina perpendicular ao eixo."""
        eixo = eixo.normalized()
        ref = Vector((0, -1, 0)) if abs(eixo.y) < 0.9 else Vector((1, 0, 0))
        u = (ref - eixo * ref.dot(eixo)).normalized()   # u aponta para a frente do corpo (-Y)
        w = eixo.cross(u)
        raio = [0.0] * len(angulos)
        perto = [v for v in self.vs if abs((v - centro).dot(eixo)) < faixa and (filtro is None or filtro(v))]
        for v in perto:
            d = v - centro
            d -= eixo * d.dot(eixo)
            ang = math.atan2(d.dot(w), d.dot(u))
            for k, a in enumerate(angulos):
                dif = abs((ang - a + math.pi) % (2 * math.pi) - math.pi)
                if dif < math.pi / len(angulos) * 1.2:
                    raio[k] = max(raio[k], d.length)
        # buracos no perfil: média dos vizinhos
        for k in range(len(raio)):
            if raio[k] == 0:
                viz = [r for r in (raio[k - 1], raio[(k + 1) % len(raio)]) if r > 0]
                raio[k] = sum(viz) / len(viz) if viz else 0.05
        return raio, u, w


# ----------------------------------------------------------------------------- construção

def material(nome, cor, rugosidade=0.6, metal=0.0, alfa=1.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1)
    b.inputs["Roughness"].default_value = rugosidade
    b.inputs["Metallic"].default_value = metal
    b.inputs["Alpha"].default_value = alfa
    return m


def objeto(corpo, nome, bm, mats, pesos_fixos=None):
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    for p in me.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(nome, me)
    bpy.context.collection.objects.link(obj)
    obj.parent = corpo.rig
    for g in corpo.obj.vertex_groups:
        obj.vertex_groups.new(name=g.name)
    for v in me.vertices:
        pesos = pesos_fixos or corpo.pesos(v.co)
        for nome_g, peso in pesos.items():
            obj.vertex_groups[nome_g].add([v.index], peso, "REPLACE")
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = corpo.rig
    log(nome, len(me.polygons), "faces")
    return obj


def anel(bm, pontos_por_volta, aneis, mat_idx=0, fechar=True):
    """Liga anéis de vértices (lista de listas de Vector) numa malha tubular."""
    linhas = [[bm.verts.new(p) for p in a] for a in aneis]
    n = pontos_por_volta
    for a, b in zip(linhas, linhas[1:]):
        for k in range(n if fechar else n - 1):
            f = bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
            f.material_index = mat_idx
    return linhas


def tampa(bm, linha, mat_idx=0):
    f = bm.faces.new(linha)
    f.material_index = mat_idx
    return f


# ----------------------------------------------------------------------------- cabeça

def medidas_cabeca(corpo):
    cab, _ = corpo.osso("Head")
    olho_e, _ = corpo.osso("LeftEye")
    olho_d, _ = corpo.osso("RightEye")
    olhos_z = (olho_e.z + olho_d.z) / 2
    pts = [v for v in corpo.vs if v.z > cab.z - 0.02 and abs(v.x) < 0.12]
    topo = max(v.z for v in pts)
    cy = (min(v.y for v in pts) + max(v.y for v in pts)) / 2
    return {"centro": Vector((0, cy, 0)), "olhos_z": olhos_z, "topo": topo, "olho_y": olho_e.y, "olho_x": abs(olho_e.x)}


ANG = 48


def perfil_cabeca(corpo, M, z, folga, so_cabeca=True):
    angs = [2 * math.pi * k / ANG - math.pi for k in range(ANG)]
    filtro = (lambda v: v.z > M["olhos_z"] - 0.1) if so_cabeca else None
    raio, u, w = corpo.perfil(Vector((0, M["centro"].y, z)), Vector((0, 0, 1)), angs, faixa=0.005, filtro=filtro)
    return [Vector((0, M["centro"].y, z)) + (u * math.cos(a) + w * math.sin(a)) * (r + folga)
            for a, r in zip(angs, raio)], angs


def oculos(corpo, M):
    """Lente envolvente: faixa curva que acompanha o rosto 1,8 cm à frente dos olhos."""
    bm = bmesh.new()
    z0 = M["olhos_z"] + 0.004
    alturas = [-0.017, -0.008, 0.0, 0.008, 0.015]
    perfis = [perfil_cabeca(corpo, M, z0 + h, 0.0)[0] for h in alturas]
    angs = [2 * math.pi * k / ANG - math.pi for k in range(ANG)]
    frente = [k for k, a in enumerate(angs) if abs(a) <= math.radians(68)]
    eixo_y = M["centro"].y
    r0 = (eixo_y - M["olho_y"]) + 0.022          # do eixo da cabeça até 1,8 cm à frente do olho
    aneis = []
    for h, perf in zip(alturas, perfis):
        linha = []
        for k in frente:
            a = angs[k]
            p = perf[k]
            dirr = (p - Vector((0, eixo_y, p.z))).normalized()
            rosto = (p - Vector((0, eixo_y, p.z))).length
            r = max(rosto + 0.008, r0 * (0.93 + 0.07 * math.cos(a)))
            zz = p.z
            if h < 0 and abs(a) < math.radians(14):   # recorte do nariz
                zz += 0.018 * (1 - abs(a) / math.radians(14)) * (h / alturas[0])
            linha.append(Vector((0, eixo_y, zz)) + dirr * r)
        aneis.append(linha)
    linhas = anel(bm, len(frente), aneis, mat_idx=0, fechar=False)
    # armação: friso no topo da lente
    topo = aneis[-1]
    friso = [p + Vector((0, 0, 0.005)) for p in topo]
    friso2 = [p + (p - Vector((0, M["centro"].y, p.z))).normalized() * 0.004 for p in friso]
    l1 = [bm.verts.new(p) for p in friso]
    l2 = [bm.verts.new(p) for p in friso2]
    for a_, b_, c_ in ((linhas[-1], l1, None), (l1, l2, None)):
        for k in range(len(frente) - 1):
            f = bm.faces.new((a_[k], a_[k + 1], b_[k + 1], b_[k]))
            f.material_index = 1
    # hastes: da ponta da lente até atrás da orelha, rente à cabeça
    for lado in (frente[0], frente[-1]):
        sinal = 1 if angs[lado] > 0 else -1
        pontos = []
        for t in range(9):
            a = angs[lado] + sinal * math.radians(52) * t / 8
            perf = perfil_cabeca(corpo, M, z0 + 0.012 - 0.01 * t / 8, 0.004)[0]
            k = min(range(ANG), key=lambda j: abs((angs[j] - a + math.pi) % (2 * math.pi) - math.pi))
            pontos.append(perf[k])
        tubo = []
        for i, p in enumerate(pontos):
            tng = (pontos[min(i + 1, len(pontos) - 1)] - pontos[max(i - 1, 0)]).normalized()
            n1 = Vector((0, 0, 1)); n1 = (n1 - tng * n1.dot(tng)).normalized(); n2 = tng.cross(n1)
            tubo.append([p + (n1 * math.cos(2 * math.pi * j / 6) * 0.004 + n2 * math.sin(2 * math.pi * j / 6) * 0.0022)
                         for j in range(6)])
        ls = anel(bm, 6, tubo, mat_idx=1)
        tampa(bm, ls[0], 1); tampa(bm, ls[-1][::-1], 1)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    sol = bmesh.ops.solidify if hasattr(bmesh.ops, "solidify") else None
    if sol:
        sol(bm, geom=[f for f in bm.faces if f.material_index == 0], thickness=0.0015)
    lente = material("Acessorio_Lente", (0.02, 0.025, 0.03), rugosidade=0.05, metal=0.4)
    armacao = material("Acessorio_Armacao", (0.03, 0.03, 0.035), rugosidade=0.35)
    return objeto(corpo, "Oculos", bm, [lente, armacao], pesos_fixos={"mixamorig:Head": 1.0})


def faixa_cabeca(corpo, M, bm, z_base, altura, folga, mat_idx):
    aneis = [perfil_cabeca(corpo, M, z_base + h, folga + 0.002 * h / altura)[0]
             for h in (0.0, altura * 0.5, altura)]
    linhas = anel(bm, ANG, aneis, mat_idx)
    # espessura: anel interno
    dentro = [[p - (p - Vector((0, M["centro"].y, p.z))).normalized() * 0.004 for p in a] for a in (aneis[0], aneis[-1])]
    li = [[bm.verts.new(p) for p in a] for a in dentro]
    for k in range(ANG):
        bm.faces.new((li[0][(k + 1) % ANG], li[0][k], li[1][k], li[1][(k + 1) % ANG])).material_index = mat_idx
        bm.faces.new((linhas[0][k], linhas[0][(k + 1) % ANG], li[0][(k + 1) % ANG], li[0][k])).material_index = mat_idx
        bm.faces.new((linhas[-1][(k + 1) % ANG], linhas[-1][k], li[1][k], li[1][(k + 1) % ANG])).material_index = mat_idx
    return aneis


def aba(bm, M, borda, angs, comprimento, inclinacao, abertura, mat_idx):
    """Aba curva saindo da borda frontal da faixa, para a frente e um pouco para baixo."""
    idx = [k for k, a in enumerate(angs) if abs(a) <= abertura]
    perfis = []
    for s in range(5):
        t = s / 4
        linha = []
        for k in idx:
            p = borda[k]
            a = angs[k]
            dirr = (p - Vector((0, M["centro"].y, p.z))).normalized()
            fator = math.cos(a / abertura * math.pi / 2) ** 1.6
            alcance = comprimento * t * fator
            queda = math.tan(inclinacao) * alcance + 0.004 * t * t + 0.012 * t * (1 - fator)
            linha.append(p + dirr * alcance + Vector((0, 0, -queda)))
        perfis.append(linha)
    linhas = anel(bm, len(idx), perfis, mat_idx, fechar=False)
    baixo = [[v.co - Vector((0, 0, 0.0035)) for v in l] for l in linhas]
    lb = [[bm.verts.new(p) for p in l] for l in baixo]
    for a_, b_ in zip(lb, lb[1:]):
        for k in range(len(idx) - 1):
            bm.faces.new((a_[k + 1], a_[k], b_[k], b_[k + 1])).material_index = mat_idx
    for k in range(len(idx) - 1):
        bm.faces.new((linhas[-1][k], linhas[-1][k + 1], lb[-1][k + 1], lb[-1][k])).material_index = mat_idx


def viseira(corpo, M):
    bm = bmesh.new()
    z = M["olhos_z"] + 0.038
    aneis = faixa_cabeca(corpo, M, bm, z, 0.028, 0.012, 0)
    angs = [2 * math.pi * k / ANG - math.pi for k in range(ANG)]
    aba(bm, M, aneis[0], angs, 0.07, math.radians(14), math.radians(72), 1)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    tecido = material("Uniforme_Viseira", (0.92, 0.92, 0.92), rugosidade=0.7)
    abam = material("Acessorio_Aba", (0.05, 0.05, 0.055), rugosidade=0.75)
    return objeto(corpo, "Viseira", bm, [tecido, abam], pesos_fixos={"mixamorig:Head": 1.0})


def bone(corpo, M):
    bm = bmesh.new()
    z = M["olhos_z"] + 0.04
    aneis = faixa_cabeca(corpo, M, bm, z, 0.03, 0.024, 0)
    angs = [2 * math.pi * k / ANG - math.pi for k in range(ANG)]
    # copa: anéis subindo do topo da faixa até o botão, seguindo a cabeça + folga do cabelo
    topo_cab = M["topo"] + 0.035
    base = aneis[-1]
    copa = [base]
    for s in range(1, 9):
        t = s / 8
        zz = z + 0.03 + (topo_cab - z - 0.03) * math.sin(t * math.pi / 2)
        escala = math.cos(t * math.pi / 2) ** 0.85
        cz = Vector((0, M["centro"].y + 0.008 * t, zz))
        copa.append([cz + (p - Vector((0, M["centro"].y, p.z))) * max(escala, 0.0) for p in base])
    linhas = anel(bm, ANG, copa, 0)
    ponta = bm.verts.new(Vector((0, M["centro"].y + 0.008, topo_cab)))
    for k in range(ANG):
        bm.faces.new((linhas[-1][k], linhas[-1][(k + 1) % ANG], ponta)).material_index = 0
    # botão
    for k in range(8):
        pass
    aba(bm, M, aneis[0], angs, 0.072, math.radians(10), math.radians(68), 1)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    tecido = material("Uniforme_Bone", (0.92, 0.92, 0.92), rugosidade=0.75)
    abam = material("Acessorio_Aba", (0.05, 0.05, 0.055), rugosidade=0.75)
    return objeto(corpo, "Bone", bm, [tecido, abam], pesos_fixos={"mixamorig:Head": 1.0})


# ----------------------------------------------------------------------------- membros

def anel_no_membro(corpo, osso_a, osso_b, t, largura, folga, n=32, cortes=4, filtro=None):
    a, _ = corpo.osso(osso_a)
    b, _ = corpo.osso(osso_b)
    eixo = (b - a).normalized()
    angs = [2 * math.pi * k / n - math.pi for k in range(n)]
    aneis = []
    for i in range(cortes + 1):
        s = t + (i / cortes - 0.5) * largura / (b - a).length
        c = a.lerp(b, s)
        raio, u, w = corpo.perfil(c, eixo, angs, faixa=0.004, filtro=filtro)
        r_med = sum(raio) / len(raio)
        # suaviza o perfil (tecido não entra nos vales)
        raio = [max(r, 0.8 * r_med) for r in raio]
        aneis.append([c + (u * math.cos(ag) + w * math.sin(ag)) * (r + folga) for ag, r in zip(angs, raio)])
    return aneis, eixo


def munhequeira(corpo):
    bm = bmesh.new()
    perto_do_pulso = lambda v: v.x > 0.2
    aneis, eixo = anel_no_membro(corpo, "LeftForeArm", "LeftHand", 0.86, 0.06, 0.004, filtro=perto_do_pulso)
    n = len(aneis[0])
    # tecido felpudo: anel externo ondulado (nervuras) + anel interno
    fora = []
    for a in aneis:
        c = sum(a, Vector()) / n
        fora.append([c + (p - c) * (1 + 0.04 * (0.5 + 0.5 * math.cos(k * 2 * math.pi / 4))) for k, p in enumerate(a)])
    dentro = [[sum(a, Vector()) / n + (p - sum(a, Vector()) / n) * 0.93 for p in a] for a in (aneis[0], aneis[-1])]
    lf = anel(bm, n, fora, 0)
    li = anel(bm, n, dentro[::-1], 0)
    for k in range(n):
        bm.faces.new((lf[0][(k + 1) % n], lf[0][k], li[-1][k], li[-1][(k + 1) % n]))
        bm.faces.new((lf[-1][k], lf[-1][(k + 1) % n], li[0][(k + 1) % n], li[0][k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return objeto(corpo, "Munhequeira", bm, [material("Uniforme_Munhequeira", (0.95, 0.95, 0.95), rugosidade=0.9)])


def tornozeleira(corpo):
    """Miçangas em volta do tornozelo, uma esfera baixa por conta."""
    bm = bmesh.new()
    do_lado = lambda v: v.x < -0.08
    aneis, eixo = anel_no_membro(corpo, "RightLeg", "RightFoot", 0.9, 0.004, 0.0045, n=40, cortes=1, filtro=do_lado)
    caminho = [a.lerp(b, 0.5) for a, b in zip(aneis[0], aneis[1])]
    cores = [0, 1, 0, 2, 0, 1, 0, 2]
    conta = 0
    for i in range(0, len(caminho)):
        p = caminho[i]
        r = 0.0034 if i % 2 == 0 else 0.0026
        res = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=r,
                                        matrix=Matrix.Translation(p))
        for f in {f for v in res["verts"] for f in v.link_faces}:
            f.material_index = cores[conta % len(cores)]
        conta += 1
    mats = [material("Acessorio_Micanga_A", (0.9, 0.85, 0.75), 0.35),
            material("Acessorio_Micanga_B", (0.05, 0.35, 0.45), 0.25),
            material("Acessorio_Micanga_C", (0.75, 0.3, 0.1), 0.25)]
    return objeto(corpo, "Tornozeleira", bm, mats)


# ----------------------------------------------------------------------------- exportar

def exportar(corpo, obj, caminho):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    corpo.rig.select_set(True)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = corpo.rig
    bpy.ops.export_scene.fbx(
        filepath=caminho, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
        path_mode="RELATIVE", embed_textures=False, use_armature_deform_only=True,
    )


PECAS = {"Oculos": lambda c, M: oculos(c, M), "Viseira": lambda c, M: viseira(c, M), "Bone": lambda c, M: bone(c, M),
         "Munhequeira": lambda c, M: munhequeira(c), "Tornozeleira": lambda c, M: tornozeleira(c)}


def gerar(gid, nomes):
    os.makedirs(SAIDA, exist_ok=True)
    for nome in nomes:
        corpo = Corpo(gid)
        M = medidas_cabeca(corpo)
        obj = PECAS[nome](corpo, M)
        exportar(corpo, obj, os.path.join(SAIDA, f"{nome}_{gid}.fbx"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    corpos = [a for a in args if a in ("F", "M")] or ["F", "M"]
    nomes = [a for a in args if a in PECAS] or list(PECAS)
    for g in corpos:
        gerar(g, nomes)
    log("FIM_OK")
