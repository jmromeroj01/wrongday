using System.Collections.Generic;
using UnityEngine;

// Una estancia rectangular de una vivienda (x0..x1, z0..z1 en coordenadas de su planta).
// Sabe amueblarse según su uso (salón, cocina, baño, dormitorio...) y el estilo de la vivienda.
//
// Antes de dejar un mueble comprueba que:
//  - cabe dentro de la habitación,
//  - no se mete en la zona de paso de las puertas (ReservarPuerta),
//  - no choca con otro mueble ya colocado.
// Si no cabe, lo quita: es mejor un mueble menos que uno atravesando una pared o tapando una puerta.
//
// Paredes: 0 = delantera (z0, el mueble mira a +Z), 1 = trasera (z1, mira a -Z),
//          2 = izquierda (x0, mira a +X), 3 = derecha (x1, mira a -X).
public class Habitacion
{
    public string nombre;
    public Transform planta;
    public float x0, x1, z0, z1;
    public EstiloInterior estilo;
    public System.Random azar;
    public float alturaTecho = 3.3f;
    public List<Light> luces = new List<Light>();

    readonly List<Bounds> ocupado = new List<Bounds>();

    // Huecos de las paredes (puertas, pasos y ventanas). Los azulejos, la pintura y los rodapiés los respetan.
    class Hueco
    {
        public int pared;
        public float desde, hasta, abajo, arriba;
    }
    readonly List<Hueco> huecos = new List<Hueco>();
    // Paredes que no existen (la estancia está abierta a otra): ahí no se ponen rodapiés ni azulejos
    public bool[] paredAbierta = new bool[4];

    public Habitacion(Transform planta, string nombre, float x0, float x1, float z0, float z1, EstiloInterior estilo, System.Random azar)
    {
        this.planta = planta;
        this.nombre = nombre;
        this.x0 = x0; this.x1 = x1; this.z0 = z0; this.z1 = z1;
        this.estilo = estilo;
        this.azar = azar;
    }

    public float Ancho { get { return x1 - x0; } }
    public float Fondo { get { return z1 - z0; } }
    public Vector3 Centro { get { return new Vector3((x0 + x1) * .5f, 0, (z0 + z1) * .5f); } }

    // ───────────────────────────── Espacio libre ─────────────────────────────

    // Deja libre el paso delante de una puerta (punto en la pared de la habitación)
    public void ReservarPuerta(Vector3 puerta)
    {
        ReservarPuerta(puerta, InteriorEdificio.AnchoPuerta);
    }

    // Igual, para un paso más ancho que una puerta normal (p. ej. el paso del salón a la cocina)
    public void ReservarPuerta(Vector3 puerta, float anchoHueco)
    {
        int pared = ParedMasCercana(puerta);
        if (pared >= 0)
        {
            float centro = pared < 2 ? puerta.x : puerta.z;
            HuecoEnPared(pared, centro - anchoHueco * .5f, centro + anchoHueco * .5f, 0f, InteriorEdificio.AltoPuerta);
        }
        Vector3 haciaDentro = Centro - puerta;
        if (Mathf.Abs(haciaDentro.x) > Mathf.Abs(haciaDentro.z) && (Mathf.Abs(puerta.x - x0) < .3f || Mathf.Abs(puerta.x - x1) < .3f))
            haciaDentro = new Vector3(Mathf.Sign(haciaDentro.x), 0, 0);
        else if (Mathf.Abs(puerta.z - z0) < .3f || Mathf.Abs(puerta.z - z1) < .3f)
            haciaDentro = new Vector3(0, 0, Mathf.Sign(haciaDentro.z));
        else
            haciaDentro = new Vector3(Mathf.Sign(haciaDentro.x), 0, 0);
        Reservar(new Bounds(puerta + haciaDentro * .85f + Vector3.up, new Vector3(1.7f, 2f, 1.7f)));
    }

    public void Reservar(Bounds zona)
    {
        ocupado.Add(zona);
    }

    bool CabeAqui(Bounds caja)
    {
        if (caja.min.x < x0 - .02f || caja.max.x > x1 + .02f || caja.min.z < z0 - .02f || caja.max.z > z1 + .02f) return false;
        Bounds encogida = caja;
        encogida.Expand(-.04f);
        foreach (Bounds otra in ocupado)
            if (encogida.Intersects(otra)) return false;
        return true;
    }

    Transform Comprobar(Transform mueble)
    {
        if (mueble == null) return null;
        Bounds caja = Decorado.CajaLocal(mueble, planta);
        if (!CabeAqui(caja))
        {
            Decorado.Quitar(mueble.gameObject);
            return null;
        }
        caja.Expand(new Vector3(.1f, 0, .1f));
        ocupado.Add(caja);
        return mueble;
    }

    public Vector3 PuntoPared(int pared, float posicion)
    {
        if (pared == 0) return new Vector3(posicion, 0, z0);
        if (pared == 1) return new Vector3(posicion, 0, z1);
        if (pared == 2) return new Vector3(x0, 0, posicion);
        return new Vector3(x1, 0, posicion);
    }

    public static Vector3 HaciaDentro(int pared)
    {
        if (pared == 0) return Vector3.forward;
        if (pared == 1) return Vector3.back;
        if (pared == 2) return Vector3.right;
        return Vector3.left;
    }

    // Largo de una pared y su principio (para repartir muebles a lo largo)
    public float Largo(int pared) { return pared < 2 ? Ancho : Fondo; }
    public float Inicio(int pared) { return pared < 2 ? x0 : z0; }

    // Mueble del pack contra una pared. "posicion" va a lo largo de la pared.
    public Transform Poner(string mueble, int pared, float posicion)
    {
        return Poner(mueble, pared, posicion, 1f);
    }

    public Transform Poner(string mueble, int pared, float posicion, float tamaño)
    {
        if (paredAbierta[pared]) return null;   // sin pared detrás no se apoya nada
        Transform objeto = Decorado.ContraPared(mueble, planta, PuntoPared(pared, posicion), HaciaDentro(pared), tamaño);
        return Comprobar(objeto);
    }

    // Mueble suelto (mesas, sofás en medio de la sala...)
    public Transform PonerSuelto(string mueble, Vector3 centro, Vector3 frente)
    {
        return Comprobar(Decorado.Mueble(mueble, planta, centro, frente));
    }

