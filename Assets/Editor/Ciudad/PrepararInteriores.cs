using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Edificios/Preparar interiores
//  1. Convierte los materiales del pack House Interior (nappin) a URP.
//  2. Dibuja las texturas que el pack no trae (suelos, azulejos, alfombras, fotos, dibujos...) y crea sus materiales
//     en Assets/Interiores. Son texturas sencillas de estilo low poly hechas píxel a píxel.
//  3. Le pasa a GestorEdificios el catálogo de muebles y materiales para que los interiores los usen.
public static class PrepararInteriores
{
    public const string CarpetaPack = "Assets/nappin/HouseInteriorPack";
    const string Carpeta = "Assets/Interiores";
    const string CarpetaTexturas = Carpeta + "/Texturas";
    const string CarpetaMateriales = Carpeta + "/Materiales";

    [MenuItem("Tools/Edificios/Preparar interiores (texturas y catálogo)")]
    public static void Preparar()
    {
        PrepararPuertas.ConvertirCarpeta(CarpetaPack + "/Materials");
        CrearTexturas();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        CargarCatalogo();
        AsignarAlGestor();
        Debug.Log("Interiores preparados: " + Decorado.muebles.Length + " muebles y " + Decorado.materiales.Length + " materiales.");
    }

    // Deja el catálogo en Decorado (para construir desde el editor)
    public static void CargarCatalogo()
    {
        List<GameObject> muebles = new List<GameObject>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { CarpetaPack + "/Prefabs" }))
            muebles.Add(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
        List<Material> materiales = new List<Material>();
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { CarpetaMateriales, CarpetaPack + "/Materials" }))
            materiales.Add(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));
        Decorado.muebles = muebles.ToArray();
        Decorado.materiales = materiales.ToArray();
    }

    static void AsignarAlGestor()
    {
        GestorEdificios gestor = Object.FindAnyObjectByType<GestorEdificios>();
        if (gestor == null)
        {
            Debug.LogWarning("No hay GestorEdificios en la escena: ejecuta antes Tools/Edificios/Preparar edificios visitables.");
            return;
        }
        SerializedObject so = new SerializedObject(gestor);
        SerializedProperty muebles = so.FindProperty("mueblesInterior");
        muebles.arraySize = Decorado.muebles.Length;
        for (int i = 0; i < Decorado.muebles.Length; i++) muebles.GetArrayElementAtIndex(i).objectReferenceValue = Decorado.muebles[i];
        SerializedProperty materiales = so.FindProperty("materialesInterior");
        materiales.arraySize = Decorado.materiales.Length;
        for (int i = 0; i < Decorado.materiales.Length; i++) materiales.GetArrayElementAtIndex(i).objectReferenceValue = Decorado.materiales[i];
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(gestor.gameObject.scene);
    }

    // ───────────────────────────── Texturas ─────────────────────────────

    static void CrearTexturas()
    {
        Directory.CreateDirectory(CarpetaTexturas);
        Directory.CreateDirectory(CarpetaMateriales);
        System.Random azar = new System.Random(7);

        Guardar("Suelo_ParquetClaro", Parquet(new Color(.78f, .62f, .42f), azar), .35f);
        Guardar("Suelo_ParquetMiel", Parquet(new Color(.68f, .46f, .26f), azar), .35f);
        Guardar("Suelo_ParquetOscuro", Parquet(new Color(.38f, .24f, .14f), azar), .4f);
        Guardar("Suelo_BaldosaCocina", Baldosas(4, new Color(.93f, .9f, .82f), new Color(.72f, .42f, .3f), new Color(.6f, .58f, .54f), true), .45f);
        Guardar("Suelo_BaldosaGris", Baldosas(2, new Color(.78f, .78f, .76f), new Color(.74f, .74f, .72f), new Color(.55f, .55f, .53f), false), .5f);
        Guardar("Suelo_CeramicaBano", Baldosas(8, new Color(.95f, .96f, .97f), new Color(.62f, .76f, .86f), new Color(.7f, .72f, .74f), true), .55f);
        Guardar("Pared_Azulejo", Baldosas(6, new Color(.95f, .95f, .93f), new Color(.92f, .93f, .92f), new Color(.75f, .75f, .73f), false), .6f);
        Guardar("Suelo_Linoleo", Linoleo(azar), .2f);
        Guardar("Suelo_Marmol", Marmol(azar), .75f);
        Guardar("Alfombra_Persa", AlfombraPersa(), .05f);
        Guardar("Alfombra_Rayas", AlfombraRayas(), .05f);
        Guardar("Alfombra_Gastada", AlfombraGastada(azar), .05f);
        Guardar("Foto_Familia", FotoFamilia(false), .2f);
        Guardar("Foto_Pareja", FotoFamilia(true), .2f);
        Guardar("Dibujo_Infantil", DibujoInfantil(), .05f);
        Guardar("Calendario", Calendario(), .05f);
        Guardar("Cuadro_Paisaje", Paisaje(), .15f);
        Guardar("Cuadro_Abstracto", Abstracto(azar), .15f);
    }

    static void Guardar(string nombre, Texture2D textura, float brillo)
    {
        string rutaTextura = CarpetaTexturas + "/" + nombre + ".png";
        File.WriteAllBytes(rutaTextura, textura.EncodeToPNG());
        Object.DestroyImmediate(textura);
        AssetDatabase.ImportAsset(rutaTextura);
        TextureImporter importador = (TextureImporter)AssetImporter.GetAtPath(rutaTextura);
        importador.wrapMode = TextureWrapMode.Repeat;
        importador.anisoLevel = 4;
        importador.SaveAndReimport();

        string rutaMaterial = CarpetaMateriales + "/" + nombre + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, rutaMaterial);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTextura));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", brillo);
        EditorUtility.SetDirty(material);
    }

    // ── Herramientas de dibujo ──

    static Texture2D Nueva(int ancho, int alto, Color fondo)
    {
        Texture2D t = new Texture2D(ancho, alto, TextureFormat.RGBA32, true);
        Color[] pixeles = new Color[ancho * alto];
        for (int i = 0; i < pixeles.Length; i++) pixeles[i] = fondo;
        t.SetPixels(pixeles);
        return t;
    }

    static void Rectangulo(Texture2D t, int x0, int y0, int x1, int y1, Color color)
    {
        for (int y = Mathf.Max(0, y0); y < Mathf.Min(t.height, y1); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(t.width, x1); x++)
                t.SetPixel(x, y, color);
    }

    static void Circulo(Texture2D t, int cx, int cy, int radio, Color color)
    {
        for (int y = cy - radio; y <= cy + radio; y++)
            for (int x = cx - radio; x <= cx + radio; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radio * radio && x >= 0 && y >= 0 && x < t.width && y < t.height)
                    t.SetPixel(x, y, color);
    }

    static void Linea(Texture2D t, int x0, int y0, int x1, int y1, int grosor, Color color)
    {
        int pasos = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        for (int i = 0; i <= pasos; i++)
        {
            float f = pasos == 0 ? 0 : (float)i / pasos;
            Circulo(t, Mathf.RoundToInt(Mathf.Lerp(x0, x1, f)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, f)), grosor, color);
        }
    }

    static Color Variar(Color c, float cuanto, System.Random azar)
    {
        float v = 1f + ((float)azar.NextDouble() - .5f) * cuanto;
        return new Color(c.r * v, c.g * v, c.b * v, 1f);
    }

    // ── Suelos ──

    // Tablas de madera de 1/8 de ancho, con juntas al tresbolillo y vetas
    static Texture2D Parquet(Color madera, System.Random azar)
    {
        Texture2D t = Nueva(512, 512, madera);
        int filas = 8, alto = 512 / filas;
        for (int f = 0; f < filas; f++)
        {
            int desfase = (f * 197) % 512;
            int largoTabla = 256;
            for (int inicio = -largoTabla; inicio < 512; inicio += largoTabla)
            {
                Color tabla = Variar(madera, .22f, azar);
                int x0 = inicio + desfase % largoTabla;
                for (int y = f * alto; y < (f + 1) * alto; y++)
                    for (int x = x0; x < x0 + largoTabla; x++)
                    {
                        int xx = ((x % 512) + 512) % 512;
                        float veta = Mathf.Sin((x * .045f) + Mathf.Sin(y * .23f + f) * 2.2f) * .045f;
                        Color c = tabla * (1f + veta);
                        if (y == f * alto || x == x0) c = tabla * .62f;          // juntas
                        c.a = 1f;
                        t.SetPixel(xx, y, c);
                    }
            }
        }
        t.Apply();
        return t;
    }

    static Texture2D Baldosas(int porLado, Color a, Color b, Color junta, bool ajedrez)
    {
        Texture2D t = Nueva(512, 512, a);
        int lado = 512 / porLado;
        for (int y = 0; y < 512; y++)
            for (int x = 0; x < 512; x++)
            {
                int bx = x / lado, by = y / lado;
                Color c = ajedrez && (bx + by) % 2 == 1 ? b : a;
                if (!ajedrez && (bx * 3 + by * 5) % 4 == 0) c = b;
                // degradado suave dentro de cada baldosa para que no quede plano
                float brillo = 1f + ((x % lado) + (y % lado)) / (float)(lado * 2) * .05f;
                c *= brillo;
                if (x % lado < 3 || y % lado < 3) c = junta;
                c.a = 1f;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static Texture2D Linoleo(System.Random azar)
    {
        Texture2D t = Nueva(256, 256, new Color(.66f, .6f, .48f));
        for (int i = 0; i < 2600; i++)
            t.SetPixel(azar.Next(256), azar.Next(256), Variar(new Color(.62f, .56f, .44f), .35f, azar));
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
                if (x % 128 == 0 || y % 128 == 0) t.SetPixel(x, y, new Color(.5f, .45f, .36f));
        t.Apply();
        return t;
    }

    static Texture2D Marmol(System.Random azar)
    {
        Texture2D t = Nueva(512, 512, new Color(.93f, .92f, .9f));
        float fase = (float)azar.NextDouble() * 10f;
        for (int y = 0; y < 512; y++)
            for (int x = 0; x < 512; x++)
            {
                float vena = Mathf.Abs(Mathf.Sin((x + y) * .02f + Mathf.Sin(y * .013f + fase) * 3f + Mathf.Sin(x * .031f) * 1.5f));
                float oscuro = Mathf.Pow(1f - vena, 12f) * .35f;
                Color c = new Color(.93f, .92f, .9f) * (1f - oscuro);
                if (x % 256 < 2 || y % 256 < 2) c = new Color(.8f, .79f, .77f);
                c.a = 1f;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    // ── Alfombras ──

    static Texture2D AlfombraPersa()
    {
        Color rojo = new Color(.55f, .12f, .12f), crema = new Color(.9f, .82f, .62f), azul = new Color(.15f, .2f, .38f);
        Texture2D t = Nueva(256, 384, rojo);
        Rectangulo(t, 8, 8, 248, 376, azul);
        Rectangulo(t, 20, 20, 236, 364, rojo);
        Rectangulo(t, 26, 26, 230, 358, crema);
        Rectangulo(t, 32, 32, 224, 352, rojo);
        // Medallón central y esquinas
        for (int r = 70; r > 0; r -= 14) Circulo(t, 128, 192, r, r % 28 == 0 ? azul : crema);
        Circulo(t, 128, 192, 10, rojo);
        int[,] esquinas = { { 32, 32 }, { 224, 32 }, { 32, 352 }, { 224, 352 } };
        for (int i = 0; i < 4; i++) Circulo(t, esquinas[i, 0], esquinas[i, 1], 30, azul);
        for (int y = 40; y < 344; y += 24)
        {
            Circulo(t, 44, y, 4, crema);
            Circulo(t, 212, y, 4, crema);
        }
        t.Apply();
        return t;
    }

    static Texture2D AlfombraRayas()
    {
        Color[] colores = { new Color(.85f, .82f, .75f), new Color(.25f, .35f, .5f), new Color(.85f, .82f, .75f), new Color(.75f, .45f, .3f) };
        Texture2D t = Nueva(256, 384, colores[0]);
        for (int y = 0; y < 384; y++)
        {
            Color c = colores[(y / 32) % colores.Length];
            for (int x = 0; x < 256; x++)
            {
                Color p = c * (1f + ((x * 7 + y * 3) % 5) * .01f);
                if (x < 8 || x > 247) p = new Color(.9f, .88f, .82f);
                p.a = 1f;
                t.SetPixel(x, y, p);
            }
        }
        t.Apply();
        return t;
    }

    static Texture2D AlfombraGastada(System.Random azar)
    {
        Texture2D t = Nueva(256, 384, new Color(.45f, .36f, .28f));
        Rectangulo(t, 14, 14, 242, 370, new Color(.5f, .42f, .32f));
        for (int i = 0; i < 3000; i++)
            t.SetPixel(azar.Next(256), azar.Next(384), Variar(new Color(.47f, .38f, .29f), .4f, azar));
        t.Apply();
        return t;
    }

    // ── Recuerdos de familia ──

    // Persona sencilla: cabeza redonda y cuerpo en forma de rectángulo redondeado
    static void Persona(Texture2D t, int x, int suelo, int altura, Color ropa, Color pelo)
    {
        Color piel = new Color(.93f, .76f, .62f);
        int cabeza = altura / 7;
        int hombros = suelo + altura - cabeza * 2;
        Rectangulo(t, x - altura / 6, suelo, x + altura / 6, hombros, ropa);
        Circulo(t, x - altura / 6, hombros - 2, altura / 14, ropa);
        Circulo(t, x + altura / 6, hombros - 2, altura / 14, ropa);
        Circulo(t, x, hombros + cabeza, cabeza, piel);
        Rectangulo(t, x - cabeza, hombros + cabeza, x + cabeza, hombros + cabeza * 2 + 2, pelo);
        Circulo(t, x - cabeza / 3, hombros + cabeza + 1, 2, new Color(.15f, .1f, .08f));
        Circulo(t, x + cabeza / 3, hombros + cabeza + 1, 2, new Color(.15f, .1f, .08f));
    }

    // Foto de la familia en la playa (padre, madre y los dos hijos) o de la pareja el día de su boda
    static Texture2D FotoFamilia(bool pareja)
    {
        Texture2D t = Nueva(256, 192, new Color(.55f, .75f, .92f));
        for (int y = 0; y < 192; y++)
            for (int x = 0; x < 256; x++)
            {
                Color cielo = Color.Lerp(new Color(.98f, .85f, .7f), new Color(.5f, .72f, .92f), y / 192f);
                if (!pareja && y < 70) cielo = y < 40 ? new Color(.92f, .84f, .64f) : new Color(.25f, .55f, .72f);
                if (pareja && y < 60) cielo = new Color(.4f, .62f, .32f);
                t.SetPixel(x, y, cielo);
            }
        if (pareja)
        {
            // Arco de flores
            for (int a = 0; a < 180; a += 6)
                Circulo(t, 128 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * 90), 60 + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * 110), 7,
                    a % 12 == 0 ? new Color(.95f, .6f, .7f) : new Color(.98f, .95f, .9f));
            Persona(t, 108, 30, 120, new Color(.15f, .15f, .2f), new Color(.25f, .16f, .1f));
            Persona(t, 150, 30, 112, new Color(.97f, .97f, .95f), new Color(.45f, .28f, .12f));
        }
        else
        {
            Circulo(t, 215, 165, 16, new Color(1f, .9f, .5f));
            Persona(t, 70, 26, 128, new Color(.2f, .32f, .55f), new Color(.25f, .16f, .1f));     // padre
            Persona(t, 120, 26, 118, new Color(.78f, .25f, .3f), new Color(.45f, .28f, .12f));   // madre
            Persona(t, 166, 26, 80, new Color(.95f, .75f, .2f), new Color(.45f, .28f, .12f));    // hija
            Persona(t, 202, 26, 66, new Color(.3f, .65f, .35f), new Color(.25f, .16f, .1f));     // hijo
        }
        // Borde blanco de foto impresa
        Rectangulo(t, 0, 0, 256, 8, Color.white); Rectangulo(t, 0, 184, 256, 192, Color.white);
        Rectangulo(t, 0, 0, 8, 192, Color.white); Rectangulo(t, 248, 0, 256, 192, Color.white);
        t.Apply();
        return t;
    }

    // Dibujo con ceras: casa, sol, la familia de la mano y hierba
    static Texture2D DibujoInfantil()
    {
        Texture2D t = Nueva(256, 192, new Color(.98f, .97f, .93f));
        Color cera = new Color(.15f, .3f, .8f);
        Linea(t, 0, 30, 256, 34, 3, new Color(.3f, .7f, .2f));
        for (int x = 5; x < 256; x += 9) Linea(t, x, 30, x + 3, 42, 1, new Color(.3f, .7f, .2f));
        Circulo(t, 215, 160, 18, new Color(1f, .82f, .1f));
        for (int a = 0; a < 360; a += 45)
            Linea(t, 215 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * 24), 160 + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * 24),
                215 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * 34), 160 + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * 34), 2, new Color(1f, .7f, .1f));
        // Casa
        Linea(t, 20, 34, 20, 100, 2, new Color(.85f, .2f, .15f)); Linea(t, 90, 34, 90, 100, 2, new Color(.85f, .2f, .15f));
        Linea(t, 20, 100, 90, 100, 2, new Color(.85f, .2f, .15f));
        Linea(t, 14, 100, 55, 140, 3, new Color(.55f, .3f, .15f)); Linea(t, 55, 140, 96, 100, 3, new Color(.55f, .3f, .15f));
        Rectangulo(t, 46, 34, 62, 66, new Color(.55f, .3f, .15f));
        // Cuatro personas de palitos de la mano: papá, mamá, la hija y el hijo
        int[] xs = { 120, 150, 180, 205 };
        int[] alturas = { 70, 64, 48, 40 };
        Color[] colores = { cera, new Color(.85f, .2f, .5f), new Color(.95f, .55f, .1f), new Color(.2f, .6f, .25f) };
        for (int i = 0; i < 4; i++)
        {
            int x = xs[i], h = alturas[i];
            Circulo(t, x, 34 + h, 7, colores[i]);
            Circulo(t, x, 34 + h, 5, new Color(.98f, .97f, .93f));
            Linea(t, x, 34 + h - 7, x, 34 + h / 3, 1, colores[i]);
            Linea(t, x, 34 + h / 3, x - 6, 36, 1, colores[i]); Linea(t, x, 34 + h / 3, x + 6, 36, 1, colores[i]);
            if (i < 3) Linea(t, x, 34 + h * 2 / 3, xs[i + 1], 34 + alturas[i + 1] * 2 / 3, 1, colores[i]);
        }
        Circulo(t, 70, 160, 3, new Color(.85f, .2f, .15f)); Circulo(t, 80, 164, 3, new Color(.85f, .2f, .15f));   // un corazón
        Linea(t, 66, 160, 75, 148, 2, new Color(.85f, .2f, .15f)); Linea(t, 84, 162, 75, 148, 2, new Color(.85f, .2f, .15f));
        t.Apply();
        return t;
    }

    static Texture2D Calendario()
    {
        Texture2D t = Nueva(192, 256, Color.white);
        Rectangulo(t, 0, 200, 192, 256, new Color(.8f, .15f, .15f));
        Rectangulo(t, 0, 120, 192, 196, new Color(.45f, .6f, .75f));      // foto del mes
        Circulo(t, 60, 150, 20, new Color(.95f, .9f, .6f));
        for (int fila = 0; fila < 5; fila++)
            for (int col = 0; col < 7; col++)
            {
                int x = 8 + col * 26, y = 92 - fila * 22;
                Rectangulo(t, x, y, x + 22, y + 18, new Color(.93f, .93f, .93f));
                if (fila == 2 && col == 4) Circulo(t, x + 11, y + 9, 9, new Color(.85f, .2f, .2f));   // un día marcado
            }
        t.Apply();
        return t;
    }

    static Texture2D Paisaje()
    {
        Texture2D t = Nueva(256, 160, Color.white);
        for (int y = 0; y < 160; y++)
            for (int x = 0; x < 256; x++)
                t.SetPixel(x, y, Color.Lerp(new Color(.95f, .8f, .6f), new Color(.45f, .65f, .85f), y / 160f));
        // Montañas triangulares (low poly) y un lago
        int[,] picos = { { 40, 120 }, { 110, 140 }, { 180, 110 }, { 240, 130 } };
        for (int p = 0; p < 4; p++)
            for (int y = 40; y < picos[p, 1]; y++)
            {
                int mitad = (picos[p, 1] - y);
                Rectangulo(t, picos[p, 0] - mitad, y, picos[p, 0] + mitad, y + 1, p % 2 == 0 ? new Color(.35f, .45f, .5f) : new Color(.45f, .55f, .58f));
                if (picos[p, 1] - y < 14) Rectangulo(t, picos[p, 0] - mitad, y, picos[p, 0] + mitad, y + 1, Color.white);
            }
        Rectangulo(t, 0, 0, 256, 40, new Color(.3f, .55f, .3f));
        Rectangulo(t, 60, 8, 200, 30, new Color(.35f, .6f, .8f));
        t.Apply();
        return t;
    }

    static Texture2D Abstracto(System.Random azar)
    {
        Texture2D t = Nueva(192, 256, new Color(.95f, .93f, .88f));
        Color[] colores = { new Color(.85f, .3f, .2f), new Color(.2f, .35f, .6f), new Color(.95f, .75f, .2f), new Color(.15f, .15f, .15f) };
        for (int i = 0; i < 7; i++)
        {
            int x = azar.Next(150), y = azar.Next(210);
            Rectangulo(t, x, y, x + 20 + azar.Next(60), y + 20 + azar.Next(70), colores[i % 4]);
        }
        Circulo(t, 120, 170, 34, colores[2]);
        t.Apply();
        return t;
    }
}
