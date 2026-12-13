using System;
using UnityEngine;

internal sealed class SecuenciaDesenlace : IDisposable
{
    public const float Duracion = 34f;
    const string Numero = "historia-numero-oculto";
    static readonly Vector3 Parada = new(329.2f,.14f,28.9f);
    static readonly Vector3 Entrega = new(336.3f,.12f,28.9f);
    static readonly Vector3 Familia = new(340.5f,.14f,29.5f);
    static readonly string[] TextosMovil =
    {
        "Zona industrial. Te esperamos junto a la fábrica.",
        "Queda un minuto. Trae la bolsa.",
        "Entra en el aparcamiento. Ya te vemos."
    };
    static readonly float[] LlegadaMensajes = { 1.3f,4.15f,7.85f };
    readonly GameObject escenario, coche, fuga;
    readonly GameObject[] trafico = new GameObject[2];
    readonly Animator[] familia, capuchas = new Animator[2];
    readonly PoseMovil[] posesFamilia;
    readonly PoseMovil[] poses = new PoseMovil[2];
    readonly Transform[] armas = new Transform[2];
    readonly GameObject[] brazos = new GameObject[2];
    readonly Transform[] manos = new Transform[2];
    readonly Transform bolsa, tapaBolsa;
    readonly Transform volante;
    readonly Camera camara;
    readonly TelefonoIntroduccion telefono;
    readonly AudioSource motor, sonido;
    readonly AudioClip tonoMotor, golpe;
    readonly Material tela, cuero, piel, papel;
    readonly bool bueno;
    readonly TipoFinal final;
    int mensajes, disparos;
    float tiempo;

