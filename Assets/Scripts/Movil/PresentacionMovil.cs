using UnityEngine;

[DisallowMultipleComponent]
public sealed class PresentacionMovil : MonoBehaviour
{
    public enum Fase { Cerrado, Sacar, Listo, Guardar }

    [Header("Agarre y pose")]
    public Vector3 bolsillo = new(0.173f, 0.92f, 0.075f);
    public Vector3 pecho = new(0.15f, 1.30f, 0.29f);
    public Vector3 rotacionPantalla = new(58f, 0f, -8f);
    public Vector3 posicionTelefonoEnMano = new(-0.050f, 0.040f, -0.055f);
    [Range(0f, 1f)] public float instanteAgarre = 0.38f;
    [Range(0f, 1f)] public float instanteBolsillo = 0.65f;

    [Header("Cámara")]
    [Min(0.16f)] public float distanciaLectura = 0.33f;
    [Range(25f, 75f)] public float campoVisionLectura = 45f;
    // Parte del alto de la pantalla del juego que ocupa la pantalla del móvil al leerlo (0,78 = 78 %;
    // con el marco queda casi todo el alto). Con el zoom antiguo ocupaba la mitad y las letras se veían pequeñas.
    [Range(0.5f, 0.95f)] public float ocupacionPantalla = 0.78f;
    [Range(0.4f, 0.9f)] public float ocupacionEnCoche = 0.72f;
    [Min(0.01f)] public float suavizadoCamara = 16f;
    public LayerMask obstaculos = ~0;

    [Header("Duración alternativa")]
    [Min(0.1f)] public float duracionSacar = 1.28f;
    [Min(0.1f)] public float duracionGuardar = 1.12f;

    public Fase Estado { get; private set; }
    public Camera Camara { get; private set; }
    public Transform Pantalla { get; private set; }
    public Transform Anclaje { get; private set; }
    public bool Interactivo => Estado == Fase.Listo;

    CamaraPrimeraPersona jugador;
    PoseMovil pose;
    Transform telefono;
    Animator animator;
    AnimationClip sacar, idle, tocar, guardar;
    Material carcasa, vidrio, metal;
    Mesh placaRedondeada;
    Vector3 posicionOriginal;
    Quaternion rotacionOriginal;
    Quaternion manoOriginal, jugadorOriginal;
    float fovOriginal, nearOriginal, reloj, toqueRestante, encuadre;
    bool cerrarPendiente, enCoche;
    const float AltoPantallaMovil = 0.145f;   // alto del cristal donde se dibuja el móvil (Movil.cs)
    static readonly Vector3 MovilAlLado = new(.055f, -.015f, .22f);   // conduciendo: a un lado, se ve la carretera
    static readonly Vector3 MovilCentrado = new(0f, -.004f, .19f);    // coche parado: centrado y más cerca
    CursorLockMode cursorAnterior;
    bool cursorVisibleAnterior;
    readonly RaycastHit[] impactos = new RaycastHit[20];

    public bool Abrir(CamaraPrimeraPersona control)
    {
        if (Estado == Fase.Cerrado && control && ConduccionCiudad.CamaraConductor)
        {
            jugador=control;
            Camara=ConduccionCiudad.CamaraConductor;
            cursorAnterior=Cursor.lockState;
            cursorVisibleAnterior=Cursor.visible;
            nearOriginal=Camara.nearClipPlane;
            Camara.nearClipPlane=Mathf.Min(nearOriginal,.025f);
            enCoche=true;
            fovOriginal=Camara.fieldOfView;
            encuadre=0f;
            CrearTelefono();
            Anclaje.localPosition=MovilAlLado;
            telefono.gameObject.SetActive(true);
            jugador.BloquearParaMovil(true);
            jugador.SetCursor(false);
            Estado=Fase.Listo;
            return true;
        }
        if (Estado != Fase.Cerrado || control == null || !control.enabled
            || control.animator == null || control.cameraHolder == null) return false;

        jugador = control;
        animator = jugador.animator;
        Camara = jugador.cameraHolder.GetComponentInChildren<Camera>();
        if (Camara == null) return false;
        pose = animator.GetComponent<PoseMovil>();
        if (pose == null) pose = animator.gameObject.AddComponent<PoseMovil>();
        if (!pose.Vincular(animator)) return false;

        sacar = Resources.Load<AnimationClip>("Movil/Phone_TakeOut");
        idle = Resources.Load<AnimationClip>("Movil/Phone_Idle");
        tocar = Resources.Load<AnimationClip>("Movil/Phone_Interact");
        guardar = Resources.Load<AnimationClip>("Movil/Phone_PutAway");
        CrearTelefono();
        posicionOriginal = Camara.transform.localPosition;
        rotacionOriginal = Camara.transform.localRotation;
        fovOriginal = Camara.fieldOfView;
        nearOriginal = Camara.nearClipPlane;
        manoOriginal = pose.Mano.rotation;
        jugadorOriginal = jugador.transform.rotation;
        cursorAnterior = Cursor.lockState;
        cursorVisibleAnterior = Cursor.visible;
        jugador.BloquearParaMovil(true);
        animator.SetFloat("Speed", 0f);
        animator.SetBool("IsCrouching", false);
        Camara.nearClipPlane = Mathf.Min(nearOriginal, 0.025f);
        reloj = encuadre = toqueRestante = 0f;
        cerrarPendiente = false;
        Estado = Fase.Sacar;
        Disparar("Phone_Open");
        return true;
    }

