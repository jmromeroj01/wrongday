using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Las escenas de acción de la campaña secreta:
//  · TIROTEO: los hombres de Salas buscan cobertura, se asoman, disparan y cambian de sitio.
//    El jugador tiene salud (se recupera si deja de recibir disparos un rato).
//  · PERSECUCIÓN: un coche concreto huye por las calles reales del mapa.
//    En modo "embestir" hay que golpearlo hasta sacarlo de la carretera;
//    en modo "seguir" hay que no perderlo… sin acercarse tanto como para que te vea.
// CampanaSecreta crea este componente y le pregunta cada frame si el paso se ha ganado o perdido.
public class AccionCampana : MonoBehaviour
{
    // ───────────────────────────── Ajustes ─────────────────────────────

    [Header("Tiroteo")]
    [SerializeField] float vidaEnemigo = 100f;
    [SerializeField] float dañoDisparoJugador = 50f;      // dos disparos al cuerpo, uno a la cabeza
    [SerializeField] float dañoEnemigoMinimo = 7f;
    [SerializeField] float dañoEnemigoMaximo = 13f;
    [SerializeField] float esperaRecuperarSalud = 4.5f;
    [SerializeField] float recuperacionPorSegundo = 9f;

    [Header("Persecución")]
    [SerializeField] float velocidadHuida = 17f;          // m/s (unos 60 km/h; el jugador llega a ~97)
    [SerializeField] float velocidadSeguir = 12f;
    [SerializeField] float carril = 2.6f;                 // distancia del centro de la calle al carril derecho

    // ───────────────────────────── Estado público ─────────────────────────────

    public static bool EnCombate { get; private set; }
    static AccionCampana actual;

    public bool Ganado { get; private set; }
    public bool Perdido { get; private set; }
    public string MotivoDerrota { get; private set; }
    public bool Activo { get { return tiroteoActivo || persecucionActiva; } }

    CamaraPrimeraPersona jugador;
    AudioClip sonidoDisparo, sonidoGolpe, sonidoSilbido;

    void Awake() { actual = this; }

    void OnDestroy()
    {
        if (actual == this) EnCombate = false;
    }

    // ═════════════════════════════ TIROTEO ═════════════════════════════

    enum EstadoEnemigo { Corriendo, Cubierto, Disparando, Muerto }

    class Enemigo
    {
        public Transform raiz;
        public Animator modelo;
        public NavMeshAgent agente;
        public CapsuleCollider cuerpo;
        public Transform brazo, mano, arma;
        public EstadoEnemigo estado;
        public float vida;
        public float hasta;             // cuándo cambia de estado
        public float siguienteTiro;
        public int asomadas;            // veces que se ha asomado desde la misma cobertura
        public bool puedeAgacharse;
        public float caidaEn;
        public Quaternion giroCaida;
    }

    readonly List<Enemigo> enemigos = new List<Enemigo>();
    bool tiroteoActivo;
    Vector3 centroTiroteo;
    float vidaJugador = 100f;
    float ultimoDaño = -10f;
    float destelloDaño;
    readonly RaycastHit[] golpes = new RaycastHit[12];

    public float VidaJugador { get { return vidaJugador; } }
    public int EnemigosVivos
    {
        get
        {
            int vivos = 0;
            foreach (Enemigo e in enemigos) if (e.estado != EstadoEnemigo.Muerto) vivos++;
            return vivos;
        }
    }

    public void EmpezarTiroteo(Vector3 centro, int cantidad, CamaraPrimeraPersona control)
    {
        Limpiar();
        jugador = control;
        centroTiroteo = centro;
        vidaJugador = 100f;
        ultimoDaño = -10f;
        Ganado = false;
        Perdido = false;
        tiroteoActivo = true;
        EnCombate = true;
        CrearSonidos();

        // Aparecen al otro lado del centro, mirando hacia el jugador
        Vector3 haciaFuera = centro - jugador.transform.position;
        haciaFuera.y = 0;
        if (haciaFuera.sqrMagnitude < .01f) haciaFuera = Vector3.forward;
        haciaFuera.Normalize();
        for (int i = 0; i < cantidad; i++)
        {
            float angulo = -70f + 140f * (cantidad == 1 ? .5f : (float)i / (cantidad - 1));
            Vector3 direccion = Quaternion.Euler(0, angulo, 0) * haciaFuera;
            Vector3 punto = centro + direccion * Random.Range(9f, 16f);
            CrearEnemigo(punto, i);
        }
    }

    void CrearEnemigo(Vector3 punto, int numero)
    {
        NavMeshHit enRed;
        bool hayRed = NavMesh.SamplePosition(punto, out enRed, 8f, NavMesh.AllAreas);
        if (hayRed) punto = enRed.position;
        else punto.y = AlturaSuelo(punto);

        GameObject raiz = new GameObject("Hombre de Salas " + (numero + 1));
        raiz.transform.position = punto;
        Animator modelo = SeguridadCiudad.CrearMaton(raiz.transform);
        if (modelo == null) { Destroy(raiz); return; }

        Enemigo e = new Enemigo();
        e.raiz = raiz.transform;
        e.modelo = modelo;
        e.vida = vidaEnemigo;
        e.cuerpo = raiz.AddComponent<CapsuleCollider>();
        e.cuerpo.center = Vector3.up * .9f;
        e.cuerpo.height = 1.8f;
        e.cuerpo.radius = .34f;
        if (hayRed)
        {
            e.agente = raiz.AddComponent<NavMeshAgent>();
            e.agente.speed = 4.4f;
            e.agente.angularSpeed = 540f;
            e.agente.stoppingDistance = .3f;
            e.agente.radius = .35f;
        }
        e.puedeAgacharse = TieneParametro(modelo, "IsCrouching");
        if (modelo.isHuman)
        {
            e.brazo = modelo.GetBoneTransform(HumanBodyBones.RightUpperArm);
            e.mano = modelo.GetBoneTransform(HumanBodyBones.RightHand);
        }
        // Una pistola sencilla en la mano (bloque oscuro): basta para leer que van armados
        if (e.mano != null)
        {
            GameObject pistola = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pistola.name = "Pistola";
            Destroy(pistola.GetComponent<Collider>());
            pistola.transform.SetParent(e.mano, false);
            pistola.transform.localScale = new Vector3(.035f, .09f, .17f);
            pistola.GetComponent<Renderer>().material.color = new Color(.08f, .08f, .09f);
            e.arma = pistola.transform;
        }
        // Empiezan corriendo a su primera cobertura, cada uno con un pequeño retraso
        e.estado = EstadoEnemigo.Corriendo;
        e.hasta = Time.time + .4f * numero;
        e.siguienteTiro = Time.time + 2f;
        IrACobertura(e, false);
        enemigos.Add(e);
    }