    // Prueba varias posiciones a lo largo de una pared hasta que el mueble quepa
    public Transform PonerDondeQuepa(string mueble, int pared)
    {
        float largo = Largo(pared);
        float inicio = Inicio(pared);
        float[] tramos = { .5f, .25f, .75f, .12f, .88f, .38f, .62f };
        foreach (float t in tramos)
        {
            Transform objeto = Poner(mueble, pared, inicio + largo * t);
            if (objeto != null) return objeto;
        }
        return null;
    }

    // ───────────────────────────── Suelo, paredes y luz ─────────────────────────────

    public void Suelo(string material, float metros)
    {
        Material m = Decorado.MaterialDe(material);
        if (m == null) m = Decorado.Color(new Color(.55f, .45f, .35f));
        Decorado.Plano(planta, "Suelo · " + nombre, new Vector3((x0 + x1) * .5f, .005f, (z0 + z1) * .5f),
            new Vector2(Ancho, Fondo), Vector3.up, m, metros);
    }

    // Pared sobre la que está un punto (o -1 si no está sobre ninguna)
    int ParedMasCercana(Vector3 punto)
    {
        if (Mathf.Abs(punto.z - z0) < .3f && punto.x > x0 - .3f && punto.x < x1 + .3f) return 0;
        if (Mathf.Abs(punto.z - z1) < .3f && punto.x > x0 - .3f && punto.x < x1 + .3f) return 1;
        if (Mathf.Abs(punto.x - x0) < .3f && punto.z > z0 - .3f && punto.z < z1 + .3f) return 2;
        if (Mathf.Abs(punto.x - x1) < .3f && punto.z > z0 - .3f && punto.z < z1 + .3f) return 3;
        return -1;
    }

    // Marca un hueco en una pared: de "desde" a "hasta" a lo largo de ella y de "abajo" a "arriba" en altura
    public void HuecoEnPared(int pared, float desde, float hasta, float abajo, float arriba)
    {
        Hueco h = new Hueco();
        h.pared = pared;
        h.desde = desde;
        h.hasta = hasta;
        h.abajo = abajo;
        h.arriba = arriba;
        huecos.Add(h);
    }

    // Busca las ventanas que ya hay en la planta y las apunta como huecos de esta habitación
    void BuscarVentanas()
    {
        foreach (Renderer r in planta.GetComponentsInChildren<Renderer>())
        {
            if (r.name != "Cristal de ventana") continue;
            Bounds b = Decorado.CajaLocal(r.transform, planta);
            int pared = ParedMasCercana(b.center);
            if (pared < 0) continue;
            if (pared < 2) HuecoEnPared(pared, b.min.x - .1f, b.max.x + .1f, b.min.y - .1f, b.max.y + .1f);
            else HuecoEnPared(pared, b.min.z - .1f, b.max.z + .1f, b.min.y - .1f, b.max.y + .1f);
        }
    }

    // Un trozo rectangular de revestimiento pegado a una pared
    void TrozoPared(string nombre, int pared, float desde, float hasta, float abajo, float arriba, float separacion, Material m, float metros)
    {
        if (hasta - desde < .02f || arriba - abajo < .02f) return;
        float medio = (desde + hasta) * .5f;
        float y = (abajo + arriba) * .5f;
        if (pared == 0) Decorado.Plano(planta, nombre, new Vector3(medio, y, z0 + separacion), new Vector2(hasta - desde, arriba - abajo), Vector3.forward, m, metros);
        else if (pared == 1) Decorado.Plano(planta, nombre, new Vector3(medio, y, z1 - separacion), new Vector2(hasta - desde, arriba - abajo), Vector3.back, m, metros);
        else if (pared == 2) Decorado.Plano(planta, nombre, new Vector3(x0 + separacion, y, medio), new Vector2(arriba - abajo, hasta - desde), Vector3.right, m, metros);
        else Decorado.Plano(planta, nombre, new Vector3(x1 - separacion, y, medio), new Vector2(arriba - abajo, hasta - desde), Vector3.left, m, metros);
    }

    // Reviste las 4 paredes hasta una altura, rodeando puertas y ventanas (azulejos o pintura)
    void Revestir(string nombre, Material m, float altura, float separacion, float metros)
    {
        BuscarVentanas();
        for (int pared = 0; pared < 4; pared++)
        {
            if (paredAbierta[pared]) continue;
            float inicio = Inicio(pared);
            float fin = inicio + Largo(pared);
            // Huecos de esta pared ordenados de principio a fin
            List<Hueco> deEstaPared = new List<Hueco>();
            foreach (Hueco h in huecos)
                if (h.pared == pared) deEstaPared.Add(h);
            deEstaPared.Sort(OrdenarHuecos);
            float cursor = inicio;
            foreach (Hueco h in deEstaPared)
            {
                float a = Mathf.Clamp(h.desde, inicio, fin);
                float b = Mathf.Clamp(h.hasta, inicio, fin);
                if (b <= cursor) continue;
                if (a < cursor) a = cursor;
                TrozoPared(nombre, pared, cursor, a, 0f, altura, separacion, m, metros);
                // Debajo del hueco (ventanas) y encima (dintel)
                TrozoPared(nombre, pared, a, b, 0f, Mathf.Min(h.abajo, altura), separacion, m, metros);
                TrozoPared(nombre, pared, a, b, h.arriba, altura, separacion, m, metros);
                cursor = b;
            }
            TrozoPared(nombre, pared, cursor, fin, 0f, altura, separacion, m, metros);
        }
    }

    static int OrdenarHuecos(Hueco a, Hueco b)
    {
        return a.desde.CompareTo(b.desde);
    }

    // Azulejos en las paredes hasta cierta altura (baños y cocinas). No tapan puertas ni ventanas.
    public void Alicatado(string material, float altura)
    {
        Material m = Decorado.MaterialDe(material);
        if (m == null) return;
        Revestir("Azulejo", m, altura, .014f, .9f);
    }

    // Pinta las paredes de la habitación de otro color (sin tapar puertas ni ventanas)
    public void Pintar(Color color)
    {
        Revestir("Pintura", Decorado.Color(color), alturaTecho - .02f, .008f, 1f);
    }

