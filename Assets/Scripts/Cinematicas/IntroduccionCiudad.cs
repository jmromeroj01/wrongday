using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class IntroduccionCiudad : MonoBehaviour
{
    const string Vista = "historia-introduccion-vista";
    public const string IntroVista = "wrongday-introduccion-vista";
    public const string ReiniciarAlJugar = "wrongday-historia-terminada";
    static bool historiaEnCurso;
    public static bool EnHistoriaDirigida => historiaEnCurso;
    public static bool EnCinematica => historiaEnCurso || EscenaTerminal.EnCurso || EscenaServicio.EnCurso || Pachanga.EnCurso;
    const string Numero = "historia-numero-oculto";
    const string Primero = "Tenemos a tu familia. Está viva.";
    const string Segundo = "100.000 euros antes de que termine el mes. Te diremos dónde entregarlos.";
    [SerializeField] CamaraPrimeraPersona jugador;
    [SerializeField] GameObject coche;
    [SerializeField] Animator modeloPresidente;
    [SerializeField] Animator[] familia;
    [SerializeField] Transform residencia;

    static readonly Vector3 Inicio = new(129f,.12f,236.4f);
    static readonly Vector3 Llegada = new(168.2f,.12f,235.6f);
    const float DuracionIntro=26.5f;
    const string MensajePresidencia="Gracias por el trayecto. Te avisaremos del próximo turno.";
    static readonly float[] Avisos={14.8f,17.6f,20.8f};
    Camera camara;
    GameObject cocheEscena, presidente;
    GameObject cabinaEscena;
    Renderer[] carroceria;
    TelefonoIntroduccion telefono;
    GameObject entrada;
    Transform hoja;
    Material marcoEntrada, puertaEntrada;
    Vector3 umbral, salidaPresidente;
    Vector3 posicion;
    Quaternion rotacion;
    float fov, reloj;
    bool activa;
    int mensajes;
    bool acabada, finalActivo, finalBueno;
    float tiempoFinal;
    SecuenciaDesenlace secuenciaFinal;
    AudioClip musica;
    AudioSource fuenteMusica;
    GUIStyle pista, subtitulo, sombraSubtitulo;

    IEnumerator Start()
    {
        if (Progreso.Instancia.Flag(Vista) || PlayerPrefs.GetInt(IntroVista)==1
            || !TransicionEscena.EnCurso || jugador==null || coche==null) yield break;
        camara=jugador.cameraHolder.GetComponentInChildren<Camera>();
        if (camara==null) yield break;
        while (TransicionEscena.EnCurso) yield return null;
        posicion=camara.transform.localPosition;
        rotacion=camara.transform.localRotation;
        fov=camara.fieldOfView;
        activa=historiaEnCurso=true;
        TocarMusica(false,false);
        jugador.enabled=false;
        jugador.SetCursor(true);
        cocheEscena=Instantiate(coche,Inicio,Quaternion.identity);
        carroceria=cocheEscena.GetComponentsInChildren<Renderer>();
        PrepararEntrada();
        if(TryGetComponent(out ConduccionCiudad conduccion))
            cabinaEscena=conduccion.RecrearCabina(cocheEscena.transform);
        if(cabinaEscena!=null)
            foreach(var pieza in carroceria) pieza.forceRenderingOff=true;
        foreach (Collider collider in cocheEscena.GetComponentsInChildren<Collider>()) collider.enabled=false;
        if (modeloPresidente!=null)
        {
            var actor=CrearActor(modeloPresidente,salidaPresidente);
            actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            presidente=actor.gameObject;
            presidente.SetActive(false);
        }
        Animator caminante=presidente!=null ? presidente.GetComponent<Animator>() : null;
        while (reloj<DuracionIntro)
        {
            var teclado=Keyboard.current;
            if (teclado!=null && (teclado.spaceKey.wasPressedThisFrame || teclado.escapeKey.wasPressedThisFrame)) break;
            reloj+=Time.unscaledDeltaTime;
            if (reloj<7.8f)
            {
                float t=Mathf.Clamp01(reloj/7.8f);
                float distancia=1f-Mathf.Pow(1f-t,1.55f);
                Vector3 lugar=Vector3.Lerp(Inicio,Llegada,distancia), frente=(Llegada-Inicio).normalized;
                cocheEscena.transform.SetPositionAndRotation(lugar,Quaternion.LookRotation(frente));
                if(reloj<3f && cabinaEscena!=null)
                    Enfocar(cocheEscena.transform.TransformPoint(new Vector3(-.37f,1.49f,-.27f)),
                        lugar+frente*12f+Vector3.up*.55f,67);
                else if(reloj<3f)
                    Enfocar(lugar-frente*7f+Vector3.up*3.05f+cocheEscena.transform.right*1.45f,lugar+frente*3f+Vector3.up*.65f,49);
                else
                {
                    if(cabinaEscena!=null && cabinaEscena.activeSelf)
                    {
                        cabinaEscena.SetActive(false);
                        foreach(var pieza in carroceria) pieza.forceRenderingOff=false;
                    }
                    Vector3 lado=lugar+frente*4.4f+Vector3.up*2.3f-cocheEscena.transform.right*5.3f;
                    Enfocar(lado,Vector3.Lerp(lugar+Vector3.up*.85f,umbral+Vector3.up*1.1f,
                        Mathf.InverseLerp(.72f,1f,t)*.4f),48);
                }
            }
            else if(reloj<14.15f)
            {
                cocheEscena.transform.SetPositionAndRotation(Llegada,Quaternion.LookRotation(Llegada-Inicio));
                float t=Mathf.Clamp01((reloj-8.15f)/5.65f);
                if(hoja!=null) hoja.localRotation=Quaternion.Euler(0, -72f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.79f,.99f,t)),0);
                if (caminante!=null)
                {
                    if(!presidente.activeSelf) presidente.SetActive(true);
                    float entrando=Mathf.InverseLerp(13.67f,14.15f,reloj);
                    Vector3 paso=Vector3.Lerp(salidaPresidente,umbral,t)+Vector3.back*(entrando*.45f);
                    paso.y=AlturaSuelo(paso,.06f);
                    Vector3 direccion=umbral-salidaPresidente;
                    direccion.y=0;
                    presidente.transform.SetPositionAndRotation(paso,Quaternion.LookRotation(direccion));
                    float velocidadPaso=t>0f && t<.99f ? direccion.magnitude/5.65f : entrando>0f ? .95f : 0f;
                    caminante.SetFloat("Speed",velocidadPaso,.12f,Time.deltaTime);
                }
                Enfocar(umbral+Vector3.Lerp(new Vector3(-7.4f,3.05f,16.5f),new Vector3(-4.8f,2.61f,11.5f),t),
                    Vector3.Lerp(umbral+Vector3.up*1.87f,umbral+Vector3.up*1.33f,t),53);
            }
            else
            {
                if(presidente!=null && presidente.activeSelf) presidente.SetActive(false);
                if(telefono==null && cabinaEscena!=null)
                {
                    cabinaEscena.SetActive(true);
                    foreach(var pieza in carroceria) pieza.forceRenderingOff=true;
                    telefono=TelefonoIntroduccion.Montar(cocheEscena.transform);
                }
                if(telefono!=null)
                {
                    var cocheTransform=cocheEscena.transform;
                    float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(14.15f,16f,reloj));
                    Enfocar(cocheTransform.TransformPoint(Vector3.Lerp(new Vector3(-.36f,1.48f,-.21f),
                        new Vector3(-.22f,1.42f,-.18f),t)),
                        cocheTransform.TransformPoint(Vector3.Lerp(new Vector3(-.19f,1.31f,.8f),
                            new Vector3(-.13f,1.24f,.65f),t)),57);
                }
                if(mensajes<Avisos.Length && reloj>=Avisos[mensajes]) EntregarMensaje(true);
            }
            yield return null;
        }
        while(mensajes<Avisos.Length) EntregarMensaje(false);
        Movil.Instancia.GuardarPartida();
        activa=historiaEnCurso=false;
        if(fuenteMusica!=null) fuenteMusica.Stop();
        camara.transform.SetLocalPositionAndRotation(posicion,rotacion);
        camara.fieldOfView=fov;
        jugador.enabled=true;
        Destroy(cocheEscena);
        Destroy(presidente);
        Destroy(entrada);
        Progreso.Instancia.PonerFlag(Vista,true);
        PlayerPrefs.SetInt(IntroVista,1);
        PlayerPrefs.Save();
        Progreso.Instancia.Guardar();
    }

    void PrepararEntrada()
    {
        Vector3 centro=residencia!=null ? residencia.position : new Vector3(168.2f,0,215);
        Vector3 pared=centro+Vector3.forward*7f;
        float mejor=float.PositiveInfinity;
        if(residencia!=null)
            foreach(var colision in residencia.GetComponentsInChildren<Collider>())
                foreach(float offset in new[]{0f,-.8f,.8f,-1.6f,1.6f})
                {
                    var rayo=new Ray(new Vector3(centro.x+offset,1.17f,238),Vector3.back);
                    if(!colision.Raycast(rayo,out var hit,35f) || Vector3.Dot(hit.normal,Vector3.forward)<.68f) continue;
                    float puntuacion=hit.distance+Mathf.Abs(offset)*1.4f;
                    if(puntuacion>=mejor) continue;
                    mejor=puntuacion;
                    pared=new Vector3(hit.point.x,0,hit.point.z);
                }
        pared.y=AlturaSuelo(pared+Vector3.forward*.35f,.09f);
        umbral=pared+Vector3.forward*.28f;
        salidaPresidente=new Vector3(Llegada.x+.48f,.18f,Llegada.z-1.55f);
        entrada=new GameObject("Entrada de la residencia en la introducción");
        entrada.transform.position=pared+Vector3.forward*.14f;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        marcoEntrada=new Material(shader) {color=new Color(.46f,.36f,.25f)};
        puertaEntrada=new Material(shader) {color=new Color(.11f,.073f,.053f)};
        DetalleEntrada(entrada.transform,new Vector3(0,1.04f,.018f),new Vector3(1.43f,2.12f,.16f),marcoEntrada);
        DetalleEntrada(entrada.transform,new Vector3(0,1.023f,.111f),new Vector3(1.22f,2.01f,.026f),puertaEntrada);
        hoja=new GameObject("Bisagra de la entrada").transform;
        hoja.SetParent(entrada.transform,false);
        hoja.localPosition=new Vector3(-.605f,0,.153f);
        DetalleEntrada(hoja,new Vector3(.59f,1.016f,0),new Vector3(1.17f,1.97f,.075f),marcoEntrada);
        DetalleEntrada(hoja,new Vector3(1.032f,.98f,.065f),new Vector3(.115f,.035f,.045f),puertaEntrada);
        DetalleEntrada(entrada.transform,new Vector3(0,.065f,.25f),new Vector3(1.6f,.13f,.64f),marcoEntrada);
        var farol=new GameObject("Luz de la entrada",typeof(Light));
        farol.transform.SetParent(entrada.transform,false);
        farol.transform.localPosition=new Vector3(.91f,2.07f,.28f);
        var luz=farol.GetComponent<Light>();
        luz.color=new Color(1,.77f,.50f);
        luz.intensity=2.6f;
        luz.range=5.2f;
    }

    static float AlturaSuelo(Vector3 punto,float valor)
    {
        var rayo=new Ray(new Vector3(punto.x,1.15f,punto.z),Vector3.down);
        return Physics.Raycast(rayo,out var impacto,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            ? impacto.point.y : valor;
    }

    static void DetalleEntrada(Transform padre,Vector3 centro,Vector3 escala,Material material)
    {
        var pieza=GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.GetComponent<Collider>().enabled=false;
        pieza.transform.SetParent(padre,false);
        pieza.transform.localPosition=centro;
        pieza.transform.localScale=escala;
        pieza.GetComponent<Renderer>().sharedMaterial=material;
    }

    void Update()
    {
        if(EnCinematica || acabada || (!jugador.enabled && !ConduccionCiudad.AlVolante)
            || jugador.MovilEnUso || jugador.InventarioEnUso || jugador.EnInteraccionMascara
            || PausaJuego.Activa || TransicionEscena.EnCurso) return;
        var p=Progreso.Instancia;
        bool aTiempo=p.FechaMundo<p.FechaLimite;
        if(aTiempo && p.DineroPendiente>0) return;
        finalBueno=aTiempo && p.DineroPendiente==0;
        StartCoroutine(Desenlace());
    }

    IEnumerator Desenlace()
    {
        acabada=finalActivo=historiaEnCurso=true;
        RutaCiudad.Quitar();
        SeguridadCiudad.RestaurarCalma();
        if(ConduccionCiudad.AlVolante)
            ConduccionCiudad.SalirPorJornada(ConduccionCiudad.PosicionSegura(jugador.transform.position));
        camara=jugador.cameraHolder.GetComponentInChildren<Camera>();
        var posicionNormal=camara.transform.localPosition;
        var rotacionNormal=camara.transform.localRotation;
        float lente=camara.fieldOfView;
        jugador.enabled=false;
        TryGetComponent(out ConduccionCiudad conduccion);
        secuenciaFinal=new SecuenciaDesenlace(camara,coche,conduccion,familia,modeloPresidente,finalBueno);
        TocarMusica(true,finalBueno);
        while(tiempoFinal<SecuenciaDesenlace.Duracion)
        {
            tiempoFinal+=Time.unscaledDeltaTime;
            if(tiempoFinal>3f && Keyboard.current?.spaceKey.wasPressedThisFrame==true) break;
            yield return null;
        }
        if(fuenteMusica!=null) fuenteMusica.Stop();
        secuenciaFinal.Dispose();
        secuenciaFinal=null;
        if (!Progreso.Instancia.PruebaDesenlace)
        {
            PlayerPrefs.SetInt(ReiniciarAlJugar,1);
            PlayerPrefs.Save();
        }
        if(!TransicionEscena.Cargar(TransicionEscena.Menu))
        {
            camara.transform.SetLocalPositionAndRotation(posicionNormal,rotacionNormal);
            camara.fieldOfView=lente;
            jugador.enabled=true;
        }
        else
            while(TransicionEscena.EnCurso) yield return null;
        finalActivo=historiaEnCurso=false;
    }

    void LateUpdate()
    {
        if(finalActivo) secuenciaFinal?.Aplicar(tiempoFinal);
    }

    static Animator CrearActor(Animator modelo,Vector3 punto)
    {
        if(modelo==null) return null;
        var actor=Instantiate(modelo,punto,Quaternion.identity);
        actor.applyRootMotion=false;
        actor.SetBool("IsGrounded",true);
        foreach(var renderer in actor.GetComponentsInChildren<Renderer>()) renderer.forceRenderingOff=false;
        foreach(var colision in actor.GetComponentsInChildren<Collider>()) colision.enabled=false;
        return actor;
    }

    void TocarMusica(bool desenlace,bool bueno)
    {
        if(fuenteMusica==null)
        {
            fuenteMusica=gameObject.AddComponent<AudioSource>();
            fuenteMusica.spatialBlend=0;
            fuenteMusica.volume=.54f;
        }
        if(musica!=null) Destroy(musica);
        const int hz=22050;
        int segundos=desenlace?35:27;
        var onda=new float[hz*segundos];
        float[] notas=bueno ? new[] {130.81f,164.81f,196,261.63f}
            : desenlace ? new[] {110f,130.81f,155.56f,110f} : new[] {98f,116.54f,146.83f,130.81f};
        for(int i=0;i<onda.Length;i++)
        {
            float t=(float)i/hz;
            int compas=(int)(t/3.15f);
            float fase=t%3.15f;
            float nota=notas[compas%notas.Length];
            float pulso=Mathf.SmoothStep(0,1,Mathf.Clamp01(fase/.15f))*Mathf.Exp(-fase*.8f);
            float salida=Mathf.Clamp01((segundos-t)/2.5f);
            onda[i]=salida*(pulso*(Mathf.Sin(t*nota*2*Mathf.PI)*.11f
                +Mathf.Sin(t*nota*4*Mathf.PI)*.022f)+Mathf.Sin(t*notas[0]*Mathf.PI)*.029f);
        }
        musica=AudioClip.Create("Tema de historia",onda.Length,1,hz,false);
        musica.SetData(onda,0);
        fuenteMusica.clip=musica;
        fuenteMusica.Play();
    }

    void OnDestroy()
    {
        if(activa || finalActivo) historiaEnCurso=false;
        if(musica!=null) Destroy(musica);
        secuenciaFinal?.Dispose();
        Destroy(marcoEntrada);
        Destroy(puertaEntrada);
    }

    void EntregarMensaje(bool mostrar)
    {
        int orden=mensajes++;
        string nombre=orden==0?"Presidencia":"Número oculto";
        string mensaje=orden==0?MensajePresidencia:orden==1?Primero:Segundo;
        Movil.Instancia.RecibirMensajeHistoria(orden==0?"historia-presidencia":Numero,nombre,mensaje);
        if(mostrar && telefono!=null) telefono.Mostrar(orden,nombre,mensaje);
    }

    void Enfocar(Vector3 desde,Vector3 foco,float apertura)
    {
        camara.transform.SetPositionAndRotation(desde,Quaternion.LookRotation(foco-desde));
        camara.fieldOfView=apertura;
    }

    void OnGUI()
    {
        if(!activa && !finalActivo) return;
        pista??=new GUIStyle(GUI.skin.label) {fontSize=13,alignment=TextAnchor.MiddleRight};
        float relojActual=finalActivo?tiempoFinal:reloj;
        float duracion=finalActivo?SecuenciaDesenlace.Duracion:DuracionIntro;
        var anterior=GUI.color;
        GUI.color=Color.black;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height*.09f),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,Screen.height*.91f,Screen.width,Screen.height*.09f),Texture2D.whiteTexture);
        GUI.color=anterior;
        if(finalActivo)
        {
            if(secuenciaFinal!=null)
            {
                var linea=secuenciaFinal.Subtitulo();
                DibujarSubtitulo(linea.frase,linea.segundos);
                float parpado=secuenciaFinal.Parpado;
                if(secuenciaFinal.Destello>0)
                {
                    GUI.color=new Color(.92f,.76f,.54f,secuenciaFinal.Destello*.38f);
                    GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                }
                if(parpado>0)
                {
                    GUI.color=Color.black;
                    float borde=Screen.height*.51f*parpado;
                    GUI.DrawTexture(new Rect(0,0,Screen.width,borde),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(0,Screen.height-borde,Screen.width,borde),Texture2D.whiteTexture);
                }
                GUI.color=anterior;
            }
        }
        else
        {
            if(reloj<7.6f) Subtitulo("Llevas al presidente de vuelta a casa.",.95f);
            else if(reloj<14.15f) Subtitulo("El presidente se despide. Tu turno termina aquí.",8.08f);
            else if(reloj<17.3f) Subtitulo("Un mensaje ilumina el móvil.",14.5f);
        }
        GUI.Label(new Rect(Screen.width-206,12,180,24),"Espacio · Saltar",pista);
        float opacidad=Mathf.Clamp01(Mathf.Max(1f-relojActual/.75f,(relojActual-(duracion-1f))));
        if(opacidad>0)
        {
            GUI.color=new Color(0,0,0,opacidad);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=anterior;
        }
    }

    void Subtitulo(string frase,float inicio)
    {
        DibujarSubtitulo(frase,reloj-inicio);
    }

    void DibujarSubtitulo(string frase,float segundos)
    {
        int letras=Mathf.Clamp(Mathf.FloorToInt(segundos*25),0,frase.Length);
        if(letras==0) return;
        subtitulo??=new GUIStyle(GUI.skin.label) { alignment=TextAnchor.UpperCenter,fontStyle=FontStyle.Bold,
            wordWrap=true,normal={textColor=new Color(1,.96f,.87f)} };
        sombraSubtitulo??=new GUIStyle(subtitulo) {normal={textColor=new Color(0,0,0,.78f)}};
        subtitulo.fontSize=sombraSubtitulo.fontSize=Mathf.Clamp(Screen.height/26,18,34);
        var caja=new Rect(Screen.width*.1f,Screen.height*.178f,Screen.width*.8f,Screen.height*.18f);
        string visible=frase.Substring(0,letras);
        GUI.Label(new Rect(caja.x+2,caja.y+2,caja.width,caja.height),visible,sombraSubtitulo);
        GUI.Label(caja,visible,subtitulo);
    }
}
