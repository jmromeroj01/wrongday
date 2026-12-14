using UnityEngine;

[DefaultExecutionOrder(40)]
public sealed class TraficoCiudad : MonoBehaviour
{
    [SerializeField] GameObject[] modelos;
    [SerializeField] GameObject modeloConductor;
    [SerializeField] RuntimeAnimatorController animaciones;
    const float Radio = 4.5f;
    static readonly Vector3[][] Circuitos =
    {
        new[] { P(3.4f,3.4f),P(116.6f,3.4f),P(116.6f,56.6f),P(3.4f,56.6f) },
        new[] { P(3.4f,63.4f),P(116.6f,63.4f),P(116.6f,116.6f),P(3.4f,116.6f) },
        Manzana(240,120,320,240), Manzana(240,240,320,320),
        Manzana(120,320,240,400), Manzana(240,320,320,400),
        Manzana(0,240,120,320)
    };

    static Vector3[] Manzana(float oeste,float sur,float este,float norte)
    {
        const float carril=3.4f;
        return new[] {P(oeste+carril,sur+carril),P(este-carril,sur+carril),
            P(este-carril,norte-carril),P(oeste+carril,norte-carril)};
    }

    sealed class Vehiculo
    {
        public Rigidbody cuerpo;
        public Vector3[] ruta;
        public float distancia;
        public float velocidad;
        public float maximo;
    }

    Vehiculo[] coches;
    static TraficoCiudad actual;

    // Modelo de coche para la persecución de la campaña (el mismo que usa el tráfico)
    public static GameObject ModeloCoche(int indice)
    {
        if (actual == null || actual.modelos == null || actual.modelos.Length == 0) return null;
        return actual.modelos[indice % actual.modelos.Length];
    }

    void Awake() { actual = this; }
    readonly Collider[] obstaculos = new Collider[24];
    static Vector3 P(float x,float z) => new(x,.08f,z);

