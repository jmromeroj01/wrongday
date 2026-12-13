using System.Collections.Generic;
using UnityEngine;

// Ayudas para amueblar interiores con el pack "House Interior" (nappin) y con piezas sencillas.
// Se usa en el juego (InteriorEdificio) y desde el editor (casa del protagonista), por eso
// los objetos se borran con Quitar(), que funciona en los dos casos.
//
// Los muebles del pack miran hacia su eje +X y tienen la parte de atrás en el pivote.
// Están modelados más grandes que nuestro mundo: con EscalaPack quedan a la medida del jugador (2 m).
public static class Decorado
{
    public const float EscalaPack = .64f;

    // Catálogo: lo rellena GestorEdificios (en el juego) o el editor antes de construir
    public static GameObject[] muebles = new GameObject[0];
    public static Material[] materiales = new Material[0];

    static readonly Dictionary<int, Material> colores = new Dictionary<int, Material>();

    // ───────────────────────────── Catálogo ─────────────────────────────

    public static GameObject Prefab(string nombre)
    {
        string buscado = "(Prb)" + nombre;
        foreach (GameObject mueble in muebles)
            if (mueble != null && mueble.name == buscado) return mueble;
        Debug.LogWarning("No está el mueble " + nombre + " en el catálogo de interiores.");
        return null;
    }

    public static Material MaterialDe(string nombre)
    {
        foreach (Material material in materiales)
            if (material != null && material.name == nombre) return material;
        return null;
    }

    // Material liso de un color (uno por color, se reutilizan)
    public static Material Color(Color color)
    {
        int clave = Mathf.RoundToInt(color.r * 50) * 10000 + Mathf.RoundToInt(color.g * 50) * 100 + Mathf.RoundToInt(color.b * 50);
        Material material;
        if (colores.TryGetValue(clave, out material) && material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color;
        material.SetFloat("_Smoothness", .25f);
        colores[clave] = material;
        return material;
    }

    // Material que brilla (pantallas, bombillas, cristal de las ventanas)
    public static Material Brillo(Color color, float intensidad)
    {
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * intensidad);
        return material;
    }

    // ───────────────────────────── Muebles del pack ─────────────────────────────

    // Coloca un mueble con su caja centrada en "centro" (x, z) y apoyado en centro.y.
    // "frente" es hacia dónde mira el mueble, en coordenadas del padre.
    public static Transform Mueble(string nombre, Transform padre, Vector3 centro, Vector3 frente)
    {
        return Mueble(nombre, padre, centro, frente, 1f);
    }

    public static Transform Mueble(string nombre, Transform padre, Vector3 centro, Vector3 frente, float tamaño)
    {
        GameObject prefab = Prefab(nombre);
        if (prefab == null) return null;
        GameObject objeto = Object.Instantiate(prefab, padre);
        objeto.name = nombre;
        objeto.transform.localScale = Vector3.one * EscalaPack * tamaño;
        objeto.transform.localRotation = Quaternion.Euler(0, Giro(frente), 0);
        objeto.transform.localPosition = Vector3.zero;

        Bounds caja = CajaLocal(objeto.transform, padre);
        Vector3 ajuste = new Vector3(centro.x - caja.center.x, centro.y - caja.min.y, centro.z - caja.center.z);
        objeto.transform.localPosition = ajuste;
        QuitarColisionesPequeñas(objeto);
        return objeto.transform;
    }

    // Igual, pero con la espalda pegada a una pared. "pared" es un punto de la pared (a la altura del suelo)
    // y "frente" la dirección hacia dentro de la habitación.
    public static Transform ContraPared(string nombre, Transform padre, Vector3 pared, Vector3 frente)
    {
        return ContraPared(nombre, padre, pared, frente, 1f);
    }

    public static Transform ContraPared(string nombre, Transform padre, Vector3 pared, Vector3 frente, float tamaño)
    {
        Transform objeto = Mueble(nombre, padre, pared, frente, tamaño);
        if (objeto == null) return null;
        Bounds caja = CajaLocal(objeto, padre);
        float fondo = Mathf.Abs(Vector3.Dot(caja.size, new Vector3(Mathf.Abs(frente.x), 0, Mathf.Abs(frente.z))));
        objeto.localPosition += frente.normalized * (fondo * .5f + .015f);
        return objeto;
    }

    // Objeto colgado en la pared (espejos, apliques): "altura" es la del centro del objeto
    public static Transform EnPared(string nombre, Transform padre, Vector3 pared, Vector3 frente, float altura)
    {
        Transform objeto = ContraPared(nombre, padre, pared, frente);
        if (objeto == null) return null;
        Bounds caja = CajaLocal(objeto, padre);
        objeto.localPosition += Vector3.up * (altura - caja.center.y);
        return objeto;
    }

