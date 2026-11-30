using UnityEngine;
using UnityEngine.InputSystem;

// Este script va en el objeto Player, junto a CamaraPrimeraPersona
[RequireComponent(typeof(CamaraPrimeraPersona))]
public class CamaraDialogo : MonoBehaviour
{
    [Header("Interacción")]
    public float distanciaInteraccion = 3f;   // A qué distancia máxima del NPC puedes pulsar F
    public string tagNpc = "NPC";             // Tag que tienen que tener los NPC

    [Header("Aviso en pantalla")]
    public string teclaTexto = "F";           // Letra que sale en el cuadradito
    public string textoAccion = "Interactuar";// Texto que sale al lado
    public int tamanoLetra = 18;              // Tamaño de la letra (para pantalla de 1080p)
    [Range(0f, 1f)]
    public float posicionVertical = 0.68f;    // 0 = arriba del todo, 1 = abajo del todo
    public float velocidadAparicion = 4f;     // Lo rápido que aparece/desaparece el aviso (más alto = más rápido)
    [Range(0f, 1f)]
    public float opacidadPanel = 0.55f;       // Transparencia del cuadrado de fondo (0 = invisible, 1 = sólido)

    [Header("Cámara de diálogo")]
    public float distanciaExtra = 1.2f;       // Cuánto se aleja la cámara (se suma a la distancia entre los dos)
    public float alturaPecho = 1.4f;          // Punto al que mira la cámara (altura del pecho desde los pies)
    public float alturaExtraCamara = 0.3f;    // Cuánto más arriba que el pecho se coloca la cámara
    public float radioCamara = 0.3f;          // Espacio libre que necesita la cámara alrededor
    public float fovDialogo = 50f;            // FOV durante la conversación
    public float velocidadCamara = 4f;        // Lo rápido que se mueve la cámara al entrar (más alto = más rápido)
    public enum TipoVuelta
    {
        Corte,       // La cámara vuelve a los ojos al instante, sin animación
        Fundido,     // La pantalla se oscurece un momento y vuelve a los ojos (sin movimiento de cámara)
        Suave        // La cámara viaja hasta los ojos
    }
    public TipoVuelta tipoVuelta = TipoVuelta.Fundido;   // Cómo se sale del diálogo
    public float duracionFundido = 0.35f;     // Segundos que dura el fundido completo (Fundido)
    public float duracionVuelta = 0.6f;       // Segundos que tarda la cámara en volver a los ojos del jugador (Suave)
    public LayerMask capasObstaculos = ~0;    // Qué cuenta como muro u obstáculo (por defecto, todo)

    [Header("Depuración")]
    public bool depurar = false;              // true = escribe en la Console lo que hace la cámara al salir del diálogo
    int framesLogDespues;                     // Para seguir apuntando unos frames después de volver

    float alfaFundido;                        // Oscuridad del fundido (0 = nada, 1 = negro)
    bool fundidoHecho;                        // true = ya se ha devuelto la cámara en mitad del fundido

    [Header("Personajes")]
    public float velocidadGiro = 5f;          // Lo rápido que se giran para mirarse
    public bool girarNpc = true;              // true = el NPC también se gira hacia ti

    // Los 3 momentos posibles
    enum Estado
    {
        Normal,      // Jugando normal
        Hablando,    // Cámara de diálogo activa
        Volviendo    // La cámara vuelve a los ojos del jugador
    }

    Estado estado = Estado.Normal;

    CamaraPrimeraPersona jugador;
    CharacterController controller;
    Camera cam;
    Transform camara;
    Transform npcActual;
    public Transform NpcEnConversacion => npcActual;

    Vector3 posLocalOriginal;        // Dónde está la cámara dentro del CameraHolder
    Quaternion rotLocalOriginal;
    Vector3 posicionObjetivo;        // Dónde tiene que ponerse la cámara de diálogo
    Quaternion rotacionObjetivo;

    // Datos de la vuelta (se guardan en el momento de pulsar F para salir)
    Vector3 posInicioVuelta;         // Posición de la cámara respecto al CameraHolder al empezar a volver
    float yawInicioVuelta;           // Giro horizontal de la cámara al empezar a volver (en el mundo)
    float pitchInicioVuelta;         // Inclinación arriba/abajo de la cámara al empezar a volver
    float fovInicioVuelta;
    float tiempoVuelta;
    int frameFin;   // Para que la F que cierra el diálogo no lo vuelva a abrir