    public SecuenciaDesenlace(Camera camara, GameObject modeloCoche, ConduccionCiudad conduccion,
        Animator[] reparto, Animator modeloAsaltante, TipoFinal final)
    {
        this.camara=camara;
        this.final=final;
        bueno=FinalHistoria.FamiliaASalvo(final);
        escenario=new GameObject("Desenlace · Zona industrial");
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        tela=new Material(shader) { color=new Color(.055f,.067f,.074f) };
        cuero=new Material(shader) { color=new Color(.23f,.145f,.089f) };
        piel=new Material(shader) { color=new Color(.68f,.47f,.34f) };
        papel=new Material(shader) { color=new Color(.64f,.75f,.56f) };
        // La luz del aparcamiento cambia con cada final: cálida, neutra, fría o casi apagada
        Color calida=new Color(1,.75f,.47f), fria=new Color(.55f,.71f,1);
        float fuerza=8f;
        if(final==TipoFinal.PrecioDelDinero) { calida=new Color(.92f,.86f,.74f); fuerza=6.5f; }
        else if(final==TipoFinal.EnQueTeHasConvertido) { calida=new Color(.62f,.7f,.9f); fria=new Color(.4f,.55f,1); fuerza=5.5f; }
        else if(final==TipoFinal.ContraTodoPronostico) { calida=new Color(1f,.62f,.45f); fria=new Color(.35f,.45f,1f); fuerza=7.5f; }
        else if(final==TipoFinal.DemasiadoTarde) { calida=new Color(.8f,.72f,.62f); fria=new Color(.5f,.55f,.65f); fuerza=4.5f; }
        Luz(new Vector3(332,4.1f,23),calida,13f,fuerza);
        Luz(new Vector3(340,4.9f,34),fria,13f,6.5f);
        coche=CrearCoche(modeloCoche,"Coche del protagonista");
        fuga=CrearCoche(modeloCoche,"Coche de la huida");
        fuga.transform.SetPositionAndRotation(new Vector3(338.8f,.14f,36.8f),Quaternion.LookRotation(Vector3.left));
        for(int i=0;i<trafico.Length;i++) trafico[i]=CrearCoche(modeloCoche,"Tráfico de la secuencia");
        var cabina=conduccion!=null ? conduccion.RecrearCabina(coche.transform) : null;
        if(cabina!=null)
        {
            volante=Array.Find(cabina.GetComponentsInChildren<Transform>(),p=>p.name=="Volante");
            foreach(var renderer in coche.GetComponentsInChildren<Renderer>())
                if(!renderer.transform.IsChildOf(cabina.transform)) renderer.forceRenderingOff=true;
            telefono=TelefonoIntroduccion.Montar(coche.transform);
        }
        familia=new Animator[Mathf.Min(2,reparto?.Length ?? 0)];
        posesFamilia=new PoseMovil[familia.Length];
        for(int i=0;i<familia.Length;i++)
        {
            familia[i]=Actor(reparto[i],Familia+Vector3.forward*(i-.5f)*1.18f);
            if(familia[i]==null) continue;
            if(i==0) AspectoPersonaje.Aplicar(familia[i].gameObject,"Pareja_Protagonista");   // la pareja del protagonista
            var pose=familia[i].gameObject.AddComponent<PoseMovil>();
            if(pose.Vincular(familia[i])) posesFamilia[i]=pose;
        }
        var modelos=Resources.LoadAll<ObjetoInventario>("Inventario");
        GameObject modeloArma=Array.Find(modelos,o=>o.categoria==CategoriaObjeto.Armas && !o.propPistola && o.modelo!=null)?.modelo;
        for(int i=0;i<capuchas.Length;i++)
        {
            var modelo=i==0 || reparto==null || reparto.Length==0 ? modeloAsaltante : reparto[0];
            var actor=capuchas[i]=Actor(modelo,Entrega+new Vector3(.45f+i*.85f,0,(i-.5f)*3.15f));
            if(actor==null || !actor.isHuman) continue;
            var cabeza=actor.GetBoneTransform(HumanBodyBones.Head);
            if(cabeza!=null)
            {
                var capucha=Pieza(PrimitiveType.Sphere,cabeza,"Capucha",tela);
                capucha.position=cabeza.position+Vector3.up*.085f;
                capucha.rotation=actor.transform.rotation;
                AjustarTamaño(capucha,new Vector3(.228f,.285f,.249f));
            }
            var bloque=new MaterialPropertyBlock();
            bloque.SetColor("_BaseColor",new Color(.095f,.11f,.11f));
            foreach(var render in actor.GetComponentsInChildren<SkinnedMeshRenderer>()) render.SetPropertyBlock(bloque);
            var pose=actor.gameObject.AddComponent<PoseMovil>();
            if(pose.Vincular(actor)) poses[i]=pose;
            if(modeloArma!=null)
            {
                armas[i]=UnityEngine.Object.Instantiate(modeloArma,escenario.transform).transform;
                DesactivarFisica(armas[i].gameObject);
            }
        }
        bolsa=new GameObject("Bolsa de la entrega").transform;
        bolsa.SetParent(escenario.transform,false);
        BloqueBolsa(bolsa,"Base",new Vector3(0,-.082f,0),new Vector3(.32f,.06f,.23f),cuero);
        for(int lado=-1;lado<=1;lado+=2)
        {
            BloqueBolsa(bolsa,"Lateral",new Vector3(lado*.148f,0,0),new Vector3(.025f,.18f,.23f),cuero);
            BloqueBolsa(bolsa,"Lateral",new Vector3(0,0,lado*.105f),new Vector3(.32f,.18f,.023f),cuero);
        }
        int fajos=bueno?5:1;
        for(int i=0;i<fajos;i++)
            BloqueBolsa(bolsa,"Fajo",new Vector3((i%3-1)*.087f,-.018f+(i/3)*.052f,0),
                new Vector3(.076f,.048f,.137f),papel);
        tapaBolsa=new GameObject("Tapa").transform;
        tapaBolsa.SetParent(bolsa,false);
        tapaBolsa.localPosition=new Vector3(0,.091f,.111f);
        BloqueBolsa(tapaBolsa,"Cubierta",new Vector3(0,0,-.11f),new Vector3(.323f,.026f,.236f),cuero);
        BloqueBolsa(tapaBolsa,"Asa",new Vector3(0,.035f,-.11f),new Vector3(.145f,.032f,.035f),tela);
        for(int i=0;i<brazos.Length;i++)
        {
            brazos[i]=Pieza(PrimitiveType.Capsule,escenario.transform,"Manga",tela).gameObject;
            manos[i]=Pieza(PrimitiveType.Sphere,escenario.transform,"Mano",piel);
            manos[i].localScale=new Vector3(.074f,.107f,.048f);
        }
        motor=coche.AddComponent<AudioSource>();
        tonoMotor=Sintetizar(true);
        motor.clip=tonoMotor;
        motor.loop=true;
        motor.volume=.30f;
        motor.Play();
        sonido=escenario.AddComponent<AudioSource>();
        golpe=Sintetizar(false);
        Aplicar(0);
    }

