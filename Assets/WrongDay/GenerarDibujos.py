# Genera los dibujos "del hijo" (coleccionables) con trazo infantil: ceras sobre papel.
# Uso: python GenerarDibujos.py  (crea Resources/Coleccionables/dibujo_0.png ... dibujo_9.png)
import math, random, os
from PIL import Image, ImageDraw, ImageFilter

W, H = 768, 576
SALIDA = os.path.join(os.path.dirname(__file__), "..", "Resources", "Coleccionables")

CERAS = {
    "rojo": (205, 52, 45), "azul": (48, 92, 190), "verde": (64, 150, 70), "amarillo": (240, 196, 40),
    "naranja": (236, 130, 40), "marron": (120, 78, 45), "negro": (40, 38, 40), "rosa": (226, 120, 160),
    "morado": (120, 70, 160), "celeste": (110, 180, 225), "gris": (120, 120, 125),
}

def papel():
    img = Image.new("RGB", (W, H), (246, 241, 228))
    d = ImageDraw.Draw(img)
    r = random.Random(3)
    for _ in range(4000):  # grano del papel
        x, y = r.randrange(W), r.randrange(H)
        t = r.randint(-10, 6)
        d.point((x, y), fill=(246 + t, 241 + t, 228 + t))
    return img

def trazo(d, puntos, color, grosor=7, temblor=2.2, semilla=0):
    """Línea temblorosa, repasada dos veces, como una cera."""
    r = random.Random(semilla)
    c = CERAS[color]
    for pasada in range(2):
        prev = None
        for i in range(len(puntos) - 1):
            (x0, y0), (x1, y1) = puntos[i], puntos[i + 1]
            pasos = max(2, int(math.hypot(x1 - x0, y1 - y0) / 6))
            for k in range(pasos + 1):
                t = k / pasos
                x = x0 + (x1 - x0) * t + r.uniform(-temblor, temblor)
                y = y0 + (y1 - y0) * t + r.uniform(-temblor, temblor)
                if prev:
                    d.line([prev, (x, y)], fill=c, width=grosor - pasada * 2)
                prev = (x, y)

def circulo(d, cx, cy, rad, color, grosor=7, semilla=0, relleno=None):
    pts = []
    r = random.Random(semilla)
    for i in range(41):
        a = i / 40 * math.tau
        rr = rad * (1 + r.uniform(-.05, .05))
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    if relleno:
        rayar(d, pts, relleno, semilla)
    trazo(d, pts, color, grosor, 1.5, semilla)

def rayar(d, poligono, color, semilla=0, separacion=9):
    """Relleno a rayas en diagonal, como pinta un niño (sin salirse mucho)."""
    xs = [p[0] for p in poligono]; ys = [p[1] for p in poligono]
    mascara = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mascara).polygon(poligono, fill=255)
    capa = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dc = ImageDraw.Draw(capa)
    r = random.Random(semilla)
    c = CERAS[color] + (170,)
    for x in range(int(min(xs)) - 300, int(max(xs)) + 300, separacion):
        dc.line([(x + r.uniform(-3, 3), min(ys) - 10), (x - 220, max(ys) + 10)], fill=c, width=6)
    d._image.paste(capa, (0, 0), Image.composite(capa, Image.new("RGBA", (W, H)), mascara))

def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0)]

def sol(d, cx=650, cy=95):
    circulo(d, cx, cy, 48, "amarillo", 8, 5, relleno="amarillo")
    for i in range(10):
        a = i / 10 * math.tau
        trazo(d, [(cx + math.cos(a) * 62, cy + math.sin(a) * 62), (cx + math.cos(a) * 92, cy + math.sin(a) * 92)], "naranja", 6, 1.5, i)

def persona(d, x, y, alto, color, semilla, pelo="marron", brazos_arriba=False):
    cabeza = alto * .2
    circulo(d, x, y, cabeza, "negro", 5, semilla, relleno="rosa")
    trazo(d, [(x - cabeza * .9, y - cabeza * .5), (x, y - cabeza * 1.15), (x + cabeza * .9, y - cabeza * .5)], pelo, 8, 2, semilla)
    d.ellipse([x - 7, y - 4, x - 3, y], fill=CERAS["negro"]); d.ellipse([x + 3, y - 4, x + 7, y], fill=CERAS["negro"])
    trazo(d, [(x - 7, y + 7), (x, y + 11), (x + 7, y + 7)], "rojo", 4, .8, semilla)
    cuerpo = [(x, y + cabeza), (x - alto * .22, y + alto * .7), (x + alto * .22, y + alto * .7), (x, y + cabeza)]
    rayar(d, cuerpo, color, semilla)
    trazo(d, cuerpo, color, 6, 1.5, semilla)
    if brazos_arriba:
        trazo(d, [(x - alto * .08, y + alto * .35), (x - alto * .3, y + alto * .05)], "negro", 5, 1.5, semilla)
        trazo(d, [(x + alto * .08, y + alto * .35), (x + alto * .3, y + alto * .05)], "negro", 5, 1.5, semilla)
    else:
        trazo(d, [(x - alto * .1, y + alto * .35), (x - alto * .32, y + alto * .5)], "negro", 5, 1.5, semilla)
        trazo(d, [(x + alto * .1, y + alto * .35), (x + alto * .32, y + alto * .5)], "negro", 5, 1.5, semilla)
    trazo(d, [(x - alto * .1, y + alto * .7), (x - alto * .14, y + alto)], "negro", 5, 1.5, semilla)
    trazo(d, [(x + alto * .1, y + alto * .7), (x + alto * .14, y + alto)], "negro", 5, 1.5, semilla)