    // Rodapiés solo donde hay pared, cortados en las puertas
    public void Rodapies(Color color)
    {
        Material m = Decorado.Color(color);
        float alto = .1f, grueso = .02f;
        for (int pared = 0; pared < 4; pared++)
        {
            if (paredAbierta[pared]) continue;
            float inicio = Inicio(pared);
            float fin = inicio + Largo(pared);
            List<Hueco> deEstaPared = new List<Hueco>();
            foreach (Hueco h in huecos)
                if (h.pared == pared && h.abajo < alto) deEstaPared.Add(h);
            deEstaPared.Sort(OrdenarHuecos);
            float cursor = inicio;
            foreach (Hueco h in deEstaPared)
            {
                float a = Mathf.Clamp(h.desde, inicio, fin);
                if (a > cursor) TramoRodapie(pared, cursor, a, alto, grueso, m);
                cursor = Mathf.Max(cursor, Mathf.Clamp(h.hasta, inicio, fin));
            }
            if (fin > cursor) TramoRodapie(pared, cursor, fin, alto, grueso, m);
        }
    }

    void TramoRodapie(int pared, float desde, float hasta, float alto, float grueso, Material m)
    {
        if (hasta - desde < .05f) return;
        float medio = (desde + hasta) * .5f;
        Vector3 centro;
        Vector3 tamaño;
        if (pared == 0) { centro = new Vector3(medio, alto * .5f, z0 + grueso * .5f); tamaño = new Vector3(hasta - desde, alto, grueso); }
        else if (pared == 1) { centro = new Vector3(medio, alto * .5f, z1 - grueso * .5f); tamaño = new Vector3(hasta - desde, alto, grueso); }
        else if (pared == 2) { centro = new Vector3(x0 + grueso * .5f, alto * .5f, medio); tamaño = new Vector3(grueso, alto, hasta - desde); }
        else { centro = new Vector3(x1 - grueso * .5f, alto * .5f, medio); tamaño = new Vector3(grueso, alto, hasta - desde); }
        Decorado.Caja(planta, "Rodapié", centro, tamaño, m, false);
    }

    public void Alfombra(Vector3 centro, Vector2 tamaño, string material)
    {
        Material m = Decorado.MaterialDe(material);
        if (m == null) return;
        centro.y = 0;   // siempre en el suelo de la planta (antes alguna salía a la altura de la cama)
        Transform alfombra = Decorado.Plano(planta, "Alfombra", centro + Vector3.up * .012f, tamaño, Vector3.up, m, Mathf.Max(tamaño.x, tamaño.y));
        // La textura de la alfombra se estira entera sobre el plano
        Mesh malla = alfombra.GetComponent<MeshFilter>().sharedMesh;
        malla.uv = new Vector2[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
    }

    // Lámpara de techo con su luz. "calida" para salones y dormitorios, neutra para cocinas y baños.
    public Light LamparaTecho(Vector3 punto, bool calida, string modelo)
    {
        Decorado.DelTecho(modelo, planta, punto, alturaTecho, modelo == "Lamp" ? .8f : 1f);
        Color color = calida ? estilo.colorLuz : new Color(1f, .96f, .9f);
        float alcance = Mathf.Clamp(Mathf.Max(Ancho, Fondo) * 1.1f, 4.5f, 10f);
        Light luz = Decorado.Luz(planta, punto + Vector3.up * (alturaTecho - .75f), color, estilo.intensidadLuz, alcance, false);
        luces.Add(luz);
        return luz;
    }

    public Light LamparaTecho(bool calida)
    {
        return LamparaTecho(Centro, calida, estilo.lamparaTecho);
    }

    // Luz pequeña y cálida (lámparas de mesa o de pie)
    public Light LuzPequeña(Vector3 punto)
    {
        Light luz = Decorado.Luz(planta, punto, new Color(1f, .78f, .52f), .8f, 3.2f, false);
        luces.Add(luz);
        return luz;
    }

    // ───────────────────────────── Detalles ─────────────────────────────

    bool Toca(float probabilidad)
    {
        return azar.NextDouble() < probabilidad * estilo.detalle;
    }

    public void Planta(Vector3 pie)
    {
        // Maceta y hojas hechas con piezas sencillas (estilo low poly)
        Transform g = new GameObject("Planta").transform;
        g.SetParent(planta, false);
        g.localPosition = pie;
        Color maceta = azar.NextDouble() < .5 ? new Color(.62f, .33f, .22f) : new Color(.88f, .86f, .82f);
        Decorado.Cilindro(g, "Maceta", new Vector3(0, .2f, 0), .38f, .4f, maceta);
        Color hoja = new Color(.22f + (float)azar.NextDouble() * .1f, .45f + (float)azar.NextDouble() * .15f, .2f);
        Decorado.Esfera(g, "Hojas", new Vector3(0, .72f, 0), new Vector3(.62f, .75f, .62f), hoja);
        Decorado.Esfera(g, "Hojas", new Vector3(.12f, 1.02f, -.05f), new Vector3(.4f, .5f, .4f), hoja * 1.15f);
        Bounds caja = new Bounds(new Vector3(pie.x, .6f, pie.z), new Vector3(.6f, 1.2f, .6f));
        ocupado.Add(caja);
    }

    public void PlantaEnEsquina()
    {
        float[,] esquinas = { { x0 + .45f, z0 + .45f }, { x1 - .45f, z0 + .45f }, { x0 + .45f, z1 - .45f }, { x1 - .45f, z1 - .45f } };
        int primera = azar.Next(4);
        for (int i = 0; i < 4; i++)
        {
            int e = (primera + i) % 4;
            Bounds caja = new Bounds(new Vector3(esquinas[e, 0], .6f, esquinas[e, 1]), new Vector3(.6f, 1.2f, .6f));
            if (!CabeAqui(caja)) continue;
            Planta(new Vector3(esquinas[e, 0], 0, esquinas[e, 1]));
            return;
        }
    }

    // Cuadro centrado en una pared, a la altura de los ojos
    public void CuadroEnPared(int pared, float posicion, string lienzo, Vector2 tamaño)
    {
        // Nada de cuadros donde no hay pared, ni encima de una puerta o ventana
        if (paredAbierta[pared]) return;
        BuscarVentanas();
        foreach (Hueco h in huecos)
            if (h.pared == pared && posicion + tamaño.x * .5f + .1f > h.desde && posicion - tamaño.x * .5f - .1f < h.hasta) return;
        Material m = Decorado.MaterialDe(lienzo);
        if (m == null) return;
        Vector3 punto = PuntoPared(pared, posicion) + HaciaDentro(pared) * .02f + Vector3.up * 1.75f;
        Decorado.Cuadro(planta, punto, HaciaDentro(pared), tamaño, m, new Color(.25f, .18f, .12f));
    }

    public void Cortinas(int pared, float posicion, float ancho)
    {
        if (!estilo.cortinas) return;
        Vector3 dentro = HaciaDentro(pared);
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);
        Vector3 centro = PuntoPared(pared, posicion) + dentro * .12f;
        Decorado.Caja(planta, "Barra de cortina", centro + Vector3.up * 2.72f, Abs(lado) * (ancho + .5f) + new Vector3(.03f, .03f, .03f), new Color(.3f, .25f, .2f), false);
        // Dos paños recogidos a los lados, con pliegues
        for (int lado01 = -1; lado01 <= 1; lado01 += 2)
            for (int pliegue = 0; pliegue < 3; pliegue++)
            {
                float desplazado = ancho * .5f + .1f + pliegue * .1f;
                Vector3 p = centro + lado * lado01 * desplazado + dentro * (pliegue % 2 == 0 ? 0 : .04f) + Vector3.up * 1.4f;
                Decorado.Caja(planta, "Cortina", p, Abs(lado) * .11f + Abs(dentro) * .04f + Vector3.up * 2.6f, estilo.colorCortinas, false);
            }
    }