    void Luz(Vector3 punto,Color color,float alcance,float intensidad)
    {
        var lampara=new GameObject("Luz de aparcamiento",typeof(Light));
        lampara.transform.SetParent(escenario.transform,false);
        lampara.transform.position=punto;
        var luz=lampara.GetComponent<Light>();
        luz.color=color;
        luz.range=alcance;
        luz.intensity=intensidad;
    }

    static void BloqueBolsa(Transform padre,string nombre,Vector3 posicion,Vector3 escala,Material material)
    {
        var parte=Pieza(PrimitiveType.Cube,padre,nombre,material);
        parte.localPosition=posicion;
        parte.localScale=escala;
    }

    GameObject CrearCoche(GameObject modelo,string nombre)
    {
        var objeto=modelo!=null ? UnityEngine.Object.Instantiate(modelo,escenario.transform) : new GameObject(nombre);
        objeto.name=nombre;
        objeto.transform.SetParent(escenario.transform,true);
        DesactivarFisica(objeto);
        return objeto;
    }

    static void MantenerEnElSuelo(Animator[] actores)
    {
        if(actores==null) return;
        foreach(var actor in actores)
            if(actor!=null && actor.isActiveAndEnabled) actor.SetBool("IsGrounded",true);
    }

    Animator Actor(Animator modelo,Vector3 punto)
    {
        if(modelo==null) return null;
        var actor=UnityEngine.Object.Instantiate(modelo,punto,Quaternion.LookRotation(Vector3.left),escenario.transform);
        AspectoPersonaje.Restaurar(actor.gameObject);   // la plantilla puede ser una vecina
        actor.applyRootMotion=false;
        actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        actor.SetBool("IsGrounded",true);
        foreach(var r in actor.GetComponentsInChildren<Renderer>()) r.forceRenderingOff=false;
        DesactivarFisica(actor.gameObject);
        return actor;
    }

    static void DesactivarFisica(GameObject objeto)
    {
        foreach(var c in objeto.GetComponentsInChildren<Collider>()) c.enabled=false;
        foreach(var r in objeto.GetComponentsInChildren<Rigidbody>())
        { r.isKinematic=true; r.useGravity=false; }
    }

    static Transform Pieza(PrimitiveType tipo,Transform padre,string nombre,Material material)
    {
        var o=GameObject.CreatePrimitive(tipo);
        o.name=nombre;
        o.GetComponent<Collider>().enabled=false;
        o.GetComponent<Renderer>().sharedMaterial=material;
        o.transform.SetParent(padre,false);
        return o.transform;
    }

    static void AjustarTamaño(Transform t,Vector3 tamaño)
    {
        var escala=t.parent.lossyScale;
        t.localScale=new Vector3(tamaño.x/Mathf.Max(.001f,Mathf.Abs(escala.x)),
            tamaño.y/Mathf.Max(.001f,Mathf.Abs(escala.y)),tamaño.z/Mathf.Max(.001f,Mathf.Abs(escala.z)));
    }

