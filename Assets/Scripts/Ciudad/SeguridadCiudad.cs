using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class SeguridadCiudad : MonoBehaviour
{
    [SerializeField] CamaraPrimeraPersona jugador;
    [SerializeField] Animator modeloPatrulla;
    static SeguridadCiudad actual;
    public static bool HayBusqueda => actual!=null && actual.nivel>0;
    public static int Detenciones => actual!=null ? actual.detenciones : 0;
    public static int Nivel => actual!=null ? actual.nivel : 0;

    // Los coches patrulla (CochesPolicia) bajan agentes a pie junto al coche
    public static void BajarAgente(Vector3 punto)
    {
        if(actual==null || actual.nivel==0 || actual.patrulla.Count>=6) return;
        actual.CrearPatrullaEn(punto);
    }

    // Te han cerrado el paso con los coches y te has parado: detención
    public static void DetencionEnCoche()
    {
        if(actual!=null && actual.nivel>0) actual.Detener(actual.nivel);
    }

    public static void ConfirmarAlarma()
    {
        if(actual!=null && actual.nivel>0) actual.ultimaVista=Time.time;
    }

    public static void DetencionEnBanco()
    {
        if(actual!=null) actual.Detener(Mathf.Max(actual.nivel,4));
    }

    public static Animator CrearPersonalBanco(Vector3 punto,Transform padre)
    {
        if(actual==null || actual.modeloPatrulla==null) return null;
        var actor=Instantiate(actual.modeloPatrulla,punto,Quaternion.identity,padre);
        actor.enabled=true;
        actor.applyRootMotion=false;
        actor.SetBool("IsGrounded",true);
        foreach(var collider in actor.GetComponentsInChildren<Collider>()) collider.enabled=false;
        var uniforme=new MaterialPropertyBlock();
        uniforme.SetColor("_BaseColor",new Color(.14f,.24f,.39f));
        foreach(var render in actor.GetComponentsInChildren<SkinnedMeshRenderer>()) render.SetPropertyBlock(uniforme);
        return actor;
    }
    public static Animator CrearMaton(Transform padre)
    {
        if(actual==null || actual.modeloPatrulla==null) return null;
        var modelo=Instantiate(actual.modeloPatrulla,padre,false);
        modelo.name="Modelo";
        modelo.transform.localPosition=Vector3.zero;
        modelo.transform.localRotation=Quaternion.identity;
        modelo.enabled=true;
        modelo.applyRootMotion=false;
        modelo.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        modelo.SetBool("IsGrounded",true);
        foreach(var collider in modelo.GetComponentsInChildren<Collider>()) collider.enabled=false;
        var traje=new MaterialPropertyBlock();
        traje.SetColor("_BaseColor",new Color(.13f,.13f,.14f));
        foreach(var render in modelo.GetComponentsInChildren<SkinnedMeshRenderer>()) render.SetPropertyBlock(traje);
        return modelo;
    }

    readonly List<NavMeshAgent> patrulla=new();
    readonly Dictionary<NpcDialogo,Civil> civiles=new();
    Vector3 peligro;
    float ultimaAlerta, ultimaVista, siguiente, contacto, siguienteSubida;
    int nivel, dia, detenciones;

    sealed class Civil
    {
        public Animator animador;
        public Vector3 origen;
        public Quaternion giro;
        public NavMeshAgent agente;
        public Collider[] colision;
        public bool[] colisionOriginal;
        public float miedoHasta;
        public float salud=100;
        public bool caido;
        public float caidaEn;
        public Vector3 puntoCaida;
        public Quaternion giroCaida;
    }

    void Awake()
    {
        actual=this;
        dia=Progreso.Instancia.FechaMundo.DayOfYear;
        if(GetComponent<CochesPolicia>()==null) gameObject.AddComponent<CochesPolicia>();   // coches con sirena
    }

    public static void Registrar(NpcDialogo dialogo,Animator animador,NavMeshAgent agente)
    {
        if(actual==null) return;
        var st=dialogo.transform;
        actual.civiles[dialogo]=new Civil { animador=animador,origen=st.position,giro=st.rotation,
            agente=agente,colision=st.GetComponentsInChildren<Collider>() };
    }

    public static bool EstaAlterado(NpcDialogo npc)
    {
        return actual!=null && actual.civiles.TryGetValue(npc,out var civil) &&
            (civil.caido || Time.time<civil.miedoHasta);
    }

    public static void Incidente(int gravedad,Vector3 lugar)
    {
        if(actual==null) return;
        // Un delito nuevo que la policía descubre (no cuenta cada disparo de la misma persecución)
        // Las persecuciones de la investigación (CampanaSecreta) no son delitos del jugador: no restan ética
        if(actual.nivel==0 && !CampanaSecreta.PersecucionNarrativa) FinalHistoria.CambiarEtica(-5,"Delito descubierto","delitos_descubiertos");
        actual.peligro=lugar;
        actual.ultimaAlerta=actual.ultimaVista=Time.time;
        if(Time.time>=actual.siguienteSubida || gravedad>=3 || actual.nivel==0)
        {
            actual.nivel=Mathf.Clamp(actual.nivel+gravedad,1,4);
            actual.siguienteSubida=Time.time+1.75f;
        }
        actual.Asustar(lugar);
    }

    public static bool ImpactoCivil(Collider cuerpo,float daño,Vector3 fuente)
    {
        if(actual==null || cuerpo==null) return false;
        var npc=cuerpo.GetComponentInParent<NpcDialogo>();
        if(npc==null || !actual.civiles.TryGetValue(npc,out var civil) || civil.caido) return false;
        civil.salud-=daño;
        if(civil.salud<=0)
        {
            civil.caido=true;
            FinalHistoria.CambiarEtica(-15,"Civil abatido","civiles_asesinados");
            if(civil.agente!=null) civil.agente.enabled=false;
            npc.enabled=false;
            civil.colisionOriginal=new bool[civil.colision.Length];
            for(int i=0;i<civil.colision.Length;i++)
            {
                civil.colisionOriginal[i]=civil.colision[i].enabled;
                civil.colision[i].enabled=false;
            }
            civil.animador.enabled=false;
            civil.caidaEn=Time.time;
            civil.puntoCaida=npc.transform.position;
            civil.giroCaida=npc.transform.rotation;
        }
        Incidente(civil.caido?3:2,fuente);
        return true;
    }

    void Asustar(Vector3 lugar)
    {
        foreach(var par in civiles)
        {
            Civil civil=par.Value;
            Transform npc=par.Key.transform;
            Vector3 diferencia=npc.position-lugar;
            if(civil.caido || diferencia.sqrMagnitude>32f*32f) continue;
            civil.miedoHasta=Time.time+Random.Range(9f,21f);
            if(civil.agente==null || !civil.agente.isOnNavMesh) continue;
            if(diferencia.sqrMagnitude>12f*12f && (par.Key.nombre.GetHashCode()&3)==0)
            {
                civil.agente.ResetPath();
                if(diferencia.sqrMagnitude>.001f) npc.rotation=Quaternion.LookRotation(-Vector3.ProjectOnPlane(diferencia,Vector3.up));
                continue;
            }
            if(NavMesh.SamplePosition(npc.position+diferencia.normalized*13f,out var refugio,7f,NavMesh.AllAreas))
            {
                civil.agente.isStopped=false;
                civil.agente.speed=3.9f;
                civil.agente.SetDestination(refugio.position);
            }
        }
    }

    public static void RestaurarCalma()
    {
        if(actual!=null) actual.ReponerVecinos();
    }

    void Update()
    {
        var progreso=Progreso.Instancia;
        int hoy=progreso.FechaMundo.DayOfYear;
        if(hoy!=dia && progreso.FechaMundo.Hour>=8) { dia=hoy; ReponerVecinos(); }
        foreach(var par in civiles)
        {
            var civil=par.Value;
            if(!civil.caido || Time.time-civil.caidaEn>.7f) continue;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-civil.caidaEn)/.47f));
            par.Key.transform.SetPositionAndRotation(civil.puntoCaida+Vector3.up*(.19f*t),
                civil.giroCaida*Quaternion.Euler(-89f*t,0,0));
        }
        if(nivel==0 || TransicionEscena.EnCurso || PausaJuego.Activa) return;
        Vector3 objetivo=jugador.transform.position;
        bool exterior=objetivo.y>-10f;
        if(exterior && Time.time>=siguiente)
        {
            siguiente=Time.time+.55f;
            if(patrulla.Count<Mathf.Min(3,nivel) && Time.time-ultimaAlerta>1.5f) CrearPatrulla(objetivo);
            foreach(var agente in patrulla)
            {
                if(!agente.isOnNavMesh) continue;
                float distancia=Vector3.Distance(agente.transform.position,objetivo);
                if(distancia<21f && Visible(agente.transform,objetivo)) ultimaVista=Time.time;
                if(NavMesh.SamplePosition(objetivo,out var punto,12f,NavMesh.AllAreas)) agente.SetDestination(punto.position);
            }
        }
        bool alAlcance=false;
        bool enCalle=!NavMesh.SamplePosition(objetivo,out _,2.3f,NavMesh.AllAreas);
        float alcance=enCalle?8.6f:2.5f;
        foreach(var agente in patrulla)
        {
            var modelo=agente.GetComponentInChildren<Animator>();
            if(modelo!=null) modelo.SetFloat("Speed",agente.velocity.magnitude,.12f,Time.deltaTime);
            alAlcance |= exterior && (agente.transform.position-objetivo).sqrMagnitude<alcance*alcance
                && Visible(agente.transform,objetivo);
        }
        contacto=alAlcance ? contacto+Time.deltaTime : 0;
        if(contacto>=1.25f)
        {
            Detener(nivel);
        }
        else if(Time.time-ultimaVista>21f+nivel*4)
        {
            GestorDialogo.Instancia.Aviso("Has perdido a la patrulla.");
            FinPersecucion();
        }
    }

    void Detener(int gravedad)
    {
        detenciones++;
        int multa=gravedad*250;
        Progreso.Instancia.SumarContador("dinero",-multa);
        GestorDialogo.Instancia.Aviso($"Detención · Multa de {multa} €");
        FinPersecucion();
    }

    bool Visible(Transform desde,Vector3 destino)
    {
        Vector3 origen=desde.position+Vector3.up*1.1f;
        return !Physics.Linecast(origen,destino,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(jugador.transform) || hit.transform==jugador.transform || ConduccionCiudad.EsCocheActual(hit.collider);
    }

    void CrearPatrulla(Vector3 objetivo)
    {
        if(modeloPatrulla==null) return;
        var circulo=Random.insideUnitCircle.normalized*(25f+Random.Range(0,11f));
        if(!NavMesh.SamplePosition(objetivo+new Vector3(circulo.x,0,circulo.y),out var suelo,10f,NavMesh.AllAreas))
            return;
        CrearPatrullaEn(suelo.position);
    }

    void CrearPatrullaEn(Vector3 punto)
    {
        if(modeloPatrulla==null) return;
        if(!NavMesh.SamplePosition(punto,out var suelo,10f,NavMesh.AllAreas)) return;
        var raiz=new GameObject("Patrulla de la ciudad");
        raiz.transform.SetPositionAndRotation(suelo.position,Quaternion.identity);
        var modelo=Instantiate(modeloPatrulla,raiz.transform,false);
        modelo.transform.localPosition=Vector3.zero;
        modelo.transform.localRotation=Quaternion.identity;
        modelo.applyRootMotion=false;
        modelo.SetBool("IsGrounded",true);
        foreach(var collider in modelo.GetComponentsInChildren<Collider>()) collider.enabled=false;
        var agente=raiz.AddComponent<NavMeshAgent>();
        var cuerpo=raiz.AddComponent<CapsuleCollider>();
        cuerpo.center=Vector3.up*.88f;
        cuerpo.height=1.76f;
        cuerpo.radius=.33f;
        agente.speed=4.7f;
        agente.stoppingDistance=.65f;
        patrulla.Add(agente);
        var bloque=new MaterialPropertyBlock();
        bloque.SetColor("_BaseColor",new Color(.17f,.30f,.52f));
        foreach(var render in modelo.GetComponentsInChildren<SkinnedMeshRenderer>()) render.SetPropertyBlock(bloque);
    }

    public static bool ImpactoPatrulla(Collider impacto,Vector3 origen)
    {
        if(actual==null || !impacto.TryGetComponent<NavMeshAgent>(out var agente) ||
            !actual.patrulla.Remove(agente)) return false;
        impacto.enabled=false;
        agente.enabled=false;
        var actor=agente.GetComponentInChildren<Animator>();
        if(actor!=null) actor.enabled=false;
        agente.transform.rotation*=Quaternion.Euler(-82f,0,0);
        agente.transform.position+=Vector3.up*.2f;
        Destroy(agente.gameObject,3f);
        Incidente(3,origen);
        return true;
    }

    void ReponerVecinos()
    {
        foreach(var par in civiles)
        {
            var civil=par.Value;
            civil.salud=100;
            civil.miedoHasta=0;
            if(!civil.caido) continue;
            civil.caido=false;
            par.Key.transform.SetPositionAndRotation(civil.origen,civil.giro);
            for(int i=0;i<civil.colision.Length;i++) civil.colision[i].enabled=civil.colisionOriginal[i];
            if(civil.agente!=null) civil.agente.enabled=true;
            civil.animador.enabled=true;
            civil.animador.SetBool("IsGrounded",true);
            par.Key.enabled=true;
        }
        FinPersecucion();
    }

    void FinPersecucion()
    {
        nivel=0;
        contacto=0;
        foreach(var agente in patrulla) if(agente!=null) Destroy(agente.gameObject);
        patrulla.Clear();
    }

    void OnGUI()
    {
        if(nivel==0 || PausaJuego.Activa || IntroduccionCiudad.EnCinematica) return;
        if(Event.current.type!=EventType.Repaint) return;
        // Nivel de búsqueda: rótulo en rojo ladrillo y cuatro marcas (las llenas son el nivel)
        var matriz=EstiloWD.EmpezarEscala();
        float centro=EstiloWD.AnchoVirtual*.5f;
        string texto="POLICÍA  ·  TE BUSCAN";
        if(contacto>0) texto="POLICÍA  ·  DETENCIÓN INMINENTE";
        EstiloWD.Texto(new Rect(0,96,EstiloWD.AnchoVirtual,26),texto,
            EstiloWD.Estilo(EstiloWD.Letra.Condensada,20,EstiloWD.Ladrillo,TextAnchor.UpperCenter));
        for(int i=0;i<4;i++)
        {
            Color color=EstiloWD.Linea;
            if(i<nivel) color=EstiloWD.Ladrillo;
            EstiloWD.Plano(new Rect(centro-58+i*30,126,26,4),color);
        }
        GUI.matrix=matriz;
    }

    void OnDestroy()
    {
        if(actual==this) actual=null;
        FinPersecucion();
    }
}
