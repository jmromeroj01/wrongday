# Wrong Day · Personajes femeninos (versión 3)
# Versión 3 (14/12/2026), sobre la versión 2 de Raúl:
#   · Cuello más corto y ancho, con trapecio, y cabeza algo más grande y baja (antes parecía un cuello de jirafa).
#   · Mandíbula menos picuda.
#   · Manos con cinco dedos sobre los huesos de los dedos del esqueleto (antes eran manoplas):
#     ahora se ven los gestos de las animaciones.
#   · Cuello redondo en jersey y sudadera (antes dejaban medio pecho al aire).
#   · La falda empieza en la cintura y ya no sobresale.
#   · 4 vecinas nuevas para que no se repitan tanto los modelos en la ciudad.
#   · Se puede ejecutar sin ventana (blender -b -P o el módulo bpy): rutas por variables de entorno.
#   La altura de cada personaje se ajusta en Unity (AspectoPersonaje.Estatura), no aquí, porque el
#   esqueleto y el Avatar tienen que ser los del modelo base.
#
# --- Versión 2 ---
# La versión 1 deformaba la malla del hombre y seguía pareciendo un hombre con pelo largo.
# Aquí solo se aprovecha el ESQUELETO del modelo base (para que sirvan todas las animaciones Humanoid):
#   1) El cuerpo se construye nuevo con el modificador Skin sobre las articulaciones del esqueleto.
#   2) La cabeza y la cara se modelan nuevas (mandíbula, pómulos, nariz, ojos, cejas, labios, orejas).
#   3) Pelo, ropa (chaqueta con solapa, falda, jersey, sudadera...) y accesorios son piezas modeladas.
#   4) Pesos automáticos del cuerpo con el esqueleto; cabeza, pelo y gafas siguen al hueso Head.
# Ejecutar dentro de Blender (Unity MCP > blender_bridge run_python, o Scripting).
import bpy, bmesh, math, os, random
from mathutils import Vector

RAIZ = os.environ.get("WD_ASSETS", r"C:/Users/Raúl/Documents/GitHub/wrongday/Assets")
BASE = RAIZ + "/AnimationCharacter/Caballero_Final.fbx"
SALIDA = os.environ.get("WD_SALIDA", RAIZ + "/Resources/Personajes/Femeninos")

