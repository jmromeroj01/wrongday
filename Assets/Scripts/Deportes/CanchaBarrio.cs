using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Toda la utilería está en el espacio local de la pista y se libera al salir.
internal sealed class CanchaBarrio : IDisposable
{
    public readonly Transform raiz, balon, marca;
    public readonly Material azul, coral, oro, verde;
    readonly Transform[] gradas = new Transform[3];
    readonly List<Object> recursos = new();
    readonly Dictionary<(Transform,Material),List<CombineInstance>> piezas = new();
    readonly Mesh cubo;
    readonly Material blanco, negro;
    readonly AudioSource audio;
    readonly AudioClip golpe, silbato, grada;
    public CanchaBarrio(Transform estadio)
    {
        raiz=new GameObject("Pachanga · pista municipal").transform;
        var centro=estadio.GetComponent<Renderer>().bounds.center;
        raiz.position=new Vector3(centro.x,estadio.position.y+.20f,centro.z);
        raiz.localScale=Vector3.one*.70f;
        cubo=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        blanco=Pintura("Cal",new Color(.97f,.96f,.86f));negro=Pintura("Grafito",new Color(.09f,.12f,.14f));
        azul=Pintura("Barrio",new Color(.05f,.59f,.86f));coral=Pintura("Visitantes",new Color(.96f,.24f,.13f));
        oro=Pintura("Portero local",new Color(1,.74f,.17f));verde=Pintura("Portero visitante",new Color(.37f,.8f,.28f));
        var pasto=Pintura("Césped",new Color(.20f,.52f,.30f));
        var franja=Pintura("Corte de césped",new Color(.24f,.57f,.32f));
        var cemento=Pintura("Graderío",new Color(.34f,.39f,.39f));
        Caja(raiz,new(0,-.32f,0),new(39,.32f,23),cemento);
        Caja(raiz,new(0,-.074f,0),new(40,.14f,24),pasto);
        for(int i=0;i<8;i+=2) Caja(raiz,new(-15.75f+i*4.5f,-.009f,0),new(4.5f,.023f,20),franja);
        Rectangulo(-18,-10,18,10);Linea(new(0,.026f,-10),new(0,.026f,10),.095f,blanco);
        for(int i=0;i<40;i++)
        {
            float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;
            Linea(new(2.85f*Mathf.Cos(a),.026f,2.85f*Mathf.Sin(a)),new(2.85f*Mathf.Cos(b),.026f,2.85f*Mathf.Sin(b)),.09f,blanco);
        }
        Caja(raiz,new(0,.025f,0),new(.22f,.03f,.22f),blanco);
        foreach(int s in new[]{-1,1})
        {
            Rectangulo(s*18,-4.5f,s*13.8f,4.5f);
            float x=s*18,tras=x+s*1.1f, h=PartidoBarrio.Larguero,z=PartidoBarrio.Poste;
            foreach(float lado in new[]{-z,z})
            {
                Linea(new(x,0,lado),new(x,h,lado),.10f,blanco);
                Linea(new(x,h,lado),new(tras,h*.80f,lado),.065f,blanco);
                Linea(new(tras,0,lado),new(tras,h*.80f,lado),.06f,blanco);
            }
            Linea(new(x,h,-z),new(x,h,z),.10f,blanco);
            for(int i=0;i<=16;i++)
            {
                float l=Mathf.Lerp(-z,z,i/16f);
                Linea(new(tras,0,l),new(tras,h*.80f,l),.022f,blanco);
                Linea(new(tras,h*.80f,l),new(x,h,l),.018f,blanco);
            }
            for(int j=0;j<=6;j++)
            {
                float y=h*.8f*j/6;
                Linea(new(tras,y,-z),new(tras,y,z),.022f,blanco);
            }
        }
        var piel=new[]{Pintura("Ocre",new(.67f,.42f,.29f)),Pintura("Arena",new(.92f,.73f,.53f)),Pintura("Cobre",new(.44f,.27f,.20f))};
        Material[] camisetas={azul,coral,oro,verde,blanco};
        for(int fila=0;fila<3;fila++)
        {
            gradas[fila]=new GameObject("Afición · fila "+(fila+1)).transform;
            gradas[fila].SetParent(raiz,false);
            float z=12.3f+fila*.95f, y=.45f+fila*.48f;
            Caja(raiz,new(0,y*.5f,z),new(37,y,.96f),cemento);
            for(int j=0;j<25;j++)
            {
                if((j+fila*2)%9==0) continue;
                float x=(j-12)*1.32f+.12f*Mathf.Sin(j*7+fila);
                var hincha=gradas[(j+fila)%3];
                if(!hincha) hincha=gradas[fila];
                var camiseta=camisetas[(j*3+fila)%5]; var tez=piel[(j+fila)%3];
                Caja(hincha,new(x,y+.32f,z),new(.45f,.61f,.31f),camiseta);
                Caja(hincha,new(x,y+.83f,z-.02f),new(.30f,.35f,.29f),tez);
                Caja(hincha,new(x,y+1,z),new(.32f,.11f,.30f),negro);
                foreach(int l in new[]{-1,1})
                {
                    Caja(hincha,new(x+l*.13f,y+.02f,z-.19f),new(.19f,.24f,.51f),negro);
                    Vector3 mano=new(x+l*.39f,y+((j%4==0)?.84f:.32f),z-.19f);
                    CajaEntre(hincha,new(x+l*.21f,y+.55f,z),mano,.12f,camiseta);
                    Caja(hincha,mano,Vector3.one*.14f,tez);
                }
            }
        }
        Unir();
        balon=new GameObject("Balón de paneles").transform;balon.SetParent(raiz,false);
        BalonDeCuero();
        marca=new GameObject("Indicador del capitán").transform;marca.SetParent(raiz,false);
        var aro=marca.gameObject.AddComponent<LineRenderer>();
        aro.sharedMaterial=oro;aro.loop=true;aro.useWorldSpace=false;aro.widthMultiplier=.065f;aro.positionCount=32;
        for(int i=0;i<32;i++) aro.SetPosition(i,new Vector3(Mathf.Cos(i*Mathf.PI/16)*.48f,.035f,Mathf.Sin(i*Mathf.PI/16)*.48f));
        // Iluminación local para disputar partidos también de noche.
        foreach(int signo in new[]{-1,1})
        {
            var foco=new GameObject("Foco de pista").AddComponent<Light>();
            foco.transform.SetParent(raiz,false);foco.transform.localPosition=new(signo*11,9,-3);
            foco.type=LightType.Point;foco.range=27;foco.intensity=18;foco.color=new Color(.94f,.96f,1);
        }
        audio=raiz.gameObject.AddComponent<AudioSource>(); audio.playOnAwake=false;
        golpe=Sonido("Contacto",.14f,0);silbato=Sonido("Silbato",.38f,1);grada=Sonido("Ovación",1.15f,2);
    }

