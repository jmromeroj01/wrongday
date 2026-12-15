using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OperacionesCiudad : MonoBehaviour
{
    public const string GranGolpe="gran-golpe-banco";
    static OperacionesCiudad actual;
    static readonly Vector3 AccesoFabrica=new(328.25f,.22f,96f);
    static readonly Vector3 Fabrica=new(360,-29,54);
    static readonly Vector3[] PuestosFabrica={new(-6,0,9),new(5,0,19),new(-5,0,29)};
    static readonly Vector3[] PuestosBanco={new(-6,0,12),new(6,0,26),new(0,0,43)};
    static readonly string[] Figuras={"Sol","Onda","Estrella","Anillo"};
    static readonly string[] Sistemas={"Cámaras","Sensores","Láseres"};
    static readonly string[] Preparativos={"operacion-registro-4","operacion-logistica-4","operacion-simulacion-4"};
    static readonly Vector3[] ControlesBanco={new(-6,0,10),new(6,0,14),new(-6,0,18)};
    readonly List<Animator> equipo=new();
    CamaraPrimeraPersona jugador;
    Camera ojos;
    CharacterController cuerpo;
    Progreso progreso;
    Vector3 banco;
    Vector3 puertaFabrica=AccesoFabrica;
    Transform panelCamara, maletin, cargaFabrica, señal, carpetaArchivo;
    readonly List<Transform> camarasBanco=new();
    readonly List<GameObject> pilotosBanco=new();
    readonly List<Animator> guardiasBanco=new(), respuestaBanco=new();
    static readonly Vector3[] RondasBanco={new(-3.7f,0,8.4f),new(3.7f,0,11.2f),new(-3.7f,0,15.5f),new(3.7f,0,18.2f)};
    Transform sensoresBanco, rayosBanco, compuertaAlarma;
    readonly Material[] indicadorBanco=new Material[3];
    Material alarmaBanco, seguroBanco;
    float avisoBancoHasta, exposicionCamaras;
    float exposicionGuardias, contactoBanco, refuerzosEn;
    bool alarmaInterior, cierreActivado;
    Material muro, suelo, metal, detalle;
    bool puzzle, siguiendo, interiorFabrica, bancoAnterior;
    int secuencia, etapaPuzzle, detenciones;
    string estado, mensaje;
    float mensajeHasta, mantener, mostrarClaveHasta;
    MisionDef activa;
    EscenaTerminal escenaTerminal;
    EscenaServicio escenaArchivo;
    string misionPuzzle;

    public void Inicializar(CamaraPrimeraPersona control,Transform vestíbulo)
    {
        actual=this;
        jugador=control;
        ojos=control.cameraHolder.GetComponentInChildren<Camera>();
        cuerpo=control.GetComponent<CharacterController>();
        progreso=Progreso.Instancia;
        escenaTerminal=gameObject.AddComponent<EscenaTerminal>();
        escenaArchivo=gameObject.AddComponent<EscenaServicio>();
        banco=vestíbulo.position;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        muro=new Material(shader){color=new Color(.43f,.46f,.47f)};
        suelo=new Material(shader){color=new Color(.21f,.25f,.27f)};
        metal=new Material(shader){color=new Color(.12f,.17f,.19f)};
        detalle=new Material(shader){color=new Color(.81f,.59f,.31f)};
        alarmaBanco=MaterialLuz(new Color(1,.12f,.11f));
        seguroBanco=MaterialLuz(new Color(.15f,.91f,.55f));
        ConstruirBanco(vestíbulo);
        ConstruirFabrica();
        PrepararAcceso();
        señal=DatosVisuales("Objetivo de la operación",transform);
        Caja(señal,"Señal",new(0,.8f,0),new(.13f,1.6f,.13f),detalle,false);
        señal.gameObject.SetActive(false);
        BuscarActiva();
    }

    static Material MaterialLuz(Color color)
    {
        // Desde Resources: con Shader.Find, en el .exe fallaba porque Unity no empaquetaba el shader
        return new Material(Resources.Load<Material>("Locales/BaseUnlit")){color=color};
    }

    void PrepararAcceso()
    {
        var fachada=GameObject.Find("Building_Factory (12)");
        if(fachada!=null)
        {
            var rayo=new Ray(new Vector3(324,1.1f,95.59f),Vector3.right);
            float distancia=35;
            foreach(var colision in fachada.GetComponentsInChildren<Collider>())
                if(colision.Raycast(rayo,out var hit,distancia) && Vector3.Dot(hit.normal,Vector3.left)>.5f)
                {
                    distancia=hit.distance;
                    puertaFabrica=new Vector3(hit.point.x-1.1f,.22f,hit.point.z);
                }
        }
        var acceso=DatosVisuales("Acceso a operaciones de la fábrica",transform);
        acceso.position=puertaFabrica+Vector3.right*.8f;
        acceso.rotation=Quaternion.LookRotation(Vector3.left);
        Caja(acceso,"Puerta industrial",new(0,1.26f,0),new(1.75f,2.52f,.14f),metal,false);
        for(int i=0;i<3;i++)
            Caja(acceso,"Banda de acceso",new(0,.48f+i*.72f,.081f),new(1.55f,.065f,.018f),detalle,false);
    }

    static Transform DatosVisuales(string nombre,Transform padre)
    {
        var raiz=new GameObject(nombre).transform;
        raiz.SetParent(padre,false);
        return raiz;
    }

    void ConstruirBanco(Transform raiz)
    {
        Caja(raiz,"Suelo del corredor",new(0,-.15f,28.45f),new(18,.3f,45.1f),suelo);
        Caja(raiz,"Techo alto",new(0,5.1f,28.5f),new(18,.2f,45f),muro);
        Caja(raiz,"Cierre superior del vestíbulo",new(0,4.04f,6f),new(18.25f,2.16f,.28f),muro);
        for(int lado=-1;lado<=1;lado+=2)
        {
            Caja(raiz,"Retorno lateral del vestíbulo",new(lado*6.80f,1.50f,6f),new(4.65f,3.05f,.28f),muro);
            Caja(raiz,"Muro exterior",new(lado*9,2.5f,28.5f),new(.25f,5f,45f),muro);
            for(int i=0;i<7;i++)
            {
                float z=8+i*6;
                Caja(raiz,"Columna",new(lado*7.7f,2.4f,z),new(.6f,4.8f,.65f),muro);
                Caja(raiz,"Moldura",new(lado*7.7f,3.8f,z),new(.73f,.2f,.77f),detalle,false);
            }
        }
        Caja(raiz,"Cierre del fondo",new(0,2.5f,50.7f),new(18,5f,.2f),muro);
        for(int i=0;i<4;i++)
        {
            float z=9+11*i;
            Caja(raiz,"Franja de suelo",new(0,.008f,z),new(16,.015f,.16f),detalle,false);
            Luz(raiz,new Vector3(0,4.4f,z),new Color(1,.85f,.65f),13);
        }
        Tabique(raiz,22);
        Tabique(raiz,36);
        Caja(raiz,"Mesa de archivo",new(-6,.53f,12),new(2,1.06f,1.15f),metal);
        carpetaArchivo = new GameObject("Carpeta del archivo").transform;
        carpetaArchivo.SetParent(raiz,false);
        carpetaArchivo.localPosition = PuestosBanco[0] + Vector3.up * 1.064f;
        Caja(carpetaArchivo,"Cubierta inferior",new(0,.01f,0),new(.35f,.020f,.263f),detalle,false);
        Caja(carpetaArchivo,"Canto de las hojas",new(0,.026f,0),new(.32f,.012f,.238f),muro,false);
        Caja(carpetaArchivo,"Cubierta superior",new(0,.037f,0),new(.35f,.010f,.263f),detalle,false);
        Caja(carpetaArchivo,"Etiqueta",new(.045f,.043f,.035f),new(.17f,.003f,.073f),muro,false);
        Caja(raiz,"Puesto de símbolos",new(6,.59f,26),new(1.25f,1.18f,.9f),metal);
        panelCamara=Caja(raiz,"Puerta de cámara",new(0,1.83f,36),new(3.15f,3.66f,.43f),metal);
        for(int i=0;i<4;i++)
            Caja(panelCamara,"Nervio",new(-.33f+i*.22f,.02f,-.56f),new(.055f,.83f,.1f),detalle,false);
        for(int lado=-1;lado<=1;lado+=2)
            for(int i=0;i<4;i++) Caja(raiz,"Cajón de cámara",new(lado*5,1,40+i*2.5f),new(1.5f,2f,1.2f),metal);
        Caja(raiz,"Mesa de cámara",new(0,.43f,43),new(2,.86f,1),metal);
        maletin=DatosVisuales("Bolsa de la cámara",raiz);
        maletin.localPosition=new Vector3(0,.86f,43);
        Caja(maletin,"Carga",new(0,.16f,0),new(.73f,.32f,.47f),detalle,false);
        Caja(maletin,"Asa",new(0,.35f,0),new(.33f,.07f,.08f),metal,false);
        maletin.gameObject.SetActive(false);
        ConstruirSeguridadBanco(raiz);
    }

    void ConstruirSeguridadBanco(Transform raiz)
    {
        for(int i=0;i<Sistemas.Length;i++)
        {
            Vector3 punto=ControlesBanco[i];
            Caja(raiz,"Puesto · "+Sistemas[i],punto+Vector3.up*.50f,new(.70f,1f,.51f),metal);
            var luz=indicadorBanco[i]=new Material(alarmaBanco);
            Caja(raiz,"Estado · "+Sistemas[i],punto+new Vector3(0,1.04f,-.11f),new(.40f,.078f,.026f),luz,false);
        }
        foreach(float z in new[]{9f,15f,27f,39f})
        {
            int lado=camarasBanco.Count%2==0?-1:1;
            var soporte=DatosVisuales("Cámara de seguridad",raiz);
            soporte.localPosition=new Vector3(lado*7.35f,3.95f,z);
            var ojo=Caja(soporte,"Carcasa",Vector3.zero,new(.30f,.24f,.54f),metal,false);
            Caja(ojo,"Lente",new(0,0,.55f),new(.63f,.61f,.12f),muro,false);
            pilotosBanco.Add(Caja(ojo,"Piloto",new(.27f,.36f,.56f),new(.15f,.13f,.1f),alarmaBanco,false).gameObject);
            camarasBanco.Add(soporte);
        }
        sensoresBanco=DatosVisuales("Sensores del corredor",raiz);
        sensoresBanco.localPosition=new Vector3(0,0,20.35f);
        for(int i=-4;i<=4;i++)
        {
            Caja(sensoresBanco,"Sensor de suelo",new(i*.73f,.033f,0),new(.29f,.045f,.29f),metal,false);
            Caja(sensoresBanco,"Indicador del sensor",new(i*.73f,.061f,0),new(.14f,.022f,.14f),alarmaBanco,false);
        }
        rayosBanco=DatosVisuales("Barrera de rayos",raiz);
        rayosBanco.localPosition=new Vector3(0,0,22.17f);
        var barrera=rayosBanco.gameObject.AddComponent<BoxCollider>();
        barrera.center=new Vector3(0,2.5f,0);
        barrera.size=new Vector3(3.55f,5f,.21f);
        compuertaAlarma=DatosVisuales("Reja de alarma",raiz);
        compuertaAlarma.localPosition=new Vector3(0,0,22.52f);
        var bloqueo=compuertaAlarma.gameObject.AddComponent<BoxCollider>();
        bloqueo.center=new Vector3(0,2.5f,0);
        bloqueo.size=new Vector3(3.55f,5f,.28f);
        for(int i=-5;i<=5;i++)
            Caja(compuertaAlarma,"Barrote",new(i*.315f,2.5f,0),new(.093f,5f,.12f),metal,false);
        Caja(compuertaAlarma,"Piloto de cierre",new(0,2.63f,-.09f),new(.94f,.11f,.06f),alarmaBanco,false);
        compuertaAlarma.gameObject.SetActive(false);
        for(int i=0;i<6;i++)
        {
            float altura=.23f+i*.445f;
            Caja(rayosBanco,"Rayo",new(0,altura,0),new(3.42f,.023f,.026f),alarmaBanco,false);
            for(int lado=-1;lado<=1;lado+=2)
                Caja(rayosBanco,"Emisor",new(lado*1.63f,altura,.025f),new(.12f,.10f,.11f),metal,false);
        }
    }

    bool SistemaApagado(int indice,int etapaGolpe) => etapaGolpe>=2 ||
        progreso.EstadoMision(GranGolpe)=="completada" ||
        progreso.Flag("golpe-sistema-apagado-"+indice);

    int SiguienteSistema(int etapaGolpe)
    {
        for(int i=0;i<Sistemas.Length;i++) if(!SistemaApagado(i,etapaGolpe)) return i;
        return -1;
    }

    void ActualizarSeguridad(int etapaGolpe,bool enBanco,Vector3 posicion)
    {
        for(int i=0;i<Sistemas.Length;i++) indicadorBanco[i].color=
            SistemaApagado(i,etapaGolpe)?seguroBanco.color:alarmaBanco.color;
        rayosBanco.gameObject.SetActive(!SistemaApagado(2,etapaGolpe));
        sensoresBanco.gameObject.SetActive(!SistemaApagado(1,etapaGolpe));
        for(int i=0;i<camarasBanco.Count;i++)
        {
            var camara=camarasBanco[i];
            pilotosBanco[i].SetActive(!SistemaApagado(0,etapaGolpe));
            if(!SistemaApagado(0,etapaGolpe))
                camara.localRotation=Quaternion.Euler(24,(i%2==0?70:-70)+Mathf.Sin(Time.time*1.2f+i)*35,0);
        }
        if(!enBanco || etapaGolpe!=1 || Time.time<avisoBancoHasta || IntroduccionCiudad.EnHistoriaDirigida)
        {
            exposicionCamaras=0;
            return;
        }
        float z=posicion.z-banco.z;
        bool viendo=false;
        if(!SistemaApagado(0,etapaGolpe))
            foreach(var camara in camarasBanco)
            {
                Vector3 objetivo=posicion+Vector3.up*.22f;
                Vector3 delta=objetivo-camara.position;
                if(delta.sqrMagnitude>85f || Vector3.Dot(camara.forward,delta.normalized)<.78f) continue;
                if(!Physics.Linecast(camara.position,objetivo,out var hit,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(jugador.transform))
                { viendo=true; break; }
            }
        exposicionCamaras=Mathf.MoveTowards(exposicionCamaras,viendo?2f:0f,Time.deltaTime*(viendo?1f:2.6f));
        bool detectado=(!SistemaApagado(1,etapaGolpe) && z>19.75f && z<21.55f) ||
            (!SistemaApagado(2,etapaGolpe) && z>21.78f && z<22.92f) || exposicionCamaras>=1.65f;
        if(!detectado && viendo && exposicionCamaras>.3f) Aviso("Cámara detectándote.");
        if(!detectado) return;
        ActivarAlarmaBanco();
    }

    void ActivarAlarmaBanco()
    {
        if(alarmaInterior || Time.time<avisoBancoHasta) return;
        alarmaInterior=true;
        cierreActivado=jugador.transform.position.z<banco.z+21.65f;
        compuertaAlarma.gameObject.SetActive(cierreActivado);
        exposicionCamaras=exposicionGuardias=0;
        refuerzosEn=Time.time+1.6f;
        SeguridadCiudad.Incidente(4,LocalesCiudad.PuntoLocal(3));
        Aviso("¡Alarma! La policía está entrando al banco.");
    }

    void PersonalBanco(bool dentro,bool atraco,Vector3 jugadorPunto)
    {
        if(!dentro || IntroduccionCiudad.EnHistoriaDirigida)
        {
            if(alarmaInterior) SeguridadCiudad.ConfirmarAlarma();
            alarmaInterior=false;
            cierreActivado=false;
            compuertaAlarma.gameObject.SetActive(false);
            contactoBanco=exposicionGuardias=0;
            RetirarPersonal(respuestaBanco);
            RetirarPersonal(guardiasBanco);
            return;
        }
        bool relevo=Progreso.EnHorario(progreso.FechaMundo.Hour*60+progreso.FechaMundo.Minute,1260,1320);
        if(relevo) RetirarPersonal(guardiasBanco);
        else if(guardiasBanco.Count==0 && Time.time>=avisoBancoHasta)
            foreach(var punto in RondasBanco)
            {
                var guardia=SeguridadCiudad.CrearPersonalBanco(banco+punto,transform);
                if(guardia!=null) guardiasBanco.Add(guardia);
            }
        bool zonaRestringida=atraco && jugadorPunto.z>banco.z+8f;
        bool observado=false;
        for(int i=0;i<guardiasBanco.Count;i++)
        {
            var guardia=guardiasBanco[i];
            if(guardia==null) continue;
            var ronda=RondasBanco[i];
            Vector3 destino=banco+ronda+Vector3.forward*(Mathf.Sin(Time.time*.55f+i)*1.36f);
            MoverPersonal(guardia,destino,1.55f);
            observado|=zonaRestringida && VeAlJugador(guardia.transform,jugadorPunto,6.4f,true);
        }
        exposicionGuardias=Mathf.MoveTowards(exposicionGuardias,observado?2.2f:0,
            Time.deltaTime*(observado?1f:2.5f));
        if(exposicionGuardias>1.85f) ActivarAlarmaBanco();
        if(!alarmaInterior) return;
        SeguridadCiudad.ConfirmarAlarma();
        if(Time.time>=refuerzosEn && respuestaBanco.Count==0)
            for(int i=0;i<3;i++)
            {
                var actor=SeguridadCiudad.CrearPersonalBanco(banco+new Vector3(-4.15f+i*4.15f,0,6.7f),transform);
                if(actor!=null) respuestaBanco.Add(actor);
            }
        bool alAlcance=false;
        foreach(var actor in respuestaBanco)
        {
            if(actor==null) continue;
            var posicion=actor.transform.position;
            Vector3 destino=new Vector3(jugadorPunto.x,banco.y,jugadorPunto.z);
            if(posicion.z<banco.z+21.1f && destino.z>banco.z+20.2f)
                destino.z=banco.z+20.2f;
            if(Mathf.Abs(destino.x-banco.x)>3.8f)
                destino.x=banco.x+Mathf.Sign(destino.x-banco.x)*3.8f;
            MoverPersonal(actor,destino,4.25f);
            alAlcance|=VeAlJugador(actor.transform,jugadorPunto,2.4f,false);
        }
        contactoBanco=alAlcance ? contactoBanco+Time.deltaTime : 0;
        if(contactoBanco>=.9f)
        {
            alarmaInterior=false;
            cierreActivado=false;
            compuertaAlarma.gameObject.SetActive(false);
            contactoBanco=0;
            avisoBancoHasta=Time.time+6f;
            RetirarPersonal(respuestaBanco);
            RetirarPersonal(guardiasBanco);
            SeguridadCiudad.DetencionEnBanco();
            if(puzzle) CerrarPuzzle();
            Mover(banco+new Vector3(0,1.06f,-3.9f),0);
            Aviso("Te han detenido y devuelto al vestíbulo.");
        }
    }

    static void RetirarPersonal(List<Animator> personal)
    {
        foreach(var actor in personal) if(actor!=null) Destroy(actor.gameObject);
        personal.Clear();
    }

    static void MoverPersonal(Animator actor,Vector3 destino,float velocidad)
    {
        var raiz=actor.transform;
        Vector3 delta=destino-raiz.position;
        if(delta.sqrMagnitude>.03f)
        {
            Vector3 siguiente=Vector3.MoveTowards(raiz.position,destino,velocidad*Time.deltaTime);
            if(!Physics.Linecast(raiz.position+Vector3.up*.8f,siguiente+Vector3.up*.8f,
                out _,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                raiz.position=siguiente;
            raiz.rotation=Quaternion.RotateTowards(raiz.rotation,Quaternion.LookRotation(delta),225*Time.deltaTime);
        }
        actor.SetFloat("Speed",delta.sqrMagnitude>.10f?velocidad:0,.12f,Time.deltaTime);
    }

    bool VeAlJugador(Transform desde,Vector3 objetivo,float distancia,bool angulo)
    {
        Vector3 origen=desde.position+Vector3.up*1.42f;
        Vector3 delta=objetivo-origen;
        if(delta.sqrMagnitude>distancia*distancia || (angulo && Vector3.Dot(desde.forward,delta.normalized)<.68f)) return false;
        return !Physics.Linecast(origen,objetivo,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(jugador.transform);
    }

    void Tabique(Transform raiz,float z)
    {
        for(int lado=-1;lado<=1;lado+=2)
            Caja(raiz,"Tabique",new(lado*5.35f,2.5f,z),new(7.3f,5f,.30f),muro);
    }

    void ConstruirFabrica()
    {
        var fabrica=DatosVisuales("Fábrica · Patio de operaciones",transform);
        fabrica.position=Fabrica;
        Caja(fabrica,"Suelo",new(0,-.15f,15),new(20,.3f,42),suelo);
        Caja(fabrica,"Techo",new(0,4.5f,15),new(20,.2f,42),muro);
        for(int lado=-1;lado<=1;lado+=2)
        {
            Caja(fabrica,"Muro lateral",new(lado*10,2.2f,15),new(.2f,4.4f,42),muro);
            Caja(fabrica,"Testero",new(0,2.2f,15+lado*21f),new(20,4.4f,.22f),muro);
            for(int i=0;i<4;i++)
            {
                Caja(fabrica,"Pila de cajones",new(lado*8,.68f,5+i*7),new(1.9f,1.35f,2.1f),metal);
                Caja(fabrica,"Franja industrial",new(lado*6,.01f,5+i*7),new(.14f,.02f,2.4f),detalle,false);
            }
        }
        foreach(Vector3 punto in PuestosFabrica)
        {
            Caja(fabrica,"Estación de trabajo",punto+Vector3.up*.56f,new(1.47f,1.12f,.91f),metal);
            Luz(fabrica,punto+Vector3.up*3.9f,new Color(.72f,.87f,1),12);
        }
        cargaFabrica=DatosVisuales("Carga que recuperar",fabrica);
        Caja(cargaFabrica,"Maletín",new(0,.19f,0),new(.62f,.38f,.43f),detalle,false);
        Caja(cargaFabrica,"Asa",new(0,.41f,0),new(.28f,.07f,.08f),metal,false);
        cargaFabrica.gameObject.SetActive(false);
        Caja(fabrica,"Salida del patio",new(0,1,-5.75f),new(1.85f,2f,.15f),detalle,false);
    }

    static Transform Caja(Transform padre,string nombre,Vector3 punto,Vector3 tamaño,Material material,bool solida=true)
    {
        var pieza=GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name=nombre;
        pieza.transform.SetParent(padre,false);
        pieza.transform.localPosition=punto;
        pieza.transform.localScale=tamaño;
        pieza.GetComponent<Collider>().enabled=solida;
        pieza.GetComponent<Renderer>().sharedMaterial=material;
        return pieza.transform;
    }

    static void Luz(Transform padre,Vector3 punto,Color color,float alcance)
    {
        var go=new GameObject("Luz de sala",typeof(Light));
        go.transform.SetParent(padre,false);
        go.transform.localPosition=punto;
        var luz=go.GetComponent<Light>();
        luz.color=color;
        luz.range=alcance;
        luz.intensity=7;
    }

    public static bool DentroBanco(Vector3 p) =>
        actual!=null && Mathf.Abs(p.y-actual.banco.y)<4f && Mathf.Abs(p.x-actual.banco.x)<9.5f
        && p.z>=actual.banco.z-6 && p.z<actual.banco.z+51;

    public static bool EnFabrica(Vector3 p) =>
        p.y>-30f && p.y<-25f && Mathf.Abs(p.x-Fabrica.x)<10 && p.z>=Fabrica.z-6 && p.z<Fabrica.z+36;

    public static Vector3 MapaFabrica => actual!=null ? actual.puertaFabrica : AccesoFabrica;

    void Update()
    {
        if(jugador==null) return;
        if(activa!=null && progreso.EstadoMision(activa.id)!="activa") BuscarActiva();
        if (puzzle && misionPuzzle != activa?.id) CerrarPuzzle();
        Vector3 posicion=jugador.transform.position;
        interiorFabrica=EnFabrica(posicion);
        int etapa=activa!=null ? Etapa(activa) : -1;
        bool golpe=activa?.id==GranGolpe;
        bool enBanco=DentroBanco(posicion);
        carpetaArchivo.gameObject.SetActive(golpe && etapa==1 && !EscenaServicio.EnCurso);
        ActualizarSeguridad(golpe?etapa:-1,enBanco,posicion);
        PersonalBanco(enBanco,golpe && etapa>=1 && etapa<=3,posicion);
        if(golpe && etapa==4 && bancoAnterior && !enBanco && !siguiendo) IniciarPersecucion(4);
        bancoAnterior=enBanco;
        float apertura=etapa>=3 && golpe ? 3.5f : 0;
        panelCamara.localPosition=Vector3.MoveTowards(panelCamara.localPosition,new Vector3(apertura,1.83f,36),2.7f*Time.deltaTime);
        maletin.gameObject.SetActive(golpe && etapa==3);
        cargaFabrica.gameObject.SetActive(!golpe && etapa==3);
        if(!golpe && etapa==3) cargaFabrica.position=Ubicacion(etapa,false)+Vector3.up*1.12f;
        ActualizarEquipo(golpe && DentroBanco(posicion) && etapa>=0 && etapa<=4);
        estado=null;
        var kb=Keyboard.current;
        if(kb==null || PausaJuego.Activa || TransicionEscena.EnCurso || IntroduccionCiudad.EnCinematica) return;
        if(puzzle)
        {
            if (kb.escapeKey.wasPressedThisFrame) CerrarPuzzle();
            return;
        }
        if(!jugador.enabled || jugador.MovilEnUso || jugador.InventarioEnUso || jugador.EnInteraccionMascara
            || Cursor.lockState!=CursorLockMode.Locked) return;
        if(interiorFabrica && Cerca(Fabrica+Vector3.back*5.65f))
        {
            estado="E · Salir de la fábrica";
            if(kb.eKey.wasPressedThisFrame)
            {
                Mover(puertaFabrica+new Vector3(-1,1,0),-90);
                if(activa!=null && !golpe && etapa==4) IniciarPersecucion(2);
            }
            return;
        }
        if(activa==null || etapa<0) return;
        Vector3 punto=Ubicacion(etapa,golpe);
        señal.gameObject.SetActive(etapa>0 && etapa<4 && (golpe ? DentroBanco(posicion) : interiorFabrica));
        señal.position=punto+Vector3.right*.47f;
        if(!golpe && etapa==0)
        {
            estado=Cerca(puertaFabrica)?"E · Entrar en la fábrica":null;
            if(estado!=null && kb.eKey.wasPressedThisFrame)
            {
                Mover(Fabrica+new Vector3(0,1.06f,-4.3f),0);
                Completar(0);
            }
            return;
        }
        if(golpe && etapa==0 && DentroBanco(posicion))
        {
            Completar(0);
            return;
        }
        if(etapa==4)
        {
            Persecucion(golpe,posicion,kb);
            return;
        }
        if(golpe && etapa==1 && enBanco)
        {
            int pendiente=SiguienteSistema(etapa);
            if(pendiente>=0)
            {
                Vector3 control=banco+ControlesBanco[pendiente];
                señal.gameObject.SetActive(true);
                señal.position=control+Vector3.right*.46f;
                if(Cerca(control))
                {
                    estado="E · Desactivar "+Sistemas[pendiente].ToLowerInvariant();
                    if(kb.eKey.wasPressedThisFrame)
                    {
                        if(progreso.EstadoMision(Preparativos[pendiente])!="completada")
                            Aviso("Falta la preparación de la fábrica.");
                        else
                        {
                            progreso.PonerFlag("golpe-sistema-apagado-"+pendiente,true);
                            Aviso(Sistemas[pendiente]+" fuera de servicio.");
                        }
                    }
                }
                return;
            }
        }
        if(etapa>=5 || !Cerca(punto) || (golpe ? !DentroBanco(posicion) : !interiorFabrica)) { mantener=0; return; }
        if(golpe && etapa==1)
        {
            señal.gameObject.SetActive(false);
            estado="E · Abrir la carpeta del archivo";
            if(kb.eKey.wasPressedThisFrame)
            {
                bool SigueEnArchivo()=>activa?.id==GranGolpe && Etapa(activa)==1
                    && DentroBanco(jugador.transform.position) && !alarmaInterior;
                if(SigueEnArchivo())
                    escenaArchivo.Reproducir(jugador,ojos,punto+Vector3.up*1.063f,EscenaServicio.Lugar.Archivo,
                        ()=>Completar(1),SigueEnArchivo);
            }
            return;
        }
        estado=(etapa==1?"Mantén E · ":"E · ")+activa.objetivos[etapa];
        if(etapa==1)
        {
            mantener=kb.eKey.isPressed ? mantener+Time.deltaTime : 0;
            if(mantener>=2.8f) { mantener=0; Completar(etapa); }
        }
        else if(kb.eKey.wasPressedThisFrame)
        {
            if(etapa==2) PresentarTerminal(punto,golpe);
            else Completar(etapa);
        }
    }

    bool Cerca(Vector3 punto)
    {
        var diferencia=punto+Vector3.up*.75f-ojos.transform.position;
        return diferencia.sqrMagnitude<7.1f && Vector3.Dot(ojos.transform.forward,diferencia.normalized)>.38f;
    }

    void Mover(Vector3 p,float giro)
    {
        cuerpo.enabled=false;
        jugador.transform.position=p;
        jugador.AjustarVistaLocal(giro,0);
        cuerpo.enabled=true;
    }

    int Etapa(MisionDef m)
    {
        for(int i=0;i<m.objetivos.Count;i++)
            if(!progreso.ObjetivoCompletado(m.id,i)) return i;
        return -1;
    }

    void BuscarActiva()
    {
        if(activa!=null && progreso.EstadoMision(activa.id)=="activa") return;
        activa=null;
        foreach(var m in progreso.Catalogo)
            if(!string.IsNullOrEmpty(m.tipoOperacion) && progreso.EstadoMision(m.id)=="activa") { activa=m; break; }
        if(activa==null) señal.gameObject.SetActive(false);
    }

    Vector3 Ubicacion(int etapa,bool golpe)
    {
        if(etapa==0 || etapa==4) return golpe ? LocalesCiudad.PuntoLocal(3) : puertaFabrica;
        if(etapa>=5) return LocalesCiudad.PuntoLocal(0);
        if(golpe) return banco+PuestosBanco[etapa-1];
        int variante=0;
        foreach(char letra in activa.id) variante=(variante*31+letra)%6;
        int indice=(variante/2 + (etapa-1)*(variante%2==0 ? 1 : 2))%3;
        return Fabrica+PuestosFabrica[indice];
    }

    void Persecucion(bool golpe,Vector3 posicion,Keyboard kb)
    {
        if(DentroBanco(posicion) || interiorFabrica) return;
        if(!siguiendo && (posicion-Ubicacion(4,golpe)).sqrMagnitude<65f)
        {
            estado="E · Iniciar la salida";
            if(kb.eKey.wasPressedThisFrame) IniciarPersecucion(golpe?4:2);
        }
        if(!siguiendo) return;
        if(SeguridadCiudad.HayBusqueda) { estado="Pierde a la patrulla"; return; }
        siguiendo=false;
        if(SeguridadCiudad.Detenciones!=detenciones)
        { Aviso("Te han detenido. Puedes volver a intentar la salida."); return; }
        Completar(4);
        RutaCiudad.Marcar(LocalesCiudad.PuntoLocal(0));
    }

    void IniciarPersecucion(int nivel)
    {
        siguiendo=true;
        detenciones=SeguridadCiudad.Detenciones;
        SeguridadCiudad.Incidente(nivel,jugador.transform.position);
    }

    void Completar(int etapa)
    {
        progreso.CompletarObjetivo(activa.id,etapa);
        Aviso(etapa==3?"Bolsa recogida. Sal del edificio.":"Objetivo completado.");
        if(etapa!=4) RutaCiudad.Quitar();
    }

    void PresentarTerminal(Vector3 punto, bool banco)
    {
        string id = activa.id;
        string visto = "cinematica-terminal-" + id;
        bool SigueActiva() => progreso.EstadoMision(id) == "activa"
            && activa?.id == id && Etapa(activa) == 2;
        void Continuar()
        {
            if (!SigueActiva()) return;
            progreso.PonerFlag(visto, true);
            AbrirPuzzle();
        }

        bool PuedeContinuar() => SigueActiva() && !alarmaInterior && !SeguridadCiudad.HayBusqueda;

        if (progreso.Flag(visto) || !PuedeContinuar() ||
            !escenaTerminal.Reproducir(jugador, ojos, punto, id, banco, PuedeContinuar, Continuar))
            AbrirPuzzle();
    }

    void AbrirPuzzle()
    {
        misionPuzzle = activa.id;
        secuencia=0;
        foreach(char c in activa.id) secuencia=(secuencia*31+c) & 1023;
        etapaPuzzle=0;
        mostrarClaveHasta=Time.unscaledTime+4.5f;
        jugador.BloquearParaInventario(true);
        jugador.SetCursor(false);
        puzzle=true;
    }

    void CerrarPuzzle()
    {
        puzzle=false;
        misionPuzzle = null;
        jugador.BloquearParaInventario(false);
        jugador.SetCursor(true);
    }

    void ActualizarEquipo(bool mostrar)
    {
        if(!mostrar)
        {
            foreach(var miembro in equipo) if(miembro!=null) Destroy(miembro.gameObject);
            equipo.Clear();
            return;
        }
        if(equipo.Count==0 && PoblacionCiudad.Actual!=null)
        {
            foreach(string nombre in new[]{"Aitana","Ciro"})
            {
                if(!PoblacionCiudad.Actual.BuscarVecino(nombre,out var vecino)) continue;
                var original=vecino.GetComponentInChildren<Animator>();
                if(original==null) continue;
                var actor=Instantiate(original,banco+new Vector3(equipo.Count*2-1,0,4.8f),Quaternion.identity,transform);
                actor.enabled=true;
                actor.applyRootMotion=false;
                actor.SetBool("IsGrounded",true);
                foreach(var collider in actor.GetComponentsInChildren<Collider>()) collider.enabled=false;
                equipo.Add(actor);
            }
        }
        for(int i=0;i<equipo.Count;i++)
        {
            var actor=equipo[i];
            if(actor==null) continue;
            Vector3 destino=banco+new Vector3(i==0?-.95f:.95f,0,
                Mathf.Clamp(jugador.transform.position.z-banco.z-2.7f,5,34));
            Vector3 delta=destino-actor.transform.position;
            if(delta.sqrMagnitude>.06f)
            {
                actor.transform.position=Vector3.MoveTowards(actor.transform.position,destino,3.8f*Time.deltaTime);
                actor.transform.rotation=Quaternion.RotateTowards(actor.transform.rotation,Quaternion.LookRotation(delta),150*Time.deltaTime);
            }
            actor.SetFloat("Speed",delta.sqrMagnitude>.3f?2.6f:0f,.15f,Time.deltaTime);
        }
    }

    public static bool Objetivo(string id,out Vector3 punto,out string nombre)
    {
        punto=default;
        nombre=null;
        if(actual==null || actual.activa==null || actual.activa.id!=id) return false;
        int etapa=actual.Etapa(actual.activa);
        if(etapa<0) return false;
        bool golpe=id==GranGolpe;
        punto=etapa>=5 ? LocalesCiudad.PuntoLocal(0) : golpe ? LocalesCiudad.PuntoLocal(3) : actual.puertaFabrica;
        int sistema=golpe && etapa==1 ? actual.SiguienteSistema(etapa) : -1;
        nombre=sistema>=0 ? "Desactiva "+Sistemas[sistema].ToLowerInvariant() : actual.activa.objetivos[etapa];
        return true;
    }

    public static void Mesa()
    {
        if(actual!=null) actual.DibujarMesa();
    }

    void DibujarMesa()
    {
        BuscarActiva();
        if(activa!=null)
        {
            int etapa=Etapa(activa);
            GUILayout.Label(activa.titulo);
            if(etapa>=5 && GUILayout.Button("Entregar la bolsa · "+activa.pago.ToString("N0")+" €",GUILayout.Height(35)))
            {
                progreso.CompletarObjetivo(activa.id,etapa);
                progreso.CambiarMision(activa.id,"completada");
                FinalHistoria.CambiarEtica(-10,"Golpe ilegal completado","trabajos_ilegales");
                RutaCiudad.Quitar();
                activa=null;
            }
            else if(etapa>=0) GUILayout.Label(activa.objetivos[etapa]);
            return;
        }
        var candidatas=new List<MisionDef>();
        int hechas=0, total=0;
        foreach(var m in progreso.Catalogo)
        {
            if(m.tipoOperacion!="fabrica") continue;
            total++;
            if(progreso.EstadoMision(m.id)=="completada") { hechas++; continue; }
            if(!string.IsNullOrEmpty(m.confianzaOperacion) && progreso.EstadoMision(m.confianzaOperacion)!="completada") continue;
            if(!string.IsNullOrEmpty(m.anterior) && progreso.EstadoMision(m.anterior)!="completada") continue;
            if(progreso.EstadoMision(m.id)=="nunca") candidatas.Add(m);
        }
        GUILayout.Label($"Preparación del banco · {hechas}/{total}");
        foreach(var m in candidatas)
            if(GUILayout.Button(m.titulo+" · "+m.pago.ToString("N0")+" €",GUILayout.Height(31)))
            { Aceptar(m); return; }
        if(candidatas.Count==0 && hechas<total)
            GUILayout.Label("Gana la confianza de Aitana, Ciro y Mara completando tres encargos de cada uno.");
        if(total==0 || hechas!=total || progreso.EstadoMision(GranGolpe)!="nunca") return;
        GUILayout.Label("Plan: Aitana y Ciro te acompañan. Tú llevas la ficha del archivo al panel de la galería y recoges la bolsa de la cámara.");
        GUILayout.Label("El registro de turnos señala el relevo de 21:00 a 22:00. Los sistemas automáticos siguen activos.");
        if(!InventarioJugador.TieneCategoria(CategoriaObjeto.Armas)
            || (!InventarioJugador.TieneCategoria(CategoriaObjeto.Mascaras) && !jugador.mascaraPuesta))
        {
            GUILayout.Label("Necesitas una pistola y una máscara antes de salir.");
            return;
        }
        if(GUILayout.Button("Planificar el gran golpe · 30.000 €",GUILayout.Height(35))) Aceptar(progreso.BuscarMision(GranGolpe));
    }

#if UNITY_EDITOR
    public static bool PrepararPruebaBanco()
    {
        if (actual == null || !InventarioJugador.PrepararEquipoPruebaBanco()) return false;
        var progreso = actual.progreso;
        var golpe = progreso.BuscarMision(GranGolpe);
        if (golpe == null) return false;
        progreso.PrepararProgresoPruebaBanco();
        for (int i = 0; i < golpe.objetivos.Count; i++)
            progreso.PonerFlag("mision-objetivo:" + GranGolpe + ":" + i, false);
        for (int i = 0; i < Sistemas.Length; i++)
            progreso.PonerFlag("golpe-sistema-apagado-" + i, false);
        actual.Aceptar(golpe);
        actual.Mover(actual.banco + new Vector3(0, 1.08f, -4.25f), 0);
        return true;
    }
#endif

    void Aceptar(MisionDef m)
    {
        if(m==null) return;
        activa=m;
        progreso.CambiarMision(m.id,"activa");
        RutaCiudad.Marcar(Ubicacion(0,m.id==GranGolpe));
    }

    void Aviso(string texto)
    {
        mensaje=texto;
        mensajeHasta=Time.unscaledTime+3f;
    }

    void OnGUI()
    {
        if(PausaJuego.Activa || TransicionEscena.EnCurso || IntroduccionCiudad.EnCinematica || jugador==null) return;
        float x=Screen.width*.5f;
        if(puzzle)
        {
            GUILayout.BeginArea(new Rect(x-210,Screen.height*.26f,420,240),GUI.skin.box);
            GUILayout.Label("Panel de símbolos");
            int a=secuencia%4,b=(secuencia/4+1)%4,c=(secuencia/16+2)%4,d=(secuencia/64+3)%4;
            int[] clave={a,b,c,d};
            GUILayout.Label(Time.unscaledTime<mostrarClaveHasta
                ? $"{Figuras[a]}  →  {Figuras[b]}  →  {Figuras[c]}  →  {Figuras[d]}"
                : "Repite la secuencia que viste.");
            GUILayout.Label($"Aciertos: {etapaPuzzle}/{clave.Length}");
            for(int i=0;i<Figuras.Length;i++)
                if(GUILayout.Button(Figuras[i]))
                {
                    if(i==clave[etapaPuzzle]) etapaPuzzle++;
                    else { etapaPuzzle=0; mostrarClaveHasta=Time.unscaledTime+3.5f; }
                    if(etapaPuzzle==clave.Length) { CerrarPuzzle(); Completar(2); }
                    break;
                }
            if(GUILayout.Button("Volver")) CerrarPuzzle();
            GUILayout.EndArea();
        }
        else
        {
            if(estado!=null)
            {
                float avance=-1f;
                if(mantener>0) avance=mantener/2.8f;
                EstiloWD.Indicacion(estado,1f,avance);
            }
            if(Time.unscaledTime<mensajeHasta) EstiloWD.MensajeCorto(mensaje);
        }
    }

    void OnDestroy()
    {
        if(actual==this) actual=null;
        RetirarPersonal(respuestaBanco);
        RetirarPersonal(guardiasBanco);
        Destroy(muro);
        Destroy(suelo);
        Destroy(metal);
        Destroy(detalle);
        Destroy(alarmaBanco);
        Destroy(seguroBanco);
        foreach(var material in indicadorBanco) Destroy(material);
    }

    void OnDisable()
    {
        if (escenaTerminal != null) escenaTerminal.Cancelar();
        if (puzzle && jugador != null) CerrarPuzzle();
    }
}
