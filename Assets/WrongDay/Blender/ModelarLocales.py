# Modelos low poly para fachadas e interiores de los locales de Wrong Day.
# Uso: ejecutar dentro de Blender (Scripting > Run Script). Crea cada pieza como un objeto separado,
# guarda LocalesWrongDay.blend junto a este script y exporta un FBX por pieza a Resources/Locales/Modelos.
# Todas las piezas tienen el origen en el suelo, en el centro, y su "frente" mirando a -Y.
import bpy, bmesh, math, os

CARPETA = os.path.dirname(os.path.abspath(__file__)) if "__file__" in dir() else ""
SALIDA = os.path.join(os.path.dirname(os.path.dirname(CARPETA)), "Resources", "Locales", "Modelos")

# ───────── Materiales compartidos (pocos, para que Unity los reutilice) ─────────
COLORES = {
    "Madera": (0.36, 0.22, 0.12), "MaderaClara": (0.62, 0.45, 0.28), "Metal": (0.55, 0.57, 0.6),
    "MetalOscuro": (0.16, 0.17, 0.19), "Negro": (0.05, 0.05, 0.06), "Blanco": (0.92, 0.91, 0.88),
    "Crema": (0.93, 0.86, 0.72), "Rojo": (0.68, 0.12, 0.1), "Verde": (0.2, 0.42, 0.24),
    "Azul": (0.12, 0.25, 0.55), "AzulLuz": (0.2, 0.45, 1.0), "Ambar": (0.95, 0.62, 0.2),
    "Pizarra": (0.1, 0.13, 0.12), "Goma": (0.07, 0.07, 0.07), "Cristal": (0.6, 0.78, 0.85),
    "Cafe": (0.22, 0.12, 0.06), "Masa": (0.83, 0.58, 0.28), "Fresa": (0.86, 0.3, 0.38),
    "Planta": (0.18, 0.45, 0.2), "Tierra": (0.25, 0.17, 0.1), "Carton": (0.66, 0.5, 0.32),
    "Amarillo": (0.92, 0.75, 0.15), "Naranja": (0.9, 0.42, 0.12), "Gris": (0.42, 0.43, 0.45),
}
EMISIVOS = {"AzulLuz": 6.0, "Ambar": 3.0, "Blanco": 0.0}
mats = {}

def material(nombre):
    if nombre in mats:
        return mats[nombre]
    m = bpy.data.materials.get("WD_" + nombre) or bpy.data.materials.new("WD_" + nombre)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    c = COLORES[nombre]
    bsdf.inputs["Base Color"].default_value = (c[0], c[1], c[2], 1)
    bsdf.inputs["Roughness"].default_value = 0.35 if nombre in ("Metal", "Cristal") else 0.75
    if nombre in ("Metal", "MetalOscuro"):
        bsdf.inputs["Metallic"].default_value = 0.7
    if nombre == "Cristal":
        bsdf.inputs["Alpha"].default_value = 0.35
    mats[nombre] = m
    return m

# ───────── Ayudas de modelado ─────────
piezas_actuales = []

def limpiar():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()

def _poner(obj, mat, bevel):
    obj.data.materials.append(material(mat))
    if bevel > 0:
        b = obj.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = 1
        b.limit_method = "ANGLE"
    piezas_actuales.append(obj)
    return obj

