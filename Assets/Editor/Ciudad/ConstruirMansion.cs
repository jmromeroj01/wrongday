using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Edificios/Construir mansión del presidente
// Construye el interior de la mansión (Building_Mansion, extremo oeste del mapa) igual que la casa del protagonista:
// 100 m por debajo del edificio y se entra andando por la puerta real de la fachada.
// También escribe los planos (SVG) a partir de las mismas medidas, para que plano y edificio coincidan siempre.
//
// Coordenadas del interior: origen en el centro de la puerta principal, X hacia los lados y Z hacia el fondo.
// Una unidad = 1 metro. Cada planta mide 3,6 m (como el resto de interiores) y el vestíbulo tiene doble altura.
//
//  PLANTA BAJA (y = 0)                          PRIMERA PLANTA (y = 3,6)
//  z=18 ┌──────────┬────┬───┬────────┐          ┌──────────────┬──────────┬───────┐
//       │ Comedor  │Aseo│ ↓ │ Cocina │          │  Biblioteca  │ Invitados│Invit. │
//  z=12 │          ├────┘sót├────────┤          │              │  azul    │ verde │
//  z=10 ├──pasillo────────────────────┤          ├────────────── pasillo ──────────┤ z=10..12
//   z=9 ├──────────┤  ↑ escalera ├────┤          │Vest.│ Dormitorio │ (vacío del│Despacho│
//       │  Salón   │  Vestíbulo  │Reun│          │Baño │ presidente │ vestíbulo)│privado │
//   z=0 └──────────┴────[puerta]──┴────┘          └─────┴────────────┴──────────┴───────┘
//     x=-12      x=-4          x=4  x=12
//
//  SÓTANO (y = -3,6): garaje y bodega delante, pasillo a lo largo (z 18..20,5) y archivo, seguridad
//  y mantenimiento al fondo (z 20,5..27). Se baja por la escalera que hay detrás del vestíbulo.
public static class ConstruirMansion
{
    const string NombreEdificio = "Building_Mansion";
    const string NombreInterior = "Interior · Mansión del presidente";
    const string NombreEntrada = "Entrada (visitable)";
    const string Modelos = "Assets/WrongDay/Mansion/Models/";
    const string Planos = "Assets/WrongDay/Mansion/FloorPlans/";

    const float Alto = InteriorEdificio.AltoPlanta;       // 3,6 m por planta
    const float Ancho = 12f;                              // la mansión va de x=-12 a x=12
    const float Fondo = 18f;                              // planta baja y primera: z de 0 a 18
    const float FondoSotano = 27f;
    const float Huella = .28f;
    const int Peldaños = 18;
    const float PuertaAncha = 2.2f;                       // puertas dobles entre salas grandes

    static Transform raiz, baja, alta, sotano, misiones, cinematica;
    static System.Random azar;
    static EstiloInterior estilo;
    static Material cristal;

    // Lo que se va construyendo, para dibujar el plano después (planta, nombre, x0, x1, z0, z1)
    class Sala
    {
        public int planta;
        public string id, nombre;
        public float x0, x1, z0, z1;
    }
    static readonly List<Sala> salas = new List<Sala>();
    class Paso
    {
        public int planta;
        public Vector3 punto;
        public bool enX;
        public float ancho;
    }
    static readonly List<Paso> pasos = new List<Paso>();

    // Paleta: madera oscura, mármol, verde inglés, burdeos y dorado discreto
    static readonly Color ParedVestibulo = new Color(.9f, .87f, .8f);
    static readonly Color ParedSalon = new Color(.82f, .74f, .6f);
    static readonly Color ParedComedor = new Color(.45f, .12f, .12f);
    static readonly Color ParedVerde = new Color(.2f, .32f, .24f);
    static readonly Color ParedAzul = new Color(.42f, .5f, .62f);
    static readonly Color ParedServicio = new Color(.78f, .78f, .76f);
    static readonly Color ParedPiedra = new Color(.46f, .42f, .37f);
    static readonly Color Madera = new Color(.24f, .14f, .08f);
    static readonly Color Dorado = new Color(.85f, .64f, .26f);
    static readonly Color Blanco = new Color(.95f, .94f, .9f);
    static readonly Color Hormigon = new Color(.55f, .55f, .54f);

    [MenuItem("Tools/Edificios/Construir mansión del presidente")]
    public static void Construir()
    {
        PrepararInteriores.CargarCatalogo();
        GameObject edificio = GameObject.Find(NombreEdificio);
        if (edificio == null)
        {
            Debug.LogWarning("No se encuentra " + NombreEdificio);
            return;
        }
        Quitar(edificio.transform);
        salas.Clear();
        pasos.Clear();

        azar = new System.Random(1789);
        estilo = EstiloInterior.Crear(EstiloVivienda.Lujo);
        estilo.colorLuz = new Color(1f, .78f, .55f);
        estilo.intensidadLuz = 1.6f;
        estilo.detalle = 1f;
        estilo.colorCortinas = new Color(.42f, .08f, .1f);
        cristal = Decorado.Brillo(new Color(.62f, .78f, .92f), 1.3f);

        Vector3 puerta = PuertaPrincipal(edificio.transform);
        raiz = new GameObject(NombreInterior).transform;
        raiz.SetParent(edificio.transform, true);
        raiz.SetPositionAndRotation(new Vector3(puerta.x, InteriorEdificio.Profundidad, puerta.z), Quaternion.identity);
        baja = Grupo(raiz, "Planta baja", 0f);
        alta = Grupo(raiz, "Primera planta", Alto);
        sotano = Grupo(raiz, "Sótano", -Alto);
        misiones = Grupo(raiz, "Elementos de misiones", 0f);
        cinematica = Grupo(raiz, "Puntos de cinemática", 0f);

        Estructura();
        EscaleraPrincipal();
        EscaleraSotano();
        Vestibulo();
        Salon();
        Comedor();
        Cocina();
        SalaReuniones();
        AseoInvitados();
        PasilloBajo();
        DormitorioPresidente();
        Vestidor();
        BañoPresidente();
        Biblioteca();
        Despacho();
        Invitados("Habitación de invitados · azul", "invitados_azul", -1f, 5.5f, ParedAzul, false);
        Invitados("Habitación de invitados · verde", "invitados_verde", 5.5f, 12f, ParedVerde, true);
        PasilloAlto();
        Garaje();
        Bodega();
        Archivo();
        SalaSeguridad();
        Mantenimiento();
        PasilloSotano();
        Puertas();

        EdificioVisitable datos = Entrada(edificio.transform, puerta);
        EscribirPlanos();
        Undo.RegisterCreatedObjectUndo(raiz.gameObject, "Mansión del presidente");
        EditorSceneManager.MarkSceneDirty(edificio.scene);
        Debug.Log("Mansión construida: " + salas.Count + " estancias, " + raiz.GetComponentsInChildren<Transform>().Length
            + " objetos, " + raiz.GetComponentsInChildren<Light>().Length + " luces. Entrada en " + datos.umbral.position);
    }

    // ───────────────────────────── Preparación ─────────────────────────────

    static void Quitar(Transform edificio)
    {
        Transform viejo = edificio.Find(NombreInterior);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        Transform entrada = edificio.Find(NombreEntrada);
        if (entrada != null) Object.DestroyImmediate(entrada.gameObject);
        EdificioVisitable datos = edificio.GetComponent<EdificioVisitable>();
        if (datos != null) Object.DestroyImmediate(datos);
    }

    // Busca la puerta de la fachada (mira al este) lanzando un rayo desde el jardín
    static Vector3 PuertaPrincipal(Transform edificio)
    {
        Vector3 centro = edificio.position;
        Vector3 puerta = new Vector3(-151.26f, .3f, centro.z);
        foreach (Collider c in edificio.GetComponentsInChildren<Collider>())
        {
            RaycastHit golpe;
            if (c.Raycast(new Ray(new Vector3(centro.x + 30f, 1.2f, centro.z), Vector3.left), out golpe, 60f))
                puerta = new Vector3(golpe.point.x, 0, golpe.point.z);
        }
        RaycastHit suelo;
        if (Physics.Raycast(puerta + Vector3.right * .6f + Vector3.up * 3f, Vector3.down, out suelo, 6f)) puerta.y = suelo.point.y;
        return puerta;
    }

    static Transform Grupo(Transform padre, string nombre, float y)
    {
        Transform g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        g.localPosition = new Vector3(0, y, 0);
        return g;
    }

    static Habitacion Estancia(Transform planta, string id, string nombre, float x0, float x1, float z0, float z1)
    {
        Sala s = new Sala();
        s.planta = planta == baja ? 0 : (planta == alta ? 1 : -1);
        s.id = id; s.nombre = nombre;
        s.x0 = x0; s.x1 = x1; s.z0 = z0; s.z1 = z1;
        salas.Add(s);
        Transform grupo = new GameObject(nombre).transform;
        grupo.SetParent(planta, false);
        Habitacion h = new Habitacion(grupo, nombre, x0, x1, z0, z1, estilo, azar);
        h.alturaTecho = Alto - .2f;
        return h;
    }

