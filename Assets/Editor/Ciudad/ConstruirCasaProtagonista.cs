using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Edificios/Construir casa del protagonista
// Construye a mano el interior de la casa donde aparece el jugador (Building_CasaProtagonista) y lo deja guardado
// en la escena, debajo de la casa (como el resto de interiores, 100 m por debajo). Se entra andando por la puerta real.
// La cama queda enlazada con LocalesCiudad: ahí se duerme, se guarda la partida y se despierta.
//
// Coordenadas: el origen del interior es el centro de la puerta de la calle; X hacia la derecha (mirando
// la casa desde dentro coincide con el +X del mundo) y Z hacia el fondo de la casa.
//
// PLANTA BAJA                                   PLANTA ALTA
//  z=10.8 ┌───────────┬──────────────┬───────┐   ┌──────────────────────────────────┐
//         │ (bajo la  │   Cocina y   │ Aseo y│   │ rellano     pasillo con fotos    │
//         │  escalera)│   comedor    │lavadero   ├───────────┬─────────┬────────────┤ z=8.84
//    z=6  │  escalera ├──── paso ────┴─puerta┤   │           │ Cuarto  │   Baño     │
//         │  ↑        │    Salón     │Despacho   │ Dormitorio│ de los  │ familiar   │
//         │ Recibidor │              │       │   │ principal │ niños   │            │
//    z=0  └────[puerta de la calle]──┴───────┘   └───────────┴─────────┴────────────┘
//        x=-3       x=-1.6          x=8.35  x=12.2
public static class ConstruirCasaProtagonista
{
    public const string NombreCasa = "Building_CasaProtagonista";
    const string NombreInterior = "Interior · Casa del protagonista";
    const string NombreEntrada = "Entrada (visitable)";
    // Centro de la puerta pintada en la fachada (medido en la malla) y su escalón
    static readonly Vector3 PuertaMundo = new Vector3(194.15f, .16f, 279.43f);

    const float L = -3.0f, R = 12.2f, D = 10.8f, Alto = InteriorEdificio.AltoPlanta;
    const float XEscalera = -1.6f, InicioEscalera = 2.8f, Huella = .28f;
    const int Peldaños = 18;
    const float ZSalon = 6.0f, XDespacho = 8.35f, ZPasillo = 8.84f;
    const float XNiños = 4.6f, XBaño = 8.6f;

    static Transform baja, alta;
    static System.Random azar;
    static EstiloInterior estilo;
    static Material cristal;

    static readonly Color ParedSalon = new Color(.93f, .86f, .74f);
    static readonly Color ParedCocina = new Color(.95f, .93f, .85f);
    static readonly Color ParedDormitorio = new Color(.74f, .8f, .72f);
    static readonly Color ParedNiños = new Color(.96f, .9f, .68f);
    static readonly Color ParedDespacho = new Color(.7f, .78f, .84f);
    static readonly Color Madera = new Color(.42f, .27f, .16f);
    static readonly Color MaderaClara = new Color(.72f, .56f, .38f);
    static readonly Color Blanco = new Color(.95f, .95f, .93f);

    [MenuItem("Tools/Edificios/Construir casa del protagonista")]
    public static void Construir()
    {
        PrepararInteriores.CargarCatalogo();
        GameObject casa = GameObject.Find(NombreCasa);
        if (casa == null)
        {
            Debug.LogWarning("No se encuentra " + NombreCasa);
            return;
        }
        Quitar(casa.transform);

        azar = new System.Random(1985);
        estilo = EstiloInterior.Crear(EstiloVivienda.Familiar);
        estilo.colorLuz = new Color(1f, .8f, .6f);
        estilo.intensidadLuz = 1.5f;
        estilo.detalle = 1f;
        estilo.colorCortinas = new Color(.78f, .66f, .5f);
        cristal = Decorado.Brillo(new Color(.62f, .78f, .92f), 1.3f);   // material propio (no es un asset): cambia con la hora

        Transform raiz = new GameObject(NombreInterior).transform;
        raiz.SetParent(casa.transform, true);
        raiz.SetPositionAndRotation(new Vector3(PuertaMundo.x, InteriorEdificio.Profundidad, PuertaMundo.z - .07f), Quaternion.identity);
        baja = Grupo(raiz, "Planta baja", 0f);
        alta = Grupo(raiz, "Planta alta", Alto);

        Estructura();
        Escalera();
        Recibidor();
        Salon();
        Despacho();
        Cocina();
        Aseo();
        DormitorioPrincipal();
        CuartoNiños();
        BañoFamiliar();
        Pasillo();

        EdificioVisitable datos = Entrada(casa.transform, raiz);
        EnlazarCama(raiz);
        Undo.RegisterCreatedObjectUndo(raiz.gameObject, "Casa del protagonista");
        EditorSceneManager.MarkSceneDirty(casa.scene);
        Debug.Log("Casa del protagonista construida: " + raiz.GetComponentsInChildren<Transform>().Length + " objetos, "
            + raiz.GetComponentsInChildren<Light>().Length + " luces. Entrada: " + datos.umbral.position);
    }

    static void Quitar(Transform casa)
    {
        Transform viejo = casa.Find(NombreInterior);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        Transform entrada = casa.Find(NombreEntrada);
        if (entrada != null) Object.DestroyImmediate(entrada.gameObject);
        EdificioVisitable datos = casa.GetComponent<EdificioVisitable>();
        if (datos != null) Object.DestroyImmediate(datos);
    }

    static Transform Grupo(Transform padre, string nombre, float y)
    {
        Transform g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        g.localPosition = new Vector3(0, y, 0);
        return g;
    }

    // ───────────────────────────── Estructura ─────────────────────────────

