using UnityEngine;

[DefaultExecutionOrder(40)]
public class PonerMascara : MonoBehaviour
{
    public Transform puntoCara;
    public Transform mascara;
    public CamaraPrimeraPersona jugador;
    [Min(1f)] public float duracionPoner = 2.45f;
    [Min(1f)] public float duracionQuitar = 2.35f;
    [Range(0.03f, 0.16f)] public float anchoAgarre = 0.085f;
    [Range(0.02f, 0.28f)] public float alturaArco = 0.15f;

    public bool EnCurso { get; private set; }
    public Vector3 DesplazamientoTorso => EnCurso && pose != null ? pose.DesplazamientoPecho : Vector3.zero;

    const float Contacto = 0.30f;
    const float InicioTraslado = 0.37f;
    const float FinTraslado = 0.81f;
    const float InicioRetirada = 0.87f;

    PoseMovil pose;
    Transform destino;
    bool quitando;
    bool sujeta;
    bool colocada;
    int capaOriginal;
    Vector3 escalaSuelo;
    Vector3 origenMascara;
    Quaternion giroOrigen;
    Quaternion muñecaReposo;
    float lado;
    float tiempo;
    float tiempoAcercamiento;
    bool alcanceFallido;
    Collider[] colisiones;

    void Awake()
    {
        if (mascara == null) return;
        escalaSuelo = mascara.localScale;
        capaOriginal = mascara.gameObject.layer;
        colisiones = mascara.GetComponentsInChildren<Collider>(true);
    }

    public bool IniciarCoger() => Comenzar(false, puntoCara);
    public bool IniciarDejar(Transform zona) => Comenzar(true, zona);

    bool Comenzar(bool quitar, Transform objetivo)
    {
        if (EnCurso || objetivo == null || puntoCara == null || mascara == null || jugador == null
            || jugador.animator == null || quitar != jugador.mascaraPuesta)
            return false;
        Animator animator = jugador.animator;
        pose = animator.GetComponent<PoseMovil>();
        if (pose == null) pose = animator.gameObject.AddComponent<PoseMovil>();
        if (!pose.Vincular(animator)) return false;

        destino = objetivo;
        quitando = quitar;
        origenMascara = mascara.position;
        giroOrigen = mascara.rotation;
        Transform cuerpo = jugador.transform;
        muñecaReposo = Quaternion.Inverse(cuerpo.rotation) * pose.Mano.rotation;
        lado = Vector3.Dot(pose.Mano.position - puntoCara.position, cuerpo.right) < 0f ? -1f : 1f;
        tiempo = 0f;
        tiempoAcercamiento = 0f;
        alcanceFallido = false;
        sujeta = colocada = false;
        EnCurso = true;
        return true;
    }

    void Update()
    {
        if (EnCurso && pose != null) pose.Restaurar();
    }

    void LateUpdate()
    {
        if (EnCurso) AnimarMascara(Time.deltaTime);
    }

    void OnDisable()
    {
        if (!EnCurso) return;
        if (sujeta && !colocada && mascara != null && destino != null && jugador != null)
            Colocar();
        if (pose != null) pose.Restaurar();
        EnCurso = false;
    }

    static float Suave(float inicio, float fin, float t)
    {
        float u = Mathf.InverseLerp(inicio, fin, t);
        return u * u * u * (u * (6f * u - 15f) + 10f);
    }

    static Vector3 Curva(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        Vector3 ab = Vector3.Lerp(a, b, t);
        Vector3 bc = Vector3.Lerp(b, c, t);
        Vector3 cd = Vector3.Lerp(c, d, t);
        return Vector3.Lerp(Vector3.Lerp(ab, bc, t), Vector3.Lerp(bc, cd, t), t);
    }

