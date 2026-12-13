#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Parte "de juego" de Cinematic Manager (Wrong Day > Cinemáticas > Cinematic Manager).
// Sabe arrancar cada cinemática que existe en el proyecto en mitad de una partida de prueba.
// Todo el archivo está dentro de #if UNITY_EDITOR: no llega a la versión publicada.
// Mientras se prueba, Progreso no guarda nada (SessionState "PruebaCinematicaActiva").
public static class LanzadorCinematicas
{
    public enum Tipo { Servicio, Terminal, Conversacion, Final, SoloPartidaNueva }

    public class Entrada
    {
        public string nombre, categoria, mision, nota;
        public Tipo tipo;
        public EscenaServicio.Lugar lugar;   // Servicio
        public string idTerminal;            // Terminal
        public bool banco;                   // Terminal
        public int indiceMision, indicePaso; // Conversación de la campaña
        public int dinero, etica;            // Final
        public bool secreto;                 // Final secreto
        public float duracionEstimada;
    }

    // ───────── Listado (lo que de verdad existe en el código) ─────────
    public static List<Entrada> Listar()
    {
        List<Entrada> lista = new List<Entrada>();

        lista.Add(new Entrada { nombre = "Introducción · Llevar al presidente a casa", categoria = "Introducción",
            mision = "Inicio", tipo = Tipo.SoloPartidaNueva, duracionEstimada = 60,
            nota = "Solo se reproduce al empezar una partida nueva desde el menú (necesita la transición de escena)." });

        lista.Add(new Entrada { nombre = "Archivo del banco · Ficha 27-B", categoria = "Banco", mision = "Gran golpe (etapa 1)",
            tipo = Tipo.Servicio, lugar = EscenaServicio.Lugar.Archivo, duracionEstimada = 8.5f });
        lista.Add(new Entrada { nombre = "Terminal del banco · Cámaras", categoria = "Banco", mision = "Gran golpe (etapa 2)",
            tipo = Tipo.Terminal, idTerminal = "gran-golpe-banco", banco = true, duracionEstimada = 26 });

        lista.Add(new Entrada { nombre = "Hospital · Control médico", categoria = "Servicios de la ciudad", mision = "Visita al hospital",
            tipo = Tipo.Servicio, lugar = EscenaServicio.Lugar.Hospital, duracionEstimada = 8.5f });
        lista.Add(new Entrada { nombre = "Comisaría · Resguardo", categoria = "Servicios de la ciudad", mision = "Visita a la comisaría",
            tipo = Tipo.Servicio, lugar = EscenaServicio.Lugar.Comisaria, duracionEstimada = 8.5f });

        lista.Add(new Entrada { nombre = "Terminal · Ensayo", categoria = "Operaciones", mision = "Operaciones de práctica",
            tipo = Tipo.Terminal, idTerminal = "operacion-ensayo", banco = false, duracionEstimada = 22,
            nota = "Se reproduce en la mesa del banco para no depender de la fábrica." });
        lista.Add(new Entrada { nombre = "Terminal · Registro", categoria = "Operaciones", mision = "operacion-registro",
            tipo = Tipo.Terminal, idTerminal = "operacion-registro-prueba", banco = false, duracionEstimada = 22,
            nota = "Se reproduce en la mesa del banco para no depender de la fábrica." });
        lista.Add(new Entrada { nombre = "Terminal · Logística", categoria = "Operaciones", mision = "operacion-logistica",
            tipo = Tipo.Terminal, idTerminal = "operacion-logistica-prueba", banco = false, duracionEstimada = 22,
            nota = "Se reproduce en la mesa del banco para no depender de la fábrica." });

        CampanaSecreta campana = Object.FindAnyObjectByType<CampanaSecreta>();
        if (campana != null)
        {
            for (int m = 0; m < campana.Misiones.Count; m++)
            {
                CampanaSecreta.Mision mision = campana.Misiones[m];
                for (int p = 0; p < mision.pasos.Count; p++)
                {
                    CampanaSecreta.Paso paso = mision.pasos[p];
                    if (paso.lineas == null || paso.lineas.Length == 0) continue;
                    lista.Add(new Entrada { nombre = mision.titulo + " · " + paso.objetivo, categoria = "Campaña de investigación",
                        mision = mision.titulo + " (día " + mision.dia + ")", tipo = Tipo.Conversacion,
                        indiceMision = m, indicePaso = p, duracionEstimada = paso.lineas.Length * 3.5f });
                }
            }
        }

        string[] finales = { "Redención", "El precio del dinero", "¿En qué te has convertido?", "Demasiado tarde", "Contra todo pronóstico" };
        int[] dineros = { 100000, 100000, 100000, 62000, 40000 };
        int[] eticas = { 75, 45, 15, 50, 55 };
        for (int i = 0; i < finales.Length; i++)
        {
            lista.Add(new Entrada { nombre = "Final · " + finales[i], categoria = "Finales", mision = "Día 30",
                tipo = Tipo.Final, dinero = dineros[i], etica = eticas[i], secreto = i == 4, duracionEstimada = 150,
                nota = "Se prueba desde el menú (para el Play y lo vuelve a arrancar). No entra en «Reproducir todas»." });
        }
        return lista;
    }