    static void Estructura()
    {
        Color techo = new Color(.95f, .94f, .91f);
        float finEscalera = InicioEscalera + Huella * Peldaños;

        // Planta baja: forjado, fachada con la puerta, muros exteriores y tabiques
        Caja(baja, "Forjado", new Vector3((L + R) * .5f, -.1f, D * .5f), new Vector3(R - L, .2f, D), new Color(.4f, .36f, .3f), true);
        Muro(baja, new Vector3(L - .2f, 0, -.1f), new Vector3(R + .2f, 0, -.1f), Alto, .2f, ParedSalon, new[] { 0f }, new[] { InteriorEdificio.AnchoPuerta });
        Muro(baja, new Vector3(L - .1f, 0, 0), new Vector3(L - .1f, 0, D), Alto, .2f, ParedSalon, null, null);
        Muro(baja, new Vector3(R + .1f, 0, 0), new Vector3(R + .1f, 0, D), Alto, .2f, ParedSalon, null, null);
        Muro(baja, new Vector3(L - .2f, 0, D + .1f), new Vector3(R + .2f, 0, D + .1f), Alto, .2f, ParedCocina, null, null);
        // Salón | cocina: paso ancho a la cocina y puerta del aseo
        Muro(baja, new Vector3(XEscalera, 0, ZSalon), new Vector3(R, 0, ZSalon), 3.4f, .12f, ParedSalon, new[] { 2.2f, 10.3f }, new[] { 2.0f, InteriorEdificio.AnchoPuerta });
        Muro(baja, new Vector3(XDespacho, 0, 0), new Vector3(XDespacho, 0, ZSalon), 3.4f, .12f, ParedSalon, new[] { 4.5f }, new[] { InteriorEdificio.AnchoPuerta });
        Muro(baja, new Vector3(XDespacho, 0, ZSalon), new Vector3(XDespacho, 0, D), 3.4f, .12f, ParedCocina, null, null);
        Muro(baja, new Vector3(XEscalera, 0, ZSalon), new Vector3(XEscalera, 0, D), 3.4f, .12f, ParedCocina, null, null);
        Caja(baja, "Techo de planta baja", new Vector3((L + R) * .5f, 3.42f, D * .5f), new Vector3(R - L, .04f, D), techo, false).localScale = new Vector3(R - L, .04f, D);

        // Planta alta: forjado con el hueco de la escalera
        Caja(alta, "Forjado", new Vector3((XEscalera + R) * .5f, -.1f, D * .5f), new Vector3(R - XEscalera, .2f, D), techo, true);
        Caja(alta, "Forjado", new Vector3((L + XEscalera) * .5f, -.1f, InicioEscalera * .5f), new Vector3(XEscalera - L, .2f, InicioEscalera), techo, true);
        Caja(alta, "Forjado", new Vector3((L + XEscalera) * .5f, -.1f, (finEscalera + D) * .5f), new Vector3(XEscalera - L, .2f, D - finEscalera), techo, true);
        Caja(alta, "Techo", new Vector3((L + R) * .5f, 3.35f, D * .5f), new Vector3(R - L, .1f, D), techo, false);
        Muro(alta, new Vector3(L - .2f, 0, -.1f), new Vector3(R + .2f, 0, -.1f), 3.4f, .2f, ParedDormitorio, null, null);
        Muro(alta, new Vector3(L - .1f, 0, 0), new Vector3(L - .1f, 0, D), 3.4f, .2f, ParedSalon, null, null);
        Muro(alta, new Vector3(R + .1f, 0, 0), new Vector3(R + .1f, 0, D), 3.4f, .2f, ParedSalon, null, null);
        Muro(alta, new Vector3(L - .2f, 0, D + .1f), new Vector3(R + .2f, 0, D + .1f), 3.4f, .2f, ParedSalon, null, null);
        // Pasillo | habitaciones (una puerta por habitación)
        Muro(alta, new Vector3(XEscalera, 0, ZPasillo), new Vector3(R, 0, ZPasillo), 3.4f, .12f, ParedSalon,
            new[] { 3.4f, 6.6f, 10.4f }, new[] { InteriorEdificio.AnchoPuerta, InteriorEdificio.AnchoPuerta, InteriorEdificio.AnchoPuerta });
        Muro(alta, new Vector3(XEscalera, 0, 0), new Vector3(XEscalera, 0, ZPasillo), 3.4f, .12f, ParedDormitorio, null, null);
        Muro(alta, new Vector3(XNiños, 0, 0), new Vector3(XNiños, 0, ZPasillo), 3.4f, .12f, ParedNiños, null, null);
        Muro(alta, new Vector3(XBaño, 0, 0), new Vector3(XBaño, 0, ZPasillo), 3.4f, .12f, ParedNiños, null, null);
        // Barandilla del hueco de la escalera, del lado del rellano delantero
        Caja(alta, "Barandilla", new Vector3((L + XEscalera) * .5f, .95f, InicioEscalera - .03f), new Vector3(XEscalera - L, .06f, .06f), Madera, false);
        Caja(alta, "Protección", new Vector3((L + XEscalera) * .5f, .5f, InicioEscalera - .03f), new Vector3(XEscalera - L, 1f, .04f), Decorado.MaterialDe("(Mat)Glass"), true);

        // Puertas interiores (todas del mismo tamaño, con paso de sobra para el jugador)
        GameObject puerta = PrepararPuertas.Prefab("Puerta_Interior");
        GameObject puertaMadera = PrepararPuertas.Prefab("Puerta_Casa");
        InteriorEdificio.PuertaDePaso(baja, puertaMadera, new Vector3(XDespacho, 0, 4.5f), Vector3.left, true, false).name = "Puerta del despacho";
        InteriorEdificio.PuertaDePaso(baja, puerta, new Vector3(10.3f, 0, ZSalon), Vector3.back, false, false).name = "Puerta del aseo";
        InteriorEdificio.PuertaDePaso(alta, puertaMadera, new Vector3(3.4f, 0, ZPasillo), Vector3.forward, true, false).name = "Puerta del dormitorio";
        InteriorEdificio.PuertaDePaso(alta, puerta, new Vector3(6.6f, 0, ZPasillo), Vector3.forward, true, false).name = "Puerta del cuarto de los niños";
        InteriorEdificio.PuertaDePaso(alta, puerta, new Vector3(10.4f, 0, ZPasillo), Vector3.forward, false, false).name = "Puerta del baño";

        // Puerta de la calle por dentro (la abre GestorEdificios al acercarse)
        PuertaInteractiva calle = InteriorEdificio.PuertaDePaso(baja, puertaMadera, new Vector3(0, 0, -.07f), Vector3.back, false, false);
        calle.name = "Puerta de la calle";
        calle.soloPorCodigo = true;
        Caja(baja, "Exterior tras la puerta", new Vector3(0, 1.2f, -.5f), new Vector3(1.6f, 2.4f, .05f), new Color(.55f, .7f, .85f), false);

        // Umbrales de madera en los pasos entre estancias
        Caja(baja, "Umbral", new Vector3(2.2f, .012f, ZSalon), new Vector3(2.0f, .024f, .16f), Madera, false);
        Caja(baja, "Umbral", new Vector3(10.3f, .012f, ZSalon), new Vector3(1.3f, .024f, .16f), Madera, false);
        Caja(baja, "Umbral", new Vector3(XDespacho, .012f, 4.5f), new Vector3(.16f, .024f, 1.3f), Madera, false);
        Caja(alta, "Umbral", new Vector3(3.4f, .012f, ZPasillo), new Vector3(1.3f, .024f, .16f), Madera, false);
        Caja(alta, "Umbral", new Vector3(6.6f, .012f, ZPasillo), new Vector3(1.3f, .024f, .16f), Madera, false);
        Caja(alta, "Umbral", new Vector3(10.4f, .012f, ZPasillo), new Vector3(1.3f, .024f, .16f), Madera, false);
    }

    static void Escalera()
    {
        // Escalera de madera junto a la pared izquierda: 18 peldaños de 20 cm de alto y 28 cm de huella
        float tabica = Alto / Peldaños;
        float x = (L + XEscalera) * .5f;
        for (int i = 0; i < Peldaños; i++)
        {
            Caja(baja, "Peldaño", new Vector3(x, tabica * (i + .5f), InicioEscalera + Huella * (i + .5f)), new Vector3(XEscalera - L - .04f, tabica, Huella), MaderaClara, true);
            Caja(baja, "Bocel", new Vector3(x, tabica * (i + 1) - .01f, InicioEscalera + Huella * i + .01f), new Vector3(XEscalera - L - .02f, .025f, .05f), Madera, false);
        }
        float finEscalera = InicioEscalera + Huella * Peldaños;
        // Zanca y barandilla del lado del salón (hasta el tabique de la cocina)
        Caja(baja, "Zanca", new Vector3(XEscalera + .03f, Alto * .5f - .2f, (InicioEscalera + finEscalera) * .5f), new Vector3(.06f, .4f, finEscalera - InicioEscalera), Madera, false)
            .localRotation = Quaternion.Euler(-Mathf.Atan2(Alto, finEscalera - InicioEscalera) * Mathf.Rad2Deg, 0, 0);
        for (float z = InicioEscalera + .9f; z < ZSalon - .1f; z += .32f)
        {
            float y = (z - InicioEscalera) / (finEscalera - InicioEscalera) * Alto;
            Caja(baja, "Barrote", new Vector3(XEscalera + .03f, y + .48f, z), new Vector3(.035f, .95f, .035f), Blanco, true);
        }
        Transform pasamanos = Caja(baja, "Pasamanos", new Vector3(XEscalera + .03f, (InicioEscalera + .9f + ZSalon) * .5f / (finEscalera - InicioEscalera) * Alto, (InicioEscalera + .9f + ZSalon) * .5f),
            new Vector3(.07f, .06f, (ZSalon - InicioEscalera - .9f) * 1.25f), Madera, false);
        pasamanos.localPosition = new Vector3(XEscalera + .03f, ((InicioEscalera + .9f + ZSalon) * .5f - InicioEscalera) / (finEscalera - InicioEscalera) * Alto + .97f, (InicioEscalera + .9f + ZSalon) * .5f);
        pasamanos.localRotation = Quaternion.Euler(-Mathf.Atan2(Alto, finEscalera - InicioEscalera) * Mathf.Rad2Deg, 0, 0);
        // Cuadros subiendo la escalera
        Material[] fotos = { Decorado.MaterialDe("Foto_Familia"), Decorado.MaterialDe("Cuadro_Paisaje"), Decorado.MaterialDe("Foto_Pareja") };
        for (int i = 0; i < 3; i++)
        {
            float z = InicioEscalera + 1.2f + i * 1.3f;
            float y = (z - InicioEscalera) / (finEscalera - InicioEscalera) * Alto + 1.6f;
            Decorado.Cuadro(baja, new Vector3(L + .02f, y, z), Vector3.right, new Vector2(.42f, .32f), fotos[i], Madera);
        }
        Luz(baja, new Vector3(x, Alto + 2.4f, finEscalera - 1f), true, 1.1f, 5f);
    }

    // ───────────────────────────── Planta baja ─────────────────────────────

