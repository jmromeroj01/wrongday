using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Casino clandestino en el sótano del Bar El Cruce.
// De día el bar es un bar normal. De noche (21:00 a 05:00), pulsando F en la puerta del bar
// se baja al casino: un interior grande que se puede recorrer andando, con tragaperras,
// ruleta, blackjack y dados. Todo usa el dinero del juego (nada de dinero real).
// Los resultados son aleatorios de verdad: primero se calcula el resultado y luego se anima
// el objeto físico para que enseñe exactamente ese resultado (no hay "casi premios" amañados).
[DefaultExecutionOrder(1000)]   // después de la cámara del jugador, para que la del juego mande
public class CasinoClandestino : MonoBehaviour
{
    public static CasinoClandestino Instancia { get; private set; }
    public static bool Dentro { get; private set; }        // el jugador está en el casino
    public static bool Jugando { get; private set; }       // está sentado en un juego (tapa el HUD)

    // El casino está muy por debajo del bar para que no se cruce con ningún otro interior
    public static readonly Vector3 Origen = new Vector3(50f, -60f, -140f);
    public static readonly Vector3 PuertaBar = new Vector3(46.2f, 0f, 51.5f);
    const float Ancho = 26f, Fondo = 22f, Alto = 4f;

    [SerializeField] int[] apuestas = { 50, 200, 500 };
    [SerializeField] float distanciaInteraccion = 1.7f;

    enum Juego { Ninguno, Tragaperras, Ruleta, Blackjack, Dados, Salida, Encargado }

    // Un "puesto" es un sitio del casino donde se puede pulsar F
    class Puesto
    {
        public Juego juego;
        public string texto;
        public Vector3 pie;            // dónde tiene que estar el jugador (local)
        public Vector3 camara;         // cámara del juego (local)
        public Vector3 mira;           // a dónde mira la cámara (local)
        public Transform objeto;       // máquina o mesa
        public Transform[] rodillos;   // solo tragaperras
        public AudioSource sonido;
    }

    readonly List<Puesto> puestos = new List<Puesto>();
    Transform raiz;
    CamaraPrimeraPersona jugador;
    CharacterController controlador;
    Progreso progreso;
    Camera ojos;
    Vector3 vistaLocal;
    Quaternion giroLocal;
    float campoOriginal;

    Puesto cercano, actual;
    int apuestaElegida;
    bool partidaEnCurso;
    string mensaje = "";
    float mensajeHasta;

    // Transición y cierre
    float fundido;            // 0 = nada, 1 = negro
    int fundidoDireccion;
    System.Action alFundir;
    bool avisoCierre;
    float salidaForzadaEn = -1f;
    int diaEtica = -1;

    // Audio ambiente
    AudioSource ambiente;
    AudioClip clipTirada, clipPremio, clipFicha, clipCarta;

