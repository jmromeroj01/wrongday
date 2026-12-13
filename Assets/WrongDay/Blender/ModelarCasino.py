# Modelos low poly del casino clandestino de Wrong Day (sótano del Bar El Cruce).
# Reutiliza las ayudas de ModelarLocales.py (materiales WD_, caja, cilindro, toro, esfera, terminar).
# Uso en Blender: exec(open(ruta_de_este_archivo).read())
# Exporta un FBX por pieza a Assets/Resources/Casino/Modelos y guarda CasinoWrongDay.blend.
# Origen de cada pieza: en el suelo, centrada. Frente (donde se pone el jugador) mirando a -Y.
import os, bpy, math

AQUI = os.path.dirname(os.path.abspath(__file__)) if "__file__" in dir() else RUTA_BLENDER
exec(open(os.path.join(AQUI, "ModelarLocales.py"), encoding="utf-8").read().split("# ═════════════════════════ EXTERIOR")[0])
SALIDA = os.path.join(os.path.dirname(os.path.dirname(AQUI)), "Resources", "Casino", "Modelos")
COLORES.update({
    "Burdeos": (0.36, 0.05, 0.08), "BurdeosOscuro": (0.2, 0.03, 0.05), "Tapete": (0.06, 0.26, 0.15),
    "TapeteVIP": (0.18, 0.05, 0.12), "Oro": (0.83, 0.62, 0.24), "Nogal": (0.2, 0.11, 0.06),
    "Terciopelo": (0.28, 0.04, 0.07), "Marmol": (0.86, 0.84, 0.8), "Pantalla": (0.02, 0.03, 0.05),
    "LuzRoja": (1.0, 0.18, 0.12), "LuzAzul": (0.2, 0.5, 1.0), "LuzVerde": (0.25, 1.0, 0.45),
    "LuzOro": (1.0, 0.72, 0.3), "Carta": (0.96, 0.95, 0.9), "Dorso": (0.5, 0.08, 0.1),
})
EMISIVOS.update({"LuzRoja": 1.5, "LuzAzul": 1.5, "LuzVerde": 1.5, "LuzOro": 1.2})
# ModelarLocales solo pone emisión a los de EMISIVOS cuando crea el material: lo repasamos aquí
def material_casino(nombre):
    m = material(nombre)
    if nombre in EMISIVOS and EMISIVOS[nombre] > 0:
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        c = COLORES[nombre]
        bsdf.inputs["Emission Color"].default_value = (c[0], c[1], c[2], 1)
        bsdf.inputs["Emission Strength"].default_value = EMISIVOS[nombre]
    return m

