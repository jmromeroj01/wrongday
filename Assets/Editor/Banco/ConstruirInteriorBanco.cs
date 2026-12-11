using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Construye la capa visual del Banco Central (Bank_Interior) sobre la geometría jugable que generan
// LocalesCiudad (vestíbulo, local 3) y OperacionesCiudad (galería, zona restringida y cámara acorazada).
// Coordenadas locales: origen en el vestíbulo (122,-22,60); +Z avanza hacia la cámara acorazada.
// Puntos jugables que se respetan (no se cubren ni se bloquean):
//   mostrador (0,_,3.15) · salida z=-5.87 · mesa de archivo (-6,_,12) con su carpeta a 1.064
//   puestos de seguridad (-6,_,10) (6,_,14) (-6,_,18) · sensores z=20.35 · rayos z=22.17 · reja z=22.52
//   terminal de símbolos (6,_,26) · puerta de la cámara z=36 (se desliza a x=3.5) · mesa de la cámara (0,_,43)
//   rondas de guardias x=±3.7 z 7..20 · refuerzos en z=6.7 · equipo por x=±0.95 z 5..34
// Convención: "giro" es hacia dónde mira quien usa el objeto (0 = mira hacia +Z).
public static class ConstruirInteriorBanco
{
    const string NombreRaiz = "Bank_Interior";
    static readonly Vector3 Origen = new(122, -22, 60);
    const string JS = "Assets/jewelry_shop/Prefabs/";
    const string SP = "Assets/SimplePoly City - Low Poly Assets/Prefab/";
    const string CarpetaMateriales = "Assets/Banco/Materiales";

    static System.Random azar;
    static Material crema, blanco, madera, maderaClara, marmol, marmolOscuro, gris, grisOscuro, negro, dorado,
        cuero, alfombra, alfombraAzul, acero, pantalla, pantallaVerde, luzCalida, luzFria, papel, billete,
        vidrio, carpetaAzul, carpetaRoja, carpetaVerde, amarillo, rojoLed, verdeLed, lienzoA, lienzoB, lienzoC;
    static Font fuente;
    static Material rotulo;

