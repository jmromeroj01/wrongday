using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Edificios/Preparar edificios visitables
// Pone las puertas del Free Wood Door Pack encima de la puerta pintada de cada edificio y les añade
// EdificioVisitable. La posición de la puerta de cada modelo se midió en su malla (o a ojo cuando
// la puerta solo está pintada en la textura). Los locales de LocalesCiudad, el hospital, la comisaría,
// la casa del protagonista, las fábricas y el estadio no se tocan.
public static class PrepararEdificios
{
    const string NombreEntrada = "Entrada (visitable)";

    class Modelo
    {
        public string prefab, nombre, puerta;
        public TipoEdificio tipo;
        public Vector3 centro, normal;   // en coordenadas del prefab, a la altura del suelo de la puerta
        public float ancho, alto;
        public int plantas;
        public bool caminando;
    }

    static readonly List<Modelo> Modelos = new List<Modelo>();

    static void Agregar(string prefab, string nombre, TipoEdificio tipo, Vector3 centro, Vector3 normal, float ancho, float alto,
        int plantas, bool caminando, string puerta)
    {
        Modelo m = new Modelo();
        m.prefab = prefab; m.nombre = nombre; m.tipo = tipo; m.centro = centro; m.normal = normal.normalized;
        m.ancho = ancho; m.alto = alto; m.plantas = plantas; m.caminando = caminando; m.puerta = puerta;
        Modelos.Add(m);
    }

    static void LlenarTabla()
    {
        Modelos.Clear();
        Vector3 frente = Vector3.forward, esquina = new Vector3(1, 0, 1);
        // Bloques de pisos: se entra con E y tienen ascensor
        Agregar("Building Sky_big", "Edificio de viviendas", TipoEdificio.Pisos, new Vector3(0, 0, 5.91f), frente, 3f, 4f, 7, false, "Puerta_Oficina");
        Agregar("Building Sky_small", "Edificio de viviendas", TipoEdificio.Pisos, new Vector3(0, 0, 5.54f), frente, 3f, 4f, 5, false, "Puerta_Oficina");
        Agregar("Building_Residential", "Residencial", TipoEdificio.Pisos, new Vector3(0, .1f, 4.75f), frente, 1.79f, 3.1f, 5, false, "Puerta_Interior");
        // Casas: se entra andando
        Agregar("Building_House_01", "Casa", TipoEdificio.Casa, new Vector3(3.8f, 1.01f, 3.99f), frente, 1.53f, 2.64f, 2, true, "Puerta_Casa");
        Agregar("Building_House_02", "Casa", TipoEdificio.Casa, new Vector3(-5.74f, .56f, 4.97f), frente, 1.3f, 2.5f, 2, true, "Puerta_Casa");
        Agregar("Building_House_03", "Casa", TipoEdificio.Casa, new Vector3(-.08f, .09f, 2.97f), frente, 1.53f, 2.63f, 2, true, "Puerta_Casa");
        // La puerta de verdad es la oscura de la izquierda (con escalón); la de 2,4 m del centro es un ventanal
        Agregar("Building_House_04", "Casa", TipoEdificio.Casa, new Vector3(8.85f, .16f, 3.57f), frente, 1.6f, 2.78f, 2, true, "Puerta_Casa");
        // Tiendas: se entra andando
        Agregar("Building_Bakery", "Panadería", TipoEdificio.Tienda, new Vector3(0, 0, 3.09f), frente, 3f, 3.5f, 1, true, "Puerta_Tienda");
        Agregar("Building_Books Shop", "Librería", TipoEdificio.Tienda, new Vector3(3.94f, 0, 3.95f), esquina, 1.54f, 3.0f, 1, true, "Puerta_Tienda");
        Agregar("Building_Shoes Shop", "Zapatería", TipoEdificio.Tienda, new Vector3(3.94f, 0, 3.95f), esquina, 1.54f, 3.0f, 1, true, "Puerta_Tienda");
        Agregar("Building_Clothing", "Tienda de ropa", TipoEdificio.Tienda, new Vector3(3.43f, 0, 3.51f), esquina, 1.54f, 3.0f, 1, true, "Puerta_Tienda");
        Agregar("Building_Fruits  Shop", "Frutería", TipoEdificio.Tienda, new Vector3(3.49f, 0, 3.57f), esquina, 1.54f, 3.0f, 1, true, "Puerta_Tienda");
        Agregar("Building_Drug Store", "Farmacia", TipoEdificio.Tienda, new Vector3(0, 0, 4.22f), frente, 1.86f, 3.17f, 1, true, "Puerta_Oficina");
        Agregar("Building_Gift Shop", "Tienda de regalos", TipoEdificio.Tienda, new Vector3(0, 0, 4.22f), frente, 1.86f, 3.17f, 1, true, "Puerta_Tienda");
        Agregar("Building_Music Store", "Tienda de música", TipoEdificio.Tienda, new Vector3(-3.23f, 0, 3.78f), frente, 1.86f, 3.17f, 1, true, "Puerta_Tienda");
        Agregar("Building_Super Market", "Supermercado", TipoEdificio.Tienda, new Vector3(-2.02f, 0, 5.68f), frente, 3f, 3.5f, 1, true, "Puerta_Oficina");
        // La puerta es la de la tienda (frente en z = -1,37), no la de los surtidores de z = 12
        Agregar("Building_Gas Station", "Gasolinera", TipoEdificio.Tienda, new Vector3(-.07f, 0f, -1.37f), frente, 2f, 2.5f, 1, true, "Puerta_Oficina");
        Agregar("Building_Auto Service", "Taller de coches", TipoEdificio.Tienda, new Vector3(-6.29f, 0, 3.92f), frente, 2f, 3.29f, 1, true, "Puerta_Industrial");
        // Bares y restaurantes: se entra andando
        Agregar("Building_Bar", "Bar", TipoEdificio.Restaurante, new Vector3(1.76f, 0, 2.71f), frente, 1.97f, 3.2f, 1, true, "Puerta_Despacho");
        Agregar("Building_Restaurant", "Restaurante", TipoEdificio.Restaurante, new Vector3(1.76f, 0, 2.71f), frente, 1.97f, 3.2f, 1, true, "Puerta_Despacho");
        Agregar("Building_Chicken Shop", "Pollería", TipoEdificio.Restaurante, new Vector3(0, 0, 4.36f), frente, 1.86f, 3.17f, 1, true, "Puerta_Tienda");
        Agregar("Building_Fast Food", "Comida rápida", TipoEdificio.Restaurante, new Vector3(-3.23f, 0, 3.78f), frente, 1.86f, 3.17f, 1, true, "Puerta_Tienda");
        Agregar("Building_Coffee Shop", "Cafetería", TipoEdificio.Restaurante, new Vector3(.26f, 0, 5.14f), frente, 3f, 3.5f, 1, true, "Puerta_Despacho");
        Agregar("Building_Pizza", "Pizzería", TipoEdificio.Restaurante, new Vector3(0, 0, 5.29f), frente, 3f, 3.5f, 1, true, "Puerta_Despacho");
    }

