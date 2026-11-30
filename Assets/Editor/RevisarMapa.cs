using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script de EDITOR: "Herramientas > Revisar mapa completo".
// Deja el mapa listo para jugar:
//   1. Física: quita los Rigidbody de las piezas del mapa (con gravedad se empujaban y se movían
//      al chocar) y borra las piezas duplicadas (dos copias exactas en el mismo sitio).
//   2. Colisiones con la forma real (MeshCollider) en edificios, carreteras y decoración, en vez de
//      una caja que lo envuelve todo: así se puede pasar por debajo de farolas, semáforos,
//      paradas de bus, gasolinera o porches. Los coches aparcados y el césped siguen con caja.
//   3. Montañas low-poly alrededor del mapa, césped exterior hasta ellas y muros invisibles al final.
//   4. Vegetación (árboles, arbustos, rocas) en las zonas vacías, sin tocar calles ni edificios.
//   5. Comprueba que no hay agujeros en el suelo por donde caerse.
// Cada parte se salta si ya está hecha, así que se puede volver a ejecutar.
public static class RevisarMapa
{
    const string Pack = "Assets/SimplePoly City - Low Poly Assets/";
    const string Plantas = Pack + "Prefab/Natures/";
    const string CarpetaMontanas = "Assets/Modelos/Montanas";

    // Zona ocupada por la ciudad (con margen): ahí solo se planta en huecos grandes
    static readonly Rect Ciudad = Rect.MinMaxRect(-200f, -140f, 452f, 422f);
    // Línea donde empiezan las montañas en cada lado (oeste, sur, este, norte)
    const float MonOeste = -215f, MonSur = -270f, MonEste = 462f, MonNorte = 470f;

    static readonly List<string> informe = new List<string>();

    [MenuItem("Herramientas/Revisar mapa completo", false, -150)]
    public static void Revisar()
    {
        Selection.activeObject = null;
        Scene escena = SceneManager.GetActiveScene();
        informe.Clear();

        ArreglarFisica(escena);
        ArreglarColisiones(escena);
        Physics.SyncTransforms();
        CrearMontanas(escena);
        Physics.SyncTransforms();
        PlantarVegetacion(escena);
        Physics.SyncTransforms();
        ComprobarSuelo();

        EditorSceneManager.MarkSceneDirty(escena);
        string texto = string.Join("\n", informe);
        Debug.Log("Revisar mapa:\n" + texto);
        EditorUtility.DisplayDialog("Revisar mapa completo", texto + "\n\nGuarda la escena con Ctrl + S.", "OK");
    }

    // ------------------------------------------------------------------ 1. Física
    static void ArreglarFisica(Scene escena)
    {
        int rigidbodies = 0, duplicados = 0;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            if (raiz.name == "Player") continue;
            foreach (Rigidbody rb in raiz.GetComponentsInChildren<Rigidbody>(true))
            {
                Object.DestroyImmediate(rb);
                rigidbodies++;
            }
        }

