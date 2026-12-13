using UnityEditor;
using UnityEngine;

// Wrong Day > Casino Manager
// Ventana solo del editor para probar el casino clandestino sin esperar a que se haga de noche.
// Mientras está abierta en Play, la partida NO se guarda (usa el mismo modo prueba que Cinematic Manager),
// así que el dinero de prueba y las apuestas no llegan nunca a la partida real.
public class CasinoManager : EditorWindow
{
    Vector2 desplazamiento;

    [MenuItem("Wrong Day/Casino Manager")]
    static void Abrir()
    {
        GetWindow<CasinoManager>("Casino Manager");
    }

    void OnDisable()
    {
        SessionState.EraseBool(Progreso.PruebaCinematicaActiva);
    }

    void OnInspectorUpdate()
    {
        Repaint();
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Casino clandestino · El Sótano (Bar El Cruce)", EditorStyles.boldLabel);
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Entra en Play y carga una partida en la ciudad para probar el casino.", MessageType.Info);
            if (GUILayout.Button("Entrar en Play")) EditorApplication.isPlaying = true;
            return;
        }
        SessionState.SetBool(Progreso.PruebaCinematicaActiva, true);
        EditorGUILayout.HelpBox("Modo prueba: mientras esta ventana está abierta, la partida no se guarda.", MessageType.None);

        if (!Progreso.Existe)
        {
            EditorGUILayout.HelpBox("No hay partida cargada.", MessageType.Warning);
            return;
        }
        Progreso p = Progreso.Instancia;
        desplazamiento = EditorGUILayout.BeginScrollView(desplazamiento);

        // Estado
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Estado", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Hora del juego", p.FechaMundo.ToString("HH:mm") + (CasinoClandestino.EsDeNoche(p) ? "  (abierto)" : "  (cerrado: es de día)"));
        EditorGUILayout.LabelField("Efectivo", p.Efectivo.ToString("N0") + " €");
        EditorGUILayout.LabelField("Jugador dentro", CasinoClandestino.Dentro ? "Sí" : "No");
        EditorGUILayout.LabelField("Jugando", CasinoClandestino.Jugando ? "Sí" : "No");

        // Horario
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Horario", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Simular día (12:00)")) LanzadorCinematicas.PonerHora(12f);
        if (GUILayout.Button("Simular noche (23:00)")) LanzadorCinematicas.PonerHora(23f);
        if (GUILayout.Button("Casi cierre (04:58)")) LanzadorCinematicas.PonerHora(4.96f);
        EditorGUILayout.EndHorizontal();

        // Entradas
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Entrar y salir", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Ir a la puerta del bar")) IrAPuertaBar();
        if (GUILayout.Button("Abrir el casino"))
        {
            if (!CasinoClandestino.EsDeNoche(p)) LanzadorCinematicas.PonerHora(23f);
            Casino().Entrar();
        }
        if (GUILayout.Button("Salir del casino") && CasinoClandestino.Instancia != null) CasinoClandestino.Instancia.Salir();
        EditorGUILayout.EndHorizontal();

        // Juegos
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Probar juegos (hay que estar dentro)", EditorStyles.boldLabel);
        GUI.enabled = CasinoClandestino.Dentro;
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Tragaperras")) Casino().ProbarJuego("Tragaperras");
        if (GUILayout.Button("Ruleta")) Casino().ProbarJuego("Ruleta");
        if (GUILayout.Button("Blackjack")) Casino().ProbarJuego("Blackjack");
        if (GUILayout.Button("Dados")) Casino().ProbarJuego("Dados");
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("Levantarse del juego actual")) Casino().TerminarPrueba();
        GUI.enabled = true;

        // Dinero de prueba
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Dinero de prueba (no se guarda)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+1.000 €")) p.SumarContador("dinero", 1000);
        if (GUILayout.Button("+10.000 €")) p.SumarContador("dinero", 10000);
        if (GUILayout.Button("Dejar a 0 €")) p.SumarContador("dinero", -p.Efectivo);
        EditorGUILayout.EndHorizontal();

        // Comprobaciones automáticas
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Comprobaciones", EditorStyles.boldLabel);
        Comprobar("Modelos de Blender cargados", Resources.Load<GameObject>("Casino/Modelos/MesaRuleta") != null);
        Comprobar("Componente del casino creado", CasinoClandestino.Instancia != null);
        if (CasinoClandestino.Instancia != null)
            Comprobar("Puestos de juego (" + CasinoClandestino.Instancia.PuestosDisponibles + ")", CasinoClandestino.Instancia.PuestosDisponibles >= 10 || !CasinoClandestino.Dentro);
        Comprobar("Personal del casino (modelo de NPC disponible)", Object.FindAnyObjectByType<SeguridadCiudad>() != null);
        EditorGUILayout.EndScrollView();
    }

    static void Comprobar(string texto, bool bien)
    {
        EditorGUILayout.LabelField((bien ? "✔  " : "✖  ") + texto);
    }

    static CasinoClandestino Casino()
    {
        if (CasinoClandestino.Instancia != null) return CasinoClandestino.Instancia;
        ActividadesCiudad actividades = Object.FindAnyObjectByType<ActividadesCiudad>();
        GameObject dueño = actividades != null ? actividades.gameObject : new GameObject("Casino");
        return dueño.AddComponent<CasinoClandestino>();
    }

    static void IrAPuertaBar()
    {
        CamaraPrimeraPersona jugador = Object.FindAnyObjectByType<CamaraPrimeraPersona>();
        if (jugador == null) return;
        CharacterController c = jugador.GetComponent<CharacterController>();
        if (c != null) c.enabled = false;
        jugador.transform.position = CasinoClandestino.PuertaBar + new Vector3(.4f, .15f, -1.6f);
        jugador.AjustarVistaLocal(0f, 0f);
        if (c != null) c.enabled = true;
    }
}
