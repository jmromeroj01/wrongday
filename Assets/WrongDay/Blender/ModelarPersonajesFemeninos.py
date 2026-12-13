# Wrong Day · Personajes femeninos
# Parte del modelo base del juego (Caballero_Final) y MANTIENE su esqueleto y sus pesos,
# para que las animaciones del proyecto (Humanoid) sirvan sin retocarlas.
# Por cada personaje: cuerpo femenino, cara, peinado nuevo modelado aquí y ropa/colores propios.
# Ejecutar dentro de Blender (Unity MCP > blender_bridge run_python, o Scripting).
import bpy, bmesh, math, os
from mathutils import Vector

RAIZ = r"C:/Users/Raúl/Documents/GitHub/wrongday/Assets"
BASE = RAIZ + "/AnimationCharacter/Caballero_Final.fbx"
SALIDA = RAIZ + "/Resources/Personajes/Femeninos"
CABEZA = Vector((0.0, 0.0, 1.735))      # centro aproximado de la cabeza (mundo, delante = +Y)

# ───────────────────────── Personajes ─────────────────────────
# cuerpo: altura relativa la aplica Unity; aquí "complexion" 0 = delgada, 1 = media
PERSONAJES = {
    "Lucia_Ferrer": dict(pelo="media_melena", color_pelo=(0.16, 0.09, 0.05), piel=(0.80, 0.62, 0.50),
        chaqueta=(0.36, 0.35, 0.22), camisa=(0.90, 0.88, 0.82), pantalon=(0.13, 0.16, 0.24), zapatos=(0.30, 0.20, 0.13),
        falda=False, complexion=0.3, gafas=True, labios=(0.62, 0.36, 0.33)),
    "Inspectora_Navas": dict(pelo="mono", color_pelo=(0.07, 0.06, 0.06), piel=(0.70, 0.52, 0.40),
        chaqueta=(0.10, 0.12, 0.18), camisa=(0.62, 0.70, 0.80), pantalon=(0.08, 0.08, 0.09), zapatos=(0.05, 0.05, 0.05),
        falda=False, complexion=0.7, gafas=False, labios=(0.55, 0.33, 0.30)),
    "Pareja_Protagonista": dict(pelo="largo_liso", color_pelo=(0.30, 0.17, 0.08), piel=(0.86, 0.68, 0.56),
        chaqueta=(0.46, 0.15, 0.17), camisa=(0.93, 0.89, 0.80), pantalon=(0.22, 0.22, 0.26), zapatos=(0.25, 0.15, 0.10),
        falda=True, complexion=0.5, gafas=False, labios=(0.68, 0.34, 0.34)),
    "NPC_Mujer_Pelirroja": dict(pelo="corto", color_pelo=(0.55, 0.20, 0.07), piel=(0.90, 0.74, 0.64),
        chaqueta=(0.18, 0.32, 0.25), camisa=(0.85, 0.85, 0.85), pantalon=(0.20, 0.24, 0.35), zapatos=(0.85, 0.85, 0.85),
        falda=False, complexion=0.2, gafas=False, labios=(0.70, 0.40, 0.38)),
    "NPC_Mujer_Rubia": dict(pelo="coleta", color_pelo=(0.78, 0.62, 0.36), piel=(0.88, 0.71, 0.60),
        chaqueta=(0.40, 0.55, 0.70), camisa=(0.95, 0.95, 0.95), pantalon=(0.15, 0.18, 0.28), zapatos=(0.90, 0.90, 0.90),
        falda=False, complexion=0.4, gafas=False, labios=(0.72, 0.42, 0.42)),
    "NPC_Mujer_Canosa": dict(pelo="corto", color_pelo=(0.72, 0.72, 0.70), piel=(0.82, 0.66, 0.55),
        chaqueta=(0.62, 0.55, 0.42), camisa=(0.35, 0.22, 0.25), pantalon=(0.30, 0.28, 0.26), zapatos=(0.20, 0.14, 0.10),
        falda=True, complexion=0.8, gafas=True, labios=(0.60, 0.38, 0.38)),
    "NPC_Mujer_Rizos": dict(pelo="rizado", color_pelo=(0.05, 0.04, 0.04), piel=(0.45, 0.30, 0.22),
        chaqueta=(0.80, 0.58, 0.18), camisa=(0.20, 0.20, 0.22), pantalon=(0.10, 0.10, 0.12), zapatos=(0.10, 0.10, 0.10),
        falda=False, complexion=0.5, gafas=False, labios=(0.40, 0.22, 0.20)),
    "NPC_Mujer_Morena": dict(pelo="largo_ondulado", color_pelo=(0.10, 0.06, 0.04), piel=(0.62, 0.44, 0.32),
        chaqueta=(0.38, 0.38, 0.40), camisa=(0.72, 0.18, 0.22), pantalon=(0.12, 0.12, 0.16), zapatos=(0.08, 0.08, 0.08),
        falda=True, complexion=0.4, gafas=False, labios=(0.55, 0.25, 0.25)),
}

