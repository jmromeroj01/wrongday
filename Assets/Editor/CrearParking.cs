using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script de EDITOR: "Herramientas > Crear parking público (junto al hospital)".
// Convierte la zona verde entre el hospital, la zona industrial y la comisaría en un parking:
//   - Quita el tramo de calle que separaba el hospital de la zona verde (Road Lane_01 (24) y (25)).
//     Las dos T que quedan en los extremos se usan como entradas al parking.
//   - Asfalto, plazas pintadas, setos, árboles y farolas.
//   - Un supermercado al fondo, con su acera.
//   - Los coches normales que había en el parking del hospital pasan aquí: allí quedan solo ambulancias.
// Solo se ejecuta una vez. No se puede deshacer con Ctrl + Z.
public static class CrearParking
{
    const string Pack = "Assets/SimplePoly City - Low Poly Assets/";
    const string Calles = Pack + "Prefab/Roads/";
    const string Plantas = Pack + "Prefab/Natures/";
    const string Props = Pack + "Prefab/Props/";
    const string Casas = Pack + "Prefab/Buildings/";
    const string Coches = Pack + "Prefab/Vehicles/Vehicle with Static Wheels/";

    const float Plaza = 3.6f;      // ancho de cada plaza (los coches del pack miden unos 3 m)

    static Transform parking, vehiculos;
    static int nuevas, quitadas;

