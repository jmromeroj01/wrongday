using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public sealed class EscenaTerminal : MonoBehaviour
{
    readonly struct Plano
    {
        public readonly float segundos, lente;
        public readonly int encuadre;
        public readonly string frase, lectura;

        public Plano(float segundos, int encuadre, float lente, string frase, string lectura)
        {
            this.segundos = segundos;
            this.encuadre = encuadre;
            this.lente = lente;
            this.frase = frase;
            this.lectura = lectura;
        }
    }

    static readonly Plano[] CamaraBanco =
    {
        new(4, 0, 53, "El reloj de aquí también está adelantado.", "CONSOLA EN REPOSO"),
        new(5, 1, 49, "Entre un minuto y el siguiente cabía una vida entera.", "FICHA DETECTADA"),
        new(4, 2, 42, "", "LEYENDO FICHA"),
        new(4, 3, 44, "Ese silencio. Como cuando la llamada se cortó.", "LECTURA INTERRUMPIDA"),
        new(5, 2, 46, "Vamos. Una vez más.", "LECTURA RECUPERADA"),
        new(4, 1, 51, "Cuatro figuras. Míralas antes de tocar nada.", "ESPERANDO SECUENCIA")
    };

    static readonly Plano[] Ensayo =
    {
        new(4, 0, 57, "Todavía huele a aceite. Hace años que no abren este turno.", "MESA DE ENSAYO"),
        new(4, 2, 45, "", "ENCENDIENDO TESTIGOS"),
        new(5, 1, 54, "Si aquí se atasca, vuelta a empezar.", "PRUEBA DE LECTURA"),
        new(4, 3, 43, "En la otra mesa no tendré ese lujo.", "CALIBRACIÓN ACEPTADA"),
        new(5, 2, 48, "Bien. Que salgan las figuras.", "ESPERANDO SECUENCIA")
    };

    static readonly Plano[] Registro =
    {
        new(4, 0, 52, "Alguien dejó marcada la última lectura.", "REGISTRO INCOMPLETO"),
        new(5, 3, 47, "Anotaron hasta la hora en que se fue la luz.", "RECUPERANDO REGISTRO"),
        new(4, 2, 41, "", "LECTURA INTERRUMPIDA"),
        new(5, 1, 52, "Si vuelve, tengo que estar mirando.", "LECTURA RECUPERADA"),
        new(4, 2, 46, "Ahí está. El registro pide las cuatro figuras.", "ESPERANDO SECUENCIA")
    };

    static readonly Plano[] Logistica =
    {
        new(4, 0, 58, "Quien preparó esta mesa pensó volver mañana.", "ENTREGA SIN REGISTRAR"),
        new(5, 1, 53, "Dejó sitio hasta para el café.", "LEYENDO ETIQUETA"),
        new(4, 2, 44, "", "ETIQUETA RECONOCIDA"),
        new(5, 3, 43, "Yo tampoco recogí el mío antes de salir de casa.", "VALIDANDO ENTREGA"),
        new(4, 2, 48, "Acaba esto. Luego puedes pensar en casa.", "ESPERANDO SECUENCIA")
    };

    internal sealed class Brazo
    {
        readonly Transform hombro, codo, mano;
        Quaternion baseHombro, baseCodo, baseMano;
        bool aplicado;

        public Brazo(Animator actor, bool izquierda)
        {
            hombro = actor.GetBoneTransform(izquierda ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            codo = actor.GetBoneTransform(izquierda ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            mano = actor.GetBoneTransform(izquierda ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        }

        public Vector3 Posicion(Vector3 alternativa) => mano != null ? mano.position : alternativa;

        public void Restaurar()
        {
            if (!aplicado) return;
            if (hombro != null) hombro.localRotation = baseHombro;
            if (codo != null) codo.localRotation = baseCodo;
            if (mano != null) mano.localRotation = baseMano;
            aplicado = false;
        }

        public void Alcanzar(Vector3 objetivo, Vector3 lado, float peso)
        {
            if (hombro == null || codo == null || mano == null || peso <= 0f) return;
            Vector3 inicio = hombro.position;
            Vector3 delta = objetivo - inicio;
            float superior = Vector3.Distance(inicio, codo.position);
            float inferior = Vector3.Distance(codo.position, mano.position);
            if (delta.sqrMagnitude < .001f || superior < .02f || inferior < .02f) return;
            float distancia = Mathf.Clamp(delta.magnitude, Mathf.Abs(superior - inferior) + .01f,
                superior + inferior - .01f);
            Vector3 direccion = delta.normalized;
            Vector3 flexion = Vector3.ProjectOnPlane(Vector3.down + lado * .65f, direccion).normalized;
            float avance = (superior * superior - inferior * inferior + distancia * distancia) / (2 * distancia);
            Vector3 puntoCodo = inicio + direccion * avance
                + flexion * Mathf.Sqrt(Mathf.Max(0f, superior * superior - avance * avance));

            baseHombro = hombro.localRotation;
            baseCodo = codo.localRotation;
            baseMano = mano.localRotation;
            Quaternion palma = mano.rotation;
            hombro.rotation = Quaternion.Slerp(hombro.rotation,
                Quaternion.FromToRotation(codo.position - inicio, puntoCodo - inicio) * hombro.rotation, peso);
            codo.rotation = Quaternion.Slerp(codo.rotation,
                Quaternion.FromToRotation(mano.position - codo.position,
                    inicio + direccion * distancia - codo.position) * codo.rotation, peso);
            mano.rotation = Quaternion.Slerp(mano.rotation, palma, peso * .8f);
            aplicado = true;
        }
    }

    static EscenaTerminal actual;
    public static bool EnCurso => actual != null;

    readonly RaycastHit[] impactos = new RaycastHit[24];
    CamaraPrimeraPersona jugador;
    Camera camara;
    CharacterController cuerpo;
    Animator actor;
    Transform cabeza, utileria, tecla;
    TextMesh pantalla;
    Brazo izquierda, derecha;
    Material carcasa, testigo;
    AudioSource sonido;
    AudioClip pulso;
    Plano[] guion;
    Func<bool> vigente;
    Action alFinal;
    Vector3 centro, frente, lado, posicionVista;
    Quaternion rotacionVista, cabezaBase;
    float lenteVista, velocidad, tiempo, tiempoPlano;
    int plano, capas, ultimoPulso;
    bool cabezaAplicada;
    GUIStyle estiloSubtitulo;
    static readonly int Speed = Animator.StringToHash("Speed");

    public bool Reproducir(CamaraPrimeraPersona control, Camera ojos, Vector3 punto, string id, bool banco,
        Func<bool> sigueVigente, Action continuar)
    {
        if (!isActiveAndEnabled || IntroduccionCiudad.EnCinematica || ojos == null || GestorDialogo.Instancia.Activo
            || !control.TryGetComponent(out CharacterController controlador) || !controlador.isGrounded
            || control.animator == null || !control.animator.isHuman) return false;

        jugador = control;
        camara = ojos;
        cuerpo = controlador;
        actor = control.animator;
        cabeza = actor.GetBoneTransform(HumanBodyBones.Head);
        izquierda = new Brazo(actor, true);
        derecha = new Brazo(actor, false);
        frente = Vector3.ProjectOnPlane(control.transform.position - punto, Vector3.up).normalized;
        if (frente.sqrMagnitude < .5f) return false;
        // Encaras la mesa por su lado más próximo. La consola se mantiene dentro de su superficie.
        frente = Mathf.Abs(frente.x) > Mathf.Abs(frente.z)
            ? Vector3.right * Mathf.Sign(frente.x) : Vector3.forward * Mathf.Sign(frente.z);
        lado = Vector3.Cross(Vector3.up, frente);
        centro = punto + Vector3.up * (banco ? 1.18f : 1.12f) + frente * .19f;
        guion = banco ? CamaraBanco : id.StartsWith("operacion-registro-", StringComparison.Ordinal) ? Registro
            : id.StartsWith("operacion-logistica-", StringComparison.Ordinal) ? Logistica : Ensayo;
        vigente = sigueVigente;
        alFinal = continuar;
        tiempo = tiempoPlano = 0f;
        plano = 0;
        ultimoPulso = -1;
        jugador.FijarEscenaDirigida(true);
        posicionVista = ojos.transform.localPosition;
        rotacionVista = ojos.transform.localRotation;
        lenteVista = ojos.fieldOfView;
        capas = ojos.cullingMask;
        int capa = LayerMask.NameToLayer("MascaraJugador");
        if (capa >= 0) ojos.cullingMask |= 1 << capa;
        velocidad = actor.GetFloat(Speed);
        actual = this;
        ConstruirConsola();
        return true;
    }

    void ConstruirConsola()
    {
        utileria = new GameObject("Consola de símbolos").transform;
        utileria.SetPositionAndRotation(centro, Quaternion.LookRotation(frente));
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        carcasa = new Material(shader) { color = new Color(.11f, .15f, .17f) };
        testigo = new Material(shader);
        Pieza("Base", new Vector3(0, .027f, 0), new Vector3(.46f, .052f, .32f), carcasa);
        Pieza("Visor", new Vector3(0, .095f, -.09f), new Vector3(.39f, .10f, .095f), testigo);
        var etiqueta = new GameObject("Lectura óptica").transform;
        etiqueta.SetParent(utileria, false);
        etiqueta.localPosition = new Vector3(0, .145f, -.09f);
        etiqueta.localRotation = Quaternion.Euler(90, 0, 180);
        pantalla = etiqueta.gameObject.AddComponent<TextMesh>();
        pantalla.anchor = TextAnchor.MiddleCenter;
        pantalla.alignment = TextAlignment.Center;
        pantalla.fontSize = 48;
        pantalla.characterSize = .032f;
        pantalla.color = new Color(.03f, .09f, .09f);
        ActualizarPantalla();
        for (int i = 0; i < 4; i++)
        {
            var pulsador = Pieza("Tecla " + (i + 1), new Vector3((i - 1.5f) * .092f, .063f, .078f),
                new Vector3(.071f, .021f, .076f), testigo);
            if (i == 2) tecla = pulsador;
        }
        sonido = utileria.gameObject.AddComponent<AudioSource>();
        sonido.playOnAwake = false;
        sonido.spatialBlend = .75f;
        sonido.volume = .34f;
        pulso = AudioClip.Create("Pulso de consola", 3000, 1, 24000, false);
        var muestras = new float[3000];
        for (int i = 0; i < muestras.Length; i++)
            muestras[i] = .4f * Mathf.Sin(i * .21f + Mathf.Sin(i * .49f) * .8f) * Mathf.Exp(-i / 590f);
        pulso.SetData(muestras, 0);
    }

    void ActualizarPantalla()
    {
        pantalla.text = guion[plano].lectura.Replace(' ', '\n');
    }

    Transform Pieza(string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.GetComponent<Collider>().enabled = false;
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        pieza.transform.SetParent(utileria, false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localScale = escala;
        return pieza.transform;
    }

    void Update()
    {
        if (actual != this) return;
        RestaurarPose();
        if (jugador == null || camara == null || !jugador.isActiveAndEnabled || (vigente != null && !vigente())
            || TransicionEscena.EnCurso)
        {
            Cancelar();
            return;
        }
        if (PausaJuego.Activa) return;
        float delta = Time.unscaledDeltaTime;
        tiempo += delta;
        tiempoPlano += delta;
        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true && tiempo > .35f)
        {
            Terminar(true);
            return;
        }
        int planoAnterior = plano;
        while (tiempoPlano >= guion[plano].segundos)
        {
            tiempoPlano -= guion[plano].segundos;
            if (++plano < guion.Length) continue;
            Terminar(true);
            return;
        }
        if (plano != planoAnterior) ActualizarPantalla();

        Vector3 direccion = Vector3.ProjectOnPlane(centro - jugador.transform.position, Vector3.up);
        float avance = tiempo < 2.4f ? Mathf.Clamp(direccion.magnitude - .63f, 0f, .65f) : 0f;
        if (direccion.sqrMagnitude > .01f)
            jugador.transform.rotation = Quaternion.RotateTowards(jugador.transform.rotation,
                Quaternion.LookRotation(direccion), 180f * delta);
        Vector3 antes = jugador.transform.position;
        cuerpo.Move(direccion.normalized * Mathf.Min(avance, .75f * delta) + Vector3.down * .15f * delta);
        float movimiento = Vector3.ProjectOnPlane(jugador.transform.position - antes, Vector3.up).magnitude;
        actor.SetFloat(Speed, movimiento > .001f ? 1.35f : 0f, .12f, delta);

        bool lectura = guion[plano].encuadre == 2 && plano < guion.Length - 1;
        int ciclo = lectura ? Mathf.FloorToInt(tiempoPlano * 2.5f) : -1;
        if ((ciclo >= 0 && ciclo != ultimoPulso) || plano != planoAnterior)
        {
            sonido.pitch = lectura ? 1.07f + .08f * (ciclo % 3) : .72f;
            sonido.PlayOneShot(pulso);
        }
        ultimoPulso = ciclo;
        float contacto = lectura ? Mathf.Pow(Mathf.Max(0, Mathf.Cos(tiempoPlano * Mathf.PI * 5)), 5) : 0;
        tecla.localPosition = new Vector3(tecla.localPosition.x, .063f - .013f * contacto, .078f);
        var color = guion[plano].lectura == "LECTURA INTERRUMPIDA" ? new Color(.86f, .23f, .13f)
            : Color.Lerp(new Color(.12f, .28f, .29f), new Color(.29f, .89f, .77f), .35f + contacto * .65f);
        testigo.color = color;
    }

    void LateUpdate()
    {
        if (actual != this || PausaJuego.Activa) return;
        Plano toma = guion[plano];
        float mezcla = Mathf.SmoothStep(0, 1, tiempoPlano / toma.segundos);
        bool pulsando = toma.encuadre == 2 && plano < guion.Length - 1;
        float pulsoMano = pulsando ? Mathf.Pow(Mathf.Max(0, Mathf.Cos(tiempoPlano * Mathf.PI * 5)), 5) : 0;
        float manos = Mathf.SmoothStep(0, 1, (tiempo - 3f) / 1.5f);
        if (toma.encuadre == 3) manos *= .32f;
        izquierda.Alcanzar(centro + frente * .18f - lado * .16f + Vector3.up * .09f, -lado, manos * .78f);
        derecha.Alcanzar(tecla.position + Vector3.up * (.075f - .045f * pulsoMano), lado, manos);

        Vector3 rostro = cabeza != null ? cabeza.position : jugador.transform.position + Vector3.up * 1.48f;
        if (cabeza != null)
        {
            cabezaBase = cabeza.localRotation;
            cabezaAplicada = true;
            float mirar = toma.encuadre == 3 ? Mathf.Sin(mezcla * Mathf.PI) : 0f;
            cabeza.rotation = Quaternion.AngleAxis(14f * manos - mirar * 24f, -lado) * cabeza.rotation;
            cabeza.rotation = Quaternion.AngleAxis(mirar * 21f, Vector3.up) * cabeza.rotation;
        }

        Vector3 objetivo, posicion;
        switch (toma.encuadre)
        {
            case 1:
                objetivo = Vector3.Lerp(rostro, centro, .63f);
                posicion = rostro + frente * .94f + lado * Mathf.Lerp(1.07f, .77f, mezcla) + Vector3.up * .13f;
                break;
            case 2:
                objetivo = Vector3.Lerp(centro + Vector3.up * .09f, derecha.Posicion(centro), .23f * manos);
                posicion = centro + frente * .57f + lado * Mathf.Lerp(.55f, .42f, mezcla) + Vector3.up * .58f;
                break;
            case 3:
                objetivo = rostro + Vector3.down * .035f;
                posicion = rostro - frente * .74f - lado * Mathf.Lerp(.63f, .43f, mezcla) + Vector3.up * .08f;
                break;
            default:
                objetivo = Vector3.Lerp(rostro, centro, .40f);
                posicion = rostro + frente * 1.47f - lado * Mathf.Lerp(1.44f, 1.15f, mezcla) + Vector3.up * .40f;
                break;
        }
        Vector3 salida = posicion - objetivo;
        float distancia = salida.magnitude;
        int cantidad = Physics.SphereCastNonAlloc(objetivo, .10f, salida.normalized, impactos, distancia,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < cantidad; i++)
        {
            if (impactos[i].transform.IsChildOf(jugador.transform)) continue;
            distancia = Mathf.Min(distancia, Mathf.Max(.08f, impactos[i].distance - .07f));
        }
        camara.transform.SetPositionAndRotation(objetivo + salida.normalized * distancia, Quaternion.LookRotation(-salida));
        camara.fieldOfView = toma.lente;
    }

    void OnGUI()
    {
        if (actual != this || Event.current.type != EventType.Repaint) return;
        float alto = Screen.height;
        Color anterior = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, alto * .09f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, alto * .86f, Screen.width, alto * .14f), Texture2D.whiteTexture);
        GUI.color = anterior;
        estiloSubtitulo ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        estiloSubtitulo.fontSize = Mathf.Clamp(Screen.height / 42, 14, 30);
        GUI.Label(new Rect(Screen.width * .08f, alto * .86f, Screen.width * .84f, alto * .085f),
            guion[plano].frase, estiloSubtitulo);
        GUI.Label(new Rect(20, alto * .025f, Screen.width - 40, alto * .05f), guion[plano].lectura);
        GUI.Label(new Rect(Screen.width - 142, alto * .95f, 138, alto * .05f), "Espacio · Saltar");
        float fundido = 1f - Mathf.Clamp01(tiempo / .48f);
        if (plano == guion.Length - 1)
            fundido = Mathf.Max(fundido, 1f - Mathf.Clamp01((guion[plano].segundos - tiempoPlano) / .45f));
        GUI.color = new Color(0f, 0f, 0f, fundido);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, alto), Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    void RestaurarPose()
    {
        izquierda?.Restaurar();
        derecha?.Restaurar();
        if (cabezaAplicada && cabeza != null) cabeza.localRotation = cabezaBase;
        cabezaAplicada = false;
    }

    public void Cancelar() => Terminar(false);

    void Terminar(bool continuar)
    {
        if (actual != this) return;
        RestaurarPose();
        if (actor != null) actor.SetFloat(Speed, velocidad);
        if (camara != null)
        {
            camara.transform.SetLocalPositionAndRotation(posicionVista, rotacionVista);
            camara.fieldOfView = lenteVista;
            camara.cullingMask = capas;
        }
        if (jugador != null) jugador.FijarEscenaDirigida(false);
        if (utileria != null) utileria.gameObject.SetActive(false);
        if (utileria != null) Destroy(utileria.gameObject);
        Destroy(carcasa);
        Destroy(testigo);
        Destroy(pulso);
        actual = null;
        var siguiente = alFinal;
        alFinal = null;
        vigente = null;
        if (continuar) siguiente?.Invoke();
    }

    void OnDisable() => Cancelar();
}
