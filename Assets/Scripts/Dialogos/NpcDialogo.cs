using System.Collections.Generic;
using UnityEngine;

// Este script va en cada NPC (el mismo objeto que tiene el Tag "NPC").
// Solo hay que arrastrarle el archivo .json con su conversación.
public class NpcDialogo : MonoBehaviour
{
    [Tooltip("Nombre que sale en la caja de diálogo")]
    public string nombre = "Vecino";

    [Tooltip("Archivo .json con la conversación (arrástralo desde la carpeta Dialogos)")]
    public TextAsset archivoDialogo;

    DialogoDatos datos;
    bool cargado;
    Dictionary<string, NodoDialogo> nodos = new Dictionary<string, NodoDialogo>();

    public bool TieneDialogo
    {
        get
        {
            Asegurar();
            return datos != null && datos.nodos != null && datos.nodos.Count > 0;
        }
    }

    void Awake()
    {
        Asegurar();
    }

    void Asegurar()
    {
        if (!cargado)
        {
            Cargar();
        }
    }

    public void Cargar()
    {
        cargado = true;
        datos = null;
        nodos.Clear();

        if (archivoDialogo == null)
        {
            return;
        }

        try
        {
            datos = JsonUtility.FromJson<DialogoDatos>(archivoDialogo.text);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[NpcDialogo] El archivo " + archivoDialogo.name + " tiene un error de formato: " + e.Message);
            return;
        }

        IndexarNodos();
    }

    public void Configurar(string nombreVisible, DialogoDatos dialogo)
    {
        nombre = nombreVisible;
        cargado = true;
        datos = dialogo;
        nodos.Clear();
        IndexarNodos();
    }

    void IndexarNodos()
    {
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

    // Mira las entradas de arriba abajo y devuelve el nodo por el que empieza la conversación ahora mismo
    public string NodoInicial()
    {
        Asegurar();
        if(nodos.ContainsKey("reaccion-incidente") && SeguridadCiudad.EstaAlterado(this))
            return "reaccion-incidente";

        if (datos == null || datos.nodos == null || datos.nodos.Count == 0)
        {
            return null;
        }

        if (datos.entradas == null || datos.entradas.Count == 0)
        {
            return datos.nodos[0].id;      // Sin entradas: empieza por el primer nodo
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

    public NodoDialogo Nodo(string id)
    {
        Asegurar();

        NodoDialogo n;
        if (id != null && nodos.TryGetValue(id, out n))
        {
            return n;
        }
        return null;
    }
}
