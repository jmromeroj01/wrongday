using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Finales/Probar finales
// Ventana solo del editor para ver los cuatro finales sin jugar un mes entero.
// Deja un archivo temporal con el dinero y la ética; al cargar la ciudad, Progreso lo lee, pone el reloj
// diez minutos antes del fin del plazo y no guarda nada en la partida real.
public class ProbarFinales : EditorWindow
{
    int dinero = 100000;
    int etica = 70;

    [MenuItem("Tools/Finales/Probar finales")]
    static void Abrir()
    {
        GetWindow<ProbarFinales>("Probar finales");
    }

    Vector2 scroll;

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        GUILayout.Label("Finales rápidos", EditorStyles.boldLabel);
        if (GUILayout.Button("Probar Redención (100.000 €, ética 75)")) Probar(100000, 75);
        if (GUILayout.Button("Probar El precio del dinero (100.000 €, ética 45)")) Probar(100000, 45);
        if (GUILayout.Button("Probar ¿En qué te has convertido? (100.000 €, ética 15)")) Probar(100000, 15);
        if (GUILayout.Button("Probar Demasiado tarde (62.000 €, ética 50)")) Probar(62000, 50);
        if (GUILayout.Button("Probar Contra todo pronóstico (final secreto, 40.000 €, ética 55)")) Probar(40000, 55, true);

        GUILayout.Space(12);
        GUILayout.Label("Campaña de investigación (en modo Play)", EditorStyles.boldLabel);
        GUILayout.Label("Salta a una misión: da por hechas las anteriores y adelanta el reloj a su día.\nNo guarda la partida hasta que completes una misión: úsalo en una partida de prueba.", EditorStyles.wordWrappedMiniLabel);
        CampanaSecreta campana = null;
        if (Application.isPlaying) campana = Object.FindAnyObjectByType<CampanaSecreta>();
        if (campana == null) GUILayout.Label("(entra en Play para usarla)");
        else
        {
            for (int i = 0; i < campana.Misiones.Count; i++)
            {
                CampanaSecreta.Mision m = campana.Misiones[i];
                if (GUILayout.Button((i + 1) + ". " + m.titulo + "  (día " + m.dia + "-" + m.limite + ")")) campana.SaltarA(i);
            }
        }

        GUILayout.Space(12);
        GUILayout.Label("Valores a mano (para comprobar los límites)", EditorStyles.boldLabel);
        dinero = EditorGUILayout.IntField("Dinero", dinero);
        etica = EditorGUILayout.IntSlider("Ética", etica, 0, 100);
        TipoFinal final = FinalHistoria.Elegir(dinero, 100000, etica);
        EditorGUILayout.HelpBox("Con estos valores sale: " + FinalHistoria.Titulo(final), MessageType.Info);
        if (GUILayout.Button("Probar con estos valores")) Probar(dinero, etica);

        GUILayout.Space(12);
        if (GUILayout.Button("Comprobar los límites (en la consola)")) ComprobarLimites();

        // Farolas: solo en Play, fuerza una hora sin tocar el reloj ni la partida
        GUILayout.Space(12);
        GUILayout.Label("Farolas (en modo Play)", EditorStyles.boldLabel);
        GUI.enabled = EditorApplication.isPlaying;
        if (GUILayout.Button("Ver de noche (22:00)")) FarolasCiudad.horaDePrueba = 22f;
        if (GUILayout.Button("Ver al atardecer (19:00)")) FarolasCiudad.horaDePrueba = 19f;
        if (GUILayout.Button("Volver a la hora del juego")) FarolasCiudad.horaDePrueba = -1f;
        GUI.enabled = true;
        EditorGUILayout.EndScrollView();
    }

    static void Probar(int dinero, int etica)
    {
        Probar(dinero, etica, false);
    }

    static void Probar(int dinero, int etica, bool secreto)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Para primero el modo Play.");
            return;
        }
        string archivo = Path.Combine(Path.GetTempPath(), "wrongday-prueba-final-valores");
        string secretoTexto = "0";
        if (secreto) secretoTexto = "1";
        File.WriteAllText(archivo, dinero + ";" + etica + ";" + secretoTexto);
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/MenuPrincipal.unity");
        EditorApplication.isPlaying = true;
        Debug.Log("Final de prueba preparado (" + dinero + " €, ética " + etica + "). En el menú pulsa Partida → «Ver final de prueba». "
            + "El final empieza cuando el reloj llega al fin del plazo (unos segundos).");
    }

    // Repasa los valores justo en los bordes de cada final
    static void ComprobarLimites()
    {
        int[] dineros = { 99999, 100000, 100000, 100000, 100000, 100000, 100000 };
        int[] eticas = { 90, 60, 59, 30, 29, 0, 100 };
        string informe = "Límites de los finales:\n";
        for (int i = 0; i < dineros.Length; i++)
            informe += dineros[i] + " €, ética " + eticas[i] + " → " + FinalHistoria.Titulo(FinalHistoria.Elegir(dineros[i], 100000, eticas[i])) + "\n";
        Debug.Log(informe);
    }
}
