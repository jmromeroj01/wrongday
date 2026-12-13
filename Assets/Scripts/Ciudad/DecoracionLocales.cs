using System.Collections.Generic;
using UnityEngine;

// Fachadas e interiores de los locales de la ciudad (los que crea LocalesCiudad).
//  · Fachada: letrero físico pegado al edificio (nada de textos flotando), toldos, terrazas,
//    pizarras, persianas, neumáticos... según lo que sea cada local.
//  · Interior: muebles y objetos de cada negocio. Los modelos salen de dos sitios:
//      - Resources/Locales/Modelos: los que hemos modelado en Blender (WrongDay/Blender/ModelarLocales.py)
//      - Resources/Locales/CatalogoLocales: referencias a muebles del House Interior Pack y props de la ciudad
//
// Coordenadas: todo se coloca en el espacio local de la puerta (fachada) o de la sala (interior).
//  · Fachada: x hacia la derecha mirando el edificio, y hacia arriba, z hacia dentro del edificio
//    (la pared está en z = +0.11 y la calle hacia z negativo).
//  · Interior: sala de 11 x 12 m, paredes en x = ±5.4 y z = ±5.9, salida en z = -5.9.
//  · "giro" 0 = el frente del objeto mira hacia z negativo (hacia la calle o hacia la salida).
public static class DecoracionLocales
{
    const int Bar = 0, Mascaras = 1, Armeria = 2, Banco = 3, MiPiso = 4, Taller = 5,
              Cafeteria = 6, Estacion = 7, Hospital = 8, Comisaria = 9;

    // Los muebles del House Interior Pack están hechos casi al doble de tamaño real
    const float EscalaCasa = .55f;

    static CatalogoLocales catalogo;
    static readonly Dictionary<string, GameObject> modelos = new Dictionary<string, GameObject>();
    static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    static Material materialTexto;
    static Font fuente;

    // Cada modelo tiene su "frente" en una dirección distinta según de dónde venga; esto lo corrige
    static readonly Dictionary<string, float> GiroPropio = new Dictionary<string, float>
    {
        { "(Prb)DiningChair", 90f }, { "(Prb)Chair1", 90f }, { "(Prb)Sofa", 90f }, { "(Prb)Desk", 90f },
        { "(Prb)LaunchTable", 90f }, { "(Prb)DoubleBed", 90f }, { "(Prb)MediaConsole", 90f },
        { "(Prb)Wardrobe", 90f }, { "(Prb)Shelf1", 90f }, { "(Prb)Mirror1", 90f }, { "(Prb)Storage1", 90f },
        { "(Prb)Fridge", 90f }, { "(Prb)Minifridge", 90f }, { "(Prb)Drawer1", 90f }, { "(Prb)CoatHanger", 90f },
    };
    const float GiroBlender = 0f;

    public static bool Disponible
    {
        get { return Modelo("Cafetera") != null; }
    }

    // ───────────────────────────── Ayudas ─────────────────────────────

    public static GameObject Modelo(string nombre)
    {
        GameObject encontrado;
        if (modelos.TryGetValue(nombre, out encontrado)) return encontrado;
        encontrado = Resources.Load<GameObject>("Locales/Modelos/" + nombre);
        if (encontrado == null) encontrado = Resources.Load<GameObject>("Casino/Modelos/" + nombre);   // piezas del casino
        if (encontrado == null)
        {
            if (catalogo == null) catalogo = Resources.Load<CatalogoLocales>("Locales/CatalogoLocales");
            if (catalogo != null) encontrado = catalogo.Buscar(nombre);
        }
        modelos[nombre] = encontrado;
        return encontrado;
    }