# ───────────────────────── Utilidades ─────────────────────────
def contexto():
    win = bpy.context.window_manager.windows[0]
    ov = dict(window=win, screen=win.screen)
    for a in win.screen.areas:
        if a.type == 'VIEW_3D':
            ov.update(area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0])
    return ov

def cargar_base():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
    vacio = bpy.data.objects.new("tmp", None)
    bpy.context.scene.collection.objects.link(vacio)
    bpy.context.view_layer.objects.active = vacio
    with bpy.context.temp_override(**contexto()):
        bpy.ops.import_scene.fbx(filepath=BASE)
    bpy.data.objects.remove(vacio)
    return bpy.data.objects['Armature'], bpy.data.objects['Caballero']

def suave(x, a, b):
    """0 antes de a, 1 después de b, transición suave."""
    if b == a: return 1.0 if x >= a else 0.0
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)

def campana(x, centro, ancho):
    return math.exp(-((x - centro) / ancho) ** 2)

def material(nombre, color, rugosidad=0.7):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    p = m.node_tree.nodes.get("Principled BSDF")
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rugosidad
    m.diffuse_color = (*color, 1)
    return m

# ───────────────────────── Cuerpo femenino ─────────────────────────
def cuerpo_femenino(malla, complexion):
    """Mueve vértices del cuerpo base (sin tocar huesos ni pesos)."""
    mw = malla.matrix_world; inv = mw.inverted()
    grosor = 0.90 + 0.10 * complexion           # piernas y brazos
    cintura = 0.84 + 0.08 * complexion
    # vértices de piel (para tocar el cuello sin deformar el cuello de la camisa)
    piel = set()
    for f in malla.data.polygons:
        m = malla.data.materials[f.material_index]
        if m and m.name.startswith("M_Piel"): piel.update(f.vertices)
    for v in malla.data.vertices:
        p = mw @ v.co
        x, y, z = p.x, p.y, p.z
        ax = abs(x); signo = 1 if x >= 0 else -1
        # Piernas más finas, alrededor del eje de cada pierna (x = ±0.089)
        if z < 0.92 and ax < 0.25:
            cx = signo * 0.089
            f = 1 - (1 - grosor) * suave(z, 0.12, 0.25)
            x = cx + (x - cx) * f; y = y * f
        # Caderas un poco más anchas
        if 0.80 < z < 1.02 and ax < 0.25:
            x *= 1 + 0.07 * campana(z, 0.93, 0.07)
        # Cintura estrecha
        if 0.98 < z < 1.30 and ax < 0.22:
            k = 1 - (1 - cintura) * campana(z, 1.12, 0.09)
            x *= k; y *= 0.95 + 0.05 * k
        # Pecho: volumen discreto delante
        if 1.22 < z < 1.45 and ax < 0.17 and y > 0:
            y += 0.032 * campana(z, 1.34, 0.055) * campana(ax, 0.085, 0.055)
        # Hombros y brazos (en T): algo más estrechos y finos
        if 1.30 < z < 1.60 and ax > 0.11:
            # todo el brazo se acerca 1,2 cm al cuerpo (transición suave desde el hombro)
            # y se afina alrededor de su eje, también de forma progresiva
            k = 1 - (1 - grosor * 0.95) * suave(ax, 0.30, 0.40)
            y = -0.068 + (y + 0.068) * k
            z = 1.442 + (z - 1.442) * k
        # Cuello más fino
        if 1.48 < z < 1.63 and ax < 0.08:
            x *= 0.88; y = y * 0.9
        # Sin nuez: el cuello por delante queda liso
        if v.index in piel and 1.44 < z < 1.575 and ax < 0.045 and y > 0.0:
            y = min(y, 0.028)
        # Nariz más pequeña
        if 1.635 < z < 1.725 and ax < 0.04 and y > 0.088:
            y = 0.088 + (y - 0.088) * 0.5
            x *= 0.85
        # Cara: mandíbula más estrecha y barbilla más suave
        if 1.58 < z < 1.69 and ax < 0.12:
            k = 1 - 0.12 * (1 - suave(z, 1.62, 1.69))
            x *= k
            if y > 0.04: y -= 0.008 * (1 - suave(z, 1.60, 1.66))
        v.co = inv @ Vector((x, y, z))

