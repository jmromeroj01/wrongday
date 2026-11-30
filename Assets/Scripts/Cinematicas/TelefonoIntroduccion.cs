using UnityEngine;
using UnityEngine.UI;

internal sealed class TelefonoIntroduccion : MonoBehaviour
{
    readonly Text[] tarjetas=new Text[3];
    Material marco;
    Mesh placa;
    AudioSource audioTelefono;

    public static TelefonoIntroduccion Montar(Transform coche)
    {
        var soporte=new GameObject("Teléfono de la cinemática");
        soporte.transform.SetParent(coche,false);
        soporte.transform.SetLocalPositionAndRotation(new Vector3(.015f,1.30f,.52f),Quaternion.Euler(4,14,-3));
        var pantalla=soporte.AddComponent<TelefonoIntroduccion>();
        pantalla.Crear();
        return pantalla;
    }

    void Crear()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        marco=new Material(shader) {color=new Color(.08f,.09f,.105f)};
        placa=PresentacionMovil.CrearPlacaRedondeada();
        var cuerpo=new GameObject("Marco",typeof(MeshFilter),typeof(MeshRenderer));
        cuerpo.transform.SetParent(transform,false);
        cuerpo.transform.localScale=new Vector3(.149f,.267f,.014f);
        cuerpo.GetComponent<MeshFilter>().sharedMesh=placa;
        cuerpo.GetComponent<MeshRenderer>().sharedMaterial=marco;

        var ui=new GameObject("Pantalla de mensajes",typeof(RectTransform),typeof(Canvas));
        var rect=(RectTransform)ui.transform;
        rect.SetParent(transform,false);
        rect.localPosition=new Vector3(0,0,-.009f);
        rect.localScale=Vector3.one*.000405f;
        rect.sizeDelta=new Vector2(320,600);
        ui.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        Fondo(rect,new Rect(0,0,320,600),new Color(.038f,.065f,.086f));
        Etiqueta(rect,"MENSAJES",new Rect(19,59,282,48),27,new Color(.92f,.97f,1));
        Etiqueta(rect,"●   TELÉFONO",new Rect(19,26,282,31),15,new Color(.50f,.76f,.75f));
        for(int i=0;i<tarjetas.Length;i++)
        {
            int y=117+i*152;
            var tarjeta=Fondo(rect,new Rect(13,y,294,141),new Color(.10f,.19f,.23f));
            tarjetas[i]=Etiqueta(tarjeta,"",new Rect(12,9,270,123),19,Color.white);
            tarjeta.gameObject.SetActive(false);
        }
        audioTelefono=gameObject.AddComponent<AudioSource>();
        audioTelefono.clip=Resources.Load<AudioClip>("Movil/notificacion");
        audioTelefono.playOnAwake=false;
        audioTelefono.spatialBlend=.65f;
        audioTelefono.minDistance=1f;
        audioTelefono.volume=.85f;
    }

    public void Mostrar(int fila,string nombre,string mensaje)
    {
        tarjetas[fila].text=nombre+"\n"+mensaje;
        tarjetas[fila].transform.parent.gameObject.SetActive(true);
        if(audioTelefono.clip!=null) audioTelefono.PlayOneShot(audioTelefono.clip);
    }

    static RectTransform Fondo(RectTransform padre,Rect r,Color color)
    {
        var go=new GameObject("Fondo",typeof(RectTransform),typeof(Image));
        var rect=(RectTransform)go.transform;
        Colocar(rect,padre,r);
        var imagen=go.GetComponent<Image>();
        imagen.color=color;
        imagen.raycastTarget=false;
        return rect;
    }

    static Text Etiqueta(RectTransform padre,string contenido,Rect r,int tamaño,Color color)
    {
        var go=new GameObject("Texto",typeof(RectTransform),typeof(Text));
        Colocar((RectTransform)go.transform,padre,r);
        var texto=go.GetComponent<Text>();
        texto.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.fontSize=tamaño;
        texto.color=color;
        texto.alignment=TextAnchor.UpperLeft;
        texto.text=contenido;
        texto.raycastTarget=false;
        return texto;
    }

    static void Colocar(RectTransform rect,RectTransform padre,Rect r)
    {
        rect.SetParent(padre,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(r.x,-r.y);
        rect.sizeDelta=r.size;
    }

    void OnDestroy()
    {
        Destroy(marco);
        Destroy(placa);
    }
}
