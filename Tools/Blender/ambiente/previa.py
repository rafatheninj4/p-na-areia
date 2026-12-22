"""
Prévia dos modelos do cenário no Cycles, com os mesmos materiais do Unity (Modelos/materiais.json).
Uso: python Tools/Blender/ambiente/previa.py saida.jpg Modelo [Modelo ...]
Face virada para o lado errado aparece em rosa-choque.
"""
import bpy, json, math, os, sys
import numpy as np
from mathutils import Vector
RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
AMB = os.path.join(RAIZ, "Assets", "Art", "Ambiente"); MOD, TEX = os.path.join(AMB, "Modelos"), os.path.join(AMB, "Texturas")
DEF = {i["nome"]: i for i in json.load(open(os.path.join(MOD, "materiais.json"), encoding="utf-8"))["itens"]}


def lin(c): return [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in c]


def material(mat, conferir=True):
    """Preenche um material do Blender com a definição de mesmo nome."""
    d = DEF[mat.name.split(".")[0]]; mat.use_nodes = True; nt = mat.node_tree; N, L = nt.nodes, nt.links; N.clear()
    out = N.new("ShaderNodeOutputMaterial"); b = N.new("ShaderNodeBsdfPrincipled"); b.inputs["Roughness"].default_value = 1 - d["liso"]; b.inputs["Metallic"].default_value = d["metal"]
    b.inputs["Specular IOR Level"].default_value = .4
    def tex(arq, dados=False):
        t = N.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(TEX, arq), check_existing=True)
        if dados: t.image.colorspace_settings.name = "Non-Color"
        return t
    b.inputs["Base Color"].default_value = lin(d["cor"]) + [1]; b.inputs["Alpha"].default_value = d["alfa"]
    if d["tex"]:
        t = tex(d["tex"]); mx = N.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1; mx.inputs[7].default_value = lin(d["cor"]) + [1]
        L.new(t.outputs[0], mx.inputs[6]); L.new(mx.outputs[2], b.inputs["Base Color"])
        if d["recorte"] > 0:
            c = N.new("ShaderNodeMath"); c.operation = "GREATER_THAN"; c.inputs[1].default_value = d["recorte"]; L.new(t.outputs[1], c.inputs[0]); L.new(c.outputs[0], b.inputs["Alpha"])
    if d["normal"]:
        n = N.new("ShaderNodeNormalMap"); n.inputs[0].default_value = d["forca"]; L.new(tex(d["normal"], True).outputs[0], n.inputs[1]); L.new(n.outputs[0], b.inputs["Normal"])
    sai = b.outputs[0]
    if conferir and not d["dupla"]:
        g = N.new("ShaderNodeNewGeometry"); e = N.new("ShaderNodeEmission"); e.inputs[0].default_value = (1, 0, .6, 1); m = N.new("ShaderNodeMixShader"); L.new(g.outputs["Backfacing"], m.inputs[0]); L.new(sai, m.inputs[1]); L.new(e.outputs[0], m.inputs[2]); sai = m.outputs[0]
    L.new(sai, out.inputs[0])


def ceu(elev=28, az=-50, forca=.13):
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True; s = w.node_tree.nodes.new("ShaderNodeTexSky"); s.sky_type = "NISHITA"; s.sun_elevation = math.radians(elev); s.sun_rotation = math.radians(az); s.sun_intensity = .5; s.sun_size = math.radians(1.5)
    w.node_tree.links.new(s.outputs[0], w.node_tree.nodes["Background"].inputs[0]); w.node_tree.nodes["Background"].inputs[1].default_value = forca


def importar(nome):
    antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(MOD, nome + ".fbx")); return [o for o in bpy.data.objects if o not in antes and o.type == "MESH"]


def render(saida, w, h, amostras=24):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = amostras; s.cycles.use_denoising = True; s.cycles.max_bounces = 4; s.cycles.transparent_max_bounces = 16
    s.render.resolution_x, s.render.resolution_y = w, h; s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"; s.render.image_settings.file_format = "JPEG"; s.render.image_settings.quality = 92; s.render.filepath = saida; bpy.ops.render.render(write_still=True)


def camera(pos, alvo, lente=50):
    c = bpy.data.cameras.new("c"); c.lens = lente; c.clip_end = 5000; o = bpy.data.objects.new("c", c); bpy.context.scene.collection.objects.link(o); o.location = pos; o.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat("-Z", "Y").to_euler(); bpy.context.scene.camera = o


def folha(saida, nomes, T=480):
    from PIL import Image, ImageDraw
    ims = []
    for n in nomes:
        n, _, az = n.partition("@"); az = math.radians(float(az or 32))
        bpy.ops.wm.read_homefile(use_empty=True); obs = [o for parte in n.split("+") for o in importar(parte)]      # "Cadeira+BanhistaSentaM" monta junto
        for m in bpy.data.materials: material(m)
        ps = np.array([o.matrix_world @ v.co for o in obs for v in o.data.vertices]); lo, hi = ps.min(0), ps.max(0); c = (lo + hi) / 2; r = np.linalg.norm(hi - lo) / 2
        bpy.ops.mesh.primitive_plane_add(size=r * 40, location=(c[0], c[1], lo[2] if n in ("Bola",) else min(0, 0) )); p = bpy.data.materials.new("chao"); p.diffuse_color = (1, 1, 1, 1); p.use_nodes = True; p.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (.62, .52, .38, 1); bpy.context.object.data.materials.append(p)
        ceu(); d = np.array([math.sin(az) * .95, -math.cos(az) * .95, .32]); d /= np.linalg.norm(d); camera(c + d * r * 3.05, c, 52); f = f"/tmp/prev/_{n}.jpg"; render(f, T, T, 20); im = Image.open(f).convert("RGB"); ImageDraw.Draw(im).text((8, 6), n, fill="black"); ims.append(im)
    col = min(4, len(ims)); S = Image.new("RGB", (T * col, T * math.ceil(len(ims) / col)))
    for i, im in enumerate(ims): S.paste(im, (i % col * T, i // col * T))
    S.save(saida, quality=92)


if __name__ == "__main__":
    os.makedirs("/tmp/prev", exist_ok=True); folha(sys.argv[1], sys.argv[2:])
