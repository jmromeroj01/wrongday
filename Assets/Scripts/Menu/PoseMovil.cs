using System.Collections.Generic;
using UnityEngine;

// Pose aplicada después del Animator. Los clips regulan el alcance, agarre, mirada y toque.
public sealed class PoseMovil : MonoBehaviour
{
    public float alcance;
    public float agarre;
    public float mirada;
    public float toque;
    Transform perfil;
    Transform perfilToque;
    GameObject muestreador;

    Transform hombro, brazo, codo, mano, brazoLibre, codoLibre, manoLibre, cabeza, pechoRig;
    Transform indiceDerecho, meñiqueDerecho;
    Transform musloDerecho, rodillaDerecha, pieDerecho, musloIzquierdo, rodillaIzquierda, pieIzquierdo;
    readonly List<Transform> dedos = new();
    readonly List<Transform> indice = new();
    readonly Dictionary<Transform, (Quaternion antes, Quaternion despues)> cambios = new();
    Vector3 pechoAntes, pechoDespues;
    bool pechoDesplazado;
    Transform cadera;
    Vector3 caderaAntes, caderaDespues;
    bool caderaDesplazada;

    public Transform Mano => mano;

    public bool Vincular(Animator animator)
    {
        if (animator == null || !animator.isHuman) return false;
        brazo = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        hombro = animator.GetBoneTransform(HumanBodyBones.RightShoulder);
        codo = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        mano = animator.GetBoneTransform(HumanBodyBones.RightHand);
        brazoLibre = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        codoLibre = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        manoLibre = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        cabeza = animator.GetBoneTransform(HumanBodyBones.Head);
        pechoRig = animator.GetBoneTransform(HumanBodyBones.Chest);
        cadera = animator.GetBoneTransform(HumanBodyBones.Hips);
        musloDerecho = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        rodillaDerecha = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        pieDerecho = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        musloIzquierdo = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        rodillaIzquierda = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        pieIzquierdo = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        indiceDerecho = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        meñiqueDerecho = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        dedos.Clear();
        indice.Clear();
        for (int i = (int)HumanBodyBones.RightThumbProximal; i <= (int)HumanBodyBones.RightLittleDistal; i++)
        {
            var hueso = animator.GetBoneTransform((HumanBodyBones)i);
            if (hueso != null && hueso.childCount > 0) dedos.Add(hueso);
        }
        for (int i = (int)HumanBodyBones.LeftIndexProximal; i <= (int)HumanBodyBones.LeftIndexDistal; i++)
        {
            var hueso = animator.GetBoneTransform((HumanBodyBones)i);
            if (hueso != null && hueso.childCount > 0) indice.Add(hueso);
        }
        if (brazo == null || codo == null || mano == null) return false;
        if (perfil == null)
        {
            muestreador = new GameObject("Muestras de pose del móvil");
            muestreador.transform.SetParent(animator.transform, false);
            perfil = new GameObject("PerfilMovil").transform;
            perfil.SetParent(muestreador.transform, false);
            perfilToque = new GameObject("Toque").transform;
            perfilToque.SetParent(perfil, false);
        }
        return true;
    }

    public void Evaluar(AnimationClip clip, float tiempo)
    {
        clip.SampleAnimation(muestreador, tiempo);
        Vector3 datos = perfil.localPosition;
        alcance = Mathf.Clamp01(datos.x);
        agarre = Mathf.Clamp01(datos.y);
        mirada = Mathf.Clamp01(datos.z);
        toque = Mathf.Clamp01(perfilToque.localPosition.x);
    }

    public void Restaurar()
    {
        if (caderaDesplazada && cadera != null && cadera.localPosition.Equals(caderaDespues))
            cadera.localPosition = caderaAntes;
        caderaDesplazada = false;
        if (pechoDesplazado && pechoRig != null && pechoRig.localPosition.Equals(pechoDespues))
            pechoRig.localPosition = pechoAntes;
        pechoDesplazado = false;
        foreach (var cambio in cambios)
            if (cambio.Key != null && Quaternion.Angle(cambio.Key.localRotation, cambio.Value.despues) < 0.01f)
                cambio.Key.localRotation = cambio.Value.antes;
        cambios.Clear();
    }