    // Busca un sitio cerca con algo entre él y el jugador (un coche, un muro, una farola…)
    void IrACobertura(Enemigo e, bool acercarse)
    {
        if (e.agente == null || !e.agente.isOnNavMesh) return;
        Vector3 objetivo = PechoJugador();
        Vector3 mejor = e.raiz.position;
        float mejorNota = float.NegativeInfinity;
        for (int i = 0; i < 14; i++)
        {
            float angulo = i * (360f / 14f) + Random.Range(-10f, 10f);
            float radio = Random.Range(3f, 10f);
            Vector3 prueba = e.raiz.position + Quaternion.Euler(0, angulo, 0) * Vector3.forward * radio;
            NavMeshHit punto;
            if (!NavMesh.SamplePosition(prueba, out punto, 2f, NavMesh.AllAreas)) continue;
            float distancia = Vector3.Distance(punto.position, objetivo);
            if (distancia < 6f || distancia > 32f) continue;
            // Cubierto = agachado no se ve al jugador, y lo que tapa está cerca (a menos de 3 m)
            Vector3 agachado = punto.position + Vector3.up * .9f;
            RaycastHit tapa;
            bool tapado = Physics.Linecast(agachado, objetivo, out tapa, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !EsDelJugador(tapa.collider) && tapa.distance < 3f;
            float nota = tapado ? 10f : 0f;
            if (acercarse) nota -= distancia * .25f;         // al flanquear prefiere estar más cerca
            else nota -= Mathf.Abs(distancia - 15f) * .15f;  // al principio, a media distancia
            nota += Random.Range(0f, 1.5f);
            if (nota > mejorNota) { mejorNota = nota; mejor = punto.position; }
        }
        e.agente.isStopped = false;
        e.agente.SetDestination(mejor);
    }

    void ActualizarTiroteo()
    {
        Vector3 objetivo = PechoJugador();
        foreach (Enemigo e in enemigos)
        {
            if (e.estado == EstadoEnemigo.Muerto)
            {
                // Caída breve hacia atrás
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.time - e.caidaEn) / .45f));
                e.raiz.rotation = e.giroCaida * Quaternion.Euler(-84f * t, 0, 0);
                continue;
            }
            float velocidad = 0f;
            if (e.agente != null && e.agente.enabled) velocidad = e.agente.velocity.magnitude;
            e.modelo.SetFloat("Speed", velocidad, .1f, Time.deltaTime);
            if (e.puedeAgacharse) e.modelo.SetBool("IsCrouching", e.estado == EstadoEnemigo.Cubierto);

