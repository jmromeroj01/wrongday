using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Va en Managers. Controla todos los EdificioVisitable de la escena:
//  - Edificios "caminando": la puerta solo se abre si el jugador está pegado a ella y la mira;
//    al cruzar el umbral se pasa al interior (y al revés para salir).
//  - Edificios "con E": la E abre la puerta y, cuando está abierta, se entra.
//  - Ascensor de los bloques de pisos (E dentro de la cabina y se elige planta).
// Solo existe un interior a la vez: se construye al entrar y se borra al salir.
public class GestorEdificios : MonoBehaviour
{
    [SerializeField] CamaraPrimeraPersona jugador;

    [Header("Puertas para los interiores (Assets/Puertas/Prefabs)")]
    [SerializeField] GameObject puertaTienda;
    [SerializeField] GameObject puertaCasa;
    [SerializeField] GameObject puertaPisos;

    [Header("Catálogo de interiores (lo rellena Tools/Edificios/Preparar interiores)")]
    [SerializeField] GameObject[] mueblesInterior;
    [SerializeField] Material[] materialesInterior;

    [Header("Ajustes")]
    [Tooltip("Hay que estar así de cerca de la puerta (y mirándola) para que se abra sola")]
    [Range(.8f, 2.5f)] [SerializeField] float distanciaApertura = 1.3f;
    [Range(1.2f, 3f)] [SerializeField] float distanciaTecla = 2.1f;
    [Tooltip("Margen que se suma al radio del jugador para saber que ha cruzado el umbral")]
    [Range(.2f, 1f)] [SerializeField] float margenCruce = .45f;
    [Tooltip("Distancia a la que se encienden los objetos de un interior fijo (casa del protagonista)")]
    [Range(10f, 80f)] [SerializeField] float distanciaVisible = 35f;

    readonly List<EdificioVisitable> edificios = new List<EdificioVisitable>();
    readonly List<EdificioVisitable> conInteriorFijo = new List<EdificioVisitable>();
    readonly List<bool> fijoVisible = new List<bool>();
    float umbralCruce = .95f;
    float siguienteAmbiente;
    CharacterController controlador;
    Camera ojos;
    EdificioVisitable cerca, dentro, pendiente;
    float entrarEn, salirEn, esperaHasta, fundidoHasta, cierreExterior;
    EdificioVisitable edificioQueCerrar;
    int plantaActual;
    bool panelAscensor;
    float viajeHasta;
    int plantaDestino = -1;
    GUIStyle estilo;

    public static bool DentroDeEdificio { get; private set; }

    void Awake()
    {
        // Los interiores se amueblan con este catálogo
        if (mueblesInterior != null) Decorado.muebles = mueblesInterior;
        if (materialesInterior != null) Decorado.materiales = materialesInterior;
    }

    void Start()
    {
        if (jugador == null) jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
        if (jugador != null)
        {
            controlador = jugador.GetComponent<CharacterController>();
            ojos = jugador.cameraHolder.GetComponentInChildren<Camera>();
            // Se cruza el umbral cuando el centro del jugador está a menos de su radio (más un margen) de la puerta.
            // Así da igual lo que sobresalga el marco: el jugador siempre puede llegar.
            umbralCruce = controlador.radius + margenCruce;
        }
        foreach (EdificioVisitable e in FindObjectsByType<EdificioVisitable>(FindObjectsSortMode.None))
        {
            if (e.umbral == null) continue;
            edificios.Add(e);
            if (e.interiorFijo != null)
            {
                conInteriorFijo.Add(e);
                fijoVisible.Add(true);
            }
        }
    }

    public GameObject PuertaPara(TipoEdificio tipo)
    {
        if (tipo == TipoEdificio.Casa) return puertaCasa;
        if (tipo == TipoEdificio.Pisos) return puertaPisos;
        return puertaTienda;
    }