    [MenuItem("Tools/Banco/Construir interior")]
    public static void Construir()
    {
        var escena = EditorSceneManager.GetActiveScene();
        Transform banco = null;
        foreach (var r in escena.GetRootGameObjects())
        {
            if (r.name == NombreRaiz) Undo.DestroyObjectImmediate(r);
            else if (r.name == "Bank") banco = r.transform;
        }
        if (banco != null)
        {
            var anterior = banco.Find(NombreRaiz);
            if (anterior != null) Undo.DestroyObjectImmediate(anterior.gameObject);
        }

        azar = new System.Random(1924);
        CrearMateriales();

        var raiz = new GameObject(NombreRaiz);
        Undo.RegisterCreatedObjectUndo(raiz, "Construir interior del banco");
        if (banco != null) raiz.transform.SetParent(banco, false);
        raiz.transform.position = Origen;
        raiz.AddComponent<BancoDecorado>();

        var arquitectura = Grupo(raiz.transform, "Architecture");
        var mobiliario = Grupo(raiz.transform, "Furniture");
        var decoracion = Grupo(raiz.transform, "Decoration");
        var iluminacion = Grupo(raiz.transform, "Lighting");
        var colisiones = Grupo(raiz.transform, "Colliders");

        Arquitectura(arquitectura);
        Recepcion(Grupo(mobiliario, "Reception"));
        Espera(Grupo(mobiliario, "WaitingArea"));
        Galeria(Grupo(mobiliario, "Hall"));
        Despachos(Grupo(mobiliario, "Offices"), colisiones);
        Empleados(Grupo(mobiliario, "EmployeeArea"));
        Camara(Grupo(mobiliario, "Vault"));
        Decoracion(decoracion);
        Iluminacion(iluminacion);
        Colisiones(colisiones, mobiliario);

        foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            if (t.GetComponent<Light>() == null && t.GetComponent<TextMesh>() == null && t.GetComponentInParent<PuertaInteractiva>() == null)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);

        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = raiz;
        Debug.Log($"Interior del banco construido: {raiz.GetComponentsInChildren<Renderer>().Length} renderers, " +
                  $"{raiz.GetComponentsInChildren<Light>().Length} luces.");
    }

    [MenuItem("Tools/Banco/Quitar interior (volver al original)")]
    public static void Quitar()
    {
        foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (r.name == NombreRaiz) Undo.DestroyObjectImmediate(r);
            else if (r.name == "Bank" && r.transform.Find(NombreRaiz) != null)
                Undo.DestroyObjectImmediate(r.transform.Find(NombreRaiz).gameObject);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // ───────────────────────────── Arquitectura ─────────────────────────────

    static void Arquitectura(Transform a)
    {
        // Vestíbulo (x ±5.5, z -6..6, techo 3.0)
        var v = Grupo(a, "Lobby");
        Caja(v, "Suelo de mármol", new(0, -.05f, 0), new(11, .1f, 12), marmol);
        foreach (float z in new[] { -5.2f, 5.2f }) Caja(v, "Cenefa", new(0, .004f, z), new(10, .01f, .22f), marmolOscuro);
        foreach (int s in Lados) Caja(v, "Cenefa", new(s * 4.65f, .004f, 0), new(.22f, .01f, 10.6f), marmolOscuro);
        foreach (int s in Lados)
        {
            Caja(v, "Pared", new(s * 5.45f, 1.5f, 0), new(.1f, 3, 12), crema);
            Caja(v, "Zócalo de madera", new(s * 5.37f, .55f, 0), new(.06f, 1.1f, 11.9f), madera);
            Caja(v, "Listón dorado", new(s * 5.335f, 1.12f, 0), new(.03f, .05f, 11.9f), dorado);
            Caja(v, "Cornisa", new(s * 5.36f, 2.94f, 0), new(.1f, .12f, 12), blanco);
            foreach (float z in new[] { -3.3f, 3.0f })
                Caja(v, "Pilastra", new(s * 5.36f, 2.03f, z), new(.08f, 1.7f, .22f), blanco);
        }
        Caja(v, "Pared de entrada", new(0, 1.5f, -5.95f), new(11, 3, .1f), crema);
        foreach (int s in Lados)
        {
            Caja(v, "Zócalo de madera", new(s * 3.15f, .55f, -5.87f), new(4.5f, 1.1f, .06f), madera);
            Caja(v, "Listón dorado", new(s * 3.15f, 1.12f, -5.835f), new(4.5f, .05f, .03f), dorado);
        }
        Caja(v, "Cornisa", new(0, 2.94f, -5.86f), new(11, .12f, .1f), blanco);
        // Puerta de salida (la interacción sigue siendo la del juego, en z=-5.72)
        Caja(v, "Marco de puerta", new(0, 1.12f, -5.86f), new(1.78f, 2.28f, .08f), madera);
        foreach (int s in Lados)
        {
            Caja(v, "Hoja de puerta", new(s * .37f, 1.05f, -5.81f), new(.7f, 2.06f, .05f), maderaClara);
            Caja(v, "Cristal de puerta", new(s * .37f, 1.38f, -5.783f), new(.42f, .95f, .01f), vidrio);
            Caja(v, "Tirador", new(s * .1f, 1.05f, -5.77f), new(.03f, .42f, .03f), dorado);
        }
        Caja(v, "Placa de salida", new(0, 2.16f, -5.83f), new(1.05f, .24f, .03f), grisOscuro);
        Caja(v, "Placa del banco", new(0, 2.63f, -5.86f), new(2.3f, .36f, .04f), grisOscuro);
        Caja(v, "Filete de la placa", new(0, 2.63f, -5.875f), new(2.4f, .44f, .02f), dorado);
        // Techo artesonado
        Caja(v, "Techo", new(0, 3.05f, 0), new(11, .1f, 12), blanco);
        foreach (float z in new[] { -2f, 2f }) Caja(v, "Viga", new(0, 2.94f, z), new(10.8f, .12f, .22f), crema);
        foreach (float x in new[] { -1.85f, 1.85f }) Caja(v, "Viga", new(x, 2.94f, 0), new(.22f, .12f, 11.8f), crema);
        foreach (float x in new[] { -3.65f, 0, 3.65f })
            foreach (float z in new[] { -4f, 0, 4f })
            {
                Cilindro(v, "Foco empotrado", new(x, 2.99f, z), .32f, .02f, luzCalida);
                Cilindro(v, "Aro del foco", new(x, 2.995f, z), .4f, .01f, dorado);
            }

        // Unión vestíbulo-galería (z=6)
        var u = Grupo(a, "LobbyArch");
        foreach (int s in Lados)
        {
            Caja(u, "Retorno lateral", new(s * 6.8f, 1.5f, 6), new(4.65f, 3.05f, .28f), crema);
            Caja(u, "Zócalo", new(s * 6.8f, .6f, 6.165f), new(4.65f, 1.2f, .05f), madera);
            Caja(u, "Listón dorado", new(s * 6.8f, 1.22f, 6.19f), new(4.65f, .05f, .03f), dorado);
            Caja(u, "Jamba", new(s * 4.52f, 1.48f, 6), new(.14f, 2.96f, .36f), blanco);
        }
        Caja(u, "Dintel", new(0, 4.04f, 6), new(18.25f, 2.16f, .28f), crema);
        Caja(u, "Moldura del arco", new(0, 3.0f, 6.17f), new(9.2f, .1f, .06f), dorado);

        // Galería: suelo, paredes y techo por tramos (mejor reparto de luces por objeto)
        Tramo(a, "Hall_A", 6, 22, crema, marmol, true);
        Tramo(a, "Hall_B", 22, 36, crema, marmol, true);
        Tramo(a, "Vault", 36, 50.6f, acero, marmolOscuro, false);
        var g = a.Find("Hall_A");
        // Medallón del suelo
        Cilindro(g, "Medallón · aro", new(0, .003f, 15.4f), 3.5f, .006f, dorado);
        Cilindro(g, "Medallón", new(0, .005f, 15.4f), 3.25f, .006f, marmolOscuro);
        Cilindro(g, "Medallón · centro", new(0, .007f, 15.4f), 1.1f, .006f, crema);
        Cilindro(g, "Medallón · emblema", new(0, .009f, 15.4f), .45f, .006f, dorado);
        for (int i = 0; i < 4; i++)
            Caja(g, "Medallón · rayo", new(0, .0085f, 15.4f), new(.12f, .006f, 2.9f), dorado, i * 45);
        var b = a.Find("Hall_B");
        Caja(b, "Parqué de despachos", new(-5.37f, .004f, 29), new(6.95f, .01f, 13.6f), maderaClara);
        Caja(b, "Moqueta de oficina", new(5.37f, .004f, 29), new(6.95f, .01f, 13.6f), gris);
        var c = a.Find("Vault");
        Caja(c, "Chapa de suelo", new(0, .004f, 43.4f), new(17.6f, .01f, 14.2f), grisOscuro);
        for (float z = 38; z < 50.5f; z += 1.6f) Caja(c, "Junta de chapa", new(0, .011f, z), new(17.6f, .004f, .03f), negro);
        for (float x = -7.5f; x <= 7.6f; x += 2.5f)
            foreach (int s in Lados) Caja(c, "Costilla de acero", new(s * 8.82f, 2.5f, 37 + (x + 7.5f) * .9f), new(.08f, 5, .25f), grisOscuro);
        Caja(c, "Pared del fondo", new(0, 2.5f, 50.65f), new(18, 5, .1f), acero);
        for (float x = -7.5f; x <= 7.6f; x += 2.5f) Caja(c, "Costilla de acero", new(x, 2.5f, 50.57f), new(.25f, 5, .08f), grisOscuro);

        // Columnas (mismas posiciones y colliders que las del juego)
        var cols = Grupo(a, "Columns");
        foreach (int s in Lados)
            for (int i = 0; i < 7; i++)
            {
                float z = 8 + i * 6;
                bool camara = z > 36;
                Caja(cols, "Basa", new(s * 7.7f, .16f, z), new(.82f, .32f, .87f), marmolOscuro);
                Caja(cols, "Fuste", new(s * 7.7f, 2.4f, z), new(.62f, 4.8f, .67f), camara ? acero : crema);
                Caja(cols, "Anillo", new(s * 7.7f, 1.22f, z), new(.66f, .05f, .71f), dorado);
                Caja(cols, "Capitel", new(s * 7.7f, 4.68f, z), new(.8f, .16f, .85f), dorado);
                Caja(cols, "Ábaco", new(s * 7.7f, 4.84f, z), new(.92f, .14f, .97f), camara ? grisOscuro : blanco);
                if (!camara)
                    foreach (int f in Lados)
                        Caja(cols, "Estría", new(s * 7.7f - s * .315f, 2.9f, z + f * .14f), new(.02f, 3.2f, .05f), blanco);
            }

        // Tabiques de la zona restringida (z=22) y de la cámara (z=36)
        var tab = Grupo(a, "Partitions");
        foreach (int s in Lados)
        {
            Caja(tab, "Tabique", new(s * 5.35f, 2.5f, 22), new(7.3f, 5, .3f), crema);
            foreach (int f in Lados)
            {
                Caja(tab, "Zócalo", new(s * 5.35f, .6f, 22 + f * .17f), new(7.3f, 1.2f, .05f), madera);
                Caja(tab, "Listón dorado", new(s * 5.35f, 1.22f, 22 + f * .19f), new(7.3f, .05f, .03f), dorado);
            }
            Caja(tab, "Tabique de la cámara", new(s * 5.35f, 2.5f, 36), new(7.3f, 5, .3f), crema);
            Caja(tab, "Blindaje", new(s * 5.35f, 2.5f, 36.17f), new(7.3f, 5, .04f), acero);
            Caja(tab, "Zócalo", new(s * 5.35f, .6f, 35.83f), new(7.3f, 1.2f, .05f), madera);
            Caja(tab, "Listón dorado", new(s * 5.35f, 1.22f, 35.81f), new(7.3f, .05f, .03f), dorado);
        }
        Caja(tab, "Dintel restringido", new(0, 4.4f, 22), new(3.4f, 1.2f, .3f), crema);
        Caja(tab, "Moldura del dintel", new(0, 3.78f, 22), new(3.5f, .08f, .36f), dorado);
        Caja(tab, "Dintel de la cámara", new(0, 4.35f, 36), new(3.4f, 1.3f, .3f), acero);
        // Marco blindado de la puerta (por delante, sin invadir el recorrido de la hoja deslizante)
        foreach (int s in Lados)
        {
            Caja(tab, "Jamba blindada", new(s * 1.95f, 1.9f, 35.6f), new(.5f, 3.8f, .25f), acero);
            for (int i = 0; i < 5; i++)
                Cilindro(tab, "Remache", new(s * 1.95f, .5f + i * .75f, 35.465f), .09f, .03f, dorado, new(90, 0, 0));
        }
        Caja(tab, "Cabecero blindado", new(0, 3.9f, 35.6f), new(4.4f, .4f, .25f), acero);
        Caja(tab, "Línea de seguridad", new(0, .012f, 35.2f), new(3.6f, .012f, .18f), amarillo);
        for (int i = -4; i <= 4; i++)
            Caja(tab, "Franja negra", new(i * .4f, .014f, 35.2f), new(.12f, .012f, .18f), negro, 30);
    }

    static void Tramo(Transform a, string nombre, float z0, float z1, Material pared, Material suelo, bool elegante)
    {
        var t = Grupo(a, nombre);
        float zc = (z0 + z1) * .5f, largo = z1 - z0;
        Caja(t, "Suelo", new(0, -.05f, zc), new(18, .1f, largo + (z0 < 7 ? .2f : 0)), suelo);
        Caja(t, "Techo", new(0, 5.05f, zc), new(18, .1f, largo), blanco);
        foreach (int s in Lados)
        {
            Caja(t, "Pared", new(s * 8.93f, 2.5f, zc), new(.1f, 5, largo), pared);
            Caja(t, "Viga longitudinal", new(s * 7.7f, 4.9f, zc), new(.35f, .2f, largo), elegante ? blanco : grisOscuro);
            if (!elegante) continue;
            Caja(t, "Zócalo de madera", new(s * 8.845f, .6f, zc), new(.06f, 1.2f, largo), madera);
            Caja(t, "Listón dorado", new(s * 8.81f, 1.22f, zc), new(.03f, .05f, largo), dorado);
            Caja(t, "Imposta", new(s * 8.85f, 3.6f, zc), new(.03f, .04f, largo), dorado);
            Caja(t, "Cornisa", new(s * 8.82f, 4.9f, zc), new(.12f, .14f, largo), blanco);
            Caja(t, "Cenefa", new(s * 8.3f, .004f, zc), new(.3f, .01f, largo), marmolOscuro);
        }
        for (float z = z0 + 2; z < z1 - .5f; z += 6)
            Caja(t, "Viga transversal", new(0, 4.9f, z), new(17.7f, .2f, .35f), elegante ? blanco : grisOscuro);
    }

    // ───────────────────────────── Recepción ─────────────────────────────

    static void Recepcion(Transform r)
    {
        // Mostrador de cajas: mismo volumen que el collider del juego (x ±3, z 2.725..3.575, alto 1.16)
        Caja(r, "Frente del mostrador", new(0, .52f, 3.15f), new(6, 1.0f, .85f), madera);
        Caja(r, "Zócalo del mostrador", new(0, .06f, 3.12f), new(6.04f, .12f, .87f), marmolOscuro);
        Caja(r, "Encimera", new(0, 1.1f, 3.15f), new(6.15f, .12f, .99f), marmolOscuro);
        Caja(r, "Canto dorado", new(0, 1.045f, 2.655f), new(6.15f, .03f, .015f), dorado);
        for (int i = -1; i <= 1; i++)
        {
            Caja(r, "Panel frontal", new(i * 2, .56f, 2.716f), new(1.7f, .62f, .02f), maderaClara);
            Caja(r, "Moldura del panel", new(i * 2, .56f, 2.712f), new(1.8f, .7f, .01f), dorado);
        }
        foreach (float x in new[] { -3f, -1f, 1f, 3f })
        {
            Caja(r, "Poste de mampara", new(x, 1.7f, 3.4f), new(.05f, 1.08f, .05f), dorado);
            Caja(r, "Poste frontal", new(x, .55f, 2.71f), new(.06f, .85f, .03f), dorado);
        }
        Caja(r, "Travesaño", new(0, 2.25f, 3.4f), new(6.1f, .07f, .07f), dorado);
        for (int i = -1; i <= 1; i++)
        {
            float x = i * 2;
            Caja(r, "Mampara de cristal", new(x, 1.78f, 3.4f), new(1.94f, .9f, .012f), vidrio);
            Caja(r, "Bandeja de pase", new(x, 1.18f, 3.2f), new(.46f, .03f, .32f), grisOscuro);
            Caja(r, "Rótulo de caja", new(x, 2.47f, 3.4f), new(.62f, .3f, .04f), grisOscuro);
            Caja(r, "Filete del rótulo", new(x, 2.47f, 3.41f), new(.68f, .36f, .02f), dorado);
            Caja(r, "Varilla", new(x, 2.78f, 3.4f), new(.02f, .32f, .02f), dorado);
            Texto(r, "CAJA " + (i + 2), new(x, 2.47f, 3.375f), 0, .022f, new Color(1, .88f, .6f));
            // Lado del cliente: impresos, bolígrafo y bandeja
            Caja(r, "Impresos", new(x - .55f + J(.05f), 1.172f, 2.92f), new(.21f, .012f, .29f), papel, J(14));
            Caja(r, "Impresos", new(x - .55f + J(.05f), 1.182f, 2.93f), new(.21f, .008f, .29f), papel, J(14));
            Cilindro(r, "Bolígrafo", new(x + .52f, 1.175f, 2.86f), .012f, .14f, negro, new(90, 25 + J(30), 0));
            Cilindro(r, "Peana del bolígrafo", new(x + .45f, 1.172f, 2.83f), .06f, .012f, dorado);
            // Lado del cajero
            Monitor(r, new(x + J(.08f), 1.16f, 3.62f), 180 + J(6), false);
            Caja(r, "Mesa del cajero", new(x, .76f, 4.05f), new(1.8f, .05f, .6f), madera);
            Caja(r, "Faldón", new(x, .4f, 4.32f), new(1.8f, .7f, .04f), madera);
            Teclado(r, new(x + J(.06f), .785f, 3.95f), 180);
            Caja(r, "Cajón de efectivo", new(x - .6f, .82f, 4.0f), new(.42f, .1f, .38f), grisOscuro);
            Fajos(r, new(x + .62f, .785f, 4.05f), 2 + azar.Next(3));
            Caja(r, "Impresora de recibos", new(x + .6f, .845f, 3.82f), new(.16f, .12f, .2f), grisOscuro);
            Silla(r, new(x + J(.15f), 0, 4.85f + J(.1f)), 180 + J(18), true, false);
        }
        Cilindro(r, "Timbre", new(.95f, 1.19f, 2.84f), .085f, .045f, dorado);
        Cilindro(r, "Botón del timbre", new(.95f, 1.22f, 2.84f), .02f, .02f, dorado);
        Planta(r, new(-2.85f, 1.16f, 2.95f), false);
        // Lámparas colgantes entre las ventanillas (sin tapar los rótulos)
        foreach (int s in Lados) Colgante(r, new(s * 1.0f, 3.0f, 1.9f), .45f, dorado);
    }

    // ───────────────────────────── Zona de espera del vestíbulo ─────────────────────────────

    static void Espera(Transform w)
    {
        // Oeste: sofá, sillones y mesa baja
        Alfombra(w, new(-4.15f, -1.5f), new(2.4f, 4.3f), alfombra);
        Sofa(w, new(-4.9f, 0, -1.5f), 90, 2.2f);
        MesaBaja(w, new(-3.85f, 0, -1.5f), 90);
        Sillon(w, new(-4.5f, 0, -3.95f), 20);
        Sillon(w, new(-4.45f, 0, .95f), 160);
        Planta(w, new(-5.0f, 0, -5.45f), true);
        Planta(w, new(-5.05f, 0, 5.45f), true);
        LamparaDePie(w, new(-5.05f, 0, -3.0f));
        // Este: cajeros automáticos, banco corrido y expositor de folletos
        Cajero(w, new(5.05f, 0, -3.6f), 90);
        Cajero(w, new(5.05f, 0, -2.6f), 90);
        Caja(w, "Separador de cajeros", new(5.1f, 1.1f, -3.1f), new(.5f, 2.2f, .06f), madera);
        Caja(w, "Remate", new(5.08f, 2.3f, -3.1f), new(.52f, .26f, 2.2f), madera);
        Caja(w, "Filete del remate", new(4.815f, 2.3f, -3.1f), new(.01f, .2f, 2.1f), dorado);
        Texto(w, "CAJEROS 24H", new(4.805f, 2.3f, -3.1f), 90, .018f, new Color(.1f, .07f, .03f));
        Prefab(w, JS + "props/SM_bench Variant.prefab", new(4.95f, 0, 1.0f), 0, 1, true);
        Expositor(w, new(5.15f, 0, -.85f), 90);
        Planta(w, new(5.0f, 0, -5.45f), true);
        Planta(w, new(5.05f, 0, 5.45f), true);
        Papelera(w, new(4.95f, 0, -1.55f));
        Papelera(w, new(-3.35f, 0, -5.4f));
        // Entrada: arcos detectores y cordones de cola
        foreach (int s in Lados)
            Prefab(w, JS + "props/SM_metal_detector Variant.prefab", new(s * .98f, 0, -5.05f), 0, 1, false);
        foreach (int s in Lados)
        {
            for (int i = 0; i < 3; i++) Poste(w, new(s * 1.45f, 0, -2.6f + i * 2));
            for (int i = 0; i < 2; i++)
                Caja(w, "Cordón", new(s * 1.45f, .86f, -1.6f + i * 2), new(.035f, .035f, 1.9f), alfombra);
        }
    }

    // ───────────────────────────── Galería pública (z 6..22) ─────────────────────────────

    static void Galeria(Transform h)
    {
        // Alfombra de recibimiento (se detiene antes del medallón)
        Alfombra(h, new(0, 9.6f), new(2.4f, 6.4f), alfombra);
        // Mesa de archivo: mismo volumen que la del juego; el centro (-6,12) queda libre para la carpeta
        Caja(h, "Mesa de archivo", new(-6, .5f, 12), new(2, 1.0f, 1.15f), madera);
        Caja(h, "Tablero de archivo", new(-6, 1.03f, 12), new(2.06f, .06f, 1.2f), marmolOscuro);
        for (int i = 0; i < 3; i++)
        {
            Caja(h, "Cajón", new(-4.99f, .25f + i * .3f, 12), new(.02f, .24f, 1.0f), maderaClara);
            Caja(h, "Tirador", new(-4.975f, .25f + i * .3f, 12), new(.02f, .03f, .22f), dorado);
        }
        Archivadores(h, new(-6.8f, 1.06f, 11.55f), 90, 4);
        LamparaMesa(h, new(-6.75f, 1.06f, 12.42f));
        Caja(h, "Bandeja de entrada", new(-5.3f, 1.08f, 12.42f), new(.36f, .04f, .28f), grisOscuro);
        Caja(h, "Expedientes", new(-5.3f, 1.12f, 12.42f), new(.31f, .05f, .23f), papel, J(8));
        Texto(h, "ARCHIVO", new(-6, .62f, 12.585f), 180, .018f, new Color(1, .88f, .6f));
        // Puesto de asesor (oeste, entre la mesa de archivo y el puesto de seguridad)
        Escritorio(h, new(-7.6f, 0, 15.35f), 90, 1.7f, .85f, true, "ASESOR FINANCIERO");
        Silla(h, new(-8.35f, 0, 15.35f), 90, true);
        Silla(h, new(-6.35f, 0, 14.85f), -90 + J(12), false);
        Silla(h, new(-6.35f, 0, 15.9f), -90 + J(12), false);
        Papelera(h, new(-8.45f, 0, 16.65f));
        Planta(h, new(-8.35f, 0, 6.75f), true);
        Planta(h, new(-8.35f, 0, 21.3f), true);
        Planta(h, new(8.35f, 0, 21.3f), true);
        Planta(h, new(8.35f, 0, 6.75f), true);
        Prefab(h, JS + "props/SM_shelf_1 Variant.prefab", new(-8.86f, 1.15f, 9.0f), 90, 1, false);
        for (int i = 0; i < 4; i++)
            Caja(h, "Folleto", new(-8.68f, 1.58f, 8.7f + i * .2f), new(.02f, .2f, .14f), i % 2 == 0 ? carpetaAzul : crema, J(6));
        Fuente(h, new(-8.4f, 0, 17.2f), 90);

        // Lounge (este): sofá, sillones, mesa
        Alfombra(h, new(7.35f, 10.9f), new(2.7f, 4.1f), alfombraAzul);
        Sofa(h, new(8.35f, 0, 10.9f), -90, 2.2f);
        MesaBaja(h, new(7.15f, 0, 10.9f), -90);
        Sillon(h, new(6.15f, 0, 9.35f), 35);
        Planta(h, new(8.4f, 0, 12.9f), false);
        // Atención al cliente (este, z 15..21)
        Escritorio(h, new(7.6f, 0, 18.1f), -90, 1.8f, .85f, true, "ATENCIÓN AL CLIENTE");
        Silla(h, new(8.35f, 0, 18.1f), -90, true);
        Silla(h, new(6.3f, 0, 17.55f), 90 + J(12), false);
        Silla(h, new(6.3f, 0, 18.65f), 90 + J(12), false);
        Papelera(h, new(8.45f, 0, 19.6f));
        Expositor(h, new(8.6f, 0, 15.9f), 90);
    }

    // ───────────────────────────── Despachos (oeste, z 22..36) ─────────────────────────────

    static void Despachos(Transform o, Transform colisiones)
    {
        // Mamparas: madera abajo, cristal arriba; huecos de puerta en z 27.6..28.6 y 29.6..30.6
        const float x = -2.2f;
        void Mampara(float z0, float z1)
        {
            float zc = (z0 + z1) * .5f, l = z1 - z0;
            Caja(o, "Mampara · zócalo", new(x, .45f, zc), new(.1f, .9f, l), madera);
            Caja(o, "Mampara · cristal", new(x, 1.75f, zc), new(.03f, 1.7f, l), vidrio);
            Caja(o, "Mampara · perfil", new(x, 2.62f, zc), new(.08f, .06f, l), dorado);
            Caja(o, "Mampara · perfil", new(x, .92f, zc), new(.12f, .04f, l), dorado);
            for (float z = z0 + 1.2f; z < z1 - .3f; z += 1.2f) Caja(o, "Montante", new(x, 1.75f, z), new(.05f, 1.7f, .05f), dorado);
            Solido(colisiones, "Mampara", new(x, 1.3f, zc), new(.12f, 2.6f, l));
        }
        Mampara(22.15f, 27.6f);
        Mampara(28.6f, 29.6f);
        Mampara(30.6f, 35.85f);
        // Puertas reales (Free Wood Door Pack): se abren hacia dentro del despacho con E
        foreach (float z in new[] { 28.1f, 30.1f })
        {
            var modelo = PrepararPuertas.Prefab("Puerta_Despacho");
            if (modelo == null)
            {
                Caja(o, "Marco de puerta", new(x, 1.32f, z - .5f), new(.14f, 2.64f, .08f), dorado);
                Caja(o, "Marco de puerta", new(x, 1.32f, z + .5f), new(.14f, 2.64f, .08f), dorado);
                continue;
            }
            var puerta = (GameObject)PrefabUtility.InstantiatePrefab(modelo, o);
            puerta.name = z < 29 ? "Puerta · Dirección" : "Puerta · Sala de juntas";
            puerta.transform.localPosition = new Vector3(x, 0, z);
            puerta.transform.localRotation = Quaternion.Euler(0, 90, 0);
            Caja(o, "Relleno sobre la puerta", new(x, 2.4f, z), new(.1f, .44f, 1.0f), madera);
        }
        Caja(o, "Dintel de puertas", new(x, 2.62f, 29.1f), new(.1f, .06f, 3.0f), dorado);
        // Pared entre despachos
        Caja(o, "Pared divisoria · zócalo", new(-5.54f, .45f, 29.1f), new(6.67f, .9f, .1f), madera);
        Caja(o, "Pared divisoria · cristal", new(-5.54f, 1.75f, 29.1f), new(6.67f, 1.7f, .03f), vidrio);
        Caja(o, "Pared divisoria · perfil", new(-5.54f, 2.62f, 29.1f), new(6.67f, .06f, .08f), dorado);
        Solido(colisiones, "Pared divisoria", new(-5.54f, 1.3f, 29.1f), new(6.67f, 2.6f, .12f));
        Caja(o, "Placa", new(x + .07f, 2.25f, 26.9f), new(.02f, .2f, .9f), grisOscuro);
        Texto(o, "DIRECCIÓN", new(x + .085f, 2.25f, 26.9f), -90, .016f, new Color(1, .88f, .6f));
        Caja(o, "Placa", new(x + .07f, 2.25f, 31.3f), new(.02f, .2f, .9f), grisOscuro);
        Texto(o, "SALA DE JUNTAS", new(x + .085f, 2.25f, 31.3f), -90, .014f, new Color(1, .88f, .6f));

        // Despacho de dirección
        // La columna (-7.7, 26) queda detrás del sillón del director, no atravesándolo
        Alfombra(o, new(-5.2f, 25.6f), new(3.4f, 3.4f), alfombra);
        Escritorio(o, new(-6.2f, 0, 25.6f), 90, 2.1f, .95f, true, "DIRECTOR");
        Silla(o, new(-6.98f, 0, 25.6f), 90, true);
        Sillon(o, new(-4.55f, 0, 24.85f), -100);
        Sillon(o, new(-4.55f, 0, 26.35f), -80);
        Prefab(o, JS + "props/SM_shelf Variant.prefab", new(-8.55f, 0, 23.4f), 90, 1, true);
        Prefab(o, JS + "props/SM_shelf Variant.prefab", new(-8.55f, 0, 27.8f), 90, 1, true);
        RellenarVitrina(o, new(-8.5f, 0, 23.4f));
        RellenarVitrina(o, new(-8.5f, 0, 27.8f));
        Prefab(o, JS + "props/SM_safe Variant.prefab", new(-8.5f, 0, 24.65f), 90, 1.3f, true);
        Prefab(o, JS + "props/SM_watch Variant.prefab", new(-2.8f, 0, 22.7f), -135, 1, true);
        Planta(o, new(-4.0f, 0, 22.6f), false);
        Planta(o, new(-8.4f, 0, 28.65f), false);
        LamparaDePie(o, new(-8.4f, 0, 26.55f));

        // Sala de juntas
        Alfombra(o, new(-5.6f, 32.5f), new(3.4f, 4.6f), alfombraAzul);
        Caja(o, "Mesa de juntas", new(-5.6f, .74f, 32.5f), new(1.3f, .06f, 3.0f), madera);
        Caja(o, "Pie de mesa", new(-5.6f, .36f, 31.6f), new(.5f, .72f, .3f), grisOscuro);
        Caja(o, "Pie de mesa", new(-5.6f, .36f, 33.4f), new(.5f, .72f, .3f), grisOscuro);
        Caja(o, "Taracea", new(-5.6f, .772f, 32.5f), new(.35f, .004f, 2.6f), maderaClara);
        for (int i = 0; i < 3; i++)
        {
            float z = 31.5f + i * 1.0f;
            Silla(o, new(-6.65f, 0, z + J(.08f)), 90 + J(10), true);
            Silla(o, new(-4.55f, 0, z + J(.08f)), -90 + J(10), true);
            Caja(o, "Dossier", new(-6.0f, .78f, z + J(.06f)), new(.24f, .02f, .31f), i % 2 == 0 ? carpetaAzul : carpetaRoja, J(15));
            Caja(o, "Dossier", new(-5.2f, .78f, z + J(.06f)), new(.24f, .02f, .31f), papel, J(15));
        }
        Cilindro(o, "Jarra", new(-5.6f, .86f, 32.5f), .1f, .2f, vidrio);
        Pantalla(o, new(-8.8f, 1.75f, 34.0f), -90, 1.6f, .95f);
        Caja(o, "Credenza", new(-5.6f, .4f, 35.45f), new(2.2f, .8f, .5f), madera);
        Prefab(o, JS + "props/SM_case Variant.prefab", new(-6.1f, .8f, 35.45f), 0, 1, false);
        Prefab(o, JS + "props/SM_orb Variant.prefab", new(-4.9f, .8f, 35.45f), 0, 1, false);
        Planta(o, new(-8.35f, 0, 35.3f), true);
        Planta(o, new(-2.85f, 0, 35.3f), false);
        Papelera(o, new(-8.45f, 0, 29.6f));
    }

    // ───────────────────────────── Zona de empleados (este, z 22..36) ─────────────────────────────

    static void Empleados(Transform e)
    {
        // Terminal de símbolos: mismo volumen que el del juego; la superficie queda libre para la cinemática
        Caja(e, "Consola de seguridad", new(6, .55f, 26), new(1.25f, 1.1f, .9f), grisOscuro);
        Caja(e, "Tapa de la consola", new(6, 1.15f, 26), new(1.29f, .06f, .94f), negro);
        Caja(e, "Franja de la consola", new(5.37f, .9f, 26), new(.02f, .05f, .9f), dorado);
        for (int i = 0; i < 4; i++) Cilindro(e, "Testigo", new(5.365f, .7f, 25.7f + i * .2f), .04f, .01f, i == 3 ? rojoLed : verdeLed, new(0, 0, 90));
        // Monitores sobre un soporte detrás de la consola
        Caja(e, "Soporte de monitores", new(7.12f, .6f, 26), new(.38f, 1.2f, 1.9f), grisOscuro);
        for (int i = -1; i <= 1; i++) Monitor(e, new(7.1f, 1.2f, 26 + i * .62f), 90 - i * 12, true);
        // Racks de servidores
        for (int i = 0; i < 3; i++)
        {
            float z = 23.6f + i * .7f;
            Caja(e, "Rack", new(8.45f, 1.0f, z), new(.75f, 2.0f, .64f), negro);
            for (int k = 0; k < 6; k++)
            {
                Caja(e, "Bandeja del rack", new(8.07f, .3f + k * .28f, z), new(.02f, .18f, .56f), grisOscuro);
                Caja(e, "Led", new(8.055f, .3f + k * .28f, z - .2f + (k % 3) * .06f), new(.01f, .025f, .025f), (k + i) % 4 == 0 ? rojoLed : verdeLed);
            }
        }
        Texto(e, "CENTRO DE CONTROL", new(8.82f, 3.0f, 26), 90, .03f, new Color(1, .88f, .6f));
        // Taquillas de empleados contra el tabique
        for (int i = 0; i < 9; i++)
        {
            float x = 3.0f + i * .55f;
            Caja(e, "Taquilla", new(x, .95f, 22.45f), new(.52f, 1.9f, .5f), i % 3 == 1 ? gris : acero);
            Caja(e, "Rejilla", new(x, 1.7f, 22.705f), new(.3f, .12f, .01f), grisOscuro);
            Caja(e, "Cerradura", new(x + .18f, 1.0f, 22.705f), new(.03f, .08f, .015f), dorado);
            Texto(e, (i + 1).ToString("00"), new(x, 1.45f, 22.71f), 180, .012f, new Color(1, .88f, .6f));
        }
        Banco(e, new(5.4f, 0, 23.25f), 0);
        // Pod de cuatro puestos
        Caja(e, "Separador del pod", new(5.0f, .95f, 31.0f), new(3.6f, .5f, .05f), gris);
        Caja(e, "Perfil del separador", new(5.0f, 1.21f, 31.0f), new(3.6f, .03f, .07f), dorado);
        foreach (int s in Lados)
            for (int i = 0; i < 2; i++)
            {
                float px = 4.1f + i * 1.8f, pz = 31.0f - s * .45f;
                float giro = s > 0 ? 0 : 180;
                Escritorio(e, new(px, 0, pz), giro, 1.7f, .8f, false, null);
                Silla(e, new(px + J(.15f), 0, pz - s * .85f + J(.08f)), giro + J(25), true);
            }
        Papelera(e, new(2.7f, 0, 30.1f));
        Papelera(e, new(7.2f, 0, 32.0f));
        // Pared este: tablón, reloj, impresora, fuente
        Caja(e, "Tablón de corcho", new(8.85f, 1.65f, 30.9f), new(.04f, 1.0f, 1.7f), maderaClara);
        Caja(e, "Marco del tablón", new(8.86f, 1.65f, 30.9f), new(.03f, 1.08f, 1.78f), madera);
        for (int i = 0; i < 7; i++)
            Caja(e, "Nota", new(8.82f, 1.35f + (i % 3) * .3f + J(.04f), 30.25f + i * .2f), new(.01f, .17f + J(.03f), .13f),
                i % 3 == 0 ? amarillo : papel, 0);
        Reloj(e, new(8.86f, 3.2f, 33.6f), 90, .55f);
        Caja(e, "Mesa de impresora", new(8.45f, .4f, 34.6f), new(.7f, .8f, .9f), madera);
        Caja(e, "Fotocopiadora", new(8.45f, .95f, 34.6f), new(.6f, .3f, .7f), blanco);
        Caja(e, "Bandeja", new(8.45f, 1.12f, 34.55f), new(.45f, .03f, .5f), grisOscuro);
        Caja(e, "Folios", new(8.4f, 1.14f, 34.55f), new(.3f, .02f, .21f), papel, 8);
        Fuente(e, new(8.45f, 0, 33.2f), -90);
        // Archivadores junto al tabique de la cámara (fuera del recorrido de la hoja)
        for (int i = 0; i < 4; i++)
        {
            float x2 = 6.2f + i * .62f;
            Caja(e, "Archivador metálico", new(x2, .65f, 35.35f), new(.58f, 1.3f, .5f), gris);
            for (int k = 0; k < 4; k++)
            {
                Caja(e, "Cajón", new(x2, .2f + k * .3f, 35.095f), new(.5f, .26f, .01f), acero);
                Caja(e, "Asa", new(x2, .3f + k * .3f, 35.085f), new(.14f, .025f, .02f), dorado);
            }
        }
        Archivadores(e, new(6.25f, 1.3f, 35.35f), 0, 5);
        Planta(e, new(2.75f, 0, 34.9f), false);
        Planta(e, new(8.4f, 0, 28.6f), true);
    }

    // ───────────────────────────── Cámara acorazada (z 36..51) ─────────────────────────────

    static void Camara(Transform v)
    {
        // Cajas de seguridad: mismo volumen que los "Cajón de cámara" del juego (x ±5, 1.5×2×1.2)
        foreach (int s in Lados)
            for (int i = 0; i < 4; i++)
            {
                float z = 40 + i * 2.5f;
                Caja(v, "Bloque de cajas de seguridad", new(s * 5, 1, z), new(1.5f, 2, 1.2f), acero);
                float cara = s * 5 - s * .755f;
                for (int f = 1; f < 6; f++) Caja(v, "Junta", new(cara, f * .333f, z), new(.012f, .015f, 1.2f), grisOscuro);
                for (int k = 1; k < 4; k++) Caja(v, "Junta", new(cara, 1, z - .6f + k * .3f), new(.012f, 2, .015f), grisOscuro);
                for (int f = 0; f < 6; f++)
                    for (int k = 0; k < 4; k++)
                        Caja(v, "Cerradura", new(cara - s * .006f, .17f + f * .333f, z - .45f + k * .3f), new(.012f, .04f, .04f), dorado);
                Caja(v, "Coronación", new(s * 5, 2.04f, z), new(1.56f, .08f, 1.26f), grisOscuro);
            }
        // Mesa de recuento: mismo volumen que la del juego; el centro queda libre para la bolsa
        Caja(v, "Mesa de recuento", new(0, .82f, 43), new(2.04f, .08f, 1.04f), acero);
        Caja(v, "Cuerpo de la mesa", new(0, .39f, 43), new(1.9f, .78f, .9f), grisOscuro);
        Caja(v, "Contadora de billetes", new(.72f, .94f, 42.75f), new(.32f, .16f, .3f), grisOscuro);
        Caja(v, "Pantalla de la contadora", new(.72f, 1.0f, 42.59f), new(.16f, .04f, .02f), pantallaVerde);
        Fajos(v, new(-.72f, .86f, 42.8f), 6);
        Fajos(v, new(-.6f, .86f, 43.25f), 4);
        Fajos(v, new(.75f, .86f, 43.28f), 3);
        Prefab(v, JS + "props/SM_twisted_money Variant.prefab", new(-.82f, .86f, 43.32f), 30, 1, false);
        // Fondo de la cámara: palés de billetes en el centro, oro a los lados, todo bajo focos
        for (int i = 0; i < 3; i++) Pale(v, new(-1.45f + i * 1.45f + J(.06f), 0, 49.55f + J(.08f)), J(4));
        Pale(v, new(-.7f + J(.05f), 0, 48.25f), 6 + J(4));
        Pale(v, new(1.2f, 0, 48.3f), -9 + J(4));
        foreach (int s in Lados)
        {
            Lingotes(v, new(s * 3.45f, 0, 49.9f));
            Lingotes(v, new(s * 7.6f, 0, 49.9f));
            Caja(v, "Peana del oro", new(s * 3.45f, .02f, 48.9f), new(1.4f, .04f, .9f), marmolOscuro);
            Pila(v, new(s * 3.45f, .04f, 48.9f));
        }
        // Cajas fuertes apiladas
        foreach (int s in Lados)
        {
            var p = new Vector3(s * 7.95f, 0, 39.0f);
            Prefab(v, JS + "props/SM_safe Variant.prefab", p, -s * 90, 1.6f, true);
            Prefab(v, JS + "props/SM_safe Variant.prefab", p + new Vector3(0, 0, .8f), -s * 90 + J(5), 1.6f, true);
            Prefab(v, JS + "props/SM_safe Variant.prefab", p + new Vector3(0, .72f, .35f), -s * 90 + J(8), 1.6f, false);
        }
        Texto(v, "CÁMARA ACORAZADA", new(0, 4.35f, 35.83f), 0, .03f, new Color(1, .88f, .6f));
        Caja(v, "Placa de la reserva", new(0, 3.4f, 50.5f), new(3.2f, .55f, .04f), grisOscuro);
        Texto(v, "RESERVA CENTRAL", new(0, 3.4f, 50.475f), 0, .035f, new Color(1, .88f, .6f));
        Caja(v, "Filete de la reserva", new(0, 3.4f, 50.51f), new(3.32f, .67f, .02f), dorado);
    }

    // ───────────────────────────── Decoración ─────────────────────────────

    static void Decoracion(Transform d)
    {
        var c = new Color(1, .88f, .6f);
        // Vestíbulo
        Cuadro(d, new(-5.36f, 1.95f, -1.5f), -90, 1.8f, 1.0f, lienzoA);
        Cuadro(d, new(5.36f, 1.95f, 1.0f), 90, 1.5f, .9f, lienzoB);
        Reloj(d, new(-5.37f, 2.3f, 3.6f), -90, .5f);
        Caja(d, "Placa de horario", new(5.37f, 1.75f, -4.85f), new(.02f, .6f, .7f), grisOscuro);
        Texto(d, "HORARIO\nL-V 8:30 - 14:30", new(5.355f, 1.75f, -4.85f), 90, .01f, c);
        CamaraDecorativa(d, new(-5.2f, 2.8f, -5.7f), 35);
        CamaraDecorativa(d, new(5.2f, 2.8f, 5.7f), -145);
        // Segunda pasada: detalles de uso diario
        Caja(d, "Felpudo · ribete", new(0, .006f, -5.0f), new(1.6f, .012f, 1.0f), dorado);
        Caja(d, "Felpudo", new(0, .009f, -5.0f), new(1.5f, .012f, .9f), negro);
        Cilindro(d, "Felpudo · emblema", new(0, .016f, -5.0f), .42f, .004f, dorado);
        Turnos(d, new(-2.1f, 0, -4.4f), 0);
        Caja(d, "Pantalla de turnos", new(-5.36f, 2.35f, .9f), new(.04f, .45f, 1.1f), negro);
        Caja(d, "Marco de turnos", new(-5.375f, 2.35f, .9f), new(.02f, .52f, 1.18f), dorado);
        Texto(d, "TURNO  A-027\nCAJA 2", new(-5.335f, 2.35f, .9f), -90, .014f, new Color(.4f, 1f, .6f));
        Extintor(d, new(-5.22f, 0, 4.5f));
        Extintor(d, new(8.62f, 0, 22.62f));
        Extintor(d, new(-8.62f, 0, 37.1f));
        Extintor(d, new(2.45f, 0, 35.5f));
        // Galería: gran rótulo sobre el arco del vestíbulo
        Caja(d, "Placa del rótulo", new(0, 4.15f, 6.17f), new(5.2f, .8f, .04f), grisOscuro);
        Caja(d, "Filete del rótulo", new(0, 4.15f, 6.16f), new(5.35f, .95f, .02f), dorado);
        Texto(d, "BANCO CENTRAL", new(0, 4.25f, 6.195f), 180, .065f, c);
        Texto(d, "DESDE 1924", new(0, 3.9f, 6.195f), 180, .025f, c);
        Cuadro(d, new(-8.85f, 2.5f, 11), -90, 2.0f, 1.2f, lienzoC);
        Cuadro(d, new(-8.85f, 2.5f, 17), -90, 1.6f, 1.1f, lienzoB);
        Cuadro(d, new(8.85f, 2.6f, 11), 90, 2.2f, 1.25f, lienzoA);
        Reloj(d, new(-5.35f, 3.2f, 21.83f), 0, .7f);
        Caja(d, "Placa restringida", new(0, 4.4f, 21.83f), new(3.0f, .5f, .02f), grisOscuro);
        Texto(d, "ZONA RESTRINGIDA", new(0, 4.48f, 21.815f), 0, .035f, new Color(1, .35f, .3f));
        Texto(d, "SOLO PERSONAL", new(0, 4.27f, 21.815f), 0, .02f, c);
        Caja(d, "Línea del sensor", new(0, .012f, 19.55f), new(3.4f, .012f, .08f), dorado);
        Cuadro(d, new(5.35f, 3.2f, 21.83f), 0, 1.5f, .9f, lienzoC);
        // Apliques en las columnas (solo brillo emisivo, sin luz real)
        foreach (int s in Lados)
            for (int i = 0; i < 6; i++)
            {
                float z = 8 + i * 6;
                Caja(d, "Aplique", new(s * 7.37f, 2.7f, z), new(.06f, .3f, .14f), dorado);
                Caja(d, "Tulipa", new(s * 7.32f, 2.88f, z), new(.08f, .16f, .18f), luzCalida);
            }
        // Arañas de la galería
        Arana(d, new(0, 5.0f, 10.2f));
        Arana(d, new(0, 5.0f, 17.8f));
        // Zona restringida y cámara
        Cuadro(d, new(-5.4f, 2.2f, 22.17f), 180, 1.6f, 1.0f, lienzoA);
        CamaraDecorativa(d, new(-1.5f, 3.4f, 36.4f), 20);
        CamaraDecorativa(d, new(8.6f, 4.3f, 50.3f), -135);
        CamaraDecorativa(d, new(-8.6f, 4.3f, 50.3f), 135);
        for (int i = 0; i < 2; i++)
            Colgante(d, new(0, 5.0f, 25.5f + i * 6), 1.2f, grisOscuro);
        Colgante(d, new(-5.6f, 5.0f, 25.6f), 1.9f, dorado);
        Colgante(d, new(-5.6f, 5.0f, 32.5f), 1.9f, dorado);
        Colgante(d, new(5.0f, 5.0f, 31.0f), 1.6f, grisOscuro);
        foreach (float z in new[] { 40.5f, 46.5f }) Pantallon(d, new(0, 5.0f, z));
    }

    // ───────────────────────────── Iluminación ─────────────────────────────

    static void Iluminacion(Transform l)
    {
        var calida = new Color(1f, .82f, .6f);
        var neutra = new Color(1f, .93f, .84f);
        var fria = new Color(.82f, .9f, 1f);
        // Vestíbulo: cálido y acogedor
        Luz(l, "Vestíbulo · ambiente", new(-2.6f, 2.45f, -2.4f), calida, 7.5f, 2.8f);
        Luz(l, "Vestíbulo · ambiente", new(2.6f, 2.45f, -2.4f), calida, 7.5f, 2.8f);
        Luz(l, "Vestíbulo · cajas", new(0, 2.5f, 3.0f), neutra, 6.5f, 3.2f, sombras: true);
        Foco(l, "Vestíbulo · acento cuadro", new(-3.6f, 2.9f, -1.5f), new(-5.4f, 1.9f, -1.5f), calida, 5f, 6f, 50);
        Foco(l, "Vestíbulo · acento cuadro", new(3.6f, 2.9f, 1.0f), new(5.4f, 1.9f, 1.0f), calida, 5f, 6f, 50);
        // Galería: arañas y acentos
        Luz(l, "Galería · araña", new(0, 3.75f, 10.2f), calida, 11f, 5.5f, sombras: true);
        Luz(l, "Galería · araña", new(0, 3.75f, 17.8f), calida, 11f, 5.5f);
        Foco(l, "Galería · rótulo", new(0, 1.2f, 9.5f), new(0, 4.1f, 6.2f), calida, 9f, 10f, 35);
        Luz(l, "Galería · lounge", new(6.8f, 2.6f, 10.9f), calida, 6f, 3.0f);
        Luz(l, "Galería · archivo", new(-6.4f, 2.6f, 13.5f), neutra, 6f, 2.8f);
        Luz(l, "Galería · relleno", new(6.5f, 3.4f, 17.8f), calida, 7f, 2.6f);
        Luz(l, "Galería · relleno", new(-6.5f, 3.4f, 18.5f), calida, 7f, 2.4f);
        // Zona restringida: despachos cálidos, oficina neutra, control frío
        Luz(l, "Dirección", new(-5.6f, 3.0f, 25.6f), calida, 6.5f, 3.4f);
        Luz(l, "Sala de juntas", new(-5.6f, 3.0f, 32.5f), neutra, 6.5f, 3.2f);
        Luz(l, "Oficina", new(5.0f, 3.4f, 31.0f), neutra, 8.5f, 3.8f);
        Luz(l, "Centro de control", new(6.8f, 2.2f, 25.2f), new Color(.55f, .75f, 1f), 4.5f, 2.2f);
        Luz(l, "Pasillo restringido", new(0, 3.8f, 28.5f), neutra, 8f, 2.4f);
        // Cámara acorazada: fría y metálica con acento dorado sobre el botín
        Luz(l, "Cámara · ambiente", new(0, 4.2f, 40.5f), fria, 10f, 5.2f);
        Luz(l, "Cámara · ambiente", new(0, 4.2f, 46.5f), fria, 10f, 4.6f);
        Foco(l, "Cámara · mesa", new(0, 4.6f, 42.2f), new(0, .8f, 43), calida, 7f, 14f, 45, true);
        Foco(l, "Cámara · reserva", new(0, 4.4f, 45.5f), new(0, .6f, 49.5f), calida, 8f, 10f, 60);
        foreach (int s in Lados)
            Foco(l, "Cámara · oro", new(s * 3.0f, 4.4f, 46.2f), new(s * 3.45f, .5f, 49.3f), new Color(1f, .8f, .5f), 7.5f, 12f, 38);
    }

    // ───────────────────────────── Colisiones ─────────────────────────────

    static void Colisiones(Transform c, Transform mobiliario)
    {
        // Colliders de caja simples para los muebles marcados con "# " (todos fuera de las rutas de
        // guardias, refuerzos y equipo). Los muros ya tienen los colliders que crea el juego.
        foreach (var t in mobiliario.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("# ")) continue;
            t.name = t.name.Substring(2);
            var b = Limites(t.gameObject);
            var go = new GameObject("Collider · " + t.name);
            go.transform.SetParent(c, false);
            go.transform.position = b.center;
            go.AddComponent<BoxCollider>().size = b.size;
        }
    }

    // ───────────────────────────── Piezas ─────────────────────────────

    static void Monitor(Transform p, Vector3 pos, float giro, bool grande)
    {
        var g = Pieza(p, "Monitor", pos, giro);
        float w = grande ? .58f : .5f, h = grande ? .36f : .3f;
        Caja(g, "Peana", new(0, .01f, .05f), new(.2f, .02f, .16f), negro);
        Caja(g, "Brazo", new(0, .14f, .07f), new(.04f, .26f, .03f), negro);
        Caja(g, "Carcasa", new(0, .27f + h * .5f, .05f), new(w, h, .03f), negro);
        Caja(g, "Pantalla", new(0, .27f + h * .5f, .033f), new(w - .03f, h - .03f, .005f), grande && azar.Next(2) == 0 ? pantallaVerde : pantalla);
    }

    static void Teclado(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "Teclado", pos, giro);
        Caja(g, "Teclado", new(0, .012f, 0), new(.42f, .02f, .14f), grisOscuro);
        Caja(g, "Teclas", new(0, .024f, 0), new(.39f, .006f, .11f), gris);
        Caja(g, "Ratón", new(.3f, .014f, .02f), new(.06f, .028f, .1f), negro);
    }

    static void Escritorio(Transform p, Vector3 pos, float giro, float ancho, float fondo, bool lujo, string placa)
    {
        // El usuario se sienta en -Z local y mira hacia +Z (giro)
        var g = Pieza(p, "# Escritorio", pos, giro);
        var tablero = lujo ? madera : maderaClara;
        Caja(g, "Tablero", new(0, .74f, 0), new(ancho, .05f, fondo), tablero);
        if (lujo)
        {
            Caja(g, "Faldón frontal", new(0, .4f, fondo * .5f - .03f), new(ancho, .68f, .04f), madera);
            Caja(g, "Cajonera", new(ancho * .5f - .25f, .37f, 0), new(.44f, .72f, fondo - .06f), madera);
            Caja(g, "Canto dorado", new(0, .717f, fondo * .5f), new(ancho, .015f, .01f), dorado);
            for (int i = 0; i < 3; i++) Caja(g, "Tirador", new(ancho * .5f - .25f, .2f + i * .22f, -fondo * .5f + .02f), new(.12f, .02f, .02f), dorado);
        }
        else
            foreach (int s in Lados) Caja(g, "Pata", new(s * (ancho * .5f - .04f), .36f, 0), new(.04f, .72f, fondo - .06f), grisOscuro);
        Monitor(g, new(J(.1f), .765f, fondo * .22f), J(8), false);
        Teclado(g, new(J(.05f), .765f, -fondo * .12f), J(6));
        Caja(g, "Papeles", new(-ancho * .32f, .77f, -fondo * .05f + J(.05f)), new(.21f, .012f, .29f), papel, J(20));
        Caja(g, "Carpeta", new(-ancho * .35f, .78f, fondo * .2f), new(.24f, .03f, .32f), azar.Next(2) == 0 ? carpetaAzul : carpetaRoja, J(15));
        Cilindro(g, "Taza", new(ancho * .33f, .8f, -fondo * .1f + J(.05f)), .07f, .09f, blanco);
        Cilindro(g, "Portalápices", new(ancho * .38f, .81f, fondo * .25f), .07f, .11f, grisOscuro);
        if (placa != null)
        {
            // De cara al visitante (lado +Z del escritorio)
            Caja(g, "Placa", new(0, .8f, fondo * .42f), new(.4f, .07f, .05f), dorado, 0);
            Texto(g, placa, new(0, .8f, fondo * .42f + .027f), 180, .005f, new Color(.1f, .07f, .03f));
        }
        if (lujo) LamparaMesa(g, new(-ancho * .4f, .765f, fondo * .3f));
        else if (azar.Next(3) == 0) Planta(g, new(-ancho * .42f, .765f, fondo * .3f), false, .35f);
        Caja(g, "Teléfono", new(ancho * .22f, .785f, fondo * .28f), new(.18f, .05f, .14f), negro, J(10));
    }

    static void Silla(Transform p, Vector3 pos, float giro, bool oficina, bool colision = true)
    {
        // Quien se sienta mira hacia giro
        var g = Pieza(p, colision ? "# Silla" : "Silla", pos, giro);
        var tapiz = oficina ? negro : cuero;
        Cilindro(g, "Columna", new(0, .22f, 0), .05f, .42f, grisOscuro);
        if (oficina)
            for (int i = 0; i < 5; i++) Caja(g, "Pata", new(0, .03f, 0), new(.05f, .04f, .56f), grisOscuro, i * 72);
        else
            Cilindro(g, "Base", new(0, .02f, 0), .45f, .04f, dorado);
        Caja(g, "Asiento", new(0, .46f, 0), new(.5f, .08f, .48f), tapiz);
        Caja(g, "Respaldo", new(0, .8f, -.23f), new(.48f, oficina ? .6f : .5f, .07f), tapiz);
        if (!oficina) Caja(g, "Remate", new(0, 1.06f, -.23f), new(.5f, .03f, .08f), dorado);
    }

    static void Sofa(Transform p, Vector3 pos, float giro, float largo)
    {
        var g = Pieza(p, "# Sofá", pos, giro);
        Caja(g, "Base", new(0, .2f, 0), new(largo, .3f, .85f), cuero);
        Caja(g, "Respaldo", new(0, .62f, -.33f), new(largo, .58f, .2f), cuero);
        foreach (int s in Lados) Caja(g, "Brazo", new(s * (largo * .5f - .09f), .48f, 0), new(.18f, .3f, .85f), cuero);
        int n = largo > 1.6f ? 3 : 2;
        float w = (largo - .36f) / n;
        for (int i = 0; i < n; i++)
        {
            float x = -largo * .5f + .18f + w * (i + .5f);
            Caja(g, "Cojín", new(x, .41f, .05f), new(w - .03f, .12f, .64f), cuero);
            Caja(g, "Cojín de respaldo", new(x, .68f, -.2f), new(w - .05f, .36f, .14f), cuero, 0);
        }
        foreach (int s in Lados) foreach (int f in Lados)
                Cilindro(g, "Pata", new(s * (largo * .5f - .08f), .025f, f * .35f), .05f, .05f, dorado);
        Prefab(g, JS + "props/SM_pillow Variant.prefab", new(-largo * .5f + .45f, .47f, -.08f), 20 + J(10), .7f, false)
            ?.transform.Rotate(70, 0, 0, Space.Self);
    }

    static void Sillon(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "# Sillón", pos, giro);
        Caja(g, "Base", new(0, .22f, 0), new(.85f, .3f, .8f), cuero);
        Caja(g, "Cojín", new(0, .42f, .05f), new(.55f, .12f, .62f), cuero);
        Caja(g, "Respaldo", new(0, .66f, -.32f), new(.85f, .6f, .18f), cuero);
        foreach (int s in Lados) Caja(g, "Brazo", new(s * .35f, .5f, 0), new(.15f, .28f, .8f), cuero);
        foreach (int s in Lados) foreach (int f in Lados)
                Cilindro(g, "Pata", new(s * .36f, .03f, f * .32f), .05f, .06f, dorado);
    }

    static void MesaBaja(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "Mesa baja", pos, giro);
        Caja(g, "Tablero", new(0, .42f, 0), new(1.15f, .05f, .6f), marmolOscuro);
        Caja(g, "Marco", new(0, .39f, 0), new(1.18f, .03f, .63f), dorado);
        foreach (int s in Lados) Caja(g, "Pie", new(s * .5f, .19f, 0), new(.05f, .38f, .5f), dorado);
        Caja(g, "Revista", new(-.25f, .452f, J(.05f)), new(.21f, .01f, .28f), lienzoB, 15 + J(10));
        Caja(g, "Revista", new(-.22f, .462f, .04f), new(.21f, .01f, .28f), carpetaAzul, -10 + J(10));
        Prefab(g, JS + "props/SM_orb Variant.prefab", new(.3f, .445f, 0), 0, 1.2f, false);
    }

    static void Planta(Transform p, Vector3 pos, bool grande, float escala = 1)
    {
        var g = Pieza(p, "Planta", pos, J(180));
        var a = Prefab(g, SP + (grande ? "Natures/Natures_Pot Bush_big.prefab" : "Natures/Natures_Pot Bush_small.prefab"),
            Vector3.zero, 0, 1, false);
        if (a == null) return;
        // Ajusta la altura real del prefab a la deseada
        var b = Limites(a);
        float objetivo = (grande ? 1.35f : .75f) * escala * (1 + J(.08f));
        if (b.size.y > .01f) a.transform.localScale *= objetivo / b.size.y;
        b = Limites(a);
        a.transform.position += Vector3.up * (g.position.y - b.min.y);
    }

    static void LamparaMesa(Transform p, Vector3 pos)
    {
        var g = Pieza(p, "Lámpara de mesa", pos, J(30));
        Cilindro(g, "Base", new(0, .015f, 0), .14f, .03f, dorado);
        Cilindro(g, "Vástago", new(0, .2f, 0), .02f, .36f, dorado);
        Cilindro(g, "Pantalla", new(0, .42f, 0), .26f, .18f, carpetaVerde);
        Cilindro(g, "Bombilla", new(0, .34f, 0), .12f, .02f, luzCalida);
    }

    static void LamparaDePie(Transform p, Vector3 pos)
    {
        var g = Pieza(p, "Lámpara de pie", pos, 0);
        Cilindro(g, "Base", new(0, .02f, 0), .32f, .04f, grisOscuro);
        Cilindro(g, "Vástago", new(0, .8f, 0), .03f, 1.56f, dorado);
        Cilindro(g, "Pantalla", new(0, 1.6f, 0), .42f, .3f, crema);
        Cilindro(g, "Bombilla", new(0, 1.48f, 0), .2f, .02f, luzCalida);
    }

    static void Colgante(Transform p, Vector3 techo, float caida, Material m)
    {
        var g = Pieza(p, "Lámpara colgante", techo, 0);
        Cilindro(g, "Cable", new(0, -caida * .5f, 0), .012f, caida, negro);
        Cilindro(g, "Tulipa", new(0, -caida - .08f, 0), .34f, .16f, m);
        Cilindro(g, "Difusor", new(0, -caida - .165f, 0), .28f, .01f, luzCalida);
    }

    static void Pantallon(Transform p, Vector3 techo)
    {
        var g = Pieza(p, "Pantalla industrial", techo, 0);
        foreach (int s in Lados) Cilindro(g, "Cable", new(s * .6f, -.3f, 0), .012f, .6f, negro);
        Caja(g, "Carcasa", new(0, -.62f, 0), new(1.6f, .06f, .34f), grisOscuro);
        Caja(g, "Difusor", new(0, -.655f, 0), new(1.5f, .01f, .26f), luzFria);
    }

    static void Arana(Transform p, Vector3 techo)
    {
        var g = Pieza(p, "Araña", techo, 0);
        Cilindro(g, "Florón", new(0, -.04f, 0), .4f, .08f, dorado);
        Cilindro(g, "Vástago", new(0, -.55f, 0), .03f, 1.0f, dorado);
        Cilindro(g, "Cuerpo", new(0, -1.12f, 0), .3f, .22f, dorado);
        Cilindro(g, "Aro", new(0, -1.1f, 0), 1.35f, .03f, dorado);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45 * Mathf.Deg2Rad;
            var q = new Vector3(Mathf.Cos(a) * .62f, -1.0f, Mathf.Sin(a) * .62f);
            Caja(g, "Brazo", new Vector3(q.x * .5f, -1.1f, q.z * .5f), new(.03f, .03f, .62f), dorado, -i * 45 + 90);
            Cilindro(g, "Portavelas", q + Vector3.down * .08f, .07f, .05f, dorado);
            Cilindro(g, "Vela", q + Vector3.up * .02f, .05f, .14f, blanco);
            Cilindro(g, "Llama", q + Vector3.up * .13f, .05f, .07f, luzCalida);
        }
        Cilindro(g, "Gota", new(0, -1.32f, 0), .14f, .2f, vidrio);
    }

    static void Cajero(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "# Cajero automático", pos, giro);
        Caja(g, "Cuerpo", new(0, .8f, .05f), new(.7f, 1.6f, .5f), grisOscuro);
        Caja(g, "Frente", new(0, 1.05f, -.21f), new(.62f, .5f, .04f), negro, 0);
        g.Find("Frente").localRotation = Quaternion.Euler(-15, 0, 0);
        Caja(g, "Pantalla", new(0, 1.16f, -.235f), new(.36f, .25f, .01f), pantalla, 0);
        g.Find("Pantalla").localRotation = Quaternion.Euler(-15, 0, 0);
        Caja(g, "Teclado", new(0, .86f, -.25f), new(.28f, .02f, .16f), acero, 0);
        Caja(g, "Ranura de tarjeta", new(.22f, 1.0f, -.2f), new(.1f, .02f, .02f), verdeLed);
        Caja(g, "Dispensador", new(0, .7f, -.2f), new(.34f, .04f, .02f), negro);
        Caja(g, "Visera", new(0, 1.5f, -.15f), new(.72f, .05f, .3f), madera);
        Caja(g, "Banda dorada", new(0, 1.58f, -.2f), new(.7f, .04f, .02f), dorado);
    }

    static void Expositor(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "Expositor de folletos", pos, giro);
        Caja(g, "Atril", new(0, .7f, .05f), new(.5f, 1.4f, .08f), madera);
        Caja(g, "Base", new(0, .02f, 0), new(.5f, .04f, .35f), grisOscuro);
        for (int i = 0; i < 3; i++)
        {
            Caja(g, "Bolsillo", new(0, .55f + i * .32f, -.02f), new(.44f, .14f, .06f), vidrio);
            for (int k = 0; k < 2; k++)
                Caja(g, "Folleto", new(-.1f + k * .2f, .62f + i * .32f, -.02f), new(.16f, .2f, .01f),
                    (i + k) % 3 == 0 ? carpetaAzul : (i + k) % 3 == 1 ? crema : carpetaVerde, J(4));
        }
    }

    static void Fuente(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "# Fuente de agua", pos, giro);
        Caja(g, "Cuerpo", new(0, .5f, 0), new(.34f, 1.0f, .34f), blanco);
        Caja(g, "Grifo", new(0, .85f, .18f), new(.12f, .06f, .04f), grisOscuro);
        Cilindro(g, "Garrafa", new(0, 1.2f, 0), .28f, .4f, vidrio);
        Cilindro(g, "Tapón", new(0, 1.42f, 0), .1f, .04f, carpetaAzul);
        Cilindro(g, "Vasos", new(.2f, .7f, 0), .07f, .2f, blanco);
    }

    static void Papelera(Transform p, Vector3 pos)
    {
        var g = Pieza(p, "Papelera", pos, J(180));
        Cilindro(g, "Cubo", new(0, .17f, 0), .28f, .34f, grisOscuro);
        Cilindro(g, "Aro", new(0, .34f, 0), .3f, .02f, dorado);
        if (azar.Next(2) == 0) Caja(g, "Papel arrugado", new(.03f, .33f, .02f), new(.07f, .06f, .07f), papel, J(40));
    }

    static void Turnos(Transform p, Vector3 pos, float giro)
    {
        // Dispensador de número de turno (frente hacia -Z local)
        var g = Pieza(p, "Dispensador de turnos", pos, giro);
        Cilindro(g, "Base", new(0, .02f, 0), .34f, .04f, grisOscuro);
        Cilindro(g, "Poste", new(0, .55f, 0), .06f, 1.05f, dorado);
        Caja(g, "Cabezal", new(0, 1.2f, 0), new(.3f, .32f, .18f), grisOscuro);
        Caja(g, "Visor", new(0, 1.27f, -.091f), new(.22f, .08f, .01f), pantallaVerde);
        Cilindro(g, "Pulsador", new(0, 1.14f, -.095f), .07f, .02f, rojoLed, new(90, 0, 0));
        Caja(g, "Tique", new(0, 1.07f, -.1f), new(.06f, .002f, .05f), papel, 0);
        Caja(g, "Cartel", new(0, 1.5f, 0), new(.32f, .16f, .02f), dorado);
        Texto(g, "COJA SU TURNO", new(0, 1.5f, -.012f), 0, .0045f, new Color(.1f, .07f, .03f));
    }

    static void Extintor(Transform p, Vector3 pos)
    {
        var g = Pieza(p, "Extintor", pos, 0);
        Cilindro(g, "Botella", new(0, .3f, 0), .16f, .56f, carpetaRoja);
        Cilindro(g, "Válvula", new(0, .62f, 0), .06f, .08f, negro);
        Caja(g, "Maneta", new(.04f, .67f, 0), new(.1f, .02f, .03f), negro);
        Caja(g, "Manguera", new(-.07f, .45f, 0), new(.02f, .3f, .02f), negro);
    }

    static void Poste(Transform p, Vector3 pos)
    {
        var g = Pieza(p, "Poste de cola", pos, 0);
        Cilindro(g, "Base", new(0, .02f, 0), .3f, .04f, dorado);
        Cilindro(g, "Poste", new(0, .47f, 0), .05f, .9f, dorado);
        Cilindro(g, "Remate", new(0, .94f, 0), .08f, .06f, dorado);
    }

    static void Banco(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "Banco de vestuario", pos, giro);
        Caja(g, "Asiento", new(0, .44f, 0), new(2.4f, .05f, .38f), maderaClara);
        foreach (int s in Lados) Caja(g, "Pie", new(s * 1.1f, .21f, 0), new(.05f, .42f, .34f), grisOscuro);
    }

    static void Cuadro(Transform p, Vector3 pos, float giro, float ancho, float alto, Material lienzo)
    {
        // Colgado en una pared; giro = hacia dónde mira el observador
        var g = Pieza(p, "Cuadro", pos, giro);
        Caja(g, "Marco", new(0, 0, .02f), new(ancho + .12f, alto + .12f, .04f), dorado);
        Caja(g, "Paspartú", new(0, 0, .0f), new(ancho, alto, .02f), crema);
        Caja(g, "Lienzo", new(0, 0, -.012f), new(ancho - .14f, alto - .14f, .01f), lienzo);
        // Composición abstracta low poly: horizonte y formas
        Caja(g, "Horizonte", new(0, -alto * .18f, -.018f), new(ancho - .14f, alto * .28f, .005f), lienzo == lienzoA ? lienzoB : lienzoA);
        Caja(g, "Forma", new(-ancho * .18f, alto * .08f, -.02f), new(ancho * .18f, ancho * .18f, .005f), dorado, 0)
            .localRotation = Quaternion.Euler(0, 0, 45);
        Caja(g, "Forma", new(ancho * .2f, -alto * .02f, -.021f), new(ancho * .3f, alto * .12f, .005f), lienzoC == lienzo ? lienzoA : lienzoC);
    }

    static void Reloj(Transform p, Vector3 pos, float giro, float diametro)
    {
        var g = Pieza(p, "Reloj de pared", pos, giro);
        Cilindro(g, "Aro", new(0, 0, .02f), diametro + .06f, .05f, dorado, new(90, 0, 0));
        Cilindro(g, "Esfera", new(0, 0, -.006f), diametro, .02f, blanco, new(90, 0, 0));
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30 * Mathf.Deg2Rad, r = diametro * .4f;
            Caja(g, "Marca", new(Mathf.Sin(a) * r, Mathf.Cos(a) * r, -.018f), new(.015f, i % 3 == 0 ? .06f : .03f, .005f), negro, 0)
                .localRotation = Quaternion.Euler(0, 0, -i * 30);
        }
        Caja(g, "Aguja horaria", new(0, 0, -.022f), new(.025f, diametro * .26f, .005f), negro, 0).localRotation = Quaternion.Euler(0, 0, -305);
        g.Find("Aguja horaria").localPosition = Quaternion.Euler(0, 0, -305) * new Vector3(0, diametro * .13f, -.022f);
        Caja(g, "Minutero", new(0, 0, -.025f), new(.018f, diametro * .38f, .005f), negro, 0).localRotation = Quaternion.Euler(0, 0, -60);
        g.Find("Minutero").localPosition = Quaternion.Euler(0, 0, -60) * new Vector3(0, diametro * .19f, -.025f);
    }

    static void Pantalla(Transform p, Vector3 pos, float giro, float ancho, float alto)
    {
        var g = Pieza(p, "Pantalla de reuniones", pos, giro);
        Caja(g, "Marco", new(0, 0, .02f), new(ancho, alto, .05f), negro);
        Caja(g, "Imagen", new(0, 0, -.007f), new(ancho - .06f, alto - .06f, .005f), pantalla);
        for (int i = 0; i < 5; i++)
        {
            float h = .15f + (i * 37 % 5) * .1f;
            Caja(g, "Barra", new(-ancho * .3f + i * .22f, -alto * .32f + h * .5f, -.012f), new(.13f, h, .005f), i == 4 ? dorado : pantallaVerde);
        }
    }

    static void CamaraDecorativa(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "Cámara de seguridad (decorativa)", pos, giro);
        Caja(g, "Soporte", new(0, .12f, -.12f), new(.05f, .24f, .05f), grisOscuro);
        var cuerpo = Caja(g, "Cuerpo", new(0, 0, 0), new(.16f, .14f, .34f), blanco);
        cuerpo.localRotation = Quaternion.Euler(22, 0, 0);
        Caja(g, "Lente", new(0, -.06f, .17f), new(.1f, .1f, .03f), negro).localRotation = Quaternion.Euler(22, 0, 0);
        Caja(g, "Piloto", new(.05f, .02f, .15f), new(.02f, .02f, .02f), rojoLed);
    }

    static void Alfombra(Transform p, Vector2 centro, Vector2 tam, Material m)
    {
        Caja(p, "Alfombra · ribete", new(centro.x, .006f, centro.y), new(tam.x, .012f, tam.y), dorado);
        Caja(p, "Alfombra", new(centro.x, .009f, centro.y), new(tam.x - .12f, .012f, tam.y - .12f), m);
        Caja(p, "Alfombra · cenefa", new(centro.x, .0095f, centro.y), new(tam.x - .4f, .012f, tam.y - .4f), m == alfombra ? marmolOscuro : crema);
        Caja(p, "Alfombra · campo", new(centro.x, .01f, centro.y), new(tam.x - .5f, .012f, tam.y - .5f), m);
    }

    static void Archivadores(Transform p, Vector3 pos, float giro, int n)
    {
        var g = Pieza(p, "Archivadores", pos, giro);
        Material[] colores = { carpetaAzul, carpetaRoja, carpetaVerde, grisOscuro };
        float x = 0;
        for (int i = 0; i < n; i++)
        {
            float a = .05f + J(.01f);
            Caja(g, "Archivador", new(x, .16f, 0), new(a, .32f, .26f), colores[azar.Next(colores.Length)], 0)
                .localRotation = Quaternion.Euler(0, 0, i == n - 1 ? -12 : J(2));
            Caja(g, "Etiqueta", new(x, .2f, -.131f), new(a * .7f, .06f, .002f), papel, 0);
            x += a + .005f;
        }
    }

    static void RellenarVitrina(Transform p, Vector3 pos)
    {
        // La vitrina SM_shelf pasa a guardar archivos, lingotes de muestra y cajas de documentos
        var g = Pieza(p, "Contenido de vitrina", pos, 90);
        float[] baldas = { .5f, 1.05f, 1.6f };
        for (int i = 0; i < baldas.Length; i++)
        {
            if (i == 0) Archivadores(g, new(-.2f, baldas[i], .02f), 0, 6);
            else if (i == 1)
            {
                for (int k = 0; k < 3; k++)
                    Prefab(g, JS + "props/SM_ingot Variant.prefab", new(-.12f + k * .1f, baldas[i], 0), 90 + J(5), 1, false);
                Prefab(g, JS + "props/SM_ingot Variant.prefab", new(-.07f, baldas[i] + .05f, 0), 90 + J(5), 1, false);
            }
            else
            {
                Prefab(g, JS + "props/SM_box Variant.prefab", new(-.12f, baldas[i], 0), J(20), 1.3f, false);
                Prefab(g, JS + "props/SM_crown Variant.prefab", new(.12f, baldas[i], 0), J(30), .7f, false);
            }
        }
    }

    static void Fajos(Transform p, Vector3 pos, int alto)
    {
        var g = Pieza(p, "Fajos de billetes", pos, J(20));
        string[] variantes = { "", "_1", "_2", "_3", "_4", "_5" };
        for (int i = 0; i < alto; i++)
            Prefab(g, JS + "props/SM_bundle_of_money" + variantes[azar.Next(variantes.Length)] + " Variant.prefab",
                new(J(.008f), i * .021f, J(.006f)), J(6) + (azar.Next(2) == 0 ? 0 : 180), 1, false);
    }

    static void Pale(Transform p, Vector3 pos, float giro)
    {
        var g = Pieza(p, "# Palé de billetes", pos, giro);
        Caja(g, "Palé", new(0, .07f, 0), new(1.2f, .14f, 1.0f), maderaClara);
        foreach (float z in new[] { -.4f, 0, .4f }) Caja(g, "Taco", new(0, .035f, z), new(1.2f, .07f, .12f), madera);
        float alto = .6f + (float)azar.NextDouble() * .4f;
        Caja(g, "Bloque de billetes", new(0, .14f + alto * .5f, 0), new(1.1f, alto, .9f), billete);
        for (float y = .2f; y < alto; y += .17f) Caja(g, "Faja", new(0, .14f + y, 0), new(1.11f, .03f, .91f), papel);
        for (float x = -.45f; x < .5f; x += .15f) Caja(g, "Canto de fajos", new(x, .14f + alto * .5f, -.452f), new(.012f, alto, .005f), papel);
        // Capa superior con fajos reales del pack
        for (int x = 0; x < 6; x++)
            for (int z = 0; z < 5; z++)
            {
                if (azar.Next(5) == 0) continue;
                Prefab(g, JS + "props/SM_bundle_of_money" + (x % 2 == 0 ? "" : "_2") + " Variant.prefab",
                    new(-.42f + x * .17f + J(.01f), .14f + alto + .01f + (azar.Next(4) == 0 ? .021f : 0), -.36f + z * .18f), 90 + J(5), 1, false);
            }
    }

    static void Pila(Transform p, Vector3 pos)
    {
        // Pirámide de lingotes del pack, en hiladas cruzadas
        var g = Pieza(p, "Pirámide de lingotes", pos, J(4));
        for (int capa = 0; capa < 4; capa++)
        {
            int n = 9 - capa * 2;
            bool cruzada = capa % 2 == 1;
            for (int k = 0; k < n; k++)
                for (int fila = 0; fila < 2; fila++)
                {
                    float a = (k - (n - 1) * .5f) * .1f, b = (fila - .5f) * .27f;
                    Prefab(g, JS + "props/SM_ingot Variant.prefab",
                        cruzada ? new(b * .9f, capa * .05f, a) : new(a, capa * .05f, b), (cruzada ? 90 : 0) + J(2), 1, false);
                }
        }
    }

    static void Lingotes(Transform p, Vector3 pos)
    {
        var g = Pieza(p, "# Estantería de lingotes", pos, 0);
        foreach (int s in Lados) foreach (int f in Lados)
                Caja(g, "Montante", new(s * .58f, .9f, f * .3f), new(.05f, 1.8f, .05f), grisOscuro);
        float[] baldas = { .45f, 1.15f };
        foreach (float y in baldas)
        {
            Caja(g, "Balda", new(0, y, 0), new(1.22f, .04f, .66f), acero);
            int[] filas = { 8, 7, 6 };
            for (int capa = 0; capa < filas.Length; capa++)
                for (int k = 0; k < filas[capa]; k++)
                    for (int fila = 0; fila < 2; fila++)
                        Prefab(g, JS + "props/SM_ingot Variant.prefab",
                            new(-.42f + capa * .05f + k * .12f, y + .02f + capa * .048f, -.14f + fila * .28f), J(2), 1.0f, false);
        }
        Caja(g, "Remate", new(0, 1.82f, 0), new(1.22f, .04f, .66f), acero);
    }

    // ───────────────────────────── Utilidades ─────────────────────────────

    static readonly int[] Lados = { -1, 1 };

    static float J(float a) => (float)(azar.NextDouble() * 2 - 1) * a;

    static Transform Grupo(Transform padre, string nombre)
    {
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        return g;
    }

    static Transform Pieza(Transform padre, string nombre, Vector3 pos, float giro)
    {
        var g = Grupo(padre, nombre);
        g.localPosition = pos;
        g.localRotation = Quaternion.Euler(0, giro, 0);
        return g;
    }

    static Transform Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material m, float giro = 0)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, giro, 0);
        go.transform.localScale = tam;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    static Transform Cilindro(Transform padre, string nombre, Vector3 pos, float diametro, float alto, Material m, Vector3? giro = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(giro ?? Vector3.zero);
        go.transform.localScale = new(diametro, alto * .5f, diametro);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    static GameObject Prefab(Transform padre, string ruta, Vector3 pos, float giro, float escala, bool colision)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (asset == null) { Debug.LogWarning("Banco: no existe el prefab " + ruta); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, padre);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, giro, 0) * asset.transform.localRotation;
        go.transform.localScale = asset.transform.localScale * escala;
        if (!colision)
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return go;
    }

    static void Solido(Transform padre, string nombre, Vector3 centro, Vector3 tam)
    {
        var go = new GameObject("Collider · " + nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = centro;
        go.AddComponent<BoxCollider>().size = tam;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Texto(Transform padre, string texto, Vector3 pos, float giro, float tam, Color color)
    {
        var go = new GameObject("Rótulo · " + texto.Replace('\n', ' '));
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, giro, 0);
        var tm = go.AddComponent<TextMesh>();
        tm.font = fuente;
        tm.text = texto;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 64;
        tm.characterSize = tam;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = rotulo != null ? rotulo : fuente.material;
    }

    static void Luz(Transform padre, string nombre, Vector3 pos, Color color, float rango, float intensidad, bool sombras = false)
    {
        var go = new GameObject("Luz · " + nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = rango;
        l.intensity = intensidad;
        l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        l.shadowStrength = .75f;
    }

    static void Foco(Transform padre, string nombre, Vector3 pos, Vector3 objetivo, Color color, float rango, float intensidad,
        float angulo, bool sombras = false)
    {
        var go = new GameObject("Foco · " + nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.LookRotation(objetivo - pos);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = color;
        l.range = rango;
        l.intensity = intensidad;
        l.spotAngle = angulo;
        l.innerSpotAngle = angulo * .55f;
        l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
    }

    // ───────────────────────────── Materiales ─────────────────────────────

    static void CrearMateriales()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Banco")) AssetDatabase.CreateFolder("Assets", "Banco");
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets/Banco", "Materiales");
        crema = Mat("Banco_Crema", new(.86f, .80f, .68f), .25f);
        blanco = Mat("Banco_Blanco", new(.95f, .93f, .89f), .3f);
        madera = Mat("Banco_Madera", new(.36f, .21f, .12f), .45f);
        maderaClara = Mat("Banco_MaderaClara", new(.6f, .42f, .26f), .35f);
        marmol = Mat("Banco_Marmol", new(.89f, .86f, .8f), .75f);
        marmolOscuro = Mat("Banco_MarmolOscuro", new(.16f, .16f, .17f), .8f);
        gris = Mat("Banco_Gris", new(.5f, .51f, .52f), .2f);
        grisOscuro = Mat("Banco_GrisOscuro", new(.17f, .18f, .2f), .4f);
        negro = Mat("Banco_Negro", new(.06f, .06f, .07f), .5f);
        dorado = Mat("Banco_Dorado", new(.85f, .64f, .28f), .7f, .85f);
        cuero = Mat("Banco_Cuero", new(.36f, .17f, .11f), .45f);
        alfombra = Mat("Banco_AlfombraGranate", new(.42f, .1f, .12f), .05f);
        alfombraAzul = Mat("Banco_AlfombraAzul", new(.12f, .18f, .3f), .05f);
        acero = Mat("Banco_Acero", new(.55f, .58f, .6f), .65f, .75f);
        pantalla = Mat("Banco_Pantalla", new(.12f, .28f, .42f), .9f, 0, new Color(.18f, .45f, .7f));
        pantallaVerde = Mat("Banco_PantallaVerde", new(.1f, .3f, .2f), .9f, 0, new Color(.2f, .7f, .45f));
        luzCalida = Mat("Banco_LuzCalida", new(1f, .9f, .7f), .2f, 0, new Color(2.2f, 1.75f, 1.1f));
        luzFria = Mat("Banco_LuzFria", new(.9f, .95f, 1f), .2f, 0, new Color(1.6f, 1.8f, 2.1f));
        papel = Mat("Banco_Papel", new(.96f, .95f, .9f), .1f);
        billete = Mat("Banco_Billetes", new(.55f, .62f, .48f), .15f);
        carpetaAzul = Mat("Banco_CarpetaAzul", new(.13f, .25f, .45f), .3f);
        carpetaRoja = Mat("Banco_CarpetaRoja", new(.5f, .13f, .12f), .3f);
        carpetaVerde = Mat("Banco_CarpetaVerde", new(.13f, .32f, .2f), .35f);
        amarillo = Mat("Banco_Amarillo", new(.95f, .76f, .15f), .3f);
        rojoLed = Mat("Banco_LedRojo", new(1, .15f, .12f), .5f, 0, new Color(2.5f, .3f, .25f));
        verdeLed = Mat("Banco_LedVerde", new(.2f, 1, .5f), .5f, 0, new Color(.4f, 2.2f, 1f));
        lienzoA = Mat("Banco_LienzoA", new(.18f, .3f, .36f), .1f);
        lienzoB = Mat("Banco_LienzoB", new(.78f, .55f, .36f), .1f);
        lienzoC = Mat("Banco_LienzoC", new(.27f, .38f, .26f), .1f);
        // Vidrio: copia del cristal del Jewelry Shop (ya configurado como transparente en URP), más claro
        string rutaVidrio = CarpetaMateriales + "/Banco_Vidrio.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(rutaVidrio) == null)
            AssetDatabase.CopyAsset("Assets/jewelry_shop/Materials/glass.mat", rutaVidrio);
        vidrio = AssetDatabase.LoadAssetAtPath<Material>(rutaVidrio);
        vidrio.SetColor("_BaseColor", new Color(.78f, .9f, .94f, .18f));
        vidrio.SetFloat("_Smoothness", .95f);
        EditorUtility.SetDirty(vidrio);
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rotulo = null;
        var shader = Resources.Load<Shader>("RotuloConProfundidad");
        if (shader != null)
        {
            string ruta = CarpetaMateriales + "/Banco_Rotulo.mat";
            rotulo = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (rotulo == null) { rotulo = new Material(shader); AssetDatabase.CreateAsset(rotulo, ruta); }
            rotulo.mainTexture = fuente.material.mainTexture;
            EditorUtility.SetDirty(rotulo);
        }
        AssetDatabase.SaveAssets();
    }

    static Material Mat(string nombre, Color color, float suavidad, float metalico = 0, Color? emision = null)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suavidad);
        m.SetFloat("_Metallic", metalico);
        if (emision.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else m.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);
        return m;
    }
}