# ═════════════════════════ TRAGAPERRAS ═════════════════════════
# Cuatro máquinas con la misma base (1,9 m) y distinto copete, color y luces.
# La "ventana" de los rodillos es un hueco negro a 1,15 m de altura: Unity pone delante los rodillos animados.
def tragaperras(nombre, cuerpo, luz, copete):
    caja(0, 0, 0, 0.72, 0.62, 0.12, "MetalOscuro", 0.01)                 # zócalo
    caja(0, 0.02, 0.12, 0.68, 0.56, 0.8, cuerpo, 0.02)                   # mueble inferior
    caja(0, -0.24, 0.12, 0.6, 0.06, 0.7, "Negro", 0.01)                  # frente inferior
    caja(0, -0.28, 0.3, 0.4, 0.02, 0.18, "Oro", 0.005)                   # bandeja de premios
    caja(0, 0.06, 0.92, 0.68, 0.48, 0.12, cuerpo, 0.02)                  # repisa de botones
    caja(0, -0.16, 0.98, 0.62, 0.22, 0.04, "Negro", 0.005, giro=0)       # panel inclinado
    for i, c in enumerate(("LuzRoja", "LuzOro", "LuzOro", "LuzVerde")):
        cilindro(-0.21 + i * 0.14, -0.2, 1.02, 0.035, 0.03, c, lados=12)  # botones
    caja(0, 0.08, 1.04, 0.68, 0.44, 0.62, cuerpo, 0.02)                  # cabina de la pantalla
    caja(0, -0.15, 1.1, 0.56, 0.02, 0.44, "Pantalla", 0.003)             # ventana de los rodillos
    caja(0, -0.16, 1.07, 0.6, 0.015, 0.03, "Oro", 0.003)                 # marco inferior
    caja(0, -0.16, 1.55, 0.6, 0.015, 0.03, "Oro", 0.003)                 # marco superior
    for x in (-0.3, 0.3):
        caja(x, -0.16, 1.07, 0.03, 0.015, 0.51, "Oro", 0.003)            # marco lateral
        caja(x * 1.13, -0.27, 0.14, 0.025, 0.025, 1.4, luz, 0)            # tiras de luz en las aristas delanteras
    if copete == "arco":
        cilindro(0, 0.08, 1.92, 0.34, 0.44, cuerpo, lados=24, eje="Y")
        cilindro(0, 0.0, 1.92, 0.3, 0.46, luz, lados=24, eje="Y", bevel=0)
    elif copete == "rombo":
        caja(0, 0.08, 1.66, 0.5, 0.3, 0.5, cuerpo, 0.02, giro=0)
        caja(0, -0.08, 1.75, 0.3, 0.02, 0.3, luz, 0)
    elif copete == "estrella":
        caja(0, 0.08, 1.66, 0.7, 0.4, 0.26, cuerpo, 0.02)
        for i in range(5):
            a = math.radians(i * 72)
            esfera(math.sin(a) * 0.22, -0.13, 1.79 + math.cos(a) * 0.08, 0.04, luz, sub=1)
    else:   # "pantalla": copete ancho con letrero luminoso
        caja(0, 0.08, 1.66, 0.74, 0.36, 0.3, cuerpo, 0.02)
        caja(0, -0.11, 1.7, 0.62, 0.02, 0.2, luz, 0)
    return terminar(nombre)

def palanca():
    # Va aparte para poder girarla: origen en el eje de giro
    cilindro(0, 0, 0, 0.03, 0.08, "Metal", lados=10, eje="X")
    caja(0.05, 0, 0, 0.025, 0.025, 0.32, "Metal", 0.005)
    esfera(0.05, 0, 0.34, 0.05, "LuzRoja", sub=2)
    return terminar("Palanca")

def taburete():
    cilindro(0, 0, 0, 0.22, 0.03, "MetalOscuro", lados=16)
    cilindro(0, 0, 0.03, 0.035, 0.6, "Metal", lados=10)
    toro(0, 0, 0.3, 0.17, 0.012, "Oro")
    cilindro(0, 0, 0.63, 0.2, 0.08, "Terciopelo", lados=20, bevel=0.02)
    return terminar("Taburete")

# ═════════════════════════ RULETA ═════════════════════════
def mesa_ruleta():
    # Mesa de 2,8 x 1,4 m. El cuenco de la rueda queda a la izquierda (x = -0,9), el paño a la derecha.
    for x in (-1.2, 1.2):
        for y in (-0.5, 0.5):
            cilindro(x, y, 0, 0.05, 0.72, "Nogal", lados=10)
    caja(0, 0, 0.72, 2.8, 1.4, 0.08, "Nogal", 0.02)                      # tablero
    caja(0.35, 0, 0.8, 1.9, 1.2, 0.012, "Tapete", 0)                     # paño
    # Rejilla de números (3 filas x 12 columnas) en rojo y negro sobre el paño, y el 0 en verde
    for col in range(12):
        for fila in range(3):
            n = col * 3 + fila + 1
            rojos = (1,3,5,7,9,12,14,16,18,19,21,23,25,27,30,32,34,36)
            caja(-0.4 + col * 0.12, -0.13 + fila * 0.13, 0.812, 0.1, 0.11, 0.003, "Rojo" if n in rojos else "Negro", 0)
    caja(-0.52, 0, 0.812, 0.1, 0.37, 0.003, "Verde", 0)
    for i, c in enumerate(("Rojo", "Negro")):                           # casillas de color grandes
        caja(0.2 + i * 0.4, -0.38, 0.812, 0.36, 0.14, 0.003, c, 0)
    caja(0.35, 0.36, 0.812, 1.5, 0.1, 0.003, "Oro", 0)                   # franja de apuestas sencillas
    # Borde acolchado y cuenco
    for y in (-0.7, 0.7):
        caja(0, y, 0.78, 2.8, 0.08, 0.06, "Terciopelo", 0.02)
    cilindro(-0.9, 0, 0.8, 0.46, 0.06, "Nogal", lados=32)
    return terminar("MesaRuleta")

