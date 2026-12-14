using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Campaña de investigación "Wrong Day": 21 misiones repartidas por los 30 días que llevan al final
// secreto "Contra todo pronóstico". El diseño completo está en Assets/WrongDay/Campana/DISENO_CAMPANA.md
//
// Cómo funciona (sencillo a propósito):
//  - Cada misión es una lista de pasos. Cada paso es un objetivo de la misión en el móvil.
//  - El progreso se guarda con lo que ya tiene Progreso: estado de la misión, objetivos completados y flags.
//    Así, al cargar la partida, la misión sigue en el paso donde se quedó (cada paso es un punto de control).
//  - Una misión se desbloquea cuando la anterior está completada y ha llegado su día.
//    Si se pasa su día límite sin completarla, la investigación se pierde (los finales normales siguen igual).
//  - Las conversaciones son pequeñas cinemáticas: el jugador queda quieto, la cámara alterna planos
//    y aparecen subtítulos. Durante ellas EnEscena = true, que oculta el HUD como el resto de cinemáticas.
public class CampanaSecreta : MonoBehaviour
{
    public enum TipoPaso { Ir, Conversacion, Prueba, Contrarreloj, Huida, Tiroteo, Persecucion, Final }

    // Un paso de una misión (= un objetivo)
    public class Paso
    {
        public TipoPaso tipo;
        public string objetivo;          // texto del objetivo en el móvil
        public Vector3 punto;            // dónde hay que ir / dónde está la prueba
        public float radio = 6f;
        public string[] lineas;          // conversación: "quién|texto" (0 = protagonista, 1 y 2 = los otros)
        public string[] reparto;         // conversación: nombre de los personajes 1 y 2
        public string prueba;            // id de la prueba (se guarda como flag "prueba_<id>")
        public string objetoEscena;      // prueba que ya existe en la escena (p. ej. en la mansión)
        public string documento;         // texto que se lee al coger la prueba
        public float segundos;           // contrarreloj
        public int gravedad;             // huida: nivel de búsqueda
        public bool deNoche;             // solo de 21:00 a 05:00
        public int enemigos;             // tiroteo: cuántos hombres de Salas
        public bool embestir;            // persecución: true = sacarlo de la carretera, false = seguirlo
    }

    public class Mision
    {
        public string id, titulo, capitulo, descripcion;
        public int dia, limite;          // día en que se desbloquea y último día para terminarla
        public string remitente, mensaje; // mensaje del móvil que la abre
        public List<Paso> pasos = new List<Paso>();
        public int guardias;             // infiltración: 0 = sin guardias, 1 = normal, 2 = vigilancia reforzada
    }

    public static bool EnEscena { get; private set; }

    // Las variables static sobreviven entre partidas en el editor: al empezar, no hay ninguna escena en curso
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstado()
    {
        EnEscena = false;
    }

    void OnDestroy()
    {
        EnEscena = false;
    }
    public static bool PersecucionNarrativa { get; private set; }
    public const string FlagPerdida = "camp_perdida";

    [SerializeField] Animator[] modelosPersonajes;   // modelos para los personajes (si está vacío se usan NPC de la ciudad)
    [SerializeField] Animator modeloPresidente;

    readonly List<Mision> misiones = new List<Mision>();
    CamaraPrimeraPersona jugador;
    Camera camara;
    Progreso progreso;
    bool registradas;

    // Estado del paso en curso (no se guarda: si se carga la partida, el paso empieza de nuevo)
    Mision misionActual;
    int pasoActual = -1;
    float inicioPaso;
    bool pasoPreparado;
    int detencionesAlEmpezar;
    float aviso;

    // Tiroteos y persecuciones (AccionCampana)
    AccionCampana accion;
    Vector3 puntoDeControl;          // donde vuelves si te abaten
    float siguienteMarcaCoche;

    // Conversación
    readonly List<Animator> actores = new List<Animator>();
    string[] lineasEscena;
    string[] repartoEscena;
    int lineaActual;
    float inicioLinea;
    Vector3 vistaLocal;
    Quaternion giroLocal;
    float campoNormal;

    // Documento abierto en pantalla
    string documentoAbierto, tituloDocumento;
    float documentoDesde;

    // Presentación
    string cartel, subcartel;
    float cartelHasta;

    static CampanaSecreta actual;
    bool descubiertoEnMision;   // para el logro "Como una sombra"

    // Cuando termina el taxi o una carrera, el marcador del mapa vuelve al objetivo de la campaña
    public static void VolverAMarcar()
    {
        if (actual == null || actual.misionActual == null) return;
        if (actual.pasoActual >= actual.misionActual.pasos.Count) return;
        Paso p = actual.misionActual.pasos[actual.pasoActual];
        if (p.tipo == TipoPaso.Ir || p.tipo == TipoPaso.Contrarreloj || p.tipo == TipoPaso.Conversacion
            || p.tipo == TipoPaso.Prueba || p.tipo == TipoPaso.Tiroteo)
            RutaCiudad.Marcar(p.punto);
    }

    void Start()
    {
        actual = this;
        accion = GetComponent<AccionCampana>();
        if (accion == null) accion = gameObject.AddComponent<AccionCampana>();
        // Actividades de la ciudad (taxi, carreras, timba) y dibujos/logros viven junto a la campaña
        if (GetComponent<ActividadesCiudad>() == null) gameObject.AddComponent<ActividadesCiudad>();
        if (GetComponent<RecuerdosCiudad>() == null) gameObject.AddComponent<RecuerdosCiudad>();
        CrearMisiones();
    }

    void Update()
    {
        if (!Progreso.Existe) return;
        progreso = Progreso.Instancia;
        if (!registradas)
        {
            foreach (Mision m in misiones) progreso.RegistrarMision(ADef(m));
            registradas = true;
        }
        if (jugador == null)
        {
            jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
            if (jugador == null) return;
            camara = jugador.cameraHolder.GetComponentInChildren<Camera>();
        }
        if (EnEscena)
        {
            AvanzarConversacion();
            return;
        }
        if (!string.IsNullOrEmpty(documentoAbierto))
        {
            if (Time.unscaledTime - documentoDesde > .4f && Keyboard.current != null
                && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
                CerrarDocumento();
            return;
        }
        if (IntroduccionCiudad.EnCinematica || PausaJuego.Activa || TransicionEscena.EnCurso) return;
        if (progreso.Flag(FlagPerdida) || FinalHistoria.SecretoCompletado(progreso)) return;

        AbrirPuertaDelArchivo();
        RevisarCalendario();
        if (misionActual != null) ActualizarPaso();
    }

    // ───────────────────────────── Calendario y desbloqueos ─────────────────────────────

    void RevisarCalendario()
    {
        int dia = progreso.DiasTranscurridos;
        for (int i = 0; i < misiones.Count; i++)
        {
            Mision m = misiones[i];
            string estado = progreso.EstadoMision(m.id);
            if (estado == "completada") continue;

            // Se acabó su plazo: la investigación se pierde (el dinero y la ética siguen decidiendo el final)
            if (dia > m.limite && (estado == "activa" || i == 0 || progreso.EstadoMision(misiones[i - 1].id) == "completada"))
            {
                if (i == 0 && estado == "nunca") return;   // ni siquiera la empezó: no se le dice nada
                PerderInvestigacion(m);
                return;
            }

            bool anteriorHecha = i == 0 || progreso.EstadoMision(misiones[i - 1].id) == "completada";
            if (estado == "nunca" && anteriorHecha && dia >= m.dia && SePuedeAvisar())
            {
                progreso.CambiarMision(m.id, "activa");
                if (Movil.Instancia != null) Movil.Instancia.RecibirMensajeHistoria("camp-" + m.remitente, m.remitente, m.mensaje);
                MostrarCartel(m.capitulo, m.titulo);
                estado = "activa";
            }
            if (estado == "activa")
            {
                if (misionActual != m) EmpezarMision(m);
                return;
            }
            return;   // las misiones van en orden: no se mira más allá de la primera sin completar
        }
    }

    bool SePuedeAvisar()
    {
        // No interrumpir: ni conduciendo una persecución ni con el móvil en la mano
        return !jugador.MovilEnUso && !jugador.InventarioEnUso && !SeguridadCiudad.HayBusqueda;
    }

    void PerderInvestigacion(Mision m)
    {
        progreso.PonerFlag(FlagPerdida, true);
        progreso.CambiarMision(m.id, "fallada");
        if (Movil.Instancia != null)
            Movil.Instancia.RecibirMensajeHistoria("camp-Lucía Ferrer", "Lucía Ferrer",
                "Hemos llegado tarde. Lo que teníamos ya no sirve. Lo siento… consigue ese dinero. Es lo único que nos queda.");
        TerminarPaso();
        misionActual = null;
    }

    void EmpezarMision(Mision m)
    {
        misionActual = m;
        pasoActual = PrimerPasoPendiente(m);
        PrepararPaso();
    }

    int PrimerPasoPendiente(Mision m)
    {
        for (int i = 0; i < m.pasos.Count; i++)
            if (!progreso.ObjetivoCompletado(m.id, i)) return i;
        return m.pasos.Count;
    }

    // ───────────────────────────── Pasos ─────────────────────────────

    void PrepararPaso()
    {
        pasoPreparado = false;
        if (pasoActual >= misionActual.pasos.Count)
        {
            CompletarMision();
            return;
        }
        Paso p = misionActual.pasos[pasoActual];
        inicioPaso = Time.time;
        detencionesAlEmpezar = SeguridadCiudad.Detenciones;
        if (p.tipo == TipoPaso.Ir || p.tipo == TipoPaso.Contrarreloj || p.tipo == TipoPaso.Conversacion || p.tipo == TipoPaso.Prueba)
            RutaCiudad.Marcar(p.punto);
        if (p.tipo == TipoPaso.Huida)
        {
            RutaCiudad.Quitar();
            PersecucionNarrativa = true;
            SeguridadCiudad.Incidente(p.gravedad, jugador.transform.position);
            GestorDialogo.Instancia.Aviso("Te han visto. Despístalos.");
        }
        if (p.tipo == TipoPaso.Tiroteo)
        {
            // Primero hay que llegar; el tiroteo empieza al acercarse
            RutaCiudad.Marcar(p.punto);
            accion.Limpiar();
        }
        if (p.tipo == TipoPaso.Persecucion)
        {
            RutaCiudad.Quitar();
            if (!accion.EmpezarPersecucion(p.embestir, p.punto, jugador))
            {
                // Sin calles cerca (p. ej. dentro de un edificio): se intenta otra vez en un momento
                pasoPreparado = false;
                Invoke(nameof(ReintentarPaso), 2f);
                return;
            }
            if (p.embestir) GestorDialogo.Instancia.Aviso("Persecución: saca de la carretera al coche de Salas");
            else GestorDialogo.Instancia.Aviso("Seguimiento: no lo pierdas, pero que no te vea");
        }
        pasoPreparado = true;
    }

    void ActualizarPaso()
    {
        if (!pasoPreparado) return;
        Paso p = misionActual.pasos[pasoActual];
        Vector3 pos = jugador.transform.position;
        float distancia = DistanciaPlana(pos, p.punto);

        if (p.tipo == TipoPaso.Ir)
        {
            if (distancia < p.radio)
            {
                if (p.deNoche && !EsDeNoche()) { AvisoCada("Mejor volver de noche (de 21:00 a 5:00)."); return; }
                PasoHecho();
            }
        }
        else if (p.tipo == TipoPaso.Conversacion)
        {
            if (distancia < p.radio)
            {
                if (ConduccionCiudad.AlVolante) { AvisoCada("Baja del coche para hablar."); return; }
                EmpezarConversacion(p);
            }
        }
        else if (p.tipo == TipoPaso.Prueba)
        {
            if (!ComprobarSigilo(p)) return;
            Vector3 donde = PuntoDePrueba(p);
            if (Vector3.Distance(pos, donde) < 2.2f)
            {
                AvisoCada("E · Examinar");
                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) CogerPrueba(p);
            }
        }
        else if (p.tipo == TipoPaso.Contrarreloj)
        {
            if (distancia < p.radio) PasoHecho();
            else if (Time.time - inicioPaso > p.segundos)
            {
                // Fallo: se pierde una hora del día y se repite desde aquí (punto de control)
                progreso.AvanzarTiempo(60);
                GestorDialogo.Instancia.Aviso("Demasiado tarde. Has perdido una hora: inténtalo otra vez.");
                PrepararPaso();
            }
        }
        else if (p.tipo == TipoPaso.Huida)
        {
            if (SeguridadCiudad.Detenciones > detencionesAlEmpezar)
            {
                // Te han cogido: se repite la huida, sin quitar ética (no es un delito tuyo)
                progreso.AvanzarTiempo(120);
                GestorDialogo.Instancia.Aviso("Te han retenido dos horas. Vuelven a por ti.");
                PrepararPaso();
            }
            else if (Time.time - inicioPaso > 6f && !SeguridadCiudad.HayBusqueda)
            {
                PersecucionNarrativa = false;
                PasoHecho();
            }
        }
        else if (p.tipo == TipoPaso.Tiroteo)
        {
            ActualizarTiroteo(p, distancia);
        }
        else if (p.tipo == TipoPaso.Persecucion)
        {
            ActualizarPersecucion();
        }
        else if (p.tipo == TipoPaso.Final)
        {
            Final();
        }
    }

