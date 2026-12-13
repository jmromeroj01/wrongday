using System.IO;
using UnityEditor;
using UnityEngine;

// Herramienta de documentación: guarda capturas PNG (1920x1080) de la escena
// desde una posición y un punto de mira concretos, en la carpeta Capturas_Desarrollo
// de la raíz del proyecto (fuera de Assets para que Unity no las importe).
public static class CapturaDesarrollo
{
    public const int Ancho = 1920;
    public const int Alto = 1080;

    public static string Carpeta(string subcarpeta)
    {
        string ruta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Capturas_Desarrollo", subcarpeta);
        Directory.CreateDirectory(ruta);
        return ruta;
    }

    // Renderiza la escena desde "posicion" mirando a "objetivo" y la guarda como PNG
    public static string Capturar(string subcarpeta, string nombre, Vector3 posicion, Vector3 objetivo, float campoVision)
    {
        GameObject temporal = new GameObject("Camara de captura");
        Camera camara = temporal.AddComponent<Camera>();
        camara.fieldOfView = campoVision;
        camara.nearClipPlane = .05f;
        camara.farClipPlane = 3000f;
        temporal.transform.position = posicion;
        temporal.transform.LookAt(objetivo);

        RenderTexture textura = new RenderTexture(Ancho, Alto, 24);
        camara.targetTexture = textura;
        camara.Render();
        RenderTexture.active = textura;
        Texture2D imagen = new Texture2D(Ancho, Alto, TextureFormat.RGB24, false);
        imagen.ReadPixels(new Rect(0, 0, Ancho, Alto), 0, 0);
        imagen.Apply();
        RenderTexture.active = null;
        camara.targetTexture = null;

        string ruta = Path.Combine(Carpeta(subcarpeta), nombre + ".png");
        File.WriteAllBytes(ruta, imagen.EncodeToPNG());
        Object.DestroyImmediate(imagen);
        Object.DestroyImmediate(textura);
        Object.DestroyImmediate(temporal);
        return ruta;
    }

    public static string Capturar(string subcarpeta, string nombre, Vector3 posicion, Vector3 objetivo)
    {
        return Capturar(subcarpeta, nombre, posicion, objetivo, 60f);
    }
}
