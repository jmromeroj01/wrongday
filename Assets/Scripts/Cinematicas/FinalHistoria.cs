using UnityEngine;

// Los cuatro finales de Wrong Day
public enum TipoFinal
{
    Redencion,              // 100.000 € y ética 60 o más
    PrecioDelDinero,        // 100.000 € y ética entre 30 y 59
    EnQueTeHasConvertido,   // 100.000 € y ética menor que 30
    DemasiadoTarde,         // no llegó al dinero antes de que acabara el plazo
    ContraTodoPronostico    // final secreto: completó la misión secreta (con o sin dinero)
}

// Decide qué final toca y guarda los textos de cada uno.
// La ética se guarda como un contador más de Progreso ("etica", de 0 a 100).
// Si nadie la ha tocado durante la partida vale 50 (ni buena ni mala).
public static class FinalHistoria
{
    public const string ContadorEtica = "etica";
    public const int EticaInicial = 50;
    public const string UltimoFinal = "wrongday-ultimo-final";

    public static int Etica(Progreso p)
    {
        if (!p.TieneContador(ContadorEtica)) return EticaInicial;
        return Mathf.Clamp(p.Contador(ContadorEtica), 0, 100);
    }

    // Para el sistema de ética: suma o resta puntos (p. ej. +5 al ayudar a alguien, -10 por un robo)
    public static void CambiarEtica(int puntos)
    {
        CambiarEtica(puntos, null, null);
    }

    // Igual, pero además suma uno al contador de estadísticas (p. ej. "trabajos_legales")
    // y avisa al jugador con los puntos que de verdad se han aplicado (al llegar a 0 o a 100 pueden ser menos).
    public static void CambiarEtica(int puntos, string motivo, string contador)
    {
        if (!Progreso.Existe) return;
        Progreso p = Progreso.Instancia;
        int antes = Etica(p);
        int nueva = Mathf.Clamp(antes + puntos, 0, 100);
        p.PonerContador(ContadorEtica, nueva);
        if (!string.IsNullOrEmpty(contador)) p.SumarContador(contador, 1);

        int aplicados = nueva - antes;
        if (aplicados == 0 || string.IsNullOrEmpty(motivo) || GestorDialogo.Instancia == null) return;
        string signo = "";
        if (aplicados > 0) signo = "+";
        GestorDialogo.Instancia.Aviso("Ética " + signo + aplicados + "  ·  " + motivo);
    }

    // Nombre del nivel de reputación según la ética
    public static string Reputacion(int etica)
    {
        if (etica >= 90) return "Ejemplar";
        if (etica >= 70) return "Honorable";
        if (etica >= 50) return "Neutral";
        if (etica >= 30) return "Cuestionable";
        if (etica >= 15) return "Corrupto";
        return "Despiadado";
    }

    // Color discreto de la barra: verde apagado, dorado, naranja y rojo apagado
    public static Color ColorEtica(int etica)
    {
        if (etica >= 70) return new Color(.47f, .66f, .42f);
        if (etica >= 50) return new Color(.86f, .63f, .32f);
        if (etica >= 30) return new Color(.88f, .48f, .24f);
        return new Color(.72f, .27f, .23f);
    }

    // La regla de los finales, tal cual
    // Contador que pone a 1 la misión secreta al completarse de verdad (su último objetivo)
    public const string ContadorSecreto = "mision_secreta_completada";

    public static bool SecretoCompletado(Progreso p)
    {
        return p.Contador(ContadorSecreto) >= 1;
    }

    // Igual que Elegir, pero el final secreto tiene prioridad si la misión se completó
    public static TipoFinal ElegirConSecreto(Progreso p, long dinero, int etica)
    {
        if (SecretoCompletado(p)) return TipoFinal.ContraTodoPronostico;
        return Elegir(dinero, p.ObjetivoEconomico, etica);
    }

    public static TipoFinal Elegir(long dinero, int objetivo, int etica)
    {
        if (dinero < objetivo) return TipoFinal.DemasiadoTarde;
        if (etica >= 60) return TipoFinal.Redencion;
        if (etica >= 30) return TipoFinal.PrecioDelDinero;
        return TipoFinal.EnQueTeHasConvertido;
    }

    public static string Titulo(TipoFinal final)
    {
        if (final == TipoFinal.Redencion) return "REDENCIÓN";
        if (final == TipoFinal.PrecioDelDinero) return "EL PRECIO DEL DINERO";
        if (final == TipoFinal.EnQueTeHasConvertido) return "¿EN QUÉ TE HAS CONVERTIDO?";
        if (final == TipoFinal.ContraTodoPronostico) return "CONTRA TODO PRONÓSTICO";
        return "DEMASIADO TARDE";
    }

    public static string Frase(TipoFinal final)
    {
        if (final == TipoFinal.Redencion) return "«Conseguiste salvarlos sin olvidarte de quién eras».";
        if (final == TipoFinal.PrecioDelDinero) return "«Conseguiste el dinero, pero algunas heridas no se pueden pagar».";
        if (final == TipoFinal.EnQueTeHasConvertido) return "«Salvaste a tu familia, pero perdiste a la persona que ellos conocían».";
        if (final == TipoFinal.ContraTodoPronostico) return "«Cuando todas las puertas se cerraron, decidiste abrir la tuya».";
        return "«El tiempo se agotó antes de que pudieras cumplir tu promesa».";
    }

    // En los tres primeros finales la familia vuelve a casa; en el último, no
    public static bool FamiliaASalvo(TipoFinal final)
    {
        return final != TipoFinal.DemasiadoTarde;
    }
}
