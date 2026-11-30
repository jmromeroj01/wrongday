using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ConduccionCiudad : MonoBehaviour
{
    [SerializeField] CamaraPrimeraPersona jugador;
    [SerializeField] GameObject[] modelos;
    [SerializeField, Min(1)] float velocidadMaxima = 15f;
    [SerializeField, Min(1)] float aceleracion = 5.2f;
    [SerializeField, Min(1)] float frenado = 10f;
    static readonly Vector3[] Plazas =
    {
        new(65.8f,.08f,25f), new(92f,.08f,66.1f),
        new(332.6626f,.08f,44.99067f), new(330.8f,.08f,88f)
    };

    sealed class Coche
    {
        public int plaza;
        public float motor, transmision, frenos;
        public Rigidbody cuerpo;
        public BoxCollider caja;
        public Renderer[] carroceria;
        public AudioSource claxon;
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
    int vistaCabina;
    public static ConduccionCiudad Activa { get; private set; }
    public static bool AlVolante => Activa != null && Activa.conduciendo != null;
    public static int PlazasMejorables => Plazas.Length;
    public static int NivelMejora(int plaza,string mejora) =>
        Mathf.Clamp(Progreso.Instancia.Contador($"garaje-{plaza}-{mejora}"),0,2);

    public static string NombrePlaza(int plaza) => new[] { "Calle inicial","Avenida central","Taller","Fábrica" }[plaza];
    float MaximaActual => velocidadMaxima*conduciendo.motor;
    public static bool EsCocheActual(Collider collider) => AlVolante && collider.attachedRigidbody==Activa.conduciendo.cuerpo;
    public static Vector3 PosicionSegura(Vector3 posicion) => AlVolante ? Activa.puntoAntesDeSubir : posicion;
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
            var raiz = Instantiate(modelo,plaza,Quaternion.Euler(0,i==0 ? 0 : 90,0),transform);
            raiz.name = "Aparcado · " + modelo.name;
            var cuerpo = raiz.AddComponent<Rigidbody>();
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
            cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
            var caja = raiz.AddComponent<BoxCollider>();
            caja.center = new Vector3(0,.68f,0);
            caja.size = new Vector3(1.8f,1.34f,3.8f);
            var claxon = raiz.AddComponent<AudioSource>();
            claxon.playOnAwake = false;
            claxon.clip = sonidoClaxon;
            claxon.spatialBlend = 1f;
            claxon.minDistance = 3f;
            claxon.maxDistance = 55f;
            claxon.rolloffMode = AudioRolloffMode.Linear;
            claxon.volume = .7f;
            aparcados.Add(new Coche { plaza=i,cuerpo=cuerpo,caja=caja,carroceria=raiz.GetComponentsInChildren<Renderer>(),claxon=claxon });
        }
        CrearCabina();
    }

    void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null || vista == null) return;
        if (AlVolante)
        {
            if (PausaJuego.Activa || TransicionEscena.EnCurso) return;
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
            Vector3 delta = coche.caja.bounds.center-vista.transform.position;
            float distancia=delta.magnitude;
            if (distancia>=mejor || Vector3.Dot(vista.transform.forward,delta.normalized)<.35f) continue;
            if (Physics.Raycast(vista.transform.position,delta.normalized,out var impacto,distancia,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && impacto.collider!=coche.caja) continue;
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
        conduciendo=coche;
        coche.motor=1f+.13f*NivelMejora(coche.plaza,"motor");
        coche.transmision=1f+.17f*NivelMejora(coche.plaza,"transmision");
        coche.frenos=1f+.24f*NivelMejora(coche.plaza,"frenos");
        Progreso.Instancia.PonerContador("garaje-ultimo",coche.plaza);
        cerca=null;
        velocidad=giro=gasVisual=frenoVisual=0f;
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
        bool freno=teclado.spaceKey.isPressed;
        bool adelante=teclado.wKey.isPressed && !freno, atras=teclado.sKey.isPressed && !freno;
        float maxima=MaximaActual;
        float respuesta=aceleracion*conduciendo.transmision;
        float fuerzaFreno=frenado*conduciendo.frenos;
        float objetivo=adelante ? maxima : atras ? -maxima*.36f : 0f;
        bool cambio=velocidad*objetivo<0;
        if(cambio) objetivo=0;
        float paso=Time.fixedDeltaTime;
        velocidad=Mathf.MoveTowards(velocidad,objetivo,(freno||cambio ? fuerzaFreno :
            !adelante&&!atras ? respuesta*.38f : respuesta)*paso);
        float mando=(teclado.dKey.isPressed?1f:0f)-(teclado.aKey.isPressed?1f:0f);
        giro=Mathf.MoveTowards(giro,mando,paso*4f);
        float rapidez=Mathf.Abs(velocidad);
        float virar=giro*Mathf.Sign(velocidad)*Mathf.Lerp(88,41,Mathf.Clamp01(rapidez/maxima))
            *Mathf.Clamp01(rapidez/2f)*paso;
        Quaternion rotacion=cuerpo.rotation*Quaternion.Euler(0,virar,0);
        Vector3 avance=rotacion*Vector3.forward*velocidad*paso;
        Vector3 origen=cuerpo.position;
        if(avance.sqrMagnitude>.000001f && Choca(origen,rotacion,avance))
        {
            velocidad=0;
            return;
        }
        Vector3 destino=origen+avance;
        if (Suelo(destino,out var piso))
            destino.y=Mathf.MoveTowards(origen.y,piso+.035f,paso*3.5f);
        else
        {
            velocidad=0;
            return;
        }
        cuerpo.MovePosition(destino);
        cuerpo.MoveRotation(rotacion);
        jugador.transform.position=destino+Vector3.up;
    }

    bool Choca(Vector3 origen, Quaternion rotacion, Vector3 avance)
    {
        var caja=conduciendo.caja;
        // Se deja margen vertical en la base para pasar por bordillos bajos.
        Vector3 mitad=new(.82f,.44f,1.77f);
        int n=Physics.BoxCastNonAlloc(origen+rotacion*caja.center+Vector3.up*.16f,mitad,avance.normalized,
            impactos,rotacion,avance.magnitude+.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var hit=impactos[i];
            if(hit.collider.attachedRigidbody==conduciendo.cuerpo || hit.transform.IsChildOf(jugador.transform)
                || Mathf.Abs(hit.normal.y)>=.65f) continue;
            if(Mathf.Abs(velocidad)>=4.6f && SeguridadCiudad.ImpactoCivil(hit.collider,100,jugador.transform.position)) continue;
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
            Vector3 candidato=raiz.position+raiz.right*lado*1.85f;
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

    void ActualizarCabina(Keyboard teclado, bool instantaneo=false)
    {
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
        Quaternion r=Quaternion.Euler(vistaCabina==1?52f:vistaCabina==2?17f:7f,0,0);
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

    void OnGUI()
    {
        if(PausaJuego.Activa || (cerca==null && !AlVolante)) return;
        string texto=AlVolante
            ? $"{Mathf.RoundToInt(Mathf.Abs(velocidad)*3.6f)} km/h    W/S Pedales    A/D Volante    Clic Claxon    V Pedalera    C Cámara    G Salir"
            : "G   Conducir";
        var size=GUI.skin.box.CalcSize(new GUIContent(texto));
        GUI.Box(new Rect(Screen.width*.5f-size.x*.5f-16,Screen.height-53,size.x+32,30),texto);
    }

    void OnDestroy()
    {
        if (Activa==this) Activa=null;
        Destroy(goma);
        Destroy(aluminio);
        Destroy(cuero);
        Destroy(tapiceria);
        Destroy(revestimiento);
        Destroy(sonidoClaxon);
    }
}
