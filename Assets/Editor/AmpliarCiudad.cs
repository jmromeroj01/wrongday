using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script de EDITOR: "Herramientas > Ampliar ciudad (comisaría y barrio norte)".
// Construye de una vez:
//   1. Barrio residencial norte: 12 chalets nuevos encima de la zona residencial actual.
//   2. Casa del protagonista: parcela grande con valla blanca, jardín y el coche del trabajo.
//   3. Comisaría al este del centro, con una calle nueva que une el centro con la zona industrial.
// Las calles van sobre la cuadrícula de 20 m del mapa: la casilla (i, j) está en X = 20·i, Z = 20·j.
// Solo se ejecuta una vez (si ya existe la comisaría, no hace nada). No se puede deshacer con Ctrl + Z.
public static class AmpliarCiudad
{
    const string Pack = "Assets/SimplePoly City - Low Poly Assets/";
    const string Calles = Pack + "Prefab/Roads/";
    const string Casas = Pack + "Prefab/Buildings/";
    const string Plantas = Pack + "Prefab/Natures/";
    const string Props = Pack + "Prefab/Props/";
    const string Coches = Pack + "Prefab/Vehicles/Vehicle with Static Wheels/";
    const string CarpetaPrefabs = "Assets/Prefabs/Ciudad/";

    // Giro de las piezas de carretera (en cuartos de vuelta)
    // Recta: 0 = norte-sur, 1 = este-oeste
    // Curva: 0 = norte+oeste, 1 = norte+este, 2 = este+sur, 3 = sur+oeste
    // T: le falta el lado 0 = sur, 1 = oeste, 2 = norte, 3 = este
    const int NorteSur = 0, EsteOeste = 1;

    static Transform carreteras, edificios, decoracion, vehiculos;
    static int piezasNuevas, piezasQuitadas;

    [MenuItem("Herramientas/Ampliar ciudad (comisaría y barrio norte)")]
    public static void Ampliar()
    {
        Scene escena = SceneManager.GetActiveScene();
        if (GameObject.Find("Building_Comisaria") != null)
        {
            EditorUtility.DisplayDialog("Ampliar ciudad", "La ampliación ya está hecha (existe Building_Comisaria).", "OK");
            return;
        }
        Selection.activeObject = null;
        piezasNuevas = 0; piezasQuitadas = 0;

        carreteras = Grupo(escena, "Carreteras");
        edificios = Grupo(escena, "Edificios");
        decoracion = Grupo(escena, "Decoracion");
        vehiculos = Grupo(escena, "Vehiculos");

        // 1. Dejar libres las zonas donde vamos a construir (árboles, molinos, farolas sueltas...)
        Despejar(250f, 310f, 110f, 230f);   // manzana de la comisaría y calle nueva
        Despejar(310f, 313f, 110f, 130f);   // farola que queda en mitad del cruce nuevo
        Despejar(250f, 330f, 230f, 250f);   // calle nueva al norte de la comisaría
        Despejar(310f, 330f, 150f, 250f);   // calle nueva al este de la comisaría
        Despejar(-10f, 250f, 250f, 330f);   // barrio norte

        // 2. Carreteras
        CarreterasNuevas();
        Farolas();

        // 3. Barrio norte, casa del protagonista y comisaría
        BarrioNorte();
        CasaProtagonista();
        Comisaria();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorUtility.DisplayDialog("Ampliar ciudad",
            "Piezas nuevas: " + piezasNuevas + "\nPiezas quitadas para hacer sitio: " + piezasQuitadas +
            "\n\nPrefabs guardados en " + CarpetaPrefabs + "\nGuarda la escena con Ctrl + S.", "OK");
    }

