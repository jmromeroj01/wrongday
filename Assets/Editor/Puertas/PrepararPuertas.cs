using UnityEditor;
using UnityEngine;

// Herramientas para usar el "Free Wood Door Pack" en el juego.
// 1) Los materiales del pack (y los de HyperCars) usan el shader Standard, que en URP se ve rosa: se pasan a URP/Lit.
// 2) Se crean prefabs propios en Assets/Puertas/Prefabs, uno por tipo de edificio, con PuertaInteractiva
//    en lugar del script Door del pack (que movía la puerta él solo con otra tecla).
public static class PrepararPuertas
{
    const string Pack = "Assets/Free Wood Door Pack";
    const string CarpetaPrefabs = "Assets/Puertas/Prefabs";

    // Tipo de edificio → modelo y color del pack. Los nombres son los que usa el resto del juego.
    static readonly string[,] Tipos =
    {
        { "Puerta_Banco",      "Door_13", "Venge"  },   // paneles clásicos y oscuros, la más elegante
        { "Puerta_Despacho",   "Door_12", "Coffe"  },   // despachos del banco
        { "Puerta_Tienda",     "Door_7",  "Milk"   },
        { "Puerta_Casa",       "Door_4",  "Brown"  },
        { "Puerta_Oficina",    "Door_8",  "White"  },
        { "Puerta_Interior",   "Door_1",  "White"  },
        { "Puerta_Industrial", "Door_10", "Black"  },   // de lamas, para taller y fábrica
        { "Puerta_Servicio",   "Door_9",  "Black"  },   // puertas traseras cerradas con llave
    };

    [MenuItem("Tools/Puertas/1. Convertir materiales a URP (puertas y coches de lujo)")]
    public static void ConvertirTodo()
    {
        int total = ConvertirCarpeta(Pack + "/Materials") + ConvertirCarpeta("Assets/HyperCars");
        Debug.Log("Materiales pasados a URP/Lit: " + total);
    }

    [MenuItem("Tools/Puertas/2. Crear prefabs de puertas")]
    public static void CrearPrefabs()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Puertas")) AssetDatabase.CreateFolder("Assets", "Puertas");
        if (!AssetDatabase.IsValidFolder(CarpetaPrefabs)) AssetDatabase.CreateFolder("Assets/Puertas", "Prefabs");

        AudioClip abrir = AssetDatabase.LoadAssetAtPath<AudioClip>(Pack + "/Audio/Door_Open.wav");
        AudioClip cerrar = AssetDatabase.LoadAssetAtPath<AudioClip>(Pack + "/Audio/Door_Close.wav");

        for (int i = 0; i < Tipos.GetLength(0); i++)
        {
            string nombre = Tipos[i, 0];
            string modelo = Tipos[i, 1];
            string ruta = Pack + "/Prefab/Wood/" + modelo + "/" + modelo + "_" + Tipos[i, 2] + ".prefab";
            GameObject original = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (original == null)
            {
                Debug.LogWarning("No encuentro " + ruta);
                continue;
            }

            // Se copia el contenido (no como variante) para poder quitar el script del pack
            GameObject puerta = (GameObject)Object.Instantiate(original);
            puerta.name = nombre;
            Transform hoja = puerta.transform.Find("Door");
            foreach (DoorScript.Door viejo in puerta.GetComponentsInChildren<DoorScript.Door>(true))
                Object.DestroyImmediate(viejo);

            PuertaInteractiva control = puerta.AddComponent<PuertaInteractiva>();
            control.hoja = hoja;
            control.sonidoAbrir = abrir;
            control.sonidoCerrar = cerrar;
            if (nombre == "Puerta_Servicio")
            {
                control.cerradaConLlave = true;
                control.avisoCerrada = "Solo personal autorizado.";
            }

            PrefabUtility.SaveAsPrefabAsset(puerta, CarpetaPrefabs + "/" + nombre + ".prefab");
            Object.DestroyImmediate(puerta);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Prefabs de puertas creados en " + CarpetaPrefabs);
    }

    // Mismo orden que los locales de LocalesCiudad:
    // Bar, Máscaras, Armería, Banco, Mi piso, Taller, Café, Estación, Hospital, Comisaría
    static readonly string[] PuertaDeCadaLocal =
    {
        "Puerta_Tienda", "Puerta_Tienda", "Puerta_Industrial", "Puerta_Banco", "Puerta_Casa",
        "Puerta_Industrial", "Puerta_Tienda", "Puerta_Oficina", "Puerta_Interior", "Puerta_Oficina"
    };

    [MenuItem("Tools/Puertas/3. Asignar puertas a los locales")]
    public static void AsignarALocales()
    {
        LocalesCiudad locales = Object.FindAnyObjectByType<LocalesCiudad>();
        if (locales == null)
        {
            Debug.LogWarning("No hay LocalesCiudad en la escena abierta.");
            return;
        }
        SerializedObject so = new SerializedObject(locales);
        SerializedProperty lista = so.FindProperty("puertasEntrada");
        lista.arraySize = PuertaDeCadaLocal.Length;
        for (int i = 0; i < PuertaDeCadaLocal.Length; i++)
            lista.GetArrayElementAtIndex(i).objectReferenceValue = Prefab(PuertaDeCadaLocal[i]);
        so.ApplyModifiedProperties();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(locales.gameObject.scene);
        Debug.Log("Puertas asignadas a " + PuertaDeCadaLocal.Length + " locales.");
    }

    public static GameObject Prefab(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/" + nombre + ".prefab");
    }

    // Copia las texturas y colores del shader Standard a URP/Lit. Devuelve cuántos ha cambiado.
    public static int ConvertirCarpeta(string carpeta)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        int cambiados = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { carpeta }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null || m.shader == null || m.shader.name != "Standard") continue;

            Texture principal = m.GetTexture("_MainTex");
            Color color = m.GetColor("_Color");
            Texture normal = m.GetTexture("_BumpMap");
            Texture metalico = m.GetTexture("_MetallicGlossMap");
            Texture oclusion = m.GetTexture("_OcclusionMap");
            Texture emision = m.GetTexture("_EmissionMap");
            Color colorEmision = m.GetColor("_EmissionColor");
            float metal = m.GetFloat("_Metallic");
            float brillo = m.GetFloat("_Glossiness");
            float modo = m.GetFloat("_Mode");          // 0 opaco, 1 recorte, 2 fundido, 3 transparente
            bool emite = m.IsKeywordEnabled("_EMISSION");

            m.shader = lit;
            m.SetTexture("_BaseMap", principal);
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BumpMap", normal);
            if (normal != null) m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", metalico);
            if (metalico != null) m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_OcclusionMap", oclusion);
            if (oclusion != null) m.EnableKeyword("_OCCLUSIONMAP");
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", brillo);
            if (emite)
            {
                m.SetTexture("_EmissionMap", emision);
                m.SetColor("_EmissionColor", colorEmision);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (modo >= 2f)
            {
                // Cristales: superficie transparente
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else if (modo >= 1f)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            EditorUtility.SetDirty(m);
            cambiados++;
        }
        AssetDatabase.SaveAssets();
        return cambiados;
    }
}
