using System.Collections.Generic;
using UnityEngine;

public sealed class RutaCiudad : MonoBehaviour
{
    [SerializeField] Transform calles, jugador;
    readonly List<Vector3> centros=new();
    readonly List<bool> tramosLargos=new();
    List<int>[] enlaces;
    readonly List<Vector3> recorrido=new();
    static RutaCiudad actual;
    public static IReadOnlyList<Vector3> Puntos => actual!=null ? actual.recorrido : System.Array.Empty<Vector3>();
    Vector3 destino, ultimoOrigen;
    float siguiente;
    bool activa;
    Camera visor;
    RenderTexture captura;

    void Start()
    {
        actual=this;
        foreach(Transform calle in calles)
        {
            string n=calle.name;
            if(!(n.StartsWith("Road Lane") || n.StartsWith("Road Intersection")
                || n.StartsWith("Road T_Intersection") || n.StartsWith("Road Corner"))) continue;
            var p=calle.position;
            p.y=0;
            if(!centros.Exists(c=>(c-p).sqrMagnitude<1f))
            {
                centros.Add(p);
                tramosLargos.Add(n.StartsWith("Road Lane Bus Stop"));
            }
        }
        enlaces=new List<int>[centros.Count];
        for(int i=0;i<centros.Count;i++) enlaces[i]=new List<int>();
        for(int i=0;i<centros.Count;i++)
        for(int j=i+1;j<centros.Count;j++)
        {
            var delta=centros[j]-centros[i];
            float longitud=tramosLargos[i] || tramosLargos[j] ? 31f : 22f;
            if(delta.sqrMagnitude>longitud*longitud || (Mathf.Abs(delta.x)>1.25f && Mathf.Abs(delta.z)>1.25f)) continue;
            enlaces[i].Add(j);
            enlaces[j].Add(i);
        }
    }

    public static void Marcar(Vector3 punto)
    {
        if(actual==null) return;
        actual.destino=punto;
        actual.activa=true;
        actual.Calcular();
    }

    public static void Quitar()
    {
        if(actual==null) return;
        actual.activa=false;
        actual.recorrido.Clear();
        if(actual.visor!=null) actual.visor.enabled=false;
    }

    void Update()
    {
        if(!activa) return;
        Vector3 posicion=LocalesCiudad.PosicionDeMapa(jugador.position);
        Vector3 hasta=destino-posicion;
        hasta.y=0;
        if(hasta.sqrMagnitude<=36f)
        {
            Movil.LimpiarRutaLlegada(destino);
            Quitar();
            return;
        }
        if(Time.unscaledTime>=siguiente)
        {
            siguiente=Time.unscaledTime+.6f;
            Vector3 ahora=LocalesCiudad.PosicionDeMapa(jugador.position);
            if((ahora-ultimoOrigen).sqrMagnitude>25f) Calcular();
        }
        if(visor!=null)
        {
            visor.enabled=!PausaJuego.Activa && !TransicionEscena.EnCurso;
            visor.transform.position=LocalesCiudad.PosicionDeMapa(jugador.position)+Vector3.up*105f;
        }
    }

    int Cercano(Vector3 punto)
    {
        float mejor=float.PositiveInfinity;
        int id=-1;
        for(int i=0;i<centros.Count;i++)
        {
            if(enlaces[i].Count==0) continue;
            float distancia=(centros[i]-punto).sqrMagnitude;
            if(distancia>=mejor) continue;
            mejor=distancia;
            id=i;
        }
        return id;
    }