    bool puedeInteractuar;           // true = hay un NPC cerca
    float temporizadorBusqueda;      // Para no buscar NPC en cada frame
    float animAviso;                 // Progreso de la animación del aviso (0 = oculto, 1 = totalmente visible)

    // Estilos del aviso (se crean la primera vez que se dibuja)
    Texture2D fondoSombra;
    Texture2D fondoPanel;
    Texture2D fondoTecla;
    Texture2D fondoTeclaBase;
    GUIStyle estiloSombra;
    GUIStyle estiloPanel;
    GUIStyle estiloTecla;
    GUIStyle estiloTeclaBase;
    GUIStyle estiloTexto;

    // Otros scripts (como la mira) pueden preguntar esto
    public bool EnDialogo
    {
        get { return estado != Estado.Normal; }
    }

    public bool PuedeInteractuar
    {
        get { return puedeInteractuar && estado == Estado.Normal; }
    }

    void Start()
    {
        jugador = GetComponent<CamaraPrimeraPersona>();
        controller = GetComponent<CharacterController>();

        cam = jugador.cameraHolder.GetComponentInChildren<Camera>();
        camara = cam.transform;
    }

    void Update()
    {
        if (InterfazBloqueada())
        {
            puedeInteractuar = false;
            animAviso = 0f;
            temporizadorBusqueda = 0f;
            return;
        }

        Keyboard kb = Keyboard.current;

        if (kb == null)
        {
            return;
        }

        // Tecla F: empezar la conversación (el cierre lo gestiona GestorDialogo)
        if (kb.fKey.wasPressedThisFrame && estado == Estado.Normal && Time.frameCount != frameFin)
        {
            EmpezarDialogo();
        }

        if (estado == Estado.Hablando)
        {
            ActualizarDialogo();
        }
        else if (estado == Estado.Volviendo)
        {
            ActualizarVuelta();
        }

        // Depuración: qué hace la cámara en los primeros frames después de devolver el control al jugador
        if (depurar && framesLogDespues > 0 && estado == Estado.Normal)
        {
            framesLogDespues--;
            Debug.Log("[Despues] pos=" + camara.position + " euler=" + camara.eulerAngles +
                      " | holderPos=" + jugador.cameraHolder.position + " holderEuler=" + jugador.cameraHolder.eulerAngles +
                      " | fov=" + cam.fieldOfView.ToString("F1"));
        }

        // Comprobamos si hay un NPC cerca (5 veces por segundo es suficiente)
        if (estado == Estado.Normal)
        {
            temporizadorBusqueda -= Time.deltaTime;

            if (temporizadorBusqueda <= 0f)
            {
                temporizadorBusqueda = 0.2f;
                puedeInteractuar = controller.isGrounded && BuscarNpcCercano() != null;
            }
        }
        else
        {
            puedeInteractuar = false;
        }

        // El aviso solo se ve si hay NPC cerca y no hay ningún menú abierto (cursor libre) ni el juego en pausa
        bool mostrarAviso = puedeInteractuar
                            && estado == Estado.Normal
                            && Cursor.lockState == CursorLockMode.Locked
                            && Time.timeScale > 0f;

        float objetivo = mostrarAviso ? 1f : 0f;

        animAviso = Mathf.MoveTowards(animAviso, objetivo, velocidadAparicion * Time.unscaledDeltaTime);
    }

    bool InterfazBloqueada() => TransicionEscena.EnCurso || PausaJuego.Activa
        || (jugador != null && (jugador.EnEscenaDirigida || jugador.MovilEnUso || jugador.InventarioEnUso || jugador.EnInteraccionMascara));