    [MenuItem("Tools/Edificios/Preparar edificios visitables")]
    public static void Preparar()
    {
        LlenarTabla();
        GameObject grupo = GameObject.Find("Edificios");
        if (grupo == null) { Debug.LogWarning("No hay grupo Edificios en la escena."); return; }

        // Edificios que ya usa LocalesCiudad (tienen su propia entrada)
        List<Transform> reservados = new List<Transform>();
        LocalesCiudad locales = Object.FindAnyObjectByType<LocalesCiudad>();
        if (locales != null)
        {
            SerializedProperty fachadas = new SerializedObject(locales).FindProperty("fachadas");
            for (int i = 0; i < fachadas.arraySize; i++)
            {
                Transform t = fachadas.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                if (t != null) reservados.Add(t);
            }
        }

        int preparados = 0;
        Dictionary<string, int> porTipo = new Dictionary<string, int>();
        foreach (Transform edificio in grupo.transform)
        {
            // La casa del protagonista la monta su propia herramienta (Tools/Edificios/Construir casa del protagonista)
            if (edificio.name == ConstruirCasaProtagonista.NombreCasa) continue;
            Quitar(edificio);
            if (!edificio.gameObject.activeInHierarchy || reservados.Contains(edificio)) continue;
            GameObject origen = PrefabUtility.GetCorrespondingObjectFromSource(edificio.gameObject);
            if (origen == null) continue;
            Modelo modelo = Buscar(origen.name);
            if (modelo == null) continue;
            Montar(edificio, modelo);
            preparados++;
            if (!porTipo.ContainsKey(modelo.nombre)) porTipo[modelo.nombre] = 0;
            porTipo[modelo.nombre]++;
        }
        CrearGestor();
        EditorSceneManager.MarkSceneDirty(grupo.scene);
        string resumen = "";
        foreach (KeyValuePair<string, int> par in porTipo) resumen += par.Key + " " + par.Value + ", ";
        Debug.Log("Edificios visitables: " + preparados + " (" + resumen + ")");
    }