# ───────────────────────── Personajes ─────────────────────────
# edad: joven / adulta / mayor  ·  complexion: 0 delgada → 1 robusta
# cara: ancho de mandíbula, largo de mentón, tamaño de nariz, tamaño de ojos, pómulos
# ropa: chaqueta (con solapas y camisa debajo), jersey, sudadera, rebeca, vestido
PERSONAJES = {
    # Periodista de unos 30 años: práctica, curiosa. Media melena con flequillo, gafas, americana verde oliva y vaqueros.
    "Lucia_Ferrer": dict(edad="joven", complexion=0.25, piel=(0.84, 0.66, 0.54),
        pelo="media_melena_flequillo", color_pelo=(0.17, 0.10, 0.06), ojos=(0.30, 0.20, 0.10),
        cara=dict(mandibula=0.92, menton=0.95, nariz=0.95, ojos=1.05, pomulos=1.0),
        ropa="chaqueta", superior=(0.38, 0.37, 0.22), interior=(0.92, 0.90, 0.84),
        inferior="pantalon", color_inferior=(0.17, 0.22, 0.34), zapatos=(0.32, 0.21, 0.13),
        gafas=True, pendientes=False, labios=(0.70, 0.42, 0.40)),
    # Inspectora de policía de unos 45: seria, firme. Complexión fuerte, moño, traje oscuro.
    "Inspectora_Navas": dict(edad="adulta", complexion=0.75, piel=(0.72, 0.53, 0.40),
        pelo="mono", color_pelo=(0.08, 0.07, 0.07), ojos=(0.18, 0.12, 0.08),
        cara=dict(mandibula=1.06, menton=1.05, nariz=1.08, ojos=0.92, pomulos=1.08),
        ropa="chaqueta", superior=(0.11, 0.13, 0.19), interior=(0.66, 0.73, 0.82),
        inferior="pantalon", color_inferior=(0.09, 0.09, 0.10), zapatos=(0.05, 0.05, 0.05),
        gafas=False, pendientes=False, labios=(0.60, 0.38, 0.35)),
    # Pareja del protagonista, madre, unos 38: cálida, cansada. Pelo largo recogido a un lado, jersey granate y falda.
    "Pareja_Protagonista": dict(edad="adulta", complexion=0.45, piel=(0.88, 0.70, 0.58),
        pelo="trenza", color_pelo=(0.32, 0.18, 0.09), ojos=(0.22, 0.30, 0.18),
        cara=dict(mandibula=0.96, menton=1.0, nariz=0.92, ojos=1.0, pomulos=0.96),
        ropa="jersey", superior=(0.48, 0.15, 0.18), interior=(0.48, 0.15, 0.18),
        inferior="falda", color_inferior=(0.24, 0.24, 0.29), zapatos=(0.26, 0.16, 0.10),
        gafas=False, pendientes=True, labios=(0.72, 0.38, 0.38)),
    # Veinteañera, deportista: pelo corto (pixie) pelirrojo, sudadera verde, vaqueros, zapatillas blancas.
    "NPC_Mujer_Pelirroja": dict(edad="joven", complexion=0.1, piel=(0.93, 0.78, 0.68),
        pelo="pixie", color_pelo=(0.58, 0.21, 0.07), ojos=(0.25, 0.38, 0.22),
        cara=dict(mandibula=0.88, menton=0.92, nariz=0.86, ojos=1.08, pomulos=0.95),
        ropa="sudadera", superior=(0.20, 0.38, 0.28), interior=(0.20, 0.38, 0.28),
        inferior="pantalon", color_inferior=(0.25, 0.32, 0.48), zapatos=(0.92, 0.92, 0.92),
        gafas=False, pendientes=False, labios=(0.78, 0.48, 0.45)),
    # Universitaria: coleta rubia, cazadora vaquera clara, pantalón negro.
    "NPC_Mujer_Rubia": dict(edad="joven", complexion=0.3, piel=(0.90, 0.73, 0.62),
        pelo="coleta", color_pelo=(0.80, 0.64, 0.38), ojos=(0.25, 0.35, 0.50),
        cara=dict(mandibula=0.90, menton=0.98, nariz=0.9, ojos=1.06, pomulos=1.02),
        ropa="chaqueta", superior=(0.45, 0.58, 0.74), interior=(0.96, 0.96, 0.96),
        inferior="pantalon", color_inferior=(0.10, 0.10, 0.12), zapatos=(0.90, 0.90, 0.90),
        gafas=False, pendientes=True, labios=(0.76, 0.45, 0.45)),
    # Jubilada de unos 70: rebeca beige, falda larga, pelo corto canoso, gafas.
    "NPC_Mujer_Canosa": dict(edad="mayor", complexion=0.8, piel=(0.85, 0.69, 0.58),
        pelo="corto_mayor", color_pelo=(0.80, 0.80, 0.78), ojos=(0.30, 0.25, 0.20),
        cara=dict(mandibula=1.04, menton=0.96, nariz=1.12, ojos=0.88, pomulos=0.92),
        ropa="rebeca", superior=(0.66, 0.58, 0.44), interior=(0.40, 0.25, 0.28),
        inferior="falda_larga", color_inferior=(0.30, 0.28, 0.30), zapatos=(0.20, 0.14, 0.10),
        gafas=True, pendientes=True, labios=(0.62, 0.42, 0.42)),
    # Mujer adulta, pelo rizado afro, jersey mostaza, pantalón oscuro.
    "NPC_Mujer_Rizos": dict(edad="adulta", complexion=0.6, piel=(0.45, 0.30, 0.22),
        pelo="rizado", color_pelo=(0.05, 0.04, 0.04), ojos=(0.12, 0.08, 0.05),
        cara=dict(mandibula=1.0, menton=1.0, nariz=1.06, ojos=1.02, pomulos=1.1),
        ropa="jersey", superior=(0.80, 0.58, 0.18), interior=(0.80, 0.58, 0.18),
        inferior="pantalon", color_inferior=(0.12, 0.12, 0.15), zapatos=(0.10, 0.10, 0.10),
        gafas=False, pendientes=True, labios=(0.42, 0.24, 0.22)),
    # Treintañera elegante: pelo largo ondulado, vestido rojo oscuro con chaqueta gris.
    "NPC_Mujer_Morena": dict(edad="joven", complexion=0.35, piel=(0.64, 0.46, 0.34),
        pelo="largo_ondulado", color_pelo=(0.10, 0.06, 0.04), ojos=(0.15, 0.10, 0.06),
        cara=dict(mandibula=0.94, menton=1.02, nariz=0.98, ojos=1.0, pomulos=1.06),
        ropa="vestido", superior=(0.55, 0.12, 0.16), interior=(0.55, 0.12, 0.16),
        inferior="vestido", color_inferior=(0.55, 0.12, 0.16), zapatos=(0.08, 0.08, 0.08),
        gafas=False, pendientes=True, labios=(0.58, 0.24, 0.26)),
    # ── Nuevas en la versión 3 (vecinas) ──
    # Administrativa de unos 40: coleta baja castaña, americana gris perla, pantalón negro, gafas.
    "NPC_Mujer_Oficina": dict(edad="adulta", complexion=0.45, piel=(0.80, 0.62, 0.50),
        pelo="coleta", color_pelo=(0.24, 0.14, 0.08), ojos=(0.28, 0.20, 0.12),
        cara=dict(mandibula=1.0, menton=1.0, nariz=1.0, ojos=0.98, pomulos=1.0),
        ropa="chaqueta", superior=(0.55, 0.56, 0.58), interior=(0.30, 0.42, 0.55),
        inferior="pantalon", color_inferior=(0.08, 0.08, 0.09), zapatos=(0.10, 0.08, 0.08),
        gafas=True, pendientes=False, labios=(0.66, 0.40, 0.38)),
    # Corredora de veintitantos: pixie castaño oscuro, sudadera morada, mallas negras, zapatillas.
    "NPC_Mujer_Deportista": dict(edad="joven", complexion=0.15, piel=(0.70, 0.50, 0.38),
        pelo="pixie", color_pelo=(0.12, 0.08, 0.06), ojos=(0.16, 0.10, 0.06),
        cara=dict(mandibula=0.94, menton=0.96, nariz=0.94, ojos=1.04, pomulos=1.05),
        ropa="sudadera", superior=(0.40, 0.24, 0.50), interior=(0.40, 0.24, 0.50),
        inferior="pantalon", color_inferior=(0.07, 0.07, 0.08), zapatos=(0.95, 0.95, 0.95),
        gafas=False, pendientes=False, labios=(0.62, 0.38, 0.36)),
    # Abuela de barrio: moño gris, rebeca verde botella, falda larga marrón.
    "NPC_Mujer_Abuela": dict(edad="mayor", complexion=0.55, piel=(0.88, 0.72, 0.62),
        pelo="mono", color_pelo=(0.62, 0.61, 0.60), ojos=(0.25, 0.30, 0.32),
        cara=dict(mandibula=1.02, menton=0.98, nariz=1.08, ojos=0.9, pomulos=0.94),
        ropa="rebeca", superior=(0.16, 0.30, 0.22), interior=(0.85, 0.82, 0.74),
        inferior="falda_larga", color_inferior=(0.32, 0.22, 0.15), zapatos=(0.12, 0.10, 0.08),
        gafas=False, pendientes=True, labios=(0.64, 0.44, 0.44)),
    # Estudiante: melena larga castaño claro, jersey azul cielo, falda vaquera.
    "NPC_Mujer_Estudiante": dict(edad="joven", complexion=0.2, piel=(0.91, 0.75, 0.64),
        pelo="largo_ondulado", color_pelo=(0.45, 0.30, 0.16), ojos=(0.26, 0.34, 0.20),
        cara=dict(mandibula=0.9, menton=0.96, nariz=0.9, ojos=1.06, pomulos=1.0),
        ropa="jersey", superior=(0.52, 0.68, 0.84), interior=(0.52, 0.68, 0.84),
        inferior="falda", color_inferior=(0.20, 0.30, 0.48), zapatos=(0.30, 0.20, 0.14),
        gafas=False, pendientes=False, labios=(0.76, 0.46, 0.46)),
}

# Cabeza nueva (algo más pequeña que la del modelo masculino)
# V3: algo más grande y 7 mm más baja (con el mentón más abajo el cuello visible es más corto)
CABEZA = Vector((0.0, 0.004, 1.678))
RADIO = Vector((0.100, 0.114, 0.130))

# ───────────────────────── Utilidades ─────────────────────────
def contexto():
    if not bpy.context.window_manager.windows: return {}   # sin ventana (blender -b o módulo bpy)
    win = bpy.context.window_manager.windows[0]
    ov = dict(window=win, screen=win.screen)
    for a in win.screen.areas:
        if a.type == 'VIEW_3D':
            ov.update(area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0])
    return ov

def cargar_esqueleto():
    """Importa el modelo base y se queda SOLO con su esqueleto."""
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
    vacio = bpy.data.objects.new("tmp", None)
    bpy.context.scene.collection.objects.link(vacio)
    bpy.context.view_layer.objects.active = vacio
    with bpy.context.temp_override(**contexto()):
        bpy.ops.import_scene.fbx(filepath=BASE)
    bpy.data.objects.remove(vacio)
    bpy.data.objects.remove(bpy.data.objects['Caballero'])     # la malla masculina no se usa
    return bpy.data.objects['Armature']

def suave(x, a, b):
    if b == a: return 1.0 if x >= a else 0.0
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)

def campana(x, centro, ancho):
    return math.exp(-((x - centro) / ancho) ** 2)

