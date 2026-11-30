using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class PausaJuego : MonoBehaviour
{
    enum Vista { Principal, Opciones, ConfirmarSalida }
    const string Volumen = "wrongday.pausa.volumen";
    const string Sensibilidad = "wrongday.pausa.sensibilidad";
    static PausaJuego instancia;
    public static float VolumenGeneral => AudioListener.volume;
    public static float SensibilidadGuardada(float defecto = .12f) => PlayerPrefs.GetFloat(Sensibilidad, defecto);
    public static void AjustarVolumen(float valor)
    {
        AudioListener.volume = valor;
        PlayerPrefs.SetFloat(Volumen, valor);
    }
    public static void AjustarSensibilidad(float valor)
    {
        PlayerPrefs.SetFloat(Sensibilidad, valor);
        if (instancia != null && instancia.jugador != null) instancia.jugador.sensitivity = valor;
    }
    public static bool Activa => instancia != null && instancia.activa;

    CamaraPrimeraPersona jugador;
    Vista vista;
    bool activa;
    bool menuDisponible;
    float escalaAnterior;
    bool audioAnterior, cursorVisibleAnterior;
    CursorLockMode cursorAnterior;
    GUIStyle titulo, detalle, accion, etiqueta;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() => instancia = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia == null) new GameObject("Menú de pausa").AddComponent<PausaJuego>();
    }

    void Awake()
    {
        instancia = this;
        DontDestroyOnLoad(gameObject);
        AudioListener.volume = PlayerPrefs.GetFloat(Volumen, AudioListener.volume);
        menuDisponible = MenuDisponible;
        SceneManager.activeSceneChanged += CambiarEscena;
    }

    void CambiarEscena(Scene anterior, Scene siguiente)
    {
        if (activa) Continuar();
        jugador = null;
    }

    void Update()
    {
        if (jugador == null)
        {
            jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
            if (jugador != null) jugador.sensitivity = SensibilidadGuardada(jugador.sensitivity);
        }
        if (TransicionEscena.EnCurso || jugador == null || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (activa)
        {
            if (vista != Vista.Principal) vista = Vista.Principal;
            else Continuar();
            return;
        }

        // Cada interfaz conserva su propio Escape para cerrarse antes de que se pueda pausar.
        if (jugador.EnEscenaDirigida || jugador.MovilEnUso || jugador.InventarioEnUso || InventarioJugador.Ocupado
            || jugador.EnInteraccionMascara || (!jugador.enabled && !ConduccionCiudad.AlVolante) || GestorDialogo.Instancia.Activo
            || Time.timeScale <= 0f) return;
        Abrir();
    }

    void Abrir()
    {
        activa = true;
        vista = Vista.Principal;
        escalaAnterior = Time.timeScale;
        audioAnterior = AudioListener.pause;
        cursorAnterior = Cursor.lockState;
        cursorVisibleAnterior = Cursor.visible;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        jugador.SetCursor(false);
    }

    void Continuar()
    {
        if (!activa) return;
        activa = false;
        Time.timeScale = escalaAnterior;
        AudioListener.pause = audioAnterior;
        if (jugador != null) jugador.SetCursor(cursorAnterior == CursorLockMode.Locked);
        Cursor.lockState = cursorAnterior;
        Cursor.visible = cursorVisibleAnterior;
        PlayerPrefs.Save();
    }

    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= CambiarEscena;
        Continuar();
    }

    void Salir()
    {
        Progreso.Instancia.Guardar();
        Continuar();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    bool MenuDisponible => TransicionEscena.Disponible(TransicionEscena.Menu);

    void IrMenu()
    {
        if (!TransicionEscena.Cargar(TransicionEscena.Menu)) return;
        Progreso.Instancia.Guardar();
        Continuar();
    }

    void CrearEstilos()
    {
        Color marfil = new(.94f,.91f,.83f);
        titulo = new GUIStyle(GUI.skin.label){fontSize=48,fontStyle=FontStyle.Bold,normal={textColor=marfil}};
        detalle = new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true,normal={textColor=new Color(.66f,.72f,.74f)}};
        accion = new GUIStyle(detalle){fontSize=19,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft,
            padding=new RectOffset(18,10,0,0),normal={textColor=marfil},hover={textColor=Color.white}};
        etiqueta = new GUIStyle(detalle){fontSize=13,fontStyle=FontStyle.Bold,normal={textColor=new Color(.83f,.67f,.42f)}};
    }

    static void ColorPlano(Rect r, Color color)
    {
        Color anterior=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=anterior;
    }

    bool Accion(Rect r,string texto)
    {
        bool sobre=r.Contains(Event.current.mousePosition);
        ColorPlano(r,sobre?new Color(.26f,.235f,.17f):new Color(.13f,.17f,.20f));
        if(sobre) ColorPlano(new Rect(r.x,r.y,3,r.height),new Color(.86f,.69f,.40f));
        return GUI.Button(r,texto,accion);
    }

    void OnGUI()
    {
        if (!activa) return;
        if (titulo == null) CrearEstilos();
        var anterior=GUI.matrix;
        ColorPlano(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.035f,.05f,.82f));
        float escala=Mathf.Min(Screen.width/960f,Screen.height/700f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*escala)*anterior;
        float ancho=Screen.width/escala;
        float alto=Screen.height/escala;
        var panel=new Rect((ancho-560f)*.5f,(alto-540f)*.5f,560,540);
        ColorPlano(panel,new Color(.071f,.105f,.127f,.99f));
        ColorPlano(new Rect(panel.x,panel.y,560,4),new Color(.87f,.70f,.45f));
        GUI.BeginGroup(panel);
        GUI.Label(new Rect(42,32,480,30),"WRONG DAY",etiqueta);
        string encabezado=vista==Vista.Opciones?"Opciones":vista==Vista.ConfirmarSalida?"Salir del juego":"Pausa";
        GUI.Label(new Rect(38,70,490,72),encabezado,titulo);
        if (vista == Vista.Principal)
        {
            if (Accion(new Rect(42,171,476,58),"Continuar")) Continuar();
            if (Accion(new Rect(42,239,476,58),"Opciones")) vista=Vista.Opciones;
            if (Progreso.Instancia.PuedeEscribirPartida)
            {
                if (Accion(new Rect(42,307,476,58),"Guardar partida"))
                { Progreso.Instancia.Guardar(); avisoHasta=Time.unscaledTime+2f; }
            }
            else GUI.Label(new Rect(47,321,476,38),"La partida se guarda al dormir en casa",detalle);
            if (menuDisponible && Accion(new Rect(42,375,476,58),"Volver al menú principal")) IrMenu();
            if (Accion(new Rect(42,443,476,58),"Salir del juego")) vista=Vista.ConfirmarSalida;
            if (Time.unscaledTime<avisoHasta) GUI.Label(new Rect(410,325,96,30),"Guardada",etiqueta);
        }
        else if (vista == Vista.Opciones)
        {
            float volumen=AudioListener.volume;
            float sens=jugador!=null?jugador.sensitivity:PlayerPrefs.GetFloat(Sensibilidad,.12f);
            GUI.Label(new Rect(43,191,470,32),"Volumen general · "+Mathf.RoundToInt(volumen*100)+"%",detalle);
            float v=GUI.HorizontalSlider(new Rect(44,230,468,28),volumen,0f,1f);
            GUI.Label(new Rect(43,299,470,32),"Sensibilidad del ratón · "+sens.ToString("0.00"),detalle);
            float n=GUI.HorizontalSlider(new Rect(44,338,468,28),sens,.03f,.55f);
            if (!Mathf.Approximately(v,volumen)) AjustarVolumen(v);
            if (!Mathf.Approximately(n,sens)) AjustarSensibilidad(n);
            if (Accion(new Rect(42,417,476,58),"Volver")) vista=Vista.Principal;
        }
        else
        {
            GUI.Label(new Rect(42,190,470,80),"Se guardará el progreso antes de salir.",detalle);
            if (Accion(new Rect(42,305,476,58),"Guardar y salir")) Salir();
            if (Accion(new Rect(42,378,476,58),"Cancelar")) vista=Vista.Principal;
        }
        GUI.EndGroup();
        GUI.matrix=anterior;
    }

    float avisoHasta;
}
