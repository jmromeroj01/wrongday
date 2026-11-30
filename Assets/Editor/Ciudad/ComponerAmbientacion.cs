using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// Se ejecuta únicamente en el editor. No escribe en la escena ni modifica los prefabs de origen.
public sealed class ComponerAmbientacion
{
    public enum Zona { Casa, Chalets, Parques, Centro, Comercios, Industria, Afueras }
    public const string Datos = "Assets/Resources/AmbientacionMapa";
    const string Materiales = "Assets/Modelos/AmbientacionMapa";
    const string Montana = "Assets/Holotna/Mountain/";
    const string Ciudad = "Assets/SimplePoly City - Low Poly Assets/Prefab/";
    static readonly Vector2[] accesos = {
        new(46,51), new(69,86), new(90,69), new(112,16), new(69,27), new(329,41), new(91,111),
        new(29,68), new(328,96), new(46,68), new(68,15), new(112,42), new(83,232), new(128,216),
        new(-108,76), new(-172,76), new(328,79), new(412,-66), new(232,216), new(82,8),
        new(66,25), new(92,66), new(333,45), new(331,88)
    };
    enum Tipo { Hierba, Espiga, Flor, FlorClara, Mata, Guijarros, Roca, Arbol, Banco, Papelera, Maceta, Losa }
    sealed class Pieza
    {
        public Mesh malla;
        public int submalla;
        public Material material;
        public Matrix4x4 local;
    }
    sealed class Modelo
    {
        public Bounds caja;
        public List<Pieza> piezas = new();
    }
    sealed class Grupo
    {
        public Pieza pieza;
        public List<Matrix4x4> poses = new();
        public Bounds caja;
        public float alcance;
        public bool sombra;
    }
    readonly Dictionary<Tipo, Modelo> modelos = new();
    readonly Dictionary<(int,int,Mesh,int,Material), Grupo> grupos = new();
    readonly Dictionary<Vector2Int,List<(Vector2,float)>> ocupados = new();
    readonly RaycastHit[] impactos = new RaycastHit[32];
    readonly Collider[] obstaculos = new Collider[96];
    readonly System.Random azar;
    readonly Zona zona;
    readonly float densidad;
    int total;
    float Rango(float a, float b) => Mathf.Lerp(a,b,(float)azar.NextDouble());
    static Vector2 XZ(Vector3 p) => new(p.x,p.z);

