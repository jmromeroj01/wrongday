#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Director del tráiler de Wrong Day. SOLO EDITOR: no entra en la build del juego.
// Graba cada toma fotograma a fotograma (Time.captureFramerate = 30) con una cámara propia.
// Como la cámara renderiza a una textura, el HUD, la mira y los textos de OnGUI no salen en el vídeo.
// Las imágenes van a Trailer_WrongDay/04_Grabaciones_Originales/<toma>/ y luego Python + FFmpeg montan el tráiler.
public class TrailerDirector : MonoBehaviour
{
    public enum Tipo { Camino, Coche, CochePasa, Actor, Cinematica, Policia, Casino }

    // Una toma del tráiler
    public class Toma
    {
        public string id;
        public string nombre;
        public Tipo tipo;
        public float segundos = 6f;
        public float hora = 10f;
        public Vector3 camaraInicio, camaraFin;   // posición de la cámara (mundo, o local al coche)
        public Vector3 miraInicio, miraFin;       // a dónde mira
        public float campo = 45f;                 // campo de visión
        public string extra = "";                 // nombre de la cinemática, etc.
        public Vector3 actorInicio, actorFin;     // recorrido del protagonista (tipo Actor)
        public float esperaInicial = 0f;          // segundos de la cinemática antes de empezar a grabar
        public bool esGameplay;                   // true si es juego real (tráfico, policía); false si está preparada
    }

