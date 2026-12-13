using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Wrong Day > Cinemáticas > Cinematic Manager
// Ventana para reproducir cualquier cinemática sin jugar el mes entero.
//  · En Play (en la ciudad) lanza las cinemáticas de la lista, una, una categoría o todas seguidas.
//  · Mientras está abierta en modo prueba, la partida real NO se guarda (Progreso.EnPruebaDeEditor).
//  · Apunta cada prueba (empezada, terminada, duración, errores de consola) en un registro.
public class CinematicManager : EditorWindow
{
    enum Estado { Pendiente, Reproduciendo, Completada, Advertencia, Error }

    class Resultado
    {
        public Estado estado = Estado.Pendiente;
        public float duracion;
        public int errores;
        public string mensaje = "";
        public bool revisadaAMano;
    }

    List<LanzadorCinematicas.Entrada> entradas = new List<LanzadorCinematicas.Entrada>();
    Dictionary<string, Resultado> resultados = new Dictionary<string, Resultado>();
    List<LanzadorCinematicas.Entrada> cola = new List<LanzadorCinematicas.Entrada>();
    LanzadorCinematicas.Entrada actual;
    double inicioActual;
    bool vistoEnMarcha;
    int erroresActuales;
    string buscar = "";
    Vector2 scroll;
    Dictionary<string, bool> plegadas = new Dictionary<string, bool>();

    // Condiciones de prueba
    float hora = 12f;
    int dinero = 20000, etica = 50;
    bool aplicarCondiciones;
    const float TiempoMaximo = 120f;

    [MenuItem("Wrong Day/Cinemáticas/Cinematic Manager")]
    static void Abrir()
    {
        GetWindow<CinematicManager>("Cinematic Manager");
    }

    void OnEnable()
    {
        Actualizar();
        Application.logMessageReceived += ApuntarLog;
        EditorApplication.update += Vigilar;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= ApuntarLog;
        EditorApplication.update -= Vigilar;
        SessionState.EraseBool(Progreso.PruebaCinematicaActiva);
    }

    void ApuntarLog(string texto, string pila, LogType tipo)
    {
        if (actual == null) return;
        if (tipo == LogType.Error || tipo == LogType.Exception) erroresActuales++;
    }

    void Actualizar()
    {
        entradas = LanzadorCinematicas.Listar();
        foreach (LanzadorCinematicas.Entrada e in entradas)
            if (!resultados.ContainsKey(e.nombre)) resultados[e.nombre] = new Resultado();
    }

    Resultado ResultadoDe(LanzadorCinematicas.Entrada e)
    {
        Resultado r;
        if (!resultados.TryGetValue(e.nombre, out r)) { r = new Resultado(); resultados[e.nombre] = r; }
        return r;
    }