MATERIALES = {}
def material(nombre, color, rugosidad=0.7):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    p = m.node_tree.nodes.get("Principled BSDF")
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rugosidad
    m.diffuse_color = (*color, 1)
    return m

def nuevo_objeto(bm, nombre):
    me = bpy.data.meshes.new(nombre); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nombre, me); bpy.context.scene.collection.objects.link(ob)
    return ob

def aplicar_modificador(ob, mod):
    bpy.context.view_layer.objects.active = ob
    with bpy.context.temp_override(**contexto(), object=ob, active_object=ob):
        bpy.ops.object.modifier_apply(modifier=mod.name)

def poner_material(ob, mat):
    ob.data.materials.clear()
    ob.data.materials.append(mat)

def elipsoide(bm, centro, radios, seg=10, anillos=7):
    r = bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=anillos, radius=1.0)
    for v in r['verts']:
        v.co = Vector((v.co.x * radios[0], v.co.y * radios[1], v.co.z * radios[2])) + Vector(centro)
    return r['verts']

def caja(bm, a, b, grosor=0.005, alto=None):
    """Barra de 'a' a 'b' (gafas, cejas, cordones)."""
    if alto is None: alto = grosor
    r = bmesh.ops.create_cube(bm, size=1.0)
    a = Vector(a); b = Vector(b); c = (a + b) / 2; d = b - a
    rot = d.to_track_quat('X', 'Z').to_matrix()
    for v in r['verts']:
        v.co = c + rot @ Vector((v.co.x * d.length, v.co.y * grosor, v.co.z * alto))

# ───────────────────────── 1) Cuerpo con Skin ─────────────────────────
def crear_cuerpo(d, arm=None):
    """Un 'esqueleto de alambre' por las articulaciones; el modificador Skin le da volumen
    con un radio por punto (ancho, fondo). Así las proporciones son femeninas de verdad."""
    c = d["complexion"]
    mayor = d["edad"] == "mayor"
    puntos = []   # (posición, (radio ancho, radio fondo))
    aristas = []

    def p(pos, rx, ry):
        puntos.append((Vector(pos), (rx, ry)))
        return len(puntos) - 1

    # Tronco: caderas anchas, cintura estrecha, pecho moderado, hombros estrechos
    cadera = p((0, -0.012, 0.915), 0.180 + 0.040 * c, 0.118 + 0.028 * c)
    pelvis = p((0, -0.010, 1.000), 0.170 + 0.040 * c, 0.110 + 0.028 * c)
    cintura = p((0, -0.004, 1.120), 0.128 + 0.070 * c + (0.02 if mayor else 0), 0.082 + 0.035 * c + (0.015 if mayor else 0))
    pecho = p((0, 0.002, 1.270), 0.145 + 0.045 * c, 0.102 + 0.034 * c)
    hombros = p((0, -0.010, 1.445), 0.140 + 0.020 * c, 0.084 + 0.012 * c)
    # V3: trapecio entre hombros y cuello, y cuello más grueso (antes era largo y fino)
    trapecio = p((0, -0.014, 1.488), 0.095 + 0.012 * c, 0.068 + 0.008 * c)
    cuello0 = p((0, -0.012, 1.528), 0.066 + 0.006 * c, 0.060 + 0.006 * c)
    cuello1 = p((0, -0.004, 1.590), 0.054 + 0.004 * c, 0.056 + 0.004 * c)
    cuello2 = p((0, -0.004, 1.660), 0.034, 0.036)      # dentro de la cabeza
    for a, b in ((cadera, pelvis), (pelvis, cintura), (cintura, pecho), (pecho, hombros), (hombros, trapecio), (trapecio, cuello0), (cuello0, cuello1), (cuello1, cuello2)):
        aristas.append((a, b))

    for s in (-1, 1):
        # Piernas (de la cadera al pie)
        ingle = p((s * 0.090, 0.000, 0.880), 0.108 + 0.038 * c, 0.112 + 0.034 * c)
        muslo = p((s * 0.089, 0.004, 0.700), 0.088 + 0.034 * c, 0.092 + 0.030 * c)
        rodilla = p((s * 0.089, 0.006, 0.532), 0.056 + 0.010 * c, 0.060 + 0.010 * c)
        gemelo = p((s * 0.089, -0.016, 0.380), 0.060 + 0.018 * c, 0.068 + 0.016 * c)
        tobillo = p((s * 0.089, -0.030, 0.105), 0.036, 0.038)
        talon = p((s * 0.089, -0.025, 0.040), 0.034, 0.040)
        punta = p((s * 0.089, 0.175, 0.030), 0.036, 0.022)
        aristas += [(cadera, ingle), (ingle, muslo), (muslo, rodilla), (rodilla, gemelo), (gemelo, tobillo), (tobillo, talon), (talon, punta)]
        # Brazos (los hombros parten del tronco, un poco por dentro)
        hombro = p((s * 0.175, -0.050, 1.438), 0.052 + 0.008 * c, 0.054 + 0.008 * c)
        biceps = p((s * 0.300, -0.066, 1.441), 0.048 + 0.016 * c, 0.050 + 0.016 * c)
        codo = p((s * 0.466, -0.070, 1.441), 0.036 + 0.010 * c, 0.037 + 0.010 * c)
        antebrazo = p((s * 0.580, -0.068, 1.441), 0.036 + 0.010 * c, 0.033 + 0.009 * c)
        muneca = p((s * 0.735, -0.065, 1.441), 0.024, 0.020)
        palma = p((s * 0.800, -0.067, 1.439), 0.040, 0.013)
        aristas += [(hombros, hombro), (hombro, biceps), (biceps, codo), (codo, antebrazo), (antebrazo, muneca), (muneca, palma)]
        lado = "l" if s < 0 else "r"
        if arm is not None and ("index_01_" + lado) in arm.data.bones:
            # la palma llega hasta los nudillos y de ahí salen los dedos (si no, parecía un tenedor)
            nudillos = p((s * 0.848, -0.069, 1.440), 0.043, 0.012)
            aristas.append((palma, nudillos))
            # V3: cinco dedos siguiendo los huesos de los dedos del esqueleto (antes, una manopla)
            def hueso(n):
                return arm.matrix_world @ arm.data.bones[n + "_" + lado].head_local
            for dedo, r0 in (("index", 0.0090), ("middle", 0.0094), ("ring", 0.0088), ("pinky", 0.0078)):
                previo = nudillos
                for k, parte in enumerate(("01", "02", "03", "04_leaf")):
                    r = r0 * (1 - 0.13 * k)
                    i = p(tuple(hueso(dedo + "_" + parte)), r, r * 0.88)
                    aristas.append((previo, i)); previo = i
            previo = palma
            for k, parte in enumerate(("01", "02", "03", "04_leaf")):
                r = 0.0135 * (1 - 0.14 * k)
                i = p(tuple(hueso("thumb_" + parte)), r, r * 0.9)
                aristas.append((previo, i)); previo = i
        else:
            dedos = p((s * 0.880, -0.065, 1.435), 0.034, 0.011)
            pulgar = p((s * 0.790, -0.020, 1.415), 0.011, 0.011)
            aristas += [(palma, dedos), (palma, pulgar)]

    me = bpy.data.meshes.new("Cuerpo")
    me.from_pydata([q[0] for q in puntos], aristas, [])
    ob = bpy.data.objects.new("Cuerpo", me)
    bpy.context.scene.collection.objects.link(ob)
    skin = ob.modifiers.new("skin", 'SKIN')
    skin.use_smooth_shade = False
    skin.branch_smoothing = 0.6
    for i, q in enumerate(puntos):
        me.skin_vertices[0].data[i].radius = q[1]
    me.skin_vertices[0].data[cuello2].use_root = True
    sub = ob.modifiers.new("sub", 'SUBSURF')
    sub.levels = 1; sub.render_levels = 1
    aplicar_modificador(ob, skin)
    aplicar_modificador(ob, sub)
    modelar_cuerpo(ob, d)
    return ob

