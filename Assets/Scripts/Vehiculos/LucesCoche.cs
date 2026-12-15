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
        // Material base desde Resources: con Shader.Find, en el .exe no encontraba el shader (Unity no lo
        // empaquetaba), daba error a mitad de subirse al coche y no salían ni el coche ni la cabina.
        var m = new Material(Resources.Load<Material>("Locales/BaseUnlit"));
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
        if (MontarEnFarosDelModelo()) return;   // coches con los faros ya modelados (el coche antiguo del chófer)
        int k = 0;
        // Antes las luces se ponían en la cara de la "caja" que envuelve al coche, y como la carrocería
        // es redondeada (o lleva parachoques, rueda de repuesto, etc.) quedaban flotando delante o detrás.
        // Ahora se busca la superficie real de la carrocería con rayos contra una copia temporal de sus mallas.
        var superficie = new SuperficieCoche(this);
        // Se mide en los dos lados y se usa para los dos el punto más saliente: los coches son simétricos,
        // y así, si en un lado el rayo se cuela por un hueco, esa luz no se queda metida dentro de la chapa.
        float xIzq = caja.center.x - caja.extents.x * .68f, xDer = caja.center.x + caja.extents.x * .68f;
        float d1 = superficie.Borde(xIzq, alto, true, caja, out float a1), d2 = superficie.Borde(xDer, alto, true, caja, out float a2);
        float t1 = superficie.Borde(xIzq, alto + .05f, false, caja, out float b1), t2 = superficie.Borde(xDer, alto + .05f, false, caja, out float b2);
        float delante = Mathf.Max(d1, d2), altoFaro = d1 >= d2 ? a1 : a2;
        float detras = Mathf.Min(t1, t2), altoPiloto = t1 <= t2 ? b1 : b2;
        foreach (int lado in new[] { -1, 1 })
        {
            float x = lado < 0 ? xIzq : xDer;
            // un poco hacia fuera (1 cm) para que se vean bien sobre chapas curvas
            var faro = Pieza("Faro", new Vector3(x, altoFaro, delante + .005f), new Vector3(.30f, .12f, .03f), blanco);
            pilotos[k] = Pieza("Piloto", new Vector3(x, altoPiloto, detras - .005f), new Vector3(.28f, .10f, .03f), rojo)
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
        superficie.Quitar();
    }

    // Copia temporal de las mallas del coche como colliders sueltos (no se cuelgan del coche para no
    // cambiar su Rigidbody) para lanzar rayos y encontrar dónde está de verdad la carrocería.
    sealed class SuperficieCoche
    {
        readonly Transform coche;
        readonly GameObject raizTemporal;
        readonly System.Collections.Generic.List<MeshCollider> mallas = new();

        public SuperficieCoche(LucesCoche luces)
        {
            coche = luces.transform;
            raizTemporal = new GameObject("Luces (medir carrocería)");
            foreach (var filtro in luces.GetComponentsInChildren<MeshFilter>())
            {
                if (filtro.sharedMesh == null || filtro.transform.IsChildOf(luces.raiz)) continue;
                var copia = new GameObject("malla");
                copia.transform.SetParent(raizTemporal.transform, false);
                copia.transform.SetPositionAndRotation(filtro.transform.position, filtro.transform.rotation);
                copia.transform.localScale = filtro.transform.lossyScale;
                var collider = copia.AddComponent<MeshCollider>();
                try { collider.sharedMesh = filtro.sharedMesh; mallas.Add(collider); }
                catch { Object.Destroy(copia); }   // si la malla no se puede leer, se queda como antes
            }
        }

        // Coordenada z (local del coche) de la carrocería delante o detrás en (x, y). Si no la encuentra a esa
        // altura prueba un poco más arriba y más abajo; si no, usa la cara de la caja (lo de antes).
        public float Borde(float x, float y, bool delante, Bounds caja, out float alturaUsada)
        {
            float[] intentos = { 0f, .06f, -.06f, .12f, -.12f };
            foreach (float d in intentos)
            {
                float yy = y + d;
                float desde = delante ? caja.max.z + 1f : caja.min.z - 1f;
                Vector3 origen = coche.TransformPoint(new Vector3(x, yy, desde));
                Vector3 direccion = coche.TransformDirection(delante ? Vector3.back : Vector3.forward);
                float mejor = float.MaxValue;
                foreach (var m in mallas)
                    if (m && m.Raycast(new Ray(origen, direccion), out RaycastHit golpe, caja.size.z + 2f) && golpe.distance < mejor)
                        mejor = golpe.distance;
                if (mejor < float.MaxValue)
                {
                    Vector3 punto = coche.InverseTransformPoint(origen + direccion * mejor);
                    // Solo vale si la chapa está cerca del morro o de la trasera. Si el rayo se ha colado
                    // (coches antiguos con el capó estrecho) y ha chocado con la cabina, la luz quedaría
                    // escondida dentro del coche: se prueba otra altura o se deja donde estaba antes.
                    bool cerca = delante ? punto.z >= caja.max.z - .35f : punto.z <= caja.min.z + .35f;
                    if (!cerca) continue;
                    alturaUsada = yy;
                    return punto.z;
                }
            }
            alturaUsada = y;
            return delante ? caja.max.z + .01f : caja.min.z - .01f;
        }

        public void Quitar() { Object.Destroy(raizTemporal); }
    }

    // ── Coches cuyo modelo ya trae los faros dibujados ──
    // En el coche antiguo (OldCar.obj) los faros son redondos y están separados del capó, así que las luces
    // genéricas (cajas en la cara del coche) quedaban flotando o escondidas. Aquí se ponen justo encima de
    // los cristales de sus faros y de sus pilotos (posiciones sacadas de la malla, en sus coordenadas).
    struct FaroModelo { public Vector3 punto; public Vector3 medida; public bool delante, redondo; }

    static readonly FaroModelo[] FarosCocheAntiguo =
    {
        // Unity importa el .obj con la X cambiada de signo respecto al archivo
        new FaroModelo { punto = new Vector3(-.41f, 1.035f, 1.945f), medida = new Vector3(.17f, .018f, .17f), delante = true, redondo = true },
        new FaroModelo { punto = new Vector3(.47f, 1.03f, 1.885f), medida = new Vector3(.17f, .018f, .17f), delante = true, redondo = true },
        new FaroModelo { punto = new Vector3(.625f, 1.21f, -1.43f), medida = new Vector3(.27f, .13f, .02f), delante = false },
        new FaroModelo { punto = new Vector3(-.685f, 1.24f, -1.375f), medida = new Vector3(.27f, .13f, .02f), delante = false },
    };

    bool MontarEnFarosDelModelo()
    {
        MeshFilter malla = null;
        foreach (var filtro in GetComponentsInChildren<MeshFilter>())
        {
            if (filtro.sharedMesh == null || filtro.transform.IsChildOf(raiz)) continue;
            string n = filtro.sharedMesh.name + " " + filtro.name;
            if (n.Contains("1643766101") || n.Contains("OldCar")) { malla = filtro; break; }
        }
        if (malla == null) return false;
        float escala = malla.transform.lossyScale.x;
        int f = 0, p = 0;
        foreach (var faro in FarosCocheAntiguo)
        {
            Vector3 local = transform.InverseTransformPoint(malla.transform.TransformPoint(faro.punto));
            Vector3 medida = faro.medida * escala;
            if (faro.delante)
            {
                var pieza = Pieza("Faro", local, medida, blanco, faro.redondo ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                if (faro.redondo) pieza.localRotation = Quaternion.Euler(90, 0, 0);   // el disco mira hacia delante
                focos[f++] = CrearFoco(pieza, faro.redondo);
            }
            else
                pilotos[p++] = Pieza("Piloto", local, medida, rojo).GetComponent<Renderer>();
        }
        return true;
    }

    Light CrearFoco(Transform faro, bool girado)
    {
        var foco = new GameObject("Foco").AddComponent<Light>();
        foco.transform.SetParent(raiz, false);
        foco.transform.localPosition = faro.localPosition;
        foco.transform.localRotation = Quaternion.Euler(6, 0, 0);
        foco.type = LightType.Spot;
        foco.range = 28;
        foco.spotAngle = 62;
        foco.intensity = 3.5f;
        foco.color = new Color(1f, .95f, .82f);
        foco.shadows = LightShadows.None;
        foco.enabled = false;
        return foco;
    }

    Transform Pieza(string nombre, Vector3 punto, Vector3 medida, Material material, PrimitiveType forma = PrimitiveType.Cube)
    {
        var pieza = GameObject.CreatePrimitive(forma);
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