def cuenco_ruleta():
    # El aro fijo alrededor de la rueda (la rueda gira dentro)
    toro(0, 0, 0.05, 0.4, 0.05, "Nogal", lados=32)
    cilindro(0, 0, 0, 0.42, 0.04, "Nogal", lados=32)
    for i in range(8):                                                   # deflectores dorados
        a = math.radians(i * 45)
        caja(math.sin(a) * 0.37, math.cos(a) * 0.37, 0.07, 0.02, 0.04, 0.015, "Oro", 0, giro=-i * 45)
    return terminar("CuencoRuleta")

def rueda_ruleta():
    # Plato giratorio. Las 37 casillas de colores y los números los pone Unity encima,
    # para que la casilla que marca la bola sea exactamente la del resultado.
    cilindro(0, 0, 0, 0.34, 0.03, "Nogal", lados=37)
    cilindro(0, 0, 0.03, 0.2, 0.025, "Oro", lados=24)
    cilindro(0, 0, 0.055, 0.05, 0.08, "Oro", lados=12, r2=0.02)           # torreta central
    for i in range(4):
        a = math.radians(i * 90)
        caja(math.sin(a) * 0.06, math.cos(a) * 0.06, 0.11, 0.015, 0.12, 0.015, "Oro", 0, giro=-i * 90)
    return terminar("RuedaRuleta")

# ═════════════════════════ BLACKJACK, PÓKER Y DADOS ═════════════════════════
def mesa_blackjack():
    # Media luna de 2,2 m. El crupier se pone en el lado recto (+Y), los jugadores en el curvo (-Y).
    cilindro(0, 0, 0, 0.25, 0.72, "Nogal", lados=12)
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=1.1, depth=0.08, location=(0, 0, 0.76))
    o = bpy.context.active_object
    _poner(o, "Nogal", 0.01)
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=1.0, depth=0.012, location=(0, 0, 0.806))
    _poner(bpy.context.active_object, "Tapete", 0)
    toro(0, 0, 0.8, 1.06, 0.05, "Terciopelo", lados=40)
    for i in range(5):                                                   # casillas de apuesta
        a = math.radians(-60 + i * 30)
        caja(math.sin(a) * 0.62, -math.cos(a) * 0.62, 0.812, 0.16, 0.22, 0.002, "Oro", 0, giro=-math.degrees(a))
    caja(0, 0.06, 0.812, 0.5, 0.18, 0.04, "MetalOscuro", 0.005)          # bandeja de fichas
    caja(0.5, 0.0, 0.812, 0.16, 0.24, 0.12, "Nogal", 0.01)               # zapato de cartas
    return terminar("MesaBlackjack")

def mesa_poker():
    # Ovalada, para la sala VIP
    cilindro(0, 0, 0, 0.3, 0.72, "Nogal", lados=12)
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=1, depth=0.08, location=(0, 0, 0.76))
    o = bpy.context.active_object; o.scale = (1.4, 0.8, 1); bpy.ops.object.transform_apply(scale=True)
    _poner(o, "Nogal", 0.01)
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.88, depth=0.012, location=(0, 0, 0.806))
    o = bpy.context.active_object; o.scale = (1.4, 0.8, 1); bpy.ops.object.transform_apply(scale=True)
    _poner(o, "TapeteVIP", 0)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.97, minor_radius=0.06, major_segments=40, minor_segments=8, location=(0, 0, 0.8))
    o = bpy.context.active_object; o.scale = (1.4, 0.8, 1); bpy.ops.object.transform_apply(scale=True)
    _poner(o, "Cuero" if "Cuero" in COLORES else "Terciopelo", 0)
    return terminar("MesaPoker")