    // ---------------------------------------------------------------- Carreteras
    static void CarreterasNuevas()
    {
        // Barrio norte: se prolongan las tres calles verticales y se cierra arriba con una calle (fila 16)
        for (int j = 13; j <= 15; j++)
        {
            Calle("Road Lane_01", 0, j, NorteSur);
            Calle("Road Lane_01", 6, j, NorteSur);
        }
        for (int j = 13; j <= 15; j++) Calle("Road Lane_01", 12, j, NorteSur);   // las dos que había estaban descolocadas 0,4 m
        Calle("Road Corner_01", 0, 16, 2);
        Calle("Road T_Intersection_01", 6, 16, 2);
        Calle("Road Corner_01", 12, 16, 3);
        for (int i = 1; i <= 11; i++)
            if (i != 6) Calle("Road Lane_01", i, 16, EsteOeste);

        // Este: calle nueva centro -> zona industrial (fila 6) y manzana de la comisaría
        Calle("Road Intersection_01", 12, 6, 0);             // antes era una T
        for (int i = 13; i <= 15; i++) Calle("Road Lane_01", i, 6, EsteOeste);
        Calle("Road T_Intersection_01", 16, 6, 3);           // llega a la calle oeste de la zona industrial
        Calle("Road T_Intersection_01", 16, 7, 1);           // antes era la esquina de la zona industrial
        for (int j = 8; j <= 11; j++) Calle("Road Lane_01", 16, j, NorteSur);
        Calle("Road Corner_01", 16, 12, 3);
        for (int i = 13; i <= 15; i++) Calle("Road Lane_01", i, 12, EsteOeste);
        Calle("Road Intersection_01", 12, 12, 0);            // antes era una T

        // La calle de arriba de la zona residencial estaba 0,2 m desplazada: se alinea con los cruces
        foreach (Transform t in carreteras)
        {
            Vector3 p = t.position;
            if (Mathf.Abs(p.z - 239.8f) < 0.05f && p.x > 0f && p.x < 240f) { p.z = 240f; t.position = p; }
        }
    }

    static void Farolas()
    {
        // Calle de arriba del barrio norte (acera sur)
        float[] xs = { 20f, 45f, 70f, 95f, 140f, 165f, 190f, 215f };
        foreach (float x in xs) Farola(x, 312.5f, 270f);
        // Calles verticales del barrio norte
        Farola(7.5f, 270f, 180f); Farola(7.5f, 300f, 180f);
        Farola(112.5f, 270f, 0f); Farola(127.5f, 290f, 180f);
        Farola(232.5f, 270f, 0f); Farola(232.5f, 300f, 0f);
        // Calles de la comisaría
        Farola(270f, 127.5f, 90f); Farola(300f, 127.5f, 90f);
        Farola(260f, 112.5f, 270f); Farola(290f, 112.5f, 270f);
        Farola(312.5f, 170f, 0f); Farola(312.5f, 210f, 0f); Farola(327.5f, 190f, 180f);
        Farola(270f, 232.5f, 270f); Farola(300f, 232.5f, 270f); Farola(285f, 247.5f, 90f);
    }

    static void Farola(float x, float z, float giro)
    {
        Poner(Props + "Props_Street Light.prefab", decoracion, new Vector3(x, 0.2f, z), giro);
    }

    // Pone una pieza de carretera en la casilla (i, j), quitando la que hubiera
    static void Calle(string pieza, int i, int j, int giro)
    {
        Vector3 p = new Vector3(i * 20f, 0f, j * 20f);
        for (int k = carreteras.childCount - 1; k >= 0; k--)
        {
            Transform t = carreteras.GetChild(k);
            if (Mathf.Abs(t.position.x - p.x) < 1f && Mathf.Abs(t.position.z - p.z) < 1f)
            {
                Object.DestroyImmediate(t.gameObject);
                piezasQuitadas++;
            }
        }
        Poner(Calles + pieza + ".prefab", carreteras, p, giro * 90f);
    }

