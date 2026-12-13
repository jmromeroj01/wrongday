using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Dibuja la caja de diálogo, escribe el texto poco a poco, muestra las opciones y avisa de misiones.
// Se crea solo (como tu MiraPantalla): no hay que poner nada en la escena.
public class GestorDialogo : MonoBehaviour
{
    static GestorDialogo instancia;

    public static GestorDialogo Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject obj = new GameObject("GestorDialogo");
                instancia = obj.AddComponent<GestorDialogo>();
            }
            return instancia;
        }
    }

    [Header("Texto")]
    public float velocidadTexto = 45f;                    // Letras por segundo
    public string nombreJugador = "Tú";
    public Color colorNpc = new Color(1f, 0.85f, 0.4f);
    public Color colorJugador = new Color(0.55f, 0.85f, 1f);

    [Header("Pantalla")]
    public int ordenCanvas = 50;                          // Más alto que la mira (-100)
    public float segundosAviso = 3.5f;                    // Cuánto dura el aviso de "Misión nueva"

    // Estado de la conversación
    bool activo;
    NpcDialogo npc;
    NodoDialogo nodo;
    Action alTerminar;
    int frameInicio;                                      // Para no gastar la F con la que se empezó

    string textoCompleto = "";
    float caracteres;
    bool escribiendo;
    List<OpcionDialogo> opciones = new List<OpcionDialogo>();
    int seleccion;

    static readonly Key[] teclasNumero =
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

    // Interfaz
    Font fuente;
    GameObject canvasObj;
    GameObject panelDialogo;
    Text nombreTxt;
    Text cuerpoTxt;
    Text pistaTxt;
    RectTransform panelOpciones;
    Text opcionesTxt;

    CanvasGroup grupoAviso;
    Text avisoTxt;
    Text avisoRotulo;
    Font fuenteRotulo;
    GameObject sombraDialogo;
    Queue<string> avisos = new Queue<string>();
    float tiempoAviso;
    bool mostrandoAviso;

    public bool Activo
    {
        get { return activo; }
    }

    void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        DontDestroyOnLoad(gameObject);

        CrearInterfaz();
        Progreso.Instancia.AlCambiarMision += AvisarMision;
    }

    void OnDestroy()
    {
        if (Progreso.Existe)
        {
            Progreso.Instancia.AlCambiarMision -= AvisarMision;
        }
    }

    // ---------- EMPEZAR ----------
    // alTerminar es lo que se ejecuta cuando acaba la conversación (en tu caso, volver la cámara)
    public void Iniciar(NpcDialogo npcHablando, Action alAcabar)
    {
        npc = npcHablando;
        alTerminar = alAcabar;
        frameInicio = Time.frameCount;

        string inicio = npc.NodoInicial();
        nodo = npc.Nodo(inicio);

        if (nodo == null)
        {
            Debug.LogWarning("[GestorDialogo] " + npc.nombre + ": no hay ninguna entrada cuyas condiciones se cumplan");
            Terminar();
            return;
        }

        activo = true;
        Movil.Instancia.AnadirContacto(npc);
        panelDialogo.SetActive(true);
        sombraDialogo.SetActive(true);
        MostrarNodo();
    }

    void MostrarNodo()
    {
        Progreso.Instancia.AplicarEfectos(nodo.efectos);

        bool esJugador = (nodo.quien == "jugador");
        nombreTxt.text = esJugador ? nombreJugador : npc.nombre;
        nombreTxt.color = esJugador ? colorJugador : colorNpc;

        // Solo se ofrecen las opciones cuyas condiciones se cumplen
        opciones.Clear();
        if (nodo.opciones != null)
        {
            for (int i = 0; i < nodo.opciones.Count; i++)
            {
                if (Progreso.Instancia.CumpleTodas(nodo.opciones[i].condiciones))
                {
                    opciones.Add(nodo.opciones[i]);
                }
            }
        }
        seleccion = 0;

        textoCompleto = "";
        if (nodo.texto != null)
        {
            textoCompleto = nodo.texto;
        }

        caracteres = 0f;
        cuerpoTxt.text = "";
        pistaTxt.text = "";
        panelOpciones.gameObject.SetActive(false);

        if (textoCompleto.Length == 0)
        {
            // Nodo sin texto: pasa directo a las opciones o al siguiente
            escribiendo = false;

            if (opciones.Count > 0)
            {
                MostrarOpciones();
            }
            else
            {
                IrANodo(nodo.siguiente);
            }
            return;
        }

        escribiendo = true;
    }

    void IrANodo(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            Terminar();
            return;
        }

        NodoDialogo siguiente = npc.Nodo(id);

        if (siguiente == null)
        {
            Debug.LogWarning("[GestorDialogo] " + npc.nombre + ": no existe el nodo '" + id + "'");
            Terminar();
            return;
        }

        nodo = siguiente;
        MostrarNodo();
    }

    public void InterrumpirJornada()
    {
        if(Activo) Terminar();
    }

    void Terminar()
    {
        activo = false;
        panelDialogo.SetActive(false);
        sombraDialogo.SetActive(false);
        panelOpciones.gameObject.SetActive(false);

        Progreso.Instancia.Guardar();              // Se guarda la partida cada vez que acaba una conversación

        Action fin = alTerminar;
        alTerminar = null;
        npc = null;
        nodo = null;

        if (fin != null)
        {
            fin();
        }
    }

    // ---------- CADA FRAME ----------
    void Update()
    {
        ActualizarAviso();

        if (!activo || Time.frameCount == frameInicio)
        {
            return;
        }

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb == null)
        {
            return;
        }

        // Escape cierra la conversación en cualquier momento
        if (kb.escapeKey.wasPressedThisFrame)
        {
            Terminar();
            return;
        }

        bool avanzar = kb.fKey.wasPressedThisFrame
                       || kb.enterKey.wasPressedThisFrame
                       || kb.spaceKey.wasPressedThisFrame
                       || (mouse != null && mouse.leftButton.wasPressedThisFrame);

        // 1. Escribiendo el texto poco a poco (si pulsas, sale entero de golpe)
        if (escribiendo)
        {
            caracteres += velocidadTexto * Time.unscaledDeltaTime;

            if (avanzar)
            {
                caracteres = textoCompleto.Length;
            }

            int cuantos = Mathf.Min(textoCompleto.Length, (int)caracteres);
            cuerpoTxt.text = textoCompleto.Substring(0, cuantos);

            if (cuantos >= textoCompleto.Length)
            {
                escribiendo = false;
                MostrarOpciones();
            }
            return;
        }

        // Parpadeo de la ayuda de abajo
        float brillo = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
        pistaTxt.color = new Color(0.8f, 0.8f, 0.85f, brillo);

        // 2. Hay opciones: se elige con 1-9, con W/S y confirmando
        if (opciones.Count > 0)
        {
            for (int i = 0; i < opciones.Count && i < teclasNumero.Length; i++)
            {
                if (kb[teclasNumero[i]].wasPressedThisFrame)
                {
                    ElegirOpcion(i);
                    return;
                }
            }

            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion - 1 + opciones.Count) % opciones.Count;
                ActualizarOpciones();
            }
            else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion + 1) % opciones.Count;
                ActualizarOpciones();
            }

            if (avanzar)
            {
                ElegirOpcion(seleccion);
            }
            return;
        }

        // 3. No hay opciones: se pasa a lo siguiente
        if (avanzar)
        {
            IrANodo(nodo.siguiente);
        }
    }

    void MostrarOpciones()
    {
        if (opciones.Count > 0)
        {
            panelOpciones.gameObject.SetActive(true);
            panelOpciones.sizeDelta = new Vector2(1100f, 34f + opciones.Count * 44f);
            ActualizarOpciones();
            pistaTxt.text = "W / S  elegir      F  confirmar      1-9  elegir directo";
        }
        else if (string.IsNullOrEmpty(nodo.siguiente))
        {
            pistaTxt.text = "F  terminar";
        }
        else
        {
            pistaTxt.text = "F  continuar";
        }
    }

    void ActualizarOpciones()
    {
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < opciones.Count; i++)
        {
            string linea = (i + 1) + ".  " + opciones[i].texto;

            if (i == seleccion)
            {
                sb.Append("<color=#D9A34D>" + linea + "</color>");
            }
            else
            {
                sb.Append(linea);
            }

            if (i < opciones.Count - 1)
            {
                sb.Append("\n");
            }
        }

        opcionesTxt.text = sb.ToString();
    }

    void ElegirOpcion(int indice)
    {
        OpcionDialogo opcion = opciones[indice];
        panelOpciones.gameObject.SetActive(false);

        Progreso.Instancia.AplicarEfectos(opcion.efectos);

        if (!string.IsNullOrEmpty(opcion.dice))
        {
            // El jugador dice su frase en voz alta antes de seguir
            NodoDialogo linea = new NodoDialogo();
            linea.quien = "jugador";
            linea.texto = opcion.dice;
            linea.siguiente = opcion.ir;

            nodo = linea;
            MostrarNodo();
        }
        else
        {
            IrANodo(opcion.ir);
        }
    }

    // ---------- AVISOS (Misión nueva, completada...) ----------
    void AvisarMision(MisionDef def, string estado)
    {
        if (estado == "activa")
        {
            Aviso("Misión nueva: " + def.titulo);
        }
        else if (estado == "completada")
        {
            string texto = "Misión completada: " + def.titulo;
            if (def.pago != 0)
            {
                texto += "   (+" + def.pago + " monedas)";
            }
            Aviso(texto);
        }
        else if (estado == "fallada")
        {
            Aviso("Misión fallida: " + def.titulo);
        }
    }

    public void Aviso(string texto)
    {
        avisos.Enqueue(texto);
    }

    void ActualizarAviso()
    {
        float paso = 4f * Time.unscaledDeltaTime;

        if (!mostrandoAviso)
        {
            if (avisos.Count == 0)
            {
                grupoAviso.alpha = Mathf.MoveTowards(grupoAviso.alpha, 0f, paso);
                return;
            }

            SepararAviso(avisos.Dequeue());
            mostrandoAviso = true;
            tiempoAviso = 0f;
        }

        tiempoAviso += Time.unscaledDeltaTime;

        float objetivo = 1f;
        if (tiempoAviso >= segundosAviso)
        {
            objetivo = 0f;
        }

        grupoAviso.alpha = Mathf.MoveTowards(grupoAviso.alpha, objetivo, paso);

        if (tiempoAviso >= segundosAviso && grupoAviso.alpha <= 0.01f)
        {
            mostrandoAviso = false;
        }
    }

    // ---------- CREAR LA INTERFAZ ----------
    void CrearInterfaz()
    {
        // Letra y colores de la guía de estilo (EstiloWD): Barlow, papel hueso y ámbar
        fuente = Resources.Load<Font>("UI/Fuentes/Barlow-Medium");
        fuenteRotulo = Resources.Load<Font>("UI/Fuentes/BarlowCondensed-SemiBold");
        if (fuente == null) fuente = Font.CreateDynamicFontFromOSFont(new string[] { "Arial", "Helvetica", "Liberation Sans", "DejaVu Sans" }, 32);
        if (fuenteRotulo == null) fuenteRotulo = fuente;
        colorNpc = EstiloWD.Ambar;
        colorJugador = EstiloWD.Investigacion;

        canvasObj = new GameObject("DialogoCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordenCanvas;

        CanvasScaler escalador = canvasObj.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        // Sin cajas: los diálogos van sobre una sombra suave que sube desde abajo, como subtítulos de cine
        Color fondo = new Color(0f, 0f, 0f, 0f);
        RectTransform sombra = CrearPanel("Sombra", canvasObj.transform, new Color(0f, 0f, 0f, 0.78f));
        sombra.GetComponent<Image>().sprite = SpriteDegradado();
        sombra.anchorMin = new Vector2(0f, 0f);
        sombra.anchorMax = new Vector2(1f, 0f);
        sombra.pivot = new Vector2(0.5f, 0f);
        sombra.sizeDelta = new Vector2(0f, 560f);
        sombraDialogo = sombra.gameObject;

        // --- Caja principal (abajo del todo) ---
        RectTransform panel = CrearPanel("Panel", canvasObj.transform, fondo);
        panel.anchorMin = new Vector2(0.5f, 0f);
        panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 50f);
        panel.sizeDelta = new Vector2(1400f, 250f);
        panelDialogo = panel.gameObject;

        nombreTxt = CrearTexto("Nombre", panel, 30, TextAnchor.UpperLeft, colorNpc);
        nombreTxt.font = fuenteRotulo;
        RectTransform rn = nombreTxt.rectTransform;
        rn.anchorMin = new Vector2(0f, 1f);
        rn.anchorMax = new Vector2(1f, 1f);
        rn.offsetMin = new Vector2(40f, -65f);
        rn.offsetMax = new Vector2(-40f, -15f);

        cuerpoTxt = CrearTexto("Texto", panel, 33, TextAnchor.UpperLeft, EstiloWD.Papel);
        cuerpoTxt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -2f);
        RectTransform rc = cuerpoTxt.rectTransform;
        rc.offsetMin = new Vector2(40f, 50f);
        rc.offsetMax = new Vector2(-40f, -70f);

        pistaTxt = CrearTexto("Pista", panel, 20, TextAnchor.LowerRight, EstiloWD.PapelApagado);
        RectTransform rp = pistaTxt.rectTransform;
        rp.anchorMin = new Vector2(0f, 0f);
        rp.anchorMax = new Vector2(1f, 0f);
        rp.offsetMin = new Vector2(40f, 12f);
        rp.offsetMax = new Vector2(-40f, 48f);

        // --- Caja de opciones (justo encima) ---
        panelOpciones = CrearPanel("Opciones", canvasObj.transform, fondo);
        panelOpciones.anchorMin = new Vector2(0.5f, 0f);
        panelOpciones.anchorMax = new Vector2(0.5f, 0f);
        panelOpciones.pivot = new Vector2(0.5f, 0f);
        panelOpciones.anchoredPosition = new Vector2(0f, 310f);
        panelOpciones.sizeDelta = new Vector2(1100f, 150f);

        opcionesTxt = CrearTexto("TextoOpciones", panelOpciones, 28, TextAnchor.UpperLeft, EstiloWD.PapelApagado);
        opcionesTxt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -2f);
        opcionesTxt.supportRichText = true;
        opcionesTxt.lineSpacing = 1.2f;
        opcionesTxt.rectTransform.offsetMin = new Vector2(30f, 15f);
        opcionesTxt.rectTransform.offsetMax = new Vector2(-30f, -15f);

        // --- Aviso de misiones (arriba, en el centro) ---
        // Aviso de misión: composición de título de cine, sin caja (rótulo pequeño + título grande)
        RectTransform aviso = CrearPanel("Aviso", canvasObj.transform, new Color(0f, 0f, 0f, 0f));
        aviso.anchorMin = new Vector2(0.5f, 1f);
        aviso.anchorMax = new Vector2(0.5f, 1f);
        aviso.pivot = new Vector2(0.5f, 1f);
        aviso.anchoredPosition = new Vector2(0f, -60f);
        aviso.anchoredPosition = new Vector2(0f, -110f);
        aviso.sizeDelta = new Vector2(1200f, 110f);

        grupoAviso = aviso.gameObject.AddComponent<CanvasGroup>();
        grupoAviso.alpha = 0f;
        grupoAviso.blocksRaycasts = false;
        grupoAviso.interactable = false;

        avisoRotulo = CrearTexto("RotuloAviso", aviso, 22, TextAnchor.UpperCenter, EstiloWD.Ambar);
        avisoRotulo.font = fuenteRotulo;
        avisoRotulo.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -2f);
        avisoTxt = CrearTexto("TextoAviso", aviso, 46, TextAnchor.UpperCenter, EstiloWD.Papel);
        avisoTxt.font = fuenteRotulo;
        avisoTxt.rectTransform.offsetMax = new Vector2(0f, -30f);
        avisoTxt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2.5f);
        // raya ámbar fina debajo del rótulo
        RectTransform raya = CrearPanel("Raya", aviso, EstiloWD.Ambar);
        raya.anchorMin = new Vector2(0.5f, 1f);
        raya.anchorMax = new Vector2(0.5f, 1f);
        raya.sizeDelta = new Vector2(46f, 2f);
        raya.anchoredPosition = new Vector2(0f, -28f);

        panelDialogo.SetActive(false);
        sombraDialogo.SetActive(false);
        panelOpciones.gameObject.SetActive(false);
    }

    // "Misión nueva: El número" -> rótulo "MISIÓN NUEVA" y título "El número"
    // "Ética +2  ·  Trabajo legal" -> rótulo "ÉTICA +2" y título "Trabajo legal"
    void SepararAviso(string texto)
    {
        string rotulo = "";
        string titulo = texto;
        int dosPuntos = texto.IndexOf(':');
        int punto = texto.IndexOf('·');
        if (dosPuntos > 0 && dosPuntos < 24)
        {
            rotulo = texto.Substring(0, dosPuntos);
            titulo = texto.Substring(dosPuntos + 1).Trim();
        }
        else if (punto > 0 && punto < 24)
        {
            rotulo = texto.Substring(0, punto).Trim();
            titulo = texto.Substring(punto + 1).Trim();
        }
        avisoRotulo.text = rotulo.ToUpper();
        avisoTxt.text = titulo;
        // los avisos malos (fallida, ética que baja) en rojo ladrillo; el resto en ámbar
        Color colorRotulo = EstiloWD.Ambar;
        if (rotulo.Contains("fallida") || rotulo.Contains("-")) colorRotulo = EstiloWD.Ladrillo;
        else if (rotulo.Contains("+") || rotulo.Contains("completada")) colorRotulo = EstiloWD.Salvia;
        avisoRotulo.color = colorRotulo;
    }

    // Sprite de 1x64 que va de negro (abajo) a transparente (arriba)
    static Sprite SpriteDegradado()
    {
        Texture2D textura = new Texture2D(1, 64, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < 64; i++)
        {
            float alfa = 1f - i / 63f;
            textura.SetPixel(0, i, new Color(1f, 1f, 1f, alfa * alfa));
        }
        textura.Apply();
        return Sprite.Create(textura, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f));
    }

    RectTransform CrearPanel(string nombre, Transform padre, Color color)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(padre, false);

        Image imagen = obj.GetComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;

        return obj.GetComponent<RectTransform>();
    }

    // Crea un texto que rellena todo su padre (luego se ajustan los márgenes)
    Text CrearTexto(string nombre, Transform padre, int tam, TextAnchor alineacion, Color color)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(padre, false);

        Text texto = obj.GetComponent<Text>();
        texto.font = fuente;
        texto.fontSize = tam;
        texto.alignment = alineacion;
        texto.color = color;
        texto.raycastTarget = false;
        texto.supportRichText = false;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform rt = texto.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        return texto;
    }
}
