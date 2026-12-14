using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ConduccionCiudad : MonoBehaviour
{
    [SerializeField] CamaraPrimeraPersona jugador;
    [SerializeField] GameObject[] modelos;
    [SerializeField, Min(1)] float velocidadMaxima = 27f;
    [SerializeField, Min(1)] float aceleracion = 5.2f;
    [SerializeField, Min(1)] float frenado = 10f;
    static readonly Vector3[] Plazas =
    {
        new(253.8f,.08f,14.25f), new(261f,.08f,14.25f),
        new(332.6626f,.08f,44.99067f), new(330.8f,.08f,88f)
    };

    sealed class Coche
    {
        public int plaza;
        public System.Action desalojar;
        public float motor, transmision, frenos;
        public Rigidbody cuerpo;
        public BoxCollider caja;
        public Renderer[] carroceria;
        public AudioSource claxon;
        public CocheDeportivo deportivo;     // null en los coches normales
        public Transform[] ruedas;           // solo en los modelos con ruedas sueltas (WHEEL_FL...)
        public Quaternion[] giroInicialRuedas;
        public float radioRueda;
    }

    readonly List<Coche> aparcados = new();
    readonly RaycastHit[] impactos = new RaycastHit[24];
    CharacterController personaje;
    Camera vista;
    AudioClip sonidoClaxon;
    Transform padreCamara;
    Vector3 posicionCamara, puntoAntesDeSubir;
    Quaternion rotacionCamara;
    float fovAnterior;
    bool[] renderPlayer;
    Renderer[] renderizadoresJugador;
    GameObject cabina;
    Transform pedalGas, pedalFreno, volante, aguja;
    Material goma, aluminio, cuero, tapiceria, revestimiento;
    Coche cerca, conduciendo;
    float velocidad, giro, gasVisual, frenoVisual;
    [SerializeField] AudioClip[] canciones, locuciones;
    AudioSource radio;
    bool emitiendo, locutor;
    int cancion, locucion;
    EfectosDerrape neumaticos;
    int vistaCabina, intermitente;
    float rumboMovimiento, inicioSenal;
    Transform luces;
    Material ambar;
    bool destello;
    public static Camera CamaraConductor => AlVolante ? Activa.vista : null;
    public static ConduccionCiudad Activa { get; private set; }
    public static bool AlVolante => Activa != null && Activa.conduciendo != null;
    // Para las persecuciones de la campaña: dónde está el coche del jugador, a qué velocidad va
    // y contra qué ha chocado la última vez (y con cuánta fuerza)
    public static Vector3 PosicionCoche => AlVolante ? Activa.conduciendo.cuerpo.position : Vector3.zero;
    public static float RapidezCoche => AlVolante ? Mathf.Abs(Activa.velocidad) : 0f;
    public static Rigidbody CuerpoCoche => AlVolante ? Activa.conduciendo.cuerpo : null;
    public static Rigidbody UltimoGolpeado { get; private set; }
    public static float FuerzaUltimoGolpe { get; private set; }
    public static float MomentoUltimoGolpe { get; private set; } = -10f;
    Collider colliderChoque;
    public static int PlazasMejorables => Plazas.Length;
    public static int NivelMejora(int plaza,string mejora) =>
        plaza<0 ? 0 : Mathf.Clamp(Progreso.Instancia.Contador($"garaje-{plaza}-{mejora}"),0,2);

    public static string NombrePlaza(int plaza) => new[] { "Parking sur 1","Parking sur 2","Taller","Fábrica" }[plaza];
    float MaximaActual => velocidadMaxima*conduciendo.motor*MultiplicadorVelocidad();
    AudioSource motorSonido;
    AudioClip sonidoMotor;
    float vueltaRuedas;

    float MultiplicadorVelocidad()
    {
        if (conduciendo.deportivo == null) return 1f;
        return conduciendo.deportivo.multiplicadorVelocidad;
    }
    public static bool EsCocheActual(Collider collider) => AlVolante && collider.attachedRigidbody==Activa.conduciendo.cuerpo;
    public static Vector3 PosicionSegura(Vector3 posicion) => AlVolante ? Activa.puntoAntesDeSubir : posicion;
    // Al dormir en casa, el coche del chófer (el antiguo, plaza 0) amanece aparcado delante del chalet
    public static void AparcarEnCasa(Vector3 puerta, Vector3 fuera)
    {
        if (Activa != null) Activa.LlevarCocheACasa(puerta, fuera);
    }

    void LlevarCocheACasa(Vector3 puerta, Vector3 fuera)
    {
        Coche propio = aparcados.Find(c => c.plaza == 0);
        if (propio == null || propio.cuerpo == null || conduciendo == propio) return;
        fuera.y = 0;
        if (fuera.sqrMagnitude < .01f) return;
        fuera.Normalize();
        Vector3 lado = Vector3.Cross(Vector3.up, fuera);
        Quaternion giro = Quaternion.LookRotation(lado);   // en paralelo a la fachada
        Transform raiz = propio.cuerpo.transform;
        Vector3 medio = new Vector3(1f, .8f, 2.3f);
        if (propio.caja != null) medio = Vector3.Scale(propio.caja.size, raiz.lossyScale) * .5f;
        var calles = GameObject.Find("Carreteras");
        // Busca un hueco libre delante de casa, fuera de los carriles (para que el tráfico no se lo lleve)
        foreach (float d in new[] { 6f, 8f, 4.5f, 10f, 12f })
            foreach (float l in new[] { 4f, -4f, 0f, 7f, -7f, 10f, -10f })
            {
                Vector3 p = puerta + fuera * d + lado * l;
                if (!Suelo(p, out float altura)) continue;
                p.y = altura + .035f;
                if (calles && EnCarril(p, calles.transform)) continue;
                if (HuecoOcupado(p, giro, medio, propio)) continue;
                raiz.SetPositionAndRotation(p, giro);
                propio.cuerpo.position = p;
                propio.cuerpo.rotation = giro;
                if (!propio.cuerpo.isKinematic)
                {
                    propio.cuerpo.linearVelocity = Vector3.zero;
                    propio.cuerpo.angularVelocity = Vector3.zero;
                }
                Physics.SyncTransforms();
                return;
            }
    }

    static bool HuecoOcupado(Vector3 p, Quaternion giro, Vector3 medio, Coche propio)
    {
        Vector3 centro = p + Vector3.up * (medio.y + .25f);
        Vector3 caja = new Vector3(medio.x + .3f, medio.y * .8f, medio.z + .3f);
        foreach (Collider c in Physics.OverlapBox(centro, caja, giro, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (c.attachedRigidbody != propio.cuerpo) return true;
        return false;
    }

    public static bool SalirPorJornada(Vector3 salida)
    {
        if(!AlVolante) return false;
        Activa.Bajar(salida);
        return true;
    }

    public GameObject RecrearCabina(Transform cocheEscena)
    {
        if (cabina==null) return null;
        var copia=Instantiate(cabina,cocheEscena,false);
        copia.SetActive(true);
        return copia;
    }

    void Start()
    {
        Activa = this;
        personaje = jugador.GetComponent<CharacterController>();
        vista = jugador.cameraHolder.GetComponentInChildren<Camera>();
        if (modelos == null || modelos.Length == 0) return;
        sonidoClaxon = CrearClaxon();
        for (int i = 0; i < Plazas.Length; i++)
        {
            var modelo = modelos[i % modelos.Length];
            if (modelo == null) continue;
            Vector3 plaza = Plazas[i];
            if (Suelo(plaza,out float altura)) plaza.y=altura+.035f;
            var raiz = Instantiate(modelo,plaza,Quaternion.Euler(0,i<2 ? 180 : 90,0),transform);
            raiz.name = "Aparcado · " + modelo.name;
            // Id fijo para el guardado de vehículos: la plaza no cambia entre partidas
            raiz.AddComponent<IdentidadVehiculo>().id = "plaza-" + i;
            Registrar(raiz,i);
        }
        var grupo = GameObject.Find("Vehiculos_Aparcados");
        var calles = GameObject.Find("Carreteras");
        if (grupo)
            foreach (Transform coche in grupo.transform)
            {
                if (!coche.name.StartsWith("Vehicle_")) continue;
                if (calles && EnCarril(coche.position, calles.transform)) coche.gameObject.SetActive(false);
                else Registrar(coche.gameObject);
            }
        // Coches de lujo escondidos por el mapa (Vehicles/LuxuryCars): se conducen con este mismo sistema
        foreach (var lujo in FindObjectsByType<CocheDeportivo>(FindObjectsSortMode.None))
            Registrar(lujo.gameObject);
        CrearCabina();
    }

    // Los módulos de calzada tienen 20 m de largo. Los bordillos quedan fuera del carril.
    static bool EnCarril(Vector3 punto, Transform calles)
    {
        foreach (Transform tramo in calles)
        {
            if (!tramo.gameObject.activeInHierarchy) continue;
            var d = Quaternion.Inverse(tramo.rotation) * (punto - tramo.position);
            bool cruce = tramo.name.Contains("Intersection") || tramo.name.Contains("Corner");
            if (cruce && Mathf.Abs(d.x)<4.5f && Mathf.Abs(d.z)<4.5f) return true;
            if (!tramo.name.StartsWith("Road Lane")) continue;
            // La dirección se deduce de los módulos vecinos para respetar los giros del mapa.
            if (Mathf.Abs(d.x)>11 || Mathf.Abs(d.z)>11) continue;
            foreach (Transform vecino in calles)
            {
                if (vecino==tramo || !vecino.name.StartsWith("Road") ||
                    !(vecino.name.Contains("Lane") || vecino.name.Contains("Intersection") || vecino.name.Contains("Corner"))) continue;
                Vector3 eje = vecino.position-tramo.position;
                float largo=eje.magnitude;
                if (largo<19 || largo>21) continue;
                Vector3 delta=punto-tramo.position;
                float avance=Vector3.Dot(delta,eje/largo);
                if (avance>=0 && avance<=10.1f && (delta-eje*(avance/largo)).sqrMagnitude<20.25f) return true;
            }
        }
        return false;
    }

    public void Registrar(GameObject raiz, int plaza=-1, System.Action desalojar=null)
    {
        if (!raiz.TryGetComponent<Rigidbody>(out var cuerpo)) cuerpo=raiz.AddComponent<Rigidbody>();
        cuerpo.isKinematic=true;
        cuerpo.useGravity=false;
        cuerpo.interpolation=RigidbodyInterpolation.Interpolate;
        if (!raiz.TryGetComponent<BoxCollider>(out var caja))
        {
            caja=raiz.AddComponent<BoxCollider>();
            var filtro=raiz.GetComponent<MeshFilter>();
            if (filtro && filtro.sharedMesh)
            {
                caja.center=filtro.sharedMesh.bounds.center;
                caja.size=filtro.sharedMesh.bounds.size;
            }
            else { caja.center=new Vector3(0,.68f,0); caja.size=new Vector3(1.8f,1.34f,3.8f); }
        }
        var claxon=raiz.AddComponent<AudioSource>();
        claxon.playOnAwake=false;
        claxon.clip=sonidoClaxon;
        claxon.spatialBlend=1;
        claxon.maxDistance=55;
        var coche=new Coche {plaza=plaza,cuerpo=cuerpo,caja=caja,claxon=claxon,
            carroceria=raiz.GetComponentsInChildren<Renderer>(),desalojar=desalojar};
        coche.deportivo=raiz.GetComponent<CocheDeportivo>();
        BuscarRuedas(coche,raiz.transform);
        aparcados.Add(coche);
    }

    // Los coches de lujo traen las ruedas como piezas sueltas (WHEEL_FL, WHEEL_FR, WHEEL_RL, WHEEL_RR)
    static void BuscarRuedas(Coche coche, Transform raiz)
    {
        var lista=new List<Transform>();
        foreach (Transform hijo in raiz)
            if (hijo.name.ToUpper().StartsWith("WHEEL_")) lista.Add(hijo);
        if (lista.Count==0) return;
        coche.ruedas=lista.ToArray();
        coche.giroInicialRuedas=new Quaternion[lista.Count];
        for (int i=0;i<lista.Count;i++) coche.giroInicialRuedas[i]=lista[i].localRotation;
        var malla=lista[0].GetComponent<Renderer>();
        coche.radioRueda=malla ? Mathf.Max(.2f,malla.bounds.size.y*.5f) : .35f;
    }

    void GirarRuedas()
    {
        if (conduciendo.ruedas==null) return;
        vueltaRuedas+=velocidad/conduciendo.radioRueda*Mathf.Rad2Deg*Time.deltaTime;
        vueltaRuedas%=360f;
        for (int i=0;i<conduciendo.ruedas.Length;i++)
        {
            var rueda=conduciendo.ruedas[i];
            float direccion=0f;
            // Las delanteras (FL y FR) también giran con el volante
            if (rueda.name.ToUpper().EndsWith("FL") || rueda.name.ToUpper().EndsWith("FR")) direccion=giro*28f;
            rueda.localRotation=Quaternion.Euler(0,direccion,0)*conduciendo.giroInicialRuedas[i]*Quaternion.Euler(vueltaRuedas,0,0);
        }
    }

    // Sonido de motor sencillo hecho con ondas, igual que el claxon. Se repite sin cortes.
    static AudioClip CrearMotor()
    {
        const int frecuencia = 22050;
        var muestras = new float[frecuencia];
        var azar = new System.Random(7);
        float ruido = 0;
        for (int i=0;i<muestras.Length;i++)
        {
            float t = (float)i/frecuencia;
            float baseMotor = 2*Mathf.PI*48*t;
            ruido = ruido*.92f + ((float)azar.NextDouble()-.5f)*.08f;
            muestras[i] = .30f*Mathf.Sin(baseMotor) + .20f*Mathf.Sin(2*baseMotor) + .11f*Mathf.Sin(3*baseMotor)
                + .06f*Mathf.Sin(6*baseMotor) + .07f*Mathf.Sign(Mathf.Sin(baseMotor*.5f))*Mathf.Sin(4*baseMotor) + ruido;
        }
        var clip = AudioClip.Create("Motor",muestras.Length,1,frecuencia,false);
        clip.SetData(muestras,0);
        return clip;
    }

    void ActualizarMotor()
    {
        if (!motorSonido) return;
        float tono=1f;
        if (conduciendo.deportivo!=null) tono=conduciendo.deportivo.tonoMotor;
        float carga=Mathf.Clamp01(Mathf.Abs(velocidad)/MaximaActual);
        motorSonido.pitch=Mathf.Lerp(motorSonido.pitch,(.7f+carga*1.25f+gasVisual*.12f)*tono,Time.deltaTime*6f);
        motorSonido.volume=PausaJuego.Activa ? 0f : .16f+carga*.12f;
    }
    void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null || vista == null) return;
        if (AlVolante)
        {
            ActualizarMotor();
            if (PausaJuego.Activa || TransicionEscena.EnCurso) return;
            GirarRuedas();
            if (!jugador.MovilEnUso)
            {
                if (teclado.zKey.wasPressedThisFrame) Senalizar(-1);
                if (teclado.xKey.wasPressedThisFrame) Senalizar(1);
            }
            if (teclado.f6Key.wasPressedThisFrame || (!jugador.MovilEnUso && teclado.rKey.wasPressedThisFrame))
            {
                emitiendo=!emitiendo;
                if (!emitiendo) radio.Pause();
                else if (radio.clip) radio.UnPause();
            }
            if (emitiendo) EmitirRadio();
            ActualizarLuces();
            if (jugador.MovilEnUso) return;
            if (teclado.gKey.wasPressedThisFrame && Mathf.Abs(velocidad)<.35f && ProbarSalida(out var alSuelo))
            {
                Bajar(alSuelo);
                return;
            }
            if (teclado.cKey.wasPressedThisFrame) vistaCabina = vistaCabina==2 ? 0 : 2;
            if (teclado.vKey.wasPressedThisFrame) vistaCabina = vistaCabina==1 ? 0 : 1;
            if (Mouse.current?.leftButton.wasPressedThisFrame == true && !conduciendo.claxon.isPlaying)
                conduciendo.claxon.Play();
            ActualizarCabina(teclado);
            return;
        }
        cerca = null;
        if (PausaJuego.Activa || TransicionEscena.EnCurso || !jugador.enabled || jugador.EnEscenaDirigida || jugador.MovilEnUso
            || jugador.InventarioEnUso || jugador.EnInteraccionMascara || Cursor.lockState!=CursorLockMode.Locked)
            return;
        float mejor = 3.5f;
        foreach (var coche in aparcados)
        {
            Vector3 delta = coche.caja.ClosestPoint(vista.transform.position)-vista.transform.position;
            float distancia=delta.magnitude;
            if (distancia>=mejor || Vector3.Dot(vista.transform.forward,delta.normalized)<.35f) continue;
            if (Physics.Raycast(vista.transform.position,delta.normalized,out var impacto,distancia,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && impacto.collider.attachedRigidbody!=coche.cuerpo) continue;
            cerca=coche;
            mejor=distancia;
        }
        if (cerca!=null && teclado.gKey.wasPressedThisFrame) Subir(cerca);
    }

    static AudioClip CrearClaxon()
    {
        const int frecuencia = 44100;
        const float duracion = .42f;
        var muestras = new float[Mathf.RoundToInt(frecuencia*duracion)];
        for (int i=0;i<muestras.Length;i++)
        {
            float t = (float)i/frecuencia;
            float ataque = Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.018f));
            float cola = Mathf.SmoothStep(0,1,Mathf.Clamp01((duracion-t)/.075f));
            float grave = 2*Mathf.PI*365*t;
            float agudo = 2*Mathf.PI*444*t;
            muestras[i] = ataque*cola*(.24f*Mathf.Sin(grave)+.20f*Mathf.Sin(agudo)
                +.092f*Mathf.Sin(2*grave)+.071f*Mathf.Sin(2*agudo)
                +.049f*Mathf.Sin(3*grave)+.039f*Mathf.Sin(3*agudo));
        }
        var clip = AudioClip.Create("Claxon de dos tonos",muestras.Length,1,frecuencia,false);
        clip.SetData(muestras,0);
        return clip;
    }

    void Subir(Coche coche)
    {
        coche.desalojar?.Invoke();
        coche.desalojar=null;
        conduciendo=coche;
        coche.motor=1f+.13f*NivelMejora(coche.plaza,"motor");
        coche.transmision=1f+.17f*NivelMejora(coche.plaza,"transmision");
        coche.frenos=1f+.24f*NivelMejora(coche.plaza,"frenos");
        if (coche.plaza>=0) Progreso.Instancia.PonerContador("garaje-ultimo",coche.plaza);
        cerca=null;
        velocidad=giro=gasVisual=frenoVisual=0f;
        rumboMovimiento=coche.cuerpo.rotation.eulerAngles.y;
        MontarLuces(coche.caja);
        LucesCoche.Encender(coche.cuerpo.gameObject,true);
        if (!radio)
        {
            radio=gameObject.AddComponent<AudioSource>();
            radio.playOnAwake=false;
            radio.spatialBlend=0;
        }
        if (!motorSonido)
        {
            sonidoMotor=CrearMotor();
            motorSonido=gameObject.AddComponent<AudioSource>();
            motorSonido.clip=sonidoMotor;
            motorSonido.loop=true;
            motorSonido.playOnAwake=false;
            motorSonido.spatialBlend=0;
        }
        motorSonido.pitch=.7f;
        motorSonido.Play();
        vueltaRuedas=0f;
        // Los deportivos son más bajos: la cabina se encoge un poco para que la vista quede a su altura
        float escalaCabina=1f;
        if (coche.deportivo!=null) escalaCabina=coche.deportivo.alturaCabina;
        cabina.transform.localScale=Vector3.one*escalaCabina;
        neumaticos=coche.cuerpo.gameObject.AddComponent<EfectosDerrape>();
        neumaticos.Preparar(coche.caja);
        vistaCabina=0;
        puntoAntesDeSubir=jugador.transform.position;
        padreCamara=vista.transform.parent;
        posicionCamara=vista.transform.localPosition;
        rotacionCamara=vista.transform.localRotation;
        fovAnterior=vista.fieldOfView;
        jugador.enabled=false;
        personaje.enabled=false;
        renderizadoresJugador=jugador.GetComponentsInChildren<Renderer>(true);
        renderPlayer=new bool[renderizadoresJugador.Length];
        for(int i=0;i<renderizadoresJugador.Length;i++)
        {
            renderPlayer[i]=renderizadoresJugador[i].forceRenderingOff;
            renderizadoresJugador[i].forceRenderingOff=true;
        }
        vista.transform.SetParent(coche.cuerpo.transform,false);
        cabina.transform.SetParent(coche.cuerpo.transform,false);
        cabina.SetActive(true);
        ActualizarCabina(Keyboard.current,true);
    }

    void FixedUpdate()
    {
        if (!AlVolante || PausaJuego.Activa || TransicionEscena.EnCurso || Keyboard.current==null) return;
        var teclado=Keyboard.current;
        var cuerpo=conduciendo.cuerpo;
        bool movil=jugador.MovilEnUso;
        bool freno=teclado.rightCtrlKey.isPressed || (!movil && teclado.spaceKey.isPressed);
        bool adelante=(teclado.upArrowKey.isPressed || (!movil && teclado.wKey.isPressed)) && !freno;
        bool atras=(teclado.downArrowKey.isPressed || (!movil && teclado.sKey.isPressed)) && !freno;
        // Valores de un coche normal. Los deportivos los cambian con su componente CocheDeportivo.
        float multAceleracion=1f, multFrenado=1f, rapidezVolante=1f, giroExtra=1f;
        float agarreDerrape=1.5f, anguloMaximo=47f, frenoDeMano=0f;
        var deportivo=conduciendo.deportivo;
        if (deportivo!=null)
        {
            multAceleracion=deportivo.multiplicadorAceleracion;
            multFrenado=deportivo.multiplicadorFrenado;
            rapidezVolante=deportivo.rapidezVolante;
            giroExtra=deportivo.giroExtra;
            agarreDerrape=deportivo.agarreDerrape;
            anguloMaximo=deportivo.anguloMaximoDerrape;
            frenoDeMano=deportivo.frenoDeMano;
        }
        float maxima=MaximaActual;
        float respuesta=aceleracion*conduciendo.transmision*multAceleracion;
        float fuerzaFreno=frenado*conduciendo.frenos*multFrenado;
        // Respuesta más viva: el motor empuja fuerte al arrancar y menos cerca de la velocidad máxima
        // (antes empujaba siempre igual y al salir parecía que le costaba), y los frenos muerden más,
        // sobre todo a velocidad alta. La marcha atrás conserva la respuesta de antes.
        float carga=Mathf.Clamp01(Mathf.Abs(velocidad)/Mathf.Max(1f,maxima));
        float empuje=adelante ? respuesta*Mathf.Lerp(1.55f,.75f,carga) : respuesta;
        float mordida=fuerzaFreno*Mathf.Lerp(1.35f,1.7f,carga);
        float objetivo=adelante ? maxima : atras ? -maxima*.36f : 0f;
        bool cambio=velocidad*objetivo<0;
        if(cambio) objetivo=0;
        float paso=Time.fixedDeltaTime;
        velocidad=Mathf.MoveTowards(velocidad,objetivo,(freno||cambio ? mordida :
            !adelante&&!atras ? respuesta*.5f : empuje)*paso);
        bool derecha=teclado.rightArrowKey.isPressed || (!movil && teclado.dKey.isPressed);
        bool izquierda=teclado.leftArrowKey.isPressed || (!movil && teclado.aKey.isPressed);
        float mando=(derecha?1f:0f)-(izquierda?1f:0f);
        giro=Mathf.MoveTowards(giro,mando,paso*4f*rapidezVolante);
        float rapidez=Mathf.Abs(velocidad);
        bool derrape=teclado.leftShiftKey.isPressed && velocidad>6f;
        float virar=(derrape ? 1.65f : 1f)*giroExtra*giro*Mathf.Sign(velocidad)*Mathf.Lerp(88,41,Mathf.Clamp01(rapidez/maxima))
            *Mathf.Clamp01(rapidez/2f)*paso;
        Quaternion rotacion=cuerpo.rotation*Quaternion.Euler(0,virar,0);
        float rumbo=rotacion.eulerAngles.y;
        float angulo=Mathf.Clamp(Mathf.DeltaAngle(rumbo,rumboMovimiento),-anguloMaximo,anguloMaximo);
        rumboMovimiento=Mathf.LerpAngle(rumbo+angulo,rumbo,1f-Mathf.Exp(-(derrape?agarreDerrape:10f)*paso));
        if (derrape) velocidad=Mathf.MoveTowards(velocidad,0,(Mathf.Abs(angulo)*.042f+frenoDeMano)*paso);
        Vector3 avance=Quaternion.Euler(0,rumboMovimiento,0)*Vector3.forward*velocidad*paso;
        // Si el coche ha quedado metido dentro de otro coche o de una pared, primero se le saca
        Vector3 origen=cuerpo.position+Desatascar(cuerpo.position,rotacion);
        Vector3 normalChoque;
        if(avance.sqrMagnitude>.000001f && Choca(origen,rotacion,avance,out normalChoque))
        {
            // En vez de quedarse clavado, el coche resbala a lo largo de lo que ha golpeado
            // (como en los juegos de mundo abierto) y pierde velocidad.
            // se apunta el golpe (lo usan las persecuciones para saber si has embestido a alguien)
            UltimoGolpeado=colliderChoque!=null ? colliderChoque.attachedRigidbody : null;
            FuerzaUltimoGolpe=Mathf.Abs(velocidad);
            MomentoUltimoGolpe=Time.time;
            normalChoque.y=0;
            Vector3 resbalar=Vector3.ProjectOnPlane(avance,normalChoque.normalized);
            velocidad*=.5f;
            if(resbalar.sqrMagnitude>.000001f && !Choca(origen,rotacion,resbalar,out normalChoque)) avance=resbalar;
            else
            {
                neumaticos.Ajustar(0);
                velocidad=0;
                // aunque no pueda avanzar, sí puede girar para salir
                cuerpo.MovePosition(origen);
                cuerpo.MoveRotation(rotacion);
                return;
            }
        }
        Vector3 destino=origen+avance;
        if (Suelo(destino,out var piso))
            destino.y=Mathf.MoveTowards(origen.y,piso+.035f,paso*3.5f);
        else
        {
            neumaticos.Ajustar(0);
            velocidad=0;
            return;
        }
        neumaticos.Ajustar(derrape ? Mathf.InverseLerp(4,35,Mathf.Abs(angulo))*Mathf.InverseLerp(5,12,rapidez) : 0);
        cuerpo.MovePosition(destino);
        cuerpo.MoveRotation(rotacion);
        jugador.transform.position=destino+Vector3.up;
    }

    // Mira si la caja del coche está metida dentro de algo (otro coche, una farola, una pared)
    // y devuelve cuánto hay que moverlo para sacarlo. El suelo y las rampas no cuentan.
    readonly Collider[] solapados = new Collider[16];
    Vector3 Desatascar(Vector3 posicion, Quaternion rotacion)
    {
        var caja=conduciendo.caja;
        // misma caja que usa Choca (un poco más pequeña y levantada para no tocar bordillos)
        Vector3 mitad=Vector3.Scale(caja.size*.46f,caja.transform.lossyScale); mitad.y*=.72f;
        Vector3 centro=posicion+rotacion*Vector3.Scale(caja.center,caja.transform.lossyScale)+Vector3.up*.16f;
        Vector3 empuje=Vector3.zero;
        int n=Physics.OverlapBoxNonAlloc(centro,mitad,solapados,rotacion,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            Collider otro=solapados[i];
            if(otro==caja || otro.attachedRigidbody==conduciendo.cuerpo || otro.transform.IsChildOf(jugador.transform)) continue;
            Vector3 direccion; float distancia;
            if(!Physics.ComputePenetration(CajaPrueba(mitad),centro,rotacion,otro,otro.transform.position,otro.transform.rotation,out direccion,out distancia)) continue;
            if(Mathf.Abs(direccion.y)>=.65f) continue;   // es suelo o techo, no un obstáculo
            direccion.y=0;
            empuje+=direccion.normalized*(distancia+.01f);
        }
        if(empuje.magnitude>.5f) empuje=empuje.normalized*.5f;   // se saca poco a poco, sin tirones
        return empuje;
    }

    // Caja invisible (trigger, lejos del mapa) con el tamaño reducido, solo para medir solapes
    BoxCollider cajaPrueba;
    BoxCollider CajaPrueba(Vector3 mitad)
    {
        if(cajaPrueba==null)
        {
            var objeto=new GameObject("Caja de prueba del coche");
            objeto.hideFlags=HideFlags.HideInHierarchy;
            cajaPrueba=objeto.AddComponent<BoxCollider>();
            objeto.layer=2;                                   // Ignore Raycast
            objeto.transform.position=new Vector3(0,-5000,0); // lejos de todo; solo se usa su tamaño
            cajaPrueba.isTrigger=true;
        }
        cajaPrueba.size=mitad*2f;
        cajaPrueba.center=Vector3.zero;
        return cajaPrueba;
    }

    bool Choca(Vector3 origen, Quaternion rotacion, Vector3 avance)
    {
        Vector3 normal;
        return Choca(origen,rotacion,avance,out normal);
    }

    bool Choca(Vector3 origen, Quaternion rotacion, Vector3 avance, out Vector3 normal)
    {
        normal=Vector3.zero;
        var caja=conduciendo.caja;
        // Se deja margen vertical en la base para pasar por bordillos bajos.
        Vector3 mitad=Vector3.Scale(caja.size*.46f,caja.transform.lossyScale); mitad.y*=.72f;
        int n=Physics.BoxCastNonAlloc(origen+rotacion*Vector3.Scale(caja.center,caja.transform.lossyScale)+Vector3.up*.16f,mitad,avance.normalized,
            impactos,rotacion,avance.magnitude+.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var hit=impactos[i];
            if(hit.collider.attachedRigidbody==conduciendo.cuerpo || hit.transform.IsChildOf(jugador.transform)
                || Mathf.Abs(hit.normal.y)>=.65f) continue;
            // Si la caja ya empezaba dentro de esto (distancia 0), no bloquea: de eso se encarga Desatascar.
            // Antes era justo lo que dejaba el coche clavado para siempre.
            if(hit.distance<=0f) continue;
            if(Mathf.Abs(velocidad)>=4.6f && SeguridadCiudad.ImpactoCivil(hit.collider,100,jugador.transform.position)) continue;
            normal=hit.normal;
            colliderChoque=hit.collider;
            return true;
        }
        return false;
    }

    bool Suelo(Vector3 punto,out float altura)
    {
        int n=Physics.RaycastNonAlloc(punto+Vector3.up*.52f,Vector3.down,impactos,1.3f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        altura=float.NegativeInfinity;
        for(int i=0;i<n;i++)
            if(impactos[i].collider.attachedRigidbody==null && impactos[i].normal.y>.55f)
                altura=Mathf.Max(altura,impactos[i].point.y);
        return !float.IsNegativeInfinity(altura);
    }

    bool ProbarSalida(out Vector3 salida)
    {
        var raiz=conduciendo.cuerpo.transform;
        foreach(float lado in new[] {-1f,1f})
        {
            var caja=conduciendo.caja;
            Vector3 candidato=caja.transform.TransformPoint(caja.center)+raiz.right*lado*(caja.size.x*Mathf.Abs(raiz.lossyScale.x)*.5f+.9f);
            candidato.y=raiz.position.y;
            if(!Suelo(candidato,out var piso)) continue;
            salida=new Vector3(candidato.x,piso+1.02f,candidato.z);
            if (!Physics.CheckCapsule(salida+Vector3.up*.37f,salida-Vector3.up*.37f,.42f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return true;
        }
        salida=default;
        return false;
    }

    void Bajar(Vector3 salida)
    {
        if (jugador.MovilEnUso) Movil.CerrarPorJornada();
        if (luces) Destroy(luces.gameObject);
        LucesCoche.Apagar(conduciendo.cuerpo.gameObject);
        neumaticos.Ajustar(0);
        Destroy(neumaticos);
        radio.Pause();
        if (motorSonido) motorSonido.Stop();
        emitiendo=false;
        intermitente=0;
        float rumbo=conduciendo.cuerpo.rotation.eulerAngles.y;
        MostrarCarroceria(true);
        cabina.SetActive(false);
        cabina.transform.SetParent(transform,false);
        vista.transform.SetParent(padreCamara,false);
        vista.transform.SetLocalPositionAndRotation(posicionCamara,rotacionCamara);
        vista.fieldOfView=fovAnterior;
        jugador.transform.position=salida;
        jugador.AjustarVistaLocal(rumbo,0);
        for(int i=0;i<renderizadoresJugador.Length;i++)
            if(renderizadoresJugador[i]!=null) renderizadoresJugador[i].forceRenderingOff=renderPlayer[i];
        conduciendo=null;
        personaje.enabled=true;
        jugador.enabled=true;
    }

    void MostrarCarroceria(bool visible)
    {
        foreach(var render in conduciendo.carroceria) render.forceRenderingOff=!visible;
    }

    // Mirar a los lados con el ratón mientras conduces (en la vista exterior la cámara gira alrededor del coche).
    // Si dejas el ratón quieto un momento con el coche en marcha, la mirada vuelve sola al frente.
    float miradaLado, miradaArriba, ratonQuieto;

    void ActualizarMirada(bool instantaneo)
    {
        if (instantaneo) { miradaLado=0; miradaArriba=0; ratonQuieto=0; return; }
        // Botón derecho del ratón: la vista vuelve al frente de golpe
        if (Mouse.current!=null && Mouse.current.rightButton.wasPressedThisFrame) { miradaLado=0; miradaArriba=0; ratonQuieto=0; return; }
        // (al volante el cursor no siempre está bloqueado, así que basta con que el juego tenga el foco)
        Vector2 delta=Mouse.current!=null && Application.isFocused ? Mouse.current.delta.ReadValue() : Vector2.zero;
        float limite=vistaCabina==2 ? 170f : 110f;
        if (delta.sqrMagnitude>.04f)
        {
            miradaLado=Mathf.Clamp(miradaLado+delta.x*.12f,-limite,limite);
            miradaArriba=Mathf.Clamp(miradaArriba-delta.y*.08f,-25f,20f);
            ratonQuieto=0;
        }
        else ratonQuieto+=Time.deltaTime;
        if (ratonQuieto>1.2f && Mathf.Abs(velocidad)>2f)
        {
            float vuelta=1f-Mathf.Exp(-Time.deltaTime*3f);
            miradaLado=Mathf.Lerp(miradaLado,0,vuelta);
            miradaArriba=Mathf.Lerp(miradaArriba,0,vuelta);
        }
    }

    void ActualizarCabina(Keyboard teclado, bool instantaneo=false)
    {
        ActualizarMirada(instantaneo);
        float factor=instantaneo ? 1f : 1f-Mathf.Exp(-Time.deltaTime*11f);
        bool frena=teclado.sKey.isPressed||teclado.spaceKey.isPressed;
        gasVisual=Mathf.Lerp(gasVisual,teclado.wKey.isPressed&&!frena ? 1f : 0f,factor);
        frenoVisual=Mathf.Lerp(frenoVisual,frena ? 1f : 0f,factor);
        pedalGas.localRotation=Quaternion.Euler(18-28*gasVisual,0,0);
        pedalFreno.localRotation=Quaternion.Euler(18-24*frenoVisual,0,0);
        volante.localRotation=Quaternion.Euler(24,0,-giro*82f);
        aguja.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(107,-107,Mathf.Clamp01(Mathf.Abs(velocidad)/MaximaActual)));
        MostrarCarroceria(vistaCabina==2);
        cabina.SetActive(vistaCabina!=2);
        Vector3 p=vistaCabina==2 ? new(0,3.5f,-7.1f) : vistaCabina==1 ? new(-.37f,1.04f,-.02f) : new(-.37f,1.49f,-.27f);
        if (vistaCabina!=2) p*=cabina.transform.localScale.y;   // en los deportivos la cabina es más baja
        if (vistaCabina==2) p=Quaternion.Euler(0,miradaLado,0)*p;   // la cámara de fuera gira alrededor del coche
        Quaternion r=Quaternion.Euler((vistaCabina==1?52f:vistaCabina==2?17f:7f)+miradaArriba,miradaLado,0);
        vista.transform.localPosition=Vector3.Lerp(vista.transform.localPosition,p,factor);
        vista.transform.localRotation=Quaternion.Slerp(vista.transform.localRotation,r,factor);
        vista.fieldOfView=Mathf.Lerp(vista.fieldOfView,vistaCabina==1?66f:72f+Mathf.Abs(velocidad)*.22f,factor);
    }

    void CrearCabina()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        goma=new Material(shader) {color=new Color(.085f,.087f,.09f)};
        aluminio=new Material(shader) {color=new Color(.46f,.49f,.51f)};
        aluminio.SetFloat("_Metallic",.62f);
        cuero=new Material(shader) {color=new Color(.22f,.15f,.1f)};
        tapiceria=new Material(shader) {color=new Color(.245f,.195f,.15f)};
        revestimiento=new Material(shader) {color=new Color(.35f,.31f,.27f)};
        cabina=new GameObject("Puesto de conducción");
        cabina.transform.SetParent(transform,false);
        var t=cabina.transform;
        Pieza(t,"Salpicadero",new(0,1.12f,.91f),new(1.62f,.19f,.39f),goma);
        Pieza(t,"Moldura",new(0,1.096f,.705f),new(1.48f,.034f,.035f),aluminio);
        var cuadro=Pivote(t,"Cuadro de instrumentos",new(-.37f,1.255f,.805f));
        cuadro.localRotation=Quaternion.Euler(12,0,0);
        Pieza(cuadro,"Bisel",Vector3.zero,new(.27f,.18f,.053f),cuero);
        Pieza(cuadro,"Esfera",new(0,0,-.029f),new(.218f,.143f,.014f),goma);
        for(int i=0;i<9;i++)
        {
            float angulo=Mathf.Lerp(107,-107,i/8f);
            var marca=Pivote(cuadro,"Marca",new(0,-.016f,-.045f));
            marca.localRotation=Quaternion.Euler(0,0,angulo);
            Pieza(marca,"Graduación",new(0,.061f,0),new(.006f,.014f,.006f),aluminio);
        }
        aguja=Pivote(cuadro,"Aguja",new(0,-.016f,-.049f));
        Pieza(aguja,"Indicador",new(0,.029f,0),new(.007f,.067f,.006f),aluminio);
        Pieza(t,"Capó",new(0,.92f,1.43f),new(1.6f,.14f,1.14f),cuero);
        CompletarInterior(t);
        Pieza(t,"Túnel central",new(.1f,.32f,.22f),new(.18f,.38f,1.26f),cuero);
        Pieza(t,"Reposapiés",new(-.69f,.24f,.7f),new(.12f,.17f,.28f),goma);
        pedalGas=Pedal(t,"Acelerador",new(-.19f,.21f,.92f),.09f,.22f);
        pedalFreno=Pedal(t,"Freno",new(-.40f,.21f,.91f),.15f,.15f);
        volante=Pivote(t,"Volante",new(-.37f,1.13f,.55f));
        for(int i=0;i<20;i++)
        {
            float a=i*Mathf.PI*2f/20f;
            var pieza=Pieza(volante,"Aro forrado",new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*.18f,
                new Vector3(.043f,.063f,.044f),cuero);
            pieza.localRotation=Quaternion.Euler(0,0,-i*18+90);
        }
        for(int i=0;i<3;i++)
        {
            var radio=Pivote(volante,"Radio",Vector3.zero);
            radio.localRotation=Quaternion.Euler(0,0,i*120+60);
            Pieza(radio,"Radio de metal",new(0,.096f,0),new(.036f,.13f,.028f),aluminio);
        }
        Pieza(volante,"Centro",Vector3.zero,new(.12f,.085f,.061f),goma);
        cabina.SetActive(false);
    }

    void CompletarInterior(Transform t)
    {
        Pieza(t,"Alfombra de cabina",new(0,.11f,-.17f),new(1.67f,.11f,2.72f),goma);
        Pieza(t,"Panel del vano de los pies",new(0,.638f,1.107f),new(1.65f,.96f,.09f),goma);
        Pieza(t,"Techo tapizado",new(0,1.86f,-.41f),new(1.46f,.065f,1.87f),revestimiento);
        Pieza(t,"Travesaño del parabrisas",new(0,1.827f,.51f),new(1.49f,.077f,.12f),revestimiento);
        Pieza(t,"Base del parabrisas",new(0,1.16f,1.087f),new(1.64f,.085f,.10f),goma);
        Pieza(t,"Panel posterior",new(0,.93f,-1.51f),new(1.61f,.68f,.08f),revestimiento);
        Pieza(t,"Banqueta posterior",new(0,.49f,-1.19f),new(1.39f,.16f,.5f),tapiceria);
        Pieza(t,"Consola central",new(0,.48f,.04f),new(.24f,.19f,.87f),goma);
        Pieza(t,"Marco del selector",new(0,.586f,.30f),new(.11f,.025f,.18f),aluminio);
        Tramo(t,"Palanca",new(0,.595f,.3f),new(0,.72f,.25f),.024f,.024f,aluminio);
        Pieza(t,"Pomo",new(0,.72f,.25f),new(.065f,.055f,.065f),cuero);
        Pieza(t,"Apoyabrazos central",new(0,.625f,-.24f),new(.22f,.105f,.39f),tapiceria);

        for(int lado=-1;lado<=1;lado+=2)
        {
            float x=lado*.81f;
            Pieza(t,"Panel inferior de puerta",new(x,.57f,-.032f),new(.105f,.82f,1.72f),revestimiento);
            Pieza(t,"Inserto tapizado",new(lado*.749f,.79f,-.032f),new(.027f,.32f,1.49f),tapiceria);
            Pieza(t,"Umbral de ventanilla",new(x,1.085f,-.028f),new(.14f,.081f,1.80f),goma);
            Pieza(t,"Apoyabrazos de puerta",new(lado*.715f,.785f,.015f),new(.14f,.075f,.64f),cuero);
            Pieza(t,"Tirador interior",new(lado*.739f,.923f,.279f),new(.058f,.037f,.18f),aluminio);
            Pieza(t,"Altavoz",new(lado*.744f,.435f,.53f),new(.027f,.19f,.2f),goma);
            Tramo(t,"Montante delantero",new(x,1.12f,1.081f),new(lado*.705f,1.85f,.51f),.085f,.085f,revestimiento);
            Tramo(t,"Marco superior de puerta",new(lado*.705f,1.85f,.51f),new(lado*.733f,1.85f,-1.36f),.10f,.085f,revestimiento);
            Tramo(t,"Montante central",new(x,1.075f,-.81f),new(lado*.729f,1.85f,-.81f),.095f,.086f,revestimiento);
            Tramo(t,"Montante trasero",new(x,.98f,-1.49f),new(lado*.733f,1.85f,-1.36f),.09f,.11f,revestimiento);
            Pieza(t,"Visera",new(lado*.389f,1.791f,.478f),new(.46f,.028f,.144f),revestimiento);

            float asientoX=lado*.375f;
            Pieza(t,"Base de asiento",new(asientoX,.365f,-.43f),new(.49f,.23f,.59f),goma);
            Pieza(t,"Cojín",new(asientoX,.523f,-.405f),new(.49f,.127f,.61f),tapiceria);
            for(int borde=-1;borde<=1;borde+=2)
                Pieza(t,"Costado del cojín",new(asientoX+borde*.221f,.566f,-.405f),new(.076f,.09f,.60f),cuero);
            Tramo(t,"Respaldo",new(asientoX,.53f,-.73f),new(asientoX,1.235f,-.92f),.475f,.125f,tapiceria);
            Pieza(t,"Reposacabezas",new(asientoX,1.292f,-.938f),new(.30f,.19f,.119f),tapiceria);
        }
    }

    static void Tramo(Transform padre,string nombre,Vector3 inicio,Vector3 fin,float ancho,float alto,Material material)
    {
        Vector3 direccion=fin-inicio;
        var perfil=Pieza(padre,nombre,(inicio+fin)*.5f,new Vector3(ancho,alto,direccion.magnitude),material);
        perfil.localRotation=Quaternion.LookRotation(direccion,
            Mathf.Abs(Vector3.Dot(direccion.normalized,Vector3.up))>.85f ? Vector3.forward : Vector3.up);
    }

    Transform Pedal(Transform raiz,string nombre,Vector3 centro,float ancho,float alto)
    {
        var t=Pivote(raiz,nombre,centro);
        Pieza(t,"Brazo",new(0,alto*.39f,0),new(.035f,alto*.8f,.036f),aluminio);
        Pieza(t,"Placa",new(0,alto*.72f,-.032f),new(ancho,alto,.036f),aluminio);
        for(int i=0;i<5;i++)
            Pieza(t,"Agarre de goma",new(0,alto*(.39f+i*.16f),-.054f),new(ancho*.83f,.011f,.012f),goma);
        Pieza(t,"Remache superior",new(0,alto*1.14f,-.053f),new(.013f,.013f,.009f),goma);
        Pieza(t,"Remache inferior",new(0,alto*.3f,-.053f),new(.013f,.013f,.009f),goma);
        return t;
    }

    static Transform Pivote(Transform padre,string nombre,Vector3 punto)
    {
        var pivote=new GameObject(nombre).transform;
        pivote.SetParent(padre,false);
        pivote.localPosition=punto;
        return pivote;
    }

    static Transform Pieza(Transform padre,string nombre,Vector3 punto,Vector3 medida,Material material)
    {
        var pieza=GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name=nombre;
        pieza.GetComponent<Collider>().enabled=false;
        pieza.transform.SetParent(padre,false);
        pieza.transform.localPosition=punto;
        pieza.transform.localScale=medida;
        pieza.GetComponent<Renderer>().sharedMaterial=material;
        return pieza.transform;
    }

    void MontarLuces(BoxCollider caja)
    {
        if (!ambar)
        {
            ambar=new Material(aluminio);
            ambar.color=new Color(1,.42f,.025f);
            ambar.EnableKeyword("_EMISSION");
            ambar.SetColor("_EmissionColor",ambar.color*2.5f);
        }
        luces=new GameObject("Intermitentes").transform;
        luces.SetParent(caja.transform,false);
        var mitad=caja.size*.5f;
        foreach (int lado in new[]{-1,1})
        {
            var par=new GameObject(lado<0?"Izquierda":"Derecha").transform;
            par.SetParent(luces,false);
            foreach (int extremo in new[]{-1,1})
            {
                var punto=caja.center+new Vector3(lado*mitad.x*.85f,-mitad.y*.12f,extremo*(mitad.z+.025f));
                Pieza(par,"Piloto",punto,new Vector3(.20f,.09f,.07f),ambar);
            }
            par.gameObject.SetActive(false);
        }
    }

    void EmitirRadio()
    {
        if (!radio.isPlaying)
        {
            if (canciones==null || canciones.Length==0) return;
            locutor=!locutor && locuciones!=null && locuciones.Length>0;
            radio.clip=locutor ? locuciones[locucion++ % locuciones.Length] : canciones[cancion++ % canciones.Length];
            if (!radio.clip) return;
            radio.Play();
        }
        float borde=Mathf.Min(radio.time, radio.clip.length-radio.time);
        radio.volume=(locutor ? .83f : .52f)*Mathf.Clamp01(borde/.16f);
    }

    void Senalizar(int lado)
    {
        intermitente=intermitente==lado ? 0 : lado;
        inicioSenal=Time.time;
    }

    void ActualizarLuces()
    {
        destello=intermitente!=0 && Mathf.Repeat(Time.time-inicioSenal,.76f)<.38f;
        luces.GetChild(0).gameObject.SetActive(destello && intermitente<0);
        luces.GetChild(1).gameObject.SetActive(destello && intermitente>0);
    }

    void OnGUI()
    {
        if(PausaJuego.Activa || IntroduccionCiudad.EnCinematica || (jugador && jugador.MovilEnUso) || (cerca==null && !AlVolante)) return;
        if(!AlVolante)
        {
            if(cerca.desalojar!=null) EstiloWD.Indicacion("G · Sacar al conductor y conducir");
            else EstiloWD.Indicacion("G · Conducir");
            return;
        }
        if(Event.current.type!=EventType.Repaint) return;
        // Al volante: velocímetro digital pequeño abajo a la derecha, como el de un coche de alquiler
        var matriz=EstiloWD.EmpezarEscala();
        float ancho=EstiloWD.AnchoVirtual, alto=EstiloWD.AltoVirtual;
        string km=Mathf.RoundToInt(Mathf.Abs(velocidad)*3.6f).ToString();
        EstiloWD.Texto(new Rect(ancho-420,alto-150,300,80),km,EstiloWD.Estilo(EstiloWD.Letra.Negrita,68,EstiloWD.Papel,TextAnchor.LowerRight));
        EstiloWD.Texto(new Rect(ancho-112,alto-104,90,30),"km/h",EstiloWD.Estilo(EstiloWD.Letra.Condensada,22,EstiloWD.PapelApagado));
        // intermitentes: dos marcas ámbar a los lados que se encienden con el destello
        Color izquierdo=EstiloWD.Linea, derecho=EstiloWD.Linea;
        if(destello && intermitente<0) izquierdo=EstiloWD.Ambar;
        if(destello && intermitente>0) derecho=EstiloWD.Ambar;
        EstiloWD.Plano(new Rect(ancho-300,alto-56,40,3),izquierdo);
        EstiloWD.Plano(new Rect(ancho-110,alto-56,40,3),derecho);
        // controles, discretos, abajo en el centro
        string controles="W/S pedales    A/D girar    Espacio freno    Mayús derrape    Clic claxon    Clic dcho centrar vista    Z/X intermitentes    C/V cámara    M móvil    R radio    G salir";
        EstiloWD.Texto(new Rect(0,alto-46,ancho,26),controles,EstiloWD.Estilo(EstiloWD.Letra.Media,17,EstiloWD.PapelApagado,TextAnchor.MiddleCenter));
        GUI.matrix=matriz;
    }

    void OnDestroy()
    {
        if (Activa==this) Activa=null;
        Destroy(ambar);
        Destroy(goma);
        Destroy(aluminio);
        Destroy(cuero);
        Destroy(tapiceria);
        Destroy(revestimiento);
        Destroy(sonidoClaxon);
        if (sonidoMotor) Destroy(sonidoMotor);
    }
}