    // ---------------------------------------------------------------- Barrio norte
    // Dos manzanas (como las de la zona residencial actual): oeste X 10-110 y este X 130-230, Z 250-310.
    // Parcelas de 25 m. Fila sur mira a la calle de abajo; fila norte, a la calle nueva de arriba.
    static void BarrioNorte()
    {
        string[] casasSur = { "Building_House_01_color02", "Building_House_02_color01", "Building_House_03_color03", "Building_House_01_color03",
                              "Building_House_03_color02", "Building_House_02_color02" };
        string[] casasNorte = { "Building_House_02_color03", "Building_House_03_color01", "Building_House_01_color01", "Building_House_02_color02",
                                "Building_House_01_color02", "Building_House_03_color03" };
        string[] cochesSur = { "Vehicle_Car_color01", null, "Vehicle_Pick up Truck_color03", null, "Vehicle_SUV_color01", null };
        string[] cochesNorte = { null, "Vehicle_SUV_color02", null, "Vehicle_Car_color03", null, "Vehicle_Car_color02" };
        float[] parcelas = { 22.5f, 47.5f, 72.5f, 97.5f, 142.5f, 167.5f };   // centro de cada parcela (X)

        for (int n = 0; n < parcelas.Length; n++)
        {
            float pc = parcelas[n];
            // Fila sur: casa girada 180 (mira al sur), entrada de coches a la derecha
            Poner(Casas + casasSur[n] + ".prefab", edificios, new Vector3(pc - 2.5f, 0f, 264f), 180f);
            Suelo(decoracion, new Vector3(pc + 9.5f, 0f, 256f), 0f, new Vector3(1.2f, 1f, 1.2f));
            if (cochesSur[n] != null) Poner(Coches + cochesSur[n] + ".prefab", vehiculos, new Vector3(pc + 9.5f, 0.2f, 255.5f), 180f);
            Poner(Plantas + (n % 2 == 0 ? "Natures_Cube Tree" : "Natures_Fir Tree") + ".prefab", decoracion, new Vector3(pc + 6f, 0f, 275f), 0f);

            // Fila norte: casa sin girar (mira al norte)
            Poner(Casas + casasNorte[n] + ".prefab", edificios, new Vector3(pc - 1.5f, 0f, 296f), 0f);
            Suelo(decoracion, new Vector3(pc + 9.5f, 0f, 304f), 0f, new Vector3(1.2f, 1f, 1.2f));
            if (cochesNorte[n] != null) Poner(Coches + cochesNorte[n] + ".prefab", vehiculos, new Vector3(pc + 9.5f, 0.2f, 304.5f), 0f);
            Poner(Plantas + (n % 2 == 0 ? "Natures_Fir Tree" : "Natures_Cube Tree") + ".prefab", decoracion, new Vector3(pc - 8f, 0f, 285f), 0f);
        }

        // Setos entre parcelas (a lo largo de Z) y al fondo (a lo largo de X)
        foreach (float x in new[] { 35f, 60f, 85f, 155f }) Seto(new Vector3(x, 0f, 280f), 0f, 58f);
        Seto(new Vector3(60f, 0f, 280f), 90f, 98f);
        Seto(new Vector3(155f, 0f, 280f), 90f, 48f);
    }

    static void Seto(Vector3 centro, float giro, float largo)
    {
        // Natures_Grass Fence mide 7 m de largo
        Poner(Plantas + "Natures_Grass Fence.prefab", decoracion, centro, giro, new Vector3(1f, 1f, largo / 7f));
    }

    // Camino o entrada de coches (Natures_House Floor mide 3 x 10 m)
    static GameObject Suelo(Transform padre, Vector3 centro, float giro, Vector3 escala)
    {
        return Poner(Plantas + "Natures_House Floor.prefab", padre, centro, giro, escala, false);
    }