    static void Recibidor()
    {
        Habitacion h = new Habitacion(baja, "Recibidor", L, XEscalera + 3.3f, 0, InicioEscalera - .05f, estilo, azar);
        h.alturaTecho = 3.4f;
        h.ReservarPuerta(Vector3.zero);
        h.Suelo("Suelo_ParquetMiel", 1.6f);
        Rodapies(baja, L, 1.6f, 0, InicioEscalera, ParedSalon);
        // Perchero con los abrigos de toda la familia (dos de adulto y dos pequeños)
        Decorado.EnPared("CoatHanger", baja, new Vector3(-1.9f, 0, 0), Vector3.forward, 1.85f);
        Color[] abrigos = { new Color(.22f, .25f, .32f), new Color(.6f, .2f, .2f), new Color(.95f, .7f, .2f), new Color(.25f, .55f, .35f) };
        float[] largos = { 1.0f, .95f, .6f, .55f };
        for (int i = 0; i < 4; i++)
            Caja(baja, "Abrigo colgado", new Vector3(-2.35f + i * .3f, 1.8f - largos[i] * .5f, .09f), new Vector3(.26f, largos[i], .12f), abrigos[i], false);
        Decorado.Esfera(baja, "Gorro de lana", new Vector3(-1.45f, 1.92f, .1f), new Vector3(.18f, .14f, .18f), new Color(.85f, .3f, .35f));
        // Mochila del colegio en el suelo
        Caja(baja, "Mochila del colegio", new Vector3(-2.5f, .2f, .9f), new Vector3(.32f, .4f, .2f), new Color(.2f, .45f, .8f), false);
        Caja(baja, "Bolsillo", new Vector3(-2.5f, .14f, 1.01f), new Vector3(.24f, .16f, .04f), new Color(.95f, .8f, .2f), false);
        // Zapatero con zapatos de adulto y de niño
        Transform zapatero = h.Poner("ShoeRack", 2, 1.4f);
        if (zapatero == null) zapatero = h.PonerDondeQuepa("ShoeRack", 2);
        Zapatos(new Vector3(L + .45f, 0, 2.25f));
        // Paragüero
        Decorado.Cilindro(baja, "Paragüero", new Vector3(-1.8f, .3f, .3f), .25f, .6f, new Color(.3f, .3f, .32f));
        Caja(baja, "Paraguas", new Vector3(-1.78f, .7f, .3f), new Vector3(.04f, .8f, .04f), new Color(.1f, .1f, .12f), false).localRotation = Quaternion.Euler(0, 0, 8);
        Caja(baja, "Paraguas", new Vector3(-1.84f, .68f, .32f), new Vector3(.04f, .75f, .04f), new Color(.7f, .15f, .2f), false).localRotation = Quaternion.Euler(6, 0, -5);
        // Felpudo
        Caja(baja, "Felpudo", new Vector3(0, .02f, .65f), new Vector3(1.3f, .025f, .8f), new Color(.35f, .25f, .15f), false);
        h.LamparaTecho(new Vector3(-.6f, 0, 1.3f), true, "CeilingLight");
    }

