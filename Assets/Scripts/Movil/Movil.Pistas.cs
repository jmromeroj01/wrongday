using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tablero de la investigación (dentro de la app Misiones).
// Cada prueba de la campaña secreta es una ficha. Tocas una ficha y luego otra:
// si las dos juntas explican algo, se unen con un hilo rojo y aparece la conclusión.
// Las conclusiones se guardan en la partida como flags "deduccion_N".
public partial class Movil
{
    // id de la prueba → título corto de la ficha
    static readonly string[,] FichasPistas =
    {
        { "ticket_nave", "Tique del\naparcamiento" },
        { "cinta_gasolinera", "Cinta de la\ngasolinera" },
        { "tarjeta_salas", "Tarjeta\nde Salas" },
        { "cuentas_bermudez", "Cuentas de\nBermúdez" },
        { "nota_tomas", "Nota de\nTomás" },
        { "llave_biblioteca", "Llave\n'C.F. / A.'" },
        { "agenda_presidente", "Agenda del\npresidente" },
        { "telefono_presidente", "Teléfono del\npresidente" },
        { "caja_fuerte", "Caja\nfuerte" },
        { "amenaza_casa", "Foto de\nla boda" },
        { "libreta_lucia", "Libreta\nde Lucía" },
        { "carpeta_familia", "Carpeta con\ntu apellido" },
        { "planos_mansion", "Planos de\nla mansión" },
        { "grabacion_secuestro", "Grabación\ndel garaje" },
        { "plano_fabrica", "Notas de\nla fábrica" },
    };

    // Dos pruebas que juntas explican algo, y lo que explican
    static readonly string[,] Deducciones =
    {
        { "ticket_nave", "cinta_gasolinera",
          "Aquel lunes se movieron los dos coches oficiales: el tuyo, al polígono; el de Salas, a comprar los teléfonos del secuestro." },
        { "cinta_gasolinera", "telefono_presidente",
          "Los teléfonos de prepago de la cinta son los mismos que marca el presidente. El secuestro sale de presidencia." },
        { "tarjeta_salas", "caja_fuerte",
          "La misma letra pequeña y cuidada. Fue Salas quien escribió la dirección de tu casa: él eligió a tu familia." },
        { "cuentas_bermudez", "agenda_presidente",
          "'V.' es Varela. Los martes Salas lleva las bolsas de Bermúdez al presidente: el secuestro tapa ese dinero." },
        { "agenda_presidente", "grabacion_secuestro",
          "'Asunto chófer: resuelto por E.S.' y, en la grabación, su voz: el presidente lo ordenó y Salas lo hizo." },
        { "amenaza_casa", "carpeta_familia",
          "Te vigilan desde el primer día, pero la carpeta dice lo que no querían que supieras: dónde está tu familia." },
        { "carpeta_familia", "plano_fabrica",
          "Fábrica Textil Sur, la nave de las máquinas paradas. Dos hombres en la puerta. Ya sabes dónde y cómo entrar." },
    };

    string fichaElegida;
    string mensajePistas;
    bool verConclusiones;

    public static int DeduccionesTotales { get { return Deducciones.GetLength(0); } }

    public static int DeduccionesHechas()
    {
        if (!Progreso.Existe) return 0;
        int hechas = 0;
        for (int i = 0; i < Deducciones.GetLength(0); i++)
            if (Progreso.Instancia.Flag("deduccion_" + i)) hechas++;
        return hechas;
    }

    // ¿Ha conseguido alguna prueba? (para enseñar el botón del tablero)
    static bool HayPistas()
    {
        for (int i = 0; i < FichasPistas.GetLength(0); i++)
            if (Progreso.Instancia.Flag("prueba_" + FichasPistas[i, 0])) return true;
        return false;
    }

