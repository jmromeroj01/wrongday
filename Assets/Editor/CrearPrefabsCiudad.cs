using UnityEditor;
using UnityEngine;

// Script de EDITOR: añade "Herramientas > Crear prefabs de vallas".
// Crea en Assets/Prefabs/Ciudad dos tramos rectos de vallas (5 y 10 vallas seguidas),
// colocadas a la medida exacta de una valla para que no queden huecos ni solapes.
public static class CrearPrefabsCiudad
{
    const string RutaValla = "Assets/SimplePoly City - Low Poly Assets/Prefab/Props/Props_Fence.prefab";
    const string CarpetaDestino = "Assets/Prefabs/Ciudad";

    [MenuItem("Herramientas/Crear prefabs de vallas")]
    public static void CrearVallas()
    {
        GameObject valla = AssetDatabase.LoadAssetAtPath<GameObject>(RutaValla);
        if (valla == null)
        {
            EditorUtility.DisplayDialog("Crear vallas", "No encuentro la valla en:\n" + RutaValla, "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder(CarpetaDestino))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            AssetDatabase.CreateFolder("Assets/Prefabs", "Ciudad");
        }

        float largo5 = CrearTramo(valla, 5);
        float largo10 = CrearTramo(valla, 10);

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Crear vallas",
            "Creados en " + CarpetaDestino + ":\n\n" +
            "Props_TramoVallas_5  (" + largo5.ToString("0.##") + " m)\n" +
            "Props_TramoVallas_10 (" + largo10.ToString("0.##") + " m)", "OK");
    }

    // Crea un tramo con 'cantidad' vallas en fila, lo guarda como prefab y devuelve su largo en metros
    static float CrearTramo(GameObject valla, int cantidad)
    {
        string nombre = "Props_TramoVallas_" + cantidad;
        GameObject tramo = new GameObject(nombre);

        // 1. Medir una valla para saber cuánto ocupa y en qué dirección es larga
        GameObject primera = (GameObject)PrefabUtility.InstantiatePrefab(valla, tramo.transform);
        Bounds medida = Medir(primera);
        bool largaEnX = medida.size.x >= medida.size.z;
        float largoValla = largaEnX ? medida.size.x : medida.size.z;
        Vector3 paso = largaEnX ? Vector3.right * largoValla : Vector3.forward * largoValla;

        // 2. Colocar las vallas una detrás de otra, con el tramo centrado en el objeto padre
        for (int i = 0; i < cantidad; i++)
        {
            GameObject pieza = (i == 0) ? primera
                : (GameObject)PrefabUtility.InstantiatePrefab(valla, tramo.transform);
            pieza.transform.localPosition = paso * (i - (cantidad - 1) / 2f);
        }

        // 3. Un solo collider que cubre todo el tramo, para que no se pueda atravesar
        Bounds total = Medir(tramo);
        BoxCollider caja = tramo.AddComponent<BoxCollider>();
        caja.center = total.center;   // el padre está en (0,0,0), así que mundo = local
        caja.size = total.size;

        // 4. Guardar como prefab y borrar el objeto temporal de la escena
        PrefabUtility.SaveAsPrefabAsset(tramo, CarpetaDestino + "/" + nombre + ".prefab");
        Object.DestroyImmediate(tramo);

        return largaEnX ? total.size.x : total.size.z;
    }

    // Caja que envuelve todos los modelos de un objeto (y sus hijos)
    static Bounds Medir(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        Bounds b = new Bounds(obj.transform.position, Vector3.zero);
        bool primero = true;
        foreach (Renderer r in renderers)
        {
            if (primero) { b = r.bounds; primero = false; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }
}