    static void Zapatos(Vector3 punto)
    {
        Color[] colores = { new Color(.15f, .12f, .1f), new Color(.5f, .3f, .2f), new Color(.9f, .3f, .4f), new Color(.2f, .4f, .8f) };
        float[] tamaños = { .3f, .28f, .19f, .2f };
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = punto + new Vector3(.08f, .05f, -.6f + i * .32f);
            Caja(baja, "Zapato", p + Vector3.left * .06f, new Vector3(tamaños[i], .09f, .1f), colores[i], false);
            Caja(baja, "Zapato", p + Vector3.right * .06f + Vector3.forward * .11f, new Vector3(tamaños[i], .09f, .1f), colores[i], false);
        }
    }

    static void Salon()
    {
        float x0 = XEscalera + .06f;
        Habitacion h = new Habitacion(baja, "Salón", x0, XDespacho - .06f, InicioEscalera - .05f, ZSalon - .06f, estilo, azar);
        h.alturaTecho = 3.4f;
        h.ReservarPuerta(new Vector3(2.2f, 0, ZSalon - .06f));
        h.ReservarPuerta(new Vector3(XDespacho - .06f, 0, 4.5f));
        h.Reservar(new Bounds(new Vector3(0, 1, 1.5f), new Vector3(2.2f, 2, 3f)));   // paso desde la puerta
        // El suelo del salón empieza en la fachada (el recibidor y el salón están abiertos)
        Decorado.Plano(baja, "Suelo · Salón", new Vector3((1.6f + XDespacho) * .5f, .005f, ZSalon * .5f), new Vector2(XDespacho - 1.6f, ZSalon), Vector3.up, Decorado.MaterialDe("Suelo_ParquetMiel"), 1.6f);
        Decorado.Plano(baja, "Suelo · Escalera", new Vector3((XEscalera + 1.6f) * .5f, .005f, (InicioEscalera + ZSalon) * .5f), new Vector2(1.6f - XEscalera, ZSalon - InicioEscalera), Vector3.up, Decorado.MaterialDe("Suelo_ParquetMiel"), 1.6f);
        Rodapies(baja, 1.6f, XDespacho, 0, ZSalon, ParedSalon);

        // Ventanal delantero con cortinas
        Ventana(baja, new Vector3(4.9f, 0, 0), Vector3.forward, 2.4f);
        Cortinas(baja, new Vector3(4.9f, 0, 0), Vector3.forward, 2.4f);

        // Zona de estar: la tele en la pared del despacho y el sofá mirándola
        Transform tele = Decorado.ContraPared("MediaConsole", baja, new Vector3(XDespacho - .06f, 0, 2.2f), Vector3.left);
        Transform sofa = Decorado.Mueble("Sofa", baja, new Vector3(3.35f, 0, 2.2f), Vector3.right);
        // Manta doblada sobre el brazo del sofá y cojines
        Caja(baja, "Manta", new Vector3(3.3f, .62f, 3.25f), new Vector3(.6f, .06f, .45f), new Color(.75f, .35f, .25f), false);
        Caja(baja, "Cojín", new Vector3(3.15f, .72f, 1.5f), new Vector3(.12f, .38f, .38f), new Color(.85f, .75f, .45f), false).localRotation = Quaternion.Euler(0, 0, -15);
        Caja(baja, "Cojín", new Vector3(3.15f, .72f, 2.8f), new Vector3(.12f, .38f, .38f), new Color(.45f, .6f, .7f), false).localRotation = Quaternion.Euler(0, 0, -15);
        h.Alfombra(new Vector3(5.35f, 0, 2.3f), new Vector2(3.0f, 2.3f), "Alfombra_Persa");
        Transform mesa = Decorado.Mueble("CoffeTable", baja, new Vector3(5.2f, 0, 2.2f), Vector3.right);
        float alto = Decorado.AlturaEncima(mesa, baja, new Vector3(5.2f, 0, 2.2f));
        Decorado.Mueble("CoffeTable_smallPlant", baja, new Vector3(5.1f, alto, 1.75f), Vector3.right);
        Caja(baja, "Revista", new Vector3(5.3f, alto + .008f, 2.45f), new Vector3(.22f, .012f, .3f), new Color(.85f, .3f, .3f), false).localRotation = Quaternion.Euler(0, 12, 0);
        Caja(baja, "Revista", new Vector3(5.28f, alto + .02f, 2.5f), new Vector3(.22f, .012f, .3f), new Color(.3f, .55f, .8f), false).localRotation = Quaternion.Euler(0, -8, 0);
        Caja(baja, "Mando de la tele", new Vector3(5.0f, alto + .012f, 2.7f), new Vector3(.05f, .02f, .16f), new Color(.1f, .1f, .1f), false);
        Decorado.Cilindro(baja, "Taza de café", new Vector3(5.45f, alto + .05f, 1.95f), .08f, .1f, Blanco);
        // Cuadros sobre el sofá: fotos de familia
        Decorado.Cuadro(baja, new Vector3(XEscalera + .09f, 1.85f, 2.6f), Vector3.right, new Vector2(.5f, .38f), Decorado.MaterialDe("Foto_Familia"), Madera);
        Decorado.Cuadro(baja, new Vector3(XEscalera + .09f, 2.05f, 3.4f), Vector3.right, new Vector2(.32f, .42f), Decorado.MaterialDe("Dibujo_Infantil"), Blanco);

        // Rincón de lectura: sillón con lámpara de pie (aquí se descansa una hora) y estantería con libros
        Transform sillon = Decorado.Mueble("Chair1", baja, new Vector3(7.4f, 0, 4.9f), new Vector3(-1, 0, -1).normalized);
        sillon.name = "Sillón del protagonista";
        Decorado.Mueble("CornerLight", baja, new Vector3(7.85f, 0, 5.55f), Vector3.left);
        Luz(baja, new Vector3(7.85f, 1.7f, 5.5f), true, .9f, 3.5f);
        h.EstanteriaLibros(1, 5.6f);
        Decorado.Mueble("BedsideTable", baja, new Vector3(6.75f, 0, 5.5f), Vector3.back);
        Libro(new Vector3(6.75f, .27f, 5.5f), new Color(.2f, .3f, .5f));
        Decorado.Cilindro(baja, "Gafas", new Vector3(6.78f, .29f, 5.4f), .1f, .01f, new Color(.1f, .1f, .1f));

        // Cesta de juguetes y peluche junto a la tele
        Caja(baja, "Cesta de juguetes", new Vector3(XDespacho - .45f, .2f, .45f), new Vector3(.6f, .4f, .45f), new Color(.75f, .6f, .35f), true);
        Caja(baja, "Juguete", new Vector3(XDespacho - .55f, .45f, .45f), new Vector3(.14f, .14f, .14f), new Color(.9f, .2f, .2f), false);
        Decorado.Esfera(baja, "Pelota", new Vector3(XDespacho - .3f, .47f, .5f), Vector3.one * .18f, new Color(.2f, .5f, .95f));
        h.Peluche(new Vector3(6.4f, 0, .5f), new Vector3(-1, 0, 1).normalized);
        h.Planta(new Vector3(1.95f, 0, .45f));
        h.Planta(new Vector3(XDespacho - .45f, 0, 3.6f));
        // Luces: lámpara de techo cálida (con sombras suaves) y una lámpara de pie
        h.LamparaTecho(new Vector3(4.9f, 0, 2.6f), true, "RoomLight");
        Light principal = h.luces[h.luces.Count - 1];
        principal.shadows = LightShadows.Soft;
        principal.shadowStrength = .55f;
        principal.range = 9f;
        if (tele != null && sofa != null) { }
    }

    static void Despacho()
    {
        Habitacion h = new Habitacion(baja, "Despacho", XDespacho + .06f, R, 0, ZSalon - .06f, estilo, azar);
        h.alturaTecho = 3.4f;
        h.ReservarPuerta(new Vector3(XDespacho + .06f, 0, 4.5f));
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        Rodapies(baja, XDespacho, R, 0, ZSalon, ParedDespacho);
        PintarParedes(baja, XDespacho + .07f, R, 0, ZSalon, ParedDespacho);
        Ventana(baja, new Vector3((XDespacho + R) * .5f, 0, 0), Vector3.forward, 1.6f);
        Cortinas(baja, new Vector3((XDespacho + R) * .5f, 0, 0), Vector3.forward, 1.6f);
        Ventana(baja, new Vector3(R, 0, 2.6f), Vector3.left, 1.3f);

        // Escritorio bajo la ventana lateral con el portátil, papeles y facturas
        Transform mesa = h.Poner("Desk", 3, 2.6f);
        if (mesa != null)
        {
            Bounds e = Decorado.CajaLocal(mesa, baja);
            float alto = Decorado.AlturaEncima(mesa, baja, e.center);
            Vector3 c = new Vector3(e.center.x, alto, e.center.z);
            Decorado.Mueble("Chair1", baja, new Vector3(e.center.x - .75f, 0, e.center.z), Vector3.right);
            Caja(baja, "Portátil", c + new Vector3(.05f, .012f, 0), new Vector3(.24f, .02f, .34f), new Color(.2f, .2f, .22f), false);
            Caja(baja, "Pantalla del portátil", c + new Vector3(.17f, .13f, 0), new Vector3(.02f, .23f, .34f), Decorado.Brillo(new Color(.25f, .35f, .5f), .8f), false).localRotation = Quaternion.Euler(0, 0, -12);
            for (int i = 0; i < 4; i++)
                Caja(baja, "Papel", c + new Vector3(-.05f, .005f + i * .003f, -.45f + i * .03f), new Vector3(.21f, .003f, .29f), Blanco, false).localRotation = Quaternion.Euler(0, azar.Next(-12, 12), 0);
            Caja(baja, "Sobre de factura", c + new Vector3(-.1f, .02f, -.42f), new Vector3(.12f, .004f, .22f), new Color(.92f, .88f, .75f), false);
            Decorado.Mueble("DeskLight", baja, c + new Vector3(.15f, 0, .5f), Vector3.left);
            Luz(baja, c + new Vector3(0, .5f, .45f), true, .7f, 3f);
            Decorado.Cilindro(baja, "Taza de café", c + new Vector3(-.12f, .05f, .3f), .08f, .1f, new Color(.75f, .2f, .2f));
            Decorado.Cuadro(baja, c + new Vector3(-.02f, .09f, -.05f) + Vector3.forward * .55f, Vector3.left, new Vector2(.16f, .12f), Decorado.MaterialDe("Foto_Familia"), Madera);
        }
        // Estanterías llenas de libros y archivadores
        h.EstanteriaLibros(1, XDespacho + 1.4f);
        h.EstanteriaLibros(2, 1.4f);
        for (int i = 0; i < 4; i++)
            Caja(baja, "Archivador", new Vector3(R - .25f, .2f, 4.6f + i * .14f), new Vector3(.3f, .32f, .1f), i % 2 == 0 ? new Color(.2f, .3f, .55f) : new Color(.55f, .2f, .2f), false);
        // Tablón de corcho con notas y el calendario con un día marcado
        Caja(baja, "Tablón de corcho", new Vector3((XDespacho + R) * .5f + .6f, 1.75f, ZSalon - .08f), new Vector3(1.1f, .7f, .03f), new Color(.7f, .52f, .32f), false);
        Color[] notas = { new Color(1f, .95f, .45f), new Color(.6f, .9f, 1f), new Color(1f, .7f, .8f), Blanco, new Color(1f, .95f, .45f) };
        for (int i = 0; i < 5; i++)
            Caja(baja, "Nota", new Vector3((XDespacho + R) * .5f + .25f + i * .18f, 1.65f + (i % 2) * .2f, ZSalon - .1f), new Vector3(.12f, .12f, .005f), notas[i], false).localRotation = Quaternion.Euler(0, 0, azar.Next(-10, 10));
        Decorado.Cuadro(baja, new Vector3(XDespacho + .6f, 1.7f, ZSalon - .1f), Vector3.back, new Vector2(.36f, .48f), Decorado.MaterialDe("Calendario"), Blanco);
        h.PlantaEnEsquina();
        h.LamparaTecho(new Vector3((XDespacho + R) * .5f, 0, 3f), true, "CeilingLight");
    }

    static void Cocina()
    {
        Habitacion h = new Habitacion(baja, "Cocina", XEscalera + .06f, XDespacho - .06f, ZSalon + .06f, D, estilo, azar);
        h.alturaTecho = 3.4f;
        h.ReservarPuerta(new Vector3(2.2f, 0, ZSalon + .06f));
        h.Suelo("Suelo_BaldosaCocina", 1.2f);
        Rodapies(baja, XEscalera, XDespacho, ZSalon, D, ParedCocina);
        PintarParedes(baja, XEscalera + .07f, XDespacho - .07f, ZSalon + .07f, D, ParedCocina);
        h.Alicatado("Pared_Azulejo", 1.45f);
        Ventana(baja, new Vector3(3.0f, 0, D), Vector3.back, 1.3f);

        // Muebles a lo largo de la pared del fondo: frigorífico, encimeras, fregadero bajo la ventana y fuegos
        Transform nevera = h.Poner("Fridge", 1, -.5f);
        if (nevera == null) nevera = h.Poner("Fridge", 1, XEscalera + 1.0f);
        Transform fregadero = h.Poner("KitchenSink", 1, 3.0f);
        Transform fuegos = h.Poner("Stove", 1, 6.3f);
        Transform[] encimeras = { h.Poner("Storage1", 1, 1.45f), h.Poner("Storage2", 1, 4.55f), h.Poner("Storage1", 1, 5.3f), h.Poner("Storage2", 1, 7.4f) };
        // Campana sobre los fuegos y armarios altos
        if (fuegos != null)
        {
            Bounds f = Decorado.CajaLocal(fuegos, baja);
            Decorado.EnPared("SmokeVent", baja, new Vector3(f.center.x, 0, D), Vector3.back, 2.45f);
            float alto = Decorado.AlturaEncima(fuegos, baja, f.center);
            Decorado.Cilindro(baja, "Olla", new Vector3(f.center.x - .2f, alto + .1f, f.center.z), .28f, .2f, new Color(.3f, .3f, .32f));
            Decorado.Cilindro(baja, "Sartén", new Vector3(f.center.x + .22f, alto + .02f, f.center.z - .1f), .3f, .04f, new Color(.12f, .12f, .13f));
            Caja(baja, "Mango", new Vector3(f.center.x + .22f, alto + .03f, f.center.z - .38f), new Vector3(.04f, .03f, .25f), new Color(.12f, .12f, .13f), false);
        }
        Caja(baja, "Armarios altos", new Vector3(.3f, 2.35f, D - .2f), new Vector3(2.0f, .7f, .38f), new Color(.86f, .82f, .72f), false);
        Caja(baja, "Armarios altos", new Vector3(5.2f, 2.35f, D - .2f), new Vector3(1.4f, .7f, .38f), new Color(.86f, .82f, .72f), false);
        for (int i = 0; i < 5; i++)
            Caja(baja, "Tirador", new Vector3(-.5f + i * .4f + (i > 2 ? 3.2f : 0), 2.08f, D - .4f), new Vector3(.12f, .02f, .02f), new Color(.6f, .6f, .62f), false);

        // Cosas de una cocina que se usa a diario
        foreach (Transform encimera in encimeras)
        {
            if (encimera == null) continue;
            Bounds e = Decorado.CajaLocal(encimera, baja);
            float alto = Decorado.AlturaEncima(encimera, baja, e.center);
            Vector3 c = new Vector3(e.center.x, alto, e.center.z);
            if (encimera == encimeras[0])
            {
                // Cafetera, tostadora y tarros
                Caja(baja, "Cafetera", c + new Vector3(-.15f, .16f, 0), new Vector3(.18f, .32f, .22f), new Color(.15f, .15f, .16f), false);
                Decorado.Cilindro(baja, "Jarra", c + new Vector3(-.15f, .08f, -.12f), .12f, .16f, new Color(.4f, .45f, .5f));
                Caja(baja, "Tostadora", c + new Vector3(.2f, .09f, .05f), new Vector3(.25f, .18f, .14f), new Color(.8f, .8f, .82f), false);
            }
            else if (encimera == encimeras[1])
            {
                Caja(baja, "Tabla de cortar", c + new Vector3(0, .012f, -.05f), new Vector3(.38f, .02f, .26f), MaderaClara, false);
                Decorado.Esfera(baja, "Tomate", c + new Vector3(.08f, .05f, -.02f), Vector3.one * .07f, new Color(.85f, .15f, .1f));
                Caja(baja, "Cuchillo", c + new Vector3(-.08f, .028f, -.08f), new Vector3(.2f, .01f, .03f), new Color(.8f, .8f, .82f), false);
                Decorado.Mueble("Container1", baja, c + new Vector3(.1f, 0, .18f), Vector3.back);
                Decorado.Mueble("Container2", baja, c + new Vector3(-.15f, 0, .2f), Vector3.back);
            }
            else if (encimera == encimeras[2])
            {
                Decorado.Mueble("Container3", baja, c + new Vector3(0, 0, .12f), Vector3.back);
            }
            else
            {
                Caja(baja, "Microondas", c + new Vector3(0, .15f, .05f), new Vector3(.48f, .3f, .34f), new Color(.85f, .85f, .87f), false);
                Caja(baja, "Puerta del microondas", c + new Vector3(-.06f, .15f, -.13f), new Vector3(.3f, .22f, .01f), new Color(.1f, .1f, .12f), false);
            }
        }
        if (fregadero != null)
        {
            Bounds s = Decorado.CajaLocal(fregadero, baja);
            float alto = Decorado.AlturaEncima(fregadero, baja, s.center + new Vector3(.45f, 0, 0));
            for (int i = 0; i < 4; i++)
                Decorado.Cilindro(baja, "Plato para secar", new Vector3(s.center.x + .5f, alto + .01f + i * .018f, s.center.z), .24f, .016f, Blanco);
            Decorado.Cilindro(baja, "Vaso", new Vector3(s.center.x + .35f, alto + .06f, s.center.z + .15f), .07f, .12f, new Color(.8f, .9f, .95f));
            Decorado.Cilindro(baja, "Vaso infantil", new Vector3(s.center.x + .62f, alto + .05f, s.center.z + .16f), .07f, .1f, new Color(.95f, .5f, .2f));
        }
        if (nevera != null)
        {
            // Dibujo del hijo y notas sujetas con imanes en la puerta del frigorífico
            Bounds n = Decorado.CajaLocal(nevera, baja);
            Decorado.Cuadro(baja, new Vector3(n.center.x - .2f, 1.5f, n.min.z - .005f), Vector3.back, new Vector2(.3f, .22f), Decorado.MaterialDe("Dibujo_Infantil"), Blanco);
            Caja(baja, "Nota", new Vector3(n.center.x + .2f, 1.25f, n.min.z - .01f), new Vector3(.12f, .14f, .005f), new Color(1f, .95f, .45f), false);
            Decorado.Esfera(baja, "Imán", new Vector3(n.center.x + .2f, 1.33f, n.min.z - .02f), Vector3.one * .03f, new Color(.9f, .2f, .2f));
        }

        // Mesa familiar con cuatro sillas, mantel, platos y una trona en una de ellas
        Vector3 centroMesa = new Vector3(3.4f, 0, 8.0f);
        h.Comedor(centroMesa, Vector3.forward);
        Transform mesa = null;
        foreach (Transform t in baja) if (t.name == "LaunchTable") mesa = t;
        if (mesa != null)
        {
            Bounds m = Decorado.CajaLocal(mesa, baja);
            float alto = Decorado.AlturaEncima(mesa, baja, m.center);
            Caja(baja, "Mantel", new Vector3(m.center.x, alto + .004f, m.center.z), new Vector3(m.size.x * .8f, .006f, m.size.z * .55f), new Color(.9f, .85f, .75f), false);
            Color[] tazas = { Blanco, Blanco, new Color(.95f, .5f, .2f), new Color(.3f, .6f, .9f) };
            for (int i = 0; i < 4; i++)
            {
                float lado = i < 2 ? -1 : 1;
                float x = m.center.x + (i % 2 == 0 ? -.45f : .45f);
                Vector3 sitio = new Vector3(x, alto + .012f, m.center.z + lado * m.size.z * .3f);
                Decorado.Cilindro(baja, "Plato", sitio, .24f, .016f, Blanco);
                Decorado.Cilindro(baja, "Taza", sitio + new Vector3(.18f, .05f, 0), .08f, .1f, tazas[i]);
            }
            Caja(baja, "Caja de cereales", new Vector3(m.center.x + .1f, alto + .15f, m.center.z), new Vector3(.2f, .3f, .07f), new Color(.95f, .75f, .15f), false);
        }
        Caja(baja, "Calendario de la cocina", new Vector3(XDespacho - .08f, 1.75f, 7.8f), new Vector3(.01f, .01f, .01f), Blanco, false);
        Decorado.Cuadro(baja, new Vector3(XDespacho - .08f, 1.7f, 7.8f), Vector3.left, new Vector2(.34f, .45f), Decorado.MaterialDe("Calendario"), Blanco);
        h.PlantaEnEsquina();
        h.LamparaTecho(new Vector3(3.4f, 0, 8.0f), false, "Lamp");
        h.LamparaTecho(new Vector3(6.4f, 0, D - .9f), false, "CeilingLight");
    }

    static void Aseo()
    {
        Habitacion h = new Habitacion(baja, "Aseo", XDespacho + .06f, R, ZSalon + .06f, D, estilo, azar);
        h.alturaTecho = 3.4f;
        h.ReservarPuerta(new Vector3(10.3f, 0, ZSalon + .06f));
        h.Suelo("Suelo_CeramicaBano", .9f);
        h.Alicatado("Pared_Azulejo", 2.0f);
        Ventana(baja, new Vector3(R, 0, 8.6f), Vector3.left, .9f);
        Transform vater = h.Poner("Toilet", 1, 9.0f);
        Transform lavabo = h.Poner("BathroomSink", 3, 9.9f);
        if (lavabo != null)
        {
            Decorado.EnPared("Mirror2", baja, new Vector3(R, 0, Decorado.CajaLocal(lavabo, baja).center.z), Vector3.left, 1.6f);
            h.CosasEncima(lavabo, new[] { "SoapDispenser" });
        }
        // Lavadora y cesto de la ropa sucia
        Caja(baja, "Lavadora", new Vector3(XDespacho + .45f, .45f, D - .45f), new Vector3(.62f, .9f, .62f), new Color(.93f, .93f, .94f), true);
        Decorado.Cilindro(baja, "Puerta de la lavadora", new Vector3(XDespacho + .77f, .42f, D - .45f), .42f, .02f, new Color(.4f, .45f, .5f)).localRotation = Quaternion.Euler(0, 0, 90);
        Caja(baja, "Cesto de la ropa", new Vector3(XDespacho + .4f, .25f, 7.3f), new Vector3(.45f, .5f, .4f), new Color(.75f, .65f, .45f), true);
        h.ObjetoPequeño("Ropa", new Vector3(XDespacho + .4f, .5f, 7.3f), Vector3.right);
        Transform toallero = h.PonerDondeQuepa("Rack", 2);
        if (toallero != null) h.CosasEncima(toallero, new[] { "Toallas" });
        if (vater != null) { }
        h.LamparaTecho(new Vector3((XDespacho + R) * .5f, 0, 8.4f), false, "CeilingLight");
    }

    // ───────────────────────────── Planta alta ─────────────────────────────

    static void DormitorioPrincipal()
    {
        float x0 = XEscalera + .06f, x1 = XNiños - .06f;
        Habitacion h = new Habitacion(alta, "Dormitorio principal", x0, x1, 0, ZPasillo - .06f, estilo, azar);
        h.ReservarPuerta(new Vector3(3.4f, 0, ZPasillo - .06f));
        h.Suelo("Suelo_ParquetMiel", 1.6f);
        Rodapies(alta, x0, x1, 0, ZPasillo, ParedDormitorio);
        Ventana(alta, new Vector3((x0 + x1) * .5f, 0, 0), Vector3.forward, 1.8f);
        Cortinas(alta, new Vector3((x0 + x1) * .5f, 0, 0), Vector3.forward, 1.8f);

        // Cama de matrimonio con el cabecero en la pared del hueco de la escalera
        Transform cama = h.Poner("DoubleBed", 2, 4.6f);
        cama.name = "Cama del protagonista";
        Bounds c = Decorado.CajaLocal(cama, alta);
        float altoCama = Decorado.AlturaEncima(cama, alta, c.center);
        // Ropa doblada y un libro abierto encima de la cama
        Caja(alta, "Jersey doblado", new Vector3(c.max.x - .45f, altoCama + .03f, c.center.z + .4f), new Vector3(.34f, .05f, .3f), new Color(.25f, .3f, .45f), false);
        Caja(alta, "Libro abierto", new Vector3(c.center.x + .2f, altoCama + .02f, c.center.z - .5f), new Vector3(.22f, .03f, .32f), new Color(.92f, .9f, .82f), false).localRotation = Quaternion.Euler(0, 20, 0);
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Transform mesilla = h.Poner("BedsideTable", 2, c.center.z + lado * (c.size.z * .5f + .3f));
            if (mesilla == null) continue;
            Bounds m = Decorado.CajaLocal(mesilla, alta);
            float alto = Decorado.AlturaEncima(mesilla, alta, m.center);
            Decorado.Mueble("BedsideLight", alta, new Vector3(m.center.x, alto, m.center.z), Vector3.right);
            Light luz = Decorado.Luz(alta, new Vector3(m.center.x + .1f, alto + .45f, m.center.z), new Color(1f, .75f, .5f), .8f, 3.2f, false);
            if (lado < 0)
            {
                Caja(alta, "Despertador", new Vector3(m.center.x + .05f, alto + .05f, m.center.z + .15f), new Vector3(.1f, .1f, .06f), new Color(.85f, .2f, .2f), false);
                Libro(new Vector3(m.center.x, alto, m.center.z - .15f), new Color(.5f, .15f, .15f));
            }
            else
            {
                Decorado.Cuadro(alta, new Vector3(m.center.x + .05f, alto + .11f, m.center.z), Vector3.right, new Vector2(.18f, .14f), Decorado.MaterialDe("Foto_Familia"), Madera);
            }
            if (luz == null) { }
        }
        // Foto de la boda encima del cabecero
        Decorado.Cuadro(alta, new Vector3(x0 + .03f, 2.0f, c.center.z), Vector3.right, new Vector2(.9f, .66f), Decorado.MaterialDe("Foto_Pareja"), Madera);
        h.Alfombra(new Vector3(c.max.x + .5f, 0, c.center.z), new Vector2(1.4f, 2.8f), "Alfombra_Persa");

        // Armario, cómoda con fotos y joyero, y un sillón con ropa
        h.Poner("Wardrobe", 3, 2.2f);
        Transform comoda = h.Poner("Dresser", 0, 1.2f);
        if (comoda != null)
        {
            Bounds m = Decorado.CajaLocal(comoda, alta);
            float alto = Decorado.AlturaEncima(comoda, alta, m.center);
            Caja(alta, "Joyero", new Vector3(m.center.x - .2f, alto + .05f, m.center.z), new Vector3(.18f, .1f, .12f), new Color(.45f, .15f, .2f), false);
            Decorado.Cuadro(alta, new Vector3(m.center.x + .15f, alto + .11f, m.center.z), Vector3.forward, new Vector2(.18f, .14f), Decorado.MaterialDe("Foto_Familia"), MaderaClara);
            Decorado.Mueble("LaunchTable_vase3", alta, new Vector3(m.center.x + .38f, alto, m.center.z), Vector3.forward);
            Decorado.EnPared("Mirror1", alta, new Vector3(m.center.x, 0, 0), Vector3.forward, 1.75f);
        }
        Transform sillon = h.PonerSuelto("Chair1", new Vector3(3.6f, 0, 6.9f), new Vector3(-1, 0, -1).normalized);
        if (sillon != null) Caja(alta, "Camisa", new Vector3(3.65f, .62f, 6.95f), new Vector3(.4f, .05f, .35f), new Color(.85f, .85f, .95f), false);
        h.PlantaEnEsquina();
        h.LamparaTecho(new Vector3((x0 + x1) * .5f, 0, 4.2f), true, "RoomLight");
    }

    static void CuartoNiños()
    {
        float x0 = XNiños + .06f, x1 = XBaño - .06f;
        Habitacion h = new Habitacion(alta, "Cuarto de los niños", x0, x1, 0, ZPasillo - .06f, estilo, azar);
        h.ReservarPuerta(new Vector3(6.6f, 0, ZPasillo - .06f));
        h.Suelo("Suelo_ParquetClaro", 1.6f);
        Rodapies(alta, x0, x1, 0, ZPasillo, ParedNiños);
        PintarParedes(alta, x0 + .01f, x1 - .01f, .01f, ZPasillo - .07f, ParedNiños);
        Ventana(alta, new Vector3((x0 + x1) * .5f, 0, 0), Vector3.forward, 1.2f);
        Cortinas(alta, new Vector3((x0 + x1) * .5f, 0, 0), Vector3.forward, 1.2f);

        // Dos camas, una en cada pared lateral, con el cabecero hacia la ventana
        Transform camaA = h.Poner("SingleBed", 2, 1.6f);
        Transform camaB = h.Poner("SingleBed", 3, 1.6f);
        Color[] edredones = { new Color(.95f, .55f, .65f), new Color(.35f, .6f, .9f) };
        Transform[] camas = { camaA, camaB };
        for (int i = 0; i < 2; i++)
        {
            if (camas[i] == null) continue;
            Bounds b = Decorado.CajaLocal(camas[i], alta);
            float alto = Decorado.AlturaEncima(camas[i], alta, b.center);
            Caja(alta, "Edredón de colores", new Vector3(b.center.x, alto + .015f, b.center.z + .25f), new Vector3(b.size.x * .8f, .03f, b.size.z * .5f), edredones[i], false);
            h.Peluche(new Vector3(b.center.x, alto, b.min.z + .35f), Vector3.forward);
        }
        // Escritorio de deberes, lápices y dibujos; estantería con cuentos
        Transform mesa = h.Poner("Desk", 1, 7.2f);
        if (mesa != null)
        {
            Bounds e = Decorado.CajaLocal(mesa, alta);
            float alto = Decorado.AlturaEncima(mesa, alta, e.center);
            Decorado.Mueble("Chair2", alta, new Vector3(e.center.x, 0, e.min.z - .45f), Vector3.forward);
            Caja(alta, "Dibujo a medias", new Vector3(e.center.x, alto + .004f, e.center.z), new Vector3(.3f, .004f, .22f), Blanco, false);
            Color[] ceras = { new Color(.9f, .2f, .2f), new Color(.2f, .5f, .9f), new Color(.95f, .8f, .1f), new Color(.2f, .7f, .3f) };
            for (int i = 0; i < 4; i++)
                Caja(alta, "Cera", new Vector3(e.center.x + .25f + i * .03f, alto + .01f, e.center.z - .05f), new Vector3(.015f, .015f, .09f), ceras[i], false);
            Decorado.Mueble("DeskLight", alta, new Vector3(e.center.x - .4f, alto, e.center.z), Vector3.back);
        }
        Decorado.Cuadro(alta, new Vector3(5.6f, 1.7f, ZPasillo - .09f), Vector3.back, new Vector2(.42f, .32f), Decorado.MaterialDe("Dibujo_Infantil"), Blanco);
        Decorado.Cuadro(alta, new Vector3(x0 + .02f, 1.9f, 4.5f), Vector3.right, new Vector2(.4f, .3f), Decorado.MaterialDe("Dibujo_Infantil"), new Color(.9f, .3f, .3f));
        Decorado.Cuadro(alta, new Vector3(x1 - .02f, 1.9f, 4.5f), Vector3.left, new Vector2(.4f, .3f), Decorado.MaterialDe("Dibujo_Infantil"), new Color(.3f, .5f, .9f));
        h.Alfombra(new Vector3((x0 + x1) * .5f, 0, 4.6f), new Vector2(1.6f, 2.2f), "Alfombra_Rayas");
        h.Juguetes(new Vector3((x0 + x1) * .5f, 0, 5.0f));
        // Baúl de juguetes y lucecita de noche
        Caja(alta, "Baúl de juguetes", new Vector3(x1 - .4f, .25f, 6.4f), new Vector3(.5f, .5f, .8f), new Color(.85f, .45f, .25f), true);
        Caja(alta, "Tapa del baúl", new Vector3(x1 - .4f, .52f, 6.4f), new Vector3(.54f, .05f, .84f), new Color(.75f, .35f, .2f), false);
        Decorado.Esfera(alta, "Lucecita de noche", new Vector3(x0 + .3f, .2f, 7.4f), Vector3.one * .16f, new Color(1f, .9f, .5f)).GetComponent<Renderer>().sharedMaterial = Decorado.Brillo(new Color(1f, .85f, .5f), 1.6f);
        Decorado.Luz(alta, new Vector3(x0 + .35f, .4f, 7.4f), new Color(1f, .8f, .5f), .5f, 2.2f, false);
        // Estrellas en el techo y guirnalda
        for (int i = 0; i < 9; i++)
            Caja(alta, "Estrella", new Vector3(x0 + .4f + (float)azar.NextDouble() * (x1 - x0 - .8f), 3.29f, 1f + (float)azar.NextDouble() * 6f), new Vector3(.08f, .01f, .08f), new Color(1f, .95f, .6f), false).localRotation = Quaternion.Euler(0, 45, 0);
        h.LamparaTecho(new Vector3((x0 + x1) * .5f, 0, 4.2f), true, "CeilingLight");
    }

    static void BañoFamiliar()
    {
        float x0 = XBaño + .06f;
        Habitacion h = new Habitacion(alta, "Baño", x0, R, 0, ZPasillo - .06f, estilo, azar);
        h.ReservarPuerta(new Vector3(10.4f, 0, ZPasillo - .06f));
        h.Suelo("Suelo_CeramicaBano", .9f);
        h.Alicatado("Pared_Azulejo", 2.0f);
        Ventana(alta, new Vector3((x0 + R) * .5f, 0, 0), Vector3.forward, 1.1f);

        // Bañera bajo la ventana con un patito de goma
        Vector3 bañera = new Vector3((x0 + R) * .5f, 0, .45f);
        Caja(alta, "Bañera", bañera + Vector3.up * .28f, new Vector3(R - x0 - .1f, .56f, .82f), new Color(.97f, .97f, .96f), true);
        Caja(alta, "Agua", bañera + Vector3.up * .5f, new Vector3(R - x0 - .3f, .03f, .62f), new Color(.8f, .9f, .95f), false);
        Decorado.Esfera(alta, "Patito de goma", bañera + new Vector3(.6f, .58f, .1f), new Vector3(.1f, .08f, .12f), new Color(1f, .85f, .1f));
        Decorado.EnPared("ShowerFace", alta, new Vector3(R, 0, .45f), Vector3.left, 1.95f);
        Decorado.EnPared("ShowerTemperature", alta, new Vector3(R, 0, .8f), Vector3.left, 1.0f);
        h.Reservar(new Bounds(bañera + Vector3.up, new Vector3(R - x0, 2f, .9f)));
        // Lavabo con espejo, cuatro cepillos de dientes (toda la familia) y un taburete para los pequeños
        Transform lavabo = h.Poner("BathroomSink", 3, 3.4f);
        if (lavabo != null)
        {
            Bounds s = Decorado.CajaLocal(lavabo, alta);
            Decorado.EnPared("Mirror3", alta, new Vector3(R, 0, s.center.z), Vector3.left, 1.65f);
            Decorado.EnPared("MirrorLight", alta, new Vector3(R, 0, s.center.z), Vector3.left, 2.25f);
            float alto = Decorado.AlturaEncima(lavabo, alta, s.center + new Vector3(.1f, 0, .45f));
            Vector3 vaso = new Vector3(s.center.x + .1f, alto, s.center.z + .45f);
            Decorado.Cilindro(alta, "Vaso de cepillos", vaso + Vector3.up * .06f, .08f, .12f, new Color(.7f, .85f, .9f));
            Color[] cepillos = { new Color(.2f, .4f, .9f), new Color(.9f, .3f, .5f), new Color(.95f, .8f, .1f), new Color(.3f, .8f, .3f) };
            for (int i = 0; i < 4; i++)
                Caja(alta, "Cepillo de dientes", vaso + new Vector3((i % 2) * .02f - .01f, .15f, (i / 2) * .02f - .01f), new Vector3(.012f, .18f, .012f), cepillos[i], false).localRotation = Quaternion.Euler((i - 1.5f) * 6, 0, (i % 2 - .5f) * 10);
            h.CosasEncima(lavabo, new[] { "SoapDispenser" });
            Caja(alta, "Taburete infantil", new Vector3(s.min.x - .3f, .12f, s.center.z), new Vector3(.32f, .24f, .4f), new Color(.3f, .7f, .9f), false);
        }
        Transform vater = h.Poner("Toilet", 3, 6.0f);
        if (vater == null) h.PonerDondeQuepa("Toilet", 2);
        Transform toallero = h.PonerDondeQuepa("Rack", 2);
        if (toallero != null) h.CosasEncima(toallero, new[] { "Toallas" });
        Caja(alta, "Toalla colgada", new Vector3(x0 + .05f, 1.25f, 2.2f), new Vector3(.04f, .7f, .5f), new Color(.55f, .7f, .85f), false);
        Caja(alta, "Toalla pequeña", new Vector3(x0 + .05f, 1.3f, 2.8f), new Vector3(.04f, .5f, .35f), new Color(.95f, .6f, .7f), false);
        Caja(alta, "Cesto de la ropa", new Vector3(x0 + .35f, .3f, 7.6f), new Vector3(.45f, .6f, .45f), new Color(.85f, .82f, .75f), true);
        h.PlantaEnEsquina();
        h.LamparaTecho(new Vector3((x0 + R) * .5f, 0, 4.2f), false, "CeilingLight");
    }

    static void Pasillo()
    {
        float finEscalera = InicioEscalera + Huella * Peldaños;
        Habitacion h = new Habitacion(alta, "Pasillo", L, R, ZPasillo + .06f, D, estilo, azar);
        h.Reservar(new Bounds(new Vector3((L + XEscalera) * .5f, 1f, (finEscalera + D) * .5f), new Vector3(XEscalera - L + .3f, 2f, D - finEscalera + .2f)));
        Decorado.Plano(alta, "Suelo · Pasillo", new Vector3((XEscalera + R) * .5f, .005f, (ZPasillo + D) * .5f), new Vector2(R - XEscalera, D - ZPasillo), Vector3.up, Decorado.MaterialDe("Suelo_ParquetMiel"), 1.6f);
        Decorado.Plano(alta, "Suelo · Rellano", new Vector3((L + XEscalera) * .5f, .005f, (finEscalera + D) * .5f), new Vector2(XEscalera - L, D - finEscalera), Vector3.up, Decorado.MaterialDe("Suelo_ParquetMiel"), 1.6f);
        Decorado.Plano(alta, "Suelo · Delante", new Vector3((L + XEscalera) * .5f, .005f, InicioEscalera * .5f), new Vector2(XEscalera - L, InicioEscalera), Vector3.up, Decorado.MaterialDe("Suelo_ParquetMiel"), 1.6f);
        Rodapies(alta, L, R, ZPasillo, D, ParedSalon);
        // Alfombra larga de pasillo
        Transform alfombra = Decorado.Plano(alta, "Alfombra de pasillo", new Vector3(5.2f, .012f, (ZPasillo + D) * .5f), new Vector2(9f, .8f), Vector3.up, Decorado.MaterialDe("Alfombra_Rayas"), 9f);
        alfombra.GetComponent<MeshFilter>().sharedMesh.uv = new Vector2[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
        // Galería de fotos de la familia en la pared del fondo
        Material[] fotos = { Decorado.MaterialDe("Foto_Familia"), Decorado.MaterialDe("Dibujo_Infantil"), Decorado.MaterialDe("Foto_Pareja"), Decorado.MaterialDe("Foto_Familia"), Decorado.MaterialDe("Cuadro_Paisaje") };
        for (int i = 0; i < 5; i++)
        {
            Vector2 tamaño = i % 2 == 0 ? new Vector2(.5f, .38f) : new Vector2(.34f, .44f);
            Decorado.Cuadro(alta, new Vector3(1.6f + i * 1.3f, 1.65f + (i % 2) * .22f, D - .02f), Vector3.back, tamaño, fotos[i], i % 3 == 0 ? Madera : Blanco);
        }
        // Consola con un jarrón y la ventana del fondo
        Transform consola = h.Poner("Drawer2", 3, (ZPasillo + D) * .5f);
        if (consola != null) h.CosasEncima(consola, new[] { "Jarron", "Foto" });
        Ventana(alta, new Vector3(L, 0, (finEscalera + D) * .5f), Vector3.right, 1.0f);
        h.LamparaTecho(new Vector3(1.5f, 0, (ZPasillo + D) * .5f), true, "CeilingLight");
        h.LamparaTecho(new Vector3(8.5f, 0, (ZPasillo + D) * .5f), true, "CeilingLight");
        // Planta en el hueco delantero del rellano, visible desde la escalera
        h.Planta(new Vector3(L + .5f, 0, .6f));
    }

    // ───────────────────────────── Entrada y cama ─────────────────────────────

    // Puerta de la calle por fuera (encima de la pintada en la fachada) y datos para GestorEdificios
    static EdificioVisitable Entrada(Transform casa, Transform interior)
    {
        GameObject entrada = new GameObject(NombreEntrada);
        entrada.transform.SetParent(casa, true);
        entrada.transform.SetPositionAndRotation(PuertaMundo + Vector3.back * .07f, Quaternion.LookRotation(Vector3.back));
        GameObject prefab = PrepararPuertas.Prefab("Puerta_Casa");
        GameObject puerta = (GameObject)PrefabUtility.InstantiatePrefab(prefab, entrada.transform);
        puerta.name = "Puerta";
        puerta.transform.localPosition = Vector3.zero;
        puerta.transform.localRotation = Quaternion.identity;
        puerta.transform.localScale = new Vector3(1.42f, 1.27f, 1f);
        PuertaInteractiva control = puerta.GetComponent<PuertaInteractiva>();
        control.soloPorCodigo = true;
        control.abrirAlAcercarse = false;
        control.cerradaConLlave = false;
        // Fondo oscuro tras la puerta (se ve al abrirse)
        GameObject fondo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(fondo.GetComponent<Collider>());
        fondo.name = "Recibidor oscuro";
        fondo.transform.SetParent(entrada.transform, false);
        fondo.transform.localPosition = new Vector3(0, 1.4f, -.9f);
        fondo.transform.localScale = new Vector3(1.6f, 2.8f, .05f);
        fondo.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Banco/Materiales/Banco_Negro.mat");

        EdificioVisitable datos = casa.gameObject.AddComponent<EdificioVisitable>();
        datos.nombre = "Mi casa";
        datos.tipo = TipoEdificio.Casa;
        datos.plantas = 2;
        datos.entrarCaminando = true;
        datos.estilo = EstiloVivienda.Familiar;
        datos.puertas = new[] { control };
        datos.umbral = entrada.transform;
        datos.interiorFijo = interior;
        return datos;
    }

    // Enlaza la cama y el sillón con LocalesCiudad (dormir y guardar / descansar una hora)
    static void EnlazarCama(Transform interior)
    {
        Transform cama = null, sillon = null;
        foreach (Transform t in interior.GetComponentsInChildren<Transform>())
        {
            if (t.name == "Cama del protagonista") cama = t;
            if (t.name == "Sillón del protagonista") sillon = t;
        }
        LocalesCiudad locales = Object.FindAnyObjectByType<LocalesCiudad>();
        if (locales == null || cama == null) return;

        // Marcador a los pies de la cama: su eje X apunta hacia donde se despierta el jugador (fuera de la cama)
        Bounds c = Decorado.CajaLocal(cama, cama.parent);
        Transform marca = new GameObject("Punto de dormir").transform;
        marca.SetParent(cama.parent, false);
        marca.localPosition = new Vector3(c.max.x - .55f, 0, c.center.z);
        marca.localRotation = Quaternion.identity;   // +X = hacia los pies de la cama (dentro de la habitación)
        Transform marcaSillon = null;
        if (sillon != null)
        {
            marcaSillon = new GameObject("Punto de descanso").transform;
            marcaSillon.SetParent(sillon.parent, false);
            marcaSillon.localPosition = Decorado.CajaLocal(sillon, sillon.parent).center - Vector3.up * .45f;
        }
        SerializedObject so = new SerializedObject(locales);
        so.FindProperty("camaCasa").objectReferenceValue = marca;
        so.FindProperty("sillonCasa").objectReferenceValue = marcaSillon;
        so.ApplyModifiedProperties();
    }

    // ───────────────────────────── Ayudas ─────────────────────────────

    static Transform Caja(Transform padre, string nombre, Vector3 centro, Vector3 tamaño, Color color, bool colision)
    {
        return Decorado.Caja(padre, nombre, centro, tamaño, color, colision);
    }

    static Transform Caja(Transform padre, string nombre, Vector3 centro, Vector3 tamaño, Material material, bool colision)
    {
        return Decorado.Caja(padre, nombre, centro, tamaño, material, colision);
    }

    static void Libro(Vector3 encima, Color color)
    {
        Caja(baja.parent == null ? baja : (encima.y > 3f ? alta : baja), "Libro", encima + Vector3.up * .02f, new Vector3(.17f, .035f, .24f), color, false);
    }

    static void Luz(Transform padre, Vector3 posicion, bool calida, float intensidad, float alcance)
    {
        Color color = calida ? new Color(1f, .78f, .55f) : new Color(1f, .96f, .9f);
        Decorado.Luz(padre, posicion, color, intensidad, alcance, false);
    }

    // Muro recto con huecos de puerta (huecos = posiciones a lo largo del muro)
    static void Muro(Transform t, Vector3 desde, Vector3 hasta, float alto, float grueso, Color color, float[] huecos, float[] anchos)
    {
        bool enX = Mathf.Abs(hasta.x - desde.x) > Mathf.Abs(hasta.z - desde.z);
        float a = enX ? Mathf.Min(desde.x, hasta.x) : Mathf.Min(desde.z, hasta.z);
        float b = enX ? Mathf.Max(desde.x, hasta.x) : Mathf.Max(desde.z, hasta.z);
        float fijo = enX ? desde.z : desde.x;
        float cursor = a;
        int cuantos = huecos == null ? 0 : huecos.Length;
        for (int i = 0; i <= cuantos; i++)
        {
            float fin = i < cuantos ? huecos[i] - anchos[i] * .5f : b;
            if (fin - cursor > .01f) Tramo(t, enX, fijo, cursor, fin, 0f, alto, grueso, color);
            if (i < cuantos)
            {
                Tramo(t, enX, fijo, fin, fin + anchos[i], InteriorEdificio.AltoPuerta, alto, grueso, color);
                cursor = fin + anchos[i];
            }
        }
    }

    static void Tramo(Transform t, bool enX, float fijo, float a, float b, float y0, float y1, float grueso, Color color)
    {
        Vector3 centro = enX ? new Vector3((a + b) * .5f, (y0 + y1) * .5f, fijo) : new Vector3(fijo, (y0 + y1) * .5f, (a + b) * .5f);
        Vector3 tamaño = enX ? new Vector3(b - a, y1 - y0, grueso) : new Vector3(grueso, y1 - y0, b - a);
        Caja(t, "Pared", centro, tamaño, color, true);
    }

    // Capa de pintura de otro color en las paredes de una habitación (los tabiques son compartidos)
    static void PintarParedes(Transform t, float x0, float x1, float z0, float z1, Color color)
    {
        Material m = Decorado.Color(color);
        float alto = 3.38f;
        Decorado.Plano(t, "Pintura", new Vector3((x0 + x1) * .5f, alto * .5f, z0 + .065f), new Vector2(x1 - x0, alto), Vector3.forward, m, 1f);
        Decorado.Plano(t, "Pintura", new Vector3((x0 + x1) * .5f, alto * .5f, z1 - .065f), new Vector2(x1 - x0, alto), Vector3.back, m, 1f);
        Decorado.Plano(t, "Pintura", new Vector3(x0 + .065f, alto * .5f, (z0 + z1) * .5f), new Vector2(alto, z1 - z0), Vector3.right, m, 1f);
        Decorado.Plano(t, "Pintura", new Vector3(x1 - .065f, alto * .5f, (z0 + z1) * .5f), new Vector2(alto, z1 - z0), Vector3.left, m, 1f);
    }

    static void Rodapies(Transform t, float x0, float x1, float z0, float z1, Color pared)
    {
        Color rodapie = new Color(.95f, .94f, .9f);
        Caja(t, "Rodapié", new Vector3((x0 + x1) * .5f, .05f, z0 + .08f), new Vector3(x1 - x0, .1f, .02f), rodapie, false);
        Caja(t, "Rodapié", new Vector3((x0 + x1) * .5f, .05f, z1 - .08f), new Vector3(x1 - x0, .1f, .02f), rodapie, false);
        Caja(t, "Rodapié", new Vector3(x0 + .08f, .05f, (z0 + z1) * .5f), new Vector3(.02f, .1f, z1 - z0), rodapie, false);
        Caja(t, "Rodapié", new Vector3(x1 - .08f, .05f, (z0 + z1) * .5f), new Vector3(.02f, .1f, z1 - z0), rodapie, false);
    }

    static void Ventana(Transform t, Vector3 punto, Vector3 dentro, float ancho)
    {
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);
        Vector3 ladoAbs = new Vector3(Mathf.Abs(lado.x), 0, Mathf.Abs(lado.z));
        Vector3 fondoAbs = new Vector3(Mathf.Abs(dentro.x), 0, Mathf.Abs(dentro.z));
        Vector3 centro = punto + dentro * .015f + Vector3.up * 1.75f;
        Caja(t, "Cristal de ventana", centro, ladoAbs * ancho + fondoAbs * .02f + Vector3.up * 1.3f, cristal, false);
        Caja(t, "Marco", centro + Vector3.up * .67f + dentro * .02f, ladoAbs * (ancho + .12f) + fondoAbs * .06f + Vector3.up * .06f, Blanco, false);
        Caja(t, "Alféizar", centro - Vector3.up * .69f + dentro * .06f, ladoAbs * (ancho + .2f) + fondoAbs * .14f + Vector3.up * .05f, Blanco, false);
        Caja(t, "Marco", centro + lado * (ancho * .5f + .03f) + dentro * .02f, ladoAbs * .06f + fondoAbs * .06f + Vector3.up * 1.36f, Blanco, false);
        Caja(t, "Marco", centro - lado * (ancho * .5f + .03f) + dentro * .02f, ladoAbs * .06f + fondoAbs * .06f + Vector3.up * 1.36f, Blanco, false);
        Caja(t, "Parteluz", centro + dentro * .02f, ladoAbs * .04f + fondoAbs * .04f + Vector3.up * 1.3f, Blanco, false);
    }

    static void Cortinas(Transform t, Vector3 punto, Vector3 dentro, float ancho)
    {
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);
        Vector3 ladoAbs = new Vector3(Mathf.Abs(lado.x), 0, Mathf.Abs(lado.z));
        Vector3 fondoAbs = new Vector3(Mathf.Abs(dentro.x), 0, Mathf.Abs(dentro.z));
        Vector3 centro = punto + dentro * .12f;
        Caja(t, "Barra de cortina", centro + Vector3.up * 2.72f, ladoAbs * (ancho + .6f) + new Vector3(.03f, .03f, .03f), Madera, false);
        for (int l = -1; l <= 1; l += 2)
            for (int p = 0; p < 3; p++)
            {
                Vector3 pos = centro + lado * l * (ancho * .5f + .1f + p * .1f) + dentro * (p % 2 == 0 ? 0 : .04f) + Vector3.up * 1.4f;
                Caja(t, "Cortina", pos, ladoAbs * .11f + fondoAbs * .04f + Vector3.up * 2.6f, estilo.colorCortinas, false);
            }
    }
}
