using System.Collections.Generic;
using UnityEngine;

// Guía de estilo de la interfaz de Wrong Day (todo lo que se dibuja con OnGUI durante la partida).
// La idea: la "hoja de servicio" de un chófer. Tinta oscura, papel hueso y un único acento,
// el ámbar de las farolas. Sin cajas por todas partes: texto con sombra, líneas finas y aire.
// El menú principal NO usa esto (se queda tal cual lo diseñó el equipo).
public static class EstiloWD
{
    // ---------- PALETA ----------
    public static readonly Color Tinta = new Color(.055f, .058f, .068f, 1f);      // fondo de paneles
    public static readonly Color TintaSuave = new Color(.10f, .105f, .12f, 1f);   // filas, teclas
    public static readonly Color Papel = new Color(.93f, .90f, .84f, 1f);         // texto principal
    public static readonly Color PapelApagado = new Color(.93f, .90f, .84f, .58f); // texto secundario
    public static readonly Color Ambar = new Color(.85f, .64f, .30f, 1f);         // acento (farola)
    public static readonly Color Ladrillo = new Color(.78f, .33f, .25f, 1f);      // avisos, poco tiempo
    public static readonly Color Salvia = new Color(.55f, .68f, .47f, 1f);        // cosas buenas
    public static readonly Color Investigacion = new Color(.56f, .70f, .78f, 1f); // campaña secreta
    public static readonly Color Linea = new Color(.93f, .90f, .84f, .16f);       // separadores y raíles

    // ---------- TIPOGRAFÍA ----------
    // Barlow (licencia OFL, en Resources/UI/Fuentes): letra de rótulo urbano, se lee bien pequeña.
    static Font regular, media, seminegrita, condensada;
    static readonly Dictionary<string, GUIStyle> estilos = new Dictionary<string, GUIStyle>();

    public enum Letra { Regular, Media, Negrita, Condensada }

    static Font Fuente(Letra letra)
    {
        if (regular == null)
        {
            regular = Resources.Load<Font>("UI/Fuentes/Barlow-Regular");
            media = Resources.Load<Font>("UI/Fuentes/Barlow-Medium");
            seminegrita = Resources.Load<Font>("UI/Fuentes/Barlow-SemiBold");
            condensada = Resources.Load<Font>("UI/Fuentes/BarlowCondensed-SemiBold");
        }
        if (letra == Letra.Media) return media;
        if (letra == Letra.Negrita) return seminegrita;
        if (letra == Letra.Condensada) return condensada;
        return regular;
    }

    // Devuelve un estilo guardado (no crea uno nuevo cada frame)
    public static GUIStyle Estilo(Letra letra, int tamaño, Color color, TextAnchor alineacion = TextAnchor.UpperLeft)
    {
        string clave = letra + "|" + tamaño + "|" + color + "|" + alineacion;
        GUIStyle estilo;
        if (estilos.TryGetValue(clave, out estilo) && estilo.font != null) return estilo;
        estilo = new GUIStyle();
        estilo.font = Fuente(letra);
        estilo.fontSize = tamaño;
        estilo.normal.textColor = color;
        estilo.alignment = alineacion;
        estilo.wordWrap = true;
        estilo.richText = false;
        estilos[clave] = estilo;
        return estilo;
    }

    // ---------- ESCALA ----------
    // Todo se diseña a 1920x1080 y se escala con la altura de la pantalla.
    public static float Escala => Mathf.Max(.62f, Screen.height / 1080f);

