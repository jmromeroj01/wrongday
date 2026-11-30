using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CompletarMapaCiudad
{
    const string Escena = "Assets/Scenes/MapaV1.unity";
    const string Pack = "Assets/SimplePoly City - Low Poly Assets/Prefab/";
    const string Proyecto = "Barrio y espacio publico";
    const string Plaza = "Roads/Road Concrete Tile.prefab";
    const string Edificio = "Buildings/Building_";
    const string Planta = "Natures/Natures_";
    const string Mueble = "Props/Props_";

    [MenuItem("Herramientas/Ciudad/Completar MapaV1")]
    public static void Construir()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de construir.");
        Scene escena = SceneManager.GetSceneByPath(Escena);
        bool abiertaAqui = !escena.IsValid() || !escena.isLoaded;
        if (abiertaAqui) escena = EditorSceneManager.OpenScene(Escena, OpenSceneMode.Additive);
        if (escena.isDirty) throw new InvalidOperationException("Guarda los cambios de MapaV1 antes de construir.");
        GameObject decoracion = Raiz(escena, "Decoracion");
        if (decoracion.transform.Find(Proyecto) != null)
            throw new InvalidOperationException("La ampliacion ya esta guardada en MapaV1.");

        var obra = new Obra(escena, decoracion.transform);
        try
        {
            obra.Parcelas();
            obra.Detalles();
            obra.Verificar();
            if (!EditorSceneManager.SaveScene(escena))
                throw new InvalidOperationException("Unity no pudo guardar MapaV1.");
            Debug.Log(obra.Informe);
            if (abiertaAqui && !Application.isBatchMode) EditorSceneManager.CloseScene(escena, true);
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(obra.Raiz.gameObject);
            throw;
        }
    }

    static GameObject Raiz(Scene escena, string nombre) =>
        escena.GetRootGameObjects().Single(objeto => objeto.name == nombre);

    sealed class Obra
    {
        readonly List<Bounds> ocupacion = new();
        readonly List<Bounds> calles = new();
        readonly List<Bounds> accesos = new();
        readonly List<(Transform pieza, float baseY)> colocados = new();
        readonly List<(Vector2 centro, Transform grupo)> parques = new();
        readonly Dictionary<string, GameObject> prefabs = new();
        int edificios, caminos, mobiliario, descartados;

        public Transform Raiz { get; }
        public string Informe => $"[MapaV1] Ampliacion guardada. Edificios: {edificios}; pavimentos: {caminos}; detalles: {mobiliario}; alternativas descartadas: {descartados}.";

        public Obra(Scene escena, Transform decoracion)
        {
            foreach (Transform pieza in CompletarMapaCiudad.Raiz(escena, "Carreteras").transform)
                foreach (Renderer render in pieza.GetComponentsInChildren<Renderer>())
                    if (render.enabled && render.bounds.size.x > 1f && render.bounds.size.z > 1f)
                        calles.Add(render.bounds);
            foreach (string grupo in new[] { "Edificios", "Decoracion", "Vehiculos", "Vehiculos_Aparcados" })
            foreach (Transform pieza in CompletarMapaCiudad.Raiz(escena, grupo).transform)
                foreach (Renderer render in pieza.GetComponentsInChildren<Renderer>())
                    if (render.enabled && render.bounds.size.y > .45f && render.bounds.max.y > .35f
                        && render.bounds.min.y < 4f && render.bounds.size.x < 100f && render.bounds.size.z < 100f)
                        ocupacion.Add(render.bounds);
            foreach (Vector2 punto in new[] { new Vector2(46,51), new Vector2(69,86), new Vector2(90,69),
                new Vector2(112,16), new Vector2(69,27), new Vector2(329,41), new Vector2(91,111),
                new Vector2(29,68), new Vector2(328,96), new Vector2(46,68), new Vector2(68,15),
                new Vector2(112,42), new Vector2(83,232), new Vector2(128,216), new Vector2(-108,76),
                new Vector2(-172,76), new Vector2(328,79), new Vector2(412,-66), new Vector2(232,216),
                new Vector2(82,8), new Vector2(66,25), new Vector2(92,66), new Vector2(333,45), new Vector2(331,88) })
                accesos.Add(new Bounds(new Vector3(punto.x, 0f, punto.y), new Vector3(8f, 1f, 8f)));
            Raiz = Grupo(decoracion, Proyecto);
        }

        public void Parcelas()
        {
            Transform norte = Grupo(Raiz, "Residencial norte");
            Fila(norte, 133, 248, 309, 23, 0, "House_01_color03", "House_03_color02", "House_04_color03", "House_02_color01");
            Fila(norte, 13, 262, 331, 23, 180, "House_02_color02", "House_03_color01", "House_01_color02", "House_04_color02");
            Fila(norte, 253, 329, 309, 23, 0, "House_03_color03", "House_01_color01", "House_02_color03");

            Transform civico = Grupo(Raiz, "Distrito civico");
            Fila(civico, 132, 169, 251, 22, 180, "Residential_color01", "Books Shop", "Coffee Shop");
            Fila(civico, 133, 211, 171, 23, 0, "Residential_color02", "Drug Store", "Clothing");
            Fila(civico, 133, 211, 149, 23, 180, "Bakery", "Residential_color03", "Music Store");
            Fila(civico, 248, 229, 309, 23, 0, "Residential_color01", "Restaurant", "Gift Shop");

            Transform servicios = Grupo(Raiz, "Corredor comercial e industrial");
            Fila(servicios, 253, 109, 309, 22, 0, "Auto Service", "Fast Food", "Super Market");
            Fila(servicios, 332, 129, 407, 25, 180, "Chicken Shop", "Pizza", "Gas Station");
            Fila(servicios, 332, 107, 399, 24, 0, "Auto Service", "Factory", "Super Market");
            Fila(servicios, 252, 8, 312, 24, 180, "Coffee Shop", "Auto Service", "Super Market");
            Fila(servicios, 336, -111, 404, 23, 180, "Auto Service", "Factory", "Super Market");
            Fila(servicios, 332, -69, 407, 25, 0, "Pizza", "Fast Food", "Gas Station");

            Transform oesteResidencial = Grupo(Raiz, "Residencial oeste");
            Fila(oesteResidencial, -168, 86, -118, 23, 0, "House_01_color02", "House_02_color03", "House_04_color02");
            Fila(oesteResidencial, -165, 48, -115, 23, 180, "House_02_color01", "House_03_color01", "House_01_color03");

            Transform conexiones = Grupo(Raiz, "Calles de servicio y conexiones");
            Tramo(conexiones, -18, 144, 5.5f, 140f);
            Tramo(conexiones, 332, 318, 5.5f, 108f);
            foreach (float z in new[] { 94f, 172f, 258f })
                Tramos(conexiones, -18f, -92f, z);
            foreach (float z in new[] { 225f, 277f, 326f, 380f })
                Tramos(conexiones, 332f, 417f, z);

            // La franja entre la residencia y el centro tiene terreno edificable libre.
            Fila(oesteResidencial, -88, 110, -30, 21, 180, "House_03_color01", "House_04_color03", "House_01_color02");
            Fila(oesteResidencial, -88, 151, -30, 21, 0, "House_02_color03", "House_01_color03", "House_04_color02");
            Fila(oesteResidencial, -88, 199, -30, 21, 180, "House_04_color01", "House_02_color01", "House_03_color02");
            Fila(oesteResidencial, -88, 241, -30, 21, 0, "House_01_color01", "House_03_color03", "House_02_color02");
            Fila(civico, 343, 202, 411, 22, 0, "Residential_color03", "Coffee Shop", "Books Shop", "Residential_color02");
            Fila(civico, 343, 244, 411, 22, 180, "Drug Store", "Restaurant", "Gift Shop", "Residential_color01");
            Fila(servicios, 343, 304, 411, 23, 0, "Music Store", "Super Market", "Auto Service");
            Fila(servicios, 343, 350, 411, 23, 180, "Gas Station", "Factory", "Fast Food");

            Transform oeste = Grupo(Raiz, "Paseos y jardines");
            foreach (Vector2 centro in new[] { new Vector2(57, 139), new Vector2(59, 219), new Vector2(179, 113),
                new Vector2(271, 277), new Vector2(287, 87), new Vector2(347, 110),
                new Vector2(-137, 73), new Vector2(59, 279), new Vector2(299, 354), new Vector2(179, 356),
                new Vector2(365, -95), new Vector2(278, 43), new Vector2(57, 29),
                new Vector2(-70, 131), new Vector2(-55, 221), new Vector2(360, 265), new Vector2(390, 365) })
                if (Pavimento(oeste, centro.x, centro.y, 10f, 2.6f, "Paseo") != null)
                    parques.Add((centro, oeste));
        }

        void Tramos(Transform grupo, float inicio, float fin, float z)
        {
            float direccion = Mathf.Sign(fin - inicio);
            foreach (float longitud in new[] { Mathf.Abs(fin - inicio) - 3f, 55f, 38f, 23f })
                if (Tramo(grupo, inicio + direccion * (3f + longitud / 2f), z, longitud, 5.5f))
                    break;
        }

        bool Tramo(Transform grupo, float x, float z, float ancho, float fondo)
        {
            GameObject calle = Pavimento(grupo, x, z, ancho, fondo, "Calle de servicio");
            if (calle == null) return false;
            ocupacion.Add(new Bounds(new Vector3(x, 0f, z), new Vector3(ancho, 1f, fondo)));
            bool horizontal = ancho > fondo;
            float ax = x + (horizontal ? 0 : ancho / 2 + 1.1f);
            float az = z + (horizontal ? fondo / 2 + 1.1f : 0);
            Pavimento(grupo, ax, az, horizontal ? ancho : 1.8f, horizontal ? 1.8f : fondo, "Acera");
            Detalle(Mueble + "Traffic Sign_stop.prefab", grupo,
                horizontal ? x - ancho / 2 + 2f : ax + 1.2f,
                horizontal ? az + 1.2f : z - fondo / 2 + 2f, horizontal ? 90 : 0);
            return true;
        }

        void Fila(Transform grupo, int inicio, int z, int fin, int paso, int giro, params string[] catalogo)
        {
            for (int x = inicio, i = 0; x <= fin; x += paso, i++)
            {
                int direccion = giro == 0 ? 1 : -1;
                GameObject edificio = null;
                foreach (Vector2 ajuste in new[] { Vector2.zero, new Vector2(-5,0), new Vector2(5,0),
                    new Vector2(0,-5), new Vector2(0,5), new Vector2(-7,-4), new Vector2(7,4),
                    new Vector2(-7,4), new Vector2(7,-4) })
                {
                    edificio = Poner(Edificio + catalogo[i % catalogo.Length] + ".prefab", grupo,
                        x + ajuste.x, z + ajuste.y, giro, i % 3 == 1 ? .92f : 1f, .65f, true);
                    if (edificio != null) break;
                }
                if (edificio == null) continue;
                edificios++;
                Limites(edificio, out Bounds caja);
                float frente = direccion > 0 ? caja.max.z : caja.min.z;
                float px = caja.center.x;
                Pavimento(grupo, px, frente + direccion * 1.72f, 3.0f, 3.05f, "Acceso peatonal");
                if (i % 2 == 0)
                    Pavimento(grupo, caja.max.x + 2.55f, frente + direccion, 4.4f, 7.0f, "Bahia de aparcamiento");
                Detalle(Mueble + "Street Light.prefab", grupo, px + 2.8f, frente + direccion * 2.4f, giro);
                Detalle(Planta + "Pot Bush_small.prefab", grupo, px - 2.6f, frente + direccion * 1.1f, giro);
            }
        }

        public void Detalles()
        {
            foreach (var parque in parques)
            {
                float x = parque.centro.x, z = parque.centro.y;
                Transform grupo = Grupo(parque.grupo, $"Paseo {x:0} - {z:0}");
                Detalle(Mueble + "Bench_1.prefab", grupo, x - 2.4f, z + 2.4f, 180);
                Detalle(Mueble + "Dustbin.prefab", grupo, x + 1f, z + 2.4f, 0);
                Detalle(Mueble + "Street Light.prefab", grupo, x + 4.5f, z + 2.7f, 180);
                Detalle(Planta + "Cube Tree.prefab", grupo, x - 5f, z + 5f, 90, .82f);
                Detalle(Planta + "Big Tree.prefab", grupo, x + 5f, z - 5f, 0, .72f);
                Detalle(Planta + "Bush_02.prefab", grupo, x - 4.5f, z - 3.5f, 90);
                Detalle(Planta + "Bush_01.prefab", grupo, x + 2.4f, z - 3.2f, 0, .85f);
            }
        }

        void Detalle(string ruta, Transform padre, float x, float z, int giro, float escala = 1f)
        {
            bool solido = ruta.StartsWith(Mueble, StringComparison.Ordinal);
            if (Poner(ruta, padre, x, z, giro, escala, .2f, solido) != null) mobiliario++;
        }

        GameObject Pavimento(Transform padre, float x, float z, float ancho, float fondo, string nombre)
        {
            var pieza = Instancia(Plaza, padre, x, z, 0, 1f);
            Limites(pieza, out Bounds medidas);
            pieza.transform.localScale = new Vector3(ancho / medidas.size.x, 1f, fondo / medidas.size.z);
            Limites(pieza, out Bounds caja);
            Vector3 p = pieza.transform.position;
            pieza.transform.position = new Vector3(p.x + x - caja.center.x, p.y + .025f - caja.max.y, p.z + z - caja.center.z);
            Limites(pieza, out caja);
            if (Bloqueado(caja, .06f)) return Descartar(pieza);
            pieza.name = nombre;
            caminos++;
            Finalizar(pieza, caja.min.y);
            return pieza;
        }

        GameObject Poner(string ruta, Transform padre, float x, float z, int giro, float escala, float margen, bool solido)
        {
            var pieza = Instancia(ruta, padre, x, z, giro, escala);
            Limites(pieza, out Bounds caja);
            if (Bloqueado(caja, margen)) return Descartar(pieza);
            pieza.transform.position -= Vector3.up * caja.min.y;
            Limites(pieza, out caja);
            if (solido)
            {
                foreach (MeshFilter filtro in pieza.GetComponentsInChildren<MeshFilter>())
                {
                    if (filtro.sharedMesh == null || filtro.GetComponent<Collider>() != null) continue;
                    filtro.gameObject.AddComponent<MeshCollider>().sharedMesh = filtro.sharedMesh;
                }
            }
            ocupacion.Add(caja);
            Finalizar(pieza, 0f);
            return pieza;
        }

        GameObject Instancia(string ruta, Transform padre, float x, float z, int giro, float escala)
        {
            if (!prefabs.TryGetValue(ruta, out GameObject prefab))
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + ruta);
                if (prefab == null) throw new InvalidOperationException("Falta el recurso " + ruta);
                prefabs.Add(ruta, prefab);
            }
            var pieza = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            pieza.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0, giro, 0));
            pieza.transform.localScale *= escala;
            return pieza;
        }

        GameObject Descartar(GameObject pieza)
        {
            descartados++;
            UnityEngine.Object.DestroyImmediate(pieza);
            return null;
        }

        void Finalizar(GameObject pieza, float baseY)
        {
            colocados.Add((pieza.transform, baseY));
            foreach (Transform parte in pieza.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(parte.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(parte.gameObject) | StaticEditorFlags.BatchingStatic);
        }

        bool Bloqueado(Bounds caja, float margen)
        {
            caja.Expand(new Vector3(margen * 2, 0f, margen * 2));
            return calles.Any(otra => Cruce(caja, otra)) || ocupacion.Any(otra => Cruce(caja, otra))
                || accesos.Any(otra => Cruce(caja, otra));
        }

        static bool Cruce(Bounds a, Bounds b) =>
            a.min.x < b.max.x && a.max.x > b.min.x && a.min.z < b.max.z && a.max.z > b.min.z;

        public void Verificar()
        {
            if (edificios < 12 || caminos < 12 || mobiliario < 18)
                throw new InvalidOperationException($"Faltan categorias. {Informe}");
            foreach (var entrada in colocados)
            {
                if (!Limites(entrada.pieza.gameObject, out Bounds caja) ||
                    Mathf.Abs(caja.min.y - entrada.baseY) > .03f ||
                    calles.Any(calle => Cruce(caja, calle)))
                    throw new InvalidOperationException("Pieza mal apoyada o sobre la carretera: " + entrada.pieza.name);
            }
        }
    }

    static Transform Grupo(Transform padre, string nombre)
    {
        var grupo = new GameObject(nombre);
        SceneManager.MoveGameObjectToScene(grupo, padre.gameObject.scene);
        grupo.transform.SetParent(padre, false);
        return grupo.transform;
    }

    static bool Limites(GameObject pieza, out Bounds caja)
    {
        caja = default;
        bool hay = false;
        foreach (Renderer render in pieza.GetComponentsInChildren<Renderer>())
        {
            if (!render.enabled) continue;
            if (!hay) caja = render.bounds;
            else caja.Encapsulate(render.bounds);
            hay = true;
        }
        return hay;
    }
}
