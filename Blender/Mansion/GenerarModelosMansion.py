# Wrong Day · Mansión del presidente
# Genera en Blender los modelos que no existen en los assets del proyecto y los exporta a FBX para Unity.
#
# Uso (dentro de Blender, pestaña Scripting, o desde Unity con el Blender Bridge):
#     exec(open(r"<ruta>/GenerarModelosMansion.py", encoding="utf-8").read())
#
# Cada modelo:
#  - se construye con piezas sencillas (cajas biseladas, cilindros) para mantener el estilo low poly,
#  - tiene el origen en la base (en el suelo) y mirando hacia -Y de Blender (que en Unity es el frente +Z),
#  - usa materiales compartidos (pocos colores, todos los modelos comparten la misma paleta),
#  - se exporta a Assets/WrongDay/Mansion/Models/<nombre>.fbx con escala 1 = 1 metro.
import bpy
import bmesh
import math
import os
import random

RAIZ = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else ""
PROYECTO = os.path.abspath(os.path.join(RAIZ, "..", ".."))
SALIDA = os.path.join(PROYECTO, "Assets", "WrongDay", "Mansion", "Models")

# ───────────────────────────── Materiales compartidos ─────────────────────────────

PALETA = {
    "Mansion_MaderaOscura": (0.20, 0.11, 0.06),
    "Mansion_MaderaMedia": (0.38, 0.22, 0.12),
    "Mansion_Dorado": (0.85, 0.64, 0.24),
    "Mansion_Marmol": (0.90, 0.88, 0.84),
    "Mansion_MarmolOscuro": (0.18, 0.18, 0.20),
    "Mansion_Cuero": (0.30, 0.10, 0.07),
    "Mansion_Papel": (0.93, 0.90, 0.80),
    "Mansion_Negro": (0.04, 0.04, 0.05),
    "Mansion_Cristal": (0.85, 0.90, 0.95),
    "Mansion_Bombilla": (1.0, 0.85, 0.55),
    "Mansion_Verde": (0.08, 0.25, 0.15),
    "Mansion_Burdeos": (0.38, 0.05, 0.08),
    "Mansion_Azul": (0.08, 0.14, 0.32),
}
# Colores de tapas de libro (se reparten al azar entre los libros)
TAPAS = ["Mansion_Burdeos", "Mansion_Verde", "Mansion_Azul", "Mansion_Cuero", "Mansion_MaderaMedia",
         "Mansion_Negro", "Mansion_Papel"]


def material(nombre):
    m = bpy.data.materials.get(nombre)
    if m is None:
        m = bpy.data.materials.new(nombre)
        r, g, b = PALETA[nombre]
        m.diffuse_color = (r, g, b, 1)
        m.use_nodes = True
        nodo = m.node_tree.nodes.get("Principled BSDF")
        nodo.inputs["Base Color"].default_value = (r, g, b, 1)
        nodo.inputs["Roughness"].default_value = 0.35 if "Marmol" in nombre or "Dorado" in nombre else 0.7
        if "Dorado" in nombre:
            nodo.inputs["Metallic"].default_value = 0.0   # metálico se ve gris en interiores sin reflejos
        if nombre == "Mansion_Bombilla":
            nodo.inputs["Emission Color"].default_value = (r, g, b, 1)
            nodo.inputs["Emission Strength"].default_value = 4.0
    return m

# ───────────────────────────── Piezas básicas ─────────────────────────────


def limpiar_escena():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)


def caja(nombre, centro, tamaño, mat, bisel=0.0, partes=None):
    """Caja con el centro y tamaño dados (en metros). Con bisel > 0 redondea un poco los bordes."""
    malla = bpy.data.meshes.new(nombre)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= tamaño[0]
        v.co.y *= tamaño[1]
        v.co.z *= tamaño[2]
        v.co.x += centro[0]
        v.co.y += centro[1]
        v.co.z += centro[2]
    if bisel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bisel, segments=1, affect='EDGES')
    bm.to_mesh(malla)
    bm.free()
    obj = bpy.data.objects.new(nombre, malla)
    obj.data.materials.append(material(mat))
    bpy.context.collection.objects.link(obj)
    if partes is not None:
        partes.append(obj)
    return obj