def casa(d, x, y, ancho, alto, color="rojo", semilla=0):
    rayar(d, rect(x, y, x + ancho, y + alto)[:4], "amarillo", semilla, 12)
    trazo(d, rect(x, y, x + ancho, y + alto), "marron", 7, 2, semilla)
    tejado = [(x - 20, y), (x + ancho / 2, y - alto * .6), (x + ancho + 20, y), (x - 20, y)]
    rayar(d, tejado, color, semilla)
    trazo(d, tejado, color, 7, 2, semilla)
    trazo(d, rect(x + ancho * .4, y + alto * .45, x + ancho * .6, y + alto), "marron", 6, 1.5, semilla)
    trazo(d, rect(x + ancho * .12, y + alto * .2, x + ancho * .3, y + alto * .4), "azul", 5, 1.5, semilla)
    trazo(d, rect(x + ancho * .7, y + alto * .2, x + ancho * .88, y + alto * .4), "azul", 5, 1.5, semilla)

def coche(d, x, y, largo, color="negro", semilla=0):
    cuerpo = [(x, y), (x + largo * .2, y - largo * .25), (x + largo * .7, y - largo * .25), (x + largo * .85, y), (x + largo, y), (x + largo, y + largo * .18), (x, y + largo * .18), (x, y)]
    rayar(d, cuerpo, color, semilla, 8)
    trazo(d, cuerpo, color, 7, 1.8, semilla)
    trazo(d, rect(x + largo * .27, y - largo * .2, x + largo * .62, y - largo * .03), "celeste", 5, 1.2, semilla)
    circulo(d, x + largo * .22, y + largo * .2, largo * .09, "negro", 7, semilla + 1, relleno="gris")
    circulo(d, x + largo * .78, y + largo * .2, largo * .09, "negro", 7, semilla + 2, relleno="gris")

def suelo(d, color="verde", y=470):
    trazo(d, [(10, y), (200, y - 8), (420, y + 6), (600, y - 4), (758, y + 3)], color, 9, 3, 99)
    for i in range(30):
        x = 20 + i * 25
        trazo(d, [(x, y + 2), (x + 4, y - 16)], color, 4, 1, i)

