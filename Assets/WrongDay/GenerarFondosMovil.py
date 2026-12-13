# Genera los fondos del móvil de Wrong Day: app de mensajería propia "Recados" (sin marcas reales)
import sys
from PIL import Image, ImageDraw, ImageFont
F = sys.argv[1]  # carpeta de fuentes
OUT = sys.argv[2]
W, H = 1024, 1536
TINTA = (22, 23, 27); TINTA2 = (34, 35, 40); AMBAR = (217, 163, 77)
HUESO = (244, 240, 231); HUESO2 = (234, 228, 215); GRIS = (120, 118, 112); BARRA = (254, 253, 253)
cond = lambda s: ImageFont.truetype(F + "/BarlowCondensed-SemiBold.ttf", s)
med = lambda s: ImageFont.truetype(F + "/Barlow-Medium.ttf", s)
SS = 2  # supersampling para bordes suaves

def marco(fondo_pantalla):
    im = Image.new("RGBA", (W*SS, H*SS), (0, 0, 0, 255))
    d = ImageDraw.Draw(im)
    s = lambda v: [int(x*SS) for x in v]
    # carcasa grafito y pantalla
    d.rounded_rectangle(s((112, 40, 912, 1496)), radius=118*SS, fill=(48, 49, 54))
    d.rounded_rectangle(s((118, 46, 906, 1490)), radius=112*SS, fill=(14, 14, 16))
    d.rounded_rectangle(s((160, 78, 866, 1450)), radius=76*SS, fill=fondo_pantalla)
    # botones laterales
    for y0, y1 in ((270, 330), (370, 470), (505, 605)):
        d.rounded_rectangle(s((106, y0, 112, y1)), radius=3*SS, fill=(60, 61, 66))
    d.rounded_rectangle(s((912, 420, 918, 580)), radius=3*SS, fill=(60, 61, 66))
    return im, d, s

def barra_estado(d, s, color):
    # cámara en un agujero, hora y batería: simple y propia
    d.ellipse(s((500, 92, 524, 116)), fill=(8, 8, 10))
    # sin hora fija: el móvil muestra la hora real del juego por código
    d.rounded_rectangle(s((790, 98, 834, 118)), radius=5*SS, outline=color, width=2*SS)
    d.rectangle(s((794, 102, 822, 114)), fill=color)
    for i in range(4):
        d.rectangle(s((740+i*10, 114-i*6, 746+i*10, 118)), fill=color)

def icono(d, s, tipo, cx, cy, col, on):
    # iconos dibujados a mano con formas simples: bocadillo, persona, grupo, teléfono
    relleno = AMBAR if on else None
    if tipo == 0:
        d.rounded_rectangle(s((cx-26, cy-18, cx+26, cy+16)), radius=10*SS, fill=relleno, outline=col, width=4*SS)
        d.polygon(s((cx-14, cy+14, cx-20, cy+26, cx-2, cy+15)), fill=col)
    elif tipo == 1:
        d.ellipse(s((cx-10, cy-22, cx+10, cy-2)), outline=col, width=4*SS)
        d.arc(s((cx-22, cy, cx+22, cy+36)), 180, 360, fill=col, width=4*SS)
    elif tipo == 2:
        for dx in (-13, 13):
            d.ellipse(s((cx+dx-9, cy-20, cx+dx+9, cy-2)), outline=col, width=4*SS)
            d.arc(s((cx+dx-18, cy, cx+dx+18, cy+32)), 180, 360, fill=col, width=4*SS)
    else:
        d.arc(s((cx-22, cy-22, cx+22, cy+22)), 100, 260, fill=col, width=7*SS)
        d.rounded_rectangle(s((cx-14, cy-24, cx-2, cy-14)), radius=3*SS, fill=col)
        d.rounded_rectangle(s((cx-14, cy+14, cx-2, cy+24)), radius=3*SS, fill=col)