def borrar_por_material(malla, nombres, condicion=None):
    me = malla.data
    bm = bmesh.new(); bm.from_mesh(me)
    mw = malla.matrix_world
    indices = [i for i, m in enumerate(me.materials) if m and any(m.name.startswith(n) for n in nombres)]
    caras = []
    for f in bm.faces:
        if f.material_index in indices:
            if condicion is None or condicion(mw @ f.calc_center_median()):
                caras.append(f)
    bmesh.ops.delete(bm, geom=caras, context='FACES')
    bm.to_mesh(me); bm.free()

def separar_pantalon(malla, mat_pantalon):
    """El traje base usa un único material: lo que está por debajo de la cadera pasa a ser pantalón."""
    me = malla.data; mw = malla.matrix_world
    me.materials.append(mat_pantalon); ip = len(me.materials) - 1
    for f in me.polygons:
        nombre = me.materials[f.material_index].name if me.materials[f.material_index] else ""
        if (nombre.startswith("M_Traje") or nombre.startswith("M_Raso")) and (mw @ f.center).z < 0.96:
            f.material_index = ip

# ───────────────────────── Piezas nuevas (pelo, falda, gafas) ─────────────────────────
def objeto_desde_bm(bm, nombre, mat):
    me = bpy.data.meshes.new(nombre); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nombre, me); bpy.context.scene.collection.objects.link(ob)
    me.materials.append(mat)
    for p in me.polygons: p.use_smooth = False
    return ob

def esfera(bm, centro, radios, seg=12, anillos=8, z_min=None):
    r = bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=anillos, radius=1.0)
    for v in r['verts']:
        v.co = Vector((v.co.x * radios[0], v.co.y * radios[1], v.co.z * radios[2])) + Vector(centro)
    if z_min is not None:
        fuera = [v for v in r['verts'] if v.co.z < z_min]
        bmesh.ops.delete(bm, geom=fuera, context='VERTS')

def casquete(bm, grande=1.0):
    """Pelo pegado al cráneo: deja libre la cara (delante y abajo)."""
    r = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=12, radius=1.0)
    fuera = []
    for v in r['verts']:
        d = v.co.copy()
        v.co = CABEZA + Vector((d.x * 0.107 * grande, d.y * 0.122 * grande, d.z * 0.118 * grande)) + Vector((0, -0.008, 0.012))
        # quitar la parte de la cara (delante, por debajo de la frente) y la nuca baja
        if v.co.z < 1.665: fuera.append(v)
        elif d.y > 0.25 and v.co.z < 1.765: fuera.append(v)
    bmesh.ops.delete(bm, geom=fuera, context='VERTS')

