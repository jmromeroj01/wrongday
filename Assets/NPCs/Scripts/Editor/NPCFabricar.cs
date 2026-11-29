using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class NPCFabricar
{
    const string Raiz="Assets/NPCs";
    const string Modelo="Assets/AnimationCharacter/Caballero_Final.fbx";
    const string Control="Assets/AnimationCharacter/Caballero_Final.controller";
    static Shader shader;
    static Mesh esfera, cilindro, cubo;
    static readonly string[] Nombres={
        "Ciudadano", "Costurero", "Empresario", "Camarero", "Comerciante",
        "Trabajador", "Joven adulto", "Jubilado", "Contable", "Recepcionista",
        "Policía", "Vigilante", "Encargado", "Empleado de tienda", "Conserje",
        "Camarero de noche", "Viajero", "Agente de paisano", "Bibliotecario", "Vecino"
    };

    [MenuItem("Herramientas/Wrong Day/Crear NPCs que falten")]
    public static void Crear()
    {
        try { Generar(); }
        catch (Exception ex) { Debug.LogException(ex); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Generar()
    {
        foreach (string carpeta in new[]{"Base","Prefabs","Materials","Hair","Accessories"})
            if (!AssetDatabase.IsValidFolder(Raiz+"/"+carpeta)) AssetDatabase.CreateFolder(Raiz,carpeta);
        shader=Shader.Find("Universal Render Pipeline/Lit");
        if (shader==null) throw new InvalidOperationException("Falta URP Lit");
        var previa=SceneManager.GetActiveScene();
        var escena=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
        SceneManager.SetActiveScene(escena);
        esfera=Redonda(true);
        cilindro=Redonda(false);
        cubo=Primitiva(PrimitiveType.Cube);
        var prefabBase=ConstruirBase();
        var clips=AssetDatabase.LoadAllAssetsAtPath(Modelo).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
        for (int i=0;i<Nombres.Length;i++)
        {
            string ruta=$"{Raiz}/Prefabs/NPC_{i+1:00}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ruta)!=null) continue;
            var variante=(GameObject)PrefabUtility.InstantiatePrefab(prefabBase,escena);
            variante.name=Nombres[i];
            var aspecto=variante.GetComponent<NPCVisualCustomizer>();
            aspecto.Generar(31+i*37);
            var a=aspecto.apariencia;
            a.peinado=(NPCPeinado)new[]{0,1,2,1,0,3,2,4,2,1,3,1,4,2,3,0,4,2,0,1}[i];
            a.vello=(NPCVello)new[]{0,2,0,1,3,1,0,1,0,0,1,2,3,0,3,0,3,1,0,2}[i];
            a.tocado=(NPCTocado)new[]{0,0,0,0,1,2,0,0,0,0,2,2,1,0,0,0,3,0,0,1}[i];
            a.gafas=i is 2 or 7 or 8 or 16 or 18;
            if (i is 7 or 12 or 18) a.pelo=4;
            if (i==8) a.pelo=3;
            if(i is 10 or 11) {a.chaqueta=i==10?1:5; a.pantalon=a.chaqueta; a.camisa=i==10?2:1; a.detalle=i==10?1:5;}
            if(i is 3 or 15) {a.camisa=0;a.chaqueta=i==3?3:5;a.pantalon=i==3?3:5;a.detalle=i==3?3:1;}
            aspecto.apariencia=a;
            aspecto.Aplicar();
            variante.GetComponent<NpcDialogo>().nombre=Nombres[i];
            foreach (var t in variante.GetComponentsInChildren<Transform>(true))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            }
            foreach (var r in variante.GetComponentsInChildren<Renderer>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            PrefabUtility.RecordPrefabInstancePropertyModifications(aspecto);
            PrefabUtility.RecordPrefabInstancePropertyModifications(variante.GetComponent<NpcDialogo>());
            PrefabUtility.SaveAsPrefabAsset(variante,ruta);
            Object.DestroyImmediate(variante);
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Raiz+"/NPC_Showcase.unity")==null) Mostrar(escena, clips);
        Validar(clips);
        AssetDatabase.SaveAssets();
        if (previa.IsValid() && previa.isLoaded) SceneManager.SetActiveScene(previa);
        EditorSceneManager.CloseScene(escena,true);
    }

    static Mesh Primitiva(PrimitiveType tipo)
    {
        var go=GameObject.CreatePrimitive(tipo);
        Mesh mesh=go.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(go);
        return mesh;
    }

    static Mesh Redonda(bool esfera)
    {
        const int lados=12;
        int filas=esfera ? 6 : 3;
        var puntos=new List<Vector3>();
        var indices=new List<int>();
        for(int fila=0;fila<=filas;fila++)
        {
            float t=fila/(float)filas;
            float y=esfera ? -.5f*Mathf.Cos(t*Mathf.PI) : fila<2 ? -1f : 1f;
            float radio=esfera ? .5f*Mathf.Sin(t*Mathf.PI) : fila==0 || fila==filas ? 0f : .5f;
            for(int lado=0;lado<lados;lado++)
            {
                float giro=lado*2f*Mathf.PI/lados;
                puntos.Add(new Vector3(Mathf.Cos(giro)*radio,y,Mathf.Sin(giro)*radio));
                if(fila==filas) continue;
                int a=fila*lados+lado;
                int b=fila*lados+(lado+1)%lados;
                if(fila>0) { indices.Add(a);indices.Add(a+lados);indices.Add(b); }
                if(fila<filas-1) { indices.Add(b);indices.Add(a+lados);indices.Add(b+lados); }
            }
        }
        var mesh=new Mesh();
        mesh.SetVertices(puntos);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        if(esfera) mesh.normals=puntos.Select(p=>p.normalized).ToArray();
        return mesh;
    }

    static GameObject ConstruirBase()
    {
        string ruta=Raiz+"/Base/NPC_Base.prefab";
        var previo=AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if(previo!=null) return previo;
        var raiz=new GameObject("NPC_Base") { tag="NPC" };
        var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Modelo));
        model.transform.SetParent(raiz.transform,false);
        var anim=model.GetComponentInChildren<Animator>();
        anim.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Control);
        anim.applyRootMotion=false;
        anim.cullingMode=AnimatorCullingMode.CullCompletely;
        var cuerpo=model.GetComponentInChildren<SkinnedMeshRenderer>();
        var cabeza=anim.GetBoneTransform(HumanBodyBones.Head);
        float alto=model.transform.InverseTransformPoint(cabeza.position).y;
        if (alto<1f || alto>2f) throw new InvalidOperationException($"Escala de cabeza inesperada: {alto}");
        var slots=cuerpo.sharedMaterials.Select(m=>m.name).ToList();
        var paleta=CrearPaleta(cuerpo, model.transform, slots, out float frente);
        var materiales=cuerpo.sharedMaterials.ToList();
        materiales.Add(paleta.pantalon[0]);
        cuerpo.sharedMaterials=materiales.ToArray();
        var vello=new[]{
            Accesorio("Bigote",cabeza,model.transform,paleta.pelo[0],frente,
                Pieza(esfera,-.014f,1.643f,.088f,.033f,.012f,.013f),
                Pieza(esfera,.014f,1.643f,.088f,.033f,.012f,.013f)),
            Accesorio("Perilla",cabeza,model.transform,paleta.pelo[0],frente,
                Pieza(esfera,0,1.604f,.071f,.045f,.047f,.035f),
                Pieza(esfera,-.012f,1.643f,.088f,.028f,.010f,.012f),
                Pieza(esfera,.012f,1.643f,.088f,.028f,.010f,.012f)),
            Accesorio("Barba corta",cabeza,model.transform,paleta.pelo[0],frente,
                Pieza(esfera,0,1.61f,.047f,.123f,.070f,.095f),
                Pieza(esfera,0,1.638f,.080f,.061f,.018f,.023f))
        };
        var fieltro=ColorMaterial("Accesorio_Fieltro", "#574333");
        var azul=ColorMaterial("Accesorio_Gorra", "#26303D");
        var cuero=ColorMaterial("Accesorio_Cuero", "#423731");
        var tocados=new[]{
            Accesorio("Sombrero de ala corta",cabeza,model.transform,fieltro,frente,
                 Pieza(cilindro,0,1.787f,-.013f,.252f,.008f,.244f),
                 Pieza(cilindro,0,1.831f,-.016f,.185f,.047f,.184f)),
            Accesorio("Gorra",cabeza,model.transform,azul,frente,
                 Pieza(esfera,0,1.812f,-.009f,.213f,.119f,.219f),
                 Pieza(cilindro,0,1.769f,.070f,.181f,.006f,.136f)),
            Accesorio("Sombrero de ala ancha",cabeza,model.transform,cuero,frente,
                 Pieza(cilindro,0,1.786f,-.004f,.319f,.008f,.283f),
                 Pieza(cilindro,0,1.841f,-.009f,.196f,.055f,.190f))
        };
        var montura=ColorMaterial("Accesorio_Montura","#28211D");
        var piezas=new List<PiezaMalla>();
        foreach(float x in new[]{-.027f,.027f})
        {
            piezas.Add(Pieza(cubo,x,1.715f,.092f,.040f,.004f,.006f));
            piezas.Add(Pieza(cubo,x,1.686f,.092f,.040f,.004f,.006f));
            piezas.Add(Pieza(cubo,x-.020f,1.7005f,.092f,.004f,.0325f,.006f));
            piezas.Add(Pieza(cubo,x+.020f,1.7005f,.092f,.004f,.0325f,.006f));
        }
        piezas.Add(Pieza(cubo,0,1.706f,.092f,.015f,.0035f,.005f));
        foreach(float x in new[]{-.050f,.050f}) piezas.Add(Pieza(cubo,x,1.707f,.049f,.0035f,.005f,.083f));
        var lentes=Accesorio("Gafas rectangulares",cabeza,model.transform,montura,frente,piezas.ToArray());
        var dialogo=raiz.AddComponent<NpcDialogo>();
        dialogo.nombre="NPC";
        var collider=raiz.AddComponent<CapsuleCollider>();
        collider.center=new Vector3(0,.89f,0);collider.height=1.78f;collider.radius=.24f;
        var visual=raiz.AddComponent<NPCVisualCustomizer>();
        visual.Configurar(paleta,cuerpo,model.transform,slots.ToArray(),vello,tocados,lentes);
        visual.apariencia=new NPCApariencia{altura=1};
        visual.Aplicar();
        var prefab=PrefabUtility.SaveAsPrefabAsset(raiz,ruta);
        Object.DestroyImmediate(raiz);
        return prefab;
    }

    static NPCPaleta CrearPaleta(SkinnedMeshRenderer cuerpo, Transform raiz, List<string> slots, out float frente)
    {
        var anterior=AssetDatabase.LoadAssetAtPath<NPCPaleta>(Raiz+"/Base/Paleta.asset");
        var fuente=cuerpo.sharedMesh;
        var vertices=fuente.vertices;
        int iris=slots.IndexOf("M_Iris"), pelo=slots.IndexOf("M_Pelo");
        int traje=slots.IndexOf("M_Traje"), logo=slots.IndexOf("M_Logo_CS");
        if(vertices.Length==0 || new[]{iris,pelo,traje,logo}.Any(i=>i<0))
            throw new InvalidOperationException("No se pudo leer la malla o identificar sus materiales");
        Vector3 ModeloLocal(Vector3 v)=>raiz.InverseTransformPoint(cuerpo.transform.TransformPoint(v));
        Vector3 VerticeLocal(Vector3 v)=>cuerpo.transform.InverseTransformPoint(raiz.TransformPoint(v));
        var puntos=vertices.Select(ModeloLocal).ToArray();
        frente=Mathf.Sign(fuente.GetIndices(iris).Average(i=>puntos[i].z));
        var triangulosPiel=fuente.GetIndices(slots.IndexOf("M_Piel"));
        var piel=triangulosPiel.ToHashSet();
        var cueroCabelludo=new List<Vector3>();
        for (int i=0;i<triangulosPiel.Length;i+=3)
        {
            Vector3 a=puntos[triangulosPiel[i]], b=puntos[triangulosPiel[i+1]], c=puntos[triangulosPiel[i+2]];
            if(Mathf.Min(a.y,Mathf.Min(b.y,c.y))<1.60f || Mathf.Max(Mathf.Abs(a.x),Mathf.Max(Mathf.Abs(b.x),Mathf.Abs(c.x)))>.12f) continue;
            cueroCabelludo.Add(a);cueroCabelludo.Add(b);cueroCabelludo.Add(c);
        }
        var cabello=fuente.GetIndices(pelo).Distinct().Where(i=>!piel.Contains(i)).ToArray();
        var indices=Enumerable.Range(0,fuente.subMeshCount).Select(i=>fuente.GetIndices(i)).ToList();
        var chaqueta=new List<int>();
        var pantalon=new List<int>();
        var trajeOriginal=indices[traje];
        for(int k=0;k<trajeOriginal.Length;k+=3)
        {
            int i=trajeOriginal[k], j=trajeOriginal[k+1], l=trajeOriginal[k+2];
            var lista=(puntos[i].y+puntos[j].y+puntos[l].y)/3<.98f?pantalon:chaqueta;
            lista.Add(i);lista.Add(j);lista.Add(l);
        }
        indices[logo]=Array.Empty<int>();
        indices[traje]=chaqueta.ToArray();
        indices.Add(pantalon.ToArray());
        slots.Add("PantalonNPC");
        if(anterior!=null) return anterior;
        var p=ScriptableObject.CreateInstance<NPCPaleta>();
        p.mallas=new Mesh[5];
        float orientacion=frente;
        for(int estilo=0;estilo<p.mallas.Length;estilo++)
        {
            var m=Object.Instantiate(fuente);
            string nombre=((NPCPeinado)estilo).ToString();
            m.name="Caballero_NPC_"+nombre;
            m.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++) m.SetIndices(indices[i],MeshTopology.Triangles,i,false);
            if(estilo==(int)NPCPeinado.Calvo) m.SetIndices(Array.Empty<int>(),MeshTopology.Triangles,pelo,false);
            else if(estilo>0)
            {
                var mod=(Vector3[])vertices.Clone();
                foreach(int i in cabello)
                {
                    Vector3 v=puntos[i];
                    float alto=Mathf.Clamp01((v.y-1.70f)/.135f);
                    if (estilo==2)
                    {
                        v.x+=.020f*alto*alto;
                        v.z-=orientacion*.013f*alto;
                    }
                    else
                    {
                        v=AcercarAlCueroCabelludo(v,cueroCabelludo,estilo==1?.29f:.73f);
                    }
                    v=AcercarAlCueroCabelludo(v,cueroCabelludo,0f);
                    mod[i]=VerticeLocal(v);
                }
                m.vertices=mod;
                m.RecalculateBounds();
            }
            string ruta=$"{Raiz}/Hair/{m.name}.asset";
            p.mallas[estilo]=Guardar(m,ruta);
        }
        p.piel=Paleta("Piel","#F0C29B","#DBA177","#B77C52","#965F43","#70472F","#E2BDAB");
        p.sombra=Paleta("Sombra","#B98362","#AA7453","#906043","#754631","#543728","#B08A76");
        p.uñas=Paleta("Unas","#F4D2BC","#E9BC9D","#C28F72","#A47357","#7E5742","#E7C9BE");
        p.labios=Paleta("Labios","#B8736A","#A36158","#92584B","#79493F","#60372F","#AB7B75");
        p.pelo=Paleta("Pelo","#392A20","#241D19","#744C32","#997A55","#A7A29A","#643D31");
        p.ojos=Paleta("Iris","#62412F","#536B72","#5B6542","#82724E","#42352D");
        string[] ropa={"#303236","#323F50","#745849","#67413D","#565E4C","#222325","#766C60","#4D5366"};
        p.chaqueta=Paleta("Saco",ropa);
        p.forro=Paleta("Forro","#48494C","#4A5A70","#594230","#4D3330","#424837","#333436","#524C41","#3F4454");
        p.pantalon=Paleta("Pantalon",ropa);
        p.camisa=Paleta("Camisa","#E5DECF","#B5BABB","#8D9EAC","#BE9C85","#A5A48D","#999189");
        p.zapatos=Paleta("Zapatos","#47352E","#282626","#694A36","#755A45");
        p.suela=Paleta("Suela","#231D1B","#17171A","#31251F","#34281D");
        p.detalle=Paleta("Corbata","#49382F","#342E37","#786044","#282626","#5D3B3D","#3A4341","#A18354");
        Debug.Log($"NPC BASE Unity: {fuente.vertexCount} vértices, {fuente.subMeshCount} submallas, {Enumerable.Range(0,fuente.subMeshCount).Sum(i=>(long)fuente.GetIndexCount(i))/3} triángulos; frente Z = {frente}; cabeza cubierta por la malla compartida.");
        return Guardar(p,Raiz+"/Base/Paleta.asset");
    }

    static Vector3 AcercarAlCueroCabelludo(Vector3 v,List<Vector3> tris,float recorte)
    {
        Vector3 centro=new(0,1.695f,.004f);
        if(v.y<centro.y) return v;
        Vector3 radio=v-centro;
        float distancia=radio.magnitude;
        Vector3 d=radio.normalized;
        float limite=-1;
        for(int i=0;i<tris.Count;i+=3)
        {
            Vector3 a=tris[i], e1=tris[i+1]-a, e2=tris[i+2]-a;
            Vector3 p=Vector3.Cross(d,e2);
            float det=Vector3.Dot(e1,p);
            if(Mathf.Abs(det)<1e-8f) continue;
            Vector3 t=centro-a;
            float u=Vector3.Dot(t,p)/det;
            if(u<0 || u>1) continue;
            Vector3 q=Vector3.Cross(t,e1);
            float w=Vector3.Dot(d,q)/det;
            if(w<0 || u+w>1) continue;
            limite=Mathf.Max(limite,Vector3.Dot(e2,q)/det);
        }
        if(limite<0) return v;
        float exterior=limite+.0035f;
        float radioFinal=Mathf.Max(exterior,Mathf.Lerp(distancia,exterior,recorte));
        return centro+d*radioFinal;
    }

    static Material[] Paleta(string prefijo,params string[] colores)=>
        colores.Select((c,i)=>ColorMaterial(prefijo+"_"+i.ToString("00"),c)).ToArray();

    static Material ColorMaterial(string nombre,string hex)
    {
        ColorUtility.TryParseHtmlString(hex,out var color);
        var m=new Material(shader) { name=nombre };
        m.SetColor("_BaseColor",color);
        m.SetFloat("_Smoothness",.18f);
        return Guardar(m,$"{Raiz}/Materials/{nombre}.mat");
    }

    static T Guardar<T>(T objeto,string ruta) where T:Object
    {
        var previo=AssetDatabase.LoadAssetAtPath<T>(ruta);
        if(previo!=null){Object.DestroyImmediate(objeto);return previo;}
        AssetDatabase.CreateAsset(objeto,ruta);
        return objeto;
    }

    readonly struct PiezaMalla
    {
        public readonly Mesh mesh;
        public readonly Vector3 p, s;
        public PiezaMalla(Mesh mesh,Vector3 p,Vector3 s){this.mesh=mesh;this.p=p;this.s=s;}
    }
    static PiezaMalla Pieza(Mesh mesh,float x,float y,float z,float sx,float sy,float sz)=>
        new(mesh,new Vector3(x,y,z),new Vector3(sx,sy,sz));

    static GameObject Accesorio(string nombre,Transform cabeza,Transform raiz,Material material,float frente,
        params PiezaMalla[] piezas)
    {
        var objeto=new GameObject(nombre);
        objeto.transform.SetParent(cabeza,false);
        var mesh=new Mesh { name=nombre };
        Matrix4x4 baseAccesorio=cabeza.worldToLocalMatrix*raiz.localToWorldMatrix;
        var partes=piezas.Select(p=>new CombineInstance{
            mesh=p.mesh,
            transform=baseAccesorio*Matrix4x4.TRS(new Vector3(p.p.x,p.p.y,p.p.z*frente),Quaternion.identity,p.s)
        }).ToArray();
        mesh.CombineMeshes(partes,true,true);
        if (mesh.vertexCount==0) throw new InvalidOperationException("Accesorio vacío: "+nombre);
        objeto.AddComponent<MeshFilter>().sharedMesh=Guardar(mesh,$"{Raiz}/Accessories/{nombre}.asset");
        objeto.AddComponent<MeshRenderer>().sharedMaterial=material;
        objeto.SetActive(false);
        return objeto;
    }

    static void Mostrar(Scene escena,AnimationClip[] clips)
    {
        var root=new GameObject("NPC Showcase");
        var demo=root.AddComponent<NPCShowcase>();
        demo.personajes=new Animator[Nombres.Length];
        foreach(int i in Enumerable.Range(0,Nombres.Length))
        {
            var npc=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Prefabs/NPC_{i+1:00}.prefab"),escena);
            npc.name=Nombres[i];
            npc.transform.position=new Vector3((i%5-2)*1.45f+(i/5%2==0?-.16f:.16f),(i/5)*.42f,-(i/5)*1.95f);
            demo.personajes[i]=npc.GetComponentInChildren<Animator>();
        }
        string[] sufijos={"Idle_Loop","Walk_Loop","Sprint_Loop","Sitting_Idle_Loop","Interact","PickUp_Table"};
        demo.clips=sufijos.Select(s=>clips.Single(c=>c.name.EndsWith("|"+s,StringComparison.Ordinal))).ToArray();
        var telefono=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Control).animationClips
            .FirstOrDefault(c=>c.name.Contains("Phone_Idle",StringComparison.OrdinalIgnoreCase));
        var etiquetas=new[]{"Reposo","Caminar","Correr","Sentarse","Interactuar","Recoger"};
        if(telefono!=null)
        {
            demo.clips=demo.clips.Append(telefono).ToArray();
            etiquetas=etiquetas.Append("Teléfono").ToArray();
        }
        demo.nombres=etiquetas;
        var cam=new GameObject("Cámara de presentación") { tag="MainCamera" };
        demo.vista=cam.AddComponent<Camera>();
        demo.vista.orthographic=true;demo.vista.orthographicSize=4.8f;
        demo.vista.clearFlags=CameraClearFlags.SolidColor;
        demo.vista.backgroundColor=new Color(.18f,.22f,.26f);
        demo.vistaGeneral=new Vector3(0,10.6f,7.1f);
        cam.transform.SetPositionAndRotation(demo.vistaGeneral,Quaternion.Euler(41,180,0));
        var key=new GameObject("Luz principal").AddComponent<Light>();
        key.type=LightType.Directional; key.intensity=.95f; key.color=new Color(1f,.91f,.8f);
        key.transform.rotation=Quaternion.Euler(41,145,0);
        var fill=new GameObject("Luz de relleno").AddComponent<Light>();
        fill.type=LightType.Directional;fill.intensity=.30f;fill.color=new Color(.71f,.82f,1f);
        fill.transform.rotation=Quaternion.Euler(27,225,0);
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.34f,.33f,.32f);
        var suelo=ColorMaterial("Presentacion_Suelo","#565451");
        for(int fila=0;fila<4;fila++)
        {
            var plataforma=GameObject.CreatePrimitive(PrimitiveType.Cube);
            plataforma.name="Fila "+(fila+1);
            plataforma.transform.position=new Vector3(0,fila*.42f-.12f,-fila*1.95f);
            plataforma.transform.localScale=new Vector3(7.4f,.24f,1.90f);
            plataforma.GetComponent<Renderer>().sharedMaterial=suelo;
        }
        EditorSceneManager.SaveScene(escena,Raiz+"/NPC_Showcase.unity");
    }

    static void Validar(AnimationClip[] clips)
    {
        var original=AssetDatabase.LoadAssetAtPath<GameObject>(Modelo).GetComponentInChildren<Animator>();
        int vertices=AssetDatabase.LoadAssetAtPath<GameObject>(Modelo).GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertexCount;
        for(int i=0;i<Nombres.Length;i++)
        {
            var npc=AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Prefabs/NPC_{i+1:00}.prefab");
            var anim=npc.GetComponentInChildren<Animator>();
            var cuerpo=npc.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!anim.isHuman || !anim.avatar.isValid || anim.avatar!=original.avatar || anim.runtimeAnimatorController==null
                || cuerpo.sharedMesh.vertexCount!=vertices || cuerpo.bones.Length==0 || npc.GetComponent<NpcDialogo>()==null)
                throw new InvalidOperationException("NPC inválido: "+npc.name);
        }
        var ctrl=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Control);
        Debug.Log($"NPC VALIDATED: {Nombres.Length} prefabs Humanoid; {clips.Length} clips FBX; {ctrl.animationClips.Distinct().Count()} clips de controlador.");
    }
}
