using System.Collections.Generic;
using UnityEngine;

// Capa visual del interior del Banco Central (construida con Tools/Banco/Construir interior).
// LocalesCiudad y OperacionesCiudad siguen creando la geometría jugable del banco: aquí solo se ocultan
// los renderers de sus cajas de arquitectura (los colliders se conservan) y se apagan sus luces,
// para que se vea el interior decorado. Seguridad, cámara acorazada, carpeta, bolsa y rótulos no se tocan.
// Si se borra Bank_Interior de la escena, el banco vuelve a su aspecto original.
public sealed class BancoDecorado : MonoBehaviour
{
    static readonly HashSet<string> Ocultar = new()
    {
        "Suelo", "Techo", "Pared", "Mostrador", "Encimera", "Salida",
        "Suelo del corredor", "Techo alto", "Cierre superior del vestíbulo", "Retorno lateral del vestíbulo",
        "Muro exterior", "Columna", "Moldura", "Cierre del fondo", "Franja de suelo", "Tabique",
        "Mesa de archivo", "Puesto de símbolos", "Cajón de cámara", "Mesa de cámara",
        // Rótulos de texto que LocalesCiudad pone en todos los locales: en el banco sobran
        // (la puerta ya se reconoce y el nombre está en la placa dorada de la entrada)
        "SALIDA", "Banco Central"
    };
    static readonly HashSet<string> Apagar = new() { "Luz del local", "Luz de sala" };

    bool preparado, visible = true;
    Transform jugador;

    void Start() => Preparar();

    void Preparar()
    {
        var locales = FindAnyObjectByType<LocalesCiudad>();
        var banco = locales != null ? locales.transform.Find("Banco Central") : null;
        if (banco == null) return;
        foreach (Transform pieza in banco)
        {
            if (Ocultar.Contains(pieza.name) && pieza.TryGetComponent(out Renderer render)) render.enabled = false;
            if (Apagar.Contains(pieza.name) && pieza.TryGetComponent(out Light luz)) luz.enabled = false;
        }
        preparado = true;
    }

    void Update()
    {
        if (!preparado) Preparar();
        if (jugador == null)
        {
            var control = FindAnyObjectByType<CamaraPrimeraPersona>();
            if (control == null) return;
            jugador = control.transform;
        }
        // Solo se dibuja cuando el jugador está en el banco o cerca de él: ahorra luces y draw calls.
        Vector3 p = jugador.position - transform.position;
        bool cerca = Mathf.Abs(p.y) < 10f && Mathf.Abs(p.x) < 20f && p.z > -15f && p.z < 60f;
        if (cerca == visible) return;
        visible = cerca;
        foreach (Transform grupo in transform) grupo.gameObject.SetActive(cerca);
    }
}
