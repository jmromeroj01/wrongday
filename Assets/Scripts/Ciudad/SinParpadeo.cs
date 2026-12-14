using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Evita el "parpadeo" (z-fighting) entre piezas hechas con cubos: cuando dos caras miran hacia el mismo
// lado y están exactamente en el mismo plano (una pared de un color encima de otra, el marco de una puerta
// con el canto de la pared...), la tarjeta gráfica no sabe cuál pintar delante y se ven rayas que cambian
// de color al moverse. Aquí se busca cada pareja así y se saca la pieza pequeña 4 mm hacia fuera.
public static class SinParpadeo
{
    const float Tolerancia = .0015f;   // caras a menos de 1,5 mm se consideran el mismo plano
    const float Empuje = .004f;        // lo que se adelanta la pieza pequeña

    struct Pieza
    {
        public Transform t;
        public Vector3 centro, tamaño;   // en el espacio de la raíz
        public int[] ejeLocal;           // qué eje del cubo va en cada eje de la raíz
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AlCargar()
    {
        SceneManager.sceneLoaded -= EscenaCargada;   // (sin recarga de dominio, para no apuntarse dos veces)
        SceneManager.sceneLoaded += EscenaCargada;
        ArreglarEscena(SceneManager.GetActiveScene());
    }

    static void EscenaCargada(Scene escena, LoadSceneMode modo) => ArreglarEscena(escena);

    static void ArreglarEscena(Scene escena)
    {
        if (!escena.isLoaded) return;
        int total = 0;
        foreach (GameObject raiz in escena.GetRootGameObjects()) total += Arreglar(raiz.transform);
        if (total > 0) Debug.Log("SinParpadeo: " + total + " caras separadas en " + escena.name);
    }

    // Se puede llamar también al crear un interior en tiempo de juego.
    // Las piezas se agrupan por su giro (edificios girados), y cada grupo se mira en sus propios ejes.
    public static int Arreglar(Transform raiz)
    {
        if (raiz == null) return 0;
        var grupos = new Dictionary<int, List<Transform>>();
        foreach (MeshFilter filtro in raiz.GetComponentsInChildren<MeshFilter>())
        {
            if (!EsCuboDeUnity(filtro.sharedMesh)) continue;
            Renderer r = filtro.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            Transform t = filtro.transform;
            // nada que se mueva (coches, personajes)
            if (t.GetComponentInParent<Rigidbody>() != null || t.GetComponentInParent<Animator>() != null) continue;
            Vector3 giro = t.rotation.eulerAngles;
            int clave = Mathf.RoundToInt(Mathf.Repeat(giro.y, 90f) * 10f) % 900;
            List<Transform> lista;
            if (!grupos.TryGetValue(clave, out lista)) grupos[clave] = lista = new List<Transform>();
            lista.Add(t);
        }
        int total = 0;
        var marco = new GameObject("SinParpadeo (temporal)").transform;
        foreach (var grupo in grupos)
        {
            if (grupo.Value.Count < 2) continue;
            marco.rotation = Quaternion.Euler(0, grupo.Key / 10f, 0);
            total += Resolver(marco, grupo.Value);
        }
        Object.Destroy(marco.gameObject);
        return total;
    }