def mesa_dados():
    # Mesa de dados con barandilla alta y paño verde
    caja(0, 0, 0, 2.4, 1.2, 0.72, "Nogal", 0.02)
    caja(0, 0, 0.72, 2.2, 1.0, 0.02, "Tapete", 0)
    for y in (-0.55, 0.55):
        caja(0, y, 0.72, 2.4, 0.1, 0.26, "Nogal", 0.02)
        caja(0, y, 0.98, 2.4, 0.12, 0.03, "Terciopelo", 0.01)
    for x in (-1.15, 1.15):
        caja(x, 0, 0.72, 0.1, 1.2, 0.26, "Nogal", 0.02)
    caja(0.6, 0, 0.742, 0.5, 0.6, 0.002, "Oro", 0)                       # zona "ALTO"
    caja(-0.6, 0, 0.742, 0.5, 0.6, 0.002, "Rojo", 0)                     # zona "BAJO"
    return terminar("MesaDados")

def carta():
    caja(0, 0, 0, 0.063, 0.088, 0.0015, "Carta", 0)
    caja(0, 0, 0, 0.055, 0.08, 0.0003, "Dorso", 0)                       # dorso, debajo
    return terminar("Carta")

def ficha():
    cilindro(0, 0, 0, 0.02, 0.004, "Rojo", lados=16, bevel=0.0008)
    cilindro(0, 0, 0.0039, 0.013, 0.0003, "Carta", lados=16, bevel=0)
    return terminar("Ficha")

def dado():
    caja(0, 0, 0, 0.018, 0.018, 0.018, "Carta", 0.003)
    return terminar("Dado")

# ═════════════════════════ MOBILIARIO Y ARQUITECTURA ═════════════════════════
def barra_casino():
    caja(0, 0, 0, 4.0, 0.7, 1.05, "Nogal", 0.02)
    caja(0, -0.05, 1.05, 4.1, 0.85, 0.05, "Marmol", 0.01)
    for i in range(8):
        caja(-1.75 + i * 0.5, -0.36, 0.1, 0.42, 0.02, 0.85, "BurdeosOscuro", 0.01)
    caja(0, -0.38, 0.12, 4.0, 0.04, 0.04, "Oro", 0.005)                   # reposapiés
    return terminar("BarraCasino")

def botellero_casino():
    caja(0, 0, 0, 3.6, 0.35, 2.4, "Nogal", 0.02)
    for fila in range(3):
        caja(0, -0.04, 0.7 + fila * 0.55, 3.4, 0.3, 0.03, "Oro", 0)
        for i in range(14):
            c = ("Verde", "Ambar", "Rojo", "Cristal")[(i + fila) % 4]
            cilindro(-1.6 + i * 0.245, -0.08, 0.73 + fila * 0.55, 0.035, 0.26, c, lados=8, bevel=0)
            cilindro(-1.6 + i * 0.245, -0.08, 0.99 + fila * 0.55, 0.012, 0.07, c, lados=6, bevel=0)
    caja(0, -0.17, 2.2, 3.4, 0.02, 0.08, "LuzOro", 0)                     # tira de luz
    return terminar("BotelleroCasino")

def sofa_chester():
    caja(0, 0, 0, 2.0, 0.85, 0.42, "Terciopelo", 0.04)
    caja(0, 0.33, 0.42, 2.0, 0.2, 0.42, "Terciopelo", 0.06)
    for x in (-0.95, 0.95):
        caja(x, 0, 0.42, 0.18, 0.85, 0.25, "Terciopelo", 0.06)
    for i in range(6):
        esfera(-0.75 + i * 0.3, 0.23, 0.68, 0.015, "Oro", sub=1)          # botones capitoné
    for x in (-0.9, 0.9):
        for y in (-0.35, 0.35):
            cilindro(x, y, -0.08, 0.03, 0.08, "Oro", lados=8)
    return terminar("SofaChester")

