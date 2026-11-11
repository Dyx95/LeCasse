# Extrait la couleur moyenne des matériaux procéduraux d'un .blend (l'export glTF les laisse blancs).
# Le .blend n'est PAS sauvegardé : tout se fait en mémoire.
#
# Usage (PowerShell) :
#   & "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup `
#     "C:\Users\andyl\Documents\Banque_Etage\carte_complete_enigmes.blend" `
#     --python Outils\extraire_couleurs_blend.py -- Assets\Editor\carte_couleurs.json
# Puis relancer « Le Casse > Construire les scènes » dans Unity. Compter environ 5 minutes pour la carte.
#
# Pour chaque matériau dont la couleur de base est branchée sur des nœuds, on cuit la passe « Diffuse / Couleur »
# de Cycles sur un plan de 2 m (32 x 32 px) et on fait la moyenne. Les matériaux à couleur fixe sont déjà
# exportés correctement dans le .glb : on les ignore.
import bpy, json, sys

out_path = sys.argv[sys.argv.index("--") + 1]

def linear_to_srgb(c):
    return 12.92 * c if c <= 0.0031308 else 1.055 * (c ** (1 / 2.4)) - 0.055

def principled(mat):
    out = next((n for n in mat.node_tree.nodes if n.type == 'OUTPUT_MATERIAL' and n.is_active_output), None)
    if out is None or not out.inputs['Surface'].links:
        return None
    node = out.inputs['Surface'].links[0].from_node
    return node if node.type == 'BSDF_PRINCIPLED' else None

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 4
scene.cycles.device = 'CPU'
scene.render.bake.use_pass_direct = False
scene.render.bake.use_pass_indirect = False
scene.render.bake.use_pass_color = True

bpy.ops.mesh.primitive_plane_add(size=2.0)
plane = bpy.context.active_object
plane.data.materials.clear()
plane.data.materials.append(None)
image = bpy.data.images.new("Cuisson_Couleur", 32, 32, float_buffer=True)

result = {}
for mat in bpy.data.materials:
    if not mat.use_nodes or mat.users == 0:
        continue
    bsdf = principled(mat)
    if bsdf is None or not bsdf.inputs['Base Color'].links:
        continue
    # Matériaux à image (personnages du pack) : la texture est déjà dans le .glb.
    if any(n.type == 'TEX_IMAGE' for n in mat.node_tree.nodes):
        continue
    # La passe Diffuse d'un métal est nulle : on cuit avec Métallique à 0 (en mémoire, le .blend n'est pas sauvé).
    metal = bsdf.inputs['Metallic']
    metal_value = metal.default_value
    metal_was_fixed = not metal.links
    for link in list(metal.links):
        mat.node_tree.links.remove(link)
    metal.default_value = 0.0
    plane.material_slots[0].material = mat
    tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = image
    mat.node_tree.nodes.active = tex
    try:
        bpy.ops.object.bake(type='DIFFUSE')
        px = list(image.pixels)
        n = len(px) // 4
        rgb = [sum(px[i::4][:n]) / n for i in range(3)]
        entry = {"couleur": [round(linear_to_srgb(max(0.0, min(1.0, c))), 4) for c in rgb]}
        if metal_was_fixed:
            entry["metallique"] = round(metal_value, 3)
        if not bsdf.inputs['Roughness'].links:
            entry["rugosite"] = round(bsdf.inputs['Roughness'].default_value, 3)
        result[mat.name] = entry
        print("OK", mat.name, entry["couleur"])
    except Exception as e:
        print("ECHEC", mat.name, e)
    finally:
        mat.node_tree.nodes.remove(tex)

# Liste lisible par JsonUtility côté Unity (pas de dictionnaire) ; -1 = valeur non fixe dans Blender, garder celle du .glb.
rows = [{"nom": k, "couleur": v["couleur"], "metallique": v.get("metallique", -1), "rugosite": v.get("rugosite", -1)}
        for k, v in sorted(result.items())]
with open(out_path, "w", encoding="utf-8") as f:
    json.dump({"materiaux": rows}, f, ensure_ascii=False, indent=1)
print("Matériaux extraits :", len(result), "->", out_path)