def cilindro(nombre, centro, radio, alto, mat, lados=10, partes=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=radio, depth=alto, location=centro)
    obj = bpy.context.active_object
    obj.name = nombre
    obj.data.materials.clear()
    obj.data.materials.append(material(mat))
    if partes is not None:
        partes.append(obj)
    return obj


def esfera(nombre, centro, radio, mat, partes=None):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=radio, location=centro)
    obj = bpy.context.active_object
    obj.name = nombre
    obj.data.materials.clear()
    obj.data.materials.append(material(mat))
    if partes is not None:
        partes.append(obj)
    return obj


def unir(nombre, partes):
    """Junta todas las piezas en un solo objeto (menos draw calls en Unity) y deja el origen en el suelo."""
    bpy.ops.object.select_all(action='DESELECT')
    for p in partes:
        p.select_set(True)
    bpy.context.view_layer.objects.active = partes[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = nombre
    obj.data.name = nombre
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')   # el cursor está en (0,0,0): origen en la base
    bpy.ops.object.shade_flat()
    return obj


def exportar(obj):
    os.makedirs(SALIDA, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    ruta = os.path.join(SALIDA, obj.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                             object_types={'MESH'}, path_mode='AUTO')
    return ruta

# ───────────────────────────── Libros ─────────────────────────────


def libro(partes, x, y, z, ancho, alto, fondo, tapa):
    """Un libro de pie: tapas y lomo de color + bloque de páginas color papel, algo metido.
    x = centro a lo largo de la balda, y = fondo, z = base. El lomo mira hacia -Y (hacia fuera)."""
    piezas = []
    caja("Tapa", (x, y, z + alto / 2), (ancho, fondo, alto), tapa, 0.004, piezas)
    caja("Paginas", (x, y + 0.006, z + alto / 2), (ancho * 0.86, fondo, alto * 0.94), "Mansion_Papel", 0, piezas)
    # Dos bandas doradas en el lomo
    caja("Banda", (x, y - fondo / 2 - 0.002, z + alto * 0.82), (ancho * 0.9, 0.004, 0.012), "Mansion_Dorado", 0, piezas)
    caja("Banda", (x, y - fondo / 2 - 0.002, z + alto * 0.2), (ancho * 0.9, 0.004, 0.012), "Mansion_Dorado", 0, piezas)
    partes.extend(piezas)


def fila_de_libros(partes, x0, x1, y, z, fondo, azar):
    """Llena una balda de libros variados: alturas, grosores y colores distintos, a veces un hueco
    o un libro tumbado, y un pequeño montón al final."""
    x = x0
    while x < x1 - 0.05:
        if azar.random() < 0.06:
            x += azar.uniform(0.05, 0.12)          # hueco
            continue
        if azar.random() < 0.07 and x < x1 - 0.3:
            # montón de 2-4 libros tumbados
            altura = z
            for _ in range(azar.randint(2, 4)):
                grosor = azar.uniform(0.03, 0.045)
                largo = azar.uniform(0.2, 0.26)
                caja("Tumbado", (x + 0.13, y, altura + grosor / 2), (largo, fondo * 0.95, grosor),
                     azar.choice(TAPAS), 0.003, partes)
                altura += grosor
            x += 0.3
            continue
        ancho = azar.uniform(0.025, 0.06)
        alto = azar.uniform(0.2, 0.31)
        libro(partes, x + ancho / 2, y, z, ancho, alto, fondo * azar.uniform(0.8, 1.0), azar.choice(TAPAS))
        x += ancho + 0.003

# ───────────────────────────── Modelos ─────────────────────────────


def estanteria_biblioteca(semilla):
    """Librería alta de madera oscura (1,6 x 0,42 x 2,7 m) con zócalo, cornisa, 6 baldas y libros."""
    azar = random.Random(semilla)
    p = []
    ancho, fondo, alto = 1.6, 0.42, 2.7
    caja("Zocalo", (0, 0, 0.06), (ancho + 0.04, fondo + 0.02, 0.12), "Mansion_MaderaOscura", 0.01, p)
    caja("Trasera", (0, fondo / 2 - 0.01, alto / 2), (ancho, 0.02, alto), "Mansion_MaderaMedia", 0, p)
    caja("Lateral", (-ancho / 2 + 0.025, 0, alto / 2), (0.05, fondo, alto), "Mansion_MaderaOscura", 0.008, p)
    caja("Lateral", (ancho / 2 - 0.025, 0, alto / 2), (0.05, fondo, alto), "Mansion_MaderaOscura", 0.008, p)
    caja("Cornisa", (0, -0.02, alto + 0.04), (ancho + 0.12, fondo + 0.08, 0.08), "Mansion_MaderaOscura", 0.015, p)
    caja("Moldura", (0, -0.03, alto - 0.03), (ancho + 0.06, fondo + 0.04, 0.04), "Mansion_Dorado", 0.005, p)
    baldas = [0.14, 0.56, 0.98, 1.4, 1.82, 2.24]
    for z in baldas:
        caja("Balda", (0, 0, z), (ancho - 0.1, fondo - 0.02, 0.03), "Mansion_MaderaOscura", 0.004, p)
        caja("Canto", (0, -fondo / 2 + 0.01, z - 0.005), (ancho - 0.1, 0.015, 0.045), "Mansion_MaderaMedia", 0, p)
    for z in baldas[:-1]:
        if azar.random() < 0.12:
            # balda con un objeto decorativo (globo o busto) en lugar de libros a un lado
            esfera("Bola", (0.5, 0, z + 0.13), 0.1, "Mansion_Dorado", p)
            fila_de_libros(p, -ancho / 2 + 0.06, 0.3, -0.03, z + 0.015, 0.2, azar)
        else:
            fila_de_libros(p, -ancho / 2 + 0.06, ancho / 2 - 0.06, -0.03, z + 0.015, 0.2, azar)
    return unir("Mansion_EstanteriaBiblioteca_%d" % semilla, p)


def escritorio_presidencial():
    """Escritorio de madera oscura (2,0 x 0,95 x 0,78 m) con dos bloques de cajones, tiradores dorados,
    tapa de cuero y molduras."""
    p = []
    ancho, fondo, alto = 2.0, 0.95, 0.78
    caja("Tablero", (0, 0, alto - 0.03), (ancho, fondo, 0.06), "Mansion_MaderaOscura", 0.015, p)
    caja("Cuero", (0, 0.03, alto + 0.002), (ancho * 0.62, fondo * 0.55, 0.006), "Mansion_Verde", 0, p)
    for lado in (-1, 1):
        cx = lado * (ancho / 2 - 0.27)
        caja("Bloque", (cx, 0, (alto - 0.06) / 2), (0.5, fondo - 0.06, alto - 0.06), "Mansion_MaderaMedia", 0.01, p)
        caja("Zocalo", (cx, 0, 0.04), (0.54, fondo - 0.02, 0.08), "Mansion_MaderaOscura", 0.01, p)
        for i in range(3):
            z = 0.16 + i * 0.19
            caja("Cajon", (cx, -fondo / 2 + 0.025, z), (0.44, 0.02, 0.16), "Mansion_MaderaOscura", 0.006, p)
            caja("Tirador", (cx, -fondo / 2 + 0.005, z + 0.02), (0.1, 0.02, 0.018), "Mansion_Dorado", 0.004, p)
    # Faldón central con cajón y panel de modestia
    caja("Faldon", (0, -fondo / 2 + 0.04, alto - 0.12), (ancho - 1.08, 0.03, 0.12), "Mansion_MaderaMedia", 0.006, p)
    caja("Tirador", (0, -fondo / 2 + 0.02, alto - 0.12), (0.14, 0.02, 0.018), "Mansion_Dorado", 0.004, p)
    caja("Modestia", (0, fondo / 2 - 0.05, 0.4), (ancho - 1.08, 0.025, 0.5), "Mansion_MaderaMedia", 0.006, p)
    return unir("Mansion_EscritorioPresidencial", p)


def lampara_de_arana(nombre, radio, brazos, pisos):
    """Lámpara de araña dorada con velas y bombillas (las bombillas usan el material emisivo).
    El origen queda en el punto de anclaje del techo (arriba); cuelga hacia abajo."""
    p = []
    largo_cadena = 0.6
    cilindro("Cadena", (0, 0, -largo_cadena / 2), 0.015, largo_cadena, "Mansion_Dorado", 6, p)
    cilindro("Florón", (0, 0, -0.03), 0.12, 0.06, "Mansion_Dorado", 12, p)
    cilindro("Eje", (0, 0, -largo_cadena - 0.35), 0.04, 0.7, "Mansion_Dorado", 8, p)
    esfera("Bola", (0, 0, -largo_cadena - 0.75), 0.07, "Mansion_Dorado", p)
    for piso in range(pisos):
        r = radio * (1 - piso * 0.35)
        z = -largo_cadena - 0.6 + piso * 0.3
        cilindro("Aro", (0, 0, z), r, 0.025, "Mansion_Dorado", 16, p)
        for i in range(brazos):
            a = 2 * math.pi * i / brazos + piso * 0.4
            x, y = math.cos(a) * r, math.sin(a) * r
            cilindro("Vela", (x, y, z + 0.08), 0.018, 0.13, "Mansion_Papel", 6, p)
            esfera("Bombilla", (x, y, z + 0.17), 0.03, "Mansion_Bombilla", p)
            # Cristales colgando
            cilindro("Cristal", (x * 0.9, y * 0.9, z - 0.08), 0.012, 0.1, "Mansion_Cristal", 4, p)
    return unir(nombre, p)


def columna_clasica():
    """Columna de mármol (3,9 m) con basa, fuste de 12 caras y capitel dorado."""
    p = []
    caja("Plinto", (0, 0, 0.08), (0.56, 0.56, 0.16), "Mansion_MarmolOscuro", 0.01, p)
    cilindro("Toro", (0, 0, 0.21), 0.24, 0.1, "Mansion_Marmol", 16, p)
    cilindro("Fuste", (0, 0, 1.95), 0.19, 3.4, "Mansion_Marmol", 12, p)
    cilindro("Collarino", (0, 0, 3.68), 0.22, 0.06, "Mansion_Dorado", 16, p)
    caja("Capitel", (0, 0, 3.8), (0.5, 0.5, 0.18), "Mansion_Marmol", 0.02, p)
    return unir("Mansion_Columna", p)


def chimenea():
    """Chimenea de mármol (1,8 x 0,5 x 1,3 m) con repisa, hogar oscuro y troncos."""
    p = []
    caja("Base", (0, 0, 0.04), (1.9, 0.6, 0.08), "Mansion_MarmolOscuro", 0.01, p)
    caja("Jamba", (-0.7, 0, 0.6), (0.3, 0.45, 1.1), "Mansion_Marmol", 0.015, p)
    caja("Jamba", (0.7, 0, 0.6), (0.3, 0.45, 1.1), "Mansion_Marmol", 0.015, p)
    caja("Dintel", (0, 0, 1.05), (1.7, 0.45, 0.2), "Mansion_Marmol", 0.015, p)
    caja("Repisa", (0, -0.04, 1.2), (1.95, 0.55, 0.07), "Mansion_Marmol", 0.02, p)
    caja("Hogar", (0, 0.1, 0.5), (1.1, 0.3, 0.9), "Mansion_Negro", 0, p)
    for i in range(3):
        t = cilindro("Tronco", (-0.2 + i * 0.2, -0.05, 0.16), 0.055, 0.5, "Mansion_MaderaMedia", 6, p)
        t.rotation_euler = (0, math.pi / 2, 0.3 * (i - 1))
    caja("Brasa", (0, -0.05, 0.11), (0.6, 0.25, 0.03), "Mansion_Bombilla", 0, p)
    return unir("Mansion_Chimenea", p)


def mesa_reuniones():
    """Mesa larga de reuniones (4,0 x 1,3 m) con dos pedestales y un camino de cuero."""
    p = []
    caja("Tablero", (0, 0, 0.75), (4.0, 1.3, 0.06), "Mansion_MaderaOscura", 0.02, p)
    caja("Canto", (0, 0, 0.71), (3.9, 1.2, 0.04), "Mansion_MaderaMedia", 0.01, p)
    caja("Camino", (0, 0, 0.782), (3.2, 0.4, 0.004), "Mansion_Burdeos", 0, p)
    for x in (-1.3, 1.3):
        caja("Pedestal", (x, 0, 0.37), (0.35, 0.7, 0.7), "Mansion_MaderaMedia", 0.02, p)
        caja("Pie", (x, 0, 0.03), (0.6, 0.95, 0.06), "Mansion_MaderaOscura", 0.015, p)
    return unir("Mansion_MesaReuniones", p)


def archivador():
    """Archivador metálico de cuatro cajones (0,5 x 0,62 x 1,32 m)."""
    p = []
    caja("Cuerpo", (0, 0, 0.66), (0.5, 0.62, 1.32), "Mansion_MarmolOscuro", 0.01, p)
    for i in range(4):
        z = 0.18 + i * 0.32
        caja("Cajon", (0, -0.31, z), (0.44, 0.02, 0.28), "Mansion_Negro", 0.005, p)
        caja("Asa", (0, -0.325, z + 0.07), (0.14, 0.02, 0.02), "Mansion_Dorado", 0.003, p)
        caja("Etiqueta", (0, -0.322, z + 0.02), (0.08, 0.005, 0.04), "Mansion_Papel", 0, p)
    return unir("Mansion_Archivador", p)


def botellero():
    """Botellero de bodega (1,8 x 0,4 x 2,0 m) con 6 x 8 botellas tumbadas."""
    p = []
    caja("Lateral", (-0.88, 0, 1.0), (0.05, 0.4, 2.0), "Mansion_MaderaMedia", 0.006, p)
    caja("Lateral", (0.88, 0, 1.0), (0.05, 0.4, 2.0), "Mansion_MaderaMedia", 0.006, p)
    for fila in range(7):
        caja("Balda", (0, 0, 0.05 + fila * 0.31), (1.76, 0.4, 0.03), "Mansion_MaderaMedia", 0.004, p)
    azar = random.Random(7)
    for fila in range(6):
        for i in range(8):
            if azar.random() < 0.1:
                continue
            x = -0.77 + i * 0.22
            z = 0.15 + fila * 0.31
            b = cilindro("Botella", (x, 0, z), 0.04, 0.3, azar.choice(["Mansion_Verde", "Mansion_Burdeos", "Mansion_Negro"]), 8, p)
            b.rotation_euler = (math.pi / 2, 0, 0)
            c = cilindro("Cuello", (x, -0.19, z), 0.014, 0.08, "Mansion_Dorado", 6, p)
            c.rotation_euler = (math.pi / 2, 0, 0)
    return unir("Mansion_Botellero", p)


def construir_todo():
    limpiar_escena()
    bpy.context.scene.cursor.location = (0, 0, 0)
    modelos = []
    for semilla in (1, 2, 3):
        modelos.append(estanteria_biblioteca(semilla))
    modelos.append(escritorio_presidencial())
    modelos.append(lampara_de_arana("Mansion_LamparaAranaGrande", 0.75, 8, 2))
    modelos.append(lampara_de_arana("Mansion_LamparaAranaPequena", 0.4, 6, 1))
    modelos.append(columna_clasica())
    modelos.append(chimenea())
    modelos.append(mesa_reuniones())
    modelos.append(archivador())
    modelos.append(botellero())
    # Se separan en la escena de Blender para verlos todos (la exportación es de uno en uno, con origen en 0)
    rutas = []
    for i, m in enumerate(modelos):
        m.location = (0, 0, 0)
        rutas.append(exportar(m))
        m.location = (i * 2.6, 0, 0)
    blend = os.path.join(RAIZ, "ModelosMansion.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend)
    return rutas


if __name__ == "__main__" or True:
    hechos = construir_todo()
    for r in hechos:
        print("Exportado:", r)
