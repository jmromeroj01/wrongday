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
    float rumboMapa;   // hacia dónde mira el minimapa (estilo GTA: el mapa gira y la flecha se queda fija)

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

    // Destino marcado ahora mismo (lo usa MarcadorObjetivo para dibujar el punto en el mundo)
    public static bool Destino(out Vector3 punto)
    {
        punto = default;
        if (actual == null || !actual.activa) return false;
        punto = actual.destino;
        return true;
    }

    public static void Quitar()
    {
        if(actual==null) return;
        actual.activa=false;
        actual.recorrido.Clear();
    }

    void Update()
    {
        ActualizarMinimapa();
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
    }

    // Minimapa al estilo GTA: siempre visible, centrado en el jugador y girando con la cámara,
    // de modo que lo que tienes delante siempre queda hacia arriba. Al volante se aleja un poco con la velocidad.
    void ActualizarMinimapa()
    {
        if(jugador==null) return;
        if(visor==null) CrearVisor();
        visor.enabled=!PausaJuego.Activa && !TransicionEscena.EnCurso;
        visor.transform.position=LocalesCiudad.PosicionDeMapa(jugador.position)+Vector3.up*105f;
        float rumbo=jugador.eulerAngles.y;
        if(ConduccionCiudad.CamaraConductor!=null) rumbo=ConduccionCiudad.CamaraConductor.transform.eulerAngles.y;
        float suave=1f-Mathf.Exp(-10f*Time.unscaledDeltaTime);
        rumboMapa=Mathf.LerpAngle(rumboMapa,rumbo,suave);
        visor.transform.rotation=Quaternion.Euler(90f,rumboMapa,0f);
        float tamaño=ConduccionCiudad.AlVolante ? Mathf.Lerp(46f,66f,Mathf.Clamp01(ConduccionCiudad.RapidezCoche/22f)) : 41f;
        visor.orthographicSize=Mathf.Lerp(visor.orthographicSize,tamaño,1f-Mathf.Exp(-2f*Time.unscaledDeltaTime));
    }

    // ── Para la persecución de la campaña: caminos por las calles reales del mapa ──

    // Centros de calle por los que hay que pasar para ir de un sitio a otro (vacío si no hay camino)
    public static List<Vector3> Camino(Vector3 desde,Vector3 hasta)
    {
        var lista=new List<Vector3>();
        if(actual==null || actual.enlaces==null) return lista;
        int origen=actual.Cercano(desde), fin=actual.Cercano(hasta);
        if(origen<0 || fin<0) return lista;
        actual.BuscarNodos(origen,fin,lista);
        return lista;
    }

    // El punto de calle (sobre los tramos entre cruces) más cercano a "punto". Lo usan los coches
    // de policía para pararse en la calzada y no meterse en la acera o encima de alguien.
    public static Vector3 PuntoEnCalle(Vector3 punto)
    {
        if(actual==null || actual.enlaces==null) return punto;
        int nodo=actual.Cercano(new Vector3(punto.x,0,punto.z));
        return nodo<0 ? punto : actual.ProyectarEnCalle(new Vector3(punto.x,0,punto.z),nodo);
    }

    // Un cruce o tramo de calle que esté entre "minimo" y "maximo" metros de "cerca"
    public static bool PuntoDeCalle(Vector3 cerca,float minimo,float maximo,out Vector3 punto)
    {
        punto=cerca;
        if(actual==null || actual.enlaces==null) return false;
        var validos=new List<Vector3>();
        for(int i=0;i<actual.centros.Count;i++)
        {
            if(actual.enlaces[i].Count==0) continue;
            float distancia=Vector3.Distance(actual.centros[i],new Vector3(cerca.x,0,cerca.z));
            if(distancia>=minimo && distancia<=maximo) validos.Add(actual.centros[i]);
        }
        if(validos.Count==0) return false;
        punto=validos[Random.Range(0,validos.Count)];
        return true;
    }

    // A* sencillo sobre los tramos de calle. Rellena "lista" con los centros del camino.
    bool BuscarNodos(int origen,int fin,List<Vector3> lista)
    {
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
        if(float.IsPositiveInfinity(precios[fin])) return false;
        for(int nodo=fin;nodo>=0;nodo=previos[nodo]) lista.Add(centros[nodo]);
        lista.Reverse();
        return true;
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
        if(!BuscarNodos(origen,fin,recorrido)) return;
        recorrido.Insert(0,ProyectarEnCalle(ultimoOrigen,origen));
        recorrido.Add(ProyectarEnCalle(destino,fin));
        if(visor==null) CrearVisor();
    }

    void CrearVisor()
    {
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
        if(visor==null || jugador==null || PausaJuego.Activa || IntroduccionCiudad.EnCinematica
            || TransicionEscena.EnCurso || ActividadesCiudad.TapaElHud || GUIEventNoEsDibujo()) return;
        float lado=Mathf.Clamp(Screen.height*.27f,130,250);
        var rect=new Rect(Screen.width-lado-24,24,lado,lado);
        // Marco fino de papel y una sombra suave, en vez de la caja por defecto de Unity
        EstiloWD.Plano(new Rect(rect.x-2,rect.y-2,rect.width+4,rect.height+4),new Color(0,0,0,.45f));
        EstiloWD.Plano(new Rect(rect.x-1,rect.y-1,rect.width+2,1),EstiloWD.PapelApagado);
        EstiloWD.Plano(new Rect(rect.x-1,rect.yMax,rect.width+2,1),EstiloWD.PapelApagado);
        EstiloWD.Plano(new Rect(rect.x-1,rect.y,1,rect.height),EstiloWD.PapelApagado);
        EstiloWD.Plano(new Rect(rect.xMax,rect.y,1,rect.height),EstiloWD.PapelApagado);
        GUI.BeginGroup(rect);
        GUI.DrawTexture(new Rect(0,0,lado,lado),captura);
        if(activa)
            for(int i=1;i<recorrido.Count;i++)
                Linea(EnMapa(recorrido[i-1],lado),EnMapa(recorrido[i],lado));
        Color anterior=GUI.color;
        // Flecha del jugador fija en el centro apuntando hacia arriba: es el mapa el que gira (estilo GTA)
        if(texturaFlecha==null) texturaFlecha=CrearFlecha();
        var centro=new Vector2(lado*.5f,lado*.5f);
        GUI.color=EstiloWD.Ambar;
        GUI.DrawTexture(new Rect(centro.x-9,centro.y-11,18,22),texturaFlecha);
        // "N" en el borde, señalando dónde queda el norte del mapa (+Z)
        float angulo=-rumboMapa*Mathf.Deg2Rad;
        var haciaNorte=new Vector2(Mathf.Sin(angulo),-Mathf.Cos(angulo));
        float alcance=lado*.5f-11f;
        float k=alcance/Mathf.Max(Mathf.Abs(haciaNorte.x),Mathf.Abs(haciaNorte.y));
        var norte=centro+haciaNorte*k;
        EstiloWD.Plano(new Rect(norte.x-9,norte.y-9,18,18),new Color(0,0,0,.6f));
        GUI.color=Color.white;
        EstiloWD.Texto(new Rect(norte.x-9,norte.y-9,18,18),"N",EstiloWD.Estilo(EstiloWD.Letra.Negrita,12,EstiloWD.Papel,TextAnchor.MiddleCenter));
        GUI.color=anterior;
        GUI.EndGroup();
    }

    static bool GUIEventNoEsDibujo() => Event.current.type!=EventType.Repaint;

    Texture2D texturaFlecha;

    // Dibuja una flecha blanca (punta hacia arriba) con un borde oscuro para que se vea sobre cualquier calle
    static Texture2D CrearFlecha()
    {
        int ancho=18, alto=22;
        var textura=new Texture2D(ancho,alto,TextureFormat.RGBA32,false);
        textura.filterMode=FilterMode.Bilinear;
        for(int y=0;y<alto;y++)
        {
            for(int x=0;x<ancho;x++)
            {
                // y=alto-1 es la parte de arriba de la textura (la punta)
                float desdeArriba=alto-1-y;
                float mitad=(ancho-1)*.5f;
                float anchoFila=desdeArriba/(alto-1)*mitad;
                float distancia=Mathf.Abs(x-mitad);
                // la base tiene una muesca en el centro para que parezca una flecha de GPS
                bool enMuesca=desdeArriba>alto*.7f && distancia<(desdeArriba-alto*.7f)*1.2f;
                Color color=Color.clear;
                if(distancia<=anchoFila && !enMuesca)
                {
                    if(distancia>anchoFila-1.6f || desdeArriba<1.5f) color=new Color(.05f,.05f,.08f,1);
                    else color=Color.white;
                }
                textura.SetPixel(x,y,color);
            }
        }
        textura.Apply();
        return textura;
    }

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