    static Vector3 Abs(Vector3 v)
    {
        return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }

    // Objetos sobre un mueble (libros, jarrones, fotos...): pone los que caben en la superficie
    public void CosasEncima(Transform mueble, string[] objetos)
    {
        if (mueble == null) return;
        Bounds caja = Decorado.CajaLocal(mueble, planta);
        int cuantos = Mathf.Clamp(Mathf.RoundToInt(objetos.Length * estilo.detalle + .3f), 1, objetos.Length);
        for (int i = 0; i < cuantos; i++)
        {
            float t = (i + .5f) / cuantos;
            Vector3 punto;
            if (caja.size.x > caja.size.z) punto = new Vector3(Mathf.Lerp(caja.min.x + .2f, caja.max.x - .2f, t), 0, caja.center.z);
            else punto = new Vector3(caja.center.x, 0, Mathf.Lerp(caja.min.z + .2f, caja.max.z - .2f, t));
            punto += new Vector3((float)azar.NextDouble() - .5f, 0, (float)azar.NextDouble() - .5f) * .06f;
            float altura = Decorado.AlturaEncima(mueble, planta, punto);
            ObjetoPequeño(objetos[i], new Vector3(punto.x, altura, punto.z), mueble.right);
        }
    }

    // Objetos pequeños: del pack si existen, y si no hechos con piezas sencillas
    public void ObjetoPequeño(string que, Vector3 pie, Vector3 frente)
    {
        if (que == "Libros")
        {
            Vector3 eje = Vector3.Cross(Vector3.up, frente).normalized;
            Decorado.Libros(planta, pie - eje * .2f, eje, .4f, azar);
        }
        else if (que == "Foto")
        {
            Material m = Decorado.MaterialDe(azar.NextDouble() < .5 ? "Foto_Familia" : "Foto_Pareja");
            Transform marco = Decorado.Cuadro(planta, pie + Vector3.up * .11f, frente, new Vector2(.18f, .14f), m, new Color(.2f, .15f, .1f));
            marco.localRotation = Quaternion.LookRotation(frente) * Quaternion.Euler(-12, 0, 0);
        }
        else if (que == "Taza")
        {
            Decorado.Cilindro(planta, "Taza", pie + Vector3.up * .05f, .08f, .1f, new Color(.9f, .9f, .88f));
        }
        else if (que == "Platos")
        {
            for (int i = 0; i < 4; i++)
                Decorado.Cilindro(planta, "Plato", pie + Vector3.up * (.01f + i * .018f), .24f, .016f, new Color(.95f, .95f, .93f));
        }
        else if (que == "Frutero")
        {
            Decorado.Cilindro(planta, "Frutero", pie + Vector3.up * .04f, .3f, .08f, new Color(.6f, .45f, .3f));
            Color[] frutas = { new Color(.85f, .15f, .1f), new Color(.95f, .7f, .1f), new Color(.4f, .7f, .2f), new Color(.95f, .5f, .1f) };
            for (int i = 0; i < 4; i++)
                Decorado.Esfera(planta, "Fruta", pie + new Vector3(Mathf.Cos(i * 1.6f) * .07f, .1f, Mathf.Sin(i * 1.6f) * .07f), Vector3.one * .08f, frutas[i]);
        }
        else if (que == "Toallas")
        {
            Color[] colores = { new Color(.95f, .95f, .95f), new Color(.5f, .65f, .8f), new Color(.85f, .7f, .6f) };
            for (int i = 0; i < 3; i++)
                Decorado.Caja(planta, "Toalla doblada", pie + Vector3.up * (.03f + i * .06f), new Vector3(.3f, .055f, .22f), colores[i], false);
        }
        else if (que == "Ropa")
        {
            Color[] colores = { new Color(.2f, .3f, .5f), new Color(.75f, .72f, .68f), new Color(.5f, .15f, .15f) };
            for (int i = 0; i < 2 + azar.Next(2); i++)
            {
                Transform prenda = Decorado.Caja(planta, "Ropa doblada", pie + Vector3.up * (.03f + i * .05f), new Vector3(.34f, .045f, .28f), colores[i], false);
                prenda.localRotation = Quaternion.Euler(0, azar.Next(-15, 15), 0);
            }
        }
        else if (que == "Jarron")
        {
            string[] jarrones = { "LaunchTable_vase1", "LaunchTable_vase2", "LaunchTable_vase3", "LaunchTable_vase4", "CoffeTable_smallPlant" };
            Decorado.Mueble(jarrones[azar.Next(jarrones.Length)], planta, pie, frente);
        }
        else
        {
            Decorado.Mueble(que, planta, pie, frente);
        }
    }

    // ───────────────────────────── Estancias ─────────────────────────────