def modelar_cuerpo(ob, d):
    """Retoques de silueta sobre la malla ya generada: pecho, glúteos, hombros caídos."""
    c = d["complexion"]
    mayor = d["edad"] == "mayor"
    for v in ob.data.vertices:
        x, y, z = v.co
        ax = abs(x)
        if ax < 0.16:
            # Pecho: volumen suave delante, a ambos lados del centro
            if y > 0.02:
                busto = campana(z, 1.285, 0.06) * campana(ax, 0.065, 0.05)
                v.co.y += busto * (0.030 + 0.012 * c) * (0.6 if mayor else 1.0)
                if mayor: v.co.z -= busto * 0.02
            # Glúteos
            if y < -0.03:
                v.co.y -= campana(z, 0.92, 0.07) * campana(ax, 0.07, 0.06) * (0.022 + 0.01 * c)
        # Hombros un poco más caídos y redondos (la versión 1 los tenía de traje masculino)
        if 0.10 < ax < 0.24 and z > 1.40:
            v.co.z -= (ax - 0.10) * 0.18
        # Espalda algo encorvada en la mujer mayor
        if mayor and z > 1.25 and ax < 0.2:
            v.co.y -= (z - 1.25) * 0.10

# ───────────────────────── 2) Cabeza y cara ─────────────────────────
def crear_cabeza(d):
    f = d["cara"]
    mayor = d["edad"] == "mayor"
    bm = bmesh.new()
    r = bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=14, radius=1.0)
    for v in r['verts']:
        x, y, z = v.co            # esfera unidad, delante = +Y
        # Cráneo: más largo hacia atrás, frente redondeada
        if y < 0: y *= 1.08
        # Mandíbula y mentón: se estrechan hacia abajo (cara ovalada, no cuadrada)
        abajo = suave(-z, 0.05, 0.95)
        x *= 1.0 - 0.30 * abajo * (2.0 - f["mandibula"])     # V3: antes 0.42 (barbilla muy picuda)
        if z < -0.3: y = y * (1 - 0.25 * abajo) + 0.18 * abajo * max(0, y + 0.2)
        if z < -0.6: z = -0.6 + (z + 0.6) * f["menton"]
        # Pómulos: un poco de volumen a los lados, a la altura de los ojos
        if y > 0.2 and -0.35 < z < 0.1:
            x *= 1.0 + 0.06 * (f["pomulos"] - 0.9) * 4 * campana(z, -0.15, 0.2)
        # Mejillas ligeramente caídas en la mujer mayor
        if mayor and y > 0.3 and -0.6 < z < -0.2:
            x *= 1.04; z -= 0.03
        # Cara plana delante (para que nariz, ojos y boca se lean bien)
        if y > 0.75: y = 0.75 + (y - 0.75) * 0.5
        v.co = CABEZA + Vector((x * RADIO.x, y * RADIO.y, z * RADIO.z))
    for f2 in bm.faces: f2.material_index = 0
    cabeza = nuevo_objeto(bm, "Cabeza")
    poner_material(cabeza, material("F_Piel_" + d["_nombre"], d["piel"]))

    # Rasgos (piezas pequeñas con su propio material)
    piezas = [cabeza]
    frente_y = CABEZA.y + RADIO.y * 0.86
    ojos_z = CABEZA.z + 0.002
    # Nariz: pirámide suave
    bm = bmesh.new()
    n = f["nariz"]
    base = CABEZA.z - 0.030
    v1 = bm.verts.new((0, frente_y + 0.012 * n, base + 0.004))
    v2 = bm.verts.new((-0.014 * n, frente_y - 0.003, base - 0.001))
    v3 = bm.verts.new((0.014 * n, frente_y - 0.003, base - 0.001))
    v4 = bm.verts.new((0, frente_y - 0.004, base + 0.038 * n))
    v5 = bm.verts.new((0, frente_y + 0.002, base - 0.006))
    for cara in ((v1, v2, v4), (v1, v4, v3), (v1, v3, v5), (v1, v5, v2)):
        bm.faces.new(cara)
    nariz = nuevo_objeto(bm, "Nariz"); poner_material(nariz, cabeza.data.materials[0]); piezas.append(nariz)
    # Ojos: blanco + iris + pupila; párpado superior de color piel algo más oscuro
    bm = bmesh.new()
    for s in (-1, 1):
        elipsoide(bm, (s * 0.032, frente_y - 0.006, ojos_z), (0.015 * f["ojos"], 0.006, 0.0085 * f["ojos"]), 10, 6)
    blanco = nuevo_objeto(bm, "Ojos"); poner_material(blanco, material("F_OjoBlanco_" + d["_nombre"], (0.93, 0.92, 0.89), 0.3)); piezas.append(blanco)
    bm = bmesh.new()
    for s in (-1, 1):
        elipsoide(bm, (s * 0.032, frente_y - 0.0015, ojos_z), (0.0072 * f["ojos"], 0.003, 0.0072 * f["ojos"]), 8, 5)
    iris = nuevo_objeto(bm, "Iris"); poner_material(iris, material("F_Iris_" + d["_nombre"], d["ojos"], 0.2)); piezas.append(iris)
    # Pestañas / párpado (raya oscura encima del ojo) y cejas finas arqueadas
    bm = bmesh.new()
    oscuro = tuple(x * 0.6 for x in d["color_pelo"])
    if mayor: oscuro = (0.45, 0.42, 0.40)
    for s in (-1, 1):
        caja(bm, (s * 0.017, frente_y - 0.001, ojos_z + 0.008), (s * 0.048, frente_y - 0.008, ojos_z + 0.007), 0.003, 0.0022)
        caja(bm, (s * 0.014, frente_y - 0.002, ojos_z + 0.022), (s * 0.034, frente_y - 0.004, ojos_z + 0.027), 0.004, 0.0035)
        caja(bm, (s * 0.034, frente_y - 0.004, ojos_z + 0.027), (s * 0.054, frente_y - 0.014, ojos_z + 0.020), 0.004, 0.003)
    cejas = nuevo_objeto(bm, "Cejas"); poner_material(cejas, material("F_Cejas_" + d["_nombre"], oscuro)); piezas.append(cejas)
    # Labios: dos medias lunas
    bm = bmesh.new()
    boca_z = CABEZA.z - 0.056
    elipsoide(bm, (0, frente_y - 0.010, boca_z + 0.004), (0.021, 0.006, 0.0045), 10, 5)
    elipsoide(bm, (0, frente_y - 0.011, boca_z - 0.004), (0.019, 0.006, 0.0055), 10, 5)
    labios = nuevo_objeto(bm, "Labios"); poner_material(labios, material("F_Labios_" + d["_nombre"], d["labios"], 0.4)); piezas.append(labios)
    # Orejas
    bm = bmesh.new()
    for s in (-1, 1):
        elipsoide(bm, (s * (RADIO.x * 0.98), CABEZA.y - 0.008, CABEZA.z - 0.010), (0.010, 0.016, 0.026), 8, 6)
    orejas = nuevo_objeto(bm, "Orejas"); poner_material(orejas, cabeza.data.materials[0]); piezas.append(orejas)
    return piezas

