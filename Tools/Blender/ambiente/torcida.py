"""
Gente na praia: os mesmos corpos dos atletas, posados por código, simplificados (~2,5 mil triângulos) e sem esqueleto.
Só para o fundo. Uso: python Tools/Blender/ambiente/torcida.py [Nome ...]  ->  Assets/Art/Ambiente/Modelos/Banhista<Nome>.fbx
"""
import bpy, bmesh, math, os, sys      # bpy primeiro: é ele que traz o bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from modelos import SAIDA, RAIZ
from texturas import SAIDA as TEX
CHAR = os.path.join(RAIZ, "Assets", "Art", "Characters")
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def dobrar(rig, osso, *giros):
    """Gira o osso em eixos do mundo, em volta da própria cabeça. giros: (eixo, graus)."""
    pb = rig.pose.bones["mixamorig:" + osso]
    for eixo, g in giros:
        m = rig.matrix_world @ pb.matrix; c = m.translation
        pb.matrix = rig.matrix_world.inverted() @ Matrix.Translation(c) @ Matrix.Rotation(math.radians(g), 4, eixo) @ Matrix.Translation(-c) @ m
        bpy.context.view_layer.update()


def bracos(rig, desce=38, frente=0, cot=12):
    for s, l in ((1, "Left"), (-1, "Right")):
        dobrar(rig, l + "Arm", (Y, s * desce), (X, -frente)); dobrar(rig, l + "ForeArm", (X, -cot))


def em_pe(r):
    bracos(r, 34, 4, 14); dobrar(r, "Hips", (Y, 3)); dobrar(r, "RightUpLeg", (Y, -6), (X, -10)); dobrar(r, "RightLeg", (X, 16)); dobrar(r, "LeftUpLeg", (Y, 6)); dobrar(r, "Head", (Z, 22))

def cintura(r):
    for s, l in ((1, "Left"), (-1, "Right")): dobrar(r, l + "Arm", (Y, s * 14), (X, 18)); dobrar(r, l + "ForeArm", (Z, -s * 25), (Y, s * 78), (X, -12))
    dobrar(r, "LeftUpLeg", (Y, 5)); dobrar(r, "RightUpLeg", (Y, -5)); dobrar(r, "Head", (X, -4), (Z, -14))

def vibrando(r):
    for s, l in ((1, "Left"), (-1, "Right")): dobrar(r, l + "Arm", (Y, -s * (100 if s > 0 else 88)), (X, -8)); dobrar(r, l + "ForeArm", (Y, -s * 18))
    dobrar(r, "Spine1", (X, 7)); dobrar(r, "Head", (X, 8)); dobrar(r, "LeftUpLeg", (X, -8)); dobrar(r, "LeftLeg", (X, 16))

def andando(r):
    bracos(r, 38, 0, 22); dobrar(r, "LeftArm", (X, 24)); dobrar(r, "RightArm", (X, -26)); dobrar(r, "LeftUpLeg", (X, -24), (Y, 7)); dobrar(r, "LeftLeg", (X, 8)); dobrar(r, "RightUpLeg", (X, 18), (Y, -7)); dobrar(r, "RightLeg", (X, 26)); dobrar(r, "RightFoot", (X, 14)); dobrar(r, "Spine", (X, -3))

def sentado(r):
    dobrar(r, "Hips", (X, -17))                                              # tronco reclinado na lona
    for s, l in ((1, "Left"), (-1, "Right")): dobrar(r, l + "UpLeg", (X, -68 + s * 2), (Y, s * 4)); dobrar(r, l + "Leg", (X, 39 - s * 2)); dobrar(r, l + "Foot", (X, -6)); dobrar(r, l + "Arm", (Y, s * 30), (X, -4)); dobrar(r, l + "ForeArm", (X, -46))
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
        dobrar(r, l + "Arm", (Y, -s * 62)); dobrar(r, l + "ForeArm", (Y, -s * 70))
        for osso, ponta in (("Arm", "ForeArm"), ("ForeArm", "Hand")):         # cotovelo e mão encostam na canga
            for _ in range(6):
                falta = alvo(l + ponta) - peito
                if abs(falta) < .006: break
                dobrar(r, l + osso, (X, math.degrees(falta / .27)))
        dobrar(r, l + "UpLeg", (X, -5)); dobrar(r, l + "Foot", (X, 55))
    dobrar(r, "Head", (Z, 60))


