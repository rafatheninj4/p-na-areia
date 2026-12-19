"""
Gera os atletas base do Pé na Areia com o MPFB (MakeHuman para Blender).

Como rodar (na raiz do repositório):
  "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" -b --python Tools/Blender/gerar_atletas.py

Requisitos: Blender 4.5 LTS, extensão MPFB 2.0.17+ e o pacote "makehuman_system_assets" (CC0)
mais o pacote "underwear01" (CC0) instalados no MPFB.

Saída:
  Assets/Art/Characters/Base/Atleta_<M|F>.fbx        corpo + olhos + sobrancelha + cílios + uniforme
  Assets/Art/Characters/Hair/Cabelo_<M|F>_<nome>.fbx  um cabelo por arquivo, no mesmo esqueleto
  ArtSource/Characters/Atleta_<M|F>.blend             arquivo-fonte para ajustes manuais
Todas as peças usam o esqueleto "mixamo_unity" (Humanoid no Unity, compatível com animações Mixamo).

Depois rode Tools/Blender/acabar_atletas.py: pele neutra com poros, uniforme gerado do corpo e texturas assadas.
"""
import bpy, os

from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.assetservice import AssetService

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BASE = os.path.join(RAIZ, "Assets", "Art", "Characters", "Base")
OUT_HAIR = os.path.join(RAIZ, "Assets", "Art", "Characters", "Hair")
OUT_SRC = os.path.join(RAIZ, "ArtSource", "Characters")
for d in (OUT_BASE, OUT_HAIR, OUT_SRC):
    os.makedirs(d, exist_ok=True)

RACA_BR = {"asian": 0.1, "caucasian": 0.45, "african": 0.45}

ATLETAS = [
    {
        "id": "M",
        "macro": {"gender": 1.0, "age": 0.5, "muscle": 0.75, "weight": 0.45, "proportions": 0.7,
                  "height": 0.55, "cupsize": 0.5, "firmness": 0.5, "race": RACA_BR},
        "pele": "Young african male",
        "sobrancelha": "Eyebrow001",
        "cilios": "Eyelashes01",
        "roupas": ["Wolgade female panties 01"],   # serve de sunga no corpo masculino
        "cor_uniforme": (0.05, 0.25, 0.75, 1.0),
        "olhos": "brown",
        "afastar_sunga": True,
        "cabelos": ["Short02", "Short04", "Short01", "Afro01"],
    },
    {
        "id": "F",
        "macro": {"gender": 0.0, "age": 0.5, "muscle": 0.65, "weight": 0.4, "proportions": 0.7,
                  "height": 0.45, "cupsize": 0.45, "firmness": 0.6, "race": RACA_BR},
        "pele": "Young caucasian female",
        "sobrancelha": "Eyebrow010",
        "cilios": "Eyelashes02",
        "roupas": ["Wolgade female top 01", "Wolgade female panties 01"],
        "cor_uniforme": (0.95, 0.75, 0.05, 1.0),
        "olhos": "brownlight",
        "afastar_sunga": True,
        "cabelos": ["Ponytail01", "Braid01", "Bob02", "Afro01"],
    },
]


def asset(sub, label, tipo="mhclo"):
    lista = AssetService.get_asset_list(sub, tipo)
    if label not in lista:
        raise RuntimeError(f"Asset '{label}' não encontrado em {sub}: {sorted(lista)}")
    return lista[label]["full_path"]


def ativar(obj):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def achatar_shape_keys(obj):
    if obj and obj.data.shape_keys:
        ativar(obj)
        bpy.ops.object.shape_key_remove(all=True, apply_mix=True)


def uuid_mhclo(caminho):
    with open(caminho, encoding="utf-8", errors="ignore") as f:
        for linha in f:
            if linha.startswith("uuid"):
                return linha.split()[1].strip()
    return None


def material_liso(obj, cor):
    """Troca o material da roupa por uma cor lisa: no Unity a cor da dupla é aplicada por cima."""
    mat = bpy.data.materials.new("Uniforme_Primaria")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = cor
    bsdf.inputs["Roughness"].default_value = 0.6
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def esconder_sob_roupa(corpo, roupas):
    """Afasta a parte de baixo do uniforme 4 mm do corpo, para a pele não atravessar o tecido."""
    for r in roupas:
        ativar(r)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.transform.shrink_fatten(value=0.004)
        bpy.ops.object.mode_set(mode="OBJECT")


