using System.Collections.Generic;
using UnityEngine;

// Coches patrulla durante las persecuciones de la policía.
//  · Cuando SeguridadCiudad tiene un nivel de búsqueda, aparecen coches (uno por nivel, máximo 3)
//    en una calle cercana y vienen hacia ti siguiendo las calles (RutaCiudad).
//  · Usan el coche de policía del asset SimplePoly City, con destellos rojo/azul y sirena.
//  · Si vas a pie, al llegar frenan y bajan dos agentes (los mismos de SeguridadCiudad).
//  · Si vas en coche, te persiguen; si te cierran y te quedas parado, te detienen.
//  · Al acabar la persecución se van (se destruyen).
// Lo añade SeguridadCiudad en su Awake.
public class CochesPolicia : MonoBehaviour
{
    class Patrullero
    {
        public Rigidbody cuerpo;
        public List<Vector3> ruta = new List<Vector3>();
        public int siguiente;
        public float rapidez, proximaRuta;
        public bool agentesFuera;
        public float vigilancia, giroAcumulado, ultimoRumbo, distanciaAntes = float.MaxValue;
        public bool atascado;
        public Light luzRoja, luzAzul;
        public Renderer barraRoja, barraAzul;
        public AudioSource sirena;
    }

    [SerializeField] float velocidadPersecucion = 21f;   // m/s cuando vas en coche
    [SerializeField] float velocidadAPie = 14f;          // m/s cuando vas andando
    [SerializeField] float distanciaParada = 11f;        // a cuánto se paran de ti

    readonly List<Patrullero> coches = new List<Patrullero>();
    float proximoCoche, paradoJuntoAPolicia;
    CamaraPrimeraPersona jugador;
    static CatalogoLocales catalogo;
    static AudioClip sonidoSirena;
    static Material rojo, azul, apagado;

    void Update()
    {
        if (!SeguridadCiudad.HayBusqueda)
        {
            if (coches.Count > 0) RetirarTodos();
            return;
        }
        Vector3 objetivo = PosicionObjetivo();
        bool enInterior = objetivo.y < -10f;

        // Un coche por nivel de búsqueda (máx. 3), con unos segundos entre uno y otro
        int queridos = Mathf.Min(3, SeguridadCiudad.Nivel);
        if (!enInterior && coches.Count < queridos && Time.time > proximoCoche)
        {
            proximoCoche = Time.time + 4f;
            CrearCoche(objetivo);
        }

        float tiempo = Time.time;
        bool algunoCerca = false;
        foreach (Patrullero p in coches)
        {
            if (p.cuerpo == null) continue;
            Parpadear(p, tiempo);
            if (!enInterior) Conducir(p, objetivo);
            if (Vector3.Distance(p.cuerpo.position, objetivo) < 7f) algunoCerca = true;
        }

        // En coche: si un patrullero está pegado a ti y estás casi parado, te detienen
        if (ConduccionCiudad.AlVolante && algunoCerca && ConduccionCiudad.RapidezCoche < 2f)
        {
            paradoJuntoAPolicia += Time.deltaTime;
            if (paradoJuntoAPolicia > 2.5f)
            {
                paradoJuntoAPolicia = 0;
                SeguridadCiudad.DetencionEnCoche();
            }
        }
        else paradoJuntoAPolicia = 0;
    }

    Vector3 PosicionObjetivo()
    {
        if (ConduccionCiudad.AlVolante) return ConduccionCiudad.PosicionCoche;
        if (jugador == null) jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
        if (jugador != null) return jugador.transform.position;
        return Vector3.zero;
    }