    void Awake()
    {
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this) { Instancia = null; Dentro = false; Jugando = false; }
    }

    public static bool EstaDentro(Vector3 posicion)
    {
        Vector3 d = posicion - Origen;
        return Mathf.Abs(d.x) < Ancho * .5f + 2f && Mathf.Abs(d.z) < Fondo * .5f + 2f && d.y > -3f && d.y < 6f;
    }

    // Abre a las 21:00 (el mismo horario nocturno que la timba). La jornada del juego termina
    // a las 02:00 y te manda a casa, así que el casino cierra a la 01:45 para que dé tiempo a salir.
    public static bool EsDeNoche(Progreso p)
    {
        if (p == null) return false;
        int hora = p.FechaMundo.Hour;
        int minuto = p.FechaMundo.Minute;
        if (hora >= 21 || hora == 0) return true;
        if (hora == 1 && minuto < 45) return true;
        return false;
    }

    // Lo llama LocalesCiudad cuando la jornada acaba a la fuerza (02:00) y te lleva a casa
    public static void CerrarPorJornada()
    {
        if (Instancia == null || !Dentro) return;
        Instancia.LimpiarAlSalir();
    }

    void LimpiarAlSalir()
    {
        // Una apuesta a medias se devuelve: el jugador no ha podido acabarla
        if (partidaEnCurso && apuestaActiva > 0) progreso.RegistrarIngreso(apuestaActiva, "Casino (devolución)");
        apuestaActiva = 0;
        if (actual != null) TerminarJuego();
        if (actual == null && cuerpoOculto.Count > 0) OcultarCuerpo(false);
        Dentro = false;
        if (ambiente != null) ambiente.Stop();
        if (raiz != null) raiz.gameObject.SetActive(false);
    }

    bool Preparado()
    {
        if (jugador == null) jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
        if (jugador == null) return false;
        if (controlador == null) controlador = jugador.GetComponent<CharacterController>();
        if (progreso == null && Progreso.Existe) progreso = Progreso.Instancia;
        return progreso != null;
    }

    // ───────────────────────────── Entrar y salir ─────────────────────────────

    public void Entrar()
    {
        if (Dentro || !Preparado()) return;
        if (!EsDeNoche(progreso)) return;
        Fundir(() =>
        {
            if (raiz == null) Construir();
            raiz.gameObject.SetActive(true);
            // Al reactivarse, los Animator se reinician: hay que decirles otra vez que están en el suelo
            foreach (Animator persona in personal) if (persona != null) persona.SetBool("IsGrounded", true);
            Mover(Origen + new Vector3(0, .1f, -Fondo * .5f + 1.6f), 0f);
            Dentro = true;
            avisoCierre = false;
            salidaForzadaEn = -1f;
            if (ambiente != null) ambiente.Play();
            // La ética baja una vez por noche, igual que con la timba de antes
            int hoy = progreso.DiasTranscurridos;
            if (hoy != diaEtica)
            {
                diaEtica = hoy;
                FinalHistoria.CambiarEtica(-1, "Casino clandestino", null);
            }
            if (!progreso.Flag("casino_visitado"))
            {
                progreso.PonerFlag("casino_visitado", true);
                Mostrar("El Sótano · casino clandestino del Bar El Cruce. Apuestas de 50 a 500 €.", 6f);
            }
        });
    }

    public void Salir()
    {
        if (!Dentro) return;
        if (actual != null) TerminarJuego();
        Fundir(() =>
        {
            LimpiarAlSalir();
            Mover(PuertaBar + new Vector3(.4f, .15f, -1.6f), 180f);   // fuera no se dibuja nada del casino
        });
    }

    void Mover(Vector3 posicion, float giro)
    {
        controlador.enabled = false;
        jugador.transform.position = posicion;
        jugador.AjustarVistaLocal(giro, 0f);
        controlador.enabled = true;
    }

    void Fundir(System.Action accion)
    {
        alFundir = accion;
        fundidoDireccion = 1;
    }

    // ───────────────────────────── Bucle ─────────────────────────────

    void Update()
    {
        // Fundido a negro, acción y vuelta
        if (fundidoDireccion != 0)
        {
            fundido += fundidoDireccion * Time.unscaledDeltaTime * 3.5f;
            if (fundidoDireccion > 0 && fundido >= 1f)
            {
                fundido = 1f;
                fundidoDireccion = -1;
                if (alFundir != null) { System.Action a = alFundir; alFundir = null; a(); }
            }
            else if (fundidoDireccion < 0 && fundido <= 0f)
            {
                fundido = 0f;
                fundidoDireccion = 0;
            }
        }

        if (!Dentro || !Preparado() || PausaJuego.Activa) return;
        Keyboard k = Keyboard.current;
        if (k == null) return;

        ComprobarCierre();

        if (actual != null)
        {
            ActualizarJuego(k);
            return;
        }

        // Buscar el puesto más cercano
        cercano = null;
        float mejor = distanciaInteraccion;
        Vector3 pie = raiz.InverseTransformPoint(jugador.transform.position);
        for (int i = 0; i < puestos.Count; i++)
        {
            Vector3 d = puestos[i].pie - pie;
            d.y = 0;
            if (d.magnitude < mejor) { mejor = d.magnitude; cercano = puestos[i]; }
        }
        if (cercano != null && k.fKey.wasPressedThisFrame) Usar(cercano);
    }

    void ComprobarCierre()
    {
        if (EsDeNoche(progreso)) return;
        if (!avisoCierre)
        {
            avisoCierre = true;
            Mostrar("Es la una y cuarenta y cinco. El encargado cierra: acaba lo que tengas y sube.", 8f);
            salidaForzadaEn = Time.time + 12f;
        }
        // Si no está en mitad de una partida, se le acompaña a la salida al acabar el plazo
        if (salidaForzadaEn > 0 && Time.time > salidaForzadaEn && !partidaEnCurso)
        {
            salidaForzadaEn = -1f;
            Salir();
        }
    }

    void Usar(Puesto p)
    {
        if (p.juego == Juego.Salida) { Salir(); return; }
        if (p.juego == Juego.Encargado)
        {
            Mostrar("Encargado: «Aquí nadie ha visto a nadie. Juega lo que puedas perder y vete a dormir.»", 6f);
            return;
        }
        if (avisoCierre) { Mostrar("Ya no se abren partidas: el casino está cerrando.", 3f); return; }
        actual = p;
        Jugando = true;
        partidaEnCurso = false;
        apuestaElegida = 0;
        resultado = "";
        jugador.FijarEscenaDirigida(true);
        ojos = Camera.main;
        if (ojos != null)
        {
            vistaLocal = ojos.transform.localPosition;
            giroLocal = ojos.transform.localRotation;
            campoOriginal = ojos.fieldOfView;
        }
        OcultarCuerpo(true);
        // El jugador se gira hacia la máquina o la mesa (así al levantarse sigue mirándola)
        Vector3 hacia = raiz.TransformPoint(p.mira) - jugador.transform.position;
        hacia.y = 0;
        if (hacia.sqrMagnitude > .01f) jugador.AjustarVistaLocal(Quaternion.LookRotation(hacia).eulerAngles.y, 0f);
        mezclaCamara = 0f;
        inicioCamara = ojos != null ? ojos.transform.position : Vector3.zero;
        giroInicioCamara = ojos != null ? ojos.transform.rotation : Quaternion.identity;
        if (p.juego == Juego.Blackjack) LimpiarCartas();
        if (p.juego == Juego.Ruleta)
        {
            // Cada mesa de ruleta tiene su propia rueda y su bola
            rueda = ruedasPorMesa[p];
            bola = bolasPorMesa[p];
        }
    }

    void TerminarJuego()
    {
        if (ojos != null)
        {
            ojos.transform.localPosition = vistaLocal;
            ojos.transform.localRotation = giroLocal;
            ojos.fieldOfView = campoOriginal;
        }
        OcultarCuerpo(false);
        jugador.FijarEscenaDirigida(false);
        actual = null;
        Jugando = false;
        partidaEnCurso = false;
    }

    // Con la cámara del juego, el cuerpo del protagonista se pondría delante de la mesa
    readonly List<Renderer> cuerpoOculto = new List<Renderer>();
    void OcultarCuerpo(bool ocultar)
    {
        if (ocultar)
        {
            cuerpoOculto.Clear();
            foreach (Renderer r in jugador.GetComponentsInChildren<Renderer>())
            {
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; cuerpoOculto.Add(r); }
            }
        }
        else
        {
            foreach (Renderer r in cuerpoOculto) if (r != null) r.forceRenderingOff = false;
            cuerpoOculto.Clear();
        }
    }

    float mezclaCamara;
    Vector3 inicioCamara;
    Quaternion giroInicioCamara;

    void LateUpdate()
    {
        if (actual == null || ojos == null) return;
        mezclaCamara = Mathf.Min(1f, mezclaCamara + Time.deltaTime * 2.2f);
        float t = Mathf.SmoothStep(0, 1, mezclaCamara);
        Vector3 destino = raiz.TransformPoint(actual.camara);
        Quaternion giro = Quaternion.LookRotation(raiz.TransformPoint(actual.mira) - destino);
        ojos.transform.SetPositionAndRotation(Vector3.Lerp(inicioCamara, destino, t), Quaternion.Slerp(giroInicioCamara, giro, t));
        ojos.fieldOfView = Mathf.Lerp(campoOriginal, 50f, t);
    }

    void ActualizarJuego(Keyboard k)
    {
        if (!partidaEnCurso)
        {
            if (k.escapeKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame) { TerminarJuego(); return; }
            if (k.digit1Key.wasPressedThisFrame) apuestaElegida = 0;
            if (k.digit2Key.wasPressedThisFrame) apuestaElegida = 1;
            if (k.digit3Key.wasPressedThisFrame) apuestaElegida = 2;
        }
        if (actual.juego == Juego.Tragaperras) ActualizarTragaperras(k);
        else if (actual.juego == Juego.Ruleta) ActualizarRuleta(k);
        else if (actual.juego == Juego.Blackjack) ActualizarBlackjack(k);
        else if (actual.juego == Juego.Dados) ActualizarDados(k);
    }

    // Cobra la apuesta. Si no hay dinero suficiente, no se juega.
    bool Cobrar(int importe)
    {
        if (avisoCierre) { Mostrar("El casino está cerrando.", 2f); return false; }
        if (!progreso.IntentarPagar(importe, "Casino"))
        {
            Mostrar("No llevas " + importe + " € en efectivo.", 2.5f);
            return false;
        }
        apuestaActiva = importe;
        if (clipFicha != null) AudioSource.PlayClipAtPoint(clipFicha, ojos != null ? ojos.transform.position : jugador.transform.position, .6f);
        return true;
    }

    // Paga el premio (si lo hay) y apunta lo ganado para las estadísticas
    void Pagar(int apostado, int cobro, string texto)
    {
        apuestaActiva = 0;
        if (cobro > 0) progreso.RegistrarIngreso(cobro, "Casino");
        if (cobro > apostado) progreso.SumarContador("timba_ganado", cobro - apostado);
        resultado = texto;
        partidaEnCurso = false;
        if (cobro > apostado && clipPremio != null && actual != null && actual.sonido != null) actual.sonido.PlayOneShot(clipPremio, .7f);
    }

    string resultado = "";
    int apuestaActiva;      // lo apostado en la partida que está en marcha
    int Apuesta { get { return apuestas[Mathf.Clamp(apuestaElegida, 0, apuestas.Length - 1)]; } }

    void Mostrar(string texto, float segundos)
    {
        mensaje = texto;
        mensajeHasta = Time.unscaledTime + segundos;
    }

    // ───────────────────────────── Tragaperras ─────────────────────────────
    // 3 rodillos con 5 símbolos equiprobables. Tres iguales: 7 paga x20, BAR x10, el resto x5.
    // Dos iguales: se devuelve la apuesta. Devolución media ≈ 84 %: la casa gana a la larga.

    static readonly string[] Simbolos = { "7", "BAR", "$", "WD", "€" };
    static readonly Color[] ColoresSimbolo = {
        new Color(.9f, .15f, .12f), new Color(.95f, .72f, .25f), new Color(.35f, .85f, .45f),
        new Color(.4f, .65f, 1f), new Color(.92f, .9f, .85f) };
    int[] tirada = new int[3];
    float inicioTirada;
    int apuestaTirada;

    void ActualizarTragaperras(Keyboard k)
    {
        if (!partidaEnCurso)
        {
            if (k.spaceKey.wasPressedThisFrame && Cobrar(Apuesta))
            {
                apuestaTirada = Apuesta;
                for (int i = 0; i < 3; i++) tirada[i] = Random.Range(0, Simbolos.Length);
                inicioTirada = Time.time;
                partidaEnCurso = true;
                resultado = "";
                if (actual.sonido != null && clipTirada != null) actual.sonido.PlayOneShot(clipTirada, .8f);
                Palanca(true);
            }
            return;
        }
        float t = Time.time - inicioTirada;
        if (t > .25f) Palanca(false);
        // Cada rodillo gira y se para uno detrás de otro, enseñando el símbolo ya decidido
        for (int i = 0; i < 3; i++)
        {
            float parada = 1.1f + i * .45f;
            if (t < parada) PonerSimbolo(actual.rodillos[i], (int)(t * 14f + i * 2) % Simbolos.Length, (t * 14f) % 1f);
            else PonerSimbolo(actual.rodillos[i], tirada[i], 0f);
        }
        if (t > 2.2f)
        {
            int premio = 0;
            if (tirada[0] == tirada[1] && tirada[1] == tirada[2])
            {
                if (tirada[0] == 0) premio = apuestaTirada * 20;
                else if (tirada[0] == 1) premio = apuestaTirada * 10;
                else premio = apuestaTirada * 5;
            }
            else if (tirada[0] == tirada[1] || tirada[1] == tirada[2] || tirada[0] == tirada[2]) premio = apuestaTirada;
            if (premio > apuestaTirada) Pagar(apuestaTirada, premio, "¡Premio! Cobras " + premio + " €");
            else if (premio == apuestaTirada) Pagar(apuestaTirada, premio, "Pareja: recuperas la apuesta");
            else Pagar(apuestaTirada, 0, "Nada esta vez");
        }
    }

    void PonerSimbolo(Transform rodillo, int simbolo, float desplazamiento)
    {
        TextMesh texto = rodillo.GetComponentInChildren<TextMesh>();
        texto.text = Simbolos[simbolo];
        texto.color = ColoresSimbolo[simbolo];
        texto.transform.localPosition = new Vector3(0, .06f - desplazamiento * .12f, -.01f);
    }

    void Palanca(bool bajada)
    {
        Transform palanca = actual.objeto.Find("Palanca");
        if (palanca != null) palanca.localRotation = Quaternion.Euler(bajada ? 50f : 0f, 0, 0);
    }

    // ───────────────────────────── Ruleta ─────────────────────────────
    // Ruleta europea (0 a 36). Apuestas: rojo/negro/par/impar/1-18/19-36 pagan x2,
    // docenas x3 y pleno x36. La bola cae en la casilla calculada antes de girar.

    static readonly int[] OrdenRueda = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
    static readonly int[] Rojos = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
    static readonly string[] TiposRuleta = { "Rojo", "Negro", "Par", "Impar", "1-18", "19-36", "1ª docena", "2ª docena", "3ª docena", "Pleno" };
    int tipoRuleta, numeroPleno = 17, numeroRuleta, apuestaRuleta;
    float inicioGiro, giroRuedaInicial, giroRuedaFinal;
    Transform rueda, bola;

    static bool EsRojo(int n)
    {
        for (int i = 0; i < Rojos.Length; i++) if (Rojos[i] == n) return true;
        return false;
    }

    void ActualizarRuleta(Keyboard k)
    {
        if (!partidaEnCurso)
        {
            if (k.leftArrowKey.wasPressedThisFrame) tipoRuleta = (tipoRuleta + TiposRuleta.Length - 1) % TiposRuleta.Length;
            if (k.rightArrowKey.wasPressedThisFrame) tipoRuleta = (tipoRuleta + 1) % TiposRuleta.Length;
            if (tipoRuleta == 9)
            {
                if (k.upArrowKey.wasPressedThisFrame) numeroPleno = (numeroPleno + 1) % 37;
                if (k.downArrowKey.wasPressedThisFrame) numeroPleno = (numeroPleno + 36) % 37;
            }
            if (k.spaceKey.wasPressedThisFrame && Cobrar(Apuesta))
            {
                apuestaRuleta = Apuesta;
                numeroRuleta = Random.Range(0, 37);
                inicioGiro = Time.time;
                giroRuedaInicial = rueda.localEulerAngles.y;
                giroRuedaFinal = giroRuedaInicial + 720f + Random.Range(0f, 360f);
                partidaEnCurso = true;
                resultado = "";
                if (actual.sonido != null && clipTirada != null) actual.sonido.PlayOneShot(clipTirada, .5f);
            }
            return;
        }
        const float duracion = 5f;
        float t = Mathf.Clamp01((Time.time - inicioGiro) / duracion);
        float frenada = 1f - (1f - t) * (1f - t) * (1f - t);   // va frenando poco a poco
        float giroRueda = Mathf.Lerp(giroRuedaInicial, giroRuedaFinal, frenada);
        rueda.localRotation = Quaternion.Euler(0, giroRueda, 0);
        // La bola gira al revés y acaba exactamente en la casilla del número que ha salido
        int casilla = 0;
        for (int i = 0; i < OrdenRueda.Length; i++) if (OrdenRueda[i] == numeroRuleta) casilla = i;
        float anguloCasilla = casilla * 360f / 37f;
        float relativaInicial = anguloCasilla + 360f * 4f;
        float relativa = Mathf.Lerp(relativaInicial, anguloCasilla, frenada);
        float anguloBola = (giroRueda + relativa) * Mathf.Deg2Rad;
        float radio = Mathf.Lerp(.36f, .27f, Mathf.Clamp01((t - .55f) / .3f));
        float salto = t > .55f && t < .85f ? Mathf.Abs(Mathf.Sin(t * 60f)) * .015f : 0f;
        bola.localPosition = new Vector3(Mathf.Sin(anguloBola) * radio, .055f + salto, Mathf.Cos(anguloBola) * radio);
        if (t >= 1f) ResolverRuleta();
    }

    void ResolverRuleta()
    {
        int n = numeroRuleta;
        bool gana = false;
        int multiplicador = 2;
        switch (tipoRuleta)
        {
            case 0: gana = n != 0 && EsRojo(n); break;
            case 1: gana = n != 0 && !EsRojo(n); break;
            case 2: gana = n != 0 && n % 2 == 0; break;
            case 3: gana = n % 2 == 1; break;
            case 4: gana = n >= 1 && n <= 18; break;
            case 5: gana = n >= 19; break;
            case 6: gana = n >= 1 && n <= 12; multiplicador = 3; break;
            case 7: gana = n >= 13 && n <= 24; multiplicador = 3; break;
            case 8: gana = n >= 25; multiplicador = 3; break;
            case 9: gana = n == numeroPleno; multiplicador = 36; break;
        }
        string color = n == 0 ? "verde" : (EsRojo(n) ? "rojo" : "negro");
        if (gana) Pagar(apuestaRuleta, apuestaRuleta * multiplicador, n + " " + color + ". Cobras " + apuestaRuleta * multiplicador + " €");
        else Pagar(apuestaRuleta, 0, n + " " + color + ". Pierdes");
    }

    // ───────────────────────────── Blackjack ─────────────────────────────
    // Reglas de siempre: la banca pide hasta 17. Ganar paga x2, blackjack natural x2,5, empate devuelve.

    readonly List<int> cartasJugador = new List<int>();
    readonly List<int> cartasBanca = new List<int>();
    readonly List<GameObject> cartasMesa = new List<GameObject>();
    int apuestaMano;
    bool bancaDescubierta;
    float esperaBanca;

    void ActualizarBlackjack(Keyboard k)
    {
        if (!partidaEnCurso)
        {
            if (k.spaceKey.wasPressedThisFrame && Cobrar(Apuesta))
            {
                apuestaMano = Apuesta;
                LimpiarCartas();
                cartasJugador.Add(Carta()); cartasBanca.Add(Carta());
                cartasJugador.Add(Carta()); cartasBanca.Add(Carta());
                bancaDescubierta = false;
                esperaBanca = -1f;
                partidaEnCurso = true;
                resultado = "";
                DibujarCartas();
                if (Puntos(cartasJugador) == 21) Plantarse();
            }
            return;
        }
        if (esperaBanca > 0)
        {
            // La banca saca sus cartas de una en una para que se vea
            if (Time.time < esperaBanca) return;
            if (Puntos(cartasBanca) < 17)
            {
                cartasBanca.Add(Carta());
                DibujarCartas();
                esperaBanca = Time.time + .7f;
                return;
            }
            esperaBanca = -1f;
            ResolverBlackjack();
            return;
        }
        if (k.hKey.wasPressedThisFrame)
        {
            cartasJugador.Add(Carta());
            DibujarCartas();
            if (Puntos(cartasJugador) > 21)
            {
                bancaDescubierta = true;
                DibujarCartas();
                Pagar(apuestaMano, 0, "Te pasas con " + Puntos(cartasJugador) + ". Gana la banca");
            }
        }
        if (k.pKey.wasPressedThisFrame) Plantarse();
    }

    void Plantarse()
    {
        bancaDescubierta = true;
        DibujarCartas();
        esperaBanca = Time.time + .7f;
    }

    void ResolverBlackjack()
    {
        int jugadorPuntos = Puntos(cartasJugador);
        int bancaPuntos = Puntos(cartasBanca);
        bool natural = jugadorPuntos == 21 && cartasJugador.Count == 2;
        if (natural && !(bancaPuntos == 21 && cartasBanca.Count == 2))
            Pagar(apuestaMano, apuestaMano * 5 / 2, "¡Blackjack! Cobras " + apuestaMano * 5 / 2 + " €");
        else if (bancaPuntos > 21 || jugadorPuntos > bancaPuntos)
            Pagar(apuestaMano, apuestaMano * 2, jugadorPuntos + " contra " + bancaPuntos + ". Cobras " + apuestaMano * 2 + " €");
        else if (jugadorPuntos == bancaPuntos)
            Pagar(apuestaMano, apuestaMano, "Empate a " + jugadorPuntos + ". Recuperas la apuesta");
        else
            Pagar(apuestaMano, 0, jugadorPuntos + " contra " + bancaPuntos + ". Gana la banca");
    }

    static int Carta() { return Random.Range(1, 14); }

    static int Puntos(List<int> mano)
    {
        int total = 0, ases = 0;
        foreach (int c in mano)
        {
            if (c == 1) { total += 11; ases++; }
            else if (c > 10) total += 10;
            else total += c;
        }
        while (total > 21 && ases > 0) { total -= 10; ases--; }
        return total;
    }

    static string NombreCarta(int c)
    {
        if (c == 1) return "A";
        if (c == 11) return "J";
        if (c == 12) return "Q";
        if (c == 13) return "K";
        return c.ToString();
    }

    void LimpiarCartas()
    {
        foreach (GameObject c in cartasMesa) if (c != null) Destroy(c);
        cartasMesa.Clear();
        cartasJugador.Clear();
        cartasBanca.Clear();
    }

    // Pone las cartas de verdad sobre el tapete: las del jugador cerca de él, las de la banca al fondo
    void DibujarCartas()
    {
        foreach (GameObject c in cartasMesa) if (c != null) Destroy(c);
        cartasMesa.Clear();
        for (int i = 0; i < cartasJugador.Count; i++)
            PonerCarta(new Vector3(-.15f + i * .15f, .815f, -.42f), cartasJugador[i], true, i);
        for (int i = 0; i < cartasBanca.Count; i++)
            PonerCarta(new Vector3(-.15f + i * .15f, .815f, .38f), cartasBanca[i], i == 0 || bancaDescubierta, i + 10);
    }

    void PonerCarta(Vector3 local, int valor, bool bocaArriba, int semilla)
    {
        GameObject marco = Pieza(actual.objeto, "Carta", local, 180f + (semilla % 3 - 1) * 4f, 2.2f);
        if (marco == null) return;
        GameObject carta = marco.transform.parent.gameObject;
        if (!bocaArriba) carta.transform.localRotation *= Quaternion.Euler(0, 0, 180f);
        else
        {
            GameObject numero = new GameObject("Valor");
            numero.transform.SetParent(marco.transform, false);
            numero.transform.localPosition = new Vector3(0, .0016f, 0);
            numero.transform.localRotation = Quaternion.Euler(90, 180, 0);   // la carta ya va girada 180°
            DecoracionLocales.Texto(numero.transform, NombreCarta(valor), Vector3.zero, .05f, .05f,
                semilla % 2 == 0 ? new Color(.1f, .1f, .12f) : new Color(.75f, .1f, .1f));
        }
        cartasMesa.Add(carta);
        if (clipCarta != null && actual.sonido != null) actual.sonido.PlayOneShot(clipCarta, .5f);
    }

    // ───────────────────────────── Dados (Alto / Bajo / Siete) ─────────────────────────────
    // Dos dados. Bajo (2-6) y Alto (8-12) pagan x2; el siete paga x5. Si sale 7, Alto y Bajo pierden.

    static readonly string[] TiposDados = { "Bajo (2-6)", "Siete", "Alto (8-12)" };
    int tipoDados, dado1, dado2, apuestaDados;
    float inicioDados;
    Transform[] dados = new Transform[2];

    void ActualizarDados(Keyboard k)
    {
        if (!partidaEnCurso)
        {
            if (k.leftArrowKey.wasPressedThisFrame) tipoDados = (tipoDados + 2) % 3;
            if (k.rightArrowKey.wasPressedThisFrame) tipoDados = (tipoDados + 1) % 3;
            if (k.spaceKey.wasPressedThisFrame && Cobrar(Apuesta))
            {
                apuestaDados = Apuesta;
                dado1 = Random.Range(1, 7);
                dado2 = Random.Range(1, 7);
                inicioDados = Time.time;
                partidaEnCurso = true;
                resultado = "";
                if (clipCarta != null && actual.sonido != null) actual.sonido.PlayOneShot(clipCarta, .9f);
            }
            return;
        }
        float t = Mathf.Clamp01((Time.time - inicioDados) / 1.6f);
        for (int i = 0; i < 2; i++)
        {
            // Rueda por el tapete de un lado a otro y se para enseñando su número
            float x = Mathf.Lerp(-.9f, .1f + i * .18f, 1f - (1f - t) * (1f - t));
            float y = .742f + Mathf.Abs(Mathf.Sin(t * 14f)) * .12f * (1f - t);
            dados[i].localPosition = new Vector3(x, y, -.05f + i * .14f);
            dados[i].localRotation = t < 1f ? Quaternion.Euler(t * 900f + i * 40, t * 700f, t * 500f) : Quaternion.Euler(0, 15f * i, 0);
            TextMesh cara = dados[i].GetComponentInChildren<TextMesh>(true);
            cara.gameObject.SetActive(t >= 1f);
            cara.text = (i == 0 ? dado1 : dado2).ToString();
        }
        if (t >= 1f)
        {
            int suma = dado1 + dado2;
            bool gana = (tipoDados == 0 && suma <= 6) || (tipoDados == 1 && suma == 7) || (tipoDados == 2 && suma >= 8);
            int multiplicador = tipoDados == 1 ? 5 : 2;
            if (gana) Pagar(apuestaDados, apuestaDados * multiplicador, dado1 + " y " + dado2 + " = " + suma + ". Cobras " + apuestaDados * multiplicador + " €");
            else Pagar(apuestaDados, 0, dado1 + " y " + dado2 + " = " + suma + ". Pierdes");
        }
    }

    // ───────────────────────────── Interfaz ─────────────────────────────

    void OnGUI()
    {
        if (fundido > 0f)
        {
            Color c = GUI.color;
            GUI.color = new Color(0, 0, 0, fundido);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = c;
        }
        if (!Dentro || PausaJuego.Activa) return;
        Matrix4x4 antes = EstiloWD.EmpezarEscala();
        float ancho = EstiloWD.AnchoVirtual, alto = EstiloWD.AltoVirtual;

        if (Time.unscaledTime < mensajeHasta && mensaje.Length > 0)
        {
            GUIStyle aviso = EstiloWD.Estilo(EstiloWD.Letra.Media, 22, EstiloWD.Papel, TextAnchor.MiddleCenter);
            EstiloWD.Plano(new Rect(ancho * .5f - 420, 70, 840, 46), new Color(0, 0, 0, .55f));
            EstiloWD.Texto(new Rect(ancho * .5f - 410, 70, 820, 46), mensaje, aviso);
        }

        if (actual == null)
        {
            GUI.matrix = antes;
            if (cercano != null) EstiloWD.Indicacion(cercano.texto);
            return;
        }

        // Panel del juego: una franja baja y estrecha, para que se vea la mesa
        Rect panel = new Rect(ancho * .5f - 380, alto - 190, 760, 160);
        EstiloWD.Plano(panel, new Color(.03f, .03f, .035f, .82f));
        EstiloWD.Plano(new Rect(panel.x, panel.y, panel.width, 2), EstiloWD.Ambar);
        GUIStyle titulo = EstiloWD.Estilo(EstiloWD.Letra.Condensada, 28, EstiloWD.Ambar);
        GUIStyle texto = EstiloWD.Estilo(EstiloWD.Letra.Regular, 20, EstiloWD.Papel);
        GUIStyle tenue = EstiloWD.Estilo(EstiloWD.Letra.Regular, 17, EstiloWD.PapelApagado);
        EstiloWD.Texto(new Rect(panel.x + 24, panel.y + 12, 400, 34), NombreJuego(actual.juego).ToUpper(), titulo);
        EstiloWD.Texto(new Rect(panel.xMax - 280, panel.y + 16, 256, 30), "Efectivo  " + progreso.Efectivo.ToString("N0") + " €",
            EstiloWD.Estilo(EstiloWD.Letra.Media, 20, EstiloWD.Papel, TextAnchor.UpperRight));

        string linea = "Apuesta  " + Apuesta + " €";
        if (actual.juego == Juego.Ruleta)
            linea += "   ·   " + (tipoRuleta == 9 ? "Pleno al " + numeroPleno : TiposRuleta[tipoRuleta]);
        if (actual.juego == Juego.Dados) linea += "   ·   " + TiposDados[tipoDados];
        if (actual.juego == Juego.Blackjack && cartasJugador.Count > 0)
            linea = "Tú  " + Puntos(cartasJugador) + "     Banca  " + (bancaDescubierta ? Puntos(cartasBanca).ToString() : NombreCarta(cartasBanca[0]) + " + ?");
        EstiloWD.Texto(new Rect(panel.x + 24, panel.y + 52, 712, 30), linea, texto);
        if (resultado.Length > 0)
            EstiloWD.Texto(new Rect(panel.x + 24, panel.y + 84, 712, 30), resultado, EstiloWD.Estilo(EstiloWD.Letra.Media, 20, EstiloWD.Ambar));
        else
            EstiloWD.Texto(new Rect(panel.x + 24, panel.y + 84, 712, 30), Reglas(actual.juego), tenue);

        // Teclas de la parte de abajo
        float x = panel.x + 24;
        float y = panel.yMax - 34;
        if (!partidaEnCurso)
        {
            x += EstiloWD.Tecla(new Vector2(x, y), "1-3", "Apuesta") + 18;
            if (actual.juego == Juego.Ruleta || actual.juego == Juego.Dados) x += EstiloWD.Tecla(new Vector2(x, y), "← →", "Elegir") + 18;
            if (actual.juego == Juego.Ruleta && tipoRuleta == 9) x += EstiloWD.Tecla(new Vector2(x, y), "↑ ↓", "Número") + 18;
            x += EstiloWD.Tecla(new Vector2(x, y), "Espacio", actual.juego == Juego.Blackjack ? "Repartir" : "Jugar") + 18;
            EstiloWD.Tecla(new Vector2(x, y), "Esc", "Levantarse");
        }
        else if (actual.juego == Juego.Blackjack && esperaBanca < 0)
        {
            x += EstiloWD.Tecla(new Vector2(x, y), "H", "Pedir") + 18;
            EstiloWD.Tecla(new Vector2(x, y), "P", "Plantarse");
        }
        GUI.matrix = antes;
    }

    static string NombreJuego(Juego j)
    {
        if (j == Juego.Tragaperras) return "Tragaperras";
        if (j == Juego.Ruleta) return "Ruleta europea";
        if (j == Juego.Blackjack) return "Blackjack";
        if (j == Juego.Dados) return "Dados · Alto o bajo";
        return "";
    }

    static string Reglas(Juego j)
    {
        if (j == Juego.Tragaperras) return "Tres 7: x20 · tres BAR: x10 · otros tríos: x5 · pareja: recuperas la apuesta";
        if (j == Juego.Ruleta) return "Colores, par/impar y mitades x2 · docenas x3 · pleno x36 · el 0 es de la casa";
        if (j == Juego.Blackjack) return "Acércate a 21 sin pasarte · la banca pide hasta 17 · blackjack paga 3 a 2";
        if (j == Juego.Dados) return "Bajo y alto pagan x2 · el siete paga x5 (y hunde alto y bajo)";
        return "";
    }

    // ───────────────────────────── Construcción del interior ─────────────────────────────

    void Construir()
    {
        raiz = new GameObject("Casino Clandestino · El Sótano").transform;
        raiz.position = Origen;
        Color burdeos = new Color(.33f, .05f, .08f), nogal = new Color(.2f, .11f, .06f), oro = new Color(.83f, .62f, .24f);
        Material suelo = DecoracionLocales.Color(new Color(.09f, .07f, .07f));
        Material moqueta = DecoracionLocales.Color(new Color(.3f, .05f, .08f));
        Material moquetaVip = DecoracionLocales.Color(new Color(.12f, .2f, .14f));
        Material techo = DecoracionLocales.Color(new Color(.07f, .05f, .05f));
        Material madera = DecoracionLocales.Color(nogal);
        Material dorado = DecoracionLocales.Color(oro);

        // Caja del edificio: suelo, techo y paredes con colisión
        DecoracionLocales.Caja(raiz, "Suelo", new Vector3(0, -.1f, 0), new Vector3(Ancho, .2f, Fondo), suelo, true);
        DecoracionLocales.Caja(raiz, "Moqueta sala", new Vector3(-1f, .005f, -.5f), new Vector3(17f, .01f, 13f), moqueta);
        DecoracionLocales.Caja(raiz, "Moqueta VIP", new Vector3(9.5f, .005f, 7.5f), new Vector3(6.4f, .01f, 6.4f), moquetaVip);
        DecoracionLocales.Caja(raiz, "Techo", new Vector3(0, Alto + .1f, 0), new Vector3(Ancho, .2f, Fondo), techo, true);
        DecoracionLocales.Caja(raiz, "Pared sur", new Vector3(0, Alto * .5f, -Fondo * .5f - .1f), new Vector3(Ancho, Alto, .2f), madera, true);
        DecoracionLocales.Caja(raiz, "Pared norte", new Vector3(0, Alto * .5f, Fondo * .5f + .1f), new Vector3(Ancho, Alto, .2f), madera, true);
        DecoracionLocales.Caja(raiz, "Pared oeste", new Vector3(-Ancho * .5f - .1f, Alto * .5f, 0), new Vector3(.2f, Alto, Fondo), madera, true);
        DecoracionLocales.Caja(raiz, "Pared este", new Vector3(Ancho * .5f + .1f, Alto * .5f, 0), new Vector3(.2f, Alto, Fondo), madera, true);
        // Molduras del techo y artesonado
        for (int i = -5; i <= 5; i++)
            DecoracionLocales.Caja(raiz, "Viga", new Vector3(i * 2.4f, Alto - .08f, 0), new Vector3(.18f, .16f, Fondo), madera);

        // Paneles de pared modelados en Blender (zócalo, tela burdeos, aplique) a lo largo de los muros
        for (float x = -12f; x <= 12f; x += 2f)
        {
            if (Mathf.Abs(x) > 1.5f) Pieza(raiz, "PanelPared", new Vector3(x, 0, -Fondo * .5f + .04f), 180f);
            if (x < 5f) Pieza(raiz, "PanelPared", new Vector3(x, 0, Fondo * .5f - .04f), 0f);
        }
        for (float z = -10f; z <= 10f; z += 2f)
            Pieza(raiz, "PanelPared", new Vector3(-Ancho * .5f + .04f, 0, z), -90f);
        // Escala del panel al alto del casino: 3,5 m de modelo dentro de 4 m de altura, la cornisa va arriba

        // ── Entrada y recepción (sur) ──
        Pieza(raiz, "PuertaCasino", new Vector3(0, 0, -Fondo * .5f + .02f), 180f);
        Pieza(raiz, "MostradorRecepcion", new Vector3(-4.2f, 0, -8.6f), 0f, 1f, true);
        Pieza(raiz, "VentanillaCaja", new Vector3(-9.5f, 0, -9.9f), 180f, 1f, true);
        for (int i = 0; i < 4; i++)
        {
            Pieza(raiz, "PosteCordon", new Vector3(-1.6f, 0, -9.6f + i * 1.1f), 0f);
            Pieza(raiz, "PosteCordon", new Vector3(1.6f, 0, -9.6f + i * 1.1f), 0f);
        }
        DecoracionLocales.Caja(raiz, "Alfombra entrada", new Vector3(0, .012f, -8.2f), new Vector3(2.4f, .01f, 5f), DecoracionLocales.Color(new Color(.5f, .08f, .1f)));
        DecoracionLocales.Letrero(raiz, "EL SÓTANO", new Vector3(0, 3.35f, -Fondo * .5f + .12f), 2.6f, .45f, nogal, oro, 180f, .06f);
        DecoracionLocales.Letrero(raiz, "CAJA", new Vector3(-9.5f, 2.55f, -Fondo * .5f + .12f), 1.2f, .3f, nogal, oro, 180f, .05f);
        Pieza(raiz, "PlantaAlta", new Vector3(-2.2f, 0, -10.2f), 0f);
        Pieza(raiz, "PlantaAlta", new Vector3(2.2f, 0, -10.2f), 0f);

        // Columnas de mármol que separan zonas
        float[] columnasX = { -6f, 6f };
        float[] columnasZ = { -5f, 0f, 5f };
        foreach (float cx in columnasX)
            foreach (float cz in columnasZ)
                Pieza(raiz, "Columna", new Vector3(cx, 0, cz), 0f, 1f, true);

        // ── Zona de tragaperras (oeste): dos filas enfrentadas ──
        string[] maquinas = { "TragaperrasFrutas", "TragaperrasDiamantes", "TragaperrasEstrellas", "TragaperrasAvenida" };
        int n = 0;
        for (int fila = 0; fila < 2; fila++)
        {
            for (int i = 0; i < 6; i++)
            {
                float z = -6f + i * 1.0f + (i >= 3 ? 2.6f : 0f);
                float x = fila == 0 ? -11.9f : -8.6f;
                float giro = fila == 0 ? -90f : 90f;   // la fila de la pared mira al este, la otra al oeste
                CrearTragaperras(maquinas[n % maquinas.Length], new Vector3(x, 0, z), giro);
                n++;
            }
        }
        DecoracionLocales.Letrero(raiz, "MÁQUINAS", new Vector3(-Ancho * .5f + .12f, 3.2f, 0), 2.2f, .4f, nogal, oro, -90f, .05f);

        // ── Mesas de juego (centro) ──
        CrearRuleta(new Vector3(-1.5f, 0, -2.6f));
        CrearRuleta(new Vector3(-1.5f, 0, 2.8f));
        CrearBlackjack(new Vector3(3.2f, 0, -3.4f));
        CrearBlackjack(new Vector3(3.2f, 0, 1.4f));
        CrearDados(new Vector3(-1.5f, 0, 7.6f));
        for (int i = 0; i < 3; i++)
            Pieza(raiz, "Arana", new Vector3(0.8f, Alto - .62f, -4f + i * 5f), 0f);
        for (int i = 0; i < 3; i++)
            Luz(new Vector3(0.8f, Alto - .9f, -4f + i * 5f), new Color(1f, .78f, .55f), 9f, 2.2f);

        // ── Barra (este) ──
        Pieza(raiz, "BarraCasino", new Vector3(11.4f, 0, -5f), 90f, 1f, true);
        Pieza(raiz, "BotelleroCasino", new Vector3(12.8f, 0, -5f), 90f);
        for (int i = 0; i < 6; i++)
            Pieza(raiz, "Taburete", new Vector3(10.4f, 0, -6.8f + i * .72f), 0f);
        DecoracionLocales.Letrero(raiz, "BAR", new Vector3(Ancho * .5f - .12f, 3.25f, -5f), 1.2f, .35f, nogal, oro, 90f, .05f);
        Luz(new Vector3(11.2f, 3f, -5f), new Color(1f, .7f, .45f), 6f, 1.6f);
        // Zona de descanso junto a la barra
        Pieza(raiz, "SofaChester", new Vector3(9.4f, 0, -9.7f), 180f, 1f, true);
        Pieza(raiz, "MesaBaja", new Vector3(9.4f, 0, -8.5f), 0f);
        Pieza(raiz, "SofaChester", new Vector3(9.4f, 0, 1.3f), 0f, 1f, true);
        Pieza(raiz, "MesaBaja", new Vector3(9.4f, 0, .1f), 0f);

        // ── Sala VIP (noreste), separada por cortinas ──
        Pieza(raiz, "Cortina", new Vector3(7.3f, 0, 4.3f), 0f);
        Pieza(raiz, "Cortina", new Vector3(12f, 0, 4.3f), 0f);
        DecoracionLocales.Caja(raiz, "Barra cortina", new Vector3(9.7f, 3.4f, 4.3f), new Vector3(6.4f, .06f, .06f), dorado);
        Pieza(raiz, "MesaPoker", new Vector3(9.6f, 0, 8f), 0f, 1f, true);
        Pieza(raiz, "SofaChester", new Vector3(12.2f, 0, 8f), 90f, 1f, true);
        Pieza(raiz, "LamparaMesaJuego", new Vector3(9.6f, 2.5f, 8f), 0f);
        Luz(new Vector3(9.6f, 2.3f, 8f), new Color(1f, .62f, .38f), 5f, 1.8f);
        DecoracionLocales.Letrero(raiz, "PRIVADO", new Vector3(9.7f, 3.7f, 4.25f), 1.3f, .26f, nogal, oro, 180f, .04f);
        for (int i = 0; i < 5; i++)    // fichas y cartas en la mesa privada
            Pieza(raiz, "Ficha", new Vector3(9f + i * .25f, .81f, 7.6f + (i % 2) * .4f), 0f, 2.5f);

        // ── Puertas de servicio (norte): aseos, despacho, almacén. Cerradas, con placa física ──
        string[] servicios = { "ASEOS", "DESPACHO", "PERSONAL" };
        for (int i = 0; i < 3; i++)
        {
            float x = -10f + i * 4.5f;
            Pieza(raiz, "PuertaCasino", new Vector3(x, 0, Fondo * .5f - .02f), 0f, .8f);
            DecoracionLocales.Letrero(raiz, servicios[i], new Vector3(x, 2.45f, Fondo * .5f - .14f), .9f, .2f, nogal, oro, 0f, .03f);
        }

        // Luces generales (pocas y cálidas: el casino es oscuro a propósito)
        Luz(new Vector3(-10.2f, 3.4f, -3f), new Color(1f, .7f, .5f), 8f, 1.4f);
        Luz(new Vector3(-10.2f, 3.4f, 3.5f), new Color(1f, .7f, .5f), 8f, 1.4f);
        Luz(new Vector3(0f, 3.4f, -8.5f), new Color(1f, .75f, .55f), 7f, 1.3f);

        // Personal: crupieres, camarero, seguridad y clientes
        Persona(new Vector3(-1.5f, 0, -1.6f), 180f, new Color(.08f, .08f, .09f));    // crupier ruleta 1
        Persona(new Vector3(-1.5f, 0, 3.8f), 180f, new Color(.08f, .08f, .09f));     // crupier ruleta 2
        Persona(new Vector3(3.2f, 0, -2.6f), 180f, new Color(.08f, .08f, .09f));     // crupier blackjack 1
        Persona(new Vector3(3.2f, 0, 2.2f), 180f, new Color(.08f, .08f, .09f));      // crupier blackjack 2
        Persona(new Vector3(-1.5f, 0, 8.6f), 180f, new Color(.08f, .08f, .09f));     // crupier dados
        Persona(new Vector3(12.2f, 0, -4f), -90f, new Color(.55f, .1f, .12f));       // camarero
        Persona(new Vector3(2.3f, 0, -9.8f), 0f, new Color(.1f, .1f, .11f));         // portero
        Persona(new Vector3(7.8f, 0, 3.6f), 180f, new Color(.1f, .1f, .11f));        // seguridad VIP
        Persona(new Vector3(-4.2f, 0, -7.9f), 180f, new Color(.3f, .05f, .08f));       // recepcionista (encargado)
        Persona(new Vector3(-10.4f, 0, -6f), -90f, new Color(.4f, .35f, .3f));       // clientes
        Persona(new Vector3(-10f, 0, 2.6f), 90f, new Color(.25f, .3f, .4f));
        Persona(new Vector3(-0.2f, 0, -3.6f), -60f, new Color(.45f, .4f, .25f));
        Persona(new Vector3(10.4f, 0, -3.4f), 90f, new Color(.3f, .25f, .35f));
        Persona(new Vector3(8.4f, 0, 8.6f), 90f, new Color(.2f, .2f, .22f));
        Persona(new Vector3(10.8f, 0, 8.6f), -90f, new Color(.35f, .3f, .28f));

        // Puestos sin juego: salida y encargado
        Puesto salida = new Puesto();
        salida.juego = Juego.Salida;
        salida.texto = "F · Subir al bar";
        salida.pie = new Vector3(0, 0, -Fondo * .5f + 1f);
        puestos.Add(salida);
        Puesto encargado = new Puesto();
        encargado.juego = Juego.Encargado;
        encargado.texto = "F · Hablar con el encargado";
        encargado.pie = new Vector3(-4.2f, 0, -9.5f);
        puestos.Add(encargado);

        CrearAudio();
        raiz.gameObject.SetActive(false);
    }

    // Las piezas del casino salen de Blender giradas 180° respecto a lo que esperamos en Unity
    // (el frente queda hacia +Z). Las colocamos con 180° más y devolvemos un hijo "Marco" girado
    // otra vez 180°: así, dentro del marco, el frente es -Z como en Blender y lo que se pone encima
    // (rodillos, cartas, la rueda...) usa las mismas medidas que en el script de Blender.
    GameObject Pieza(Transform padre, string nombre, Vector3 posicion, float giro, float escala = 1f, bool solido = false)
    {
        GameObject modelo = DecoracionLocales.Poner(padre, nombre, posicion, giro + 180f, escala, solido);
        if (modelo == null) return null;
        GameObject marco = new GameObject("Marco");
        marco.transform.SetParent(modelo.transform, false);
        marco.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        return marco;
    }

    void Luz(Vector3 local, Color color, float alcance, float intensidad)
    {
        GameObject g = new GameObject("Luz casino");
        g.transform.SetParent(raiz, false);
        g.transform.localPosition = local;
        Light luz = g.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.range = alcance;
        luz.intensity = intensidad;
        luz.shadows = LightShadows.None;
    }

    readonly List<Animator> personal = new List<Animator>();

    void Persona(Vector3 local, float giro, Color ropa)
    {
        Animator actor = SeguridadCiudad.CrearPersonalBanco(raiz.TransformPoint(local), raiz);
        if (actor == null) return;
        actor.transform.localRotation = Quaternion.Euler(0, giro, 0);
        // Uno de cada dos (crupieres, camareras, clientas) es una mujer, con su propia ropa
        if (personal.Count % 2 == 1)
        {
            string[] mujeres = { "NPC_Mujer_Morena", "NPC_Mujer_Rubia", "NPC_Mujer_Rizos", "NPC_Mujer_Pelirroja", "NPC_Mujer_Canosa",
                "NPC_Mujer_Oficina", "NPC_Mujer_Estudiante", "NPC_Mujer_Deportista" };
            if (AspectoPersonaje.Aplicar(actor.gameObject, mujeres[(personal.Count / 2) % mujeres.Length]))
            {
                actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                personal.Add(actor);
                return;
            }
        }
        MaterialPropertyBlock bloque = new MaterialPropertyBlock();
        bloque.SetColor("_BaseColor", ropa);
        foreach (SkinnedMeshRenderer r in actor.GetComponentsInChildren<SkinnedMeshRenderer>()) r.SetPropertyBlock(bloque);
        actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        personal.Add(actor);   // si no, al entrar se ven en pose de T un instante
    }

    AudioSource FuenteEspacial(Transform padre)
    {
        AudioSource fuente = padre.gameObject.AddComponent<AudioSource>();
        fuente.spatialBlend = 1f;
        fuente.minDistance = 1.5f;
        fuente.maxDistance = 12f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.playOnAwake = false;
        return fuente;
    }

    void CrearTragaperras(string modelo, Vector3 local, float giro)
    {
        GameObject maquina = Pieza(raiz, modelo, local, giro, 1f, true);
        if (maquina == null) return;
        GameObject palanca = Pieza(maquina.transform, "Palanca", new Vector3(.37f, 1.05f, 0f), 0f);
        if (palanca != null) palanca.name = "Palanca";
        Pieza(raiz, "Taburete", local + Quaternion.Euler(0, giro, 0) * new Vector3(0, 0, -.75f), 0f);
        // Tres rodillos: placas claras con el símbolo encima, delante de la ventana negra
        Transform[] rodillos = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject rodillo = DecoracionLocales.Caja(maquina.transform, "Rodillo", new Vector3(-.18f + i * .18f, 1.32f, -.165f),
                new Vector3(.16f, .38f, .01f), DecoracionLocales.Color(new Color(.95f, .93f, .86f)));
            Transform soporte = new GameObject("Simbolo").transform;
            soporte.SetParent(rodillo.transform.parent, false);
            soporte.localPosition = rodillo.transform.localPosition;
            soporte.localRotation = Quaternion.identity;
            Destroy(rodillo.GetComponent<Collider>());
            rodillo.transform.SetParent(soporte, true);
            DecoracionLocales.Texto(soporte, "BAR", new Vector3(0, .06f, -.01f), .13f, .12f, ColoresSimbolo[0]);
            rodillos[i] = soporte;
            PonerSimboloInicial(soporte, (i * 2 + local.GetHashCode()) % Simbolos.Length);
        }
        Puesto p = new Puesto();
        p.juego = Juego.Tragaperras;
        p.texto = "F · Jugar a la máquina";
        p.objeto = maquina.transform;
        p.rodillos = rodillos;
        Quaternion q = Quaternion.Euler(0, giro, 0);
        p.pie = local + q * new Vector3(0, 0, -.8f);
        p.camara = local + q * new Vector3(.05f, 1.45f, -.95f);
        p.mira = local + q * new Vector3(0, 1.25f, 0);
        p.sonido = FuenteEspacial(maquina.transform);
        puestos.Add(p);
    }

    void PonerSimboloInicial(Transform soporte, int simbolo)
    {
        if (simbolo < 0) simbolo = -simbolo;
        TextMesh texto = soporte.GetComponentInChildren<TextMesh>();
        texto.text = Simbolos[simbolo % Simbolos.Length];
        texto.color = ColoresSimbolo[simbolo % Simbolos.Length];
    }

    void CrearRuleta(Vector3 local)
    {
        GameObject mesa = Pieza(raiz, "MesaRuleta", local, 0f, 1f, true);
        if (mesa == null) return;
        Vector3 centroRueda = new Vector3(-.9f, .86f, 0);
        Pieza(mesa.transform, "CuencoRuleta", centroRueda, 0f);
        // La rueda gira entera: usamos el modelo, no su marco
        GameObject ruedaObj = Pieza(mesa.transform, "RuedaRuleta", centroRueda + new Vector3(0, .02f, 0), 0f).transform.parent.gameObject;
        // Las 37 casillas de colores y sus números, en el orden real de la ruleta europea
        for (int i = 0; i < 37; i++)
        {
            float angulo = i * 360f / 37f;
            Quaternion q = Quaternion.Euler(0, angulo, 0);
            int numero = OrdenRueda[i];
            Color color = numero == 0 ? new Color(.1f, .45f, .2f) : (EsRojo(numero) ? new Color(.68f, .1f, .1f) : new Color(.06f, .06f, .07f));
            GameObject casilla = DecoracionLocales.Caja(ruedaObj.transform, "Casilla " + numero, q * new Vector3(0, .031f, .27f),
                new Vector3(.05f, .006f, .12f), DecoracionLocales.Color(color));
            casilla.transform.localRotation = q;
            Transform etiqueta = new GameObject("Numero").transform;
            etiqueta.SetParent(ruedaObj.transform, false);
            etiqueta.localPosition = q * new Vector3(0, .036f, .3f);
            etiqueta.localRotation = q * Quaternion.Euler(90, 180, 0);
            DecoracionLocales.Texto(etiqueta, numero.ToString(), Vector3.zero, .03f, .025f, new Color(.95f, .92f, .85f));
        }
        GameObject bolaObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(bolaObj.GetComponent<Collider>());
        bolaObj.name = "Bola";
        bolaObj.transform.SetParent(ruedaObj.transform.parent, false);
        bolaObj.GetComponent<Renderer>().sharedMaterial = DecoracionLocales.Color(new Color(.96f, .96f, .94f));
        bolaObj.transform.localScale = Vector3.one * .022f;
        // La bola es hija de la mesa (no de la rueda), y se mueve en el sistema del centro de la rueda
        Transform centro = new GameObject("Centro rueda").transform;
        centro.SetParent(mesa.transform, false);
        centro.localPosition = ruedaObj.transform.localPosition;
        bolaObj.transform.SetParent(centro, false);
        bolaObj.transform.localPosition = new Vector3(0, .055f, .27f);
        ruedaObj.transform.SetParent(centro, true);
        rueda = ruedaObj.transform;
        bola = bolaObj.transform;
        Pieza(raiz, "LamparaMesaJuego", local + new Vector3(0, 2.6f, 0), 0f);
        for (int i = 0; i < 3; i++)
            Pieza(raiz, "Taburete", local + new Vector3(-.2f + i * .7f, 0, -1.1f), 0f);

        Puesto p = new Puesto();
        p.juego = Juego.Ruleta;
        p.texto = "F · Jugar a la ruleta";
        p.objeto = mesa.transform;
        p.pie = local + new Vector3(-.6f, 0, -1.2f);
        p.camara = local + new Vector3(-.4f, 1.75f, -1.25f);
        p.mira = local + new Vector3(-.55f, .8f, 0);
        p.sonido = FuenteEspacial(mesa.transform);
        // Cada mesa guarda su propia rueda y bola
        ruedasPorMesa[p] = rueda;
        bolasPorMesa[p] = bola;
        puestos.Add(p);
    }

    readonly Dictionary<Puesto, Transform> ruedasPorMesa = new Dictionary<Puesto, Transform>();
    readonly Dictionary<Puesto, Transform> bolasPorMesa = new Dictionary<Puesto, Transform>();

    void CrearBlackjack(Vector3 local)
    {
        GameObject mesa = Pieza(raiz, "MesaBlackjack", local, 0f, 1f, true);
        if (mesa == null) return;
        Pieza(raiz, "LamparaMesaJuego", local + new Vector3(0, 2.6f, -.2f), 0f);
        for (int i = 0; i < 4; i++)
        {
            float a = (-45f + i * 30f) * Mathf.Deg2Rad;
            Pieza(raiz, "Taburete", local + new Vector3(Mathf.Sin(a) * 1.4f, 0, -Mathf.Cos(a) * 1.4f), 0f);
        }
        for (int i = 0; i < 6; i++)
            Pieza(mesa.transform, "Ficha", new Vector3(-.18f + (i % 3) * .05f, .852f + (i / 3) * .004f, .06f), 0f, 2.5f);
        Puesto p = new Puesto();
        p.juego = Juego.Blackjack;
        p.texto = "F · Jugar al blackjack";
        p.objeto = mesa.transform;
        p.pie = local + new Vector3(0, 0, -1.4f);
        p.camara = local + new Vector3(0, 1.85f, -1.1f);
        p.mira = local + new Vector3(0, .8f, .05f);
        p.sonido = FuenteEspacial(mesa.transform);
        puestos.Add(p);
    }

    void CrearDados(Vector3 local)
    {
        GameObject mesa = Pieza(raiz, "MesaDados", local, 0f, 1f, true);
        if (mesa == null) return;
        Pieza(raiz, "LamparaMesaJuego", local + new Vector3(0, 2.6f, 0), 0f);
        for (int i = 0; i < 2; i++)
        {
            GameObject dado = Pieza(mesa.transform, "Dado", new Vector3(.1f + i * .18f, .742f, -.05f + i * .14f), 0f, 3f);
            if (dado == null) continue;
            Transform cara = new GameObject("Cara").transform;
            cara.SetParent(dado.transform, false);
            cara.localPosition = new Vector3(0, .0185f, 0);
            cara.localRotation = Quaternion.Euler(90, 0, 0);
            DecoracionLocales.Texto(cara, "6", Vector3.zero, .014f, .014f, new Color(.1f, .1f, .12f));
            dados[i] = dado.transform.parent;   // se mueve el modelo entero
        }
        Puesto p = new Puesto();
        p.juego = Juego.Dados;
        p.texto = "F · Jugar a los dados";
        p.objeto = mesa.transform;
        p.pie = local + new Vector3(0, 0, -1f);
        p.camara = local + new Vector3(-.2f, 1.75f, -1.05f);
        p.mira = local + new Vector3(-.2f, .74f, 0);
        p.sonido = FuenteEspacial(mesa.transform);
        puestos.Add(p);
    }

    // ───────────────────────────── Audio procedimental ─────────────────────────────
    // No hay sonidos de casino en el proyecto: los generamos con ondas sencillas.

    void CrearAudio()
    {
        int frecuencia = 22050;
        // Murmullo de fondo: ruido suavizado muy bajo
        float[] murmullo = new float[frecuencia * 4];
        float filtro = 0;
        for (int i = 0; i < murmullo.Length; i++)
        {
            filtro = Mathf.Lerp(filtro, Random.Range(-1f, 1f), .04f);
            murmullo[i] = filtro * .5f * (.75f + .25f * Mathf.Sin(i * .0007f));
        }
        AudioClip clipMurmullo = AudioClip.Create("Murmullo casino", murmullo.Length, 1, frecuencia, false);
        clipMurmullo.SetData(murmullo, 0);
        ambiente = raiz.gameObject.AddComponent<AudioSource>();
        ambiente.clip = clipMurmullo;
        ambiente.loop = true;
        ambiente.volume = .18f;
        ambiente.spatialBlend = 0f;
        ambiente.playOnAwake = false;

        clipTirada = Tono("Tirada", new float[] { 660, 880, 990 }, .09f, frecuencia);
        clipPremio = Tono("Premio", new float[] { 784, 988, 1175, 1568 }, .14f, frecuencia);
        clipFicha = Golpe("Ficha", 3200f, .05f, frecuencia);
        clipCarta = Golpe("Carta", 1400f, .07f, frecuencia);
    }

    static AudioClip Tono(string nombre, float[] notas, float duracionNota, int frecuencia)
    {
        int porNota = (int)(duracionNota * frecuencia);
        float[] datos = new float[porNota * notas.Length];
        for (int n = 0; n < notas.Length; n++)
            for (int i = 0; i < porNota; i++)
            {
                float envolvente = 1f - (float)i / porNota;
                datos[n * porNota + i] = Mathf.Sin(2 * Mathf.PI * notas[n] * i / frecuencia) * .35f * envolvente;
            }
        AudioClip clip = AudioClip.Create(nombre, datos.Length, 1, frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }

    static AudioClip Golpe(string nombre, float tono, float duracion, int frecuencia)
    {
        int muestras = (int)(duracion * frecuencia);
        float[] datos = new float[muestras];
        for (int i = 0; i < muestras; i++)
        {
            float envolvente = Mathf.Exp(-i / (muestras * .18f));
            datos[i] = (Mathf.Sin(2 * Mathf.PI * tono * i / frecuencia) * .5f + Random.Range(-.5f, .5f)) * .5f * envolvente;
        }
        AudioClip clip = AudioClip.Create(nombre, muestras, 1, frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // ───────────────────────────── Para la herramienta de pruebas del editor ─────────────────────────────
#if UNITY_EDITOR
    public int PuestosDisponibles { get { return puestos.Count; } }
    public void ProbarJuego(string nombre)
    {
        if (!Dentro) return;
        for (int i = 0; i < puestos.Count; i++)
        {
            if (puestos[i].juego.ToString() == nombre)
            {
                Mover(raiz.TransformPoint(puestos[i].pie) + Vector3.up * .1f, 0f);
                Usar(puestos[i]);
                return;
            }
        }
    }
    public void TerminarPrueba() { if (actual != null && !partidaEnCurso) TerminarJuego(); }
#endif
}