    public static TrailerDirector Instancia { get; private set; }
    public static string Carpeta
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Trailer_WrongDay")); }
    }

    public readonly List<Toma> tomas = new List<Toma>();
    public bool Grabando { get; private set; }
    public string Estado { get; private set; }

    const int Ancho = 1920, Alto = 1080, Fps = 30;

    Camera camara;
    RenderTexture textura;
    Texture2D lectura;
    CamaraPrimeraPersona jugador;
    Camera ojos;   // cámara del jugador: las cinemáticas del juego la mueven
    Transform cocheSeguido;
    Animator actor;
    readonly List<Renderer> cuerpoOculto = new List<Renderer>();

    void Awake()
    {
        Instancia = this;
        Estado = "Listo";
        CrearTomas();
    }

    // ───────────────────────────── Guion de cámaras ─────────────────────────────

    Toma Nueva(string id, string nombre, Tipo tipo, float segundos, float hora, bool esGameplay)
    {
        Toma t = new Toma();
        t.id = id; t.nombre = nombre; t.tipo = tipo; t.segundos = segundos; t.hora = hora; t.esGameplay = esGameplay;
        tomas.Add(t);
        return t;
    }

    void Mov(Toma t, Vector3 c0, Vector3 c1, Vector3 m0, Vector3 m1, float campo)
    {
        t.camaraInicio = c0; t.camaraFin = c1; t.miraInicio = m0; t.miraFin = m1; t.campo = campo;
    }

    void CrearTomas()
    {
        Toma t;
        // ACTO I · Un día normal
        t = Nueva("001", "Ciudad_Amanecer_Aerea", Tipo.Camino, 8f, 7.1f, false);
        Mov(t, new Vector3(-30, 62, -70), new Vector3(30, 52, -40), new Vector3(110, 0, 80), new Vector3(140, 0, 100), 45);
        t = Nueva("002", "Ciudad_Amanecer_Estadio", Tipo.Camino, 7f, 7.4f, false);
        Mov(t, new Vector3(235, 48, 170), new Vector3(250, 40, 80), new Vector3(150, 0, 95), new Vector3(145, 0, 85), 45);
        t = Nueva("003", "Avenida_Ras_Suelo", Tipo.Camino, 6f, 9f, true);
        Mov(t, new Vector3(5, 1.1f, 56.5f), new Vector3(30, 1.1f, 56.5f), new Vector3(60, 1.6f, 58), new Vector3(85, 1.6f, 58), 50);
        t = Nueva("004", "Vehiculo_Seguimiento_Trasero", Tipo.Coche, 6f, 9.4f, true);
        Mov(t, new Vector3(0, 1.7f, -7f), new Vector3(0, 1.4f, -5.5f), new Vector3(0, 1f, 6), new Vector3(0, 1f, 6), 50);
        t.extra = "60,0,60";
        t = Nueva("005", "Cafe_del_Norte_Exterior", Tipo.Camino, 6f, 10f, false);
        Mov(t, new Vector3(82, 1.6f, 124), new Vector3(97, 1.9f, 122), new Vector3(90.6f, 2.2f, 111.4f), new Vector3(90.6f, 2.2f, 111.4f), 50);
        t = Nueva("006", "Barrio_Residencial_Travelling", Tipo.Camino, 7f, 8.4f, false);
        Mov(t, new Vector3(25, 2.2f, 236), new Vector3(65, 2.2f, 236), new Vector3(45, 2, 262), new Vector3(85, 2, 262), 50);
        t = Nueva("007", "Protagonista_Sale_De_Casa", Tipo.Actor, 7f, 8f, false);
        Mov(t, new Vector3(57, 1.55f, 22.5f), new Vector3(58.5f, 1.6f, 24.2f), Vector3.zero, Vector3.zero, 42);
        t.actorInicio = new Vector3(67.6f, 0, 26.8f); t.actorFin = new Vector3(60.5f, 0, 26.8f);
        t = Nueva("008", "Vehiculo_Lateral", Tipo.Coche, 5f, 9.6f, true);
        Mov(t, new Vector3(-4.6f, 1.1f, -0.5f), new Vector3(-4.6f, 1.1f, 1.2f), new Vector3(0, .9f, 0), new Vector3(0, .9f, 1.2f), 45);
        t.extra = "120,0,40";
        t = Nueva("009", "Vehiculo_Ruedas_Cerca", Tipo.Coche, 4f, 9.8f, true);
        Mov(t, new Vector3(-2.1f, .35f, 1.6f), new Vector3(-2.1f, .35f, 1.2f), new Vector3(0, .35f, .9f), new Vector3(0, .35f, .9f), 40);
        t.extra = "60,0,60";
        t = Nueva("010", "Vehiculo_Pasa_Camara", Tipo.CochePasa, 5f, 10.2f, true);
        t.extra = "120,0,80";

        // ACTO II · Todo cambia
        t = Nueva("011", "Conversacion_Presidente_Turno", Tipo.Cinematica, 14f, 8.3f, false);
        t.extra = "Turno de mañana"; t.esperaInicial = .5f;
        t = Nueva("036", "Conversacion_Numero_Oculto", Tipo.Cinematica, 14f, 18.5f, false);
        t.extra = "Número oculto"; t.esperaInicial = .5f;
        t = Nueva("037", "Conversacion_Senor_Salas", Tipo.Cinematica, 14f, 21f, false);
        t.extra = "El señor Salas"; t.esperaInicial = .5f;
        t = Nueva("012", "Mansion_Atardecer", Tipo.Camino, 7f, 19.2f, false);
        Mov(t, new Vector3(-118, 9, 32), new Vector3(-126, 6, 46), new Vector3(-156, 4, 60), new Vector3(-158, 4, 60), 45);
        t = Nueva("013", "Protagonista_Primer_Plano_Noche", Tipo.Actor, 7f, 21.3f, false);
        Mov(t, new Vector3(2.6f, 1.62f, 0), new Vector3(1.15f, 1.62f, 0), Vector3.zero, Vector3.zero, 35);
        t.actorInicio = new Vector3(48, 0, 57.5f); t.actorFin = t.actorInicio; t.extra = "relativa";
        t = Nueva("014", "Ciudad_Atardecer_Aerea", Tipo.Camino, 7f, 19.6f, false);
        Mov(t, new Vector3(180, 45, -50), new Vector3(140, 40, -45), new Vector3(90, 0, 70), new Vector3(70, 0, 70), 45);

        // ACTO III · La ciudad y sus posibilidades
        t = Nueva("015", "Banco_Central_Exterior", Tipo.Camino, 6f, 11f, false);
        Mov(t, new Vector3(127, 2, 6), new Vector3(127, 2.6f, 25), new Vector3(111.5f, 3.5f, 15.9f), new Vector3(111.5f, 3.5f, 15.9f), 50);
        t = Nueva("016", "Calle_Comercial_Sur", Tipo.Camino, 6f, 11.5f, false);
        Mov(t, new Vector3(20, 2.2f, -1), new Vector3(70, 2.2f, -1), new Vector3(40, 2, -15), new Vector3(90, 2, -15), 50);
        t = Nueva("017", "Estadio_Aereo", Tipo.Camino, 6f, 12f, false);
        Mov(t, new Vector3(150, 32, 25), new Vector3(175, 26, 55), new Vector3(148, 0, 88), new Vector3(148, 0, 88), 45);
        t = Nueva("018", "Cinematica_Archivo_Banco", Tipo.Cinematica, 14f, 11f, false);
        t.extra = "Archivo del banco"; t.esperaInicial = 1f;
        t = Nueva("019", "Cinematica_Terminal_Banco", Tipo.Cinematica, 12f, 11f, false);
        t.extra = "Terminal del banco"; t.esperaInicial = 1f;
        t = Nueva("020", "Cinematica_Hospital", Tipo.Cinematica, 10f, 12f, false);
        t.extra = "Hospital"; t.esperaInicial = 1f;
        t = Nueva("021", "Cinematica_Comisaria", Tipo.Cinematica, 10f, 12f, false);
        t.extra = "Comisaría"; t.esperaInicial = 1f;
        t = Nueva("022", "Vehiculo_Seguimiento_Frontal", Tipo.Coche, 5f, 13f, true);
        Mov(t, new Vector3(.6f, 1.2f, 7.5f), new Vector3(.3f, 1.1f, 6.5f), new Vector3(0, 1f, 0), new Vector3(0, 1f, 0), 45);
        t.extra = "200,0,60";
        t = Nueva("023", "Barrio_Residencial_Aereo", Tipo.Camino, 6f, 13.5f, false);
        Mov(t, new Vector3(60, 25, 150), new Vector3(110, 25, 150), new Vector3(70, 0, 210), new Vector3(120, 0, 210), 50);

        // ACTO IV · Las consecuencias
        t = Nueva("024", "Casino_Sala_Principal", Tipo.Casino, 7f, 23f, false);
        Mov(t, new Vector3(0, 1.75f, -9.5f), new Vector3(0, 1.85f, -4.5f), new Vector3(0, 1.1f, 4), new Vector3(0, 1f, 4), 55);
        t = Nueva("025", "Casino_Ruleta_Detalle", Tipo.Casino, 5f, 23f, false);
        Mov(t, new Vector3(-3.2f, 1.25f, -3.4f), new Vector3(-3.0f, 1.2f, -3.1f), new Vector3(-2.4f, .86f, -2.6f), new Vector3(-2.4f, .86f, -2.6f), 40);
        t.extra = "ruleta";
        t = Nueva("026", "Casino_Tragaperras", Tipo.Casino, 5f, 23f, false);
        Mov(t, new Vector3(-10.25f, 1.55f, -7.5f), new Vector3(-10.25f, 1.55f, -3.5f), new Vector3(-11.9f, 1.3f, -4f), new Vector3(-11.9f, 1.3f, 1f), 50);
        t = Nueva("027", "Avenida_Noche_Farolas", Tipo.Camino, 7f, 22.5f, true);
        Mov(t, new Vector3(5, 1.3f, 63.5f), new Vector3(35, 1.3f, 63.5f), new Vector3(60, 2, 61), new Vector3(90, 2, 61), 50);
        t = Nueva("028", "Vehiculo_Noche_Seguimiento", Tipo.Coche, 6f, 22.6f, true);
        Mov(t, new Vector3(2.2f, 1.5f, -6.5f), new Vector3(1.4f, 1.4f, -5.5f), new Vector3(0, 1f, 6), new Vector3(0, 1f, 6), 50);
        t.extra = "60,0,60";
        t = Nueva("029", "Bar_El_Cruce_Noche", Tipo.Camino, 6f, 23.2f, false);
        Mov(t, new Vector3(38, 1.4f, 62), new Vector3(53, 1.7f, 61), new Vector3(47.9f, 2, 51.5f), new Vector3(47.9f, 2, 51.5f), 50);
        t = Nueva("030", "Policia_Llega_Sirenas", Tipo.Policia, 10f, 22.8f, true);
        Mov(t, new Vector3(-6, .7f, -3), new Vector3(-6, .9f, -3), new Vector3(10, 1, 10), new Vector3(10, 1, 10), 50);
        t = Nueva("031", "Policia_Coche_Seguimiento", Tipo.Policia, 6f, 22.8f, true);
        Mov(t, new Vector3(0, 1.8f, -7f), new Vector3(0, 1.5f, -6f), new Vector3(0, 1f, 6), new Vector3(0, 1f, 6), 50);
        t.extra = "seguir";
        t = Nueva("032", "Mansion_Noche", Tipo.Camino, 7f, 23.3f, false);
        Mov(t, new Vector3(-122, 4.5f, 42), new Vector3(-131, 3.5f, 53), new Vector3(-156, 3.5f, 60), new Vector3(-157, 3.5f, 60), 45);

        // ACTO V · Clímax y plano final
        t = Nueva("033", "Protagonista_Mira_La_Ciudad", Tipo.Actor, 9f, 23.5f, false);
        Mov(t, new Vector3(-2.4f, 1.9f, -2.6f), new Vector3(-2.9f, 1.8f, -1.6f), Vector3.zero, Vector3.zero, 40);
        t.actorInicio = new Vector3(118, 0, 52); t.actorFin = t.actorInicio; t.extra = "relativa";
        t = Nueva("034", "Ciudad_Noche_Aerea", Tipo.Camino, 8f, 23.6f, false);
        Mov(t, new Vector3(60, 55, -60), new Vector3(90, 48, -35), new Vector3(110, 0, 80), new Vector3(120, 0, 90), 45);
        t = Nueva("035", "Protagonista_Camina_Noche", Tipo.Actor, 7f, 22.4f, false);
        Mov(t, new Vector3(0, 1.5f, -3.5f), new Vector3(0, 1.5f, -3.2f), Vector3.zero, Vector3.zero, 45);
        t.actorInicio = new Vector3(20, 0, 64.5f); t.actorFin = new Vector3(29, 0, 64.5f); t.extra = "seguir";
    }

    // ───────────────────────────── Grabación ─────────────────────────────

    public void Grabar(List<Toma> lista)
    {
        if (Grabando) return;
        StartCoroutine(GrabarTodas(lista));
    }

    IEnumerator GrabarTodas(List<Toma> lista)
    {
        Grabando = true;
        // La hora del juego solo avanza: grabamos de la mañana a la noche para no pasar de las 02:00
        lista.Sort(CompararHora);
        Preparar();
        foreach (Toma t in lista)
        {
            Estado = "Grabando " + t.id + " " + t.nombre;
            yield return GrabarToma(t);
            Limpiar();
        }
        Terminar();
        Estado = "Terminado (" + lista.Count + " tomas)";
        Grabando = false;
    }

    static int CompararHora(Toma a, Toma b) { return a.hora.CompareTo(b.hora); }

    void Preparar()
    {
        jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
        if (jugador != null && jugador.cameraHolder != null) ojos = jugador.cameraHolder.GetComponentInChildren<Camera>();
        GameObject g = new GameObject("Cámara del tráiler");
        camara = g.AddComponent<Camera>();
        camara.enabled = false;           // la renderizamos nosotros, a mano
        camara.nearClipPlane = .05f;
        camara.farClipPlane = 1500f;
        UniversalAdditionalCameraData datos = camara.GetUniversalAdditionalCameraData();
        datos.renderPostProcessing = true;
        datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        datos.antialiasingQuality = AntialiasingQuality.High;
        textura = new RenderTexture(Ancho, Alto, 24, RenderTextureFormat.ARGB32);
        textura.antiAliasing = 1;
        camara.targetTexture = textura;
        lectura = new Texture2D(Ancho, Alto, TextureFormat.RGB24, false);
        // Ocultamos el cuerpo del jugador y lo dejamos quieto
        if (jugador != null)
        {
            foreach (Renderer r in jugador.GetComponentsInChildren<Renderer>())
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; cuerpoOculto.Add(r); }
        }
        UnityEditor.SessionState.SetBool(Progreso.PruebaCinematicaActiva, true);   // no se guarda la partida
    }

    void Terminar()
    {
        Time.captureFramerate = 0;
        foreach (Renderer r in cuerpoOculto) if (r != null) r.forceRenderingOff = false;
        cuerpoOculto.Clear();
        if (camara != null) Destroy(camara.gameObject);
        if (textura != null) textura.Release();
        if (Camera.main != null) Camera.main.enabled = true;
    }

    void Limpiar()
    {
        if (actor != null) Destroy(actor.gameObject);
        actor = null;
        cocheSeguido = null;
        if (LanzadorCinematicas.HayCinematica()) LanzadorCinematicas.Detener();
        if (CasinoClandestino.Dentro) CasinoClandestino.CerrarPorJornada();
        SeguridadCiudad.RestaurarCalma();
    }

    // Lleva al jugador (oculto) cerca de la toma: el tráfico y la gente aparecen alrededor de él
    void MoverJugador(Vector3 punto)
    {
        if (jugador == null) return;
        CharacterController c = jugador.GetComponent<CharacterController>();
        if (c != null) c.enabled = false;
        jugador.transform.position = new Vector3(punto.x, Suelo(punto) + .1f, punto.z);
        if (c != null) c.enabled = true;
    }

    static float Suelo(Vector3 punto)
    {
        RaycastHit golpe;
        if (Physics.Raycast(new Vector3(punto.x, punto.y + 60f, punto.z), Vector3.down, out golpe, 200f, ~0, QueryTriggerInteraction.Ignore))
            return golpe.point.y;
        return 0f;
    }

    void PonerHora(float hora)
    {
        LanzadorCinematicas.PonerHora(hora);
        if (Progreso.Existe) Progreso.Instancia.AvanzarTiempo(.01f);   // avisa a la iluminación y a las farolas
    }

    IEnumerator GrabarToma(Toma t)
    {
        string carpeta = Path.Combine(Carpeta, "04_Grabaciones_Originales", t.id + "_" + t.nombre);
        if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true);
        Directory.CreateDirectory(carpeta);
        Time.captureFramerate = 0;
        PonerHora(t.hora);

        // Preparación de cada tipo de toma
        if (t.tipo == Tipo.Cinematica)
        {
            if (!LanzarCinematica(t.extra)) { Estado = "No se pudo lanzar " + t.extra; yield break; }
            yield return EsperarJuego(t.esperaInicial);
        }
        else if (t.tipo == Tipo.Casino)
        {
            MoverJugador(CasinoClandestino.PuertaBar);
            if (CasinoClandestino.Instancia == null) jugador.gameObject.AddComponent<CasinoClandestino>();
            CasinoClandestino.Instancia.Entrar();
            yield return EsperarJuego(1.5f);
            OcultarJugadorOtraVez();
        }
        else
        {
            Vector3 cerca = t.camaraInicio;
            if (t.tipo == Tipo.Coche || t.tipo == Tipo.CochePasa) cerca = LeerPunto(t.extra);
            if (t.tipo == Tipo.Actor) cerca = t.actorInicio;
            if (t.tipo == Tipo.Policia) cerca = new Vector3(100, 0, 60);
            MoverJugador(cerca + new Vector3(0, 0, 0));
            yield return EsperarJuego(2.5f);   // deja que aparezcan coches y peatones
            if (t.tipo == Tipo.Coche || t.tipo == Tipo.CochePasa) cocheSeguido = CocheMasCercano(cerca);
            if (t.tipo == Tipo.Actor) CrearActor(t);
            if (t.tipo == Tipo.Policia)
            {
                SeguridadCiudad.Incidente(3, jugador.transform.position);
                yield return EsperarJuego(t.extra == "seguir" ? 6f : 5f);
                cocheSeguido = CochePolicia();
            }
            if (t.tipo == Tipo.CochePasa && cocheSeguido != null)
            {
                // Cámara quieta y baja, delante del coche: el coche se acerca y pasa a su lado
                Vector3 delante = cocheSeguido.position + cocheSeguido.forward * 26f + cocheSeguido.right * 2.6f;
                t.camaraInicio = t.camaraFin = new Vector3(delante.x, Suelo(delante) + .45f, delante.z);
            }
        }

        if (ojos != null) ojos.enabled = false;
        Time.captureFramerate = Fps;
        int total = Mathf.RoundToInt(t.segundos * Fps);
        for (int f = 0; f < total; f++)
        {
            yield return new WaitForEndOfFrame();
            float x = (float)f / Mathf.Max(1, total - 1);
            ColocarCamara(t, x, f / (float)Fps);
            camara.Render();
            RenderTexture.active = textura;
            lectura.ReadPixels(new Rect(0, 0, Ancho, Alto), 0, 0);
            lectura.Apply(false);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(carpeta, "f_" + f.ToString("00000") + ".jpg"), lectura.EncodeToJPG(93));
        }
        Time.captureFramerate = 0;
        if (ojos != null) ojos.enabled = true;
    }

    IEnumerator EsperarJuego(float segundos)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) yield return null;
    }

    void OcultarJugadorOtraVez()
    {
        foreach (Renderer r in jugador.GetComponentsInChildren<Renderer>())
            if (!r.forceRenderingOff) { r.forceRenderingOff = true; cuerpoOculto.Add(r); }
    }

    // Movimiento suave (empieza y acaba despacio)
    static float Suave(float x) { return x * x * (3f - 2f * x); }

    void ColocarCamara(Toma t, float x, float segundo)
    {
        float s = Suave(x);
        Vector3 pos = Vector3.Lerp(t.camaraInicio, t.camaraFin, s);
        Vector3 mira = Vector3.Lerp(t.miraInicio, t.miraFin, s);
        camara.fieldOfView = t.campo;

        if (t.tipo == Tipo.Cinematica)
        {
            Camera principal = ojos;
            if (principal != null)
            {
                camara.transform.SetPositionAndRotation(principal.transform.position, principal.transform.rotation);
                camara.fieldOfView = principal.fieldOfView;
            }
            return;
        }
        if (t.tipo == Tipo.Casino)
        {
            Vector3 o = CasinoClandestino.Origen;
            camara.transform.position = o + pos;
            camara.transform.rotation = Quaternion.LookRotation(o + mira - camara.transform.position);
            if (t.extra == "ruleta") GirarRuedas(segundo);
            return;
        }
        if ((t.tipo == Tipo.Coche || t.tipo == Tipo.Policia) && cocheSeguido != null && t.tipo != Tipo.CochePasa)
        {
            if (t.tipo == Tipo.Policia && t.extra != "seguir")
            {
                // Cámara baja junto al jugador: los coches patrulla llegan hacia ella
                Vector3 base0 = jugador.transform.position;
                camara.transform.position = base0 + pos;
                camara.transform.rotation = Quaternion.LookRotation(cocheSeguido.position + Vector3.up - camara.transform.position);
                return;
            }
            // La cámara va "pegada" al coche, con el giro suavizado para que no tiemble
            Vector3 deseada = cocheSeguido.TransformPoint(pos);
            camara.transform.position = deseada;
            camara.transform.rotation = Quaternion.LookRotation(cocheSeguido.TransformPoint(mira) - deseada);
            return;
        }
        if (t.tipo == Tipo.CochePasa && cocheSeguido != null)
        {
            camara.transform.position = t.camaraInicio;
            camara.transform.rotation = Quaternion.LookRotation(cocheSeguido.position + Vector3.up * .8f - t.camaraInicio);
            return;
        }
        if (t.tipo == Tipo.Actor && actor != null)
        {
            Vector3 cabeza = actor.transform.position + Vector3.up * 1.6f;
            if (t.extra == "relativa" || t.extra == "seguir")
            {
                // La cámara se mueve alrededor del protagonista (posiciones relativas a él)
                Quaternion giro = actor.transform.rotation;
                camara.transform.position = actor.transform.position + giro * pos;
                camara.transform.rotation = Quaternion.LookRotation(cabeza - Vector3.up * .05f - camara.transform.position);
            }
            else
            {
                camara.transform.position = pos;
                camara.transform.rotation = Quaternion.LookRotation(actor.transform.position + Vector3.up * 1.2f - pos);
            }
            MoverActor(t, x);
            return;
        }
        camara.transform.position = pos;
        camara.transform.rotation = Quaternion.LookRotation(mira - pos);
    }

    // ───────────────────────────── Ayudas ─────────────────────────────

    static Vector3 LeerPunto(string texto)
    {
        string[] partes = texto.Split(',');
        if (partes.Length < 3) return Vector3.zero;
        return new Vector3(float.Parse(partes[0]), float.Parse(partes[1]), float.Parse(partes[2]));
    }

    Transform CocheMasCercano(Vector3 punto)
    {
        TraficoCiudad trafico = FindAnyObjectByType<TraficoCiudad>();
        if (trafico == null) return null;
        Transform mejor = null;
        float distancia = 99999f;
        foreach (Rigidbody cuerpo in trafico.GetComponentsInChildren<Rigidbody>())
        {
            if (cuerpo.linearVelocity.magnitude < 3f) continue;   // queremos uno que esté circulando
            float d = Vector3.Distance(cuerpo.position, punto);
            if (d < distancia) { distancia = d; mejor = cuerpo.transform; }
        }
        return mejor;
    }

    Transform CochePolicia()
    {
        CochesPolicia policia = FindAnyObjectByType<CochesPolicia>();
        if (policia == null) return null;
        Transform mejor = null;
        float distancia = 99999f;
        foreach (Rigidbody cuerpo in policia.GetComponentsInChildren<Rigidbody>())
        {
            float d = Vector3.Distance(cuerpo.position, jugador.transform.position);
            if (d < distancia) { distancia = d; mejor = cuerpo.transform; }
        }
        return mejor;
    }

    // Copia del modelo del protagonista para las tomas en las que se le ve
    void CrearActor(Toma t)
    {
        if (jugador == null || jugador.animator == null) return;
        Vector3 inicio = new Vector3(t.actorInicio.x, Suelo(t.actorInicio), t.actorInicio.z);
        actor = Instantiate(jugador.animator, inicio, Quaternion.identity);
        actor.applyRootMotion = false;
        actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        actor.SetBool("IsGrounded", true);
        foreach (Renderer r in actor.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = false;
        foreach (Collider c in actor.GetComponentsInChildren<Collider>()) c.enabled = false;
        Vector3 hacia = t.actorFin - t.actorInicio;
        hacia.y = 0;
        if (hacia.sqrMagnitude > .01f) actor.transform.rotation = Quaternion.LookRotation(hacia);
        else if (t.id == "013") actor.transform.rotation = Quaternion.Euler(0, 90, 0);     // mira hacia la cámara de la calle
        else if (t.id == "033") actor.transform.rotation = Quaternion.Euler(0, 20, 0);     // de espaldas, mirando la ciudad
    }

    void MoverActor(Toma t, float x)
    {
        Vector3 hacia = t.actorFin - t.actorInicio;
        if (hacia.sqrMagnitude < .01f) { actor.SetFloat("Speed", 0f); return; }
        Vector3 p = Vector3.Lerp(t.actorInicio, t.actorFin, x);
        actor.transform.position = new Vector3(p.x, Suelo(p), p.z);
        actor.SetFloat("Speed", hacia.magnitude / t.segundos);
    }

    bool LanzarCinematica(string parteDelNombre)
    {
        List<LanzadorCinematicas.Entrada> lista = LanzadorCinematicas.Listar();
        foreach (LanzadorCinematicas.Entrada e in lista)
        {
            if (e.nombre.StartsWith(parteDelNombre))
            {
                string error = LanzadorCinematicas.Reproducir(e);
                return string.IsNullOrEmpty(error);
            }
        }
        return false;
    }

    void GirarRuedas(float segundo)
    {
        Transform raiz = null;
        foreach (Transform hijo in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (hijo.name.StartsWith("Casino Clandestino")) { raiz = hijo; break; }
        if (raiz == null) return;
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>())
            if (t.name == "RuedaRuleta") t.localRotation = Quaternion.Euler(0, 180f + segundo * 95f, 0);
    }
}
#endif