# ───────────────────────── 3) Pelo ─────────────────────────
def casquete(bm, grande=1.0, frente=1.0):
    """Pelo pegado al cráneo, dejando la cara libre."""
    r = bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=1.0)
    fuera = []
    for v in r['verts']:
        d = v.co.copy()
        v.co = CABEZA + Vector((d.x * RADIO.x * 1.07 * grande, d.y * RADIO.y * 1.06 * grande - 0.004, d.z * RADIO.z * 1.05 * grande + 0.008))
        if v.co.z < CABEZA.z - 0.075: fuera.append(v)
        elif d.y > 0.3 and v.co.z < CABEZA.z + 0.040 * frente: fuera.append(v)
    bmesh.ops.delete(bm, geom=fuera, context='VERTS')

def melena(bm, z_abajo, abierto=62, ancho=1.0, onda=0.0, puntas=0.0):
    """Pelo que cae por los lados y por detrás; 'abierto' = ángulo libre delante para la cara."""
    filas = 7; columnas = 16
    anillos = []
    a0 = math.radians(abierto); a1 = math.radians(360 - abierto)
    z0 = CABEZA.z + 0.03
    for i in range(filas + 1):
        t = i / filas; z = z0 + (z_abajo - z0) * t
        rx = (RADIO.x * 1.10 + 0.018 * t) * ancho; ry = (RADIO.y * 1.08 + 0.010 * t) * ancho
        fila = []
        for j in range(columnas + 1):
            a = a0 + (a1 - a0) * j / columnas
            r = 1 + onda * math.sin(j * 1.7 + i * 2.1)
            zz = z - puntas * t * (0.5 + 0.5 * math.sin(j * 2.3)) * 0.02     # puntas desiguales
            fila.append(bm.verts.new((math.sin(a) * rx * r, CABEZA.y + math.cos(a) * ry * r - 0.010, zz)))
        anillos.append(fila)
    caras = []
    for i in range(filas):
        for j in range(columnas):
            caras.append(bm.faces.new((anillos[i][j], anillos[i][j + 1], anillos[i + 1][j + 1], anillos[i + 1][j])))
    bmesh.ops.solidify(bm, geom=caras, thickness=0.013)

def mechon(bm, puntos, radio):
    """Mechón: cadena de elipsoides que adelgaza (coleta, trenza, flequillo)."""
    for k, pt in enumerate(puntos):
        r = radio * (1 - 0.45 * k / max(1, len(puntos) - 1))
        elipsoide(bm, pt, (r, r * 0.9, r * 1.25), 8, 6)

def flequillo(bm, lado=0.0):
    """Flequillo: mechones anchos que caen sobre la frente, peinados hacia un lado."""
    for k in range(5):
        x = -0.055 + k * 0.027 + lado
        top = (x * 0.8, CABEZA.y + RADIO.y * 0.62, CABEZA.z + 0.068)
        bajo = (x * 1.08 + 0.012, CABEZA.y + RADIO.y * 0.99, CABEZA.z + 0.032 + 0.007 * math.sin(k * 2.1))
        caja(bm, top, bajo, 0.010, 0.032)

def crear_pelo(estilo, mat):
    bm = bmesh.new()
    rnd = random.Random(7)
    if estilo == "media_melena_flequillo":
        casquete(bm, 1.02, frente=0.9)
        melena(bm, CABEZA.z - 0.135, abierto=60, puntas=1.0)
        flequillo(bm, lado=0.008)
    elif estilo == "mono":
        casquete(bm, 1.06, frente=1.0)
        elipsoide(bm, (0, CABEZA.y - RADIO.y * 0.95, CABEZA.z + 0.095), (0.055, 0.048, 0.050), 12, 8)   # moño alto
        elipsoide(bm, (0, CABEZA.y - RADIO.y * 0.95, CABEZA.z + 0.095), (0.062, 0.020, 0.020), 10, 6)   # vuelta del moño
        for s in (-1, 1):   # sienes con volumen, peinado hacia atrás
            elipsoide(bm, (s * RADIO.x * 0.92, CABEZA.y + 0.01, CABEZA.z + 0.03), (0.022, 0.060, 0.045), 8, 6)
        # raya al lado y recogido tirante: mechones hacia atrás
        for k in range(5):
            x = -0.05 + k * 0.025
            caja(bm, (x, CABEZA.y + RADIO.y * 0.75, CABEZA.z + 0.07), (x * 0.5, CABEZA.y - RADIO.y * 0.9, CABEZA.z + 0.06), 0.006, 0.012)
    elif estilo == "trenza":
        casquete(bm, 1.03, frente=0.8)
        melena(bm, CABEZA.z - 0.060, abierto=72)
        # trenza que cae por delante del hombro derecho del personaje
        puntos = []
        for k in range(9):
            t = k / 8
            puntos.append((0.085 + 0.02 * t + 0.008 * math.sin(k * 2.6), CABEZA.y + 0.02 + 0.03 * t, CABEZA.z - 0.08 - t * 0.32))
        mechon(bm, puntos, 0.024)
    elif estilo == "pixie":
        casquete(bm, 1.04, frente=0.6)
        # mechones cortos y desordenados encima
        for k in range(26):
            a = rnd.uniform(0, 2 * math.pi); h = rnd.uniform(0.35, 1.0)
            if math.cos(a) > 0.6 and h < 0.6: continue
            c = CABEZA + Vector((math.sin(a) * RADIO.x * 0.95 * (1.05 - h * 0.4), math.cos(a) * RADIO.y * 0.95 * (1.05 - h * 0.4) - 0.01, RADIO.z * (0.55 + h * 0.5)))
            elipsoide(bm, c, (0.022, 0.026, 0.014), 6, 4)
        for k in range(3):
            caja(bm, (-0.03 + k * 0.03, CABEZA.y + RADIO.y * 0.62, CABEZA.z + 0.070), (-0.01 + k * 0.034, CABEZA.y + RADIO.y * 0.97, CABEZA.z + 0.040), 0.010, 0.030)
    elif estilo == "coleta":
        casquete(bm, 1.06, frente=0.9)
        for s in (-1, 1):
            caja(bm, (s * 0.045, CABEZA.y + RADIO.y * 0.70, CABEZA.z + 0.060), (s * RADIO.x * 0.98, CABEZA.y + RADIO.y * 0.45, CABEZA.z - 0.035), 0.010, 0.022)
        puntos = []
        for k in range(8):
            t = k / 7
            puntos.append((0.004 * math.sin(k), CABEZA.y - RADIO.y * 1.12 - 0.04 * t, CABEZA.z + 0.035 - t * 0.22))
        mechon(bm, puntos, 0.032)
        caja(bm, (-0.02, CABEZA.y - RADIO.y * 1.08, CABEZA.z + 0.040), (0.02, CABEZA.y - RADIO.y * 1.08, CABEZA.z + 0.040), 0.02, 0.012)
    elif estilo == "corto_mayor":
        casquete(bm, 1.10, frente=0.9)
        # rizado corto y con volumen arriba (peinado de peluquería)
        for k in range(40):
            a = rnd.uniform(0, 2 * math.pi); h = rnd.uniform(0.15, 1.0)
            if math.cos(a) > 0.5 and h < 0.55: continue
            rr = 1.08 - h * 0.35
            c = CABEZA + Vector((math.sin(a) * RADIO.x * rr, math.cos(a) * RADIO.y * rr - 0.01, RADIO.z * (0.35 + h * 0.62)))
            elipsoide(bm, c, (0.024, 0.024, 0.020), 6, 4)
    elif estilo == "rizado":
        casquete(bm, 1.12, frente=0.7)
        for k in range(150):
            a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(-0.75, 1.15)
            if math.cos(a) > 0.40 and z < 0.55: continue       # la cara libre
            rr = 1.30 + 0.12 * (1 - abs(z - 0.3))
            c = CABEZA + Vector((math.sin(a) * RADIO.x * rr, math.cos(a) * RADIO.y * rr * 0.95 - 0.015, RADIO.z * z))
            elipsoide(bm, c, (0.026, 0.026, 0.026), 6, 4)
    elif estilo == "largo_ondulado":
        casquete(bm, 1.04, frente=0.7)
        melena(bm, CABEZA.z - 0.30, abierto=66, ancho=1.05, onda=0.06, puntas=1.5)
        # raya al lado: un mechón grueso que cruza la frente
    return nuevo_objeto(bm, "Pelo"), mat

