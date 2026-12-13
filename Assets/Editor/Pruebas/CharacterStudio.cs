using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Wrong Day > Character Studio (solo editor)
// - Prepara las mallas de los personajes femeninos para el esqueleto del modelo base.
// - Lista los modelos y los personajes de la escena, y permite cambiar el aspecto de un NPC.
// - Abre una escena de pruebas con todos los modelos andando.
public class CharacterStudio : EditorWindow
{
    const string CarpetaModelos = "Assets/Resources/Personajes/Femeninos";
    const string CarpetaMallas = "Assets/Resources/Personajes/Femeninos/Mallas";
    const string ModeloBase = "Assets/AnimationCharacter/Caballero_Final.fbx";
    const string EscenaPruebas = "Assets/Scenes/Pruebas/Character_Testing.unity";

    Vector2 desplazamiento;
    string mensaje = "";

    [MenuItem("Wrong Day/Character Studio")]
    static void Abrir()
    {
        GetWindow<CharacterStudio>("Character Studio");
    }

    static List<string> Modelos()
    {
        List<string> lista = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { CarpetaModelos }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetDirectoryName(ruta).Replace("\\", "/") == CarpetaModelos) lista.Add(Path.GetFileNameWithoutExtension(ruta));
        }
        return lista;
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Personajes de Wrong Day", EditorStyles.boldLabel);
        if (GUILayout.Button("1 · Preparar mallas femeninas (después de exportar desde Blender)"))
            mensaje = PrepararMallas();
        if (GUILayout.Button("Abrir escena de pruebas Character_Testing"))
            AbrirEscenaPruebas();
        if (mensaje != "") EditorGUILayout.HelpBox(mensaje, MessageType.Info);

        desplazamiento = EditorGUILayout.BeginScrollView(desplazamiento);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Modelos femeninos", EditorStyles.boldLabel);
        GameObject seleccionado = Selection.activeGameObject;
        foreach (string n in Modelos())
        {
            EditorGUILayout.BeginHorizontal();
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaModelos + "/" + n + ".fbx");
            Texture2D vista = AssetPreview.GetAssetPreview(modelo);
            GUILayout.Label(vista, GUILayout.Width(64), GUILayout.Height(64));
            bool lista = AssetDatabase.LoadAssetAtPath<Mesh>(CarpetaMallas + "/" + n + ".asset") != null;
            EditorGUILayout.LabelField(n + (lista ? "" : "  (malla sin preparar)"), GUILayout.Width(260));
            if (GUILayout.Button("Ver", GUILayout.Width(50))) EditorGUIUtility.PingObject(modelo);
            GUI.enabled = seleccionado != null && lista;
            if (GUILayout.Button("Aplicar al NPC seleccionado", GUILayout.Width(190)))
            {
                AspectoPersonaje a = seleccionado.GetComponent<AspectoPersonaje>();
                if (a == null) a = Undo.AddComponent<AspectoPersonaje>(seleccionado);
                SerializedObject so = new SerializedObject(a);
                so.FindProperty("personaje").stringValue = n;
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(seleccionado.scene);
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Personajes en la escena abierta", EditorStyles.boldLabel);
        foreach (Animator a in FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!a.isHuman) continue;
            SkinnedMeshRenderer r = a.GetComponentInChildren<SkinnedMeshRenderer>(true);
            AspectoPersonaje aspecto = a.GetComponent<AspectoPersonaje>();
            string malla = r != null && r.sharedMesh != null ? r.sharedMesh.name : "-";
            string texto = a.name + "   ·   " + malla;
            if (aspecto != null) texto += "   ->   " + aspecto.Personaje;
            if (a.avatar == null || !a.avatar.isValid) texto += "   ¡Avatar no válido!";
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(texto);
            if (GUILayout.Button("Seleccionar", GUILayout.Width(90))) { Selection.activeGameObject = a.gameObject; EditorGUIUtility.PingObject(a.gameObject); }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    // Recoloca cada malla exportada sobre el esqueleto del modelo base.
    // Blender exporta el esqueleto girado 180° respecto al FBX original: lo compensamos aquí,
    // y recalculamos las bindposes con los huesos del modelo base (mismo orden de huesos).
    public static string PrepararMallas()
    {
        Directory.CreateDirectory(CarpetaMallas);
        GameObject baseModelo = AssetDatabase.LoadAssetAtPath<GameObject>(ModeloBase);
        GameObject a = Instantiate(baseModelo);
        SkinnedMeshRenderer ra = a.GetComponentInChildren<SkinnedMeshRenderer>();
        Dictionary<string, int> indiceBase = new Dictionary<string, int>();
        for (int i = 0; i < ra.bones.Length; i++) indiceBase[ra.bones[i].name] = i;
        int hechas = 0;
        string errores = "";
        foreach (string n in Modelos())
        {
            GameObject b = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaModelos + "/" + n + ".fbx"));
            SkinnedMeshRenderer rb = b.GetComponentInChildren<SkinnedMeshRenderer>();
            // giro que lleva el esqueleto exportado al del modelo base
            b.transform.rotation = Quaternion.Euler(0, 180, 0);
            Matrix4x4 aBase = ra.transform.worldToLocalMatrix * rb.transform.localToWorldMatrix;

            Mesh malla = Instantiate(rb.sharedMesh);
            malla.name = n;
            Vector3[] vertices = malla.vertices;
            Vector3[] normales = malla.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = aBase.MultiplyPoint3x4(vertices[i]);
                if (i < normales.Length) normales[i] = aBase.MultiplyVector(normales[i]).normalized;
            }
            malla.vertices = vertices;
            malla.normals = normales;

            // índices de hueso: del orden del FBX nuevo al orden del modelo base
            int[] cambio = new int[rb.bones.Length];
            bool bien = true;
            for (int i = 0; i < rb.bones.Length; i++)
            {
                if (!indiceBase.ContainsKey(rb.bones[i].name)) { bien = false; errores += n + ": falta " + rb.bones[i].name + "\n"; break; }
                cambio[i] = indiceBase[rb.bones[i].name];
            }
            if (bien)
            {
                BoneWeight[] pesos = malla.boneWeights;
                for (int i = 0; i < pesos.Length; i++)
                {
                    BoneWeight p = pesos[i];
                    p.boneIndex0 = cambio[p.boneIndex0]; p.boneIndex1 = cambio[p.boneIndex1];
                    p.boneIndex2 = cambio[p.boneIndex2]; p.boneIndex3 = cambio[p.boneIndex3];
                    pesos[i] = p;
                }
                malla.boneWeights = pesos;
                malla.bindposes = ra.sharedMesh.bindposes;   // las mismas del modelo base
                malla.RecalculateBounds();
                string ruta = CarpetaMallas + "/" + n + ".asset";
                AssetDatabase.DeleteAsset(ruta);
                AssetDatabase.CreateAsset(malla, ruta);
                hechas++;
            }
            DestroyImmediate(b);
        }
        DestroyImmediate(a);
        AssetDatabase.SaveAssets();
        return "Mallas preparadas: " + hechas + "\n" + errores;
    }

    // Escena de desarrollo: suelo, luz y todos los modelos (femeninos y base) andando en círculo
    static void AbrirEscenaPruebas()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(EscenaPruebas)) { EditorSceneManager.OpenScene(EscenaPruebas); return; }
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo"; suelo.transform.localScale = new Vector3(3, 1, 3);
        GameObject silla = GameObject.CreatePrimitive(PrimitiveType.Cube);
        silla.name = "Silla de pruebas"; silla.transform.position = new Vector3(0, .22f, 4); silla.transform.localScale = new Vector3(.5f, .45f, .5f);
        GameObject baseModelo = AssetDatabase.LoadAssetAtPath<GameObject>(ModeloBase);
        RuntimeAnimatorController controlador = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/AnimationCharacter/AnimacionPersonaje.controller");
        List<string> nombres = Modelos();
        nombres.Insert(0, "");
        for (int i = 0; i < nombres.Count; i++)
        {
            GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(baseModelo);
            g.transform.position = new Vector3((i - nombres.Count / 2f) * 1.2f, 0, 0);
            g.transform.rotation = Quaternion.Euler(0, 180, 0);
            Animator anim = g.GetComponent<Animator>();
            if (anim == null) anim = g.AddComponent<Animator>();
            anim.runtimeAnimatorController = controlador;
            if (nombres[i] != "")
            {
                g.name = nombres[i];
                AspectoPersonaje aspecto = g.AddComponent<AspectoPersonaje>();
                SerializedObject so = new SerializedObject(aspecto);
                so.FindProperty("personaje").stringValue = nombres[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else g.name = "Modelo base";
        }
        Camera.main.transform.position = new Vector3(0, 1.5f, -6);
        Camera.main.transform.rotation = Quaternion.Euler(8, 0, 0);
        Directory.CreateDirectory(Path.GetDirectoryName(EscenaPruebas));
        EditorSceneManager.SaveScene(escena, EscenaPruebas);
    }
}
