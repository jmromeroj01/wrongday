using System.Collections.Generic;
using UnityEngine;

// Construye el interior de un EdificioVisitable cuando el jugador entra y guarda los puntos que necesita GestorEdificios.
// Coordenadas locales del interior: el origen es el centro de la puerta (en el suelo), Z va hacia dentro
// del edificio y X hacia los lados. La planta baja está a y=0 y cada planta sube AltoPlanta metros.
//
// - Tiendas y restaurantes: una sala con mostrador o barra.
// - Casas: dos plantas con escalera. Abajo recibidor, salón, cocina-comedor y aseo; arriba dormitorios y baño.
// - Pisos: portal con ascensor y, en cada planta, una vivienda (salón-cocina, dormitorio y baño).
// Las viviendas se amueblan con el pack House Interior según su estilo (ver EstiloInterior y Habitacion).
public class InteriorEdificio
{
    public const float Profundidad = -100f;   // el interior se crea 100 m por debajo del edificio
    public const float AltoPlanta = 3.6f;
    // Puerta del pack escalada (1,3 x 1,1): deja un paso de 1,30 x 2,31 m, de sobra para el jugador (cápsula de 1 x 2 m)
    public const float AnchoPuerta = 1.46f;
    public const float AltoPuerta = 2.38f;
    public static readonly Vector3 EscalaPuerta = new Vector3(1.3f, 1.1f, 1f);

    public Transform raiz;
    public PuertaInteractiva[] puertasSalida;
    public float anchoHueco;
    public Transform[] plantas;               // un grupo por planta (se apagan las que no se ven)
    public bool tieneAscensor;
    public Vector3 cabina;                    // centro de la cabina del ascensor en planta baja (local)
    public Transform[] puertasAscensor;       // dos hojas por planta
    public bool fijo;                         // interior que ya está en la escena (casa del protagonista): no se borra
    public bool escalera;                     // casa de dos plantas: se ven las dos a la vez

    // Para el ciclo de día y noche (lo actualiza GestorEdificios)
    public Material ventanas;
    public List<Light> luces = new List<Light>();
    public List<float> intensidades = new List<float>();

    float ancho, fondo, centroX;
    System.Random azar;
    GestorEdificios gestor;
    EstiloInterior estilo;

    static readonly Dictionary<int, Material> materiales = new Dictionary<int, Material>();

    // ───────────────────────────── Construcción ─────────────────────────────

    public static InteriorEdificio Construir(EdificioVisitable edificio, GestorEdificios gestor)
    {
        InteriorEdificio i = new InteriorEdificio();
        i.gestor = gestor;
        int semilla = edificio.name.GetHashCode() ^ Mathf.RoundToInt(edificio.transform.position.x * 7 + edificio.transform.position.z * 13);
        i.azar = new System.Random(semilla);
        i.ancho = edificio.ancho;
        i.fondo = edificio.fondo;
        i.centroX = edificio.desplazamiento;
        bool doble = edificio.puertas != null && edificio.puertas.Length > 1;
        i.anchoHueco = doble ? AnchoPuerta * 2f : AnchoPuerta;
        i.ventanas = Decorado.Brillo(new Color(.62f, .78f, .9f), 1.3f);

        // Estilo de la vivienda (el del Inspector o uno fijo para este edificio)
        EstiloVivienda tipoEstilo = edificio.estilo;
        if (tipoEstilo == EstiloVivienda.Automatico)
            tipoEstilo = edificio.tipo == TipoEdificio.Casa ? EstiloInterior.ParaCasa(semilla) : EstiloInterior.ParaPiso(semilla);
        i.estilo = EstiloInterior.Crear(tipoEstilo);

        GameObject raiz = new GameObject("Interior · " + edificio.nombre);
        Vector3 posicion = edificio.umbral.position;
        posicion.y = Profundidad;
        raiz.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(-edificio.Fuera));
        i.raiz = raiz.transform;

        int plantas = edificio.plantas;
        if (edificio.tipo == TipoEdificio.Casa) plantas = 2;
        if (edificio.tipo == TipoEdificio.Tienda || edificio.tipo == TipoEdificio.Restaurante) plantas = 1;
        i.plantas = new Transform[plantas];
        for (int p = 0; p < plantas; p++)
        {
            GameObject grupo = new GameObject(p == 0 ? "Planta baja" : "Planta " + p);
            grupo.transform.SetParent(i.raiz, false);
            grupo.transform.localPosition = new Vector3(0, p * AltoPlanta, 0);
            i.plantas[p] = grupo.transform;
        }

