using UnityEngine;
using UnityEngine.InputSystem;

// Puerta que gira sobre su bisagra. Se usa con las puertas del "Free Wood Door Pack".
// - Normal: se abre y se cierra con E (la misma tecla de interacción del juego) mirando a la puerta.
// - abrirAlAcercarse: se abre sola cuando el jugador llega (entradas de los locales que se pueden visitar).
// - cerradaConLlave: no se abre y avisa al jugador (edificios a los que no se puede entrar).
// Mientras está cerrada, el colisionador de la hoja no deja pasar al jugador.
public class PuertaInteractiva : MonoBehaviour
{
    [Tooltip("Pieza que gira (en las puertas del pack es el hijo 'Door')")]
    public Transform hoja;
    [Range(-120f, 120f)] public float anguloAbierta = -95f;
    [Range(1f, 12f)] public float velocidad = 5f;
    [Range(1f, 4f)] public float distanciaUso = 2.4f;

    [Header("Comportamiento")]
    public bool abrirAlAcercarse;
    [Tooltip("Hay que estar así de cerca (y mirando la puerta) para que se abra sola")]
    [Range(.8f, 6f)] public float radioAutomatico = 1.3f;
    [Tooltip("La abre y la cierra otro script; no responde a la E ni se abre sola")]
    public bool soloPorCodigo;
    [Tooltip("Empieza abierta (puertas de las habitaciones de las casas)")]
    public bool empiezaAbierta;
    public bool cerradaConLlave;
    public string avisoCerrada = "Está cerrada con llave.";

    [Header("Sonido")]
    public AudioClip sonidoAbrir;
    public AudioClip sonidoCerrar;

    bool abierta;
    bool bloqueando = true;
    Collider[] piezasHoja = new Collider[0];
    Quaternion giroCerrada;
    Vector3 centroHueco;
    AudioSource altavoz;
    CamaraPrimeraPersona jugador;
    Camera ojos;
    GUIStyle estilo;
    float avisoHasta;

    // Solo una puerta enseña su cartel a la vez
    static PuertaInteractiva apuntada;

    void Awake()
    {
        if (hoja == null) hoja = transform;
        giroCerrada = hoja.localRotation;
        piezasHoja = hoja.GetComponentsInChildren<Collider>();
    }

    void Start()
    {
        Renderer malla = hoja.GetComponent<Renderer>();
        if (malla != null) centroHueco = malla.bounds.center;
        else centroHueco = hoja.position;

        if (empiezaAbierta && !cerradaConLlave)
        {
            abierta = true;
            hoja.localRotation = giroCerrada * Quaternion.Euler(0f, anguloAbierta, 0f);
        }

        altavoz = hoja.GetComponent<AudioSource>();
        if (altavoz == null) altavoz = hoja.gameObject.AddComponent<AudioSource>();
        altavoz.playOnAwake = false;
        altavoz.spatialBlend = 1f;
        altavoz.maxDistance = 18f;
        altavoz.volume = .7f;

        // La hoja se mueve: con un Rigidbody cinemático Unity la trata como objeto móvil
        if (hoja.GetComponent<Rigidbody>() == null)
        {
            Rigidbody cuerpo = hoja.gameObject.AddComponent<Rigidbody>();
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
        }
    }

    void Update()
    {
        if (jugador == null)
        {
            jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
            if (jugador == null) return;
            ojos = jugador.cameraHolder.GetComponentInChildren<Camera>();
        }

        if (soloPorCodigo)
        {
            // La abre y la cierra otro script (por ejemplo GestorEdificios)
        }
        else if (abrirAlAcercarse && !cerradaConLlave)
        {
            RevisarAcercamiento();
        }
        else
        {
            RevisarTecla();
        }

        Quaternion objetivo = giroCerrada;
        if (abierta) objetivo = giroCerrada * Quaternion.Euler(0f, anguloAbierta, 0f);
        hoja.localRotation = Quaternion.Slerp(hoja.localRotation, objetivo, 1f - Mathf.Exp(-velocidad * Time.deltaTime));

        // Mientras se mueve o está abierta, la hoja no empuja al jugador; cerrada del todo, bloquea el paso
        bool cerradaDelTodo = Quaternion.Angle(hoja.localRotation, giroCerrada) < 3f;
        if (cerradaDelTodo != bloqueando)
        {
            bloqueando = cerradaDelTodo;
            foreach (Collider pieza in piezasHoja) pieza.enabled = cerradaDelTodo;
        }
    }