    [MenuItem("Tools/Edificios/Quitar edificios visitables")]
    public static void QuitarTodo()
    {
        GameObject grupo = GameObject.Find("Edificios");
        if (grupo == null) return;
        foreach (Transform edificio in grupo.transform)
            if (edificio.name != ConstruirCasaProtagonista.NombreCasa) Quitar(edificio);
        EditorSceneManager.MarkSceneDirty(grupo.scene);
    }

    static void Quitar(Transform edificio)
    {
        Transform entrada = edificio.Find(NombreEntrada);
        if (entrada != null) Undo.DestroyObjectImmediate(entrada.gameObject);
        EdificioVisitable datos = edificio.GetComponent<EdificioVisitable>();
        if (datos != null) Undo.DestroyObjectImmediate(datos);
    }

    static Modelo Buscar(string prefab)
    {
        foreach (Modelo m in Modelos)
            if (prefab.StartsWith(m.prefab)) return m;
        return null;
    }

    static void Montar(Transform edificio, Modelo modelo)
    {
        // Punto del umbral: centro de la puerta pintada, con el eje Z mirando a la calle
        GameObject entrada = new GameObject(NombreEntrada);
        Undo.RegisterCreatedObjectUndo(entrada, "Entrada");
        entrada.transform.SetParent(edificio, false);
        entrada.transform.localPosition = modelo.centro + modelo.normal * .07f;
        entrada.transform.localRotation = Quaternion.LookRotation(modelo.normal);

        // Una hoja si el hueco es estrecho y dos si es ancho, ajustadas al tamaño de la puerta pintada
        GameObject prefabPuerta = PrepararPuertas.Prefab(modelo.puerta);
        bool doble = modelo.ancho > 1.7f;
        int hojas = doble ? 2 : 1;
        float anchoHoja = doble ? modelo.ancho * .5f : modelo.ancho;
        float escalaX = Mathf.Clamp(anchoHoja / 1.12f, .78f, 1.4f);
        // Nunca más baja que 2,38 m (paso libre de 2,31 m: el jugador mide 2 m)
        float escalaY = Mathf.Clamp(modelo.alto / 2.16f, 1.1f, 1.25f);
        List<PuertaInteractiva> puertas = new List<PuertaInteractiva>();
        for (int h = 0; h < hojas; h++)
        {
            GameObject puerta = (GameObject)PrefabUtility.InstantiatePrefab(prefabPuerta, entrada.transform);
            puerta.name = "Puerta";
            float x = 0f;
            if (doble) x = (h == 0 ? -1f : 1f) * .56f * escalaX;
            puerta.transform.localPosition = new Vector3(x, 0, 0);
            // La hoja se abre hacia dentro del edificio (su -Z local).
            // La bisagra de las puertas del pack está en su lado +X: la hoja de la derecha va tal cual y la de la
            // izquierda espejada, para que las dos tengan la bisagra por fuera y se abran desde el centro.
            puerta.transform.localRotation = Quaternion.identity;
            bool espejada = doble && h == 0;
            puerta.transform.localScale = new Vector3(espejada ? -escalaX : escalaX, escalaY, 1f);
            PuertaInteractiva control = puerta.GetComponent<PuertaInteractiva>();
            control.soloPorCodigo = true;
            control.abrirAlAcercarse = false;
            control.cerradaConLlave = false;
            puertas.Add(control);
        }
        // Lo que sobre por arriba de la puerta pintada se tapa con un montante oscuro
        float altoPuerta = 2.16f * escalaY;
        if (modelo.alto > altoPuerta + .1f)
        {
            GameObject montante = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(montante.GetComponent<Collider>());
            montante.name = "Montante";
            montante.transform.SetParent(entrada.transform, false);
            float alto = modelo.alto - altoPuerta;
            montante.transform.localPosition = new Vector3(0, altoPuerta + alto * .5f, -.02f);
            montante.transform.localScale = new Vector3(1.12f * escalaX * hojas, alto, .06f);
            montante.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Banco/Materiales/Banco_VidrioFachada.mat");
        }
        // Detrás de la puerta, un recibidor oscuro para que al abrirse no se vea "a través" del edificio
        GameObject recibidor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(recibidor.GetComponent<Collider>());
        recibidor.name = "Recibidor oscuro";
        recibidor.transform.SetParent(entrada.transform, false);
        recibidor.transform.localPosition = new Vector3(0, altoPuerta * .5f, -1.1f);
        recibidor.transform.localScale = new Vector3(1.12f * escalaX * hojas, altoPuerta, .05f);
        recibidor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Banco/Materiales/Banco_Negro.mat");

        // Datos del edificio y tamaño del interior a partir de su caja
        EdificioVisitable datos = Undo.AddComponent<EdificioVisitable>(edificio.gameObject);
        datos.nombre = modelo.nombre;
        datos.tipo = modelo.tipo;
        datos.plantas = modelo.plantas;
        datos.entrarCaminando = modelo.caminando;
        datos.puertas = puertas.ToArray();
        datos.umbral = entrada.transform;
        CalcularInterior(edificio, datos, hojas);
    }