    // Lámpara de techo: la parte de arriba toca el techo
    public static Transform DelTecho(string nombre, Transform padre, Vector3 punto, float alturaTecho, float tamaño)
    {
        Transform objeto = Mueble(nombre, padre, punto, Vector3.right, tamaño);
        if (objeto == null) return null;
        Bounds caja = CajaLocal(objeto, padre);
        objeto.localPosition += Vector3.up * (alturaTecho - caja.max.y);
        return objeto;
    }

    // Pone un objeto encima de un mueble: busca con un rayo la superficie real del mueble en ese punto
    public static Transform Encima(string nombre, Transform padre, Transform apoyo, Vector3 punto, Vector3 frente)
    {
        float altura = AlturaEncima(apoyo, padre, punto);
        return Mueble(nombre, padre, new Vector3(punto.x, altura, punto.z), frente);
    }

    public static float AlturaEncima(Transform apoyo, Transform padre, Vector3 punto)
    {
        Physics.SyncTransforms();
        Vector3 arriba = padre.TransformPoint(new Vector3(punto.x, 4f, punto.z));
        float mejor = -1f;
        foreach (Collider colision in apoyo.GetComponentsInChildren<Collider>())
        {
            RaycastHit golpe;
            if (colision.Raycast(new Ray(arriba, Vector3.down), out golpe, 6f))
            {
                float y = padre.InverseTransformPoint(golpe.point).y;
                if (y > mejor) mejor = y;
            }
        }
        if (mejor < 0f) mejor = CajaLocal(apoyo, padre).max.y;   // por si el mueble no tiene colisión ahí
        return mejor;
    }