    public void Aplicar(float t)
    {
        // Que nadie se quede en la animación de salto (brazos en cruz): están siempre en el suelo
        MantenerEnElSuelo(familia);
        MantenerEnElSuelo(capuchas);
        tiempo=t;
        if(t<12.2f) Viaje(t);
        else LlegarYEntregar(t);
        while(mensajes<LlegadaMensajes.Length && t>=LlegadaMensajes[mensajes])
        {
            string mensaje=TextosMovil[mensajes];
            Movil.Instancia.RecibirMensajeHistoria(Numero,"Número oculto",mensaje);
            if(telefono!=null) telefono.Mostrar(mensajes,"Número oculto",mensaje);
            mensajes++;
        }
    }

    void Viaje(float t)
    {
        float freno=Suave(8.7f,12.2f,t);
        float recorrido=Mathf.Lerp(-111f,24.5f,Mathf.Clamp01(t/10.25f));
        float esquiva=2.25f*Pulso(2.15f,4.15f,t)-2f*Pulso(5.45f,7.5f,t);
        Vector3 posicion=Vector3.Lerp(new Vector3(323.3f+esquiva,.15f,recorrido),Parada,freno);
        Quaternion giro=Quaternion.Euler(0,Mathf.Sin(t*3f)*esquiva*3.5f+freno*57,0);
        coche.transform.SetPositionAndRotation(posicion,giro);
        if(volante!=null) volante.localRotation=Quaternion.Euler(24,0,-esquiva*21f-freno*31f);
        for(int i=0;i<trafico.Length;i++)
        {
            float z=-66f+i*44f+t*(i==0?6.4f:-5.3f);
            trafico[i].transform.SetPositionAndRotation(new Vector3(i==0?323.3f:316.4f,.14f,z),
                Quaternion.Euler(0,i==0?0:180,0));
        }
        float mirar=0;
        foreach(float aviso in LlegadaMensajes) mirar=Mathf.Max(mirar,Pulso(aviso-.16f,aviso+1.6f,t));
        var ojos=Vector3.Lerp(new Vector3(-.37f,1.48f,-.26f),new Vector3(-.26f,1.43f,-.18f),mirar*.8f);
        ojos+=new Vector3(Mathf.Sin(t*22)*.007f,Mathf.Sin(t*38)*.008f,0)*(1-freno);
        Enfocar(coche.transform.TransformPoint(ojos),coche.transform.TransformPoint(
            Vector3.Lerp(new Vector3(-.26f,1.37f,8),new Vector3(-.04f,1.29f,.76f),mirar*.78f)),Mathf.Lerp(71,56,mirar));
        motor.pitch=Mathf.Lerp(1.48f,.76f,freno)+.06f*Mathf.Sin(t*1.5f);
        VisibleBolsa(false);
        FijarBrazos(false);
    }

    void LlegarYEntregar(float t)
    {
        if(motor.isPlaying && (!bueno || t<27.25f)) motor.Stop();
        foreach(var a in trafico) if(a.activeSelf) a.SetActive(false);
        var fuera=Vector3.Lerp(Parada+new Vector3(-.4f,1.53f,-.24f),Parada+new Vector3(-.85f,1.64f,-1.34f),
            Suave(12.1f,13.15f,t));
        float paso=Suave(13.25f,18.1f,t);
        Vector3 ojos=Vector3.Lerp(fuera,Entrega+new Vector3(-1.55f,1.56f,0),paso);
        ojos.y+=Mathf.Sin(t*14)*.036f*Pulso(13.2f,18.2f,t);
        Vector3 foco=Entrega+new Vector3(.4f,1.36f,0);
        float manosPeso=Pulso(17.8f,21.1f,t);
        bool muestraBolsa=t>17.5f && t<(bueno?27.3f:25.1f);
        Vector3 mesa=Entrega+new Vector3(.26f,.88f,0);
        float pasar=Suave(18.15f,20.05f,t);
        bolsa.SetPositionAndRotation(Vector3.Lerp(ojos+new Vector3(.5f,-.46f,.23f),mesa,pasar),
            Quaternion.Euler(7f*(1-pasar),82,4f*(1-pasar)));
        if(t>21.4f) bolsa.rotation=Quaternion.Euler(18f*Pulso(21.4f,24f,t),82,0);
        tapaBolsa.localRotation=Quaternion.Euler(104f*Pulso(20.2f,24.7f,t),0,0);
        foco=Vector3.Lerp(foco,bolsa.position+Vector3.up*.20f,Pulso(19.55f,23.3f,t)*.84f);
        VisibleBolsa(muestraBolsa);
        FijarBrazos(manosPeso>.02f);
        if(manosPeso>.02f) Brazo(0,ojos+new Vector3(.01f,-.43f,.34f),bolsa.position+Vector3.up*.13f);
        Vector3 toma=bolsa.position+Vector3.up*.15f;
        for(int i=0;i<capuchas.Length;i++) PosarAsaltante(i,t,ojos,toma);
        if(bueno && muestraBolsa && t>24.05f && capuchas[0]!=null && capuchas[0].isHuman)
        {
            Transform mano=capuchas[0].GetBoneTransform(HumanBodyBones.LeftHand);
            if(mano!=null) bolsa.position=Vector3.Lerp(bolsa.position,mano.position+Vector3.down*.16f,Suave(24.05f,24.55f,t));
        }
        if(t>23.9f && bueno) ResolucionBuena(t,ref ojos,ref foco);
        if(t>23.9f && !bueno) ResolucionMala(t,ref ojos,ref foco);
        Enfocar(ojos,foco,Mathf.Lerp(62,55,Suave(16f,18f,t)));
    }

