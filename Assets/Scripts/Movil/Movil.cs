using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Móvil del jugador. Se crea solo (como GestorDialogo): no hay que poner nada en la escena.
//
// - Se abre con la tecla M y sale la pantalla de inicio. Al pulsar "Mensajes" entras en el chat.
// - Los NPC se añaden a los contactos cuando te dan su número (mira NpcMovil).
// - Al preguntar "¿Tienes algo que hacer?", el NPC contesta según su NpcMovil (puede darte una misión).
// - Cuando alguien te escribe suena la notificación. El aviso en pantalla solo sale la primera vez.
// - Las imágenes, la fuente y el sonido se cargan de Assets/Resources/Movil (ya vienen en el paquete).
//
// Controles: A/D/W/S moverte, F abrir/enviar, Retroceso volver, M cerrar. También funciona con el ratón.
[DefaultExecutionOrder(100)]
public partial class Movil : MonoBehaviour
{
    static Movil instancia;

    public static Movil Instancia
    {
        get
        {
            if (instancia == null)
            {
                Movil configurado = FindAnyObjectByType<Movil>();
                if (configurado != null)
                    configurado.Inicializar();
                else
                    new GameObject("Movil").AddComponent<Movil>();
            }
            return instancia;
        }
    }

    // Si tienes desactivado "Reload Domain" al dar a Play, las variables estáticas conservan el valor de la partida anterior
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void LimpiarEstatico()
    {
        instancia = null;
    }

    // Crea el móvil al empezar para que se pueda abrir aunque todavía no conozcas a nadie
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearAlEmpezar()
    {
        Movil m = Instancia;
        m.ForzarCerrado();                                 // Siempre se empieza con el móvil cerrado
    }

    void ForzarCerrado()
    {
        abierto = false;
        actual = null;
        pantalla = Pantalla.Inicio;
        if (panelMovil != null) panelMovil.SetActive(false);
        if (presentacion != null) presentacion.Cancelar();
        SoltarTeclado();
        CerrarAplicacion();
    }

    public static void CerrarPorJornada()
    {
        if(instancia!=null) instancia.ForzarCerrado();
    }

    void OnDisable() => ForzarCerrado();

    enum Pantalla { Inicio, Chats, Chat, Contactos, Ajustes, Aplicacion }

    PresentacionMovil presentacion;
    Canvas canvasTelefono;
    GameObject paginaContactos, paginaAjustes;
    Text horaInicio, textoBusqueda, textoTema;
    RectTransform inicioFisico, campoBusqueda, borrarContacto, cambiarTema;
    RectTransform altaContacto;
    readonly RectTransform[] zonasContacto = new RectTransform[6];
    readonly Text[] nombresContacto = new Text[6];
    readonly AvatarUI[] fotosContacto = new AvatarUI[6];
    readonly List<Contacto> resultados = new();
    Contacto seleccionadoContacto;
    int paginaContactosIndice, tema;
    string busqueda = "";
    Keyboard tecladoTexto;
    int minutoMostrado = -1;
    bool confirmarBorrado;
    bool editandoBusqueda;
    static readonly Color[] tonosInicio = { Color.white, new Color(0.65f, 0.96f, 0.86f), new Color(0.97f, 0.77f, 0.70f) };
    static readonly string[] nombresTema = { "Azul", "Menta", "Cálido" };

    [Header("Teclas")]
    public Key teclaMovil = Key.M;                        // Abrir y cerrar el móvil

    [Header("Imágenes (si las dejas vacías se cargan solas de Resources/Movil)")]
    public Sprite imagenChats;
    public Sprite imagenChat;
    public Font fuenteRegular;                            // Roboto, la misma letra que WhatsApp en Android
    public Font fuenteNegrita;

    [Header("Sonido")]
    public AudioClip sonidoNotificacion;
    [Range(0f, 1f)] public float volumenNotificacion = 0.8f;
    public bool avisarSoloLaPrimeraVez = true;            // El cartel de "te ha llegado un mensaje" sale una vez; luego solo suena

    [Header("Mensajes")]
    public string mensajePreguntar = "¿Tienes algo que hacer?";
    [SerializeField] string[] respuestasAlternativas;
    int respuestaElegida;
    RectTransform cambiarRespuesta;
    public float esperaMinima = 1f;                       // Lo que tarda el NPC en contestar (segundos)
    public float esperaMaxima = 3f;
    public float esperaEntreMensajes = 1.4f;              // Entre dos mensajes seguidos del mismo NPC

    [Header("Pantalla")]
    public int ordenCanvas = 60;                          // Por encima del diálogo (50)
    public float altoMovil = 960f;                        // Resolución lógica de la pantalla del teléfono

    // ---------- MEDIDAS DE LAS IMÁGENES (en píxeles de las imágenes de 1024 x 1536) ----------
    const float W = 1024f;
    const float H = 1536f;

    const int AppsPorFila = 3;
    const int FilasVisibles = 6;
    const float AltoFila = 140f;
    const int MaxMensajes = 80;

    static readonly string[] nombresApp =
    {
        "Mensajes", "Contactos", "Mapa",
        "Misiones", "Notas", "Ajustes",
        "Avisos", "Música", "Llamadas"
    };

    static readonly Rect[] zonasApp =
    {
        new(203, 348, 172, 138), new(426, 348, 172, 138), new(649, 348, 172, 138),
        new(203, 613, 172, 138), new(426, 613, 172, 138), new(649, 613, 172, 138),
        new(203, 878, 172, 138), new(426, 878, 172, 138), new(649, 878, 172, 138)
    };

    static readonly Rect zonaListaChats = new Rect(161f, 334f, 705f, 960f);      // Parte blanca de la pantalla de chats
    static readonly Rect zonaMensajes = new Rect(161f, 262f, 705f, 1055f);       // Parte beige de la pantalla del chat
    static readonly Rect zonaAvatarCabecera = new Rect(230f, 162f, 76f, 76f);    // Tapa el círculo blanco de la foto
    static readonly Rect zonaNombreCabecera = new Rect(322f, 156f, 320f, 46f);
    static readonly Rect zonaEstadoCabecera = new Rect(322f, 200f, 320f, 36f);
    static readonly Rect zonaFlechaAtras = new Rect(166f, 160f, 62f, 80f);
    static readonly Rect zonaBarraTexto = new Rect(256f, 1334f, 440f, 60f);      // Tapa "Escribe un mensaje"
    static readonly Rect zonaBarraEnviar = new Rect(177f, 1321f, 673f, 85f);     // Barra entera + micrófono

    // ---------- COLORES ----------
    static readonly Color colorMio = new Color(0.976f, 0.902f, 0.769f);       // bocadillo propio: ámbar muy claro (guía EstiloWD)
    static readonly Color colorSuyo = new Color(0.996f, 0.992f, 0.984f);
    static readonly Color colorTexto = new Color(0.086f, 0.090f, 0.106f);
    static readonly Color colorGris = new Color(0.47f, 0.46f, 0.44f);
    static readonly Color colorVerde = new Color(0.851f, 0.639f, 0.302f);     // ahora ámbar (insignias y "sin leer")
    static readonly Color colorSeleccion = new Color(0.918f, 0.894f, 0.843f);
    static readonly Color colorBarra = new Color(0.996f, 0.992f, 0.992f);

    static readonly Color[] coloresAvatar =
    {
        new Color(0.00f, 0.66f, 0.52f), new Color(0.38f, 0.49f, 0.91f), new Color(0.91f, 0.45f, 0.36f), new Color(0.62f, 0.40f, 0.80f),
        new Color(0.93f, 0.65f, 0.20f), new Color(0.20f, 0.66f, 0.85f), new Color(0.80f, 0.36f, 0.55f), new Color(0.45f, 0.60f, 0.35f)
    };

    // ---------- DATOS ----------
    class Mensaje
    {
        public bool mio;
        public string texto;
        public string hora;

        public Mensaje(bool mio, string texto)
        {
            this.mio = mio;
            this.texto = texto;
            this.hora = System.DateTime.Now.ToString("HH:mm");
        }

        public Mensaje(bool mio, string texto, string hora)
        {
            this.mio = mio;
            this.texto = texto;
            this.hora = hora;
        }
    }

    class Contacto
    {
        public string id;                                  // El número de teléfono: identifica al NPC aunque cambies de escena o cierres el juego
        public string nombre;
        public NpcMovil npc;                               // Puede ser null si el NPC no está en la escena actual
        public List<Mensaje> mensajes = new List<Mensaje>();
        public int sinLeer;
    }

    class Entrega
    {
        public Contacto contacto;
        public string texto;
        public float momento;
    }

    class AvatarUI
    {
        public GameObject raiz;
        public Image foto;
        public Text inicial;
    }

    class FilaUI
    {
        public GameObject raiz;
        public RectTransform zona;
        public Image fondo;
        public AvatarUI avatar;
        public Text nombre;
        public Text preview;
        public Text hora;
        public GameObject insignia;
        public Text numero;
    }

    List<Contacto> contactos = new List<Contacto>();
    List<Entrega> entregas = new List<Entrega>();
    List<NpcMovil> candidatos = new List<NpcMovil>();     // NPC con los que has hablado pero aún no te han dado el número
    float proximaComprobacion;
    Contacto actual;                                      // Contacto con el chat abierto
    int seleccion;                                        // Fila elegida en la lista de chats
    int seleccionApp;                                     // Icono elegido en la pantalla de inicio
    Pantalla pantalla = Pantalla.Inicio;
    bool abierto;
    bool avisoMostrado;

