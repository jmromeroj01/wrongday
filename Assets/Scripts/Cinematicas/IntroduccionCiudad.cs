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
    public static bool EnCinematica => historiaEnCurso || CampanaSecreta.EnEscena || EscenaTerminal.EnCurso || EscenaServicio.EnCurso || Pachanga.EnCurso;
    const string Numero = "historia-numero-oculto";
    const string Primero = "Tenemos a tu familia. Está viva.";
    const string Segundo = "100.000 euros antes de que termine el mes. Te diremos dónde entregarlos.";
    [SerializeField] CamaraPrimeraPersona jugador;
    [SerializeField] GameObject coche;
    [SerializeField] Animator modeloPresidente;
    [SerializeField] Animator[] familia;
    [SerializeField] Transform residencia;
    [SerializeField] AudioClip sonidoPuerta;   // se cierra la puerta de casa al empezar el epílogo

    // El presidente vive en la mansión del extremo oeste (la que está sola, con la fuente).
    // El coche viene por la calle del este hacia el oeste y para en el cruce donde empieza el camino de la mansión.
    static readonly Vector3 Inicio = new(-52f,.12f,62.2f);
    static readonly Vector3 Llegada = new(-103.5f,.12f,62.2f);
    static readonly Vector3 FrenteMansion = Vector3.right;     // la fachada principal mira al este
    static readonly Vector3 CentroMansion = new(-156.8f,0,60f);
    // Camino del presidente: del coche a la verja y, tras un corte, por el camino rodeando la fuente hasta la puerta
    static readonly Vector3 Verja = new(-109.5f,0,60.6f);
    static readonly Vector3 InicioJardin = new(-127f,0,57.8f);   // donde le volvemos a ver tras el corte
    static readonly Vector3 AntesFuente = new(-132.5f,0,56.2f);
    static readonly Vector3 DespuesFuente = new(-142.5f,0,56.2f);
    const float FinTramoCoche=13.15f;          // corte de plano: de la verja pasamos al jardín
    const float FinPaseo=28.15f;               // entra por la puerta
    const float Extra=FinPaseo-14.15f;         // segundos que dura el paseo de más respecto a la versión antigua
    const float DuracionIntro=26.5f+Extra;
    const string MensajePresidencia="Gracias por el trayecto. Te avisaremos del próximo turno.";
    static readonly float[] Avisos={14.8f+Extra,17.6f+Extra,20.8f+Extra};
    Camera camara;
    GameObject cocheEscena, presidente;
    GameObject cabinaEscena;
    Renderer[] carroceria;
    TelefonoIntroduccion telefono;
    GameObject entrada;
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
    CasaFinal casaFinal;
    TipoFinal tipoFinal;
    int eticaFinal;
    long dineroFinal;
    float inicioEntrega, inicioEpilogo, duracionTotal;
    bool enCierre;
    float relojCierre, volumenMusica=.54f;
    readonly System.Collections.Generic.List<string> estadisticas=new System.Collections.Generic.List<string>();
    GUIStyle estiloTitulo, estiloFrase, estiloDato, estiloRotulo;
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
            else if(reloj<FinPaseo)
            {
                cocheEscena.transform.SetPositionAndRotation(Llegada,Quaternion.LookRotation(Llegada-Inicio));
                if(caminante!=null && !presidente.activeSelf) presidente.SetActive(true);
                Vector3 paso, direccion;
                float velocidadPaso;
                if(reloj<FinTramoCoche)
                {
                    // 1) Se baja del coche y camina hasta la verja. La cámara, detrás del coche, deja ver la mansión al fondo.
                    float t=Mathf.Clamp01((reloj-8.15f)/(FinTramoCoche-8.15f));
                    paso=Vector3.Lerp(salidaPresidente,Verja,Mathf.SmoothStep(0,1,t));
                    direccion=Verja-salidaPresidente;
                    velocidadPaso=t>0f && t<.99f ? 1f : 0f;
                    Enfocar(new Vector3(-95.5f,2.9f,65.5f),Vector3.Lerp(paso+Vector3.up*1.3f,new Vector3(-150f,6f,60f),.35f),50);
                }
                else
                {
                    // 2) Plano del jardín: rodea la fuente por el camino y entra. La puerta se abre al llegar.
                    float t=Mathf.Clamp01((reloj-FinTramoCoche)/(FinPaseo-.5f-FinTramoCoche));
                    paso=PuntoDelCamino(t,out direccion);
                    // Al llegar se para delante de la puerta; el plano siguiente ya es dentro del coche
                    velocidadPaso=t<.99f ? 1f : 0f;
                    float c=Mathf.SmoothStep(0,1,Mathf.InverseLerp(FinTramoCoche,FinPaseo,reloj));
                    Enfocar(Vector3.Lerp(new Vector3(-123f,1.9f,64.2f),umbral+FrenteMansion*11f+new Vector3(0,1.9f,1.0f),c),
                        Vector3.Lerp(paso+Vector3.up*1.35f,umbral+Vector3.up*1.6f,c*.5f),Mathf.Lerp(52,46,c));
                }
                if(caminante!=null)
                {
                    paso.y=AlturaSuelo(paso,.06f);
                    direccion.y=0;
                    if(direccion.sqrMagnitude<.001f) direccion=-FrenteMansion;
                    presidente.transform.SetPositionAndRotation(paso,Quaternion.Slerp(presidente.transform.rotation,Quaternion.LookRotation(direccion),Time.unscaledDeltaTime*6f));
                    caminante.SetFloat("Speed",velocidadPaso,.12f,Time.deltaTime);
                    caminante.SetBool("IsGrounded",true);   // si no, se queda en la pose de salto (brazos en cruz)
                }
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
                    float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(14.15f+Extra,16f+Extra,reloj));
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
        // Busca la fachada de la mansión lanzando rayos desde el jardín hacia el oeste
        Vector3 centro=residencia!=null ? residencia.position : CentroMansion;
        Vector3 pared=new Vector3(-150.2f,0,centro.z);
        float mejor=float.PositiveInfinity;
        if(residencia!=null)
            foreach(var colision in residencia.GetComponentsInChildren<Collider>())
                foreach(float offset in new[]{0f,-.8f,.8f,-1.6f,1.6f})
                {
                    var rayo=new Ray(new Vector3(-125f,1.17f,centro.z+offset),-FrenteMansion);
                    if(!colision.Raycast(rayo,out var hit,40f) || Vector3.Dot(hit.normal,FrenteMansion)<.68f) continue;
                    float puntuacion=hit.distance+Mathf.Abs(offset)*1.4f;
                    if(puntuacion>=mejor) continue;
                    mejor=puntuacion;
                    pared=new Vector3(hit.point.x,0,hit.point.z);
                }
        pared.y=AlturaSuelo(pared+FrenteMansion*.35f,.09f);
        umbral=pared+FrenteMansion*.28f;
        // Baja por la puerta de atrás del lado de la acera (el coche mira al oeste, así que es el lado sur)
        salidaPresidente=new Vector3(Llegada.x+.3f,.18f,Llegada.z-1.55f);
        entrada=new GameObject("Entrada de la residencia en la introducción");
        entrada.transform.SetPositionAndRotation(pared+FrenteMansion*.14f,Quaternion.LookRotation(FrenteMansion));
        // La mansión ya tiene su puerta con porche: no se construye una puerta falsa, solo una luz cálida en la entrada
        var farol=new GameObject("Luz de la entrada",typeof(Light));
        farol.transform.SetParent(entrada.transform,false);
        farol.transform.localPosition=new Vector3(0f,2.6f,1.2f);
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

    // Punto del camino del jardín (de 0 a 1): entrada del jardín → antes de la fuente → después de la fuente → puerta
    Vector3 PuntoDelCamino(float t,out Vector3 direccion)
    {
        Vector3[] puntos={InicioJardin,AntesFuente,DespuesFuente,umbral};
        float total=0;
        for(int i=0;i<puntos.Length-1;i++) total+=Vector3.Distance(puntos[i],puntos[i+1]);
        float recorrido=t*total;
        for(int i=0;i<puntos.Length-1;i++)
        {
            float tramo=Vector3.Distance(puntos[i],puntos[i+1]);
            if(recorrido<=tramo || i==puntos.Length-2)
            {
                direccion=puntos[i+1]-puntos[i];
                return Vector3.Lerp(puntos[i],puntos[i+1],Mathf.Clamp01(recorrido/tramo));
            }
            recorrido-=tramo;
        }
        direccion=-FrenteMansion;
        return umbral;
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
        // El final se decide cuando se acaba el plazo, no en cuanto se juntan los 100.000 €
        if(p.FechaMundo<p.FechaLimite) return;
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

        // Qué final toca: dinero y ética en el momento en que se acaba el plazo
        var p=Progreso.Instancia;
        dineroFinal=(long)p.Efectivo+p.Banco;
        eticaFinal=FinalHistoria.Etica(p);
        tipoFinal=FinalHistoria.ElegirConSecreto(p,dineroFinal,eticaFinal);
        finalBueno=FinalHistoria.FamiliaASalvo(tipoFinal);
        if(!p.PruebaDesenlace)
        {
            PlayerPrefs.SetString(FinalHistoria.UltimoFinal,tipoFinal.ToString());
            PlayerPrefs.Save();
        }

        // Tres partes seguidas: prólogo en casa, la entrega y el epílogo en casa
        casaFinal=new CasaFinal(camara,familia,tipoFinal,eticaFinal,dineroFinal,p.ObjetivoEconomico,sonidoPuerta);
        inicioEntrega=casaFinal.Valida?CasaFinal.DuracionPrologo:0;
        inicioEpilogo=inicioEntrega+SecuenciaDesenlace.Duracion;
        duracionTotal=inicioEpilogo+(casaFinal.Valida?casaFinal.DuracionEpilogo:0);
        TocarMusicaFinal(tipoFinal,duracionTotal);
        while(tiempoFinal<duracionTotal)
        {
            tiempoFinal+=Time.unscaledDeltaTime;
            BajarMusicaEnDialogos();
            if(tiempoFinal>3f && Keyboard.current?.spaceKey.wasPressedThisFrame==true) break;
            yield return null;
        }
        if(fuenteMusica!=null) fuenteMusica.Stop();
        secuenciaFinal?.Dispose();
        secuenciaFinal=null;
        casaFinal.Dispose();

        // Pantalla final: nombre del final, la frase y las estadísticas
        PrepararEstadisticas();
        enCierre=true;
        relojCierre=0;
        while(true)
        {
            relojCierre+=Time.unscaledDeltaTime;
            bool tecla=Keyboard.current!=null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
            if(Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame) tecla=true;
            if(relojCierre>6f && tecla) break;
            yield return null;
        }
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
        if(!finalActivo || enCierre || casaFinal==null) return;
        if(tiempoFinal<inicioEntrega)
        {
            casaFinal.Prologo(tiempoFinal);
        }
        else if(tiempoFinal<inicioEpilogo)
        {
            // La entrega original se crea justo cuando empieza (así su coche y su sonido no se adelantan)
            if(secuenciaFinal==null)
            {
                TryGetComponent(out ConduccionCiudad conduccion);
                secuenciaFinal=new SecuenciaDesenlace(camara,coche,conduccion,familia,modeloPresidente,tipoFinal);
            }
            secuenciaFinal.Aplicar(tiempoFinal-inicioEntrega);
        }
        else
        {
            if(secuenciaFinal!=null) { secuenciaFinal.Dispose(); secuenciaFinal=null; }
            if(casaFinal.Valida) casaFinal.Epilogo(tiempoFinal-inicioEpilogo);
        }
    }

    // Estadísticas que se han guardado de verdad durante la partida (las que no existen no se muestran)
    void PrepararEstadisticas()
    {
        var p=Progreso.Instancia;
        var es=new System.Globalization.CultureInfo("es-ES");
        estadisticas.Clear();
        estadisticas.Add("Dinero conseguido|"+dineroFinal.ToString("N0",es)+" €");
        if(p.TieneContador(FinalHistoria.ContadorEtica)) estadisticas.Add("Ética final|"+eticaFinal+" / 100");
        string[] contadores={"trabajos_legales","trabajos_ilegales","ciudadanos_ayudados","delitos_descubiertos","civiles_asesinados"};
        string[] nombres={"Trabajos legales completados","Trabajos ilegales completados","Ciudadanos ayudados","Delitos descubiertos","Civiles asesinados"};
        for(int i=0;i<contadores.Length;i++)
            if(p.TieneContador(contadores[i])) estadisticas.Add(nombres[i]+"|"+p.Contador(contadores[i]));
        estadisticas.Add("Días transcurridos|"+p.DiasTranscurridos);
        // Lo que has hecho además de ganar dinero (solo si ha pasado)
        if(p.Contador("misiones_investigacion")>0) estadisticas.Add("Misiones de la investigación|"+p.Contador("misiones_investigacion"));
        if(Movil.DeduccionesHechas()>0) estadisticas.Add("Conclusiones en el tablero|"+Movil.DeduccionesHechas()+" / "+Movil.DeduccionesTotales);
        if(p.Contador("carreras_taxi")>0) estadisticas.Add("Carreras de taxi|"+p.Contador("carreras_taxi"));
        if(p.Contador("carreras_ganadas")>0) estadisticas.Add("Carreras ilegales ganadas|"+p.Contador("carreras_ganadas"));
        estadisticas.Add("Dibujos de tu hijo|"+RecuerdosCiudad.DibujosEncontrados()+" / "+RecuerdosCiudad.TotalDibujos);
        estadisticas.Add("Logros|"+RecuerdosCiudad.LogrosDeLaPartida()+" en esta partida · "+RecuerdosCiudad.LogrosDeSiempre()+" / "+RecuerdosCiudad.TotalLogros+" en total");
    }

    // Mientras alguien habla la música baja un poco
    void BajarMusicaEnDialogos()
    {
        if(fuenteMusica==null) return;
        bool hablando=TextoActual(out _,out _,out _);
        float objetivo=hablando?volumenMusica*.55f:volumenMusica;
        fuenteMusica.volume=Mathf.MoveTowards(fuenteMusica.volume,objetivo,Time.unscaledDeltaTime*.5f);
    }

    // Subtítulo que toca en este momento, venga de la parte que venga
    bool TextoActual(out string frase,out float segundos,out bool familiaHabla)
    {
        frase=""; segundos=0; familiaHabla=false;
        if(casaFinal==null) return false;
        if(tiempoFinal<inicioEntrega) return casaFinal.SubtituloPrologo(tiempoFinal,out frase,out segundos,out familiaHabla);
        if(tiempoFinal<inicioEpilogo)
        {
            if(secuenciaFinal==null) return false;
            var linea=secuenciaFinal.Subtitulo();
            frase=linea.frase; segundos=linea.segundos;
            return frase!="";
        }
        if(!casaFinal.Valida) return false;
        return casaFinal.SubtituloEpilogo(tiempoFinal-inicioEpilogo,out frase,out segundos,out familiaHabla);
    }

    static Animator CrearActor(Animator modelo,Vector3 punto)
    {
        if(modelo==null) return null;
        var actor=Instantiate(modelo,punto,Quaternion.identity);
        AspectoPersonaje.Restaurar(actor.gameObject);   // la plantilla puede ser una vecina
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

    // Pantalla final: cada final tiene su color (cálido, neutro, frío, apagado o el azul de la investigación),
    // el título grande, la frase y las estadísticas como un parte de servicio que se va rellenando.
    Color ColorDelFinal()
    {
        if(tipoFinal==TipoFinal.Redencion) return EstiloWD.Ambar;
        if(tipoFinal==TipoFinal.PrecioDelDinero) return new Color(.78f,.74f,.66f);
        if(tipoFinal==TipoFinal.EnQueTeHasConvertido) return new Color(.55f,.64f,.74f);
        if(tipoFinal==TipoFinal.ContraTodoPronostico) return EstiloWD.Investigacion;
        return new Color(.62f,.42f,.38f);
    }

    void DibujarCierre()
    {
        if(Event.current.type!=EventType.Repaint) return;
        EstiloWD.Plano(new Rect(0,0,Screen.width,Screen.height),Color.black);
        var matriz=EstiloWD.EmpezarEscala();
        float ancho=EstiloWD.AnchoVirtual, alto=EstiloWD.AltoVirtual;
        Color acento=ColorDelFinal();
        float x=ancho*.5f-380;
        float y=alto*.18f;

        float a1=Mathf.Clamp01(relojCierre/1.5f);
        EstiloWD.Texto(new Rect(x,y,760,26),"FINAL",EstiloWD.Estilo(EstiloWD.Letra.Condensada,20,new Color(acento.r,acento.g,acento.b,a1)));
        EstiloWD.Texto(new Rect(x-4,y+22,900,100),FinalHistoria.Titulo(tipoFinal),
            EstiloWD.Estilo(EstiloWD.Letra.Condensada,84,new Color(EstiloWD.Papel.r,EstiloWD.Papel.g,EstiloWD.Papel.b,a1)));
        float a2=Mathf.Clamp01((relojCierre-1.5f)/1.5f);
        EstiloWD.Plano(new Rect(x,y+132,48*a2,2),acento);
        EstiloWD.Texto(new Rect(x,y+148,760,70),FinalHistoria.Frase(tipoFinal),
            EstiloWD.Estilo(EstiloWD.Letra.Regular,26,new Color(EstiloWD.Papel.r,EstiloWD.Papel.g,EstiloWD.Papel.b,a2*.85f)));

        // Estadísticas: nombre a la izquierda, valor a la derecha, una raya fina entre filas
        float yd=y+250;
        // Si hay muchas filas se juntan un poco para no pisar la tecla de abajo
        float separacion=44f;
        if(estadisticas.Count>0) separacion=Mathf.Min(44f,(alto-200f-yd)/estadisticas.Count);
        for(int i=0;i<estadisticas.Count;i++)
        {
            float aparece=Mathf.Clamp01((relojCierre-3.4f-i*.45f)/.6f);
            if(aparece<=0) continue;
            string[] partes=estadisticas[i].Split('|');
            float fila=yd+i*separacion+(1-aparece)*8f;
            EstiloWD.Texto(new Rect(x,fila,500,32),partes[0],EstiloWD.Estilo(EstiloWD.Letra.Regular,22,new Color(EstiloWD.Papel.r,EstiloWD.Papel.g,EstiloWD.Papel.b,.6f*aparece)));
            if(partes.Length>1)
                EstiloWD.Texto(new Rect(x,fila,760,32),partes[1],EstiloWD.Estilo(EstiloWD.Letra.Negrita,22,new Color(EstiloWD.Papel.r,EstiloWD.Papel.g,EstiloWD.Papel.b,aparece),TextAnchor.UpperRight));
            EstiloWD.Plano(new Rect(x,fila+separacion-6,760,1),new Color(1,1,1,.07f*aparece));
        }
        if(tipoFinal==TipoFinal.ContraTodoPronostico && relojCierre>4f)
            EstiloWD.Texto(new Rect(x,alto-170,760,28),"Has descubierto el final secreto",
                EstiloWD.Estilo(EstiloWD.Letra.Condensada,22,acento));
        if(relojCierre>6f) EstiloWD.Tecla(new Vector2(x,alto-110),"Espacio","Volver al menú",.75f);
        GUI.matrix=matriz;
    }

    // Música propia de cada final (se genera como la del resto de la historia, sin canciones con derechos)
    void TocarMusicaFinal(TipoFinal final,float segundos)
    {
        float[] notas; float compas;
        if(final==TipoFinal.Redencion) { notas=new[] {130.81f,164.81f,196f,174.61f,220f}; compas=3.6f; volumenMusica=.5f; }
        else if(final==TipoFinal.PrecioDelDinero) { notas=new[] {110f,130.81f,146.83f,123.47f}; compas=4.2f; volumenMusica=.45f; }
        else if(final==TipoFinal.EnQueTeHasConvertido) { notas=new[] {98f,103.83f,116.54f,92.5f}; compas=5f; volumenMusica=.4f; }
        else if(final==TipoFinal.ContraTodoPronostico) { notas=new[] {146.83f,174.61f,220f,196f,261.63f}; compas=2.8f; volumenMusica=.5f; }
        else { notas=new[] {82.41f,87.31f,98f,73.42f}; compas=5.5f; volumenMusica=.42f; }
        Generar(notas,Mathf.CeilToInt(segundos)+1,compas);
        fuenteMusica.volume=volumenMusica;
    }

    void Generar(float[] notas,int segundos,float compasSegundos)
    {
        if(fuenteMusica==null)
        {
            fuenteMusica=gameObject.AddComponent<AudioSource>();
            fuenteMusica.spatialBlend=0;
        }
        if(musica!=null) Destroy(musica);
        const int hz=22050;
        var onda=new float[hz*segundos];
        for(int i=0;i<onda.Length;i++)
        {
            float t=(float)i/hz;
            int compas=(int)(t/compasSegundos);
            float fase=t%compasSegundos;
            float nota=notas[compas%notas.Length];
            float pulso=Mathf.SmoothStep(0,1,Mathf.Clamp01(fase/.25f))*Mathf.Exp(-fase*.55f);
            float entrada=Mathf.Clamp01(t/3f);
            float salida=Mathf.Clamp01((segundos-t)/4f);
            onda[i]=entrada*salida*(pulso*(Mathf.Sin(t*nota*2*Mathf.PI)*.11f+Mathf.Sin(t*nota*3*Mathf.PI)*.018f)
                +Mathf.Sin(t*notas[0]*Mathf.PI)*.028f);
        }
        musica=AudioClip.Create("Tema del final",onda.Length,1,hz,false);
        musica.SetData(onda,0);
        fuenteMusica.clip=musica;
        fuenteMusica.Play();
    }

    void OnDestroy()
    {
        if(activa || finalActivo) historiaEnCurso=false;
        if(musica!=null) Destroy(musica);
        secuenciaFinal?.Dispose();
        casaFinal?.Dispose();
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
            if(enCierre) { DibujarCierre(); return; }
            string frase; float segundos; bool familiaHabla;
            if(TextoActual(out frase,out segundos,out familiaHabla)) DibujarSubtitulo(frase,segundos,familiaHabla);
            float negro=0;
            if(tiempoFinal<inicioEntrega) negro=casaFinal.NegroPrologo(tiempoFinal);
            else if(tiempoFinal>=inicioEpilogo && casaFinal.Valida) negro=casaFinal.NegroEpilogo(tiempoFinal-inicioEpilogo);
            else if(secuenciaFinal!=null)
            {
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
                // Fundido corto al entrar en la entrega
                negro=Mathf.Clamp01(1f-(tiempoFinal-inicioEntrega)/.8f);
            }
            if(negro>0)
            {
                GUI.color=new Color(0,0,0,negro);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            }
            GUI.color=anterior;
            if(casaFinal!=null && casaFinal.Rotulo!="" && tiempoFinal>=0)
            {
                estiloRotulo??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Italic,normal={textColor=new Color(1,.96f,.87f,.9f)}};
                estiloRotulo.fontSize=Mathf.Clamp(Screen.height/40,13,22);
                GUI.Label(new Rect(Screen.width*.06f,Screen.height*.80f,Screen.width*.5f,40),casaFinal.Rotulo,estiloRotulo);
            }
            SaltarIndicacion();
            return;
        }
        else
        {
            if(reloj<7.6f) Subtitulo("Llevas al presidente de vuelta a casa.",.95f);
            else if(reloj<14.15f) Subtitulo("El presidente se despide. Tu turno termina aquí.",8.08f);
            else if(reloj<17.3f) Subtitulo("Un mensaje ilumina el móvil.",14.5f);
        }
        SaltarIndicacion();
        float opacidad=Mathf.Clamp01(Mathf.Max(1f-relojActual/.75f,(relojActual-(duracion-1f))));
        if(opacidad>0)
        {
            GUI.color=new Color(0,0,0,opacidad);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=anterior;
        }
    }

    void SaltarIndicacion()
    {
        if(Event.current.type!=EventType.Repaint) return;
        var matriz=EstiloWD.EmpezarEscala();
        EstiloWD.Tecla(new Vector2(EstiloWD.AnchoVirtual-250,30),"Espacio","Saltar",.55f);
        GUI.matrix=matriz;
    }

    void Subtitulo(string frase,float inicio)
    {
        DibujarSubtitulo(frase,reloj-inicio);
    }

    void DibujarSubtitulo(string frase,float segundos)
    {
        DibujarSubtitulo(frase,segundos,false);
    }

    // Las frases de la familia van en un tono algo más frío para distinguir quién habla
    void DibujarSubtitulo(string frase,float segundos,bool familiaHabla)
    {
        int letras=Mathf.Clamp(Mathf.FloorToInt(segundos*25),0,frase.Length);
        if(letras==0) return;
        subtitulo??=new GUIStyle(GUI.skin.label) { alignment=TextAnchor.UpperCenter,font=Resources.Load<Font>("UI/Fuentes/Barlow-Medium"),
            wordWrap=true,normal={textColor=new Color(1,.96f,.87f)} };
        sombraSubtitulo??=new GUIStyle(subtitulo) {normal={textColor=new Color(0,0,0,.78f)}};
        subtitulo.fontSize=sombraSubtitulo.fontSize=Mathf.Clamp(Screen.height/26,18,34);
        var caja=new Rect(Screen.width*.1f,Screen.height*.178f,Screen.width*.8f,Screen.height*.18f);
        subtitulo.normal.textColor=EstiloWD.Papel;
        if(familiaHabla) subtitulo.normal.textColor=new Color(.8f,.9f,1f);
        string visible=frase.Substring(0,letras);
        GUI.Label(new Rect(caja.x+2,caja.y+2,caja.width,caja.height),visible,sombraSubtitulo);
        GUI.Label(caja,visible,subtitulo);
    }
}