    // Coloca un modelo hecho en Blender (Assets/WrongDay/Mansion/Models). El frente del modelo es su +Z.
    static Transform Modelo(string nombre, Transform padre, Vector3 pie, Vector3 frente)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Modelos + nombre + ".fbx");
        if (asset == null)
        {
            Debug.LogWarning("Falta el modelo " + nombre + " (ejecuta Blender/Mansion/GenerarModelosMansion.py)");
            return null;
        }
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(asset, padre);
        g.transform.localPosition = pie;
        g.transform.localRotation = Quaternion.LookRotation(frente);
        g.isStatic = true;
        // Un BoxCollider sencillo con el tamaño del modelo (no MeshCollider)
        Renderer r = g.GetComponentInChildren<Renderer>();
        if (r != null && !nombre.Contains("Lampara"))
        {
            BoxCollider caja = g.AddComponent<BoxCollider>();
            Bounds b = r.localBounds;
            caja.center = b.center;
            caja.size = b.size;
        }
        return g.transform;
    }

    static Transform Caja(Transform padre, string nombre, Vector3 centro, Vector3 tamaño, Color color, bool colision)
    {
        return Decorado.Caja(padre, nombre, centro, tamaño, color, colision);
    }

    static Transform Caja(Transform padre, string nombre, Vector3 centro, Vector3 tamaño, Material material, bool colision)
    {
        return Decorado.Caja(padre, nombre, centro, tamaño, material, colision);
    }

    // Muro recto con huecos (posiciones a lo largo del muro y su ancho). Igual que en la casa del protagonista.
    static void Muro(Transform t, Vector3 desde, Vector3 hasta, float alto, float grueso, Color color, float[] huecos, float[] anchos)
    {
        bool enX = Mathf.Abs(hasta.x - desde.x) > Mathf.Abs(hasta.z - desde.z);
        float a = enX ? Mathf.Min(desde.x, hasta.x) : Mathf.Min(desde.z, hasta.z);
        float b = enX ? Mathf.Max(desde.x, hasta.x) : Mathf.Max(desde.z, hasta.z);
        float fijo = enX ? desde.z : desde.x;
        float cursor = a;
        int cuantos = 0;
        if (huecos != null) cuantos = huecos.Length;
        for (int i = 0; i <= cuantos; i++)
        {
            float fin = b;
            if (i < cuantos) fin = huecos[i] - anchos[i] * .5f;
            if (fin - cursor > .01f) Tramo(t, enX, fijo, cursor, fin, 0f, alto, grueso, color);
            if (i < cuantos)
            {
                Tramo(t, enX, fijo, fin, fin + anchos[i], InteriorEdificio.AltoPuerta + .3f, alto, grueso, color);
                Marco(t, enX, fijo, huecos[i], anchos[i], grueso);
                Paso p = new Paso();
                p.planta = t == baja ? 0 : (t == alta ? 1 : -1);
                p.punto = enX ? new Vector3(huecos[i], 0, fijo) : new Vector3(fijo, 0, huecos[i]);
                p.enX = enX;
                p.ancho = anchos[i];
                pasos.Add(p);
                cursor = fin + anchos[i];
            }
        }
    }

    static void Tramo(Transform t, bool enX, float fijo, float a, float b, float y0, float y1, float grueso, Color color)
    {
        Vector3 centro, tamaño;
        if (enX) { centro = new Vector3((a + b) * .5f, (y0 + y1) * .5f, fijo); tamaño = new Vector3(b - a, y1 - y0, grueso); }
        else { centro = new Vector3(fijo, (y0 + y1) * .5f, (a + b) * .5f); tamaño = new Vector3(grueso, y1 - y0, b - a); }
        Caja(t, "Pared", centro, tamaño, color, true);
    }

    // Marco de madera alrededor de un hueco de puerta (a los dos lados del muro)
    static void Marco(Transform t, bool enX, float fijo, float centro, float ancho, float grueso)
    {
        float alto = InteriorEdificio.AltoPuerta + .3f;
        Vector3 lado = enX ? Vector3.right : Vector3.forward;
        Vector3 fondo = enX ? Vector3.forward : Vector3.right;
        Vector3 c = enX ? new Vector3(centro, 0, fijo) : new Vector3(fijo, 0, centro);
        Vector3 espesor = fondo * (grueso + .06f);
        Caja(t, "Marco", c + lado * (ancho * .5f + .05f) + Vector3.up * alto * .5f, lado * .1f + espesor + Vector3.up * alto, Madera, false);
        Caja(t, "Marco", c - lado * (ancho * .5f + .05f) + Vector3.up * alto * .5f, lado * .1f + espesor + Vector3.up * alto, Madera, false);
        Caja(t, "Marco", c + Vector3.up * (alto + .05f), lado * (ancho + .2f) + espesor + Vector3.up * .1f, Madera, false);
    }

    static void Ventana(Transform t, Vector3 punto, Vector3 dentro, float ancho, float alto)
    {
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);
        Vector3 ladoAbs = new Vector3(Mathf.Abs(lado.x), 0, Mathf.Abs(lado.z));
        Vector3 fondoAbs = new Vector3(Mathf.Abs(dentro.x), 0, Mathf.Abs(dentro.z));
        Vector3 centro = punto + dentro * .015f + Vector3.up * (.9f + alto * .5f);
        Caja(t, "Cristal de ventana", centro, ladoAbs * ancho + fondoAbs * .02f + Vector3.up * alto, cristal, false);
        Caja(t, "Marco", centro + Vector3.up * (alto * .5f + .03f) + dentro * .02f, ladoAbs * (ancho + .12f) + fondoAbs * .06f + Vector3.up * .06f, Blanco, false);
        Caja(t, "Alféizar", centro - Vector3.up * (alto * .5f + .03f) + dentro * .06f, ladoAbs * (ancho + .2f) + fondoAbs * .14f + Vector3.up * .05f, Blanco, false);
        Caja(t, "Marco", centro + lado * (ancho * .5f + .03f) + dentro * .02f, ladoAbs * .06f + fondoAbs * .06f + Vector3.up * alto, Blanco, false);
        Caja(t, "Marco", centro - lado * (ancho * .5f + .03f) + dentro * .02f, ladoAbs * .06f + fondoAbs * .06f + Vector3.up * alto, Blanco, false);
        Caja(t, "Parteluz", centro + dentro * .02f, ladoAbs * .04f + fondoAbs * .04f + Vector3.up * alto, Blanco, false);
        Caja(t, "Travesaño", centro + dentro * .02f + Vector3.up * alto * .2f, ladoAbs * ancho + fondoAbs * .04f + Vector3.up * .04f, Blanco, false);
    }

    static void Cortinas(Transform t, Vector3 punto, Vector3 dentro, float ancho, float alto)
    {
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);
        Vector3 ladoAbs = new Vector3(Mathf.Abs(lado.x), 0, Mathf.Abs(lado.z));
        Vector3 fondoAbs = new Vector3(Mathf.Abs(dentro.x), 0, Mathf.Abs(dentro.z));
        Vector3 c = punto + dentro * .12f;
        Caja(t, "Barra de cortina", c + Vector3.up * (alto + .15f), ladoAbs * (ancho + .7f) + new Vector3(.035f, .035f, .035f), Dorado, false);
        for (int l = -1; l <= 1; l += 2)
            for (int p = 0; p < 3; p++)
            {
                Vector3 pos = c + lado * l * (ancho * .5f + .12f + p * .1f) + dentro * (p % 2 == 0 ? 0f : .04f) + Vector3.up * (alto * .5f + .05f);
                Caja(t, "Cortina", pos, ladoAbs * .12f + fondoAbs * .05f + Vector3.up * alto, estilo.colorCortinas, false);
            }
    }

    // Documento u objeto de misión: nombre con su identificador, para que las misiones lo encuentren
    static Transform ObjetoMision(string id, string descripcion, Vector3 punto, Transform planta, Vector3 tamaño, Color color)
    {
        Transform o = Caja(misiones, "Misión · " + id, planta.localPosition + punto + Vector3.up * tamaño.y * .5f, tamaño, color, false);
        o.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 1.6f;   // más fácil de apuntar
        o.GetComponent<BoxCollider>().isTrigger = true;
        // La descripción queda en el nombre de un hijo vacío (se ve en la jerarquía sin necesidad de otro script)
        new GameObject("Nota: " + descripcion).transform.SetParent(o, false);
        return o;
    }

    static void PuntoCinematica(string nombre, Transform planta, Vector3 punto, Vector3 mirar)
    {
        Transform p = new GameObject(nombre).transform;
        p.SetParent(cinematica, false);
        p.localPosition = planta.localPosition + punto;
        Vector3 dir = mirar - punto;
        dir.y = 0;
        if (dir.sqrMagnitude > .01f) p.localRotation = Quaternion.LookRotation(dir);
    }

    // ───────────────────────────── Estructura ─────────────────────────────

    static void Estructura()
    {
        Color techo = new Color(.96f, .94f, .9f);
        float finEscalera = 4.4f + Huella * Peldaños;          // la escalera principal llega arriba en z = 9,44
        // Suelos y forjados
        Caja(baja, "Forjado", new Vector3(0, -.1f, Fondo * .5f), new Vector3(Ancho * 2, .2f, Fondo), new Color(.3f, .27f, .24f), true);
        // Primera planta: forjado con el vacío del vestíbulo (x -4..4, z 0..9,44)
        Caja(alta, "Forjado", new Vector3(-8f, -.1f, Fondo * .5f), new Vector3(8f, .2f, Fondo), techo, true);
        Caja(alta, "Forjado", new Vector3(8f, -.1f, Fondo * .5f), new Vector3(8f, .2f, Fondo), techo, true);
        Caja(alta, "Forjado", new Vector3(0, -.1f, (finEscalera + Fondo) * .5f), new Vector3(8f, .2f, Fondo - finEscalera), techo, true);
        // Techos
        Caja(alta, "Techo", new Vector3(0, Alto - .18f, Fondo * .5f), new Vector3(Ancho * 2, .04f, Fondo), techo, false);
        Caja(alta, "Artesonado del vestíbulo", new Vector3(0, Alto - .22f, 4.7f), new Vector3(7.6f, .06f, 9f), Dorado * .8f, false);
        // Sótano: suelo y techo (con el hueco de la escalera que baja en x 1..4, z 12,5..17,54)
        Caja(sotano, "Solera", new Vector3(0, -.1f, FondoSotano * .5f), new Vector3(Ancho * 2, .2f, FondoSotano), Hormigon, true);
        Caja(sotano, "Techo", new Vector3(-5.5f, Alto - .1f, FondoSotano * .5f), new Vector3(13f, .2f, FondoSotano), techo, false);
        Caja(sotano, "Techo", new Vector3(8f, Alto - .1f, FondoSotano * .5f), new Vector3(8f, .2f, FondoSotano), techo, false);
        Caja(sotano, "Techo", new Vector3(2.5f, Alto - .1f, 6.25f), new Vector3(3f, .2f, 12.5f), techo, false);
        Caja(sotano, "Techo", new Vector3(2.5f, Alto - .1f, 22.4f), new Vector3(3f, .2f, 9.2f), techo, false);

        // ── Planta baja ──
        float g = .3f;
        Muro(baja, new Vector3(-Ancho - g, 0, -.15f), new Vector3(Ancho + g, 0, -.15f), Alto, g, ParedVestibulo, new[] { 0f }, new[] { 1.8f });
        Muro(baja, new Vector3(-Ancho - .15f, 0, 0), new Vector3(-Ancho - .15f, 0, Fondo), Alto, g, ParedSalon, null, null);
        Muro(baja, new Vector3(Ancho + .15f, 0, 0), new Vector3(Ancho + .15f, 0, Fondo), Alto, g, ParedSalon, null, null);
        Muro(baja, new Vector3(-Ancho - g, 0, Fondo + .15f), new Vector3(Ancho + g, 0, Fondo + .15f), Alto, g, ParedSalon, null, null);
        // Vestíbulo: arcos dobles al salón y a la sala de reuniones; detrás, el pasillo
        Muro(baja, new Vector3(-4f, 0, 0), new Vector3(-4f, 0, 10f), Alto, .2f, ParedVestibulo, new[] { 4.5f }, new[] { PuertaAncha });
        Muro(baja, new Vector3(4f, 0, 0), new Vector3(4f, 0, 10f), Alto, .2f, ParedVestibulo, new[] { 4.5f }, new[] { PuertaAncha });
        // Salón | comedor (z = 9, con un paso doble)
        Muro(baja, new Vector3(-Ancho, 0, 9f), new Vector3(-4f, 0, 9f), Alto, .16f, ParedSalon, new[] { -8f }, new[] { PuertaAncha });
        // Reuniones | cocina (z = 9 a la derecha) — sin paso: la cocina se abre al pasillo
        Muro(baja, new Vector3(4f, 0, 9f), new Vector3(Ancho, 0, 9f), Alto, .16f, ParedSalon, null, null);
        // Pasillo trasero (z 10..12): muros a cada lado con las puertas
        Muro(baja, new Vector3(-4f, 0, 9f), new Vector3(-4f, 0, Fondo), Alto, .16f, ParedSalon, new[] { 11f }, new[] { InteriorEdificio.AnchoPuerta });
        Muro(baja, new Vector3(4f, 0, 9f), new Vector3(4f, 0, Fondo), Alto, .16f, ParedSalon, new[] { 11f }, new[] { InteriorEdificio.AnchoPuerta });
        Muro(baja, new Vector3(-4f, 0, 12f), new Vector3(1f, 0, 12f), Alto, .16f, ParedServicio, new[] { -2.5f }, new[] { InteriorEdificio.AnchoPuerta });
        Muro(baja, new Vector3(-1f, 0, 12f), new Vector3(-1f, 0, Fondo), Alto, .16f, ParedServicio, null, null);
        Muro(baja, new Vector3(1f, 0, 12f), new Vector3(1f, 0, Fondo), Alto, .16f, ParedServicio, null, null);
        Caja(baja, "Despensa (cerrada)", new Vector3(0, Alto * .5f, 15f), new Vector3(1.9f, Alto, 5.9f), ParedServicio, true);
        // Ventanas de la fachada y de los laterales
        float[] xsFachada = { -10f, -6.5f, -2.6f, 2.6f, 6.5f, 10f };
        foreach (float x in xsFachada) Ventana(baja, new Vector3(x, 0, 0), Vector3.forward, 1.5f, 1.9f);
        Ventana(baja, new Vector3(-Ancho, 0, 3f), Vector3.right, 1.6f, 1.9f);
        Ventana(baja, new Vector3(-Ancho, 0, 13.5f), Vector3.right, 1.6f, 1.9f);
        Ventana(baja, new Vector3(Ancho, 0, 4f), Vector3.left, 1.6f, 1.9f);
        Ventana(baja, new Vector3(Ancho, 0, 14f), Vector3.left, 1.6f, 1.9f);

        // ── Primera planta ──
        Muro(alta, new Vector3(-Ancho - g, 0, -.15f), new Vector3(Ancho + g, 0, -.15f), Alto, g, ParedVestibulo, null, null);
        Muro(alta, new Vector3(-Ancho - .15f, 0, 0), new Vector3(-Ancho - .15f, 0, Fondo), Alto, g, ParedSalon, null, null);
        Muro(alta, new Vector3(Ancho + .15f, 0, 0), new Vector3(Ancho + .15f, 0, Fondo), Alto, g, ParedSalon, null, null);
        Muro(alta, new Vector3(-Ancho - g, 0, Fondo + .15f), new Vector3(Ancho + g, 0, Fondo + .15f), Alto, g, ParedSalon, null, null);
        // Pasillo de arriba (z 10..12): puertas a todas las habitaciones
        Muro(alta, new Vector3(-Ancho, 0, 10f), new Vector3(-4f, 0, 10f), Alto, .16f, ParedSalon, new[] { -6.5f }, new[] { InteriorEdificio.AnchoPuerta });
        Muro(alta, new Vector3(4f, 0, 10f), new Vector3(Ancho, 0, 10f), Alto, .16f, ParedSalon, new[] { 8f }, new[] { InteriorEdificio.AnchoPuerta });
        Muro(alta, new Vector3(-Ancho, 0, 12f), new Vector3(Ancho, 0, 12f), Alto, .16f, ParedSalon,
            new[] { -6.5f, 2.25f, 8.75f }, new[] { PuertaAncha, InteriorEdificio.AnchoPuerta, InteriorEdificio.AnchoPuerta });
        Muro(alta, new Vector3(-1f, 0, 12f), new Vector3(-1f, 0, Fondo), Alto, .16f, ParedAzul, null, null);
        Muro(alta, new Vector3(5.5f, 0, 12f), new Vector3(5.5f, 0, Fondo), Alto, .16f, ParedVerde, null, null);
        // Dormitorio | vacío del vestíbulo | despacho
        Muro(alta, new Vector3(-4f, 0, 0), new Vector3(-4f, 0, 10f), Alto, .16f, ParedVestibulo, null, null);
        Muro(alta, new Vector3(4f, 0, 0), new Vector3(4f, 0, 10f), Alto, .16f, ParedVestibulo, null, null);
        // Vestidor y baño dentro del dormitorio (x -12..-9), con puertas desde el dormitorio
        Muro(alta, new Vector3(-9f, 0, 0), new Vector3(-9f, 0, 10f), Alto, .14f, ParedSalon, new[] { 2.2f, 7.4f }, new[] { InteriorEdificio.AnchoPuerta, InteriorEdificio.AnchoPuerta });
        Muro(alta, new Vector3(-Ancho, 0, 4.5f), new Vector3(-9f, 0, 4.5f), Alto, .14f, ParedSalon, null, null);
        foreach (float x in xsFachada) Ventana(alta, new Vector3(x, 0, 0), Vector3.forward, 1.4f, 1.7f);
        Ventana(alta, new Vector3(-Ancho, 0, 15f), Vector3.right, 1.5f, 1.7f);
        Ventana(alta, new Vector3(Ancho, 0, 15f), Vector3.left, 1.5f, 1.7f);
        Ventana(alta, new Vector3(2.25f, 0, Fondo), Vector3.back, 1.4f, 1.7f);
        Ventana(alta, new Vector3(8.75f, 0, Fondo), Vector3.back, 1.4f, 1.7f);
        // Barandilla alrededor del vacío del vestíbulo (galería) y del hueco de la escalera
        for (float x = -4f; x <= 4f; x += .2f)
            Caja(alta, "Balaustre", new Vector3(x, .5f, 9.5f), new Vector3(.05f, 1f, .05f), Blanco, false);
        Caja(alta, "Pasamanos de la galería", new Vector3(-2.75f, 1.02f, 9.5f), new Vector3(2.5f, .07f, .1f), Madera, true);
        Caja(alta, "Pasamanos de la galería", new Vector3(2.75f, 1.02f, 9.5f), new Vector3(2.5f, .07f, .1f), Madera, true);
        Caja(alta, "Barandilla (colisión)", new Vector3(-2.75f, .5f, 9.5f), new Vector3(2.5f, 1f, .1f), Blanco, true).GetComponent<Renderer>().enabled = false;
        Caja(alta, "Barandilla (colisión)", new Vector3(2.75f, .5f, 9.5f), new Vector3(2.5f, 1f, .1f), Blanco, true).GetComponent<Renderer>().enabled = false;

        // ── Sótano ──
        Color piedra = ParedPiedra;
        Muro(sotano, new Vector3(-Ancho - g, 0, -.15f), new Vector3(Ancho + g, 0, -.15f), Alto, g, Hormigon, null, null);
        Muro(sotano, new Vector3(-Ancho - .15f, 0, 0), new Vector3(-Ancho - .15f, 0, FondoSotano), Alto, g, Hormigon, null, null);
        Muro(sotano, new Vector3(Ancho + .15f, 0, 0), new Vector3(Ancho + .15f, 0, FondoSotano), Alto, g, Hormigon, null, null);
        Muro(sotano, new Vector3(-Ancho - g, 0, FondoSotano + .15f), new Vector3(Ancho + g, 0, FondoSotano + .15f), Alto, g, Hormigon, null, null);
        // Delante: garaje (x -12..-1) y bodega (x 4..12). Entre ellos, la escalera (x 1..4) y un cuarto técnico cerrado.
        Muro(sotano, new Vector3(-Ancho, 0, 18f), new Vector3(Ancho, 0, 18f), Alto, .2f, Hormigon,
            new[] { -6.5f, 8f }, new[] { 3.0f, PuertaAncha });
        Muro(sotano, new Vector3(-1f, 0, 0), new Vector3(-1f, 0, 18f), Alto, .2f, Hormigon, null, null);
        Muro(sotano, new Vector3(4f, 0, 0), new Vector3(4f, 0, 18f), Alto, .2f, piedra, null, null);
        Muro(sotano, new Vector3(1f, 0, 12.5f), new Vector3(1f, 0, 18f), Alto, .16f, Hormigon, null, null);
        Muro(sotano, new Vector3(-1f, 0, 12.5f), new Vector3(4f, 0, 12.5f), Alto, .16f, Hormigon, null, null);
        Caja(sotano, "Cuarto técnico (cerrado)", new Vector3(1.5f, Alto * .5f, 6.25f), new Vector3(4.8f, Alto, 12.3f), Hormigon, true);
        // Detrás: archivo, seguridad y mantenimiento (z 20,5..27)
        Muro(sotano, new Vector3(-Ancho, 0, 20.5f), new Vector3(Ancho, 0, 20.5f), Alto, .2f, Hormigon,
            new[] { -8f, 0f, 8f }, new[] { InteriorEdificio.AnchoPuerta, InteriorEdificio.AnchoPuerta, InteriorEdificio.AnchoPuerta });
        Muro(sotano, new Vector3(-4f, 0, 20.5f), new Vector3(-4f, 0, FondoSotano), Alto, .16f, Hormigon, null, null);
        Muro(sotano, new Vector3(4f, 0, 20.5f), new Vector3(4f, 0, FondoSotano), Alto, .16f, Hormigon, null, null);
    }

    // Escalera imperial (de mármol) en el centro del vestíbulo: sube hacia el fondo hasta la galería
    static void EscaleraPrincipal()
    {
        float tabica = Alto / Peldaños;
        float ancho = 3.0f, inicio = 4.4f;
        Transform t = new GameObject("Escalera principal").transform;
        t.SetParent(baja, false);
        for (int i = 0; i < Peldaños; i++)
        {
            Caja(t, "Peldaño", new Vector3(0, tabica * (i + .5f), inicio + Huella * (i + .5f)), new Vector3(ancho, tabica, Huella), new Color(.9f, .88f, .84f), true);
            Caja(t, "Alfombra de la escalera", new Vector3(0, tabica * (i + 1) + .004f, inicio + Huella * (i + .5f)), new Vector3(ancho * .6f, .01f, Huella + .01f), new Color(.45f, .06f, .08f), false);
            Caja(t, "Varilla dorada", new Vector3(0, tabica * (i + 1) + .01f, inicio + Huella * i + .02f), new Vector3(ancho * .62f, .015f, .015f), Dorado, false);
        }
        float fin = inicio + Huella * Peldaños;
        float angulo = -Mathf.Atan2(Alto, fin - inicio) * Mathf.Rad2Deg;
        for (int lado = -1; lado <= 1; lado += 2)
        {
            float x = lado * (ancho * .5f + .05f);
            Transform zanca = Caja(t, "Zanca", new Vector3(x, Alto * .5f - .15f, (inicio + fin) * .5f), new Vector3(.12f, .45f, (fin - inicio) * 1.25f), Blanco, false);
            zanca.localRotation = Quaternion.Euler(angulo, 0, 0);
            for (float z = inicio + .15f; z < fin; z += .3f)
            {
                float y = (z - inicio) / (fin - inicio) * Alto;
                Caja(t, "Balaustre", new Vector3(x, y + .5f, z), new Vector3(.06f, 1f, .06f), Blanco, false);
            }
            Transform pasamanos = Caja(t, "Pasamanos", new Vector3(x, Alto * .5f + 1f, (inicio + fin) * .5f), new Vector3(.1f, .08f, (fin - inicio) * 1.25f), Madera, true);
            pasamanos.localRotation = Quaternion.Euler(angulo, 0, 0);
            Modelo("Mansion_Columna", t, new Vector3(x * 1.3f, 0, inicio - .5f), Vector3.back).localScale = new Vector3(.6f, .28f, .6f);   // pilastras al pie
        }
        // Rellano arriba (une la escalera con el pasillo de la primera planta)
        Caja(t, "Rellano", new Vector3(0, Alto - .1f, fin + .28f), new Vector3(ancho, .2f, .56f), new Color(.9f, .88f, .84f), true);
    }

    // Escalera de servicio al sótano: empieza en el pasillo (z 12,5) y baja hacia el fondo
    static void EscaleraSotano()
    {
        float tabica = Alto / Peldaños;
        Transform t = new GameObject("Escalera al sótano").transform;
        t.SetParent(baja, false);
        for (int i = 0; i < Peldaños; i++)
        {
            float y = -tabica * (i + 1);
            Caja(t, "Peldaño", new Vector3(2.5f, y + tabica * .5f, 12.5f + Huella * (i + .5f)), new Vector3(2.9f, tabica, Huella), Hormigon, true);
        }
        Caja(t, "Barandilla", new Vector3(2.5f, .5f, 12.35f), new Vector3(2.9f, 1f, .05f), Madera, false);
        Caja(baja, "Pared del hueco", new Vector3(2.5f, Alto * .5f, Fondo + .05f), new Vector3(3f, Alto, .1f), ParedServicio, true);
        Decorado.Luz(baja, new Vector3(2.5f, 1.5f, 15f), new Color(1f, .95f, .85f), 1f, 6f, false);
        Decorado.Luz(sotano, new Vector3(2.5f, 2.6f, 17.5f), new Color(1f, .95f, .85f), 1f, 6f, false);
    }

    // ───────────────────────────── Planta baja ─────────────────────────────

    static void Vestibulo()
    {
        Habitacion h = Estancia(baja, "vestibulo", "Vestíbulo", -4f, 4f, 0f, 10f);
        h.alturaTecho = Alto * 2 - .25f;
        h.ReservarPuerta(Vector3.zero, 1.8f);
        h.ReservarPuerta(new Vector3(-4f, 0, 4.5f), PuertaAncha);
        h.ReservarPuerta(new Vector3(4f, 0, 4.5f), PuertaAncha);
        h.paredAbierta[1] = true;
        h.Reservar(new Bounds(new Vector3(0, 1, 6.9f), new Vector3(4.2f, 2, 5.4f)));   // escalera
        h.Suelo("Suelo_Marmol", 1.2f);
        // Rosetón de mármol oscuro bajo la lámpara y alfombra de entrada
        Caja(h.planta, "Rosetón", new Vector3(0, .008f, 2.4f), new Vector3(2.6f, .006f, 2.6f), new Color(.15f, .15f, .17f), false);
        Caja(h.planta, "Estrella dorada", new Vector3(0, .012f, 2.4f), new Vector3(1.8f, .006f, .12f), Dorado, false)
            .localRotation = Quaternion.Euler(0, 45, 0);
        Caja(h.planta, "Estrella dorada", new Vector3(0, .012f, 2.4f), new Vector3(1.8f, .006f, .12f), Dorado, false)
            .localRotation = Quaternion.Euler(0, -45, 0);
        h.Alfombra(new Vector3(0, 0, .9f), new Vector2(1.6f, 1.2f), "Alfombra_Persa");
        // Columnas a los lados de los arcos y de la puerta
        Modelo("Mansion_Columna", h.planta, new Vector3(-3.5f, 0, 3f), Vector3.right);
        Modelo("Mansion_Columna", h.planta, new Vector3(-3.5f, 0, 6f), Vector3.right);
        Modelo("Mansion_Columna", h.planta, new Vector3(3.5f, 0, 3f), Vector3.left);
        Modelo("Mansion_Columna", h.planta, new Vector3(3.5f, 0, 6f), Vector3.left);
        // Lámpara de araña grande colgando en el centro de la doble altura
        Modelo("Mansion_LamparaAranaGrande", h.planta, new Vector3(0, h.alturaTecho, 2.6f), Vector3.forward);
        Decorado.Luz(h.planta, new Vector3(0, h.alturaTecho - 1.6f, 2.6f), new Color(1f, .82f, .6f), 2.4f, 12f, true);
        Decorado.Luz(h.planta, new Vector3(0, 2.6f, 8.5f), new Color(1f, .82f, .6f), .9f, 6f, false);
        // Retrato oficial del presidente sobre el rellano, banderas ficticias y consolas a los lados de la entrada
        Decorado.Cuadro(h.planta, new Vector3(0, 5.6f, 9.9f), Vector3.back, new Vector2(1.6f, 2.0f), Decorado.MaterialDe("Cuadro_Abstracto"), Dorado);
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Transform consola = Caja(h.planta, "Consola de mármol", new Vector3(lado * 2.6f, .42f, .35f), new Vector3(1.3f, .06f, .4f), new Color(.9f, .88f, .84f), true);
            Caja(h.planta, "Patas de la consola", new Vector3(lado * 2.6f, .2f, .35f), new Vector3(1.1f, .4f, .3f), Madera, false);
            h.ObjetoPequeño("Jarron", new Vector3(lado * 2.6f, .45f, .35f), Vector3.forward);
            h.PlantaEnEsquina();
            Caja(h.planta, "Mástil", new Vector3(lado * 1.6f, 1.2f, 9.5f), new Vector3(.05f, 2.4f, .05f), Dorado, false);
            Caja(h.planta, "Bandera", new Vector3(lado * 1.6f + lado * .35f, 1.9f, 9.5f), new Vector3(.65f, .9f, .02f), lado < 0 ? new Color(.1f, .2f, .45f) : new Color(.55f, .08f, .1f), false);
            Decorado.Cuadro(h.planta, new Vector3(lado * 3.88f, 2.1f, 8f), lado < 0 ? Vector3.right : Vector3.left, new Vector2(.9f, 1.1f),
                Decorado.MaterialDe(lado < 0 ? "Cuadro_Paisaje" : "Cuadro_Abstracto"), Dorado);
        }
        // Reloj de pie
        Caja(h.planta, "Reloj de pie", new Vector3(-3.6f, 1.05f, 8.9f), new Vector3(.5f, 2.1f, .4f), Madera, true);
        Caja(h.planta, "Esfera del reloj", new Vector3(-3.36f, 1.65f, 8.9f), new Vector3(.02f, .34f, .34f), Blanco, false);
        h.Pintar(ParedVestibulo);
        h.Rodapies(Madera);
        PuntoCinematica("Vestíbulo · entrada (cámara)", baja, new Vector3(0, 1.7f, .8f), new Vector3(0, 1.7f, 6f));
        PuntoCinematica("Vestíbulo · presidente recibe", baja, new Vector3(0, 0, 3.6f), new Vector3(0, 0, 0));
    }

    static void Salon()
    {
        Habitacion h = Estancia(baja, "salon", "Salón principal", -Ancho, -4f, 0f, 9f);
        h.ReservarPuerta(new Vector3(-4f, 0, 4.5f), PuertaAncha);
        h.ReservarPuerta(new Vector3(-8f, 0, 9f), PuertaAncha);
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        // Chimenea en la pared del fondo izquierdo con un retrato encima
        Modelo("Mansion_Chimenea", h.planta, new Vector3(-Ancho + .32f, 0, 4.5f), Vector3.right);
        h.Reservar(new Bounds(new Vector3(-Ancho + .5f, 1, 4.5f), new Vector3(1f, 2, 2.2f)));
        Decorado.Luz(h.planta, new Vector3(-Ancho + .7f, .4f, 4.5f), new Color(1f, .55f, .25f), 1.2f, 4.5f, false);
        Decorado.Cuadro(h.planta, new Vector3(-Ancho + .02f, 2.3f, 4.5f), Vector3.right, new Vector2(1.2f, .9f), Decorado.MaterialDe("Cuadro_Paisaje"), Dorado);
        // Zona de estar frente a la chimenea: dos sofás enfrentados, mesa de centro y alfombra
        h.Alfombra(new Vector3(-8.6f, 0, 4.5f), new Vector2(3.6f, 4.4f), "Alfombra_Persa");
        h.PonerSuelto("Sofa", new Vector3(-8.6f, 0, 2.3f), Vector3.forward);
        h.PonerSuelto("Sofa", new Vector3(-8.6f, 0, 6.7f), Vector3.back);
        h.PonerSuelto("Chair1", new Vector3(-6.4f, 0, 4.5f), Vector3.left);
        Transform mesa = h.PonerSuelto("CoffeTable", new Vector3(-8.6f, 0, 4.5f), Vector3.forward);
        if (mesa != null) h.CosasEncima(mesa, new[] { "Libros", "Jarron", "Taza" });
        // Librería de Blender y estantería, tele en la pared de los arcos
        Modelo("Mansion_EstanteriaBiblioteca_2", h.planta, new Vector3(-5.2f, 0, 8.7f), Vector3.back);
        h.Reservar(new Bounds(new Vector3(-5.2f, 1, 8.5f), new Vector3(1.8f, 2, .6f)));
        h.Poner("MediaConsole", 0, -6.2f);
        h.Cortinas(0, -10f, 1.5f);
        h.Cortinas(0, -6.5f, 1.5f);
        h.Cortinas(2, 3f, 1.6f);
        h.PlantaEnEsquina();
        h.PlantaEnEsquina();
        h.CuadroEnPared(1, -10.2f, "Foto_Pareja", new Vector2(.6f, .45f));
        Modelo("Mansion_LamparaAranaPequena", h.planta, new Vector3(-8.6f, h.alturaTecho, 4.5f), Vector3.forward);
        h.LuzPequeña(new Vector3(-6.4f, 1.4f, 3.2f));
        Decorado.Luz(h.planta, new Vector3(-8.6f, 2.4f, 4.5f), new Color(1f, .8f, .58f), 1.4f, 8f, true);
        h.Pintar(ParedSalon);
        h.Rodapies(Madera);
        PuntoCinematica("Salón · sofá conversación", baja, new Vector3(-8.6f, 0, 2.3f), new Vector3(-8.6f, 0, 6.7f));
    }

    static void Comedor()
    {
        Habitacion h = Estancia(baja, "comedor", "Comedor", -Ancho, -4f, 9f, Fondo);
        h.ReservarPuerta(new Vector3(-8f, 0, 9f), PuertaAncha);
        h.ReservarPuerta(new Vector3(-4f, 0, 11f), InteriorEdificio.AnchoPuerta);
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        h.Alfombra(new Vector3(-8f, 0, 14f), new Vector2(3.4f, 5.6f), "Alfombra_Persa");
        // Mesa larga para diez: tablero de madera, camino burdeos, platos, copas y candelabros
        Caja(h.planta, "Mesa del comedor", new Vector3(-8f, .74f, 14f), new Vector3(1.4f, .06f, 4.6f), Madera, true);
        Caja(h.planta, "Pie de la mesa", new Vector3(-8f, .36f, 12.6f), new Vector3(.3f, .72f, .3f), Madera, false);
        Caja(h.planta, "Pie de la mesa", new Vector3(-8f, .36f, 15.4f), new Vector3(.3f, .72f, .3f), Madera, false);
        Caja(h.planta, "Camino de mesa", new Vector3(-8f, .774f, 14f), new Vector3(.4f, .006f, 4.4f), new Color(.45f, .06f, .08f), false);
        for (int i = 0; i < 5; i++)
        {
            float z = 12.2f + i * .9f;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                h.PonerSuelto(estilo.sillaComedor, new Vector3(-8f + lado * 1.05f, 0, z), lado < 0 ? Vector3.right : Vector3.left);
                Caja(h.planta, "Plato", new Vector3(-8f + lado * .48f, .78f, z), new Vector3(.26f, .012f, .26f), Blanco, false);
                Caja(h.planta, "Copa", new Vector3(-8f + lado * .3f, .85f, z + .18f), new Vector3(.05f, .14f, .05f), new Color(.85f, .9f, .95f), false);
                Caja(h.planta, "Cubiertos", new Vector3(-8f + lado * .48f, .78f, z - .18f), new Vector3(.18f, .006f, .02f), new Color(.75f, .75f, .78f), false);
            }
        }
        for (int i = 0; i < 2; i++)
        {
            float z = 13.1f + i * 1.8f;
            Caja(h.planta, "Candelabro", new Vector3(-8f, .9f, z), new Vector3(.06f, .26f, .06f), Dorado, false);
            Caja(h.planta, "Vela", new Vector3(-8f, 1.08f, z), new Vector3(.03f, .1f, .03f), Blanco, false);
        }
        h.ObjetoPequeño("Frutero", new Vector3(-8f, .78f, 14f), Vector3.forward);
        h.Reservar(new Bounds(new Vector3(-8f, 1, 14f), new Vector3(3.2f, 2, 5.6f)));
        // Aparadores con botellas y cuadros
        h.Poner("Drawer2", 2, 12f);
        h.Poner("Drawer2", 2, 16f);
        Modelo("Mansion_LamparaAranaPequena", h.planta, new Vector3(-8f, h.alturaTecho, 13.1f), Vector3.forward);
        Modelo("Mansion_LamparaAranaPequena", h.planta, new Vector3(-8f, h.alturaTecho, 14.9f), Vector3.forward);
        Decorado.Luz(h.planta, new Vector3(-8f, 2.2f, 14f), new Color(1f, .78f, .5f), 1.6f, 7f, true);
        h.CuadroEnPared(1, -8f, "Cuadro_Paisaje", new Vector2(1.6f, 1.0f));
        h.CuadroEnPared(3, 15f, "Cuadro_Abstracto", new Vector2(.8f, 1.0f));
        h.Cortinas(2, 13.5f, 1.6f);
        h.PlantaEnEsquina();
        h.Pintar(ParedComedor);
        h.Rodapies(Madera);
        PuntoCinematica("Comedor · cabecera de la mesa", baja, new Vector3(-8f, 0, 16.6f), new Vector3(-8f, 0, 12f));
    }

    static void Cocina()
    {
        Habitacion h = Estancia(baja, "cocina", "Cocina", 4f, Ancho, 9f, Fondo);
        h.ReservarPuerta(new Vector3(4f, 0, 11f), InteriorEdificio.AnchoPuerta);
        h.Cocina(3);
        // Isla central con taburetes, tabla de cortar y frutas
        Transform isla = h.PonerSuelto("KitchenIsland", new Vector3(8f, 0, 13.6f), Vector3.back);
        if (isla != null) h.CosasEncima(isla, new[] { "Frutero", "Taza", "Libros" });
        h.Poner("Fridge", 1, 5.2f);
        Decorado.Luz(h.planta, new Vector3(8f, 3.0f, 13.5f), new Color(1f, .97f, .92f), 1.6f, 8f, false);
        h.Pintar(new Color(.95f, .94f, .9f));
        h.Rodapies(Blanco);
    }

    static void SalaReuniones()
    {
        Habitacion h = Estancia(baja, "reuniones", "Sala de reuniones", 4f, Ancho, 0f, 9f);
        h.ReservarPuerta(new Vector3(4f, 0, 4.5f), PuertaAncha);
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        h.Alfombra(new Vector3(8.2f, 0, 4.5f), new Vector2(3.2f, 5.8f), "Alfombra_Rayas");
        Modelo("Mansion_MesaReuniones", h.planta, new Vector3(8.2f, 0, 4.5f), Vector3.right);
        h.Reservar(new Bounds(new Vector3(8.2f, 1, 4.5f), new Vector3(2.4f, 2, 5.2f)));
        for (int i = 0; i < 4; i++)
            for (int lado = -1; lado <= 1; lado += 2)
                h.PonerSuelto("Chair1", new Vector3(8.2f + lado * 1.05f, 0, 3f + i * 1.0f), lado < 0 ? Vector3.right : Vector3.left);
        h.PonerSuelto("Chair1", new Vector3(8.2f, 0, 7.4f), Vector3.back);
        // Carpetas y documentos sobre la mesa
        for (int i = 0; i < 6; i++)
        {
            float z = 3f + i * .6f;
            Caja(h.planta, "Carpeta", new Vector3(8.2f + (i % 2 == 0 ? -.35f : .35f), .8f, z), new Vector3(.24f, .02f, .32f),
                i % 3 == 0 ? new Color(.12f, .2f, .4f) : new Color(.85f, .82f, .72f), false);
        }
        Caja(h.planta, "Teléfono de mesa", new Vector3(8.2f, .82f, 6.7f), new Vector3(.2f, .06f, .18f), new Color(.08f, .08f, .08f), false);
        Modelo("Mansion_EstanteriaBiblioteca_3", h.planta, new Vector3(11.8f, 0, 4.5f), Vector3.left);
        Modelo("Mansion_Archivador", h.planta, new Vector3(11.7f, 0, 1.6f), Vector3.left);
        h.CuadroEnPared(1, 8.2f, "Cuadro_Abstracto", new Vector2(1.4f, .9f));
        h.Cortinas(0, 6.5f, 1.5f);
        h.Cortinas(0, 10f, 1.5f);
        h.PlantaEnEsquina();
        Modelo("Mansion_LamparaAranaPequena", h.planta, new Vector3(8.2f, h.alturaTecho, 4.5f), Vector3.forward);
        Decorado.Luz(h.planta, new Vector3(8.2f, 2.4f, 4.5f), new Color(1f, .9f, .78f), 1.3f, 8f, false);
        h.Pintar(ParedVerde);
        h.Rodapies(Madera);
        ObjetoMision("doc_actas_reunion", "Actas de la última reunión: nombres tachados y una fecha", new Vector3(7.85f, .8f, 3.6f), baja, new Vector3(.24f, .03f, .32f), new Color(.7f, .2f, .15f));
        PuntoCinematica("Reuniones · presidente en la cabecera", baja, new Vector3(8.2f, 0, 7.4f), new Vector3(8.2f, 0, 2f));
        PuntoCinematica("Reuniones · cámara general", baja, new Vector3(5.2f, 1.9f, .8f), new Vector3(8.2f, 1f, 5f));
    }

    static void AseoInvitados()
    {
        Habitacion h = Estancia(baja, "aseo", "Aseo de invitados", -4f, -1f, 12f, Fondo);
        h.ReservarPuerta(new Vector3(-2.5f, 0, 12f), InteriorEdificio.AnchoPuerta);
        h.Baño(0);
    }

    static void PasilloBajo()
    {
        Habitacion h = Estancia(baja, "pasillo_bajo", "Pasillo de servicio", -4f, 4f, 10f, 12f);
        h.paredAbierta[0] = true;
        h.Suelo("Suelo_Marmol", 1.2f);
        Decorado.Luz(h.planta, new Vector3(-2f, 3f, 11f), new Color(1f, .85f, .65f), .8f, 5f, false);
    }

    // ───────────────────────────── Primera planta ─────────────────────────────

    static void DormitorioPresidente()
    {
        Habitacion h = Estancia(alta, "dormitorio", "Dormitorio del presidente", -9f, -4f, 0f, 10f);
        h.ReservarPuerta(new Vector3(-6.5f, 0, 10f), InteriorEdificio.AnchoPuerta);
        h.ReservarPuerta(new Vector3(-9f, 0, 2.2f), InteriorEdificio.AnchoPuerta);
        h.ReservarPuerta(new Vector3(-9f, 0, 7.4f), InteriorEdificio.AnchoPuerta);
        h.Dormitorio(3, false);
        Caja(h.planta, "Cabecero capitoné", new Vector3(-4.12f, 1.3f, 5f), new Vector3(.08f, 1.4f, 2.4f), new Color(.38f, .08f, .1f), false);
        h.Cortinas(0, -6.5f, 1.4f);
        h.Pintar(new Color(.36f, .3f, .28f));
        h.Rodapies(Madera);
    }

    static void Vestidor()
    {
        Habitacion h = Estancia(alta, "vestidor", "Vestidor", -Ancho, -9f, 0f, 4.5f);
        h.ReservarPuerta(new Vector3(-9f, 0, 2.2f), InteriorEdificio.AnchoPuerta);
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        // Barras con trajes, camisas y corbatas; zapateros y maletas
        Color[] trajes = { new Color(.08f, .09f, .12f), new Color(.18f, .18f, .2f), new Color(.1f, .14f, .25f), new Color(.92f, .92f, .9f), new Color(.55f, .6f, .72f) };
        for (int pared = 0; pared < 2; pared++)
        {
            float z = pared == 0 ? .35f : 4.15f;
            Caja(h.planta, "Barra de colgar", new Vector3(-10.5f, 1.85f, z), new Vector3(2.6f, .03f, .03f), Dorado, false);
            for (int i = 0; i < 11; i++)
            {
                Color c = trajes[azar.Next(trajes.Length)];
                Caja(h.planta, "Prenda", new Vector3(-11.7f + i * .22f, 1.35f, z), new Vector3(.05f, .95f, .42f), c, false);
            }
            Caja(h.planta, "Zapatero", new Vector3(-10.5f, .15f, z), new Vector3(2.6f, .3f, .35f), Madera, true);
            for (int i = 0; i < 6; i++)
                Caja(h.planta, "Zapato", new Vector3(-11.6f + i * .42f, .34f, z), new Vector3(.1f, .08f, .26f), new Color(.08f, .05f, .03f), false);
        }
        Caja(h.planta, "Isla de cajones", new Vector3(-10.5f, .45f, 2.25f), new Vector3(1.3f, .9f, .7f), Madera, true);
        Caja(h.planta, "Tapa de cristal", new Vector3(-10.5f, .91f, 2.25f), new Vector3(1.3f, .02f, .7f), new Color(.85f, .9f, .95f), false);
        Caja(h.planta, "Relojes y gemelos", new Vector3(-10.5f, .93f, 2.25f), new Vector3(.8f, .02f, .3f), Dorado, false);
        Caja(h.planta, "Maleta", new Vector3(-11.6f, 2.3f, 2.25f), new Vector3(.25f, .45f, .65f), new Color(.3f, .12f, .07f), false);
        Caja(h.planta, "Espejo de cuerpo entero", new Vector3(-11.98f, 1.1f, 3.3f), new Vector3(.03f, 1.8f, .6f), new Color(.8f, .86f, .9f), false);
        Decorado.Luz(h.planta, new Vector3(-10.5f, 3f, 2.25f), new Color(1f, .9f, .75f), 1f, 5f, false);
        h.Pintar(new Color(.36f, .3f, .28f));
        h.Rodapies(Madera);
    }

    static void BañoPresidente()
    {
        Habitacion h = Estancia(alta, "baño_presidente", "Baño presidencial", -Ancho, -9f, 4.5f, 10f);
        h.ReservarPuerta(new Vector3(-9f, 0, 7.4f), InteriorEdificio.AnchoPuerta);
        h.Baño(3);
        Caja(h.planta, "Encimera de mármol", new Vector3(-10.5f, .85f, 9.7f), new Vector3(2f, .06f, .5f), new Color(.15f, .15f, .17f), false);
        Caja(h.planta, "Grifería dorada", new Vector3(-10.5f, .98f, 9.88f), new Vector3(.04f, .2f, .04f), Dorado, false);
    }

    static void Biblioteca()
    {
        Habitacion h = Estancia(alta, "biblioteca", "Biblioteca", -Ancho, -1f, 12f, Fondo);
        h.ReservarPuerta(new Vector3(-6.5f, 0, 12f), PuertaAncha);
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        h.Alfombra(new Vector3(-6.5f, 0, 15f), new Vector2(4.6f, 3.6f), "Alfombra_Persa");
        // Paredes cubiertas de librerías (tres variantes de Blender para que no se repitan los libros)
        int variante = 1;
        for (float x = -11.1f; x <= -1.9f; x += 1.75f)
        {
            Modelo("Mansion_EstanteriaBiblioteca_" + variante, h.planta, new Vector3(x, 0, Fondo - .25f), Vector3.back);
            variante = variante % 3 + 1;
        }
        for (float z = 13.2f; z <= 17f; z += 1.75f)
        {
            Modelo("Mansion_EstanteriaBiblioteca_" + variante, h.planta, new Vector3(-Ancho + .25f, 0, z), Vector3.right);
            variante = variante % 3 + 1;
            Modelo("Mansion_EstanteriaBiblioteca_" + variante, h.planta, new Vector3(-1.25f, 0, z), Vector3.left);
            variante = variante % 3 + 1;
        }
        h.Reservar(new Bounds(new Vector3(-6.5f, 1, Fondo - .3f), new Vector3(11f, 2, .7f)));
        h.Reservar(new Bounds(new Vector3(-Ancho + .3f, 1, 15f), new Vector3(.7f, 2, 6f)));
        h.Reservar(new Bounds(new Vector3(-1.3f, 1, 15f), new Vector3(.7f, 2, 6f)));
        // Mesa de lectura con libros abiertos, globo terráqueo y dos sillones de cuero
        Caja(h.planta, "Mesa de lectura", new Vector3(-6.5f, .74f, 15f), new Vector3(2.2f, .06f, 1.0f), Madera, true);
        Caja(h.planta, "Patas", new Vector3(-6.5f, .36f, 15f), new Vector3(2.0f, .72f, .8f), Madera * .8f, false);
        Caja(h.planta, "Libro abierto", new Vector3(-6.8f, .78f, 15f), new Vector3(.42f, .02f, .3f), new Color(.93f, .9f, .8f), false);
        Caja(h.planta, "Libro abierto (lomo)", new Vector3(-6.8f, .785f, 15f), new Vector3(.02f, .02f, .3f), new Color(.38f, .05f, .08f), false);
        for (int i = 0; i < 5; i++)
            Caja(h.planta, "Libro apilado", new Vector3(-5.8f, .79f + i * .045f, 15.1f), new Vector3(.24f - i * .01f, .04f, .32f - i * .015f),
                i % 2 == 0 ? new Color(.08f, .25f, .15f) : new Color(.38f, .05f, .08f), false);
        Decorado.Mueble("DeskLight", h.planta, new Vector3(-7.4f, .77f, 15.2f), Vector3.back);
        Caja(h.planta, "Globo terráqueo (pie)", new Vector3(-9.5f, .45f, 13f), new Vector3(.08f, .9f, .08f), Madera, false);
        Decorado.Esfera(h.planta, "Globo terráqueo", new Vector3(-9.5f, 1.05f, 13f), Vector3.one * .45f, new Color(.25f, .45f, .55f));
        h.PonerSuelto("Chair1", new Vector3(-6.5f, 0, 16.2f), Vector3.back);
        h.PonerSuelto("Chair1", new Vector3(-3.4f, 0, 13.2f), Vector3.left);
        h.LuzPequeña(new Vector3(-7.4f, 1.2f, 15.2f));
        Decorado.Luz(h.planta, new Vector3(-6.5f, 3f, 15f), new Color(1f, .72f, .45f), 1.1f, 7f, true);
        Modelo("Mansion_LamparaAranaPequena", h.planta, new Vector3(-6.5f, h.alturaTecho, 15f), Vector3.forward);
        h.Pintar(ParedVerde);
        h.Rodapies(Madera);
        ObjetoMision("libro_falso_biblioteca", "Un libro que no es un libro: dentro, una llave pequeña", new Vector3(-1.4f, 1.45f, 16.6f), alta, new Vector3(.05f, .28f, .2f), new Color(.38f, .05f, .08f));
        PuntoCinematica("Biblioteca · mesa de lectura", alta, new Vector3(-6.5f, 0, 16.2f), new Vector3(-6.5f, 0, 13f));
    }

    static void Despacho()
    {
        Habitacion h = Estancia(alta, "despacho", "Despacho privado del presidente", 4f, Ancho, 0f, 10f);
        h.ReservarPuerta(new Vector3(8f, 0, 10f), InteriorEdificio.AnchoPuerta);
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        h.Alfombra(new Vector3(8f, 0, 4.2f), new Vector2(3.6f, 4.2f), "Alfombra_Persa");
        // Escritorio presidencial de espaldas a la ventana, mirando a la puerta
        Modelo("Mansion_EscritorioPresidencial", h.planta, new Vector3(8f, 0, 2.2f), Vector3.forward);
        h.Reservar(new Bounds(new Vector3(8f, 1, 2.2f), new Vector3(2.4f, 2, 1.6f)));
        h.PonerSuelto("Chair1", new Vector3(8f, 0, 1.2f), Vector3.forward);
        h.PonerSuelto("Chair1", new Vector3(7.3f, 0, 3.6f), Vector3.back);
        h.PonerSuelto("Chair1", new Vector3(8.7f, 0, 3.6f), Vector3.back);
        // Sobre el escritorio: ordenador, teléfono, lámpara, papeles, pluma y una foto
        Caja(h.planta, "Monitor", new Vector3(8.55f, 1.0f, 2.35f), new Vector3(.55f, .34f, .04f), new Color(.05f, .05f, .06f), false);
        Caja(h.planta, "Pantalla", new Vector3(8.55f, 1.0f, 2.37f), new Vector3(.5f, .29f, .005f), new Color(.15f, .3f, .45f), false);
        Caja(h.planta, "Teléfono", new Vector3(7.2f, .81f, 2.4f), new Vector3(.22f, .06f, .18f), new Color(.6f, .08f, .08f), false);
        Decorado.Mueble("DeskLight", h.planta, new Vector3(7.25f, .78f, 1.95f), Vector3.forward);
        for (int i = 0; i < 4; i++)
            Caja(h.planta, "Folio", new Vector3(7.8f + i * .06f, .785f + i * .003f, 2.3f + i * .03f), new Vector3(.21f, .002f, .297f), new Color(.96f, .95f, .9f), false)
                .localRotation = Quaternion.Euler(0, i * 7f - 10f, 0);
        Caja(h.planta, "Pluma", new Vector3(8.1f, .79f, 2.55f), new Vector3(.14f, .012f, .012f), Dorado, false);
        Decorado.Cuadro(h.planta, new Vector3(9.2f, .9f, 1.85f), Vector3.forward, new Vector2(.18f, .14f), Decorado.MaterialDe("Foto_Pareja"), Dorado);
        // Estanterías, archivadores, bandera y cuadros
        Modelo("Mansion_EstanteriaBiblioteca_1", h.planta, new Vector3(11.75f, 0, 4.2f), Vector3.left);
        Modelo("Mansion_EstanteriaBiblioteca_3", h.planta, new Vector3(11.75f, 0, 6f), Vector3.left);
        Modelo("Mansion_Archivador", h.planta, new Vector3(4.3f, 0, 8.5f), Vector3.right);
        Modelo("Mansion_Archivador", h.planta, new Vector3(4.3f, 0, 7.9f), Vector3.right);
        h.Reservar(new Bounds(new Vector3(11.7f, 1, 5.1f), new Vector3(.6f, 2, 3.6f)));
        h.Reservar(new Bounds(new Vector3(4.4f, 1, 8.2f), new Vector3(.7f, 2, 1.4f)));
        Caja(h.planta, "Mástil", new Vector3(10.6f, 1.2f, .5f), new Vector3(.05f, 2.4f, .05f), Dorado, false);
        Caja(h.planta, "Bandera", new Vector3(10.95f, 1.9f, .5f), new Vector3(.65f, .9f, .02f), new Color(.1f, .2f, .45f), false);
        Decorado.Cuadro(h.planta, new Vector3(4.02f, 2f, 4f), Vector3.right, new Vector2(1.1f, .8f), Decorado.MaterialDe("Cuadro_Paisaje"), Dorado);
        Caja(h.planta, "Caja fuerte (cerrada)", new Vector3(4.35f, .4f, 1.0f), new Vector3(.5f, .8f, .6f), new Color(.2f, .2f, .22f), true);
        h.Cortinas(0, 6.5f, 1.4f);
        h.Cortinas(0, 10f, 1.4f);
        h.PlantaEnEsquina();
        // Luz seria: lámpara de mesa cálida y poca luz general
        h.LuzPequeña(new Vector3(7.25f, 1.25f, 1.95f));
        Decorado.Luz(h.planta, new Vector3(8f, 3f, 5f), new Color(.95f, .85f, .7f), .7f, 7f, true);
        h.Pintar(new Color(.28f, .2f, .16f));
        h.Rodapies(Madera);
        ObjetoMision("doc_agenda_presidente", "Agenda del presidente: una cita cada martes en el polígono", new Vector3(7.6f, .79f, 2.1f), alta, new Vector3(.2f, .03f, .28f), new Color(.15f, .1f, .08f));
        ObjetoMision("telefono_despacho", "Teléfono del despacho: último número marcado", new Vector3(7.2f, .79f, 2.4f), alta, new Vector3(.22f, .06f, .18f), new Color(.6f, .08f, .08f));
        ObjetoMision("caja_fuerte_despacho", "Caja fuerte: necesita la llave de la biblioteca", new Vector3(4.35f, 0, 1.0f), alta, new Vector3(.52f, .82f, .62f), new Color(.2f, .2f, .22f));
        PuntoCinematica("Despacho · presidente sentado", alta, new Vector3(8f, 0, 1.2f), new Vector3(8f, 0, 4f));
        PuntoCinematica("Despacho · visitante", alta, new Vector3(8f, 0, 4.4f), new Vector3(8f, 0, 1f));
        PuntoCinematica("Despacho · cámara sobre el hombro", alta, new Vector3(8.6f, 1.65f, 5.2f), new Vector3(8f, 1.2f, 1.2f));
    }

    static void Invitados(string nombre, string id, float x0, float x1, Color pared, bool doble)
    {
        Habitacion h = Estancia(alta, id, nombre, x0, x1, 12f, Fondo);
        h.ReservarPuerta(new Vector3(x0 < 0 ? 2.25f : 8.75f, 0, 12f), InteriorEdificio.AnchoPuerta);
        h.Dormitorio(1, false);
        if (doble) h.PonerDondeQuepa("Desk", 3);
        else h.EstanteriaLibros(2, 15f);
        h.Pintar(pared);
        h.Rodapies(Blanco);
    }

    static void PasilloAlto()
    {
        Habitacion h = Estancia(alta, "pasillo_alto", "Galería y pasillo", -Ancho, Ancho, 9.44f, 12f);
        h.paredAbierta[0] = true;
        h.Suelo("Suelo_ParquetOscuro", 1.6f);
        h.Alfombra(new Vector3(-8f, 0, 11f), new Vector2(7f, 1.1f), "Alfombra_Rayas");
        h.Alfombra(new Vector3(8f, 0, 11f), new Vector2(7f, 1.1f), "Alfombra_Rayas");
        for (int i = 0; i < 4; i++)
        {
            Decorado.Luz(h.planta, new Vector3(-9f + i * 6f, 3.1f, 11f), new Color(1f, .82f, .6f), .7f, 4.5f, false);
        }
        h.CuadroEnPared(2, 11f, "Foto_Pareja", new Vector2(.5f, .4f));
        h.CuadroEnPared(3, 11f, "Cuadro_Paisaje", new Vector2(.7f, .5f));
    }

    // ───────────────────────────── Sótano ─────────────────────────────

    static void Garaje()
    {
        Habitacion h = Estancia(sotano, "garaje", "Garaje privado", -Ancho, -1f, 0f, 18f);
        h.ReservarPuerta(new Vector3(-6.5f, 0, 18f), 3f);
        h.Suelo("Suelo_BaldosaGris", 2f);
        // Plazas pintadas en el suelo, columnas de hormigón y estanterías con herramientas
        for (int i = 0; i < 4; i++)
        {
            float z = 2f + i * 3.6f;
            Caja(h.planta, "Línea de plaza", new Vector3(-6.5f, .01f, z), new Vector3(9.5f, .005f, .08f), new Color(.9f, .8f, .2f), false);
            Caja(h.planta, "Columna", new Vector3(-6.5f, Alto * .5f, z), new Vector3(.4f, Alto, .4f), Hormigon, true);
        }
        for (int i = 0; i < 3; i++)
        {
            Caja(h.planta, "Estantería metálica", new Vector3(-1.4f, 1f, 3f + i * 4f), new Vector3(.5f, 2f, 1.8f), new Color(.3f, .32f, .35f), true);
            for (int b = 0; b < 3; b++)
                Caja(h.planta, "Caja", new Vector3(-1.4f, .5f + b * .62f, 2.6f + i * 4f + (b % 2) * .6f), new Vector3(.4f, .35f, .45f), new Color(.55f, .4f, .25f), false);
        }
        Caja(h.planta, "Banco de trabajo", new Vector3(-11.6f, .45f, 16f), new Vector3(.7f, .9f, 2.4f), new Color(.45f, .3f, .18f), true);
        Caja(h.planta, "Panel de herramientas", new Vector3(-11.97f, 1.6f, 16f), new Vector3(.04f, .9f, 2.2f), new Color(.2f, .25f, .3f), false);
        CochesDecorativos(h.planta);
        for (int i = 0; i < 3; i++)
            Decorado.Luz(h.planta, new Vector3(-6.5f, 3.2f, 3.5f + i * 5.5f), new Color(.92f, .96f, 1f), 1.3f, 9f, false);
        h.Pintar(Hormigon);
        PuntoCinematica("Garaje · entre los coches", sotano, new Vector3(-6.5f, 0, 9f), new Vector3(-9f, 0, 9f));
    }

    // Coches de lujo solo de decoración: se copian los modelos de la escena y se les quita todo lo que conduce
    // o se guarda, para no tocar el sistema de vehículos (los originales siguen en la calle como siempre).
    static void CochesDecorativos(Transform planta)
    {
        List<GameObject> modelos = new List<GameObject>();
        foreach (Transform t in Object.FindObjectsByType<Transform>())
        {
            // Los deportivos de la ciudad se llaman "Deportivo · ..." (son los que tienen Rigidbody)
            if (t.name.StartsWith("Deportivo") && t.GetComponent<Rigidbody>() != null && modelos.Count < 3)
                modelos.Add(t.gameObject);
        }
        float[] zs = { 3.8f, 7.4f, 11f };
        for (int i = 0; i < modelos.Count; i++)
        {
            GameObject copia = Object.Instantiate(modelos[i], planta);
            copia.name = "Coche de exposición · " + modelos[i].name;
            foreach (MonoBehaviour m in copia.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (WheelCollider w in copia.GetComponentsInChildren<WheelCollider>(true)) Object.DestroyImmediate(w);
            foreach (Joint j in copia.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(j);
            foreach (AudioSource a in copia.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            foreach (Rigidbody r in copia.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            copia.transform.localScale = modelos[i].transform.lossyScale;
            copia.transform.localPosition = new Vector3(-9.3f, 0, zs[i]);
            copia.transform.localRotation = Quaternion.LookRotation(Vector3.right);
        }
    }

    static void Bodega()
    {
        Habitacion h = Estancia(sotano, "bodega", "Bodega", 4f, Ancho, 0f, 18f);
        h.ReservarPuerta(new Vector3(8f, 0, 18f), PuertaAncha);
        h.Suelo("Suelo_BaldosaCocina", 1.2f);
        for (int i = 0; i < 4; i++)
        {
            Modelo("Mansion_Botellero", h.planta, new Vector3(11.75f, 0, 2f + i * 2f), Vector3.left);
            Modelo("Mansion_Botellero", h.planta, new Vector3(4.25f, 0, 2f + i * 2f), Vector3.right);
        }
        // Barriles y mesa de cata
        for (int i = 0; i < 4; i++)
        {
            Transform barril = Decorado.Cilindro(h.planta, "Barril", new Vector3(5f + i * 1.1f, .45f, 16.9f), .8f, 1f, new Color(.42f, .26f, .14f));
            barril.localRotation = Quaternion.Euler(90, 0, 0);
            Decorado.Cilindro(h.planta, "Aro", new Vector3(5f + i * 1.1f, .45f, 16.6f), .84f, .05f, new Color(.2f, .2f, .2f)).localRotation = Quaternion.Euler(90, 0, 0);
        }
        Caja(h.planta, "Mesa de cata", new Vector3(8f, .9f, 12.5f), new Vector3(1.6f, .06f, .9f), new Color(.3f, .18f, .1f), true);
        Caja(h.planta, "Barrica (pie)", new Vector3(8f, .45f, 12.5f), new Vector3(.6f, .9f, .6f), new Color(.42f, .26f, .14f), false);
        for (int i = 0; i < 3; i++)
            Caja(h.planta, "Copa", new Vector3(7.6f + i * .3f, 1.0f, 12.5f), new Vector3(.05f, .14f, .05f), new Color(.85f, .9f, .95f), false);
        Caja(h.planta, "Caja de vino", new Vector3(10f, .2f, 14.5f), new Vector3(.6f, .4f, .4f), new Color(.55f, .4f, .25f), false);
        for (int i = 0; i < 4; i++)
            Decorado.Luz(h.planta, new Vector3(8f, 2.8f, 2f + i * 4.5f), new Color(1f, .62f, .32f), .9f, 5f, false);
        h.Pintar(ParedPiedra);
    }

    static void Archivo()
    {
        Habitacion h = Estancia(sotano, "archivo", "Archivo privado", -Ancho, -4f, 20.5f, FondoSotano);
        h.ReservarPuerta(new Vector3(-8f, 0, 20.5f), InteriorEdificio.AnchoPuerta);
        h.Suelo("Suelo_Linoleo", 1.5f);
        for (int i = 0; i < 6; i++)
            Modelo("Mansion_Archivador", h.planta, new Vector3(-11.4f + i * .55f, 0, 26.6f), Vector3.back);
        for (int i = 0; i < 3; i++)
        {
            Caja(h.planta, "Estantería de cajas", new Vector3(-4.4f, 1.1f, 22f + i * 1.7f), new Vector3(.5f, 2.2f, 1.5f), new Color(.35f, .36f, .38f), true);
            for (int b = 0; b < 4; b++)
                Caja(h.planta, "Caja de archivo", new Vector3(-4.4f, .3f + b * .52f, 21.7f + i * 1.7f + (b % 2) * .5f), new Vector3(.4f, .3f, .38f), new Color(.75f, .65f, .45f), false);
        }
        Caja(h.planta, "Mesa", new Vector3(-8f, .74f, 23.6f), new Vector3(1.6f, .06f, .8f), new Color(.4f, .4f, .42f), true);
        Decorado.Mueble("DeskLight", h.planta, new Vector3(-8.5f, .77f, 23.6f), Vector3.back);
        Decorado.Luz(h.planta, new Vector3(-8f, 2.9f, 23.6f), new Color(.82f, .9f, 1f), .9f, 6f, false);
        h.Pintar(new Color(.6f, .64f, .66f));
        ObjetoMision("carpeta_nombre_familia", "Carpeta con el apellido del protagonista", new Vector3(-7.8f, .77f, 23.5f), sotano, new Vector3(.24f, .04f, .32f), new Color(.75f, .6f, .2f));
        ObjetoMision("plano_mansion", "Planos de la mansión (se añaden al móvil)", new Vector3(-8.4f, .77f, 23.8f), sotano, new Vector3(.42f, .01f, .3f), new Color(.2f, .35f, .6f));
        PuntoCinematica("Archivo · descubrimiento", sotano, new Vector3(-8f, 0, 22.6f), new Vector3(-8f, 0, 24f));
    }

    static void SalaSeguridad()
    {
        Habitacion h = Estancia(sotano, "seguridad", "Sala de seguridad", -4f, 4f, 20.5f, FondoSotano);
        h.ReservarPuerta(new Vector3(0f, 0, 20.5f), InteriorEdificio.AnchoPuerta);
        h.Suelo("Suelo_Linoleo", 1.5f);
        // Pared de monitores (ficticios) y dos puestos
        Material pantalla = Decorado.Brillo(new Color(.25f, .55f, .7f), 1.2f);
        for (int fila = 0; fila < 3; fila++)
            for (int col = 0; col < 5; col++)
            {
                Vector3 c = new Vector3(-2.4f + col * 1.2f, 1.2f + fila * .65f, FondoSotano - .1f);
                Caja(h.planta, "Monitor", c, new Vector3(1.1f, .6f, .08f), new Color(.05f, .05f, .06f), false);
                Decorado.Caja(h.planta, "Imagen de cámara", c + Vector3.back * .045f, new Vector3(1f, .52f, .01f), pantalla, false);
            }
        Caja(h.planta, "Mesa de control", new Vector3(0, .74f, 25.4f), new Vector3(5f, .06f, .8f), new Color(.2f, .2f, .22f), true);
        Caja(h.planta, "Consola", new Vector3(0, .8f, 25.5f), new Vector3(2.4f, .06f, .4f), new Color(.1f, .1f, .1f), false);
        h.PonerSuelto("Chair1", new Vector3(-1f, 0, 24.4f), Vector3.forward);
        h.PonerSuelto("Chair1", new Vector3(1f, 0, 24.4f), Vector3.forward);
        Decorado.Luz(h.planta, new Vector3(0, 2.4f, 25.5f), new Color(.4f, .7f, 1f), 1.1f, 6f, false);
        Decorado.Luz(h.planta, new Vector3(0, 3f, 22f), new Color(.85f, .9f, 1f), .6f, 5f, false);
        h.Pintar(new Color(.3f, .33f, .36f));
        ObjetoMision("grabacion_seguridad", "Grabación de la noche del secuestro (en el puesto de control)", new Vector3(0, .83f, 25.5f), sotano, new Vector3(.3f, .04f, .2f), new Color(.1f, .4f, .2f));
    }

    static void Mantenimiento()
    {
        Habitacion h = Estancia(sotano, "mantenimiento", "Cuarto de mantenimiento", 4f, Ancho, 20.5f, FondoSotano);
        h.ReservarPuerta(new Vector3(8f, 0, 20.5f), InteriorEdificio.AnchoPuerta);
        h.Suelo("Suelo_BaldosaGris", 1.5f);
        // Tuberías por el techo, caldera, estanterías con productos de limpieza, cubos y escobas
        for (int i = 0; i < 3; i++)
            Decorado.Cilindro(h.planta, "Tubería", new Vector3(8f, 3.2f - i * .18f, 21f + i * .3f), .12f, 8f, new Color(.5f, .45f, .4f)).localRotation = Quaternion.Euler(0, 0, 90);
        Caja(h.planta, "Caldera", new Vector3(11.4f, 1f, 25.8f), new Vector3(1f, 2f, .9f), new Color(.85f, .85f, .82f), true);
        Caja(h.planta, "Estantería", new Vector3(4.4f, 1f, 24f), new Vector3(.5f, 2f, 2f), new Color(.3f, .32f, .35f), true);
        Color[] botes = { new Color(.2f, .5f, .9f), new Color(.9f, .85f, .2f), new Color(.9f, .3f, .3f), Blanco };
        for (int b = 0; b < 12; b++)
            Caja(h.planta, "Producto de limpieza", new Vector3(4.45f, .4f + (b / 4) * .6f, 23.3f + (b % 4) * .4f), new Vector3(.12f, .25f, .12f), botes[b % 4], false);
        Decorado.Cilindro(h.planta, "Cubo", new Vector3(6f, .17f, 26.4f), .3f, .34f, new Color(.2f, .4f, .8f));
        Caja(h.planta, "Escoba", new Vector3(6.6f, .7f, 26.8f), new Vector3(.03f, 1.4f, .03f), new Color(.55f, .4f, .2f), false);
        Caja(h.planta, "Fregona", new Vector3(6.9f, .7f, 26.8f), new Vector3(.03f, 1.4f, .03f), new Color(.7f, .7f, .7f), false);
        Caja(h.planta, "Caja de herramientas", new Vector3(9f, .12f, 26.5f), new Vector3(.5f, .24f, .25f), new Color(.75f, .1f, .1f), false);
        Decorado.Luz(h.planta, new Vector3(8f, 2.9f, 23.5f), new Color(1f, .98f, .92f), .9f, 6f, false);
        h.Pintar(new Color(.65f, .66f, .62f));
    }

    static void PasilloSotano()
    {
        Habitacion h = Estancia(sotano, "pasillo_sotano", "Pasillo del sótano", -Ancho, Ancho, 18f, 20.5f);
        h.Suelo("Suelo_BaldosaGris", 1.5f);
        for (int i = 0; i < 4; i++)
            Decorado.Luz(h.planta, new Vector3(-9f + i * 6f, 3f, 19.2f), new Color(.95f, .95f, .92f), .7f, 5f, false);
    }


    // Puertas de verdad en los huecos de una hoja (los pasos dobles de 2,2 m quedan como arcos abiertos)
    static void Puertas()
    {
        GameObject interior = PrepararPuertas.Prefab("Puerta_Interior");
        GameObject madera = PrepararPuertas.Prefab("Puerta_Casa");
        if (interior == null || madera == null) return;
        PuertaInteractiva calle = InteriorEdificio.PuertaDePaso(baja, madera, new Vector3(0, 0, -.07f), Vector3.back, false, false);
        calle.name = "Puerta de la calle";
        calle.soloPorCodigo = true;
        calle.transform.localScale = new Vector3(1.42f * 1.8f / InteriorEdificio.AnchoPuerta, 1.27f, 1f);
        Caja(baja, "Exterior tras la puerta", new Vector3(0, 1.3f, -.45f), new Vector3(2f, 2.6f, .05f), new Color(.55f, .7f, .85f), false);
        foreach (Paso p in pasos)
        {
            if (Mathf.Abs(p.ancho - InteriorEdificio.AnchoPuerta) > .01f) continue;
            Transform planta = p.planta == 0 ? baja : (p.planta == 1 ? alta : sotano);
            Vector3 mira = p.enX ? Vector3.back : Vector3.left;
            bool llave = p.planta == -1 && p.punto.x < -6f;   // el archivo privado está cerrado con llave
            PuertaInteractiva puerta = InteriorEdificio.PuertaDePaso(planta, p.planta == -1 ? interior : madera, p.punto, mira, false, llave);
            puerta.name = llave ? "Puerta del archivo (con llave)" : "Puerta";
            Caja(planta, "Umbral", p.punto + Vector3.up * .012f, p.enX ? new Vector3(p.ancho, .024f, .2f) : new Vector3(.2f, .024f, p.ancho), Madera, false);
        }
    }

    // ───────────────────────────── Entrada ─────────────────────────────

    static EdificioVisitable Entrada(Transform edificio, Vector3 puerta)
    {
        GameObject entrada = new GameObject(NombreEntrada);
        entrada.transform.SetParent(edificio, true);
        // La fachada mira al este (+X del mundo)
        entrada.transform.SetPositionAndRotation(puerta + Vector3.right * .08f, Quaternion.LookRotation(Vector3.right));
        GameObject prefab = PrepararPuertas.Prefab("Puerta_Casa");
        PuertaInteractiva control = null;
        if (prefab != null)
        {
            GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(prefab, entrada.transform);
            p.name = "Puerta";
            p.transform.localPosition = Vector3.zero;
            p.transform.localRotation = Quaternion.identity;
            p.transform.localScale = new Vector3(1.42f, 1.27f, 1f);
            control = p.GetComponent<PuertaInteractiva>();
            control.soloPorCodigo = true;
            control.abrirAlAcercarse = false;
            control.cerradaConLlave = false;
        }
        EdificioVisitable datos = edificio.gameObject.AddComponent<EdificioVisitable>();
        datos.nombre = "Mansión del presidente";
        datos.tipo = TipoEdificio.Casa;
        datos.plantas = 2;
        datos.entrarCaminando = true;
        datos.estilo = EstiloVivienda.Lujo;
        if (control != null) datos.puertas = new[] { control };
        datos.umbral = entrada.transform;
        datos.interiorFijo = raiz;
        return datos;
    }

    // ───────────────────────────── Planos (SVG) ─────────────────────────────
    // Se dibujan con las mismas medidas con las que se ha construido: si cambia el edificio, cambia el plano.
    // Versión de desarrollo (con identificadores) y versión para el jugador (estética de plano, sin pistas).

    static void EscribirPlanos()
    {
        Directory.CreateDirectory(Planos);
        string[] nombres = { "Sotano", "PlantaBaja", "PrimeraPlanta" };
        string[] titulos = { "SÓTANO", "PLANTA BAJA", "PRIMERA PLANTA" };
        for (int planta = -1; planta <= 1; planta++)
        {
            File.WriteAllText(Planos + "Mansion_" + nombres[planta + 1] + "_Desarrollo.svg", Svg(planta, titulos[planta + 1], true), Encoding.UTF8);
            File.WriteAllText(Planos + "Mansion_" + nombres[planta + 1] + "_Jugador.svg", Svg(planta, titulos[planta + 1], false), Encoding.UTF8);
        }
        AssetDatabase.Refresh();
    }

    static string Svg(int planta, string titulo, bool desarrollo)
    {
        const float escala = 30f;      // 30 px por metro
        const float margen = 60f;
        float fondo = planta == -1 ? FondoSotano : Fondo;
        float ancho = Ancho * 2 * escala + margen * 2;
        float alto = fondo * escala + margen * 2 + 40;
        string fondoColor = desarrollo ? "#ffffff" : "#123a5c";
        string linea = desarrollo ? "#222222" : "#e8f1f8";
        StringBuilder s = new StringBuilder();
        s.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"" + ancho + "\" height=\"" + alto + "\" font-family=\"Arial\">\n");
        s.Append("<rect width=\"100%\" height=\"100%\" fill=\"" + fondoColor + "\"/>\n");
        if (!desarrollo)
            for (float x = 0; x < ancho; x += escala)
                s.Append("<line x1=\"" + x + "\" y1=\"0\" x2=\"" + x + "\" y2=\"" + alto + "\" stroke=\"#1d4a70\" stroke-width=\"1\"/>\n");
        s.Append("<text x=\"" + margen + "\" y=\"36\" font-size=\"22\" fill=\"" + linea + "\" font-weight=\"bold\">MANSIÓN · " + titulo + "</text>\n");
        // El plano se dibuja visto desde arriba con la fachada abajo (z = 0 abajo)
        foreach (Sala sala in salas)
        {
            if (sala.planta != planta) continue;
            float x = margen + (sala.x0 + Ancho) * escala;
            float y = margen + 40 + (fondo - sala.z1) * escala;
            float w = (sala.x1 - sala.x0) * escala;
            float h = (sala.z1 - sala.z0) * escala;
            string relleno = desarrollo ? "#f3efe6" : "none";
            s.Append("<rect x=\"" + x + "\" y=\"" + y + "\" width=\"" + w + "\" height=\"" + h + "\" fill=\"" + relleno + "\" stroke=\"" + linea + "\" stroke-width=\"3\"/>\n");
            float cx = x + w * .5f, cy = y + h * .5f;
            s.Append("<text x=\"" + cx + "\" y=\"" + cy + "\" font-size=\"13\" text-anchor=\"middle\" fill=\"" + linea + "\">" + sala.nombre + "</text>\n");
            if (desarrollo)
                s.Append("<text x=\"" + cx + "\" y=\"" + (cy + 16) + "\" font-size=\"10\" text-anchor=\"middle\" fill=\"#a33\">" + sala.id
                    + "  (" + (sala.x1 - sala.x0).ToString("0.#") + " x " + (sala.z1 - sala.z0).ToString("0.#") + " m)</text>\n");
        }
        // Puertas: un hueco del color del fondo sobre la línea de la pared
        foreach (Paso p in pasos)
        {
            if (p.planta != planta) continue;
            float px = margen + (p.punto.x + Ancho) * escala;
            float py = margen + 40 + (fondo - p.punto.z) * escala;
            float medio = p.ancho * escala * .5f;
            if (p.enX) s.Append("<line x1=\"" + (px - medio) + "\" y1=\"" + py + "\" x2=\"" + (px + medio) + "\" y2=\"" + py + "\" stroke=\"" + (desarrollo ? "#c8a24a" : "#f2c14e") + "\" stroke-width=\"6\"/>\n");
            else s.Append("<line x1=\"" + px + "\" y1=\"" + (py - medio) + "\" x2=\"" + px + "\" y2=\"" + (py + medio) + "\" stroke=\"" + (desarrollo ? "#c8a24a" : "#f2c14e") + "\" stroke-width=\"6\"/>\n");
        }
        // Objetos de misión solo en la versión de desarrollo
        if (desarrollo)
            foreach (Transform t in misiones)
            {
                float y0 = t.localPosition.y;
                int p = y0 < -1f ? -1 : (y0 > 3f ? 1 : 0);
                if (p != planta) continue;
                float px = margen + (t.localPosition.x + Ancho) * escala;
                float py = margen + 40 + (fondo - t.localPosition.z) * escala;
                s.Append("<circle cx=\"" + px + "\" cy=\"" + py + "\" r=\"6\" fill=\"#d22\"/>\n");
                s.Append("<text x=\"" + (px + 8) + "\" y=\"" + (py - 6) + "\" font-size=\"9\" fill=\"#d22\">" + t.name.Replace("Misión · ", "") + "</text>\n");
            }
        s.Append("<text x=\"" + margen + "\" y=\"" + (alto - 16) + "\" font-size=\"11\" fill=\"" + linea + "\">Fachada principal (este) abajo · 1 cuadro = 1 m · puertas en amarillo</text>\n");
        s.Append("</svg>\n");
        return s.ToString();
    }
}