    // Salón: sofá mirando a la tele, mesa de centro, alfombra, estantería, plantas, cuadros y lámparas.
    // "paredTele" es la pared donde va la tele (el sofá va enfrente).
    public void Salon(int paredTele)
    {
        Suelo(estilo.sueloSalon, 1.6f);
        int paredSofa = Opuesta(paredTele);
        float medio = (Inicio(paredTele) + Largo(paredTele) * .5f);

        Transform tele = Poner("MediaConsole", paredTele, medio);
        if (tele == null) tele = PonerDondeQuepa("MediaConsole", paredTele);

        // El sofá no va pegado a la pared si la sala es muy profunda: así queda a una distancia normal de la tele
        Transform sofa = null;
        float profundidad = paredTele < 2 ? Fondo : Ancho;
        if (profundidad > 5.6f && estilo.sofa == "Sofa")
        {
            Vector3 pared = PuntoPared(paredTele, medio) + HaciaDentro(paredTele) * 4.2f;
            sofa = PonerSuelto("Sofa", pared, -HaciaDentro(paredTele));
            if (sofa != null)
                Decorado.Caja(planta, "Mesa de apoyo", pared + HaciaDentro(paredTele) * .62f + Vector3.up * .36f,
                    Abs(Vector3.Cross(Vector3.up, HaciaDentro(paredTele))) * 1.6f + Abs(HaciaDentro(paredTele)) * .3f + Vector3.up * .72f,
                    new Color(.35f, .24f, .15f), true);
        }
        if (sofa == null) sofa = Poner(estilo.sofa, paredSofa, medio);
        if (sofa == null) sofa = Poner("Sofa", paredSofa, medio);
        if (sofa == null) sofa = PonerDondeQuepa("Sofa", paredSofa);

        // Mesa de centro y alfombra entre el sofá y la tele
        Vector3 entreAmbos = PuntoPared(paredTele, medio) + HaciaDentro(paredTele) * Mathf.Min(2.3f, profundidad * .45f);
        if (estilo.alfombra != null)
            Alfombra(entreAmbos, paredTele < 2 ? new Vector2(3.0f, 2.2f) : new Vector2(2.2f, 3.0f), estilo.alfombra);
        Transform mesa = PonerSuelto("CoffeTable", entreAmbos, HaciaDentro(paredTele));
        if (mesa != null)
        {
            string[] encima = { "CoffeTable_smallPlant", "Libros", "Taza" };
            CosasEncima(mesa, encima);
        }

        // Paredes laterales: estantería con libros, sillón y lámpara de pie
        int lateralA = paredTele < 2 ? 2 : 0;
        int lateralB = paredTele < 2 ? 3 : 1;
        EstanteriaLibros(lateralA, Inicio(lateralA) + Largo(lateralA) * .5f);
        if (Toca(.9f))
        {
            Transform sillon = Poner("Chair1", lateralB, Inicio(lateralB) + Largo(lateralB) * .55f);
            if (sillon != null && Toca(.8f)) Poner("CornerLight", lateralB, Inicio(lateralB) + Largo(lateralB) * .55f + 1.0f);
        }
        if (Toca(.7f)) Poner("Drawer2", lateralB, Inicio(lateralB) + Largo(lateralB) * .25f);

        CuadroEnPared(paredSofa, medio, "Cuadro_Paisaje", new Vector2(1.3f, .8f));
        if (Toca(.8f)) CuadroEnPared(lateralA, Inicio(lateralA) + Largo(lateralA) * .2f, "Cuadro_Abstracto", new Vector2(.7f, .9f));
        if (Toca(.6f)) CuadroEnPared(lateralB, Inicio(lateralB) + Largo(lateralB) * .8f, "Foto_Familia", new Vector2(.5f, .38f));
        for (int i = 0; i < estilo.plantas && i < 3; i++) PlantaEnEsquina();
        if (estilo.juguetes) Juguetes(entreAmbos + Vector3.Cross(Vector3.up, HaciaDentro(paredTele)) * 1.9f);
        LamparaTecho(true);
    }

    // Estantería hecha con baldas y libros (las del pack son pequeñas)
    public Transform EstanteriaLibros(int pared, float posicion)
    {
        Vector3 dentro = HaciaDentro(pared);
        Vector3 eje = Vector3.Cross(dentro, Vector3.up);
        Vector3 base0 = PuntoPared(pared, posicion) + dentro * .2f;
        Bounds caja = new Bounds(base0 + Vector3.up * 1f, Abs(eje) * 1.6f + Abs(dentro) * .4f + Vector3.up * 2f);
        if (!CabeAqui(caja)) return null;
        ocupado.Add(caja);
        Transform g = new GameObject("Estantería").transform;
        g.SetParent(planta, false);
        Color madera = estilo.tipo == EstiloVivienda.Moderna ? new Color(.9f, .9f, .88f) : new Color(.38f, .26f, .16f);
        Decorado.Caja(g, "Lateral", base0 + eje * .78f + Vector3.up * 1f, Abs(eje) * .04f + Abs(dentro) * .38f + Vector3.up * 2f, madera, true);
        Decorado.Caja(g, "Lateral", base0 - eje * .78f + Vector3.up * 1f, Abs(eje) * .04f + Abs(dentro) * .38f + Vector3.up * 2f, madera, true);
        Decorado.Caja(g, "Fondo", base0 - dentro * .18f + Vector3.up * 1f, Abs(eje) * 1.56f + Abs(dentro) * .02f + Vector3.up * 2f, madera * .85f, false);
        for (int i = 0; i < 5; i++)
        {
            float y = .05f + i * .48f;
            Decorado.Caja(g, "Balda", base0 + Vector3.up * y, Abs(eje) * 1.56f + Abs(dentro) * .36f + Vector3.up * .03f, madera, false);
            if (i == 4) break;
            if (azar.NextDouble() < .8) Decorado.Libros(g, base0 - eje * .74f + Vector3.up * (y + .015f), eje, 1.48f * (.5f + (float)azar.NextDouble() * .5f), azar);
            else ObjetoPequeño("Jarron", base0 + Vector3.up * (y + .015f), dentro);
        }
        return g;
    }

