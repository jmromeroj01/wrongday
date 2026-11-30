using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script de EDITOR: "Herramientas > Ampliar barrio del protagonista".
// Rodea la casa del protagonista de más chalets con tres manzanas nuevas:
//   - Este:     X 250-310, Z 250-310 (al otro lado de la calle de la casa)
//   - Norte:    X 130-230, Z 330-390 (justo encima)
//   - Noreste:  X 250-310, Z 330-390
// Mismo sistema que "Ampliar ciudad": casilla (i, j) de carretera = X 20·i, Z 20·j.
// Solo se ejecuta una vez. No se puede deshacer con Ctrl + Z.
public static class AmpliarBarrioProtagonista
{
    const string Pack = "Assets/SimplePoly City - Low Poly Assets/";
    const string Calles = Pack + "Prefab/Roads/";
    const string Casas = Pack + "Prefab/Buildings/";
    const string Plantas = Pack + "Prefab/Natures/";
    const string Props = Pack + "Prefab/Props/";
    const string Coches = Pack + "Prefab/Vehicles/Vehicle with Static Wheels/";
    const int NorteSur = 0, EsteOeste = 1;

    static Transform carreteras, edificios, decoracion, vehiculos;
    static int nuevas, quitadas, casaN;

    static readonly string[] ModelosCasa = {
        "Building_House_02_color02", "Building_House_01_color03", "Building_House_03_color01", "Building_House_02_color01",
        "Building_House_01_color01", "Building_House_03_color02", "Building_House_02_color03", "Building_House_01_color02",
        "Building_House_03_color03" };
    static readonly string[] ModelosCoche = {
        "Vehicle_Car_color02", null, "Vehicle_SUV_color03", null, "Vehicle_Pick up Truck_color01", "Vehicle_Car_color01", null, "Vehicle_SUV_color01" };

    [MenuItem("Herramientas/Ampliar barrio del protagonista", false, -90)]
    public static void Ampliar()
    {
        Scene escena = SceneManager.GetActiveScene();
        Selection.activeObject = null;
        carreteras = Grupo(escena, "Carreteras");
        edificios = Grupo(escena, "Edificios");
        decoracion = Grupo(escena, "Decoracion");
        vehiculos = Grupo(escena, "Vehiculos");
        if (Casilla(16, 20) != null)
        {
            EditorUtility.DisplayDialog("Ampliar barrio", "La ampliación ya está hecha.", "OK");
            return;
        }
        nuevas = 0; quitadas = 0; casaN = 0;

        Despejar(250f, 330f, 250f, 410f);
        Despejar(120f, 250f, 320f, 410f);

        // Calles
        Calle("Road T_Intersection_01", 16, 12, 3);                 // antes curva: ahora sigue hacia el norte
        for (int j = 13; j <= 15; j++) Calle("Road Lane_01", 16, j, NorteSur);
        Calle("Road T_Intersection_01", 16, 16, 3);
        for (int j = 17; j <= 19; j++)
        {
            Calle("Road Lane_01", 6, j, NorteSur);
            Calle("Road Lane_01", 12, j, NorteSur);
            Calle("Road Lane_01", 16, j, NorteSur);
        }
        Calle("Road Intersection_01", 6, 16, 0);                    // antes T
        Calle("Road Intersection_01", 12, 16, 0);                   // antes curva
        for (int i = 13; i <= 15; i++) { Calle("Road Lane_01", i, 16, EsteOeste); Calle("Road Lane_01", i, 20, EsteOeste); }
        Calle("Road Corner_01", 6, 20, 2);
        for (int i = 7; i <= 11; i++) Calle("Road Lane_01", i, 20, EsteOeste);
        Calle("Road T_Intersection_01", 12, 20, 2);
        Calle("Road Corner_01", 16, 20, 3);

        // Farolas
        foreach (float x in new[] { 140f, 165f, 190f, 215f, 265f, 295f }) { Farola(x, 327.5f, 90f); Farola(x, 392.5f, 270f); }
        foreach (float x in new[] { 265f, 295f }) Farola(x, 312.5f, 270f);
        Farola(312.5f, 270f, 0f); Farola(312.5f, 300f, 0f); Farola(312.5f, 350f, 0f); Farola(312.5f, 380f, 0f);
        Farola(127.5f, 360f, 180f); Farola(232.5f, 350f, 0f); Farola(247.5f, 370f, 180f);

        // Manzanas de chalets
        Manzana(new[] { 265f, 295f }, 250f, 30f);
        Manzana(new[] { 142.5f, 167.5f, 192.5f, 217.5f }, 330f, 25f);
        Manzana(new[] { 265f, 295f }, 330f, 30f);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorUtility.DisplayDialog("Ampliar barrio", "Chalets nuevos: " + casaN + "\nPiezas nuevas: " + nuevas +
            "\nPiezas quitadas: " + quitadas + "\n\nGuarda la escena con Ctrl + S.", "OK");
    }

