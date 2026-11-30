using UnityEngine;

[DefaultExecutionOrder(40)]
public class PonerMascara : MonoBehaviour
{
    public Transform puntoCara;
    [SerializeField] Vector3 ajusteRotacionEnCara;
    public Transform mascara;
    public CamaraPrimeraPersona jugador;
    [Min(1f)] public float duracionPoner = 1.55f;
    [Min(1f)] public float duracionQuitar = 1.50f;
    [Range(0.03f, 0.16f)] public float anchoAgarre = 0.085f;
    [Range(0.02f, 0.28f)] public float alturaArco = 0.15f;
    [Range(0f, 0.1f)] public float profundidadAgarre = 0.035f;

    [Header("Paso al recoger")]
    [Min(0.1f)] public float longitudPaso = 0.65f;
    [Min(0.1f)] public float duracionPaso = 0.56f;
    [Range(0f, 0.35f)] public float avanceMaximoAlCoger = 0.26f;
    [Range(0f, 0.35f)] public float avanceMaximoAlDejar = 0.26f;

    public bool EnCurso { get; private set; }
    public float Avance { get; private set; }
    public Vector3 PuntoAccion => mascara != null ? mascara.position : transform.position;
    public bool Guardada { get; private set; }
    public bool Comprada { get; private set; }
    public event System.Action<bool> AlColocarComprada;
    Transform referenciaOriginal;

    const float Contacto = 0.33f;
    const float Despegue = 0.39f;
    const float Llegada = 0.78f;
    const float Soltar = 0.84f;

    PoseMovil pose;
    Transform destino, padreInicial;
    bool quitando, sujeta, colocada;
    bool guardarEnInventario, sacandoDelInventario;
    Transform bolsillo;
    string ClaveInventario => "mascara-guardada:" + gameObject.scene.path;
    int capaOriginal;
    Vector3 escalaSuelo, posicionInicial, escalaInicial;
    Quaternion giroInicial, giroManoEnMascara, rotacionLocalEnCara;
    Vector3 posicionManoEnMascara;
    Vector3 origenTraslado;
    Quaternion giroTraslado;
    float lado, tiempo, tiempoPaso, distanciaPaso;
    Vector3 direccionPaso, ajusteModelo;
    Collider[] colisiones;
    bool[] colisionesOriginales;

    void Awake()
    {
        referenciaOriginal=mascara;
        PrepararModelo();
    }

    void PrepararModelo()
    {
        if (mascara == null) return;
        escalaSuelo = mascara.localScale;
        capaOriginal = mascara.gameObject.layer;
        colisiones = mascara.GetComponentsInChildren<Collider>(true);
        colisionesOriginales = new bool[colisiones.Length];
        for (int i = 0; i < colisiones.Length; i++)
            colisionesOriginales[i] = colisiones[i].enabled;
    }

    public bool UsarComprada(Transform modelo,bool puesta)
    {
        if(modelo==null || EnCurso || jugador.mascaraPuesta) return false;
        if(Comprada && mascara!=null) Destroy(mascara.gameObject);
        else if(referenciaOriginal!=null) referenciaOriginal.gameObject.SetActive(false);
        mascara=modelo;
        Comprada=true;
        PrepararModelo();
        Alojamiento();
        OcultarEnBolsillo();
        Guardada=!puesta;
        if(puesta)
        {
            rotacionLocalEnCara=CalcularRotacionEnCara(jugador.transform);
            mascara.gameObject.SetActive(true);
            quitando=false;
            Colocar();
        }
        return true;
    }

    void Start()
    {
        if (mascara == null || jugador == null || !Progreso.Instancia.Flag(ClaveInventario)) return;
        Guardada = true;
        Alojamiento();
        OcultarEnBolsillo();
    }

    public bool IniciarCoger() => !Guardada && Comenzar(false, puntoCara);
    public bool IniciarDejar(Transform zona) => !Comprada && Comenzar(true, zona);

    public bool AlternarInventario()
    {
        if (EnCurso || jugador == null || mascara == null) return false;
        if (jugador.mascaraPuesta)
        {
            if (!Comenzar(true, Alojamiento())) return false;
            guardarEnInventario = true;
        }
        else if (Guardada)
        {
            if (!Comenzar(false, puntoCara)) return false;
            sacandoDelInventario = true;
            mascara.gameObject.SetActive(true);
        }
        else return false;

        // El bolsillo está en el jugador, así que se omite el paso hacia la mesa.
        distanciaPaso = 0f;
        tiempoPaso = duracionPaso;
        return true;
    }