    void PosarAsaltante(int i,float t,Vector3 ojos,Vector3 toma)
    {
        Animator actor=capuchas[i];
        if(actor==null) return;
        Transform raiz=actor.transform;
        var baseActor=Entrega+new Vector3(.45f+i*.85f,0,(i-.5f)*3.15f);
        float ir=bueno ? Suave(24.2f,27.3f,t) : 0;
        raiz.position=Vector3.Lerp(baseActor,fuga.transform.position+new Vector3(0,0,-1+i*2),ir);
        raiz.rotation=Quaternion.LookRotation(ir>0 && ir<1 ? (fuga.transform.position-baseActor).normalized : Vector3.left);
        actor.SetFloat("Speed",ir>0 && ir<1 ? 4f : 0f);
        if(ir>=1f)
        {
            raiz.gameObject.SetActive(false);
            if(armas[i]!=null) armas[i].gameObject.SetActive(false);
            return;
        }
        var pose=poses[i];
        if(pose==null) return;
        pose.Restaurar();
        var mano=actor.GetBoneTransform(HumanBodyBones.RightHand);
        if(mano==null) return;
        bool amenaza=!bueno && t>23.8f;
        Vector3 direccion=(amenaza && t<28.4f ? Familia+Vector3.up*.95f-raiz.position : ojos-raiz.position).normalized;
        var posición=raiz.position+Vector3.up*(amenaza?1.25f:.76f)+direccion*(amenaza?.35f:.23f);
        float inspeccion=i==0 ? Pulso(20.05f,23.8f,t) : 0;
        posición=Vector3.Lerp(posición,toma,inspeccion*.72f);
        Quaternion muñeca=pose.OrientarAgarre((direccion*.43f-Vector3.up*.87f).normalized,-raiz.right);
        pose.PosarMascara(raiz,posición,posición,muñeca,1,1,0,.82f,posición);
        if(armas[i]!=null)
        {
            var rotacion=Quaternion.LookRotation(direccion,Vector3.up);
            armas[i].SetPositionAndRotation(mano.position-rotacion*new Vector3(0,.035f,.028f),rotacion);
        }
    }