    void DibujarTablero()
    {
        Transform raiz = paginaAplicacion.transform;
        if (verConclusiones)
        {
            DibujarConclusiones();
            return;
        }
        // Fondo de corcho oscuro
        CrearImagen("Corcho", raiz, new Rect(170, 250, 684, 1090), new Color(.20f, .15f, .11f));

        // Fichas conseguidas, en 3 columnas
        List<string> fichas = new List<string>();
        List<string> titulos = new List<string>();
        for (int i = 0; i < FichasPistas.GetLength(0); i++)
        {
            if (!Progreso.Instancia.Flag("prueba_" + FichasPistas[i, 0])) continue;
            fichas.Add(FichasPistas[i, 0]);
            titulos.Add(FichasPistas[i, 1]);
        }
        Dictionary<string, Vector2> centros = new Dictionary<string, Vector2>();
        for (int i = 0; i < fichas.Count; i++)
        {
            int columna = i % 3;
            int fila = i / 3;
            Rect zona = new Rect(196 + columna * 214, 290 + fila * 160, 192, 132);
            centros[fichas[i]] = zona.center;
        }

        // Hilos rojos de las conclusiones ya hechas (debajo de las fichas)
        for (int d = 0; d < Deducciones.GetLength(0); d++)
        {
            if (!Progreso.Instancia.Flag("deduccion_" + d)) continue;
            Vector2 a, b;
            if (centros.TryGetValue(Deducciones[d, 0], out a) && centros.TryGetValue(Deducciones[d, 1], out b))
                Hilo(raiz, a, b);
        }

        for (int i = 0; i < fichas.Count; i++)
        {
            string id = fichas[i];
            Vector2 c = centros[id];
            Rect zona = new Rect(c.x - 96, c.y - 66, 192, 132);
            bool elegida = id == fichaElegida;
            // Ficha de papel con chincheta; la elegida, en ámbar
            Color papel = new Color(.93f, .90f, .83f);
            if (elegida) papel = new Color(.95f, .78f, .45f);
            CrearImagen("Sombra", raiz, new Rect(zona.x + 5, zona.y + 6, zona.width, zona.height), new Color(0, 0, 0, .35f));
            Image ficha = CrearImagen(titulos[i], raiz, zona, papel);
            CrearImagen("Chincheta", raiz, new Rect(c.x - 9, zona.y - 6, 18, 18), new Color(.72f, .16f, .12f));
            Text texto = NuevoTexto("Título", ficha.transform, new Rect(14, 8, 996, 1520), 27, TextAnchor.MiddleCenter, new Color(.16f, .14f, .12f), true);
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.text = titulos[i];
            botonesApp.Add((ficha.rectTransform, () => ElegirFicha(id)));
        }

        if (fichas.Count == 0) TextoApp("Aún no tienes pruebas.", 600, 90, 36);
        string estado = mensajePistas;
        if (string.IsNullOrEmpty(estado))
        {
            if (fichaElegida == null) estado = "Toca una prueba y luego otra para unirlas.";
            else estado = "¿Con qué encaja esta prueba?";
        }
        Text aviso = NuevoTexto("Estado", raiz, new Rect(190, 1095, 640, 50), 27, TextAnchor.MiddleCenter, new Color(.93f, .90f, .84f), false);
        aviso.horizontalOverflow = HorizontalWrapMode.Wrap;
        aviso.text = estado;
        BotonApp("Conclusiones  " + DeduccionesHechas() + " / " + DeduccionesTotales, new Rect(190, 1160, 640, 72), () =>
        {
            verConclusiones = true;
            DibujarApp();
        }, 32);
    }

    void ElegirFicha(string id)
    {
        mensajePistas = null;
        if (fichaElegida == null || fichaElegida == id)
        {
            if (fichaElegida == id) fichaElegida = null;
            else fichaElegida = id;
            DibujarApp();
            return;
        }
        // Segunda ficha: ¿hay una conclusión con estas dos?
        int encontrada = -1;
        for (int d = 0; d < Deducciones.GetLength(0); d++)
        {
            bool par = (Deducciones[d, 0] == fichaElegida && Deducciones[d, 1] == id)
                || (Deducciones[d, 1] == fichaElegida && Deducciones[d, 0] == id);
            if (par) encontrada = d;
        }
        fichaElegida = null;
        if (encontrada < 0)
        {
            mensajePistas = "No encaja. Prueba con otra.";
        }
        else if (Progreso.Instancia.Flag("deduccion_" + encontrada))
        {
            mensajePistas = "Esas dos ya las habías unido.";
        }
        else
        {
            Progreso.Instancia.PonerFlag("deduccion_" + encontrada, true);
            Progreso.Instancia.Guardar();
            mensajePistas = Deducciones[encontrada, 2];
            if (datosApps.sonidos && sonidoNotificacion != null) audioFuente.PlayOneShot(sonidoNotificacion, datosApps.volumen);
        }
        DibujarApp();
    }

    void DibujarConclusiones()
    {
        List<string> hechas = new List<string>();
        for (int d = 0; d < Deducciones.GetLength(0); d++)
            if (Progreso.Instancia.Flag("deduccion_" + d)) hechas.Add(Deducciones[d, 2]);
        ListaApp(hechas.Count, 3, (i, y) =>
        {
            Image fondo = CrearImagen("Conclusión", paginaAplicacion.transform, new Rect(190, y, 640, 250), new Color(.93f, .90f, .83f));
            Text texto = NuevoTexto("Texto", fondo.transform, new Rect(30, 20, 964, 1500), 28, TextAnchor.MiddleLeft, new Color(.16f, .14f, .12f), false);
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.text = hechas[i];
        }, "Todavía no has unido ninguna pista.", 285);
        BotonApp("Volver al tablero", new Rect(190, 1240, 640, 72), () =>
        {
            verConclusiones = false;
            paginaApp = 0;
            DibujarApp();
        }, 32);
    }

    // Hilo rojo entre dos puntos (coordenadas de la imagen del móvil)
    void Hilo(Transform padre, Vector2 a, Vector2 b)
    {
        Vector2 medio = (a + b) * .5f;
        float largo = Vector2.Distance(a, b);
        Image hilo = CrearImagen("Hilo", padre, new Rect(medio.x - largo * .5f, medio.y - 2.5f, largo, 5f), new Color(.78f, .15f, .12f));
        float angulo = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        hilo.rectTransform.localEulerAngles = new Vector3(0, 0, -angulo);   // en la imagen la y va hacia abajo
    }
}
