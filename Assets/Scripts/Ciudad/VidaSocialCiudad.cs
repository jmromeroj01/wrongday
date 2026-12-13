using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class VidaSocialCiudad : MonoBehaviour
{
    enum Animo { Tranquilo, Animado, Preocupado, Cansado }

    sealed class Vecino
    {
        public NpcDialogo dialogo;
        public Animator animador;
        public NavMeshAgent agente;
        public Transform cabeza;
        public Animo animo;
        public float proximaCharla, proximoSaludo;
        public Quaternion giroAnterior,giroAplicado;
        public bool gesto;
    }

    sealed class Charla
    {
        public Vecino primero, segundo;
        public string[] frases;
        public int turno;
        public float inicio, cambio;
        public Vecino Hablante => turno%2==0 ? primero : segundo;
    }

    static readonly string[][] Tranquilas =
    {
        new[] {"Qué calma hay hoy en esta calle.","Sí. Se agradece poder quedarse un momento.","Luego daré una vuelta por la manzana."},
        new[] {"¿Has visto que han pintado aquel portal?","Sí, me fijé esta mañana. Se ve desde la esquina.","Me gusta cómo ha quedado."},
        new[] {"¿Vas hacia el centro?","Más tarde. Ahora voy a dar una vuelta.","Vale, nos vemos por allí."}
    };
    static readonly string[][] Animadas =
    {
        new[] {"Hoy por fin terminé lo que tenía pendiente.","¡Bien! Entonces el café corre de tu cuenta.","Trato hecho."},
        new[] {"Me encontré un puesto abierto temprano.","¿En serio? Llevo toda la semana llegando tarde.","Mañana te aviso cuando pase."},
        new[] {"¡Ey! Hace días que no coincidíamos.","Últimamente salgo a otras horas.","Pues me alegra verte."}
    };
    static readonly string[][] Preocupadas =
    {
        new[] {"¿Has oído el ruido de antes?","Sí. Prefiero esperar aquí hasta que se calme.","Me quedo contigo un momento."},
        new[] {"Hoy voy con algo de prisa.","¿Todo bien? Puedo acompañarte un rato.","Gracias, me vendrá bien."},
        new[] {"He perdido la cuenta de los encargos.","Acaba uno primero. Los demás pueden esperar.","Tienes razón."}
    };
    static readonly string[][] Cansadas =
    {
        new[] {"Llevo en pie desde muy temprano.","Siéntate un rato. Yo tampoco tengo prisa.","Eso voy a hacer."},
        new[] {"Por fin acaba el turno.","¿Nos vemos mañana a la misma hora?","Si no me quedo dormido, sí."},
        new[] {"Me queda poca energía para otra vuelta.","Podemos ir despacio.","Así mucho mejor."}
    };
    static readonly string[][] Interior =
    {
        new[] {"¿Otra ronda de café?","Para mí vale, pero pequeño.","Pido dos entonces."},
        new[] {"En esta esquina se escucha mejor la conversación.","Sí. Aquí podemos hablar tranquilos.","Mejor nos quedamos aquí."}
    };

    readonly List<Vecino> vecinos=new();
    readonly List<Charla> charlas=new();
    CamaraPrimeraPersona jugador;
    CamaraDialogo dialogoJugador;
    Camera camara;
    GUIStyle texto;
    float siguienteRevision;
    int ultimoTema=-1;

    public void Vincular(CamaraDialogo dialogo)
    {
        dialogoJugador=dialogo;
        jugador=dialogo!=null ? dialogo.GetComponent<CamaraPrimeraPersona>() : null;
        if(jugador!=null && jugador.cameraHolder!=null) camara=jugador.cameraHolder.GetComponentInChildren<Camera>();
    }

    public void Registrar(NpcDialogo npc,Animator animador,NavMeshAgent agente)
    {
        vecinos.Add(new Vecino {dialogo=npc,animador=animador,agente=agente,
            cabeza=animador.isHuman ? animador.GetBoneTransform(HumanBodyBones.Head) : null,
            proximaCharla=Time.time+Random.Range(0f,5f),proximoSaludo=Time.time+Random.Range(3f,12f)});
    }

    public bool EstaConversando(Transform raiz)
    {
        foreach(var grupo in charlas)
            if(grupo.primero.dialogo.transform==raiz || (grupo.segundo!=null && grupo.segundo.dialogo.transform==raiz)) return true;
        return false;
    }

    bool Puede(Vecino vecino)
    {
        return vecino!=null && vecino.dialogo!=null && vecino.dialogo.isActiveAndEnabled
            && vecino.animador.isActiveAndEnabled && !SeguridadCiudad.EstaAlterado(vecino.dialogo)
            && (dialogoJugador==null || dialogoJugador.NpcEnConversacion!=vecino.dialogo.transform);
    }

    void Update()
    {
        if(jugador==null || camara==null || PausaJuego.Activa || IntroduccionCiudad.EnCinematica) return;
        for(int i=charlas.Count-1;i>=0;i--)
        {
            var charla=charlas[i];
            if(!Puede(charla.primero) || (charla.segundo!=null && !Puede(charla.segundo)))
            { Terminar(i); continue; }
            if(Time.time>=charla.cambio)
            {
                charla.turno++;
                if(charla.turno>=charla.frases.Length) { Terminar(i); continue; }
                charla.inicio=Time.time;
                charla.cambio=Time.time+Duracion(charla.frases[charla.turno]);
            }
            var raiz=charla.primero.dialogo.transform;
            Orientar(raiz,charla.segundo!=null ? charla.segundo.dialogo.transform.position : jugador.transform.position);
            if(charla.segundo!=null) Orientar(charla.segundo.dialogo.transform,raiz.position);
        }
        if(Time.time<siguienteRevision || charlas.Count>=2 || !jugador.enabled || jugador.MovilEnUso
            || jugador.InventarioEnUso || ConduccionCiudad.AlVolante) return;
        siguienteRevision=Time.time+1.1f;
        BuscarEncuentro();
    }

    void BuscarEncuentro()
    {
        Vecino saludo=null;
        foreach(var a in vecinos)
        {
            if(!Puede(a) || Time.time<a.proximaCharla || EstaConversando(a.dialogo.transform)) continue;
            Vector3 origen=a.dialogo.transform.position;
            float distancia=(origen-jugador.transform.position).sqrMagnitude;
            if(distancia>17f*17f || (a.agente!=null && a.agente.velocity.sqrMagnitude>1.1f)) continue;
            foreach(var b in vecinos)
            {
                if(a==b || !Puede(b) || Time.time<b.proximaCharla || EstaConversando(b.dialogo.transform)
                    || (b.agente!=null && b.agente.velocity.sqrMagnitude>1.1f)) continue;
                var delta=b.dialogo.transform.position-origen;
                if(delta.sqrMagnitude<.7f || delta.sqrMagnitude>16f || Mathf.Abs(delta.y)>.65f) continue;
                if(Physics.Linecast(origen+Vector3.up*1.45f,b.dialogo.transform.position+Vector3.up*1.45f,
                    out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(a.dialogo.transform) && !hit.transform.IsChildOf(b.dialogo.transform)) continue;
                a.animo=ElegirAnimo(a,origen);
                b.animo=ElegirAnimo(b,b.dialogo.transform.position);
                string[][] temas=origen.y<-18 ? Interior : a.animo switch
                {
                    Animo.Animado => Animadas, Animo.Preocupado => Preocupadas, Animo.Cansado => Cansadas, _ => Tranquilas
                };
                int tema=Random.Range(0,temas.Length);
                if(tema==ultimoTema) tema=(tema+1)%temas.Length;
                ultimoTema=tema;
                Empezar(a,b,temas[tema]);
                return;
            }
            if(distancia<12f && Time.time>=a.proximoSaludo && saludo==null) saludo=a;
        }
        if(saludo==null || Random.value>.42f) return;
        saludo.animo=ElegirAnimo(saludo,saludo.dialogo.transform.position);
        saludo.proximoSaludo=Time.time+Random.Range(45f,80f);
        string frase=saludo.animo switch
        {
            Animo.Animado => "¡Buenas! ¿Qué tal va el día?",
            Animo.Preocupado => "Está raro el barrio hoy, ¿verdad?",
            Animo.Cansado => "Buenas… ha sido un día largo.",
            _ => "Buenas. Que te vaya bien."
        };
        // La mayoría de las veces el vecino te reconoce y dice algo sobre ti
        if(Random.value<.7f) frase=ComentarioSobreTi();
        Empezar(saludo,null,new[]{frase});
    }

    // Lo que dice el barrio de ti: depende de tu ética y de lo que ha pasado en la partida
    static readonly string[] DeEticaAlta =
    {
        "Tú eres el del coche oficial, ¿no? Mi madre dice que la ayudaste con la compra.",
        "Buenas, vecino. Si necesitas algo, aquí estamos.",
        "Gente como tú hace falta en este barrio.",
        "Me han dicho lo de tu familia. Lo siento mucho. Ánimo.",
        "¡Eh! Gracias por lo del otro día. No todo el mundo para a ayudar."
    };
    static readonly string[] DeEticaMedia =
    {
        "Buenas… ¿tú no eras el chófer del presidente?",
        "Te veo mucho por aquí últimamente. A todas horas.",
        "Dicen que andas metido en cosas raras. Yo no me meto.",
        "Ánimo con lo tuyo. Aunque no sé muy bien qué es lo tuyo."
    };
    static readonly string[] DeEticaBaja =
    {
        "Mejor sigo mi camino…",
        "No quiero problemas, ¿vale?",
        "Ese es el que sale en las noticias. No le mires.",
        "Antes eras buena gente. ¿Qué te ha pasado?",
        "Mi hijo no va a salir hoy a la calle, gracias a gente como tú."
    };

    static string ComentarioSobreTi()
    {
        Progreso p=Progreso.Instancia;
        // Primero, cosas que acaban de pasar
        if(SeguridadCiudad.HayBusqueda) return "¡Te está buscando la policía! Yo no he visto nada…";
        int diasQuedan=30-p.DiasTranscurridos;
        if(diasQuedan<=3 && Random.value<.4f) return "Te veo con mala cara. ¿Te queda poco tiempo para lo tuyo?";
        if(p.Contador("carreras_ganadas")>=1 && Random.value<.25f) return "¡Tú eres el de las carreras del polígono! Qué manera de conducir.";
        if(p.Contador("carreras_taxi")>=5 && Random.value<.25f) return "¿Sigues con el taxi? Un día de estos te paro para ir al centro.";
        if(RecuerdosCiudad.DibujosEncontrados()>=3 && Random.value<.2f) return "¿Eso que llevas son dibujos de un crío? Qué bonitos.";

        int etica=FinalHistoria.Etica(p);
        string[] lista=DeEticaMedia;
        if(etica>=70) lista=DeEticaAlta;
        else if(etica<30) lista=DeEticaBaja;
        return lista[Random.Range(0,lista.Length)];
    }

    static Animo ElegirAnimo(Vecino vecino,Vector3 posicion)
    {
        if(SeguridadCiudad.HayBusqueda) return Animo.Preocupado;
        int hora=Progreso.Instancia.FechaMundo.Hour;
        if(hora>=20 || hora<7) return Random.value<.75f ? Animo.Cansado : Animo.Tranquilo;
        if(posicion.y<-18 || (vecino.dialogo.nombre.GetHashCode()&3)==1)
            return Random.value<.74f ? Animo.Animado : Animo.Tranquilo;
        return Random.value<.26f ? Animo.Preocupado : Animo.Tranquilo;
    }

    void Empezar(Vecino primero,Vecino segundo,string[] frases)
    {
        charlas.Add(new Charla {primero=primero,segundo=segundo,frases=frases,
            inicio=Time.time,cambio=Time.time+Duracion(frases[0])});
    }

    static float Duracion(string frase) => Mathf.Clamp(1.05f+frase.Length*.052f,2.05f,4.9f);

    void Terminar(int i)
    {
        var charla=charlas[i];
        charla.primero.proximaCharla=Time.time+Random.Range(21f,39f);
        if(charla.segundo!=null) charla.segundo.proximaCharla=Time.time+Random.Range(22f,41f);
        charlas.RemoveAt(i);
    }

    static void Orientar(Transform raiz,Vector3 hacia)
    {
        var plano=Vector3.ProjectOnPlane(hacia-raiz.position,Vector3.up);
        if(plano.sqrMagnitude>.01f)
            raiz.rotation=Quaternion.RotateTowards(raiz.rotation,Quaternion.LookRotation(plano),135f*Time.deltaTime);
    }

    void LateUpdate()
    {
        foreach(var v in vecinos)
        {
            if(!v.gesto || v.cabeza==null) continue;
            if(Quaternion.Angle(v.cabeza.localRotation,v.giroAplicado)<.02f) v.cabeza.localRotation=v.giroAnterior;
            v.gesto=false;
        }
        if(PausaJuego.Activa || IntroduccionCiudad.EnCinematica) return;
        foreach(var grupo in charlas)
        {
            var v=grupo.Hablante;
            float t=Time.time-grupo.inicio;
            float peso=Mathf.Clamp01(t*5f)*Mathf.Clamp01((grupo.cambio-Time.time)*5f);
            float energia=v.animo==Animo.Animado?8f:v.animo==Animo.Cansado?3.4f:5.6f;
            GestoCabeza(v,Mathf.Sin(t*6.5f)*energia*peso,Mathf.Sin(t*3.1f)*3.3f*peso);
            var oyente=v==grupo.primero ? grupo.segundo : grupo.primero;
            float pulso=Mathf.InverseLerp(.6f,0f,Mathf.Abs(grupo.cambio-Time.time-.72f));
            if(oyente!=null) GestoCabeza(oyente,5.1f*pulso,0);
        }
    }

    static void GestoCabeza(Vecino vecino,float inclinacion,float giro)
    {
        if(vecino.cabeza==null) return;
        vecino.giroAnterior=vecino.cabeza.localRotation;
        vecino.giroAplicado=vecino.giroAnterior*Quaternion.Euler(inclinacion,giro,0);
        vecino.cabeza.localRotation=vecino.giroAplicado;
        vecino.gesto=true;
    }

    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || camara==null || jugador==null || PausaJuego.Activa
            || IntroduccionCiudad.EnCinematica || jugador.MovilEnUso || jugador.InventarioEnUso
            || ConduccionCiudad.AlVolante || (dialogoJugador!=null && dialogoJugador.EnDialogo)) return;
        texto??=new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,wordWrap=true,normal={textColor=new Color(.96f,.94f,.86f)}};
        texto.fontSize=Mathf.Clamp(Screen.height/62,13,19);
        foreach(var grupo in charlas)
        {
            var v=grupo.Hablante;
            if(!Puede(v)) continue;
            Vector3 punto=(v.cabeza!=null ? v.cabeza.position+Vector3.up*.46f : v.dialogo.transform.position+Vector3.up*2.12f);
            if((punto-camara.transform.position).sqrMagnitude>14f*14f) continue;
            var pantalla=camara.WorldToViewportPoint(punto);
            if(pantalla.z<.1f || pantalla.x<.08f || pantalla.x>.92f || pantalla.y<.18f || pantalla.y>.91f) continue;
            if(Physics.Linecast(camara.transform.position,punto,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(v.dialogo.transform) && !hit.transform.IsChildOf(jugador.transform)) continue;
            string frase=grupo.frases[grupo.turno];
            float ancho=Mathf.Clamp(texto.CalcSize(new GUIContent(frase)).x+23,110,Mathf.Min(340,Screen.width*.42f));
            float alto=texto.CalcHeight(new GUIContent(frase),ancho-14)+10;
            var caja=new Rect(Mathf.Clamp(pantalla.x*Screen.width-ancho*.5f,8,Screen.width-ancho-8),
                (1-pantalla.y)*Screen.height-alto,ancho,alto);
            Color anterior=GUI.color;
            GUI.color=new Color(.075f,.09f,.10f,.92f);
            GUI.DrawTexture(caja,Texture2D.whiteTexture);
            GUI.color=v.animo==Animo.Preocupado ? new Color(.91f,.55f,.37f) : new Color(.78f,.70f,.47f);
            GUI.DrawTexture(new Rect(caja.x+ancho*.5f-2,caja.yMax,4,5),Texture2D.whiteTexture);
            GUI.color=anterior;
            GUI.Label(new Rect(caja.x+7,caja.y+4,ancho-14,alto-8),frase,texto);
        }
    }
}
