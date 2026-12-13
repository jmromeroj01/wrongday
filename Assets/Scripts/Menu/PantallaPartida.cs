using System.Globalization;
using UnityEngine;

// Pantalla que sale al pulsar "Jugar" en el menú principal.
// Composición: el vídeo del menú sigue de fondo, oscurecido por la izquierda,
// y encima la "hoja de servicio" de la partida guardada con datos reales.
public static class PantallaPartida
{
    public const int Nada = 0, Continuar = 1, Nueva = 2, Volver = 3, Borrar = 4, Cancelar = 5, Salir = 6;
    static readonly CultureInfo Español = CultureInfo.GetCultureInfo("es-ES");

    public static void Dibujar(bool confirmandoBorrado, bool puedeContinuar, out int eleccion)
    {
        eleccion = Nada;
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float alto = EstiloWD.AltoVirtual;

        // Oscurecido: casi negro a la izquierda, se abre hacia el vídeo de la derecha
        EstiloWD.Plano(new Rect(0, 0, EstiloWD.AnchoVirtual, alto), new Color(0, 0, 0, .25f));
        EstiloWD.SombraDesdeIzquierda(new Rect(0, 0, 1250, alto), .92f);

        float x = 150;
        float y = alto * .5f - 300;
        EstiloWD.Rotulo(new Rect(x, y, 600, 24), "Wrong Day", EstiloWD.Ambar);
        string titulo = "Tu partida";
        if (confirmandoBorrado) titulo = "Empezar de cero";
        EstiloWD.Texto(new Rect(x - 3, y + 22, 900, 90), titulo, EstiloWD.Estilo(EstiloWD.Letra.Condensada, 78, EstiloWD.Papel));

        float yDatos = y + 130;
        bool hayPartida = puedeContinuar && Progreso.Instancia.TieneGuardado && !Progreso.PruebaDesenlacePendiente;
        if (hayPartida) yDatos = DibujarHoja(x, yDatos);
        else if (!Progreso.PruebaDesenlacePendiente)
        {
            string texto = "No hay ninguna partida empezada.\nEl primer día empieza al llevar al presidente a casa.";
            if (puedeContinuar) texto = "Aún no hay nada guardado.\nLa partida se guarda al dormir en casa.";
            EstiloWD.Texto(new Rect(x, yDatos, 560, 60), texto, EstiloWD.Estilo(EstiloWD.Letra.Regular, 21, EstiloWD.PapelApagado));
            yDatos += 90;
        }

        float yBotones = yDatos + 30;
        if (!confirmandoBorrado)
        {
            string textoContinuar = "Continuar";
            if (Progreso.PruebaDesenlacePendiente) textoContinuar = "Ver final de prueba";
            if (EstiloWD.BotonMenu(new Rect(x, yBotones, 420, 50), textoContinuar, puedeContinuar)) eleccion = Continuar;
            if (EstiloWD.BotonMenu(new Rect(x, yBotones + 58, 420, 50), "Nueva partida")) eleccion = Nueva;
            if (EstiloWD.BotonMenu(new Rect(x, yBotones + 136, 420, 50), "Volver")) eleccion = Volver;
        }
        else
        {
            string aviso = "Se borrará la partida guardada. No se puede deshacer.";
            EstiloWD.Texto(new Rect(x, yBotones - 6, 600, 30), aviso, EstiloWD.Estilo(EstiloWD.Letra.Media, 21, EstiloWD.Ladrillo));
            if (EstiloWD.BotonMenu(new Rect(x, yBotones + 40, 420, 50), "Borrar y empezar")) eleccion = Borrar;
            if (EstiloWD.BotonMenu(new Rect(x, yBotones + 98, 420, 50), "Cancelar")) eleccion = Cancelar;
        }

        EstiloWD.Tecla(new Vector2(x, alto - 90), "Esc", "Volver al inicio", .5f);
        GUI.matrix = anterior;
    }

    // Datos de la partida guardada: día, fecha, dinero, objetivo y ética
    static float DibujarHoja(float x, float y)
    {
        Progreso p = Progreso.Instancia;
        int dia = p.DiasTranscurridos;
        int total = dia + p.DiasRestantes;
        EstiloWD.Plano(new Rect(x, y, 3, 168), EstiloWD.Ambar);
        float xi = x + 24;
        string cabecera = "DÍA " + dia + " DE " + total + "   ·   " +
            p.FechaMundo.ToString("dddd d 'de' MMMM, HH:mm", Español);
        EstiloWD.Texto(new Rect(xi, y - 2, 700, 26), cabecera, EstiloWD.Estilo(EstiloWD.Letra.Condensada, 20, EstiloWD.PapelApagado));
        EstiloWD.Texto(new Rect(xi, y + 24, 600, 56), p.Efectivo.ToString("N0", Español) + " €",
            EstiloWD.Estilo(EstiloWD.Letra.Negrita, 44, EstiloWD.Papel));
        float fraccion = 1f - Mathf.Clamp01((float)p.DineroPendiente / Mathf.Max(1, p.ObjetivoEconomico));
        EstiloWD.Rail(new Rect(xi, y + 88, 420, 3), fraccion, EstiloWD.Ambar);
        EstiloWD.Texto(new Rect(xi, y + 98, 420, 26), "de " + p.ObjetivoEconomico.ToString("N0", Español) + " €",
            EstiloWD.Estilo(EstiloWD.Letra.Media, 19, EstiloWD.PapelApagado));
        int etica = FinalHistoria.Etica(p);
        EstiloWD.Texto(new Rect(xi, y + 134, 420, 26), "Ética " + etica + "  ·  " + FinalHistoria.Reputacion(etica),
            EstiloWD.Estilo(EstiloWD.Letra.Media, 19, FinalHistoria.ColorEtica(etica)));
        return y + 190;
    }