def letras(d, texto, x, y, color="azul", tam=40, semilla=0):
    """Letras de imprenta torcidas, hechas con trazos (sin fuente, como las de un niño)."""
    r = random.Random(semilla)
    from PIL import ImageFont
    try:
        f = ImageFont.truetype("C:/Windows/Fonts/comic.ttf", tam)
    except OSError:
        f = ImageFont.load_default()
    cx = x
    for ch in texto:
        capa = Image.new("RGBA", (tam * 2, tam * 2), (0, 0, 0, 0))
        ImageDraw.Draw(capa).text((tam // 2, tam // 3), ch, font=f, fill=CERAS[color] + (255,))
        capa = capa.rotate(r.uniform(-14, 14), resample=Image.BICUBIC)
        d._image.paste(capa, (int(cx - tam // 2), int(y + r.uniform(-5, 5) - tam // 3)), capa)
        cx += f.getlength(ch) * 1.05 + r.uniform(0, 3)

# ── Los diez dibujos ──
def dibujo_familia(d):
    sol(d); suelo(d); casa(d, 70, 250, 220, 200, "rojo", 1)
    persona(d, 380, 290, 180, "azul", 2); persona(d, 460, 300, 170, "rosa", 3, "negro")
    persona(d, 540, 350, 120, "verde", 4, "amarillo", True); persona(d, 610, 370, 100, "morado", 5, "marron")
    letras(d, "MI FAMILIA", 300, 60, "rojo", 46, 1)

def dibujo_coche_papa(d):
    sol(d, 110, 90); suelo(d, "gris", 430)
    coche(d, 200, 330, 380, "negro", 7)
    persona(d, 330, 220, 70, "azul", 8)
    letras(d, "PAPA CONDUCE", 230, 470, "azul", 44, 2)

def dibujo_futbol(d):
    suelo(d)
    trazo(d, rect(560, 230, 740, 470), "negro", 7, 2, 11)
    for i in range(6): trazo(d, [(560 + i * 30, 230), (560 + i * 30, 470)], "gris", 3, 1, i)
    persona(d, 240, 260, 190, "rojo", 12, "marron", True)
    circulo(d, 420, 440, 26, "negro", 5, 13, relleno="gris")
    letras(d, "GOOOL", 70, 70, "verde", 56, 3)

def dibujo_perro(d):
    sol(d); suelo(d)
    cuerpo = [(250, 330), (470, 330), (470, 420), (250, 420), (250, 330)]
    rayar(d, cuerpo[:4], "marron", 14); trazo(d, cuerpo, "marron", 7, 2, 14)
    circulo(d, 500, 310, 55, "marron", 7, 15, relleno="naranja")
    for x in (270, 330, 400, 450): trazo(d, [(x, 420), (x, 470)], "marron", 7, 1.5, x)
    trazo(d, [(250, 345), (200, 300)], "marron", 7, 2, 16)
    letras(d, "QUIERO UN PERRO", 150, 70, "morado", 44, 4)

def dibujo_noche(d):
    rayar(d, [(0, 0), (W, 0), (W, 380), (0, 380)], "azul", 17, 14)
    circulo(d, 620, 100, 50, "amarillo", 7, 18, relleno="amarillo")
    for i in range(14):
        x, y = 40 + i * 50, 40 + (i * 73) % 240
        trazo(d, [(x - 8, y), (x + 8, y)], "amarillo", 4, 1, i); trazo(d, [(x, y - 8), (x, y + 8)], "amarillo", 4, 1, i + 50)
    casa(d, 250, 300, 230, 170, "rojo", 19)
    letras(d, "BUENAS NOCHES PAPA", 120, 490, "negro", 40, 5)

def dibujo_playa(d):
    rayar(d, [(0, 330), (W, 330), (W, H), (0, H)], "celeste", 20, 10)
    rayar(d, [(0, 440), (W, 420), (W, H), (0, H)], "amarillo", 21, 10)
    sol(d, 130, 100)
    persona(d, 420, 300, 150, "naranja", 22, "marron", True); persona(d, 520, 320, 120, "verde", 23, "amarillo", True)
    letras(d, "EL VERANO", 330, 60, "naranja", 50, 6)

def dibujo_ciudad(d):
    for i, (x, alto, col) in enumerate([(30, 300, "gris"), (150, 380, "azul"), (290, 260, "naranja"), (400, 420, "morado"), (540, 330, "verde"), (650, 280, "rojo")]):
        pts = rect(x, 470 - alto, x + 100, 470)
        rayar(d, pts[:4], col, 30 + i, 14); trazo(d, pts, "negro", 6, 2, 30 + i)
        for v in range(3): trazo(d, rect(x + 20, 470 - alto + 30 + v * 70, x + 45, 470 - alto + 60 + v * 70), "amarillo", 4, 1, v)
    suelo(d, "gris", 475)
    letras(d, "MI CIUDAD", 230, 30, "negro", 48, 7)

def dibujo_mama(d):
    sol(d); suelo(d)
    for i, x in enumerate((90, 180, 600, 690)):
        trazo(d, [(x, 470), (x, 380)], "verde", 6, 1.5, i)
        circulo(d, x, 365, 22, "rojo", 6, 40 + i, relleno=["rojo", "rosa", "amarillo", "morado"][i])
    persona(d, 390, 230, 230, "rosa", 41, "negro")
    letras(d, "MAMA", 300, 60, "rosa", 60, 8)
    trazo(d, [(470, 120), (490, 100), (510, 120), (490, 145), (470, 120)], "rojo", 6, 1, 42)

def dibujo_cumple(d):
    tarta = [(240, 330), (530, 330), (530, 460), (240, 460), (240, 330)]
    rayar(d, tarta[:4], "rosa", 50); trazo(d, tarta, "marron", 7, 2, 50)
    for i in range(7):
        x = 270 + i * 40
        trazo(d, [(x, 330), (x, 270)], "azul", 6, 1, i)
        trazo(d, [(x, 262), (x - 6, 250), (x, 238), (x + 6, 250), (x, 262)], "naranja", 4, 1, i)
    letras(d, "7 AÑOS", 290, 90, "rojo", 60, 9)
    for i in range(12):
        circulo(d, 40 + i * 62, 500 + (i % 2) * 20, 9, ["rojo", "azul", "verde", "amarillo"][i % 4], 4, 60 + i)

def dibujo_vuelve(d):
    suelo(d)
    casa(d, 430, 260, 220, 210, "rojo", 70)
    persona(d, 160, 290, 180, "azul", 71)
    persona(d, 330, 340, 120, "verde", 72, "amarillo", True)
    trazo(d, [(230, 330), (290, 330)], "rojo", 6, 1, 73)
    letras(d, "VUELVE PRONTO", 140, 70, "azul", 50, 10)

DIBUJOS = [dibujo_familia, dibujo_coche_papa, dibujo_futbol, dibujo_perro, dibujo_noche,
           dibujo_playa, dibujo_ciudad, dibujo_mama, dibujo_cumple, dibujo_vuelve]

if __name__ == "__main__":
    os.makedirs(SALIDA, exist_ok=True)
    for i, funcion in enumerate(DIBUJOS):
        img = papel().convert("RGBA")
        d = ImageDraw.Draw(img)
        funcion(d)
        img = img.convert("RGB").filter(ImageFilter.SMOOTH)
        img.save(os.path.join(SALIDA, f"dibujo_{i}.png"))
    print("ok", len(DIBUJOS))
