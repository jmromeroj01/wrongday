using UnityEngine;
using UnityEngine.SceneManagement;

// Punto de la misión en el mundo, al estilo de los GTA antiguos (Vice City): un cilindro de luz tenue
// que late en el suelo del objetivo y un haz alto que se ve desde lejos. Encima, en pantalla, la distancia;
// y si el objetivo queda fuera de la vista, una marca en el borde de la pantalla que indica hacia dónde ir.
// El objetivo es el destino marcado en la ruta (RutaCiudad) o, si no hay, el de la misión elegida en el móvil.
public class MarcadorObjetivo : MonoBehaviour
{
    static MarcadorObjetivo instancia;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var g = new GameObject("Marcador de objetivo");
        DontDestroyOnLoad(g);
        instancia = g.AddComponent<MarcadorObjetivo>();
    }

    static readonly Color ColorMarca = new Color(1f, .78f, .25f);   // ámbar, como el resto del HUD
    Transform raiz;
    Material anillo, haz;
    bool hayObjetivo;
    Vector3 objetivo;
    float siguienteBusqueda;
    GUIStyle estilo;

    void Start()
    {
        raiz = new GameObject("Marca").transform;
        raiz.SetParent(transform, false);
        // Sprites/Default: transparente y sin luces, funciona en URP y siempre se incluye en la build
        Shader sombreado = Shader.Find("Sprites/Default");
        anillo = new Material(sombreado);
        haz = new Material(sombreado);
        Pieza("Cilindro", new Vector3(0, .8f, 0), new Vector3(2.4f, .8f, 2.4f), anillo);
        Pieza("Haz", new Vector3(0, 30f, 0), new Vector3(.35f, 30f, .35f), haz);
        raiz.gameObject.SetActive(false);
    }

    void Pieza(string nombre, Vector3 centro, Vector3 escala, Material material)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = nombre;
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(raiz, false);
        g.transform.localPosition = centro;
        g.transform.localScale = escala;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static Camera Vista()
    {
        Camera c = ConduccionCiudad.CamaraConductor;
        return c != null ? c : Camera.main;
    }

    static bool Oculto()
    {
        return SceneManager.GetActiveScene().path != TransicionEscena.Partida || PausaJuego.Activa
            || CampanaSecreta.EnEscena || ActividadesCiudad.TapaElHud;
    }

    void Update()
    {
        if (raiz == null) return;
        if (Time.unscaledTime >= siguienteBusqueda)
        {
            siguienteBusqueda = Time.unscaledTime + .5f;
            hayObjetivo = RutaCiudad.Destino(out objetivo) || Movil.ObjetivoActual(out objetivo);
        }
        Camera vista = Vista();
        // (dentro de los edificios, que están bajo el mapa, no se enseña)
        bool ver = hayObjetivo && !Oculto() && vista != null && vista.transform.position.y > -10f;
        float distancia = ver ? Vector3.Distance(Plano(vista.transform.position), Plano(objetivo)) : 0f;
        if (ver && distancia < 2.5f) ver = false;   // ya estás encima
        raiz.gameObject.SetActive(ver);
        if (!ver) return;

        Vector3 suelo = objetivo;
        if (Physics.Raycast(objetivo + Vector3.up * 3f, Vector3.down, out RaycastHit golpe, 8f, ~0, QueryTriggerInteraction.Ignore))
            suelo.y = golpe.point.y;
        raiz.position = suelo;
        // Late suave; el haz se ve más cuanto más lejos estás (de cerca casi desaparece)
        float latido = .5f + .5f * Mathf.Sin(Time.time * 3.2f);
        Color c = ColorMarca;
        c.a = Mathf.Lerp(.16f, .34f, latido);
        anillo.color = c;
        c.a = Mathf.Clamp01((distancia - 12f) / 60f) * Mathf.Lerp(.18f, .3f, latido);
        haz.color = c;
    }

    static Vector3 Plano(Vector3 v) { v.y = 0; return v; }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || raiz == null || !raiz.gameObject.activeSelf) return;
        Camera vista = Vista();
        if (vista == null) return;
        if (estilo == null)
            estilo = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        float escala = Screen.height / 1080f;
        estilo.fontSize = Mathf.RoundToInt(20 * escala);

        float distancia = Vector3.Distance(Plano(vista.transform.position), Plano(objetivo));
        string texto = distancia >= 1000f ? (distancia / 1000f).ToString("0.0") + " km" : Mathf.RoundToInt(distancia) + " m";
        Vector3 v = vista.WorldToViewportPoint(raiz.position + Vector3.up * 2.4f);
        bool delante = v.z > 0;
        bool dentro = delante && v.x > .03f && v.x < .97f && v.y > .05f && v.y < .95f;
        Vector2 punto;
        string marca;
        if (dentro)
        {
            punto = new Vector2(v.x * Screen.width, (1f - v.y) * Screen.height);
            marca = "▼";
        }
        else
        {
            // Fuera de la vista: se pega al borde de la pantalla en la dirección del objetivo
            Vector2 dir = new Vector2(v.x - .5f, v.y - .5f);
            if (!delante) dir = -dir;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector2.down;
            float k = .44f / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
            dir *= k;
            punto = new Vector2((.5f + dir.x) * Screen.width, (1f - (.5f + dir.y)) * Screen.height);
            marca = Mathf.Abs(dir.x) > Mathf.Abs(dir.y) ? (dir.x > 0 ? "►" : "◄") : (dir.y > 0 ? "▲" : "▼");
        }
        float ancho = 140 * escala, alto = 28 * escala;
        Rect zonaMarca = new Rect(punto.x - ancho * .5f, punto.y - alto * 1.6f, ancho, alto);
        Rect zonaTexto = new Rect(punto.x - ancho * .5f, punto.y - alto * .6f, ancho, alto);
        Sombra(zonaMarca, marca);
        Sombra(zonaTexto, texto);
    }

    void Sombra(Rect zona, string texto)
    {
        estilo.normal.textColor = new Color(0, 0, 0, .75f);
        GUI.Label(new Rect(zona.x + 2, zona.y + 2, zona.width, zona.height), texto, estilo);
        estilo.normal.textColor = ColorMarca;
        GUI.Label(zona, texto, estilo);
    }
}
