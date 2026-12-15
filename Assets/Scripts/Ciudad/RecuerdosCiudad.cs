using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Dos cosas que dan ganas de explorar y de volver a jugar:
//  · DIBUJOS: diez dibujos de tu hijo repartidos por la ciudad. Al cogerlos los ves en grande con un recuerdo.
//  · LOGROS: se comprueban solos cada pocos segundos. Se guardan en la partida y también para siempre
//    (PlayerPrefs), así en la pantalla final ves los de esta partida y los de todas.
public class RecuerdosCiudad : MonoBehaviour
{
    // ───────────────────────────── Dibujos ─────────────────────────────

    // Dónde está cada dibujo (junto a sitios que el jugador visita: su casa, locales, la campaña…)
    static readonly Vector3[] SitiosDibujos =
    {
        new Vector3(194f, 0, 276.5f),    // tu casa
        new Vector3(46.2f, 0, 54f),      // Bar El Cruce
        new Vector3(90.6f, 0, 114f),     // Café del Norte
        new Vector3(326f, 0, 40.8f),     // Taller La Nave
        new Vector3(219f, 0, 90f),       // gasolinera
        new Vector3(196.8f, 0, 6.5f),    // hospital
        new Vector3(284.5f, 0, 178f),    // comisaría
        new Vector3(28.7f, 0, 65.9f),    // estación
        new Vector3(-142f, 0, 56f),      // junto a la mansión
        new Vector3(366f, 0, -96f),      // aparcamiento sur
    };

    static readonly string[] Recuerdos =
    {
        "«Mi familia». Estáis los cuatro delante de una casa que no se parece a la vuestra. Os ha pintado a todos sonriendo.",
        "«Papá conduce». El coche oficial, enorme, y tú dentro. Siempre decía que tenías el mejor trabajo del mundo.",
        "«Gooool». El partido del barrio de la primavera pasada. Metió un gol y no paró de hablar de ello en una semana.",
        "«Quiero un perro». Te lo pidió en cada cumpleaños. Siempre le decías que el año que viene.",
        "«Buenas noches papá». Lo dejó en tu almohada una noche que llegaste tarde de un turno.",
        "«El verano». La playa del año pasado. El único viaje en el que no sonó el teléfono del trabajo.",
        "«Mi ciudad». Ha pintado los edificios de todos los colores. Así la veía él.",
        "«Mamá». Con flores alrededor y un corazón al lado. Lo pintó para su cumpleaños.",
        "«7 años». La tarta de su último cumpleaños. Te perdiste la mitad de la fiesta por una cena del presidente.",
        "«Vuelve pronto». Tú yéndote a trabajar, él diciendo adiós con la mano. Esta vez el que vuelve eres tú.",
    };

    public const int TotalDibujos = 10;
    readonly GameObject[] objetosDibujo = new GameObject[TotalDibujos];
    readonly Texture2D[] texturas = new Texture2D[TotalDibujos];
    int dibujoAbierto = -1;
    public static bool DibujoAbierto { get; private set; }
    float abiertoDesde;
    CamaraPrimeraPersona jugador;
    bool creados;

    public static int DibujosEncontrados()
    {
        if (!Progreso.Existe) return 0;
        int total = 0;
        for (int i = 0; i < TotalDibujos; i++) if (Progreso.Instancia.Flag("dibujo_" + i)) total++;
        return total;
    }

