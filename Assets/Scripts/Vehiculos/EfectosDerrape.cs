using UnityEngine;

public sealed class EfectosDerrape : MonoBehaviour
{
    readonly ParticleSystem[] ruedas = new ParticleSystem[2];
    AudioSource chirrido;
    AudioClip sonido;
    Material humo;
    Texture2D nube;

    public void Preparar(BoxCollider caja)
    {
        nube = new Texture2D(32,32,TextureFormat.RGBA32,false);
        nube.wrapMode = TextureWrapMode.Clamp;
        for (int y=0;y<32;y++)
        for (int x=0;x<32;x++)
        {
            float distancia = new Vector2(x-15.5f,y-15.5f).magnitude/15.5f;
            float opacidad = 1-Mathf.SmoothStep(0,1,distancia);
            nube.SetPixel(x,y,new Color(1,1,1,opacidad));
        }
        nube.Apply(false,true);
        humo = new Material(Shader.Find("Sprites/Default")) {mainTexture=nube};
        for (int i=0;i<ruedas.Length;i++)
        {
            var origen=new GameObject(i==0?"Humo rueda izquierda":"Humo rueda derecha").transform;
            origen.SetParent(caja.transform,false);
            var e=caja.size*.5f;
            origen.localPosition=caja.center+new Vector3((i==0?-1:1)*e.x*.86f,-e.y+.12f,-e.z*.67f);
            var ps=ruedas[i]=origen.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.45f,.85f);
            main.startSize=new ParticleSystem.MinMaxCurve(.32f,.6f);
            main.startColor=new Color(.74f,.75f,.76f,.40f);
            main.startSpeed=0;
            main.maxParticles=34;
            var forma=ps.shape;
            forma.enabled=false;
            var velocidad=ps.velocityOverLifetime;
            velocidad.enabled=true;
            velocidad.space=ParticleSystemSimulationSpace.World;
            velocidad.y=.8f;
            var tam=ps.sizeOverLifetime;
            tam.enabled=true;
            tam.size=new ParticleSystem.MinMaxCurve(2.4f,AnimationCurve.Linear(0,.35f,1,1));
            var color=ps.colorOverLifetime;
            color.enabled=true;
            var gradiente=new Gradient();
            gradiente.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
            color.color=gradiente;
            var emision=ps.emission;
            emision.rateOverTime=0;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=humo;
            ps.Play();
        }
        const int hz=22050;
        var datos=new float[hz];
        var azar=new System.Random(872);
        float ruido=0;
        for (int i=0;i<hz;i++)
        {
            float fase=2*Mathf.PI*i/hz;
            ruido=Mathf.Lerp(ruido,(float)azar.NextDouble()*2-1,.38f);
            datos[i]=(.19f*Mathf.Sin(870*fase+4*Mathf.Sin(17*fase))+.31f*ruido)
                *Mathf.Clamp01(Mathf.Min(i,hz-1-i)/140f);
        }
        sonido=AudioClip.Create("Fricción de neumáticos",hz,1,hz,false);
        sonido.SetData(datos,0);
        chirrido=gameObject.AddComponent<AudioSource>();
        chirrido.playOnAwake=false;
        chirrido.loop=true;
        chirrido.clip=sonido;
        chirrido.spatialBlend=.4f;
        chirrido.volume=0;
    }

    public void Ajustar(float intensidad)
    {
        foreach(var rueda in ruedas)
        {
            var emision=rueda.emission;
            emision.rateOverTime=intensidad*38;
        }
        chirrido.volume=Mathf.MoveTowards(chirrido.volume,intensidad*.8f,Time.fixedDeltaTime*4);
        chirrido.pitch=.85f+intensidad*.35f;
        if (chirrido.volume>0 && !chirrido.isPlaying) chirrido.Play();
        if (chirrido.volume==0 && chirrido.isPlaying) chirrido.Stop();
    }

    void OnDestroy()
    {
        foreach(var rueda in ruedas) if (rueda) Destroy(rueda.gameObject);
        if (chirrido) { chirrido.Stop(); Destroy(chirrido); }
        Destroy(sonido);
        Destroy(humo);
        Destroy(nube);
    }
}