def mesa_baja():
    cilindro(0, 0, 0, 0.06, 0.42, "Oro", lados=10)
    cilindro(0, 0, 0.42, 0.45, 0.04, "Marmol", lados=24)
    cilindro(0, 0, 0, 0.25, 0.03, "Oro", lados=16)
    return terminar("MesaBaja")

def lampara_mesa_juego():
    # Lámpara colgante larga sobre las mesas: pantalla verde con luz cálida debajo
    caja(0, 0, 0, 1.4, 0.36, 0.16, "Verde", 0.02)
    caja(0, 0, -0.005, 1.3, 0.3, 0.01, "LuzOro", 0)
    for x in (-0.5, 0.5):
        cilindro(x, 0, 0.16, 0.006, 0.9, "Oro", lados=6)
    return terminar("LamparaMesaJuego")

def arana():
    cilindro(0, 0, 0, 0.01, 0.6, "Oro", lados=6)
    toro(0, 0, -0.05, 0.45, 0.025, "Oro", lados=24)
    toro(0, 0, 0.12, 0.28, 0.02, "Oro", lados=20)
    for i in range(10):
        a = math.radians(i * 36)
        cilindro(math.sin(a) * 0.45, math.cos(a) * 0.45, -0.05, 0.015, 0.08, "Carta", lados=6)
        esfera(math.sin(a) * 0.45, math.cos(a) * 0.45, 0.06, 0.025, "LuzOro", sub=1)
    for i in range(16):
        a = math.radians(i * 22.5)
        esfera(math.sin(a) * 0.36, math.cos(a) * 0.36, -0.14 - (i % 3) * 0.05, 0.018, "Cristal", sub=1)
    return terminar("Arana")

def columna():
    caja(0, 0, 0, 0.6, 0.6, 0.2, "Marmol", 0.02)
    cilindro(0, 0, 0.2, 0.22, 3.1, "Marmol", lados=16)
    toro(0, 0, 0.25, 0.23, 0.03, "Oro", lados=16)
    toro(0, 0, 3.25, 0.23, 0.03, "Oro", lados=16)
    caja(0, 0, 3.3, 0.6, 0.6, 0.2, "Marmol", 0.02)
    return terminar("Columna")

def panel_pared():
    # Módulo de pared de 2 m: zócalo de madera con molduras, tela burdeos arriba y aplique
    caja(0, 0, 0, 2.0, 0.06, 0.12, "Nogal", 0.005)                       # rodapié
    caja(0, 0.01, 0.12, 2.0, 0.05, 1.0, "Nogal", 0.01)                   # zócalo
    caja(0, -0.02, 1.12, 2.0, 0.08, 0.05, "Oro", 0.005)                  # moldura dorada
    for x in (-0.5, 0.5):
        caja(x, -0.016, 0.25, 0.8, 0.01, 0.75, "BurdeosOscuro", 0.004)    # cuarterones
    caja(0, 0.02, 1.17, 2.0, 0.03, 2.3, "Burdeos", 0)                    # tela
    caja(0, -0.02, 3.4, 2.0, 0.1, 0.12, "Nogal", 0.01)                   # cornisa
    cilindro(0, -0.06, 2.1, 0.06, 0.16, "Oro", lados=8)                  # aplique
    esfera(0, -0.1, 2.3, 0.06, "LuzOro", sub=1)
    return terminar("PanelPared")

def mostrador_recepcion():
    caja(0, 0, 0, 2.4, 0.6, 1.1, "Nogal", 0.02)
    caja(0, -0.02, 1.1, 2.5, 0.7, 0.05, "Marmol", 0.01)
    caja(0, -0.31, 0.3, 2.2, 0.02, 0.6, "Burdeos", 0)
    caja(0, -0.32, 0.55, 0.5, 0.01, 0.12, "Oro", 0)
    return terminar("MostradorRecepcion")

def poste_cordon():
    cilindro(0, 0, 0, 0.16, 0.03, "Oro", lados=16)
    cilindro(0, 0, 0.03, 0.025, 0.9, "Oro", lados=10)
    esfera(0, 0, 0.96, 0.04, "Oro", sub=1)
    return terminar("PosteCordon")

