using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Script de EDITOR: añade el menú "Herramientas > Agrupar escena".
// Mete cada objeto suelto de la escena en su grupo según cómo empieza su nombre.
// Se puede deshacer con Ctrl + Z.
public static class AgruparEscena
{
    [MenuItem("Herramientas/Agrupar escena")]
    public static void Agrupar()
    {
        Scene escena = SceneManager.GetActiveScene();

        // Foto de los objetos sueltos que hay AHORA (antes de crear los grupos)
        GameObject[] sueltos = escena.GetRootGameObjects();
        int movidos = 0;

        foreach (GameObject obj in sueltos)
        {
            string nombreGrupo = ObtenerGrupo(obj.name);
            if (nombreGrupo == null) continue; // Cámara, luz, etc. se quedan fuera

            GameObject grupo = ObtenerOCrearGrupo(nombreGrupo, escena);
            Undo.SetTransformParent(obj.transform, grupo.transform, "Agrupar escena");
            movidos++;
        }

        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("Agrupar escena: " + movidos + " objetos agrupados.");
    }

    // Decide el grupo según el principio del nombre
    static string ObtenerGrupo(string nombre)
    {
        if (nombre.StartsWith("Road")) return "Carreteras";
        if (nombre.StartsWith("Building")) return "Edificios";
        if (nombre.StartsWith("Vehicle")) return "Vehiculos";
        if (nombre.StartsWith("Natures") || nombre.StartsWith("Props")) return "Decoracion";
        return null;
    }

    // Busca el grupo entre los objetos sueltos; si no existe, lo crea en (0, 0, 0)
    static GameObject ObtenerOCrearGrupo(string nombre, Scene escena)
    {
        foreach (GameObject obj in escena.GetRootGameObjects())
        {
            if (obj.name == nombre) return obj;
        }

        GameObject nuevo = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(nuevo, "Crear grupo " + nombre);
        return nuevo;
    }
}