    public void Cocina(int paredMuebles)
    {
        Suelo(estilo.sueloCocina, 1.2f);
        Alicatado(estilo.paredBano, 1.4f);
        float inicio = Inicio(paredMuebles), largo = Largo(paredMuebles);
        // Frigorífico en un extremo, fregadero y fuegos a lo largo de la pared
        Transform nevera = Poner("Fridge", paredMuebles, inicio + .9f);
        if (nevera == null) nevera = Poner("Minifridge", paredMuebles, inicio + .5f);
        Transform fregadero = Poner("KitchenSink", paredMuebles, inicio + largo * .55f);
        if (fregadero == null) fregadero = PonerDondeQuepa("KitchenSink", paredMuebles);
        Transform fuegos = Poner("Stove", paredMuebles, inicio + largo - 1.0f);
        if (fuegos == null) fuegos = PonerDondeQuepa("Stove", paredMuebles);
        if (fuegos != null)
        {
            Vector3 dentro = HaciaDentro(paredMuebles);
            Bounds caja = Decorado.CajaLocal(fuegos, planta);
            Decorado.Cilindro(planta, "Olla", new Vector3(caja.center.x, Decorado.AlturaEncima(fuegos, planta, caja.center) + .1f, caja.center.z) - Vector3.Cross(Vector3.up, dentro) * .2f, .26f, .2f, new Color(.25f, .25f, .27f));
        }
        // Encimeras entre los electrodomésticos: muebles bajos donde quepan
        for (int i = 0; i < 4; i++) PonerDondeQuepa(i % 2 == 0 ? "Storage1" : "Storage2", paredMuebles);
        // Armarios altos sobre la encimera
        Vector3 d = HaciaDentro(paredMuebles);
        Vector3 eje = Vector3.Cross(Vector3.up, d);
        Vector3 centroPared = PuntoPared(paredMuebles, inicio + largo * .5f);
        Decorado.Caja(planta, "Armarios altos", centroPared + d * .2f + Vector3.up * 2.35f, Abs(eje) * (largo - 2.2f) + Abs(d) * .38f + Vector3.up * .7f, estilo.paredCocina * .92f, false);

        // Detalles en la encimera
        // (primero se apuntan las encimeras de esta cocina y luego se decoran, para no cambiar la lista mientras se recorre)
        List<Transform> encimeras = new List<Transform>();
        foreach (Transform mueble in planta)
        {
            if (mueble.name != "Storage1" && mueble.name != "Storage2") continue;
            Vector3 c = Decorado.CajaLocal(mueble, planta).center;
            if (c.x > x0 && c.x < x1 && c.z > z0 && c.z < z1) encimeras.Add(mueble);
        }
        foreach (Transform mueble in encimeras)
        {
            string[] cosas = { "Container1", "Frutero", "Container3", "Platos", "Taza", "Container2" };
            string[] elegidas = { cosas[azar.Next(cosas.Length)], cosas[azar.Next(cosas.Length)] };
            CosasEncima(mueble, elegidas);
        }

        // Isla (lujo y moderna) o mesa de comer con sillas
        Vector3 medio = Centro + d * .4f;
        if (estilo.islaCocina && Ancho > 5.5f && Fondo > 4.5f) PonerSuelto("KitchenIsland", medio, -d);
        else Comedor(medio, d);
        LamparaTecho(Centro, false, estilo.lamparaTecho == "Lamp" ? "Lamp" : "RoomLight");
    }

    // Mesa con sillas alrededor; "frente" es la dirección hacia la que mira la mesa
    public void Comedor(Vector3 centro, Vector3 frente)
    {
        Vector3 largoMesa = Vector3.Cross(Vector3.up, frente);
        Transform mesa = PonerSuelto("LaunchTable", centro, frente);
        if (mesa == null)
        {
            // Mesa pequeña hecha a mano si la del pack no cabe
            Bounds zona = new Bounds(centro + Vector3.up * .4f, new Vector3(1.4f, .8f, 1.0f));
            if (!CabeAqui(zona)) return;
            ocupado.Add(zona);
            mesa = Decorado.Caja(planta, "Mesa", centro + Vector3.up * .76f, new Vector3(1.3f, .05f, .85f), new Color(.45f, .3f, .18f), true);
            for (int i = 0; i < 4; i++)
                Decorado.Caja(planta, "Pata", centro + new Vector3(i < 2 ? -.58f : .58f, .37f, i % 2 == 0 ? -.36f : .36f), new Vector3(.05f, .74f, .05f), new Color(.35f, .22f, .14f), false);
        }
        Bounds caja = Decorado.CajaLocal(mesa, planta);
        float largo = Mathf.Abs(Vector3.Dot(caja.size, Abs(largoMesa)));
        float ancho = Mathf.Abs(Vector3.Dot(caja.size, Abs(frente)));
        int porLado = largo > 2f ? 2 : 1;
        for (int lado = -1; lado <= 1; lado += 2)
            for (int i = 0; i < porLado; i++)
            {
                float a = porLado == 1 ? 0 : (i == 0 ? -.45f : .45f) * largo * .5f;
                Vector3 p = caja.center + largoMesa * a + frente * lado * (ancho * .5f + .35f);
                p.y = 0;
                PonerSuelto(estilo.sillaComedor, p, -frente * lado);
            }
        // Mantel, platos y frutero
        float alto = Decorado.AlturaEncima(mesa, planta, caja.center);
        ObjetoPequeño("Frutero", new Vector3(caja.center.x, alto, caja.center.z), frente);
        if (Toca(.7f)) ObjetoPequeño("Jarron", new Vector3(caja.center.x, alto, caja.center.z) + largoMesa * .5f, frente);
    }

