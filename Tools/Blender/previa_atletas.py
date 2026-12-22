"""
Prévia dos atletas como o jogo monta: tom de pele multiplicando a textura e cor da dupla no uniforme.
Uso:  blender -b --python Tools/Blender/previa_atletas.py -- <pasta com Atleta_F.fbx e Atleta_M.fbx> <saida.png> [rosto]
"""
import bpy, sys, math, os
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
pasta, saida = args[0], args[1]
modo = args[2] if len(args) > 2 else "grupo"
modo_rosto = modo != "grupo"

# Acessórios por atleta da prévia: (corpo, n-ésimo daquele corpo) -> nomes em Assets/Art/Characters/Acessorios
ACESSORIOS = {("F", 0): ["Oculos", "Viseira", "Munhequeira", "Tornozeleira"], ("M", 0): ["Bone", "Munhequeira"],
              ("F", 1): ["Tornozeleira"], ("M", 1): ["Oculos", "Munhequeira", "Tornozeleira"],
              ("F", 2): ["Viseira", "Munhequeira"], ("M", 2): ["Viseira"]}
# Mesmos valores de TonsDePele.Multiplicadores (Assets/Scripts/Core/Aparencia.cs).
TONS = [0xFFFFFF, 0xF2D9C4, 0xE0BC9A, 0xC99A72, 0xA87650, 0x8A5A3A, 0x6E4429, 0x55331F]
CORES = [(0.05, 0.25, 0.75), (0.95, 0.75, 0.05), (0.8, 0.1, 0.12)]


def lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hexrgb(h):
    return tuple(lin(((h >> s) & 0xFF) / 255) for s in (16, 8, 0))


def tingir(mat, rgb, chave):
    """Multiplica a cor base (com ou sem textura) por rgb, como o MaterialPropertyBlock do jogo."""
    nt = mat.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tint = nt.nodes.new("ShaderNodeMix"); tint.data_type = "RGBA"; tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1.0
    tint.inputs["B"].default_value = (*rgb, 1)
    ligacao = b.inputs["Base Color"].links
    if ligacao:
        nt.links.new(ligacao[0].from_socket, tint.inputs["A"])
    else:
        tint.inputs["A"].default_value = (1, 1, 1, 1)
    nt.links.new(tint.outputs["Result"], b.inputs["Base Color"])
    if chave == "pele":
        for l in list(b.inputs["Alpha"].links):
            nt.links.remove(l)
        b.inputs["Alpha"].default_value = 1.0
        b.inputs["Subsurface Weight"].default_value = 0.12
        b.inputs["Subsurface Radius"].default_value = (1.0, 0.35, 0.2)
        b.inputs["Roughness"].default_value = 0.5


PASTA_CHAR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "Characters"))
CABELOS = {"F": ["Ponytail01", "Braid01", "Bob02", "Afro01"], "M": ["Short02", "Afro01", "Short04", "Short01"]}
COR_CABELO = [(0.035, 0.022, 0.014), (0.12, 0.07, 0.035), (0.30, 0.18, 0.08), (0.02, 0.015, 0.012)]
contagem = {"F": 0, "M": 0}


def importar_em(caminho, x):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=caminho)
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        if o.parent is None:
            o.location.x += x
    return novos


def carregar(gid, x, tom, cor):
    novos = importar_em(os.path.join(pasta, f"Atleta_{gid}.fbx"), x)
    rig = next(o for o in novos if o.type == "ARMATURE")
    # cabelo e acessórios (mesmo esqueleto, em pose de repouso)
    i = contagem[gid]; contagem[gid] += 1
    cab = CABELOS[gid][i % len(CABELOS[gid])]
    extras = importar_em(os.path.join(PASTA_CHAR, "Hair", f"Cabelo_{gid}_{cab}.fbx"), x)
    for o in extras:
        if o.type == "MESH":
            for j, m in enumerate(o.data.materials):
                m = m.copy(); o.data.materials[j] = m
                nt = m.node_tree
                b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
                img = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
                if img and not b.inputs["Alpha"].links:
                    nt.links.new(img.outputs["Alpha"], b.inputs["Alpha"])
                if "Mechas" not in m.name:
                    tingir(m, COR_CABELO[i % len(COR_CABELO)], "cabelo")
    pasta_ac = os.path.join(PASTA_CHAR, "Acessorios")
    for nome in ACESSORIOS.get((gid, i), []):
        caminho = os.path.join(pasta_ac, f"{nome}_{gid}.fbx")
        if os.path.isfile(caminho):
            for o in importar_em(caminho, x):
                if o.type == "MESH":
                    for j, m in enumerate(o.data.materials):
                        if m.name.startswith("Uniforme"):
                            m = m.copy(); o.data.materials[j] = m
                            tingir(m, cor, "roupa")
    novos += extras
    for o in novos:
        if o.type != "MESH":
            continue
        mats = []
        for i, m in enumerate(o.data.materials):
            m = m.copy()
            o.data.materials[i] = m
            if m.name.startswith("Uniforme"):
                tingir(m, cor, "roupa")
            elif ".body" in m.name:
                tingir(m, hexrgb(tom), "pele")
            mats.append(m)
            # cílios e sobrancelhas usam alfa
            if any(k in m.name for k in ("eyebrow", "eyelash")):
                nt = m.node_tree
                b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
                img = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
                if img:
                    nt.links.new(img.outputs["Alpha"], b.inputs["Alpha"])
    return rig


