using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ResumenDia : MonoBehaviour
{
    [Serializable] sealed class Pista { public string id; public int inicio,largo; }
    [Serializable] sealed class Indice { public Pista[] pistas; }
    [SerializeField] CamaraPrimeraPersona jugador;
    static readonly CultureInfo Español=CultureInfo.GetCultureInfo("es-ES");
    readonly Dictionary<string,Pista> pistas=new();
    readonly List<string> informe=new();
    AudioSource voz;
    Coroutine lectura;

    float eticaMostrada=-1;   // valor que dibuja la barra, para animarla

    void Start()
    {
        var indice=Resources.Load<TextAsset>("IndiceVozResumenDia");
        var audio=Resources.Load<AudioClip>("VozResumenDia");
        if(indice==null || audio==null) return;
        foreach(var pista in JsonUtility.FromJson<Indice>(indice.text).pistas) pistas[pista.id]=pista;
        voz=gameObject.AddComponent<AudioSource>();
        voz.clip=audio;
        voz.playOnAwake=false;
        voz.spatialBlend=0;
        voz.volume=.8f;
    }

    bool Visible => jugador!=null && (jugador.enabled || ConduccionCiudad.AlVolante) && !jugador.MovilEnUso
        && !jugador.InventarioEnUso && !PausaJuego.Activa && !TransicionEscena.EnCurso && !ActividadesCiudad.TapaElHud;

    void Update()
    {
        if(!Visible || voz==null || Keyboard.current?.hKey.wasPressedThisFrame!=true) return;
        if(lectura!=null)
        {
            StopCoroutine(lectura);
            voz.Stop();
            lectura=null;
            return;
        }
        var p=Progreso.Instancia;
        informe.Clear();
        informe.Add("saldo"); Numero(p.Efectivo); informe.Add("moneda");
        informe.Add("dia"); Numero(p.FechaMundo.Day); informe.Add("de");
        informe.Add(p.FechaMundo.ToString("MMMM",Español));
        informe.Add("faltan"); Numero(p.DineroPendiente); informe.Add("moneda"); informe.Add("objetivo");
        informe.Add("plazo"); Numero(p.DiasRestantes); informe.Add("dias");
        lectura=StartCoroutine(Leer());
    }

    void Numero(long numero)
    {
        if(numero<0) { informe.Add("menos"); numero=-numero; }
        if(numero>=1000)
        {
            if(numero>=2000) Numero(numero/1000);
            informe.Add("mil");
            numero%=1000;
            if(numero==0) return;
        }
        if(numero>100)
        {
            long centenas=numero/100*100;
            informe.Add(centenas==100 ? "ciento" : "n"+centenas);
            numero%=100;
            if(numero==0) return;
        }
        if(numero>29 && numero<100 && numero%10!=0)
        {
            informe.Add("n"+numero/10*10);
            informe.Add("y");
            numero%=10;
        }
        informe.Add("n"+numero);
    }

    IEnumerator Leer()
    {
        foreach(string id in informe)
        {
            if(!pistas.TryGetValue(id,out var pista)) continue;
            voz.timeSamples=pista.inicio;
            voz.Play();
            yield return new WaitForSecondsRealtime((float)pista.largo/voz.clip.frequency);
            voz.Stop();
        }
        lectura=null;
    }

    // Valores que se muestran animados (el dinero "cuenta" hasta el real y la ética se desliza)
    float dineroMostrado=-1;
    int eticaAnterior=-1;
    int cambioEtica;
    float cambioEticaHasta;

    // HUD: sin rectángulo negro. Texto con sombra sobre un oscurecido suave que solo se nota de cerca.
    void OnGUI()
    {
        if(!Visible || Event.current.type!=EventType.Repaint || IntroduccionCiudad.EnCinematica) return;
        var p=Progreso.Instancia;
        var matriz=EstiloWD.EmpezarEscala();
        float x=52, y=40;
        EstiloWD.SombraDesdeIzquierda(new Rect(0,0,620,300),.55f);

        // 1. Fecha y hora
        string fecha=p.FechaMundo.ToString("ddd d MMM",Español).ToUpper(Español).Replace(".","");
        EstiloWD.Texto(new Rect(x,y,400,24),fecha+"   "+p.FechaMundo.ToString("HH:mm"),
            EstiloWD.Estilo(EstiloWD.Letra.Condensada,19,EstiloWD.PapelApagado));

        // 2. Dinero (cuenta hacia el valor real en vez de saltar)
        if(dineroMostrado<0) dineroMostrado=p.Efectivo;
        float velocidad=Mathf.Max(400f,Mathf.Abs(p.Efectivo-dineroMostrado)*3f);
        dineroMostrado=Mathf.MoveTowards(dineroMostrado,p.Efectivo,velocidad*Time.unscaledDeltaTime);
        Color colorDinero=EstiloWD.Papel;
        if(Mathf.Abs(dineroMostrado-p.Efectivo)>1)
        {
            if(p.Efectivo>dineroMostrado) colorDinero=EstiloWD.Salvia;
            else colorDinero=EstiloWD.Ladrillo;
        }
        EstiloWD.Texto(new Rect(x-2,y+20,460,56),Mathf.RoundToInt(dineroMostrado).ToString("N0",Español)+" €",
            EstiloWD.Estilo(EstiloWD.Letra.Negrita,46,colorDinero));

        // 3. Raíl del objetivo: ámbar, y salvia cuando ya casi está
        float fraccion=1f-Mathf.Clamp01((float)p.DineroPendiente/Mathf.Max(1,p.ObjetivoEconomico));
        Color colorRail=EstiloWD.Ambar;
        if(fraccion>=.9f) colorRail=EstiloWD.Salvia;
        EstiloWD.Rail(new Rect(x,y+84,380,3),fraccion,colorRail);

        // 4. Lo que falta y los días. Con pocos días, los días se ponen en rojo ladrillo.
        var estiloFalta=EstiloWD.Estilo(EstiloWD.Letra.Media,19,EstiloWD.PapelApagado);
        string falta="faltan "+p.DineroPendiente.ToString("N0",Español)+" €";
        if(p.DineroPendiente<=0) falta="objetivo reunido";
        EstiloWD.Texto(new Rect(x,y+94,260,26),falta,estiloFalta);
        string dias;
        if(p.DiasRestantes<=1) dias="último día";
        else dias=p.DiasRestantes+" días";
        Color colorDias=EstiloWD.Ambar;
        if(p.DiasRestantes<=5) colorDias=EstiloWD.Ladrillo;
        EstiloWD.Texto(new Rect(x,y+94,380,26),dias,EstiloWD.Estilo(EstiloWD.Letra.Negrita,19,colorDias,TextAnchor.UpperRight));

        // 5. Ética: palabra + número, y una escala con una marca que se desliza
        int etica=FinalHistoria.Etica(p);
        if(eticaAnterior<0) eticaAnterior=etica;
        if(etica!=eticaAnterior)
        {
            cambioEtica=etica-eticaAnterior;
            cambioEticaHasta=Time.unscaledTime+4f;
            eticaAnterior=etica;
        }
        if(eticaMostrada<0) eticaMostrada=etica;
        eticaMostrada=Mathf.MoveTowards(eticaMostrada,etica,20f*Time.unscaledDeltaTime);
        Color colorEtica=FinalHistoria.ColorEtica(Mathf.RoundToInt(eticaMostrada));
        float ye=y+140;
        EstiloWD.Texto(new Rect(x,ye,300,24),"ÉTICA  ·  "+FinalHistoria.Reputacion(etica).ToUpper(Español),
            EstiloWD.Estilo(EstiloWD.Letra.Condensada,18,colorEtica));
        string numero=etica.ToString();
        if(Time.unscaledTime<cambioEticaHasta)
        {
            // durante unos segundos se ve cuánto ha cambiado, con signo (no depende solo del color)
            if(cambioEtica>0) numero="+"+cambioEtica+"   "+numero;
            else numero=cambioEtica+"   "+numero;
        }
        EstiloWD.Texto(new Rect(x,ye,380,24),numero,EstiloWD.Estilo(EstiloWD.Letra.Condensada,18,EstiloWD.Papel,TextAnchor.UpperRight));
        // escala: raíl fino con la mitad marcada y una marca vertical en el valor
        EstiloWD.Plano(new Rect(x,ye+32,380,2),EstiloWD.Linea);
        EstiloWD.Plano(new Rect(x+190,ye+28,1,10),EstiloWD.Linea);
        EstiloWD.Plano(new Rect(x,ye+32,380*eticaMostrada/100f,2),new Color(colorEtica.r,colorEtica.g,colorEtica.b,.55f));
        EstiloWD.Plano(new Rect(x+380*eticaMostrada/100f-1.5f,ye+25,3,16),colorEtica);

        // 6. Resumen por voz (discreto)
        if(voz!=null)
        {
            string texto="Escuchar resumen";
            if(lectura!=null) texto="Parar resumen";
            EstiloWD.Tecla(new Vector2(x,ye+56),"H",texto,.55f);
        }
        GUI.matrix=matriz;
    }

    static void Fondo(Rect rect,Color color)
    {
        Color anterior=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=anterior;
    }
}