    // ---------------------------------------------------------------- Casa del protagonista
    // Parcela de 50 x 60 m en la esquina del barrio norte (X 180-230, Z 250-310): el doble que las demás juntas.
    static void CasaProtagonista()
    {
        GameObject raiz = new GameObject("Building_CasaProtagonista");
        raiz.transform.SetParent(edificios, false);
        raiz.transform.position = new Vector3(205f, 0f, 280f);
        Transform r = raiz.transform;

        // Casa: la más grande del pack, en un color que no tiene ninguna otra (amarillo)
        GameObject casa = Poner(Casas + "Building_House_04_color01.prefab", r, new Vector3(203f, 0f, 283f), 180f);
        Pintar(casa, MaterialConTextura("Assets/Modelos/CasaProtagonista/Casa_Protagonista.mat",
            Pack + "Materials/Building_House_04_color01.mat", "Assets/Modelos/CasaProtagonista/Casa_Protagonista.png"));
        casa.name = "Casa";

        // Entrada de coches (aquí aparca el coche del trabajo) y camino a la puerta
        Suelo(r, new Vector3(223f, 0f, 266f), 0f, new Vector3(2f, 1f, 3.2f)).name = "Entrada_Coche";
        Suelo(r, new Vector3(202f, 0f, 262.5f), 0f, new Vector3(0.8f, 1f, 2.5f)).name = "Camino_Puerta";

        // Valla blanca alrededor, con hueco para el camino y para el coche
        Valla(r, new Vector3(180.6f, 0f, 250.6f), new Vector3(200.6f, 0f, 250.6f));
        Valla(r, new Vector3(203.6f, 0f, 250.6f), new Vector3(219.6f, 0f, 250.6f));
        Valla(r, new Vector3(226.6f, 0f, 250.6f), new Vector3(229.4f, 0f, 250.6f));
        Valla(r, new Vector3(180.6f, 0f, 309.4f), new Vector3(229.4f, 0f, 309.4f));
        Valla(r, new Vector3(180.6f, 0f, 250.6f), new Vector3(180.6f, 0f, 309.4f));
        Valla(r, new Vector3(229.4f, 0f, 250.6f), new Vector3(229.4f, 0f, 309.4f));

        // Jardín
        Poner(Plantas + "Natures_Big Tree.prefab", r, new Vector3(187f, 0f, 259f), 0f);
        Poner(Plantas + "Natures_Big Tree.prefab", r, new Vector3(187f, 0f, 301f), 0f);
        Poner(Plantas + "Natures_Fir Tree.prefab", r, new Vector3(224f, 0f, 302f), 0f);
        Poner(Plantas + "Natures_Cube Tree.prefab", r, new Vector3(213f, 0f, 258f), 0f);
        Poner(Plantas + "Natures_Bush_02.prefab", r, new Vector3(194f, 0f, 273f), 0f);
        Poner(Plantas + "Natures_Bush_02.prefab", r, new Vector3(210f, 0f, 273f), 0f);
        Poner(Plantas + "Natures_Pot Bush_big.prefab", r, new Vector3(199.6f, 0f, 252f), 0f);
        Poner(Plantas + "Natures_Pot Bush_big.prefab", r, new Vector3(204.6f, 0f, 252f), 0f);
        Poner(Props + "Props_Bench_1.prefab", r, new Vector3(200f, 0f, 302f), 0f);

        Guardar(raiz);

        // El coche del trabajo del protagonista, aparcado en su entrada
        GameObject coche = GameObject.Find("Vehicle_CocheAntiguo");
        if (coche != null)
            coche.transform.SetPositionAndRotation(new Vector3(223f, 0.2f, 270f), Quaternion.Euler(0f, 180f, 0f));
        else
            Debug.LogWarning("No encuentro Vehicle_CocheAntiguo en la escena.");
    }