    void Update()
    {
        if (jugador == null || ojos == null) return;
        InterioresFijos();
        if (Time.time > siguienteAmbiente)
        {
            siguienteAmbiente = Time.time + .5f;
            if (dentro != null && dentro.interior != null) Ambiente(dentro.interior);
        }
        // Las puertas de la calle se cierran un momento después de pasar
        if (edificioQueCerrar != null && Time.time > cierreExterior)
        {
            edificioQueCerrar.AbrirPuertas(false);
            edificioQueCerrar = null;
        }
        if (panelAscensor)
        {
            TeclasAscensor();
            return;
        }
        ViajeDeAscensor();
        if (!PuedeInteractuar()) { cerca = null; return; }

        if (dentro != null)
        {
            // Si el juego ha movido al jugador lejos (fin de la jornada, cinemática...) se borra el interior
            if (Vector3.Distance(jugador.transform.position, dentro.interior.raiz.position) > 60f)
            {
                LimpiarInterior();
                return;
            }
            RevisarSalida();
            if (dentro != null) Ascensor();   // puede que acabe de salir
        }
        else
        {
            RevisarEntrada();
        }
    }

    bool PuedeInteractuar()
    {
        if (!jugador.enabled || jugador.EnEscenaDirigida || jugador.MovilEnUso || jugador.InventarioEnUso) return false;
        if (jugador.EnInteraccionMascara || PausaJuego.Activa || TransicionEscena.EnCurso) return false;
        if (ConduccionCiudad.AlVolante || Cursor.lockState != CursorLockMode.Locked) return false;
        return Time.time > esperaHasta;
    }

    // ───────────────────────────── Entrar ─────────────────────────────

    void RevisarEntrada()
    {
        // Edificio más cercano (solo se mira la distancia: es barato aunque haya muchos)
        cerca = null;
        float mejor = 3.5f;
        Vector3 pie = jugador.transform.position;
        foreach (EdificioVisitable e in edificios)
        {
            if (e == null || !e.isActiveAndEnabled) continue;
            Vector3 d = pie - e.umbral.position;
            if (Mathf.Abs(d.y) > 2.5f) continue;
            d.y = 0;
            if (d.magnitude < mejor)
            {
                mejor = d.magnitude;
                cerca = e;
            }
        }
        if (cerca == null) return;

        Vector3 local = cerca.umbral.InverseTransformPoint(pie);   // z = distancia hacia la calle, x = de lado
        bool delante = local.z > -.2f;
        bool mirando = Vector3.Dot(ojos.transform.forward, -cerca.Fuera) > .2f;
        float mitadHueco = cerca.puertas != null && cerca.puertas.Length > 1 ? 1.1f : .6f;

        if (cerca.entrarCaminando)
        {
            float distancia = new Vector2(local.x, local.z).magnitude;
            if (delante && mirando && distancia < distanciaApertura) cerca.AbrirPuertas(true);
            else if (distancia > distanciaApertura + 1.4f) cerca.AbrirPuertas(false);
            // Cruzar el umbral con la puerta abierta = entrar
            if (cerca.Apertura() > .55f && local.z < umbralCruce && Mathf.Abs(local.x) < mitadHueco && mirando)
                Entrar(cerca);
            cerca = null;   // no hay cartel de "pulsa E"
            return;
        }

        // Entrada con E: primero se abre la puerta y al momento se entra
        if (!delante || !mirando || local.magnitude > distanciaTecla)
        {
            if (local.magnitude > distanciaTecla + 1.5f) cerca.AbrirPuertas(false);
            cerca = null;
            return;
        }
        if (pendiente == null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            cerca.AbrirPuertas(true);
            pendiente = cerca;
            entrarEn = Time.time + .45f;
        }
        if (pendiente != null && Time.time > entrarEn)
        {
            EdificioVisitable destino = pendiente;
            pendiente = null;
            Entrar(destino);
        }
    }

    void Entrar(EdificioVisitable edificio)
    {
        if (dentro != null) LimpiarInterior();
        Ocupar(edificio);
        Mover(edificio.interior.PuntoDeEntrada(), edificio.interior.GiroHaciaDentro());
        // La puerta de la calle se cierra detrás del jugador
        edificioQueCerrar = edificio;
        cierreExterior = Time.time + .3f;
        esperaHasta = Time.time + .6f;
        fundidoHasta = Time.unscaledTime + .35f;
        cerca = null;
    }