    // ───────── ¿Hay alguna cinemática en marcha? ─────────
    public static bool HayCinematica()
    {
        return EscenaServicio.EnCurso || EscenaTerminal.EnCurso || CampanaSecreta.EnEscena || IntroduccionCiudad.EnHistoriaDirigida;
    }

    // ───────── Reproducir ─────────
    // Devuelve un texto vacío si ha empezado, o el motivo por el que no se ha podido.
    public static string Reproducir(Entrada e)
    {
        CamaraPrimeraPersona jugador = Object.FindAnyObjectByType<CamaraPrimeraPersona>();
        if (jugador == null) return "No hay jugador en la escena (¿estás en la ciudad?).";
        Camera ojos = null;
        if (jugador.cameraHolder != null) ojos = jugador.cameraHolder.GetComponentInChildren<Camera>();
        if (ojos == null) return "El jugador no tiene cámara.";
        if (HayCinematica()) return "Ya hay una cinemática en marcha.";

        if (e.tipo == Tipo.Servicio) return ReproducirServicio(e, jugador, ojos);
        if (e.tipo == Tipo.Terminal) return ReproducirTerminal(e, jugador, ojos);
        if (e.tipo == Tipo.Conversacion) return ReproducirConversacion(e, jugador);
        return "Esta cinemática no se puede lanzar en mitad de la partida.";
    }

    static string ReproducirServicio(Entrada e, CamaraPrimeraPersona jugador, Camera ojos)
    {
        Vector3 punto;
        if (e.lugar == EscenaServicio.Lugar.Archivo)
        {
            Transform carpeta = BuscarAunqueEsteOculto("Carpeta del archivo");
            if (carpeta == null) return "No encuentro la carpeta del archivo del banco.";
            punto = carpeta.position;
        }
        else
        {
            // Interiores de LocalesCiudad: sala en (50 + local*24, -22, 60), mostrador a 3 m del centro
            int local = e.lugar == EscenaServicio.Lugar.Hospital ? 8 : 9;
            punto = new Vector3(50 + local * 24, -22, 60) + new Vector3(0, 1.16f, 3.0f);
        }
        Llevar(jugador, SitioJuntoA(punto));
        Vector3 mirar = Vector3.ProjectOnPlane(punto - jugador.transform.position, Vector3.up);
        if (mirar.sqrMagnitude > .01f) jugador.transform.rotation = Quaternion.LookRotation(mirar);
        EscenaServicio escena = null;
        foreach (EscenaServicio s in Object.FindObjectsByType<EscenaServicio>(FindObjectsSortMode.None))
            if (s.isActiveAndEnabled) { escena = s; break; }
        if (escena == null) return "No hay ningún componente EscenaServicio activo.";
        if (!escena.Reproducir(jugador, ojos, punto, e.lugar, null)) return "EscenaServicio no ha aceptado el arranque.";
        return "";
    }

