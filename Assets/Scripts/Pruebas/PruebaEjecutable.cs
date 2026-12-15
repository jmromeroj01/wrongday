#if PRUEBA_EXE
// Prueba automática del .exe. Solo existe en el ejecutable de prueba que crea el menú
// "Wrong Day/Probar el .exe": en el juego normal este archivo se queda vacío.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PruebaEjecutable : MonoBehaviour
{
    const BindingFlags Todo = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly Dictionary<string, int> errores = new();
    static readonly StringBuilder informe = new();
    static string carpeta;
    float inicio;
    int fallos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Arrancar()
    {
        carpeta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Informe");
        Directory.CreateDirectory(carpeta);
        Application.runInBackground = true;
        Application.logMessageReceived += (texto, pila, tipo) =>
        {
            if (tipo == LogType.Log || tipo == LogType.Warning) return;
            string clave = tipo + ": " + texto + "\n" + pila;
            errores.TryGetValue(clave, out int veces);
            errores[clave] = veces + 1;
        };
        PlayerPrefs.SetInt(IntroduccionCiudad.IntroVista, 1);   // sin la introducción
        var objeto = new GameObject("Prueba del ejecutable");
        DontDestroyOnLoad(objeto);
        objeto.AddComponent<PruebaEjecutable>();
    }

    void Start() { inicio = Time.realtimeSinceStartup; StartCoroutine(Probar()); }

    void Update()
    {
        if (Time.realtimeSinceStartup - inicio > 240f) { Comprobar("La prueba termina a tiempo", false); Terminar(); }
    }

    void Comprobar(string que, bool bien, string detalle = "")
    {
        if (!bien) fallos++;
        informe.AppendLine((bien ? "[OK]    " : "[FALLO] ") + que + (detalle == "" ? "" : "  (" + detalle + ")"));
        Escribir();
    }

    void Escribir()
    {
        var todo = new StringBuilder(informe.ToString());
        todo.AppendLine().AppendLine("Errores distintos en la consola: " + errores.Count);
        foreach (var par in errores) todo.AppendLine("--- x" + par.Value).AppendLine(par.Key);
        File.WriteAllText(Path.Combine(carpeta, "informe.txt"), todo.ToString());
    }

    void Terminar()
    {
        informe.AppendLine("FIN · fallos: " + fallos);
        Escribir();
        Application.Quit(fallos);
        enabled = false;
    }

    static object Campo(object de, string nombre) => de.GetType().GetField(nombre, Todo).GetValue(de);
    static void Foto(string nombre) => ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, nombre + ".png"));

    IEnumerator Probar()
    {
        yield return new WaitForSecondsRealtime(4f);
        Comprobar("Arranca en el menú", SceneManager.GetActiveScene().name == "MenuPrincipal");
        Foto("1-menu");
        yield return new WaitForSecondsRealtime(1f);

        TransicionEscena.Cargar(TransicionEscena.Partida);
        float espera = Time.realtimeSinceStartup;
        while ((SceneManager.GetActiveScene().name != "MapaV1" || TransicionEscena.EnCurso) && Time.realtimeSinceStartup - espera < 120f) yield return null;
        yield return new WaitForSecondsRealtime(10f);
        Comprobar("Carga la ciudad", SceneManager.GetActiveScene().name == "MapaV1");
        Foto("2-ciudad");

        var conduccion = ConduccionCiudad.Activa;
        Comprobar("Existe la conducción", conduccion != null);
        if (conduccion == null) { Terminar(); yield break; }
        int trafico = 0;
        foreach (var cuerpo in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            if (cuerpo.name.StartsWith("Tráfico")) trafico++;
        Comprobar("Hay tráfico", trafico > 5, trafico + " coches");
        int dibujos = 0;
        for (int i = 1; i <= RecuerdosCiudad.TotalDibujos; i++) if (GameObject.Find("Dibujo de tu hijo " + i)) dibujos++;
        Comprobar("Aparecen los dibujos del hijo", dibujos > 0, dibujos.ToString());
        Comprobar("Se montan el banco y la fábrica", GameObject.Find("Acceso a operaciones de la fábrica") != null);

        // Un coche de cada tipo: el del protagonista, uno aparcado, uno de lujo y uno del tráfico
        var lista = new List<object>();
        foreach (object c in (IEnumerable)Campo(conduccion, "aparcados")) lista.Add(c);
        int n = 0;
        foreach (string tipo in new[] { "protagonista", "aparcado", "lujo", "trafico" })
        {
            object elegido = lista.Find(c =>
            {
                var cuerpo = (Rigidbody)Campo(c, "cuerpo");
                if (cuerpo == null) return false;
                bool lujo = (CocheDeportivo)Campo(c, "deportivo") != null;
                return tipo switch
                {
                    "protagonista" => cuerpo.name == "Vehicle_CocheAntiguo",
                    "aparcado" => cuerpo.name.StartsWith("Aparcado"),
                    "lujo" => lujo,
                    _ => cuerpo.name.StartsWith("Tráfico")
                };
            });
            n++;
            Comprobar("Hay coche: " + tipo, elegido != null);
            if (elegido != null) yield return ProbarCoche(conduccion, elegido, tipo, 2 + n);
        }

        TransicionEscena.Cargar(TransicionEscena.Menu);
        yield return new WaitForSecondsRealtime(8f);
        Comprobar("Vuelve al menú", SceneManager.GetActiveScene().name == "MenuPrincipal");
        Terminar();
    }

    IEnumerator ProbarCoche(ConduccionCiudad conduccion, object coche, string tipo, int numero)
    {
        var cuerpo = (Rigidbody)Campo(coche, "cuerpo");
        Exception error = null;
        try { conduccion.GetType().GetMethod("Subir", Todo).Invoke(conduccion, new[] { coche }); }
        catch (TargetInvocationException e) { error = e.InnerException; }
        Comprobar("Subir al coche: " + tipo, error == null, error == null ? "" : error.ToString());
        if (error != null) yield break;
        yield return new WaitForSecondsRealtime(2f);
        var cabina = (GameObject)Campo(conduccion, "cabina");
        Comprobar("  Cabina visible y cámara dentro", cabina.activeInHierarchy && cabina.transform.parent == cuerpo.transform
            && ConduccionCiudad.CamaraConductor.transform.parent == cuerpo.transform);
        Foto(numero + "-" + tipo + "-dentro");
        yield return new WaitForSecondsRealtime(.5f);
        conduccion.GetType().GetField("vistaCabina", Todo).SetValue(conduccion, 2);
        yield return new WaitForSecondsRealtime(1.5f);
        int visibles = 0;
        foreach (var r in (Renderer[])Campo(coche, "carroceria")) if (r && r.enabled && !r.forceRenderingOff && r.isVisible) visibles++;
        Comprobar("  Carrocería visible desde fuera", visibles > 0, visibles + " piezas");
        Foto(numero + "-" + tipo + "-fuera");
        yield return new WaitForSecondsRealtime(.5f);
        Vector3 antes = cuerpo.position;
        conduccion.GetType().GetField("velocidad", Todo).SetValue(conduccion, 6f);
        yield return new WaitForSecondsRealtime(1f);
        Comprobar("  El coche se mueve", (cuerpo.position - antes).magnitude > .3f, (cuerpo.position - antes).magnitude.ToString("0.0") + " m");
        ConduccionCiudad.SalirPorJornada(ConduccionCiudad.PosicionSegura(cuerpo.position));
        yield return new WaitForSecondsRealtime(1f);
        Comprobar("  Se puede bajar", !ConduccionCiudad.AlVolante);
    }
}
#endif