def cortina():
    for i in range(9):
        caja(-0.8 + i * 0.2, (i % 2) * 0.05, 0, 0.2, 0.06, 3.3, "Terciopelo", 0.02)
    cilindro(0, 0.0, 3.35, 0.03, 2.0, "Oro", lados=8, eje="X")
    return terminar("Cortina")

def planta_alta():
    cilindro(0, 0, 0, 0.25, 0.5, "Negro", lados=12, r2=0.3)
    cilindro(0, 0, 0.5, 0.03, 0.8, "Tierra", lados=6)
    for i in range(7):
        a = math.radians(i * 51)
        esfera(math.sin(a) * 0.2, math.cos(a) * 0.2, 1.1 + (i % 3) * 0.2, 0.22, "Planta", sub=1, escala=(1, 1, 1.4))
    return terminar("PlantaAlta")

def puerta_casino():
    # Puerta doble acolchada con marco dorado (decorativa: la salida es una zona de interacción)
    caja(0, 0, 0, 2.2, 0.2, 0.1, "Oro", 0.01)
    for x in (-1.05, 1.05):
        caja(x, 0, 0, 0.1, 0.2, 2.8, "Oro", 0.01)
    caja(0, 0, 2.7, 2.2, 0.2, 0.15, "Oro", 0.01)
    for x in (-0.5, 0.5):
        caja(x, 0.02, 0.05, 0.98, 0.08, 2.6, "Terciopelo", 0.03)
        for f in range(4):
            for c in range(3):
                esfera(x - 0.3 + c * 0.3, -0.03, 0.4 + f * 0.6, 0.02, "Oro", sub=1)
        cilindro(x * 0.2, -0.05, 1.2, 0.015, 0.5, "Oro", lados=8)
    return terminar("PuertaCasino")

def caja_fuerte_cajero():
    # Ventanilla de la caja (cambio de fichas)
    caja(0, 0, 0, 2.0, 0.6, 1.1, "Nogal", 0.02)
    caja(0, 0, 1.1, 2.0, 0.6, 0.05, "Marmol", 0.01)
    for x in (-0.95, -0.3, 0.3, 0.95):
        cilindro(x, -0.2, 1.15, 0.012, 1.0, "Oro", lados=6)
    caja(0, -0.2, 2.15, 2.0, 0.06, 0.08, "Oro", 0.005)
    return terminar("VentanillaCaja")

PIEZAS = [
    lambda: tragaperras("TragaperrasFrutas", "Burdeos", "LuzOro", "arco"),
    lambda: tragaperras("TragaperrasDiamantes", "Negro", "LuzAzul", "rombo"),
    lambda: tragaperras("TragaperrasEstrellas", "Azul", "LuzOro", "estrella"),
    lambda: tragaperras("TragaperrasAvenida", "MetalOscuro", "LuzRoja", "pantalla"),
    palanca, taburete, mesa_ruleta, cuenco_ruleta, rueda_ruleta, mesa_blackjack, mesa_poker, mesa_dados,
    carta, ficha, dado, barra_casino, botellero_casino, sofa_chester, mesa_baja, lampara_mesa_juego,
    arana, columna, panel_pared, mostrador_recepcion, poste_cordon, cortina, planta_alta, puerta_casino,
    caja_fuerte_cajero,
]

def exportar(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    ruta = os.path.join(SALIDA, obj.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", path_mode="STRIP")

def construir_casino():
    limpiar()
    os.makedirs(SALIDA, exist_ok=True)
    for nombre in EMISIVOS:
        if nombre in COLORES:
            material_casino(nombre)
    hechas = []
    for i, f in enumerate(PIEZAS):
        obj = f()
        obj.location.x = (i % 8) * 3.5
        obj.location.y = (i // 8) * 3.5
        hechas.append(obj)
    for obj in hechas:
        guardado = obj.location.copy()
        obj.location = (0, 0, 0)
        exportar(obj)
        obj.location = guardado
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AQUI, "CasinoWrongDay.blend"))
    return len(hechas)

print("Piezas del casino:", construir_casino())
