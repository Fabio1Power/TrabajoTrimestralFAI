# Exporta los .blend de ArteFuente_Blender a FBX listos para Unity (pivote centrado, frente = +Z en Unity).
# Uso:  pip install bpy   y luego   python Tools/exportar_blend_a_fbx.py ArteFuente_Blender Assets/_Project/Art/Models
import bpy, sys, os, math, mathutils, json
src_root, out_dir = sys.argv[-2], sys.argv[-1]
# (blend relative path, object names or None, euler deg rotation applied in Blender space, output name)
# Target convention: nose/front -> Blender -Y, top -> +Z  ==> Unity +Z forward / +Y up after FBX export.
SPECS = [
 ("NaveEspacialJuego.blend", None, (0,0,-90), "Nave_Valkyria"),
 ("NaveFAI.blend", None, (0,0,0), "Nave_Mafia"),
 ("Alien kamikaze.blend", None, (0,0,-90), "Alien_Kamikaze"),
 ("Misil.blend", None, (90,0,0), "Misil"),
 ("Cohete 2/Cohete 2.blend", None, (90,0,0), "Cohete_Mina"),
 ("Cohete/Cohete.blend", None, (0,0,0), "Cohete_Carguero"),
 ("Meteoro.blend", None, (0,0,0), "Meteoro"),
 ("Coleccionable/Coleccionable.blend", None, (0,0,0), "Moneda_Rainbow"),
 ("estrella.blend", ["Circle"], (90,0,0), "Estrella"),
 ("PowerUp.blend", ["Icosphere","Cylinder","Torus","Torus.001"], (0,0,0), "PowerUp_Escudo"),
 ("PowerUp.blend", ["Cube","Torus.002","Torus.003"], (0,0,0), "PowerUp_Reparar"),
 ("PowerUp.blend", ["Torus.004","Torus.005"], (0,0,0), "PowerUp_Disparo"),
 ("Anillo.blend", None, (0,0,0), "Anillo_Estelar"),
 ("Aro Estrella/Aro Estrella.blend", None, (0,0,0), "Aro_Meta"),
 ("Arco/Arco.blend", None, (90,0,0), "Arco"),
 ("Cartel.blend", None, (0,0,0), "Cartel_Holografico"),
 ("PlacaMetalica.blend", None, (0,0,0), "Placa_Metalica"),
 ("Planeta 1.blend", None, (0,0,0), "Planeta"),
 ("satelite.blend", None, (0,0,0), "Satelite"),
 ("Semáforo/Semáforo.blend", None, (0,0,0), "Semaforo"),
 ("Señal STOP.blend", None, (0,0,0), "Senal_STOP"),
 ("Tubos.blend", None, (0,0,0), "Tubos"),
]
def _avg_color_from_node(node):
    """Color aproximado de un nodo que alimenta Base Color (ColorRamp / Mix / RGB)."""
    if node.type == 'VALTORGB':
        els = node.color_ramp.elements
        cols = [tuple(e.color) for e in els]
        # el centro de la rampa suele ser el color dominante: media de los elementos
        return tuple(sum(c[i] for c in cols) / len(cols) for i in range(4))
    if node.type == 'RGB':
        return tuple(node.outputs[0].default_value)
    cols = [tuple(i.default_value) for i in node.inputs if i.type == 'RGBA' and not i.is_linked]
    linked = [i.links[0].from_node for i in node.inputs if i.type == 'RGBA' and i.is_linked]
    for ln in linked:
        c = _avg_color_from_node(ln)
        if c: cols.append(c)
    if cols:
        return tuple(sum(c[i] for c in cols) / len(cols) for i in range(4))
    return None

def bake_material_colors():
    """El exportador FBX sólo escribe el valor por defecto de 'Base Color'. Si está conectado a
    una rampa o mezcla procedural, se sustituye por su color medio (las texturas se conservan)."""
    for m in bpy.data.materials:
        if not (m.use_nodes and m.node_tree): continue
        for n in m.node_tree.nodes:
            if n.type != 'BSDF_PRINCIPLED': continue
            for sock_name in ('Base Color', 'Emission Color'):
                sock = n.inputs.get(sock_name)
                if sock is None or not sock.is_linked: continue
                src = sock.links[0].from_node
                if src.type == 'TEX_IMAGE': continue
                c = _avg_color_from_node(src)
                if c is None: continue
                m.node_tree.links.remove(sock.links[0])
                sock.default_value = c
                if sock_name == 'Base Color': m.diffuse_color = c

report = {}
for rel, names, rot, outname in SPECS:
    bpy.ops.wm.open_mainfile(filepath=os.path.join(src_root, rel))
    sc = bpy.context.scene
    bake_material_colors()
    # drop animation so the exported mesh is static (spin is done in Unity)
    for o in sc.objects:
        o.animation_data_clear()
    keep = [o for o in sc.objects if o.type == 'MESH' and (names is None or o.name in names)]
    dg = bpy.context.evaluated_depsgraph_get()
    baked = []
    for o in keep:
        ev = o.evaluated_get(dg)
        me = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=dg)
        me.transform(o.matrix_world)
        no = bpy.data.objects.new(o.name, me)
        baked.append(no)
    for o in list(sc.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for no in baked:
        sc.collection.objects.link(no)
    R = mathutils.Euler([math.radians(a) for a in rot], 'XYZ').to_matrix().to_4x4()
    for no in baked: no.data.transform(R)
    pts = [v.co for no in baked for v in no.data.vertices]
    mn = mathutils.Vector([min(p[i] for p in pts) for i in range(3)])
    mx = mathutils.Vector([max(p[i] for p in pts) for i in range(3)])
    ctr = (mn + mx) / 2
    for no in baked: no.data.transform(mathutils.Matrix.Translation(-ctr))
    for no in baked: no.select_set(True)
    out = os.path.join(out_dir, outname + ".fbx")
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, mesh_smooth_type='FACE',
        bake_anim=False, path_mode='COPY', embed_textures=True, add_leaf_bones=False)
    size = mx - mn
    report[outname] = {"src": rel, "size_blender": [round(size.x,3), round(size.y,3), round(size.z,3)], "objects": [o.name for o in baked]}
print("REPORT", json.dumps(report))