    void CrearDibujos()
    {
        creados = true;
        // Desde Resources: con Shader.Find, en el .exe no se encontraba y los dibujos no aparecían
        Material sinLuz = Resources.Load<Material>("Locales/BaseUnlit");
        for (int i = 0; i < TotalDibujos; i++)
        {
            texturas[i] = Resources.Load<Texture2D>("Coleccionables/dibujo_" + i);
            if (Progreso.Instancia.Flag("dibujo_" + i) || texturas[i] == null || sinLuz == null) continue;
            Vector3 sitio = SitiosDibujos[i];
            RaycastHit suelo;
            // Desde poca altura, para no quedarse en un tejado o una marquesina
            if (Physics.Raycast(sitio + Vector3.up * 2.5f, Vector3.down, out suelo, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                sitio.y = suelo.point.y;

            GameObject raiz = new GameObject("Dibujo de tu hijo " + (i + 1));
            raiz.transform.position = sitio + Vector3.up * 1f;
            // La hoja tiene dos caras (un quad mirando a cada lado) para verse desde cualquier sitio
            for (int cara = 0; cara < 2; cara++)
            {
                GameObject hoja = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(hoja.GetComponent<Collider>());
                hoja.transform.SetParent(raiz.transform, false);
                hoja.transform.localScale = new Vector3(.56f, .42f, 1f);
                hoja.transform.localRotation = Quaternion.Euler(0, cara * 180f, 0);
                Material material = new Material(sinLuz);
                material.SetTexture("_BaseMap", texturas[i]);
                hoja.GetComponent<Renderer>().material = material;
            }
            // Una luz cálida pequeña para que se encuentre también de noche
            Light luz = new GameObject("Brillo").AddComponent<Light>();
            luz.transform.SetParent(raiz.transform, false);
            luz.range = 2.5f;
            luz.intensity = 1.2f;
            luz.color = new Color(1f, .85f, .6f);
            objetosDibujo[i] = raiz;
        }
    }

    void ActualizarDibujos()
    {
        if (dibujoAbierto >= 0)
        {
            Keyboard k = Keyboard.current;
            if (k != null && Time.unscaledTime - abiertoDesde > .5f && (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
                CerrarDibujo();
            return;
        }
        for (int i = 0; i < TotalDibujos; i++)
        {
            GameObject d = objetosDibujo[i];
            if (d == null) continue;
            // Gira despacio y sube y baja un poco
            d.transform.Rotate(0, 35f * Time.deltaTime, 0);
            float distancia = Vector3.Distance(jugador.transform.position, d.transform.position - Vector3.up);
            if (distancia < 2.2f && !ConduccionCiudad.AlVolante)
            {
                cercaDe = i;
                Keyboard k = Keyboard.current;
                if (k != null && k.eKey.wasPressedThisFrame) AbrirDibujo(i);
            }
        }
    }

    int cercaDe = -1;

    void AbrirDibujo(int i)
    {
        Progreso.Instancia.PonerFlag("dibujo_" + i, true);
        Progreso.Instancia.Guardar();
        Destroy(objetosDibujo[i]);
        objetosDibujo[i] = null;
        dibujoAbierto = i;
        abiertoDesde = Time.unscaledTime;
        jugador.FijarEscenaDirigida(true);
    }

    void CerrarDibujo()
    {
        dibujoAbierto = -1;
        jugador.FijarEscenaDirigida(false);
        int encontrados = DibujosEncontrados();
        if (encontrados == TotalDibujos) GestorDialogo.Instancia.Aviso("Tienes todos sus dibujos. Te esperan en casa.");
        else GestorDialogo.Instancia.Aviso("Dibujos de tu hijo · " + encontrados + " de " + TotalDibujos);
    }

    // ───────────────────────────── Logros ─────────────────────────────

    static readonly string[,] Logros =
    {
        // id, título, cómo se consigue
        { "primer_sueldo", "Primer sueldo", "Termina un trabajo legal" },
        { "taxista", "Taxista de barrio", "Haz cinco carreras de taxi" },
        { "asfalto", "Rey del asfalto", "Gana tres carreras ilegales" },
        { "timba", "La casa no siempre gana", "Gana 1.000 € en la timba del bar" },
        { "apuesta", "Ojo de entrenador", "Gana una apuesta en la pachanga" },
        { "buen_vecino", "Buen vecino", "Ayuda a cinco ciudadanos" },
        { "hilo_rojo", "Hilo rojo", "Une dos pistas en el tablero" },
        { "detective", "Detective", "Saca todas las conclusiones del tablero" },
        { "sombra", "Como una sombra", "Termina una infiltración en la mansión sin que te descubran" },
        { "superviviente", "Superviviente", "Gana tres tiroteos" },
        { "al_volante", "Al volante", "Gana dos persecuciones" },
        { "recuerdo", "Un recuerdo", "Encuentra un dibujo de tu hijo" },
        { "coleccion", "Te esperan en casa", "Encuentra los diez dibujos" },
        { "manos_limpias", "Manos limpias", "Llega a 90 de ética" },
        { "objetivo", "Cien mil", "Reúne los 100.000 €" },
        { "contra_todo", "Contra todo pronóstico", "Consigue el final secreto" },
    };
    const string ClaveLogros = "wrongday_logros";
    readonly Queue<int> logrosPorAnunciar = new Queue<int>();
    int logroEnPantalla = -1;
    float logroDesde;
    float siguienteRevision;

    public static int TotalLogros { get { return Logros.GetLength(0); } }

    public static int LogrosDeLaPartida()
    {
        if (!Progreso.Existe) return 0;
        int total = 0;
        for (int i = 0; i < TotalLogros; i++) if (Progreso.Instancia.Flag("logro_" + Logros[i, 0])) total++;
        return total;
    }

    public static int LogrosDeSiempre()
    {
        string guardados = PlayerPrefs.GetString(ClaveLogros, "");
        int total = 0;
        for (int i = 0; i < TotalLogros; i++) if (guardados.Contains("|" + Logros[i, 0] + "|")) total++;
        return total;
    }

    // Para el menú de pausa: título, descripción y si está conseguido
    public static void DatosLogro(int i, out string titulo, out string descripcion, out bool conseguido)
    {
        titulo = Logros[i, 1];
        descripcion = Logros[i, 2];
        conseguido = PlayerPrefs.GetString(ClaveLogros, "").Contains("|" + Logros[i, 0] + "|");
    }

    bool Cumple(int i)
    {
        Progreso p = Progreso.Instancia;
        switch (Logros[i, 0])
        {
            case "primer_sueldo": return p.Contador("trabajos_legales") >= 1;
            case "taxista": return p.Contador("carreras_taxi") >= 5;
            case "asfalto": return p.Contador("carreras_ganadas") >= 3;
            case "timba": return p.Contador("timba_ganado") >= 1000;
            case "apuesta": return p.Contador("apuestas_ganadas") >= 1;
            case "buen_vecino": return p.Contador("ciudadanos_ayudados") >= 5;
            case "hilo_rojo": return Movil.DeduccionesHechas() >= 1;
            case "detective": return Movil.DeduccionesHechas() >= Movil.DeduccionesTotales;
            case "sombra": return p.Contador("sigilo_limpio") >= 1;
            case "superviviente": return p.Contador("tiroteos_ganados") >= 3;
            case "al_volante": return p.Contador("persecuciones_ganadas") >= 2;
            case "recuerdo": return DibujosEncontrados() >= 1;
            case "coleccion": return DibujosEncontrados() >= TotalDibujos;
            case "manos_limpias": return FinalHistoria.Etica(p) >= 90;
            case "objetivo": return p.Efectivo + p.Banco >= p.ObjetivoEconomico;
            case "contra_todo": return FinalHistoria.SecretoCompletado(p);
        }
        return false;
    }

    void RevisarLogros()
    {
        Progreso p = Progreso.Instancia;
        string guardados = PlayerPrefs.GetString(ClaveLogros, "|");
        bool cambio = false;
        for (int i = 0; i < TotalLogros; i++)
        {
            string flag = "logro_" + Logros[i, 0];
            if (p.Flag(flag) || !Cumple(i)) continue;
            p.PonerFlag(flag, true);
            logrosPorAnunciar.Enqueue(i);
            if (!guardados.Contains("|" + Logros[i, 0] + "|"))
            {
                guardados += Logros[i, 0] + "|";
                cambio = true;
            }
        }
        if (cambio && !Progreso.EnPruebaDeEditor)   // en las pruebas del editor no se guardan logros
        {
            PlayerPrefs.SetString(ClaveLogros, guardados);
            PlayerPrefs.Save();
        }
    }

    // ───────────────────────────── Unity ─────────────────────────────

    void Update()
    {
        if (!Progreso.Existe) return;
        if (jugador == null)
        {
            jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
            if (jugador == null) return;
        }
        if (!creados) CrearDibujos();
        cercaDe = -1;
        DibujoAbierto = dibujoAbierto >= 0;
        if (!PausaJuego.Activa && !IntroduccionCiudad.EnCinematica && !CampanaSecreta.EnEscena) ActualizarDibujos();
        if (Time.unscaledTime >= siguienteRevision)
        {
            siguienteRevision = Time.unscaledTime + 2f;
            RevisarLogros();
        }
        if (logroEnPantalla < 0 && logrosPorAnunciar.Count > 0 && !IntroduccionCiudad.EnCinematica)
        {
            logroEnPantalla = logrosPorAnunciar.Dequeue();
            logroDesde = Time.unscaledTime;
        }
        if (logroEnPantalla >= 0 && Time.unscaledTime - logroDesde > 4.5f) logroEnPantalla = -1;
    }

    void OnGUI()
    {
        if (PausaJuego.Activa || Event.current.type != EventType.Repaint) return;
        GUI.depth = -50;   // por encima del HUD y del minimapa
        Matrix4x4 anterior = EstiloWD.EmpezarEscala();
        float ancho = EstiloWD.AnchoVirtual, alto = EstiloWD.AltoVirtual;

        if (dibujoAbierto >= 0)
        {
            // El dibujo en grande, como una hoja de verdad, y debajo el recuerdo
            EstiloWD.Plano(new Rect(0, 0, ancho, alto), new Color(0, 0, 0, .72f));
            float hojaAncho = 768, hojaAlto = 576;
            Rect hoja = new Rect(ancho * .5f - hojaAncho * .5f, alto * .40f - hojaAlto * .5f, hojaAncho, hojaAlto);
            EstiloWD.Plano(new Rect(hoja.x + 10, hoja.y + 12, hoja.width, hoja.height), new Color(0, 0, 0, .4f));
            if (texturas[dibujoAbierto] != null) GUI.DrawTexture(hoja, texturas[dibujoAbierto]);
            EstiloWD.Rotulo(new Rect(hoja.x, hoja.yMax + 24, 600, 24),
                "Dibujo de tu hijo · " + DibujosEncontrados() + " de " + TotalDibujos, EstiloWD.Ambar);
            EstiloWD.Texto(new Rect(hoja.x, hoja.yMax + 52, hojaAncho, 90), Recuerdos[dibujoAbierto],
                EstiloWD.Estilo(EstiloWD.Letra.Regular, 24, EstiloWD.Papel));
            EstiloWD.Tecla(new Vector2(hoja.x, hoja.yMax + 150), "E", "Guardar el dibujo");
            GUI.matrix = anterior;
            return;
        }

        if (logroEnPantalla >= 0)
        {
            // Aparece arriba en el centro y se va sola
            float t = Time.unscaledTime - logroDesde;
            float alfa = Mathf.Clamp01(t / .3f) * Mathf.Clamp01((4.5f - t) / .5f);
            float x = ancho * .5f - 230;
            float y = 118 + (1 - Mathf.Clamp01(t / .3f)) * 12;   // bajo el objetivo de la misión
            EstiloWD.SombraDesdeAbajo(new Rect(x - 60, y - 30, 580, 140), .5f * alfa);
            EstiloWD.Texto(new Rect(x, y, 460, 24), "LOGRO", EstiloWD.Estilo(EstiloWD.Letra.Condensada, 18, new Color(EstiloWD.Ambar.r, EstiloWD.Ambar.g, EstiloWD.Ambar.b, alfa), TextAnchor.UpperCenter));
            EstiloWD.Texto(new Rect(x, y + 22, 460, 40), Logros[logroEnPantalla, 1], EstiloWD.Estilo(EstiloWD.Letra.Condensada, 34, new Color(EstiloWD.Papel.r, EstiloWD.Papel.g, EstiloWD.Papel.b, alfa), TextAnchor.UpperCenter));
            EstiloWD.Texto(new Rect(x, y + 64, 460, 26), Logros[logroEnPantalla, 2], EstiloWD.Estilo(EstiloWD.Letra.Regular, 19, new Color(EstiloWD.Papel.r, EstiloWD.Papel.g, EstiloWD.Papel.b, .6f * alfa), TextAnchor.UpperCenter));
        }
        GUI.matrix = anterior;

        if (cercaDe >= 0) EstiloWD.Indicacion("E · Coger el dibujo");
    }
}