    void ActualizarTiroteo(Paso p, float distancia)
    {
        if (!accion.Activo && !accion.Ganado && !accion.Perdido)
        {
            if (distancia > 32f) return;
            if (!InventarioJugador.DarPistolaSiFalta())
            {
                AvisoCada("Necesitas un hueco libre en el inventario para la pistola.");
                return;
            }
            RutaCiudad.Quitar();
            puntoDeControl = jugador.transform.position;
            // Lo que dijiste en las conversaciones cuenta aquí
            int cantidad = p.enemigos;
            if (progreso.Contador("sospecha_salas") >= 1) cantidad++;          // Salas te tenía calado
            bool tomasAyuda = progreso.Contador("confianza_tomas") >= 1;
            if (tomasAyuda) cantidad--;                                       // Tomás te cubre
            accion.EmpezarTiroteo(p.punto, Mathf.Max(2, cantidad), jugador);
            if (tomasAyuda) GestorDialogo.Instancia.Aviso("Tomás te cubre desde lejos: uno menos · Q saca la pistola");
            else GestorDialogo.Instancia.Aviso("Tiroteo: ponte a cubierto · Q saca la pistola");
            return;
        }
        if (accion.Ganado)
        {
            progreso.SumarContador("tiroteos_ganados", 1);
            GestorDialogo.Instancia.Aviso("Zona despejada");
            PasoHecho();
        }
        else if (accion.Perdido)
        {
            // Punto de control: vuelves al sitio donde empezó, con dos horas menos
            progreso.AvanzarTiempo(120);
            GestorDialogo.Instancia.Aviso(accion.MotivoDerrota + ". Te recuperas dos horas después: otra vez.");
            accion.Limpiar();
            Teletransportar(puntoDeControl);
            PrepararPaso();
        }
    }

    void ActualizarPersecucion()
    {
        Vector3 coche;
        if (Time.time >= siguienteMarcaCoche && accion.PosicionObjetivo(out coche))
        {
            siguienteMarcaCoche = Time.time + .5f;
            RutaCiudad.Marcar(coche);
        }
        if (accion.Ganado)
        {
            progreso.SumarContador("persecuciones_ganadas", 1);
            if (accion.ModoEmbestir) GestorDialogo.Instancia.Aviso("Lo has sacado de la carretera");
            else GestorDialogo.Instancia.Aviso("Ya sabes adónde va");
            PasoHecho();
        }
        else if (accion.Perdido)
        {
            progreso.AvanzarTiempo(30);
            GestorDialogo.Instancia.Aviso(accion.MotivoDerrota + ". Media hora después vuelves a encontrarlo.");
            accion.Limpiar();
            PrepararPaso();
        }
    }

    // Infiltración: dentro de la mansión, mientras buscas documentos, hay guardias de ronda
    bool ComprobarSigilo(Paso p)
    {
        if (misionActual.guardias == 0 || string.IsNullOrEmpty(p.objetoEscena)) return true;
        Transform interior = InteriorMansion();
        bool dentro = interior != null && jugador.transform.position.y < interior.position.y + 8f
            && Vector3.Distance(jugador.transform.position, interior.position + new Vector3(0, 0, 13f)) < 30f;
        if (dentro && !accion.SigiloActivo && !accion.Descubierto)
        {
            accion.EmpezarSigilo(interior, jugador, misionActual.guardias >= 2);
            puntoDeControl = jugador.transform.position;
            GestorDialogo.Instancia.Aviso("Hay seguridad dentro: que no te vean · Ctrl para agacharte");
        }
        if (!dentro && accion.SigiloActivo) accion.TerminarSigilo();
        if (accion.Descubierto)
        {
            // Te sacan de la casa: una hora después vuelves a intentarlo desde la entrada
            progreso.AvanzarTiempo(60);
            descubiertoEnMision = true;
            GestorDialogo.Instancia.Aviso("Te han descubierto. Sales corriendo y vuelves una hora después.");
            accion.Limpiar();
            Teletransportar(puntoDeControl);
            return false;
        }
        return true;
    }

    Transform interiorMansion;
    Transform InteriorMansion()
    {
        if (interiorMansion != null) return interiorMansion;
        GameObject edificios = GameObject.Find("Edificios");
        if (edificios == null) return null;
        interiorMansion = edificios.transform.Find("Building_Mansion/Interior · Mansión del presidente");
        return interiorMansion;
    }

    void ReintentarPaso()
    {
        if (misionActual != null && !pasoPreparado) PrepararPaso();
    }

    void Teletransportar(Vector3 punto)
    {
        CharacterController cc = jugador.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        jugador.transform.position = punto;
        if (cc != null) cc.enabled = true;
    }

    void PasoHecho()
    {
        progreso.CompletarObjetivo(misionActual.id, pasoActual);
        TerminarPaso();
        pasoActual++;
        PrepararPaso();
    }

    void TerminarPaso()
    {
        if (accion != null) accion.Limpiar();
        RutaCiudad.Quitar();
        PersecucionNarrativa = false;
    }

    void CompletarMision()
    {
        Mision m = misionActual;
        progreso.CambiarMision(m.id, "completada");
        // Recompensa pequeña: la investigación no es una forma de hacerse rico
        progreso.SumarContador("misiones_investigacion", 1);
        if (m.guardias > 0 && !descubiertoEnMision) progreso.SumarContador("sigilo_limpio", 1);
        descubiertoEnMision = false;
        MostrarCartel("MISIÓN COMPLETADA", m.titulo);
        misionActual = null;
        progreso.Guardar();
    }