# ───────────────────────── 4) Ropa ─────────────────────────
def colorear_cuerpo(cuerpo, d, mats):
    """Cada cara del cuerpo recibe piel, prenda de arriba, prenda de abajo o zapatos según dónde está."""
    me = cuerpo.data
    for m in ("piel", "superior", "inferior", "zapatos", "interior"):
        me.materials.append(mats[m])
    idx = {"piel": 0, "superior": 1, "inferior": 2, "zapatos": 3, "interior": 4}
    manga = 0.74                      # manga larga hasta la muñeca
    if d["ropa"] == "vestido": manga = 0.30
    if d["ropa"] == "sudadera": manga = 0.75
    # V3: jersey y sudadera con cuello redondo; chaqueta y rebeca un poco más altas que antes (1.465)
    cuello = {"jersey": 1.512, "sudadera": 1.512, "chaqueta": 1.49, "rebeca": 1.49}.get(d["ropa"], 1.475)
    for f in me.polygons:
        c = f.center
        ax = abs(c.x)
        nombre = "piel"
        if c.z < 0.115: nombre = "zapatos"
        elif ax > 0.15 and c.z > 1.33:                         # brazos
            if ax < manga: nombre = "superior"
        elif c.z > cuello: nombre = "piel"                     # cuello
        elif c.z > 0.95: nombre = "superior"                   # tronco
        else:
            if d["inferior"] in ("pantalon",): nombre = "inferior"
            elif d["inferior"] == "vestido": nombre = "piel" if c.z < 0.62 else "superior"
            else: nombre = "inferior" if c.z < 0.62 else "piel"   # con falda: medias
        # cuello en pico de la chaqueta/rebeca: deja ver la camisa
        if d["ropa"] in ("chaqueta", "rebeca") and nombre == "superior" and ax < 0.15 and c.y > 0.04:
            if ax < 0.018 + (c.z - 1.15) * 0.17 and c.z > 1.15: nombre = "interior"
        f.material_index = idx[nombre]
    # con falda, las piernas llevan medias del color de la falda pero más oscuras
    if d["inferior"] in ("falda", "falda_larga"):
        me.materials[2] = mats["medias"]

def capa_prenda(cuerpo, d, mat, z_min, z_max, brazos, separacion, abierta=False, nombre="Prenda"):
    """Copia las caras del cuerpo en una zona y las separa un poco: chaqueta, sudadera, rebeca.
    Así la prenda tiene volumen propio y bajo ella se ve otra (solapas, puños)."""
    bm = bmesh.new(); bm.from_mesh(cuerpo.data)
    quitar = []
    for f in bm.faces:
        c = f.calc_center_median()
        ax = abs(c.x)
        dentro = z_min - 0.05 < c.z < z_max and ax < 0.15     # V3: un poco más abajo y luego se corta recto
        if brazos > 0 and ax >= 0.15 and c.z > 1.33 and ax < brazos: dentro = True
        if abierta and ax < 0.15 and c.y > 0.04 and c.z > 1.12 and ax < 0.026 + (c.z - 1.12) * 0.20: dentro = False
        if not dentro: quitar.append(f)
    bmesh.ops.delete(bm, geom=quitar, context='FACES')
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * separacion
    # V3: bajo recto (antes quedaba en escalera porque se elegían caras enteras)
    bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), dist=0.0005,
                           plane_co=(0, 0, z_min), plane_no=(0, 0, 1), clear_inner=True)
    for f in bm.faces: f.material_index = 0
    ob = nuevo_objeto(bm, nombre)
    poner_material(ob, mat)
    return ob

def medir_cuerpo(cuerpo, z, margen=0.025):
    """Medidas reales del cuerpo (ya con Skin y subdivisión) a una altura: semiancho, semifondo y centro."""
    pts = [v.co for v in cuerpo.data.vertices if abs(v.co.z - z) < margen and abs(v.co.x) < 0.24]
    if not pts: return None
    xs = [abs(q.x) for q in pts]; ys = [q.y for q in pts]
    return max(xs), (max(ys) - min(ys)) / 2, (max(ys) + min(ys)) / 2