    // Baño: inodoro, lavabo con espejo, ducha o bañera, toallas
    public void Baño(int paredPuerta)
    {
        Suelo(estilo.sueloBano, .9f);
        Alicatado(estilo.paredBano, 2.0f);
        int fondo = Opuesta(paredPuerta);
        int lateralA = paredPuerta < 2 ? 2 : 0;
        int lateralB = paredPuerta < 2 ? 3 : 1;

        // Ducha (o bañera si hay sitio) en la pared del fondo
        float inicio = Inicio(fondo), largo = Largo(fondo);
        Vector3 d = HaciaDentro(fondo);
        Vector3 eje = Vector3.Cross(Vector3.up, d);
        bool bañera = largo > 2.6f && estilo.tipo != EstiloVivienda.Humilde && estilo.tipo != EstiloVivienda.Apartamento;
        float anchoDucha = bañera ? 1.75f : 1.0f;
        Vector3 rincon = PuntoPared(fondo, inicio + anchoDucha * .5f + .02f);
        Vector3 centroDucha = rincon + d * (bañera ? .42f : .5f);
        Bounds zonaDucha = new Bounds(centroDucha + Vector3.up, Abs(eje) * anchoDucha + Abs(d) * (bañera ? .84f : 1.0f) + Vector3.up * 2f);
        if (CabeAqui(zonaDucha))
        {
            ocupado.Add(zonaDucha);
            if (bañera)
            {
                Decorado.Caja(planta, "Bañera", centroDucha + Vector3.up * .28f, Abs(eje) * anchoDucha + Abs(d) * .8f + Vector3.up * .56f, new Color(.96f, .96f, .95f), true);
                Decorado.Caja(planta, "Agua", centroDucha + Vector3.up * .5f, Abs(eje) * (anchoDucha - .2f) + Abs(d) * .6f + Vector3.up * .04f, new Color(.85f, .9f, .92f), false);
            }
            else
            {
                Decorado.Caja(planta, "Plato de ducha", centroDucha + Vector3.up * .04f, Abs(eje) * .95f + Abs(d) * .95f + Vector3.up * .08f, new Color(.95f, .95f, .95f), true);
                Material vidrio = Decorado.MaterialDe("(Mat)Glass");
                if (vidrio != null)
                    Decorado.Caja(planta, "Mampara", centroDucha + d * .48f + Vector3.up * 1.05f, Abs(eje) * .95f + Abs(d) * .02f + Vector3.up * 1.9f, vidrio, false);
            }
            Decorado.EnPared("ShowerFace", planta, rincon + Vector3.up * .01f, d, 1.95f);
            Decorado.EnPared("ShowerTemperature", planta, rincon + eje * .3f, d, 1.1f);
        }
        // Lavabo con espejo y luz encima, en un lateral
        float medioLateral = Inicio(lateralA) + Largo(lateralA) * .55f;
        Transform lavabo = Poner("BathroomSink", lateralA, medioLateral);
        if (lavabo == null) lavabo = PonerDondeQuepa("BathroomSink", lateralA);
        if (lavabo != null)
        {
            Vector3 centro = Decorado.CajaLocal(lavabo, planta).center;
            Vector3 pared = PuntoPared(lateralA, lateralA < 2 ? centro.x : centro.z);
            string[] espejos = { "Mirror1", "Mirror2", "Mirror3" };
            Decorado.EnPared(espejos[azar.Next(3)], planta, pared, HaciaDentro(lateralA), 1.6f);
            Decorado.EnPared("MirrorLight", planta, pared, HaciaDentro(lateralA), 2.2f);
            string[] encima = { "SoapDispenser", "Container2" };
            CosasEncima(lavabo, encima);
        }
        // Inodoro en el otro lateral
        Transform vater = Poner("Toilet", lateralB, Inicio(lateralB) + Largo(lateralB) * .6f);
        if (vater == null) PonerDondeQuepa("Toilet", lateralB);
        // Toallero con toallas y una cesta
        Transform toallero = PonerDondeQuepa("Rack", lateralB);
        if (toallero != null) CosasEncima(toallero, new[] { "Toallas" });
        else Decorado.Caja(planta, "Toalla colgada", PuntoPared(lateralB, Inicio(lateralB) + Largo(lateralB) * .25f) + HaciaDentro(lateralB) * .05f + Vector3.up * 1.2f,
            Abs(Vector3.Cross(Vector3.up, HaciaDentro(lateralB))) * .45f + Abs(HaciaDentro(lateralB)) * .04f + Vector3.up * .7f, new Color(.55f, .7f, .82f), false);
        if (Toca(.6f)) PlantaEnEsquina();
        LamparaTecho(Centro, false, "CeilingLight");
    }

    // Dormitorio: cama con mesillas y lámparas, armario, cómoda o escritorio, alfombra, cuadros
    public void Dormitorio(int paredCabecero, bool infantil)
    {
        Suelo(estilo.sueloDormitorio, 1.6f);
        float medio = Inicio(paredCabecero) + Largo(paredCabecero) * .5f;
        Vector3 d = HaciaDentro(paredCabecero);
        Vector3 eje = Vector3.Cross(Vector3.up, d);

        string modeloCama = infantil || !estilo.camaDoble ? "SingleBed" : "DoubleBed";
        float desplazar = infantil ? -Largo(paredCabecero) * .22f : 0f;
        Transform cama = Poner(modeloCama, paredCabecero, medio + desplazar);
        if (cama == null) cama = PonerDondeQuepa(modeloCama, paredCabecero);
        if (cama == null && modeloCama == "DoubleBed") cama = PonerDondeQuepa("SingleBed", paredCabecero);
        if (infantil && cama != null && Largo(paredCabecero) > 4f)
            Poner("SingleBed", paredCabecero, medio + Largo(paredCabecero) * .25f);

        if (cama != null)
        {
            Bounds caja = Decorado.CajaLocal(cama, planta);
            float ladoCama = Mathf.Abs(Vector3.Dot(caja.size, Abs(eje))) * .5f;
            float centroCama = paredCabecero < 2 ? caja.center.x : caja.center.z;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                if (infantil && lado > 0) continue;
                Transform mesilla = Poner("BedsideTable", paredCabecero, centroCama + lado * (ladoCama + .3f));
                if (mesilla == null) continue;
                Bounds m = Decorado.CajaLocal(mesilla, planta);
                float alto = Decorado.AlturaEncima(mesilla, planta, m.center);
                Decorado.Mueble("BedsideLight", planta, new Vector3(m.center.x, alto, m.center.z), d);
                if (lado < 0) LuzPequeña(new Vector3(m.center.x, alto + .5f, m.center.z));
                else if (Toca(.7f)) ObjetoPequeño("Libros", new Vector3(m.center.x, alto, m.center.z) + d * .05f, d);
            }
            if (estilo.alfombra != null)
                // a los pies de la cama, en el suelo y metida solo un poco por debajo
                Alfombra(caja.center + d * (Mathf.Abs(Vector3.Dot(caja.size, Abs(d))) * .5f + .45f), paredCabecero < 2 ? new Vector2(2.6f, 1.4f) : new Vector2(1.4f, 2.6f), infantil ? "Alfombra_Rayas" : estilo.alfombra);
            if (Toca(.6f)) ObjetoPequeño("Ropa", new Vector3(caja.center.x, Decorado.AlturaEncima(cama, planta, caja.center + d * .5f), caja.center.z) + d * .5f, d);
        }