    void ResolucionBuena(float t,ref Vector3 ojos,ref Vector3 foco)
    {
        float salida=Suave(27.25f,31f,t);
        if(salida>0)
        {
            fuga.transform.position=Vector3.Lerp(new Vector3(338.8f,.14f,36.8f),new Vector3(321f,.14f,36.8f),salida*salida);
            if(t>29.5f)
            {
                fuga.transform.rotation=Quaternion.Euler(0,Mathf.Lerp(-90,0,Suave(29.5f,31.25f,t)),0);
                fuga.transform.position+=Vector3.forward*Suave(29.5f,34f,t)*48f;
            }
            if(!motor.isPlaying) { motor.pitch=1.27f; motor.Play(); }
            motor.volume=.22f*(1-salida);
        }
        var abrazo=Suave(27.25f,31.2f,t);
        ojos=Vector3.Lerp(ojos,Familia+new Vector3(-.78f,1.55f,0),abrazo);
        foco=Vector3.Lerp(fuga.transform.position+Vector3.up*.78f,Familia+Vector3.up*1.49f,Suave(25.65f,28.15f,t));
        for(int i=0;i<familia.Length;i++)
        {
            if(familia[i]==null) continue;
            Vector3 p=Familia+Vector3.forward*(i-.5f)*1.18f;
            familia[i].transform.position=p+Vector3.left*(.27f*abrazo);
            familia[i].SetFloat("Speed",abrazo>.07f && abrazo<.5f ?.55f:0f);
            // Antes aquí se forzaban los brazos hacia la cámara con PoseMovil (un "abrazo" por código).
            // Dejaba a la familia con los brazos estirados y rígidos: ahora se acercan con su animación Idle normal.
        }
        if(t>30.05f)
        {
            FijarBrazos(true);
            float apertura=Suave(30.05f,31.45f,t);
            for(int i=0;i<2;i++)
            {
                float lado=i==0?1:-1;
                Brazo(i,ojos+new Vector3(-.08f,-.45f,lado*.31f),
                    ojos+new Vector3(.65f,-.25f,lado*Mathf.Lerp(.71f,.29f,apertura)));
            }
        }
    }

    void ResolucionMala(float t,ref Vector3 ojos,ref Vector3 foco)
    {
        float[] momentos={25.32f,25.86f,31.27f};
        while(disparos<momentos.Length && t>=momentos[disparos])
        {
            sonido.PlayOneShot(golpe,.87f);
            disparos++;
        }
        for(int i=0;i<familia.Length;i++)
        {
            if(familia[i]==null || t<momentos[i]) continue;
            float caída=Suave(momentos[i],momentos[i]+.58f,t);
            familia[i].enabled=false;
            familia[i].transform.SetPositionAndRotation(Familia+new Vector3(.28f*caída,.12f,(i-.5f)*1.18f),
                Quaternion.LookRotation(Vector3.left)*Quaternion.Euler(-89*caída,0,i==0?14*caída:-11*caída));
        }
        float ayuda=Suave(26.2f,29.4f,t);
        ojos=Vector3.Lerp(ojos,Familia+new Vector3(-1.12f,.94f,-.14f),ayuda);
        ojos.y+=Mathf.Sin(t*27)*.05f*Pulso(26.2f,28.55f,t);
        foco=Vector3.Lerp(foco,Familia+Vector3.up*.35f,Suave(25.15f,27.4f,t));
        ojos+=new Vector3(-.07f,-.28f,.10f)*Suave(31.27f,31.53f,t);
        if(t>28.7f && t<31.27f)
        {
            FijarBrazos(true);
            Brazo(0,ojos+new Vector3(0,-.37f,.29f),Familia+new Vector3(-.38f,.34f,-.35f));
        }
    }

    void Brazo(int i,Vector3 hombro,Vector3 punto)
    {
        brazos[i].SetActive(true);
        manos[i].gameObject.SetActive(true);
        Vector3 delta=punto-hombro;
        var manga=brazos[i].transform;
        manga.SetPositionAndRotation(Vector3.Lerp(hombro,punto,.45f),Quaternion.FromToRotation(Vector3.up,delta.normalized));
        manga.localScale=new Vector3(.101f,Mathf.Max(.08f,delta.magnitude*.47f),.105f);
        manos[i].SetPositionAndRotation(punto,Quaternion.LookRotation(delta.normalized,Vector3.up));
    }

    void FijarBrazos(bool visibles)
    {
        if(visibles) return;
        for(int i=0;i<brazos.Length;i++)
        {
            brazos[i].SetActive(false);
            manos[i].gameObject.SetActive(false);
        }
    }

