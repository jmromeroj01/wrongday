using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Formas de ganar dinero con un riesgo distinto al de los trabajos:
//  · TAXI (J al volante): recoges clientes y los llevas a su destino. Pagan según la distancia,
//    dejan propina si llegas pronto y descuentan si les das golpes. Legal: sube un poco la ética.
//  · CARRERAS ILEGALES (de noche, junto al polígono): pagas 500 €, corres contra dos coches
//    por las calles reales y, si ganas, te llevas 1.500 €. Ilegal: baja la ética y puede venir la policía.
//  · TIMBA (de noche, en la puerta del Bar El Cruce): blackjack contra la banca. Apuestas de 50 a 500 €.
public class ActividadesCiudad : MonoBehaviour
{
    CamaraPrimeraPersona jugador;
    Progreso progreso;
    static readonly System.Globalization.CultureInfo Euros = new System.Globalization.CultureInfo("es-ES");

    public static bool EnActividad { get; private set; }
    public static bool TimbaAbierta { get; private set; }

    // Pantallas que ocupan toda la vista (la timba o un dibujo): el HUD se esconde mientras están abiertas
    public static bool TapaElHud { get { return TimbaAbierta || RecuerdosCiudad.DibujoAbierto || CasinoClandestino.Jugando; } }

    void Update()
    {
        if (!Progreso.Existe) return;
        progreso = Progreso.Instancia;
        if (jugador == null)
        {
            jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
            if (jugador == null) return;
        }
        if (PausaJuego.Activa || IntroduccionCiudad.EnCinematica || CampanaSecreta.EnEscena || TransicionEscena.EnCurso) return;
        ActualizarTaxi();
        ActualizarCarrera();
        ActualizarTimba();
        EnActividad = taxiActivo || carreraActiva || timbaAbierta;
        TimbaAbierta = timbaAbierta;
    }

    bool PuedeEmpezar()
    {
        return !EnActividad && !SeguridadCiudad.HayBusqueda && !Pachanga.EnCurso && !jugador.MovilEnUso;
    }

    bool EsDeNoche()
    {
        int hora = progreso.FechaMundo.Hour;
        return hora >= 21 || hora < 5;
    }

    // ═════════════════════════════ TAXI ═════════════════════════════

    bool taxiActivo, clienteDentro;
    GameObject cliente;
    Vector3 recogida, destino;
    float limiteViaje, inicioViaje, metrosViaje;
    int golpesViaje, ganadoTaxi, carrerasTaxiHoy;
    float ultimoGolpeVisto;
    float siguienteCliente;
    string mensajeTaxi;
    // Para que se vea al cliente subir y bajar, y lo que cobras
    Animator modeloCliente;
    Color ropaCliente;
    bool subiendo;
    GameObject bajado;            // el cliente que se aleja andando después de pagar
    Animator modeloBajado;
    Vector3 haciaDondeVa;
    float finBajada;
    int ultimoCobro;
    string detalleCobro;
    float momentoCobro = -99f;

    void ActualizarTaxi()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;
        MoverClienteQueSeBaja();
        if (!taxiActivo)
        {
            if (ConduccionCiudad.AlVolante && k.jKey.wasPressedThisFrame && PuedeEmpezar())
            {
                taxiActivo = true;
                ganadoTaxi = 0;
                carrerasTaxiHoy = 0;
                siguienteCliente = Time.time;
                GestorDialogo.Instancia.Aviso("Taxi: buscando clientes · J para terminar");
            }
            return;
        }
        // Se termina con J, al bajarse del coche o si te persigue la policía
        if (k.jKey.wasPressedThisFrame || !ConduccionCiudad.AlVolante || SeguridadCiudad.HayBusqueda)
        {
            TerminarTaxi();
            return;
        }