    public static string Ruta(Zona z) => Datos + "/" + z + ".asset";
    public static void Generar(Zona z, float densidad)
    {
        if (Application.isPlaying || SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != AmbientacionMapa.Mapa)
            throw new InvalidOperationException("Abre únicamente MapaV1 en modo edición.");
        Physics.SyncTransforms();
        CrearCarpeta(Datos);
        CrearCarpeta(Materiales);
        var compositor = new ComponerAmbientacion(z, densidad);
        compositor.Componer();
        compositor.Guardar();
    }
    static void CrearCarpeta(string ruta)
    {
        if (!AssetDatabase.IsValidFolder(ruta))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(ruta).Replace('\\','/'), Path.GetFileName(ruta));
    }
    ComponerAmbientacion(Zona z,float cantidad)
    {
        zona = z;
        densidad = Mathf.Clamp(cantidad,.25f,2);
        azar = new System.Random(7103 + (int)z * 967);
    }

    void Componer()
    {
        switch (zona)
        {
            case Zona.Casa:
                // Dos borduras interrumpidas alrededor del acceso y un jardín de sombra al fondo.
                BuscarHueco(Tipo.Maceta,new(194,255),.7f,0,2,out _);
                Sendero(new(187,292),new(199,302),10);
                Bordura(new(183,254),new(197,254),13,1.25f);
                Bordura(new(207,254),new(217,254),9,.85f);
                Bordura(new(183,262),new(183,294),19,1.25f);
                Bordura(new(189,305),new(220,305),20,1.6f);
                Macizo(new(191,298),3.5f,35);
                Macizo(new(213,293),2.3f,20);
                break;
            case Zona.Chalets:
                foreach (float x in new[]{22f,48f,75f,103f,142f,168f,193f,217f,265f,295f})
                foreach (float z in new[]{250f,330f})
                {
                    if(z==250 && x>=135 && x<240 || z==330 && x<125) continue;
                    Bordura(new(x-9,z+12),new(x-9,z+24),7,.8f);
                    Macizo(new(x+4,z+26),2.4f,18);
                    Bordura(new(x-8,z+35),new(x+4,z+35),7,.9f);
                }
                AlrededorDeArboles(new Rect(-170,-100,480,495),85);
                break;
            case Zona.Parques:
                foreach (float x in new[]{60f,180f})
                {
                    // El eje de bancos en Z=140 queda abierto como paseo.
                    Descanso(new(x-9,150),180);
                    BuscarHueco(Tipo.Arbol,new(x+11,150),3.4f,35,5,out _);
                    Sendero(new(x-12,148),new(x+9,151),17);
                    Bordura(new(x-15,132),new(x+15,132),21,1.65f);
                    Bordura(new(x-15,149),new(x+15,149),20,2);
                    Macizo(new(x-8,153),4,45);
                    Macizo(new(x+10,128),3.8f,38);
                }
                AlrededorDeArboles(new Rect(-30,117,246,76),80);
                break;
            case Zona.Centro:
                Descanso(new(-132,61),90);
                BuscarHueco(Tipo.Maceta,new(-133,55),.85f,0,5,out _);
                AlrededorDeArboles(new Rect(-156,-18,275,132),48);
                Bordura(new(-132,49),new(-132,70),12,1);
                break;
            case Zona.Comercios:
                MobiliarioComercial();
                foreach (float x in new[]{255f,305f})
                {
                    Bordura(new(x-2,97),new(x-2,108),10,.95f);
                    Macizo(new(x+2,106),2,16);
                }
                // Los flancos del supermercado miran hacia el aparcamiento.
                AlrededorDeArboles(new Rect(230,83,89,38),30);
                break;
            case Zona.Industria:
                AlrededorDeArboles(new Rect(315,-118,122,327),56);
                foreach(float z in new[]{-81f,-36f,58f,126f,167f})
                    Bordura(new(378,z),new(395,z+3),9,1.8f);
                break;
            case Zona.Afueras:
                // Cuatro corredores desiguales al pie de la sierra. Los claros separan las manchas.
                foreach(var p in new[]{new Vector2(-202,70),new(-125,-152),new(133,435),new(440,211)})
                    for(int i=0;i<32;i++)
                    {
                        var eje = p.x < -190 || p.x > 400 ? Vector2.up : Vector2.right;
                        var centro = p + eje * (i-16)*8 + new Vector2(Rango(-9,9),Rango(-7,7));
                        Macizo(centro,Rango(2.3f,5.7f),18);
                        if(i%5==0) Colocar(Tipo.Roca,centro,Rango(.55f,1.15f),Rango(0,360));
                    }
                break;
        }
    }

    // Reutiliza la composición de los árboles existentes, con un arco abierto en el sotobosque.
    void AlrededorDeArboles(Rect rect,int maximo)
    {
        var arboles = SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<Transform>(false))
            .Where(t=>t.name.StartsWith("Natures_") && t.name.Contains("Tree") && rect.Contains(XZ(t.position)))
            .Select(t=>XZ(t.position)).Distinct().OrderBy(p=>p.x).ThenBy(p=>p.y).ToList();
        for (int i=0;i<Mathf.Min(maximo,arboles.Count);i++)
        {
            Vector2 pie=arboles[i*arboles.Count/Mathf.Min(maximo,arboles.Count)];
            if(zona==Zona.Chalets && (pie.y<244 || pie.x>180 && pie.x<230 && pie.y<310)) continue;
            float inicio=Rango(0,6.28f), radio=Rango(2.2f,3.2f);
            for(int a=0;a<4;a++)
            {
                float angulo=inicio+a*.51f;
                Macizo(pie+new Vector2(Mathf.Cos(angulo),Mathf.Sin(angulo))*radio,.9f,5);
            }
        }
    }
    void Bordura(Vector2 desde,Vector2 hasta,int manchas,float ancho)
    {
        for(int i=0;i<manchas;i++)
        {
            float t=(i+.5f)/manchas;
            Vector2 normal=Vector2.Perpendicular((hasta-desde).normalized);
            Macizo(Vector2.Lerp(desde,hasta,t)+normal*Mathf.Sin(t*8)*ancho*.45f,ancho,5);
        }
    }
    void Macizo(Vector2 centro,float radio,int cantidad)
    {
        Tipo flor = azar.Next(4)==0 ? Tipo.FlorClara : Tipo.Flor;
        bool seco=zona==Zona.Industria || zona==Zona.Afueras;
        for(int i=0;i<Mathf.RoundToInt(cantidad*densidad);i++)
        {
            float t=Rango(0,Mathf.PI*2), r=Mathf.Sqrt(Rango(0,1))*radio;
            var punto=centro+new Vector2(Mathf.Cos(t)*r,Mathf.Sin(t)*r*.72f);
            float v=Rango(0,1);
            Tipo tipo=v<.42f ? Tipo.Hierba : v<.62f ? Tipo.Espiga : v<.87f && !seco ? flor :
                v<.85f || v>.96f ? Tipo.Guijarros : Tipo.Mata;
            float alto=tipo switch {
                Tipo.Hierba => Rango(.15f,.32f), Tipo.Espiga => Rango(.27f,.48f),
                Tipo.Mata => Rango(.35f,.72f), Tipo.Guijarros => Rango(.09f,.21f), _ => Rango(.24f,.42f)
            };
            Colocar(tipo,punto,alto,Rango(0,360));
        }
    }
    void Descanso(Vector2 punto,float giro)
    {
        if(!BuscarHueco(Tipo.Banco,punto,.87f,giro,6,out var asiento)) return;
        Vector2 lado=XZ(Quaternion.Euler(0,giro,0)*Vector3.right);
        BuscarHueco(Tipo.Papelera,asiento+lado*2.1f,.8f,giro,1.5f,out _);
        Macizo(asiento-lado*2,1.1f,12);
    }
    bool BuscarHueco(Tipo tipo,Vector2 centro,float alto,float giro,float alcance,out Vector2 punto)
    {
        punto=centro;
        if(Colocar(tipo,punto,alto,giro)) return true;
        for(float radio=.75f;radio<=alcance;radio+=.75f)
            for(int lado=0;lado<12;lado++)
            {
                float angulo=lado*Mathf.PI/6;
                punto=centro+new Vector2(Mathf.Cos(angulo),Mathf.Sin(angulo))*radio;
                if(Colocar(tipo,punto,alto,giro)) return true;
            }
        return false;
    }
    void Sendero(Vector2 inicio,Vector2 fin,int pasos)
    {
        Vector2 lado=Vector2.Perpendicular((fin-inicio).normalized);
        for(int i=0;i<pasos;i++)
        {
            float t=(float)i/(pasos-1);
            Vector2 p=Vector2.Lerp(inicio,fin,t)+lado*(Mathf.Sin(t*Mathf.PI)*.9f+(i%2-.5f)*.2f);
            Colocar(Tipo.Losa,p,.075f,Rango(-30,30));
        }
    }
    void MobiliarioComercial()
    {
        foreach(float x in new[]{250f,311f})
        {
            BuscarHueco(Tipo.Maceta,new(x,94),.95f,0,5,out _);
            Descanso(new(x,101),x<280 ? 90 : 270);
        }
    }

    static bool Reservado(Vector2 p,float radio)
    {
        if(p.x>116 && p.x<182 && p.y>201 && p.y<246 || p.x>312 && p.x<355 && p.y>14 && p.y<47) return true;
        foreach(var acceso in accesos) if((p-acceso).sqrMagnitude < (4+radio)*(4+radio)) return true;
        return false;
    }
    static bool Cesped(Transform t)
    {
        for(;t!=null;t=t.parent)
            if(t.name=="Suelo" || t.name=="Suelo_Exterior") return true;
        return false;
    }
    bool Apoyo(Vector2 punto,out float altura)
    {
        altura=float.NegativeInfinity;
        var origen=new Vector3(punto.x,2.3f,punto.y);
        int n=Physics.RaycastNonAlloc(origen,Vector3.down,impactos,3.5f,~0,QueryTriggerInteraction.Ignore);
        if(n==impactos.Length) return false;
        float obstaculo=float.NegativeInfinity;
        for(int i=0;i<n;i++)
        {
            var hit=impactos[i];
            if(Cesped(hit.transform) && hit.normal.y>.94f) altura=Mathf.Max(altura,hit.point.y);
            else obstaculo=Mathf.Max(obstaculo,hit.point.y);
        }
        return altura<.35f && altura>-.6f && obstaculo<altura-.03f;
    }
    bool Libre(Vector2 punto,float radio,float altura,float alto)
    {
        Vector2Int celda=Celda(punto);
        for(int x=-2;x<=2;x++) for(int z=-2;z<=2;z++)
            if(ocupados.TryGetValue(celda+new Vector2Int(x,z),out var lista))
                foreach(var otro in lista)
                    if((otro.Item1-punto).sqrMagnitude<Mathf.Pow(radio+otro.Item2,2)) return false;
        int n=Physics.OverlapBoxNonAlloc(new Vector3(punto.x,altura+alto*.5f+.03f,punto.y),
            new Vector3(radio,alto*.5f,radio),obstaculos,Quaternion.identity,~0,QueryTriggerInteraction.Collide);
        if(n==obstaculos.Length) return false;
        for(int i=0;i<n;i++) if(!Cesped(obstaculos[i].transform)) return false;
        return true;
    }
    static Vector2Int Celda(Vector2 p) => new(Mathf.FloorToInt(p.x/3),Mathf.FloorToInt(p.y/3));
    bool Colocar(Tipo tipo,Vector2 punto,float alto,float giro)
    {
        Modelo modelo=ObtenerModelo(tipo);
        float escala=alto/Mathf.Max(.01f,modelo.caja.size.y);
        Vector3 tamano=Vector3.one*escala;
        if(tipo==Tipo.Losa)
        {
            tamano.x=.78f/modelo.caja.size.x;
            tamano.z=.59f/modelo.caja.size.z;
        }
        float radio=Mathf.Max(modelo.caja.extents.x*tamano.x,modelo.caja.extents.z*tamano.z);
        if(Reservado(punto,radio) || !Apoyo(punto,out float y) || !Libre(punto,radio,y,alto)) return false;
        if(radio>.45f)
            foreach(var lado in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})
                if(!Apoyo(punto+lado*radio,out float borde) || Mathf.Abs(y-borde)>.12f) return false;
        var celda=Celda(punto);
        if(!ocupados.TryGetValue(celda,out var lista)) ocupados.Add(celda,lista=new());
        lista.Add((punto,radio));
        var baseModelo=new Vector3(modelo.caja.center.x,modelo.caja.min.y,modelo.caja.center.z);
        var pose=Matrix4x4.TRS(new Vector3(punto.x,y-(tipo==Tipo.Roca?.09f:0),punto.y),
            Quaternion.Euler(0,giro,0),tamano)*Matrix4x4.Translate(-baseModelo);
        foreach(var pieza in modelo.piezas)
        {
            var clave=(Mathf.FloorToInt(punto.x/32),Mathf.FloorToInt(punto.y/32),pieza.malla,pieza.submalla,pieza.material);
            var matriz=pose*pieza.local;
            Bounds limites=Transformar(pieza.malla.bounds,matriz);
            if(!grupos.TryGetValue(clave,out var grupo))
                grupos.Add(clave,grupo=new Grupo {pieza=pieza,caja=limites,
                    sombra=alto>.8f,alcance=tipo==Tipo.Arbol?220:alto>.7f?115:tipo==Tipo.Mata?85:58});
            grupo.caja.Encapsulate(limites);
            grupo.poses.Add(matriz);
        }
        total++;
        return true;
    }
    static Bounds Transformar(Bounds caja,Matrix4x4 m)
    {
        var b=new Bounds(m.MultiplyPoint3x4(caja.center),Vector3.zero);
        for(int i=0;i<8;i++)
            b.Encapsulate(m.MultiplyPoint3x4(caja.center+Vector3.Scale(caja.extents,
                new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
        return b;
    }
    Modelo ObtenerModelo(Tipo tipo)
    {
        if(modelos.TryGetValue(tipo,out Modelo modelo)) return modelo;
        (string ruta,string textura, Color tinte) = tipo switch {
            Tipo.Hierba => ("Grass01A","Grass01",new Color(.37f,.52f,.18f)),
            Tipo.Espiga => ("Grass01B","Grass01",new Color(.48f,.54f,.21f)),
            Tipo.Flor => ("Flowers01A","Flower01",new Color(.35f,.49f,.20f)),
            Tipo.FlorClara => ("Flower01B","Flower01",new Color(.35f,.49f,.20f)),
            Tipo.Mata => ("Bush01","Bush01",new Color(.28f,.45f,.19f)),
            Tipo.Guijarros => ("Pebbles01","Rock01",new Color(.81f,.85f,.84f)),
            Tipo.Roca => ("Rock02","Rock01",Color.white),
            Tipo.Losa => ("Natures/Natures_Rock_small",null,Color.white),
            Tipo.Arbol => ("Natures/Natures_Cube Tree",null,Color.white),
            Tipo.Banco => ("Props/Props_Bench_2",null,Color.white),
            Tipo.Papelera => ("Props/Props_Dustbin",null,Color.white),
            _ => ("Natures/Natures_Pot Bush_big",null,Color.white)
        };
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>((textura!=null?Montana+"Prefabs/":Ciudad)+ruta+".prefab");
        if(!prefab) throw new InvalidOperationException("Falta el prefab "+ruta);
        var lod=prefab.GetComponentInChildren<LODGroup>();
        var niveles=lod!=null?lod.GetLODs():null;
        // Un nivel intermedio conserva la silueta de las matas sin dibujar simultáneamente sus LOD.
        var renders=niveles!=null && niveles.Length>0 ? niveles[niveles.Length>=3?1:0].renderers
            : prefab.GetComponentsInChildren<MeshRenderer>();
        modelo=new Modelo();
        foreach(var render in renders)
        {
            if(!render || !render.TryGetComponent(out MeshFilter filtro) || !filtro.sharedMesh) continue;
            var malla=filtro.sharedMesh;
            var local=prefab.transform.worldToLocalMatrix*render.transform.localToWorldMatrix;
            var limites=Transformar(malla.bounds,local);
            if(modelo.piezas.Count==0) modelo.caja=limites; else modelo.caja.Encapsulate(limites);
            for(int s=0;s<malla.subMeshCount;s++)
            {
                var material=MaterialCompartido(tipo,textura,tinte,render.sharedMaterials[s]);
                modelo.piezas.Add(new Pieza {malla=malla,submalla=s,material=material,local=local});
            }
        }
        if(modelo.piezas.Count==0) throw new InvalidOperationException("Sin malla para "+ruta);
        modelos.Add(tipo,modelo);
        return modelo;
    }
    static Material MaterialCompartido(Tipo tipo,string textura,Color tinte,Material original)
    {
        string ruta=Materiales+"/"+(textura!=null?tipo.ToString():original.name)+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool follaje=textura!=null && textura!="Rock01";
        var shader=textura==null?original.shader:Shader.Find(follaje?"Wrongday/Follaje urbano":"Universal Render Pipeline/Lit");
        if(!shader) throw new InvalidOperationException("Falta el shader para "+tipo);
        if(mat && mat.shader==shader) return mat;
        bool nuevo=!mat;
        if(textura==null) mat=new Material(original);
        else
        {
            if(nuevo) mat=new Material(shader);
            else mat.shader=shader;
            var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(Montana+"Textures/Colored/"+textura+"_ALB.png");
            if(!albedo) throw new InvalidOperationException("Falta la textura "+textura);
            mat.SetTexture("_BaseMap",albedo);
            mat.SetColor("_BaseColor",tinte);
            if(follaje)
            {
                mat.SetColor("_Punta",Color.Lerp(tinte,new Color(.86f,.83f,.44f),.43f));
                mat.SetFloat("_EsFlor",textura=="Flower01"?1:0);
                mat.SetColor("_Petalo",tipo==Tipo.Flor?new Color(.98f,.77f,.48f):new Color(.87f,.72f,.96f));
                mat.SetFloat("_Viento",tipo==Tipo.Mata?.009f:.019f);
            }
            else mat.SetFloat("_Smoothness",.12f);
        }
        mat.enableInstancing=true;
        if(nuevo) AssetDatabase.CreateAsset(mat,ruta);
        else { EditorUtility.SetDirty(mat); AssetDatabase.SaveAssetIfDirty(mat); }
        return mat;
    }
    void Guardar()
    {
        var lotes=new List<ZonaAmbientada.Lote>();
        foreach(var g in grupos.Values)
            for(int i=0;i<g.poses.Count;i+=256)
                lotes.Add(new ZonaAmbientada.Lote { malla=g.pieza.malla,material=g.pieza.material,
                    submalla=g.pieza.submalla,limites=g.caja,sombra=g.sombra,alcance=g.alcance,
                    poses=g.poses.GetRange(i,Math.Min(256,g.poses.Count-i)).ToArray() });
        var datos=AssetDatabase.LoadAssetAtPath<ZonaAmbientada>(Ruta(zona));
        if(!datos)
        {
            datos=ScriptableObject.CreateInstance<ZonaAmbientada>();
            AssetDatabase.CreateAsset(datos,Ruta(zona));
        }
        datos.ejemplares=total;
        datos.lotes=lotes.ToArray();
        EditorUtility.SetDirty(datos);
        AssetDatabase.SaveAssetIfDirty(datos);
        Debug.Log($"Ambientación {zona}: {total} ejemplares en {lotes.Count} lotes.");
    }
}