    // Fondo y cabecera comunes a las pantallas del menú (oscurecido desde la izquierda)
    static float Cabecera(string titulo)
    {
        float alto = EstiloWD.AltoVirtual;
        EstiloWD.Plano(new Rect(0, 0, EstiloWD.AnchoVirtual, alto), new Color(0, 0, 0, .25f));
        EstiloWD.SombraDesdeIzquierda(new Rect(0, 0, 1250, alto), .92f);
        float y = alto * .5f - 300;
        EstiloWD.Rotulo(new Rect(150, y, 600, 24), "Wrong Day", EstiloWD.Ambar);
        EstiloWD.Texto(new Rect(147, y + 22, 900, 90), titulo, EstiloWD.Estilo(EstiloWD.Letra.Condensada, 78, EstiloWD.Papel));
        return y + 140;
    }

    // Opciones del menú principal: volumen y sensibilidad. Devuelve true al pulsar Volver.
    public static bool DibujarOpciones()
    {
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float x = 150;
        float y = Cabecera("Opciones");
        bool volver = false;
        float volumen = PausaJuego.VolumenGeneral;
        float nuevoVolumen = Deslizador(x, y, "Volumen general", Mathf.RoundToInt(volumen * 100) + " %", volumen, 0f, 1f);
        if (!Mathf.Approximately(volumen, nuevoVolumen)) PausaJuego.AjustarVolumen(nuevoVolumen);
        float sensibilidad = PausaJuego.SensibilidadGuardada();
        float nuevaSensibilidad = Deslizador(x, y + 100, "Sensibilidad del ratón", sensibilidad.ToString("0.00"), sensibilidad, .03f, .55f);
        if (!Mathf.Approximately(sensibilidad, nuevaSensibilidad)) PausaJuego.AjustarSensibilidad(nuevaSensibilidad);
        if (EstiloWD.BotonMenu(new Rect(x, y + 220, 420, 50), "Volver")) volver = true;
        EstiloWD.Tecla(new Vector2(x, EstiloWD.AltoVirtual - 90), "Esc", "Volver al inicio", .5f);
        GUI.matrix = anterior;
        return volver;
    }

    // Confirmación para cerrar el juego
    public static int DibujarSalir()
    {
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float x = 150;
        float y = Cabecera("Salir del juego");
        int eleccion = Nada;
        EstiloWD.Texto(new Rect(x, y, 600, 30), "¿Quieres cerrar Wrong Day?", EstiloWD.Estilo(EstiloWD.Letra.Regular, 22, EstiloWD.PapelApagado));
        if (EstiloWD.BotonMenu(new Rect(x, y + 60, 420, 50), "Salir")) eleccion = Salir;
        if (EstiloWD.BotonMenu(new Rect(x, y + 118, 420, 50), "Cancelar")) eleccion = Cancelar;
        EstiloWD.Tecla(new Vector2(x, EstiloWD.AltoVirtual - 90), "Esc", "Volver al inicio", .5f);
        GUI.matrix = anterior;
        return eleccion;
    }

    // Ajuste con nombre, valor a la derecha y una línea fina que se puede arrastrar
    static float Deslizador(float x, float y, string nombre, string lectura, float valor, float minimo, float maximo)
    {
        EstiloWD.Texto(new Rect(x, y, 460, 30), nombre, EstiloWD.Estilo(EstiloWD.Letra.Media, 22, EstiloWD.Papel));
        EstiloWD.Texto(new Rect(x, y, 460, 30), lectura, EstiloWD.Estilo(EstiloWD.Letra.Condensada, 22, EstiloWD.Ambar, TextAnchor.UpperRight));
        float fraccion = Mathf.InverseLerp(minimo, maximo, valor);
        EstiloWD.Plano(new Rect(x, y + 52, 460, 2), EstiloWD.Linea);
        EstiloWD.Plano(new Rect(x, y + 52, 460 * fraccion, 2), EstiloWD.Ambar);
        EstiloWD.Plano(new Rect(x + 460 * fraccion - 2, y + 44, 4, 18), EstiloWD.Papel);
        return GUI.HorizontalSlider(new Rect(x, y + 40, 460, 26), valor, minimo, maximo, GUIStyle.none, GUIStyle.none);
    }
}