def crear_falda(mat, larga=False, c=0.5, cuerpo=None):
    bm = bmesh.new()
    seg = 18; filas = 5
    alto = 0.50 if not larga else 0.72
    anillos = []
    # V3: empieza en la cintura, ajustada, y se abre desde la cadera (antes el borde de arriba sobresalía)
    filas = 8
    # mismos radios que el cuerpo (crear_cuerpo) en cintura, pelvis y cadera, más holgura
    tramos = ((1.10, 0.137 + 0.066 * c, 0.088 + 0.034 * c), (1.00, 0.170 + 0.040 * c, 0.110 + 0.028 * c),
              (0.915, 0.180 + 0.040 * c, 0.118 + 0.028 * c))
    def perfil(z):
        if z <= tramos[-1][0]:
            t = (tramos[-1][0] - z) / max(0.01, tramos[-1][0] - (1.02 - alto))
            return tramos[-1][1] + 0.012 + 0.06 * t, tramos[-1][2] + 0.026 + 0.045 * t
        for (z0, x0, y0), (z1, x1, y1) in zip(tramos, tramos[1:]):
            if z1 <= z <= z0:
                t = (z0 - z) / (z0 - z1)
                return x0 + (x1 - x0) * t + 0.012, y0 + (y1 - y0) * t + 0.012 + 0.014 * t   # detrás, los glúteos
        return tramos[0][1] + 0.012, tramos[0][2] + 0.012
    # V3: si tenemos el cuerpo, se mide de verdad (la subdivisión lo deja más delgado que los radios del Skin)
    cadera_real = medir_cuerpo(cuerpo, 0.92) if cuerpo is not None else None
    for i in range(filas + 1):
        t = i / filas
        z = 1.10 - (1.10 - (1.02 - alto)) * t
        rx, ry = perfil(z)
        cy = -0.012
        if cadera_real is not None:
            m = medir_cuerpo(cuerpo, max(z, 0.92))
            if m is not None:
                abre = max(0.0, (0.92 - z) / max(0.01, 0.92 - (1.02 - alto)))
                rx = m[0] + 0.014 + 0.06 * abre
                ry = m[1] + 0.016 + 0.045 * abre
                cy = m[2]
        fila = []
        for k in range(seg):
            a = 2 * math.pi * k / seg
            pliegue = 1 + 0.03 * max(0.0, (0.95 - z) / 0.5) * math.sin(a * 6)   # pliegues (solo abajo)
            fila.append(bm.verts.new((math.cos(a) * rx * pliegue, math.sin(a) * ry * pliegue + cy, z)))
        anillos.append(fila)
    for i in range(filas):
        for k in range(seg):
            bm.faces.new((anillos[i][k], anillos[i][(k + 1) % seg], anillos[i + 1][(k + 1) % seg], anillos[i + 1][k]))
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.008)
    ob = nuevo_objeto(bm, "Falda"); poner_material(ob, mat)
    return ob

def detalles_ropa(d, mats):
    """Botones, cordones de la sudadera, cinturón, capucha..."""
    piezas = []
    bm = bmesh.new()
    if d["ropa"] == "chaqueta":
        for k in range(2):
            elipsoide(bm, (0.0, 0.118 + 0.01 * d["complexion"], 1.08 + k * 0.07), (0.007, 0.004, 0.007), 6, 4)
    if d["ropa"] == "rebeca":
        for k in range(5):
            elipsoide(bm, (0.0, 0.108 + 0.012 * d["complexion"], 0.99 + k * 0.055), (0.006, 0.004, 0.006), 6, 4)
    if d["ropa"] == "sudadera":
        for s in (-1, 1):
            caja(bm, (s * 0.025, 0.105, 1.42), (s * 0.028, 0.115, 1.30), 0.004, 0.004)
    if d["inferior"] == "pantalon" and d["ropa"] in ("jersey", "sudadera"):
        pass
    if len(bm.verts):
        ob = nuevo_objeto(bm, "Botones"); poner_material(ob, mats["botones"]); piezas.append(ob)
    else:
        bm.free()
    if d["ropa"] == "sudadera":
        # capucha caída en la espalda
        bm = bmesh.new()
        elipsoide(bm, (0, -0.105, 1.455), (0.105, 0.045, 0.055), 12, 6)
        ob = nuevo_objeto(bm, "Capucha"); poner_material(ob, mats["superior"]); piezas.append(ob)
    if d["ropa"] == "vestido":
        bm = bmesh.new()   # cinturón fino
        r = bmesh.ops.create_cone(bm, cap_ends=False, segments=18, radius1=1, radius2=1, depth=0.025)
        for v in r['verts']:
            v.co = Vector((v.co.x * (0.125 + 0.045 * d["complexion"]), v.co.y * (0.090 + 0.035 * d["complexion"]) - 0.004, v.co.z + 1.12))
        ob = nuevo_objeto(bm, "Cinturon"); poner_material(ob, mats["botones"]); piezas.append(ob)
    return piezas

def crear_gafas(mat):
    bm = bmesh.new()
    fy = CABEZA.y + RADIO.y * 0.86 + 0.012
    oz = CABEZA.z + 0.002
    for s in (-1, 1):
        cx = s * 0.033; n = 10
        pts = [Vector((cx + math.cos(2 * math.pi * k / n) * 0.021, fy, oz + math.sin(2 * math.pi * k / n) * 0.015)) for k in range(n)]
        for k in range(n): caja(bm, pts[k], pts[(k + 1) % n], 0.0035)
        caja(bm, (s * 0.054, fy, oz + 0.004), (s * RADIO.x * 1.02, CABEZA.y - 0.005, oz + 0.006), 0.0035)
    caja(bm, (-0.012, fy + 0.002, oz + 0.005), (0.012, fy + 0.002, oz + 0.005), 0.0035)
    ob = nuevo_objeto(bm, "Gafas"); poner_material(ob, mat)
    return ob

def crear_pendientes(mat):
    bm = bmesh.new()
    for s in (-1, 1):
        elipsoide(bm, (s * RADIO.x * 1.02, CABEZA.y - 0.004, CABEZA.z - 0.040), (0.005, 0.005, 0.005), 6, 4)
    ob = nuevo_objeto(bm, "Pendientes"); poner_material(ob, mat)
    return ob

# ───────────────────────── 5) Pesos y unión ─────────────────────────
def pesar_automatico(cuerpo, arm):
    """Pesos automáticos (calor de huesos) del cuerpo nuevo con el esqueleto original."""
    bpy.ops.object.select_all(action='DESELECT')
    cuerpo.select_set(True); arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    with bpy.context.temp_override(**contexto(), active_object=arm, selected_editable_objects=[cuerpo, arm], selected_objects=[cuerpo, arm]):
        bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    # el cuello por encima de la barbilla sigue a la cabeza para que no se separe
    cabeza = cuerpo.vertex_groups.get("Head") or cuerpo.vertex_groups.new(name="Head")
    for v in cuerpo.data.vertices:
        if v.co.z > 1.575:
            for g in v.groups: g.weight = 0.0
            cabeza.add([v.index], 1.0, 'REPLACE')

def pesar_a_hueso(pieza, hueso):
    g = pieza.vertex_groups.new(name=hueso)
    g.add([v.index for v in pieza.data.vertices], 1.0, 'REPLACE')

