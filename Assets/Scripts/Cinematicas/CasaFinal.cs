using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Parte de los finales que pasa en la casa del protagonista:
//  - Prólogo (todos los finales): el último día, el calendario, el dinero sobre la mesa y la foto de la familia.
//  - Epílogo (distinto en cada final): el regreso a casa... o la casa vacía.
//
// Todo se coloca en coordenadas de la casa (origen en la puerta de la calle, +Z hacia el fondo),
// así que si se mueve la casa la cinemática sigue funcionando.
// La cámara es la del jugador, igual que en la entrega: el protagonista nunca se ve, la historia es en primera persona.
internal sealed class CasaFinal : IDisposable
{
    public const string NombreInterior = "Interior · Casa del protagonista";
    public const float DuracionPrologo = 14f;

    // Un plano de cámara: entre "inicio" y "fin" va de un punto a otro mirando de un foco a otro
    class Plano
    {
        public float inicio, fin, fov;
        public Vector3 desde, hasta, mirarDesde, mirarHasta;
        public bool enMano;   // planos subjetivos: se nota un poco la respiración
    }

    // Una frase de subtítulo. "familia" cambia el color para distinguir quién habla sin inventar nombres.
    class Linea
    {
        public float inicio, fin;
        public string texto;
        public bool familia;
    }

    // Punto de paso de un actor: en el instante "t" está en "p"
    class Marca
    {
        public float t;
        public Vector3 p;
    }

    public readonly bool Valida;
    public float DuracionEpilogo { get; private set; }

    readonly Transform casa;
    readonly Camera camara;
    readonly TipoFinal final;
    readonly int etica;
    readonly long dinero;
    readonly int objetivo;
    readonly GameObject escenario;

    readonly List<Plano> prologo = new List<Plano>();
    readonly List<Plano> epilogo = new List<Plano>();
    readonly List<Linea> lineasPrologo = new List<Linea>();
    readonly List<Linea> lineasEpilogo = new List<Linea>();
    readonly List<float> cortesPrologo = new List<float>();
    readonly List<float> cortesEpilogo = new List<float>();

    // Familia (solo si vuelve a casa)
    readonly Animator[] actores = new Animator[2];
    readonly PoseMovil[] poses = new PoseMovil[2];
    readonly List<Marca>[] recorridos = { new List<Marca>(), new List<Marca>() };
    readonly List<Marca>[] saltos = { new List<Marca>(), new List<Marca>() };   // cambios de sitio durante un fundido
    float abrazoDesde = -1, abrazoHasta = -1;

    // Para dejarlo todo como estaba
    GestorEdificios gestor;
    bool gestorActivo;
    readonly List<Renderer> rendersApagados = new List<Renderer>();
    readonly List<Light> lucesCasa = new List<Light>();
    readonly List<bool> lucesEncendidas = new List<bool>();
    readonly List<Light> lucesNuevas = new List<Light>();
    Material cristal;
    Color cristalColor, cristalEmision;
    Color ambienteAntes;
    AmbientMode modoAntes;
    bool luzPreparada;

    readonly List<Material> materiales = new List<Material>();
    readonly AudioSource sonido;
    readonly AudioClip puertaCerrando;
    bool puertaSonada;
    float mesa = .84f;
    string rotulo = "";

    public CasaFinal(Camera camara, Animator[] reparto, TipoFinal final, int etica, long dinero, int objetivo, AudioClip puertaCerrando)
    {
        this.camara = camara;
        this.final = final;
        this.etica = etica;
        this.dinero = dinero;
        this.objetivo = objetivo;
        this.puertaCerrando = puertaCerrando;
        GameObject interior = GameObject.Find(NombreInterior);
        if (interior == null) return;
        casa = interior.transform;
        Valida = true;

        escenario = new GameObject("Final · Casa");
        escenario.transform.SetParent(casa, false);
        sonido = escenario.AddComponent<AudioSource>();
        sonido.spatialBlend = 0;

        MedirMesa();
        DineroSobreLaMesa();
        if (FinalHistoria.FamiliaASalvo(final) && reparto != null)
        {
            for (int i = 0; i < 2 && i < reparto.Length; i++)
                actores[i] = CrearActor(reparto[i], i);
        }
        MontarPrologo();
        if (final == TipoFinal.Redencion) MontarRedencion();
        else if (final == TipoFinal.PrecioDelDinero) MontarPrecio();
        else if (final == TipoFinal.EnQueTeHasConvertido) MontarPerdido();
        else if (final == TipoFinal.ContraTodoPronostico) MontarSecreto();
        else MontarDemasiadoTarde();
        MostrarFamilia(false);
    }

    // ───────────────────────────── Preparación ─────────────────────────────

    void MedirMesa()
    {
        // Altura real de la mesa del comedor (lanzando un rayo hacia abajo); si falla, la medida del modelo
        Vector3 arriba = casa.TransformPoint(new Vector3(3.4f, 2f, 8f));
        RaycastHit golpe;
        if (Physics.Raycast(arriba, Vector3.down, out golpe, 2.5f))
        {
            float altura = casa.InverseTransformPoint(golpe.point).y;
            if (altura > .5f && altura < 1.2f) mesa = altura;
        }
    }