def panel(bm, ancho, z_arriba, z_abajo, y_atras, onda=0.0, columnas=8, filas=8, curva=0.06):
    """Melena que cae por detrás de la cabeza y los hombros (una tira curva)."""
    verts = []
    for i in range(filas + 1):
        t = i / filas; z = z_arriba + (z_abajo - z_arriba) * t
        fila = []
        for j in range(columnas + 1):
            s = j / columnas * 2 - 1
            x = s * ancho * (1 + 0.15 * t)
            y = y_atras - curva * (1 - s * s) * (1 - 0.5 * t) + onda * math.sin(t * 9 + s * 3) * t
            fila.append(bm.verts.new((x, y, z)))
        verts.append(fila)
    for i in range(filas):
        for j in range(columnas):
            bm.faces.new((verts[i][j], verts[i][j + 1], verts[i + 1][j + 1], verts[i + 1][j]))
    # le damos grosor para que se vea por los dos lados
    caras = [f for f in bm.faces if all(v in sum(verts, []) for v in f.verts)]
    bmesh.ops.solidify(bm, geom=caras, thickness=0.018)

def melena(bm, z_abajo, abierto=62, ancho=1.0, onda=0.0):
    """Pelo que rodea la cabeza por los lados y por detrás, dejando la cara libre (ángulo 'abierto' desde delante)."""
    filas = 6; columnas = 14
    anillos = []
    a0 = math.radians(abierto); a1 = math.radians(360 - abierto)
    for i in range(filas + 1):
        t = i / filas; z = 1.75 + (z_abajo - 1.75) * t
        rx = (0.114 + 0.022 * t) * ancho; ry = (0.130 + 0.012 * t) * ancho
        fila = []
        for j in range(columnas + 1):
            a = a0 + (a1 - a0) * j / columnas          # 0 = delante (+Y)
            r = 1 + onda * math.sin(j * 1.7 + i * 2.1)
            fila.append(bm.verts.new((math.sin(a) * rx * r, math.cos(a) * ry * r - 0.008, z)))
        anillos.append(fila)
    caras = []
    for i in range(filas):
        for j in range(columnas):
            caras.append(bm.faces.new((anillos[i][j], anillos[i][j + 1], anillos[i + 1][j + 1], anillos[i + 1][j])))
    bmesh.ops.solidify(bm, geom=caras, thickness=0.014)

def mechones_laterales(bm, z_abajo, separacion=0.102):
    for s in (-1, 1):
        r = bmesh.ops.create_cube(bm, size=1.0)
        for v in r['verts']:
            v.co = Vector((s * separacion + v.co.x * 0.03, 0.02 + v.co.y * 0.09, (1.74 + z_abajo) / 2 + v.co.z * (1.74 - z_abajo)))

def crear_pelo(estilo, mat):
    bm = bmesh.new()
    if estilo == "corto":
        casquete(bm, 1.06)
    elif estilo == "media_melena":
        casquete(bm, 1.05)
        melena(bm, 1.585, abierto=64)
    elif estilo == "largo_liso":
        casquete(bm, 1.05)
        melena(bm, 1.60, abierto=70)
        panel(bm, 0.105, 1.62, 1.36, -0.155, curva=0.03, filas=8)
    elif estilo == "largo_ondulado":
        casquete(bm, 1.07)
        melena(bm, 1.60, abierto=68, ancho=1.04, onda=0.05)
        panel(bm, 0.115, 1.62, 1.38, -0.16, onda=0.012, curva=0.03, filas=10)
    elif estilo == "coleta":
        casquete(bm, 1.04)
        esfera(bm, (0, -0.135, 1.74), (0.035, 0.035, 0.035), 8, 6)
        r = bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.035, radius2=0.012, depth=0.26)
        for v in r['verts']:
            v.co = Vector((v.co.x, v.co.y - 0.165 - (v.co.z + 0.13) * 0.12, v.co.z + 1.60))
    elif estilo == "mono":
        casquete(bm, 1.03)
        esfera(bm, (0, -0.115, 1.785), (0.052, 0.045, 0.048), 10, 8)
    elif estilo == "rizado":
        casquete(bm, 1.10)
        import random
        rnd = random.Random(4)
        for k in range(110):
            a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(1.63, 1.86)
            if math.sin(a) > 0.45 and z < 1.775: continue    # deja la cara libre
            rr = 0.112 + 0.012 * (1 - abs(z - 1.74) / 0.12)
            c = (math.cos(a) * rr * 0.92, math.sin(a) * rr * 1.05 - 0.01, z)
            esfera(bm, c, (0.024, 0.024, 0.024), 6, 4)
    return objeto_desde_bm(bm, "Pelo_" + estilo, mat)

