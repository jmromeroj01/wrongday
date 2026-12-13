using UnityEngine;
using UnityEngine.InputSystem;

public sealed class MenuPrincipal : MonoBehaviour
{
    [SerializeField] BotonHover jugar, opciones, salir;
    enum Vista { Inicio, Opciones, Salir, Partida, Reinicio }
    Vista vista;
    GUIStyle titulo, subtitulo, etiqueta, boton;

    void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        jugar.Pulsado += Jugar;
        opciones.Pulsado += AbrirOpciones;
        salir.Pulsado += ConfirmarSalida;
    }

    void OnDestroy()
    {
        jugar.Pulsado -= Jugar;
        opciones.Pulsado -= AbrirOpciones;
        salir.Pulsado -= ConfirmarSalida;
    }

    void Update()
    {
        if (!TransicionEscena.EnCurso && vista != Vista.Inicio
            && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            CambiarVista(Vista.Inicio);
    }

    void Jugar()
    {
        CambiarVista(Vista.Partida);
    }

    bool PuedeContinuar => Progreso.PruebaDesenlacePendiente ||
        (PlayerPrefs.GetInt(IntroduccionCiudad.ReiniciarAlJugar)!=1 &&
        (Progreso.Instancia.TieneGuardado || PlayerPrefs.GetInt(IntroduccionCiudad.IntroVista)==1));
    void AbrirOpciones() => CambiarVista(Vista.Opciones);
    void ConfirmarSalida() => CambiarVista(Vista.Salir);

    void CambiarVista(Vista siguiente)
    {
        if (vista == Vista.Opciones) PlayerPrefs.Save();
        vista = siguiente;
        bool mostrarBotones = vista == Vista.Inicio;
        jugar.gameObject.SetActive(mostrarBotones);
        opciones.gameObject.SetActive(mostrarBotones);
        salir.gameObject.SetActive(mostrarBotones);
    }

    void OnGUI()
    {
        if (vista == Vista.Inicio || TransicionEscena.EnCurso) return;
        // La pantalla de después de "Jugar" tiene su propio diseño (ver PantallaPartida).
        // Opciones y Salir siguen exactamente como estaban.
        if (vista == Vista.Partida || vista == Vista.Reinicio)
        {
            PantallaPartida.Dibujar(vista == Vista.Reinicio, PuedeContinuar, out int eleccion);
            if (eleccion == PantallaPartida.Continuar) TransicionEscena.Cargar(TransicionEscena.Partida);
            else if (eleccion == PantallaPartida.Nueva) CambiarVista(Vista.Reinicio);
            else if (eleccion == PantallaPartida.Volver) CambiarVista(Vista.Inicio);
            else if (eleccion == PantallaPartida.Borrar) TransicionEscena.Cargar(TransicionEscena.Partida, true);
            else if (eleccion == PantallaPartida.Cancelar) CambiarVista(Vista.Partida);
            return;
        }
        // Opciones y Salir con el mismo diseño que la pantalla de partida
        if (vista == Vista.Opciones)
        {
            if (PantallaPartida.DibujarOpciones()) CambiarVista(Vista.Inicio);
            return;
        }
        if (vista == Vista.Salir)
        {
            int eleccionSalir = PantallaPartida.DibujarSalir();
            if (eleccionSalir == PantallaPartida.Salir)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            else if (eleccionSalir == PantallaPartida.Cancelar) CambiarVista(Vista.Inicio);
            return;
        }
        CrearEstilos();
        var matriz = GUI.matrix;
        float escala = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1)) * matriz;
        float ancho = Screen.width / escala;
        float alto = Screen.height / escala;
        Plano(new Rect(0, 0, ancho, alto), new(.035f, .029f, .045f, .47f));
        GUI.BeginGroup(new Rect(ancho * .09f, (alto - 476f) / 2f, 532f, 476f));
        Plano(new Rect(0, 0, 532, 476), new(.07f, .07f, .095f, .97f));
        Plano(new Rect(0, 0, 532, 3), new(.87f, .56f, .37f));
        GUI.Label(new Rect(37, 30, 450, 23), "W R O N G   D A Y", subtitulo);
        string encabezado = vista switch
        {
            Vista.Opciones => "Opciones",
            Vista.Partida => "Jugar",
            Vista.Reinicio => "Nueva partida",
            _ => "Salir del juego"
        };
        GUI.Label(new Rect(33, 58, 464, 65), encabezado, titulo);
        Plano(new Rect(36, 137, 460, 1), new(.32f, .24f, .25f));
        if (vista == Vista.Opciones)
        {
            Ajuste(165, "Volumen general", PausaJuego.VolumenGeneral, 0f, 1f,
                Mathf.RoundToInt(PausaJuego.VolumenGeneral * 100) + "%", PausaJuego.AjustarVolumen);
            Ajuste(260, "Sensibilidad del ratón", PausaJuego.SensibilidadGuardada(), .03f, .55f,
                PausaJuego.SensibilidadGuardada().ToString("0.00"), PausaJuego.AjustarSensibilidad);
            if (Boton(new Rect(36, 379, 460, 53), "Volver al inicio")) CambiarVista(Vista.Inicio);
        }
        else if (vista == Vista.Partida)
        {
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && PuedeContinuar;
            if (Boton(new Rect(36, 171, 460, 53), Progreso.PruebaDesenlacePendiente ? "Ver final de prueba" : "Continuar"))
                TransicionEscena.Cargar(TransicionEscena.Partida);
            GUI.enabled = habilitado;
            if (Boton(new Rect(36, 238, 460, 53), "Nueva partida")) CambiarVista(Vista.Reinicio);
            if (Boton(new Rect(36, 345, 460, 53), "Volver al inicio")) CambiarVista(Vista.Inicio);
        }
        else if (vista == Vista.Reinicio)
        {
            GUI.Label(new Rect(36, 176, 460, 36), "Se borrará la partida anterior.", etiqueta);
            if (Boton(new Rect(36, 245, 460, 53), "Empezar de cero")) TransicionEscena.Cargar(TransicionEscena.Partida,true);
            if (Boton(new Rect(36, 312, 460, 53), "Cancelar")) CambiarVista(Vista.Partida);
        }
        else
        {
            GUI.Label(new Rect(36, 176, 460, 36), "¿Quieres cerrar Wrong Day?", etiqueta);
            if (Boton(new Rect(36, 279, 460, 53), "Salir"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            if (Boton(new Rect(36, 345, 460, 53), "Cancelar")) CambiarVista(Vista.Inicio);
        }
        GUI.EndGroup();
        GUI.matrix = matriz;
    }

    void Ajuste(float y, string nombre, float valor, float minimo, float maximo, string lectura, System.Action<float> aplicar)
    {
        GUI.Label(new Rect(35, y, 355, 31), nombre, etiqueta);
        GUI.Label(new Rect(438, y, 60, 31), lectura, subtitulo);
        float nuevo = GUI.HorizontalSlider(new Rect(39, y + 42, 452, 25), valor, minimo, maximo);
        if (!Mathf.Approximately(valor, nuevo)) aplicar(nuevo);
    }

    bool Boton(Rect rect, string contenido)
    {
        bool encima = rect.Contains(Event.current.mousePosition);
        Plano(rect, encima ? new(.32f, .20f, .20f) : new(.20f, .13f, .16f));
        if (encima) Plano(new Rect(rect.x, rect.y, 3, rect.height), new(.87f, .56f, .37f));
        return GUI.Button(rect, contenido, boton);
    }

    static void Plano(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    void CrearEstilos()
    {
        if (titulo != null) return;
        Color claro = new(.97f, .89f, .81f);
        titulo = new GUIStyle(GUI.skin.label) { fontSize = 50, fontStyle = FontStyle.Bold, normal = { textColor = claro } };
        etiqueta = new GUIStyle(GUI.skin.label) { fontSize = 21, normal = { textColor = claro } };
        subtitulo = new GUIStyle(etiqueta) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new(.91f, .65f, .48f) } };
        boton = new GUIStyle(etiqueta) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(18, 10, 0, 0), fontStyle = FontStyle.Bold };
    }
}