    // ───────────────────────────── Movimiento ─────────────────────────────
    // Antes, al recalcular el camino cada 1,5 s el primer punto era el cruce más cercano, que muchas
    // veces ya había quedado ATRÁS: el coche daba media vuelta, volvía a pasarlo y así en bucle
    // (los "círculos" alrededor de un atropello). Además giraba poco a poco a toda velocidad, así que
    // un punto que quedaba a un lado lo rodeaba sin llegar nunca. Ahora:
    //  · al recalcular se quitan los cruces que ya han quedado detrás,
    //  · un punto cuenta como pasado al acercarse o al dejarlo atrás,
    //  · en las curvas cerradas frena, y si el punto queda detrás se para y gira antes de seguir,
    //  · si aun así lleva unos segundos dando vueltas sin acercarse, se para donde está.
    void Conducir(Patrullero p, Vector3 objetivo)
    {
        Vector3 punto = Plano(p.cuerpo.position);
        Vector3 frente = Plano(p.cuerpo.transform.forward);
        if (frente.sqrMagnitude < .001f) frente = Vector3.forward;
        frente.Normalize();

        // Recalcula el camino cada poco (tú te mueves)
        if (Time.time > p.proximaRuta)
        {
            p.proximaRuta = Time.time + 1.5f;
            p.ruta = RutaCiudad.Camino(p.cuerpo.position, objetivo);
            while (p.ruta.Count > 1)
            {
                Vector3 primero = Plano(p.ruta[0]), segundo = Plano(p.ruta[1]);
                Vector3 haciaPrimero = primero - punto;
                bool quedaDetras = Vector3.Dot(haciaPrimero, frente) < 0f && haciaPrimero.sqrMagnitude < 8f * 8f;
                bool yaPasado = Vector3.Distance(punto, segundo) < Vector3.Distance(primero, segundo);
                if (quedaDetras || yaPasado) p.ruta.RemoveAt(0);
                else break;
            }
            // Si vas a pie, el final del camino es el punto de la calle más cercano a ti: el coche se para
            // en la calzada y no se sube a la acera ni encima de nadie (antes iba hasta tu posición exacta).
            Vector3 final = ConduccionCiudad.AlVolante ? objetivo : RutaCiudad.PuntoEnCalle(objetivo);
            p.ruta.Add(new Vector3(final.x, 0, final.z));
            p.siguiente = 0;
        }
        if (p.ruta.Count == 0) return;

        float distanciaAlObjetivo = Vector3.Distance(punto, Plano(objetivo));
        float maxima = velocidadAPie;
        if (ConduccionCiudad.AlVolante) maxima = velocidadPersecucion;
        float deseada = maxima;
        // Frenan al acercarse y se paran del todo a "distanciaParada"
        if (distanciaAlObjetivo < distanciaParada + 12f) deseada = maxima * Mathf.Clamp01((distanciaAlObjetivo - distanciaParada) / 12f) + 2f;
        if (distanciaAlObjetivo <= distanciaParada) deseada = 0;
        if (ConduccionCiudad.AlVolante) deseada = Mathf.Max(deseada, ConduccionCiudad.RapidezCoche * .95f);   // no se quedan atrás
        if (distanciaAlObjetivo < 6f) deseada = 0;

        // Avanza por los puntos del camino: cuenta como pasado si está cerca o si ya ha quedado atrás
        while (p.siguiente < p.ruta.Count - 1)
        {
            Vector3 aPunto = Plano(p.ruta[p.siguiente]) - punto;
            bool cerca = aPunto.sqrMagnitude < 5f * 5f;
            bool detras = Vector3.Dot(aPunto, frente) < 0f && aPunto.sqrMagnitude < 14f * 14f;
            if (cerca || detras) p.siguiente++;
            else break;
        }
        Vector3 hacia = Plano(p.ruta[p.siguiente]) - punto;
        float angulo = hacia.sqrMagnitude > .01f ? Vector3.Angle(frente, hacia) : 0f;

        // Curvas: cuanto más cerrada, más despacio. Si el punto queda detrás, se para y gira.
        if (angulo > 30f) deseada = Mathf.Min(deseada, Mathf.Lerp(12f, 3f, Mathf.InverseLerp(30f, 110f, angulo)));
        if (angulo > 110f) deseada = 0f;
        // Frena ANTES de un cruce donde hay que girar (antes entraba a tope y se abría demasiado)
        if (p.siguiente < p.ruta.Count - 1)
        {
            Vector3 tramoSiguiente = Plano(p.ruta[p.siguiente + 1]) - Plano(p.ruta[p.siguiente]);
            if (tramoSiguiente.sqrMagnitude > .01f && Vector3.Angle(hacia, tramoSiguiente) > 45f)
                deseada = Mathf.Min(deseada, Mathf.Lerp(6f, maxima, Mathf.InverseLerp(6f, 30f, hacia.magnitude)));
        }
        // Al llegar al final del camino se queda parado (antes lo pasaba, volvía y daba vueltas a su alrededor)
        bool llegado = p.siguiente >= p.ruta.Count - 1
            && (hacia.magnitude < 3f || (!ConduccionCiudad.AlVolante && angulo > 100f && hacia.magnitude < 12f));
        // Otro patrullero parado justo delante: se queda detrás (antes acababan uno encima de otro)
        foreach (Patrullero otro in coches)
        {
            if (otro == p || otro.cuerpo == null) continue;
            Vector3 aOtro = Plano(otro.cuerpo.position) - punto;
            float dOtro = aOtro.magnitude;
            if (dOtro > 15f || Vector3.Dot(aOtro, frente) < dOtro * .5f) continue;   // solo si lo tiene delante
            deseada = Mathf.Min(deseada, Mathf.Max(0f, (dOtro - 7f) * 1.6f));      // frena según la distancia
            if (dOtro < 7.5f) { llegado = true; break; }
        }
        if (llegado) deseada = 0f;

        // Si lleva un rato girando sin acercarse (dando vueltas), se queda parado donde está
        p.vigilancia += Time.deltaTime;
        p.giroAcumulado += Mathf.Abs(Mathf.DeltaAngle(p.ultimoRumbo, p.cuerpo.rotation.eulerAngles.y));
        p.ultimoRumbo = p.cuerpo.rotation.eulerAngles.y;
        if (p.vigilancia > 6f)
        {
            bool sinAvanzar = distanciaAlObjetivo > p.distanciaAntes - 4f;
            p.atascado = sinAvanzar && p.giroAcumulado > 300f;
            p.vigilancia = 0f;
            p.giroAcumulado = 0f;
            p.distanciaAntes = distanciaAlObjetivo;
        }
        if (p.atascado)
        {
            deseada = 0f;
            if (distanciaAlObjetivo > distanciaParada + 30f) p.atascado = false;   // si te alejas, vuelve a seguirte
        }

        p.rapidez = Mathf.MoveTowards(p.rapidez, deseada, (deseada > p.rapidez ? 8f : 16f) * Time.deltaTime);

        // Gira con un máximo de grados por segundo (parado también puede girar, como en una maniobra)
        if (hacia.sqrMagnitude > .01f && !p.atascado && !llegado && distanciaAlObjetivo > 6f)
        {
            Quaternion giro = Quaternion.LookRotation(hacia);
            float gradosPorSegundo = p.rapidez < 1.5f ? 70f : 120f;
            p.cuerpo.MoveRotation(Quaternion.RotateTowards(p.cuerpo.rotation, giro, gradosPorSegundo * Time.deltaTime));
        }
        Vector3 nueva = punto + p.cuerpo.transform.forward * p.rapidez * Time.deltaTime;
        nueva.y = .08f;
        p.cuerpo.MovePosition(nueva);

        // Si vas a pie y ya se han parado cerca (o al final de la calle más cercana), bajan los agentes (una vez por coche)
        bool finDeCalle = llegado && p.rapidez < .5f;
        if (!ConduccionCiudad.AlVolante && !p.agentesFuera && p.rapidez < 1f
            && (distanciaAlObjetivo < distanciaParada + 4f || (finDeCalle && distanciaAlObjetivo < 45f) || p.atascado))
        {
            p.agentesFuera = true;
            Vector3 lado = p.cuerpo.transform.right;
            SeguridadCiudad.BajarAgente(p.cuerpo.position + lado * 1.8f);
            SeguridadCiudad.BajarAgente(p.cuerpo.position - lado * 1.8f);
        }
    }