    // El último paso: deja apuntado que el final secreto se ha ganado y lleva el reloj hasta el final del plazo,
    // donde IntroduccionCiudad reproduce "Contra todo pronóstico".
    void Final()
    {
        progreso.CompletarObjetivo(misionActual.id, pasoActual);
        progreso.CambiarMision(misionActual.id, "completada");
        progreso.PonerContador(FinalHistoria.ContadorSecreto, 1);
        progreso.Guardar();
        misionActual = null;
        double faltan = (progreso.FechaLimite - progreso.FechaMundo).TotalMinutes;
        if (faltan > 0) progreso.AvanzarTiempo(faltan + 1);
    }

    bool EsDeNoche()
    {
        int hora = progreso.FechaMundo.Hour;
        return hora >= 21 || hora < 5;
    }

    void AvisoCada(string texto)
    {
        if (Time.time < aviso) return;
        aviso = Time.time + 4f;
        GestorDialogo.Instancia.Aviso(texto);
    }

    static float DistanciaPlana(Vector3 a, Vector3 b)
    {
        a.y = 0;
        b.y = 0;
        return Vector3.Distance(a, b);
    }

    // ───────────────────────────── Pruebas ─────────────────────────────

    Vector3 PuntoDePrueba(Paso p)
    {
        if (!string.IsNullOrEmpty(p.objetoEscena))
        {
            GameObject objeto = GameObject.Find("Misión · " + p.objetoEscena);
            if (objeto != null) return objeto.transform.position;
        }
        return p.punto;
    }

    void CogerPrueba(Paso p)
    {
        progreso.PonerFlag("prueba_" + p.prueba, true);
        if (Movil.Instancia != null && !progreso.Flag("nota_" + p.prueba))
        {
            Movil.Instancia.AñadirNota("Prueba · " + p.objetivo, p.documento);
            progreso.PonerFlag("nota_" + p.prueba, true);
        }
        if (!string.IsNullOrEmpty(p.objetoEscena))
        {
            GameObject objeto = GameObject.Find("Misión · " + p.objetoEscena);
            if (objeto != null) objeto.SetActive(false);   // no se puede volver a coger
        }
        tituloDocumento = p.objetivo;
        documentoAbierto = p.documento;
        documentoDesde = Time.unscaledTime;
        jugador.FijarEscenaDirigida(true);
    }

    void CerrarDocumento()
    {
        documentoAbierto = null;
        jugador.FijarEscenaDirigida(false);
        PasoHecho();
    }

    // La llave del libro falso de la biblioteca abre el archivo del sótano de la mansión
    void AbrirPuertaDelArchivo()
    {
        if (!progreso.Flag("prueba_llave_biblioteca")) return;
        GameObject puerta = GameObject.Find("Puerta del archivo (con llave)");
        if (puerta == null) return;
        PuertaInteractiva control = puerta.GetComponent<PuertaInteractiva>();
        if (control != null && control.cerradaConLlave) control.cerradaConLlave = false;
    }

    // ───────────────────────────── Conversaciones (cinemáticas cortas) ─────────────────────────────

    void EmpezarConversacion(Paso p)
    {
        TerminarPaso();
        EnEscena = true;
        jugador.FijarEscenaDirigida(true);
        lineasEscena = FiltrarPorEtica(p.lineas);
        repartoEscena = p.reparto;
        lineaActual = 0;
        inicioLinea = Time.unscaledTime;
        vistaLocal = camara.transform.localPosition;
        giroLocal = camara.transform.localRotation;
        campoNormal = camara.fieldOfView;

        // Los personajes aparecen delante del jugador, mirándole
        Vector3 frente = jugador.transform.forward;
        frente.y = 0;
        frente.Normalize();
        Vector3 lado = Vector3.Cross(Vector3.up, frente);
        int cuantos = 0;
        if (p.reparto != null) cuantos = p.reparto.Length;
        for (int i = 0; i < cuantos; i++)
        {
            Vector3 sitio = jugador.transform.position + frente * 1.7f + lado * (cuantos == 1 ? 0f : (i == 0 ? -.55f : .55f));
            sitio.y = SueloEn(sitio);
            Animator actor = CrearActor(p.reparto[i], sitio, -frente);
            if (actor != null) actores.Add(actor);
        }
        ColocarCamara();
    }

    // Variantes según la ética: "E+|..." solo con ética 40 o más, "E-|..." solo por debajo
    string[] FiltrarPorEtica(string[] lineas)
    {
        int etica = FinalHistoria.Etica(progreso);
        List<string> resultado = new List<string>();
        foreach (string linea in lineas)
        {
            if (linea.StartsWith("E+|")) { if (etica >= 40) resultado.Add(linea.Substring(3)); }
            else if (linea.StartsWith("E-|")) { if (etica < 40) resultado.Add(linea.Substring(3)); }
            else if (linea.StartsWith("C+") || linea.StartsWith("C-"))
            {
                // "C+lucia|..." solo si Lucía confía en ti; "C-lucia|..." solo si desconfía
                int barra = linea.IndexOf('|');
                string aliado = linea.Substring(2, barra - 2);
                int confianza = progreso.Contador("confianza_" + aliado);
                if (linea[1] == '+' && confianza >= 1) resultado.Add(linea.Substring(barra + 1));
                if (linea[1] == '-' && confianza <= -1) resultado.Add(linea.Substring(barra + 1));
            }
            else resultado.Add(linea);
        }
        return resultado.ToArray();
    }

    void AvanzarConversacion()
    {
        // Si la conversación se quedó a medias (por ejemplo, al parar el Play), la cerramos
        if (lineasEscena == null || lineaActual >= lineasEscena.Length)
        {
            EnEscena = false;
            if (jugador != null) jugador.FijarEscenaDirigida(false);
            return;
        }
        foreach (Animator a in actores)
            if (a != null) { a.SetBool("IsGrounded", true); a.SetFloat("Speed", 0f); }

        if (EsEleccion(lineasEscena[lineaActual]))
        {
            Elegir();
            return;
        }
        float duracion = DuracionLinea(lineaActual);
        bool saltar = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && Time.unscaledTime - inicioLinea > .5f;
        if (Time.unscaledTime - inicioLinea > duracion || saltar)
        {
            lineaActual++;
            inicioLinea = Time.unscaledTime;
            if (lineaActual >= lineasEscena.Length)
            {
                AcabarConversacion();
                return;
            }
            ColocarCamara();
        }
        // Movimiento de cámara muy lento para que el plano respire
        camara.transform.position += camara.transform.right * Time.unscaledDeltaTime * .03f;
    }

    // ── Conversaciones con opciones ──
    // Una línea "?|texto#efectos#respuesta§texto#efectos#respuesta…" para y deja elegir qué decir.
    // Efectos (separados por comas): "etica+3", "lucia+1" (confianza), "salas+1" (sospecha de Salas).
    int opcionMarcada;
    float eleccionDesde;

    static bool EsEleccion(string linea) { return linea.StartsWith("?|"); }

    static string[] Opciones(string linea) { return linea.Substring(2).Split('§'); }

    static string Parte(string opcion, int indice)
    {
        string[] partes = opcion.Split('#');
        if (indice < partes.Length) return partes[indice];
        return "";
    }