        if (!clienteDentro && cliente == null && Time.time >= siguienteCliente) NuevoCliente();
        if (!clienteDentro && cliente != null)
        {
            // Para junto al cliente: él camina hasta la puerta de la derecha y entonces sube
            bool parado = Vector3.Distance(ConduccionCiudad.PosicionCoche, recogida) < 8f && ConduccionCiudad.RapidezCoche < 1.5f;
            if (parado && !subiendo) { subiendo = true; mensajeTaxi = "El cliente se está subiendo… espera"; }
            if (subiendo && !parado) { subiendo = false; mensajeTaxi = "¡Eh, que me dejas aquí! Para junto al cliente"; }
            if (subiendo && AndarHacia(cliente.transform, modeloCliente, PuertaDelCoche(), 1.7f))
                SubeCliente();
            else if (!subiendo && modeloCliente != null) modeloCliente.SetFloat("Speed", 0f, .15f, Time.deltaTime);
        }
        else if (clienteDentro)
        {
            // Golpes durante el viaje (cada choque fuerte cuenta una vez)
            if (ConduccionCiudad.MomentoUltimoGolpe > ultimoGolpeVisto && ConduccionCiudad.FuerzaUltimoGolpe > 5f)
            {
                ultimoGolpeVisto = ConduccionCiudad.MomentoUltimoGolpe;
                golpesViaje++;
                mensajeTaxi = "¡Cuidado, que llevo prisa pero no tanta!";
            }
            float queda = Vector3.Distance(ConduccionCiudad.PosicionCoche, destino);
            if (queda < 30f && queda >= 12f) mensajeTaxi = "Ya casi estamos: para por aquí";
            if (queda < 12f && ConduccionCiudad.RapidezCoche >= 2f) mensajeTaxi = "Aquí mismo. Frena para que me baje";
            if (queda < 12f && ConduccionCiudad.RapidezCoche < 2f)
                CobrarViaje();
        }
    }

    void NuevoCliente()
    {
        Vector3 punto;
        if (!RutaCiudad.PuntoDeCalle(ConduccionCiudad.PosicionCoche, 60f, 170f, out punto)) { siguienteCliente = Time.time + 3f; return; }
        recogida = punto;
        cliente = new GameObject("Cliente del taxi");
        cliente.transform.position = punto + Vector3.right * 3.5f;
        Color[] ropas = { new Color(.55f, .32f, .22f), new Color(.25f, .38f, .52f), new Color(.42f, .45f, .30f), new Color(.6f, .55f, .48f) };
        ropaCliente = ropas[Random.Range(0, ropas.Length)];
        Animator modelo = CrearPasajero(cliente.transform);
        modeloCliente = modelo;
        subiendo = false;
        RaycastHit suelo;
        if (Physics.Raycast(cliente.transform.position + Vector3.up * 3f, Vector3.down, out suelo, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            cliente.transform.position = suelo.point;
        RutaCiudad.Marcar(recogida);
        mensajeTaxi = "Recoge al cliente";
    }

    // Un peatón con el modelo de siempre y ropa de calle de un color al azar (no el traje oscuro de los hombres de Salas)
    Animator CrearPasajero(Transform padre)
    {
        Animator modelo = SeguridadCiudad.CrearMaton(padre);
        if (modelo == null) return null;
        MaterialPropertyBlock bloque = new MaterialPropertyBlock();
        bloque.SetColor("_BaseColor", ropaCliente);
        foreach (SkinnedMeshRenderer r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>()) r.SetPropertyBlock(bloque);
        modelo.SetFloat("Speed", 0f);
        return modelo;
    }

    // La puerta de atrás del lado derecho del coche (en España el pasajero sube y baja por la acera)
    Vector3 PuertaDelCoche()
    {
        Camera c = ConduccionCiudad.CamaraConductor;
        Vector3 derecha = c != null ? c.transform.right : Vector3.right;
        Vector3 atras = c != null ? -c.transform.forward : Vector3.back;
        derecha.y = 0; atras.y = 0;
        return ConduccionCiudad.PosicionCoche + derecha.normalized * 1.45f + atras.normalized * .6f;
    }

    // Mueve a un peatón andando hacia un punto. Devuelve true cuando ha llegado.
    static bool AndarHacia(Transform quien, Animator modelo, Vector3 meta, float rapidez)
    {
        Vector3 delta = meta - quien.position;
        delta.y = 0;
        if (delta.magnitude < .45f) { if (modelo != null) modelo.SetFloat("Speed", 0f); return true; }
        Vector3 paso = delta.normalized * Mathf.Min(delta.magnitude, rapidez * Time.deltaTime);
        Vector3 nueva = quien.position + paso;
        if (Physics.Raycast(nueva + Vector3.up * 2f, Vector3.down, out RaycastHit suelo, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            nueva.y = suelo.point.y;
        quien.position = nueva;
        quien.rotation = Quaternion.Slerp(quien.rotation, Quaternion.LookRotation(delta.normalized), 10f * Time.deltaTime);
        if (modelo != null) modelo.SetFloat("Speed", rapidez, .1f, Time.deltaTime);
        return false;
    }

    // Al llegar, el cliente se baja por la derecha y se aleja andando por la acera
    void BajaCliente()
    {
        if (bajado != null) Destroy(bajado);
        Camera c = ConduccionCiudad.CamaraConductor;
        Vector3 derecha = c != null ? c.transform.right : Vector3.right;
        derecha.y = 0; derecha.Normalize();
        bajado = new GameObject("Cliente del taxi (se baja)");
        bajado.transform.position = PuertaDelCoche();
        bajado.transform.rotation = Quaternion.LookRotation(derecha);
        modeloBajado = CrearPasajero(bajado.transform);
        haciaDondeVa = bajado.transform.position + derecha * 4.5f;
        finBajada = Time.time + 6f;
    }

    void MoverClienteQueSeBaja()
    {
        if (bajado == null) return;
        if (AndarHacia(bajado.transform, modeloBajado, haciaDondeVa, 1.5f) && Time.time > finBajada - 3f)
        {
            // Ya en la acera: sigue un poco más recto y desaparece
            haciaDondeVa = bajado.transform.position + bajado.transform.forward * 6f;
        }
        if (Time.time > finBajada) { Destroy(bajado); bajado = null; }
    }

    void SubeCliente()
    {
        subiendo = false;
        modeloCliente = null;
        Destroy(cliente);
        cliente = null;
        Vector3 punto;
        if (!RutaCiudad.PuntoDeCalle(ConduccionCiudad.PosicionCoche, 180f, 450f, out punto)) punto = recogida;
        destino = punto;
        List<Vector3> camino = RutaCiudad.Camino(recogida, destino);
        metrosViaje = 0f;
        for (int i = 1; i < camino.Count; i++) metrosViaje += Vector3.Distance(camino[i - 1], camino[i]);
        if (metrosViaje < 50f) metrosViaje = Vector3.Distance(recogida, destino);
        limiteViaje = metrosViaje / 10f + 25f;
        inicioViaje = Time.time;
        golpesViaje = 0;
        ultimoGolpeVisto = ConduccionCiudad.MomentoUltimoGolpe;
        clienteDentro = true;
        RutaCiudad.Marcar(destino);
        string[] saludos = { "Buenas. Voy un poco justo, ¿eh?", "A esta dirección, por favor.", "Rapidito, que me esperan.", "Hola. Sin prisa, pero sin pausa." };
        mensajeTaxi = saludos[Random.Range(0, saludos.Length)];
    }

    void CobrarViaje()
    {
        clienteDentro = false;
        RutaCiudad.Quitar();
        float tiempo = Time.time - inicioViaje;
        int precio = Mathf.RoundToInt(30f + metrosViaje * .35f);
        string detalle = "";
        if (tiempo <= limiteViaje * .7f) { precio = Mathf.RoundToInt(precio * 1.25f); detalle = " con propina"; }
        else if (tiempo > limiteViaje) { precio /= 2; detalle = " (llegaste tarde)"; }
        precio -= golpesViaje * 15;
        if (precio < 10) precio = 10;
        progreso.RegistrarIngreso(precio, "Carrera de taxi");
        progreso.SumarContador("carreras_taxi", 1);
        ganadoTaxi += precio;
        carrerasTaxiHoy++;
        // Cada tres viajes cuenta como un trabajo legal (sube la ética)
        if (carrerasTaxiHoy % 3 == 0) FinalHistoria.CambiarEtica(1, "Trabajo honrado", "trabajos_legales");
        GestorDialogo.Instancia.Aviso("Taxi · " + precio.ToString("N0", Euros) + " €" + detalle);
        // Cobro bien visible en el centro de la pantalla y el cliente bajándose
        ultimoCobro = precio;
        detalleCobro = "Carrera de taxi" + detalle + (golpesViaje > 0 ? " · −" + (golpesViaje * 15) + " € por los golpes" : "");
        momentoCobro = Time.time;
        BajaCliente();
        mensajeTaxi = "Buscando otro cliente…";
        siguienteCliente = Time.time + 4f;
    }

    void TerminarTaxi()
    {
        taxiActivo = false;
        clienteDentro = false;
        if (cliente != null) Destroy(cliente);
        cliente = null;
        modeloCliente = null;
        subiendo = false;
        RutaCiudad.Quitar();
        CampanaSecreta.VolverAMarcar();
        if (ganadoTaxi > 0) GestorDialogo.Instancia.Aviso("Fin del turno de taxi · " + ganadoTaxi.ToString("N0", Euros) + " €");
    }

    // ═════════════════════════════ CARRERAS ILEGALES ═════════════════════════════

    const int ApuestaCarrera = 500, PremioCarrera = 1500;
    static readonly Vector3 SitioCarreras = new Vector3(320f, 0, 200f);   // calle del polígono, junto a la comisaría vieja

    class Rival
    {
        public Rigidbody cuerpo;
        public float recorrido, rapidez, maxima;
        public bool llegado;
    }

    bool carreraActiva;
    readonly List<Vector3> rutaCarrera = new List<Vector3>();
    readonly List<float> tramosCarrera = new List<float>();
    readonly List<Rival> rivales = new List<Rival>();
    Vector3 salidaCarrera;
    bool haySalida;
    float inicioCarrera, lejosDesde = -1f;
    int controlActual;          // índice del siguiente punto de la ruta que hay que pasar
    int puestoFinal;
    bool avisoPolicia;
    readonly Collider[] estorbos = new Collider[12];

    void ActualizarCarrera()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (!carreraActiva)
        {
            if (!haySalida) haySalida = RutaCiudad.PuntoDeCalle(SitioCarreras, 0f, 40f, out salidaCarrera);
            if (haySalida && ConduccionCiudad.AlVolante && EsDeNoche() && PuedeEmpezar()
                && Vector3.Distance(ConduccionCiudad.PosicionCoche, salidaCarrera) < 16f)
            {
                cercaCarrera = true;
                if (k.yKey.wasPressedThisFrame) EmpezarCarrera();
            }
            else cercaCarrera = false;
            return;
        }
        cercaCarrera = false;
        if (!ConduccionCiudad.AlVolante) { AcabarCarrera(false, "Has abandonado la carrera"); return; }

        float segundos = Time.time - inicioCarrera;
        if (segundos < 3f) return;   // cuenta atrás

        // Rivales
        float paso = Time.deltaTime;
        foreach (Rival r in rivales)
        {
            if (r.llegado || r.cuerpo == null) continue;
            Vector3 aqui = PuntoEnCarrera(r.recorrido);
            Vector3 luego = PuntoEnCarrera(r.recorrido + 14f);
            Vector3 despues = PuntoEnCarrera(r.recorrido + 28f);
            float curva = Vector3.Angle(luego - aqui, despues - luego);
            float objetivo = r.maxima * Mathf.Lerp(1f, .5f, Mathf.Clamp01(curva / 90f));
            if (HayCocheDelante(r)) objetivo = Mathf.Min(objetivo, 6f);
            r.rapidez = Mathf.MoveTowards(r.rapidez, objetivo, (objetivo > r.rapidez ? 7f : 14f) * paso);
            r.recorrido += r.rapidez * paso;
            Vector3 punto = PuntoEnCarrera(r.recorrido);
            Vector3 frente = PuntoEnCarrera(r.recorrido + 5f) - punto;
            frente.y = 0;
            if (frente.sqrMagnitude > .01f)
                r.cuerpo.MoveRotation(Quaternion.Slerp(r.cuerpo.rotation, Quaternion.LookRotation(frente), 6f * paso));
            punto.y = .08f;
            r.cuerpo.MovePosition(punto);
            if (r.recorrido >= LongitudCarrera()) { r.llegado = true; puestoFinal++; }
        }

        // Puntos de control del jugador
        if (controlActual < rutaCarrera.Count && Vector3.Distance(ConduccionCiudad.PosicionCoche, rutaCarrera[controlActual]) < 14f)
        {
            controlActual++;
            if (controlActual < rutaCarrera.Count) RutaCiudad.Marcar(rutaCarrera[controlActual]);
        }
        if (controlActual >= rutaCarrera.Count)
        {
            AcabarCarrera(puestoFinal == 0, null);
            return;
        }
        // La policía puede aparecer a mitad de carrera
        if (!avisoPolicia && segundos > 25f)
        {
            avisoPolicia = true;
            if (Random.value < .35f) SeguridadCiudad.Incidente(1, ConduccionCiudad.PosicionCoche);
        }
        // Si te alejas mucho de la ruta, la carrera se acaba
        if (Vector3.Distance(ConduccionCiudad.PosicionCoche, rutaCarrera[controlActual]) > 200f)
        {
            if (lejosDesde < 0f) lejosDesde = Time.time;
            if (Time.time - lejosDesde > 10f) AcabarCarrera(false, "Te has salido de la ruta");
        }
        else lejosDesde = -1f;
    }

    bool cercaCarrera;

    void EmpezarCarrera()
    {
        Vector3 meta;
        if (!RutaCiudad.PuntoDeCalle(salidaCarrera, 420f, 650f, out meta)) { GestorDialogo.Instancia.Aviso("Esta noche no hay carrera"); return; }
        List<Vector3> camino = RutaCiudad.Camino(salidaCarrera, meta);
        if (camino.Count < 4) { GestorDialogo.Instancia.Aviso("Esta noche no hay carrera"); return; }
        if (!progreso.IntentarPagar(ApuestaCarrera, "Carrera ilegal")) { GestorDialogo.Instancia.Aviso("Necesitas 500 € en efectivo"); return; }

        rutaCarrera.Clear();
        tramosCarrera.Clear();
        foreach (Vector3 c in camino)
        {
            Vector3 punto = new Vector3(c.x, .08f, c.z);
            if (rutaCarrera.Count == 0) tramosCarrera.Add(0f);
            else tramosCarrera.Add(tramosCarrera[tramosCarrera.Count - 1] + Vector3.Distance(rutaCarrera[rutaCarrera.Count - 1], punto));
            rutaCarrera.Add(punto);
        }
        // Dos rivales en la salida, a los lados del jugador
        for (int i = 0; i < 2; i++)
        {
            GameObject modelo = TraficoCiudad.ModeloCoche(i + 3);
            if (modelo == null) continue;
            GameObject coche = Instantiate(modelo);
            coche.name = "Rival de la carrera " + (i + 1);
            Rigidbody cuerpo = coche.GetComponent<Rigidbody>();
            if (cuerpo == null) cuerpo = coche.AddComponent<Rigidbody>();
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
            cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
            if (coche.GetComponent<Collider>() == null)
            {
                BoxCollider caja = coche.AddComponent<BoxCollider>();
                caja.center = new Vector3(0, .75f, 0);
                caja.size = new Vector3(1.9f, 1.5f, 4.2f);
            }
            Rival r = new Rival();
            r.cuerpo = cuerpo;
            r.recorrido = 2f + i * 6f;
            r.maxima = Random.Range(18.5f, 21.5f);
            Vector3 inicio = PuntoEnCarrera(r.recorrido);
            Vector3 frente = PuntoEnCarrera(r.recorrido + 5f) - inicio;
            frente.y = 0;
            coche.transform.SetPositionAndRotation(inicio, Quaternion.LookRotation(frente));
            rivales.Add(r);
        }
        carreraActiva = true;
        inicioCarrera = Time.time;
        controlActual = 1;
        puestoFinal = 0;
        avisoPolicia = false;
        lejosDesde = -1f;
        RutaCiudad.Marcar(rutaCarrera[controlActual]);
        FinalHistoria.CambiarEtica(-2, "Carrera ilegal", "trabajos_ilegales");
    }

    void AcabarCarrera(bool ganada, string motivo)
    {
        carreraActiva = false;
        foreach (Rival r in rivales) if (r.cuerpo != null) Destroy(r.cuerpo.gameObject, 8f);
        rivales.Clear();
        RutaCiudad.Quitar();
        CampanaSecreta.VolverAMarcar();
        if (ganada)
        {
            progreso.RegistrarIngreso(PremioCarrera, "Carrera ilegal ganada");
            progreso.SumarContador("carreras_ganadas", 1);
            GestorDialogo.Instancia.Aviso("¡Primero! · +" + PremioCarrera.ToString("N0", Euros) + " €");
        }
        else if (motivo != null) GestorDialogo.Instancia.Aviso(motivo);
        else GestorDialogo.Instancia.Aviso("Has llegado " + (puestoFinal + 1) + "º · Pierdes la apuesta");
    }

    bool HayCocheDelante(Rival r)
    {
        Vector3 desde = r.cuerpo.position + Vector3.up * .8f + r.cuerpo.transform.forward * 3f;
        int n = Physics.OverlapCapsuleNonAlloc(desde, desde + r.cuerpo.transform.forward * 5f, 1f, estorbos, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Rigidbody otro = estorbos[i].attachedRigidbody;
            if (otro != null && otro != r.cuerpo) return true;
        }
        return false;
    }

    float LongitudCarrera()
    {
        if (tramosCarrera.Count == 0) return 0f;
        return tramosCarrera[tramosCarrera.Count - 1];
    }

    Vector3 PuntoEnCarrera(float distancia)
    {
        if (rutaCarrera.Count == 0) return Vector3.zero;
        if (distancia <= 0f) return rutaCarrera[0];
        for (int i = 1; i < rutaCarrera.Count; i++)
        {
            if (distancia <= tramosCarrera[i])
                return Vector3.Lerp(rutaCarrera[i - 1], rutaCarrera[i], Mathf.InverseLerp(tramosCarrera[i - 1], tramosCarrera[i], distancia));
        }
        return rutaCarrera[rutaCarrera.Count - 1];
    }

    // Puesto actual: cuántos rivales van por delante del jugador
    int PuestoActual()
    {
        float miRecorrido = 0f;
        if (controlActual > 0 && controlActual < tramosCarrera.Count)
            miRecorrido = tramosCarrera[controlActual] - Vector3.Distance(ConduccionCiudad.PosicionCoche, rutaCarrera[controlActual]);
        int delante = 0;
        foreach (Rival r in rivales) if (r.llegado || r.recorrido > miRecorrido) delante++;
        return delante + 1;
    }

    // ═════════════════════════════ TIMBA (blackjack) ═════════════════════════════

    static readonly Vector3 PuertaBar = new Vector3(46.2f, 0, 51.5f);
    static readonly int[] Apuestas = { 50, 200, 500 };
    bool timbaAbierta, cercaTimba;
    readonly List<int> cartasJugador = new List<int>();
    readonly List<int> cartasBanca = new List<int>();
    int apuestaElegida, apuestaEnJuego;
    bool manoEnCurso;
    string resultadoMano;
    int diaUltimaTimba = -1;

    void ActualizarTimba()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (!timbaAbierta)
        {
            Vector3 pie = jugador.transform.position;
            cercaTimba = !ConduccionCiudad.AlVolante && CasinoClandestino.EsDeNoche(progreso) && PuedeEmpezar()
                && Vector3.Distance(new Vector3(pie.x, 0, pie.z), PuertaBar) < 3.5f;
            if (cercaTimba && k.fKey.wasPressedThisFrame)
            {
                // De noche se baja al casino de verdad; el panel antiguo solo queda de reserva
                if (CasinoClandestino.Instancia == null) gameObject.AddComponent<CasinoClandestino>();
                if (CasinoClandestino.Instancia != null) CasinoClandestino.Instancia.Entrar();
                else AbrirTimba();
            }
            return;
        }
        if (k.escapeKey.wasPressedThisFrame && !manoEnCurso) { CerrarTimba(); return; }
        if (!manoEnCurso)
        {
            if (k.digit1Key.wasPressedThisFrame) apuestaElegida = 0;
            if (k.digit2Key.wasPressedThisFrame) apuestaElegida = 1;
            if (k.digit3Key.wasPressedThisFrame) apuestaElegida = 2;
            if (k.spaceKey.wasPressedThisFrame) Repartir();
        }
        else
        {
            if (k.hKey.wasPressedThisFrame) PedirCarta();
            if (k.pKey.wasPressedThisFrame) Plantarse();
        }
    }

    void AbrirTimba()
    {
        timbaAbierta = true;
        manoEnCurso = false;
        resultadoMano = null;
        cartasJugador.Clear();
        cartasBanca.Clear();
        jugador.FijarEscenaDirigida(true);
        // Una vez al día cuenta como juego clandestino
        int hoy = progreso.FechaMundo.DayOfYear;
        if (hoy != diaUltimaTimba)
        {
            diaUltimaTimba = hoy;
            FinalHistoria.CambiarEtica(-1, "Timba clandestina", null);
        }
    }

    void CerrarTimba()
    {
        timbaAbierta = false;
        jugador.FijarEscenaDirigida(false);
    }

    void Repartir()
    {
        int apuesta = Apuestas[apuestaElegida];
        if (!progreso.IntentarPagar(apuesta, "Timba"))
        {
            resultadoMano = "No tienes " + apuesta + " € en efectivo";
            return;
        }
        apuestaEnJuego = apuesta;
        cartasJugador.Clear();
        cartasBanca.Clear();
        cartasJugador.Add(Carta()); cartasBanca.Add(Carta());
        cartasJugador.Add(Carta()); cartasBanca.Add(Carta());
        manoEnCurso = true;
        resultadoMano = null;
        if (Puntos(cartasJugador) == 21) Plantarse();   // blackjack directo
    }

    void PedirCarta()
    {
        cartasJugador.Add(Carta());
        if (Puntos(cartasJugador) > 21) Resolver();
    }

    void Plantarse()
    {
        // La banca pide hasta 17
        while (Puntos(cartasBanca) < 17) cartasBanca.Add(Carta());
        Resolver();
    }

    void Resolver()
    {
        manoEnCurso = false;
        int yo = Puntos(cartasJugador);
        int banca = Puntos(cartasBanca);
        int cobro = 0;
        if (yo > 21) resultadoMano = "Te has pasado. Pierdes " + apuestaEnJuego + " €";
        else if (yo == 21 && cartasJugador.Count == 2 && !(banca == 21 && cartasBanca.Count == 2))
        {
            cobro = apuestaEnJuego + apuestaEnJuego * 3 / 2;
            resultadoMano = "¡Blackjack! Ganas " + (cobro - apuestaEnJuego) + " €";
        }
        else if (banca > 21 || yo > banca)
        {
            cobro = apuestaEnJuego * 2;
            resultadoMano = "Ganas " + apuestaEnJuego + " €";
        }
        else if (yo == banca)
        {
            cobro = apuestaEnJuego;
            resultadoMano = "Empate. Recuperas tu apuesta";
        }
        else resultadoMano = "Gana la banca. Pierdes " + apuestaEnJuego + " €";
        if (cobro > 0) progreso.RegistrarIngreso(cobro, "Timba");
        if (cobro > apuestaEnJuego) progreso.SumarContador("timba_ganado", cobro - apuestaEnJuego);
    }

    // 1 = as, 2-10, 11-13 = figuras
    static int Carta() { return Random.Range(1, 14); }

    static int Puntos(List<int> mano)
    {
        int total = 0, ases = 0;
        foreach (int c in mano)
        {
            if (c == 1) { ases++; total += 11; }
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

    // ═════════════════════════════ Interfaz ═════════════════════════════

    // "+245 €" grande en el centro durante unos segundos al cobrar una carrera de taxi
    void DibujarCobroTaxi()
    {
        float t = Time.time - momentoCobro;
        if (t < 0f || t > 3.5f) return;
        float alfa = t < 2.6f ? 1f : 1f - (t - 2.6f) / .9f;
        float sube = Mathf.Min(t, .4f) * 40f;
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float ancho = EstiloWD.AnchoVirtual, alto = EstiloWD.AltoVirtual;
        Color verde = EstiloWD.Salvia; verde.a = alfa;
        Color texto = EstiloWD.Papel; texto.a = alfa;
        EstiloWD.Texto(new Rect(0, alto * .30f - sube, ancho, 90), "+" + ultimoCobro.ToString("N0", Euros) + " €",
            EstiloWD.Estilo(EstiloWD.Letra.Negrita, 72, verde, TextAnchor.MiddleCenter));
        EstiloWD.Texto(new Rect(0, alto * .30f - sube + 84, ancho, 30), detalleCobro,
            EstiloWD.Estilo(EstiloWD.Letra.Media, 22, texto, TextAnchor.MiddleCenter));
        GUI.matrix = anterior;
    }

    void OnGUI()
    {
        if (PausaJuego.Activa || Event.current.type != EventType.Repaint || IntroduccionCiudad.EnCinematica) return;
        GUI.depth = -50;   // la mesa de la timba tapa el HUD
        if (timbaAbierta) { DibujarTimba(); return; }
        if (cercaTimba) EstiloWD.Indicacion("F · Bajar al sótano del bar", 1f, -1f, 52f);   // encima de "E · Entrar" del bar
        if (cercaCarrera) EstiloWD.Indicacion("Y · Carrera ilegal · apuestas 500 €, ganas 1.500 €");
        // Pista discreta mientras conduces, abajo a la izquierda
        if (ConduccionCiudad.AlVolante && !taxiActivo && !carreraActiva && !AccionCampana.EnCombate && !cercaCarrera)
        {
            Matrix4x4 m = EstiloWD.EmpezarEscala();
            EstiloWD.Tecla(new Vector2(40, EstiloWD.AltoVirtual - 70), "J", "Hacer de taxi", .55f);
            GUI.matrix = m;
        }

        DibujarCobroTaxi();
        if (!taxiActivo && !carreraActiva) return;
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float ladoMapa = Mathf.Clamp(Screen.height * .27f, 130, 250);
        float x = (Screen.width - 24f - ladoMapa) / EstiloWD.Escala;
        float y = (24f + ladoMapa + 18f) / EstiloWD.Escala;
        float anchoPanel = ladoMapa / EstiloWD.Escala;
        if (taxiActivo)
        {
            EstiloWD.Rotulo(new Rect(x, y, anchoPanel, 22), "Taxi", EstiloWD.Ambar);
            if (clienteDentro)
            {
                float queda = limiteViaje - (Time.time - inicioViaje);
                Color color = EstiloWD.Papel;
                if (queda < 15f) color = EstiloWD.Ladrillo;
                EstiloWD.Rail(new Rect(x, y + 26, anchoPanel, 4), Mathf.Clamp01(queda / limiteViaje), color);
                string reloj = "Tarde";
                if (queda > 0) reloj = Mathf.FloorToInt(queda / 60) + ":" + Mathf.FloorToInt(queda % 60).ToString("00");
                int metros = Mathf.RoundToInt(Vector3.Distance(ConduccionCiudad.PosicionCoche, destino));
                EstiloWD.Texto(new Rect(x, y + 40, anchoPanel + 80, 26), "Al destino · " + reloj + " · " + metros + " m", EstiloWD.Estilo(EstiloWD.Letra.Media, 19, color));
            }
            EstiloWD.Texto(new Rect(x, y + 68, anchoPanel + 80, 50), mensajeTaxi, EstiloWD.Estilo(EstiloWD.Letra.Regular, 17, EstiloWD.PapelApagado));
            EstiloWD.Texto(new Rect(x, y + 118, anchoPanel + 60, 24), "Hoy · " + ganadoTaxi.ToString("N0", Euros) + " €   ·   J terminar",
                EstiloWD.Estilo(EstiloWD.Letra.Regular, 16, EstiloWD.PapelApagado));
        }
        else
        {
            float segundos = Time.time - inicioCarrera;
            if (segundos < 3f)
            {
                // Cuenta atrás grande en el centro
                string numero = (3 - Mathf.FloorToInt(segundos)).ToString();
                EstiloWD.Texto(new Rect(EstiloWD.AnchoVirtual * .5f - 100, EstiloWD.AltoVirtual * .3f, 200, 140), numero,
                    EstiloWD.Estilo(EstiloWD.Letra.Condensada, 120, EstiloWD.Papel, TextAnchor.MiddleCenter));
            }
            EstiloWD.Rotulo(new Rect(x, y, anchoPanel, 22), "Carrera ilegal", EstiloWD.Ladrillo);
            EstiloWD.Rail(new Rect(x, y + 26, anchoPanel, 4), (float)controlActual / Mathf.Max(1, rutaCarrera.Count - 1), EstiloWD.Papel);
            EstiloWD.Texto(new Rect(x, y + 40, anchoPanel + 60, 30), PuestoActual() + "º de 3", EstiloWD.Estilo(EstiloWD.Letra.Condensada, 28, EstiloWD.Papel));
        }
        GUI.matrix = anterior;
    }

    void DibujarTimba()
    {
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float ancho = EstiloWD.AnchoVirtual, alto = EstiloWD.AltoVirtual;
        // Tapete verde oscuro bajo una lámpara: el resto de la pantalla en penumbra
        EstiloWD.Plano(new Rect(0, 0, ancho, alto), new Color(0, 0, 0, .82f));
        Rect mesa = new Rect(ancho * .5f - 560, alto * .5f - 330, 1120, 660);
        EstiloWD.Plano(mesa, new Color(.07f, .2f, .14f));
        EstiloWD.Plano(new Rect(mesa.x, mesa.y, mesa.width, 2), new Color(.85f, .64f, .30f, .5f));
        EstiloWD.Plano(new Rect(mesa.x, mesa.yMax - 2, mesa.width, 2), new Color(.85f, .64f, .30f, .5f));
        EstiloWD.Rotulo(new Rect(mesa.x + 40, mesa.y + 28, 600, 24), "Trastienda del Bar El Cruce · Blackjack", EstiloWD.Ambar);

        DibujarMano("Banca", cartasBanca, mesa.x + 40, mesa.y + 80, manoEnCurso);
        DibujarMano("Tú", cartasJugador, mesa.x + 40, mesa.y + 330, false);

        float xd = mesa.x + 720;
        EstiloWD.Texto(new Rect(xd, mesa.y + 80, 360, 30), "Efectivo " + progreso.Efectivo.ToString("N0", Euros) + " €", EstiloWD.Estilo(EstiloWD.Letra.Media, 22, EstiloWD.Papel));
        if (!manoEnCurso)
        {
            EstiloWD.Texto(new Rect(xd, mesa.y + 130, 360, 26), "Apuesta", EstiloWD.Estilo(EstiloWD.Letra.Regular, 20, EstiloWD.PapelApagado));
            for (int i = 0; i < Apuestas.Length; i++)
            {
                Color color = EstiloWD.PapelApagado;
                if (i == apuestaElegida) color = EstiloWD.Ambar;
                EstiloWD.Texto(new Rect(xd, mesa.y + 162 + i * 36, 360, 30), (i + 1) + "   " + Apuestas[i] + " €", EstiloWD.Estilo(EstiloWD.Letra.Media, 24, color));
            }
        }
        else EstiloWD.Texto(new Rect(xd, mesa.y + 130, 360, 30), "En juego · " + apuestaEnJuego + " €", EstiloWD.Estilo(EstiloWD.Letra.Media, 22, EstiloWD.Ambar));

        if (!string.IsNullOrEmpty(resultadoMano))
            EstiloWD.Texto(new Rect(xd, mesa.y + 330, 380, 80), resultadoMano, EstiloWD.Estilo(EstiloWD.Letra.Condensada, 32, EstiloWD.Papel));

        float yTeclas = mesa.yMax - 60;
        // Tecla() devuelve lo que ocupa, así que vamos sumando para ponerlas en fila
        float xTecla = mesa.x + 40;
        if (manoEnCurso)
        {
            xTecla += EstiloWD.Tecla(new Vector2(xTecla, yTeclas), "H", "Pedir carta") + 40;
            EstiloWD.Tecla(new Vector2(xTecla, yTeclas), "P", "Plantarse");
        }
        else
        {
            xTecla += EstiloWD.Tecla(new Vector2(xTecla, yTeclas), "Espacio", "Repartir") + 40;
            xTecla += EstiloWD.Tecla(new Vector2(xTecla, yTeclas), "1-3", "Cambiar apuesta") + 40;
            EstiloWD.Tecla(new Vector2(xTecla, yTeclas), "Esc", "Levantarse");
        }
        GUI.matrix = anterior;
    }

    void DibujarMano(string quien, List<int> mano, float x, float y, bool ocultarSegunda)
    {
        string puntos = "";
        if (mano.Count > 0 && !ocultarSegunda) puntos = "  ·  " + Puntos(mano);
        EstiloWD.Texto(new Rect(x, y, 400, 28), quien + puntos, EstiloWD.Estilo(EstiloWD.Letra.Media, 22, EstiloWD.Papel));
        for (int i = 0; i < mano.Count; i++)
        {
            Rect carta = new Rect(x + i * 96, y + 40, 84, 120);
            EstiloWD.Plano(new Rect(carta.x + 4, carta.y + 5, carta.width, carta.height), new Color(0, 0, 0, .4f));
            if (ocultarSegunda && i == 1)
            {
                // Carta boca abajo
                EstiloWD.Plano(carta, new Color(.45f, .12f, .1f));
                EstiloWD.Plano(new Rect(carta.x + 8, carta.y + 8, carta.width - 16, carta.height - 16), new Color(.55f, .18f, .14f));
                continue;
            }
            EstiloWD.Plano(carta, new Color(.95f, .93f, .88f));
            // Palos alternos en rojo y negro, según la carta (así no hacen falta símbolos)
            Color tinta = new Color(.12f, .12f, .14f);
            if ((mano[i] + i) % 2 == 0) tinta = new Color(.72f, .16f, .14f);
            EstiloWD.Texto(new Rect(carta.x, carta.y + 26, carta.width, 70), NombreCarta(mano[i]),
                EstiloWD.Estilo(EstiloWD.Letra.Condensada, 54, tinta, TextAnchor.UpperCenter));
        }
    }
}
