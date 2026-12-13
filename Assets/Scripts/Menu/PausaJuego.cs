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

    // Menú de pausa: la ciudad congelada detrás, oscurecida desde la izquierda, y las opciones en columna.
    void OnGUI()
    {
        if (!activa) return;
        var anterior=EstiloWD.EmpezarEscala();
        float ancho=EstiloWD.AnchoVirtual;
        float alto=EstiloWD.AltoVirtual;
        EstiloWD.Plano(new Rect(0,0,ancho,alto),new Color(.02f,.025f,.035f,.45f));
        EstiloWD.SombraDesdeIzquierda(new Rect(0,0,1150,alto),.9f);

        float x=150;
        float y=alto*.5f-250;
        EstiloWD.Rotulo(new Rect(x,y,600,24),"Wrong Day",EstiloWD.Ambar);
        string encabezado="En pausa";
        if (vista==Vista.Opciones) encabezado="Opciones";
        else if (vista==Vista.ConfirmarSalida) encabezado="Salir del juego";
        EstiloWD.Texto(new Rect(x-3,y+22,900,90),encabezado,EstiloWD.Estilo(EstiloWD.Letra.Condensada,78,EstiloWD.Papel));
        float yb=y+140;
        var estiloNota=EstiloWD.Estilo(EstiloWD.Letra.Regular,20,EstiloWD.PapelApagado);

        if (vista == Vista.Principal)
        {
            if (EstiloWD.BotonMenu(new Rect(x,yb,460,50),"Continuar")) Continuar();
            if (EstiloWD.BotonMenu(new Rect(x,yb+58,460,50),"Opciones")) vista=Vista.Opciones;
            if (Progreso.Instancia.PuedeEscribirPartida)
            {
                if (EstiloWD.BotonMenu(new Rect(x,yb+116,460,50),"Guardar partida"))
                { Progreso.Instancia.Guardar(); avisoHasta=Time.unscaledTime+2f; }
                if (Time.unscaledTime<avisoHasta)
                    EstiloWD.Texto(new Rect(x+300,yb+128,200,30),"Guardada",EstiloWD.Estilo(EstiloWD.Letra.Condensada,20,EstiloWD.Salvia));
            }
            else
            {
                EstiloWD.BotonMenu(new Rect(x,yb+116,460,50),"Guardar partida",false);
                EstiloWD.Texto(new Rect(x,yb+160,520,26),"La partida se guarda al dormir en casa",estiloNota);
            }
            float ys=yb+206;
            if (menuDisponible && EstiloWD.BotonMenu(new Rect(x,ys,460,50),"Volver al menú principal")) IrMenu();
            if (EstiloWD.BotonMenu(new Rect(x,ys+58,460,50),"Salir del juego")) vista=Vista.ConfirmarSalida;
        }
        else if (vista == Vista.Opciones)
        {
            float volumen=AudioListener.volume;
            float sens=jugador!=null?jugador.sensitivity:PlayerPrefs.GetFloat(Sensibilidad,.12f);
            float v=Deslizador(x,yb,"Volumen general",Mathf.RoundToInt(volumen*100)+" %",volumen,0f,1f);
            float n=Deslizador(x,yb+100,"Sensibilidad del ratón",sens.ToString("0.00"),sens,.03f,.55f);
            if (!Mathf.Approximately(v,volumen)) AjustarVolumen(v);
            if (!Mathf.Approximately(n,sens)) AjustarSensibilidad(n);
            if (EstiloWD.BotonMenu(new Rect(x,yb+220,460,50),"Volver")) vista=Vista.Principal;
        }
        else
        {
            EstiloWD.Texto(new Rect(x,yb,560,30),"Se guardará el progreso antes de salir.",estiloNota);
            if (EstiloWD.BotonMenu(new Rect(x,yb+60,460,50),"Guardar y salir")) Salir();
            if (EstiloWD.BotonMenu(new Rect(x,yb+118,460,50),"Cancelar")) vista=Vista.Principal;
        }

        // Abajo: recordatorio de dónde estás en el mes y la tecla para volver
        var p=Progreso.Instancia;
        string dia="Día "+p.DiasTranscurridos+"  ·  quedan "+p.DiasRestantes+" días  ·  "+
            p.Efectivo.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("es-ES"))+" €";
        EstiloWD.Texto(new Rect(x,alto-140,700,26),dia,EstiloWD.Estilo(EstiloWD.Letra.Condensada,20,EstiloWD.PapelApagado));
        EstiloWD.Tecla(new Vector2(x,alto-90),"Esc","Volver al juego",.5f);
        GUI.matrix=anterior;
    }

    // Ajuste con nombre, valor a la derecha y deslizador fino
    float Deslizador(float x,float y,string nombre,string lectura,float valor,float minimo,float maximo)
    {
        EstiloWD.Texto(new Rect(x,y,460,30),nombre,EstiloWD.Estilo(EstiloWD.Letra.Media,22,EstiloWD.Papel));
        EstiloWD.Texto(new Rect(x,y,460,30),lectura,EstiloWD.Estilo(EstiloWD.Letra.Condensada,22,EstiloWD.Ambar,TextAnchor.UpperRight));
        float fraccion=Mathf.InverseLerp(minimo,maximo,valor);
        EstiloWD.Plano(new Rect(x,y+52,460,2),EstiloWD.Linea);
        EstiloWD.Plano(new Rect(x,y+52,460*fraccion,2),EstiloWD.Ambar);
        EstiloWD.Plano(new Rect(x+460*fraccion-2,y+44,4,18),EstiloWD.Papel);
        // el deslizador real de Unity, invisible, encima de la línea para poder arrastrarlo
        return GUI.HorizontalSlider(new Rect(x,y+40,460,26),valor,minimo,maximo,GUIStyle.none,GUIStyle.none);
    }

    float avisoHasta;
}