def prender_no_esqueleto(obj, armature):
    """MPFB pendura olhos e roupas no corpo; no FBX elas precisam ser filhas do esqueleto para virarem malhas skinnadas."""
    mw = obj.matrix_world.copy()
    obj.parent = armature
    obj.matrix_world = mw
    if not any(m.type == "ARMATURE" for m in obj.modifiers):
        mod = obj.modifiers.new("Armature", "ARMATURE")
        mod.object = armature
    for m in obj.modifiers:
        if m.type == "ARMATURE":
            m.object = armature


def remover_helpers(corpo):
    """Aplica a máscara que esconde a geometria auxiliar do MakeHuman."""
    achatar_shape_keys(corpo)
    for m in list(corpo.modifiers):
        if m.type == "MASK":
            ativar(corpo)
            bpy.ops.object.modifier_apply(modifier=m.name)


def exportar(objs, caminho):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=caminho, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False,
        path_mode="COPY", embed_textures=False, use_armature_deform_only=True,
    )
    print("EXPORTADO", caminho)


def tirar_subdiv(obj):
    for m in list(obj.modifiers):
        if m.type == "SUBSURF":
            obj.modifiers.remove(m)


def gerar(spec):
    bpy.ops.wm.read_homefile(use_empty=True)
    corpo = HumanService.create_human(macro_detail_dict=spec["macro"])
    corpo.name = f"Atleta_{spec['id']}_Corpo"
    HumanService.set_character_skin(asset("skins", spec["pele"], "mhmat"), corpo, skin_type="GAMEENGINE")
    pecas = []
    pecas.append(HumanService.add_mhclo_asset(asset("eyes", "Low-poly"), corpo, asset_type="Eyes", subdiv_levels=0,
                                              material_type="GAMEENGINE",
                                              alternative_materials={uuid_mhclo(asset("eyes", "Low-poly")): f"materials/{spec['olhos']}.mhmat"}))
    for sub, label, tipo in [("eyebrows", spec["sobrancelha"], "Eyebrows"),
                             ("eyelashes", spec["cilios"], "Eyelashes")]:
        pecas.append(HumanService.add_mhclo_asset(asset(sub, label), corpo, asset_type=tipo,
                                                  subdiv_levels=0, material_type="GAMEENGINE"))
    for label in spec["roupas"]:
        roupa = HumanService.add_mhclo_asset(asset("clothes", label), corpo, asset_type="Clothes",
                                             subdiv_levels=0, material_type="GAMEENGINE")
        roupa.name = "Uniforme_" + ("Top" if "top" in label.lower() else "Baixo")
        material_liso(roupa, spec["cor_uniforme"])
        pecas.append(roupa)
    HumanService.add_builtin_rig(corpo, "mixamo_unity", import_weights=True)
    armature = corpo.parent
    armature.name = f"Atleta_{spec['id']}_Rig"

    # Cabelos entram antes de remover a geometria auxiliar: alguns usam os vértices auxiliares para se ajustar.
    cabelos = []
    for label in spec["cabelos"]:
        cabelo = HumanService.add_mhclo_asset(asset("hair", label), corpo, asset_type="Hair",
                                              subdiv_levels=0, material_type="GAMEENGINE")
        cabelo.name = f"Cabelo_{spec['id']}_{label}"
        cabelos.append((label, cabelo))

    remover_helpers(corpo)
    pecas = [p for p in pecas if p]
    if spec.get("afastar_sunga"):
        esconder_sob_roupa(corpo, [p for p in pecas if p.name == "Uniforme_Baixo"])
    for p in pecas + [c for _, c in cabelos]:
        achatar_shape_keys(p)
        tirar_subdiv(p)
        prender_no_esqueleto(p, armature)

    exportar([armature, corpo] + pecas, os.path.join(OUT_BASE, f"Atleta_{spec['id']}.fbx"))
    tris = sum(sum(len(f.vertices) - 2 for f in o.data.polygons) for o in [corpo] + pecas)
    print("TRIANGULOS", spec["id"], tris)

    for label, cabelo in cabelos:
        exportar([armature, cabelo], os.path.join(OUT_HAIR, f"Cabelo_{spec['id']}_{label}.fbx"))
        print("TRIANGULOS_CABELO", label, sum(len(f.vertices) - 2 for f in cabelo.data.polygons))
    for _, cabelo in cabelos[1:]:
        cabelo.hide_set(True)
        cabelo.hide_render = True
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_SRC, f"Atleta_{spec['id']}.blend"), compress=True)


for s in ATLETAS:
    gerar(s)
print("FIM_OK")
