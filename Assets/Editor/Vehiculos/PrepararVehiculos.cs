using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramientas para los coches de la ciudad:
//  - Asignar ids fijos a los coches aparcados (para el guardado de vehículos).
//  - Colocar los coches de lujo (HyperCars) en sitios escondidos y dejarlos listos para conducir.
//  - Crear el objeto Managers/GuardadoVehiculos.
public static class PrepararVehiculos
{
    const string Carpeta = "Assets/HyperCars/Prefabs/";

    // Escondites elegidos a mano. Ninguno está en una calle principal.
    class Escondite
    {
        public string id, nombre, modelo;
        public Vector3 posicion;
        public float giro;
        public Escondite(string id, string nombre, string modelo, Vector3 posicion, float giro)
        {
            this.id = id; this.nombre = nombre; this.modelo = modelo; this.posicion = posicion; this.giro = giro;
        }
    }

    static readonly Escondite[] Escondites =
    {
        // Callejón entre la trasera del banco y el restaurante de comida rápida
        new Escondite("lujo-callejon-banco", "Deportivo · callejón del banco", "Hypercar1_Detailed", new Vector3(105.5f, 0, 23.7f), 90),
        // Rendija entre dos naves del polígono industrial (fila sur)
        new Escondite("lujo-poligono", "Deportivo · entre naves del polígono", "Hypercar2_Detailed", new Vector3(382.2f, 0, -82f), 0),
        // Entrada privada de una casa de la urbanización del norte
        new Escondite("lujo-urbanizacion", "Deportivo · entrada de la urbanización", "Hypercar3_Detailed", new Vector3(227f, 0, 384.5f), 0),
    };

    [MenuItem("Tools/Vehiculos/1. Asignar ids a los coches aparcados")]
    public static void AsignarIds()
    {
        GameObject grupo = GameObject.Find("Vehiculos_Aparcados");
        if (grupo == null)
        {
            Debug.LogWarning("No encuentro Vehiculos_Aparcados en la escena.");
            return;
        }
        // Primero se apuntan los ids que ya existen para no repetir ninguno
        List<string> usados = new List<string>();
        foreach (IdentidadVehiculo identidad in Object.FindObjectsByType<IdentidadVehiculo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!string.IsNullOrEmpty(identidad.id) && !usados.Contains(identidad.id)) usados.Add(identidad.id);
            else if (!string.IsNullOrEmpty(identidad.id)) identidad.id = "";   // repetido: se le dará uno nuevo
        }