    // Caja que ocupa un objeto, medida en el espacio del padre
    public static Bounds CajaLocal(Transform objeto, Transform padre)
    {
        Bounds caja = new Bounds();
        bool primera = true;
        foreach (MeshFilter filtro in objeto.GetComponentsInChildren<MeshFilter>())
        {
            if (filtro.sharedMesh == null) continue;
            Bounds b = filtro.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 esquina = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = padre.InverseTransformPoint(filtro.transform.TransformPoint(esquina));
                if (primera) { caja = new Bounds(p, Vector3.zero); primera = false; }
                else caja.Encapsulate(p);
            }
        }
        return caja;
    }

    // Los objetos pequeños (jarrones, dispensadores...) no necesitan colisión: así el jugador no se engancha
    static void QuitarColisionesPequeñas(GameObject objeto)
    {
        Bounds caja = CajaLocal(objeto.transform, objeto.transform.parent);
        if (caja.size.x < .45f && caja.size.z < .45f && caja.size.y < 1f)
            foreach (Collider colision in objeto.GetComponentsInChildren<Collider>()) Quitar(colision);
    }

    // Ángulo para que el +X del mueble mire hacia "frente"
    public static float Giro(Vector3 frente)
    {
        return Mathf.Atan2(-frente.z, frente.x) * Mathf.Rad2Deg;
    }

    // ───────────────────────────── Piezas sencillas ─────────────────────────────

    public static Transform Caja(Transform padre, string nombre, Vector3 centro, Vector3 tamaño, Material material, bool colision)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        if (!colision) Quitar(pieza.GetComponent<Collider>());
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = centro;
        pieza.transform.localScale = tamaño;
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        return pieza.transform;
    }

    public static Transform Caja(Transform padre, string nombre, Vector3 centro, Vector3 tamaño, Color color, bool colision)
    {
        return Caja(padre, nombre, centro, tamaño, Color(color), colision);
    }

    public static Transform Cilindro(Transform padre, string nombre, Vector3 centro, float diametro, float alto, Color color)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pieza.name = nombre;
        Quitar(pieza.GetComponent<Collider>());
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = centro;
        pieza.transform.localScale = new Vector3(diametro, alto * .5f, diametro);
        pieza.GetComponent<Renderer>().sharedMaterial = Color(color);
        return pieza.transform;
    }

    public static Transform Esfera(Transform padre, string nombre, Vector3 centro, Vector3 tamaño, Color color)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pieza.name = nombre;
        Quitar(pieza.GetComponent<Collider>());
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = centro;
        pieza.transform.localScale = tamaño;
        pieza.GetComponent<Renderer>().sharedMaterial = Color(color);
        return pieza.transform;
    }

    // Plano horizontal (suelo, alfombra) o vertical (azulejos, papel pintado) con la textura repetida
    // cada "metrosPorTextura" metros, para que la escala no dependa del tamaño de la habitación.
    public static Transform Plano(Transform padre, string nombre, Vector3 centro, Vector2 tamaño, Vector3 normal,
        Material material, float metrosPorTextura)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = centro;
        // El plano se construye mirando hacia +Y y luego se gira hacia la normal pedida
        objeto.transform.localRotation = Quaternion.FromToRotation(Vector3.up, normal);
        Mesh malla = new Mesh();
        malla.name = "Plano " + nombre;
        float x = tamaño.x * .5f, z = tamaño.y * .5f;
        malla.vertices = new Vector3[] { new Vector3(-x, 0, -z), new Vector3(-x, 0, z), new Vector3(x, 0, z), new Vector3(x, 0, -z) };
        float u = tamaño.x / metrosPorTextura, v = tamaño.y / metrosPorTextura;
        malla.uv = new Vector2[] { new Vector2(0, 0), new Vector2(0, v), new Vector2(u, v), new Vector2(u, 0) };
        malla.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        malla.RecalculateTangents();
        objeto.AddComponent<MeshFilter>().sharedMesh = malla;
        objeto.AddComponent<MeshRenderer>().sharedMaterial = material;
        return objeto.transform;
    }

    // Suelo con textura y su colisión (una caja delgada justo debajo)
    public static Transform Suelo(Transform padre, string nombre, Vector3 centro, Vector2 tamaño, Material material, float metrosPorTextura)
    {
        Transform plano = Plano(padre, nombre, centro, tamaño, Vector3.up, material, metrosPorTextura);
        BoxCollider colision = plano.gameObject.AddComponent<BoxCollider>();
        colision.center = new Vector3(0, -.1f, 0);
        colision.size = new Vector3(tamaño.x, .2f, tamaño.y);
        return plano;
    }

    // Cuadro o foto: marco de madera y un lienzo con un material (puede ser una textura)
    public static Transform Cuadro(Transform padre, Vector3 centro, Vector3 frente, Vector2 tamaño, Material lienzo, Color marco)
    {
        Transform grupo = new GameObject("Cuadro").transform;
        grupo.SetParent(padre, false);
        grupo.localPosition = centro;
        grupo.localRotation = Quaternion.LookRotation(frente);
        Caja(grupo, "Marco", new Vector3(0, 0, .015f), new Vector3(tamaño.x + .08f, tamaño.y + .08f, .03f), marco, false);
        Transform tela = Plano(grupo, "Lienzo", new Vector3(0, 0, .032f), tamaño, Vector3.forward, lienzo, Mathf.Max(tamaño.x, tamaño.y));
        // El plano repite la textura según el lado mayor: se ajusta para que la imagen salga entera
        Mesh malla = tela.GetComponent<MeshFilter>().sharedMesh;
        // Ojo: el plano se gira 90° para ponerlo de pie y su eje V acaba apuntando hacia abajo.
        // Por eso la V va de 1 (abajo) a 0 (arriba); antes estaba al revés y las fotos salían boca abajo.
        malla.uv = new Vector2[] { new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1) };
        return grupo;
    }

    // Fila de libros sobre una balda: "inicio" es el extremo izquierdo, "eje" la dirección de la fila
    public static void Libros(Transform padre, Vector3 inicio, Vector3 eje, float largo, System.Random azar)
    {
        Color[] tapas = { new Color(.55f, .12f, .1f), new Color(.12f, .25f, .45f), new Color(.2f, .38f, .2f),
            new Color(.75f, .6f, .25f), new Color(.85f, .82f, .75f), new Color(.3f, .2f, .35f), new Color(.15f, .15f, .15f) };
        Vector3 lado = Vector3.Cross(Vector3.up, eje);
        float recorrido = 0f;
        while (recorrido < largo - .05f)
        {
            float grosor = .03f + (float)azar.NextDouble() * .035f;
            float alto = .17f + (float)azar.NextDouble() * .1f;
            if (azar.NextDouble() < .12) { recorrido += .06f; continue; }   // hueco
            Vector3 centro = inicio + eje * (recorrido + grosor * .5f) + Vector3.up * alto * .5f;
            Transform libro = Caja(padre, "Libro", centro, new Vector3(grosor, alto, .17f), tapas[azar.Next(tapas.Length)], false);
            // Girado para que el lomo mire hacia fuera de la balda (el grosor va a lo largo de la fila)
            libro.localRotation = Quaternion.LookRotation(lado);
            libro.localScale = new Vector3(grosor, alto, .17f);
            recorrido += grosor + .004f;
        }
    }

    public static Light Luz(Transform padre, Vector3 posicion, Color color, float intensidad, float alcance, bool sombras)
    {
        GameObject objeto = new GameObject("Luz");
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        Light luz = objeto.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = alcance;
        luz.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        if (sombras) luz.shadowStrength = .6f;
        return luz;
    }

    public static void Quitar(Object objeto)
    {
        if (objeto == null) return;
        if (Application.isPlaying) Object.Destroy(objeto);
        else Object.DestroyImmediate(objeto);
    }
}