    // Prepara el interior del edificio (lo construye, o usa el que ya está en la escena) y lo marca como ocupado
    void Ocupar(EdificioVisitable edificio)
    {
        if (edificio.interiorFijo != null) edificio.interior = InteriorEdificio.DesdeEscena(edificio);
        else edificio.interior = InteriorEdificio.Construir(edificio, this);
        dentro = edificio;
        DentroDeEdificio = true;
        plantaActual = 0;
        MostrarPlanta(0);
        Ambiente(edificio.interior);
    }

    // ───────────────────────────── Interiores fijos (casa del protagonista) ─────────────────────────────

    // Los objetos de la casa solo se dibujan cuando el jugador está cerca (las colisiones siguen siempre activas,
    // así el jugador nunca se cae aunque llegue de golpe, por ejemplo al despertarse).
    // Si el jugador aparece dentro sin pasar por la puerta (dormir, cargar partida), se toma como que ha entrado.
    void InterioresFijos()
    {
        for (int i = 0; i < conInteriorFijo.Count; i++)
        {
            EdificioVisitable e = conInteriorFijo[i];
            Transform interior = e.interiorFijo;
            if (interior == null) continue;
            Vector3 local = interior.InverseTransformPoint(jugador.transform.position);
            bool cerca = Vector3.Distance(jugador.transform.position, interior.position) < distanciaVisible;
            bool estaDentro = local.y > -1f && local.y < 8f && local.z > 0f && local.z < 14f && Mathf.Abs(local.x) < 20f;
            if (cerca != fijoVisible[i])
            {
                fijoVisible[i] = cerca;
                foreach (Renderer r in interior.GetComponentsInChildren<Renderer>(true)) r.enabled = cerca;
                foreach (Light l in interior.GetComponentsInChildren<Light>(true)) l.enabled = cerca;
            }
            if (estaDentro && dentro == null && !TransicionEscena.EnCurso) Ocupar(e);
        }
    }

    // ───────────────────────────── Día y noche ─────────────────────────────

    // De día entra luz por las ventanas y las lámparas se notan menos; de noche las ventanas se ven oscuras
    // y las lámparas dan una luz más cálida e intensa.
    void Ambiente(InteriorEdificio interior)
    {
        float dia = 1f;
        if (Progreso.Existe)
        {
            System.DateTime ahora = Progreso.Instancia.FechaMundo;
            float hora = ahora.Hour + ahora.Minute / 60f;
            if (hora < 6f || hora > 21.5f) dia = 0f;
            else if (hora < 8.5f) dia = (hora - 6f) / 2.5f;
            else if (hora > 19f) dia = 1f - (hora - 19f) / 2.5f;
        }
        if (interior.ventanas != null)
        {
            Color noche = new Color(.05f, .07f, .14f), diaClaro = new Color(.62f, .78f, .92f);
            Color color = Color.Lerp(noche, diaClaro, dia);
            interior.ventanas.color = color;
            interior.ventanas.SetColor("_EmissionColor", color * Mathf.Lerp(.4f, 1.4f, dia));
        }
        for (int i = 0; i < interior.luces.Count; i++)
        {
            if (interior.luces[i] == null) continue;
            interior.luces[i].intensity = interior.intensidades[i] * Mathf.Lerp(1.15f, .7f, dia);
        }
    }

    // ───────────────────────────── Salir ─────────────────────────────

    void RevisarSalida()
    {
        InteriorEdificio interior = dentro.interior;
        if (plantaActual != 0) { cerca = null; return; }
        Vector3 local = interior.raiz.InverseTransformPoint(jugador.transform.position);   // z = hacia dentro
        if (Mathf.Abs(local.y) > 2.5f) return;
        bool mirandoFuera = Vector3.Dot(ojos.transform.forward, -interior.raiz.forward) > .2f;
        float distancia = new Vector2(local.x, local.z).magnitude;
        float mitadHueco = interior.anchoHueco * .5f;

        if (dentro.entrarCaminando)
        {
            if (mirandoFuera && distancia < distanciaApertura) AbrirSalida(true);
            else if (distancia > distanciaApertura + 1.4f) AbrirSalida(false);
            if (AperturaSalida() > .55f && local.z < umbralCruce && Mathf.Abs(local.x) < mitadHueco && mirandoFuera)
                Salir();
            cerca = null;
            return;
        }

        cerca = mirandoFuera && distancia < distanciaTecla ? dentro : null;
        if (cerca != null && salirEn <= 0f && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            AbrirSalida(true);
            salirEn = Time.time + .45f;
        }
        if (salirEn > 0f && Time.time > salirEn)
        {
            salirEn = 0f;
            Salir();
        }
    }

