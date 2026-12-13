# Objetos de utilería para las cinemáticas (documentos del banco, carpetas, maletín...).
# Reutiliza las ayudas de ModelarLocales.py (materiales WD_ compartidos, caja, cilindro, terminar, exportar).
# Uso en Blender: exec(open(ruta_de_este_archivo).read())
# Exporta a Assets/Resources/Cinematicas/Utileria y guarda UtileriaCinematicas.blend.
# Origen de cada pieza: en la base, centrada. Frente a -Y.
import os, bpy

AQUI = os.path.dirname(os.path.abspath(__file__)) if "__file__" in dir() else RUTA_BLENDER
exec(open(os.path.join(AQUI, "ModelarLocales.py"), encoding="utf-8").read().split("# ═════════════════════════ EXTERIOR")[0])
SALIDA = os.path.join(os.path.dirname(os.path.dirname(AQUI)), "Resources", "Cinematicas", "Utileria")
COLORES.update({"Papel": (0.95, 0.93, 0.86), "Tinta": (0.1, 0.12, 0.16), "CartonOscuro": (0.42, 0.26, 0.14),
                "Sello": (0.72, 0.12, 0.12), "Cuero": (0.2, 0.11, 0.06), "Laton": (0.78, 0.6, 0.25)})

# Carpeta de archivo SIN la tapa (la tapa va aparte para poder abrirla en la escena)
def carpeta_base():
    caja(0, 0, 0, 0.35, 0.263, 0.004, "CartonOscuro", 0.002)        # contraportada
    for i in range(6):                                              # hojas, un poco desordenadas
        caja(0.004 * (i % 3) - 0.004, 0.002 * (i % 2), 0.004 + i * 0.0035, 0.31, 0.232, 0.003, "Papel", 0, giro=(i - 3) * 0.6)
    caja(-0.172, 0, 0, 0.012, 0.263, 0.03, "CartonOscuro", 0.002)   # lomo
    caja(0.1, -0.11, 0.004, 0.05, 0.03, 0.022, "Rojo", 0)           # pestaña de separador
    return terminar("CarpetaBase")

# Tapa: el origen está en la bisagra (borde izquierdo), para girarla sobre él
def carpeta_tapa():
    caja(0.175, 0, 0, 0.35, 0.263, 0.004, "CartonOscuro", 0.002)
    caja(0.2, 0.03, 0.004, 0.17, 0.07, 0.001, "Papel", 0)           # etiqueta
    for i in range(2):
        caja(0.2, 0.04 - i * 0.02, 0.005, 0.13 - i * 0.04, 0.006, 0.0006, "Tinta", 0)
    caja(0.31, 0, 0.004, 0.02, 0.05, 0.002, "Laton", 0)             # cierre
    return terminar("CarpetaTapa")

# Ficha de archivo: cartulina con cabecera, líneas, firma y sello (el texto legible lo pone Unity)
def ficha():
    caja(0, 0, 0, 0.175, 0.12, 0.002, "Papel", 0)
    caja(0, 0.047, 0.002, 0.165, 0.018, 0.0005, "Azul", 0)          # cabecera
    # (las líneas de texto las pone Unity con un TextMesh legible, aquí solo sello y firma)
    cilindro(0.055, -0.03, 0.002, 0.018, 0.0006, "Sello", 20, 0)
    caja(0.05, -0.048, 0.002, 0.05, 0.002, 0.0004, "Tinta", 0, giro=8)  # firma
    return terminar("FichaArchivo")

def folio():
    caja(0, 0, 0, 0.21, 0.297, 0.001, "Papel", 0)
    caja(0, 0.12, 0.001, 0.15, 0.012, 0.0004, "Tinta", 0)
    for i in range(12):
        caja(-0.005, 0.09 - i * 0.017, 0.001, 0.17 - (i % 4) * 0.02, 0.003, 0.0003, "Tinta", 0)
    return terminar("Folio")

def sobre():
    caja(0, 0, 0, 0.23, 0.12, 0.006, "Carton", 0.001)
    bpy.ops.mesh.primitive_cone_add(vertices=3, radius1=0.13, depth=0.001, location=(0, 0.02, 0.0065))
    o = bpy.context.active_object
    o.scale = (1, 0.45, 1)
    o.rotation_euler[2] = 3.14159
    bpy.ops.object.transform_apply(scale=True, rotation=True)
    _poner(o, "Carton", 0)
    return terminar("Sobre")

def maletin():
    caja(0, 0, 0, 0.46, 0.12, 0.33, "Cuero", 0.012)
    caja(0, 0, 0.33, 0.47, 0.125, 0.012, "MetalOscuro", 0.003)       # junta
    for x in (-0.15, 0.15):
        caja(x, -0.062, 0.29, 0.04, 0.008, 0.03, "Laton", 0.002)     # cierres
        caja(x * 0.5, 0, 0.34, 0.02, 0.025, 0.05, "Negro", 0.004)    # pies del asa
    caja(0, 0, 0.385, 0.18, 0.025, 0.02, "Negro", 0.006)             # asa
    return terminar("Maletin")

def boligrafo():
    cilindro(0, 0, 0.005, 0.005, 0.14, "Tinta", 10, 0, eje="X")
    cilindro(0.075, 0, 0.005, 0.0055, 0.012, "Laton", 10, 0, eje="X")
    return terminar("Boligrafo")

def sello():
    cilindro(0, 0, 0, 0.022, 0.02, "Negro", 16, 0.002)
    cilindro(0, 0, 0.02, 0.01, 0.06, "Madera", 12, 0.002)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.018, location=(0, 0, 0.09))
    _poner(bpy.context.active_object, "Madera", 0)
    return terminar("Sello")

def construir_utileria():
    limpiar()
    os.makedirs(SALIDA, exist_ok=True)
    hechas = []
    for i, f in enumerate([carpeta_base, carpeta_tapa, ficha, folio, sobre, maletin, boligrafo, sello]):
        obj = f()
        obj.location.x = i * 0.7
        hechas.append(obj)
    global exportar_destino
    for obj in hechas:
        guardado = obj.location.copy()
        obj.location = (0, 0, 0)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.fbx(filepath=os.path.join(SALIDA, obj.name + ".fbx"), use_selection=True,
                                 apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                                 bake_space_transform=True, mesh_smooth_type="FACE", path_mode="STRIP")
        obj.location = guardado
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AQUI, "UtileriaCinematicas.blend"))
    return len(hechas)

print("piezas:", construir_utileria())