    Transform Alojamiento()
    {
        if (bolsillo != null) return bolsillo;
        bolsillo = new GameObject("Bolsillo de la máscara").transform;
        bolsillo.SetParent(jugador.transform, false);
        bolsillo.localPosition = new Vector3(.20f, .93f, .06f);
        bolsillo.localRotation = Quaternion.Euler(24f, -18f, 8f);
        return bolsillo;
    }

    void OcultarEnBolsillo()
    {
        mascara.SetParent(bolsillo, true);
        mascara.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        CambiarColisiones(false);
        mascara.gameObject.SetActive(false);
    }

    bool Comenzar(bool quitar, Transform objetivo)
    {
        if (!isActiveAndEnabled || EnCurso || objetivo == null || puntoCara == null || mascara == null
            || jugador == null || jugador.animator == null || quitar != jugador.mascaraPuesta)
            return false;

        Animator animator = jugador.animator;
        pose = animator.GetComponent<PoseMovil>();
        if (pose == null) pose = animator.gameObject.AddComponent<PoseMovil>();
        if (!pose.Vincular(animator)) return false;

        destino = objetivo;
        quitando = quitar;
        guardarEnInventario = sacandoDelInventario = false;
        padreInicial = mascara.parent;
        posicionInicial = mascara.localPosition;
        giroInicial = mascara.localRotation;
        escalaInicial = mascara.localScale;

        Transform cuerpo = jugador.transform;
        if (!quitar) rotacionLocalEnCara = CalcularRotacionEnCara(cuerpo);
        lado = Vector3.Dot(pose.Mano.position - puntoCara.position, cuerpo.right) < 0f ? -1f : 1f;
        // Guarda el agarre en el espacio de la máscara para que gire junto a ella.
        Vector3 borde = cuerpo.right * (lado * anchoAgarre) + cuerpo.up * (quitar ? -0.035f : 0.045f)
            - cuerpo.forward * (quitar ? 0f : profundidadAgarre);
        posicionManoEnMascara = Quaternion.Inverse(mascara.rotation) * borde;
        giroManoEnMascara = Quaternion.Inverse(mascara.rotation) *
            pose.OrientarAgarre(-borde, quitar ? -cuerpo.forward : cuerpo.up);
        origenTraslado = mascara.position;
        giroTraslado = mascara.rotation;
        Vector3 objetivoPaso = quitar ? destino.position : mascara.position;
        Vector3 hacia = Vector3.ProjectOnPlane(objetivoPaso - cuerpo.position, cuerpo.up);
        distanciaPaso = Mathf.Min(longitudPaso, Mathf.Max(0.45f, hacia.magnitude - 0.25f));
        direccionPaso = hacia.sqrMagnitude > 0.0001f ? hacia.normalized : cuerpo.forward;
        tiempo = tiempoPaso = Avance = 0f;
        sujeta = colocada = false;
        EnCurso = true;
        return true;
    }

    Quaternion CalcularRotacionEnCara(Transform cuerpo)
    {
        // El hocico de Mask_Bear apunta a -Z y las orejas a +Y en su malla.
        Quaternion inversa = Quaternion.Inverse(puntoCara.rotation);
        Vector3 frente = inversa * -cuerpo.forward;
        Vector3 arriba = inversa * cuerpo.up;
        Vector3 mejorFrente = Vector3.forward;
        Vector3 mejorArriba = Vector3.up;
        float mejorAlineacion = float.NegativeInfinity;
        foreach (Vector3 ejeFrente in EjesAnclaje)
        {
            foreach (Vector3 ejeArriba in EjesAnclaje)
            {
                if (Vector3.Dot(ejeFrente, ejeArriba) != 0f) continue;
                float alineacion = Vector3.Dot(frente, ejeFrente) + Vector3.Dot(arriba, ejeArriba);
                if (alineacion <= mejorAlineacion) continue;
                mejorAlineacion = alineacion;
                mejorFrente = ejeFrente;
                mejorArriba = ejeArriba;
            }
        }
        return Quaternion.LookRotation(mejorFrente, mejorArriba) * Quaternion.Euler(ajusteRotacionEnCara);
    }

    static readonly Vector3[] EjesAnclaje =
    {
        Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
    };

    Quaternion RotacionDestino => quitando ? destino.rotation : puntoCara.rotation * rotacionLocalEnCara;
    void Update()
    {
        if (!EnCurso) return;
        if (pose != null) pose.Restaurar();
        RetirarAvanceVisual();
    }

