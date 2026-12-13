using System.Collections.Generic;
using UnityEngine;

// Coches patrulla durante las persecuciones de la policía.
//  · Cuando SeguridadCiudad tiene un nivel de búsqueda, aparecen coches (uno por nivel, máximo 3)
//    en una calle cercana y vienen hacia ti siguiendo las calles (RutaCiudad).
//  · Llevan rotulación, barra de luces rojas y azules que parpadean, y sirena.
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
    void Conducir(Patrullero p, Vector3 objetivo)
    {
        // Recalcula el camino cada poco (tú te mueves)
        if (Time.time > p.proximaRuta)
        {
            p.proximaRuta = Time.time + 1.5f;
            p.ruta = RutaCiudad.Camino(p.cuerpo.position, objetivo);
            p.ruta.Add(new Vector3(objetivo.x, 0, objetivo.z));
            p.siguiente = 0;
        }
        if (p.ruta.Count == 0) return;

        float distanciaAlObjetivo = Vector3.Distance(Plano(p.cuerpo.position), Plano(objetivo));
        float maxima = velocidadAPie;
        if (ConduccionCiudad.AlVolante) maxima = velocidadPersecucion;
        float deseada = maxima;
        // Frenan al acercarse y se paran del todo a "distanciaParada"
        if (distanciaAlObjetivo < distanciaParada + 12f) deseada = maxima * Mathf.Clamp01((distanciaAlObjetivo - distanciaParada) / 12f) + 2f;
        if (distanciaAlObjetivo <= distanciaParada) deseada = 0;
        if (ConduccionCiudad.AlVolante) deseada = Mathf.Max(deseada, ConduccionCiudad.RapidezCoche * .95f);   // no se quedan atrás
        if (distanciaAlObjetivo < 6f) deseada = 0;
        p.rapidez = Mathf.MoveTowards(p.rapidez, deseada, (deseada > p.rapidez ? 8f : 16f) * Time.deltaTime);

        // Avanza por los puntos del camino
        Vector3 punto = Plano(p.cuerpo.position);
        while (p.siguiente < p.ruta.Count - 1 && Vector3.Distance(punto, Plano(p.ruta[p.siguiente])) < 4f) p.siguiente++;
        Vector3 hacia = Plano(p.ruta[p.siguiente]) - punto;
        if (hacia.sqrMagnitude > .01f)
        {
            Quaternion giro = Quaternion.LookRotation(hacia);
            p.cuerpo.MoveRotation(Quaternion.Slerp(p.cuerpo.rotation, giro, 4f * Time.deltaTime));
        }
        Vector3 nueva = punto + p.cuerpo.transform.forward * p.rapidez * Time.deltaTime;
        nueva.y = .08f;
        p.cuerpo.MovePosition(nueva);

        // Si vas a pie y ya han llegado, bajan los agentes (una vez por coche)
        if (!ConduccionCiudad.AlVolante && !p.agentesFuera && p.rapidez < 1f && distanciaAlObjetivo < distanciaParada + 4f)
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
        GameObject modelo = TraficoCiudad.ModeloCoche(1);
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

        Patrullero p = new Patrullero();
        p.cuerpo = cuerpo;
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

    // ───────────────────────────── Aspecto: rótulos, luces y sirena ─────────────────────────────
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
        float largo = Mathf.Max(medidas.size.x, medidas.size.z);

        if (rojo == null)
        {
            rojo = DecoracionLocales.Color(new Color(1f, .1f, .08f), true);
            azul = DecoracionLocales.Color(new Color(.1f, .3f, 1f), true);
            apagado = DecoracionLocales.Color(new Color(.12f, .12f, .14f));
        }
        Material franja = DecoracionLocales.Color(new Color(.08f, .2f, .55f));
        Material blanco = DecoracionLocales.Color(new Color(.95f, .95f, .95f));

        // Barra de luces en el techo: base oscura y dos mitades (roja a la izquierda, azul a la derecha)
        DecoracionLocales.Caja(t, "Barra de luces", new Vector3(0, techo + .04f, 0), new Vector3(ancho * .6f, .08f, .3f), apagado);
        p.barraRoja = DecoracionLocales.Caja(t, "Luz roja", new Vector3(-ancho * .16f, techo + .12f, 0), new Vector3(ancho * .26f, .09f, .26f), rojo).GetComponent<Renderer>();
        p.barraAzul = DecoracionLocales.Caja(t, "Luz azul", new Vector3(ancho * .16f, techo + .12f, 0), new Vector3(ancho * .26f, .09f, .26f), azul).GetComponent<Renderer>();
        p.luzRoja = Luz(t, new Vector3(-ancho * .2f, techo + .4f, 0), new Color(1f, .15f, .1f));
        p.luzAzul = Luz(t, new Vector3(ancho * .2f, techo + .4f, 0), new Color(.15f, .35f, 1f));

        // Franjas y rótulo "POLICÍA" a los dos lados
        for (int lado = -1; lado <= 1; lado += 2)
        {
            float x = lado * (ancho * .5f + .015f);
            DecoracionLocales.Caja(t, "Franja", new Vector3(x, .75f, 0), new Vector3(.02f, .22f, largo * .82f), franja);
            DecoracionLocales.Letrero(t, "POLICÍA", new Vector3(x + lado * .01f, 1.0f, 0), 1.3f, .26f,
                new Color(.95f, .95f, .95f), new Color(.08f, .2f, .55f), lado * -90f, .02f, false);
        }
        DecoracionLocales.Caja(t, "Capó blanco", new Vector3(0, techo - .02f, 0), new Vector3(ancho * .7f, .02f, largo * .25f), blanco);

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