    bool esperando;                                       // true = un NPC va a contestar a tu pregunta
    Contacto contactoEsperando;
    float momentoRespuesta;

    float scrollChat;                                     // Cuánto has subido por el historial
    float alturaContenido;

    CamaraPrimeraPersona jugador;
    CamaraDialogo dialogo;

    // Interfaz
    float k;                                              // Píxeles de la imagen -> unidades del canvas
    Font fuente;
    Font fuenteBold;
    Sprite spriteRedondeado;
    Sprite spriteCirculo;
    AudioSource audioFuente;

    GameObject canvasObj;
    GameObject panelMovil;
    Image fondo;
    GameObject paginaInicio;
    GameObject paginaChats;
    GameObject paginaChat;

    // Inicio
    RectTransform[] zonaApp;
    Image selApp;
    GameObject[] insigniasApp = new GameObject[2];
    Text[] insigniasTxt = new Text[2];
    GameObject toast;
    Text toastTxt;
    float toastHasta;

    // Chats
    FilaUI[] filas = new FilaUI[FilasVisibles];
    int[] filaIndice = new int[FilasVisibles];
    Text vacioTxt;

    // Chat
    AvatarUI avatarCabecera;
    Text nombreCabecera;
    Text estadoCabecera;
    RectTransform contenidoChat;
    RectTransform zonaAtras;
    RectTransform zonaEnviar;
    Text barraTxt;

    // Medidas de las burbujas (en unidades del canvas)
    float padX, padArriba, padAbajo, margenLado, fuenteMsg, fuenteHora, radioBurbuja;
    float sepMismo, sepDistinto, anchoVista, altoVista, maxBurbuja;

    public bool Abierto
    {
        get { return abierto || (presentacion != null && presentacion.Estado != PresentacionMovil.Fase.Cerrado); }
    }

    void Awake() => Inicializar();

    void Inicializar()
    {
        if (instancia == this) return;
        if (instancia != null)
        {
            enabled = false;
            Destroy(this);
            return;
        }

        instancia = this;
        if (transform.parent == null && GetComponent<CamaraPrimeraPersona>() == null)
            DontDestroyOnLoad(gameObject);

        presentacion = GetComponent<PresentacionMovil>();
        if (presentacion == null) presentacion = gameObject.AddComponent<PresentacionMovil>();
        CrearInterfaz();
        if(PlayerPrefs.GetInt(IntroduccionCiudad.ReiniciarAlJugar)!=1) CargarPartida();
        CargarAplicaciones();
        abierto = false;                                   // Nunca se guarda ni se carga "abierto"
    }

    void OnApplicationPause(bool pausa)
    {
        if (pausa)
        {
            GuardarPartida();
        }
    }

    void OnApplicationQuit()
    {
        GuardarPartida();
    }

    // ---------- GUARDAR Y CARGAR (movil.json) ----------

    [System.Serializable]
    class DatosMensaje
    {
        public bool mio;
        public string texto;
        public string hora;
    }

    [System.Serializable]
    class DatosContacto
    {
        public string id;
        public string nombre;
        public int sinLeer;
        public List<DatosMensaje> mensajes = new List<DatosMensaje>();
    }

    [System.Serializable]
    class DatosPendiente
    {
        public string id;
        public string texto;
        public float restante;                             // Segundos que le faltaban para llegar
    }

    [System.Serializable]
    class DatosConversaciones
    {
        public string id;
        public int veces;
    }

    [System.Serializable]
    class DatosMovil
    {
        public int version = 1;
        public bool avisoMostrado;
        public int tema;
        public List<DatosContacto> contactos = new List<DatosContacto>();      // De más reciente a más antiguo
        public List<DatosPendiente> pendientes = new List<DatosPendiente>();
        public List<DatosConversaciones> conversaciones = new List<DatosConversaciones>();
    }

    Dictionary<string, int> conversacionesGuardadas = new Dictionary<string, int>();
    bool sucio;
    float proximoGuardado;

    static string RutaGuardado
    {
        get { return System.IO.Path.Combine(Application.persistentDataPath, "movil.json"); }
    }

    // Avisa de que algo ha cambiado; se guarda en menos de un segundo
    public void MarcarCambio()
    {
        if (!sucio)
        {
            sucio = true;
            proximoGuardado = Time.unscaledTime + 0.5f;
        }
    }

    // Cuántas veces habías hablado ya con este NPC (lo usa NpcMovil al crearse)
    public int ConversacionesGuardadas(string id)
    {
        int v;
        return conversacionesGuardadas.TryGetValue(id, out v) ? v : 0;
    }

