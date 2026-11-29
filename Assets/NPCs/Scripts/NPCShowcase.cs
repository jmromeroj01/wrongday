using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public sealed class NPCShowcase : MonoBehaviour
{
    public Animator[] personajes;
    public AnimationClip[] clips;
    public string[] nombres;
    public Camera vista;
    public Vector3 vistaGeneral;
    PlayableGraph grafo;
    int actual, seleccionado=-1;
    Renderer[][] renderers;

    void Start()
    {
        renderers=new Renderer[personajes.Length][];
        for(int i=0;i<personajes.Length;i++) renderers[i]=personajes[i].GetComponentsInChildren<Renderer>(true);
        Reproducir(0);
    }
    void OnDestroy() { if (grafo.IsValid()) grafo.Destroy(); }

    public void Reproducir(int indice)
    {
        if (indice < 0 || indice >= clips.Length || clips[indice] == null) return;
        if (grafo.IsValid()) grafo.Destroy();
        actual=indice;
        grafo=PlayableGraph.Create("Comparar animaciones de los NPC");
        foreach (var actor in personajes)
        {
            var movimiento=AnimationClipPlayable.Create(grafo,clips[indice]);
            movimiento.SetApplyFootIK(false);
            actor.applyRootMotion=false;
            actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var salida=AnimationPlayableOutput.Create(grafo,actor.name,actor);
            salida.SetSourcePlayable(movimiento);
        }
        grafo.Play();
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(14,14,Mathf.Min(Screen.width-28,620),118),GUI.skin.box);
        GUILayout.Label("NPC Showcase   ·   " + nombres[actual]);
        GUILayout.BeginHorizontal();
        for(int i=0;i<nombres.Length;i++) if (GUILayout.Button(nombres[i])) Reproducir(i);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("Anterior")) Enfocar(seleccionado<0?personajes.Length-1:(seleccionado+personajes.Length-1)%personajes.Length);
        if(GUILayout.Button("Vista general")) Enfocar(-1);
        if(GUILayout.Button("Siguiente")) Enfocar((seleccionado+1)%personajes.Length);
        GUILayout.EndHorizontal();
        if(seleccionado>=0) GUILayout.Label(personajes[seleccionado].GetComponentInParent<NPCVisualCustomizer>().name);
        GUILayout.EndArea();
    }

    void Enfocar(int indice)
    {
        seleccionado=indice;
        for(int i=0;i<renderers.Length;i++)
            foreach(var renderer in renderers[i]) renderer.forceRenderingOff=indice>=0 && i!=indice;
        if (indice<0)
        {
            vista.transform.position=vistaGeneral;
            vista.transform.rotation=Quaternion.Euler(41f,180f,0f);
            vista.orthographicSize=4.8f;
            return;
        }
        var p=personajes[indice].transform.position;
        vista.transform.SetPositionAndRotation(p+new Vector3(0,1.13f,3.4f),Quaternion.Euler(1f,180f,0f));
        vista.orthographicSize=1.14f;
    }
}
