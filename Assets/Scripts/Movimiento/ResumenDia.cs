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
    GUIStyle titulo, valor, detalle;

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
        && !jugador.InventarioEnUso && !PausaJuego.Activa && !TransicionEscena.EnCurso;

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

    void OnGUI()
    {
        if(!Visible || Event.current.type!=EventType.Repaint) return;
        Color crema=new(.96f,.91f,.81f);
        titulo??=new GUIStyle(GUI.skin.label) {fontSize=13,fontStyle=FontStyle.Bold,normal={textColor=new Color(.93f,.71f,.42f)}};
        valor??=new GUIStyle(GUI.skin.label) {fontSize=25,fontStyle=FontStyle.Bold,normal={textColor=crema}};
        detalle??=new GUIStyle(GUI.skin.label) {fontSize=13,normal={textColor=crema}};
        var p=Progreso.Instancia;
        var rect=new Rect(23,23,324,126);
        Fondo(rect,new Color(.055f,.073f,.085f,.935f));
        Fondo(new Rect(rect.x,rect.y,2,rect.height),new Color(.86f,.63f,.32f));
        GUI.Label(new Rect(38,31,294,21),p.FechaMundo.ToString("dd MMM  ·  HH:mm",Español).ToUpper(Español),titulo);
        GUI.Label(new Rect(38,52,294,35),p.Efectivo.ToString("N0",Español)+" €",valor);
        string dias=p.DiasRestantes==1 ? "1 día" : p.DiasRestantes+" días";
        GUI.Label(new Rect(38,89,294,21),$"Faltan {p.DineroPendiente.ToString("N0",Español)} €   ·   {dias}",detalle);
        Fondo(new Rect(40,115,286,3),new Color(.27f,.25f,.21f));
        float fraccion=1f-Mathf.Clamp01((float)p.DineroPendiente/Mathf.Max(1,p.ObjetivoEconomico));
        Fondo(new Rect(40,115,286*fraccion,3),new Color(.86f,.63f,.32f));
        GUI.Label(new Rect(38,122,294,21),"H  ·  Escuchar resumen",detalle);
    }

    static void Fondo(Rect rect,Color color)
    {
        Color anterior=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=anterior;
    }
}