            if (e.estado == EstadoEnemigo.Corriendo)
            {
                bool llegado = e.agente == null || !e.agente.isOnNavMesh
                    || (!e.agente.pathPending && e.agente.remainingDistance <= .5f);
                if (llegado && Time.time >= e.hasta)
                {
                    e.estado = EstadoEnemigo.Cubierto;
                    e.hasta = Time.time + Random.Range(.8f, 2f);
                }
            }
            else if (e.estado == EstadoEnemigo.Cubierto)
            {
                MirarHacia(e, objetivo);
                if (Time.time >= e.hasta)
                {
                    e.estado = EstadoEnemigo.Disparando;
                    e.hasta = Time.time + Random.Range(1.4f, 2.4f);
                    e.siguienteTiro = Time.time + Random.Range(.35f, .6f);   // tiempo para reaccionar
                }
            }
            else if (e.estado == EstadoEnemigo.Disparando)
            {
                MirarHacia(e, objetivo);
                if (Time.time >= e.siguienteTiro)
                {
                    e.siguienteTiro = Time.time + Random.Range(.45f, .85f);
                    DisparoEnemigo(e, objetivo);
                }
                if (Time.time >= e.hasta)
                {
                    e.asomadas++;
                    // Después de asomarse dos veces cambia de sitio (y se acerca: flanquea)
                    if (e.asomadas >= 2 && e.agente != null)
                    {
                        e.asomadas = 0;
                        e.estado = EstadoEnemigo.Corriendo;
                        e.hasta = Time.time;
                        IrACobertura(e, true);
                    }
                    else
                    {
                        e.estado = EstadoEnemigo.Cubierto;
                        e.hasta = Time.time + Random.Range(1.2f, 2.6f);
                    }
                }
            }
        }

        // Salud del jugador: se recupera si lleva un rato sin recibir
        if (Time.time - ultimoDaño > esperaRecuperarSalud && vidaJugador < 100f)
            vidaJugador = Mathf.Min(100f, vidaJugador + recuperacionPorSegundo * Time.deltaTime);
        destelloDaño = Mathf.MoveTowards(destelloDaño, 0f, Time.deltaTime * 1.6f);

        if (vidaJugador <= 0f)
        {
            Perdido = true;
            MotivoDerrota = "Te han abatido";
            TerminarTiroteo();
        }
        else if (enemigos.Count > 0 && EnemigosVivos == 0)
        {
            Ganado = true;
            TerminarTiroteo();
        }
    }

    void MirarHacia(Enemigo e, Vector3 punto)
    {
        if (e.agente != null && e.agente.enabled && e.agente.isOnNavMesh) e.agente.isStopped = true;
        Vector3 hacia = punto - e.raiz.position;
        hacia.y = 0;
        if (hacia.sqrMagnitude < .01f) return;
        e.raiz.rotation = Quaternion.Slerp(e.raiz.rotation, Quaternion.LookRotation(hacia), Time.deltaTime * 8f);
    }

    void DisparoEnemigo(Enemigo e, Vector3 objetivo)
    {
        Vector3 ojos = e.raiz.position + Vector3.up * 1.5f;
        if (!VeAlJugador(ojos, objetivo)) return;      // si estás a cubierto, no dispara a lo loco
        Vector3 boca = ojos;
        if (e.arma != null) boca = e.arma.position + e.arma.forward * .12f;
        AudioSource.PlayClipAtPoint(sonidoDisparo, boca, .7f);
        Destello(boca);

        // Probabilidad de acertar: baja con la distancia y si te mueves rápido
        float distancia = Vector3.Distance(ojos, objetivo);
        float acierto = .62f - distancia / 70f;
        CharacterController cc = jugador.GetComponent<CharacterController>();
        if (cc != null && cc.velocity.magnitude > 3f) acierto -= .18f;
        if (ConduccionCiudad.AlVolante) acierto -= .1f;
        if (Random.value < Mathf.Clamp(acierto, .12f, .7f))
        {
            float daño = Random.Range(dañoEnemigoMinimo, dañoEnemigoMaximo);
            if (ConduccionCiudad.AlVolante) daño *= .5f;   // la carrocería protege
            vidaJugador -= daño;
            ultimoDaño = Time.time;
            destelloDaño = 1f;
        }
        else
        {
            // Fallo: silbido y marca de bala cerca de ti
            Vector3 cerca = objetivo + Random.insideUnitSphere * 1.2f;
            AudioSource.PlayClipAtPoint(sonidoSilbido, cerca, .45f);
            RaycastHit marca;
            if (Physics.Raycast(ojos, (cerca - ojos).normalized, out marca, distancia + 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !EsDelJugador(marca.collider))
                MarcaDeBala(marca.point, marca.normal);
        }
    }

    // Llamado por InventarioJugador al disparar. Devuelve true si ha dado a un hombre de Salas.
    public static bool Impacto(Collider collider, Vector3 punto)
    {
        if (actual == null || !actual.tiroteoActivo || collider == null) return false;
        foreach (Enemigo e in actual.enemigos)
        {
            if (e.cuerpo != collider || e.estado == EstadoEnemigo.Muerto) continue;
            float daño = actual.dañoDisparoJugador;
            if (punto.y > e.raiz.position.y + 1.45f) daño = e.vida;      // a la cabeza
            e.vida -= daño;
            if (e.vida <= 0f) Abatir(e);
            else if (e.estado == EstadoEnemigo.Disparando)
            {
                // Al recibir un disparo se esconde
                e.estado = EstadoEnemigo.Cubierto;
                e.hasta = Time.time + Random.Range(1.5f, 2.5f);
            }
            return true;
        }
        return false;
    }

    static void Abatir(Enemigo e)
    {
        e.estado = EstadoEnemigo.Muerto;
        e.cuerpo.enabled = false;
        if (e.agente != null) e.agente.enabled = false;
        e.modelo.enabled = false;
        e.caidaEn = Time.time;
        e.giroCaida = e.raiz.rotation;
    }

    void TerminarTiroteo()
    {
        tiroteoActivo = false;
        EnCombate = false;
    }

    // Los brazos apuntan al jugador después de la animación (vale para cualquier esqueleto humanoide)
    void LateUpdate()
    {
        if (!tiroteoActivo) return;
        Vector3 objetivo = PechoJugador();
        foreach (Enemigo e in enemigos)
        {
            if (e.brazo == null || e.mano == null) continue;
            bool apuntando = e.estado == EstadoEnemigo.Disparando;
            if (apuntando)
            {
                Vector3 ahora = e.mano.position - e.brazo.position;
                Vector3 deseado = objetivo - e.brazo.position;
                e.brazo.rotation = Quaternion.FromToRotation(ahora, deseado) * e.brazo.rotation;
            }
            if (e.arma != null && e.estado != EstadoEnemigo.Muerto)
            {
                Vector3 frente = e.raiz.forward;
                if (apuntando) frente = (objetivo - e.mano.position).normalized;
                e.arma.SetPositionAndRotation(e.mano.position + frente * .08f, Quaternion.LookRotation(frente));
            }
        }
    }

    // ═════════════════════════════ PERSECUCIÓN ═════════════════════════════

    bool persecucionActiva;
    bool embestir;
    bool enMarcha;                    // el coche espera quieto hasta que llegas
    Rigidbody cocheObjetivo;
    readonly List<Vector3> ruta = new List<Vector3>();
    readonly List<float> tramos = new List<float>();   // distancia acumulada hasta cada punto
    float recorrido, rapidez, desvio, desvioObjetivo;
    float bloqueadoDesde = -1f;
    float dañoCoche;
    float lejosDesde = -1f, cercaDesde = -1f, paradoDesde = -1f;
    float siguienteGolpe;
    float siguienteMarca;
    Vector3 destinoFinal;
    readonly Collider[] estorbos = new Collider[16];

    public float DañoCoche { get { return dañoCoche; } }
    public bool ModoEmbestir { get { return embestir; } }
    public bool CocheEnMarcha { get { return enMarcha; } }
    public float DistanciaAlCoche
    {
        get
        {
            if (cocheObjetivo == null || jugador == null) return 0f;
            return Vector3.Distance(cocheObjetivo.position, PosicionJugador());
        }
    }

    // embestir = true: hay que sacarlo de la carretera. false: seguirlo hasta "destino".
    public bool EmpezarPersecucion(bool modoEmbestir, Vector3 destino, CamaraPrimeraPersona control)
    {
        Limpiar();
        jugador = control;
        embestir = modoEmbestir;
        destinoFinal = destino;
        Ganado = false;
        Perdido = false;
        CrearSonidos();

        // Sale de un tramo de calle a 45-90 m del jugador
        Vector3 salida;
        if (!RutaCiudad.PuntoDeCalle(PosicionJugador(), 45f, 90f, out salida)
            && !RutaCiudad.PuntoDeCalle(PosicionJugador(), 20f, 160f, out salida)) return false;
        GameObject modelo = TraficoCiudad.ModeloCoche(2);
        if (modelo == null) return false;

        GameObject coche = Instantiate(modelo);
        coche.name = "Coche de Salas";
        cocheObjetivo = coche.GetComponent<Rigidbody>();
        if (cocheObjetivo == null) cocheObjetivo = coche.AddComponent<Rigidbody>();
        cocheObjetivo.isKinematic = true;
        cocheObjetivo.useGravity = false;
        cocheObjetivo.interpolation = RigidbodyInterpolation.Interpolate;
        if (coche.GetComponent<Collider>() == null)
        {
            BoxCollider caja = coche.AddComponent<BoxCollider>();
            caja.center = new Vector3(0, .75f, 0);
            caja.size = new Vector3(1.9f, 1.5f, 4.2f);
        }

        ruta.Clear();
        tramos.Clear();
        recorrido = 0f;
        rapidez = 0f;
        desvio = desvioObjetivo = 0f;
        dañoCoche = 0f;
        enMarcha = false;
        lejosDesde = cercaDesde = paradoDesde = bloqueadoDesde = -1f;
        if (embestir) AlargarRuta(salida);
        else
        {
            List<Vector3> camino = RutaCiudad.Camino(salida, destino);
            AñadirCamino(camino, salida);
        }
        if (ruta.Count < 2) { Destroy(coche); cocheObjetivo = null; return false; }
        Vector3 inicio = PuntoEnRuta(0f);
        Vector3 frente = PuntoEnRuta(5f) - inicio;
        frente.y = 0;
        if (frente.sqrMagnitude < .01f) frente = Vector3.forward;
        cocheObjetivo.position = inicio;
        cocheObjetivo.rotation = Quaternion.LookRotation(frente);
        coche.transform.SetPositionAndRotation(inicio, cocheObjetivo.rotation);
        persecucionActiva = true;
        return true;
    }

    // Embestir: cuando se acerca al final del camino, elige otro destino lejos de ti
    void AlargarRuta(Vector3 desde)
    {
        Vector3 destino;
        for (int intento = 0; intento < 6; intento++)
        {
            if (!RutaCiudad.PuntoDeCalle(desde, 140f, 320f, out destino)) return;
            // que no vuelva hacia el jugador
            Vector3 haciaDestino = destino - desde;
            Vector3 haciaJugador = PosicionJugador() - desde;
            if (intento < 5 && Vector3.Dot(haciaDestino.normalized, haciaJugador.normalized) > .3f) continue;
            List<Vector3> camino = RutaCiudad.Camino(desde, destino);
            if (camino.Count >= 2) { AñadirCamino(camino, desde); return; }
        }
    }

    // Pasa los centros de calle a puntos del carril derecho y los añade a la ruta
    void AñadirCamino(List<Vector3> centros, Vector3 primero)
    {
        for (int i = 0; i < centros.Count; i++)
        {
            Vector3 antes = i > 0 ? centros[i - 1] : centros[i];
            Vector3 despues = i < centros.Count - 1 ? centros[i + 1] : centros[i];
            Vector3 direccion = despues - antes;
            direccion.y = 0;
            if (direccion.sqrMagnitude < .01f) continue;
            direccion.Normalize();
            Vector3 derecha = new Vector3(direccion.z, 0, -direccion.x);
            Vector3 punto = centros[i] + derecha * carril;
            punto.y = .08f;
            // no repetir el punto donde ya estaba el coche
            if (ruta.Count > 0 && (ruta[ruta.Count - 1] - punto).sqrMagnitude < 4f) continue;
            if (ruta.Count == 0) tramos.Add(0f);
            else tramos.Add(tramos[tramos.Count - 1] + Vector3.Distance(ruta[ruta.Count - 1], punto));
            ruta.Add(punto);
        }
    }

    Vector3 PuntoEnRuta(float distancia)
    {
        if (ruta.Count == 0) return Vector3.zero;
        if (distancia <= 0f) return ruta[0];
        for (int i = 1; i < ruta.Count; i++)
        {
            if (distancia <= tramos[i])
            {
                float fraccion = Mathf.InverseLerp(tramos[i - 1], tramos[i], distancia);
                return Vector3.Lerp(ruta[i - 1], ruta[i], fraccion);
            }
        }
        return ruta[ruta.Count - 1];
    }

    float LongitudRuta { get { return tramos.Count == 0 ? 0f : tramos[tramos.Count - 1]; } }

    void FixedUpdate()
    {
        if (!persecucionActiva || cocheObjetivo == null || PausaJuego.Activa) return;
        float paso = Time.fixedDeltaTime;
        float distanciaJugador = DistanciaAlCoche;

        // Espera quieto hasta que llegas en coche
        if (!enMarcha)
        {
            if (ConduccionCiudad.AlVolante && distanciaJugador < (embestir ? 40f : 70f)) enMarcha = true;
            return;
        }

        // Sacado de la carretera: frena hasta pararse
        if (embestir && dañoCoche >= 100f)
        {
            rapidez = Mathf.MoveTowards(rapidez, 0f, 14f * paso);
            MoverCoche(paso);
            if (rapidez <= .01f && paradoDesde < 0f) paradoDesde = Time.time;
            if (paradoDesde > 0f && Time.time - paradoDesde > 1.2f)
            {
                Ganado = true;
                persecucionActiva = false;
            }
            return;
        }

        // Velocidad que quiere llevar: menos en las curvas, se escapa si te tiene encima
        float maxima = embestir ? velocidadHuida : velocidadSeguir;
        Vector3 aqui = PuntoEnRuta(recorrido);
        Vector3 dentroDeUnPoco = PuntoEnRuta(recorrido + 14f);
        Vector3 masAdelante = PuntoEnRuta(recorrido + 26f);
        float curva = Vector3.Angle(dentroDeUnPoco - aqui, masAdelante - dentroDeUnPoco);
        float objetivo = maxima * Mathf.Lerp(1f, .45f, Mathf.Clamp01(curva / 90f));
        if (embestir)
        {
            if (distanciaJugador < 18f) objetivo *= 1.15f;
            else if (distanciaJugador > 70f) objetivo *= .7f;   // no se escapa del todo: así es justo
        }
        else if (distanciaJugador > 75f) objetivo *= .8f;

        // ¿Hay algo delante (otro coche del tráfico)? Adelanta por el otro carril
        if (HayEstorbo())
        {
            if (bloqueadoDesde < 0f) bloqueadoDesde = Time.time;
            desvioObjetivo = -carril * 2f;
            if (Time.time - bloqueadoDesde > 2.5f) objetivo = Mathf.Min(objetivo, 3f);
        }
        else
        {
            bloqueadoDesde = -1f;
            desvioObjetivo = 0f;
        }
        desvio = Mathf.MoveTowards(desvio, desvioObjetivo, 3.5f * paso);
        rapidez = Mathf.MoveTowards(rapidez, objetivo, (objetivo > rapidez ? 6f : 12f) * paso);
        MoverCoche(paso);

        if (embestir)
        {
            if (LongitudRuta - recorrido < 40f) AlargarRuta(ruta[ruta.Count - 1]);
            ComprobarEmbestida();
            if (distanciaJugador > 130f) { if (lejosDesde < 0f) lejosDesde = Time.time; }
            else lejosDesde = -1f;
            if (lejosDesde > 0f && Time.time - lejosDesde > 8f) Perder("Se ha escapado");
        }
        else
        {
            if (recorrido >= LongitudRuta - 1f)
            {
                rapidez = 0f;
                if (distanciaJugador < 90f) { Ganado = true; persecucionActiva = false; }
                else Perder("Lo has perdido");
                return;
            }
            if (distanciaJugador > 95f) { if (lejosDesde < 0f) lejosDesde = Time.time; }
            else lejosDesde = -1f;
            if (distanciaJugador < 11f) { if (cercaDesde < 0f) cercaDesde = Time.time; }
            else cercaDesde = -1f;
            if (lejosDesde > 0f && Time.time - lejosDesde > 7f) Perder("Lo has perdido");
            else if (cercaDesde > 0f && Time.time - cercaDesde > 4f) Perder("Te ha visto");
        }
    }

    void MoverCoche(float paso)
    {
        recorrido = Mathf.Min(recorrido + rapidez * paso, LongitudRuta);
        Vector3 punto = PuntoEnRuta(recorrido);
        Vector3 adelante = PuntoEnRuta(recorrido + 5f) - punto;
        adelante.y = 0;
        if (adelante.sqrMagnitude < .01f) adelante = cocheObjetivo.transform.forward;
        adelante.Normalize();
        Vector3 derecha = new Vector3(adelante.z, 0, -adelante.x);
        punto += derecha * desvio;
        punto.y = AlturaCalle(punto);
        Quaternion giro = Quaternion.Slerp(cocheObjetivo.rotation, Quaternion.LookRotation(adelante), 6f * paso);
        cocheObjetivo.MovePosition(punto);
        cocheObjetivo.MoveRotation(giro);
    }

    bool HayEstorbo()
    {
        Vector3 desde = cocheObjetivo.position + Vector3.up * .8f + cocheObjetivo.transform.forward * 3f;
        Vector3 hasta = desde + cocheObjetivo.transform.forward * 6f;
        int n = Physics.OverlapCapsuleNonAlloc(desde, hasta, 1.1f, estorbos, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Rigidbody delJugador = ConduccionCiudad.CuerpoCoche;
        for (int i = 0; i < n; i++)
        {
            Rigidbody cuerpo = estorbos[i].attachedRigidbody;
            if (cuerpo == null || cuerpo == cocheObjetivo || cuerpo == delJugador) continue;
            return true;   // solo cuentan otros coches; las paredes ya las evita la ruta
        }
        return false;
    }

    // ¿Le has dado con tu coche? (ConduccionCiudad apunta cada golpe)
    void ComprobarEmbestida()
    {
        if (ConduccionCiudad.UltimoGolpeado != cocheObjetivo) return;
        if (Time.time - ConduccionCiudad.MomentoUltimoGolpe > .15f || Time.time < siguienteGolpe) return;
        siguienteGolpe = Time.time + .6f;
        float fuerza = ConduccionCiudad.FuerzaUltimoGolpe;
        if (fuerza < 4f) return;                              // un roce no cuenta
        dañoCoche = Mathf.Min(100f, dañoCoche + Mathf.Clamp(fuerza * 2.6f, 10f, 45f));
        rapidez *= .55f;
        desvio = Mathf.Clamp(desvio + Random.Range(-1.2f, 1.2f), -carril * 2f, carril * .6f);   // da un bandazo
        AudioSource.PlayClipAtPoint(sonidoGolpe, cocheObjetivo.position, .9f);
    }

    void Perder(string motivo)
    {
        Perdido = true;
        MotivoDerrota = motivo;
        persecucionActiva = false;
    }

    // Posición del coche para marcarlo en el minimapa
    public bool PosicionObjetivo(out Vector3 punto)
    {
        punto = Vector3.zero;
        if (cocheObjetivo == null) return false;
        punto = cocheObjetivo.position;
        return true;
    }

    // ═════════════════════════════ SIGILO (mansión de noche) ═════════════════════════════
    // Guardias de seguridad con linterna que hacen la ronda por los pasillos de cada planta.
    // Si te ven el tiempo suficiente, te descubren. Agachado y lejos tardan más en verte;
    // corriendo cerca de ellos te oyen aunque estés a su espalda.

    class Guardia
    {
        public Transform raiz;
        public Animator modelo;
        public Vector3[] ronda;        // puntos en el mundo
        public int siguiente;
        public float esperaHasta;
        public float giroEspera;       // hacia dónde mira mientras espera
    }

    readonly List<Guardia> guardias = new List<Guardia>();
    bool sigiloActivo;
    float sospecha;                     // 0 = nadie te ve, 1 = descubierto
    public bool Descubierto { get; private set; }
    public float Sospecha { get { return sospecha; } }
    public bool SigiloActivo { get { return sigiloActivo; } }

    // Rondas en coordenadas del interior de la mansión: (x, planta, z). Planta: 0 baja, 1 primera, -1 sótano.
    static readonly Vector3[][] RondasMansion =
    {
        new[] { new Vector3(-2.6f, 0, 2.5f), new Vector3(2.6f, 0, 2.5f), new Vector3(2.6f, 0, 8f), new Vector3(-2.6f, 0, 8f) },  // vestíbulo
        new[] { new Vector3(-8.5f, 1, 11f), new Vector3(10.5f, 1, 11f) },                                                       // galería de arriba
        new[] { new Vector3(-9.5f, -1, 19.3f), new Vector3(10f, -1, 19.3f) },                                                   // pasillo del sótano
    };
    const float AltoPlantaMansion = 3.6f;

    public void EmpezarSigilo(Transform interiorMansion, CamaraPrimeraPersona control, bool rondaExtra)
    {
        if (sigiloActivo || interiorMansion == null) return;
        jugador = control;
        Descubierto = false;
        sospecha = 0f;
        sigiloActivo = true;
        for (int i = 0; i < RondasMansion.Length; i++) CrearGuardia(interiorMansion, RondasMansion[i], 0);
        // La noche del archivo hay más vigilancia: un segundo guardia en el sótano, a contrapaso
        if (rondaExtra) CrearGuardia(interiorMansion, RondasMansion[2], 1);
    }

    void CrearGuardia(Transform interior, Vector3[] rondaLocal, int empezarEn)
    {
        GameObject raiz = new GameObject("Guardia de la mansión");
        Animator modelo = SeguridadCiudad.CrearMaton(raiz.transform);
        if (modelo == null) { Destroy(raiz); return; }
        Guardia g = new Guardia();
        g.raiz = raiz.transform;
        g.modelo = modelo;
        g.ronda = new Vector3[rondaLocal.Length];
        for (int i = 0; i < rondaLocal.Length; i++)
        {
            Vector3 local = rondaLocal[i];
            g.ronda[i] = interior.position + new Vector3(local.x, local.y * AltoPlantaMansion, local.z);
        }
        g.siguiente = (empezarEn + 1) % g.ronda.Length;
        raiz.transform.position = g.ronda[empezarEn % g.ronda.Length];
        // Linterna: además de bonita, enseña hacia dónde mira
        GameObject linterna = new GameObject("Linterna");
        linterna.transform.SetParent(raiz.transform, false);
        linterna.transform.localPosition = new Vector3(.25f, 1.35f, .3f);
        linterna.transform.localRotation = Quaternion.Euler(12f, 0, 0);
        Light luz = linterna.AddComponent<Light>();
        luz.type = LightType.Spot;
        luz.spotAngle = 55f;
        luz.range = 12f;
        luz.intensity = 4f;
        luz.color = new Color(1f, .93f, .8f);
        guardias.Add(g);
    }

    void ActualizarSigilo()
    {
        Vector3 cabeza = jugador.transform.position + Vector3.up * 1.5f;
        if (jugador.Agachado) cabeza = jugador.transform.position + Vector3.up * .9f;
        CharacterController cc = jugador.GetComponent<CharacterController>();
        float rapidezJugador = 0f;
        if (cc != null) rapidezJugador = cc.velocity.magnitude;
        float mejorVista = 0f;

        foreach (Guardia g in guardias)
        {
            MoverGuardia(g);
            Vector3 ojos = g.raiz.position + Vector3.up * 1.6f;
            Vector3 hacia = cabeza - ojos;
            float distancia = hacia.magnitude;
            if (Mathf.Abs(cabeza.y - ojos.y) > 2.6f) continue;      // otra planta

            // Vista: cono de 100° delante y sin paredes en medio
            float alcance = 11f;
            if (jugador.Agachado) alcance = 6.5f;
            bool enCono = Vector3.Angle(g.raiz.forward, new Vector3(hacia.x, 0, hacia.z)) < 50f;
            if (distancia < alcance && enCono && VeAlJugador(ojos, cabeza))
            {
                float rapidezVista = Mathf.Lerp(1.1f, .35f, distancia / alcance);   // cerca te ven enseguida
                if (rapidezVista > mejorVista) mejorVista = rapidezVista;
            }
            // Oído: si corres a menos de 4 m, se dan la vuelta
            if (distancia < 4f && rapidezJugador > 4.2f && !jugador.Agachado)
            {
                Vector3 giro = new Vector3(hacia.x, 0, hacia.z);
                if (giro.sqrMagnitude > .01f) g.raiz.rotation = Quaternion.RotateTowards(g.raiz.rotation, Quaternion.LookRotation(giro), 360f * Time.deltaTime);
                g.esperaHasta = Time.time + 1.5f;
            }
        }

        if (mejorVista > 0f) sospecha += mejorVista * Time.deltaTime;
        else sospecha -= .25f * Time.deltaTime;
        sospecha = Mathf.Clamp01(sospecha);
        if (sospecha >= 1f)
        {
            Descubierto = true;
            TerminarSigilo();
        }
    }

    void MoverGuardia(Guardia g)
    {
        float velocidad = 0f;
        if (Time.time < g.esperaHasta)
        {
            // Mira a un lado y a otro mientras espera
            g.raiz.rotation = Quaternion.RotateTowards(g.raiz.rotation, Quaternion.Euler(0, g.giroEspera, 0), 70f * Time.deltaTime);
        }
        else
        {
            Vector3 destino = g.ronda[g.siguiente];
            Vector3 hacia = destino - g.raiz.position;
            hacia.y = 0;
            if (hacia.magnitude < .2f)
            {
                g.siguiente = (g.siguiente + 1) % g.ronda.Length;
                g.esperaHasta = Time.time + Random.Range(1.5f, 3f);
                g.giroEspera = g.raiz.eulerAngles.y + Random.Range(-90f, 90f);
            }
            else
            {
                velocidad = 1.5f;
                g.raiz.rotation = Quaternion.RotateTowards(g.raiz.rotation, Quaternion.LookRotation(hacia), 220f * Time.deltaTime);
                g.raiz.position = Vector3.MoveTowards(g.raiz.position, new Vector3(destino.x, destino.y, destino.z), velocidad * Time.deltaTime);
            }
        }
        g.modelo.SetFloat("Speed", velocidad, .15f, Time.deltaTime);
    }

    public void TerminarSigilo()
    {
        foreach (Guardia g in guardias) if (g.raiz != null) Destroy(g.raiz.gameObject);
        guardias.Clear();
        sigiloActivo = false;
    }

    // ═════════════════════════════ Común ═════════════════════════════

    void Update()
    {
        if (tiroteoActivo && !PausaJuego.Activa) ActualizarTiroteo();
        if (sigiloActivo && !PausaJuego.Activa && !CampanaSecreta.EnEscena) ActualizarSigilo();
    }

    // Quita todo lo que haya creado (al terminar el paso, al fallar o al cambiar de misión)
    public void Limpiar()
    {
        TerminarSigilo();
        foreach (Enemigo e in enemigos) if (e.raiz != null) Destroy(e.raiz.gameObject);
        enemigos.Clear();
        tiroteoActivo = false;
        EnCombate = false;
        if (cocheObjetivo != null)
        {
            // si lo has sacado de la carretera se queda ahí un rato; si no, desaparece
            if (Ganado && embestir) Destroy(cocheObjetivo.gameObject, 60f);
            else Destroy(cocheObjetivo.gameObject);
        }
        cocheObjetivo = null;
        persecucionActiva = false;
        ruta.Clear();
        tramos.Clear();
    }

    Vector3 PosicionJugador()
    {
        if (ConduccionCiudad.AlVolante) return ConduccionCiudad.PosicionCoche;
        return jugador.transform.position;
    }

    Vector3 PechoJugador()
    {
        if (ConduccionCiudad.AlVolante) return ConduccionCiudad.PosicionCoche + Vector3.up * 1.1f;
        return jugador.transform.position + Vector3.up * 1.25f;
    }

    bool EsDelJugador(Collider c)
    {
        if (c == null) return false;
        if (c.transform.IsChildOf(jugador.transform)) return true;
        return ConduccionCiudad.AlVolante && c.attachedRigidbody == ConduccionCiudad.CuerpoCoche;
    }

    bool VeAlJugador(Vector3 desde, Vector3 hasta)
    {
        int n = Physics.RaycastNonAlloc(desde, (hasta - desde).normalized, golpes, Vector3.Distance(desde, hasta),
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider c = golpes[i].collider;
            if (EsDelJugador(c)) continue;
            bool esEnemigo = false;
            foreach (Enemigo e in enemigos) if (e.cuerpo == c) esEnemigo = true;
            if (esEnemigo) continue;
            return false;
        }
        return true;
    }

    float AlturaSuelo(Vector3 punto)
    {
        RaycastHit suelo;
        if (Physics.Raycast(punto + Vector3.up * 3f, Vector3.down, out suelo, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return suelo.point.y;
        return punto.y;
    }

    float AlturaCalle(Vector3 punto)
    {
        int n = Physics.RaycastNonAlloc(punto + Vector3.up * 2f, Vector3.down, golpes, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float altura = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            if (golpes[i].collider.attachedRigidbody != null || golpes[i].normal.y < .55f) continue;
            if (golpes[i].point.y > altura) altura = golpes[i].point.y;
        }
        if (float.IsNegativeInfinity(altura)) return .08f;
        return altura + .035f;
    }

    static bool TieneParametro(Animator animador, string nombre)
    {
        foreach (AnimatorControllerParameter p in animador.parameters) if (p.name == nombre) return true;
        return false;
    }

    void Destello(Vector3 punto)
    {
        GameObject luz = new GameObject("Fogonazo");
        luz.transform.position = punto;
        Light l = luz.AddComponent<Light>();
        l.color = new Color(1f, .6f, .25f);
        l.intensity = 3f;
        l.range = 4f;
        Destroy(luz, .05f);
    }

    void MarcaDeBala(Vector3 punto, Vector3 normal)
    {
        if (Time.time < siguienteMarca) return;
        siguienteMarca = Time.time + .1f;
        GameObject marca = GameObject.CreatePrimitive(PrimitiveType.Quad);
        marca.name = "Impacto";
        Destroy(marca.GetComponent<Collider>());
        marca.transform.SetPositionAndRotation(punto + normal * .01f, Quaternion.LookRotation(-normal));
        marca.transform.localScale = Vector3.one * .04f;
        marca.GetComponent<Renderer>().material.color = new Color(.12f, .11f, .1f);
        Destroy(marca, 5f);
    }

    // Sonidos generados por código (no hace falta ningún archivo)
    void CrearSonidos()
    {
        if (sonidoDisparo != null) return;
        sonidoDisparo = Ruido("Disparo enemigo", .22f, 34f, 520f, .5f, 11);
        sonidoGolpe = Ruido("Golpe de coche", .45f, 9f, 90f, .9f, 23);
        sonidoSilbido = Ruido("Bala que pasa", .12f, 30f, 2600f, .25f, 37);
    }

    static AudioClip Ruido(string nombre, float duracion, float caida, float tono, float mezcla, int semilla)
    {
        const int frecuencia = 22050;
        int total = (int)(duracion * frecuencia);
        float[] muestras = new float[total];
        System.Random azar = new System.Random(semilla);
        for (int i = 0; i < total; i++)
        {
            float t = (float)i / frecuencia;
            float ruido = (float)(azar.NextDouble() * 2 - 1);
            muestras[i] = (mezcla * ruido + (1f - mezcla) * Mathf.Sin(t * tono)) * Mathf.Exp(-t * caida);
        }
        AudioClip clip = AudioClip.Create(nombre, total, 1, frecuencia, false);
        clip.SetData(muestras, 0);
        return clip;
    }

    // ═════════════════════════════ Interfaz ═════════════════════════════

    // Arriba, bajo el objetivo: un ojo que se abre según lo cerca que estén de verte
    void DibujarSigilo()
    {
        if (sospecha < .02f) return;
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float ancho = EstiloWD.AnchoVirtual;
        Color color = EstiloWD.Ambar;
        string texto = "Algo ha oído";
        if (sospecha > .5f) texto = "Te están viendo";
        if (sospecha > .8f) { color = EstiloWD.Ladrillo; texto = "¡Escóndete!"; }
        float x = ancho * .5f - 120;
        EstiloWD.Texto(new Rect(x, 118, 240, 26), texto, EstiloWD.Estilo(EstiloWD.Letra.Condensada, 22, color, TextAnchor.UpperCenter));
        EstiloWD.Rail(new Rect(x, 148, 240, 4), sospecha, color);
        GUI.matrix = anterior;
    }

    void OnGUI()
    {
        if (sigiloActivo && !PausaJuego.Activa && !CampanaSecreta.EnEscena) DibujarSigilo();
        if (!Activo || PausaJuego.Activa || CampanaSecreta.EnEscena) return;
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float ancho = EstiloWD.AnchoVirtual;
        float alto = EstiloWD.AltoVirtual;

        // Al recibir un disparo, la pantalla se tiñe de rojo un instante (y más si te queda poca salud)
        if (tiroteoActivo)
        {
            float rojo = destelloDaño * .28f + Mathf.Clamp01((40f - vidaJugador) / 40f) * .18f;
            if (rojo > .01f) EstiloWD.Plano(new Rect(0, 0, ancho, alto), new Color(.55f, .06f, .04f, rojo));
        }

        // Justo debajo del minimapa (RutaCiudad lo dibuja en píxeles: lado = 27 % del alto, a 24 px del borde)
        float ladoMapa = Mathf.Clamp(Screen.height * .27f, 130, 250);
        float x = (Screen.width - 24f - ladoMapa) / EstiloWD.Escala;
        float y = (24f + ladoMapa + 18f) / EstiloWD.Escala;
        float anchoPanel = ladoMapa / EstiloWD.Escala;
        if (tiroteoActivo)
        {
            Color colorSalud = EstiloWD.Papel;
            if (vidaJugador < 35f) colorSalud = EstiloWD.Ladrillo;
            EstiloWD.Rotulo(new Rect(x, y, anchoPanel, 22), "Salud", EstiloWD.PapelApagado);
            EstiloWD.Rail(new Rect(x, y + 26, anchoPanel, 4), vidaJugador / 100f, colorSalud);
            int vivos = EnemigosVivos;
            string quedan = vivos == 1 ? "Queda 1 hombre de Salas" : "Quedan " + vivos + " hombres de Salas";
            EstiloWD.Texto(new Rect(x, y + 42, anchoPanel + 60, 26), quedan, EstiloWD.Estilo(EstiloWD.Letra.Media, 19, EstiloWD.Papel));
        }
        else if (persecucionActiva)
        {
            int metros = Mathf.RoundToInt(DistanciaAlCoche);
            if (embestir)
            {
                EstiloWD.Rotulo(new Rect(x, y, anchoPanel, 22), "Coche de Salas", EstiloWD.Investigacion);
                EstiloWD.Rail(new Rect(x, y + 26, anchoPanel, 4), 1f - dañoCoche / 100f, EstiloWD.Ladrillo);
                EstiloWD.Texto(new Rect(x, y + 42, anchoPanel + 60, 26), metros + " m", EstiloWD.Estilo(EstiloWD.Letra.Media, 19, EstiloWD.Papel));
            }
            else
            {
                // Seguir: la distancia buena es la del medio
                string estado = "Buena distancia";
                Color color = EstiloWD.Salvia;
                if (metros < 16) { estado = "Demasiado cerca"; color = EstiloWD.Ladrillo; }
                else if (metros > 75) { estado = "Lo estás perdiendo"; color = EstiloWD.Ambar; }
                EstiloWD.Rotulo(new Rect(x, y, anchoPanel, 22), "Siguiendo a Salas", EstiloWD.Investigacion);
                EstiloWD.Rail(new Rect(x, y + 26, anchoPanel, 4), 1f - Mathf.Clamp01(metros / 100f), color);
                EstiloWD.Texto(new Rect(x, y + 42, anchoPanel + 60, 26), metros + " m · " + estado, EstiloWD.Estilo(EstiloWD.Letra.Media, 19, color));
            }
            if (!enMarcha)
            {
                string pista = "Sube a un coche y acércate";
                if (ConduccionCiudad.AlVolante) pista = "Acércate al coche marcado";
                EstiloWD.Texto(new Rect(x, y + 70, anchoPanel + 60, 26), pista, EstiloWD.Estilo(EstiloWD.Letra.Regular, 17, EstiloWD.PapelApagado));
            }
        }
        GUI.matrix = anterior;
    }
}