        foreach (string g in new[] { "Carreteras", "Edificios", "Decoracion", "Vehiculos", "Suelo" })
        {
            Transform grupo = Grupo(escena, g);
            HashSet<string> vistos = new HashSet<string>();
            for (int k = 0; k < grupo.childCount; k++)
            {
                Transform t = grupo.GetChild(k);
                string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                if (string.IsNullOrEmpty(prefab)) continue;
                Vector3 p = t.position, s = t.lossyScale;
                string clave = prefab + "|" + Mathf.Round(p.x * 10) + "|" + Mathf.Round(p.y * 10) + "|" + Mathf.Round(p.z * 10) + "|" +
                               Mathf.Round(t.eulerAngles.y) + "|" + Mathf.Round(s.x * 100) + "|" + Mathf.Round(s.z * 100);
                if (!vistos.Add(clave))
                {
                    Object.DestroyImmediate(t.gameObject);
                    duplicados++;
                    k--;
                }
            }
        }
        informe.Add("Rigidbody quitados: " + rigidbodies);
        informe.Add("Piezas duplicadas borradas: " + duplicados);
    }

    // ------------------------------------------------------------------ 2. Colisiones
    static void ArreglarColisiones(Scene escena)
    {
        int cambiadas = 0;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            string n = raiz.name;
            if (n == "Suelo" || n == "Vehiculos" || n == "Player" || n == "Montanas" || n.Contains("Camera") || n.Contains("Light")) continue;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = t.gameObject;
                if (go.GetComponent<TMP_Text>() != null) continue;
                MeshFilter mf = go.GetComponent<MeshFilter>();
                bool esPieza = mf != null || PrefabUtility.IsOutermostPrefabInstanceRoot(go);
                if (!esPieza) continue;   // p. ej. los tramos de valla: su caja se queda

                // Quitar las cajas que lo envolvían todo
                foreach (Collider c in go.GetComponents<Collider>())
                    if (!(c is MeshCollider)) { Object.DestroyImmediate(c); cambiadas++; }

                // Collider con la forma real
                if (mf == null || mf.sharedMesh == null || go.GetComponent<MeshCollider>() != null) continue;
                if (go.name.StartsWith("Road Split Line") || go.name.StartsWith("Props_Roof")) continue;
                go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        }
        informe.Add("Cajas de colisión sustituidas por la forma real: " + cambiadas);
    }

    // ------------------------------------------------------------------ 3. Montañas
    static void CrearMontanas(Scene escena)
    {
        if (Grupo(escena, "Montanas", false) != null) { informe.Add("Montañas: ya estaban."); return; }
        if (!AssetDatabase.IsValidFolder(CarpetaMontanas)) AssetDatabase.CreateFolder("Assets/Modelos", "Montanas");

        Material mat = MaterialMontana();
        Mesh[] modelos = new Mesh[8];
        for (int i = 0; i < modelos.Length; i++)
        {
            string ruta = CarpetaMontanas + "/Montana_" + i + ".asset";
            modelos[i] = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (modelos[i] == null) { modelos[i] = MallaMontana(100 + i); AssetDatabase.CreateAsset(modelos[i], ruta); }
        }

        Transform raiz = new GameObject("Montanas").transform;
        System.Random rnd = new System.Random(7);
        int n = 0;
        // Dos filas por lado: una delante (más bajas) y otra detrás (más altas)
        for (int fila = 0; fila < 2; fila++)
        {
            float extra = fila == 0 ? 0f : 85f;
            float rMin = fila == 0 ? 55f : 95f, rMax = fila == 0 ? 85f : 140f;
            float hMin = fila == 0 ? 0.7f : 1.1f, hMax = fila == 0 ? 1.25f : 1.7f;
            // lado: 0 oeste, 1 este, 2 sur, 3 norte
            for (int lado = 0; lado < 4; lado++)
            {
                bool vertical = lado < 2;
                float desde = vertical ? MonSur - 150f : MonOeste - 150f;
                float hasta = vertical ? MonNorte + 150f : MonEste + 150f;
                float pos = desde;
                while (pos < hasta)
                {
                    float r = Rango(rnd, rMin, rMax);
                    float h = r * Rango(rnd, hMin, hMax);
                    float fuera = r * 1.05f + extra + Rango(rnd, -8f, 12f);
                    Vector3 c;
                    if (lado == 0) c = new Vector3(MonOeste - fuera, 0f, pos);
                    else if (lado == 1) c = new Vector3(MonEste + fuera, 0f, pos);
                    else if (lado == 2) c = new Vector3(pos, 0f, MonSur - fuera);
                    else c = new Vector3(pos, 0f, MonNorte + fuera);

                    GameObject m = new GameObject("Montana_" + n++);
                    m.transform.SetParent(raiz, false);
                    m.transform.SetPositionAndRotation(c + Vector3.down * 1.5f, Quaternion.Euler(0f, Rango(rnd, 0f, 360f), 0f));
                    m.transform.localScale = new Vector3(r, h, r * Rango(rnd, 0.85f, 1.15f));
                    Mesh malla = modelos[rnd.Next(modelos.Length)];
                    m.AddComponent<MeshFilter>().sharedMesh = malla;
                    m.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    m.AddComponent<MeshCollider>().sharedMesh = malla;
                    m.isStatic = true;
                    pos += r * Rango(rnd, 1.0f, 1.35f);
                }
            }
        }

        // Césped exterior (debajo del actual, hasta detrás de las montañas)
        GameObject cesped = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(Plantas + "Natures_Grass Tile.prefab"), raiz);
        cesped.name = "Suelo_Exterior";
        cesped.transform.SetPositionAndRotation(new Vector3(120f, -0.25f, 100f), Quaternion.identity);
        cesped.transform.localScale = new Vector3(90f, 1f, 90f);   // 1800 x 1800 m
        BoxCollider bc = cesped.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, -0.05f, 0f); bc.size = new Vector3(20f, 0.1f, 20f);

        // Muros invisibles detrás de las montañas, para no salir del mapa
        Muro(raiz, new Vector3(-560f, 50f, 100f), new Vector3(10f, 200f, 1500f));
        Muro(raiz, new Vector3(800f, 50f, 100f), new Vector3(10f, 200f, 1500f));
        Muro(raiz, new Vector3(120f, 50f, -600f), new Vector3(1500f, 200f, 10f));
        Muro(raiz, new Vector3(120f, 50f, 800f), new Vector3(1500f, 200f, 10f));

        informe.Add("Montañas colocadas: " + n);
    }

    static void Muro(Transform padre, Vector3 centro, Vector3 tam)
    {
        GameObject m = new GameObject("Limite_Invisible");
        m.transform.SetParent(padre, false);
        m.transform.position = centro;
        m.AddComponent<BoxCollider>().size = tam;
    }

    // Montaña low-poly de radio 1 y altura 1: anillos irregulares que suben hasta un pico
    static Mesh MallaMontana(int semilla)
    {
        System.Random rnd = new System.Random(semilla);
        int lados = 10 + rnd.Next(4), anillos = 5;
        Vector3[,] p = new Vector3[anillos, lados];
        for (int k = 0; k < anillos; k++)
        {
            float f = 1f - (float)k / anillos;
            float altura = k == 0 ? 0f : Mathf.Pow((float)k / anillos, 1.25f) * Rango(rnd, 0.8f, 1.15f);
            for (int s = 0; s < lados; s++)
            {
                float ang = (s + Rango(rnd, -0.25f, 0.25f)) / lados * Mathf.PI * 2f;
                float rad = f * Rango(rnd, 0.8f, 1.12f);
                p[k, s] = new Vector3(Mathf.Cos(ang) * rad, altura, Mathf.Sin(ang) * rad);
            }
        }
        Vector3 pico = new Vector3(Rango(rnd, -0.1f, 0.1f), 1f, Rango(rnd, -0.1f, 0.1f));

        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        System.Action<Vector3, Vector3, Vector3> T = (a, b, c) =>
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            float alto = (a.y + b.y + c.y) / 3f;             // un color por cara (estilo low-poly)
            Vector2 col = new Vector2(0.5f, Mathf.Clamp01(alto));
            uv.Add(col); uv.Add(col); uv.Add(col);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
        };
        for (int k = 0; k < anillos - 1; k++)
            for (int s = 0; s < lados; s++)
            {
                int s2 = (s + 1) % lados;
                T(p[k, s], p[k + 1, s], p[k, s2]);
                T(p[k + 1, s], p[k + 1, s2], p[k, s2]);
            }
        for (int s = 0; s < lados; s++) T(p[anillos - 1, s], pico, p[anillos - 1, (s + 1) % lados]);

        Mesh m = new Mesh { name = "Montana_" + semilla };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // Degradado de abajo arriba: verde, verde oscuro, roca, gris y nieve
    static Material MaterialMontana()
    {
        string rutaMat = CarpetaMontanas + "/Montana.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
        if (m != null) return m;
        string rutaTex = CarpetaMontanas + "/Montana_Colores.png";
        Texture2D t = new Texture2D(4, 64);
        for (int y = 0; y < 64; y++)
        {
            float a = y / 63f;
            Color c = a < 0.22f ? new Color(0.42f, 0.62f, 0.25f)
                    : a < 0.45f ? new Color(0.30f, 0.48f, 0.22f)
                    : a < 0.68f ? new Color(0.47f, 0.43f, 0.38f)
                    : a < 0.82f ? new Color(0.58f, 0.57f, 0.56f)
                    : new Color(0.95f, 0.96f, 0.98f);
            for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
        }
        File.WriteAllBytes(rutaTex, t.EncodeToPNG());
        AssetDatabase.ImportAsset(rutaTex);
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(rutaTex);
        imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Point; imp.mipmapEnabled = false;
        imp.SaveAndReimport();

        Material original = AssetDatabase.LoadAssetAtPath<Material>(Pack + "Materials/Building_Residential_color02.mat");
        m = new Material(original);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex);
        m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex);
        m.SetColor("_BaseColor", Color.white); m.SetColor("_Color", Color.white);
        AssetDatabase.CreateAsset(m, rutaMat);
        return m;
    }

    // ------------------------------------------------------------------ 4. Vegetación
    static void PlantarVegetacion(Scene escena)
    {
        Transform deco = Grupo(escena, "Decoracion");
        if (deco.Find("Vegetacion_Natural") != null) { informe.Add("Vegetación: ya estaba."); return; }
        Transform raiz = new GameObject("Vegetacion_Natural").transform;
        raiz.SetParent(deco, false);

        string[] bosque = { "Natures_Fir Tree", "Natures_Fir Tree", "Natures_Big Tree", "Natures_Fir Tree", "Natures_Big Tree", "Natures_Cube Tree", "Natures_Bush_01" };
        string[] prado = { "Natures_Big Tree", "Natures_Cube Tree", "Natures_Bush_01", "Natures_Bush_02", "Natures_Bush_03", "Natures_Rock_Big", "Natures_Rock_small", "Natures_Fir Tree" };
        Dictionary<string, GameObject> assets = new Dictionary<string, GameObject>();
        foreach (string s in bosque) assets[s] = AssetDatabase.LoadAssetAtPath<GameObject>(Plantas + s + ".prefab");
        foreach (string s in prado) assets[s] = AssetDatabase.LoadAssetAtPath<GameObject>(Plantas + s + ".prefab");

        System.Random rnd = new System.Random(2026);
        List<Vector3> puestos = new List<Vector3>();
        int plantados = 0;
        for (int intento = 0; intento < 20000 && plantados < 1400; intento++)
        {
            float x = Rango(rnd, MonOeste - 120f, MonEste + 120f);
            float z = Rango(rnd, MonSur - 120f, MonNorte + 120f);
            bool enCiudad = Ciudad.Contains(new Vector2(x, z));
            float ruido = Mathf.PerlinNoise(x * 0.012f + 3.1f, z * 0.012f + 7.7f);
            bool esBosque = !enCiudad && ruido > 0.52f;
            float prob = enCiudad ? 0.25f : esBosque ? 0.9f : 0.3f;
            if (rnd.NextDouble() > prob) continue;

            // Tiene que caer sobre césped (no calle, no edificio, no montaña)
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(x, 400f, z), Vector3.down, out hit, 600f)) continue;
            if (hit.point.y > 0.3f || !EsCesped(hit.collider)) continue;

            // Separación con todo lo que ya hay
            float hueco = enCiudad ? 9f : 3.5f;
            bool libre = true;
            foreach (Collider c in Physics.OverlapSphere(hit.point + Vector3.up * 2.5f, hueco))
                if (!EsCesped(c)) { libre = false; break; }
            if (!libre) continue;
            float separacion = esBosque ? 5f : 8f;
            foreach (Vector3 q in puestos)
                if ((q - hit.point).sqrMagnitude < separacion * separacion) { libre = false; break; }
            if (!libre) continue;

            string[] lista = esBosque ? bosque : prado;
            string nombre = lista[rnd.Next(lista.Length)];
            GameObject planta = (GameObject)PrefabUtility.InstantiatePrefab(assets[nombre], raiz);
            float escala = Rango(rnd, 0.8f, 1.45f);
            planta.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, Rango(rnd, 0f, 360f), 0f));
            planta.transform.localScale = Vector3.one * escala;
            if (!nombre.StartsWith("Natures_Bush_03"))
                foreach (MeshFilter mf in planta.GetComponentsInChildren<MeshFilter>())
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            puestos.Add(hit.point);
            plantados++;
        }
        informe.Add("Árboles, arbustos y rocas plantados: " + plantados);
    }

    static bool EsCesped(Collider c)
    {
        Transform t = c.transform;
        while (t != null)
        {
            if (t.name == "Suelo" || t.name == "Suelo_Exterior") return true;
            t = t.parent;
        }
        return false;
    }

    // ------------------------------------------------------------------ 5. Suelo sin agujeros
    static void ComprobarSuelo()
    {
        int puntos = 0, agujeros = 0;
        List<string> ejemplos = new List<string>();
        for (float x = Ciudad.xMin; x <= Ciudad.xMax; x += 3f)
            for (float z = Ciudad.yMin; z <= Ciudad.yMax; z += 3f)
            {
                puntos++;
                RaycastHit hit;
                bool ok = Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out hit, 70f) && hit.point.y > -0.5f;
                if (!ok)
                {
                    agujeros++;
                    if (ejemplos.Count < 10) ejemplos.Add("(" + x + ", " + z + ")");
                }
            }
        informe.Add("Suelo comprobado en " + puntos + " puntos: " + (agujeros == 0 ? "sin agujeros." : agujeros + " agujeros, p. ej. " + string.Join(" ", ejemplos)));
    }

    // ------------------------------------------------------------------ Utilidades
    static float Rango(System.Random rnd, float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

    static Transform Grupo(Scene escena, string nombre, bool crear = true)
    {
        foreach (GameObject obj in escena.GetRootGameObjects())
            if (obj.name == nombre) return obj.transform;
        return crear ? new GameObject(nombre).transform : null;
    }
}
