using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TrabajosCiudad : MonoBehaviour
{
    [SerializeField] CamaraPrimeraPersona jugador;
    static readonly (string nombre,Vector3 punto)[] puestos =
    {
        ("Acera de El Cruce",new(46,.22f,68.3f)),
        ("Barrio residencial",new(68.3f,.22f,15f)),
        ("Avenida del este",new(111.6f,.22f,42f)),
        ("Paseo del norte",new(83,.22f,231.5f)),
        ("Cruce de las casas",new(128.4f,.22f,216f)),
        ("Avenida del oeste",new(-108.4f,.22f,76f)),
        ("Paseo de la residencia",new(-171.6f,.22f,76f)),
        ("Acceso del taller",new(328.4f,.22f,43f)),
        ("Parada de la fábrica",new(328.4f,.22f,79f)),
        ("Acera de los almacenes",new(411.6f,.22f,-66f)),
        ("Paseo de las ventanas",new(231.6f,.22f,216f)),
        ("Avenida del sur",new(82,.22f,8.35f))
    };
    static TrabajosCiudad actual;
    Progreso progreso;
    Camera ojos;
    MisionDef trabajo;
    int etapa;
    Transform objeto, carga;
    readonly Dictionary<int,Transform> instalados=new();
    Material madera, metal, cinta;
    float avance;
    bool cerca;

    public static bool Disponible => actual!=null;
    public static bool EsTrabajo(MisionDef m) => m!=null && m.puestosTrabajo?.Count>0;
    public static bool HayTrabajo => actual!=null && actual.trabajo!=null;

    void Start()
    {
        actual=this;
        progreso=Progreso.Instancia;
        ojos=jugador.cameraHolder.GetComponentInChildren<Camera>();
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        madera=new Material(shader){color=new Color(.44f,.27f,.135f)};
        metal=new Material(shader){color=new Color(.21f,.31f,.35f)};
        cinta=new Material(shader){color=new Color(.94f,.59f,.23f)};
        foreach(var m in progreso.Catalogo)
            if(EsTrabajo(m) && progreso.EstadoMision(m.id)=="completada") Instalar(m);
        trabajo=progreso.MisionesConEstado("activa").Find(EsTrabajo);
        PrepararEtapa();
    }

    public static bool Aceptar(MisionDef m)
    {
        if(!Disponible || HayTrabajo || !EsTrabajo(m) || actual.progreso.EstadoMision(m.id)!="nunca") return false;
        actual.progreso.CambiarMision(m.id,"activa");
        actual.trabajo=m;
        actual.PrepararEtapa();
        return true;
    }

    public static bool Objetivo(string id,out Vector3 punto,out string texto)
    {
        punto=default;
        texto=null;
        if(actual==null || actual.trabajo==null || actual.trabajo.id!=id || actual.objeto==null) return false;
        punto=actual.objeto.position;
        texto=actual.trabajo.objetivos[actual.etapa];
        return true;
    }

    void PrepararEtapa()
    {
        if(objeto!=null) Destroy(objeto.gameObject);
        if(carga!=null) Destroy(carga.gameObject);
        objeto=carga=null;
        avance=0;
        if(trabajo==null) return;
        etapa=0;
        while(etapa<trabajo.puestosTrabajo.Count && progreso.ObjetivoCompletado(trabajo.id,etapa)) etapa++;
        if(etapa>=trabajo.puestosTrabajo.Count)
        {
            progreso.CambiarMision(trabajo.id,"completada");
            FinalHistoria.CambiarEtica(2,"Trabajo legal completado","trabajos_legales");
            Instalar(trabajo);
            trabajo=null;
            return;
        }
        bool recoger=etapa==0;
        objeto=Modelo(recoger ? "Carga del trabajo" : "Puesto de trabajo",transform,recoger,trabajo.claseTrabajo);
        objeto.position=puestos[trabajo.puestosTrabajo[etapa]].punto;
        if(!recoger)
        {
            carga=Modelo("Carga transportada",jugador.transform,true,trabajo.claseTrabajo);
            carga.localPosition=new Vector3(0,.03f,.64f);
            carga.localScale=Vector3.one*.72f;
        }
    }

    void Update()
    {
        cerca=false;
        if(trabajo==null || objeto==null || ojos==null) return;
        var kb=Keyboard.current;
        bool puede=kb!=null && jugador.enabled && !jugador.EnEscenaDirigida && !jugador.MovilEnUso && !jugador.InventarioEnUso
            && !jugador.EnInteraccionMascara && !TransicionEscena.EnCurso && !PausaJuego.Activa;
        if(carga!=null) carga.gameObject.SetActive(puede);
        if(!puede) { avance=0; return; }
        Vector3 diferencia=objeto.position+Vector3.up*.38f-ojos.transform.position;
        cerca=diferencia.sqrMagnitude < 7.3f && Vector3.Dot(ojos.transform.forward,diferencia.normalized)>.52f;
        if(!cerca) { avance=0; return; }
        if(etapa==0 || trabajo.claseTrabajo=="reparto")
        {
            if(kb.eKey.wasPressedThisFrame) CompletarEtapa();
            return;
        }
        avance=kb.eKey.isPressed ? avance+Time.deltaTime : 0;
        var pieza=objeto.Find("Panel");
        if(pieza!=null) pieza.localPosition=new Vector3(0,Mathf.Lerp(.93f,.72f,Mathf.Clamp01(avance/DuracionTarea())),0);
        if(avance>=DuracionTarea()) CompletarEtapa();
    }

    float DuracionTarea() => trabajo.claseTrabajo=="montaje" ? 3.4f : trabajo.claseTrabajo=="reparacion" ? 2.6f : 1.8f;

    void CompletarEtapa()
    {
        string id=trabajo.id;
        progreso.CompletarObjetivo(id,etapa);
        PrepararEtapa();
        if(trabajo==null) RutaCiudad.Quitar();
        else if(Objetivo(id,out var destino,out _)) RutaCiudad.Marcar(destino);
    }

    void Instalar(MisionDef m)
    {
        if(m.claseTrabajo!="montaje" && m.claseTrabajo!="reparacion") return;
        int puesto=m.puestosTrabajo[m.puestosTrabajo.Count-1];
        if(instalados.TryGetValue(puesto,out var anterior) && anterior!=null) Destroy(anterior.gameObject);
        Transform producto;
        if(m.claseTrabajo=="montaje")
        {
            producto=new GameObject(m.titulo).transform;
            producto.SetParent(transform,false);
            if(m.titulo.StartsWith("Banco"))
            {
                Caja(producto,"Asiento",new(0,.47f,0),new(1.25f,.1f,.43f),madera);
                Caja(producto,"Respaldo",new(0,.70f,.18f),new(1.25f,.27f,.09f),madera);
                Caja(producto,"Apoyo izquierdo",new(-.48f,.22f,0),new(.09f,.44f,.35f),metal);
                Caja(producto,"Apoyo derecho",new(.48f,.22f,0),new(.09f,.44f,.35f),metal);
            }
            else if(m.titulo.StartsWith("Estante"))
            {
                for(int i=0;i<3;i++) Caja(producto,"Repisa",new(0,.13f+i*.34f,0),new(1.02f,.07f,.40f),madera);
                for(int lado=-1;lado<=1;lado+=2)
                    Caja(producto,"Soporte",new(lado*.46f,.53f,0),new(.07f,1.06f,.44f),metal);
            }
            else
            {
                for(int lado=-1;lado<=1;lado+=2)
                    Caja(producto,"Pilar",new(lado*.31f,.42f,0),new(.085f,.86f,.085f),metal);
                Caja(producto,"Panel instalado",new(0,.59f,0),new(.77f,.31f,.085f),
                    m.titulo.StartsWith("Valla")?madera:cinta);
            }
        }
        else producto=Modelo(m.titulo,transform,false,m.claseTrabajo);
        producto.position=puestos[puesto].punto;
        var indicador=producto.Find("Identificación");
        if(indicador!=null) indicador.gameObject.SetActive(false);
        instalados[puesto]=producto;
    }

    Transform Modelo(string nombre,Transform padre,bool portatil,string clase)
    {
        var raiz=new GameObject(nombre).transform;
        raiz.SetParent(padre,false);
        if(portatil)
        {
            Caja(raiz,"Cuerpo",new(0,.21f,0),new(.48f,.42f,.36f),clase=="reparacion"?metal:madera);
            Caja(raiz,"Borde",new(0,.43f,0),new(.51f,.05f,.39f),metal);
            Caja(raiz,"Identificación",new(0,.28f,-.187f),new(.18f,.095f,.015f),cinta);
        }
        else
        {
            Caja(raiz,"Base",new(0,.08f,0),new(.62f,.16f,.51f),metal);
            Caja(raiz,"Estructura",new(0,.39f,0),new(.46f,.62f,.42f),clase=="montaje"?madera:metal);
            Caja(raiz,"Panel",new(0,.72f,0),new(.57f,.12f,.51f),metal);
            Caja(raiz,"Identificación",new(0,.51f,-.22f),new(.16f,.15f,.035f),cinta);
        }
        return raiz;
    }

    static void Caja(Transform raiz,string nombre,Vector3 posicion,Vector3 escala,Material material)
    {
        var caja=GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name=nombre;
        caja.transform.SetParent(raiz,false);
        caja.transform.localPosition=posicion;
        caja.transform.localScale=escala;
        caja.GetComponent<Collider>().enabled=false;
        caja.GetComponent<Renderer>().sharedMaterial=material;
    }

    void OnGUI()
    {
        if(!cerca || trabajo==null || IntroduccionCiudad.EnCinematica) return;
        string texto=(etapa==0 || trabajo.claseTrabajo=="reparto" ? "E · " : "Mantén E · ")+trabajo.objetivos[etapa];
        float fraccion=-1f;
        if(avance>0) fraccion=avance/DuracionTarea();
        EstiloWD.Indicacion(texto,1f,fraccion);
    }

    void OnDestroy()
    {
        if(actual==this) actual=null;
        Destroy(madera);
        Destroy(metal);
        Destroy(cinta);
    }
}