    static string ReproducirTerminal(Entrada e, CamaraPrimeraPersona jugador, Camera ojos)
    {
        Transform carpeta = BuscarAunqueEsteOculto("Carpeta del archivo");
        if (carpeta == null) return "No encuentro el banco.";
        // Las mesas del banco están en PuestosBanco (relativas a la raíz de OperacionesCiudad); la 2.ª es la del terminal
        Vector3 punto = carpeta.parent.TransformPoint(new Vector3(6, 0, 26));
        if (!terminalPreparado)
        {
            Llevar(jugador, SitioJuntoA(punto));
        Vector3 mirar = Vector3.ProjectOnPlane(punto - jugador.transform.position, Vector3.up);
        if (mirar.sqrMagnitude > .01f) jugador.transform.rotation = Quaternion.LookRotation(mirar);
            terminalPreparado = true;
            return "ESPERA";   // el terminal necesita que el jugador esté en el suelo: se reintenta al frame siguiente
        }
        terminalPreparado = false;
        EscenaTerminal terminal = Object.FindAnyObjectByType<EscenaTerminal>();
        if (terminal == null) return "No hay ningún componente EscenaTerminal.";
        if (!terminal.Reproducir(jugador, ojos, punto, e.idTerminal, e.banco, null, null))
            return "EscenaTerminal no ha aceptado el arranque (¿el jugador no está en el suelo?).";
        return "";
    }
    static bool terminalPreparado;

    static string ReproducirConversacion(Entrada e, CamaraPrimeraPersona jugador)
    {
        CampanaSecreta campana = Object.FindAnyObjectByType<CampanaSecreta>();
        if (campana == null) return "No hay CampanaSecreta en la escena.";
        CampanaSecreta.Paso paso = campana.Misiones[e.indiceMision].pasos[e.indicePaso];
        if (paso.punto != Vector3.zero) Llevar(jugador, paso.punto);
        if (!campana.ProbarConversacion(e.indiceMision, e.indicePaso)) return "La campaña no ha aceptado la conversación.";
        return "";
    }

    // ───────── Detener ─────────
    public static void Detener()
    {
        foreach (EscenaServicio s in Object.FindObjectsByType<EscenaServicio>(FindObjectsSortMode.None))
        {
            if (!EscenaServicio.EnCurso) break;
            s.enabled = false;   // OnDisable termina la escena y restaura cámara y control
            s.enabled = true;
        }
        foreach (EscenaTerminal t in Object.FindObjectsByType<EscenaTerminal>(FindObjectsSortMode.None))
        {
            if (!EscenaTerminal.EnCurso) break;
            t.enabled = false;
            t.enabled = true;
        }
        CampanaSecreta campana = Object.FindAnyObjectByType<CampanaSecreta>();
        if (campana != null) campana.DetenerPrueba();
        terminalPreparado = false;
    }

    // ───────── Condiciones de la prueba (solo en memoria: la partida no se guarda) ─────────
    public static void PonerHora(float hora)
    {
        Progreso p = Progreso.Instancia;
        if (p == null) return;
        float diferencia = hora - p.HoraSolar;
        if (diferencia < 0) diferencia += 24;
        p.AvanzarTiempo(diferencia * 60.0);
    }

    public static void PonerDineroYEtica(int dinero, int etica)
    {
        Progreso p = Progreso.Instancia;
        if (p == null) return;
        p.PonerContador("dinero", dinero);
        p.PonerContador(FinalHistoria.ContadorEtica, etica);
    }

    // ───────── Ayudas ─────────
    // Busca un hueco de suelo libre al lado del mueble (no encima de él), probando las 4 direcciones
    static Vector3 SitioJuntoA(Vector3 mueble)
    {
        Vector3[] direcciones = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };
        for (float distancia = .8f; distancia <= 2.2f; distancia += .2f)
        {
            foreach (Vector3 d in direcciones)
            {
                Vector3 prueba = mueble + d * distancia;
                RaycastHit golpe;
                if (!Physics.Raycast(prueba + Vector3.up * .5f, Vector3.down, out golpe, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                // El suelo tiene que estar claramente por debajo de la mesa y sin nada a la altura del cuerpo
                if (golpe.point.y > mueble.y - .6f) continue;
                if (Physics.CheckCapsule(golpe.point + Vector3.up * .4f, golpe.point + Vector3.up * 1.6f, .3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                return golpe.point;
            }
        }
        return mueble + Vector3.back;
    }

    static void Llevar(CamaraPrimeraPersona jugador, Vector3 punto)
    {
        // Busca el suelo debajo del punto para no dejar al jugador flotando
        punto.y += .05f;
        CharacterController cuerpo = jugador.GetComponent<CharacterController>();
        if (cuerpo != null) cuerpo.enabled = false;
        jugador.transform.position = punto;
        if (cuerpo != null) cuerpo.enabled = true;
    }

    static Transform BuscarAunqueEsteOculto(string nombre)
    {
        foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name == nombre && t.gameObject.scene.IsValid()) return t;
        }
        return null;
    }
}
#endif