# nome: corpo, cabelo, pose, tipo de apoio
GENTE = {"PeF": ("F", "Ponytail01", em_pe, "chao"), "PeM": ("M", "Short02", cintura, "chao"), "VibraM": ("M", "Short01", vibrando, "chao"), "VibraF": ("F", "Braid01", vibrando, "chao"),
         "AndaM": ("M", "Short04", andando, "chao"), "AndaF": ("F", "Bob02", andando, "chao"), "SentaF": ("F", "Ponytail01", sentado, "cadeira"), "SentaM": ("M", "Short02", sentado, "cadeira"), "DeitaF": ("F", "Bob02", de_brucos, "canga")}


def soltos(bm, minimo):
    """Apaga pedaços soltos com menos de `minimo` faces."""
    falta = set(bm.faces); apagar = []
    while falta:
        pilha = [falta.pop()]; ilha = list(pilha)
        while pilha:
            for e in pilha.pop().edges:
                for g in e.link_faces:
                    if g in falta: falta.remove(g); pilha.append(g); ilha.append(g)
        if len(ilha) < minimo: apagar += ilha
    bmesh.ops.delete(bm, geom=apagar, context="FACES")


def vestir(base):
    """Na pose de descanso: tira a camada de dentro da roupa e a pele que ela cobre, que furariam a malha simplificada."""
    roupas = [o for o in base if o.name.startswith("Uniforme")]; arv = []
    for o in roupas:
        bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); bm.faces.ensure_lookup_table(); t = BVHTree.FromBMesh(bm); arv.append((o, t))
        esc = o.matrix_world.to_scale().x; dentro = []
        for f in bm.faces:
            h = t.ray_cast(f.calc_center_median() - f.normal * (.0004 / esc), -f.normal, .012 / esc)     # atrás da camada de fora vem a de dentro, de costas
            g = t.ray_cast(f.calc_center_median() + f.normal * (.0004 / esc), f.normal, .30 / esc)
            if h[0] is None or (g[0] is not None and h[1].dot(f.normal) > 0): dentro.append(f)
        if len(dentro) < .7 * len(bm.faces): bmesh.ops.delete(bm, geom=dentro, context="FACES")
        soltos(bm, 40); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for o in base:
        if o in roupas or not any(m.name.endswith(".body") for m in o.data.materials): continue
        bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); mw = o.matrix_world; cob = set()
        for f in bm.faces:
            c = mw @ f.calc_center_median(); d = (mw.to_3x3() @ f.normal).normalized()
            for r, t in arv:
                inv = r.matrix_world.inverted(); e = inv.to_scale().x
                if t.ray_cast(inv @ c, (inv.to_3x3() @ d).normalized(), .07 * e)[0] is not None: cob.add(f); break
        for _ in range(2): cob = {f for f in cob if all(g in cob for e in f.edges for g in e.link_faces)}           # margem na borda
        bmesh.ops.delete(bm, geom=list(cob), context="FACES"); bm.to_mesh(o.data); bm.free()