    static Vector3 Plano(Vector3 v)
    {
        return new Vector3(v.x, 0, v.z);
    }

    // ───────────────────────────── Crear y retirar ─────────────────────────────
    void CrearCoche(Vector3 objetivo)
    {
        Vector3 salida;
        if (!RutaCiudad.PuntoDeCalle(objetivo, 60f, 140f, out salida)) return;
        // Modelo de coche de policía del asset SimplePoly City (referenciado en CatalogoLocales)
        if (catalogo == null) catalogo = Resources.Load<CatalogoLocales>("Locales/CatalogoLocales");
        GameObject modelo = null;
        if (catalogo != null) modelo = catalogo.Buscar("Vehicle_Police Car");
        if (modelo == null) modelo = TraficoCiudad.ModeloCoche(1);
        if (modelo == null) return;
        GameObject coche = Instantiate(modelo);
        coche.name = "Coche patrulla";
        Rigidbody cuerpo = coche.GetComponent<Rigidbody>();
        if (cuerpo == null) cuerpo = coche.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        if (coche.GetComponentInChildren<Collider>() == null)
        {
            BoxCollider caja = coche.AddComponent<BoxCollider>();
            caja.center = new Vector3(0, .75f, 0);
            caja.size = new Vector3(1.9f, 1.5f, 4.2f);
        }
        Vector3 mirar = Plano(objetivo - salida);
        if (mirar.sqrMagnitude < .01f) mirar = Vector3.forward;
        coche.transform.SetPositionAndRotation(new Vector3(salida.x, .08f, salida.z), Quaternion.LookRotation(mirar));
        // El Rigidbody no se entera del cambio de transform hasta el siguiente paso de física, y Conducir lee
        // cuerpo.position en el mismo frame: sin esto los patrulleros salían desde el origen del mapa (0,0,0).
        cuerpo.position = coche.transform.position;
        cuerpo.rotation = coche.transform.rotation;

        Patrullero p = new Patrullero();
        p.cuerpo = cuerpo;
        p.ultimoRumbo = coche.transform.eulerAngles.y;
        LucesCoche.Encender(coche, false);
        Equipar(p, coche);
        coches.Add(p);
    }

    void RetirarTodos()
    {
        foreach (Patrullero p in coches)
            if (p.cuerpo != null) Destroy(p.cuerpo.gameObject);
        coches.Clear();
    }