    // Coloca un modelo. "solido" le pone una caja de colisión sencilla (para muebles grandes).
    public static GameObject Poner(Transform padre, string nombre, Vector3 posicion, float giro, float escala = 1f, bool solido = false)
    {
        GameObject modelo = Modelo(nombre);
        if (modelo == null) return null;
        GameObject copia = Object.Instantiate(modelo, padre);
        copia.name = nombre;
        float correccion = GiroBlender;
        if (nombre.StartsWith("(Prb)"))
        {
            escala *= EscalaCasa;
            correccion = 0f;
            float propio;
            if (GiroPropio.TryGetValue(nombre, out propio)) correccion = propio;
        }
        copia.transform.localPosition = posicion;
        copia.transform.localRotation = Quaternion.Euler(0, giro + correccion, 0);
        copia.transform.localScale = Vector3.one * escala;
        // Los objetos decorativos no necesitan física: quitamos colisiones y sombras de lo pequeño
        foreach (Collider c in copia.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (Rigidbody r in copia.GetComponentsInChildren<Rigidbody>()) r.isKinematic = true;
        foreach (Light l in copia.GetComponentsInChildren<Light>()) l.enabled = false;
        if (solido) AñadirCaja(copia);
        else
        {
            foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return copia;
    }

    // Caja de colisión que envuelve el modelo (más barata que una de malla)
    static void AñadirCaja(GameObject objeto)
    {
        Renderer[] partes = objeto.GetComponentsInChildren<Renderer>();
        if (partes.Length == 0) return;
        Bounds total = partes[0].bounds;
        for (int i = 1; i < partes.Length; i++) total.Encapsulate(partes[i].bounds);
        BoxCollider caja = objeto.AddComponent<BoxCollider>();
        caja.center = objeto.transform.InverseTransformPoint(total.center);
        Vector3 tamaño = objeto.transform.InverseTransformVector(total.size);
        caja.size = new Vector3(Mathf.Abs(tamaño.x), Mathf.Abs(tamaño.y), Mathf.Abs(tamaño.z));
    }

    // Material URP guardado en Resources: así el shader se incluye en la build
    // (con Shader.Find, en la build salía rosa porque Unity no lo empaquetaba)
    static Material baseLit;
    static Material MaterialBase()
    {
        if (baseLit == null) baseLit = Resources.Load<Material>("Locales/BaseLit");
        return baseLit;
    }

    public static Material Color(Color color, bool emisivo = false)
    {
        string clave = ColorUtility.ToHtmlStringRGB(color) + (emisivo ? "e" : "");
        Material m;
        if (materiales.TryGetValue(clave, out m) && m != null) return m;
        m = new Material(MaterialBase());
        m.color = color;
        m.enableInstancing = true;
        if (emisivo)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 1.6f);
        }
        materiales[clave] = m;
        return m;
    }

    // Cristal: transparente y un poco tintado (puertas y escaparates)
    public static Material Cristal()
    {
        Material m;
        if (materiales.TryGetValue("cristal", out m) && m != null) return m;
        m = new Material(MaterialBase());
        m.SetFloat("_Surface", 1);
        m.SetFloat("_Blend", 0);
        m.SetFloat("_ZWrite", 0);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetFloat("_Smoothness", .92f);
        m.color = new Color(.55f, .72f, .78f, .32f);
        materiales["cristal"] = m;
        return m;
    }