    [MenuItem("Herramientas/Crear parking público (junto al hospital)", false, -100)]
    public static void Crear()
    {
        if (GameObject.Find("Road_AparcamientoPublico") != null)
        {
            EditorUtility.DisplayDialog("Crear parking", "El parking ya está hecho.", "OK");
            return;
        }
        Selection.activeObject = null;
        nuevas = 0; quitadas = 0;
        Scene escena = SceneManager.GetActiveScene();
        Transform carreteras = Grupo(escena, "Carreteras");
        Transform decoracion = Grupo(escena, "Decoracion");
        Transform edificios = Grupo(escena, "Edificios");
        vehiculos = Grupo(escena, "Vehiculos");

        // 1. Quitar el tramo de calle entre el hospital y la zona verde
        foreach (string nombre in new[] { "Road Lane_01 (24)", "Road Lane_01 (25)" })
        {
            Transform t = carreteras.Find(nombre);
            if (t != null) { Object.DestroyImmediate(t.gameObject); quitadas++; }
        }

        // 2. Despejar la zona (árboles, molinos, farolas de ese tramo, coches aparcados en él...)
        Despejar(new[] { decoracion, vehiculos, edificios }, 225f, 310f, 10f, 50f);
        Despejar(new[] { decoracion, vehiculos, edificios }, 250f, 310f, 50f, 110f);

        GameObject raiz = new GameObject("Road_AparcamientoPublico");
        raiz.transform.SetParent(carreteras, false);
        parking = raiz.transform;

        // 3. Suelo: asfalto (zona baja X 225-310 y zona alta X 250-310) y acera del supermercado
        Pieza(Calles + "Road Tile Small.prefab", new Vector3(227.5f, 0f, 30f), 0f, new Vector3(0.5f, 1f, 4f), false);  // une con el hospital
        Pieza(Calles + "Road Tile.prefab", new Vector3(270f, 0f, 30f), 0f, new Vector3(4f, 1f, 2f), false);
        Pieza(Calles + "Road Tile.prefab", new Vector3(280f, 0f, 69f), 0f, new Vector3(3f, 1f, 1.9f), false);
        Pieza(Calles + "Road Concrete Tile.prefab", new Vector3(280f, 0f, 90.75f), 0f, new Vector3(3f, 1f, 0.275f), false);

        // 4. Plazas. Filas de coches a lo largo de X, con pasillos de 7 m entre ellas.
        //    Cada fila: Z del centro, desde qué X, cuántas plazas y hacia dónde miran los coches.
        List<Vector4> plazas = new List<Vector4>();   // x, z, giro
        Fila(14.25f, 252f, 13, 180f, plazas);        // fila 1, pegada al seto del sur
        Fila(28.25f, 252f, 13, 0f, plazas);          // filas 2 y 3, espalda con espalda
        Fila(35.75f, 252f, 13, 180f, plazas);
        Fila(49.25f, 258f, 11, 0f, plazas);          // filas 4 y 5
        Fila(56.75f, 258f, 11, 180f, plazas);
        Fila(70.25f, 258f, 11, 0f, plazas);          // filas 6 y 7
        Fila(77.75f, 258f, 11, 180f, plazas);

        // 5. Vegetación
        Pieza(Plantas + "Natures_Grass Bar.prefab", new Vector3(280f, 0f, 10.6f), 90f, new Vector3(1f, 1f, 60f / 7f), true);   // seto del sur
        foreach (float z in new[] { 32f, 53f, 74f })
        {
            float x0 = z < 40f ? 252f : 258f;
            float largo = 301f - x0;
            Pieza(Plantas + "Natures_Grass Bar.prefab", new Vector3(x0 + largo / 2f, 0f, z), 90f, new Vector3(1f, 1f, largo / 7f), true);
            for (float x = x0 + Plaza; x < 300f; x += Plaza * 2f)
                Pieza(Plantas + "Natures_Pot Bush_small.prefab", new Vector3(x, 0.8f, z), 0f, null, false);
            Pieza(Props + "Props_Street Light.prefab", new Vector3(x0 + Plaza * 3f, 0f, z), 90f, null, true);
            Pieza(Props + "Props_Street Light.prefab", new Vector3(x0 + Plaza * 9f, 0f, z), 90f, null, true);
        }
        // Separación con el aparcamiento de ambulancias del hospital: macetas con dos huecos de paso
        foreach (float z in new[] { 12f, 16f, 28f, 32f, 44f, 48f })
            Pieza(Plantas + "Natures_Pot Bush_big.prefab", new Vector3(227.5f, 0f, z), 0f, null, true);
        // Árboles alrededor del supermercado
        foreach (Vector3 p in new[] { new Vector3(255f, 0f, 98f), new Vector3(255f, 0f, 106f), new Vector3(263f, 0f, 106f),
                                      new Vector3(305f, 0f, 98f), new Vector3(305f, 0f, 106f), new Vector3(300.5f, 0f, 107f) })
            Pieza(Plantas + "Natures_Big Tree.prefab", p, 0f, null, true);

        // 6. Supermercado al fondo, mirando al parking, con bancos, papeleras y macetas en la acera
        GameObject super = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(Casas + "Building_Super Market.prefab"), edificios);
        super.transform.SetPositionAndRotation(new Vector3(283f, 0f, 101f), Quaternion.Euler(0f, 180f, 0f));
        Caja(super); nuevas++;
        Pieza(Props + "Props_Bench_1.prefab", new Vector3(265f, 0.2f, 91.5f), 180f, null, true);
        Pieza(Props + "Props_Bench_1.prefab", new Vector3(301f, 0.2f, 91.5f), 180f, null, true);
        Pieza(Props + "Props_Dustbin.prefab", new Vector3(268.5f, 0.2f, 91.8f), 0f, null, true);
        Pieza(Props + "Props_Dustbin.prefab", new Vector3(297.5f, 0.2f, 91.8f), 0f, null, true);
        foreach (float x in new[] { 252f, 258f, 304f, 308f })
            Pieza(Plantas + "Natures_Pot Bush_big.prefab", new Vector3(x, 0.2f, 92f), 0f, null, true);