def caja(x, y, z, ax, ay, az, mat, bevel=0.01, giro=0):
    """Caja de tamaño ax·ay·az apoyada en z (z es la base)."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z + az / 2))
    o = bpy.context.active_object
    o.scale = (ax, ay, az)
    o.rotation_euler[2] = math.radians(giro)
    bpy.ops.object.transform_apply(scale=True)
    return _poner(o, mat, bevel)

def cilindro(x, y, z, r, alto, mat, lados=16, bevel=0.005, eje="Z", r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=r, depth=alto, location=(0, 0, 0))
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=lados, radius1=r, radius2=r2, depth=alto, location=(0, 0, 0))
    o = bpy.context.active_object
    if eje == "X":
        o.rotation_euler[1] = math.radians(90)
        o.location = (x, y, z)
    elif eje == "Y":
        o.rotation_euler[0] = math.radians(90)
        o.location = (x, y, z)
    else:
        o.location = (x, y, z + alto / 2)
    return _poner(o, mat, bevel)

def toro(x, y, z, r1, r2, mat, eje="Z", lados=20):
    bpy.ops.mesh.primitive_torus_add(major_radius=r1, minor_radius=r2, major_segments=lados, minor_segments=8, location=(x, y, z))
    o = bpy.context.active_object
    if eje == "X":
        o.rotation_euler[1] = math.radians(90)
    elif eje == "Y":
        o.rotation_euler[0] = math.radians(90)
    return _poner(o, mat, 0)

def esfera(x, y, z, r, mat, escala=(1, 1, 1), sub=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r, location=(x, y, z))
    o = bpy.context.active_object
    o.scale = escala
    bpy.ops.object.transform_apply(scale=True)
    bpy.ops.object.shade_smooth()
    return _poner(o, mat, 0)

def terminar(nombre):
    """Une las piezas creadas desde la última llamada en un solo objeto con el origen en el suelo."""
    global piezas_actuales
    for o in piezas_actuales:
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.select_all(action="DESELECT")
    for o in piezas_actuales:
        o.select_set(True)
    bpy.context.view_layer.objects.active = piezas_actuales[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = nombre
    obj.data.name = nombre
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    piezas_actuales = []
    return obj

# ═════════════════════════ EXTERIOR ═════════════════════════
def pizarra():
    # Pizarra de caballete (A) con marco de madera
    for s in (-1, 1):
        o = caja(0, s * 0.18, 0, 0.62, 0.035, 1.0, "MaderaClara")
        o.rotation_euler[0] = math.radians(s * 10)
        caja(0, s * 0.2, 0.25, 0.52, 0.045, 0.66, "Pizarra", 0)
    caja(0, 0, 0.25, 0.5, 0.34, 0.02, "MaderaClara", 0)
    # Rayas de tiza
    for i in range(4):
        caja(-0.05 + (i % 2) * 0.05, -0.23, 0.42 + i * 0.12, 0.32 - (i % 2) * 0.1, 0.01, 0.025, "Blanco", 0)
    terminar("Pizarra")

def mesa_terraza():
    cilindro(0, 0, 0, 0.26, 0.03, "MetalOscuro")
    cilindro(0, 0, 0.03, 0.04, 0.68, "MetalOscuro", 8)
    cilindro(0, 0, 0.71, 0.36, 0.035, "Metal", 20)
    terminar("MesaTerraza")

def silla_terraza():
    for x in (-0.19, 0.19):
        for y in (-0.19, 0.19):
            caja(x, y, 0, 0.03, 0.03, 0.45, "MetalOscuro", 0)
    caja(0, 0, 0.45, 0.44, 0.44, 0.04, "MaderaClara")
    for x in (-0.19, 0.19):
        caja(x, 0.2, 0.45, 0.03, 0.03, 0.42, "MetalOscuro", 0)
    for i in range(3):
        caja(0, 0.21, 0.58 + i * 0.11, 0.42, 0.025, 0.06, "MaderaClara")
    terminar("SillaTerraza")

def neumatico():
    toro(0, 0, 0.3, 0.24, 0.1, "Goma", "Y")
    cilindro(0, 0, 0.3, 0.15, 0.16, "Metal", 12, eje="Y")
    terminar("Neumatico")

def pila_neumaticos():
    for i in range(4):
        toro(0.02 * (i % 2), 0, 0.1 + i * 0.2, 0.25, 0.1, "Goma")
    terminar("PilaNeumaticos")

def bidon():
    cilindro(0, 0, 0, 0.29, 0.88, "Azul", 18)
    for z in (0.28, 0.6):
        toro(0, 0, z, 0.29, 0.018, "Azul")
    cilindro(0.12, 0, 0.88, 0.04, 0.02, "MetalOscuro", 8)
    terminar("Bidon")

def buzon():
    caja(0, 0, 0, 0.36, 0.16, 0.44, "Verde")
    caja(0, -0.085, 0.3, 0.26, 0.01, 0.03, "Negro", 0)
    caja(0, -0.085, 0.12, 0.08, 0.01, 0.05, "Metal", 0)
    terminar("Buzon")

def cruz_hospital():
    # Caja de luz con la cruz verde-blanca típica de los hospitales (sin marcas)
    caja(0, 0, 0, 0.9, 0.18, 0.9, "Blanco")
    caja(0, -0.095, 0.3, 0.6, 0.01, 0.2, "Rojo", 0)
    caja(0, -0.095, 0.2, 0.2, 0.01, 0.5, "Rojo", 0)
    caja(0, 0.12, 0.35, 0.12, 0.1, 0.2, "MetalOscuro", 0)
    terminar("CruzHospital")

def luz_policia():
    caja(0, 0, 0, 0.5, 0.12, 0.08, "MetalOscuro")
    cilindro(0, -0.05, 0.08, 0.16, 0.3, "AzulLuz", 14)
    cilindro(0, -0.05, 0.38, 0.17, 0.04, "MetalOscuro", 14)
    terminar("LuzPolicia")

def persiana():
    # Persiana metálica enrollable de 3 x 2.7 con cajón arriba y guías
    for i in range(22):
        caja(0, 0, i * 0.115, 2.9, 0.05, 0.1, "Metal", 0.008)
    caja(0, 0.05, 2.53, 3.15, 0.32, 0.32, "MetalOscuro")
    for x in (-1.5, 1.5):
        caja(x, 0, 0, 0.1, 0.1, 2.55, "MetalOscuro", 0)
    caja(0, -0.04, 0.05, 0.3, 0.04, 0.05, "MetalOscuro", 0)
    terminar("Persiana")

def macetero():
    cilindro(0, 0, 0, 0.22, 0.4, "Gris", 10, r2=0.27)
    cilindro(0, 0, 0.36, 0.24, 0.04, "Tierra", 10)
    esfera(0, 0, 0.72, 0.36, "Planta", (1, 1, 1.15), 1)
    esfera(0.15, 0.08, 0.92, 0.22, "Planta", (1, 1, 1), 1)
    terminar("Macetero")

def toldo():
    # Toldo de 3 m inclinado con faldón y rayas
    for i in range(10):
        mat = "Rojo" if i % 2 == 0 else "Blanco"
        o = caja(-1.35 + i * 0.3, -0.55, 0, 0.3, 1.2, 0.03, mat, 0)
        o.rotation_euler[0] = math.radians(-22)
        caja(-1.35 + i * 0.3, -1.12, -0.42, 0.3, 0.02, 0.26, mat, 0)
    caja(0, 0, 0.04, 3.05, 0.08, 0.08, "MetalOscuro", 0)
    terminar("Toldo")

def banco_espera():
    for x in (-0.8, 0.8):
        caja(x, 0, 0, 0.06, 0.4, 0.42, "MetalOscuro", 0)
    for i in range(3):
        cilindro(-0.55 + i * 0.55, 0, 0.42, 0.22, 0.05, "Azul", 14)
        caja(-0.55 + i * 0.55, 0.18, 0.45, 0.42, 0.05, 0.4, "Azul")
    caja(0, 0, 0.38, 1.7, 0.08, 0.05, "MetalOscuro", 0)
    terminar("BancoEspera")

# ═════════════════════════ CAFETERÍA / BAR ═════════════════════════
def cafetera():
    caja(0, 0, 0, 0.62, 0.45, 0.05, "MetalOscuro")
    caja(0, 0.02, 0.05, 0.6, 0.42, 0.38, "Metal", 0.02)
    caja(0, -0.2, 0.25, 0.5, 0.02, 0.12, "Rojo", 0)
    for x in (-0.15, 0.15):
        cilindro(x, -0.26, 0.16, 0.035, 0.08, "MetalOscuro", 10)
        caja(x, -0.32, 0.17, 0.03, 0.16, 0.02, "Negro", 0)
    caja(0, 0.02, 0.43, 0.6, 0.42, 0.03, "MetalOscuro", 0)
    for i in range(4):
        cilindro(-0.21 + i * 0.14, 0.05, 0.46, 0.04, 0.05, "Blanco", 10)
    cilindro(0.27, -0.22, 0.32, 0.01, 0.12, "Metal", 6)
    terminar("Cafetera")

def molinillo():
    caja(0, 0, 0, 0.18, 0.22, 0.24, "MetalOscuro", 0.01)
    cilindro(0, 0, 0.24, 0.07, 0.08, "Metal", 12)
    cilindro(0, 0, 0.32, 0.09, 0.18, "Cafe", 12, r2=0.06)
    terminar("Molinillo")

def taza():
    cilindro(0, 0, 0, 0.065, 0.01, "Blanco", 14)
    cilindro(0, 0, 0.01, 0.035, 0.06, "Blanco", 12, r2=0.042)
    cilindro(0, 0, 0.065, 0.036, 0.005, "Cafe", 12)
    toro(0.05, 0, 0.04, 0.016, 0.005, "Blanco", "Y", 8)
    terminar("Taza")

def vitrina_bolleria():
    caja(0, 0, 0, 1.2, 0.55, 0.9, "MaderaClara")
    caja(0, 0, 0.9, 1.2, 0.55, 0.03, "Blanco", 0)
    for i in range(3):
        for j in range(2):
            esfera(-0.4 + i * 0.4, -0.05 + j * 0.15, 0.96, 0.06, "Masa", (1.6, 0.8, 0.6), 1)
    caja(0, 0, 1.1, 1.1, 0.45, 0.02, "Blanco", 0)
    for i in range(3):
        cilindro(-0.35 + i * 0.35, 0, 1.12, 0.1, 0.08, "Fresa" if i == 1 else "Crema", 14)
    caja(0, -0.27, 0.93, 1.2, 0.02, 0.42, "Cristal", 0)
    caja(0, 0, 1.35, 1.2, 0.55, 0.02, "Cristal", 0)
    for x in (-0.6, 0.6):
        caja(x, 0, 0.93, 0.03, 0.55, 0.44, "Cristal", 0)
    terminar("VitrinaBolleria")

def croissant():
    for i in range(5):
        a = math.radians(-60 + i * 30)
        r = 0.05 - abs(i - 2) * 0.008
        esfera(math.sin(a) * 0.06, -math.cos(a) * 0.03, 0.025, r, "Masa", (1, 1, 0.8), 1)
    terminar("Croissant")

def tarta():
    cilindro(0, 0, 0, 0.17, 0.01, "Blanco", 16)
    cilindro(0, 0, 0.01, 0.14, 0.09, "Crema", 16)
    cilindro(0, 0, 0.1, 0.142, 0.02, "Fresa", 16)
    for i in range(6):
        a = math.radians(i * 60)
        esfera(math.cos(a) * 0.1, math.sin(a) * 0.1, 0.13, 0.018, "Rojo", sub=1)
    terminar("Tarta")

def caja_registradora():
    caja(0, 0, 0, 0.38, 0.36, 0.1, "MetalOscuro")
    caja(0, 0.03, 0.1, 0.34, 0.24, 0.06, "Negro", 0)
    o = caja(0, 0.1, 0.16, 0.3, 0.03, 0.2, "MetalOscuro")
    o.rotation_euler[0] = math.radians(-20)
    caja(0, 0.085, 0.2, 0.25, 0.01, 0.12, "AzulLuz", 0)
    for i in range(3):
        for j in range(3):
            caja(-0.08 + i * 0.08, -0.06 + j * 0.05, 0.16, 0.05, 0.035, 0.015, "Blanco", 0)
    terminar("CajaRegistradora")

def botella(nombre, mat):
    cilindro(0, 0, 0, 0.04, 0.2, mat, 10)
    cilindro(0, 0, 0.2, 0.04, 0.06, mat, 10, r2=0.014)
    cilindro(0, 0, 0.26, 0.014, 0.06, mat, 8)
    caja(0, -0.035, 0.06, 0.05, 0.01, 0.07, "Crema", 0)
    terminar(nombre)

def botellero():
    # Estantería de pared con botellas de colores
    caja(0, 0, 0, 1.6, 0.3, 0.05, "Madera")
    for z in (0.55, 1.1):
        caja(0, 0, z, 1.6, 0.3, 0.04, "Madera")
    for x in (-0.8, 0.8):
        caja(x, 0, 0, 0.04, 0.3, 1.2, "Madera", 0)
    colores = ["Verde", "Ambar", "Cristal", "Rojo", "Verde", "Ambar"]
    for fila, z in enumerate((0.05, 0.59)):
        for i in range(8):
            mat = colores[(i + fila) % len(colores)]
            cilindro(-0.66 + i * 0.19, 0, z, 0.035, 0.22, mat, 8)
            cilindro(-0.66 + i * 0.19, 0, z + 0.22, 0.035, 0.08, mat, 8, r2=0.012)
    terminar("Botellero")

def servilletero():
    caja(0, 0, 0, 0.12, 0.06, 0.02, "Metal", 0)
    for x in (-0.055, 0.055):
        caja(x, 0, 0, 0.01, 0.06, 0.1, "Metal", 0)
    caja(0, 0, 0.02, 0.1, 0.05, 0.07, "Blanco", 0)
    terminar("Servilletero")

def tirador_cerveza():
    caja(0, 0, 0, 0.5, 0.12, 0.05, "Metal")
    for i in range(3):
        x = -0.15 + i * 0.15
        cilindro(x, 0, 0.05, 0.03, 0.25, "Metal", 10)
        cilindro(x, -0.05, 0.25, 0.015, 0.06, "Metal", 6, eje="Y")
        cilindro(x, 0, 0.3, 0.02, 0.14, ["Negro", "Ambar", "Rojo"][i], 8)
    terminar("TiradorCerveza")

# ═════════════════════════ TIENDAS ═════════════════════════
def estanteria_productos():
    caja(0, 0.2, 0, 1.8, 0.05, 1.9, "Blanco", 0)
    caja(0, 0, 0, 1.8, 0.45, 0.08, "Gris", 0)
    for x in (-0.9, 0.9):
        caja(x, 0, 0, 0.04, 0.45, 1.9, "Gris", 0)
    colores = ["Rojo", "Amarillo", "Azul", "Verde", "Naranja", "Carton", "Blanco", "Fresa"]
    for fila in range(4):
        z = 0.08 + fila * 0.45
        caja(0, 0, z, 1.8, 0.42, 0.03, "Gris", 0)
        x = -0.85
        i = fila * 3
        while x < 0.8:
            ancho = 0.12 + ((i * 7) % 5) * 0.03
            alto = 0.18 + ((i * 5) % 4) * 0.05
            if x + ancho > 0.86:
                break
            caja(x + ancho / 2, -0.02, z + 0.03, ancho - 0.015, 0.3, alto, colores[i % len(colores)], 0.004)
            x += ancho
            i += 1
        caja(0, -0.215, z - 0.03, 1.8, 0.01, 0.05, "Amarillo", 0)
    terminar("EstanteriaProductos")

def maniqui():
    cilindro(0, 0, 0, 0.18, 0.03, "MetalOscuro", 12)
    cilindro(0, 0, 0.03, 0.02, 0.85, "Metal", 6)
    cilindro(0, 0, 0.88, 0.14, 0.5, "Blanco", 10, r2=0.18)
    cilindro(0, 0, 1.38, 0.18, 0.12, "Blanco", 10, r2=0.07)
    cilindro(0, 0, 1.5, 0.04, 0.08, "Blanco", 8)
    esfera(0, 0, 1.68, 0.1, "Blanco", (0.85, 0.95, 1.15))
    terminar("Maniqui")

def perchero():
    for x in (-0.6, 0.6):
        caja(x, 0, 0, 0.04, 0.5, 0.03, "MetalOscuro", 0)
        cilindro(x, 0, 0.03, 0.015, 1.4, "Metal", 6)
    cilindro(0, 0, 1.4, 0.015, 1.24, "Metal", 6, eje="X")
    colores = ["Azul", "Rojo", "Blanco", "Verde", "Negro", "Amarillo", "Gris"]
    for i in range(7):
        caja(-0.48 + i * 0.16, 0, 0.75, 0.03, 0.42, 0.62, colores[i], 0.005)
    terminar("Perchero")

def expositor_armas():
    caja(0, 0.06, 0, 2.0, 0.06, 1.8, "Madera", 0)
    for z in (0.5, 0.95, 1.4):
        cilindro(-0.85, -0.02, z, 0.015, 0.08, "Metal", 6, eje="Y")
        cilindro(0.85, -0.02, z, 0.015, 0.08, "Metal", 6, eje="Y")
        caja(0, -0.05, z, 1.6, 0.04, 0.05, "MetalOscuro", 0)
        caja(-0.2, -0.05, z + 0.03, 1.1, 0.05, 0.07, "Negro", 0)
        caja(0.45, -0.05, z - 0.04, 0.12, 0.05, 0.14, "Negro", 0)
    terminar("ExpositorArmas")

def vitrina_mostrador():
    caja(0, 0, 0, 1.8, 0.6, 0.85, "MetalOscuro")
    caja(0, 0, 0.85, 1.8, 0.6, 0.03, "Blanco", 0)
    caja(0, 0, 0.88, 1.78, 0.58, 0.3, "Cristal", 0)
    caja(0, 0, 1.18, 1.8, 0.6, 0.02, "Cristal", 0)
    terminar("VitrinaMostrador")

# ═════════════════════════ TALLER ═════════════════════════
def banco_trabajo():
    caja(0, 0, 0.9, 2.0, 0.75, 0.06, "MaderaClara")
    for x in (-0.94, 0.94):
        for y in (-0.33, 0.33):
            caja(x, y, 0, 0.06, 0.06, 0.9, "MetalOscuro", 0)
    caja(0, 0, 0.15, 1.9, 0.7, 0.03, "MetalOscuro", 0)
    # Panel perforado con herramientas
    caja(0, 0.36, 0.96, 2.0, 0.03, 0.9, "Carton", 0)
    for i in range(7):
        caja(-0.75 + i * 0.25, 0.33, 1.25 + (i % 2) * 0.15, 0.04, 0.02, 0.35, "Metal" if i % 2 else "Rojo", 0)
    # Tornillo de banco
    caja(-0.75, -0.25, 0.96, 0.18, 0.2, 0.12, "Azul")
    caja(-0.75, -0.36, 0.99, 0.04, 0.12, 0.04, "Metal", 0)
    terminar("BancoTrabajo")

def caja_herramientas():
    caja(0, 0, 0, 0.6, 0.45, 0.9, "Rojo", 0.015)
    for i in range(4):
        caja(0, -0.23, 0.1 + i * 0.2, 0.52, 0.01, 0.15, "Rojo", 0)
        caja(0, -0.24, 0.17 + i * 0.2, 0.3, 0.02, 0.02, "Metal", 0)
    for x in (-0.22, 0.22):
        cilindro(x, 0.1, -0.0, 0.035, 0.05, "Goma", 8, eje="X")
    terminar("CajaHerramientas")

def gato_hidraulico():
    caja(0, 0, 0.04, 0.3, 0.9, 0.12, "Rojo")
    for x in (-0.13, 0.13):
        for y in (-0.38, 0.38):
            cilindro(x, y, 0.04, 0.04, 0.04, "Goma", 8, eje="X")
    o = caja(0, -0.25, 0.12, 0.08, 0.5, 0.06, "Rojo")
    o.rotation_euler[0] = math.radians(18)
    cilindro(0, 0.3, 0.16, 0.012, 0.7, "Metal", 6)
    terminar("GatoHidraulico")

def compresor():
    cilindro(0, 0, 0.18, 0.22, 0.9, "Rojo", 16, eje="X")
    caja(0, 0, 0.36, 0.4, 0.3, 0.25, "MetalOscuro")
    for x in (-0.3, 0.3):
        cilindro(x, 0, 0.0, 0.06, 0.05, "Goma", 8, eje="Y")
    terminar("Compresor")

def llave_inglesa():
    caja(0, 0, 0, 0.25, 0.03, 0.01, "Metal", 0)
    cilindro(0.14, 0, 0, 0.03, 0.012, "Metal", 8)
    terminar("LlaveInglesa")

# ═════════════════════════ OFICINAS / HOSPITAL / COMISARÍA / ESTACIÓN ═════════════════════════
def monitor():
    caja(0, 0, 0, 0.22, 0.16, 0.015, "MetalOscuro")
    caja(0, 0.03, 0.015, 0.04, 0.03, 0.18, "MetalOscuro", 0)
    caja(0, 0, 0.17, 0.52, 0.03, 0.32, "Negro")
    caja(0, -0.017, 0.19, 0.48, 0.005, 0.28, "AzulLuz", 0)
    caja(0, -0.15, 0, 0.42, 0.14, 0.02, "MetalOscuro", 0)
    terminar("Monitor")

def archivador():
    caja(0, 0, 0, 0.48, 0.62, 1.32, "Gris", 0.01)
    for i in range(4):
        caja(0, -0.315, 0.06 + i * 0.32, 0.42, 0.01, 0.27, "Gris", 0)
        caja(0, -0.325, 0.25 + i * 0.32, 0.12, 0.02, 0.025, "MetalOscuro", 0)
    terminar("Archivador")

def camilla():
    for x in (-0.85, 0.85):
        for y in (-0.3, 0.3):
            cilindro(x, y, 0.05, 0.02, 0.55, "Metal", 6)
            cilindro(x, y, 0.0, 0.05, 0.04, "Goma", 8, eje="X")
    caja(0, 0, 0.6, 1.95, 0.7, 0.06, "Metal")
    caja(0, 0, 0.66, 1.9, 0.66, 0.12, "Blanco", 0.03)
    caja(-0.75, 0, 0.78, 0.35, 0.5, 0.1, "Blanco", 0.04)
    caja(0.2, 0, 0.78, 1.2, 0.66, 0.03, "AzulLuz" if False else "Azul", 0)
    terminar("Camilla")

def tablon():
    caja(0, 0, 0, 1.4, 0.04, 0.9, "MaderaClara")
    caja(0, -0.02, 0.05, 1.3, 0.01, 0.8, "Carton", 0)
    colores = ["Blanco", "Amarillo", "Blanco", "Crema", "Blanco"]
    for i in range(5):
        caja(-0.45 + i * 0.22, -0.03, 0.3 + (i % 2) * 0.25, 0.18, 0.005, 0.25, colores[i], 0)
    terminar("Tablon")

def panel_horarios():
    caja(0, 0, 0, 2.4, 0.15, 1.0, "MetalOscuro")
    caja(0, -0.08, 0.08, 2.3, 0.01, 0.84, "Negro", 0)
    for i in range(6):
        caja(-0.55, -0.09, 0.15 + i * 0.13, 1.0, 0.005, 0.06, "Ambar", 0)
        caja(0.6, -0.09, 0.15 + i * 0.13, 0.35, 0.005, 0.06, "Ambar", 0)
    terminar("PanelHorarios")

def maquina_billetes():
    caja(0, 0, 0, 0.6, 0.45, 1.6, "Azul", 0.02)
    caja(0, -0.23, 0.95, 0.4, 0.01, 0.35, "AzulLuz", 0)
    caja(0, -0.23, 0.7, 0.3, 0.02, 0.15, "MetalOscuro", 0)
    caja(0, -0.24, 0.35, 0.2, 0.03, 0.05, "Negro", 0)
    terminar("MaquinaBilletes")

def dispensador_agua():
    caja(0, 0, 0, 0.32, 0.32, 1.0, "Blanco", 0.01)
    cilindro(0, 0, 1.0, 0.14, 0.42, "Cristal", 14)
    caja(0, -0.17, 0.65, 0.1, 0.04, 0.05, "Azul", 0)
    terminar("DispensadorAgua")

def carpetas():
    colores = ["Azul", "Rojo", "Verde", "Amarillo", "Negro", "Azul"]
    for i in range(6):
        caja(-0.15 + i * 0.06, 0, 0, 0.05, 0.25, 0.32, colores[i], 0.003)
    terminar("Carpetas")

PIEZAS = [pizarra, mesa_terraza, silla_terraza, neumatico, pila_neumaticos, bidon, buzon, cruz_hospital,
          luz_policia, persiana, macetero, toldo, banco_espera,
          cafetera, molinillo, taza, vitrina_bolleria, croissant, tarta, caja_registradora,
          lambda: botella("BotellaVerde", "Verde"), lambda: botella("BotellaAmbar", "Ambar"),
          botellero, servilletero, tirador_cerveza,
          estanteria_productos, maniqui, perchero, expositor_armas, vitrina_mostrador,
          banco_trabajo, caja_herramientas, gato_hidraulico, compresor, llave_inglesa,
          monitor, archivador, camilla, tablon, panel_horarios, maquina_billetes, dispensador_agua, carpetas]

def exportar(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    ruta = os.path.join(SALIDA, obj.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", path_mode="STRIP")

def construir_todo():
    limpiar()
    os.makedirs(SALIDA, exist_ok=True)
    hechas = []
    for i, f in enumerate(PIEZAS):
        obj = f()
        if obj is None:
            obj = bpy.context.active_object
        obj.location.x = (i % 9) * 3.2   # en el .blend quedan ordenadas en una cuadrícula
        obj.location.y = (i // 9) * 3.2
        hechas.append(obj)
    for obj in hechas:
        guardado = obj.location.copy()
        obj.location = (0, 0, 0)
        exportar(obj)
        obj.location = guardado
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(CARPETA, "LocalesWrongDay.blend"))
    return len(hechas)