    void Disparar(string parametro)
    {
        foreach (var p in animator.parameters)
            if (p.name == parametro && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(p.nameHash);
                break;
            }
    }

    public void SolicitarCierre()
    {
        if (enCoche) { Cancelar(); return; }
        if (Estado == Fase.Sacar) cerrarPendiente = true;
        else if (Estado == Fase.Listo)
        {
            Estado = Fase.Guardar;
            reloj = 0f;
            toqueRestante = 0f;
            Disparar("Phone_Close");
        }
    }

    public void Tocar()
    {
        if (enCoche || !Interactivo || toqueRestante > 0f) return;
        toqueRestante = tocar != null ? tocar.length : 0.52f;
        Disparar("Phone_Tap");
    }

    public void AntesDeAnimar()
    {
        if (!enCoche && Estado != Fase.Cerrado && pose != null) pose.Restaurar();
    }

    public void Actualizar(float dt)
    {
        if (Estado == Fase.Cerrado) return;
        if (enCoche) { ActualizarEnCoche(dt); return; }
        if (jugador == null || !jugador.enabled || Camara == null || pose == null)
        {
            Cancelar();
            return;
        }
        reloj += dt;
        float peso = 1f;
        float enfoque = 1f;
        bool visible = true;
        switch (Estado)
        {
            case Fase.Sacar:
                float salida = Mathf.Clamp01(reloj / (sacar != null ? sacar.length : duracionSacar));
                Evaluar(sacar, salida, Suave(0.34f, 0.90f, salida), Suave(0.25f, 0.49f, salida), Suave(0.48f, 0.94f, salida), 0f);
                peso = Suave(0f, 0.25f, salida);
                enfoque = Suave(0.43f, 0.98f, salida);
                visible = salida >= instanteAgarre;
                if (salida >= 1f)
                {
                    Estado = Fase.Listo;
                    reloj = 0f;
                    if (cerrarPendiente) SolicitarCierre();
                    else jugador.SetCursor(false);
                }
                break;
            case Fase.Listo:
                if (toqueRestante > 0f)
                {
                    float duracion = tocar != null ? tocar.length : 0.52f;
                    float avance = Mathf.Clamp01(1f - toqueRestante / duracion);
                    Evaluar(tocar, avance, 1f, 1f, 1f, Mathf.Sin(avance * Mathf.PI));
                    toqueRestante = Mathf.Max(0f, toqueRestante - dt);
                }
                else Evaluar(idle, Mathf.Repeat(reloj / (idle != null ? idle.length : 3.6f), 1f), 1f, 1f, 1f, 0f);
                break;
            default:
                float entrada = Mathf.Clamp01(reloj / (guardar != null ? guardar.length : duracionGuardar));
                Evaluar(guardar, entrada, 1f - Suave(0.10f, 0.64f, entrada),
                    1f - Suave(0.61f, 0.81f, entrada), 1f - Suave(0.02f, 0.54f, entrada), 0f);
                peso = 1f - Suave(0.68f, 1f, entrada);
                enfoque = 1f - Suave(0f, 0.82f, entrada);
                visible = entrada < instanteBolsillo;
                if (entrada >= 1f) { Cancelar(); return; }
                break;
        }
        telefono.gameObject.SetActive(visible);
        pose.Aplicar(jugador.transform, Anclaje, telefono, bolsillo, pecho, rotacionPantalla, posicionTelefonoEnMano,
            manoOriginal, jugadorOriginal, peso, Mathf.Sin(Time.unscaledTime * 1.8f) * 0.0025f);
        MoverCamara(enfoque, dt);
    }

    // En el coche: mientras conduces el móvil se queda a un lado para no tapar la carretera;
    // cuando el coche está parado se acerca, se centra y la cámara hace zoom para leerlo bien.
    void ActualizarEnCoche(float dt)
    {
        if (!ConduccionCiudad.AlVolante || Camara == null || Anclaje == null) { Cancelar(); return; }
        float enfoque = ConduccionCiudad.RapidezCoche < 1.5f ? 1f : 0f;
        encuadre = Mathf.Lerp(encuadre, enfoque, 1f - Mathf.Exp(-6f * dt));
        Anclaje.localPosition = Vector3.Lerp(MovilAlLado, MovilCentrado, encuadre);
        float fovLectura = CampoParaOcupar(MovilCentrado.z, ocupacionEnCoche, fovOriginal);
        Camara.fieldOfView = Mathf.Lerp(fovOriginal, fovLectura, encuadre);
    }

