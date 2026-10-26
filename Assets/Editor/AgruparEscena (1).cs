using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script de EDITOR: añade el menú "Herramientas > Agrupar escena".
// Mete cada objeto suelto de la escena en su grupo según cómo empieza su nombre.
// Versión rápida: NO se puede deshacer con Ctrl + Z. Haz un commit antes de usarlo.
public static class AgruparEscena
{
    [MenuItem("Herramientas/Agrupar escena")]
    public static void Agrupar()
    {
        // Quitar la selección para que el Inspector no intente dibujar cientos de objetos
        Selection.activeObject = null;

        Scene escena = SceneManager.GetActiveScene();

        // Crear (o encontrar) los grupos una sola vez
        Transform carreteras = ObtenerOCrearGrupo("Carreteras", escena);
        Transform edificios = ObtenerOCrearGrupo("Edificios", escena);
        Transform vehiculos = ObtenerOCrearGrupo("Vehiculos", escena);
        Transform decoracion = ObtenerOCrearGrupo("Decoracion", escena);

        // Foto de los objetos sueltos que hay ahora
        GameObject[] sueltos = escena.GetRootGameObjects();
        int movidos = 0;

        foreach (GameObject obj in sueltos)
        {
            string nombre = obj.name;
            Transform destino = null;

            if (nombre.StartsWith("Road")) destino = carreteras;
            else if (nombre.StartsWith("Building")) destino = edificios;
            else if (nombre.StartsWith("Vehicle")) destino = vehiculos;
            else if (nombre.StartsWith("Natures") || nombre.StartsWith("Props")) destino = decoracion;

            if (destino == null) continue; // Cámara, luz, grupos, etc. se quedan fuera

            obj.transform.SetParent(destino, true); // true = mantiene su posición en el mundo
            movidos++;
        }

        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("Agrupar escena: " + movidos + " objetos agrupados. Guarda con Ctrl + S.");
    }

    // Busca el grupo entre los objetos sueltos; si no existe, lo crea en (0, 0, 0)
    static Transform ObtenerOCrearGrupo(string nombre, Scene escena)
    {
        foreach (GameObject obj in escena.GetRootGameObjects())
        {
            if (obj.name == nombre) return obj.transform;
        }

        GameObject nuevo = new GameObject(nombre);
        return nuevo.transform;
    }
}