    public void AgacharseParaObjeto(Transform jugador, float altura)
    {
        if (cadera == null || pieDerecho == null || pieIzquierdo == null || altura <= 0.001f) return;
        caderaAntes = cadera.localPosition;
        Vector3 desplazamiento = -jugador.up * altura - jugador.forward * (altura * .12f);
        cadera.position += desplazamiento;
        caderaDespues = cadera.localPosition;
        caderaDesplazada = true;
        ColocarPie(musloDerecho, rodillaDerecha, pieDerecho, -desplazamiento, jugador.forward, jugador.up, 0f);
        ColocarPie(musloIzquierdo, rodillaIzquierda, pieIzquierdo, -desplazamiento, jugador.forward, jugador.up, 0f);
    }

    public float DistanciaDeAlcance(Vector3 objetivo)
    {
        float longitud = Vector3.Distance(brazo.position, codo.position)
            + Vector3.Distance(codo.position, mano.position);
        return Mathf.Max(0f, Vector3.Distance(brazo.position, objetivo) - longitud + 0.035f);
    }

    void Girar(Transform hueso, Quaternion rotacion)
    {
        var antes = cambios.TryGetValue(hueso, out var anterior) ? anterior.antes : hueso.localRotation;
        hueso.rotation = rotacion;
        cambios[hueso] = (antes, hueso.localRotation);
    }