    void LateUpdate()
    {
        if (EnCurso) Animar(Time.deltaTime);
    }

    void OnDisable() => Terminar();

    static float Suave(float inicio, float fin, float t)
    {
        float u = Mathf.InverseLerp(inicio, fin, t);
        return u * u * u * (u * (6f * u - 15f) + 10f);
    }

    void AnimarPaso(float progreso, float regreso)
    {
        Transform modelo = jugador.animator.transform;
        if (modelo == jugador.transform || modelo.parent == null) return;

        float avancePie = (Suave(0.08f, 0.88f, progreso) - regreso) * distanciaPaso;
        float avanceCuerpo = (Suave(0.24f, 1f, progreso) - regreso) * distanciaPaso * 0.75f;
        float levantar = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.08f, 0.88f, progreso)) * 0.105f
            + Mathf.Sin(Mathf.PI * regreso) * 0.055f;

        Transform cuerpo = jugador.transform;
        float flexion = avanceCuerpo * 0.15f;
        Vector3 desplazamiento = direccionPaso * avanceCuerpo - cuerpo.up * flexion;
        if (Avance > 0f)
        {
            // El cuerpo acompaña a la mano cuando el agarre está junto al apoyo.
            float pesoAlcance = quitando
                ? Suave(0.50f, Llegada, Avance) * (1f - Suave(Soltar, 0.99f, Avance))
                : Suave(0.06f, Contacto, Avance) * (1f - Suave(Despegue, 0.69f, Avance));
            Vector3 agarreApoyo = quitando
                ? destino.position + destino.rotation * posicionManoEnMascara
                : origenTraslado + giroTraslado * posicionManoEnMascara;
            float margen = pose.DistanciaDeAlcance(agarreApoyo - desplazamiento);
            float reserva = Mathf.Min(quitando ? avanceMaximoAlDejar : avanceMaximoAlCoger, margen + 0.085f);
            desplazamiento += direccionPaso * (reserva * pesoAlcance);
            desplazamiento -= cuerpo.up * (reserva * pesoAlcance * 0.23f);
        }
        ajusteModelo = modelo.parent.InverseTransformVector(desplazamiento);
        modelo.localPosition += ajusteModelo;
        pose.PosarPaso(cuerpo, direccionPaso, avancePie, desplazamiento, levantar);
    }
    void Animar(float segundos)
    {
        if (mascara == null || destino == null || jugador == null)
        {
            Terminar();
            return;
        }

        Transform cuerpo = jugador.transform;
        if (tiempoPaso < duracionPaso)
        {
            tiempoPaso = Mathf.Min(tiempoPaso + segundos, duracionPaso);
            AnimarPaso(tiempoPaso / duracionPaso, 0f);
            return;
        }

        tiempo += segundos;
        Avance = Mathf.Clamp01(tiempo / Mathf.Max(1f, quitando ? duracionQuitar : duracionPoner));
        float inicioRegreso = quitando ? Soltar : 0.77f;
        AnimarPaso(1f, Suave(inicioRegreso, 1f, Avance));
        float t = Avance;
        Vector3 inicio = sujeta ? origenTraslado : mascara.position;
        Quaternion giro = sujeta ? giroTraslado : mascara.rotation;
        float viaje = Suave(Despegue, Llegada, t);
        float peso = Suave(0.10f, Contacto, t)
            * (1f - Suave(Soltar, 0.98f, t));

        Vector3 fuera = cuerpo.forward;
        Vector3 arco = quitando ? fuera * 0.27f : fuera * 0.22f;
        float inclinacion = quitando ? 11f * viaje : 11f * (1f - viaje);
        Vector3 objetivoPrevio = Vector3.Lerp(inicio, destino.position, viaje)
            + Quaternion.Slerp(giro, RotacionDestino, viaje) * posicionManoEnMascara;
        pose.InclinarParaMascara(cuerpo, objetivoPrevio, inclinacion, peso);

        // El anclaje de la cara se lee después de inclinar el torso y la cabeza.
        if (!sujeta)
        {
            inicio = mascara.position;
            giro = mascara.rotation;
        }
        Vector3 asiento = destino.position;
        Vector3 intermedio = Vector3.Lerp(inicio, asiento, 0.52f) + arco + cuerpo.up * alturaArco;
        Vector3 centro = Vector3.Lerp(Vector3.Lerp(inicio, intermedio, viaje),
            Vector3.Lerp(intermedio, asiento, viaje), viaje);
        Quaternion rotacion = Quaternion.Slerp(giro, RotacionDestino, viaje);
        if (quitando)
            rotacion = Quaternion.AngleAxis(18f * Mathf.Sin(viaje * Mathf.PI), cuerpo.right) * rotacion;

        Vector3 agarre = rotacion * posicionManoEnMascara;
        Vector3 objetivo = centro + agarre;
        Vector3 apoyo = centro - cuerpo.right * (lado * anchoAgarre) - cuerpo.up * 0.055f;
        float retiradaApoyo = quitando ? Suave(0.64f, Llegada, t) : Suave(0.80f, 0.95f, t);
        float pesoApoyo = Suave(0.38f, 0.58f, t) * (1f - retiradaApoyo);
        float cierre = Suave(0.25f, Despegue, t) * (1f - Suave(Llegada, 0.91f, t));
        pose.PosarMascara(cuerpo, objetivo, apoyo, rotacion * giroManoEnMascara, lado, peso,
            pesoApoyo, cierre, centro);

        if (!sujeta && t >= Contacto)
        {
            sujeta = true;
            origenTraslado = mascara.position;
            giroTraslado = mascara.rotation;
            mascara.SetParent(null, true);
            CambiarColisiones(false);
            if (quitando)
            {
                CambiarCapa(mascara, capaOriginal);
                jugador.mascaraPuesta = false;
            }
        }

        if (sujeta && !colocada)
        {
            // Al cerrar los dedos se absorbe la pequeña diferencia entre la muñeca y el objetivo.
            float unido = Suave(Despegue, 0.61f, t);
            float asentar = Suave(Llegada, Soltar, t);
            Vector3 ajusteMano = Vector3.ClampMagnitude(pose.Mano.position - objetivo, 0.075f);
            mascara.SetPositionAndRotation(Vector3.Lerp(centro + ajusteMano * unido, asiento, asentar), rotacion);
            if (t >= Soltar) Colocar();
        }

        if (t >= 1f) Terminar();
    }

    void Terminar()
    {
        if (!EnCurso) return;
        if (sujeta && !colocada && mascara != null)
        {
            mascara.SetParent(padreInicial, false);
            mascara.SetLocalPositionAndRotation(posicionInicial, giroInicial);
            mascara.localScale = escalaInicial;
            int capaCara = LayerMask.NameToLayer("MascaraJugador");
            CambiarCapa(mascara, quitando && capaCara >= 0 ? capaCara : capaOriginal);
            CambiarColisiones(!quitando);
            if (jugador != null) jugador.mascaraPuesta = quitando;
        }
        if (pose != null) pose.Restaurar();
        if (sacandoDelInventario && Guardada && mascara != null)
            OcultarEnBolsillo();
        EnCurso = false;
        Avance = 0f;
        RetirarAvanceVisual();
    }

    void RetirarAvanceVisual()
    {
        if (jugador != null && jugador.animator != null)
            jugador.animator.transform.localPosition -= ajusteModelo;
        ajusteModelo = Vector3.zero;
    }

    void Colocar()
    {
        colocada = true;
        if (quitando)
        {
            if (guardarEnInventario)
            {
                Guardada = true;
                OcultarEnBolsillo();
                if(Comprada) AlColocarComprada?.Invoke(false);
                else Progreso.Instancia.PonerFlag(ClaveInventario, true);
                Progreso.Instancia.Guardar();
                return;
            }
            mascara.SetPositionAndRotation(destino.position, destino.rotation);
            mascara.localScale = escalaSuelo;
            CambiarColisiones(true);
            return;
        }

        mascara.SetParent(puntoCara, true);
        mascara.SetLocalPositionAndRotation(Vector3.zero, rotacionLocalEnCara);
        int capa = LayerMask.NameToLayer("MascaraJugador");
        if (capa >= 0) CambiarCapa(mascara, capa);
        jugador.mascaraPuesta = true;
        if (Guardada)
        {
            Guardada = false;
            if(!Comprada) Progreso.Instancia.PonerFlag(ClaveInventario, false);
            Progreso.Instancia.Guardar();
        }
        if(Comprada) AlColocarComprada?.Invoke(true);
    }

    void CambiarColisiones(bool activas)
    {
        if (colisiones == null) return;
        for (int i = 0; i < colisiones.Length; i++)
            if (colisiones[i] != null) colisiones[i].enabled = activas && colisionesOriginales[i];
    }

    static void CambiarCapa(Transform raiz, int capa)
    {
        raiz.gameObject.layer = capa;
        foreach (Transform hijo in raiz) CambiarCapa(hijo, capa);
    }
}