        int numero = 1;
        int nuevos = 0;
        foreach (Transform coche in grupo.transform)
        {
            if (!coche.name.StartsWith("Vehicle_")) continue;
            IdentidadVehiculo identidad = coche.GetComponent<IdentidadVehiculo>();
            if (identidad == null) identidad = Undo.AddComponent<IdentidadVehiculo>(coche.gameObject);
            if (!string.IsNullOrEmpty(identidad.id)) continue;

            string id = "aparcado-" + numero.ToString("00");
            while (usados.Contains(id))
            {
                numero++;
                id = "aparcado-" + numero.ToString("00");
            }
            Undo.RecordObject(identidad, "Asignar id");
            identidad.id = id;
            usados.Add(id);
            nuevos++;
        }
        EditorSceneManager.MarkSceneDirty(grupo.scene);
        Debug.Log("Ids de vehículos: " + nuevos + " nuevos, " + usados.Count + " en total.");
    }

    [MenuItem("Tools/Vehiculos/2. Colocar coches de lujo")]
    public static void ColocarCochesDeLujo()
    {
        // Va en su propia raíz, al lado de Vehiculos_Aparcados (la raíz "Vehiculos" antigua está desactivada)
        foreach (GameObject r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (r.name == "Vehiculos_Lujo") Undo.DestroyObjectImmediate(r);
        Transform grupo = BuscarRaiz("Vehiculos_Lujo");

        foreach (Escondite sitio in Escondites)
        {
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Carpeta + sitio.modelo + ".prefab");
            if (modelo == null)
            {
                Debug.LogWarning("No encuentro " + sitio.modelo);
                continue;
            }
            GameObject coche = (GameObject)PrefabUtility.InstantiatePrefab(modelo, grupo);
            coche.name = sitio.nombre;

            // Apoyado en el suelo, igual que los coches de las plazas de ConduccionCiudad
            Vector3 posicion = sitio.posicion;
            RaycastHit suelo;
            if (Physics.Raycast(posicion + Vector3.up * 3f, Vector3.down, out suelo, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                posicion.y = suelo.point.y + .035f;
            coche.transform.SetPositionAndRotation(posicion, Quaternion.Euler(0, sitio.giro, 0));

            // Caja de colisión con la medida de la carrocería (la usa ConduccionCiudad para chocar)
            BoxCollider caja = coche.AddComponent<BoxCollider>();
            Bounds medida = MedidaLocal(coche);
            caja.center = medida.center;
            caja.size = medida.size;

            // Rigidbody cinemático: el coche lo mueve el sistema de conducción, así nunca vuelca
            Rigidbody cuerpo = coche.AddComponent<Rigidbody>();
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
            cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
            cuerpo.mass = 1400f;

            coche.AddComponent<CocheDeportivo>();
            coche.AddComponent<IdentidadVehiculo>().id = sitio.id;
        }

        // Un poco de personalidad para cada uno (todo se puede cambiar en el Inspector)
        CocheDeportivo[] deportivos = grupo.GetComponentsInChildren<CocheDeportivo>();
        if (deportivos.Length == 3)
        {
            deportivos[0].multiplicadorVelocidad = 1.8f;    // equilibrado
            deportivos[1].multiplicadorVelocidad = 2.0f;    // el más rápido, el más escondido
            deportivos[1].multiplicadorAceleracion = 2.8f;
            deportivos[1].agarreDerrape = .65f;
            deportivos[2].multiplicadorVelocidad = 1.65f;   // más dócil y con más agarre
            deportivos[2].agarreDerrape = .9f;
            deportivos[2].anguloMaximoDerrape = 52f;
        }
        EditorSceneManager.MarkSceneDirty(grupo.gameObject.scene);
        Selection.activeGameObject = grupo.gameObject;
        Debug.Log("Coches de lujo colocados: " + grupo.childCount);
    }

    [MenuItem("Tools/Vehiculos/3. Crear gestor de guardado de vehículos")]
    public static void CrearGestor()
    {
        if (Object.FindAnyObjectByType<GuardadoVehiculos>() != null)
        {
            Debug.Log("Ya existe un GuardadoVehiculos en la escena.");
            return;
        }
        Transform managers = BuscarRaiz("Managers");
        GameObject gestor = new GameObject("GuardadoVehiculos");
        Undo.RegisterCreatedObjectUndo(gestor, "Gestor de vehículos");
        gestor.transform.SetParent(managers, false);
        gestor.AddComponent<GuardadoVehiculos>();
        EditorSceneManager.MarkSceneDirty(gestor.scene);
    }

    static Transform BuscarRaiz(string nombre)
    {
        foreach (GameObject r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (r.name == nombre) return r.transform;
        GameObject nueva = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(nueva, "Crear " + nombre);
        return nueva.transform;
    }

    // Medida de todas las mallas del coche, en coordenadas del propio coche
    static Bounds MedidaLocal(GameObject coche)
    {
        Bounds total = new Bounds(Vector3.zero, Vector3.zero);
        bool primera = true;
        foreach (Renderer malla in coche.GetComponentsInChildren<Renderer>())
        {
            Bounds b = malla.bounds;
            Vector3 centro = coche.transform.InverseTransformPoint(b.center);
            Vector3 tam = coche.transform.InverseTransformVector(b.size);
            tam = new Vector3(Mathf.Abs(tam.x), Mathf.Abs(tam.y), Mathf.Abs(tam.z));
            Bounds local = new Bounds(centro, tam);
            if (primera) { total = local; primera = false; }
            else total.Encapsulate(local);
        }
        return total;
    }
}
