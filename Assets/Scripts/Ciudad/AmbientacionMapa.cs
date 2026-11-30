using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(1500)]
public sealed class AmbientacionMapa : MonoBehaviour
{
    public const string Mapa = "Assets/Scenes/MapaV1.unity";
    public const string Carpeta = "AmbientacionMapa";
    readonly Plane[] planos = new Plane[6];
    ZonaAmbientada[] zonas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= Entrar;
        SceneManager.sceneLoaded += Entrar;
    }

    static void Entrar(Scene escena, LoadSceneMode modo)
    {
        if (escena.path != Mapa) return;
        var raiz = new GameObject("AmbientacionMapa");
        SceneManager.MoveGameObjectToScene(raiz, escena);
        raiz.AddComponent<AmbientacionMapa>().zonas = Resources.LoadAll<ZonaAmbientada>(Carpeta);
    }

    void LateUpdate()
    {
        Camera camara = Camera.main;
        if (camara == null || camara.gameObject.scene != gameObject.scene || zonas == null) return;
        GeometryUtility.CalculateFrustumPlanes(camara, planos);
        foreach (var zona in zonas) zona.Dibujar(camara, planos);
    }
}
