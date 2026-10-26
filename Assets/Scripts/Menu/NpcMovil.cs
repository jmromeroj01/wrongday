using System.Collections.Generic;
using UnityEngine;

// Este script va en el NPC (el mismo que tiene NpcDialogo). Es opcional:
// si un NPC no lo tiene, el móvil se lo pone solo la primera vez que hablas con él.
// Sirve para decidir qué contesta ese NPC cuando le escribes al móvil.
public class NpcMovil : MonoBehaviour
{
    [Tooltip("Archivo .json con lo que contesta por mensaje (mismo formato que los diálogos). Si está vacío, contesta con las frases de abajo.")]
    public TextAsset archivoMovil;

    [Tooltip("Número de teléfono. Si lo dejas vacío se genera uno fijo a partir del nombre.")]
    public string numero = "";

    [TextArea]
    public string[] respuestasPorDefecto =
    {
        "Ahora mismo nada, gracias por preguntar.",
        "Hoy estoy tranquilo. Prueba otro día.",
        "Nada por ahora, escríbeme más adelante."
    };

    NpcDialogo dialogo;
    DialogoDatos datos;
    bool cargado;
    Dictionary<string, NodoDialogo> nodos = new Dictionary<string, NodoDialogo>();

    public string Nombre
    {
        get
        {
            if (dialogo == null)
            {
                dialogo = GetComponent<NpcDialogo>();
            }
            return dialogo != null ? dialogo.nombre : gameObject.name;
        }
    }

    public string Numero
    {
        get
        {
            if (string.IsNullOrEmpty(numero))
            {
                numero = GenerarNumero(Nombre + gameObject.name);
            }
            return numero;
        }
    }

    // Número de 9 cifras que empieza por 6 y siempre es el mismo para el mismo NPC
    static string GenerarNumero(string semilla)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < semilla.Length; i++)
        {
            hash = (hash ^ semilla[i]) * 16777619u;
        }
        return "6" + (10000000u + hash % 90000000u);
    }

    void Cargar()
    {
        if (cargado)
        {
            return;
        }

        cargado = true;
        datos = null;
        nodos.Clear();

        if (archivoMovil == null)
        {
            return;
        }

        try
        {
            datos = JsonUtility.FromJson<DialogoDatos>(archivoMovil.text);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[NpcMovil] El archivo " + archivoMovil.name + " tiene un error de formato: " + e.Message);
            return;
        }

        if (datos == null || datos.nodos == null)
        {
            return;
        }

        for (int i = 0; i < datos.nodos.Count; i++)
        {
            NodoDialogo n = datos.nodos[i];
            if (!string.IsNullOrEmpty(n.id))
            {
                nodos[n.id] = n;
            }
        }
    }

    // Igual que en NpcDialogo: se mira de arriba abajo y gana la primera entrada cuyas condiciones se cumplen
    string NodoInicial()
    {
        if (datos == null || datos.nodos == null || datos.nodos.Count == 0)
        {
            return null;
        }

        if (datos.entradas == null || datos.entradas.Count == 0)
        {
            return datos.nodos[0].id;
        }

        for (int i = 0; i < datos.entradas.Count; i++)
        {
            EntradaDialogo e = datos.entradas[i];

            if (!Progreso.Instancia.CumpleTodas(e.condiciones))
            {
                continue;
            }

            if (e.azar != null && e.azar.Count > 0)
            {
                return e.azar[Random.Range(0, e.azar.Count)];
            }

            return e.nodo;
        }

        return null;
    }

    // Lo llama el móvil cuando el jugador pregunta "¿Tienes algo que hacer?".
    // Recorre los nodos siguiendo "siguiente" (las opciones no se usan por mensaje),
    // aplica los efectos (misiones, dinero...) y devuelve los mensajes que manda el NPC.
    public List<string> Responder()
    {
        Cargar();

        List<string> respuestas = new List<string>();
        string id = NodoInicial();
        int seguridad = 0;

        while (!string.IsNullOrEmpty(id) && seguridad < 12)
        {
            seguridad++;

            NodoDialogo n;
            if (!nodos.TryGetValue(id, out n))
            {
                Debug.LogWarning("[NpcMovil] " + Nombre + ": no existe el nodo '" + id + "'");
                break;
            }

            Progreso.Instancia.AplicarEfectos(n.efectos);

            if (!string.IsNullOrEmpty(n.texto))
            {
                respuestas.Add(n.texto);
            }

            id = n.siguiente;
        }

        if (respuestas.Count == 0)
        {
            string frase = "...";
            if (respuestasPorDefecto != null && respuestasPorDefecto.Length > 0)
            {
                frase = respuestasPorDefecto[Random.Range(0, respuestasPorDefecto.Length)];
            }
            respuestas.Add(frase);
        }

        return respuestas;
    }
}