    void Salir()
    {
        EdificioVisitable edificio = dentro;
        Vector3 fuera = edificio.umbral.position + edificio.Fuera * 1.3f + Vector3.up * 1.05f;
        float giro = Quaternion.LookRotation(edificio.Fuera).eulerAngles.y;
        LimpiarInterior();
        Mover(fuera, giro);
        // Se ve la puerta de la calle abrirse y cerrarse al salir
        edificio.AbrirPuertas(true);
        edificioQueCerrar = edificio;
        cierreExterior = Time.time + 1.4f;
        esperaHasta = Time.time + .6f;
        fundidoHasta = Time.unscaledTime + .35f;
    }

    void LimpiarInterior()
    {
        if (dentro != null && dentro.interior != null)
        {
            dentro.interior.Destruir();
            dentro.interior = null;
        }
        dentro = null;
        DentroDeEdificio = false;
        panelAscensor = false;
        plantaDestino = -1;
        cerca = null;
    }

    void AbrirSalida(bool abrir)
    {
        foreach (PuertaInteractiva puerta in dentro.interior.puertasSalida)
        {
            if (abrir) puerta.Abrir();
            else puerta.Cerrar();
        }
    }

    float AperturaSalida()
    {
        float mayor = 0f;
        foreach (PuertaInteractiva puerta in dentro.interior.puertasSalida)
            mayor = Mathf.Max(mayor, puerta.Apertura);
        return mayor;
    }

    void Mover(Vector3 posicion, float giro)
    {
        controlador.enabled = false;
        jugador.transform.position = posicion;
        jugador.AjustarVistaLocal(giro, 0);
        controlador.enabled = true;
    }

    // ───────────────────────────── Ascensor ─────────────────────────────

    bool EnCabina()
    {
        InteriorEdificio interior = dentro.interior;
        Vector3 local = interior.raiz.InverseTransformPoint(jugador.transform.position);
        local.y -= plantaActual * InteriorEdificio.AltoPlanta;
        return Mathf.Abs(local.x - interior.cabina.x) < .9f && Mathf.Abs(local.z - interior.cabina.z) < .9f && Mathf.Abs(local.y - 1f) < 1.5f;
    }

    void Ascensor()
    {
        InteriorEdificio interior = dentro.interior;
        if (!interior.tieneAscensor) return;

        // Puertas correderas: abiertas si el jugador está delante o dentro y no se está viajando
        Vector3 local = interior.raiz.InverseTransformPoint(jugador.transform.position);
        local.y -= plantaActual * InteriorEdificio.AltoPlanta;
        bool delante = Mathf.Abs(local.x - interior.cabina.x) < 1.4f && local.z > interior.cabina.z - 3f;
        MoverPuertasAscensor(plantaActual, delante && plantaDestino < 0);

        if (EnCabina() && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            panelAscensor = true;
            jugador.BloquearParaInventario(true);
            jugador.SetCursor(false);
        }
    }

    void MoverPuertasAscensor(int planta, bool abrir)
    {
        InteriorEdificio interior = dentro.interior;
        for (int h = 0; h < 2; h++)
        {
            Transform hoja = interior.puertasAscensor[planta * 2 + h];
            if (hoja == null) continue;
            float lado = h == 0 ? -1f : 1f;
            float x = interior.cabina.x + lado * (abrir ? 1.05f : .35f);
            Vector3 p = hoja.localPosition;
            p.x = Mathf.MoveTowards(p.x, x, Time.deltaTime * 1.6f);
            hoja.localPosition = p;
        }
    }

    void TeclasAscensor()
    {
        var teclado = Keyboard.current;
        if (teclado == null) return;
        if (teclado.escapeKey.wasPressedThisFrame) CerrarPanel();
        for (int p = 0; p < dentro.interior.plantas.Length && p < 9; p++)
            if (teclado[(Key)((int)Key.Digit0 + p)].wasPressedThisFrame) ElegirPlanta(p);
    }