    // ---------- AVISO EN PANTALLA ----------
    void OnGUI()
    {
        // Fundido a negro al salir del diálogo (va por encima de todo lo demás)
        if (alfaFundido > 0.001f && Event.current.type == EventType.Repaint)
        {
            GUI.depth = -1000;
            GUI.color = new Color(0f, 0f, 0f, alfaFundido);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        if (animAviso <= 0.001f || !PuedeInteractuar || InterfazBloqueada()
            || Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        if (Event.current.type != EventType.Repaint)
        {
            return;
        }

        if (estiloPanel == null)
        {
            CrearEstilos();
        }

        // Todo se escala según la resolución de la pantalla
        float escala = Screen.height / 1080f;
        int letra = Mathf.Max(10, Mathf.RoundToInt(tamanoLetra * escala));

        estiloTexto.fontSize = letra;
        estiloTecla.fontSize = letra;

        Vector2 medidaTexto = estiloTexto.CalcSize(new GUIContent(textoAccion));

        float ladoTecla = letra * 1.9f;       // El cuadradito de la tecla
        float margen = letra * 0.8f;
        float separacion = letra * 0.7f;

        float ancho = margen + ladoTecla + separacion + medidaTexto.x + margen * 1.1f;
        float alto = ladoTecla + margen * 1.1f;

        // ----- Animación de aparición -----
        // El panel sube desde abajo, hace un pequeño "pop" al crecer y se vuelve visible poco a poco
        float t = animAviso;
        float alfa = Mathf.SmoothStep(0f, 1f, t);
        float crecimiento = Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(t));
        float desplazamientoY = (1f - EaseOutCubic(t)) * letra * 1.4f;

        Rect panel = new Rect((Screen.width - ancho) / 2f,
                              Screen.height * posicionVertical + desplazamientoY,
                              ancho, alto);

        Rect tecla = new Rect(panel.x + margen, panel.y + (alto - ladoTecla) / 2f - letra * 0.06f, ladoTecla, ladoTecla);
        Rect teclaBase = new Rect(tecla.x, tecla.y + letra * 0.14f, tecla.width, tecla.height);
        Rect texto = new Rect(tecla.xMax + separacion, panel.y, medidaTexto.x + 2f, alto);

        // La tecla late suavemente para llamar la atención
        float pulso = Mathf.Sin(Time.unscaledTime * 3.5f) * 0.5f + 0.5f;     // Va de 0 a 1
        float escalaTecla = 1f + pulso * 0.05f;
        Rect brillo = new Rect(tecla.center.x - ladoTecla * 0.75f, tecla.center.y - ladoTecla * 0.75f,
                               ladoTecla * 1.5f, ladoTecla * 1.5f);

        Matrix4x4 matrizOriginal = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(crecimiento, crecimiento), panel.center);

        // Sombra suave detrás del panel
        float expansion = letra * 0.25f;
        GUI.color = new Color(1f, 1f, 1f, alfa * 0.8f);
        GUI.Box(new Rect(panel.x - expansion, panel.y - expansion + letra * 0.2f,
                         panel.width + expansion * 2f, panel.height + expansion * 2f), GUIContent.none, estiloSombra);

        // Panel semitransparente con borde fino
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.Box(panel, GUIContent.none, estiloPanel);

        // Brillo que pulsa detrás de la tecla
        GUI.color = new Color(1f, 1f, 1f, alfa * (0.06f + pulso * 0.1f));
        GUI.Box(brillo, GUIContent.none, estiloTecla);

        // La tecla (con su "grosor" de abajo, como una tecla real) con el latido
        Matrix4x4 matrizPanel = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(escalaTecla, escalaTecla), tecla.center);

        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.Box(teclaBase, GUIContent.none, estiloTeclaBase);
        GUI.Box(tecla, teclaTexto, estiloTecla);

        GUI.matrix = matrizPanel;

        // Texto con una sombrita para que se lea bien con cualquier fondo
        estiloTexto.normal.textColor = new Color(0f, 0f, 0f, 0.6f * alfa);
        GUI.Label(new Rect(texto.x + 1f, texto.y + 1.5f, texto.width, texto.height), textoAccion, estiloTexto);
        estiloTexto.normal.textColor = new Color(1f, 1f, 1f, alfa);
        GUI.Label(texto, textoAccion, estiloTexto);