def crear_falda(mat):
    bm = bmesh.new()
    seg = 16; filas = 4
    anillos = []
    for i in range(filas + 1):
        t = i / filas; z = 1.00 - 0.44 * t
        rx = 0.175 + 0.07 * t; ry = 0.125 + 0.05 * t
        anillos.append([bm.verts.new((math.cos(a) * rx, math.sin(a) * ry - 0.01, z))
                        for a in [2 * math.pi * k / seg for k in range(seg)]])
    for i in range(filas):
        for k in range(seg):
            bm.faces.new((anillos[i][k], anillos[i][(k + 1) % seg], anillos[i + 1][(k + 1) % seg], anillos[i + 1][k]))
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.01)
    return objeto_desde_bm(bm, "Falda", mat)

def crear_gafas(mat):
    bm = bmesh.new()
    def barra(a, b, grosor=0.0045):
        r = bmesh.ops.create_cube(bm, size=1.0)
        a = Vector(a); b = Vector(b); c = (a + b) / 2; d = b - a
        rot = d.to_track_quat('X', 'Z').to_matrix()
        for v in r['verts']:
            v.co = c + rot @ Vector((v.co.x * d.length, v.co.y * grosor, v.co.z * grosor))
    for s in (-1, 1):
        cx = s * 0.036; n = 10
        puntos = [Vector((cx + math.cos(2 * math.pi * k / n) * 0.024, 0.104, 1.700 + math.sin(2 * math.pi * k / n) * 0.017)) for k in range(n)]
        for k in range(n): barra(puntos[k], puntos[(k + 1) % n])
        barra((s * 0.060, 0.104, 1.704), (s * 0.098, 0.02, 1.71))      # patilla
    barra((-0.012, 0.106, 1.705), (0.012, 0.106, 1.705))               # puente
    return objeto_desde_bm(bm, "Gafas", mat)

# ───────────────────────── Pesado y unión ─────────────────────────
def pesar(pieza, armadura, malla, hueso=None):
    """hueso: todo a ese hueso (pelo, gafas). Sin hueso: copia los pesos del cuerpo más cercano (falda)."""
    if hueso:
        g = pieza.vertex_groups.new(name=hueso)
        g.add([v.index for v in pieza.data.vertices], 1.0, 'REPLACE')
    else:
        for vg in malla.vertex_groups: pieza.vertex_groups.new(name=vg.name)
        dt = pieza.modifiers.new("pesos", 'DATA_TRANSFER')
        dt.object = malla; dt.use_vert_data = True
        dt.data_types_verts = {'VGROUP_WEIGHTS'}; dt.vert_mapping = 'POLYINTERP_NEAREST'
        dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
        bpy.context.view_layer.objects.active = pieza
        with bpy.context.temp_override(**contexto(), object=pieza, active_object=pieza):
            bpy.ops.object.modifier_apply(modifier=dt.name)
        # la falda solo sigue a la pelvis y, suavemente, a los muslos
        for v in pieza.data.vertices:
            for g in v.groups:
                n = pieza.vertex_groups[g.group].name
                if n not in ("pelvis", "thigh_l", "thigh_r", "spine_01"): g.weight = 0.0
                elif n.startswith("thigh"): g.weight *= 0.45
    # Coordenadas del mundo -> espacio de la malla del personaje
    pieza.data.transform(malla.matrix_world.inverted())
    pieza.matrix_world = malla.matrix_world

