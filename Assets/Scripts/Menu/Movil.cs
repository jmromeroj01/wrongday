using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Móvil del jugador. Se crea solo (como GestorDialogo): no hay que poner nada en la escena.
// - Los NPC se añaden a los contactos al hablar con ellos por primera vez.
// - Se abre con la tecla M y se maneja con el teclado (W/S, F, Retroceso).
// - Al preguntar "¿Tienes algo que hacer?", el NPC contesta según su NpcMovil (puede darte una misión).
public class Movil : MonoBehaviour
{
    static Movil instancia;

    public static Movil Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject obj = new GameObject("Movil");
                instancia = obj.AddComponent<Movil>();
            }
            return instancia;
        }
    }

    [Header("Teclas")]
    public Key teclaMovil = Key.M;                        // Abrir y cerrar el móvil

    [Header("Mensajes")]
    public string mensajePreguntar = "¿Tienes algo que hacer?";
    public string nombreJugador = "Tú";
    public float esperaMinima = 1f;                       // Lo que tarda el NPC en contestar (segundos)
    public float esperaMaxima = 3f;

    [Header("Colores")]
    public Color colorNpc = new Color(1f, 0.85f, 0.4f);
    public Color colorJugador = new Color(0.55f, 0.85f, 1f);

    [Header("Pantalla")]
    public int ordenCanvas = 60;                          // Por encima del diálogo (50)

    class Contacto
    {
        public NpcMovil npc;
        public StringBuilder chat = new StringBuilder();
        public bool sinLeer;
    }

    List<Contacto> contactos = new List<Contacto>();
    Contacto actual;                                      // Contacto con el chat abierto (null = lista de contactos)
    int seleccion;
    bool abierto;

    bool esperando;                                       // true = un NPC está "escribiendo"
    Contacto contactoEsperando;
    float momentoRespuesta;

    CamaraPrimeraPersona jugador;
    CamaraDialogo dialogo;

    // Interfaz
    Font fuente;
    GameObject canvasObj;
    GameObject panelMovil;
    Text tituloTxt;
    Text cuerpoTxt;
    Text pistaTxt;
    GameObject insignia;

    public bool Abierto
    {
        get { return abierto; }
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
    }

    // ---------- CONTACTOS ----------
    // Lo llama GestorDialogo cuando empieza una conversación
    public void AnadirContacto(NpcDialogo npcDialogo)
    {
        if (npcDialogo == null)
        {
            return;
        }

        NpcMovil npcMovil = npcDialogo.GetComponent<NpcMovil>();
        if (npcMovil == null)
        {
            npcMovil = npcDialogo.gameObject.AddComponent<NpcMovil>();
        }

        AnadirContacto(npcMovil);
    }

    public void AnadirContacto(NpcMovil npc)
    {
        if (npc == null || BuscarContacto(npc) != null)
        {
            return;
        }

        Contacto nuevo = new Contacto();
        nuevo.npc = npc;
        contactos.Add(nuevo);

        GestorDialogo.Instancia.Aviso("Contacto nuevo: " + npc.Nombre + "   (" + teclaMovil + " para abrir el móvil)");

        if (abierto)
        {
            Refrescar();
        }
    }

    Contacto BuscarContacto(NpcMovil npc)
    {
        for (int i = 0; i < contactos.Count; i++)
        {
            if (contactos[i].npc == npc)
            {
                return contactos[i];
            }
        }
        return null;
    }

    // ---------- CADA FRAME ----------
    void Update()
    {
        ProcesarRespuesta();
        ActualizarInsignia();

        Keyboard kb = Keyboard.current;

        if (kb == null)
        {
            return;
        }

        if (!abierto)
        {
            if (kb[teclaMovil].wasPressedThisFrame && PuedeAbrir())
            {
                Abrir();
            }
            return;
        }

        // Cerrar el móvil
        if (kb.escapeKey.wasPressedThisFrame || kb[teclaMovil].wasPressedThisFrame)
        {
            Cerrar();
            return;
        }

        bool aceptar = kb.fKey.wasPressedThisFrame
                       || kb.enterKey.wasPressedThisFrame
                       || kb.spaceKey.wasPressedThisFrame;

        if (actual == null)
        {
            // Lista de contactos
            int n = contactos.Count;
            if (n == 0)
            {
                return;
            }

            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion - 1 + n) % n;
                Refrescar();
            }
            else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion + 1) % n;
                Refrescar();
            }
            else if (aceptar)
            {
                actual = contactos[seleccion];
                actual.sinLeer = false;
                Refrescar();
            }
        }
        else
        {
            // Chat abierto
            if (kb.backspaceKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
            {
                actual = null;
                Refrescar();
            }
            else if (aceptar && !esperando)
            {
                EnviarMensaje(actual);
            }
        }
    }

    bool PuedeAbrir()
    {
        if (Time.timeScale <= 0f)
        {
            return false;                                  // Juego en pausa
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return false;                                  // Hay otro menú abierto
        }

        if (GestorDialogo.Instancia.Activo)
        {
            return false;                                  // Hablando con un NPC
        }

        Buscar();

        if (dialogo != null && dialogo.EnDialogo)
        {
            return false;                                  // La cámara de diálogo aún está volviendo
        }

        return true;
    }

    void Buscar()
    {
        if (jugador == null)
        {
            jugador = FindObjectOfType<CamaraPrimeraPersona>();
        }

        if (dialogo == null)
        {
            dialogo = FindObjectOfType<CamaraDialogo>();
        }
    }

    void Abrir()
    {
        abierto = true;
        actual = null;
        seleccion = Mathf.Clamp(seleccion, 0, Mathf.Max(0, contactos.Count - 1));

        // El jugador se queda quieto mientras usa el móvil (como en las conversaciones)
        if (jugador != null)
        {
            if (jugador.animator != null)
            {
                jugador.animator.SetFloat("Speed", 0f);
            }
            jugador.enabled = false;
            jugador.SetCursor(false);
        }

        panelMovil.SetActive(true);
        Refrescar();
    }

    void Cerrar()
    {
        abierto = false;
        actual = null;
        panelMovil.SetActive(false);

        if (jugador != null)
        {
            jugador.enabled = true;
            jugador.SetCursor(true);
        }
    }

    // ---------- MENSAJES ----------
    void EnviarMensaje(Contacto contacto)
    {
        contacto.chat.Append(Etiqueta(colorJugador, nombreJugador) + " " + mensajePreguntar + "\n\n");

        esperando = true;
        contactoEsperando = contacto;
        momentoRespuesta = Time.unscaledTime + Random.Range(esperaMinima, esperaMaxima);

        Refrescar();
    }

    void ProcesarRespuesta()
    {
        if (!esperando || Time.unscaledTime < momentoRespuesta)
        {
            return;
        }

        Contacto contacto = contactoEsperando;
        esperando = false;
        contactoEsperando = null;

        // Aquí el NPC decide qué contesta (y puede dar una misión con los efectos de su .json)
        List<string> respuestas = contacto.npc.Responder();

        for (int i = 0; i < respuestas.Count; i++)
        {
            contacto.chat.Append(Etiqueta(colorNpc, contacto.npc.Nombre) + " " + respuestas[i] + "\n\n");
        }

        bool viendoChat = abierto && actual == contacto;

        if (!viendoChat)
        {
            contacto.sinLeer = true;
            GestorDialogo.Instancia.Aviso("Mensaje de " + contacto.npc.Nombre);
        }

        if (abierto)
        {
            Refrescar();
        }
    }

    string Etiqueta(Color color, string nombre)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + "><b>" + nombre + ":</b></color>";
    }

    // ---------- DIBUJAR ----------
    void Refrescar()
    {
        if (actual == null)
        {
            tituloTxt.text = "Contactos";
            cuerpoTxt.alignment = TextAnchor.UpperLeft;

            if (contactos.Count == 0)
            {
                cuerpoTxt.text = "<color=#9AA3B5>Todavía no conoces a nadie.\n\nHabla con la gente para añadirla a tus contactos.</color>";
                pistaTxt.text = teclaMovil + " o Esc: cerrar";
                return;
            }

            const int visibles = 5;
            int inicio = Mathf.Clamp(seleccion - visibles / 2, 0, Mathf.Max(0, contactos.Count - visibles));
            int fin = Mathf.Min(contactos.Count, inicio + visibles);

            StringBuilder sb = new StringBuilder();

            for (int i = inicio; i < fin; i++)
            {
                Contacto c = contactos[i];
                string nombre = c.npc.Nombre;

                if (c.sinLeer)
                {
                    nombre += "  <color=#FF6B6B>(nuevo)</color>";
                }

                string numero = "<size=21>" + c.npc.Numero + "</size>";

                if (i == seleccion)
                {
                    sb.Append("<color=#FFD54A><b>" + nombre + "</b>\n" + numero + "</color>");
                }
                else
                {
                    sb.Append(nombre + "\n<color=#9AA3B5>" + numero + "</color>");
                }

                if (i < fin - 1)
                {
                    sb.Append("\n\n");
                }
            }

            cuerpoTxt.text = sb.ToString();
            pistaTxt.text = "W / S elegir   ·   F abrir chat   ·   " + teclaMovil + " cerrar";
        }
        else
        {
            tituloTxt.text = actual.npc.Nombre + "\n<size=21><color=#9AA3B5>" + actual.npc.Numero + "</color></size>";
            cuerpoTxt.alignment = TextAnchor.LowerLeft;

            string texto = actual.chat.ToString();
            if (esperando && contactoEsperando == actual)
            {
                texto += "<color=#9AA3B5><i>escribiendo...</i></color>";
            }
            cuerpoTxt.text = texto;

            if (esperando)
            {
                pistaTxt.text = "Esperando respuesta...";
            }
            else
            {
                pistaTxt.text = "F: «" + mensajePreguntar + "»   ·   Retroceso: volver   ·   " + teclaMovil + " cerrar";
            }
        }
    }

    // Avisito arriba a la derecha cuando hay mensajes sin leer y el móvil está cerrado
    void ActualizarInsignia()
    {
        bool hay = false;

        if (!abierto)
        {
            for (int i = 0; i < contactos.Count; i++)
            {
                if (contactos[i].sinLeer)
                {
                    hay = true;
                    break;
                }
            }
        }

        if (insignia.activeSelf != hay)
        {
            insignia.SetActive(hay);
        }
    }

    // ---------- CREAR LA INTERFAZ ----------
    void CrearInterfaz()
    {
        fuente = Font.CreateDynamicFontFromOSFont(new string[] { "Arial", "Helvetica", "Liberation Sans", "DejaVu Sans" }, 32);

        canvasObj = new GameObject("MovilCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordenCanvas;

        CanvasScaler escalador = canvasObj.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        // --- Marco del móvil (a la derecha) ---
        RectTransform marco = CrearPanel("Marco", canvasObj.transform, new Color(0.02f, 0.02f, 0.03f, 0.97f));
        marco.anchorMin = new Vector2(1f, 0.5f);
        marco.anchorMax = new Vector2(1f, 0.5f);
        marco.pivot = new Vector2(1f, 0.5f);
        marco.anchoredPosition = new Vector2(-50f, 0f);
        marco.sizeDelta = new Vector2(500f, 860f);
        panelMovil = marco.gameObject;

        // --- Pantalla ---
        RectTransform pantalla = CrearPanel("Pantalla", marco, new Color(0.08f, 0.1f, 0.15f, 1f));
        pantalla.anchorMin = Vector2.zero;
        pantalla.anchorMax = Vector2.one;
        pantalla.offsetMin = new Vector2(14f, 14f);
        pantalla.offsetMax = new Vector2(-14f, -14f);

        // Título (arriba)
        tituloTxt = CrearTexto("Titulo", pantalla, 34, TextAnchor.MiddleLeft, Color.white);
        tituloTxt.supportRichText = true;
        tituloTxt.fontStyle = FontStyle.Bold;
        RectTransform rt = tituloTxt.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(30f, -110f);
        rt.offsetMax = new Vector2(-30f, -20f);

        // Cuerpo: lista o chat. El RectMask2D recorta lo que se sale (los mensajes antiguos suben y desaparecen)
        GameObject cuerpoObj = new GameObject("Cuerpo", typeof(RectTransform), typeof(RectMask2D));
        cuerpoObj.transform.SetParent(pantalla, false);
        RectTransform cuerpo = cuerpoObj.GetComponent<RectTransform>();
        cuerpo.anchorMin = Vector2.zero;
        cuerpo.anchorMax = Vector2.one;
        cuerpo.offsetMin = new Vector2(30f, 100f);
        cuerpo.offsetMax = new Vector2(-30f, -120f);

        cuerpoTxt = CrearTexto("Texto", cuerpo, 28, TextAnchor.UpperLeft, Color.white);
        cuerpoTxt.supportRichText = true;
        cuerpoTxt.lineSpacing = 1.1f;

        // Ayuda (abajo)
        pistaTxt = CrearTexto("Pista", pantalla, 20, TextAnchor.LowerCenter, new Color(0.7f, 0.74f, 0.82f, 1f));
        RectTransform rp = pistaTxt.rectTransform;
        rp.anchorMin = new Vector2(0f, 0f);
        rp.anchorMax = new Vector2(1f, 0f);
        rp.offsetMin = new Vector2(30f, 18f);
        rp.offsetMax = new Vector2(-30f, 90f);

        // --- Insignia de mensaje nuevo (arriba a la derecha) ---
        RectTransform aviso = CrearPanel("Insignia", canvasObj.transform, new Color(0.05f, 0.06f, 0.09f, 0.85f));
        aviso.anchorMin = new Vector2(1f, 1f);
        aviso.anchorMax = new Vector2(1f, 1f);
        aviso.pivot = new Vector2(1f, 1f);
        aviso.anchoredPosition = new Vector2(-40f, -40f);
        aviso.sizeDelta = new Vector2(380f, 56f);
        insignia = aviso.gameObject;

        Text avisoTxt = CrearTexto("TextoInsignia", aviso, 24, TextAnchor.MiddleCenter, colorNpc);
        avisoTxt.fontStyle = FontStyle.Bold;
        avisoTxt.text = "Mensaje nuevo  ·  pulsa " + teclaMovil;

        panelMovil.SetActive(false);
        insignia.SetActive(false);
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