    void OnDisable()
    {
        RetirarTodos();
    }

    // ───────────────────────────── Luces y sirena ─────────────────────────────
    void Equipar(Patrullero p, GameObject coche)
    {
        // Medidas del coche para poner las piezas en el sitio (techo y laterales)
        Bounds medidas = new Bounds(coche.transform.position, Vector3.zero);
        bool primero = true;
        foreach (Renderer r in coche.GetComponentsInChildren<Renderer>())
        {
            if (primero) { medidas = r.bounds; primero = false; }
            else medidas.Encapsulate(r.bounds);
        }
        Transform t = coche.transform;
        float techo = medidas.max.y - t.position.y;
        float ancho = Mathf.Min(medidas.size.x, medidas.size.z);

        if (rojo == null)
        {
            rojo = DecoracionLocales.Color(new Color(1f, .1f, .08f), true);
            azul = DecoracionLocales.Color(new Color(.1f, .3f, 1f), true);
            apagado = DecoracionLocales.Color(new Color(.12f, .12f, .14f));
        }
        // El modelo del asset ya trae su rotulación y su barra; solo añadimos los destellos encima
        Vector3 medida = new Vector3(ancho * .22f, .06f, .22f);
        p.barraRoja = DecoracionLocales.Caja(t, "Destello rojo", new Vector3(-ancho * .15f, techo + .02f, 0), medida, apagado).GetComponent<Renderer>();
        p.barraAzul = DecoracionLocales.Caja(t, "Destello azul", new Vector3(ancho * .15f, techo + .02f, 0), medida, apagado).GetComponent<Renderer>();
        p.luzRoja = Luz(t, new Vector3(-ancho * .2f, techo + .4f, 0), new Color(1f, .15f, .1f));
        p.luzAzul = Luz(t, new Vector3(ancho * .2f, techo + .4f, 0), new Color(.15f, .35f, 1f));

        // Sirena: sonido en 3D que se oye al acercarse
        p.sirena = coche.AddComponent<AudioSource>();
        p.sirena.clip = SonidoSirena();
        p.sirena.loop = true;
        p.sirena.spatialBlend = 1f;
        p.sirena.minDistance = 8f;
        p.sirena.maxDistance = 140f;
        p.sirena.rolloffMode = AudioRolloffMode.Linear;
        p.sirena.volume = .55f;
        p.sirena.dopplerLevel = .6f;
        p.sirena.time = Random.Range(0f, 2f);   // que no suenen todas a la vez
        p.sirena.Play();
    }

    static Light Luz(Transform padre, Vector3 posicion, Color color)
    {
        GameObject g = new GameObject("Destello");
        g.transform.SetParent(padre, false);
        g.transform.localPosition = posicion;
        Light luz = g.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.range = 12f;
        luz.intensity = 0;
        luz.shadows = LightShadows.None;
        return luz;
    }

    // Rojo y azul alternándose con doble destello, como las de verdad
    void Parpadear(Patrullero p, float tiempo)
    {
        float ciclo = (tiempo * 2.2f) % 1f;
        bool rojoEncendido = (ciclo < .12f) || (ciclo > .2f && ciclo < .32f);
        bool azulEncendido = (ciclo > .5f && ciclo < .62f) || (ciclo > .7f && ciclo < .82f);
        if (rojoEncendido) { p.luzRoja.intensity = 6f; p.barraRoja.sharedMaterial = rojo; }
        else { p.luzRoja.intensity = 0f; p.barraRoja.sharedMaterial = apagado; }
        if (azulEncendido) { p.luzAzul.intensity = 6f; p.barraAzul.sharedMaterial = azul; }
        else { p.luzAzul.intensity = 0f; p.barraAzul.sharedMaterial = apagado; }
    }

    // Sirena generada por código: un tono que sube y baja (aullido) cada 3,2 segundos
    static AudioClip SonidoSirena()
    {
        if (sonidoSirena != null) return sonidoSirena;
        int frecuencia = 22050;
        float duracion = 3.2f;
        int muestras = (int)(frecuencia * duracion);
        float[] datos = new float[muestras];
        float fase = 0;
        for (int i = 0; i < muestras; i++)
        {
            float t = i / (float)frecuencia;
            float subida = .5f - .5f * Mathf.Cos(t / duracion * Mathf.PI * 2f);   // 0 → 1 → 0
            float tono = Mathf.Lerp(620f, 1350f, subida);
            fase += tono / frecuencia;
            float onda = Mathf.Sin(fase * Mathf.PI * 2f) * .6f + Mathf.Sin(fase * Mathf.PI * 4f) * .2f;
            datos[i] = onda * .35f;
        }
        sonidoSirena = AudioClip.Create("Sirena", muestras, 1, frecuencia, false);
        sonidoSirena.SetData(datos, 0);
        return sonidoSirena;
    }
}