    static int Resolver(Transform raiz, List<Transform> cubos)
    {
        var piezas = new List<Pieza>();
        foreach (Transform t in cubos)
        {
            Pieza p;
            if (Medir(raiz, t, out p)) piezas.Add(p);
        }
        if (piezas.Count < 2) return 0;

        // empujes[i][eje*2 + lado]: esta cara hay que adelantarla
        var empujes = new bool[piezas.Count, 6];
        int cuantas = 0;
        for (int eje = 0; eje < 3; eje++)
            for (int lado = 0; lado < 2; lado++)
            {
                // Agrupamos las caras por su posición (cajones de 2 mm) para no comparar todas con todas
                var cajones = new Dictionary<long, List<int>>();
                for (int i = 0; i < piezas.Count; i++)
                {
                    long clave = (long)Mathf.Floor(Cara(piezas[i], eje, lado) / .002f);
                    List<int> lista;
                    if (!cajones.TryGetValue(clave, out lista)) cajones[clave] = lista = new List<int>();
                    lista.Add(i);
                }
                foreach (var par in cajones)
                    for (int vecino = 0; vecino <= 1; vecino++)
                    {
                        List<int> otra;
                        if (!cajones.TryGetValue(par.Key + vecino, out otra)) continue;
                        List<int> una = par.Value;
                        for (int a = 0; a < una.Count; a++)
                            for (int b = vecino == 0 ? a + 1 : 0; b < otra.Count; b++)
                            {
                                int i = una[a], j = otra[b];
                                if (i == j) continue;
                                if (Mathf.Abs(Cara(piezas[i], eje, lado) - Cara(piezas[j], eje, lado)) > Tolerancia) continue;
                                if (!Solapan(piezas[i], piezas[j], eje)) continue;
                                // sale la que tiene menos superficie en esa cara (el marco, el zócalo...)
                                int sale = Superficie(piezas[i], eje) <= Superficie(piezas[j], eje) ? i : j;
                                if (!empujes[sale, eje * 2 + lado]) { empujes[sale, eje * 2 + lado] = true; cuantas++; }
                            }
                    }
            }

        for (int i = 0; i < piezas.Count; i++)
            for (int eje = 0; eje < 3; eje++)
                for (int lado = 0; lado < 2; lado++)
                    if (empujes[i, eje * 2 + lado]) Adelantar(raiz, piezas[i], eje, lado == 1 ? 1 : -1);
        return cuantas;
    }

    // El cubo de Unity (1 x 1 x 1, centrado); los modelos de Blender también se llaman "Cube" y no valen
    static bool EsCuboDeUnity(Mesh m)
    {
        if (m == null || m.name != "Cube" || m.vertexCount != 24) return false;
        return m.bounds.center.sqrMagnitude < 1e-6f && (m.bounds.size - Vector3.one).sqrMagnitude < 1e-6f;
    }

    static bool Medir(Transform raiz, Transform t, out Pieza p)
    {
        p = new Pieza { t = t, ejeLocal = new int[3] };
        p.centro = raiz.InverseTransformPoint(t.position);
        Vector3 tamaño = Vector3.zero;
        for (int local = 0; local < 3; local++)
        {
            Vector3 eje = Vector3.zero;
            eje[local] = 1;
            Vector3 v = raiz.InverseTransformVector(t.TransformVector(eje));
            float largo = v.magnitude;
            if (largo < 1e-5f) return false;
            // tiene que ir recto respecto a la raíz (paredes y marcos sí; lo girado se deja)
            int dominante = 0;
            for (int k = 1; k < 3; k++) if (Mathf.Abs(v[k]) > Mathf.Abs(v[dominante])) dominante = k;
            if (Mathf.Abs(v[dominante]) < largo * .9999f) return false;
            tamaño[dominante] = largo;
            p.ejeLocal[dominante] = local;
        }
        if (tamaño.x <= 0 || tamaño.y <= 0 || tamaño.z <= 0) return false;
        p.tamaño = tamaño;
        return true;
    }

    static float Cara(Pieza p, int eje, int lado) => p.centro[eje] + (lado == 1 ? .5f : -.5f) * p.tamaño[eje];

    static float Superficie(Pieza p, int eje) => p.tamaño[(eje + 1) % 3] * p.tamaño[(eje + 2) % 3];

    // Se tocan de verdad (no solo por un borde) en los otros dos ejes
    static bool Solapan(Pieza a, Pieza b, int eje)
    {
        for (int k = 0; k < 3; k++)
        {
            if (k == eje) continue;
            float desde = Mathf.Max(a.centro[k] - a.tamaño[k] * .5f, b.centro[k] - b.tamaño[k] * .5f);
            float hasta = Mathf.Min(a.centro[k] + a.tamaño[k] * .5f, b.centro[k] + b.tamaño[k] * .5f);
            if (hasta - desde < .002f) return false;
        }
        return true;
    }

    static void Adelantar(Transform raiz, Pieza p, int eje, int signo)
    {
        Vector3 direccion = Vector3.zero;
        direccion[eje] = signo;
        p.t.position += raiz.TransformVector(direccion * Empuje * .5f);
        int local = p.ejeLocal[eje];
        Vector3 escala = p.t.localScale;
        escala[local] *= (p.tamaño[eje] + Empuje) / p.tamaño[eje];
        p.t.localScale = escala;
    }
}
