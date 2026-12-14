using UnityEngine;

// Faros delanteros, pilotos traseros y luces de freno de un coche en marcha.
// Se enciende mientras alguien lo conduce (tráfico, policía o el jugador) y se apaga al aparcarlo.
public sealed class LucesCoche : MonoBehaviour
{
    static Material blanco, rojo, rojoFreno;

    Transform raiz;
    Renderer[] pilotos;
    Light[] focos;
    Vector3 ultimaPosicion;
    float rapidezAnterior, frenando;
    bool encendido;

    public static LucesCoche Encender(GameObject coche, bool focosReales)
    {
        var luces = coche.GetComponent<LucesCoche>();
        if (!luces) luces = coche.AddComponent<LucesCoche>();
        luces.Activar(true, focosReales);
        return luces;
    }

    public static void Apagar(GameObject coche)
    {
        if (coche && coche.TryGetComponent<LucesCoche>(out var luces)) luces.Activar(false, false);
    }

    static Material Crear(Color color, float intensidad)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        var m = new Material(shader);
        var c = color * intensidad;
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        return m;
    }

    void Activar(bool si, bool focosReales)
    {
        if (raiz == null) Montar();
        encendido = si;
        raiz.gameObject.SetActive(si);
        foreach (var f in focos) f.enabled = si && focosReales;
        ultimaPosicion = transform.position;
        rapidezAnterior = 0;
    }

    void Montar()
    {
        if (!blanco)
        {
            blanco = Crear(new Color(1f, .96f, .85f), 2.2f);
            rojo = Crear(new Color(.75f, .02f, .02f), 1f);
            rojoFreno = Crear(new Color(1f, .05f, .03f), 3f);
        }

        // Caja del coche en espacio local (a partir de sus mallas)
        Bounds caja = new Bounds();
        bool hay = false;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            var b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var esquina = transform.InverseTransformPoint(new Vector3(
                    (i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                if (!hay) { caja = new Bounds(esquina, Vector3.zero); hay = true; }
                else caja.Encapsulate(esquina);
            }
        }
        if (!hay || caja.size.z < 1f) caja = new Bounds(new Vector3(0, .75f, 0), new Vector3(1.9f, 1.5f, 4.2f));

        raiz = new GameObject("Luces").transform;
        raiz.SetParent(transform, false);
        float alto = caja.min.y + caja.size.y * .38f;
        pilotos = new Renderer[2];
        focos = new Light[2];
        int k = 0;
        foreach (int lado in new[] { -1, 1 })
        {
            float x = caja.center.x + lado * caja.extents.x * .68f;
            var faro = Pieza("Faro", new Vector3(x, alto, caja.max.z + .01f), new Vector3(.32f, .13f, .04f), blanco);
            pilotos[k] = Pieza("Piloto", new Vector3(x, alto + .05f, caja.min.z - .01f), new Vector3(.30f, .11f, .04f), rojo)
                .GetComponent<Renderer>();

            var foco = new GameObject("Foco").AddComponent<Light>();
            foco.transform.SetParent(faro, false);
            foco.transform.localRotation = Quaternion.Euler(6, 0, 0);
            foco.type = LightType.Spot;
            foco.range = 28;
            foco.spotAngle = 62;
            foco.intensity = 3.5f;
            foco.color = new Color(1f, .95f, .82f);
            foco.shadows = LightShadows.None;
            foco.enabled = false;
            focos[k++] = foco;
        }
    }

    Transform Pieza(string nombre, Vector3 punto, Vector3 medida, Material material)
    {
        var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        Destroy(pieza.GetComponent<Collider>());
        pieza.transform.SetParent(raiz, false);
        pieza.transform.localPosition = punto;
        // la escala del modelo no debe deformar los pilotos
        var s = transform.lossyScale;
        pieza.transform.localScale = new Vector3(medida.x / Mathf.Max(s.x, .001f), medida.y / Mathf.Max(s.y, .001f), medida.z / Mathf.Max(s.z, .001f));
        var r = pieza.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return pieza.transform;
    }

    void Update()
    {
        if (!encendido || Time.deltaTime <= 0) return;
        float rapidez = (transform.position - ultimaPosicion).magnitude / Time.deltaTime;
        ultimaPosicion = transform.position;
        // frena si pierde velocidad o está casi parado (como al esperar en un semáforo)
        bool freno = rapidez < rapidezAnterior - 2.5f * Time.deltaTime || rapidez < .6f;
        rapidezAnterior = Mathf.Lerp(rapidezAnterior, rapidez, .5f);
        frenando = freno ? .25f : frenando - Time.deltaTime;
        var material = frenando > 0 ? rojoFreno : rojo;
        foreach (var p in pilotos) if (p.sharedMaterial != material) p.sharedMaterial = material;
    }
}