def gerar(nome):
    gid, cab, pose, apoio = GENTE[nome]; bpy.ops.wm.read_homefile(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(CHAR, "Base", f"Atleta_{gid}.fbx")); rig = next(o for o in bpy.data.objects if o.type == "ARMATURE"); base = [o for o in bpy.data.objects if o.type == "MESH"]
    antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(CHAR, "Hair", f"Cabelo_{gid}_{cab}.fbx")); hair = [o for o in bpy.data.objects if o not in antes and o.type == "MESH"]
    for o in hair:
        for m in o.modifiers:
            if m.type == "ARMATURE": m.object = rig
    vestir(base); pose(rig); dg = bpy.context.evaluated_depsgraph_get(); final = bmesh.new(); mats = ["BanhistaPele" + gid, "BanhistaRoupa", "BanhistaCabelo", "Canga"]
    uvf = final.loops.layers.uv.new("UVMap")
    for o in base + hair:
        if any(k in o.name for k in ("eyelash", "eyebrow", "low-poly")): continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); alvo = 2 if o in hair or "eyebrow" in o.name else 1 if o.name.startswith("Uniforme") else 0
        nomes = [m.name for m in me.materials]; bm = bmesh.new(); bm.from_mesh(me)
        if o in hair: bmesh.ops.delete(bm, geom=[f for f in bm.faces if "Mechas" in nomes[f.material_index]], context="FACES")
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004)
        if o in hair: soltos(bm, 60)
        tmp = bpy.data.meshes.new("t"); bm.to_mesh(tmp); bm.free()
        t = bpy.data.objects.new("t", tmp); bpy.context.scene.collection.objects.link(t); alvo_tris = {0: 1900, 1: 480, 2: 800}[alvo]; n = sum(len(p.vertices) - 2 for p in tmp.polygons)
        if n > alvo_tris: d = t.modifiers.new("d", "DECIMATE"); d.ratio = alvo_tris / n
        dg2 = bpy.context.evaluated_depsgraph_get(); r = bpy.data.meshes.new_from_object(t.evaluated_get(dg2)); b2 = bmesh.new(); b2.from_mesh(r); uv = b2.loops.layers.uv.active; mapa = {}
        for f in b2.faces:
            vs = []
            for v in f.verts:
                if v not in mapa: mapa[v] = final.verts.new(v.co)
                vs.append(mapa[v])
            try: g = final.faces.new(vs)
            except ValueError: continue
            g.smooth = True; g.material_index = alvo
            for l, l0 in zip(g.loops, f.loops): l[uvf].uv = l0[uv].uv if uv else (0, 0)
        b2.free(); bpy.data.objects.remove(t)
    if apoio == "canga":
        bmesh.ops.rotate(final, verts=final.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, "X"))     # de costas para cima, cabeça em -y
        co = np.array([v.co for v in final.verts]); c = co.mean(0); tronco = (np.abs(co[:, 0] - c[0]) < .13) & (co[:, 1] > np.percentile(co[:, 1], 30)) & (co[:, 1] < np.percentile(co[:, 1], 75)); bmesh.ops.translate(final, verts=final.verts, vec=(-c[0], -(co[:, 1].min() + co[:, 1].max()) / 2, .012 - np.percentile(co[tronco, 2], 4)))
        N = 9; P = [[final.verts.new(((i / (N - 1) - .5) * 1.05, (j / (N - 1) - .5) * 1.95, .008 + .010 * math.sin(i * 1.9 + j) * math.sin(j * 1.3))) for i in range(N)] for j in range(N)]
        for j in range(N - 1):
            for i in range(N - 1):
                g = final.faces.new([P[j][i], P[j][i + 1], P[j + 1][i + 1], P[j + 1][i]]); g.material_index = 3; g.smooth = True
                for l, (a, b) in zip(g.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uvf].uv = (a / 2, b / 2)
    else:
        z = np.array([v.co.z for v in final.verts]); quad = rig.matrix_world @ rig.pose.bones["mixamorig:Hips"].head
        bmesh.ops.translate(final, verts=final.verts, vec=(-quad.x, -quad.y + (-.03 if apoio == "cadeira" else 0), -z.min() if apoio == "chao" else .305 - quad.z))
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    me = bpy.data.meshes.new("Banhista" + nome); final.to_mesh(me); final.free()
    for n in mats:
        m = bpy.data.materials.get(n) or bpy.data.materials.new(n); me.materials.append(m)
    ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.material_slot_remove_unused(); p = os.path.join(SAIDA, me.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
    print("[torcida]", me.name, sum(len(q.vertices) - 2 for q in me.polygons), "triângulos, base z %.2f" % min(v.co.z for v in me.vertices), flush=True)


if __name__ == "__main__":
    from PIL import Image
    for g in "FM": Image.open(os.path.join(CHAR, "Base", f"Atleta_{g}.fbm", f"pele_{g}_albedo.png")).convert("RGB").resize((512, 512), Image.LANCZOS).save(os.path.join(TEX, f"BanhistaPele{g}Cor.jpg"), quality=90)
    for n in [a for a in sys.argv[1:] if a in GENTE] or GENTE: gerar(n)