def pesar_copiando(pieza, cuerpo, permitidos=None, factor=None):
    """Copia los pesos del punto más cercano del cuerpo (chaqueta, falda)."""
    for vg in cuerpo.vertex_groups: pieza.vertex_groups.new(name=vg.name)
    dt = pieza.modifiers.new("pesos", 'DATA_TRANSFER')
    dt.object = cuerpo; dt.use_vert_data = True
    dt.data_types_verts = {'VGROUP_WEIGHTS'}; dt.vert_mapping = 'POLYINTERP_NEAREST'
    dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
    aplicar_modificador(pieza, dt)
    if permitidos:
        for v in pieza.data.vertices:
            for g in v.groups:
                n = pieza.vertex_groups[g.group].name
                if n not in permitidos: g.weight = 0.0
                elif factor and n in factor: g.weight *= factor[n]

def unir(principal, piezas):
    bpy.ops.object.select_all(action='DESELECT')
    for p in piezas: p.select_set(True)
    principal.select_set(True)
    bpy.context.view_layer.objects.active = principal
    with bpy.context.temp_override(**contexto(), active_object=principal, selected_editable_objects=piezas + [principal]):
        bpy.ops.object.join()

# ───────────────────────── Generar un personaje ─────────────────────────
def generar(nombre, d, exportar=True):
    d = dict(d); d["_nombre"] = nombre
    arm = cargar_esqueleto()
    mats = {
        "piel": material("F_Piel_" + nombre, d["piel"]),
        "superior": material("F_Superior_" + nombre, d["superior"], 0.85),
        "interior": material("F_Interior_" + nombre, d["interior"], 0.8),
        "inferior": material("F_Inferior_" + nombre, d["color_inferior"], 0.85),
        "zapatos": material("F_Zapatos_" + nombre, d["zapatos"], 0.5),
        "medias": material("F_Medias_" + nombre, tuple(x * 0.55 for x in d["color_inferior"]), 0.6),
        "botones": material("F_Detalle_" + nombre, (0.12, 0.10, 0.08), 0.4),
    }
    # Cuerpo
    cuerpo = crear_cuerpo(d, arm)
    colorear_cuerpo(cuerpo, d, mats)
    for p in cuerpo.data.polygons: p.use_smooth = False
    pesar_automatico(cuerpo, arm)

    piezas = []
    # Prendas con volumen
    if d["ropa"] in ("chaqueta", "rebeca"):
        largo = 0.90 if d["ropa"] == "chaqueta" else 0.86
        # V3: con falda, la chaqueta o rebeca es corta (hasta la cintura) y queda por fuera de la cinturilla
        # de la falda (si bajaba más, la falda la atravesaba en dientes de sierra)
        if d["inferior"] in ("falda", "falda_larga"): largo = 1.055
        holgura = 0.030 if d["inferior"] in ("falda", "falda_larga") else 0.011   # V3: por encima de la falda
        ch = capa_prenda(cuerpo, d, mats["superior"], largo, 1.47, 0.70, holgura, abierta=True, nombre="Chaqueta")
        pesar_copiando(ch, cuerpo); piezas.append(ch)
    elif d["ropa"] == "sudadera":
        su = capa_prenda(cuerpo, d, mats["superior"], 0.90, 1.51, 0.72, 0.010, nombre="Sudadera")
        pesar_copiando(su, cuerpo); piezas.append(su)
    if d["inferior"] in ("falda", "falda_larga", "vestido"):
        mat = mats["inferior"] if d["inferior"] != "vestido" else mats["superior"]
        fa = crear_falda(mat, larga=(d["inferior"] == "falda_larga"), c=d["complexion"], cuerpo=cuerpo)
        pesar_copiando(fa, cuerpo, permitidos=("pelvis", "thigh_l", "thigh_r", "spine_01", "spine_02"), factor={"thigh_l": 0.22, "thigh_r": 0.22})
        piezas.append(fa)
    for det in detalles_ropa(d, mats):
        pesar_copiando(det, cuerpo, permitidos=("pelvis", "spine_01", "spine_02", "spine_03"))
        piezas.append(det)

    # Cabeza, cara y pelo (siguen al hueso Head)
    for pz in crear_cabeza(d):
        pesar_a_hueso(pz, "Head"); piezas.append(pz)
    pelo, mp = crear_pelo(d["pelo"], material("F_Pelo_" + nombre, d["color_pelo"], 0.55))
    poner_material(pelo, mp)
    if d["pelo"] == "trenza":
        # la trenza cae sobre el hombro: la mitad de abajo sigue al pecho
        g = pelo.vertex_groups.new(name="Head"); g2 = pelo.vertex_groups.new(name="spine_03")
        for v in pelo.data.vertices:
            t = suave(CABEZA.z - 0.08 - v.co.z, 0.0, 0.25)
            g.add([v.index], 1 - t, 'REPLACE'); g2.add([v.index], t, 'REPLACE')
    elif d["pelo"] == "largo_ondulado":
        g = pelo.vertex_groups.new(name="Head"); g2 = pelo.vertex_groups.new(name="spine_03")
        for v in pelo.data.vertices:
            t = suave(CABEZA.z - 0.08 - v.co.z, 0.0, 0.18)
            g.add([v.index], 1 - t * 0.7, 'REPLACE'); g2.add([v.index], t * 0.7, 'REPLACE')
    else:
        pesar_a_hueso(pelo, "Head")
    piezas.append(pelo)
    if d["gafas"]:
        ga = crear_gafas(material("F_Gafas_" + nombre, (0.06, 0.05, 0.05), 0.3)); pesar_a_hueso(ga, "Head"); piezas.append(ga)
    if d["pendientes"]:
        pe = crear_pendientes(material("F_Oro_" + nombre, (0.80, 0.62, 0.25), 0.3)); pesar_a_hueso(pe, "Head"); piezas.append(pe)

    for pz in piezas:
        for p in pz.data.polygons: p.use_smooth = False
    # Todo en una única malla con el mismo esqueleto
    cuerpo.parent = None
    unir(cuerpo, piezas)
    cuerpo.name = nombre
    cuerpo.parent = arm
    cuerpo.matrix_parent_inverse = arm.matrix_world.inverted()
    mod = cuerpo.modifiers.get("Armature") or cuerpo.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    # El cuerpo se construyó en coordenadas del mundo; el modelo base tiene el objeto girado 180°.
    # Se deja así: en Unity, CharacterStudio.PrepararMallas pasa los vértices al espacio del modelo base.
    if exportar:
        os.makedirs(SALIDA, exist_ok=True)
        bpy.ops.object.select_all(action='DESELECT')
        arm.select_set(True); cuerpo.select_set(True)
        with bpy.context.temp_override(**contexto()):
            bpy.ops.export_scene.fbx(filepath=SALIDA + "/" + nombre + ".fbx", use_selection=True,
                object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE')
    return arm, cuerpo

if __name__ == "__main__":
    for n, d in PERSONAJES.items():
        generar(n, d)
    print("ok", len(PERSONAJES))