    void VisibleBolsa(bool visible) => bolsa.gameObject.SetActive(visible);
    static float Suave(float desde,float hasta,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(desde,hasta,t));
    static float Pulso(float desde,float hasta,float t) =>
        Suave(desde,Mathf.Lerp(desde,hasta,.32f),t)*(1-Suave(Mathf.Lerp(desde,hasta,.66f),hasta,t));

    void Enfocar(Vector3 ojos,Vector3 foco,float fov)
    {
        camara.transform.SetPositionAndRotation(ojos,Quaternion.LookRotation(foco-ojos));
        camara.fieldOfView=fov;
    }

    public (string frase,float segundos) Subtitulo()
    {
        if(tiempo<1f) return ("",0);
        if(tiempo<6.2f) return ("Tengo que llegar a la fábrica.",tiempo-1f);
        if(tiempo<12.2f) return ("Queda muy poco tiempo.",tiempo-6.2f);
        if(tiempo<17f) return ("Ahí están.",tiempo-12.6f);
        if(tiempo<21.65f) return ("La bolsa. Aquí está.",tiempo-18f);
        if(final==TipoFinal.ContraTodoPronostico)
        {
            // Final secreto: la bolsa no lleva dinero, lleva las pruebas. La policía ya está de camino.
            if(tiempo>=17f && tiempo<21.65f) return ("No traigo vuestro dinero.",tiempo-18f);
            if(tiempo>=21.65f && tiempo<25f) return ("Traigo todo lo que he averiguado. Escuchad las sirenas.",tiempo-21.65f);
        }
        if(tiempo<25f) return (bueno ? "Está todo. Nos vamos." : "Aquí no hay suficiente dinero.",tiempo-21.65f);
        if(bueno && tiempo>28.45f) return (FraseRescate(),tiempo-28.45f);
        if(!bueno && tiempo>26.65f && tiempo<30.85f) return ("No… por favor, mírame.",tiempo-26.65f);
        return ("",0);
    }

    // Lo que dice al recuperarlos depende de en quién se ha convertido
    string FraseRescate()
    {
        if(final==TipoFinal.Redencion) return "Ya estoy aquí. Vamos a casa.";
        if(final==TipoFinal.PrecioDelDinero) return "Se acabó. Nos vamos.";
        if(final==TipoFinal.ContraTodoPronostico) return "No miréis atrás. Esta vez se acabó de verdad.";
        return "Ya está. Sois libres.";
    }

    public float Parpado => bueno ? Suave(31.4f,33.15f,tiempo) : Suave(31.27f,31.48f,tiempo);
    public float Destello => bueno ? 0 : Mathf.Max(Pulso(25.32f,25.61f,tiempo),Pulso(25.86f,26.08f,tiempo));

    static AudioClip Sintetizar(bool motor)
    {
        const int hz=22050;
        var datos=new float[motor?hz:hz/3];
        var ruido=new System.Random(941);
        for(int i=0;i<datos.Length;i++)
        {
            float t=(float)i/hz;
            datos[i]=motor ? .19f*Mathf.Sin(2*Mathf.PI*55*t)+.12f*Mathf.Sin(2*Mathf.PI*110*t)+.07f*Mathf.Sin(2*Mathf.PI*165*t)
                : (.67f*(float)(ruido.NextDouble()*2-1)+.25f*Mathf.Sin(2*Mathf.PI*84*t))*Mathf.Exp(-t*34f);
        }
        var clip=AudioClip.Create(motor?"Motor de la secuencia":"Golpe sonoro de la secuencia",datos.Length,1,hz,false);
        clip.SetData(datos,0);
        return clip;
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(escenario);
        UnityEngine.Object.Destroy(tonoMotor);
        UnityEngine.Object.Destroy(golpe);
        UnityEngine.Object.Destroy(tela);
        UnityEngine.Object.Destroy(cuero);
        UnityEngine.Object.Destroy(piel);
        UnityEngine.Object.Destroy(papel);
    }
}
