"""Renderiza uma prévia (frente e 3/4) do atleta aberto. Uso:
blender -b ArtSource/Characters/Atleta_M.blend --python Tools/Blender/render_preview.py -- saida.png
"""
import bpy, sys, math, mathutils

saida = sys.argv[sys.argv.index("--") + 1]
cena = bpy.context.scene
cena.render.engine = "BLENDER_EEVEE_NEXT"
cena.render.resolution_x = 900
cena.render.resolution_y = 1000
cena.render.film_transparent = False
if cena.world is None:
    cena.world = bpy.data.worlds.new("W")
cena.world.use_nodes = True
cena.world.node_tree.nodes["Background"].inputs[0].default_value = (0.85, 0.75, 0.6, 1)
cena.world.node_tree.nodes["Background"].inputs[1].default_value = 0.8

sol = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN"))
sol.data.energy = 3.5
sol.rotation_euler = (math.radians(50), 0, math.radians(30))
cena.collection.objects.link(sol)

malhas = [o for o in cena.objects if o.type == "MESH" and o.visible_get()]
pts = [o.matrix_world @ mathutils.Vector(c) for o in malhas for c in o.bound_box]
zmax = max(p.z for p in pts); zmin = min(p.z for p in pts)
centro = mathutils.Vector((0, 0, (zmax + zmin) / 2))

cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.lens = 50
cena.collection.objects.link(cam)
cena.camera = cam

def mirar(pos, alvo):
    cam.location = pos
    d = alvo - pos
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

base = saida[:-4]
mirar(mathutils.Vector((0, -4.2, centro.z)), centro)
cena.render.filepath = base + "_frente.png"
bpy.ops.render.render(write_still=True)
mirar(mathutils.Vector((2.6, -3.0, centro.z + 0.2)), centro)
cena.render.filepath = base + "_34.png"
bpy.ops.render.render(write_still=True)
rosto = mathutils.Vector((0, 0, zmax - 0.13))
mirar(mathutils.Vector((0.35, -0.9, zmax - 0.1)), rosto)
cena.render.filepath = base + "_rosto.png"
bpy.ops.render.render(write_still=True)
print("RENDER_OK", base)