    // Manzana de 60 m de fondo (zSur a zSur+60) con dos filas de casas espalda con espalda.
    // Fila sur mira a la calle de abajo; fila norte, a la de arriba.
    static void Manzana(float[] parcelas, float zSur, float ancho)
    {
        float xIni = parcelas[0] - ancho / 2f, xFin = parcelas[parcelas.Length - 1] + ancho / 2f;
        for (int n = 0; n < parcelas.Length; n++)
        {
            float pc = parcelas[n];
            // Fila sur
            Poner(Casas + ModelosCasa[casaN % ModelosCasa.Length] + ".prefab", edificios, new Vector3(pc - 2.5f, 0f, zSur + 14f), 180f);
            Suelo(new Vector3(pc + 9.5f, 0f, zSur + 6f));
            string coche = ModelosCoche[casaN % ModelosCoche.Length];
            if (coche != null) Poner(Coches + coche + ".prefab", vehiculos, new Vector3(pc + 9.5f, 0.2f, zSur + 5.5f), 180f);
            Poner(Plantas + "Natures_Cube Tree.prefab", decoracion, new Vector3(pc + 6f, 0f, zSur + 25f), 0f);
            casaN++;
            // Fila norte
            Poner(Casas + ModelosCasa[casaN % ModelosCasa.Length] + ".prefab", edificios, new Vector3(pc - 1.5f, 0f, zSur + 46f), 0f);
            Suelo(new Vector3(pc + 9.5f, 0f, zSur + 54f));
            coche = ModelosCoche[casaN % ModelosCoche.Length];
            if (coche != null) Poner(Coches + coche + ".prefab", vehiculos, new Vector3(pc + 9.5f, 0.2f, zSur + 54.5f), 0f);
            Poner(Plantas + "Natures_Fir Tree.prefab", decoracion, new Vector3(pc - 8f, 0f, zSur + 35f), 0f);
            casaN++;
            // Seto entre esta parcela y la siguiente
            if (n < parcelas.Length - 1) Seto(new Vector3(pc + ancho / 2f, 0f, zSur + 30f), 0f, 58f);
        }
        Seto(new Vector3((xIni + xFin) / 2f, 0f, zSur + 30f), 90f, xFin - xIni - 2f);   // seto del fondo
    }

    static void Seto(Vector3 centro, float giro, float largo)
    {
        Poner(Plantas + "Natures_Grass Fence.prefab", decoracion, centro, giro, new Vector3(1f, 1f, largo / 7f));
    }

    static void Suelo(Vector3 centro)
    {
        Poner(Plantas + "Natures_House Floor.prefab", decoracion, centro, 0f, new Vector3(1.2f, 1f, 1.2f), false);
    }

    static void Farola(float x, float z, float giro)
    {
        Poner(Props + "Props_Street Light.prefab", decoracion, new Vector3(x, 0.2f, z), giro);
    }

    static Transform Casilla(int i, int j)
    {
        foreach (Transform t in carreteras)
            if (Mathf.Abs(t.position.x - i * 20f) < 1f && Mathf.Abs(t.position.z - j * 20f) < 1f && t.name.StartsWith("Road")) return t;
        return null;
    }

    static void Calle(string pieza, int i, int j, int giro)
    {
        Vector3 p = new Vector3(i * 20f, 0f, j * 20f);
        for (int k = carreteras.childCount - 1; k >= 0; k--)
        {
            Transform t = carreteras.GetChild(k);
            if (Mathf.Abs(t.position.x - p.x) < 1f && Mathf.Abs(t.position.z - p.z) < 1f)
            {
                Object.DestroyImmediate(t.gameObject);
                quitadas++;
            }
        }
        Poner(Calles + pieza + ".prefab", carreteras, p, giro * 90f);
    }

    static GameObject Poner(string ruta, Transform padre, Vector3 pos, float giroY, Vector3? escala = null, bool conCollider = true)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (asset == null) { Debug.LogError("No encuentro el prefab " + ruta); return null; }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, padre);
        go.transform.localScale = escala ?? Vector3.one;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
        if (conCollider) Caja(go);
        nuevas++;
        return go;
    }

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

    static void Despejar(float x0, float x1, float z0, float z1)
    {
        foreach (Transform grupo in new[] { decoracion, vehiculos, edificios })
            for (int k = grupo.childCount - 1; k >= 0; k--)
            {
                Transform t = grupo.GetChild(k);
                Vector3 p = t.position;
                if (p.x >= x0 && p.x <= x1 && p.z >= z0 && p.z <= z1 && t.name != "Building_CasaProtagonista")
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