    // Solo se abre si el jugador está pegado a la puerta y la está mirando, así no se abren al pasar por la acera
    void RevisarAcercamiento()
    {
        Vector3 distancia = jugador.transform.position - centroHueco;
        distancia.y = 0f;
        bool mismaAltura = Mathf.Abs(jugador.transform.position.y - centroHueco.y) < 2.5f;
        bool mirando = ojos != null && Vector3.Dot(ojos.transform.forward, (centroHueco - ojos.transform.position).normalized) > .3f;
        if (!abierta && mismaAltura && mirando && distancia.magnitude < radioAutomatico && PuedeUsarse()) Cambiar(true);
        // Se cierra cuando el jugador se ha alejado un poco más (así no se cierra mientras cruza)
        if (abierta && (!mismaAltura || distancia.magnitude > radioAutomatico + 1.2f)) Cambiar(false);
    }

    public bool Abierta
    {
        get { return abierta; }
    }

    // Cuánto está abierta ahora mismo, de 0 (cerrada) a 1 (abierta del todo)
    public float Apertura
    {
        get
        {
            if (hoja == null) return 0f;
            return Mathf.Clamp01(Quaternion.Angle(hoja.localRotation, giroCerrada) / Mathf.Max(1f, Mathf.Abs(anguloAbierta)));
        }
    }

    public void Abrir()
    {
        if (!abierta) Cambiar(true);
    }

    public void Cerrar()
    {
        if (abierta) Cambiar(false);
    }

    // Cierra sin animación (al salir de un interior, por ejemplo)
    public void CerrarDeGolpe()
    {
        abierta = false;
        if (hoja != null) hoja.localRotation = giroCerrada;
    }

    void RevisarTecla()
    {
        bool mirando = PuedeUsarse() && LaEstaMirando();
        if (mirando) apuntada = this;
        else if (apuntada == this) apuntada = null;

        if (!mirando || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        if (cerradaConLlave)
        {
            avisoHasta = Time.unscaledTime + 2f;
            return;
        }
        // No se cierra encima del jugador si está en el hueco de la puerta
        if (abierta && JugadorEnElHueco()) return;
        Cambiar(!abierta);
    }

    // Las mismas condiciones que usan los locales de la ciudad para la tecla E
    bool PuedeUsarse()
    {
        if (!jugador.enabled || jugador.EnEscenaDirigida || jugador.MovilEnUso || jugador.InventarioEnUso) return false;
        if (jugador.EnInteraccionMascara || PausaJuego.Activa || TransicionEscena.EnCurso) return false;
        if (Cursor.lockState != CursorLockMode.Locked || ConduccionCiudad.AlVolante) return false;
        return ojos != null;
    }

    bool LaEstaMirando()
    {
        Vector3 haciaPuerta = centroHueco - ojos.transform.position;
        if (haciaPuerta.magnitude > distanciaUso + .6f) return false;
        if (Vector3.Dot(ojos.transform.forward, haciaPuerta.normalized) < .55f) return false;

        // Si hay una pared u otro objeto en medio no se puede usar
        RaycastHit impacto;
        if (Physics.Raycast(ojos.transform.position, ojos.transform.forward, out impacto, distanciaUso + .6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return impacto.transform.IsChildOf(transform);
        }
        return true;
    }

    bool JugadorEnElHueco()
    {
        Vector3 distancia = jugador.transform.position - centroHueco;
        distancia.y = 0f;
        return distancia.magnitude < .85f;
    }

    void Cambiar(bool abrir)
    {
        abierta = abrir;
        AudioClip sonido = sonidoCerrar;
        if (abrir) sonido = sonidoAbrir;
        if (sonido != null) altavoz.PlayOneShot(sonido);
    }

    void OnDisable()
    {
        if (apuntada == this) apuntada = null;
    }

    void OnGUI()
    {
        if (apuntada != this && Time.unscaledTime > avisoHasta) return;
        if (PausaJuego.Activa) return;
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label);
            estilo.fontSize = 15;
            estilo.alignment = TextAnchor.MiddleCenter;
        }
        string texto;
        if (Time.unscaledTime < avisoHasta) texto = avisoCerrada;
        else if (cerradaConLlave) texto = "E   Probar la puerta";
        else if (abierta) texto = "E   Cerrar la puerta";
        else texto = "E   Abrir la puerta";

        Rect caja = new Rect(Screen.width * .5f - 165, Screen.height * .68f, 330, 34);
        GUI.Box(caja, GUIContent.none);
        GUI.Label(caja, texto, estilo);
    }
}