    void AnimarMascara(float segundos)
    {
        if (mascara == null || destino == null || jugador == null)
        {
            if (pose != null) pose.Restaurar();
            EnCurso = false;
            return;
        }

        Transform cuerpo = jugador.transform;
        Vector3 arriba = cuerpo.up;
        Vector3 delante = cuerpo.forward;
        Vector3 lateral = cuerpo.right * lado;
        Vector3 bordeCercano = quitando ? Vector3.zero
            : Vector3.ProjectOnPlane(cuerpo.position - origenMascara, arriba).normalized * 0.12f;
        Vector3 agarre = lateral * anchoAgarre - arriba * 0.045f + bordeCercano;
        if (!quitando && tiempo <= 0f && tiempoAcercamiento < 0.8f
            && pose.DistanciaDeAlcance(mascara.position + agarre) > 0.32f)
        {
            Vector3 hacia = Vector3.ProjectOnPlane(mascara.position - cuerpo.position, arriba);
            var controlador = jugador.GetComponent<CharacterController>();
            if (hacia.sqrMagnitude > 0.36f && controlador != null && controlador.enabled)
            {
                tiempoAcercamiento += segundos;
                float paso = Mathf.Min(1.25f * segundos, hacia.magnitude - 0.6f);
                controlador.Move(hacia.normalized * paso);
                jugador.animator.SetFloat("Speed", 1.25f, 0.10f, segundos);
                return;
            }
        }

        tiempo += segundos;
        float t = Mathf.Clamp01(tiempo / Mathf.Max(1f, quitando ? duracionQuitar : duracionPoner));
        float viaje = Suave(InicioTraslado, FinTraslado, t);
        agarre -= bordeCercano * viaje;
        Vector3 inicio = quitando && !sujeta ? mascara.position : origenMascara;
        Vector3 final = destino.position;
        Vector3 centro = quitando
            ? Curva(inicio, inicio + delante * 0.32f, final + arriba * alturaArco, final, viaje)
            : Curva(inicio, inicio + arriba * alturaArco, final + delante * 0.32f, final, viaje);
        if (alcanceFallido) centro = inicio;
        float retirada = alcanceFallido ? Suave(Contacto, 0.64f, t) : Suave(InicioRetirada, 1f, t);
        float peso = Suave(0f, Contacto, t) * (1f - retirada);
        float apoyo = Suave(0.42f, 0.56f, t) * (1f - Suave(0.75f, 0.9f, t));
        float inclinacion = quitando ? 18f * viaje : 20f * (1f - viaje);
        float cierre = Suave(0.24f, InicioTraslado, t) * (1f - Suave(FinTraslado, 0.90f, t));
        float giro = Mathf.Sin(viaje * Mathf.PI);
        Quaternion muñeca = cuerpo.rotation * Quaternion.Euler(-8f * giro, 0f, 16f * lado * giro) * muñecaReposo;
        float alcanceExtra = quitando ? Suave(0.20f, 0.76f, viaje) : 1f - Suave(0.22f, 0.78f, viaje);
        pose.PosarMascara(cuerpo, centro + agarre, centro - agarre, muñeca, peso, apoyo * 0.75f,
            inclinacion, cierre, alcanceExtra);
        if (!quitando)
            centro += (destino.position - final) * Suave(0.80f, 1f, viaje);

        if (!sujeta && !alcanceFallido && t >= Contacto)
            alcanceFallido = Vector3.Distance(pose.Mano.position, centro + agarre) > 0.13f;
        if (!sujeta && !alcanceFallido && t >= Contacto)
        {
            sujeta = true;
            origenMascara = mascara.position;
            giroOrigen = mascara.rotation;
            mascara.SetParent(null, true);
            CambiarColisiones(false);
            if (quitando)
            {
                CambiarCapa(mascara, capaOriginal);
                jugador.mascaraPuesta = false;
            }
            centro = origenMascara;
        }

        if (sujeta && !colocada)
        {
            mascara.SetPositionAndRotation(centro, Quaternion.Slerp(giroOrigen, destino.rotation, viaje));
            if (t >= FinTraslado) Colocar();
        }

        if (t >= 1f)
        {
            pose.Restaurar();
            EnCurso = false;
        }
    }

    void Colocar()
    {
        colocada = true;
        if (quitando)
        {
            mascara.SetPositionAndRotation(destino.position, destino.rotation);
            mascara.localScale = escalaSuelo;
            CambiarColisiones(true);
            return;
        }

        mascara.SetParent(puntoCara, true);
        mascara.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        int capa = LayerMask.NameToLayer("MascaraJugador");
        if (capa >= 0) CambiarCapa(mascara, capa);
        jugador.mascaraPuesta = true;
    }

    void CambiarColisiones(bool activas)
    {
        if (colisiones == null) return;
        foreach (Collider colision in colisiones)
            if (colision != null) colision.enabled = activas;
    }

    static void CambiarCapa(Transform raiz, int capa)
    {
        raiz.gameObject.layer = capa;
        foreach (Transform hijo in raiz) CambiarCapa(hijo, capa);
    }
}