        // 7. Coches: los que había en el aparcamiento del hospital pasan aquí, más algunos nuevos
        List<GameObject> coches = new List<GameObject>();
        foreach (Transform t in vehiculos)
        {
            Vector3 p = t.position;
            bool enHospital = p.x > 215f && p.x < 226f && p.z > 10f && p.z < 50f;
            if (enHospital && !t.name.StartsWith("Vehicle_Ambulance")) coches.Add(t.gameObject);
        }
        string[] extra = { "Vehicle_Car_color01", "Vehicle_SUV_color03", "Vehicle_Taxi", "Vehicle_Car_color03", "Vehicle_Pick up Truck_color02",
                           "Vehicle_Car_color02", "Vehicle_SUV_color02", "Vehicle_Car_color01", "Vehicle_Pick up Truck_color03", "Vehicle_SUV_color01" };
        int[] huecos = { 1, 4, 5, 9, 15, 18, 20, 24, 28, 33, 36, 41, 45, 50, 55, 60, 63, 70 };   // plazas ocupadas
        int h = 0, movidos = coches.Count;
        foreach (GameObject c in coches)
        {
            // Los camiones no caben en una plaza: se aparcan junto a la acera del lado este
            if (c.name.Contains("Container") || c.name.Contains("Truck_"))
                Aparcar(c, new Vector4(305.5f, 30f, 0f, 0f));
            else if (h < huecos.Length)
                Aparcar(c, plazas[huecos[h++]]);
        }
        foreach (string nombre in extra)
        {
            if (h >= huecos.Length) break;
            GameObject c = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Coches + nombre + ".prefab"), vehiculos);
            Caja(c); nuevas++;
            Aparcar(c, plazas[huecos[h++]]);
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorUtility.DisplayDialog("Crear parking",
            "Plazas: " + plazas.Count + "\nCoches movidos desde el hospital: " + movidos +
            "\nPiezas nuevas: " + nuevas + "\nPiezas quitadas: " + quitadas + "\n\nGuarda la escena con Ctrl + S.", "OK");
    }

    // Una fila de plazas: rayas blancas cada 3,6 m y guarda el centro de cada plaza
    static void Fila(float z, float x0, int numero, float giroCoche, List<Vector4> plazas)
    {
        for (int i = 0; i <= numero; i++)
            Pieza(Calles + "Road Split Line.prefab", new Vector3(x0 + i * Plaza, 0.02f, z), 0f, null, false);
        for (int i = 0; i < numero; i++)
            plazas.Add(new Vector4(x0 + (i + 0.5f) * Plaza, z, giroCoche, 0f));
    }

    static void Aparcar(GameObject coche, Vector4 plaza)
    {
        coche.transform.SetParent(vehiculos, true);
        coche.transform.SetPositionAndRotation(new Vector3(plaza.x, 0f, plaza.y), Quaternion.Euler(0f, plaza.z, 0f));
    }

    static GameObject Pieza(string ruta, Vector3 pos, float giro, Vector3? escala, bool conCollider)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (asset == null) { Debug.LogError("No encuentro el prefab " + ruta); return null; }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parking);
        go.transform.localScale = escala ?? Vector3.one;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giro, 0f));
        if (conCollider) Caja(go);
        nuevas++;
        return go;
    }

    // BoxCollider que envuelve todos los modelos del objeto (medido en su espacio local)
    static void Caja(GameObject go)
    {
        if (go.GetComponent<Collider>() != null) return;
        Matrix4x4 aLocal = go.transform.worldToLocalMatrix;
        Bounds b = new Bounds();
        bool primero = true;
        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 m = aLocal * mf.transform.localToWorldMatrix;
            for (int c = 0; c < 8; c++)
            {
                Vector3 esquina = mb.center + Vector3.Scale(mb.extents,
                    new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                Vector3 v = m.MultiplyPoint3x4(esquina);
                if (primero) { b = new Bounds(v, Vector3.zero); primero = false; }
                else b.Encapsulate(v);
            }
        }
        if (primero) return;
        BoxCollider caja = go.AddComponent<BoxCollider>();
        caja.center = b.center;
        caja.size = new Vector3(Mathf.Max(b.size.x, 0.05f), Mathf.Max(b.size.y, 0.05f), Mathf.Max(b.size.z, 0.05f));
    }

    static void Despejar(Transform[] grupos, float x0, float x1, float z0, float z1)
    {
        foreach (Transform grupo in grupos)
            for (int k = grupo.childCount - 1; k >= 0; k--)
            {
                Transform t = grupo.GetChild(k);
                Vector3 p = t.position;
                if (p.x >= x0 && p.x <= x1 && p.z >= z0 && p.z <= z1)
                {
                    Object.DestroyImmediate(t.gameObject);
                    quitadas++;
                }
            }
    }

    static Transform Grupo(Scene escena, string nombre)
    {
        foreach (GameObject obj in escena.GetRootGameObjects())
            if (obj.name == nombre) return obj.transform;
        return new GameObject(nombre).transform;
    }
}
