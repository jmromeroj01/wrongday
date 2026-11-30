using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class PruebaBanco
{
    static PruebaBanco() => EditorApplication.playModeStateChanged += CambiarModo;

    [MenuItem("Herramientas/Probar el gran golpe")]
    static void Jugar()
    {
        SessionState.SetBool(Progreso.PruebaBancoPendiente, true);
        SessionState.SetBool(Progreso.PruebaBancoActiva, true);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Herramientas/Probar el gran golpe", true)]
    static bool PuedeJugar() => !EditorApplication.isPlayingOrWillChangePlaymode;

    static void CambiarModo(PlayModeStateChange estado)
    {
        if (estado == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= Preparar;
            SessionState.EraseBool(Progreso.PruebaBancoPendiente);
            SessionState.EraseBool(Progreso.PruebaBancoActiva);
        }
        if (estado != PlayModeStateChange.EnteredPlayMode ||
            !SessionState.GetBool(Progreso.PruebaBancoPendiente, false)) return;

        SessionState.EraseBool(Progreso.PruebaBancoPendiente);
        if (SceneManager.GetActiveScene().path != TransicionEscena.Partida)
            SceneManager.LoadScene(TransicionEscena.Partida);
        EditorApplication.update += Preparar;
    }

    static void Preparar()
    {
        if (SceneManager.GetActiveScene().path != TransicionEscena.Partida) return;
        EditorApplication.update -= Preparar;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlaying && !OperacionesCiudad.PrepararPruebaBanco())
                Debug.LogError("No se pudo preparar el gran golpe. Comprueba que hay espacio para el equipo en el inventario.");
        };
    }
}