    // Ángulo de visión (vertical) con el que un móvil a "distancia" metros ocupa esa parte de la pantalla.
    static float CampoParaOcupar(float distancia, float ocupacion, float maximo)
    {
        float mitad = AltoPantallaMovil / Mathf.Max(0.3f, ocupacion) * 0.5f;
        float campo = 2f * Mathf.Atan(mitad / Mathf.Max(0.05f, distancia)) * Mathf.Rad2Deg;
        return Mathf.Clamp(campo, 15f, maximo);
    }

    void Evaluar(AnimationClip clip, float t, float alcance, float agarre, float mirada, float toque)
    {
        pose.alcance = alcance;
        pose.agarre = agarre;
        pose.mirada = mirada;
        pose.toque = toque;
        if (clip != null) pose.Evaluar(clip, t * clip.length);
    }

    static float Suave(float inicio, float fin, float t) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicio, fin, t));

    void MoverCamara(float enfoque, float dt)
    {
        var t = Camara.transform;
        var padre = t.parent;
        Vector3 origen = padre.TransformPoint(posicionOriginal);
        Vector3 objetivo = Pantalla.position - Pantalla.forward * distanciaLectura;
        encuadre = Mathf.Lerp(encuadre, enfoque, 1f - Mathf.Exp(-suavizadoCamara * dt));
        Vector3 nueva = Vector3.Lerp(origen, objetivo, encuadre);
        Vector3 segmento = nueva - origen;
        if (segmento.sqrMagnitude > 0.00001f)
        {
            int n = Physics.SphereCastNonAlloc(origen, 0.045f, segmento.normalized, impactos,
                segmento.magnitude, obstaculos, QueryTriggerInteraction.Ignore);
            float distancia = segmento.magnitude;
            for (int i = 0; i < n; i++)
                if (!impactos[i].transform.IsChildOf(jugador.transform))
                    distancia = Mathf.Min(distancia, Mathf.Max(0f, impactos[i].distance - 0.02f));
            nueva = origen + segmento.normalized * distancia;
        }
        t.position = nueva;
        Quaternion original = padre.rotation * rotacionOriginal;
        Vector3 mirada = Pantalla.position - nueva;
        if (mirada.sqrMagnitude > 0.0001f)
            t.rotation = Quaternion.Slerp(original, Quaternion.LookRotation(mirada, Pantalla.up), encuadre);
        // Zoom de lectura: el campo de visión se calcula con la distancia real al móvil para que
        // la pantalla ocupe siempre "ocupacionPantalla" del alto, aunque la cámara se haya quedado más lejos.
        float fovLectura = CampoParaOcupar(Vector3.Distance(nueva, Pantalla.position), ocupacionPantalla, campoVisionLectura);
        Camara.fieldOfView = Mathf.Lerp(fovOriginal, fovLectura, encuadre);
    }

    void CrearTelefono()
    {
        if (telefono != null) Destroy(telefono.gameObject);
        if (Anclaje != null) Destroy(Anclaje.gameObject);
        Anclaje = new GameObject("Anclaje del teléfono").transform;
        Anclaje.SetParent(enCoche ? Camara.transform : pose.Mano, false);
        telefono = new GameObject("Teléfono del jugador").transform;
        Vector3 escala = Anclaje.lossyScale;
        float menor = Mathf.Min(escala.x, Mathf.Min(escala.y, escala.z));
        float mayor = Mathf.Max(escala.x, Mathf.Max(escala.y, escala.z));
        // Una escala desigual deforma el cristal si hereda los giros de la muñeca.
        bool uniforme = enCoche || menor > 0f && mayor - menor < 0.005f;
        telefono.SetParent(uniforme ? Anclaje : transform, false);
        if (uniforme) telefono.localScale = Vector3.one / mayor;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (carcasa == null)
        {
            carcasa = new Material(shader) { color = new Color(0.035f, 0.041f, 0.049f) };
            vidrio = new Material(shader) { color = new Color(0.012f, 0.017f, 0.023f) };
            metal = new Material(shader) { color = new Color(0.24f, 0.26f, 0.29f) };
            placaRedondeada = CrearPlacaRedondeada();
        }
        Pieza("Marco", new Vector3(0.084f, 0.158f, 0.009f), Vector3.zero, metal);
        Pieza("Tapa", new Vector3(0.082f, 0.156f, 0.0015f), new Vector3(0, 0, 0.0048f), carcasa);
        Pieza("Cristal", new Vector3(0.081f, 0.153f, 0.0015f), new Vector3(0, 0, -0.0048f), vidrio);
        Pieza("Altavoz", new Vector3(0.013f, 0.0015f, 0.001f), new Vector3(0f, 0.075f, -0.0058f), metal);
        Pieza("Botón lateral", new Vector3(0.0015f, 0.014f, 0.003f), new Vector3(0.0425f, 0.037f, 0f), carcasa);
        Pieza("Cámara trasera", new Vector3(0.009f, 0.009f, 0.002f), new Vector3(-0.027f, 0.059f, 0.006f), metal);
        Pantalla = new GameObject("Pantalla física").transform;
        Pantalla.SetParent(telefono, false);
        Pantalla.localPosition = new Vector3(0f, 0f, -0.0059f);
        telefono.gameObject.SetActive(false);
    }

    void Pieza(string nombre, Vector3 dimensiones, Vector3 posicion, Material material)
    {
        var pieza = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        pieza.layer = 2;
        pieza.transform.SetParent(telefono, false);
        pieza.transform.localScale = dimensiones;
        pieza.transform.localPosition = posicion;
        pieza.GetComponent<MeshFilter>().sharedMesh = placaRedondeada;
        pieza.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    internal static Mesh CrearPlacaRedondeada()
    {
        const int puntosEsquina = 8;
        const int puntos = 4 * puntosEsquina;
        var vertices = new Vector3[puntos * 2 + 2];
        var indices = new int[puntos * 12];
        Vector2 radio = new(0.10f, 0.055f);
        for (int i = 0; i < puntos; i++)
        {
            int esquina = i / puntosEsquina;
            float angulo = (esquina + i % puntosEsquina / (float)(puntosEsquina - 1)) * Mathf.PI / 2f;
            float x = (esquina == 0 || esquina == 3 ? 1f : -1f) * (0.5f - radio.x);
            float y = (esquina < 2 ? 1f : -1f) * (0.5f - radio.y);
            vertices[i] = new Vector3(x + Mathf.Cos(angulo) * radio.x, y + Mathf.Sin(angulo) * radio.y, -0.5f);
            vertices[i + puntos] = vertices[i] + Vector3.forward;
            int siguiente = (i + 1) % puntos;
            int j = i * 12;
            indices[j] = puntos * 2; indices[j + 1] = siguiente; indices[j + 2] = i;
            indices[j + 3] = puntos * 2 + 1; indices[j + 4] = puntos + i; indices[j + 5] = puntos + siguiente;
            indices[j + 6] = i; indices[j + 7] = siguiente; indices[j + 8] = puntos + siguiente;
            indices[j + 9] = i; indices[j + 10] = puntos + siguiente; indices[j + 11] = puntos + i;
        }
        vertices[puntos * 2] = Vector3.back * 0.5f;
        vertices[puntos * 2 + 1] = Vector3.forward * 0.5f;
        var malla = new Mesh { name = "Carcasa redondeada del teléfono", vertices = vertices, triangles = indices };
        malla.RecalculateNormals();
        return malla;
    }

    public void Cancelar()
    {
        if (Estado == Fase.Cerrado) return;
        Estado = Fase.Cerrado;
        if (!enCoche && pose != null) pose.Restaurar();
        if (telefono != null) { telefono.gameObject.SetActive(false); Destroy(telefono.gameObject); }
        if (Anclaje != null) Destroy(Anclaje.gameObject);
        Anclaje = null;
        if (Camara != null)
        {
            if (!enCoche)
                Camara.transform.SetLocalPositionAndRotation(posicionOriginal, rotacionOriginal);
            Camara.fieldOfView = fovOriginal;   // también en el coche (ahí ahora también hay zoom)
            Camara.nearClipPlane = nearOriginal;
        }
        if (jugador != null)
        {
            jugador.BloquearParaMovil(false);
            jugador.SetCursor(cursorAnterior == CursorLockMode.Locked);
            Cursor.lockState = cursorAnterior;
            Cursor.visible = cursorVisibleAnterior;
        }
        if (!enCoche && animator != null)
        {
            int capa = animator.GetLayerIndex("Teléfono");
            if (capa >= 0)
            {
                animator.ResetTrigger("Phone_Open");
                animator.ResetTrigger("Phone_Tap");
                animator.ResetTrigger("Phone_Close");
                animator.Play("Teléfono.Inactivo", capa, 0f);
            }
        }
        enCoche = false;
        cerrarPendiente = false;
    }

    void OnDisable() => Cancelar();

    void OnDestroy()
    {
        if (carcasa != null) Destroy(carcasa);
        if (vidrio != null) Destroy(vidrio);
        if (metal != null) Destroy(metal);
        if (placaRedondeada != null) Destroy(placaRedondeada);
    }
}