    public static GameObject Caja(Transform padre, string nombre, Vector3 posicion, Vector3 tamaño, Material material, bool solida = false)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localScale = tamaño;
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        if (!solida) Object.Destroy(pieza.GetComponent<Collider>());
        return pieza;
    }

    // Letrero físico: una placa con el texto encima, pegada a la fachada o a una pared.
    // El texto se encoge solo para no salirse de la placa.
    public static Transform Letrero(Transform padre, string texto, Vector3 centro, float ancho, float alto,
        Color fondo, Color letras, float giro = 0f, float grosor = .1f, bool marco = true)
    {
        GameObject letrero = new GameObject("Letrero · " + texto.Replace("\n", " "));
        letrero.transform.SetParent(padre, false);
        letrero.transform.localPosition = centro;
        letrero.transform.localRotation = Quaternion.Euler(0, giro, 0);
        Caja(letrero.transform, "Placa", Vector3.zero, new Vector3(ancho, alto, grosor), Color(fondo));
        if (marco)
        {
            // Filete fino alrededor, del color de las letras (más trabajado que una placa lisa)
            Material filete = Color(letras * .85f);
            float z = -grosor * .5f - .005f;
            Caja(letrero.transform, "Filete", new Vector3(0, alto * .5f - .04f, z), new Vector3(ancho - .06f, .025f, .01f), filete);
            Caja(letrero.transform, "Filete", new Vector3(0, -alto * .5f + .04f, z), new Vector3(ancho - .06f, .025f, .01f), filete);
        }
        Texto(letrero.transform, texto, new Vector3(0, 0, -grosor * .5f - .012f), ancho * .86f, alto * .7f, letras);
        return letrero.transform;
    }

    public static void Texto(Transform padre, string texto, Vector3 posicion, float anchoMaximo, float altoMaximo, Color color)
    {
        if (fuente == null) fuente = Resources.Load<Font>("UI/Fuentes/BarlowCondensed-SemiBold");
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject objeto = new GameObject("Texto");
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        TextMesh malla = objeto.AddComponent<TextMesh>();
        malla.font = fuente;
        malla.text = texto;
        malla.anchor = TextAnchor.MiddleCenter;
        malla.alignment = TextAlignment.Center;
        malla.fontSize = 96;
        malla.characterSize = .1f;
        malla.color = color;
        MeshRenderer pintor = objeto.GetComponent<MeshRenderer>();
        if (materialTexto == null)
        {
            Shader conProfundidad = Resources.Load<Shader>("RotuloConProfundidad");
            if (conProfundidad != null) materialTexto = new Material(conProfundidad) { mainTexture = fuente.material.mainTexture };
            else materialTexto = fuente.material;
        }
        pintor.sharedMaterial = materialTexto;
        pintor.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // Ajustar el tamaño: medimos el texto ya creado y lo escalamos para que quepa
        Bounds medida = pintor.bounds;
        float anchoActual = Mathf.Max(medida.size.x, medida.size.z) / Mathf.Max(.0001f, padre.lossyScale.x);
        float altoActual = medida.size.y / Mathf.Max(.0001f, padre.lossyScale.y);
        float factor = 1f;
        if (anchoActual > 0.001f) factor = Mathf.Min(factor * anchoMaximo / anchoActual, altoMaximo / Mathf.Max(.001f, altoActual));
        objeto.transform.localScale = Vector3.one * factor;
    }

    // Pequeña luz cálida (para que los letreros y escaparates den vida a la calle de noche)
    static void Luz(Transform padre, Vector3 posicion, Color color, float alcance, float intensidad)
    {
        GameObject g = new GameObject("Luz de fachada");
        g.transform.SetParent(padre, false);
        g.transform.localPosition = posicion;
        Light luz = g.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.range = alcance;
        luz.intensity = intensidad;
        luz.shadows = LightShadows.None;
        luz.renderMode = LightRenderMode.ForceVertex;   // barata: no cuenta como luz por píxel
    }

    // ───────────────────────────── Puertas ─────────────────────────────

    // Locales grandes con puerta doble
    public static bool PuertaDoble(int local)
    {
        return local == Hospital || local == Comisaria || local == Taller;
    }

    // Comercios con la hoja de cristal
    public static bool PuertaDeCristal(int local)
    {
        return local == Cafeteria || local == Mascaras || local == Hospital;
    }

    // ───────────────────────────── Fachadas ─────────────────────────────

    static readonly Color Crema = new Color(.95f, .9f, .78f);
    static readonly Color Dorado = new Color(.9f, .7f, .32f);
    static readonly Color Tinta = new Color(.09f, .09f, .1f);

    public static void Fachada(int local, Transform puerta)
    {
        if (!Disponible) return;
        switch (local)
        {
            case Bar: FachadaBar(puerta); break;
            case Mascaras: FachadaMascaras(puerta); break;
            case Armeria: FachadaArmeria(puerta); break;
            case MiPiso: FachadaPiso(puerta); break;
            case Taller: FachadaTaller(puerta); break;
            case Cafeteria: FachadaCafe(puerta); break;
            case Estacion: FachadaEstacion(puerta); break;
            case Hospital: FachadaHospital(puerta); break;
            case Comisaria: FachadaComisaria(puerta); break;
        }
    }

    // El edificio ya trae el rótulo "BAR" y el toldo: añadimos lo que hace que sea "El Cruce"
    static void FachadaBar(Transform p)
    {
        Letrero(p, "EL CRUCE\ntapas · raciones · desde 1987", new Vector3(1.45f, 1.75f, .07f), 1.15f, .62f,
            new Color(.12f, .22f, .15f), Dorado);
        Poner(p, "Pizarra", new Vector3(-1.15f, 0, -.75f), 20f);
        Texto(p, "MENÚ DEL DÍA\n11,50 €", new Vector3(-1.11f, .82f, -.98f), .36f, .3f, Crema);
        Terraza(p, new Vector3(3.6f, 0, -1.9f), 2);
        Luz(p, new Vector3(0, 2.4f, -.5f), new Color(1f, .78f, .5f), 5f, 1.4f);
    }

    static void FachadaMascaras(Transform p)
    {
        // Tapa el rótulo del modelo ("Gift Shop") con el nombre de verdad
        Letrero(p, "MÁSCARAS  ·  DISFRACES Y FIESTA", new Vector3(0, 5.28f, -.1f), 9.2f, 1.75f,
            new Color(.32f, .1f, .28f), new Color(.98f, .82f, .35f), 0, .12f);
        Poner(p, "Maniqui", new Vector3(-2.2f, 0, -.35f), 0, 1f);
        Poner(p, "Macetero", new Vector3(1.4f, 0, -.45f), 0, .9f);
        Luz(p, new Vector3(0, 4.2f, -.8f), new Color(1f, .6f, .85f), 6f, 1.1f);
    }

    static void FachadaArmeria(Transform p)
    {
        Letrero(p, "ARMERÍA  PRADO", new Vector3(0, 2.62f, .02f), 2.55f, .46f, Tinta, new Color(.85f, .2f, .16f));
        Letrero(p, "Caza · Tiro deportivo · Licencias", new Vector3(1.6f, 1.55f, .07f), 1.0f, .34f,
            new Color(.2f, .2f, .22f), Crema, 0, .05f, false);
        Caja(p, "Reja", new Vector3(-1.7f, 1.4f, .06f), new Vector3(1.1f, 1.3f, .04f), Color(new Color(.1f, .1f, .11f)));
    }

    static void FachadaPiso(Transform p)
    {
        Letrero(p, "27", new Vector3(.95f, 2.0f, .08f), .28f, .22f, new Color(.18f, .3f, .45f), Crema, 0, .03f, false);
        Poner(p, "Buzon", new Vector3(-1.0f, .9f, .02f), 0, .9f);
        Caja(p, "Felpudo", new Vector3(0, .012f, -.45f), new Vector3(.9f, .024f, .55f), Color(new Color(.36f, .25f, .14f)));
        Poner(p, "Macetero", new Vector3(1.3f, 0, -.35f), 0, .75f);
    }

    static void FachadaTaller(Transform p)
    {
        Letrero(p, "TALLER  LA  NAVE", new Vector3(0, 4.3f, .03f), 7.4f, 1.1f, new Color(.95f, .76f, .12f), Tinta, 0, .12f);
        Letrero(p, "Mecánica · Chapa · Neumáticos", new Vector3(0, 3.55f, .06f), 4.2f, .38f, Tinta, new Color(.95f, .76f, .12f), 0, .06f, false);
        Poner(p, "Persiana", new Vector3(3.6f, 0, .02f), 0);
        Poner(p, "Persiana", new Vector3(-3.6f, 0, .02f), 0);
        Poner(p, "PilaNeumaticos", new Vector3(-1.8f, 0, -.55f), 0);
        Poner(p, "Neumatico", new Vector3(-1.75f, 0, -1.25f), 70f);
        Poner(p, "Bidon", new Vector3(1.85f, 0, -.45f), 0);
        Poner(p, "Bidon", new Vector3(2.35f, 0, -.7f), 30f);
        Luz(p, new Vector3(0, 3.1f, -.6f), new Color(.85f, .92f, 1f), 7f, 1.3f);
    }

    static void FachadaCafe(Transform p)
    {
        // Tapa el rótulo "PIZZA" del modelo
        Letrero(p, "Café del Norte", new Vector3(0, 7.12f, .1f), 6.3f, 1.4f, new Color(.2f, .13f, .09f), Crema, 0, .12f);
        Letrero(p, "TOSTADO EN CASA · DESDE LAS 7:00", new Vector3(0, 3.55f, .07f), 2.3f, .26f, new Color(.2f, .13f, .09f), Dorado, 0, .05f, false);
        Poner(p, "Pizarra", new Vector3(1.0f, 0, -.8f), -15f);
        Texto(p, "CAFÉ CON LECHE 1,60\nTOSTADA 2,20\nCRUASÁN 1,40", new Vector3(.97f, .84f, -1.03f), .38f, .36f, Crema);
        Terraza(p, new Vector3(-3.4f, 0, -2.0f), 2);
        Terraza(p, new Vector3(3.6f, 0, -2.0f), 1);
        Luz(p, new Vector3(0, 3.2f, -.7f), new Color(1f, .75f, .45f), 6f, 1.5f);
    }

    static void FachadaEstacion(Transform p)
    {
        // Tapa el rótulo "Restaurant" del modelo (el letrero está centrado en el edificio, a la derecha de la puerta)
        Letrero(p, "ESTACIÓN  OESTE", new Vector3(1.85f, 5.2f, -.12f), 5.7f, 1.12f, new Color(.13f, .2f, .36f), Crema, 0, .12f);
        Letrero(p, "BILLETES · CONSIGNA", new Vector3(1.55f, 2.0f, .07f), 1.3f, .3f, new Color(.13f, .2f, .36f), Crema, 0, .05f, false);
        Poner(p, "BancoEspera", new Vector3(3.3f, 0, -.6f), 0);
        Poner(p, "MaquinaBilletes", new Vector3(-1.1f, 0, -.3f), 0);
        Luz(p, new Vector3(1.8f, 3.2f, -.8f), new Color(.9f, .95f, 1f), 6f, 1.2f);
    }

    static void FachadaHospital(Transform p)
    {
        Letrero(p, "HOSPITAL  MUNICIPAL", new Vector3(0, 3.0f, .03f), 4.4f, .62f, new Color(.96f, .96f, .95f), new Color(.72f, .1f, .1f), 0, .1f);
        Letrero(p, "URGENCIAS 24 H", new Vector3(0, 2.48f, .05f), 1.9f, .3f, new Color(.72f, .1f, .1f), UnityEngine.Color.white, 0, .05f, false);
        Poner(p, "CruzHospital", new Vector3(3.2f, 2.6f, .02f), 0);
        Poner(p, "BancoEspera", new Vector3(-2.6f, 0, -.55f), 0);
        Poner(p, "Macetero", new Vector3(1.6f, 0, -.45f), 0, .9f);
        Luz(p, new Vector3(0, 3.4f, -.7f), new Color(.95f, .98f, 1f), 6f, 1.4f);
    }

    static void FachadaComisaria(Transform p)
    {
        Letrero(p, "COMISARÍA", new Vector3(0, 2.95f, .03f), 3.3f, .58f, new Color(.08f, .16f, .38f), UnityEngine.Color.white, 0, .1f);
        Letrero(p, "POLICÍA LOCAL · ATENCIÓN AL CIUDADANO", new Vector3(0, 2.48f, .05f), 3.0f, .26f, UnityEngine.Color.white, new Color(.08f, .16f, .38f), 0, .05f, false);
        Poner(p, "LuzPolicia", new Vector3(0, 3.32f, .05f), 0);
        Poner(p, "Tablon", new Vector3(-2.0f, 1.0f, .08f), 0, .8f);
        Luz(p, new Vector3(0, 3.5f, -.6f), new Color(.6f, .72f, 1f), 5f, 1.2f);
    }

    // Mesas de terraza con sus sillas (y una taza olvidada)
    static void Terraza(Transform p, Vector3 centro, int mesas)
    {
        for (int i = 0; i < mesas; i++)
        {
            Vector3 m = centro + new Vector3(i * 1.7f, 0, 0);
            Poner(p, "MesaTerraza", m, 0);
            Poner(p, "SillaTerraza", m + new Vector3(-.55f, 0, 0), -90f);
            Poner(p, "SillaTerraza", m + new Vector3(.55f, 0, 0), 90f);
            Poner(p, "Taza", m + new Vector3(.08f, .745f, .05f), 30f * i);
        }
    }

    // ───────────────────────────── Interiores ─────────────────────────────

    // ¿Este interior se decora aquí? (entonces LocalesCiudad no pone sus muebles de cajas)
    public static bool DecoraInterior(int local)
    {
        return Disponible && local != Banco;
    }

    public static void Interior(int local, Transform sala)
    {
        if (!DecoraInterior(local)) return;
        switch (local)
        {
            case Bar: InteriorBar(sala); break;
            case Mascaras: InteriorMascaras(sala); break;
            case Armeria: InteriorArmeria(sala); break;
            case MiPiso: InteriorPiso(sala); break;
            case Taller: InteriorTaller(sala); break;
            case Cafeteria: InteriorCafe(sala); break;
            case Estacion: InteriorEstacion(sala); break;
            case Hospital: InteriorEspera(sala, true); break;
            case Comisaria: InteriorEspera(sala, false); break;
        }
    }

    // Cambia el color de suelo y paredes de la sala y el tono de las luces
    static void Ambiente(Transform sala, Color suelo, Color paredes, Color luces)
    {
        foreach (Transform hijo in sala)
        {
            Renderer r = hijo.GetComponent<Renderer>();
            if (r == null) continue;
            if (hijo.name == "Suelo") r.sharedMaterial = Color(suelo);
            else if (hijo.name == "Pared" || hijo.name == "Techo") r.sharedMaterial = Color(paredes);
        }
        foreach (Light l in sala.GetComponentsInChildren<Light>()) l.color = luces;
        // Zócalo oscuro en todas las paredes: queda mucho más acabado
        Material zocalo = Color(paredes * .55f);
        Caja(sala, "Zócalo", new Vector3(0, .07f, 5.88f), new Vector3(10.8f, .14f, .03f), zocalo);
        Caja(sala, "Zócalo", new Vector3(-5.38f, .07f, 0), new Vector3(.03f, .14f, 11.7f), zocalo);
        Caja(sala, "Zócalo", new Vector3(5.38f, .07f, 0), new Vector3(.03f, .14f, 11.7f), zocalo);
    }

    static void Lamparas(Transform sala, int cantidad)
    {
        for (int i = 0; i < cantidad; i++)
        {
            float x = (i - (cantidad - 1) * .5f) * 3.2f;
            // Lámpara colgante sencilla: cable, pantalla oscura y bombilla que brilla
            Caja(sala, "Cable", new Vector3(x, 2.95f, 1.2f), new Vector3(.02f, .5f, .02f), Color(Tinta));
            Caja(sala, "Pantalla", new Vector3(x, 2.62f, 1.2f), new Vector3(.5f, .18f, .5f), Color(new Color(.16f, .16f, .17f)));
            Caja(sala, "Bombilla", new Vector3(x, 2.51f, 1.2f), new Vector3(.34f, .04f, .34f), Color(new Color(1f, .86f, .6f), true));
        }
    }

    // Cosas encima de la barra (la encimera está a 1.16 m y va de x -3 a 3 en z = 3.15)
    const float Encimera = 1.16f;

    static void InteriorBar(Transform s)
    {
        Ambiente(s, new Color(.33f, .22f, .14f), new Color(.55f, .42f, .3f), new Color(1f, .78f, .52f));
        Caja(s, "Mueble de botellas", new Vector3(0, .45f, 5.55f), new Vector3(6.2f, .9f, .6f), Color(new Color(.3f, .18f, .1f)), true);
        Poner(s, "Botellero", new Vector3(-1.7f, .9f, 5.6f), 0);
        Poner(s, "Botellero", new Vector3(1.7f, .9f, 5.6f), 0);
        Poner(s, "TiradorCerveza", new Vector3(-1.2f, Encimera, 3.25f), 180f);
        Poner(s, "CajaRegistradora", new Vector3(2.3f, Encimera, 3.2f), 160f);
        Poner(s, "Servilletero", new Vector3(.3f, Encimera, 2.95f), 0);
        Poner(s, "Servilletero", new Vector3(-2.4f, Encimera, 2.95f), 0);
        Poner(s, "BotellaAmbar", new Vector3(.9f, Encimera, 3.0f), 0);
        Poner(s, "Taza", new Vector3(1.3f, Encimera, 2.92f), 40f);
        // Taburetes delante de la barra
        for (int i = 0; i < 5; i++)
        {
            float x = -2.4f + i * 1.2f;
            GameObject asiento = Poner(s, "MesaTerraza", new Vector3(x, 0, 2.2f), 0, .52f, true);
            if (asiento != null) asiento.name = "Taburete";
        }
        // Mesas con sus sillas a los lados
        MesaComedor(s, new Vector3(-3.7f, 0, -2.6f), 90f);
        MesaComedor(s, new Vector3(3.7f, 0, -2.6f), 90f);
        Poner(s, "Pizarra", new Vector3(-4.6f, 0, 1.1f), 90f);
        Poner(s, "Macetero", new Vector3(4.8f, 0, -5.2f), 0);
        Poner(s, "Macetero", new Vector3(-4.8f, 0, -5.2f), 0);
        Letrero(s, "Desde 1987 en el cruce", new Vector3(5.36f, 1.9f, -2.6f), 1.8f, .5f, new Color(.12f, .22f, .15f), Dorado, 90f, .04f);
        Lamparas(s, 3);
    }

    static void InteriorCafe(Transform s)
    {
        Ambiente(s, new Color(.6f, .45f, .3f), new Color(.86f, .8f, .7f), new Color(1f, .8f, .58f));
        Poner(s, "Cafetera", new Vector3(-1.9f, Encimera, 3.3f), 180f);
        Poner(s, "Molinillo", new Vector3(-.9f, Encimera, 3.35f), 180f);
        Poner(s, "CajaRegistradora", new Vector3(2.2f, Encimera, 3.2f), 160f);
        for (int i = 0; i < 4; i++) Poner(s, "Taza", new Vector3(-.3f + i * .18f, Encimera, 3.4f), i * 25f);
        Poner(s, "Servilletero", new Vector3(1.1f, Encimera, 2.95f), 0);
        Poner(s, "VitrinaBolleria", new Vector3(4.1f, 0, 3.15f), 0, 1f, true);
        Poner(s, "Croissant", new Vector3(.6f, Encimera, 3.0f), 20f);
        // Estantes en la pared del fondo con tazas y bolsas de café
        for (int fila = 0; fila < 2; fila++)
        {
            float y = 1.7f + fila * .5f;
            Caja(s, "Estante", new Vector3(0, y, 5.72f), new Vector3(4.6f, .05f, .3f), Color(new Color(.36f, .22f, .12f)));
            for (int i = 0; i < 8; i++)
            {
                float x = -2f + i * .56f;
                if (fila == 0) Poner(s, "Taza", new Vector3(x, y + .025f, 5.7f), i * 40f);
                else Caja(s, "Bolsa de café", new Vector3(x, y + .14f, 5.7f), new Vector3(.16f, .26f, .1f),
                    Color(i % 2 == 0 ? new Color(.45f, .28f, .15f) : new Color(.82f, .7f, .5f)));
            }
        }
        // Mesas redondas de cafetería
        Vector3[] mesas = { new Vector3(-3.6f, 0, -1.2f), new Vector3(-3.6f, 0, -3.8f), new Vector3(3.6f, 0, -1.2f), new Vector3(3.6f, 0, -3.8f), new Vector3(0, 0, -.6f) };
        for (int i = 0; i < mesas.Length; i++)
        {
            Poner(s, "MesaTerraza", mesas[i], 0, 1f, true);
            Poner(s, "SillaTerraza", mesas[i] + new Vector3(-.6f, 0, 0), -90f, 1f, true);
            Poner(s, "SillaTerraza", mesas[i] + new Vector3(.6f, 0, 0), 90f, 1f, true);
            if (i % 2 == 0) Poner(s, "Taza", mesas[i] + new Vector3(.1f, .745f, 0), i * 50f);
            if (i == 1) Poner(s, "Tarta", mesas[i] + new Vector3(-.08f, .745f, .05f), 0, .6f);
        }
        Poner(s, "Pizarra", new Vector3(4.7f, 0, .9f), -90f);
        Poner(s, "Macetero", new Vector3(-4.8f, 0, 5.2f), 0);
        Poner(s, "Macetero", new Vector3(4.8f, 0, -5.2f), 0);
        Poner(s, "Props_Dustbin", new Vector3(-4.9f, 0, -5.3f), 0, .55f);
        Letrero(s, "Café del Norte", new Vector3(-5.36f, 1.9f, -1.8f), 2.2f, .55f, new Color(.2f, .13f, .09f), Crema, -90f, .04f);
        Lamparas(s, 3);
    }

    static void InteriorMascaras(Transform s)
    {
        Ambiente(s, new Color(.2f, .12f, .2f), new Color(.45f, .22f, .38f), new Color(1f, .72f, .9f));
        Poner(s, "VitrinaMostrador", new Vector3(-1.2f, 0, 3.15f), 0, 1f, true);
        Poner(s, "CajaRegistradora", new Vector3(2.2f, Encimera, 3.2f), 160f);
        Poner(s, "Perchero", new Vector3(-4.6f, 0, -1.2f), 90f, 1f, true);
        Poner(s, "Perchero", new Vector3(4.6f, 0, -1.2f), -90f, 1f, true);
        Poner(s, "Maniqui", new Vector3(-3.5f, 0, -4.4f), 20f);
        Poner(s, "Maniqui", new Vector3(3.5f, 0, -4.4f), -20f);
        Poner(s, "(Prb)Mirror1", new Vector3(5.38f, 1.2f, 2.0f), 90f);
        Poner(s, "Macetero", new Vector3(-4.8f, 0, 5.2f), 0);
        Lamparas(s, 2);
    }

    static void InteriorArmeria(Transform s)
    {
        Ambiente(s, new Color(.24f, .24f, .26f), new Color(.42f, .38f, .33f), new Color(1f, .9f, .78f));
        Poner(s, "ExpositorArmas", new Vector3(-5.35f, .4f, -1.0f), -90f);
        Poner(s, "ExpositorArmas", new Vector3(5.35f, .4f, -1.0f), 90f);
        Poner(s, "VitrinaMostrador", new Vector3(-3.6f, 0, -3.8f), 90f, 1f, true);
        Poner(s, "CajaRegistradora", new Vector3(2.3f, Encimera, 3.2f), 160f);
        Poner(s, "Monitor", new Vector3(1.4f, Encimera, 3.4f), 180f);
        Poner(s, "Archivador", new Vector3(4.6f, 0, 5.4f), 0, 1f, true);
        Letrero(s, "PROHIBIDO MANIPULAR LAS ARMAS SIN PERMISO", new Vector3(0, 2.3f, -5.84f), 3.2f, .28f,
            new Color(.85f, .2f, .16f), UnityEngine.Color.white, 180f, .03f, false);
        Lamparas(s, 2);
    }

    static void InteriorPiso(Transform s)
    {
        Ambiente(s, new Color(.5f, .36f, .24f), new Color(.82f, .78f, .7f), new Color(1f, .84f, .66f));
        // La cama de cajas de LocalesCiudad sigue siendo la que se usa para dormir: solo añadimos el resto
        Poner(s, "(Prb)Sofa", new Vector3(-3.9f, 0, -2.6f), 90f, 1f, true);
        Poner(s, "(Prb)CoffeTable", new Vector3(-2.4f, 0, -2.6f), 0, 1f, true);
        Poner(s, "(Prb)MediaConsole", new Vector3(-.4f, 0, -2.6f), -90f, 1f, true);
        Poner(s, "(Prb)Lamp", new Vector3(-4.8f, 1.8f, -4.7f), 0);
        Poner(s, "(Prb)Desk", new Vector3(3.7f, 0, -.6f), -90f, 1f, true);
        Poner(s, "(Prb)Chair1", new Vector3(3.0f, 0, -.6f), 90f, 1f, true);
        Poner(s, "Macetero", new Vector3(4.8f, 0, -5.2f), 0, .8f);
        Lamparas(s, 2);
    }

    static void InteriorTaller(Transform s)
    {
        Ambiente(s, new Color(.4f, .4f, .41f), new Color(.5f, .55f, .58f), new Color(.85f, .92f, 1f));
        Poner(s, "BancoTrabajo", new Vector3(-4.5f, 0, .2f), 90f, 1f, true);
        Poner(s, "BancoTrabajo", new Vector3(4.5f, 0, .2f), -90f, 1f, true);
        Poner(s, "CajaHerramientas", new Vector3(-4.7f, 0, -2.6f), 90f, 1f, true);
        Poner(s, "CajaHerramientas", new Vector3(4.7f, 0, -2.6f), -90f, 1f, true);
        Poner(s, "GatoHidraulico", new Vector3(-1.2f, 0, -1.4f), 25f);
        Poner(s, "Compresor", new Vector3(2.0f, 0, -4.9f), 0, 1f, true);
        Poner(s, "PilaNeumaticos", new Vector3(-4.6f, 0, -5.0f), 0, 1f, true);
        Poner(s, "PilaNeumaticos", new Vector3(-3.9f, 0, -5.2f), 40f, 1f, true);
        Poner(s, "Bidon", new Vector3(4.7f, 0, -5.1f), 0, 1f, true);
        Poner(s, "LlaveInglesa", new Vector3(.6f, Encimera, 3.0f), 30f);
        Poner(s, "CajaRegistradora", new Vector3(2.2f, Encimera, 3.2f), 160f);
        // Manchas de aceite en el suelo
        Caja(s, "Mancha", new Vector3(.4f, .002f, -2.0f), new Vector3(1.3f, .004f, .9f), Color(new Color(.16f, .16f, .17f)));
        Caja(s, "Mancha", new Vector3(-2.2f, .002f, -3.6f), new Vector3(.7f, .004f, .5f), Color(new Color(.18f, .18f, .19f)));
        Letrero(s, "PRECIOS SIN IVA · PAGO AL RECOGER", new Vector3(0, 2.3f, 5.84f), 3.4f, .3f, new Color(.95f, .76f, .12f), Tinta, 0, .03f, false);
        Lamparas(s, 3);
    }

    static void InteriorEstacion(Transform s)
    {
        Ambiente(s, new Color(.55f, .55f, .52f), new Color(.75f, .78f, .8f), new Color(.92f, .96f, 1f));
        Poner(s, "PanelHorarios", new Vector3(-5.3f, 1.5f, .2f), -90f);
        Texto(s, "SALIDAS", new Vector3(-5.2f, 2.65f, .2f), 1.2f, .2f, new Color(.95f, .62f, .2f));
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -3.4f : 3.4f;
            float z = i % 2 == 0 ? -2.6f : -.2f;
            Poner(s, "BancoEspera", new Vector3(x, 0, z), 0, 1f, true);
        }
        Poner(s, "MaquinaBilletes", new Vector3(4.9f, 0, 1.9f), -90f, 1f, true);
        Poner(s, "MaquinaBilletes", new Vector3(4.9f, 0, 2.8f), -90f, 1f, true);
        Poner(s, "Monitor", new Vector3(-1.6f, Encimera, 3.4f), 180f);
        Poner(s, "Monitor", new Vector3(1.6f, Encimera, 3.4f), 180f);
        Poner(s, "DispensadorAgua", new Vector3(-4.9f, 0, -5.1f), 0, 1f, true);
        Poner(s, "Props_Dustbin", new Vector3(4.9f, 0, -5.3f), 0, .55f);
        Lamparas(s, 3);
    }

    // Sala de espera del hospital o de la comisaría
    static void InteriorEspera(Transform s, bool hospital)
    {
        if (hospital) Ambiente(s, new Color(.78f, .8f, .78f), new Color(.86f, .92f, .9f), new Color(.94f, .98f, 1f));
        else Ambiente(s, new Color(.42f, .44f, .48f), new Color(.7f, .74f, .8f), new Color(.92f, .95f, 1f));
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -3.9f : 3.9f;
            float z = i % 2 == 0 ? -2.4f : .2f;
            Poner(s, "BancoEspera", new Vector3(x, 0, z), i < 2 ? 90f : -90f, 1f, true);
        }
        Poner(s, "Monitor", new Vector3(-1.4f, Encimera, 3.4f), 180f);
        Poner(s, "Monitor", new Vector3(1.4f, Encimera, 3.4f), 180f);
        Poner(s, "Carpetas", new Vector3(.2f, Encimera, 3.35f), 0, 1f);
        Poner(s, "Archivador", new Vector3(4.6f, 0, 5.4f), 0, 1f, true);
        Poner(s, "Archivador", new Vector3(3.95f, 0, 5.4f), 0, 1f, true);
        Poner(s, "DispensadorAgua", new Vector3(-4.9f, 0, -5.1f), 0, 1f, true);
        Poner(s, "Tablon", new Vector3(5.36f, 1.2f, -2.4f), 90f);
        Poner(s, "Macetero", new Vector3(4.8f, 0, -5.2f), 0, .9f);
        if (hospital)
        {
            Poner(s, "Camilla", new Vector3(-4.3f, 0, 4.6f), 90f, 1f, true);
            Letrero(s, "SILENCIO, POR FAVOR", new Vector3(0, 2.3f, -5.84f), 2.2f, .3f, new Color(.72f, .1f, .1f), UnityEngine.Color.white, 180f, .03f, false);
        }
        else
        {
            Letrero(s, "TURNO DE DENUNCIAS · ESPERE SU NÚMERO", new Vector3(0, 2.3f, -5.84f), 3.2f, .3f, new Color(.08f, .16f, .38f), UnityEngine.Color.white, 180f, .03f, false);
        }
        Lamparas(s, 3);
    }

    static void MesaComedor(Transform s, Vector3 centro, float giro)
    {
        Poner(s, "(Prb)LaunchTable", centro, giro, 1f, true);
        Vector3 lado = Quaternion.Euler(0, giro, 0) * Vector3.right;
        Vector3 largo = Quaternion.Euler(0, giro, 0) * Vector3.forward;
        for (int i = -1; i <= 1; i += 2)
        {
            Poner(s, "(Prb)DiningChair", centro + lado * .8f + largo * (i * .55f), giro - 90f, 1f, true);
            Poner(s, "(Prb)DiningChair", centro - lado * .8f + largo * (i * .55f), giro + 90f, 1f, true);
        }
        Poner(s, "Taza", centro + new Vector3(.1f, .72f, .2f), 0);
    }
}