    void ElegirPlanta(int planta)
    {
        CerrarPanel();
        if (planta == plantaActual) return;
        plantaDestino = planta;
        viajeHasta = Time.time + .9f + Mathf.Abs(planta - plantaActual) * .45f;
    }

    void CerrarPanel()
    {
        panelAscensor = false;
        jugador.BloquearParaInventario(false);
        jugador.SetCursor(true);
    }

    // Se cierran las puertas, se espera un poco y el jugador aparece en la otra planta
    void ViajeDeAscensor()
    {
        if (dentro == null || plantaDestino < 0) return;
        MoverPuertasAscensor(plantaActual, false);
        if (Time.time < viajeHasta) return;
        float subir = (plantaDestino - plantaActual) * InteriorEdificio.AltoPlanta;
        Vector3 destino = jugador.transform.position + Vector3.up * subir;
        float giro = jugador.transform.eulerAngles.y;
        plantaActual = plantaDestino;
        plantaDestino = -1;
        MostrarPlanta(plantaActual);
        controlador.enabled = false;
        jugador.transform.position = destino;
        controlador.enabled = true;
        // Las puertas de la planta nueva empiezan cerradas y se abren solas
        MoverPuertasAscensorAlInstante(plantaActual);
        fundidoHasta = Time.unscaledTime + .25f;
    }

    void MoverPuertasAscensorAlInstante(int planta)
    {
        InteriorEdificio interior = dentro.interior;
        for (int h = 0; h < 2; h++)
        {
            Transform hoja = interior.puertasAscensor[planta * 2 + h];
            Vector3 p = hoja.localPosition;
            p.x = interior.cabina.x + (h == 0 ? -.35f : .35f);
            hoja.localPosition = p;
        }
    }

    // Solo se dibuja la planta en la que está el jugador (en las casas, las dos por la escalera)
    void MostrarPlanta(int planta)
    {
        InteriorEdificio interior = dentro.interior;
        for (int p = 0; p < interior.plantas.Length; p++)
        {
            bool ver = p == planta || interior.escalera;
            interior.plantas[p].gameObject.SetActive(ver);
        }
    }

    // ───────────────────────────── Pantalla ─────────────────────────────

    void OnGUI()
    {
        if (Time.unscaledTime < fundidoHasta && Event.current.type == EventType.Repaint)
        {
            Color antes = GUI.color;
            GUI.color = new Color(0, 0, 0, Mathf.Clamp01((fundidoHasta - Time.unscaledTime) / .35f));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = antes;
        }
        if (PausaJuego.Activa) return;
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label);
            estilo.fontSize = 15;
            estilo.alignment = TextAnchor.MiddleCenter;
        }

        if (panelAscensor)
        {
            PanelAscensor();
            return;
        }
        string texto = null;
        if (dentro != null && dentro.interior != null && dentro.interior.tieneAscensor && plantaDestino < 0 && EnCabina())
            texto = "E   Ascensor";
        else if (cerca != null && dentro == null) texto = "E   Entrar · " + cerca.nombre;
        else if (cerca != null && dentro != null) texto = "E   Salir a la calle";
        if (texto == null) return;
        Rect caja = new Rect(Screen.width * .5f - 165, Screen.height * .68f, 330, 34);
        GUI.Box(caja, GUIContent.none);
        GUI.Label(caja, texto, estilo);
    }

    void PanelAscensor()
    {
        int total = dentro.interior.plantas.Length;
        float alto = 70 + total * 38;
        GUILayout.BeginArea(new Rect(Screen.width * .5f - 130, Screen.height * .5f - alto * .5f, 260, alto), GUI.skin.box);
        GUILayout.Label("Ascensor · " + dentro.nombre, estilo);
        for (int p = total - 1; p >= 0; p--)
        {
            string nombre = p == 0 ? "0   Planta baja" : p + "   Planta " + p;
            if (p == plantaActual) nombre += "   (aquí)";
            if (GUILayout.Button(nombre, GUILayout.Height(32))) ElegirPlanta(p);
        }
        if (GUILayout.Button("Cerrar · Esc", GUILayout.Height(26))) CerrarPanel();
        GUILayout.EndArea();
    }
}
