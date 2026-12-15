using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Crea un .exe de prueba en Builds/Prueba, lo abre y comprueba solo que la ciudad carga y que se
// puede conducir. El resultado queda en Builds/Prueba/Informe. No toca la partida guardada: el
// ejecutable de prueba usa otro nombre de producto y por tanto otra carpeta de guardado.
public static class ProbarEjecutable
{
    const string Carpeta = "Builds/Prueba";

    [MenuItem("Wrong Day/Probar el .exe")]
    static void Lanzar() => EditorApplication.delayCall += Crear;

    static void Crear()
    {
        Directory.CreateDirectory(Carpeta + "/Informe");
        string estado = Carpeta + "/Informe/build.txt";
        File.WriteAllText(estado, "EN CURSO");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                File.WriteAllText(estado, "ESCENA SIN GUARDAR: " + SceneManager.GetSceneAt(i).name);
                Debug.LogWarning("Guarda la escena antes de probar el .exe.");
                return;
            }
        string nombre = PlayerSettings.productName;
        BuildReport informe;
        try
        {
            PlayerSettings.productName = nombre + " (prueba)";
            informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path).ToArray(),
                locationPathName = Carpeta + "/WrongDayPrueba.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "PRUEBA_EXE" }
            });
        }
        finally { PlayerSettings.productName = nombre; }

        var texto = new System.Text.StringBuilder();
        texto.AppendLine(informe.summary.result + " · errores " + informe.summary.totalErrors + " · avisos "
            + informe.summary.totalWarnings + " · " + informe.summary.totalTime);
        foreach (var paso in informe.steps)
            foreach (var m in paso.messages)
                if (m.type == LogType.Error || m.type == LogType.Exception) texto.AppendLine(paso.name + ": " + m.content);
        File.WriteAllText(estado, texto.ToString());
        if (informe.summary.result != BuildResult.Succeeded) return;

        string raiz = Path.GetFullPath(Carpeta);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = Path.Combine(raiz, "WrongDayPrueba.exe"),
            Arguments = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile \"" + Path.Combine(raiz, "Informe", "Player.log") + "\"",
            WorkingDirectory = raiz,
            UseShellExecute = false
        });
    }
}