        if (edificio.tipo == TipoEdificio.Casa)
        {
            i.escalera = true;
            i.Casa();
        }
        else
        {
            i.Estructura(edificio.tipo);
            if (edificio.tipo == TipoEdificio.Tienda) i.Tienda();
            if (edificio.tipo == TipoEdificio.Restaurante) i.Restaurante();
            if (edificio.tipo == TipoEdificio.Pisos) i.Pisos();
        }
        i.PuertaDeSalida(edificio);
        i.ApuntarLuces();
        SinParpadeo.Arreglar(i.raiz);   // paredes y marcos en el mismo plano no parpadean
        return i;
    }

    // Interior hecho a mano en la escena (casa del protagonista): solo se apuntan sus piezas
    public static InteriorEdificio DesdeEscena(EdificioVisitable edificio)
    {
        InteriorEdificio i = new InteriorEdificio();
        i.fijo = true;
        i.escalera = true;
        i.raiz = edificio.interiorFijo;
        i.anchoHueco = AnchoPuerta;
        i.plantas = new Transform[] { edificio.interiorFijo };
        List<PuertaInteractiva> salida = new List<PuertaInteractiva>();
        foreach (PuertaInteractiva puerta in edificio.interiorFijo.GetComponentsInChildren<PuertaInteractiva>(true))
            if (puerta.name == "Puerta de la calle") salida.Add(puerta);
        i.puertasSalida = salida.ToArray();
        foreach (Renderer r in edificio.interiorFijo.GetComponentsInChildren<Renderer>(true))
            if (r.name == "Cristal de ventana") { i.ventanas = r.sharedMaterial; break; }
        i.ApuntarLuces();
        return i;
    }

    void ApuntarLuces()
    {
        luces.Clear();
        intensidades.Clear();
        foreach (Light luz in raiz.GetComponentsInChildren<Light>(true))
        {
            luces.Add(luz);
            intensidades.Add(luz.intensity);
        }
    }

    public Vector3 PuntoDeEntrada()
    {
        return raiz.TransformPoint(new Vector3(0, 1.05f, 1.3f));
    }

    public float GiroHaciaDentro()
    {
        return raiz.eulerAngles.y;
    }

    // Paredes, suelo y techo de cada planta (tiendas, restaurantes y pisos).
    // En la fachada de la planta baja queda el hueco de la puerta.
    void Estructura(TipoEdificio tipo)
    {
        Color pared = Elegir(new Color(.86f, .82f, .74f), new Color(.78f, .84f, .86f), new Color(.88f, .8f, .7f), new Color(.8f, .78f, .84f));
        Color suelo = tipo == TipoEdificio.Pisos ? new Color(.72f, .7f, .66f)
            : Elegir(new Color(.62f, .6f, .56f), new Color(.45f, .32f, .22f), new Color(.75f, .74f, .7f));
        float izquierda = centroX - ancho * .5f, derecha = centroX + ancho * .5f;

        for (int p = 0; p < plantas.Length; p++)
        {
            Transform t = plantas[p];
            Caja(t, "Suelo", new Vector3(centroX, -.1f, fondo * .5f), new Vector3(ancho, .2f, fondo), suelo, true);
            Caja(t, "Techo", new Vector3(centroX, 3.35f, fondo * .5f), new Vector3(ancho, .1f, fondo), estilo.techo, false);
            Muro(t, new Vector3(izquierda - .1f, 0, 0), new Vector3(izquierda - .1f, 0, fondo), 3.4f, .2f, pared, null);
            Muro(t, new Vector3(derecha + .1f, 0, 0), new Vector3(derecha + .1f, 0, fondo), 3.4f, .2f, pared, null);
            Caja(t, "Pared del fondo", new Vector3(centroX, 1.7f, fondo + .1f), new Vector3(ancho + .4f, 3.4f, .2f), pared, true);
            if (p == 0) Muro(t, new Vector3(izquierda - .2f, 0, -.1f), new Vector3(derecha + .2f, 0, -.1f), 3.4f, .2f, pared, new float[] { 0 }, anchoHueco);
            else Caja(t, "Fachada", new Vector3(centroX, 1.7f, -.1f), new Vector3(ancho + .4f, 3.4f, .2f), pared, true);
            Caja(t, "Rodapié", new Vector3(izquierda + .01f, .06f, fondo * .5f), new Vector3(.04f, .12f, fondo), new Color(.3f, .25f, .2f), false);
            Caja(t, "Rodapié", new Vector3(derecha - .01f, .06f, fondo * .5f), new Vector3(.04f, .12f, fondo), new Color(.3f, .25f, .2f), false);

            // En las plantas de viviendas la luz y las ventanas las pone la propia vivienda
            if (tipo == TipoEdificio.Pisos && p > 0) continue;
            for (float z = 2.2f; z < fondo - 1.5f; z += 3.2f)
            {
                Ventana(t, new Vector3(izquierda, 0, z), Vector3.right, 1.4f);
                Ventana(t, new Vector3(derecha, 0, z), Vector3.left, 1.4f);
            }
            for (float z = fondo * .3f; z < fondo; z += fondo * .45f)
            {
                Caja(t, "Plafón", new Vector3(centroX, 3.28f, z), new Vector3(1.1f, .04f, 1.1f), Emisivo(new Color(1f, .92f, .78f)), false);
                Decorado.Luz(t, new Vector3(centroX, 2.9f, z), new Color(1f, .9f, .78f), 2.2f, Mathf.Clamp(Mathf.Max(ancho, fondo) * .8f, 6f, 14f), false);
            }
        }
    }

    // Puerta (o puertas) de la calle vista desde dentro. Se abre hacia dentro del local.
    void PuertaDeSalida(EdificioVisitable edificio)
    {
        GameObject modelo = gestor.PuertaPara(edificio.tipo);
        if (modelo == null)
        {
            puertasSalida = new PuertaInteractiva[0];
            return;
        }
        int hojas = anchoHueco > AnchoPuerta + .1f ? 2 : 1;
        puertasSalida = new PuertaInteractiva[hojas];
        for (int h = 0; h < hojas; h++)
        {
            // Mirando hacia la calle (-Z). En las dobles la hoja de la izquierda (vista desde dentro) va espejada
            // para que cada una tenga la bisagra en su lado de fuera.
            float x = 0f;
            if (hojas == 2) x = h == 0 ? -AnchoPuerta * .5f : AnchoPuerta * .5f;
            PuertaInteractiva control = PuertaDePaso(plantas[0], modelo, new Vector3(x, 0, -.07f), Vector3.back, false, false);
            control.name = "Puerta de la calle";
            if (h == 1) control.transform.localScale = new Vector3(-EscalaPuerta.x, EscalaPuerta.y, EscalaPuerta.z);
            control.soloPorCodigo = true;
            puertasSalida[h] = control;
        }
    }

    // Puerta del pack del tamaño correcto. "mira" es la cara de la puerta: la hoja se abre hacia el lado contrario.
    public static PuertaInteractiva PuertaDePaso(Transform padre, GameObject modelo, Vector3 posicion, Vector3 mira, bool abierta, bool conLlave)
    {
        GameObject puerta = Object.Instantiate(modelo, padre);
        puerta.name = "Puerta";
        puerta.transform.SetLocalPositionAndRotation(posicion, Quaternion.LookRotation(mira));
        puerta.transform.localScale = EscalaPuerta;
        PuertaInteractiva control = puerta.GetComponent<PuertaInteractiva>();
        control.soloPorCodigo = false;
        control.abrirAlAcercarse = false;
        control.cerradaConLlave = conLlave;
        control.empiezaAbierta = abierta;
        return control;
    }

    // ───────────────────────────── Tiendas y bares ─────────────────────────────

    void Tienda()
    {
        Transform t = plantas[0];
        float izquierda = centroX - ancho * .5f, derecha = centroX + ancho * .5f;
        // Mostrador con caja registradora al fondo
        float largo = Mathf.Min(4f, ancho - 3f);
        float zMostrador = fondo - 1.9f;
        Caja(t, "Mostrador", new Vector3(centroX, .5f, zMostrador), new Vector3(largo, 1f, .7f), Elegir(new Color(.35f, .22f, .14f), new Color(.2f, .3f, .35f)), true);
        Caja(t, "Encimera", new Vector3(centroX, 1.03f, zMostrador), new Vector3(largo + .1f, .06f, .8f), new Color(.85f, .84f, .8f), false);
        Caja(t, "Caja registradora", new Vector3(centroX + largo * .3f, 1.18f, zMostrador), new Vector3(.4f, .25f, .35f), new Color(.15f, .15f, .17f), false);
        Caja(t, "Pantalla", new Vector3(centroX + largo * .3f, 1.42f, zMostrador - .05f), new Vector3(.3f, .2f, .03f), Emisivo(new Color(.3f, .7f, 1f)), false);
        Estanteria(t, new Vector3(centroX - 1f, 0, fondo - .3f), 0, 2.2f);
        Estanteria(t, new Vector3(centroX + 1.3f, 0, fondo - .3f), 0, 1.6f);
        // Estanterías en las paredes laterales y una góndola en el centro si cabe
        for (float z = 1.8f; z < zMostrador - 1.2f; z += 2.2f)
        {
            Estanteria(t, new Vector3(izquierda + .3f, 0, z), 90, 1.9f);
            Estanteria(t, new Vector3(derecha - .3f, 0, z), -90, 1.9f);
        }
        if (ancho > 8f && fondo > 7f)
        {
            Caja(t, "Góndola", new Vector3(centroX, .7f, fondo * .45f), new Vector3(1.0f, 1.4f, Mathf.Min(3f, fondo - 5f)), new Color(.9f, .9f, .9f), true);
            for (int i = 0; i < 6; i++)
                Caja(t, "Producto", new Vector3(centroX + (i % 2 == 0 ? -.4f : .4f), 1.48f, fondo * .45f - 1f + (i / 2) * .9f),
                    new Vector3(.25f, .18f, .3f), ColorProducto(), false);
        }
        PlantaSimple(t, new Vector3(izquierda + .6f, 0, zMostrador + .2f));
        Felpudo(t);
    }

    void Restaurante()
    {
        Transform t = plantas[0];
        float derecha = centroX + ancho * .5f;
        // Barra al fondo con taburetes
        float largo = Mathf.Min(5f, ancho - 2.5f);
        float zBarra = fondo - 1.8f;
        Caja(t, "Barra", new Vector3(centroX, .55f, zBarra), new Vector3(largo, 1.1f, .6f), new Color(.3f, .18f, .1f), true);
        Caja(t, "Encimera", new Vector3(centroX, 1.13f, zBarra), new Vector3(largo + .2f, .06f, .75f), new Color(.15f, .15f, .15f), false);
        for (float x = -largo * .5f + .5f; x < largo * .5f; x += 1f)
            Cilindro(t, "Taburete", new Vector3(centroX + x, .38f, zBarra - .7f), .38f, .76f, new Color(.6f, .12f, .1f));
        Estanteria(t, new Vector3(centroX, 0, fondo - .3f), 0, Mathf.Min(3f, largo));
        // Mesas con sillas
        for (float z = 1.9f; z < zBarra - 1.6f; z += 2.1f)
            for (float x = centroX - ancho * .5f + 1.4f; x < derecha - 1.2f; x += 2.4f)
            {
                if (Mathf.Abs(x) < 1.2f && z < 2.8f) continue;   // deja libre la entrada
                Cilindro(t, "Mesa", new Vector3(x, .74f, z), .9f, .05f, new Color(.85f, .82f, .76f));
                Caja(t, "Pie de mesa", new Vector3(x, .37f, z), new Vector3(.1f, .74f, .1f), new Color(.2f, .2f, .2f), true);
                Decorado.Mueble("Chair2", t, new Vector3(x - .7f, 0, z), Vector3.right);
                Decorado.Mueble("Chair2", t, new Vector3(x + .7f, 0, z), Vector3.left);
            }
        PlantaSimple(t, new Vector3(derecha - .6f, 0, zBarra + .1f));
        Felpudo(t);
    }

    // ───────────────────────────── Casas ─────────────────────────────

    // Distribución (vista desde la puerta):
    //   Planta baja: salón delante (con la puerta de la calle) y la escalera a la derecha;
    //                al fondo cocina-comedor y, si hay sitio, un aseo.
    //   Planta alta: pasillo al fondo que sale de la escalera; delante, los dormitorios y el baño.
    void Casa()
    {
        Transform baja = plantas[0];
        Transform alta = plantas[1];
        float L = centroX - ancho * .5f, R = centroX + ancho * .5f, D = fondo;
        float xs = R - 1.45f;                         // franja de la escalera: de xs a R
        const float inicioEscalera = 1.5f;
        const int peldaños = 18;
        const float huella = .28f, tabica = AltoPlanta / 18f;
        float finEscalera = inicioEscalera + huella * peldaños;
        float zc = Mathf.Clamp(D * .58f, 4.4f, D - 3.2f);    // tabique entre el salón y la cocina
        bool aseoAbajo = xs - L >= 6.6f;
        float xb = aseoAbajo ? xs - 2.5f : xs;               // límite cocina / aseo
        float zr = D - 1.56f;                                // tabique entre dormitorios y pasillo de arriba

        Color paredBaja = estilo.paredSalon, paredAlta = estilo.paredDormitorio;

        // ── Estructura de la planta baja ──
        Caja(baja, "Forjado", new Vector3(centroX, -.1f, D * .5f), new Vector3(ancho, .2f, D), new Color(.5f, .45f, .4f), true);
        Muro(baja, new Vector3(L - .2f, 0, -.1f), new Vector3(R + .2f, 0, -.1f), AltoPlanta, .2f, paredBaja, new float[] { 0 }, anchoHueco);
        Muro(baja, new Vector3(L - .1f, 0, 0), new Vector3(L - .1f, 0, D), AltoPlanta, .2f, paredBaja, null);
        Muro(baja, new Vector3(R + .1f, 0, 0), new Vector3(R + .1f, 0, D), AltoPlanta, .2f, paredBaja, null);
        Caja(baja, "Pared del fondo", new Vector3(centroX, AltoPlanta * .5f, D + .1f), new Vector3(ancho + .4f, AltoPlanta, .2f), paredBaja, true);
        float xCocina = (L + xb) * .5f;
        float xAseo = (xb + xs) * .5f;
        // Tabique salón / cocina: un paso ancho sin puerta a la cocina y la puerta del aseo
        if (aseoAbajo)
        {
            Muro(baja, new Vector3(L, 0, zc), new Vector3(xs, 0, zc), 3.4f, .12f, paredBaja, new float[] { xCocina, xAseo }, new float[] { 1.8f, AnchoPuerta });
            Muro(baja, new Vector3(xb, 0, zc), new Vector3(xb, 0, D), 3.4f, .12f, estilo.paredCocina, null);
        }
        else
        {
            Muro(baja, new Vector3(L, 0, zc), new Vector3(xs, 0, zc), 3.4f, .12f, paredBaja, new float[] { xCocina }, new float[] { 1.8f });
        }
        Muro(baja, new Vector3(xs, 0, zc), new Vector3(xs, 0, D), 3.4f, .12f, paredBaja, null);

        // Escalera junto a la pared derecha, con barandilla hacia el salón
        Color madera = new Color(.42f, .28f, .17f);
        float xPeldaño = (xs + R) * .5f;
        for (int i = 0; i < peldaños; i++)
            Caja(baja, "Peldaño", new Vector3(xPeldaño, tabica * (i + .5f), inicioEscalera + huella * (i + .5f)),
                new Vector3(R - xs - .06f, tabica, huella), madera, true);
        Caja(baja, "Zanca", new Vector3(xs + .03f, AltoPlanta * .5f - .3f, (inicioEscalera + finEscalera) * .5f), new Vector3(.06f, .5f, finEscalera - inicioEscalera), madera * .8f, false);
        float finBarandilla = Mathf.Min(zc, finEscalera);
        for (float z = inicioEscalera + 1.1f; z < finBarandilla; z += .45f)
        {
            float alturaPeldaño = Mathf.Clamp01((z - inicioEscalera) / (finEscalera - inicioEscalera)) * AltoPlanta;
            Caja(baja, "Barrote", new Vector3(xs + .05f, alturaPeldaño + .45f, z), new Vector3(.04f, .9f, .04f), madera * .7f, true);
        }

        // ── Estructura de la planta alta: forjado con el hueco de la escalera ──
        Color techo = estilo.techo;
        Caja(alta, "Forjado", new Vector3((L + xs) * .5f, -.1f, D * .5f), new Vector3(xs - L, .2f, D), techo, true);
        Caja(alta, "Forjado", new Vector3((xs + R) * .5f, -.1f, inicioEscalera * .5f), new Vector3(R - xs, .2f, inicioEscalera), techo, true);
        Caja(alta, "Forjado", new Vector3((xs + R) * .5f, -.1f, (finEscalera + D) * .5f), new Vector3(R - xs, .2f, D - finEscalera), techo, true);
        Caja(alta, "Techo", new Vector3(centroX, 3.35f, D * .5f), new Vector3(ancho, .1f, D), techo, false);
        Caja(alta, "Fachada", new Vector3(centroX, 1.7f, -.1f), new Vector3(ancho + .4f, 3.4f, .2f), paredAlta, true);
        Muro(alta, new Vector3(L - .1f, 0, 0), new Vector3(L - .1f, 0, D), 3.4f, .2f, paredAlta, null);
        Muro(alta, new Vector3(R + .1f, 0, 0), new Vector3(R + .1f, 0, D), 3.4f, .2f, paredAlta, null);
        Caja(alta, "Pared del fondo", new Vector3(centroX, 1.7f, D + .1f), new Vector3(ancho + .4f, 3.4f, .2f), paredAlta, true);
        // Barandilla alrededor del hueco
        Caja(alta, "Barandilla", new Vector3((xs + R) * .5f, .95f, inicioEscalera - .03f), new Vector3(R - xs, .06f, .05f), madera, false);
        Caja(alta, "Protección", new Vector3((xs + R) * .5f, .5f, inicioEscalera - .03f), new Vector3(R - xs, 1f, .04f), Decorado.MaterialDe("(Mat)Glass") ?? Decorado.Color(new Color(.8f, .9f, .95f)), true);

        // Habitaciones de arriba: principal, infantil (si cabe) y baño
        float ancho1 = xs - L;
        List<float> limites = new List<float>();
        limites.Add(L);
        bool infantil = ancho1 >= 9.6f;
        bool bañoArriba = ancho1 >= 6.4f || !aseoAbajo;
        if (infantil) { limites.Add(L + ancho1 * .42f); limites.Add(xs - 2.7f); }
        else if (bañoArriba && ancho1 >= 6.4f) limites.Add(xs - 2.7f);
        limites.Add(xs);
        // Puertas desde el pasillo, en el centro de cada habitación
        float[] huecos = new float[limites.Count - 1];
        for (int i = 0; i < huecos.Length; i++) huecos[i] = Mathf.Clamp((limites[i] + limites[i + 1]) * .5f, limites[i] + .9f, limites[i + 1] - .9f);
        float[] anchos = new float[huecos.Length];
        for (int i = 0; i < anchos.Length; i++) anchos[i] = AnchoPuerta;
        Muro(alta, new Vector3(L, 0, zr), new Vector3(xs, 0, zr), 3.4f, .12f, paredAlta, huecos, anchos);
        for (int i = 1; i < limites.Count - 1; i++)
            Muro(alta, new Vector3(limites[i], 0, 0), new Vector3(limites[i], 0, zr), 3.4f, .12f, paredAlta, null);
        // Las habitaciones de arriba se cierran del todo contra el hueco de la escalera (antes solo había un cristal de 1 m)
        Muro(alta, new Vector3(xs, 0, 0), new Vector3(xs, 0, zr), 3.4f, .12f, paredAlta, null);

        GameObject modeloPuerta = gestor.PuertaPara(TipoEdificio.Casa);

        // ── Planta baja amueblada ──
        Habitacion salon = new Habitacion(baja, "Salón", L, xs, 0, zc - .06f, estilo, azar);
        salon.alturaTecho = 3.4f;
        salon.ReservarPuerta(Vector3.zero);
        salon.ReservarPuerta(new Vector3(xCocina, 0, zc - .06f), 1.8f);
        salon.paredAbierta[3] = true;   // el lado de la escalera solo tiene barandilla: ni cuadros ni muebles ahí
        if (aseoAbajo) salon.ReservarPuerta(new Vector3(xAseo, 0, zc - .06f));
        salon.Reservar(new Bounds(new Vector3(xs - .5f, 1f, inicioEscalera * .5f + .4f), new Vector3(1.2f, 2f, inicioEscalera + .8f)));   // pie de la escalera
        salon.Poner("ShoeRack", 0, -1.6f);
        if (L < -2.2f) Decorado.EnPared("CoatHanger", baja, new Vector3(Mathf.Max(L + .5f, -2.2f), 0, 0), Vector3.forward, 1.75f);
        VentanaConCortinas(salon, 0, (L + (-.9f)) * .5f, 1.5f);
        if (xs - 1f > 2.6f) VentanaConCortinas(salon, 0, (1f + xs) * .5f, 1.5f);
        VentanaConCortinas(salon, 2, zc * .5f, 1.3f);
        salon.Salon(1);

        Habitacion cocina = new Habitacion(baja, "Cocina", L, xb - .06f, zc + .06f, D, estilo, azar);
        cocina.alturaTecho = 3.4f;
        cocina.ReservarPuerta(new Vector3(xCocina, 0, zc + .06f), 1.8f);
        Ventana(baja, new Vector3(L, 0, (zc + D) * .5f), Vector3.right, 1.1f);
        cocina.Cocina(1);

        if (aseoAbajo)
        {
            Habitacion aseo = new Habitacion(baja, "Aseo", xb + .06f, xs - .06f, zc + .06f, D, estilo, azar);
            aseo.alturaTecho = 3.4f;
            aseo.ReservarPuerta(new Vector3(xAseo, 0, zc + .06f));
            if (modeloPuerta != null) PuertaDePaso(baja, modeloPuerta, new Vector3(xAseo, 0, zc), Vector3.back, false, false).name = "Puerta del aseo";
            VentanaAlta(baja, new Vector3(xAseo, 0, D), Vector3.back);
            aseo.Baño(0);
        }

        // ── Planta alta amueblada ──
        string[] usos = new string[limites.Count - 1];
        for (int i = 0; i < usos.Length; i++) usos[i] = "Dormitorio";
        if (infantil) usos[1] = estilo.juguetes || azar.NextDouble() < .6 ? "Infantil" : "Despacho";
        if (bañoArriba && usos.Length > 1) usos[usos.Length - 1] = "Baño";
        for (int i = 0; i < usos.Length; i++)
        {
            float a = limites[i] + (i == 0 ? 0f : .06f);
            float b = limites[i + 1] - .06f;
            Habitacion h = new Habitacion(alta, usos[i], a, b, 0, zr - .06f, estilo, azar);
            h.ReservarPuerta(new Vector3(huecos[i], 0, zr - .06f));
            bool esBaño = usos[i] == "Baño";
            if (modeloPuerta != null)
                PuertaDePaso(alta, modeloPuerta, new Vector3(huecos[i], 0, zr), Vector3.forward, !esBaño, false).name = "Puerta · " + usos[i];
            if (esBaño)
            {
                VentanaAlta(alta, new Vector3((a + b) * .5f, 0, 0), Vector3.forward);
                h.Baño(1);
            }
            else
            {
                VentanaConCortinas(h, 0, (a + b) * .5f, Mathf.Min(1.6f, (b - a) - 1.2f));
                if (usos[i] == "Infantil") h.Dormitorio(3, true);
                else if (usos[i] == "Despacho") h.Despacho(0);
                else h.Dormitorio(i == 0 ? 2 : 3, false);
            }
        }
        // Pasillo: cuadro, planta y lámpara
        Habitacion pasillo = new Habitacion(alta, "Pasillo", L, R, zr + .06f, D, estilo, azar);
        pasillo.Suelo(estilo.sueloDormitorio, 1.6f);
        pasillo.Reservar(new Bounds(new Vector3((xs + R) * .5f, 1f, (finEscalera + D) * .5f), new Vector3(R - xs + .4f, 2f, D - finEscalera + .2f)));
        pasillo.CuadroEnPared(1, (L + xs) * .5f, "Cuadro_Paisaje", new Vector2(1.0f, .65f));
        pasillo.PlantaEnEsquina();
        pasillo.LamparaTecho(new Vector3((L + R) * .5f, 0, (zr + D) * .5f), true, "CeilingLight");
        Ventana(alta, new Vector3(R, 0, (finEscalera + D) * .5f), Vector3.left, 1.0f);

        // Felpudo en la entrada
        Caja(baja, "Felpudo", new Vector3(0, .02f, .7f), new Vector3(1.3f, .02f, .8f), new Color(.3f, .22f, .15f), false);
    }

    // ───────────────────────────── Pisos ─────────────────────────────

    void Pisos()
    {
        float izquierda = centroX - ancho * .5f, derecha = centroX + ancho * .5f;
        tieneAscensor = true;
        cabina = new Vector3(centroX, 0, fondo - .95f);
        puertasAscensor = new Transform[plantas.Length * 2];
        float zFrente = fondo - 1.9f;

        for (int p = 0; p < plantas.Length; p++)
        {
            Transform t = plantas[p];
            // Hueco del ascensor al fondo, con puertas correderas de acero (paso de 1,4 m)
            Color acero = new Color(.62f, .64f, .66f);
            Caja(t, "Ascensor · lateral", new Vector3(centroX - 1.05f, 1.7f, fondo - .95f), new Vector3(.1f, 3.4f, 1.9f), acero, true);
            Caja(t, "Ascensor · lateral", new Vector3(centroX + 1.05f, 1.7f, fondo - .95f), new Vector3(.1f, 3.4f, 1.9f), acero, true);
            Caja(t, "Ascensor · frente", new Vector3(centroX - .88f, 1.7f, zFrente), new Vector3(.36f, 3.4f, .1f), acero, true);
            Caja(t, "Ascensor · frente", new Vector3(centroX + .88f, 1.7f, zFrente), new Vector3(.36f, 3.4f, .1f), acero, true);
            Caja(t, "Ascensor · dintel", new Vector3(centroX, 2.85f, zFrente), new Vector3(1.4f, 1.1f, .1f), acero, true);
            Caja(t, "Indicador", new Vector3(centroX, 2.5f, zFrente - .06f), new Vector3(.4f, .15f, .02f), Emisivo(new Color(1f, .45f, .1f)), false);
            Caja(t, "Botonera", new Vector3(centroX + .88f, 1.2f, zFrente - .06f), new Vector3(.12f, .25f, .02f), new Color(.2f, .2f, .22f), false);
            for (int h = 0; h < 2; h++)
            {
                // Las hojas van por delante del frente y se esconden a los lados al abrirse
                Transform hoja = Caja(t, "Puerta del ascensor", new Vector3(centroX + (h == 0 ? -.35f : .35f), 1.15f, zFrente - .08f),
                    new Vector3(.7f, 2.3f, .04f), new Color(.75f, .77f, .8f), true);
                puertasAscensor[p * 2 + h] = hoja;
            }
            Caja(t, "Suelo de la cabina", new Vector3(centroX, .005f, fondo - .95f), new Vector3(2f, .01f, 1.8f), new Color(.25f, .25f, .27f), false);
            Caja(t, "Espejo", new Vector3(centroX, 1.4f, fondo - .02f), new Vector3(1.6f, 1.2f, .02f), new Color(.7f, .8f, .85f), false);
            Caja(t, "Pasamanos", new Vector3(centroX, .95f, fondo - .08f), new Vector3(1.7f, .04f, .04f), new Color(.8f, .8f, .82f), false);

            if (p == 0)
            {
                // Portal: buzones, banco y plantas
                for (int b = 0; b < 8; b++)
                    Caja(t, "Buzón", new Vector3(izquierda + .1f, 1.1f + (b % 4) * .32f, 2.0f + (b / 4) * .45f), new Vector3(.12f, .28f, .4f), new Color(.55f, .45f, .25f), false);
                Caja(t, "Banco del portal", new Vector3(derecha - .4f, .23f, fondo * .45f), new Vector3(.5f, .45f, 1.6f), new Color(.3f, .25f, .2f), true);
                PlantaSimple(t, new Vector3(derecha - .5f, 0, 1.0f));
                PlantaSimple(t, new Vector3(centroX - 1.6f, 0, fondo - .6f));
                Felpudo(t);
            }
            else
            {
                Vivienda(t, p, izquierda, derecha, zFrente);
            }
        }
    }

    // Planta de pisos: rellano delante del ascensor, dos puertas de vecinos cerradas y delante una vivienda abierta
    void Vivienda(Transform t, int planta, float izquierda, float derecha, float zFrente)
    {
        EstiloInterior estiloPiso = EstiloInterior.Crear(EstiloInterior.ParaPiso(azar.Next(100) + planta));
        float za = zFrente - 1.5f;                     // fondo de la vivienda (tabique con el rellano)
        Color pared = new Color(.84f, .8f, .74f);
        float xEntrada = centroX - 1.9f;
        Muro(t, new Vector3(izquierda, 0, za), new Vector3(derecha, 0, za), 3.4f, .12f, pared, new float[] { xEntrada }, new float[] { AnchoPuerta });

        GameObject modelo = gestor.PuertaPara(TipoEdificio.Casa);
        if (modelo != null)
        {
            PuertaInteractiva entrada = PuertaDePaso(t, modelo, new Vector3(xEntrada, 0, za), Vector3.forward, true, false);
            entrada.name = "Puerta de la vivienda " + planta + "ºA";
            // Puertas de los vecinos, en la pared del ascensor
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = centroX + lado * (1.05f + (derecha - izquierda) * .22f);
                if (x - .8f < izquierda || x + .8f > derecha) continue;
                PuertaInteractiva vecino = PuertaDePaso(t, modelo, new Vector3(x, 0, zFrente + .05f), Vector3.back, false, true);
                vecino.name = "Puerta cerrada";
                vecino.avisoCerrada = "No vive nadie que conozcas.";
                Caja(t, "Placa", new Vector3(x, 2.55f, zFrente - .02f), new Vector3(.3f, .12f, .02f), new Color(.75f, .6f, .3f), false);
                Caja(t, "Pared tras la puerta", new Vector3(x, AltoPuerta * .5f, zFrente + .2f), new Vector3(AnchoPuerta, AltoPuerta, .1f), new Color(.1f, .08f, .07f), false);
            }
        }
        Caja(t, "Plafón", new Vector3(centroX, 3.28f, (za + zFrente) * .5f), new Vector3(.6f, .04f, .6f), Emisivo(new Color(1f, .92f, .78f)), false);
        Decorado.Luz(t, new Vector3(centroX, 2.9f, (za + zFrente) * .5f), new Color(1f, .9f, .78f), 1.4f, 6f, false);

        // Dentro de la vivienda: salón y cocina juntos a la izquierda; dormitorio y baño a la derecha
        float xp = izquierda + (derecha - izquierda) * .58f;
        float zb = Mathf.Max(za - 2.6f, za * .55f);
        Muro(t, new Vector3(xp, 0, 0), new Vector3(xp, 0, za), 3.4f, .12f, estiloPiso.paredDormitorio,
            new float[] { zb * .5f, (zb + za) * .5f }, new float[] { AnchoPuerta, AnchoPuerta });
        Muro(t, new Vector3(xp, 0, zb), new Vector3(derecha, 0, zb), 3.4f, .12f, estiloPiso.paredDormitorio, null);

        float zCocina = Mathf.Max(za - 2.9f, za * .5f);
        Habitacion salon = new Habitacion(t, "Salón", izquierda, xp - .06f, 0, zCocina, estiloPiso, azar);
        salon.ReservarPuerta(new Vector3(xp - .06f, 0, zb * .5f));
        salon.ReservarPuerta(new Vector3(xp - .06f, 0, (zb + za) * .5f));
        salon.paredAbierta[1] = true;    // salón y cocina están abiertos entre sí
        VentanaConCortinas(salon, 0, (izquierda + xp) * .5f, 1.6f);
        salon.Salon(2);
        Habitacion cocina = new Habitacion(t, "Cocina", izquierda, xp - .06f, zCocina, za - .06f, estiloPiso, azar);
        cocina.ReservarPuerta(new Vector3(xEntrada, 0, za - .06f));
        cocina.ReservarPuerta(new Vector3(xp - .06f, 0, zb * .5f));
        cocina.ReservarPuerta(new Vector3(xp - .06f, 0, (zb + za) * .5f));
        cocina.paredAbierta[0] = true;
        cocina.Cocina(2);

        Habitacion dormitorio = new Habitacion(t, "Dormitorio", xp + .06f, derecha, 0, zb - .06f, estiloPiso, azar);
        dormitorio.ReservarPuerta(new Vector3(xp + .06f, 0, zb * .5f));
        VentanaConCortinas(dormitorio, 0, (xp + derecha) * .5f, 1.2f);
        dormitorio.Dormitorio(3, false);
        Habitacion baño = new Habitacion(t, "Baño", xp + .06f, derecha, zb + .06f, za - .06f, estiloPiso, azar);
        baño.ReservarPuerta(new Vector3(xp + .06f, 0, (zb + za) * .5f));
        if (modelo != null) PuertaDePaso(t, modelo, new Vector3(xp, 0, (zb + za) * .5f), Vector3.left, false, false).name = "Puerta del baño";
        baño.Baño(2);
    }

    // ───────────────────────────── Paredes y ventanas ─────────────────────────────

    // Muro recto de "desde" a "hasta" (en X o en Z) con huecos de puerta.
    // "huecos" son las posiciones de los huecos a lo largo del muro y "anchos" su anchura.
    void Muro(Transform t, Vector3 desde, Vector3 hasta, float alto, float grueso, Color color, float[] huecos)
    {
        Muro(t, desde, hasta, alto, grueso, color, huecos, null);
    }

    void Muro(Transform t, Vector3 desde, Vector3 hasta, float alto, float grueso, Color color, float[] huecos, float anchoUnico)
    {
        float[] anchos = new float[huecos.Length];
        for (int i = 0; i < anchos.Length; i++) anchos[i] = anchoUnico;
        Muro(t, desde, hasta, alto, grueso, color, huecos, anchos);
    }

    void Muro(Transform t, Vector3 desde, Vector3 hasta, float alto, float grueso, Color color, float[] huecos, float[] anchos)
    {
        bool enX = Mathf.Abs(hasta.x - desde.x) > Mathf.Abs(hasta.z - desde.z);
        float a = enX ? Mathf.Min(desde.x, hasta.x) : Mathf.Min(desde.z, hasta.z);
        float b = enX ? Mathf.Max(desde.x, hasta.x) : Mathf.Max(desde.z, hasta.z);
        float fijo = enX ? desde.z : desde.x;
        Material material = Decorado.Color(color);

        // Se recorre el muro de un extremo a otro dejando los huecos
        float cursor = a;
        int cuantos = huecos == null ? 0 : huecos.Length;
        for (int i = 0; i <= cuantos; i++)
        {
            float finTramo = b;
            float anchoHueco = 0f;
            if (i < cuantos)
            {
                anchoHueco = anchos != null ? anchos[i] : AnchoPuerta;
                finTramo = huecos[i] - anchoHueco * .5f;
            }
            if (finTramo - cursor > .01f) Tramo(t, enX, fijo, cursor, finTramo, 0f, alto, grueso, material);
            if (i < cuantos)
            {
                Tramo(t, enX, fijo, finTramo, finTramo + anchoHueco, AltoPuerta, alto, grueso, material);   // dintel
                cursor = finTramo + anchoHueco;
            }
        }
    }

    void Tramo(Transform t, bool enX, float fijo, float a, float b, float y0, float y1, float grueso, Material material)
    {
        Vector3 centro = enX ? new Vector3((a + b) * .5f, (y0 + y1) * .5f, fijo) : new Vector3(fijo, (y0 + y1) * .5f, (a + b) * .5f);
        Vector3 tamaño = enX ? new Vector3(b - a, y1 - y0, grueso) : new Vector3(grueso, y1 - y0, b - a);
        Decorado.Caja(t, "Pared", centro, tamaño, material, true);
    }

    // Ventana falsa en una pared exterior: cristal que brilla según la hora y marco blanco.
    // "punto" está en la pared (a la altura del suelo) y "dentro" es hacia dentro de la habitación.
    void Ventana(Transform t, Vector3 punto, Vector3 dentro, float anchoVentana)
    {
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);
        Vector3 ladoAbs = new Vector3(Mathf.Abs(lado.x), 0, Mathf.Abs(lado.z));
        Vector3 fondoAbs = new Vector3(Mathf.Abs(dentro.x), 0, Mathf.Abs(dentro.z));
        Vector3 centro = punto + dentro * .015f + Vector3.up * 1.75f;
        Decorado.Caja(t, "Cristal de ventana", centro, ladoAbs * anchoVentana + fondoAbs * .02f + Vector3.up * 1.3f, ventanas, false);
        Color blanco = new Color(.95f, .95f, .93f);
        Decorado.Caja(t, "Marco", centro + Vector3.up * .67f + dentro * .02f, ladoAbs * (anchoVentana + .12f) + fondoAbs * .06f + Vector3.up * .06f, blanco, false);
        Decorado.Caja(t, "Alféizar", centro - Vector3.up * .69f + dentro * .06f, ladoAbs * (anchoVentana + .2f) + fondoAbs * .14f + Vector3.up * .05f, blanco, false);
        Decorado.Caja(t, "Marco", centro + lado * (anchoVentana * .5f + .03f) + dentro * .02f, ladoAbs * .06f + fondoAbs * .06f + Vector3.up * 1.36f, blanco, false);
        Decorado.Caja(t, "Marco", centro - lado * (anchoVentana * .5f + .03f) + dentro * .02f, ladoAbs * .06f + fondoAbs * .06f + Vector3.up * 1.36f, blanco, false);
        Decorado.Caja(t, "Parteluz", centro + dentro * .02f, ladoAbs * .04f + fondoAbs * .04f + Vector3.up * 1.3f, blanco, false);
    }

    void VentanaConCortinas(Habitacion h, int pared, float posicion, float anchoVentana)
    {
        if (anchoVentana < .6f) return;
        Ventana(h.planta, h.PuntoPared(pared, posicion), Habitacion.HaciaDentro(pared), anchoVentana);
        h.Cortinas(pared, posicion, anchoVentana);
    }

    // Ventanuco alto de baño
    void VentanaAlta(Transform t, Vector3 punto, Vector3 dentro)
    {
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);
        Vector3 ladoAbs = new Vector3(Mathf.Abs(lado.x), 0, Mathf.Abs(lado.z));
        Vector3 fondoAbs = new Vector3(Mathf.Abs(dentro.x), 0, Mathf.Abs(dentro.z));
        Vector3 centro = punto + dentro * .015f + Vector3.up * 2.45f;
        Color blanco = new Color(.95f, .95f, .93f);
        Decorado.Caja(t, "Cristal de ventana", centro, ladoAbs * .8f + fondoAbs * .02f + Vector3.up * .45f, ventanas, false);
        Decorado.Caja(t, "Marco", centro + Vector3.up * .25f + dentro * .02f, ladoAbs * .9f + fondoAbs * .05f + Vector3.up * .05f, blanco, false);
        Decorado.Caja(t, "Marco", centro - Vector3.up * .25f + dentro * .02f, ladoAbs * .9f + fondoAbs * .05f + Vector3.up * .05f, blanco, false);
    }

    // ───────────────────────────── Piezas pequeñas ─────────────────────────────

    void Estanteria(Transform t, Vector3 pie, float giro, float largo)
    {
        Transform g = Pieza(t, "Estantería", pie, giro);
        Color madera = new Color(.42f, .3f, .2f);
        Caja(g, "Trasera", new Vector3(0, 1.0f, .18f), new Vector3(largo, 2.0f, .05f), madera, true);
        for (int i = 0; i < 4; i++)
        {
            float y = .15f + i * .55f;
            Caja(g, "Balda", new Vector3(0, y, 0), new Vector3(largo, .04f, .4f), madera, false);
            for (float x = -largo * .5f + .2f; x < largo * .5f - .1f; x += .3f)
            {
                if (azar.NextDouble() < .2) continue;
                float alto = .15f + (float)azar.NextDouble() * .2f;
                Caja(g, "Producto", new Vector3(x, y + .02f + alto * .5f, 0), new Vector3(.22f, alto, .25f), ColorProducto(), false);
            }
        }
    }

    void PlantaSimple(Transform t, Vector3 pie)
    {
        Transform g = Pieza(t, "Planta", pie, 0);
        Cilindro(g, "Maceta", new Vector3(0, .25f, 0), .45f, .5f, new Color(.55f, .3f, .2f));
        Decorado.Esfera(g, "Hojas", new Vector3(0, .9f, 0), new Vector3(.8f, 1f, .8f), new Color(.25f, .5f, .22f));
    }

    void Felpudo(Transform t)
    {
        Caja(t, "Felpudo", new Vector3(0, .01f, .7f), new Vector3(1.2f, .02f, .7f), new Color(.25f, .2f, .15f), false);
    }

    Transform Pieza(Transform padre, string nombre, Vector3 pos, float giro)
    {
        Transform g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        g.localPosition = pos;
        g.localRotation = Quaternion.Euler(0, giro, 0);
        return g;
    }

    Transform Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, Color color, bool colision)
    {
        return Decorado.Caja(padre, nombre, pos, tam, Decorado.Color(color), colision);
    }

    Transform Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material material, bool colision)
    {
        return Decorado.Caja(padre, nombre, pos, tam, material, colision);
    }

    void Cilindro(Transform padre, string nombre, Vector3 pos, float diametro, float alto, Color color)
    {
        Decorado.Cilindro(padre, nombre, pos, diametro, alto, color);
    }

    Color Elegir(params Color[] opciones)
    {
        return opciones[azar.Next(opciones.Length)];
    }

    Color ColorProducto()
    {
        return Color.HSVToRGB((float)azar.NextDouble(), .45f + (float)azar.NextDouble() * .35f, .55f + (float)azar.NextDouble() * .35f);
    }

    static Material Emisivo(Color color)
    {
        int clave = Mathf.RoundToInt(color.r * 40) * 10000 + Mathf.RoundToInt(color.g * 40) * 100 + Mathf.RoundToInt(color.b * 40);
        Material material;
        if (materiales.TryGetValue(clave, out material) && material != null) return material;
        material = Decorado.Brillo(color, 1.4f);
        materiales[clave] = material;
        return material;
    }

    // Borra el interior y las mallas y materiales que se crearon para él
    public void Destruir()
    {
        if (fijo || raiz == null) return;
        foreach (MeshFilter filtro in raiz.GetComponentsInChildren<MeshFilter>(true))
            if (filtro.sharedMesh != null && filtro.sharedMesh.name.StartsWith("Plano ")) Object.Destroy(filtro.sharedMesh);
        if (ventanas != null) Object.Destroy(ventanas);
        Object.Destroy(raiz.gameObject);
    }
}