    public void GuardarPartida()
    {
        if (!Progreso.Instancia.PuedeEscribirPartida) return;
        sucio = false;

        DatosMovil datos = new DatosMovil();
        datos.avisoMostrado = avisoMostrado;
        datos.tema = tema;

        for (int i = 0; i < contactos.Count; i++)
        {
            Contacto c = contactos[i];
            DatosContacto dc = new DatosContacto();
            dc.id = c.id;
            dc.nombre = c.nombre;
            dc.sinLeer = c.sinLeer;

            for (int m = 0; m < c.mensajes.Count; m++)
            {
                DatosMensaje dm = new DatosMensaje();
                dm.mio = c.mensajes[m].mio;
                dm.texto = c.mensajes[m].texto;
                dm.hora = c.mensajes[m].hora;
                dc.mensajes.Add(dm);
            }

            datos.contactos.Add(dc);

            // Conversaciones con ese NPC (si está en la escena se lee de él; si no, se conserva lo que había)
            int veces = ConversacionesGuardadas(c.id);
            if (c.npc != null)
            {
                veces = Mathf.Max(veces, c.npc.Conversaciones);
            }
            conversacionesGuardadas[c.id] = veces;
        }

        // También las de NPC que aún no te han dado el número
        for (int i = 0; i < candidatos.Count; i++)
        {
            if (candidatos[i] != null)
            {
                string id = candidatos[i].Numero;
                conversacionesGuardadas[id] = Mathf.Max(ConversacionesGuardadas(id), candidatos[i].Conversaciones);
            }
        }

        foreach (KeyValuePair<string, int> par in conversacionesGuardadas)
        {
            DatosConversaciones dcv = new DatosConversaciones();
            dcv.id = par.Key;
            dcv.veces = par.Value;
            datos.conversaciones.Add(dcv);
        }

        // Mensajes que iban a llegar pero todavía no han llegado
        for (int i = 0; i < entregas.Count; i++)
        {
            if (entregas[i].contacto == null)
            {
                continue;
            }

            DatosPendiente dp = new DatosPendiente();
            dp.id = entregas[i].contacto.id;
            dp.texto = entregas[i].texto;
            dp.restante = Mathf.Max(0f, entregas[i].momento - Time.unscaledTime);
            datos.pendientes.Add(dp);
        }

        try
        {
            System.IO.File.WriteAllText(RutaGuardado, JsonUtility.ToJson(datos, true));
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Movil] No se pudo guardar el móvil: " + e.Message);
        }
    }

    public static void RecuperarJornada(bool desdeCero=false)
    {
        if(instancia==null) return;
        instancia.contactos.Clear();
        instancia.entregas.Clear();
        instancia.conversacionesGuardadas.Clear();
        instancia.sucio=false;
        instancia.candidatos.Clear();
        instancia.avisoMostrado=false;
        if(!desdeCero) instancia.CargarPartida();
        instancia.datosApps=new DatosApps();
        if(!desdeCero && System.IO.File.Exists(RutaApps))
            try { instancia.datosApps=JsonUtility.FromJson<DatosApps>(System.IO.File.ReadAllText(RutaApps)) ?? new DatosApps(); }
            catch(System.IO.IOException e) { Debug.LogWarning("[Móvil] "+e.Message); }
    }

    void CargarPartida()
    {
        string ruta = RutaGuardado;
        if (!System.IO.File.Exists(ruta))
        {
            return;
        }

        DatosMovil datos;
        try
        {
            datos = JsonUtility.FromJson<DatosMovil>(System.IO.File.ReadAllText(ruta));
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Movil] movil.json tiene un error y no se carga: " + e.Message);
            return;
        }

        if (datos == null)
        {
            return;
        }

        avisoMostrado = datos.avisoMostrado;
        tema = Mathf.Clamp(datos.tema, 0, tonosInicio.Length - 1);

        for (int i = 0; i < datos.conversaciones.Count; i++)
        {
            conversacionesGuardadas[datos.conversaciones[i].id] = datos.conversaciones[i].veces;
        }

        contactos.Clear();
        for (int i = 0; i < datos.contactos.Count; i++)
        {
            DatosContacto dc = datos.contactos[i];
            Contacto c = new Contacto();
            c.id = dc.id;
            c.nombre = dc.nombre;
            c.sinLeer = dc.sinLeer;

            for (int m = 0; m < dc.mensajes.Count; m++)
            {
                c.mensajes.Add(new Mensaje(dc.mensajes[m].mio, dc.mensajes[m].texto, dc.mensajes[m].hora));
            }

            contactos.Add(c);
        }

        for (int i = 0; i < datos.pendientes.Count; i++)
        {
            Contacto c = BuscarContactoPorId(datos.pendientes[i].id);
            if (c == null)
            {
                continue;
            }

            Entrega e = new Entrega();
            e.contacto = c;
            e.texto = datos.pendientes[i].texto;
            e.momento = Time.unscaledTime + datos.pendientes[i].restante;
            entregas.Add(e);
        }
    }

    // Borra el historial guardado y vacía el móvil (por si quieres un botón de "nueva partida")
    public void BorrarGuardado()
    {
        contactos.Clear();
        entregas.Clear();
        candidatos.Clear();
        conversacionesGuardadas.Clear();
        avisoMostrado = false;
        sucio = false;

        try
        {
            if (System.IO.File.Exists(RutaGuardado))
            {
                System.IO.File.Delete(RutaGuardado);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Movil] No se pudo borrar movil.json: " + e.Message);
        }

        if (abierto)
        {
            Refrescar();
        }
    }

    Contacto BuscarContactoPorId(string id)
    {
        for (int i = 0; i < contactos.Count; i++)
        {
            if (contactos[i].id == id)
            {
                return contactos[i];
            }
        }
        return null;
    }

    // Si el NPC de un contacto cargado está en la escena, lo enlaza (para su foto y sus respuestas)
    NpcMovil Vincular(Contacto c)
    {
        if (c.npc != null)
        {
            return c.npc;
        }

        NpcMovil[] todos = FindObjectsOfType<NpcMovil>();
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i].Numero == c.id)
            {
                c.npc = todos[i];
                return c.npc;
            }
        }

        // Aún no tiene NpcMovil (se lo pone el móvil al hablar): se busca entre los NPC con diálogo
        NpcDialogo[] dialogos = FindObjectsOfType<NpcDialogo>();
        for (int i = 0; i < dialogos.Length; i++)
        {
            NpcMovil m = dialogos[i].GetComponent<NpcMovil>();
            if (m == null)
            {
                m = dialogos[i].gameObject.AddComponent<NpcMovil>();
            }

            if (m.Numero == c.id)
            {
                c.npc = m;
                return c.npc;
            }
        }

        return null;
    }

    // ---------- CONTACTOS ----------

    // Lo llama GestorDialogo cuando empieza una conversación.
    // El NPC solo te da su número cuando le toca (varias conversaciones, o una misión: mira NpcMovil).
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

        if (BuscarContacto(npcMovil) != null)
        {
            return;
        }

        if (npcMovil.RegistrarConversacion())
        {
            AnadirContacto(npcMovil);
        }
        else if (!candidatos.Contains(npcMovil))
        {
            candidatos.Add(npcMovil);                      // Ya has hablado con él: cuando se cumpla lo que falta, te dará el número
        }
    }

    // Añade el contacto sin más comprobaciones (también lo usa NpcMovil.Desbloquear)
    public void AnadirContacto(NpcMovil npc)
    {
        if (npc == null || BuscarContacto(npc) != null)
        {
            return;
        }

        CrearContacto(npc);

        GestorDialogo.Instancia.Aviso("Contacto nuevo: " + npc.Nombre + "   (" + teclaMovil + " para abrir el móvil)");

        string bienvenida = npc.Bienvenida();
        if (!string.IsNullOrEmpty(bienvenida))
        {
            RecibirMensaje(npc, bienvenida, Random.Range(3f, 6f));
        }

        if (abierto)
        {
            Refrescar();
        }
    }

    // Para que un NPC te escriba cuando quiera (desde una misión, un evento...).
    // Suena la notificación; el aviso en pantalla solo sale la primera vez.
    public void RecibirMensaje(NpcMovil npc, string texto, float retraso = 0f)
    {
        if (npc == null || string.IsNullOrEmpty(texto))
        {
            return;
        }

        Contacto c = BuscarContacto(npc);
        if (c == null)
        {
            c = CrearContacto(npc);
        }

        Entrega e = new Entrega();
        e.contacto = c;
        e.texto = texto;
        e.momento = Time.unscaledTime + Mathf.Max(0f, retraso);
        entregas.Add(e);
    }

    public void RecibirMensajeHistoria(string id, string nombre, string texto)
    {
        Contacto contacto = BuscarContactoPorId(id);
        if (contacto == null)
        {
            contacto = new Contacto { id=id,nombre=nombre };
            contactos.Add(contacto);
        }
        if (contacto.mensajes.Exists(m=>!m.mio && m.texto==texto)) return;
        contacto.mensajes.Add(new Mensaje(false,texto,Progreso.Instancia.FechaMundo.ToString("HH:mm")));
        contacto.sinLeer++;
        MoverArriba(contacto);
        MarcarCambio();
    }

    Contacto CrearContacto(NpcMovil npc)
    {
        Contacto nuevo = new Contacto();
        nuevo.npc = npc;
        nuevo.id = npc.Numero;
        nuevo.nombre = npc.Nombre;
        contactos.Insert(0, nuevo);
        MarcarCambio();

        if (contactos.Count > 1 && seleccion < contactos.Count - 1)
        {
            seleccion++;                                   // Que la selección siga en el mismo contacto
        }

        return nuevo;
    }

    Contacto BuscarContacto(NpcMovil npc)
    {
        string id = npc.Numero;
        for (int i = 0; i < contactos.Count; i++)
        {
            if (contactos[i].id == id)
            {
                contactos[i].npc = npc;                    // Por si venía de una partida guardada
                return contactos[i];
            }
        }
        return null;
    }

    // Los chats se ordenan por el último mensaje, como en WhatsApp
    void MoverArriba(Contacto c)
    {
        Contacto sel = (seleccion >= 0 && seleccion < contactos.Count) ? contactos[seleccion] : null;

        contactos.Remove(c);
        contactos.Insert(0, c);

        if (sel != null)
        {
            seleccion = contactos.IndexOf(sel);
        }
    }

    int TotalSinLeer()
    {
        int total = 0;
        for (int i = 0; i < contactos.Count; i++)
        {
            total += contactos[i].sinLeer;
        }
        return total;
    }

    bool Escribiendo(Contacto c)
    {
        if (esperando && contactoEsperando == c)
        {
            return true;
        }

        for (int i = 0; i < entregas.Count; i++)
        {
            if (entregas[i].contacto == c)
            {
                return true;
            }
        }

        return false;
    }

    // ---------- CADA FRAME ----------
    void Update()
    {
        presentacion.AntesDeAnimar();
        ProcesarRespuesta();
        ProcesarEntregas();
        ComprobarCandidatos();

        if (sucio && Time.unscaledTime >= proximoGuardado)
        {
            GuardarPartida();
        }

        if (toast != null && toast.activeSelf && Time.unscaledTime > toastHasta)
        {
            toast.SetActive(false);
        }

        Keyboard kb = Keyboard.current;

        if (kb == null || TransicionEscena.EnCurso)
        {
            return;
        }

        if (presentacion.Estado == PresentacionMovil.Fase.Cerrado)
        {
            if (kb[teclaMovil].wasPressedThisFrame && PuedeAbrir()) Abrir();
            return;
        }

        if (kb.escapeKey.wasPressedThisFrame || (!editandoBusqueda && textoAplicacion == null && kb[teclaMovil].wasPressedThisFrame))
        {
            Cerrar();
            return;
        }

        if (!presentacion.Interactivo) return;
        if (pantalla == Pantalla.Aplicacion && kb.backspaceKey.wasPressedThisFrame && textoAplicacion == null) { VolverApp(); return; }
        if (editandoBusqueda && kb.enterKey.wasPressedThisFrame)
        {
            SoltarTeclado();
            RefrescarContactos();
            return;
        }
        if (pantalla == Pantalla.Contactos && kb.backspaceKey.wasPressedThisFrame)
        {
            if (busqueda.Length > 0)
            {
                busqueda = busqueda.Substring(0, busqueda.Length - 1);
                paginaContactosIndice = 0;
                RefrescarContactos();
            }
            else IrA(Pantalla.Inicio);
            return;
        }
        if (pantalla == Pantalla.Ajustes && kb.backspaceKey.wasPressedThisFrame)
        {
            IrA(Pantalla.Inicio);
            return;
        }

        Mouse raton = Mouse.current;
        if (raton != null && LeerRaton(raton))
        {
            return;
        }

        bool aceptar = kb.fKey.wasPressedThisFrame
                       || kb.enterKey.wasPressedThisFrame
                       || kb.spaceKey.wasPressedThisFrame;
        if (aceptar) presentacion.Tocar();

        switch (pantalla)
        {
            case Pantalla.Inicio:
                ControlarInicio(kb, aceptar);
                break;
            case Pantalla.Chats:
                ControlarChats(kb, aceptar);
                break;
            case Pantalla.Chat:
                ControlarChat(kb, aceptar);
                break;
        }
    }

    void LateUpdate()
    {
        if (!abierto && presentacion.Estado == PresentacionMovil.Fase.Cerrado) return;
        presentacion.Actualizar(Time.unscaledDeltaTime);

        bool visible = presentacion.Estado != PresentacionMovil.Fase.Cerrado
            && presentacion.Pantalla != null && presentacion.Pantalla.gameObject.activeInHierarchy;
        if (panelMovil.activeSelf != visible) panelMovil.SetActive(visible);
        if (visible)
        {
            canvasObj.transform.SetPositionAndRotation(presentacion.Pantalla.position, presentacion.Pantalla.rotation);
            if (pantalla == Pantalla.Inicio) ActualizarHora();
            ActualizarAplicacion();
        }
        if (presentacion.Estado == PresentacionMovil.Fase.Cerrado)
        {
            abierto = false;
            CerrarAplicacion();
            actual = null;
            SoltarTeclado();
        }
    }

    void ActualizarHora()
    {
        var ahora = Progreso.Instancia.FechaMundo;
        int minuto = ahora.Hour * 60 + ahora.Minute;
        if (minutoMostrado == minuto) return;
        minutoMostrado = minuto;
        horaInicio.text = ahora.ToString("HH:mm");
    }

    void SoltarTeclado()
    {
        if (tecladoTexto != null) tecladoTexto.onTextInput -= EscribirBusqueda;
        tecladoTexto = null;
        editandoBusqueda = false;
    }

    void EscribirBusqueda(char caracter)
    {
        if (pantalla != Pantalla.Contactos || !presentacion.Interactivo
            || char.IsControl(caracter) || busqueda.Length >= 48) return;
        busqueda += caracter;
        paginaContactosIndice = 0;
        RefrescarContactos();
    }

    void ControlarInicio(Keyboard kb, bool aceptar)
    {
        int col = seleccionApp % AppsPorFila;
        int fila = seleccionApp / AppsPorFila;
        int filasTotales = zonasApp.Length / AppsPorFila;
        bool movido = false;

        if (kb.aKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.leftArrowKey.wasPressedThisFrame))
        {
            col = (col + AppsPorFila - 1) % AppsPorFila;
            movido = true;
        }
        if (kb.dKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.rightArrowKey.wasPressedThisFrame))
        {
            col = (col + 1) % AppsPorFila;
            movido = true;
        }
        if (kb.wKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.upArrowKey.wasPressedThisFrame))
        {
            fila = (fila + filasTotales - 1) % filasTotales;
            movido = true;
        }
        if (kb.sKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.downArrowKey.wasPressedThisFrame))
        {
            fila = (fila + 1) % filasTotales;
            movido = true;
        }

        if (movido)
        {
            seleccionApp = fila * AppsPorFila + col;
            RefrescarInicio();
        }
        else if (aceptar)
        {
            AbrirApp(seleccionApp);
        }
        else if (kb.backspaceKey.wasPressedThisFrame)
        {
            Cerrar();
        }
    }

    void ControlarChats(Keyboard kb, bool aceptar)
    {
        if (kb.backspaceKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.leftArrowKey.wasPressedThisFrame))
        {
            IrA(Pantalla.Inicio);
            return;
        }

        int n = contactos.Count;
        if (n == 0)
        {
            return;
        }

        if (kb.wKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.upArrowKey.wasPressedThisFrame))
        {
            seleccion = (seleccion - 1 + n) % n;
            Refrescar();
        }
        else if (kb.sKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.downArrowKey.wasPressedThisFrame))
        {
            seleccion = (seleccion + 1) % n;
            Refrescar();
        }
        else if (aceptar)
        {
            AbrirChat(seleccion);
        }
    }

    void ControlarChat(Keyboard kb, bool aceptar)
    {
        if (kb.backspaceKey.wasPressedThisFrame || (!ConduccionCiudad.AlVolante && kb.leftArrowKey.wasPressedThisFrame))
        {
            VolverAChats();
            return;
        }

        if (aceptar && !esperando)
        {
            EnviarMensaje(actual);
            return;
        }

        // Subir y bajar por el historial (mantener pulsado)
        float dir = 0f;
        if (kb.wKey.isPressed || (!ConduccionCiudad.AlVolante && kb.upArrowKey.isPressed))
        {
            dir += 1f;
        }
        if (kb.sKey.isPressed || (!ConduccionCiudad.AlVolante && kb.downArrowKey.isPressed))
        {
            dir -= 1f;
        }

        if (dir != 0f)
        {
            MoverScroll(dir * 600f * Time.unscaledDeltaTime);
        }
    }

    // Devuelve true si el clic ha hecho algo
    bool LeerRaton(Mouse raton)
    {
        Vector2 p = raton.position.ReadValue();
        if (LeerArrastreMapa(raton,p)) return true;

        if (pantalla == Pantalla.Chat)
        {
            float rueda = raton.scroll.ReadValue().y;
            if (rueda != 0f)
            {
                MoverScroll(Mathf.Sign(rueda) * 90f);
            }
        }

        if (pantalla == Pantalla.Contactos && raton.scroll.ReadValue().y != 0f)
        {
            paginaContactosIndice += raton.scroll.ReadValue().y < 0f ? 1 : -1;
            RefrescarContactos();
        }
        if (pantalla == Pantalla.Chats && contactos.Count > 0 && raton.scroll.ReadValue().y != 0f)
        {
            seleccion = Mathf.Clamp(seleccion + (raton.scroll.ReadValue().y < 0f ? 1 : -1), 0, contactos.Count - 1);
            RefrescarChats();
        }

        if (!raton.leftButton.wasPressedThisFrame)
        {
            return false;
        }

        if (pantalla == Pantalla.Aplicacion && PulsarAplicacion(p)) return true;
        if (Dentro(inicioFisico, p))
        {
            presentacion.Tocar();
            IrA(Pantalla.Inicio);
            return true;
        }
        if (pantalla == Pantalla.Contactos)
        {
            if (Dentro(altaContacto, p))
            {
                AbrirAplicacion(App.Alta);
                return true;
            }
            if (Dentro(campoBusqueda, p))
            {
                if (!editandoBusqueda)
                {
                    tecladoTexto = Keyboard.current;
                    editandoBusqueda = tecladoTexto != null;
                    if (editandoBusqueda) tecladoTexto.onTextInput += EscribirBusqueda;
                }
                RefrescarContactos();
                return true;
            }
            SoltarTeclado();
            if (Dentro(borrarContacto, p) && seleccionadoContacto != null)
            {
                presentacion.Tocar();
                if (confirmarBorrado) EliminarContacto();
                else confirmarBorrado = true;
                RefrescarContactos();
                return true;
            }
            for (int i = 0; i < zonasContacto.Length; i++)
                if (Dentro(zonasContacto[i], p))
                {
                    presentacion.Tocar();
                    seleccionadoContacto = resultados[paginaContactosIndice * zonasContacto.Length + i];
                    confirmarBorrado = false;
                    RefrescarContactos();
                    return true;
                }
            return false;
        }
        if (pantalla == Pantalla.Ajustes)
        {
            if (!Dentro(cambiarTema, p)) return false;
            presentacion.Tocar();
            tema = (tema + 1) % tonosInicio.Length;
            textoTema.text = "Fondo  ·  " + nombresTema[tema];
            MarcarCambio();
            return true;
        }
        if (!Dentro((RectTransform)canvasObj.transform, p)) return false;
        presentacion.Tocar();

        switch (pantalla)
        {
            case Pantalla.Inicio:
                for (int i = 0; i < zonaApp.Length; i++)
                {
                    if (Dentro(zonaApp[i], p))
                    {
                        seleccionApp = i;
                        AbrirApp(i);
                        return true;
                    }
                }
                break;

            case Pantalla.Chats:
                for (int r = 0; r < FilasVisibles; r++)
                {
                    if (filas[r].raiz.activeSelf && Dentro(filas[r].zona, p))
                    {
                        AbrirChat(filaIndice[r]);
                        return true;
                    }
                }
                break;

            default:
                if (Dentro(zonaAtras, p))
                {
                    VolverAChats();
                    return true;
                }
                if (Dentro(cambiarRespuesta, p) && respuestasAlternativas != null && respuestasAlternativas.Length > 0)
                {
                    respuestaElegida = (respuestaElegida + 1) % (respuestasAlternativas.Length + 1);
                    RefrescarChat();
                    return true;
                }
                if (Dentro(zonaEnviar, p))
                {
                    if (!esperando)
                    {
                        EnviarMensaje(actual);
                    }
                    return true;
                }
                break;
        }

        return false;
    }

    bool Dentro(RectTransform rt, Vector2 pantallaPos)
    {
        return rt != null
               && rt.gameObject.activeInHierarchy
               && RectTransformUtility.RectangleContainsScreenPoint(rt, pantallaPos, presentacion.Camara);
    }

    bool PuedeAbrir()
    {
        if (InventarioJugador.Ocupado || Time.timeScale <= 0f)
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

        return jugador != null && (ConduccionCiudad.AlVolante || (jugador.enabled && jugador.PuedeUsarMovil));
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
        if (!InventarioJugador.ParaMovil()) return;
        if (!presentacion.Abrir(jugador)) return;
        abierto = true;
        actual = null;
        seleccion = Mathf.Clamp(seleccion, 0, Mathf.Max(0, contactos.Count - 1));
        canvasTelefono.worldCamera = presentacion.Camara;
        AbrirAplicacion(App.Bloqueo);
    }

    internal void AbrirTrasGuardarEquipo()
    {
        if (!Abierto && PuedeAbrir()) Abrir();
    }

    void Cerrar()
    {
        CerrarAplicacion();
        presentacion.SolicitarCierre();
        SoltarTeclado();
    }

    // ---------- NAVEGAR ----------
    void IrA(Pantalla nueva)
    {
        if (nueva != Pantalla.Aplicacion) CerrarAplicacion();
        pantalla = nueva;

        paginaInicio.SetActive(nueva == Pantalla.Inicio);
        paginaChats.SetActive(nueva == Pantalla.Chats);
        paginaChat.SetActive(nueva == Pantalla.Chat);
        paginaContactos.SetActive(nueva == Pantalla.Contactos);
        paginaAjustes.SetActive(nueva == Pantalla.Ajustes);
        paginaAplicacion.SetActive(nueva == Pantalla.Aplicacion);
        inicioFisico.gameObject.SetActive(nueva != Pantalla.Inicio && nueva != Pantalla.Aplicacion);
        SoltarTeclado();
        if (nueva == Pantalla.Contactos)
        {
            busqueda = "";
            paginaContactosIndice = 0;
            seleccionadoContacto = null;
            confirmarBorrado = false;
        }

        Sprite s = null;
        Color color = new Color(0.08f, 0.12f, 0.19f);

        switch (nueva)
        {
            case Pantalla.Inicio:
                color = Color.Lerp(new Color(.045f,.08f,.12f), tonosInicio[tema], tema == 0 ? .022f : .11f);
                break;
            case Pantalla.Chats:
                s = imagenChats;
                color = new Color(0.957f, 0.941f, 0.906f);
                break;
            case Pantalla.Chat:
                s = imagenChat;
                color = new Color(0.918f, 0.894f, 0.843f);
                break;
        }

        fondo.sprite = s;
        fondo.color = s != null ? Color.white : color;

        Refrescar();
    }

    void AbrirApp(int i)
    {
        switch (i)
        {
            case 0: IrA(Pantalla.Chats); break;
            case 1: IrA(Pantalla.Contactos); break;
            case 2: AbrirAplicacion(App.Mapa); break;
            case 3: AbrirAplicacion(App.Misiones); break;
            case 4: AbrirAplicacion(App.Notas); break;
            case 5: AbrirAplicacion(App.Ajustes); break;
            case 6: AbrirAplicacion(App.Avisos); break;
            case 7: AbrirAplicacion(App.Musica); break;
            case 8: AbrirAplicacion(App.Llamadas); break;
        }
    }

    void AbrirChat(int indice)
    {
        if (indice < 0 || indice >= contactos.Count)
        {
            return;
        }

        seleccion = indice;
        actual = contactos[indice];
        if (actual.sinLeer > 0)
        {
            actual.sinLeer = 0;
            MarcarCambio();
        }
        scrollChat = 0f;
        IrA(Pantalla.Chat);
    }

    void VolverAChats()
    {
        actual = null;
        IrA(Pantalla.Chats);
    }

    void MostrarToast(string texto)
    {
        toastTxt.text = texto;
        toast.SetActive(true);
        toastHasta = Time.unscaledTime + 2f;
    }

    void MoverScroll(float cantidad)
    {
        float max = Mathf.Max(0f, alturaContenido - altoVista);
        scrollChat = Mathf.Clamp(scrollChat + cantidad, 0f, max);
        contenidoChat.anchoredPosition = new Vector2(0f, -scrollChat);
    }

    // ---------- MENSAJES ----------
    void EnviarMensaje(Contacto contacto)
    {
        if (contacto == null)
        {
            return;
        }

        contacto.mensajes.Add(new Mensaje(true, RespuestaActual()));
        MoverArriba(contacto);
        MarcarCambio();

        esperando = true;
        contactoEsperando = contacto;
        momentoRespuesta = Time.unscaledTime + Random.Range(esperaMinima, esperaMaxima);
        scrollChat = 0f;

        Refrescar();
    }

    // El NPC ya ha "pensado" su respuesta: aquí decide qué contesta (y puede dar una misión con los efectos de su .json)
    void ProcesarRespuesta()
    {
        if (!esperando || Time.unscaledTime < momentoRespuesta)
        {
            return;
        }

        Contacto contacto = contactoEsperando;
        esperando = false;
        contactoEsperando = null;

        if (contacto == null)
        {
            return;
        }

        NpcMovil npcResp = Vincular(contacto);

        List<string> respuestas;
        if (npcResp != null)
        {
            respuestas = npcResp.Responder();
        }
        else
        {
            // Su NPC no está en esta escena (por ejemplo, tras cargar la partida en otro sitio)
            respuestas = new List<string> { "No puedo hablar ahora, te escribo luego." };
        }
        MarcarCambio();
        float momento = Time.unscaledTime;

        for (int i = 0; i < respuestas.Count; i++)
        {
            if (i > 0)
            {
                momento += esperaEntreMensajes * Random.Range(0.8f, 1.5f);
            }

            Entrega e = new Entrega();
            e.contacto = contacto;
            e.texto = respuestas[i];
            e.momento = momento;
            entregas.Add(e);
        }

        if (abierto)
        {
            Refrescar();
        }
    }

    // Si cumples lo que pedía un NPC (misión completada, flag...), te da el número en cuanto acaba la conversación
    void ComprobarCandidatos()
    {
        if (candidatos.Count == 0 || Time.unscaledTime < proximaComprobacion)
        {
            return;
        }

        proximaComprobacion = Time.unscaledTime + 0.5f;

        if (GestorDialogo.Instancia.Activo)
        {
            return;
        }

        for (int i = candidatos.Count - 1; i >= 0; i--)
        {
            NpcMovil npc = candidatos[i];

            if (npc == null)
            {
                candidatos.RemoveAt(i);
            }
            else if (npc.CumpleRequisitos())
            {
                candidatos.RemoveAt(i);
                AnadirContacto(npc);
            }
        }
    }

    void ProcesarEntregas()
    {
        int i = 0;
        while (i < entregas.Count)
        {
            if (entregas[i].momento <= Time.unscaledTime)
            {
                Entrega e = entregas[i];
                entregas.RemoveAt(i);
                Entregar(e.contacto, e.texto);
            }
            else
            {
                i++;
            }
        }
    }

    // Llega un mensaje: suena, y solo la primera vez sale el cartel
    void Entregar(Contacto c, string texto)
    {
        c.mensajes.Add(new Mensaje(false, texto));
        MoverArriba(c);
        MarcarCambio();

        bool viendoChat = abierto && pantalla == Pantalla.Chat && actual == c;

        if (viendoChat)
        {
            scrollChat = 0f;
        }
        else
        {
            c.sinLeer++;
        }

        ReproducirSonido();

        if (!abierto)
        {
            AvisarPrimeraVez();
        }

        if (abierto)
        {
            Refrescar();
        }
    }

    void ReproducirSonido()
    {
        if (sonidoNotificacion != null && audioFuente != null)
        {
            if (datosApps.sonidos) audioFuente.PlayOneShot(sonidoNotificacion, volumenNotificacion * datosApps.volumen);
        }
    }

    void AvisarPrimeraVez()
    {
        if (avisarSoloLaPrimeraVez && avisoMostrado)
        {
            return;
        }

        if (!datosApps.notificaciones) return;
        avisoMostrado = true;
        GestorDialogo.Instancia.Aviso("Te ha llegado un mensaje. Pulsa " + teclaMovil + " para abrir el móvil");
    }

    // ---------- DIBUJAR ----------
    void Refrescar()
    {
        switch (pantalla)
        {
            case Pantalla.Inicio:
                RefrescarInicio();
                break;
            case Pantalla.Chats:
                RefrescarChats();
                break;
            case Pantalla.Chat:
                RefrescarChat();
                break;
            case Pantalla.Contactos:
                RefrescarContactos();
                break;
            case Pantalla.Ajustes:
                textoTema.text = "Fondo  ·  " + nombresTema[tema];
                break;
        }
    }

    void RefrescarInicio()
    {
        Colocar(selApp.rectTransform, Expandir(zonasApp[seleccionApp], 10f));

        int total = TotalSinLeer();
        string numero = total > 99 ? "99+" : total.ToString();

        for (int i = 0; i < insigniasApp.Length; i++)
        {
            insigniasApp[i].SetActive(total > 0);
            insigniasTxt[i].text = numero;
        }

    }

    void RefrescarChats()
    {
        int n = contactos.Count;
        int inicio = Mathf.Clamp(seleccion - FilasVisibles / 2, 0, Mathf.Max(0, n - FilasVisibles));
        float anchoNombre = 380f * k;

        vacioTxt.gameObject.SetActive(n == 0);

        for (int r = 0; r < FilasVisibles; r++)
        {
            FilaUI f = filas[r];
            int idx = inicio + r;
            filaIndice[r] = idx;

            if (idx >= n)
            {
                f.raiz.SetActive(false);
                continue;
            }

            f.raiz.SetActive(true);

            Contacto c = contactos[idx];
            Mensaje ultimo = c.mensajes.Count > 0 ? c.mensajes[c.mensajes.Count - 1] : null;

            f.fondo.color = idx == seleccion ? colorSeleccion : new Color(1f, 1f, 1f, 0f);
            PonerAvatar(f.avatar, c);

            Recortar(f.nombre, c.nombre, anchoNombre);

            string preview = "Toca para escribir";
            if (ultimo != null)
            {
                preview = (ultimo.mio ? "Tú: " : "") + ultimo.texto.Replace("\n", " ");
            }
            Recortar(f.preview, preview, anchoNombre);

            f.hora.text = ultimo != null ? ultimo.hora : "";
            f.hora.color = c.sinLeer > 0 ? colorVerde : colorGris;

            f.insignia.SetActive(c.sinLeer > 0);
            f.numero.text = c.sinLeer > 99 ? "99+" : c.sinLeer.ToString();
        }

    }

    void RefrescarChat()
    {
        if (actual == null)
        {
            return;
        }

        PonerAvatar(avatarCabecera, actual);
        Recortar(nombreCabecera, actual.nombre, 320f * k);
        estadoCabecera.text = Escribiendo(actual) ? "escribiendo..." : "en línea";

        if (esperando)
        {
            barraTxt.text = "Esperando respuesta...";
            barraTxt.color = new Color(0.62f, 0.66f, 0.70f);
        }
        else
        {
            barraTxt.text = RespuestaActual();
            barraTxt.color = new Color(0.25f, 0.30f, 0.34f);
        }

        // Se vuelven a dibujar las burbujas, de la más nueva (abajo) a la más vieja (arriba)
        for (int i = contenidoChat.childCount - 1; i >= 0; i--)
        {
            GameObject viejo = contenidoChat.GetChild(i).gameObject;
            viejo.SetActive(false);
            Destroy(viejo);
        }

        float y = padAbajo;
        Mensaje posterior = null;
        int desde = Mathf.Max(0, actual.mensajes.Count - MaxMensajes);

        for (int i = actual.mensajes.Count - 1; i >= desde; i--)
        {
            Mensaje m = actual.mensajes[i];

            if (posterior != null)
            {
                y += posterior.mio != m.mio ? sepDistinto : sepMismo;
            }

            float alto;
            CrearBurbuja(contenidoChat, m, y, out alto);
            y += alto;
            posterior = m;
        }

        alturaContenido = y + padArriba;
        contenidoChat.sizeDelta = new Vector2(0f, alturaContenido);
        MoverScroll(0f);                                   // Recoloca y respeta los límites
    }

    string RespuestaActual() => respuestaElegida > 0 && respuestasAlternativas != null
        && respuestaElegida <= respuestasAlternativas.Length ? respuestasAlternativas[respuestaElegida - 1] : mensajePreguntar;

    // Una burbuja de WhatsApp: verde y a la derecha si es tuya, blanca y a la izquierda si es del NPC
    void CrearBurbuja(Transform padre, Mensaje m, float y, out float alto)
    {
        GameObject b = new GameObject("Burbuja", typeof(RectTransform), typeof(Image));
        b.transform.SetParent(padre, false);

        Image img = b.GetComponent<Image>();
        Redondear(img, radioBurbuja);
        img.color = m.mio ? colorMio : colorSuyo;
        img.raycastTarget = false;

        Text txt = TextoLibre("Texto", b.transform, fuenteMsg, TextAnchor.UpperLeft, colorTexto, false);
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.text = m.texto;

        Text hora = TextoLibre("Hora", b.transform, fuenteHora, TextAnchor.LowerRight, colorGris, false);
        hora.text = m.hora;

        float maxTexto = maxBurbuja - 2f * padX;
        float prefTexto = txt.preferredWidth + 2f;
        float anchoHora = hora.preferredWidth + 2f;
        float altoHora = fuenteHora * 1.3f;
        float anchoTexto = Mathf.Min(prefTexto, maxTexto);

        RectTransform rt = txt.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(anchoTexto, 10f);
        float altoTexto = txt.preferredHeight;             // Medido con el ancho ya puesto
        rt.sizeDelta = new Vector2(anchoTexto, altoTexto);
        rt.anchoredPosition = new Vector2(padX, -padArriba);

        float hueco = 8f * k;
        bool unaLinea = prefTexto <= maxTexto && m.texto.IndexOf('\n') < 0;
        float anchoB;
        float altoB;

        if (unaLinea && anchoTexto + hueco + anchoHora <= maxTexto)
        {
            // La hora va a la derecha, en la misma línea
            anchoB = padX * 2f + anchoTexto + hueco + anchoHora;
            altoB = padArriba + altoTexto + padAbajo;
        }
        else
        {
            // La hora va debajo
            anchoB = padX * 2f + Mathf.Max(anchoTexto, anchoHora);
            altoB = padArriba + altoTexto + altoHora * 0.8f + padAbajo;
        }

        RectTransform rh = hora.rectTransform;
        rh.anchorMin = new Vector2(1f, 0f);
        rh.anchorMax = new Vector2(1f, 0f);
        rh.pivot = new Vector2(1f, 0f);
        rh.sizeDelta = new Vector2(anchoHora, altoHora);
        rh.anchoredPosition = new Vector2(-padX, padAbajo * 0.7f);

        RectTransform rb = b.GetComponent<RectTransform>();
        float lado = m.mio ? 1f : 0f;
        rb.anchorMin = new Vector2(lado, 0f);
        rb.anchorMax = new Vector2(lado, 0f);
        rb.pivot = new Vector2(lado, 0f);
        rb.sizeDelta = new Vector2(anchoB, altoB);
        rb.anchoredPosition = new Vector2(m.mio ? -margenLado : margenLado, y);

        alto = altoB;
    }

    // Acorta el texto con "…" hasta que cabe en el ancho dado
    void Recortar(Text t, string s, float maxAncho)
    {
        t.text = s;

        if (t.preferredWidth <= maxAncho)
        {
            return;
        }

        string corto = s;
        while (corto.Length > 1)
        {
            corto = corto.Substring(0, corto.Length - 1);
            t.text = corto.TrimEnd() + "…";

            if (t.preferredWidth <= maxAncho)
            {
                break;
            }
        }
    }

    // ---------- FOTOS DE PERFIL ----------
    void PonerAvatar(AvatarUI a, Contacto c)
    {
        NpcMovil npc = Vincular(c);

        if (npc != null && npc.fotoPerfil != null)
        {
            a.foto.sprite = npc.fotoPerfil;
            a.foto.color = Color.white;
            a.inicial.gameObject.SetActive(false);
        }
        else
        {
            string nombre = c.nombre;
            a.foto.sprite = null;
            a.foto.color = ColorDeNombre(nombre);
            a.inicial.text = string.IsNullOrEmpty(nombre) ? "?" : nombre.Substring(0, 1).ToUpperInvariant();
            a.inicial.gameObject.SetActive(true);
        }
    }

    static Color ColorDeNombre(string nombre)
    {
        int h = 17;
        if (nombre != null)
        {
            for (int i = 0; i < nombre.Length; i++)
            {
                h = h * 31 + nombre[i];
            }
        }
        return coloresAvatar[(h & 0x7fffffff) % coloresAvatar.Length];
    }

    // ---------- CREAR LA INTERFAZ ----------
    void CrearInterfaz()
    {
        k = altoMovil / H;

        CargarRecursos();

        audioFuente = gameObject.AddComponent<AudioSource>();
        audioFuente.playOnAwake = false;
        audioFuente.spatialBlend = 0f;

        padX = 18f * k;
        padArriba = 10f * k;
        padAbajo = 9f * k;
        margenLado = 16f * k;
        fuenteMsg = 33f * k;
        fuenteHora = 22f * k;
        radioBurbuja = 14f * k;
        sepMismo = 6f * k;
        sepDistinto = 14f * k;
        anchoVista = zonaMensajes.width * k;
        altoVista = zonaMensajes.height * k;
        maxBurbuja = anchoVista * 0.80f;

        canvasObj = new GameObject("Pantalla del teléfono", typeof(RectTransform), typeof(Canvas), typeof(RectMask2D));
        canvasObj.layer = 2;
        canvasObj.transform.SetParent(transform, false);
        canvasTelefono = canvasObj.GetComponent<Canvas>();
        canvasTelefono.renderMode = RenderMode.WorldSpace;
        canvasTelefono.sortingOrder = ordenCanvas;
        RectTransform ventana = (RectTransform)canvasObj.transform;
        ventana.sizeDelta = new Vector2(710f * k, 1370f * k);
        ventana.localScale = new Vector3(0.075f / ventana.sizeDelta.x, 0.145f / ventana.sizeDelta.y, 0.0001f);

        GameObject marcoObj = new GameObject("Interfaz", typeof(RectTransform));
        marcoObj.layer = canvasObj.layer;
        marcoObj.transform.SetParent(canvasObj.transform, false);
        RectTransform marco = marcoObj.GetComponent<RectTransform>();
        marco.anchorMin = marco.anchorMax = marco.pivot = new Vector2(0.5f, 0.5f);
        marco.anchoredPosition = new Vector2(-2f * k, -7f * k);
        marco.sizeDelta = new Vector2(altoMovil * W / H, altoMovil);
        panelMovil = marcoObj;

        fondo = CrearImagen("Fondo", marco, new Rect(0f, 0f, W, H), Color.white);

        paginaInicio = Zona(marco, "Inicio", new Rect(0f, 0f, W, H)).gameObject;
        paginaChats = Zona(marco, "Chats", new Rect(0f, 0f, W, H)).gameObject;
        paginaChat = Zona(marco, "Chat", new Rect(0f, 0f, W, H)).gameObject;

        ConstruirInicio(paginaInicio.transform);
        ConstruirChats(paginaChats.transform);
        ConstruirChat(paginaChat.transform);

        paginaContactos = Zona(marco, "Contactos", new Rect(0, 0, W, H)).gameObject;
        paginaAjustes = Zona(marco, "Ajustes", new Rect(0, 0, W, H)).gameObject;
        ConstruirOpciones();
        paginaAplicacion = Zona(marco, "Aplicaciones", new Rect(0, 0, W, H)).gameObject;
        paginaAplicacion.SetActive(false);
        inicioFisico = CrearImagen("Inicio", marco, new Rect(380, 1410, 264, 44), new Color(0.07f, 0.11f, 0.18f)).rectTransform;
        NuevoTexto("Inicio", inicioFisico, new Rect(0, 0, W, H), 30, TextAnchor.MiddleCenter, Color.white, true).text = "Inicio";
        paginaContactos.SetActive(false);
        paginaAjustes.SetActive(false);

        paginaInicio.SetActive(false);
        paginaChats.SetActive(false);
        paginaChat.SetActive(false);
        panelMovil.SetActive(false);
    }

    void ConstruirOpciones()
    {
        Transform lista = paginaContactos.transform;
        NuevoTexto("Agenda", lista, new Rect(190, 146, 645, 88), 60, TextAnchor.MiddleLeft, Color.white, true).text = "Contactos";
        campoBusqueda = CrearImagen("Campo", lista, new Rect(190, 255, 645, 80), new Color(0.14f, 0.21f, 0.31f)).rectTransform;
        textoBusqueda = NuevoTexto("Buscar", lista, new Rect(212, 255, 600, 80), 37, TextAnchor.MiddleLeft, Color.white, false);
        for (int i = 0; i < zonasContacto.Length; i++)
        {
            float y = 365 + 126 * i;
            var fila = CrearImagen("Contacto", lista, new Rect(190, y, 645, 108), new Color(0.13f, 0.19f, 0.28f));
            zonasContacto[i] = fila.rectTransform;
            fotosContacto[i] = CrearAvatar(fila.transform, new Rect(28, 175, 127, 1186));
            nombresContacto[i] = NuevoTexto("Nombre y número", fila.transform, new Rect(178, 0, 814, H), 37, TextAnchor.MiddleLeft, Color.white, false);
        }
        borrarContacto = CrearImagen("Eliminar", lista, new Rect(190, 1180, 645, 92), new Color(0.38f, 0.16f, 0.2f)).rectTransform;
        NuevoTexto("Eliminar", borrarContacto, new Rect(0, 0, W, H), 35, TextAnchor.MiddleCenter, Color.white, true);
        altaContacto = CrearImagen("Añadir contacto", lista, new Rect(190, 1290, 645, 93), new Color(.16f,.25f,.35f)).rectTransform;
        NuevoTexto("Añadir", altaContacto, new Rect(0, 0, W, H), 35, TextAnchor.MiddleCenter, Color.white, true).text = "+ Añadir contacto";

        Transform ajustes = paginaAjustes.transform;
        NuevoTexto("Ajustes", ajustes, new Rect(190, 146, 645, 88), 60, TextAnchor.MiddleLeft, Color.white, true).text = "Ajustes";
        cambiarTema = CrearImagen("Cambiar fondo", ajustes, new Rect(190, 315, 645, 128), new Color(0.14f, 0.21f, 0.31f)).rectTransform;
        textoTema = NuevoTexto("Fondo", cambiarTema, new Rect(46, 0, 920, H), 40, TextAnchor.MiddleLeft, Color.white, true);
        NuevoTexto("Ayuda", ajustes, new Rect(190, 484, 645, 80), 32, TextAnchor.MiddleLeft, Color.white, false).text = "Pulsa para cambiar el color del fondo.";
    }

    void RefrescarContactos()
    {
        resultados.Clear();
        foreach (Contacto c in contactos)
            if (c.nombre.IndexOf(busqueda, System.StringComparison.CurrentCultureIgnoreCase) >= 0
                || c.id.IndexOf(busqueda, System.StringComparison.OrdinalIgnoreCase) >= 0)
                resultados.Add(c);
        paginaContactosIndice = Mathf.Clamp(paginaContactosIndice, 0, Mathf.Max(0, (resultados.Count - 1) / zonasContacto.Length));
        textoBusqueda.text = busqueda.Length > 0 ? "Buscar: " + busqueda
            : editandoBusqueda ? "Escribe nombre o número" : "Pulsa para buscar";
        for (int i = 0; i < zonasContacto.Length; i++)
        {
            int pos = paginaContactosIndice * zonasContacto.Length + i;
            zonasContacto[i].gameObject.SetActive(pos < resultados.Count);
            if (pos >= resultados.Count) continue;
            Contacto c = resultados[pos];
            zonasContacto[i].GetComponent<Image>().color = c == seleccionadoContacto
                ? new Color(0.22f, 0.36f, 0.49f) : new Color(0.13f, 0.19f, 0.28f);
            nombresContacto[i].text = c.nombre + "\n" + c.id;
            PonerAvatar(fotosContacto[i], c);
        }
        borrarContacto.gameObject.SetActive(seleccionadoContacto != null);
        borrarContacto.GetComponentInChildren<Text>().text = confirmarBorrado
            ? "Confirma eliminar contacto e historial" : "Eliminar contacto";
    }

    void EliminarContacto()
    {
        Contacto contacto = seleccionadoContacto;
        contactos.Remove(contacto);
        entregas.RemoveAll(e => e.contacto == contacto);
        if (contactoEsperando == contacto)
        {
            contactoEsperando = null;
            esperando = false;
        }
        seleccionadoContacto = null;
        confirmarBorrado = false;
        MarcarCambio();
    }

    void CargarRecursos()
    {
        if (imagenChats == null) imagenChats = CargarSprite("movil_chats");
        if (imagenChat == null) imagenChat = CargarSprite("movil_chat");

        if (sonidoNotificacion == null) sonidoNotificacion = Resources.Load<AudioClip>("Movil/notificacion");

        // Letra de la guía de estilo (Barlow). Si no estuviera, se usa la Roboto de antes.
        Font barlow = Resources.Load<Font>("UI/Fuentes/Barlow-Medium");
        Font barlowNegrita = Resources.Load<Font>("UI/Fuentes/Barlow-SemiBold");
        if (barlow != null) fuenteRegular = barlow;
        if (barlowNegrita != null) fuenteNegrita = barlowNegrita;
        if (fuenteRegular == null) fuenteRegular = Resources.Load<Font>("Movil/Roboto-Regular");
        if (fuenteNegrita == null) fuenteNegrita = Resources.Load<Font>("Movil/Roboto-Bold");

        fuente = fuenteRegular;
        fuenteBold = fuenteNegrita;

        if (fuente == null)
        {
            fuente = Font.CreateDynamicFontFromOSFont(new string[] { "Roboto", "Arial", "Helvetica", "Liberation Sans", "DejaVu Sans" }, 32);
        }
        if (fuenteBold == null)
        {
            fuenteBold = fuente;
        }

        if (imagenChats == null || imagenChat == null)
        {
            Debug.LogWarning("[Movil] Faltan imágenes en Assets/Resources/Movil (movil_chats, movil_chat). Se dibuja un fondo liso.");
        }

        spriteRedondeado = CrearSpriteRedondeado(64, 24, true);
        spriteCirculo = CrearSpriteRedondeado(128, 64, false);
    }

    static Sprite CargarSprite(string nombre)
    {
        Sprite s = Resources.Load<Sprite>("Movil/" + nombre);
        if (s != null)
        {
            return s;
        }

        // Por si la imagen se importó como textura normal y no como Sprite
        Texture2D t = Resources.Load<Texture2D>("Movil/" + nombre);
        if (t != null)
        {
            return Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        }

        return null;
    }

    // Rectángulo con las esquinas redondas (o un círculo si radio = tam / 2) dibujado por código
    static Sprite CrearSpriteRedondeado(int tam, int radio, bool conBorde)
    {
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[tam * tam];

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float fx = x + 0.5f;
                float fy = y + 0.5f;
                float cx = Mathf.Clamp(fx, radio, tam - radio);
                float cy = Mathf.Clamp(fy, radio, tam - radio);
                float d = Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy)) - radio;
                byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                px[y * tam + x] = new Color32(255, 255, 255, a);
            }
        }

        t.SetPixels32(px);
        t.Apply();

        Vector4 borde = conBorde ? new Vector4(radio, radio, radio, radio) : Vector4.zero;
        return Sprite.Create(t, new Rect(0f, 0f, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, borde);
    }

    // --- Pantalla de inicio ---
    void ConstruirInicio(Transform pagina)
    {
        horaInicio = NuevoTexto("Hora", pagina, new Rect(188, 98, 135, 60), 37, TextAnchor.MiddleLeft, Color.white, true);
        NuevoTexto("Cerrar", pagina, new Rect(190, 1120, 644, 56), 29, TextAnchor.MiddleCenter, Color.white, false)
            .text = teclaMovil + " / Esc · Guardar teléfono";
        NuevoTexto("Inicio", pagina, new Rect(198, 172, 620, 88), 68, TextAnchor.MiddleLeft, Color.white, true)
            .text = "Inicio";
        NuevoTexto("Estado", pagina, new Rect(620, 98, 194, 60), 30, TextAnchor.MiddleRight, Color.white, false)
            .text = "▮▮▮   100%";
        string[] signos = { "••", "C", "◇", "✓", "≡", "⚙", "!", "♪", "☎" };
        selApp = CrearImagen("Seleccion", pagina, zonasApp[0], new Color(1f, 1f, 1f, 0.28f));
        Redondear(selApp, 20f * k);
        selApp.gameObject.SetActive(false);                // Sin cuadrado gris sobre el icono

        zonaApp = new RectTransform[zonasApp.Length];
        for (int i = 0; i < zonasApp.Length; i++)
        {
            Rect z = zonasApp[i];
            const float extra = 55f;
            var baldosa = CrearImagen(nombresApp[i], pagina, new Rect(z.x - 8, z.y - 5, z.width + 16, z.height + 49),
                new Color(.075f + (i % 3) * .025f, .17f, .24f, 1f));
            Redondear(baldosa, 15f);
            NuevoTexto("Icono", pagina, new Rect(z.x, z.y + 6, z.width, 88), 57, TextAnchor.MiddleCenter,
                new Color(.92f,.78f,.52f), true).text = signos[i];
            NuevoTexto("Nombre", pagina, new Rect(z.x - 8, z.y + 92, z.width + 16, 54), 27,
                TextAnchor.MiddleCenter, Color.white, true).text = nombresApp[i];
            zonaApp[i] = Zona(pagina, "App" + i, new Rect(z.x - 10f, z.y - 5f, z.width + 20f, z.height + extra));
        }

        // Globito rojo con los mensajes sin leer (en el icono de arriba y en el del dock)
        int[] conBadge = { 0, 6 };
        for (int b = 0; b < conBadge.Length; b++)
        {
            Rect z = zonasApp[conBadge[b]];
            Image rojo = CrearImagen("Insignia", pagina, new Rect(z.xMax - 26f, z.y - 16f, 46f, 46f), new Color(1f, 0.23f, 0.19f));
            rojo.sprite = spriteCirculo;

            Text num = TextoLleno("Numero", rojo.transform, 28f * k, TextAnchor.MiddleCenter, Color.white, true);
            insigniasApp[b] = rojo.gameObject;
            insigniasTxt[b] = num;
        }

        Image cajaToast = CrearImagen("Aviso", pagina, new Rect(170f, 1100f, 685f, 76f), new Color(0f, 0f, 0f, 0.78f));
        Redondear(cajaToast, 14f);
        toastTxt = TextoLleno("Texto", cajaToast.transform, 29f * k, TextAnchor.MiddleCenter, Color.white, false);
        toast = cajaToast.gameObject;
        toast.SetActive(false);
    }

    // --- Pantalla de chats ---
    void ConstruirChats(Transform pagina)
    {
        for (int r = 0; r < FilasVisibles; r++)
        {
            float y = zonaListaChats.y + r * AltoFila;
            FilaUI f = new FilaUI();

            f.raiz = Zona(pagina, "Fila" + r, new Rect(0f, 0f, W, H)).gameObject;
            f.zona = Zona(f.raiz.transform, "Zona", new Rect(zonaListaChats.x, y, zonaListaChats.width, AltoFila));
            f.fondo = f.zona.gameObject.AddComponent<Image>();
            f.fondo.raycastTarget = false;
            f.fondo.color = new Color(1f, 1f, 1f, 0f);

            f.avatar = CrearAvatar(f.raiz.transform, new Rect(190f, y + 20f, 100f, 100f));
            f.nombre = NuevoTexto("Nombre", f.raiz.transform, new Rect(312f, y + 22f, 400f, 50f), 37f, TextAnchor.MiddleLeft, colorTexto, true);
            f.preview = NuevoTexto("Preview", f.raiz.transform, new Rect(312f, y + 74f, 400f, 44f), 30f, TextAnchor.MiddleLeft, colorGris, false);
            f.hora = NuevoTexto("Hora", f.raiz.transform, new Rect(700f, y + 24f, 140f, 36f), 25f, TextAnchor.MiddleRight, colorGris, false);

            Image ins = CrearImagen("Insignia", f.raiz.transform, new Rect(800f, y + 74f, 42f, 42f), colorVerde);
            ins.sprite = spriteCirculo;
            f.numero = TextoLleno("Numero", ins.transform, 24f * k, TextAnchor.MiddleCenter, Color.white, true);
            f.insignia = ins.gameObject;

            filas[r] = f;
        }

        vacioTxt = NuevoTexto("Vacio", pagina, new Rect(200f, 560f, 625f, 240f), 34f, TextAnchor.MiddleCenter, colorGris, false);
        vacioTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
        vacioTxt.text = "Todavía no tienes chats.\n\nHabla con la gente y, cuando confíen en ti, te darán su número.";
    }

    // --- Pantalla del chat ---
    void ConstruirChat(Transform pagina)
    {
        // Foto de perfil encima del círculo blanco de la cabecera
        avatarCabecera = CrearAvatar(pagina, zonaAvatarCabecera);

        nombreCabecera = NuevoTexto("Nombre", pagina, zonaNombreCabecera, 38f, TextAnchor.MiddleLeft, Color.white, true);
        estadoCabecera = NuevoTexto("Estado", pagina, zonaEstadoCabecera, 26f, TextAnchor.MiddleLeft, new Color(0.85f, 0.64f, 0.30f), false);

        // Zona de los mensajes: lo que se sale por arriba se recorta
        GameObject vistaObj = new GameObject("Vista", typeof(RectTransform), typeof(RectMask2D));
        vistaObj.transform.SetParent(pagina, false);
        Colocar(vistaObj.GetComponent<RectTransform>(), zonaMensajes);

        GameObject contObj = new GameObject("Contenido", typeof(RectTransform));
        contObj.transform.SetParent(vistaObj.transform, false);
        contenidoChat = contObj.GetComponent<RectTransform>();
        contenidoChat.anchorMin = new Vector2(0f, 0f);
        contenidoChat.anchorMax = new Vector2(1f, 0f);
        contenidoChat.pivot = new Vector2(0.5f, 0f);
        contenidoChat.anchoredPosition = Vector2.zero;
        contenidoChat.sizeDelta = Vector2.zero;

        // Barra de escribir: tapa "Escribe un mensaje" y pone la pregunta que vas a enviar
        Image tapa = CrearImagen("TapaBarra", pagina, zonaBarraTexto, colorBarra);
        tapa.raycastTarget = false;
        barraTxt = NuevoTexto("TextoBarra", pagina, new Rect(268f, 1334f, 420f, 60f), 32f, TextAnchor.MiddleLeft, new Color(0.25f, 0.30f, 0.34f), false);

        zonaAtras = Zona(pagina, "ZonaAtras", zonaFlechaAtras);
        zonaEnviar = Zona(pagina, "ZonaEnviar", zonaBarraEnviar);
        if (respuestasAlternativas != null && respuestasAlternativas.Length > 0)
        {
            var opciones = CrearImagen("Cambiar respuesta", pagina, new Rect(705, 1215, 141, 88), new Color(.086f,.090f,.106f));
            cambiarRespuesta = opciones.rectTransform;
            NuevoTexto("Etiqueta", opciones.transform, new Rect(0, 0, W, H), 24,
                TextAnchor.MiddleCenter, Color.white, true).text = "Otra frase";
        }
    }

    AvatarUI CrearAvatar(Transform padre, Rect r)
    {
        RectTransform raiz = Zona(padre, "Avatar", r);

        Image circulo = raiz.gameObject.AddComponent<Image>();
        circulo.sprite = spriteCirculo;
        circulo.raycastTarget = false;

        Mask mascara = raiz.gameObject.AddComponent<Mask>();
        mascara.showMaskGraphic = false;

        AvatarUI a = new AvatarUI();
        a.raiz = raiz.gameObject;

        GameObject fotoObj = new GameObject("Foto", typeof(RectTransform), typeof(Image));
        fotoObj.transform.SetParent(raiz, false);
        a.foto = fotoObj.GetComponent<Image>();
        a.foto.raycastTarget = false;
        Estirar(a.foto.rectTransform);

        a.inicial = TextoLleno("Inicial", raiz, r.height * 0.5f * k, TextAnchor.MiddleCenter, Color.white, true);

        return a;
    }

    // ---------- AYUDAS PARA CONSTRUIR ----------

    // Coloca un RectTransform usando píxeles de la imagen del móvil (origen arriba a la izquierda)
    static void Colocar(RectTransform rt, Rect r)
    {
        rt.anchorMin = new Vector2(r.x / W, 1f - (r.y + r.height) / H);
        rt.anchorMax = new Vector2((r.x + r.width) / W, 1f - r.y / H);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Rect Expandir(Rect r, float margen)
    {
        return new Rect(r.x - margen, r.y - margen, r.width + 2f * margen, r.height + 2f * margen);
    }

    RectTransform Zona(Transform padre, string nombre, Rect r)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        obj.layer = padre.gameObject.layer;
        obj.transform.SetParent(padre, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        Colocar(rt, r);
        return rt;
    }

    Image CrearImagen(string nombre, Transform padre, Rect r, Color color)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        obj.layer = padre.gameObject.layer;
        obj.transform.SetParent(padre, false);

        Image imagen = obj.GetComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        Colocar(imagen.rectTransform, r);
        return imagen;
    }

    // Esquinas redondas con el sprite dibujado por código (radio en unidades del canvas)
    void Redondear(Image img, float radio)
    {
        img.sprite = spriteRedondeado;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, radio);
    }

    // Texto sin colocar (tamaño en unidades del canvas)
    Text TextoLibre(string nombre, Transform padre, float tam, TextAnchor alineacion, Color color, bool negrita)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        obj.layer = padre.gameObject.layer;
        obj.transform.SetParent(padre, false);

        Text texto = obj.GetComponent<Text>();
        texto.font = negrita ? fuenteBold : fuente;
        texto.fontSize = Mathf.Max(8, Mathf.RoundToInt(tam));
        texto.alignment = alineacion;
        texto.color = color;
        texto.raycastTarget = false;
        texto.supportRichText = false;
        texto.horizontalOverflow = HorizontalWrapMode.Overflow;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        return texto;
    }

    // Texto que rellena todo su padre
    Text TextoLleno(string nombre, Transform padre, float tam, TextAnchor alineacion, Color color, bool negrita)
    {
        Text texto = TextoLibre(nombre, padre, tam, alineacion, color, negrita);
        Estirar(texto.rectTransform);
        return texto;
    }

    // Texto colocado en una zona de la imagen (tamaño en píxeles de la imagen)
    Text NuevoTexto(string nombre, Transform padre, Rect r, float tamPx, TextAnchor alineacion, Color color, bool negrita)
    {
        Text texto = TextoLibre(nombre, padre, tamPx * k, alineacion, color, negrita);
        Colocar(texto.rectTransform, r);
        return texto;
    }
}