        GUI.matrix = matrizOriginal;
        GUI.color = Color.white;
    }

    static float EaseOutCubic(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv * inv;
    }

    // Llega un poquito pasado y vuelve (efecto "pop")
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float v = x - 1f;
        return 1f + c3 * v * v * v + c1 * v * v;
    }

    void CrearEstilos()
    {
        int radioPanel = 14;
        int radioTecla = 8;

        // Sombra: negro muy suave con esquinas redondeadas
        fondoSombra = CrearTexturaRedondeada(48, 18, new Color(0f, 0f, 0f, 0.25f), new Color(0f, 0f, 0f, 0.25f), 0f);

        // Panel: oscuro semitransparente con un borde fino casi blanco
        fondoPanel = CrearTexturaRedondeada(48, radioPanel,
            new Color(0.05f, 0.06f, 0.09f, opacidadPanel),
            new Color(1f, 1f, 1f, Mathf.Clamp01(opacidadPanel * 0.45f)),
            1.5f);

        // Tecla: blanca con un borde algo más gris
        fondoTecla = CrearTexturaRedondeada(32, radioTecla,
            new Color(0.97f, 0.97f, 0.98f, 1f),
            new Color(0.85f, 0.86f, 0.9f, 1f),
            1f);

        // Parte de abajo de la tecla (da sensación de relieve)
        fondoTeclaBase = CrearTexturaRedondeada(32, radioTecla,
            new Color(0.55f, 0.57f, 0.64f, 1f),
            new Color(0.55f, 0.57f, 0.64f, 1f),
            0f);

        estiloSombra = new GUIStyle();
        estiloSombra.normal.background = fondoSombra;
        estiloSombra.border = new RectOffset(20, 20, 20, 20);

        estiloPanel = new GUIStyle();
        estiloPanel.normal.background = fondoPanel;
        estiloPanel.border = new RectOffset(radioPanel + 2, radioPanel + 2, radioPanel + 2, radioPanel + 2);

        estiloTecla = new GUIStyle();
        estiloTecla.normal.background = fondoTecla;
        estiloTecla.border = new RectOffset(radioTecla + 2, radioTecla + 2, radioTecla + 2, radioTecla + 2);
        estiloTecla.alignment = TextAnchor.MiddleCenter;
        estiloTecla.fontStyle = FontStyle.Bold;
        estiloTecla.normal.textColor = new Color(0.08f, 0.08f, 0.1f, 1f);

        estiloTeclaBase = new GUIStyle();
        estiloTeclaBase.normal.background = fondoTeclaBase;
        estiloTeclaBase.border = new RectOffset(radioTecla + 2, radioTecla + 2, radioTecla + 2, radioTecla + 2);

        estiloTexto = new GUIStyle(GUI.skin.label);
        estiloTexto.alignment = TextAnchor.MiddleLeft;
        estiloTexto.wordWrap = false;
        estiloTexto.fontStyle = FontStyle.Bold;
        estiloTexto.normal.textColor = Color.white;
    }

    // Crea una imagen cuadrada con las esquinas redondeadas y, si quieres, un borde fino de otro color
    Texture2D CrearTexturaRedondeada(int tam, int radio, Color relleno, Color borde, float grosorBorde)
    {
        Texture2D textura = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        textura.filterMode = FilterMode.Bilinear;
        textura.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                Vector2 punto = new Vector2(x + 0.5f, y + 0.5f);

                // Punto más cercano dentro del cuadrado interior (el que no tiene esquinas)
                float cx = Mathf.Clamp(punto.x, radio, tam - radio);
                float cy = Mathf.Clamp(punto.y, radio, tam - radio);

                float distancia = Vector2.Distance(punto, new Vector2(cx, cy));

                float alfaForma = Mathf.Clamp01(radio - distancia + 0.5f);                  // Forma exterior (suaviza el borde)
                float alfaInterior = Mathf.Clamp01(radio - grosorBorde - distancia + 0.5f); // Zona de dentro del borde

                Color color = Color.Lerp(borde, relleno, alfaInterior);
                color.a *= alfaForma;

                textura.SetPixel(x, y, color);
            }
        }

        textura.Apply();
        return textura;
    }

    void OnDestroy()
    {
        if (fondoSombra != null)
        {
            Destroy(fondoSombra);
        }
        if (fondoPanel != null)
        {
            Destroy(fondoPanel);
        }
        if (fondoTecla != null)
        {
            Destroy(fondoTecla);
        }
        if (fondoTeclaBase != null)
        {
            Destroy(fondoTeclaBase);
        }
    }

    // ---------- EMPEZAR ----------
    void EmpezarDialogo()
    {
        // No se puede hablar si hay un menú abierto (cursor libre) o el juego está en pausa
        if (Cursor.lockState != CursorLockMode.Locked || Time.timeScale <= 0f)
        {
            return;
        }

        // Solo se puede hablar si estamos en el suelo
        if (!controller.isGrounded)
        {
            return;
        }

        Transform npc = BuscarNpcCercano();

        if (npc == null)
        {
            return;      // No hay ningún NPC cerca
        }

        NpcDialogo npcDialogo = npc.GetComponent<NpcDialogo>();
        if (npcDialogo == null || !npcDialogo.TieneDialogo)
        {
            return;      // Este NPC no tiene conversación
        }
        
        npcActual = npc;

        // Guardamos dónde está la cámara dentro del jugador para devolverla luego a ese sitio
        posLocalOriginal = camara.localPosition;
        rotLocalOriginal = camara.localRotation;

        // Dejamos al jugador quieto
        if (jugador.animator != null)
        {
            jugador.animator.SetFloat("Speed", 0f);
        }
        jugador.enabled = false;                 // Apaga el movimiento y la cámara normal

        ElegirPuntoDeCamara();
        estado = Estado.Hablando;
        GestorDialogo.Instancia.Iniciar(npcDialogo, EmpezarVuelta);
    }

    // Busca el NPC más cercano dentro de la distancia de interacción
    Transform BuscarNpcCercano()
    {
        GameObject[] npcs = GameObject.FindGameObjectsWithTag(tagNpc);

        Transform masCercano = null;
        float mejorDistancia = distanciaInteraccion;

        for (int i = 0; i < npcs.Length; i++)
        {
            GameObject candidato = npcs[i];
            if (!candidato.TryGetComponent(out NpcDialogo dialogo) || !dialogo.isActiveAndEnabled || !dialogo.TieneDialogo)
                continue;

            float distancia = Vector3.Distance(transform.position, candidato.transform.position);
            Vector3 punto = candidato.transform.position + Vector3.up * alturaPecho;
            if (candidato.TryGetComponent(out Collider cuerpo)) punto = cuerpo.bounds.center;
            Vector3 direccion = punto - camara.position;
            if (Vector3.Dot(camara.forward, direccion.normalized) < .7f) continue;
            if (Physics.Linecast(camara.position, punto, out RaycastHit impacto, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)
                && !impacto.transform.IsChildOf(candidato.transform) && !impacto.transform.IsChildOf(transform))
                continue;

            if (distancia <= mejorDistancia)
            {
                mejorDistancia = distancia;
                masCercano = npcs[i].transform;
            }
        }

        return masCercano;
    }

    // ---------- ELEGIR DÓNDE PONER LA CÁMARA ----------
    void ElegirPuntoDeCamara()
    {
        Vector3 posJugador = transform.position;
        Vector3 posNpc = npcActual.position;

        // Dirección del jugador hacia el NPC (solo en horizontal)
        Vector3 haciaNpc = posNpc - posJugador;
        haciaNpc.y = 0f;
        float separacion = haciaNpc.magnitude;
        haciaNpc = haciaNpc.normalized;

        // Puntos a los que mira la cámara
        // El pivote del NPC no siempre está en los pies (un Cilindro o un Cubo de Unity lo tienen en el centro).
        // Por eso medimos el NPC de verdad: de sus pies a su cabeza, y ponemos el "pecho" dentro de esa altura.
        float piesNpc = posNpc.y;
        float cabezaNpc = posNpc.y + alturaPecho + 0.3f;
        Renderer[] renderers = npcActual.GetComponentsInChildren<Renderer>();

        if (renderers.Length > 0)
        {
            Bounds medida = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                medida.Encapsulate(renderers[i].bounds);
            }

            piesNpc = medida.min.y;
            cabezaNpc = medida.max.y;
        }

        float alturaPechoNpc = Mathf.Min(piesNpc + alturaPecho, cabezaNpc - 0.1f);
        alturaPechoNpc = Mathf.Max(alturaPechoNpc, piesNpc + 0.3f);

        Vector3 pechoJugador = posJugador + Vector3.up * alturaPecho;
        Vector3 pechoNpc = new Vector3(posNpc.x, alturaPechoNpc, posNpc.z);
        Vector3 puntoMirada = (pechoJugador + pechoNpc) / 2f;     // El punto medio entre los dos

        // Probamos varias posiciones: primero un lado, luego el otro, y luego en diagonal.
        // Si ninguna está libre, probamos de nuevo con la cámara más cerca.
        float[] angulos = { 90f, -90f, 60f, -60f, 120f, -120f };
        float[] multiplicadores = { 1f, 0.8f, 0.65f };

        bool encontrada = false;

        for (int m = 0; m < multiplicadores.Length && !encontrada; m++)
        {
            float distancia = (separacion + distanciaExtra) * multiplicadores[m];

            for (int a = 0; a < angulos.Length && !encontrada; a++)
            {
                Vector3 direccion = Quaternion.Euler(0f, angulos[a], 0f) * haciaNpc;
                Vector3 posCamara = puntoMirada + direccion * distancia + Vector3.up * alturaExtraCamara;

                if (PosicionLibre(posCamara, pechoJugador, pechoNpc))
                {
                    posicionObjetivo = posCamara;
                    encontrada = true;
                }
            }
        }

        // Si todo está bloqueado, usamos el lado normal pero bien cerca
        if (!encontrada)
        {
            Vector3 direccion = Quaternion.Euler(0f, angulos[0], 0f) * haciaNpc;
            float distanciaCerca = (separacion + distanciaExtra) * 0.65f;
            posicionObjetivo = puntoMirada + direccion * distanciaCerca + Vector3.up * alturaExtraCamara;
        }

        rotacionObjetivo = Quaternion.LookRotation(puntoMirada - posicionObjetivo);
    }

    // Una posición es buena si no está dentro de un muro y se ven los dos personajes
    bool PosicionLibre(Vector3 posCamara, Vector3 pechoJugador, Vector3 pechoNpc)
    {
        // 1. La cámara no puede estar metida en un muro
        if (Physics.CheckSphere(posCamara, radioCamara, capasObstaculos, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // 2. Tiene que ver al jugador sin nada en medio
        if (HayObstaculo(posCamara, pechoJugador, transform))
        {
            return false;
        }

        // 3. Tiene que ver al NPC sin nada en medio
        if (HayObstaculo(posCamara, pechoNpc, npcActual))
        {
            return false;
        }

        return true;
    }

    // Lanza una línea entre la cámara y el objetivo. Si choca con algo que NO es el objetivo, hay obstáculo
    bool HayObstaculo(Vector3 desde, Vector3 hasta, Transform objetivo)
    {
        RaycastHit golpe;

        if (Physics.Linecast(desde, hasta, out golpe, capasObstaculos, QueryTriggerInteraction.Ignore))
        {
            if (golpe.transform.IsChildOf(objetivo))
            {
                return false;    // Ha chocado con el propio personaje, así que se le ve bien
            }

            return true;         // Ha chocado con otra cosa (un muro, un árbol...)
        }

        return false;
    }

    // ---------- DURANTE LA CONVERSACIÓN ----------
    void ActualizarDialogo()
    {
        // El jugador (y el NPC) se giran para mirarse.
        // Esto va primero porque la cámara es hija del jugador: si giraba después, arrastraba a la cámara
        Vector3 haciaNpc = npcActual.position - transform.position;
        haciaNpc.y = 0f;

        if (haciaNpc.sqrMagnitude > 0.001f)
        {
            Quaternion mirarAlNpc = Quaternion.LookRotation(haciaNpc);
            transform.rotation = Quaternion.Slerp(transform.rotation, mirarAlNpc, velocidadGiro * Time.deltaTime);

            if (girarNpc)
            {
                Quaternion mirarAlJugador = Quaternion.LookRotation(-haciaNpc);
                npcActual.rotation = Quaternion.Slerp(npcActual.rotation, mirarAlJugador, velocidadGiro * Time.deltaTime);
            }
        }

        // La cámara se mueve suavemente hasta su sitio (giro e inclinación por separado, sin ladeos)
        float t = velocidadCamara * Time.deltaTime;

        Vector3 anguloActual = camara.eulerAngles;
        Vector3 anguloObjetivo = rotacionObjetivo.eulerAngles;
        float yaw = Mathf.LerpAngle(anguloActual.y, anguloObjetivo.y, t);
        float pitch = Mathf.LerpAngle(anguloActual.x, anguloObjetivo.x, t);

        camara.position = Vector3.Lerp(camara.position, posicionObjetivo, t);
        camara.rotation = Quaternion.Euler(pitch, yaw, 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovDialogo, t);
    }

    // ---------- VOLVER A LOS OJOS DEL JUGADOR ----------
    void EmpezarVuelta()
    {
        frameFin = Time.frameCount;
        npcActual = null;
        tiempoVuelta = 0f;

        // Guardamos desde dónde sale la cámara, medido respecto al CameraHolder.
        // Así el recorrido es una línea limpia hasta los ojos aunque el jugador se esté girando.
        Transform holder = jugador.cameraHolder;
        posInicioVuelta = holder.InverseTransformPoint(camara.position);
        yawInicioVuelta = camara.eulerAngles.y;
        pitchInicioVuelta = camara.eulerAngles.x;
        fovInicioVuelta = cam.fieldOfView;

        if (depurar)
        {
            Debug.Log("[Vuelta] INICIO pos=" + camara.position + " euler=" + camara.eulerAngles +
                      " | ojos(holder)=" + holder.position + " holderEuler=" + holder.eulerAngles +
                      " | posLocalOriginal=" + posLocalOriginal + " rotLocalOriginal=" + rotLocalOriginal.eulerAngles +
                      " | jugadorEuler=" + transform.eulerAngles);
        }

        if (tipoVuelta == TipoVuelta.Corte)
        {
            TerminarVuelta();
            return;
        }

        fundidoHecho = false;
        estado = Estado.Volviendo;
    }

    // Deja la cámara exactamente en los ojos del jugador y le devuelve el control
    void RestaurarCamara()
    {
        camara.localPosition = posLocalOriginal;
        camara.localRotation = rotLocalOriginal;
        cam.fieldOfView = jugador.normalFov;

        jugador.enabled = true;
    }

    void TerminarVuelta()
    {
        RestaurarCamara();
        framesLogDespues = 6;
        estado = Estado.Normal;
    }

    void ActualizarVuelta()
    {
        Transform holder = jugador.cameraHolder;

        tiempoVuelta += Time.deltaTime;

        // FUNDIDO: se oscurece, se cambia la cámara con la pantalla en negro y se aclara. La cámara nunca viaja.
        if (tipoVuelta == TipoVuelta.Fundido)
        {
            float duracion = Mathf.Max(0.1f, duracionFundido);
            float mitad = duracion / 2f;

            if (tiempoVuelta < mitad)
            {
                alfaFundido = Mathf.Clamp01(tiempoVuelta / mitad);
            }
            else
            {
                if (!fundidoHecho)
                {
                    fundidoHecho = true;
                    RestaurarCamara();
                }

                alfaFundido = Mathf.Clamp01(1f - (tiempoVuelta - mitad) / mitad);
            }

            if (tiempoVuelta >= duracion)
            {
                alfaFundido = 0f;
                TerminarVuelta();
            }

            return;
        }

        // Progreso de 0 a 1 con arranque y final suaves
        float progreso = Mathf.Clamp01(tiempoVuelta / Mathf.Max(0.05f, duracionVuelta));
        float e = Mathf.SmoothStep(0f, 1f, progreso);

        // Todo se interpola en el espacio del CameraHolder, así la cámara nunca "se pasa" por arriba
        Vector3 posLocal = Vector3.Lerp(posInicioVuelta, posLocalOriginal, e);

        // La rotación se hace por separado (giro y inclinación) y sin ladeo,
        // así la cámara nunca da vueltas raras aunque el jugador estuviera mirando muy arriba o abajo
        Vector3 anguloDestino = (holder.rotation * rotLocalOriginal).eulerAngles;
        float yaw = Mathf.LerpAngle(yawInicioVuelta, anguloDestino.y, e);
        float pitch = Mathf.LerpAngle(pitchInicioVuelta, anguloDestino.x, e);

        camara.position = holder.TransformPoint(posLocal);
        camara.rotation = Quaternion.Euler(pitch, yaw, 0f);
        cam.fieldOfView = Mathf.Lerp(fovInicioVuelta, jugador.normalFov, e);

        if (depurar)
        {
            Debug.Log("[Vuelta] p=" + progreso.ToString("F2") + " pos=" + camara.position +
                      " pitch=" + pitch.ToString("F1") + " yaw=" + yaw.ToString("F1") +
                      " | destino pitch=" + anguloDestino.x.ToString("F1") + " yaw=" + anguloDestino.y.ToString("F1"));
        }

        if (progreso >= 1f)
        {
            framesLogDespues = 6;
            camara.localPosition = posLocalOriginal;
            camara.localRotation = rotLocalOriginal;
            cam.fieldOfView = jugador.normalFov;

            jugador.enabled = true;
            estado = Estado.Normal;
        }
    }
}