    // ───────────────────────────── Interfaz ─────────────────────────────
    void OnGUI()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("Actualizar listado", EditorStyles.toolbarButton, GUILayout.Width(110))) Actualizar();
        GUI.enabled = EditorApplication.isPlaying;
        if (GUILayout.Button("Reproducir todas", EditorStyles.toolbarButton, GUILayout.Width(110))) EncolarTodas(null);
        if (GUILayout.Button("Detener", EditorStyles.toolbarButton, GUILayout.Width(60))) Detener();
        string textoPausa = "Pausar";
        if (EditorApplication.isPaused) textoPausa = "Continuar";
        if (GUILayout.Button(textoPausa, EditorStyles.toolbarButton, GUILayout.Width(70))) EditorApplication.isPaused = !EditorApplication.isPaused;
        if (GUILayout.Button("Siguiente", EditorStyles.toolbarButton, GUILayout.Width(70))) Siguiente();
        if (GUILayout.Button("Reiniciar", EditorStyles.toolbarButton, GUILayout.Width(70))) Reiniciar();
        GUI.enabled = true;
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Informe", EditorStyles.toolbarButton, GUILayout.Width(60))) GuardarInforme();
        EditorGUILayout.EndHorizontal();

        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Entra en Play y carga una partida en la ciudad para reproducir. Los finales se pueden lanzar sin Play.", MessageType.Info);
            if (GUILayout.Button("Entrar en Play")) EditorApplication.isPlaying = true;
        }
        else
        {
            SessionState.SetBool(Progreso.PruebaCinematicaActiva, true);
            EditorGUILayout.HelpBox("Modo prueba: mientras esta ventana está abierta, la partida no se guarda.", MessageType.None);
        }

        if (actual != null)
            EditorGUILayout.HelpBox("Reproduciendo: " + actual.nombre + "  (" + (EditorApplication.timeSinceStartup - inicioActual).ToString("0.0")
                + " s)  · en cola: " + cola.Count, MessageType.Warning);

        DibujarCondiciones();
        buscar = EditorGUILayout.TextField("Buscar", buscar);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        string categoriaAnterior = "";
        bool plegada = false;
        foreach (LanzadorCinematicas.Entrada e in entradas)
        {
            if (buscar.Length > 0 && e.nombre.ToLower().IndexOf(buscar.ToLower()) < 0 && e.categoria.ToLower().IndexOf(buscar.ToLower()) < 0) continue;
            if (e.categoria != categoriaAnterior)
            {
                categoriaAnterior = e.categoria;
                if (!plegadas.ContainsKey(e.categoria)) plegadas[e.categoria] = false;
                GUILayout.Space(6);
                EditorGUILayout.BeginHorizontal();
                plegadas[e.categoria] = EditorGUILayout.Foldout(plegadas[e.categoria], e.categoria, true, EditorStyles.foldoutHeader);
                GUI.enabled = EditorApplication.isPlaying && e.tipo != LanzadorCinematicas.Tipo.Final;
                if (GUILayout.Button("Reproducir categoría", GUILayout.Width(140))) EncolarTodas(e.categoria);
                GUI.enabled = true;
                EditorGUILayout.EndHorizontal();
                plegada = plegadas[e.categoria];
            }
            if (plegada) continue;
            DibujarEntrada(e);
        }
        EditorGUILayout.EndScrollView();
    }

    void DibujarCondiciones()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        aplicarCondiciones = EditorGUILayout.ToggleLeft("Aplicar condiciones antes de cada prueba (solo en memoria)", aplicarCondiciones);
        GUI.enabled = aplicarCondiciones;
        EditorGUILayout.BeginHorizontal();
        hora = EditorGUILayout.Slider("Hora", hora, 0, 23.9f);
        if (GUILayout.Button("Día", GUILayout.Width(40))) hora = 12f;
        if (GUILayout.Button("Noche", GUILayout.Width(50))) hora = 23f;
        EditorGUILayout.EndHorizontal();
        dinero = EditorGUILayout.IntField("Dinero", dinero);
        etica = EditorGUILayout.IntSlider("Ética", etica, 0, 100);
        GUI.enabled = true;
        EditorGUILayout.EndVertical();
    }

    void DibujarEntrada(LanzadorCinematicas.Entrada e)
    {
        Resultado r = ResultadoDe(e);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();
        Color antes = GUI.color;
        GUI.color = ColorDe(r.estado);
        GUILayout.Label("●", GUILayout.Width(14));
        GUI.color = antes;
        GUILayout.Label(e.nombre, EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();

        if (e.tipo == LanzadorCinematicas.Tipo.Final)
        {
            GUI.enabled = !EditorApplication.isPlaying;
            if (GUILayout.Button("Reproducir", GUILayout.Width(80))) ProbarFinal(e);
            GUI.enabled = true;
        }
        else if (e.tipo != LanzadorCinematicas.Tipo.SoloPartidaNueva)
        {
            GUI.enabled = EditorApplication.isPlaying && actual == null;
            if (GUILayout.Button("Reproducir", GUILayout.Width(80))) { cola.Clear(); Empezar(e); }
            GUI.enabled = EditorApplication.isPlaying;
            if (GUILayout.Button("Localizar", GUILayout.Width(70))) Localizar(e);
            GUI.enabled = true;
        }
        if (GUILayout.Button("Abrir escena", GUILayout.Width(85)))
        {
            if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(EscenaDe(e));
        }
        EditorGUILayout.EndHorizontal();

        string linea = "Misión: " + e.mision + "   ·   Escena: " + Path.GetFileNameWithoutExtension(EscenaDe(e))
            + "   ·   ~" + e.duracionEstimada.ToString("0") + " s   ·   " + TextoEstado(r);
        GUILayout.Label(linea, EditorStyles.miniLabel);
        if (!string.IsNullOrEmpty(e.nota)) GUILayout.Label(e.nota, EditorStyles.wordWrappedMiniLabel);
        if (!string.IsNullOrEmpty(r.mensaje)) GUILayout.Label(r.mensaje, EditorStyles.wordWrappedMiniLabel);
        if (r.estado == Estado.Completada || r.estado == Estado.Advertencia)
            r.revisadaAMano = EditorGUILayout.ToggleLeft("Revisada visualmente por una persona", r.revisadaAMano);
        EditorGUILayout.EndVertical();
    }

    static string EscenaDe(LanzadorCinematicas.Entrada e)
    {
        if (e.tipo == LanzadorCinematicas.Tipo.Final) return "Assets/Scenes/MenuPrincipal.unity";
        return TransicionEscena.Partida;
    }

    static Color ColorDe(Estado estado)
    {
        if (estado == Estado.Completada) return new Color(.4f, .85f, .45f);
        if (estado == Estado.Advertencia) return new Color(1f, .75f, .2f);
        if (estado == Estado.Error) return new Color(1f, .35f, .3f);
        if (estado == Estado.Reproduciendo) return new Color(.4f, .7f, 1f);
        return Color.gray;
    }

    static string TextoEstado(Resultado r)
    {
        if (r.estado == Estado.Pendiente) return "Pendiente";
        if (r.estado == Estado.Reproduciendo) return "Reproduciendo…";
        if (r.estado == Estado.Error) return "Error";
        string texto = "Reproducción completada (" + r.duracion.ToString("0.0") + " s)";
        if (r.estado == Estado.Advertencia) texto = "Advertencia (" + r.errores + " errores en consola)";
        if (r.revisadaAMano) texto += " · revisada";
        else texto += " · requiere revisión visual";
        return texto;
    }

    // ───────────────────────────── Reproducción ─────────────────────────────
    void EncolarTodas(string categoria)
    {
        cola.Clear();
        foreach (LanzadorCinematicas.Entrada e in entradas)
        {
            if (e.tipo == LanzadorCinematicas.Tipo.Final || e.tipo == LanzadorCinematicas.Tipo.SoloPartidaNueva) continue;
            if (categoria != null && e.categoria != categoria) continue;
            cola.Add(e);
        }
        if (actual == null) SiguienteDeLaCola();
    }

    void SiguienteDeLaCola()
    {
        if (cola.Count == 0) return;
        LanzadorCinematicas.Entrada e = cola[0];
        cola.RemoveAt(0);
        Empezar(e);
    }

    void Empezar(LanzadorCinematicas.Entrada e)
    {
        if (aplicarCondiciones)
        {
            LanzadorCinematicas.PonerHora(hora);
            LanzadorCinematicas.PonerDineroYEtica(dinero, etica);
        }
        actual = e;
        inicioActual = EditorApplication.timeSinceStartup;
        vistoEnMarcha = false;
        erroresActuales = 0;
        Resultado r = ResultadoDe(e);
        r.estado = Estado.Reproduciendo;
        r.mensaje = "";
        r.revisadaAMano = false;
        Debug.Log("[Cinematic Manager] Iniciada: " + e.nombre);
        IntentarArrancar();
    }

    void IntentarArrancar()
    {
        string fallo = LanzadorCinematicas.Reproducir(actual);
        if (fallo == "ESPERA") { esperandoArranque = true; return; }   // se reintenta en Vigilar
        esperandoArranque = false;
        if (fallo.Length > 0) Terminar(Estado.Error, fallo);
    }
    bool esperandoArranque;
    int framesEspera;

    void Vigilar()
    {
        if (actual == null) return;
        if (!EditorApplication.isPlaying) { actual = null; cola.Clear(); return; }
        if (EditorApplication.isPaused) return;
        if (esperandoArranque)
        {
            framesEspera++;
            if (framesEspera > 10) { framesEspera = 0; IntentarArrancar(); }
            return;
        }
        bool enMarcha = LanzadorCinematicas.HayCinematica();
        if (enMarcha) vistoEnMarcha = true;
        double pasado = EditorApplication.timeSinceStartup - inicioActual;
        if (vistoEnMarcha && !enMarcha)
        {
            if (erroresActuales > 0) Terminar(Estado.Advertencia, "Errores en consola durante la reproducción: " + erroresActuales);
            else Terminar(Estado.Completada, "");
        }
        else if (!vistoEnMarcha && pasado > 3)
        {
            Terminar(Estado.Error, "Ha arrancado pero no se ha visto ninguna cinemática en marcha.");
        }
        else if (pasado > TiempoMaximo)
        {
            LanzadorCinematicas.Detener();
            Terminar(Estado.Error, "Tiempo de espera excedido (" + TiempoMaximo + " s).");
        }
        Repaint();
    }

    void Terminar(Estado estado, string mensaje)
    {
        Resultado r = ResultadoDe(actual);
        r.estado = estado;
        r.duracion = (float)(EditorApplication.timeSinceStartup - inicioActual);
        r.errores = erroresActuales;
        r.mensaje = mensaje;
        // ¿Se ha devuelto el control? (si el jugador sigue bloqueado, lo avisamos)
        CamaraPrimeraPersona jugador = Object.FindAnyObjectByType<CamaraPrimeraPersona>();
        if (jugador != null && !jugador.enabled && estado != Estado.Error)
        {
            r.estado = Estado.Advertencia;
            r.mensaje += " El control del jugador no se ha restaurado.";
        }
        Debug.Log("[Cinematic Manager] " + actual.nombre + " → " + TextoEstado(r) + " " + r.mensaje);
        actual = null;
        esperandoArranque = false;
        Repaint();
        if (cola.Count > 0) EditorApplication.delayCall += SiguienteDeLaCola;
    }

    void Detener()
    {
        cola.Clear();
        LanzadorCinematicas.Detener();
        if (actual != null) Terminar(Estado.Advertencia, "Detenida a mano.");
    }

    void Siguiente()
    {
        LanzadorCinematicas.Detener();
        if (actual != null) Terminar(Estado.Advertencia, "Saltada a mano.");
        else SiguienteDeLaCola();
    }

    void Reiniciar()
    {
        if (actual == null) return;
        LanzadorCinematicas.Entrada e = actual;
        LanzadorCinematicas.Detener();
        actual = null;
        EditorApplication.delayCall += () => Empezar(e);
    }

    void Localizar(LanzadorCinematicas.Entrada e)
    {
        Object objeto = null;
        if (e.tipo == LanzadorCinematicas.Tipo.Servicio) objeto = Object.FindAnyObjectByType<EscenaServicio>();
        if (e.tipo == LanzadorCinematicas.Tipo.Terminal) objeto = Object.FindAnyObjectByType<EscenaTerminal>();
        if (e.tipo == LanzadorCinematicas.Tipo.Conversacion) objeto = Object.FindAnyObjectByType<CampanaSecreta>();
        if (objeto != null) { Selection.activeObject = objeto; EditorGUIUtility.PingObject(objeto); }
        else Debug.LogWarning("[Cinematic Manager] No encuentro el controlador de " + e.nombre);
    }

    // Finales: usa el mismo sistema que Tools/Finales (archivo temporal, no toca la partida)
    void ProbarFinal(LanzadorCinematicas.Entrada e)
    {
        string archivo = Path.Combine(Path.GetTempPath(), "wrongday-prueba-final-valores");
        string secreto = "0";
        if (e.secreto) secreto = "1";
        File.WriteAllText(archivo, e.dinero + ";" + e.etica + ";" + secreto);
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/MenuPrincipal.unity");
        EditorApplication.isPlaying = true;
        Debug.Log("[Cinematic Manager] " + e.nombre + " preparado. En el menú pulsa Partida → «Ver final de prueba».");
    }

    void GuardarInforme()
    {
        string texto = "# Informe de Cinematic Manager · " + System.DateTime.Now + "\n\n| Cinemática | Categoría | Estado | Duración | Errores | Revisión visual | Nota |\n|---|---|---|---|---|---|---|\n";
        foreach (LanzadorCinematicas.Entrada e in entradas)
        {
            Resultado r = ResultadoDe(e);
            string revisada = "no";
            if (r.revisadaAMano) revisada = "sí";
            texto += "| " + e.nombre + " | " + e.categoria + " | " + r.estado + " | " + r.duracion.ToString("0.0") + " s | "
                + r.errores + " | " + revisada + " | " + r.mensaje.Replace("|", "/") + " |\n";
        }
        string ruta = "Assets/WrongDay/InformeCinematicas.md";
        File.WriteAllText(ruta, texto);
        AssetDatabase.Refresh();
        Debug.Log("[Cinematic Manager] Informe guardado en " + ruta);
    }
}
