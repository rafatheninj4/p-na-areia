"""
Prévia dos cabelos no rosto do atleta, de frente e de costas, em Cycles.
Uso: python Tools/Blender/previa_cabelos.py saida.jpg [Cabelo_M_Short02 ...]
"""
import bpy, math, os, sys, tempfile
from mathutils import Vector
from PIL import Image
RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CHAR = os.path.join(RAIZ, "Assets", "Art", "Characters"); TOM = {"M": (.62, .38, .23), "F": (.78, .55, .38)}


def recorte(m, corte=.38):
    """Alfa cortado como no jogo (sem meio-termo)."""
    nt = m.node_tree; b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); t = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
    if not t: return
    c = nt.nodes.new("ShaderNodeMath"); c.operation = "GREATER_THAN"; c.inputs[1].default_value = corte; nt.links.new(t.outputs["Alpha"], c.inputs[0]); nt.links.new(c.outputs[0], b.inputs["Alpha"]); b.inputs["Roughness"].default_value = .62


def cena(nome, saida, lado):
    gid = nome.split("_")[1]; bpy.ops.wm.read_homefile(use_empty=True); s = bpy.context.scene
    bpy.ops.import_scene.fbx(filepath=os.path.join(CHAR, "Base", f"Atleta_{gid}.fbx")); corpo = list(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(CHAR, "Hair", nome + ".fbx"))
    for m in bpy.data.materials:
        if ".body" in m.name:
            nt = m.node_tree; b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); t = next(n for n in nt.nodes if n.type == "TEX_IMAGE" and "albedo" in n.image.name); x = nt.nodes.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1
            nt.links.new(t.outputs["Color"], x.inputs[6]); x.inputs[7].default_value = (*TOM[gid], 1); nt.links.new(x.outputs[2], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .55
        elif m.use_nodes and not any(k in m.name for k in ("low-poly", "Uniforme", "Detalhe")): recorte(m)
    olho = next(o for o in corpo if "low-poly" in o.name); c = sum((olho.matrix_world @ v.co for v in olho.data.vertices), Vector()) / len(olho.data.vertices)
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .68, .85, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
    sol = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sol.data.energy = 3.2; sol.data.color = (1, .9, .76); sol.data.angle = .03; sol.rotation_euler = (math.radians(55), 0, math.radians(-40)); s.collection.objects.link(sol)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 85; a = math.radians({"frente": 28, "costas": 215}[lado]); alvo = c + Vector((0, .05, .0)); cam.location = alvo + Vector((math.sin(a), -math.cos(a), .12)) * 1.05
    cam.rotation_euler = (alvo - cam.location).to_track_quat("-Z", "Y").to_euler(); s.render.engine = "CYCLES"; s.cycles.samples = 24; s.cycles.use_denoising = True; s.cycles.transparent_max_bounces = 32; s.render.resolution_x = s.render.resolution_y = 420
    s.view_settings.view_transform = "AgX"; s.render.filepath = saida; bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    nomes = sys.argv[2:] or sorted(f[:-4] for f in os.listdir(os.path.join(CHAR, "Hair")) if f.endswith(".fbx")); F = Image.new("RGB", (420 * len(nomes), 840)); d = tempfile.mkdtemp()
    for i, n in enumerate(nomes):
        for j, l in enumerate(("frente", "costas")):
            p = os.path.join(d, f"{i}{l}.png"); cena(n, p, l); F.paste(Image.open(p).convert("RGB"), (420 * i, 420 * j))
    F.save(sys.argv[1], quality=92)