def unir(malla, piezas):
    bpy.ops.object.select_all(action='DESELECT')
    for p in piezas: p.select_set(True)
    malla.select_set(True)
    bpy.context.view_layer.objects.active = malla
    with bpy.context.temp_override(**contexto(), active_object=malla, selected_editable_objects=piezas + [malla]):
        bpy.ops.object.join()

def colorear(malla, d):
    """Cambia los colores de los materiales del traje base por los del personaje."""
    for i, m in enumerate(malla.data.materials):
        if m is None: continue
        n = m.name
        nuevo = None
        if n.startswith("M_Piel") and not n.startswith("M_PielOscura"): nuevo = ("Piel", d["piel"])
        elif n.startswith("M_Traje") or n.startswith("M_Raso"): nuevo = ("Chaqueta", d["chaqueta"])
        elif n.startswith("M_Camisa"): nuevo = ("Camisa", d["camisa"])
        elif n.startswith("M_Mocasin"): nuevo = ("Zapatos", d["zapatos"])
        elif n.startswith("M_Labios"): nuevo = ("Labios", d["labios"])
        elif n.startswith("M_PielOscura"): nuevo = ("Cejas", tuple(c * 0.8 for c in d["color_pelo"]))
        if nuevo:
            malla.data.materials[i] = material("F_" + nuevo[0] + "_" + PERSONAJE_ACTUAL, nuevo[1])

# ───────────────────────── Generar un personaje ─────────────────────────
PERSONAJE_ACTUAL = ""
def generar(nombre, d, exportar=True):
    global PERSONAJE_ACTUAL
    PERSONAJE_ACTUAL = nombre
    arm, malla = cargar_base()
    # 1) Quitar lo masculino: pelo corto, corbata, pañuelo, logo y la sombra de barba (parte baja de M_PielOscura)
    borrar_por_material(malla, ["M_Pelo", "M_Corbata", "M_Panuelo", "M_Logo"])
    borrar_por_material(malla, ["M_PielOscura"], lambda c: c.z < 1.685)
    # 2) Cuerpo y cara
    cuerpo_femenino(malla, d["complexion"])
    # 3) Ropa: pantalón separado de la chaqueta y colores del personaje
    # con falda, las piernas llevan medias oscuras; sin falda, pantalón
    color_piernas = d["pantalon"]
    if d["falda"]: color_piernas = (0.16, 0.13, 0.12)
    separar_pantalon(malla, material("F_Pantalon_" + nombre, color_piernas))
    colorear(malla, d)
    # 4) Piezas nuevas
    piezas = []
    pelo = crear_pelo(d["pelo"], material("F_Pelo_" + nombre, d["color_pelo"], 0.55))
    pesar(pelo, arm, malla, "Head"); piezas.append(pelo)
    if d["gafas"]:
        g = crear_gafas(material("F_Gafas_" + nombre, (0.05, 0.05, 0.05), 0.3)); pesar(g, arm, malla, "Head"); piezas.append(g)
    if d["falda"]:
        f = crear_falda(material("F_Falda_" + nombre, d["pantalon"])); pesar(f, arm, malla); piezas.append(f)
    unir(malla, piezas)
    malla.name = nombre
    if exportar:
        os.makedirs(SALIDA, exist_ok=True)
        bpy.ops.object.select_all(action='DESELECT')
        arm.select_set(True); malla.select_set(True)
        with bpy.context.temp_override(**contexto()):
            bpy.ops.export_scene.fbx(filepath=SALIDA + "/" + nombre + ".fbx", use_selection=True,
                object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE')
    return arm, malla

if __name__ == "__main__":
    for n, d in PERSONAJES.items():
        generar(n, d)
    print("ok", len(PERSONAJES))
