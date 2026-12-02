using UnityEngine;

internal sealed class AnimacionFutbolista
{
    readonly Transform jugador;
    readonly Animator animador;
    readonly Transform[] huesos;
    readonly Quaternion[] baseLocal;
    bool posado;
    static readonly HumanBodyBones[] articulaciones={HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,
        HumanBodyBones.LeftUpperLeg,HumanBodyBones.Spine,HumanBodyBones.RightUpperArm,HumanBodyBones.LeftUpperArm};
    public AnimacionFutbolista(GameObject modelo,RuntimeAnimatorController controlador,Transform padre,
        Material camiseta,int dorsal)
    {
        var copia=Object.Instantiate(modelo,padre,false);copia.name="Dorsal "+dorsal;
        jugador=copia.transform;jugador.localScale=Vector3.one*(1.14f+.025f*(dorsal%4));
        animador=copia.GetComponentInChildren<Animator>();
        animador.runtimeAnimatorController=controlador;animador.applyRootMotion=false;
        animador.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        animador.SetBool("IsGrounded",true);
        foreach(var piel in copia.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var materiales=piel.sharedMaterials;
            for(int i=0;i<materiales.Length;i++)
            {
                string nombre=materiales[i]?materiales[i].name.ToLowerInvariant():"";
                if(nombre.Contains("traje")||nombre.Contains("camisa")||nombre.Contains("raso"))
                    materiales[i]=camiseta;
            }
            piel.sharedMaterials=materiales;
        }
        huesos=new Transform[articulaciones.Length];baseLocal=new Quaternion[huesos.Length];
        if(animador.isHuman)
            for(int i=0;i<huesos.Length;i++) huesos[i]=animador.GetBoneTransform(articulaciones[i]);
    }
    public void Mover(PartidoBarrio.Futbolista f,float dt)
    {
        if(posado)
            for(int i=0;i<huesos.Length;i++) if(huesos[i]) huesos[i].localRotation=baseLocal[i];
        posado=false;
        jugador.localPosition=new Vector3(f.punto.x,0,f.punto.y);
        var giro=Quaternion.LookRotation(new Vector3(f.frente.x,0,f.frente.y));
        jugador.localRotation=dt<=0?giro:Quaternion.RotateTowards(jugador.localRotation,giro,dt*700);
        animador.SetFloat("Speed",f.velocidad.magnitude,.09f,Mathf.Max(.001f,dt));
    }
    public void Posar(PartidoBarrio.Futbolista f)
    {
        if(f.restanteGesto<=0 || f.duracionGesto<=0) return;
        for(int i=0;i<huesos.Length;i++) if(huesos[i]) baseLocal[i]=huesos[i].localRotation;
        posado=true;
        float t=1-f.restanteGesto/f.duracionGesto,onda=Mathf.Sin(t*Mathf.PI);
        Vector3 eje=jugador.right,frente=jugador.forward;
        switch(f.gesto)
        {
            case PartidoBarrio.Gesto.Disparo:
            case PartidoBarrio.Gesto.Toque:
                float fuerza=f.gesto==PartidoBarrio.Gesto.Disparo?1:.52f;
                Girar(0,eje,(t<.26f?32*Mathf.Sin(t/.26f*Mathf.PI):-65*Mathf.Sin((t-.26f)/.74f*Mathf.PI))*fuerza);
                Girar(1,eje,34*onda*fuerza);Girar(3,frente,14*onda*fuerza);
                Girar(4,frente,-27*onda);Girar(5,frente,35*onda);break;
            case PartidoBarrio.Gesto.Recorte:
                Girar(0,frente,24*onda);Girar(2,eje,-20*onda);Girar(3,frente,-23*onda);break;
            case PartidoBarrio.Gesto.Entrada:
                Girar(0,eje,-46*onda);Girar(2,eje,25*onda);Girar(3,eje,24*onda);break;
            case PartidoBarrio.Gesto.Parada:
                Girar(3,frente,26*onda);Girar(4,eje,-65*onda);Girar(5,eje,-72*onda);break;
        }
    }
    void Girar(int i,Vector3 eje,float grados)
    {
        if(huesos[i]) huesos[i].rotation=Quaternion.AngleAxis(grados,eje)*huesos[i].rotation;
    }
}