bpy.ops.wm.read_homefile(use_empty=True)
cena = bpy.context.scene
cena.render.engine = "CYCLES"
cena.cycles.device = "CPU"
cena.cycles.samples = 32
cena.cycles.use_denoising = True
cena.render.resolution_x = 1600 if not modo_rosto else 1200
cena.render.resolution_y = 900 if not modo_rosto else 700
cena.view_settings.view_transform = "AgX"
cena.view_settings.look = "AgX - Medium High Contrast"
cena.view_settings.exposure = -1.9

mundo = bpy.data.worlds.new("Ceu"); cena.world = mundo
mundo.use_nodes = True
fundo = mundo.node_tree.nodes["Background"]
ceu = mundo.node_tree.nodes.new("ShaderNodeTexSky")
ceu.sun_elevation = math.radians(18); ceu.sun_rotation = math.radians(200)
mundo.node_tree.links.new(ceu.outputs["Color"], fundo.inputs["Color"])
fundo.inputs["Strength"].default_value = 0.35

sol = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN"))
sol.data.energy = 4.0; sol.data.color = (1.0, 0.88, 0.72); sol.data.angle = math.radians(1.5)
sol.rotation_euler = (math.radians(62), 0, math.radians(-35))
cena.collection.objects.link(sol)

chao = bpy.data.meshes.new("Areia")
chao.from_pydata([(-20, -20, 0), (20, -20, 0), (20, 20, 0), (-20, 20, 0)], [], [(0, 1, 2, 3)])
areia = bpy.data.objects.new("Areia", chao); cena.collection.objects.link(areia)
m = bpy.data.materials.new("Areia"); m.use_nodes = True
m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.62, 0.5, 0.36, 1)
m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.95
chao.materials.append(m)

if modo in ("uniforme", "corpo"):
    elenco = [("F", -0.45, TONS[3], CORES[0]), ("M", 0.45, TONS[6], CORES[2])]
elif modo_rosto:
    elenco = [("M", -0.3, TONS[2], CORES[0]), ("F", 0.3, TONS[6], CORES[1])]
else:
    elenco = [("F", -2.5, TONS[0], CORES[1]), ("M", -1.5, TONS[2], CORES[0]), ("F", -0.5, TONS[4], CORES[2]),
              ("M", 0.5, TONS[5], CORES[1]), ("F", 1.5, TONS[6], CORES[0]), ("M", 2.5, TONS[7], CORES[2])]
for gid, x, tom, cor in elenco:
    carregar(gid, x, tom, cor)

cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cena.collection.objects.link(cam)
cena.camera = cam
if modo == "uniforme":
    cam.data.lens = 50
    pos, alvo = Vector((1.2, -3.0, 1.25)), Vector((0, 0, 1.05))
elif modo == "corpo":
    cam.data.lens = 60
    pos, alvo = Vector((0.9, -3.4, 1.2)), Vector((0, 0, 0.98))
elif modo_rosto:
    cam.data.lens = 85
    pos, alvo = Vector((0.2, -2.6, 1.62)), Vector((0, 0, 1.56))
else:
    cam.data.lens = 40
    pos, alvo = Vector((0.8, -7.2, 1.3)), Vector((0, 0, 0.9))
cam.location = pos
cam.rotation_euler = (alvo - pos).to_track_quat("-Z", "Y").to_euler()
cena.render.filepath = saida
bpy.ops.render.render(write_still=True)
if modo == "uniforme":
    pos = Vector((-1.2, 3.0, 1.25))
    cam.location = pos
    cam.rotation_euler = (alvo - pos).to_track_quat("-Z", "Y").to_euler()
    cena.render.filepath = saida[:-4] + "_costas.png"
    bpy.ops.render.render(write_still=True)
print("PREVIA_OK", saida)
