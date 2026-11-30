using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Herramientas de EDITOR para construir la ciudad (menú "Herramientas").
// No van dentro del juego: solo ayudan a trabajar en la escena.
//
//  - Herramientas > Ordenar y nivelar mapa
//      Mete cada pieza suelta en su grupo, baja el césped un poco (Y = -0.02)
//      y deja las carreteras exactas en Y = 0. Así nunca se mezclan (z-fighting).
//      Úsala cada vez que termines de ampliar el mapa.
//  - Herramientas > Revisar alturas
//      Solo informa de lo que está mal, sin cambiar nada.
//
// No se puede deshacer con Ctrl + Z (así es rápida). Haz un commit antes.
public static class AgruparEscena
{
    const float AlturaCarretera = 0f;
    const float AlturaCesped = -0.02f;
    // Si una pieza está más lejos de 0 que esto, se considera colocada a propósito
    // (un puente, una terraza...) y no se toca, solo se avisa.
    const float Tolerancia = 0.5f;

    static readonly string[] Grupos = { "Suelo", "Carreteras", "Edificios", "Vehiculos", "Decoracion" };

    [MenuItem("Herramientas/Ordenar y nivelar mapa")]
    public static void OrdenarYNivelar()
    {
        // Sin selección, para que el Inspector no intente dibujar cientos de objetos
        Selection.activeObject = null;

        Scene escena = SceneManager.GetActiveScene();
        List<GameObject> piezas = PiezasDeLaEscena(escena); // foto antes de crear grupos

        Dictionary<string, Transform> grupos = new Dictionary<string, Transform>();
        foreach (string nombre in Grupos)
        {
            grupos[nombre] = ObtenerOCrearGrupo(nombre, escena);
        }

        int agrupados = 0;
        int nivelados = 0;
        List<string> avisos = new List<string>();

        foreach (GameObject obj in piezas)
        {
            string grupo = GrupoDe(obj.name);
            if (grupo == null) continue; // cámara, luz, etc.

            // Solo piezas sueltas o que ya están en un grupo.
            // Si es hija de otra pieza (por ejemplo, un cartel dentro de un edificio), se respeta.
            Transform padre = obj.transform.parent;
            if (padre != null && !EsGrupo(padre)) continue;

            // 1. Agrupar
            if (padre != grupos[grupo])
            {
                obj.transform.SetParent(grupos[grupo], true); // true = no se mueve en el mundo
                agrupados++;
            }

            // 2. Nivelar
            float alturaCorrecta;
            if (grupo == "Suelo") alturaCorrecta = AlturaCesped;
            else if (grupo == "Carreteras") alturaCorrecta = AlturaCarretera;
            else continue;

            Vector3 pos = obj.transform.position;
            if (Mathf.Abs(pos.y - alturaCorrecta) < 0.0001f) continue; // ya está bien

            if (Mathf.Abs(pos.y) < Tolerancia)
            {
                pos.y = alturaCorrecta;
                obj.transform.position = pos;
                nivelados++;
            }
            else
            {
                avisos.Add(obj.name + " (Y = " + pos.y + ")");
            }
        }

        // El césped no se puede seleccionar con clic en la escena:
        // así, al colocar carreteras, siempre pinchas la carretera y no el suelo.
        // Para volver a seleccionarlo, pulsa la mano junto a "Suelo" en la Hierarchy.
        SceneVisibilityManager.instance.DisablePicking(grupos["Suelo"].gameObject, true);

        EditorSceneManager.MarkSceneDirty(escena);

        string resumen = agrupados + " piezas agrupadas.\n" + nivelados + " piezas niveladas.";
        if (avisos.Count > 0)
        {
            resumen += "\n\n" + avisos.Count + " piezas muy altas o muy bajas, no tocadas (mira la Console).";
            foreach (string aviso in avisos) Debug.LogWarning("Altura rara, revisar a mano: " + aviso);
        }
        Debug.Log("Ordenar y nivelar mapa: " + resumen.Replace("\n", " "));
        EditorUtility.DisplayDialog("Ordenar y nivelar mapa", resumen + "\n\nGuarda con Ctrl + S.", "OK");
    }

    [MenuItem("Herramientas/Revisar alturas")]
    public static void RevisarAlturas()
    {
        Selection.activeObject = null;
        Scene escena = SceneManager.GetActiveScene();

        int cespedMal = 0;
        int carreteraMal = 0;

        foreach (GameObject obj in PiezasDeLaEscena(escena))
        {
            string grupo = GrupoDe(obj.name);
            Transform padre = obj.transform.parent;
            if (grupo == null || (padre != null && !EsGrupo(padre))) continue;

            float y = obj.transform.position.y;
            if (grupo == "Suelo" && Mathf.Abs(y - AlturaCesped) >= 0.0001f)
            {
                cespedMal++;
                Debug.Log("Césped a altura incorrecta: " + obj.name + " (Y = " + y + ")", obj);
            }
            else if (grupo == "Carreteras" && Mathf.Abs(y - AlturaCarretera) >= 0.0001f)
            {
                carreteraMal++;
                Debug.Log("Carretera a altura incorrecta: " + obj.name + " (Y = " + y + ")", obj);
            }
        }

        EditorUtility.DisplayDialog("Revisar alturas",
            "Césped fuera de Y = -0.02: " + cespedMal +
            "\nCarreteras fuera de Y = 0: " + carreteraMal +
            "\n\nLa lista está en la Console. Para arreglarlo: Herramientas > Ordenar y nivelar mapa.",
            "OK");
    }

    // Decide el grupo según cómo empieza el nombre de la pieza
    static string GrupoDe(string nombre)
    {
        if (nombre.StartsWith("Natures_Grass Tile")) return "Suelo"; // antes que "Natures"
        if (nombre.StartsWith("Road")) return "Carreteras";
        if (nombre.StartsWith("Building")) return "Edificios";
        if (nombre.StartsWith("Vehicle")) return "Vehiculos";
        if (nombre.StartsWith("Natures") || nombre.StartsWith("Props")) return "Decoracion";
        return null;
    }

    static bool EsGrupo(Transform t)
    {
        return t.parent == null && System.Array.IndexOf(Grupos, t.name) >= 0;
    }

    // Todas las piezas de la escena (la pieza entera, no sus partes internas)
    static List<GameObject> PiezasDeLaEscena(Scene escena)
    {
        List<GameObject> lista = new List<GameObject>();
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = t.gameObject;
                if (PrefabUtility.IsPartOfPrefabInstance(go) &&
                    PrefabUtility.GetOutermostPrefabInstanceRoot(go) != go) continue;
                lista.Add(go);
            }
        }
        return lista;
    }

    // Busca el grupo entre los objetos sueltos; si no existe, lo crea en (0, 0, 0)
    static Transform ObtenerOCrearGrupo(string nombre, Scene escena)
    {
        foreach (GameObject obj in escena.GetRootGameObjects())
        {
            if (obj.name == nombre) return obj.transform;
        }
        return new GameObject(nombre).transform;
    }
}