    void Start()
    {
        var conduccion=ConduccionCiudad.Activa;
        if (!conduccion || modelos==null || modelos.Length==0) return;
        coches = new Vehiculo[Circuitos.Length*3];
        for (int i=0;i<coches.Length;i++)
        {
            var modelo=modelos[i%modelos.Length];
            if (!modelo) continue;
            var go = Instantiate(modelo,transform);
            go.name = "Tráfico · "+modelo.name;
            var cuerpo = go.GetComponent<Rigidbody>();
            if (cuerpo == null) cuerpo=go.AddComponent<Rigidbody>();
            cuerpo.isKinematic=true;
            cuerpo.useGravity=false;
            cuerpo.interpolation=RigidbodyInterpolation.Interpolate;
            if (!go.TryGetComponent<Collider>(out _))
            {
                var caja=go.AddComponent<BoxCollider>();
                caja.center=new Vector3(0,.75f,0);
                caja.size=new Vector3(1.9f,1.5f,4.2f);
            }
            var coche = new Vehiculo { cuerpo=cuerpo,ruta=Circuitos[i%Circuitos.Length],
                distancia=(i/Circuitos.Length)*87f+(i%Circuitos.Length)*11f+12f,maximo=7f+i%3*.65f };
            coches[i]=coche;
            LucesCoche.Encender(go,false);
            Pose(coche,coche.distancia,out var p,out var f);
            cuerpo.position=p;
            cuerpo.rotation=Quaternion.LookRotation(f);
            int indice=i;
            var conductor = modeloConductor ? Instantiate(modeloConductor,go.transform,false) : null;
            if (conductor)
            {
                conductor.name="Conductor";
                conductor.transform.localPosition=new Vector3(-.36f,.42f,.06f);
                conductor.transform.localScale=Vector3.one*.78f;
                var rig=conductor.GetComponentInChildren<Animator>();
                if (rig && rig.isHuman)
                {
                    foreach (var pierna in new[]{HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg})
                    {
                        var muslo=rig.GetBoneTransform(pierna);
                        if (muslo) muslo.Rotate(go.transform.right,-75,Space.World);
                    }
                }
            }
            // El conductor se registra aparte: la cámara interior sólo oculta la carrocería.
            if (conductor) conductor.transform.SetParent(transform,true);
            conduccion.Registrar(go,desalojar:() =>
            {
                coches[indice]=null;
                if (!conductor) return;
                conductor.transform.SetParent(transform,true);
                Vector3 salida=go.transform.position-go.transform.right*2.15f-go.transform.forward*.7f;
                if (Physics.Raycast(salida+Vector3.up*2,Vector3.down,out var suelo,4,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) salida.y=suelo.point.y;
                conductor.transform.SetPositionAndRotation(salida,Quaternion.LookRotation(-go.transform.right));
                conductor.transform.localScale=Vector3.one;
                var rig=conductor.GetComponentInChildren<Animator>();
                if (rig && animaciones)
                {
                    rig.runtimeAnimatorController=animaciones;
                    rig.Rebind();
                    rig.SetBool("IsGrounded",true);
                }
                Destroy(conductor,20f);
            });
            if (conductor) conductor.transform.SetParent(go.transform,true);
        }
    }

    void FixedUpdate()
    {
        if (coches == null) return;
        foreach (var coche in coches)
        {
            if (coche == null) continue;
            Pose(coche,coche.distancia,out var actual,out _);
            Pose(coche,coche.distancia+5.3f,out var delante,out _);
            int n=Physics.OverlapCapsuleNonAlloc(actual+Vector3.up*.7f,delante+Vector3.up*.7f,1.15f,
                obstaculos,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            bool frenar=false;
            for (int j=0;j<n;j++)
            {
                var objeto=obstaculos[j];
                if (objeto.attachedRigidbody==coche.cuerpo) continue;
                if (objeto.GetComponentInParent<CamaraPrimeraPersona>() != null
                    || objeto.GetComponentInParent<NpcDialogo>() != null
                    || objeto.attachedRigidbody != null) { frenar=true; break; }
            }
            coche.velocidad=Mathf.MoveTowards(coche.velocidad,frenar?0:coche.maximo,Time.fixedDeltaTime*(frenar?9:2.6f));
            coche.distancia+=coche.velocidad*Time.fixedDeltaTime;
            Pose(coche,coche.distancia,out var p,out var f);
            coche.cuerpo.MovePosition(p);
            coche.cuerpo.MoveRotation(Quaternion.LookRotation(f));
        }
    }

    static void Pose(Vehiculo coche,float distancia,out Vector3 p,out Vector3 frente)
    {
        var ruta=coche.ruta;
        float perimetro=0;
        for(int i=0;i<ruta.Length;i++) perimetro+=Vector3.Distance(ruta[i],ruta[(i+1)%ruta.Length]);
        distancia=Mathf.Repeat(distancia,perimetro);
        for(int i=0;i<ruta.Length;i++)
        {
            Vector3 a=ruta[i], b=ruta[(i+1)%ruta.Length], d=(b-a).normalized;
            float largo=Vector3.Distance(a,b);
            if(distancia>largo && i<ruta.Length-1) { distancia-=largo; continue; }
            if(distancia<Radio)
            {
                var anterior=(a-ruta[(i+ruta.Length-1)%ruta.Length]).normalized;
                Curva(a-anterior*Radio,a,a+d*Radio,.5f+distancia/(2*Radio),out p,out frente);
            }
            else if(distancia>largo-Radio)
            {
                var siguiente=(ruta[(i+2)%ruta.Length]-b).normalized;
                Curva(b-d*Radio,b,b+siguiente*Radio,(distancia-(largo-Radio))/(2*Radio),out p,out frente);
            }
            else { p=a+d*distancia; frente=d; }
            return;
        }
        p=ruta[0];
        frente=Vector3.right;
    }

    static void Curva(Vector3 a,Vector3 b,Vector3 c,float t,out Vector3 p,out Vector3 frente)
    {
        var primer=Vector3.Lerp(a,b,t);
        var segundo=Vector3.Lerp(b,c,t);
        p=Vector3.Lerp(primer,segundo,t);
        frente=(segundo-primer).normalized;
    }
}