    // ---------------------------------------------------------------- Comisaría
    // Manzana nueva X 250-310, Z 130-230, entre el centro (oeste) y la zona industrial (este).
    static void Comisaria()
    {
        GameObject raiz = new GameObject("Building_Comisaria");
        raiz.transform.SetParent(edificios, false);
        raiz.transform.position = new Vector3(280f, 0f, 180f);
        Transform r = raiz.transform;

        // Edificio: dos bloques del pack pintados de azul y blanco, mirando al centro (oeste)
        Material azul = MaterialConTextura("Assets/Modelos/Comisaria/Comisaria_Azul.mat",
            Pack + "Materials/Building_Residential_color02.mat", "Assets/Modelos/Comisaria/Comisaria_Azul.png");
        GameObject a = Poner(Casas + "Building_Residential_color02.prefab", r, new Vector3(296f, 0f, 171.1f), 270f);
        GameObject b = Poner(Casas + "Building_Residential_color02.prefab", r, new Vector3(296f, 0f, 188.9f), 270f);
        Pintar(a, azul); Pintar(b, azul);
        a.name = "Edificio_1"; b.name = "Edificio_2";
        Poner(Props + "Props_Roof Helipad.prefab", r, new Vector3(296f, 19.24f, 188.9f), 0f, null, false);
        Poner(Props + "Props_Roof Antenna.prefab", r, new Vector3(296f, 19.24f, 171.1f), 0f, null, false);

        // Cartel en la fachada
        GameObject placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        placa.name = "Cartel_Placa";
        placa.transform.SetParent(r, false);
        placa.transform.position = new Vector3(289.2f, 17.2f, 180f);
        placa.transform.localScale = new Vector3(0.4f, 2.4f, 14.5f);
        placa.GetComponent<Renderer>().sharedMaterial =
            MaterialColor("Assets/Modelos/Comisaria/Comisaria_Placa.mat", new Color(0.95f, 0.96f, 0.98f));

        GameObject texto = new GameObject("Cartel_Texto", typeof(RectTransform));
        texto.transform.SetParent(r, false);
        TextMeshPro tmp = texto.AddComponent<TextMeshPro>();
        tmp.text = "COMISARÍA";
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.07f, 0.16f, 0.45f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(14f, 2.4f);
        texto.transform.SetPositionAndRotation(new Vector3(288.95f, 17.2f, 180f), Quaternion.Euler(0f, 90f, 0f));

        // Aparcamiento delante del edificio y entrada desde la calle del centro
        Hormigon(r, new Vector3(273f, 0f, 180f), new Vector3(1.7f, 1f, 3f)).name = "Aparcamiento";
        Hormigon(r, new Vector3(253f, 0f, 180f), new Vector3(0.3f, 1f, 0.8f)).name = "Entrada";

        // Coches patrulla: fila mirando al edificio y fila mirando a la salida
        float[] filaEste = { 153.5f, 157.5f, 161.5f, 198.5f, 202.5f, 206.5f };
        foreach (float z in filaEste) Poner(Coches + "Vehicle_Police Car.prefab", r, new Vector3(284.5f, 0f, z), 90f);
        foreach (float z in new[] { 151.5f, 155.5f, 159.5f, 163.5f, 196.5f, 200.5f, 204.5f, 208.5f })
            Raya(r, new Vector3(284.5f, 0f, z));
        foreach (float z in new[] { 156f, 204f }) Poner(Coches + "Vehicle_Police Car.prefab", r, new Vector3(262f, 0f, z), 270f);
        foreach (float z in new[] { 154f, 158f, 202f, 206f }) Raya(r, new Vector3(262f, 0f, z));

        // Valla alrededor (con hueco en la entrada)
        Valla(r, new Vector3(250.8f, 0f, 130.8f), new Vector3(250.8f, 0f, 172f));
        Valla(r, new Vector3(250.8f, 0f, 188f), new Vector3(250.8f, 0f, 229.2f));
        Valla(r, new Vector3(250.8f, 0f, 229.2f), new Vector3(309.2f, 0f, 229.2f));
        Valla(r, new Vector3(309.2f, 0f, 130.8f), new Vector3(309.2f, 0f, 229.2f));
        Valla(r, new Vector3(250.8f, 0f, 130.8f), new Vector3(309.2f, 0f, 130.8f));

        // Árboles en las zonas de césped
        foreach (float x in new[] { 258f, 272f, 286f, 300f })
        {
            Poner(Plantas + "Natures_Cube Tree.prefab", r, new Vector3(x, 0f, 140f), 0f);
            Poner(Plantas + "Natures_Cube Tree.prefab", r, new Vector3(x, 0f, 220f), 0f);
        }

        Guardar(raiz);
    }

    static GameObject Hormigon(Transform padre, Vector3 centro, Vector3 escala)
    {
        return Poner(Calles + "Road Concrete Tile.prefab", padre, centro, 0f, escala, false);
    }

    // Raya blanca de plaza de aparcamiento (4 m, a lo largo de X)
    static void Raya(Transform padre, Vector3 centro)
    {
        Poner(Calles + "Road Split Line.prefab", padre, centro + Vector3.up * 0.02f, 90f, null, false);
    }