    void Calcular()
    {
        recorrido.Clear();
        ultimoOrigen=LocalesCiudad.PosicionDeMapa(jugador.position);
        if(centros.Count==0 || enlaces==null) return;
        int origen=Cercano(ultimoOrigen), fin=Cercano(destino);
        if(origen<0 || fin<0) return;
        var precios=new float[centros.Count];
        var previos=new int[centros.Count];
        var cerrados=new bool[centros.Count];
        for(int i=0;i<centros.Count;i++) { precios[i]=float.PositiveInfinity; previos[i]=-1; }
        precios[origen]=0;
        while(true)
        {
            int candidato=-1;
            float mejor=float.PositiveInfinity;
            for(int i=0;i<centros.Count;i++)
            {
                float estimado=precios[i]+Vector3.Distance(centros[i],centros[fin]);
                if(cerrados[i] || estimado>=mejor) continue;
                candidato=i;
                mejor=estimado;
            }
            if(candidato<0 || candidato==fin) break;
            cerrados[candidato]=true;
            foreach(int vecino in enlaces[candidato])
            {
                float coste=precios[candidato]+Vector3.Distance(centros[candidato],centros[vecino]);
                if(cerrados[vecino] || coste>=precios[vecino]) continue;
                precios[vecino]=coste;
                previos[vecino]=candidato;
            }
        }
        if(float.IsPositiveInfinity(precios[fin])) return;
        for(int nodo=fin;nodo>=0;nodo=previos[nodo]) recorrido.Add(centros[nodo]);
        recorrido.Reverse();
        recorrido.Insert(0,ProyectarEnCalle(ultimoOrigen,origen));
        recorrido.Add(ProyectarEnCalle(destino,fin));
        if(visor!=null) { visor.enabled=true; return; }
        captura=new RenderTexture(240,240,16);
        visor=new GameObject("Cámara del minimapa",typeof(Camera)).GetComponent<Camera>();
        visor.transform.SetParent(transform,false);
        visor.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
        visor.targetTexture=captura;
        visor.orthographic=true;
        visor.orthographicSize=41f;
        visor.nearClipPlane=.3f;
        visor.farClipPlane=130f;
    }

    Vector3 ProyectarEnCalle(Vector3 punto,int nodo)
    {
        Vector3 centro=centros[nodo], mejor=centro;
        float distancia=(punto-centro).sqrMagnitude;
        foreach(int vecino in enlaces[nodo])
        {
            Vector3 tramo=centros[vecino]-centro;
            float fraccion=Mathf.Clamp01(Vector3.Dot(punto-centro,tramo)/tramo.sqrMagnitude);
            Vector3 proyeccion=centro+tramo*fraccion;
            float coste=(punto-proyeccion).sqrMagnitude;
            if(coste>=distancia) continue;
            distancia=coste;
            mejor=proyeccion;
        }
        return mejor;
    }

    void OnGUI()
    {
        if(!activa || recorrido.Count==0 || visor==null || jugador==null || PausaJuego.Activa
            || TransicionEscena.EnCurso || GUIEventNoEsDibujo()) return;
        float lado=Mathf.Clamp(Screen.height*.27f,130,250);
        var rect=new Rect(Screen.width-lado-24,24,lado,lado);
        GUI.Box(new Rect(rect.x-3,rect.y-3,rect.width+6,rect.height+6),GUIContent.none);
        GUI.BeginGroup(rect);
        GUI.DrawTexture(new Rect(0,0,lado,lado),captura);
        for(int i=1;i<recorrido.Count;i++)
            Linea(EnMapa(recorrido[i-1],lado),EnMapa(recorrido[i],lado));
        Color anterior=GUI.color;
        GUI.color=new Color(.48f,.9f,1);
        GUI.DrawTexture(new Rect(lado*.5f-4,lado*.5f-4,8,8),Texture2D.whiteTexture);
        GUI.color=anterior;
        GUI.EndGroup();
    }

    static bool GUIEventNoEsDibujo() => Event.current.type!=EventType.Repaint;

    Vector2 EnMapa(Vector3 punto,float lado)
    {
        var uv=visor.WorldToViewportPoint(punto);
        return new Vector2(uv.x*lado,(1-uv.y)*lado);
    }

    static void Linea(Vector2 a,Vector2 b)
    {
        var diferencia=b-a;
        var matriz=GUI.matrix;
        var color=GUI.color;
        GUI.color=new Color(.24f,.91f,.74f);
        GUIUtility.RotateAroundPivot(Mathf.Atan2(diferencia.y,diferencia.x)*Mathf.Rad2Deg,a);
        GUI.DrawTexture(new Rect(a.x,a.y-1.5f,diferencia.magnitude,3f),Texture2D.whiteTexture);
        GUI.matrix=matriz;
        GUI.color=color;
    }

    void OnDestroy()
    {
        if(actual==this) actual=null;
        if(captura!=null) Destroy(captura);
    }
}
