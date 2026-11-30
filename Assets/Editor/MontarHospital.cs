using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script de EDITOR: añade "Herramientas > Montar hospital".
// Deja el hospital como un único objeto: edificios blancos, cartel con placa roja,
// aparcamiento con ambulancias, todo dentro de Building_Hospital y guardado como prefab.
// Se puede ejecutar más de una vez sin estropear nada.
public static class MontarHospital
{
    const string Carpeta = "Assets/Modelos/Hospital";
    const string RutaTextura = Carpeta + "/Hospital_Blanco.png";
    const string RutaMatBlanco = Carpeta + "/Hospital_Blanco.mat";
    const string RutaMatPlaca = Carpeta + "/Hospital_Placa.mat";
    const string RutaPrefab = "Assets/Prefabs/Ciudad/Building_Hospital.prefab";

    // Zona del aparcamiento que hay al lado del hospital (coordenadas del mundo)
    static readonly Rect ZonaAparcamiento = new Rect(200f, 10f, 32f, 40f); // X 200-232, Z 10-50

    [MenuItem("Herramientas/Montar hospital")]
    public static void Montar()
    {
        Selection.activeObject = null;
        Scene escena = SceneManager.GetActiveScene();

        GameObject hospital = BuscarEnRaiz(escena, "Building_Hospital");
        if (hospital == null)
        {
            EditorUtility.DisplayDialog("Montar hospital", "No encuentro 'Building_Hospital' en la escena.", "OK");
            return;
        }
        Vector3 centro = hospital.transform.position;

        // 1. Meter el cartel dentro del hospital (sin moverlo de sitio) y ponerle nombres claros
        int cartel = 0;
        cartel += Adoptar(escena, hospital, centro, "Text (TMP)", "Cartel_Texto");
        cartel += Adoptar(escena, hospital, centro, "Cube", "Cartel_Placa");
        cartel += Adoptar(escena, hospital, centro, "Cylinder", "Cartel_Poste_1");
        cartel += Adoptar(escena, hospital, centro, "Cylinder (1)", "Cartel_Poste_2");

        // 2. Aparcamiento: piezas de suelo y ambulancias que están en la zona de al lado
        Transform aparcamiento = hospital.transform.Find("Aparcamiento");
        if (aparcamiento == null)
        {
            aparcamiento = new GameObject("Aparcamiento").transform;
            aparcamiento.SetParent(hospital.transform, false);
        }
        int piezas = 0, ambulancias = 0;
        foreach (Transform t in TodasLasPiezas(escena))
        {
            if (t.IsChildOf(hospital.transform)) continue;
            Vector3 p = t.position;
            if (!ZonaAparcamiento.Contains(new Vector2(p.x, p.z))) continue;

            string n = t.name;
            bool esSueloAparcamiento = n.StartsWith("Road Split Line") || n.StartsWith("Road Concrete Tile");
            bool esAmbulancia = n.StartsWith("Vehicle_Ambulance");
            if (!esSueloAparcamiento && !esAmbulancia) continue;

            t.SetParent(aparcamiento, true);
            if (esAmbulancia) ambulancias++; else piezas++;
        }

        // 3. Edificios en blanco (solo los del hospital: el material original del pack no se toca)
        Material blanco = CrearMaterialBlanco();
        int edificios = 0;
        foreach (Transform hijo in hospital.transform)
        {
            if (!hijo.name.StartsWith("Building_Residential")) continue;
            foreach (Renderer r in hijo.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = blanco;
                r.sharedMaterials = mats;
            }
            edificios++;
        }

        // 4. Placa del cartel en rojo, para que se vea de lejos
        Transform placa = hospital.transform.Find("Cartel_Placa");
        if (placa != null) placa.GetComponent<Renderer>().sharedMaterial = CrearMaterialPlaca();

        // 5. Guardar todo como prefab (y la escena queda enlazada a él)
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Ciudad"))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            AssetDatabase.CreateFolder("Assets/Prefabs", "Ciudad");
        }
        PrefabUtility.SaveAsPrefabAssetAndConnect(hospital, RutaPrefab, InteractionMode.AutomatedAction);

        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = hospital;
        EditorUtility.DisplayDialog("Montar hospital",
            "Edificios en blanco: " + edificios +
            "\nPiezas del cartel metidas: " + cartel +
            "\nAparcamiento: " + piezas + " piezas y " + ambulancias + " ambulancias" +
            "\n\nPrefab guardado en " + RutaPrefab + "\nGuarda la escena con Ctrl + S.", "OK");
    }

    // Mete en el hospital un objeto suelto de la escena (si está cerca) y le cambia el nombre
    static int Adoptar(Scene escena, GameObject padre, Vector3 centro, string nombre, string nuevoNombre)
    {
        if (padre.transform.Find(nuevoNombre) != null) return 0; // ya estaba hecho
        foreach (GameObject obj in escena.GetRootGameObjects())
        {
            if (obj.name != nombre) continue;
            if (Vector3.Distance(obj.transform.position, centro) > 40f) continue;
            obj.transform.SetParent(padre.transform, true); // true = no se mueve de sitio
            obj.name = nuevoNombre;
            return 1;
        }
        return 0;
    }

    // Todas las piezas sueltas de los grupos (Carreteras, Vehiculos...) y de la raíz
    static List<Transform> TodasLasPiezas(Scene escena)
    {
        List<Transform> lista = new List<Transform>();
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            lista.Add(raiz.transform);
            foreach (Transform hijo in raiz.transform) lista.Add(hijo);
        }
        return lista;
    }

    static Material CrearMaterialBlanco()
    {
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(RutaMatBlanco);
        if (existente != null) return existente;

        Material original = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/SimplePoly City - Low Poly Assets/Materials/Building_Residential_color02.mat");
        Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTextura);
        Material nuevo = new Material(original);   // copia: mismo shader y ajustes que el original
        nuevo.SetTexture("_BaseMap", textura);
        nuevo.SetTexture("_MainTex", textura);
        AssetDatabase.CreateAsset(nuevo, RutaMatBlanco);
        return nuevo;
    }

    static Material CrearMaterialPlaca()
    {
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(RutaMatPlaca);
        if (existente != null) return existente;

        Material original = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/SimplePoly City - Low Poly Assets/Materials/Building_Residential_color02.mat");
        Material nuevo = new Material(original);
        nuevo.SetTexture("_BaseMap", null);
        nuevo.SetTexture("_MainTex", null);
        Color rojo = new Color(0.80f, 0.12f, 0.15f);
        nuevo.SetColor("_BaseColor", rojo);
        nuevo.SetColor("_Color", rojo);
        AssetDatabase.CreateAsset(nuevo, RutaMatPlaca);
        return nuevo;
    }

    static GameObject BuscarEnRaiz(Scene escena, string nombre)
    {
        foreach (GameObject obj in escena.GetRootGameObjects())
            if (obj.name == nombre) return obj;
        return null;
    }
}