    // La bolsa con los fajos encima de la mesa: llena si hay dinero, casi vacía si no
    void DineroSobreLaMesa()
    {
        Material cuero = Material(new Color(.23f, .145f, .089f));
        Material billetes = Material(new Color(.64f, .75f, .56f));
        Vector3 centro = new Vector3(3.25f, mesa, 7.85f);
        Caja("Bolsa", centro + new Vector3(0, .1f, 0), new Vector3(.42f, .2f, .3f), cuero, 0);
        Caja("Asa", centro + new Vector3(0, .24f, 0), new Vector3(.16f, .04f, .04f), cuero, 0);
        int fajos = 10;
        if (dinero < objetivo) fajos = Mathf.Clamp(Mathf.RoundToInt(10f * dinero / Mathf.Max(1, objetivo)), 1, 9);
        for (int i = 0; i < fajos; i++)
        {
            float x = .35f + (i % 3) * .17f;
            float y = .025f + (i / 3) * .05f;
            float z = -.1f + ((i / 3) % 2) * .06f;
            Caja("Fajo de billetes", centro + new Vector3(x, y, z), new Vector3(.15f, .045f, .07f), billetes, 3 * i);
        }
    }

    Material Material(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader);
        m.color = color;
        materiales.Add(m);
        return m;
    }

    void Caja(string nombre, Vector3 centro, Vector3 tamaño, Material material, float giro)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        UnityEngine.Object.Destroy(pieza.GetComponent<Collider>());
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        pieza.transform.SetParent(escenario.transform, false);
        pieza.transform.localPosition = centro;
        pieza.transform.localRotation = Quaternion.Euler(0, giro, 0);
        pieza.transform.localScale = tamaño;
    }

    Animator CrearActor(Animator modelo, int indice)
    {
        if (modelo == null) return null;
        Animator actor = UnityEngine.Object.Instantiate(modelo, escenario.transform);
        actor.name = "Familia " + (indice + 1);
        AspectoPersonaje.Restaurar(actor.gameObject);
        if (indice == 0) AspectoPersonaje.Aplicar(actor.gameObject, "Pareja_Protagonista");   // la pareja del protagonista
        actor.applyRootMotion = false;
        actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        actor.SetBool("IsGrounded", true);
        foreach (Renderer r in actor.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = false;
        foreach (Collider c in actor.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (Rigidbody r in actor.GetComponentsInChildren<Rigidbody>()) { r.isKinematic = true; r.useGravity = false; }
        PoseMovil pose = actor.gameObject.AddComponent<PoseMovil>();
        if (pose.Vincular(actor)) poses[indice] = pose;
        return actor;
    }

    void MostrarFamilia(bool visible)
    {
        for (int i = 0; i < actores.Length; i++)
            if (actores[i] != null && actores[i].gameObject.activeSelf != visible) actores[i].gameObject.SetActive(visible);
    }

    // Enciende la casa aunque el jugador esté lejos y pone la luz propia de cada final
    void PrepararLuz()
    {
        if (luzPreparada) return;
        luzPreparada = true;
        gestor = UnityEngine.Object.FindAnyObjectByType<GestorEdificios>();
        if (gestor != null)
        {
            gestorActivo = gestor.enabled;
            gestor.enabled = false;   // que no apague la casa ni cambie las ventanas mientras dura el final
        }
        foreach (Renderer r in casa.GetComponentsInChildren<Renderer>(true))
        {
            if (r.enabled) continue;
            r.enabled = true;
            rendersApagados.Add(r);
        }
        foreach (Light l in casa.GetComponentsInChildren<Light>(true))
        {
            lucesCasa.Add(l);
            lucesEncendidas.Add(l.enabled);
        }
        foreach (Renderer r in casa.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name != "Cristal de ventana") continue;
            cristal = r.sharedMaterial;
            cristalColor = cristal.color;
            cristalEmision = cristal.GetColor("_EmissionColor");
            break;
        }
        ambienteAntes = RenderSettings.ambientLight;
        modoAntes = RenderSettings.ambientMode;
        RenderSettings.ambientMode = AmbientMode.Flat;

        // Cada final tiene su luz
        bool lamparas = true;
        Color ambiente, ventana, colorLuz;
        float intensidad;
        if (final == TipoFinal.ContraTodoPronostico)
        {
            // Amanecer: luz rosada y dorada, muy baja
            ambiente = new Color(.32f, .27f, .26f); ventana = new Color(1f, .72f, .6f);
            colorLuz = new Color(1f, .7f, .52f); intensidad = 3.6f;
        }
        else if (final == TipoFinal.Redencion)
        {
            ambiente = new Color(.36f, .29f, .22f); ventana = new Color(1f, .8f, .55f);
            colorLuz = new Color(1f, .76f, .46f); intensidad = 3.2f;
        }
        else if (final == TipoFinal.PrecioDelDinero)
        {
            ambiente = new Color(.24f, .24f, .25f); ventana = new Color(.6f, .64f, .68f);
            colorLuz = new Color(.95f, .93f, .88f); intensidad = 1.6f;
        }
        else if (final == TipoFinal.EnQueTeHasConvertido)
        {
            lamparas = false;
            ambiente = new Color(.09f, .11f, .16f); ventana = new Color(.22f, .32f, .52f);
            colorLuz = new Color(.55f, .68f, 1f); intensidad = 2.4f;
        }
        else
        {
            lamparas = false;
            ambiente = new Color(.06f, .06f, .07f); ventana = new Color(.06f, .08f, .12f);
            colorLuz = new Color(.72f, .74f, .8f); intensidad = 1.3f;
        }
        RenderSettings.ambientLight = ambiente;
        for (int i = 0; i < lucesCasa.Count; i++)
            if (lucesCasa[i] != null) lucesCasa[i].enabled = lamparas;
        if (cristal != null)
        {
            cristal.color = ventana;
            cristal.SetColor("_EmissionColor", ventana * 1.3f);
        }
        // Luz que entra por el ventanal del salón (con sombras suaves) y un relleno flojo en la cocina
        LuzNueva(new Vector3(4.9f, 2.3f, .45f), colorLuz, intensidad, 9f, true);
        LuzNueva(new Vector3(3.4f, 2.6f, 8.2f), Color.Lerp(colorLuz, Color.white, .4f), intensidad * .45f, 6f, false);
        if (!lamparas) LuzNueva(new Vector3(6.6f, 3.6f + 2.4f, 4.6f), colorLuz, intensidad * .5f, 6f, false);   // cuarto de los niños
    }

    void LuzNueva(Vector3 punto, Color color, float intensidad, float alcance, bool sombras)
    {
        GameObject objeto = new GameObject("Luz del final");
        objeto.transform.SetParent(escenario.transform, false);
        objeto.transform.localPosition = punto;
        Light luz = objeto.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = alcance;
        luz.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        lucesNuevas.Add(luz);
    }

    // ───────────────────────────── Ayudas para montar las escenas ─────────────────────────────

    void PlanoEn(List<Plano> lista, List<float> cortes, float inicio, float fin, Vector3 desde, Vector3 hasta,
        Vector3 mirarDesde, Vector3 mirarHasta, float fov, bool enMano, bool conFundido)
    {
        Plano p = new Plano();
        p.inicio = inicio; p.fin = fin; p.fov = fov;
        p.desde = desde; p.hasta = hasta; p.mirarDesde = mirarDesde; p.mirarHasta = mirarHasta;
        p.enMano = enMano;
        lista.Add(p);
        if (conFundido) cortes.Add(inicio);
    }

    void Decir(List<Linea> lista, float inicio, float fin, string texto, bool familia)
    {
        Linea l = new Linea();
        l.inicio = inicio; l.fin = fin; l.texto = texto; l.familia = familia;
        lista.Add(l);
    }

    void Paso(int actor, float t, Vector3 punto)
    {
        Marca m = new Marca();
        m.t = t; m.p = punto;
        recorridos[actor].Add(m);
    }

    // Detalles de la casa que se repiten entre finales (posiciones medidas en ConstruirCasaProtagonista)
    static readonly Vector3 FotoSalon = new Vector3(8.27f, 1.75f, .95f);
    static readonly Vector3 DibujoSalon = new Vector3(8.27f, 1.75f, 3.35f);
    static readonly Vector3 CalendarioCocina = new Vector3(8.27f, 1.7f, 7.8f);
    static readonly Vector3 Juguetes = new Vector3(6.6f, 3.6f + .3f, 4.6f);
    const float Ojos = 1.62f;

    // ───────────────────────────── Prólogo: el último día ─────────────────────────────
    // Tres planos fijos, casi sin movimiento: la cama vacía de los niños, el calendario y la mesa.
    // En el final secreto no hay dinero en la mesa: hay pistas.

    void MontarPrologo()
    {
        Vector3 bolsa = new Vector3(3.4f, mesa + .1f, 7.9f);
        PlanoEn(prologo, cortesPrologo, 0f, 4.4f, new Vector3(7.9f, 3.6f + 1.45f, 7.6f), new Vector3(7.7f, 3.6f + 1.4f, 7.3f),
            Juguetes, Juguetes + Vector3.back * .2f, 44f, false, false);
        PlanoEn(prologo, cortesPrologo, 4.4f, 9.2f, new Vector3(7.3f, 1.62f, 7.6f), new Vector3(7.75f, 1.68f, 7.74f),
            CalendarioCocina + Vector3.left * .02f, CalendarioCocina, 34f, false, true);
        PlanoEn(prologo, cortesPrologo, 9.2f, DuracionPrologo, new Vector3(2.0f, 1.6f, 6.7f), new Vector3(2.5f, 1.35f, 7.15f),
            bolsa + Vector3.right * .15f, bolsa, 40f, false, true);

        long faltan = Math.Max(0, objetivo - dinero);
        if (final == TipoFinal.ContraTodoPronostico)
        {
            Decir(lineasPrologo, 1.2f, 4f, "Treinta días buscando dinero...", false);
            Decir(lineasPrologo, 5.4f, 8.8f, "...cuando debería haberlos estado buscando a ellos.", false);
            Decir(lineasPrologo, 10.2f, 13.4f, "Ya sé dónde están. Esta vez no voy a pagar.", false);
        }
        else if (final == TipoFinal.Redencion)
        {
            Decir(lineasPrologo, 1.4f, 4f, "Mañana esta habitación no va a estar vacía.", false);
            Decir(lineasPrologo, 10.4f, 13.4f, "Cien mil. Y ni un euro que no pueda mirar a la cara.", false);
        }
        else if (final == TipoFinal.PrecioDelDinero)
        {
            Decir(lineasPrologo, 5.6f, 8.8f, "Último día.", false);
            Decir(lineasPrologo, 10.4f, 13.4f, "Está todo. No preguntes de dónde ha salido.", false);
        }
        else if (final == TipoFinal.EnQueTeHasConvertido)
        {
            // Casi en silencio: solo el dinero
            Decir(lineasPrologo, 10.8f, 13.4f, "Ha sido fácil. Demasiado fácil.", false);
        }
        else
        {
            Decir(lineasPrologo, 5.6f, 8.8f, "Último día.", false);
            Decir(lineasPrologo, 10.2f, 13.4f, "Faltan " + faltan.ToString("N0", new System.Globalization.CultureInfo("es-ES")) + " euros. Voy a ir igual.", false);
        }
    }

    // ───────────────────────────── Final 1: Redención — «El dibujo de la nevera» ─────────────────────────────
    // Idea: la casa está exactamente como la dejaron. Él no ha tocado nada para que la encuentren igual.
    // Primero se ve la casa desde dentro, esperando; luego entran y se oye la puerta.

    void MontarRedencion()
    {
        DuracionEpilogo = 56f;
        // La casa, quieta, desde el fondo del salón. Entran y se quedan mirando alrededor.
        PlanoEn(epilogo, cortesEpilogo, 0f, 10f, new Vector3(7.5f, 2.2f, 5.5f), new Vector3(7.1f, 2.05f, 5.1f),
            new Vector3(.9f, 1.15f, 1.2f), new Vector3(1.8f, 1.15f, 3.0f), 50f, false, false);
        Paso(0, .3f, new Vector3(.45f, 0, 1.0f)); Paso(0, 3.6f, new Vector3(2.3f, 0, 3.4f));
        Paso(1, 1.0f, new Vector3(-.2f, 0, .8f)); Paso(1, 5.0f, new Vector3(1.55f, 0, 3.9f));
        // Uno de ellos va hasta la cocina y se para delante del calendario
        Paso(0, 7.5f, new Vector3(2.3f, 0, 3.4f)); Paso(0, 12.5f, new Vector3(7.3f, 0, 7.5f));
        PlanoEn(epilogo, cortesEpilogo, 10f, 17f, new Vector3(4.6f, 1.55f, 6.0f), new Vector3(5.0f, 1.55f, 6.4f),
            new Vector3(7.3f, 1.4f, 7.4f), CalendarioCocina, 44f, false, true);
        Decir(lineasEpilogo, 13.6f, 16.6f, "Sigue tachado el mismo día.", true);
        // Plano subjetivo: se giran hacia él y se acercan despacio
        PlanoEn(epilogo, cortesEpilogo, 17f, 34f, new Vector3(.4f, Ojos, 1.0f), new Vector3(.6f, 1.6f, 1.25f),
            new Vector3(2.2f, 1.5f, 4.0f), new Vector3(1.1f, 1.48f, 2.3f), 52f, true, true);
        Saltar(0, 17f, new Vector3(3.6f, 0, 5.2f));
        Paso(0, 17f, new Vector3(3.6f, 0, 5.2f)); Paso(0, 21.5f, new Vector3(1.25f, 0, 2.3f));
        Paso(1, 17f, new Vector3(1.55f, 0, 3.9f)); Paso(1, 22.5f, new Vector3(-.1f, 0, 2.7f));
        Decir(lineasEpilogo, 18.5f, 21.4f, "No has tocado nada.", true);
        Decir(lineasEpilogo, 22.6f, 26f, "Quería que la encontrarais igual que la dejasteis.", false);
        // Silencio largo, solo la música
        Decir(lineasEpilogo, 29.4f, 33.6f, "Estás temblando.", true);
        // Detalles: el dibujo del salón y los juguetes, ahora con luz
        PlanoEn(epilogo, cortesEpilogo, 34f, 38.5f, new Vector3(7.15f, 1.75f, 3.15f), new Vector3(7.55f, 1.76f, 3.3f),
            DibujoSalon + Vector3.back * .05f, DibujoSalon, 38f, false, true);
        PlanoEn(epilogo, cortesEpilogo, 38.5f, 43f, new Vector3(6.6f, 3.6f + 1.5f, 7.9f), new Vector3(6.6f, 3.6f + 1.38f, 7.35f),
            Juguetes, Juguetes + Vector3.forward * .2f, 46f, false, true);
        // A la mañana siguiente: los dos junto al ventanal; la cámara se va hacia atrás muy despacio
        Saltar(0, 34f, new Vector3(4.45f, 0, .75f));
        Saltar(1, 34f, new Vector3(5.3f, 0, .8f));
        PlanoEn(epilogo, cortesEpilogo, 43f, DuracionEpilogo, new Vector3(6.6f, 1.55f, 2.45f), new Vector3(7.4f, 2.0f, 5.3f),
            new Vector3(4.9f, 1.35f, .7f), new Vector3(4.9f, 1.2f, .7f), 46f, false, true);
        Decir(lineasEpilogo, 46f, 49.5f, "¿Desayunas con nosotros?", true);
        Decir(lineasEpilogo, 50.5f, 53f, "Todos los días.", false);
        rotuloEpilogo = "Esa misma tarde";
    }

    // ───────────────────────────── Final 2: El precio del dinero — «Lo que dicen los vecinos» ─────────────────────────────
    // Idea: vuelven, pero uno sube directamente arriba sin mirarle. El otro se queda lejos, en la cocina.
    // La conversación es corta y se termina sin resolver nada. Él se queda solo con la bolsa.

    void MontarPrecio()
    {
        DuracionEpilogo = 52f;
        // Plano general desde el salón: entran; uno va directo a la escalera
        PlanoEn(epilogo, cortesEpilogo, 0f, 11f, new Vector3(6.2f, 1.7f, 2.0f), new Vector3(5.9f, 1.7f, 2.15f),
            new Vector3(.6f, 1.2f, 1.6f), new Vector3(-1.6f, 1.6f, 4.0f), 48f, false, false);
        Paso(1, .4f, new Vector3(-.2f, 0, .8f)); Paso(1, 3.0f, new Vector3(-2.25f, 0, 2.5f)); Paso(1, 9.5f, new Vector3(-2.25f, 3.6f, 7.9f));
        Paso(0, 1.6f, new Vector3(.5f, 0, 1.1f)); Paso(0, 6.5f, new Vector3(2.3f, 0, 6.9f));
        // Subjetivo: está al otro lado del salón, junto a la mesa
        PlanoEn(epilogo, cortesEpilogo, 11f, 32f, new Vector3(1.0f, Ojos, 2.2f), new Vector3(1.15f, Ojos, 2.6f),
            new Vector3(2.3f, 1.45f, 6.9f), new Vector3(2.4f, 1.45f, 6.95f), 46f, true, true);
        Decir(lineasEpilogo, 13f, 16.4f, "Los vecinos dicen cosas de ti.", true);
        Decir(lineasEpilogo, 18f, 20.6f, "Los vecinos no estaban allí.", false);
        Decir(lineasEpilogo, 23.2f, 25.4f, "No. Estabas tú.", true);
        Decir(lineasEpilogo, 28.2f, 31.6f, "Voy arriba. Mañana hablamos.", true);
        // Se va también. Solo queda la bolsa en la mesa.
        Paso(0, 29f, new Vector3(2.3f, 0, 6.9f)); Paso(0, 32f, new Vector3(-2.25f, 0, 2.6f)); Paso(0, 38f, new Vector3(-2.25f, 3.6f, 7.9f));
        Vector3 bolsa = new Vector3(3.4f, mesa + .1f, 7.9f);
        PlanoEn(epilogo, cortesEpilogo, 32f, 40f, new Vector3(4.6f, 1.3f, 8.6f), new Vector3(4.3f, 1.25f, 8.4f),
            bolsa, bolsa + Vector3.down * .05f, 40f, false, true);
        // Desde lo alto de la escalera, donde se han ido ellos: abajo, la casa a media luz y nadie
        PlanoEn(epilogo, cortesEpilogo, 40f, DuracionEpilogo, new Vector3(-2.3f, 4.0f, 7.3f), new Vector3(-2.3f, 4.1f, 7.5f),
            new Vector3(1.0f, .8f, 3.0f), new Vector3(1.0f, .9f, 2.6f), 52f, false, true);
        Saltar(0, 40f, new Vector3(-30f, 0, -30f));
        Saltar(1, 40f, new Vector3(-30f, 0, -30f));
        rotuloEpilogo = "Esa noche";
    }

    // ───────────────────────────── Final 3: ¿En qué te has convertido? — «La puerta abierta» ─────────────────────────────
    // Giro: la familia vuelve... y se marcha. No por lo que han oído, sino por lo que han visto en él.
    // El reproche cambia según lo que de verdad ha pasado en la partida.

    void MontarPerdido()
    {
        DuracionEpilogo = 62f;
        // Entran y se quedan en el recibidor, sin quitarse la ropa de la calle
        PlanoEn(epilogo, cortesEpilogo, 0f, 9f, new Vector3(6.8f, 1.75f, 4.6f), new Vector3(6.6f, 1.72f, 4.45f),
            new Vector3(.4f, 1.2f, 1.6f), new Vector3(.4f, 1.25f, 1.9f), 46f, false, false);
        Paso(0, .5f, new Vector3(.4f, 0, .9f)); Paso(0, 1.7f, new Vector3(.85f, 0, 2.05f));
        Paso(1, .8f, new Vector3(-.3f, 0, .7f)); Paso(1, 2.3f, new Vector3(-.15f, 0, 2.25f));
        // Él, sentado en el sofá con la bolsa: lo ven desde la puerta
        PlanoEn(epilogo, cortesEpilogo, 9f, 33f, new Vector3(3.45f, 1.2f, 2.2f), new Vector3(3.45f, 1.2f, 2.15f),
            new Vector3(.5f, 1.45f, 2.1f), new Vector3(.45f, 1.5f, 2.1f), 44f, true, true);
        Decir(lineasEpilogo, 11f, 13.8f, "Ya está. Se acabó.", false);
        Decir(lineasEpilogo, 16f, 20.6f, Reproche(), true);
        Paso(1, 18f, new Vector3(-.15f, 0, 2.25f)); Paso(1, 18.6f, new Vector3(-.6f, 0, 1.6f));
        Decir(lineasEpilogo, 22.6f, 25.4f, "Lo hice por vosotros.", false);
        Decir(lineasEpilogo, 28.4f, 32.6f, "Esta noche no nos quedamos.", true);
        // Se dan la vuelta y salen. Se oye la puerta.
        Paso(0, 33f, new Vector3(.85f, 0, 2.05f)); Paso(0, 35.5f, new Vector3(.3f, 0, -.2f));
        Paso(1, 33.4f, new Vector3(-.6f, 0, 1.6f)); Paso(1, 35.2f, new Vector3(-.1f, 0, -.3f));
        PlanoEn(epilogo, cortesEpilogo, 33f, 39f, new Vector3(3.45f, 1.2f, 2.2f), new Vector3(3.3f, 1.2f, 2.1f),
            new Vector3(.4f, 1.4f, 1.0f), new Vector3(.2f, 1.3f, .3f), 46f, true, false);
        Saltar(0, 39f, new Vector3(-30f, 0, -30f));
        Saltar(1, 39f, new Vector3(-30f, 0, -30f));
        segundaPuerta = 36.5f;
        // La foto de la familia; luego él, solo, y la cámara que se aleja
        PlanoEn(epilogo, cortesEpilogo, 39f, 45f, new Vector3(6.85f, 1.72f, 1.05f), new Vector3(7.4f, 1.74f, .98f),
            FotoSalon + Vector3.back * .05f, FotoSalon, 36f, false, true);
        PlanoEn(epilogo, cortesEpilogo, 45f, DuracionEpilogo, new Vector3(5.0f, 1.45f, 3.4f), new Vector3(7.3f, 2.45f, 5.4f),
            new Vector3(3.4f, .8f, 2.2f), new Vector3(3.4f, .75f, 2.2f), 46f, false, true);
        rotuloEpilogo = "Esa noche";
    }

    // Lo que le echan en cara, según lo que ha pasado de verdad (contadores de la partida)
    string Reproche()
    {
        if (!Progreso.Existe) return "Te miro y no sé quién eres.";
        Progreso p = Progreso.Instancia;
        if (p.Contador("civiles_asesinados") > 0) return "Lo de aquel hombre de la calle salió en las noticias. Eras tú.";
        if (p.Contador("delitos_descubiertos") > 0) return "La policía vino a preguntar por ti. Dos veces.";
        if (p.Contador("trabajos_ilegales") > 0) return "Ese dinero huele a lo que es.";
        return "Te miro y no sé quién eres.";
    }

    // ───────────────────────────── Final 4: Demasiado tarde — «Cuatro platos» ─────────────────────────────
    // Vuelve solo. Recorre la casa como un desconocido. Se sienta en la escalera. Nadie llama.

    void MontarDemasiadoTarde()
    {
        DuracionEpilogo = 54f;
        PlanoEn(epilogo, cortesEpilogo, 0f, 11f, new Vector3(0f, Ojos, .55f), new Vector3(1.3f, 1.6f, 2.9f),
            new Vector3(1.2f, 1.4f, 4f), new Vector3(5.0f, 1.2f, 2.4f), 54f, true, false);
        // La mesa puesta para cuatro, con la bolsa a medio llenar
        PlanoEn(epilogo, cortesEpilogo, 11f, 19f, new Vector3(1.9f, 1.55f, 6.75f), new Vector3(2.2f, 1.45f, 7.0f),
            new Vector3(3.4f, mesa, 8.0f), new Vector3(3.35f, mesa, 7.95f), 44f, true, true);
        PlanoEn(epilogo, cortesEpilogo, 19f, 25f, new Vector3(7.3f, 1.62f, 7.6f), new Vector3(7.7f, 1.66f, 7.72f),
            CalendarioCocina + Vector3.left * .02f, CalendarioCocina, 32f, false, true);
        PlanoEn(epilogo, cortesEpilogo, 25f, 32f, new Vector3(6.6f, 3.6f + 1.5f, 7.9f), new Vector3(6.6f, 3.6f + 1.42f, 7.5f),
            Juguetes, Juguetes + Vector3.forward * .15f, 46f, false, true);
        // Sentado en la escalera, mirando la puerta que no se abre
        PlanoEn(epilogo, cortesEpilogo, 32f, 44f, new Vector3(-2.3f, 1.95f, 4.2f), new Vector3(-2.3f, 1.9f, 4.1f),
            new Vector3(.2f, 1.1f, .2f), new Vector3(.25f, 1.05f, .2f), 48f, true, true);
        string reflexion;
        if (etica >= 60) reflexion = "Lo hice todo bien. Y no ha servido de nada.";
        else if (etica < 30) reflexion = "Vendí todo lo que era... y ni siquiera llegó.";
        else reflexion = "Un día más. Solo necesitaba un día más.";
        Decir(lineasEpilogo, 35.5f, 40.5f, reflexion, false);
        PlanoEn(epilogo, cortesEpilogo, 44f, DuracionEpilogo, new Vector3(7.4f, 2.3f, 5.4f), new Vector3(7.25f, 2.25f, 5.25f),
            new Vector3(-1.5f, 1f, 4f), new Vector3(-1.6f, 1f, 4f), 50f, false, true);
        rotuloEpilogo = "Esa noche";
    }

    // ───────────────────────────── Final 5 (secreto): Contra todo pronóstico — «Amanecer» ─────────────────────────────
    // Tras el rescate sin pagar, vuelven a casa al amanecer. Es el único final con los dos corriendo hacia él.

    void MontarSecreto()
    {
        DuracionEpilogo = 60f;
        PlanoEn(epilogo, cortesEpilogo, 0f, 9f, new Vector3(7.5f, 2.3f, 5.5f), new Vector3(7.0f, 2.1f, 5.0f),
            new Vector3(.9f, 1.15f, 1.2f), new Vector3(2.0f, 1.15f, 3.0f), 50f, false, false);
        Paso(0, .3f, new Vector3(.45f, 0, 1.0f)); Paso(0, 3.2f, new Vector3(2.4f, 0, 3.6f));
        Paso(1, .8f, new Vector3(-.2f, 0, .8f)); Paso(1, 4.2f, new Vector3(1.6f, 0, 4.1f));
        // Subjetivo: vienen hacia él deprisa (sprint corto)
        PlanoEn(epilogo, cortesEpilogo, 9f, 30f, new Vector3(.4f, Ojos, 1.0f), new Vector3(.55f, 1.6f, 1.2f),
            new Vector3(2.2f, 1.5f, 4.0f), new Vector3(1.0f, 1.5f, 2.2f), 54f, true, true);
        Paso(0, 10f, new Vector3(2.4f, 0, 3.6f)); Paso(0, 11.2f, new Vector3(1.15f, 0, 2.15f));
        Paso(1, 10.4f, new Vector3(1.6f, 0, 4.1f)); Paso(1, 11.8f, new Vector3(-.2f, 0, 2.65f));
        Decir(lineasEpilogo, 13f, 15.6f, "¿Cómo nos encontraste?", true);
        Decir(lineasEpilogo, 17f, 20.4f, "Dejé de buscar dinero. Empecé a buscaros a vosotros.", false);
        Decir(lineasEpilogo, 23.4f, 27.6f, "Se han llevado a todos. Ha salido en la radio.", true);
        // La ciudad: luz de amanecer por el ventanal, los dos mirando fuera
        Saltar(0, 30f, new Vector3(4.45f, 0, .75f));
        Saltar(1, 30f, new Vector3(5.3f, 0, .8f));
        PlanoEn(epilogo, cortesEpilogo, 30f, 38f, new Vector3(6.9f, 1.55f, 2.6f), new Vector3(6.5f, 1.55f, 2.4f),
            new Vector3(4.9f, 1.35f, .7f), new Vector3(4.85f, 1.45f, .5f), 44f, false, true);
        PlanoEn(epilogo, cortesEpilogo, 38f, 44f, new Vector3(7.15f, 1.75f, 3.15f), new Vector3(7.55f, 1.76f, 3.3f),
            DibujoSalon + Vector3.back * .05f, DibujoSalon, 38f, false, true);
        // Su reflexión depende de cómo ha llegado hasta aquí: el final secreto no borra lo que hizo
        string reflexion;
        if (etica >= 60) reflexion = "Lo hice a mi manera. Sin pagarles. Sin parecerme a ellos.";
        else if (etica >= 30) reflexion = "Los he traído de vuelta. Lo demás... tendré que arreglarlo con el tiempo.";
        else reflexion = "Les gané con sus propias armas. Ojalá no lo hubiera necesitado.";
        PlanoEn(epilogo, cortesEpilogo, 44f, DuracionEpilogo, new Vector3(2.0f, 2.0f, 5.4f), new Vector3(2.5f, 1.9f, 4.8f),
            new Vector3(4.9f, 1.2f, .6f), new Vector3(4.9f, 1.15f, .6f), 52f, false, true);
        Decir(lineasEpilogo, 46.5f, 52f, reflexion, false);
        rotuloEpilogo = "Amanecer";
    }

    float segundaPuerta = -1f;   // momento en que vuelve a sonar la puerta (cuando alguien se marcha)

    string rotuloEpilogo = "";

    void Saltar(int actor, float t, Vector3 punto)
    {
        Marca m = new Marca();
        m.t = t; m.p = punto;
        saltos[actor].Add(m);
    }

    // ───────────────────────────── Reproducción ─────────────────────────────

    public void Prologo(float t)
    {
        PrepararLuz();
        MostrarFamilia(false);
        Camara(prologo, t);
        rotulo = t > .5f && t < 4.2f ? "El último día del plazo" : "";
    }

    public void Epilogo(float t)
    {
        PrepararLuz();
        bool conFamilia = FinalHistoria.FamiliaASalvo(final);
        MostrarFamilia(conFamilia);
        if (!puertaSonada && t > .7f)
        {
            puertaSonada = true;
            if (puertaCerrando != null) sonido.PlayOneShot(puertaCerrando, .8f);
        }
        if (segundaPuerta > 0 && t > segundaPuerta)
        {
            segundaPuerta = -1f;
            if (puertaCerrando != null) sonido.PlayOneShot(puertaCerrando, 1f);
        }
        Camara(epilogo, t);
        if (conFamilia)
            for (int i = 0; i < actores.Length; i++) MoverActor(i, t);
        rotulo = t > .6f && t < 4.4f ? rotuloEpilogo : "";
    }

    void Camara(List<Plano> planos, float t)
    {
        Plano actual = planos[planos.Count - 1];
        for (int i = 0; i < planos.Count; i++)
            if (t >= planos[i].inicio && t < planos[i].fin) { actual = planos[i]; break; }
        float s = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(actual.inicio, actual.fin, t));
        Vector3 ojos = Vector3.Lerp(actual.desde, actual.hasta, s);
        Vector3 foco = Vector3.Lerp(actual.mirarDesde, actual.mirarHasta, s);
        if (actual.enMano)
            ojos += new Vector3(Mathf.Sin(t * .9f) * .012f, Mathf.Sin(t * 1.7f) * .01f, Mathf.Sin(t * .6f) * .008f);
        Vector3 mundoOjos = casa.TransformPoint(ojos);
        camara.transform.SetPositionAndRotation(mundoOjos, Quaternion.LookRotation(casa.TransformPoint(foco) - mundoOjos));
        camara.fieldOfView = actual.fov;
    }

    // Mueve a un familiar por sus puntos de paso: anda cuando se desplaza y, parado, mira a la cámara
    void MoverActor(int i, float t)
    {
        Animator actor = actores[i];
        if (actor == null) return;
        List<Marca> marcas = recorridos[i];
        // Si hay un salto (cambio de sitio durante un fundido) ya pasado, manda él
        Marca salto = null;
        foreach (Marca m in saltos[i]) if (t >= m.t) salto = m;
        Vector3 posicion = marcas.Count > 0 ? marcas[0].p : Vector3.zero;
        Vector3 direccion = Vector3.zero;
        bool andando = false;
        float velocidad = 0f;   // metros por segundo del tramo actual
        for (int k = 0; k < marcas.Count; k++)
        {
            if (t >= marcas[k].t) posicion = marcas[k].p;
            if (k + 1 < marcas.Count && t >= marcas[k].t && t < marcas[k + 1].t)
            {
                Vector3 a = marcas[k].p, b = marcas[k + 1].p;
                float f = (t - marcas[k].t) / (marcas[k + 1].t - marcas[k].t);
                posicion = Vector3.Lerp(a, b, f);
                Vector3 plano = new Vector3(b.x - a.x, 0, b.z - a.z);
                if (plano.magnitude > .05f)
                {
                    andando = true;
                    direccion = plano.normalized;
                    velocidad = plano.magnitude / (marcas[k + 1].t - marcas[k].t);
                }
            }
        }
        if (salto != null)
        {
            bool despuesDelSalto = true;
            foreach (Marca m in marcas) if (m.t > salto.t && t >= m.t) despuesDelSalto = false;
            if (despuesDelSalto && !andando) posicion = salto.p;
        }
        Transform raiz = actor.transform;
        raiz.position = casa.TransformPoint(posicion);
        // Andar normal hasta ~1,6 m/s; si el tramo es más rápido, mezcla con la carrera para que no patinen los pies
        float animacion = 0f;
        if (andando)
        {
            animacion = 1f;
            if (velocidad > 1.6f) animacion = Mathf.Lerp(1f, 7f, Mathf.InverseLerp(1.6f, 5f, velocidad));
        }
        actor.SetFloat("Speed", animacion);
        // Importante: al ocultar y volver a mostrar un personaje, Unity reinicia sus parámetros y
        // IsGrounded vuelve a false. Entonces se queda en la animación de salto (brazos abiertos, "en cruz").
        actor.SetBool("IsGrounded", true);
        Vector3 mirar;
        if (andando) mirar = casa.TransformDirection(direccion);
        else
        {
            mirar = camara.transform.position - raiz.position;
            mirar.y = 0;
            // De espaldas a la cámara en los planos de la ventana / la cocina: miran a otro sitio
            if (salto != null && t >= salto.t)
                mirar = final == TipoFinal.Redencion || final == TipoFinal.ContraTodoPronostico ? casa.TransformDirection(Vector3.back) : casa.TransformDirection(i == 0 ? Vector3.left : Vector3.right);
        }
        if (mirar.sqrMagnitude > .001f)
            raiz.rotation = Quaternion.Slerp(raiz.rotation, Quaternion.LookRotation(mirar.normalized), Time.unscaledDeltaTime * 3f);

        // Abrazo: los brazos van hacia los hombros de la cámara (el protagonista)
        PoseMovil pose = poses[i];
        if (pose != null && abrazoDesde > 0 && t > abrazoDesde && t < abrazoHasta + 1f)
        {
            pose.Restaurar();
            float peso = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(abrazoDesde, abrazoDesde + 1.6f, t))
                * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(abrazoHasta - .4f, abrazoHasta + .6f, t)));
            Vector3 hombro = camara.transform.position + Vector3.down * .31f;
            Vector3 lado = camara.transform.right * .26f;
            Vector3 hacia = (hombro - raiz.position); hacia.y = 0;
            pose.PosarMascara(raiz, hombro + lado, hombro - lado, pose.OrientarAgarre(hacia.normalized, Vector3.down), 1, peso, peso, .25f, hombro);
        }
    }

    // ───────────────────────────── Datos para la interfaz ─────────────────────────────

    public string Rotulo { get { return rotulo; } }

    // Fundido: negro al empezar cada parte, en los cortes marcados y al final del epílogo
    public float NegroPrologo(float t)
    {
        return Negro(t, DuracionPrologo, cortesPrologo, 1.2f);
    }

    public float NegroEpilogo(float t)
    {
        float finLento = final == TipoFinal.DemasiadoTarde ? 4f : 5f;
        return Negro(t, DuracionEpilogo, cortesEpilogo, finLento);
    }

    static float Negro(float t, float duracion, List<float> cortes, float finLento)
    {
        float negro = 1f - Mathf.Clamp01(t / 1f);
        foreach (float c in cortes)
            negro = Mathf.Max(negro, 1f - Mathf.Clamp01(Mathf.Abs(t - c) / .45f));
        negro = Mathf.Max(negro, Mathf.Clamp01((t - (duracion - finLento)) / finLento));
        return negro;
    }

    public bool SubtituloPrologo(float t, out string texto, out float segundos, out bool familia)
    {
        return Buscar(lineasPrologo, t, out texto, out segundos, out familia);
    }

    public bool SubtituloEpilogo(float t, out string texto, out float segundos, out bool familia)
    {
        return Buscar(lineasEpilogo, t, out texto, out segundos, out familia);
    }

    static bool Buscar(List<Linea> lineas, float t, out string texto, out float segundos, out bool familia)
    {
        foreach (Linea l in lineas)
        {
            if (t >= l.inicio && t < l.fin)
            {
                texto = l.texto; segundos = t - l.inicio; familia = l.familia;
                return true;
            }
        }
        texto = ""; segundos = 0; familia = false;
        return false;
    }

    // ───────────────────────────── Dejarlo todo como estaba ─────────────────────────────

    bool deshecho;

    public void Dispose()
    {
        if (deshecho) return;
        deshecho = true;
        if (luzPreparada)
        {
            RenderSettings.ambientLight = ambienteAntes;
            RenderSettings.ambientMode = modoAntes;
            for (int i = 0; i < lucesCasa.Count; i++)
                if (lucesCasa[i] != null) lucesCasa[i].enabled = lucesEncendidas[i];
            foreach (Renderer r in rendersApagados) if (r != null) r.enabled = false;
            if (cristal != null)
            {
                cristal.color = cristalColor;
                cristal.SetColor("_EmissionColor", cristalEmision);
            }
            if (gestor != null) gestor.enabled = gestorActivo;
        }
        foreach (Material m in materiales) UnityEngine.Object.Destroy(m);
        if (escenario != null) UnityEngine.Object.Destroy(escenario);
    }
}