def chats():
    im, d, s = marco(HUESO)
    # cabecera tinta
    d.rounded_rectangle(s((160, 78, 866, 334)), radius=76*SS, fill=TINTA)
    d.rectangle(s((160, 200, 866, 334)), fill=TINTA)
    barra_estado(d, s, HUESO)
    d.text((192*SS, 160*SS), "Recados", font=cond(64*SS), fill=HUESO)
    d.rectangle(s((194, 236, 238, 239)), fill=AMBAR)
    # lupa
    d.ellipse(s((712, 178, 748, 214)), outline=HUESO, width=4*SS)
    d.line(s((744, 210, 762, 228)), fill=HUESO, width=5*SS)
    # pestañas
    for x, t, on in ((200, "CHATS", True), (420, "ESTADOS", False), (650, "LLAMADAS", False)):
        col = HUESO if on else (150, 148, 140)
        d.text((x*SS, 268*SS), t, font=cond(32*SS), fill=col)
        if on: d.rectangle(s((x, 322, x+90, 326)), fill=AMBAR)
    # barra inferior
    d.rectangle(s((160, 1294, 866, 1296)), fill=(222, 215, 200))
    nav = (("Chats", True), ("Contactos", False), ("Grupos", False), ("Llamadas", False))
    for i, (t, on) in enumerate(nav):
        cx = 245 + i*178
        col = TINTA if on else GRIS
        icono(d, s, i, cx, 1337, col, on)
        w = d.textlength(t, font=med(26*SS))
        d.text((cx*SS - w/2, 1368*SS), t, font=med(26*SS), fill=col)
    # botón de nuevo recado
    d.ellipse(s((740, 1168, 844, 1272)), fill=TINTA)
    d.line(s((792, 1196, 792, 1244)), fill=AMBAR, width=6*SS)
    d.line(s((768, 1220, 816, 1220)), fill=AMBAR, width=6*SS)
    return im.resize((W, H), Image.LANCZOS)

def chat():
    im, d, s = marco(HUESO2)
    # fondo del chat: plano de calles muy suave (la ciudad), en vez de dibujitos
    capa = Image.new("RGBA", im.size, (0, 0, 0, 0))
    dc = ImageDraw.Draw(capa)
    for x in range(60, 900, 88):
        dc.line(s((x, 258, x+180, 1320)), fill=(224, 216, 200, 255), width=3*SS)
    for y in range(300, 1400, 120):
        dc.line(s((100, y, 900, y-60)), fill=(224, 216, 200, 255), width=2*SS)
    mascara = Image.new("L", im.size, 0)
    ImageDraw.Draw(mascara).rounded_rectangle(s((160, 258, 866, 1450)), radius=76*SS, fill=255)
    ImageDraw.Draw(mascara).rectangle(s((160, 258, 866, 1300)), fill=255)
    im.paste(capa, (0, 0), Image.composite(capa.split()[3], Image.new("L", im.size, 0), mascara))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(s((160, 78, 866, 258)), radius=76*SS, fill=TINTA)
    d.rectangle(s((160, 190, 866, 258)), fill=TINTA)
    barra_estado(d, s, HUESO)
    # flecha atrás y círculo del contacto
    d.line(s((186, 200, 214, 200)), fill=HUESO, width=5*SS)
    d.line(s((186, 200, 200, 186)), fill=HUESO, width=5*SS)
    d.line(s((186, 200, 200, 214)), fill=HUESO, width=5*SS)
    d.ellipse(s((230, 162, 306, 238)), fill=(244, 240, 231))
    # teléfono y menú (dibujados con líneas simples)
    d.rounded_rectangle(s((732, 184, 756, 220)), radius=5*SS, outline=HUESO, width=4*SS)
    for k in range(3): d.ellipse(s((822, 182+k*14, 830, 190+k*14)), fill=HUESO)
    # barra de escribir y botón enviar ámbar
    d.rounded_rectangle(s((177, 1321, 754, 1406)), radius=42*SS, fill=BARRA)
    d.text((268*SS, 1344*SS), "Escribe un mensaje", font=med(32*SS), fill=(150, 146, 138))
    d.ellipse(s((766, 1321, 851, 1406)), fill=AMBAR)
    d.polygon(s((792, 1344, 832, 1363, 792, 1382, 798, 1363)), fill=TINTA)
    return im.resize((W, H), Image.LANCZOS)

chats().convert("RGB").save(OUT + "/movil_chats.png")
chat().convert("RGB").save(OUT + "/movil_chat.png")
print("ok")