    static void CalcularInterior(Transform edificio, EdificioVisitable datos, int hojas)
    {
        Renderer malla = edificio.GetComponent<Renderer>();
        Bounds caja = malla != null ? malla.bounds : new Bounds(edificio.position, new Vector3(12, 8, 12));
        Vector3 dentro = -datos.umbral.forward;
        Vector3 lado = Vector3.Cross(Vector3.up, dentro);   // eje X del interior
        float minLado = 999f, maxLado = -999f, maxFondo = 0f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 esquina = caja.center + Vector3.Scale(caja.extents, new Vector3((i & 1) == 0 ? -1 : 1, 0, (i & 2) == 0 ? -1 : 1));
            Vector3 d = esquina - datos.umbral.position;
            minLado = Mathf.Min(minLado, Vector3.Dot(d, lado));
            maxLado = Mathf.Max(maxLado, Vector3.Dot(d, lado));
            maxFondo = Mathf.Max(maxFondo, Vector3.Dot(d, dentro));
        }
        datos.ancho = Mathf.Clamp(maxLado - minLado - 1.2f, 5.5f, 18f);
        datos.fondo = Mathf.Clamp(maxFondo - .6f, 6f, 16f);
        if (datos.tipo == TipoEdificio.Casa) datos.fondo = Mathf.Max(datos.fondo, 8f);
        if (datos.tipo == TipoEdificio.Pisos) datos.ancho = Mathf.Max(datos.ancho, 8f);
        float centro = (minLado + maxLado) * .5f;
        float margen = datos.ancho * .5f - .6f * hojas - .8f;
        datos.desplazamiento = Mathf.Clamp(centro, -margen, margen);
    }

    static void CrearGestor()
    {
        GestorEdificios gestor = Object.FindAnyObjectByType<GestorEdificios>();
        if (gestor == null)
        {
            Transform managers = null;
            foreach (GameObject r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (r.name == "Managers") managers = r.transform;
            if (managers == null)
            {
                managers = new GameObject("Managers").transform;
                Undo.RegisterCreatedObjectUndo(managers.gameObject, "Managers");
            }
            GameObject objeto = new GameObject("GestorEdificios");
            Undo.RegisterCreatedObjectUndo(objeto, "Gestor de edificios");
            objeto.transform.SetParent(managers, false);
            gestor = objeto.AddComponent<GestorEdificios>();
        }
        SerializedObject so = new SerializedObject(gestor);
        so.FindProperty("jugador").objectReferenceValue = Object.FindAnyObjectByType<CamaraPrimeraPersona>();
        so.FindProperty("puertaTienda").objectReferenceValue = PrepararPuertas.Prefab("Puerta_Tienda");
        so.FindProperty("puertaCasa").objectReferenceValue = PrepararPuertas.Prefab("Puerta_Casa");
        so.FindProperty("puertaPisos").objectReferenceValue = PrepararPuertas.Prefab("Puerta_Interior");
        so.ApplyModifiedProperties();
    }
}