    // Valla recta de A a B hecha con Props_Fence (1,8 m cada una) y un solo collider
    static void Valla(Transform padre, Vector3 a, Vector3 b)
    {
        Vector3 dir = b - a;
        float largo = dir.magnitude;
        int n = Mathf.Max(1, Mathf.RoundToInt(largo / 1.8f));
        float paso = largo / n;
        float giro = Mathf.Abs(dir.x) >= Mathf.Abs(dir.z) ? 0f : 90f;

        GameObject tramo = new GameObject("Valla");
        tramo.transform.SetParent(padre, false);
        tramo.transform.SetPositionAndRotation((a + b) / 2f, Quaternion.Euler(0f, giro, 0f));
        for (int k = 0; k < n; k++)
        {
            Vector3 p = a + dir.normalized * (paso * (k + 0.5f));
            Poner(Props + "Props_Fence.prefab", tramo.transform, p, giro, new Vector3(paso / 1.8f, 1f, 1f), false);
        }
        BoxCollider caja = tramo.AddComponent<BoxCollider>();
        caja.center = new Vector3(0f, 1.1f, 0f);
        caja.size = new Vector3(largo, 2.2f, 0.3f);
    }

    // ---------------------------------------------------------------- Utilidades
    // Coloca un prefab en una posición del mundo y le pone un collider a su medida
    static GameObject Poner(string ruta, Transform padre, Vector3 pos, float giroY, Vector3? escala = null, bool conCollider = true)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (asset == null) { Debug.LogError("No encuentro el prefab " + ruta); return new GameObject("FALTA " + ruta); }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, padre);
        go.transform.localScale = escala ?? Vector3.one;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
        if (conCollider) Caja(go);
        piezasNuevas++;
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

    // Quita los objetos sueltos de Decoracion, Vehiculos y Edificios que estén en la zona
    static void Despejar(float x0, float x1, float z0, float z1)
    {
        foreach (Transform grupo in new[] { decoracion, vehiculos, edificios })
        {
            for (int k = grupo.childCount - 1; k >= 0; k--)
            {
                Transform t = grupo.GetChild(k);
                Vector3 p = t.position;
                if (p.x >= x0 && p.x <= x1 && p.z >= z0 && p.z <= z1)
                {
                    Object.DestroyImmediate(t.gameObject);
                    piezasQuitadas++;
                }
            }
        }
    }

    static void Pintar(GameObject go, Material mat)
    {
        foreach (Renderer rend in go.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = rend.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            rend.sharedMaterials = mats;
        }
    }

    static Material MaterialConTextura(string rutaMat, string rutaOriginal, string rutaTextura)
    {
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
        if (existente != null) return existente;
        Material original = AssetDatabase.LoadAssetAtPath<Material>(rutaOriginal);
        Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTextura);
        Material nuevo = new Material(original);
        nuevo.SetTexture("_BaseMap", textura);
        nuevo.SetTexture("_MainTex", textura);
        AssetDatabase.CreateAsset(nuevo, rutaMat);
        return nuevo;
    }

    static Material MaterialColor(string rutaMat, Color color)
    {
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
        if (existente != null) return existente;
        Material original = AssetDatabase.LoadAssetAtPath<Material>(Pack + "Materials/Building_Residential_color02.mat");
        Material nuevo = new Material(original);
        nuevo.SetTexture("_BaseMap", null);
        nuevo.SetTexture("_MainTex", null);
        nuevo.SetColor("_BaseColor", color);
        nuevo.SetColor("_Color", color);
        AssetDatabase.CreateAsset(nuevo, rutaMat);
        return nuevo;
    }

    static void Guardar(GameObject raiz)
    {
        PrefabUtility.SaveAsPrefabAssetAndConnect(raiz, CarpetaPrefabs + raiz.name + ".prefab", InteractionMode.AutomatedAction);
    }

    static Transform Grupo(Scene escena, string nombre)
    {
        foreach (GameObject obj in escena.GetRootGameObjects())
            if (obj.name == nombre) return obj.transform;
        return new GameObject(nombre).transform;
    }
}