        // Armario en una pared lateral; cómoda o escritorio en la otra
        int lateralA = paredCabecero < 2 ? 2 : 0;
        int lateralB = paredCabecero < 2 ? 3 : 1;
        Transform armario = Poner("Wardrobe", lateralA, Inicio(lateralA) + Largo(lateralA) * .5f);
        if (armario == null) armario = Poner("Dresser", lateralA, Inicio(lateralA) + Largo(lateralA) * .5f);
        if (armario == null) PonerDondeQuepa("Drawer3", lateralA);
        Transform escritorio = Poner("Desk", lateralB, Inicio(lateralB) + Largo(lateralB) * .55f);
        if (escritorio != null)
        {
            Bounds e = Decorado.CajaLocal(escritorio, planta);
            Vector3 dentro = HaciaDentro(lateralB);
            PonerSuelto("Chair2", e.center + dentro * .7f - Vector3.up * e.center.y, -dentro);
            float alto = Decorado.AlturaEncima(escritorio, planta, e.center);
            Decorado.Mueble("DeskLight", planta, new Vector3(e.center.x, alto, e.center.z) + Vector3.Cross(Vector3.up, dentro) * .45f, dentro);
            ObjetoPequeño(infantil ? "Libros" : "Foto", new Vector3(e.center.x, alto, e.center.z) - Vector3.Cross(Vector3.up, dentro) * .35f, dentro);
        }
        else
        {
            Transform comoda = PonerDondeQuepa("Dresser", lateralB);
            if (comoda != null) CosasEncima(comoda, new[] { "Foto", "Jarron", "Container4" });
        }
        CuadroEnPared(paredCabecero, medio, infantil ? "Dibujo_Infantil" : "Cuadro_Paisaje", infantil ? new Vector2(.42f, .32f) : new Vector2(1.1f, .7f));
        if (infantil)
        {
            CuadroEnPared(lateralB, Inicio(lateralB) + Largo(lateralB) * .2f, "Dibujo_Infantil", new Vector2(.4f, .3f));
            Juguetes(Centro + d * .3f);
        }
        if (Toca(.7f)) PlantaEnEsquina();
        LamparaTecho(true);
    }

    public void Despacho(int paredMesa)
    {
        Suelo(estilo.sueloDormitorio, 1.6f);
        float medio = Inicio(paredMesa) + Largo(paredMesa) * .5f;
        Transform mesa = Poner("Desk", paredMesa, medio);
        if (mesa == null) mesa = PonerDondeQuepa("Desk", paredMesa);
        if (mesa != null)
        {
            Bounds e = Decorado.CajaLocal(mesa, planta);
            Vector3 dentro = HaciaDentro(paredMesa);
            PonerSuelto("Chair1", e.center + dentro * .75f - Vector3.up * e.center.y, -dentro);
            float alto = Decorado.AlturaEncima(mesa, planta, e.center);
            Decorado.Mueble("DeskLight", planta, new Vector3(e.center.x, alto, e.center.z) + Vector3.Cross(Vector3.up, dentro) * .45f, dentro);
            Decorado.Caja(planta, "Portátil", new Vector3(e.center.x, alto + .012f, e.center.z), new Vector3(.34f, .02f, .24f), new Color(.2f, .2f, .22f), false);
            ObjetoPequeño("Taza", new Vector3(e.center.x, alto, e.center.z) - Vector3.Cross(Vector3.up, dentro) * .35f, dentro);
        }
        int lateral = paredMesa < 2 ? 2 : 0;
        EstanteriaLibros(lateral, Inicio(lateral) + Largo(lateral) * .5f);
        EstanteriaLibros(Opuesta(lateral), Inicio(lateral) + Largo(lateral) * .5f);
        PonerDondeQuepa("Storage2", Opuesta(paredMesa));
        CuadroEnPared(Opuesta(paredMesa), medio, "Calendario", new Vector2(.4f, .55f));
        PlantaEnEsquina();
        LamparaTecho(true);
    }

    // Recibidor: perchero, zapatero, espejo y un mueble con cosas encima
    public void Recibidor(int pared)
    {
        Suelo(estilo.sueloSalon, 1.6f);
        Decorado.EnPared("CoatHanger", planta, PuntoPared(pared, Inicio(pared) + Largo(pared) * .3f), HaciaDentro(pared), 1.75f);
        Poner("ShoeRack", pared, Inicio(pared) + Largo(pared) * .7f);
        Transform mueble = Poner("Drawer1", Opuesta(pared), Inicio(pared) + Largo(pared) * .5f);
        if (mueble != null) CosasEncima(mueble, new[] { "Jarron", "Foto" });
        Decorado.EnPared("Mirror2", planta, PuntoPared(Opuesta(pared), Inicio(pared) + Largo(pared) * .5f), HaciaDentro(Opuesta(pared)), 1.65f);
    }

    // Juguetes por el suelo: cubos de colores, una pelota y un peluche
    public void Juguetes(Vector3 donde)
    {
        Bounds zona = new Bounds(donde + Vector3.up * .3f, new Vector3(.9f, .6f, .9f));
        if (!CabeAqui(zona)) return;
        Color[] colores = { new Color(.9f, .2f, .2f), new Color(.2f, .5f, .9f), new Color(.95f, .8f, .1f), new Color(.3f, .75f, .3f) };
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = donde + new Vector3(((float)azar.NextDouble() - .5f) * .7f, .06f, ((float)azar.NextDouble() - .5f) * .7f);
            Transform cubo = Decorado.Caja(planta, "Cubo de juguete", p, Vector3.one * .12f, colores[i % 4], false);
            cubo.localRotation = Quaternion.Euler(0, azar.Next(0, 90), 0);
        }
        Decorado.Esfera(planta, "Pelota", donde + new Vector3(.35f, .11f, -.3f), Vector3.one * .22f, new Color(.95f, .45f, .15f));
        Peluche(donde + new Vector3(-.35f, 0, .3f), Vector3.back);
    }

    public void Peluche(Vector3 pie, Vector3 frente)
    {
        Color marron = new Color(.55f, .38f, .22f);
        Transform g = new GameObject("Peluche").transform;
        g.SetParent(planta, false);
        g.localPosition = pie;
        g.localRotation = Quaternion.LookRotation(frente);
        Decorado.Esfera(g, "Cuerpo", new Vector3(0, .12f, 0), new Vector3(.2f, .22f, .17f), marron);
        Decorado.Esfera(g, "Cabeza", new Vector3(0, .3f, .02f), Vector3.one * .15f, marron);
        Decorado.Esfera(g, "Oreja", new Vector3(-.06f, .37f, 0), Vector3.one * .05f, marron * .8f);
        Decorado.Esfera(g, "Oreja", new Vector3(.06f, .37f, 0), Vector3.one * .05f, marron * .8f);
        Decorado.Esfera(g, "Hocico", new Vector3(0, .28f, .08f), Vector3.one * .055f, new Color(.85f, .72f, .55f));
    }

    public static int Opuesta(int pared)
    {
        if (pared == 0) return 1;
        if (pared == 1) return 0;
        if (pared == 2) return 3;
        return 2;
    }
}