    public static Matrix4x4 EmpezarEscala()
    {
        Matrix4x4 anterior = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1f)) * anterior;
        return anterior;
    }

    public static float AnchoVirtual => Screen.width / Escala;
    public static float AltoVirtual => Screen.height / Escala;

    // ---------- PIEZAS BÁSICAS ----------
    public static void Plano(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    // Texto con una sombra corta: se lee sobre la calle de día y de noche sin poner una caja detrás
    public static void Texto(Rect rect, string texto, GUIStyle estilo)
    {
        Color original = estilo.normal.textColor;
        estilo.normal.textColor = new Color(0f, 0f, 0f, .55f * original.a);
        GUI.Label(new Rect(rect.x + 1.5f, rect.y + 2f, rect.width, rect.height), texto, estilo);
        estilo.normal.textColor = original;
        GUI.Label(rect, texto, estilo);
    }

    public static float AnchoTexto(string texto, GUIStyle estilo)
    {
        return estilo.CalcSize(new GUIContent(texto)).x;
    }

    // Sombra suave (oscurece hacia un lado) para dar contraste al HUD sin dibujar un rectángulo
    static Texture2D sombraIzquierda, sombraAbajo;

    public static void SombraDesdeIzquierda(Rect rect, float opacidad)
    {
        if (sombraIzquierda == null) sombraIzquierda = CrearDegradado(true);
        Color anterior = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, opacidad);
        GUI.DrawTexture(rect, sombraIzquierda);
        GUI.color = anterior;
    }

    public static void SombraDesdeAbajo(Rect rect, float opacidad)
    {
        if (sombraAbajo == null) sombraAbajo = CrearDegradado(false);
        Color anterior = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, opacidad);
        GUI.DrawTexture(rect, sombraAbajo);
        GUI.color = anterior;
    }

    static Texture2D CrearDegradado(bool horizontal)
    {
        int tamaño = 64;
        Texture2D textura;
        if (horizontal) textura = new Texture2D(tamaño, 1, TextureFormat.RGBA32, false);
        else textura = new Texture2D(1, tamaño, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < tamaño; i++)
        {
            float t = i / (tamaño - 1f);
            float alfa;
            if (horizontal) alfa = 1f - t;   // opaco a la izquierda
            else alfa = t;                   // en texturas, y=arriba: opaco abajo
            alfa = alfa * alfa;              // cae rápido, no se nota el borde
            if (horizontal) textura.SetPixel(i, 0, new Color(1, 1, 1, alfa));
            else textura.SetPixel(0, i, new Color(1, 1, 1, alfa));
        }
        textura.Apply();
        return textura;
    }

    // Raíl fino de progreso con marcas (cada 25 %), como la regla de un taxímetro
    public static void Rail(Rect rect, float fraccion, Color color)
    {
        fraccion = Mathf.Clamp01(fraccion);
        Plano(rect, Linea);
        Plano(new Rect(rect.x, rect.y, rect.width * fraccion, rect.height), color);
        for (int i = 1; i < 4; i++)
        {
            float x = rect.x + rect.width * i / 4f;
            Plano(new Rect(x, rect.y - 3, 1, rect.height + 3), Linea);
        }
    }

    // Tecla de interacción: la tecla en un recuadro de papel, la acción al lado en texto normal
    public static float Tecla(Vector2 posicion, string tecla, string accion, float alfa = 1f)
    {
        GUIStyle estiloTecla = Estilo(Letra.Negrita, 18, new Color(Tinta.r, Tinta.g, Tinta.b, alfa), TextAnchor.MiddleCenter);
        GUIStyle estiloAccion = Estilo(Letra.Media, 21, new Color(Papel.r, Papel.g, Papel.b, alfa), TextAnchor.MiddleLeft);
        estiloAccion.wordWrap = false;
        float anchoTecla = Mathf.Max(30f, AnchoTexto(tecla, estiloTecla) + 16f);
        Plano(new Rect(posicion.x, posicion.y, anchoTecla, 30), new Color(Papel.r, Papel.g, Papel.b, .92f * alfa));
        GUI.Label(new Rect(posicion.x, posicion.y, anchoTecla, 30), tecla, estiloTecla);
        float anchoAccion = AnchoTexto(accion, estiloAccion);
        Texto(new Rect(posicion.x + anchoTecla + 12, posicion.y - 1, anchoAccion + 4, 32), accion, estiloAccion);
        return anchoTecla + 12 + anchoAccion;
    }

    // Acepta textos del estilo "E · Abrir la puerta" o "Mantén E · Forzar" y los separa en tecla y acción
    public static bool SepararIndicacion(string texto, out string tecla, out string accion)
    {
        tecla = null;
        accion = texto;
        if (string.IsNullOrEmpty(texto)) return false;
        int punto = texto.IndexOf('·');
        if (punto <= 0 || punto > 14) return false;
        tecla = texto.Substring(0, punto).Trim();
        accion = texto.Substring(punto + 1).Trim();
        return tecla.Length > 0;
    }

    // Indicación centrada en la parte baja de la pantalla (siempre en el mismo sitio)
    public static void Indicacion(string texto)
    {
        Indicacion(texto, 1f, -1f);
    }

    // alfa: para aparecer/desaparecer suave. avance (0..1): barra de "mantén pulsado"; -1 si no hay.
    public static void Indicacion(string texto, float alfa, float avance)
    {
        Indicacion(texto, alfa, avance, 0f);
    }

    // subir: píxeles hacia arriba, para cuando hay dos indicaciones a la vez (por ejemplo, bar y casino)
    public static void Indicacion(string texto, float alfa, float avance, float subir)
    {
        if (Event.current.type != EventType.Repaint) return;
        Matrix4x4 anterior = EmpezarEscala();
        string tecla, accion;
        float y = AltoVirtual - 190f - subir;
        if (SepararIndicacion(texto, out tecla, out accion))
        {
            GUIStyle medida = Estilo(Letra.Media, 21, Papel);
            float ancho = 30 + 12 + 16 + AnchoTexto(accion, medida) + AnchoTexto(tecla, medida);
            float x = (AnchoVirtual - ancho) * .5f;
            float anchoReal = Tecla(new Vector2(x, y), tecla, accion, alfa);
            if (avance >= 0f)
            {
                Plano(new Rect(x, y + 40, anchoReal, 2), new Color(Linea.r, Linea.g, Linea.b, Linea.a * alfa));
                Plano(new Rect(x, y + 40, anchoReal * Mathf.Clamp01(avance), 2), new Color(Ambar.r, Ambar.g, Ambar.b, alfa));
            }
        }
        else
        {
            Texto(new Rect(0, y, AnchoVirtual, 32), texto, Estilo(Letra.Media, 21, new Color(Papel.r, Papel.g, Papel.b, alfa), TextAnchor.MiddleCenter));
        }
        GUI.matrix = anterior;
    }

    // Mensaje corto encima de la indicación (por ejemplo "La puerta está cerrada con llave")
    public static void MensajeCorto(string texto)
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(texto)) return;
        Matrix4x4 anterior = EmpezarEscala();
        Texto(new Rect(0, AltoVirtual - 240f, AnchoVirtual, 32), texto, Estilo(Letra.Media, 22, Ambar, TextAnchor.MiddleCenter));
        GUI.matrix = anterior;
    }

    // Botón de menú: sin caja. Texto grande, y al pasar por encima una raya ámbar a la izquierda.
    public static bool BotonMenu(Rect rect, string texto, bool habilitado = true)
    {
        bool encima = habilitado && rect.Contains(Event.current.mousePosition);
        Color color = Papel;
        if (!habilitado) color = new Color(Papel.r, Papel.g, Papel.b, .28f);
        else if (!encima) color = new Color(Papel.r, Papel.g, Papel.b, .72f);
        if (encima)
        {
            Plano(new Rect(rect.x - 22, rect.y + rect.height * .5f - 1, 14, 2), Ambar);
        }
        GUIStyle estilo = Estilo(Letra.Condensada, 34, color, TextAnchor.MiddleLeft);
        GUI.Label(rect, texto, estilo);
        if (!habilitado) return false;
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    // Etiqueta pequeña de sección, en ámbar y mayúsculas
    public static void Rotulo(Rect rect, string texto, Color color)
    {
        Texto(rect, texto.ToUpperInvariant(), Estilo(Letra.Condensada, 17, color));
    }
}