    void ResolverExtremidad(Transform superior, Transform inferior, Transform palma, Vector3 destino, Vector3 guia, float peso)
    {
        if (superior == null || inferior == null || palma == null || peso <= 0f) return;
        destino = Vector3.Lerp(palma.position, destino, peso);
        Vector3 origen = superior.position;
        float a = Vector3.Distance(origen, inferior.position);
        float b = Vector3.Distance(inferior.position, palma.position);
        Vector3 diferencia = destino - origen;
        if (Mathf.Min(Mathf.Min(a, b), diferencia.magnitude) < 0.001f) return;
        Vector3 eje = diferencia.normalized;
        float d = Mathf.Clamp(diferencia.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
        float axial = (a * a - b * b + d * d) / (2f * d);
        Vector3 plano = Vector3.ProjectOnPlane(guia - origen, eje).normalized;
        if (plano.sqrMagnitude < 0.001f) return;
        Vector3 articulacion = origen + eje * axial + plano * Mathf.Sqrt(Mathf.Max(0f, a * a - axial * axial));
        Girar(superior, Quaternion.FromToRotation(inferior.position - origen, articulacion - origen) * superior.rotation);
        Girar(inferior, Quaternion.FromToRotation(palma.position - inferior.position, origen + eje * d - inferior.position) * inferior.rotation);
    }

    void Flexionar(List<Transform> huesos, Vector3 hacia, float peso)
    {
        foreach (var hueso in huesos)
        {
            Vector3 segmento = hueso.GetChild(0).position - hueso.position;
            Vector3 eje = Vector3.Cross(segmento, hacia);
            if (eje.sqrMagnitude > 1e-8f)
                Girar(hueso, Quaternion.AngleAxis(24f * peso, eje.normalized) * hueso.rotation);
        }
    }

    public void PosarPaso(Transform jugador, Vector3 direccion, float avancePie, Vector3 desplazamientoCuerpo, float altura)
    {
        if (avancePie <= 0.0001f && desplazamientoCuerpo.sqrMagnitude <= 1e-8f && altura <= 0.0001f) return;
        Vector3 compensacion = -desplazamientoCuerpo;
        ColocarPie(musloDerecho, rodillaDerecha, pieDerecho,
            compensacion + direccion * avancePie + jugador.up * altura, jugador.forward, jugador.up, altura);
        ColocarPie(musloIzquierdo, rodillaIzquierda, pieIzquierdo,
            compensacion, jugador.forward, jugador.up, 0f);
    }

    void ColocarPie(Transform muslo, Transform rodilla, Transform pie, Vector3 desplazamiento,
        Vector3 adelante, Vector3 arriba, float altura)
    {
        if (muslo == null || rodilla == null || pie == null) return;
        Quaternion orientacion = pie.rotation;
        Vector3 guia = rodilla.position + adelante * 0.35f;
        ResolverExtremidad(muslo, rodilla, pie, pie.position + desplazamiento, guia, 1f);
        Vector3 eje = Vector3.Cross(arriba, adelante);
        Girar(pie, Quaternion.AngleAxis(altura * 95f, eje) * orientacion);
    }
    public Quaternion OrientarAgarre(Vector3 dedosHacia, Vector3 palmaHacia)
    {
        if (indiceDerecho == null || meñiqueDerecho == null) return mano.rotation;
        Vector3 nudillos = (indiceDerecho.position + meñiqueDerecho.position) * 0.5f - mano.position;
        Vector3 normal = Vector3.Cross(nudillos, indiceDerecho.position - meñiqueDerecho.position);
        if (normal.sqrMagnitude < 1e-8f || Vector3.Cross(dedosHacia, palmaHacia).sqrMagnitude < 1e-8f)
            return mano.rotation;

        return Quaternion.LookRotation(dedosHacia, palmaHacia)
            * Quaternion.Inverse(Quaternion.LookRotation(nudillos, normal)) * mano.rotation;
    }

    public void InclinarParaMascara(Transform jugador, Vector3 objetivo, float inclinacion, float peso)
    {
        if (pechoRig == null || peso <= 0f) return;
        Vector3 hacia = Vector3.ProjectOnPlane(objetivo - pechoRig.position, jugador.up);
        float giro = Mathf.Atan2(Vector3.Dot(hacia, jugador.right), 0.35f) * Mathf.Rad2Deg;
        Girar(pechoRig, Quaternion.AngleAxis(Mathf.Clamp(giro, -12f, 12f) * peso, jugador.up)
            * Quaternion.AngleAxis(inclinacion * peso, jugador.right) * pechoRig.rotation);

        float extension = Mathf.Min(0.055f, DistanciaDeAlcance(objetivo)) * peso;
        if (extension > 0f && pechoRig.parent != null)
        {
            pechoAntes = pechoRig.localPosition;
            pechoRig.position += (objetivo - brazo.position).normalized * extension;
            pechoDespues = pechoRig.localPosition;
            pechoDesplazado = true;
        }

        if (cabeza != null)
            Girar(cabeza, Quaternion.AngleAxis(inclinacion * peso * 0.32f, jugador.right) * cabeza.rotation);
    }

    public void PosarMascara(Transform jugador, Vector3 objetivo, Vector3 apoyo, Quaternion muñeca,
        float lado, float peso, float pesoApoyo, float cierre, Vector3 centroMascara)
    {
        if (peso <= 0f) return;
        if (hombro != null)
        {
            Vector3 desde = brazo.position - hombro.position;
            Vector3 hacia = objetivo - hombro.position;
            Quaternion giroHombro = Quaternion.FromToRotation(desde, hacia) * hombro.rotation;
            Girar(hombro, Quaternion.RotateTowards(hombro.rotation, giroHombro, 13f * peso));
        }
        Vector3 centro = pechoRig != null ? pechoRig.position : brazo.position;
        ResolverExtremidad(brazo, codo, mano, objetivo,
            centro + jugador.right * (0.42f * lado) - jugador.up * 0.42f - jugador.forward * 0.08f, peso);
        Girar(mano, Quaternion.Slerp(mano.rotation, muñeca, peso));
        Flexionar(dedos, centroMascara - mano.position, cierre * peso);
        ResolverExtremidad(brazoLibre, codoLibre, manoLibre, apoyo,
            centro - jugador.right * (0.42f * lado) - jugador.up * 0.42f, pesoApoyo * peso);
        if (manoLibre != null && indice.Count > 0 && pesoApoyo > 0f)
        {
            Vector3 direccion = indice[0].position - manoLibre.position;
            Vector3 hacia = centroMascara - manoLibre.position;
            Girar(manoLibre, Quaternion.Slerp(manoLibre.rotation,
                Quaternion.FromToRotation(direccion, hacia) * manoLibre.rotation, pesoApoyo * peso));
        }
    }

    public void Aplicar(Transform jugador, Transform anclaje, Transform telefono, Vector3 bolsillo, Vector3 pecho,
        Vector3 rotacionPantalla, Vector3 posicionTelefonoEnMano, Quaternion rotacionManoBase, Quaternion rotacionJugadorBase, float peso,
        float respiracion)
    {
        Vector3 destino = Vector3.Lerp(bolsillo, pecho, alcance);
        Vector3 origen = jugador.InverseTransformPoint(transform.position);
        Vector3 hombroLocal = jugador.InverseTransformPoint(brazo.position);
        float lado = hombroLocal.x < origen.x ? -1f : 1f;
        Vector3 escalaModelo = transform.lossyScale;
        Vector3 escalaJugador = jugador.lossyScale;
        var escala = new Vector3(escalaModelo.x / escalaJugador.x, escalaModelo.y / escalaJugador.y,
            escalaModelo.z / escalaJugador.z);
        Vector3 Punto(Vector3 p) => jugador.TransformPoint(origen + Vector3.Scale(p, escala));
        destino.x *= lado;
        destino.y += respiracion * alcance;
        Vector3 pechoMundo = Punto(destino);
        if (hombro != null)
            Girar(hombro, Quaternion.AngleAxis(6f * lado * agarre * peso, jugador.up) * hombro.rotation);
        ResolverExtremidad(brazo, codo, mano, pechoMundo, Punto(new Vector3(0.46f * lado, 0.92f, -0.11f)), peso);
        Quaternion orientacion = jugador.rotation * Quaternion.Euler(rotacionPantalla);
        Quaternion natural = jugador.rotation * Quaternion.Inverse(rotacionJugadorBase) * rotacionManoBase;
        if (indiceDerecho != null && meñiqueDerecho != null)
        {
            Vector3 nudillos = (indiceDerecho.position + meñiqueDerecho.position) * 0.5f - mano.position;
            Vector3 normalPalma = Vector3.Cross(nudillos, indiceDerecho.position - meñiqueDerecho.position);
            if (normalPalma.sqrMagnitude > 1e-8f)
            {
                Quaternion desde = Quaternion.LookRotation(nudillos, normalPalma);
                Vector3 direccionDedos = orientacion * Vector3.left;
                Quaternion hasta = Quaternion.LookRotation(direccionDedos * lado + orientacion * Vector3.up * 0.35f,
                    orientacion * Vector3.back * lado);
                natural = Quaternion.Slerp(natural, hasta * Quaternion.Inverse(desde) * mano.rotation, 0.70f);
            }
        }
        Girar(mano, Quaternion.Slerp(mano.rotation, natural, agarre * peso * 0.75f));
        posicionTelefonoEnMano.x *= lado;
        Vector3 centro = mano.position + orientacion * posicionTelefonoEnMano;
        anclaje.SetPositionAndRotation(centro, orientacion);
        if (telefono.parent != anclaje) telefono.SetPositionAndRotation(centro, orientacion);
        Flexionar(dedos, telefono.position - mano.position, agarre * peso);
        // Deja libre el cristal también con manos de escala uniforme.
        float fondo = 0.027f;
        foreach (var dedo in dedos)
        {
            Vector3 inicio = telefono.InverseTransformPoint(dedo.position);
            Vector3 fin = telefono.InverseTransformPoint(dedo.GetChild(0).position);
            for (int i = 0; i <= 2; i++)
            {
                Vector3 punto = Vector3.Lerp(inicio, fin, i * 0.5f);
                float margen = Mathf.Max(Mathf.Abs(punto.x) - 0.039f, Mathf.Abs(punto.y) - 0.074f);
                float cerca = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.022f, margen));
                fondo = Mathf.Min(fondo, Mathf.Lerp(0.027f, punto.z, cerca));
            }
        }
        Vector3 ajuste = orientacion * Vector3.back * (Mathf.Clamp(0.027f - fondo, 0f, 0.055f) * agarre * peso);
        anclaje.position += ajuste;
        if (telefono.parent != anclaje) telefono.position = anclaje.position;
        if (toque > 0f)
        {
            Vector3 punta = telefono.TransformPoint(new Vector3(0.008f, -0.004f, -0.012f));
            Vector3 direccion = telefono.right * lado;
            Vector3 muñeca = punta - direccion * 0.075f - telefono.up * 0.035f + telefono.forward * 0.02f;
            ResolverExtremidad(brazoLibre, codoLibre, manoLibre, muñeca,
                Punto(new Vector3(-0.39f * lado, 1.02f, 0.09f)), toque * peso);
            if (indice.Count > 0)
            {
                Transform baseIndice = indice[0];
                Girar(manoLibre, Quaternion.Slerp(manoLibre.rotation,
                    Quaternion.FromToRotation(baseIndice.position - manoLibre.position, punta - manoLibre.position) * manoLibre.rotation,
                    toque * peso));
                Flexionar(indice, punta - baseIndice.position, toque * 0.5f);
            }
        }

        if (cabeza != null)
        {
            Vector3 hacia = telefono.position - cabeza.position;
            Vector3 frente = jugador.forward;
            if (hacia.sqrMagnitude > 0.001f)
            {
                Quaternion giro = Quaternion.FromToRotation(frente, hacia);
                Girar(cabeza, Quaternion.Slerp(Quaternion.identity, giro, mirada * peso * 0.55f) * cabeza.rotation);
            }
        }
    }
}