    void Elegir()
    {
        string[] opciones = Opciones(lineasEscena[lineaActual]);
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (eleccionDesde <= 0f) { eleccionDesde = Time.unscaledTime; opcionMarcada = 0; }
        if (Time.unscaledTime - eleccionDesde < .35f) return;   // que no se elija sin querer
        if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) opcionMarcada = Mathf.Max(0, opcionMarcada - 1);
        if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) opcionMarcada = Mathf.Min(opciones.Length - 1, opcionMarcada + 1);
        int elegida = -1;
        if (k.fKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) elegida = opcionMarcada;
        if (k.digit1Key.wasPressedThisFrame) elegida = 0;
        if (k.digit2Key.wasPressedThisFrame && opciones.Length > 1) elegida = 1;
        if (k.digit3Key.wasPressedThisFrame && opciones.Length > 2) elegida = 2;
        if (elegida < 0) return;

        string opcion = opciones[elegida];
        AplicarEfectosEleccion(Parte(opcion, 1));
        // La opción se convierte en lo que dices tú, y detrás va la respuesta
        List<string> lineas = new List<string>(lineasEscena);
        lineas[lineaActual] = "0|" + Parte(opcion, 0);
        string respuesta = Parte(opcion, 2);
        if (respuesta.Length > 0) lineas.Insert(lineaActual + 1, respuesta);
        lineasEscena = lineas.ToArray();
        eleccionDesde = 0f;
        inicioLinea = Time.unscaledTime;
        ColocarCamara();
    }

    void AplicarEfectosEleccion(string efectos)
    {
        if (efectos.Length == 0) return;
        foreach (string efecto in efectos.Split(','))
        {
            int signo = efecto.IndexOfAny(new char[] { '+', '-' });
            if (signo <= 0) continue;
            string nombre = efecto.Substring(0, signo);
            int valor;
            if (!int.TryParse(efecto.Substring(signo), out valor)) continue;
            if (nombre == "etica") FinalHistoria.CambiarEtica(valor, "Lo que has dicho", null);
            else if (nombre == "salas") progreso.SumarContador("sospecha_salas", valor);
            else
            {
                progreso.SumarContador("confianza_" + nombre, valor);
                if (valor > 0) GestorDialogo.Instancia.Aviso(NombreAliado(nombre) + " confía más en ti");
                else GestorDialogo.Instancia.Aviso(NombreAliado(nombre) + " se fía menos de ti");
            }
        }
        progreso.SumarContador("decisiones_tomadas", 1);
    }

    static string NombreAliado(string clave)
    {
        if (clave == "lucia") return "Lucía";
        if (clave == "tomas") return "Tomás";
        if (clave == "navas") return "Navas";
        return clave;
    }

    static string Eleccion(params string[] opciones) { return "?|" + string.Join("§", opciones); }

    float DuracionLinea(int i)
    {
        string texto = Texto(lineasEscena[i]);
        return Mathf.Clamp(1.6f + texto.Length * .055f, 2.2f, 7f);
    }

    static int Quien(string linea)
    {
        int quien = 0;
        int barra = linea.IndexOf('|');
        if (barra > 0) int.TryParse(linea.Substring(0, barra), out quien);
        return quien;
    }

    static string Texto(string linea)
    {
        int barra = linea.IndexOf('|');
        if (barra < 0) return linea;
        return linea.Substring(barra + 1);
    }

    // Plano sobre el hombro: si habla el protagonista se le ve desde detrás del otro personaje, y al revés.
    // La primera línea es un plano más abierto de los dos.
    void ColocarCamara()
    {
        if (actores.Count == 0) { camara.transform.localPosition = vistaLocal; camara.transform.localRotation = giroLocal; return; }
        Vector3 cabezaJugador = jugador.transform.position + Vector3.up * 1.62f;
        Animator otro = actores[0];
        int quien = Quien(lineasEscena[lineaActual]);
        if (quien >= 1 && quien - 1 < actores.Count) otro = actores[quien - 1];
        Vector3 cabezaOtro = otro.transform.position + Vector3.up * 1.62f;
        Vector3 eje = cabezaOtro - cabezaJugador;
        eje.y = 0;
        Vector3 lado = Vector3.Cross(Vector3.up, eje.normalized);
        Vector3 posicion;
        Vector3 mirar;
        if (lineaActual == 0)
        {
            posicion = (cabezaJugador + cabezaOtro) * .5f + lado * 2.6f + Vector3.up * .1f;
            mirar = (cabezaJugador + cabezaOtro) * .5f;
            camara.fieldOfView = 50f;
        }
        else if (quien == 0)
        {
            posicion = cabezaOtro - eje.normalized * .45f + lado * .55f + Vector3.up * .05f;
            mirar = cabezaJugador - Vector3.up * .05f;
            camara.fieldOfView = 38f;
        }
        else
        {
            posicion = cabezaJugador + eje.normalized * .35f - lado * .55f + Vector3.up * .05f;
            mirar = cabezaOtro - Vector3.up * .05f;
            camara.fieldOfView = 38f;
        }
        camara.transform.position = posicion;
        camara.transform.rotation = Quaternion.LookRotation(mirar - posicion);
    }

    void AcabarConversacion()
    {
        foreach (Animator a in actores) if (a != null) Destroy(a.gameObject);
        actores.Clear();
        camara.transform.localPosition = vistaLocal;
        camara.transform.localRotation = giroLocal;
        camara.fieldOfView = campoNormal;
        jugador.FijarEscenaDirigida(false);
        EnEscena = false;
        if (probandoEscena)
        {
            // Prueba desde Cinematic Manager: no avanza la misión real
            probandoEscena = false;
            return;
        }
        PasoHecho();
    }

    bool probandoEscena;

    // Para Cinematic Manager: corta la conversación de prueba
    public void DetenerPrueba()
    {
        if (EnEscena && probandoEscena) AcabarConversacion();
    }

    // Para Cinematic Manager (solo editor): reproduce la conversación de un paso sin tocar la misión
    public bool ProbarConversacion(int mision, int paso)
    {
        if (EnEscena || mision < 0 || mision >= misiones.Count) return false;
        if (paso < 0 || paso >= misiones[mision].pasos.Count) return false;
        Paso p = misiones[mision].pasos[paso];
        if (p.lineas == null || p.lineas.Length == 0) return false;
        probandoEscena = true;
        EmpezarConversacion(p);
        return true;
    }

    float SueloEn(Vector3 punto)
    {
        RaycastHit golpe;
        if (Physics.Raycast(punto + Vector3.up * 2f, Vector3.down, out golpe, 5f, ~0, QueryTriggerInteraction.Ignore)) return golpe.point.y;
        return jugador.transform.position.y;
    }

    Animator CrearActor(string nombre, Vector3 punto, Vector3 mira)
    {
        Animator modelo = ModeloPara(nombre);
        if (modelo == null) return null;
        // Se copia dentro de un objeto apagado para que los scripts del NPC original no lleguen a arrancar
        GameObject apagado = new GameObject("Copia de personaje");
        apagado.SetActive(false);
        Animator actor = Instantiate(modelo, apagado.transform);
        actor.name = "Campaña · " + nombre;
        AspectoPersonaje.Restaurar(actor.gameObject);   // la plantilla puede ser una vecina
        // Solo se queda el modelo animado: sin IA, sin diálogo, sin colisiones
        foreach (MonoBehaviour m in actor.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(m);
        foreach (UnityEngine.AI.NavMeshAgent n in actor.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(n);
        actor.transform.SetParent(null);
        Destroy(apagado);
        actor.transform.SetPositionAndRotation(punto, Quaternion.LookRotation(mira));
        actor.gameObject.SetActive(true);
        foreach (Collider c in actor.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody r in actor.GetComponentsInChildren<Rigidbody>(true)) { r.isKinematic = true; r.useGravity = false; }
        actor.applyRootMotion = false;
        actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        actor.SetBool("IsGrounded", true);
        foreach (Renderer r in actor.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
        // Lucía y la inspectora Navas son mujeres: usan su modelo propio (mismo esqueleto y animaciones)
        string aspecto = AspectoPersonaje.ModeloDe(nombre);
        if (aspecto != "") AspectoPersonaje.Aplicar(actor.gameObject, aspecto);
        return actor;
    }

    // Cada personaje usa siempre el mismo modelo, para que se le reconozca de una misión a otra
    Animator ModeloPara(string nombre)
    {
        if (nombre == "Presidente Varela" && modeloPresidente != null) return modeloPresidente;
        string[] fijos = { "Lucía Ferrer", "Ernesto Salas", "Tomás Rey", "Inspectora Navas", "Bermúdez" };
        int indice = 0;
        for (int i = 0; i < fijos.Length; i++) if (fijos[i] == nombre) indice = i;
        if (modelosPersonajes != null && modelosPersonajes.Length > 0)
            return modelosPersonajes[indice % modelosPersonajes.Length];
        return null;
    }

    // ───────────────────────────── Pantalla ─────────────────────────────

    void MostrarCartel(string arriba, string titulo)
    {
        cartel = arriba;
        subcartel = titulo;
        cartelHasta = Time.unscaledTime + 4.5f;
    }


    // Interfaz de la campaña con la guía de estilo (EstiloWD). La investigación usa el azul niebla
    // para distinguirse de las misiones normales (ámbar).
    // Lo que puedes decir: lista sobria abajo, la marcada en ámbar con una raya a la izquierda
    void DibujarOpciones(string[] opciones, float ancho, float alto)
    {
        float x = ancho * .5f - 360;
        float y = alto * .74f - (opciones.Length - 1) * 22;
        EstiloWD.Rotulo(new Rect(x, y - 34, 720, 24), "¿Qué dices?", EstiloWD.Investigacion);
        for (int i = 0; i < opciones.Length; i++)
        {
            bool marcada = i == opcionMarcada;
            Color color = EstiloWD.PapelApagado;
            if (marcada)
            {
                color = EstiloWD.Ambar;
                EstiloWD.Plano(new Rect(x - 18, y + i * 46 + 6, 3, 26), EstiloWD.Ambar);
            }
            EstiloWD.Texto(new Rect(x, y + i * 46, 760, 40), (i + 1) + "   " + Parte(opciones[i], 0),
                EstiloWD.Estilo(EstiloWD.Letra.Media, 27, color));
        }
        EstiloWD.Texto(new Rect(x, y + opciones.Length * 46 + 14, 760, 26), "W / S  elegir      F  decir      1-" + opciones.Length + "  directo",
            EstiloWD.Estilo(EstiloWD.Letra.Regular, 17, EstiloWD.PapelApagado));
    }

    void OnGUI()
    {
        if (PausaJuego.Activa || Event.current.type != EventType.Repaint || ActividadesCiudad.TapaElHud) return;
        Matrix4x4 matriz = EstiloWD.EmpezarEscala();
        float ancho = EstiloWD.AnchoVirtual, alto = EstiloWD.AltoVirtual;

        if (EnEscena && lineasEscena != null && lineaActual < lineasEscena.Length)
        {
            // Bandas de cine discretas y subtítulo con el nombre de quien habla
            EstiloWD.Plano(new Rect(0, 0, ancho, alto * .08f), Color.black);
            EstiloWD.Plano(new Rect(0, alto * .92f, ancho, alto * .08f), Color.black);
            string linea = lineasEscena[lineaActual];
            if (EsEleccion(linea))
            {
                DibujarOpciones(Opciones(linea), ancho, alto);
                GUI.matrix = matriz;
                return;
            }
            int quien = Quien(linea);
            string nombre = "Tú";
            if (quien >= 1 && repartoEscena != null && quien - 1 < repartoEscena.Length) nombre = repartoEscena[quien - 1];
            Color colorNombre = EstiloWD.Ambar;
            if (quien < 1) colorNombre = EstiloWD.Investigacion;
            EstiloWD.Texto(new Rect(ancho * .15f, alto * .745f, ancho * .7f, 30), nombre.ToUpper(),
                EstiloWD.Estilo(EstiloWD.Letra.Condensada, 22, colorNombre, TextAnchor.UpperCenter));
            EstiloWD.Texto(new Rect(ancho * .15f, alto * .78f, ancho * .7f, alto * .12f), Texto(linea),
                EstiloWD.Estilo(EstiloWD.Letra.Media, 30, EstiloWD.Papel, TextAnchor.UpperCenter));
            GUI.matrix = matriz;
            return;
        }

        if (!string.IsNullOrEmpty(documentoAbierto))
        {
            // El documento es una hoja de papel de verdad: tinta sobre hueso
            EstiloWD.Plano(new Rect(0, 0, ancho, alto), new Color(0, 0, 0, .65f));
            Rect hoja = new Rect(ancho * .5f - 380, alto * .1f, 760, alto * .8f);
            EstiloWD.Plano(new Rect(hoja.x + 8, hoja.y + 10, hoja.width, hoja.height), new Color(0, 0, 0, .35f));
            EstiloWD.Plano(hoja, new Color(.94f, .91f, .84f));
            EstiloWD.Plano(new Rect(hoja.x + 48, hoja.y + 92, hoja.width - 96, 1), new Color(0, 0, 0, .25f));
            GUI.Label(new Rect(hoja.x + 48, hoja.y + 40, hoja.width - 96, 44), tituloDocumento,
                EstiloWD.Estilo(EstiloWD.Letra.Condensada, 34, EstiloWD.Tinta));
            GUI.Label(new Rect(hoja.x + 48, hoja.y + 112, hoja.width - 96, hoja.height - 190), documentoAbierto,
                EstiloWD.Estilo(EstiloWD.Letra.Regular, 22, new Color(.16f, .15f, .14f)));
            EstiloWD.Texto(new Rect(hoja.x + 48, hoja.yMax - 60, 400, 26), "PRUEBA · INVESTIGACIÓN",
                EstiloWD.Estilo(EstiloWD.Letra.Condensada, 17, new Color(.25f, .42f, .52f)));
            GUI.matrix = matriz;
            EstiloWD.Indicacion("E · Guardar en el móvil y cerrar");
            return;
        }

        if (IntroduccionCiudad.EnCinematica) { GUI.matrix = matriz; return; }

        if (Time.unscaledTime < cartelHasta)
        {
            // Título de misión: rótulo del capítulo, título grande y una raya. Sin banda ni caja.
            float a = Mathf.Clamp01((cartelHasta - Time.unscaledTime) / .8f);
            float y = alto * .3f;
            EstiloWD.Texto(new Rect(0, y, ancho, 26), cartel.ToUpper(),
                EstiloWD.Estilo(EstiloWD.Letra.Condensada, 22, new Color(EstiloWD.Investigacion.r, EstiloWD.Investigacion.g, EstiloWD.Investigacion.b, a), TextAnchor.UpperCenter));
            EstiloWD.Plano(new Rect(ancho * .5f - 24, y + 34, 48, 2), new Color(EstiloWD.Investigacion.r, EstiloWD.Investigacion.g, EstiloWD.Investigacion.b, a));
            EstiloWD.Texto(new Rect(0, y + 44, ancho, 90), subcartel,
                EstiloWD.Estilo(EstiloWD.Letra.Condensada, 72, new Color(EstiloWD.Papel.r, EstiloWD.Papel.g, EstiloWD.Papel.b, a), TextAnchor.UpperCenter));
        }

        // Objetivo actual, discreto, arriba en el centro
        if (misionActual != null && pasoActual < misionActual.pasos.Count)
        {
            Paso p = misionActual.pasos[pasoActual];
            EstiloWD.Texto(new Rect(0, 26, ancho, 22), "INVESTIGACIÓN",
                EstiloWD.Estilo(EstiloWD.Letra.Condensada, 16, EstiloWD.Investigacion, TextAnchor.UpperCenter));
            EstiloWD.Texto(new Rect(ancho * .25f, 48, ancho * .5f, 30), p.objetivo,
                EstiloWD.Estilo(EstiloWD.Letra.Media, 22, EstiloWD.Papel, TextAnchor.UpperCenter));
            if (p.tipo == TipoPaso.Contrarreloj)
            {
                int segundos = Mathf.Max(0, Mathf.CeilToInt(p.segundos - (Time.time - inicioPaso)));
                Color colorReloj = EstiloWD.Papel;
                if (segundos <= 15) colorReloj = EstiloWD.Ladrillo;
                EstiloWD.Texto(new Rect(0, 80, ancho, 50), (segundos / 60) + ":" + (segundos % 60).ToString("00"),
                    EstiloWD.Estilo(EstiloWD.Letra.Negrita, 40, colorReloj, TextAnchor.UpperCenter));
            }
        }
        GUI.matrix = matriz;
    }

    // ───────────────────────────── Datos para el móvil ─────────────────────────────

    static MisionDef ADef(Mision m)
    {
        MisionDef d = new MisionDef();
        d.id = m.id;
        d.titulo = m.titulo;
        d.descripcion = m.capitulo + " · " + m.descripcion;
        d.tipo = "investigación";
        d.pago = 0;
        foreach (Paso p in m.pasos) d.objetivos.Add(p.objetivo);
        return d;
    }

    public IReadOnlyList<Mision> Misiones => misiones;

#if UNITY_EDITOR
    // Herramienta de pruebas: marca como hechas las misiones anteriores y adelanta el reloj al día de la misión.
    // Solo existe en el editor.
    public void SaltarA(int indice)
    {
        if (!Progreso.Existe || indice < 0 || indice >= misiones.Count) return;
        progreso = Progreso.Instancia;
        progreso.PonerFlag(FlagPerdida, false);
        for (int i = 0; i < misiones.Count; i++)
        {
            Mision m = misiones[i];
            if (i < indice)
            {
                for (int j = 0; j < m.pasos.Count; j++)
                {
                    progreso.CambiarMision(m.id, "activa");
                    progreso.CompletarObjetivo(m.id, j);
                    if (m.pasos[j].prueba != null) progreso.PonerFlag("prueba_" + m.pasos[j].prueba, true);
                }
                progreso.CambiarMision(m.id, "completada");
            }
            else progreso.CambiarMision(m.id, "nunca");
        }
        int faltan = misiones[indice].dia - progreso.DiasTranscurridos;
        if (faltan > 0) progreso.AvanzarTiempo(faltan * 1440);
        if (accion != null) accion.Limpiar();
        misionActual = null;
        EnEscena = false;
    }
#endif

    // ───────────────────────────── La campaña ─────────────────────────────

    // Lugares del mapa
    static readonly Vector3 Cafeteria = new Vector3(139, 0, 46);
    static readonly Vector3 PorcheMansion = new Vector3(-146, 0, 60);
    static readonly Vector3 NaveMartes = new Vector3(338, 0, 30);
    static readonly Vector3 Taller = new Vector3(47, 0, 13);
    static readonly Vector3 Gasolinera = new Vector3(207f, 0f, 87.4f);   // delante de la puerta de la tienda (antes, en los surtidores)
    static readonly Vector3 PisoLucia = new Vector3(155, 0, -11);
    static readonly Vector3 Aparcamiento = new Vector3(197, 0, 20);
    static readonly Vector3 NaveBermudez = new Vector3(366, 0, 20);
    static readonly Vector3 CasaTomas = new Vector3(46, 0, 33);
    static readonly Vector3 TallerViejo = new Vector3(403, 0, 1);
    static readonly Vector3 MiCasa = new Vector3(194, 0, 279);
    static readonly Vector3 Comisaria = new Vector3(280, 0, 180);
    static readonly Vector3 AparcamientoSur = new Vector3(366, 0, -100);

    Mision Nueva(string id, string capitulo, string titulo, int dia, int limite, string remitente, string mensaje, string descripcion)
    {
        Mision m = new Mision();
        m.id = id; m.capitulo = capitulo; m.titulo = titulo; m.dia = dia; m.limite = limite;
        m.remitente = remitente; m.mensaje = mensaje; m.descripcion = descripcion;
        misiones.Add(m);
        return m;
    }

    static Paso Ir(string objetivo, Vector3 punto)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Ir; p.objetivo = objetivo; p.punto = punto; return p;
    }

    static Paso IrDeNoche(string objetivo, Vector3 punto)
    {
        Paso p = Ir(objetivo, punto); p.deNoche = true; return p;
    }

    static Paso Hablar(string objetivo, Vector3 punto, string[] reparto, params string[] lineas)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Conversacion; p.objetivo = objetivo; p.punto = punto;
        p.reparto = reparto; p.lineas = lineas; return p;
    }

    static Paso Prueba(string objetivo, Vector3 punto, string id, string documento)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Prueba; p.objetivo = objetivo; p.punto = punto; p.prueba = id; p.documento = documento; return p;
    }

    static Paso PruebaMansion(string objetivo, string objeto, string id, string documento)
    {
        Paso p = Prueba(objetivo, PorcheMansion, id, documento); p.objetoEscena = objeto; return p;
    }

    static Paso Contrarreloj(string objetivo, Vector3 punto, float segundos)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Contrarreloj; p.objetivo = objetivo; p.punto = punto; p.segundos = segundos; p.radio = 7f; return p;
    }

    static Paso Huida(string objetivo, int gravedad)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Huida; p.objetivo = objetivo; p.gravedad = gravedad; return p;
    }

    static Paso Tiroteo(string objetivo, Vector3 punto, int enemigos)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Tiroteo; p.objetivo = objetivo; p.punto = punto; p.enemigos = enemigos; return p;
    }

    static Paso Embestir(string objetivo)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Persecucion; p.objetivo = objetivo; p.embestir = true; return p;
    }

    static Paso Seguir(string objetivo, Vector3 destino)
    {
        Paso p = new Paso(); p.tipo = TipoPaso.Persecucion; p.objetivo = objetivo; p.punto = destino; p.embestir = false; return p;
    }

    static string[] Con(params string[] nombres) { return nombres; }

    void CrearMisiones()
    {
        misiones.Clear();
        string[] lucia = Con("Lucía Ferrer");
        string[] tomas = Con("Tomás Rey");
        string[] salas = Con("Ernesto Salas");
        string[] presidencia = Con("Presidente Varela", "Ernesto Salas");
        string[] navas = Con("Inspectora Navas");

        // ── CAPÍTULO I · ALGO NO ENCAJA (días 1-3) ──
        Mision m = Nueva("camp-01", "Capítulo I · Algo no encaja", "Número oculto", 1, 5, "Número oculto",
            "El mensaje de presidencia y el de los secuestradores llegaron con veinte segundos de diferencia. ¿No te parece raro? Cafetería del centro. Mañana.",
            "Alguien sabe algo del secuestro y quiere verte.");
        m.pasos.Add(Ir("Ve a la cafetería del centro", Cafeteria));
        m.pasos.Add(Hablar("Habla con la mujer que te ha escrito", Cafeteria, lucia,
            "1|No me mires así. No soy de ellos. Me llamo Lucía Ferrer, escribo en el Diario del Sur.",
            "0|¿Cómo sabes lo de mi familia?",
            "1|Porque llevo un año siguiendo a tu jefe. Y el lunes por la noche tu coche salió de la mansión a las once.",
            "0|Le llevé a casa. Nada más.",
            "1|El presidente dice en su agenda que esa noche no salió. Alguien miente. Y no creo que seas tú.",
            "E+|1|Tienes cara de buena persona. Eso me da miedo: a la gente buena la usan.",
            "E-|1|No sé qué has estado haciendo estos días, y prefiero no saberlo. Pero te necesito.",
            "1|Mañana tienes turno. Fíjate en todo. Y no le cuentes a nadie que me conoces.",
            Eleccion("Gracias. Sola no lo habría visto nadie.#lucia+1#1|No me des las gracias todavía. Esto acaba de empezar.",
                     "¿Y tú qué ganas con todo esto?#lucia-1#1|Una historia. Y que alguien pague por lo que ha hecho. ¿Te vale?",
                     "Si me estás mintiendo, lo voy a saber.##1|Bien. Desconfía de todo el mundo. También de mí.")));

        m = Nueva("camp-02", "Capítulo I · Algo no encaja", "Turno de mañana", 2, 6, "Presidencia",
            "Mañana a las 9:00 en la residencia. El presidente tiene reunión con el señor Salas.",
            "Vuelves al trabajo como si nada. El presidente no debe sospechar.");
        m.pasos.Add(Ir("Preséntate en la mansión del presidente", PorcheMansion));
        m.pasos.Add(Hablar("Saluda al presidente", PorcheMansion, presidencia,
            "1|Llegas pronto. Me gusta. Siento lo de… bueno, Ernesto me ha contado que tienes problemas en casa.",
            "0|Nada que afecte al trabajo, señor.",
            "2|Ernesto Salas, jefe de gabinete. Si necesitas algo, lo que sea, me llamas a mí. A nadie más.",
            "1|El lunes fue un día largo. Estuve aquí toda la noche, revisando discursos.",
            "0|(El lunes le llevé al polígono. Le esperé cuarenta minutos en el coche.)",
            Eleccion("(Callarte) Como usted diga, señor.##1|Así me gusta. Sin dramas.",
                     "El lunes le llevé al polígono, señor.#etica+2,salas+1#2|Te equivocas de día. Hazme caso: te equivocas."),
            "2|Hoy no te necesitamos. Vete a casa, descansa."));
        m.pasos.Add(Ir("Sal de la finca sin llamar la atención", new Vector3(-108, 0, 60)));

        m = Nueva("camp-03", "Capítulo I · Algo no encaja", "Martes", 3, 7, "Lucía Ferrer",
            "Ha negado el lunes, ¿verdad? Ve al polígono de noche, a la nave donde le esperaste. Busca cualquier cosa.",
            "Vuelve de noche a la nave del polígono donde esperaste al presidente.");
        m.pasos.Add(IrDeNoche("Ve de noche a la nave del polígono", NaveMartes));
        m.pasos.Add(Prueba("Busca algo junto a la puerta de la nave", NaveMartes + new Vector3(-2, 0, 2), "ticket_nave",
            "Un tique de aparcamiento arrugado.\n\nAPARCAMIENTO SUR · Lunes 23:12\nMatrícula: 4471 KRV\n\nEs la matrícula del coche oficial. La que conduces tú."));

        // ── CAPÍTULO II · SIGUIENDO EL RASTRO (días 4-7) ──
        m = Nueva("camp-04", "Capítulo II · Siguiendo el rastro", "Un amigo en la escolta", 4, 8, "Lucía Ferrer",
            "El tique demuestra que el presidente estuvo allí. Necesitamos a alguien de dentro: Tomás Rey, el escolta al que despidieron en primavera. Lo encontrarás en el taller del centro.",
            "Busca a Tomás Rey, el antiguo escolta del presidente.");
        m.pasos.Add(Ir("Ve al taller del centro", Taller));
        m.pasos.Add(Hablar("Habla con Tomás Rey", Taller, tomas,
            "1|¿El chófer? Vaya. Pensaba que ya no quedaba nadie de los de antes.",
            "0|Se han llevado a mi familia, Tomás.",
            "1|…Lo sé. Lo sabe media presidencia. Nadie dice nada.",
            "1|Te diré una cosa: los secuestradores te escribieron desde un número de prepago. Esas tarjetas en esta ciudad solo se venden en la gasolinera de la avenida.",
            "E+|1|Y otra: tú me cubriste una vez con lo de las multas. Estoy en deuda.",
            "E-|1|No me fío de ti, la verdad. Dicen cosas feas de lo que has estado haciendo. Pero de ellos me fío menos.",
            "1|La cámara de la gasolinera graba encima cada noche a las diez. Si quieres verla, date prisa.",
            Eleccion("Te necesito. No tengo a nadie más.#tomas+1#1|…Vale. Pero a partir de ahora haces lo que yo te diga.",
                     "Te pagaré por lo que sepas.#etica-1,tomas-1#1|Guárdate el dinero, chófer. Lo vas a necesitar más que yo.")));

        m = Nueva("camp-05", "Capítulo II · Siguiendo el rastro", "La cinta", 5, 8, "Tomás Rey",
            "El encargado de la gasolinera se llama Julián. Dile que vas de mi parte. Corre, que borra la cinta.",
            "Consigue la grabación de la gasolinera antes de que se borre.");
        m.pasos.Add(Contrarreloj("Llega a la gasolinera antes de que borren la cinta", Gasolinera, 150f));
        m.pasos.Add(Prueba("Recoge la copia de la grabación", Gasolinera + new Vector3(2, 0, 0), "cinta_gasolinera",
            "Memoria USB con un trozo de vídeo.\n\nSe ve a un hombre con abrigo comprando tres tarjetas de prepago y pagando en efectivo.\nNo se le ve la cara. Al salir, sube a un coche negro con el escudo del gobierno en la puerta."));

        m = Nueva("camp-06", "Capítulo II · Siguiendo el rastro", "Lo que dice la cinta", 6, 9, "Lucía Ferrer",
            "Tráeme esa cinta a casa. Residencial del sur, segundo piso.",
            "Lleva la grabación a Lucía.");
        m.pasos.Add(Ir("Ve al piso de Lucía", PisoLucia));
        m.pasos.Add(Hablar("Mira la cinta con Lucía", PisoLucia, lucia,
            "1|Para… atrás. Ahí. El coche.",
            "0|Es uno de los oficiales. No el mío. El otro.",
            "1|El otro coche oficial lo usa una sola persona.",
            "0|Salas.",
            "1|No saques conclusiones. Un coche no es una cara. Pero ahora sabemos dónde mirar.",
            "1|Y una cosa: si Salas te llama, contesta. Que no note nada."));

        m = Nueva("camp-07", "Capítulo II · Siguiendo el rastro", "El señor Salas", 7, 10, "Ernesto Salas",
            "Tenemos que hablar. Aparcamiento de la plaza, en una hora. Solo.",
            "Salas quiere verte a solas.");
        m.pasos.Add(Ir("Ve al aparcamiento de la plaza", Aparcamiento));
        m.pasos.Add(Hablar("Escucha lo que quiere Salas", Aparcamiento, salas,
            "1|Sé que estás preguntando cosas. No me mires así: es mi trabajo saberlo.",
            "1|Y te entiendo. Si fuera mi familia, yo también buscaría.",
            "1|Te voy a ayudar. Hay un empresario, Bermúdez, que tiene naves en el polígono y deudas con mala gente. Empieza por ahí.",
            "0|¿Por qué me ayudas?",
            "1|Porque si esto salpica al presidente, me salpica a mí. Prefiero que lo encuentres tú antes que la prensa.",
            "1|Toma mi tarjeta. Cualquier cosa que encuentres, primero a mí.",
            Eleccion("Gracias, señor Salas. Le tendré informado.#salas-1#1|Primero a mí. No lo olvides.",
                     "¿Y si lo que encuentro le salpica a usted?#salas+1#1|…Entonces tendrás un problema muy grande.")));
        m.pasos.Add(Prueba("Guarda la tarjeta de Salas", Aparcamiento + new Vector3(1.5f, 0, 0), "tarjeta_salas",
            "Ernesto Salas Ortega · Jefe de Gabinete\n\nDetrás, escrito a mano: 'Nave 7 · Bermúdez'.\n\nLa letra es pequeña y muy cuidada. Te suena de algo."));
        m.pasos.Add(Seguir("Salas se marcha en coche: síguelo sin que te vea", NaveBermudez));

        // ── CAPÍTULO III · DEMASIADAS COINCIDENCIAS (días 8-12) ──
        m = Nueva("camp-08", "Capítulo III · Demasiadas coincidencias", "Nave 7", 8, 11, "Ernesto Salas",
            "Bermúdez no estará esta noche. La nave 7 tiene la puerta de atrás rota.",
            "Entra en la nave de Bermúdez y busca sus cuentas.");
        m.pasos.Add(IrDeNoche("Llega a la nave 7 de noche", NaveBermudez));
        m.pasos.Add(Prueba("Busca el libro de cuentas", NaveBermudez + new Vector3(0, 0, 3), "cuentas_bermudez",
            "Libro de cuentas de Transportes Bermúdez.\n\nPagos cada martes a 'V.'. Siempre la misma cantidad: 25.000.\nEn la última página: 'Lunes. Cuatro bolsas. Que el chófer no vea nada.'"));
        m.pasos.Add(Huida("Sal de ahí: te han visto", 2));

        m = Nueva("camp-09", "Capítulo III · Demasiadas coincidencias", "V.", 10, 13, "Lucía Ferrer",
            "He leído lo que me mandaste. Ven. No por teléfono.",
            "Lucía ha descifrado el libro de cuentas.");
        m.pasos.Add(Ir("Ve al piso de Lucía", PisoLucia));
        m.pasos.Add(Hablar("Habla con Lucía", PisoLucia, lucia,
            "1|'V.' Veinticinco mil cada martes, desde hace un año. Y tú llevabas al presidente al polígono los lunes.",
            "0|Varela.",
            "1|Bermúdez no es el malo. Es el que guarda el dinero. Y alguien te mandó a robarle las cuentas justo a ti.",
            "0|Salas me dio la dirección.",
            "1|Entonces Salas quería que lo vieras… o quería saber qué hacías con ello.",
            "E+|1|Tú no le has dicho nada, ¿verdad? Bien. Eres más listo de lo que pareces.",
            "E-|1|Escúchame bien: si le vendes esto a Salas por dinero, tu familia no vuelve. Te lo prometo."));

        m = Nueva("camp-10", "Capítulo III · Demasiadas coincidencias", "Tomás no contesta", 12, 15, "Lucía Ferrer",
            "Tomás no coge el teléfono desde ayer. Su casa está en la calle de los talleres. Ve tú, yo no puedo.",
            "Averigua qué le ha pasado a Tomás Rey.");
        m.pasos.Add(Ir("Ve a casa de Tomás", CasaTomas));
        m.pasos.Add(Prueba("Busca algo en la puerta de Tomás", CasaTomas + new Vector3(1, 0, 1), "nota_tomas",
            "Una nota doblada bajo el felpudo.\n\n'Si eres tú, chófer: han venido dos tipos de traje. Me escondo donde arreglábamos los coches de la escolta. Ven solo.'"));
        m.pasos.Add(Contrarreloj("Llega al taller viejo antes que ellos", TallerViejo, 200f));
        m.pasos.Add(Hablar("Habla con Tomás", TallerViejo, tomas,
            "1|Llegas a tiempo. Por poco.",
            "1|Escucha: el presidente guarda todo en su despacho. Una agenda de tapas negras. Y tiene un teléfono que solo usa él.",
            "1|Yo tenía el turno de noche en la mansión. Hay una caja fuerte detrás del escritorio. La llave no la lleva encima: la esconde en la biblioteca, dentro de un libro.",
            "0|¿Por qué me lo cuentas ahora?",
            "1|Porque a mí ya me han encontrado. A ti todavía no."));

        // ── CAPÍTULO IV · EL HOMBRE DETRÁS DE TODO (días 13-17) ──
        m = Nueva("camp-11", "Capítulo IV · El hombre detrás de todo", "Turno de noche", 14, 17, "Presidencia",
            "Esta noche el presidente cena fuera. Recoge unos papeles en la residencia y tráelos a las 23:30.",
            "La mansión estará vacía. Es tu oportunidad.");
        m.guardias = 1;   // infiltración: guardias de ronda dentro
        m.pasos.Add(IrDeNoche("Ve a la mansión de noche", PorcheMansion));
        m.pasos.Add(PruebaMansion("Busca el libro hueco en la biblioteca", "libro_falso_biblioteca", "llave_biblioteca",
            "Un libro sin páginas: 'Historia de la Navegación', tomo II.\n\nDentro, una llave pequeña con una etiqueta: 'C.F. / A.'"));
        m.pasos.Add(PruebaMansion("Lee la agenda del despacho", "doc_agenda_presidente", "agenda_presidente",
            "Agenda de tapas negras.\n\nTodos los martes: 'Polígono. E.S. lleva las bolsas.'\nLunes 3: 'Asunto chófer: resuelto por E.S. Que crea que es dinero. Que no busque.'\n\nE.S. Ernesto Salas."));
        m.pasos.Add(PruebaMansion("Mira el último número del teléfono", "telefono_despacho", "telefono_presidente",
            "Teléfono privado del presidente.\n\nÚltimo número marcado: el mismo número de prepago que te escribió 'Tenemos a tu familia'.\nHora de la llamada: lunes, 23:41. Veinte minutos después de dejarle en casa."));
        m.pasos.Add(PruebaMansion("Abre la caja fuerte con la llave", "caja_fuerte_despacho", "caja_fuerte",
            "Dentro de la caja fuerte: una foto tuya, en el coche, sacada desde la acera.\nY la dirección de tu casa escrita a mano.\n\nDebajo, una carpeta con el sello del Banco Central: 'EXPEDIENTE 27-B · COPIA. Salas Inversiones S.L. Autoriza: Presidencia. El original, en el archivo del banco.'\n\nTe la llevas. Si algún día entras en ese archivo, sabrás qué buscar."));
        m.pasos.Add(Huida("Han vuelto antes de tiempo: huye", 3));

        m = Nueva("camp-12", "Capítulo IV · El hombre detrás de todo", "El número", 16, 19, "Lucía Ferrer",
            "¿Estás bien? Ven a casa. Trae todo lo que tengas.",
            "Cuéntale a Lucía lo que has encontrado en la mansión.");
        m.pasos.Add(Ir("Ve al piso de Lucía", PisoLucia));
        m.pasos.Add(Hablar("Pon las pruebas sobre la mesa", PisoLucia, lucia,
            "0|Varela llamó a los secuestradores veinte minutos después de que le dejara en casa.",
            "1|Y Salas lo organizó. La agenda lo dice: 'Que crea que es dinero'.",
            "0|¿Por qué? Yo solo soy el que conduce.",
            "1|Exacto. Tú le llevabas los lunes al polígono. Eras el único testigo de las bolsas.",
            "1|Si te pasas un mes robando y endeudándote para pagar un rescate, nadie creerá nada de lo que digas de él.",
            "0|No querían el dinero. Querían que me ensuciara.",
            "1|Y si al final pagas, esa bolsa acaba en el polígono como las demás. Limpia. Con tus huellas."));

        // ── CAPÍTULO V · AHORA VIENEN A POR TI (días 18-22) ──
        m = Nueva("camp-13", "Capítulo V · Ahora vienen a por ti", "Casa", 18, 21, "Número oculto",
            "Bonita casa. Sería una pena que ardiera con todos esos recuerdos dentro.",
            "Te han amenazado. Corre a casa.");
        m.pasos.Add(Contrarreloj("Corre a tu casa", MiCasa, 160f));
        m.pasos.Add(Prueba("Mira qué han dejado en la puerta", MiCasa + new Vector3(0, 0, -1.5f), "amenaza_casa",
            "La foto de la boda, sacada del marco. Detrás, escrito con rotulador:\n\n'Deja de buscar. Paga el día 30 y todo esto se acaba.'\n\nNo han entrado a robar. Han entrado a avisar."));
        m.pasos.Add(Huida("Un coche te espera en la esquina: despístalo", 2));

        m = Nueva("camp-14", "Capítulo V · Ahora vienen a por ti", "La periodista", 20, 23, "Lucía Ferrer",
            "Han entrado en mi piso. Me voy. No vengas. NO VENGAS.",
            "Lucía ha huido. Averigua dónde está.");
        m.pasos.Add(Contrarreloj("Ve al piso de Lucía", PisoLucia, 180f));
        m.pasos.Add(Prueba("Busca la libreta de Lucía", PisoLucia + new Vector3(1.5f, 0, 1), "libreta_lucia",
            "La libreta de Lucía, tirada bajo la mesa.\n\nÚltima página: 'Si me pasa algo: Inspectora Navas, comisaría central. Es la única que no cobra de Salas.'"));
        m.pasos.Add(Ir("Ve a la comisaría central", Comisaria));
        m.pasos.Add(Hablar("Pregunta por la inspectora Navas", Comisaria, navas,
            "1|Lucía está aquí. Está bien, asustada, pero bien.",
            "0|¿Y usted me va a ayudar?",
            "1|Yo no ayudo a nadie. Yo detengo a gente. Y para detener a un presidente necesito algo más que una agenda.",
            "E+|1|Lucía dice que es usted de fiar. Vamos a comprobarlo.",
            "E-|1|Tiene usted una ficha que no me gusta nada. Pero esto es más grande que usted y que yo.",
            "1|Tráigame algo que ponga a la familia y a Salas en el mismo sitio. Y no haga ninguna tontería."));

        m = Nueva("camp-15", "Capítulo V · Ahora vienen a por ti", "Persecución", 21, 24, "Tomás Rey",
            "Te han puesto un coche detrás. Lo veo desde aquí. Sal de la plaza YA.",
            "Te siguen. Tienes que perderlos.");
        m.pasos.Add(Ir("Ve a la plaza", Aparcamiento));
        m.pasos.Add(Huida("Pierde a los hombres de Salas", 3));
        m.pasos.Add(Embestir("Ahora tú: saca de la carretera al coche que te seguía"));
        m.pasos.Add(Ir("Escóndete en el aparcamiento sur", AparcamientoSur));

        // ── CAPÍTULO VI · LA ÚLTIMA PIEZA (días 23-27) ──
        m = Nueva("camp-16", "Capítulo VI · La última pieza", "El archivo", 23, 26, "Tomás Rey",
            "La etiqueta de la llave: 'C.F. / A.' Caja fuerte… y Archivo. El sótano de la mansión. La misma llave abre las dos.",
            "Vuelve a la mansión y entra en el archivo del sótano.");
        m.guardias = 2;   // después del primer robo han reforzado la vigilancia
        m.pasos.Add(IrDeNoche("Vuelve a la mansión de noche", PorcheMansion));
        m.pasos.Add(PruebaMansion("Busca tu apellido en el archivo", "carpeta_nombre_familia", "carpeta_familia",
            "Una carpeta con tu apellido.\n\nFotos de tu familia saliendo de casa. Horarios del colegio.\nUna dirección: 'Fábrica Textil Sur, zona industrial. Nave de las máquinas paradas.'\n\nLa entrega del día 30 es allí."));
        m.pasos.Add(PruebaMansion("Llévate los planos de la mansión", "plano_mansion", "planos_mansion",
            "Planos de la mansión con anotaciones de seguridad.\n\nAlguien ha marcado en rojo la salida del garaje y ha escrito: 'Día 30, 22:00. E.S. se lleva al presidente por aquí.'"));
        m.pasos.Add(PruebaMansion("Copia la grabación de la sala de seguridad", "grabacion_seguridad", "grabacion_secuestro",
            "Grabación de la cámara del garaje, lunes 23:50.\n\nSalas entra con dos hombres. El presidente baja a recibirles.\nSe oye claramente: 'Que no les pase nada. Solo necesito que el chófer pague.'"));
        m.pasos.Add(Huida("Sal de la mansión", 2));

        m = Nueva("camp-17", "Capítulo VI · La última pieza", "La traición", 25, 27, "Ernesto Salas",
            "Sé que has estado en la mansión. Ven al aparcamiento. Hablemos como personas razonables.",
            "Salas te ha descubierto y quiere negociar.");
        m.pasos.Add(Ir("Ve al aparcamiento de la plaza", Aparcamiento));
        m.pasos.Add(Hablar("Enfréntate a Salas", Aparcamiento, salas,
            "1|Te di la dirección de Bermúdez para saber hasta dónde llegabas. Has llegado lejos.",
            "0|Tú escribiste la dirección de mi casa. La misma letra que en tu tarjeta.",
            "1|Detalles. ¿Quieres la verdad? A Varela le da igual tu familia. A mí también. Solo necesitábamos que no hablaras.",
            "1|Te ofrezco esto: borra lo que tienes, paga el día 30 con lo que hayas juntado y te los devuelvo. Todos contentos.",
            Eleccion("No. Ya no se trata solo de mi familia.#etica+3#1|Qué lástima. Me caías bien.",
                     "¿Y por qué iba a fiarme de ti?##1|Buena pregunta. No deberías.",
                     "Vale. Dame a mi familia y me olvido de todo.#etica-3,lucia-2#1|Sabia decisión. …Aunque los dos sabemos que mientes."),
            "1|Porque no tienes otra opción. Piénsalo. Te quedan cinco días."));
        m.pasos.Add(Tiroteo("Los hombres de Salas te rodean: defiéndete", Aparcamiento, 4));
        m.pasos.Add(Huida("Los disparos han traído a la policía: sal de aquí", 2));

        m = Nueva("camp-18", "Capítulo VI · La última pieza", "La prueba definitiva", 26, 28, "Inspectora Navas",
            "Lucía me ha dicho que tiene algo. Venga a comisaría con TODO.",
            "Lleva todas las pruebas a la inspectora Navas.");
        m.pasos.Add(Ir("Ve a la comisaría", Comisaria));
        m.pasos.Add(Hablar("Entrega las pruebas a Navas", Comisaria, Con("Inspectora Navas", "Lucía Ferrer"),
            "1|El tique del polígono, las cuentas, la agenda, el teléfono, la carpeta… y esta grabación.",
            "2|'Solo necesito que el chófer pague.' Con su voz.",
            "1|Con esto pido una orden para el presidente. Pero si la pido hoy, Salas mueve a su familia esta noche.",
            "0|¿Entonces?",
            "1|Entonces el día 30 usted va a la entrega como si fuera a pagar. Nosotros estaremos alrededor.",
            "2|Sin dinero. Solo con la verdad.",
            "1|Si algo sale mal, no le podré proteger. ¿Lo entiende?",
            "0|Lo entiendo."));

        // ── CAPÍTULO VII · NO HAY VUELTA ATRÁS (días 28-29) ──
        m = Nueva("camp-19", "Capítulo VII · No hay vuelta atrás", "Último turno", 28, 29, "Presidencia",
            "El presidente quiere verte. Residencia, ahora.",
            "Varela quiere hablar contigo por última vez.");
        m.pasos.Add(Ir("Ve a la mansión", PorcheMansion));
        m.pasos.Add(Hablar("Escucha al presidente", PorcheMansion, Con("Presidente Varela"),
            "1|Siéntate. No, mejor de pie, como siempre.",
            "1|Doce años conduciendo para mí. ¿Sabes lo que es eso? Eres la persona que más tiempo ha pasado a mi lado.",
            "1|Por eso eras peligroso. No por lo que sabías. Por lo que la gente creería si lo contabas.",
            "0|Tienen a mis hijos.",
            "1|Y los tendrás de vuelta. Paga el día 30 y olvídalo todo. Te daré un trabajo mejor. Te daré lo que quieras.",
            "0|Ya me lo ha dado usted todo, señor. Me ha dado un mes para conocerle.",
            "1|…Fuera de mi casa."));

        m = Nueva("camp-20", "Capítulo VII · No hay vuelta atrás", "La víspera", 29, 29, "Inspectora Navas",
            "Mañana a las 21:00 en la fábrica. Hoy, revise el sitio. Sin acercarse demasiado.",
            "Reconoce la fábrica antes de la entrega.");
        m.pasos.Add(IrDeNoche("Observa la fábrica de noche", NaveMartes + new Vector3(-10, 0, -10)));
        m.pasos.Add(Prueba("Apunta por dónde se entra", NaveMartes + new Vector3(-8, 0, -8), "plano_fabrica",
            "Tus notas sobre la fábrica.\n\nDos hombres en la puerta del aparcamiento. Un coche negro detrás, con el motor encendido.\nLa familia, según la carpeta, en la nave de las máquinas paradas.\n\nMañana es el día."));
        m.pasos.Add(Hablar("Habla con Tomás por última vez", Taller, tomas,
            "1|Mañana estaré en el tejado de enfrente. Si algo va mal, haré ruido.",
            "0|Gracias, Tomás.",
            "1|No me des las gracias. Tráelos a casa."));

        // ── CAPÍTULO VIII · WRONG DAY (día 30) ──
        m = Nueva("camp-21", "Capítulo VIII · Wrong Day", "Wrong Day", 30, 30, "Número oculto",
            "Hoy es el día. Fábrica Textil Sur. Trae la bolsa.",
            "Llega a la fábrica, sin dinero, con la verdad.");
        m.pasos.Add(Hablar("Despídete de Lucía antes de salir", Comisaria, lucia,
            "1|Navas tiene a cuatro coches alrededor de la zona industrial. Ninguno se moverá hasta que entres.",
            "C+lucia|1|Y vuelve. Me lo prometiste en la cafetería, aunque no lo dijeras en voz alta.",
            "C-lucia|1|Sigo sin saber si puedo fiarme de ti. Hoy da igual: hoy vamos todos a una.",
            "1|Y yo tengo el artículo escrito. En cuanto me digas, sale.",
            "0|Publícalo cuando estén a salvo. No antes."));
        m.pasos.Add(Ir("Ve a la mansión: Salas va a sacar al presidente", PorcheMansion));
        m.pasos.Add(Embestir("Salas se lleva al presidente: detén su coche"));
        m.pasos.Add(Contrarreloj("Llega a la fábrica antes de la entrega", NaveMartes, 240f));
        m.pasos.Add(Tiroteo("Los hombres de Salas vigilan la nave: abre paso", NaveMartes, 5));
        Paso final = new Paso();
        final.tipo = TipoPaso.Final;
        final.objetivo = "Entra en la fábrica";
        final.punto = NaveMartes;
        m.pasos.Add(final);
    }
}