    Material Pintura(string nombre,Color color)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=nombre,color=color};
        m.SetFloat("_Smoothness",.13f);recursos.Add(m);return m;
    }
    void Caja(Transform padre,Vector3 p,Vector3 tam,Material mat) => Pieza(padre,p,Quaternion.identity,tam,mat);
    void Pieza(Transform padre,Vector3 p,Quaternion q,Vector3 tam,Material mat)
    {
        var k=(padre,mat);
        if(!piezas.TryGetValue(k,out var lista)) piezas[k]=lista=new();
        lista.Add(new CombineInstance{mesh=cubo,transform=Matrix4x4.TRS(p,q,tam)});
    }
    void Rectangulo(float x,float z,float x2,float z2)
    {
        Vector3 a=new(x,.024f,z),b=new(x2,.024f,z),c=new(x2,.024f,z2),d=new(x,.024f,z2);
        Linea(a,b,.085f,blanco);Linea(b,c,.085f,blanco);Linea(c,d,.085f,blanco);Linea(d,a,.085f,blanco);
    }
    void Linea(Vector3 a,Vector3 b,float ancho,Material mat) => CajaEntre(raiz,a,b,ancho,mat);
    void CajaEntre(Transform padre,Vector3 a,Vector3 b,float ancho,Material mat)
    {
        var delta=b-a;
        Pieza(padre,(a+b)*.5f,Quaternion.FromToRotation(Vector3.forward,delta.normalized),
            new Vector3(ancho, a.y==b.y && a.y<.04f?.018f:ancho,delta.magnitude),mat);
    }
    void Unir()
    {
        foreach(var par in piezas)
        {
            var obj=new GameObject(par.Key.Item2.name);
            obj.transform.SetParent(par.Key.Item1,false);
            var mesh=new Mesh{name=obj.name};mesh.CombineMeshes(par.Value.ToArray());
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=par.Key.Item2;recursos.Add(mesh);
        }
        piezas.Clear();
    }
    void BalonDeCuero()
    {
        // Los veinte hexágonos y doce pentágonos nacen de truncar un icosaedro.
        float g=(1+Mathf.Sqrt(5))*.5f;
        Vector3[] v={new(-1,g,0),new(1,g,0),new(-1,-g,0),new(1,-g,0),new(0,-1,g),new(0,1,g),
            new(0,-1,-g),new(0,1,-g),new(g,0,-1),new(g,0,1),new(-g,0,-1),new(-g,0,1)};
        var verts=new List<Vector3>();var indices=new[]{new List<int>(),new List<int>()};
        Vector3 Corte(int a,int b)=>(2*v[a]+v[b]).normalized*.185f;
        void Panel(List<Vector3> cara,int color)
        {
            Vector3 n=Vector3.zero;foreach(var p in cara)n+=p;n.Normalize();
            Vector3 u=Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized,w=Vector3.Cross(n,u);
            cara.Sort((a,b)=>Mathf.Atan2(Vector3.Dot(a,w),Vector3.Dot(a,u)).CompareTo(Mathf.Atan2(Vector3.Dot(b,w),Vector3.Dot(b,u))));
            int primero=verts.Count;verts.AddRange(cara);
            for(int i=1;i<cara.Count-1;i++){indices[color].Add(primero);indices[color].Add(primero+i);indices[color].Add(primero+i+1);}
        }
        for(int a=0;a<12;a++)
        {
            var pentagono=new List<Vector3>();
            for(int b=0;b<12;b++)
                if((v[a]-v[b]).sqrMagnitude>3.9f && (v[a]-v[b]).sqrMagnitude<4.1f)
                {
                    pentagono.Add(Corte(a,b));
                    if(b<=a)continue;
                    for(int c=b+1;c<12;c++)
                        if((v[a]-v[c]).sqrMagnitude<4.1f && (v[b]-v[c]).sqrMagnitude<4.1f)
                            Panel(new(){Corte(a,b),Corte(b,a),Corte(a,c),Corte(c,a),Corte(b,c),Corte(c,b)},0);
                }
            Panel(pentagono,1);
        }
        var mesh=new Mesh{name="Balón"};mesh.SetVertices(verts);mesh.subMeshCount=2;
        mesh.SetTriangles(indices[0],0);mesh.SetTriangles(indices[1],1);mesh.RecalculateNormals();
        balon.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        balon.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{blanco,negro};recursos.Add(mesh);
    }
    AudioClip Sonido(string nombre,float duracion,int tipo)
    {
        const int hz=22050;var datos=new float[(int)(hz*duracion)];var azar=new System.Random(107);float filtro=0;
        for(int i=0;i<datos.Length;i++)
        {
            float t=(float)i/hz,p=t/duracion,ruido=(float)azar.NextDouble()*2-1;
            filtro=Mathf.Lerp(filtro,ruido,.2f);
            datos[i]=tipo switch{
                0=>(Mathf.Sin(2*Mathf.PI*(97*t-140*t*t))*.65f+ruido*.22f)*Mathf.Exp(-32*t),
                1=>Mathf.Sin(2*Mathf.PI*2380*t+.8f*Mathf.Sin(t*67))*.23f*Mathf.Sin(p*Mathf.PI),
                _=>(filtro+Mathf.Sin(700*t)*.045f)*Mathf.Sin(p*Mathf.PI)
            };
        }
        var clip=AudioClip.Create(nombre,datos.Length,1,hz,false);clip.SetData(datos,0);recursos.Add(clip);return clip;
    }
    public void Silbar()=>audio.PlayOneShot(silbato,.55f);
    public void Toque(float volumen)=>audio.PlayOneShot(golpe,volumen);
    public void Celebrar()=>audio.PlayOneShot(grada,.8f);
    public void AnimarPublico(float t,float festejo)
    {
        for(int i=0;i<3;i++) gradas[i].localPosition=Vector3.up*(Mathf.Abs(Mathf.Sin(t*(festejo>0?7:2)+i))*(festejo>0?.30f:.035f));
    }
    public void Dispose()
    {
        if(raiz){raiz.gameObject.SetActive(false);Object.Destroy(raiz.gameObject);}
        foreach(var recurso in recursos) Object.Destroy(recurso);
    }
}
