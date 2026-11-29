using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// ---------- DATOS ----------
[Serializable]
public class EstadoMision
{
    public string id;
    public string estado;      // "activa", "completada" o "fallada" (si no está en la lista = "nunca")
}

[Serializable]
public class Contador
{
    public string nombre;      // "dinero", "amabilidad", "pan"...
    public int valor;
}

[Serializable]
public class MisionDef
{
    public string id;
    public string titulo;
    public string descripcion;
    public List<string> objetivos = new List<string>();
    public string tipo;        // "trabajo", "secundaria", "historia"... (solo informativo)
    public int pago;           // Monedas que se cobran al completarla
}

[Serializable]
class CatalogoMisiones
{
    public List<MisionDef> misiones = new List<MisionDef>();
}

[Serializable]
class DatosPartida
{
    public List<string> flags = new List<string>();
    public List<EstadoMision> misiones = new List<EstadoMision>();
    public List<Contador> contadores = new List<Contador>();
    public bool tienePosicion;
    public Vector3 posicion;
    public float giroY;
    public string fecha;
}

// Guarda TODO el progreso: misiones, trabajos, dinero, cosas que has hecho y dónde estás.
// Se crea solo al empezar el juego. No hay que ponerlo en ninguna escena.
public class Progreso : MonoBehaviour
{
    static Progreso instancia;

    public static bool Existe
    {
        get { return instancia != null; }
    }

    public static Progreso Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject obj = new GameObject("Progreso");
                instancia = obj.AddComponent<Progreso>();
            }
            return instancia;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Arrancar()
    {
        Progreso inicio = Instancia;
        inicio.gameObject.name = "Progreso";
    }

    // Otros scripts pueden engancharse a esto
    public event Action AntesDeGuardar;                       // Para que el jugador apunte su posición
    public event Action<MisionDef, string> AlCambiarMision;   // Para avisos en pantalla

    // Posición guardada del jugador
    public bool tienePosicion;
    public Vector3 posicionGuardada;
    public float giroGuardado;

    HashSet<string> flags = new HashSet<string>();
    Dictionary<string, string> misiones = new Dictionary<string, string>();
    Dictionary<string, int> contadores = new Dictionary<string, int>();
    List<MisionDef> catalogo = new List<MisionDef>();

    string RutaGuardado
    {
        get { return Path.Combine(Application.persistentDataPath, "partida.json"); }
    }

    void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        DontDestroyOnLoad(gameObject);

        CargarCatalogo();
        Cargar();
    }

    void OnApplicationQuit()
    {
        Guardar();
    }

    // ---------- FLAGS (cosas que han pasado: "conoce_ana", "gato_encontrado"...) ----------
    public bool Flag(string nombre)
    {
        return flags.Contains(nombre);
    }

    public void PonerFlag(string nombre, bool valor)
    {
        if (valor)
        {
            flags.Add(nombre);
        }
        else
        {
            flags.Remove(nombre);
        }
    }

    // ---------- CONTADORES (dinero, amabilidad, objetos...) ----------
    public int Contador(string nombre)
    {
        int valor;
        if (contadores.TryGetValue(nombre, out valor))
        {
            return valor;
        }
        return 0;
    }

    public void PonerContador(string nombre, int valor)
    {
        contadores[nombre] = valor;
    }

    public void SumarContador(string nombre, int cantidad)
    {
        contadores[nombre] = Contador(nombre) + cantidad;
    }

    // ---------- MISIONES ----------
    // Devuelve "nunca", "activa", "completada" o "fallada"
    public string EstadoMision(string id)
    {
        string estado;
        if (misiones.TryGetValue(id, out estado))
        {
            return estado;
        }
        return "nunca";
    }

    public bool ObjetivoCompletado(string id, int indice) =>
        EstadoMision(id) == "completada" || Flag("mision-objetivo:" + id + ":" + indice);

    public void CompletarObjetivo(string id, int indice)
    {
        if (!string.IsNullOrWhiteSpace(id) && indice >= 0)
            PonerFlag("mision-objetivo:" + id + ":" + indice, true);
    }

    public MisionDef BuscarMision(string id)
    {
        for (int i = 0; i < catalogo.Count; i++)
        {
            if (catalogo[i].id == id)
            {
                return catalogo[i];
            }
        }
        return null;
    }

    // Lista de misiones en un estado (para hacer un diario más adelante)
    public List<MisionDef> MisionesConEstado(string estado)
    {
        List<MisionDef> lista = new List<MisionDef>();

        foreach (KeyValuePair<string, string> par in misiones)
        {
            if (par.Value == estado)
            {
                MisionDef def = BuscarMision(par.Key);
                if (def == null)
                {
                    def = new MisionDef();
                    def.id = par.Key;
                    def.titulo = par.Key;
                }
                lista.Add(def);
            }
        }

        return lista;
    }

    public void CambiarMision(string id, string estado)
    {
        string anterior = EstadoMision(id);

        if (anterior == estado)
        {
            return;
        }

        // Solo se puede completar o fallar una misión que está activa (así nadie cobra dos veces)
        if ((estado == "completada" || estado == "fallada") && anterior != "activa")
        {
            Debug.LogWarning("[Progreso] La misión '" + id + "' no está activa, no se puede pasar a " + estado);
            return;
        }

        if (estado == "nunca")
        {
            misiones.Remove(id);
        }
        else
        {
            misiones[id] = estado;
        }

        MisionDef def = BuscarMision(id);

        if (def == null)
        {
            Debug.LogWarning("[Progreso] La misión '" + id + "' no está en Resources/misiones.json");
            def = new MisionDef();
            def.id = id;
            def.titulo = id;
        }

        if (estado == "completada" && def.pago != 0)
        {
            SumarContador("dinero", def.pago);
        }

        if (AlCambiarMision != null)
        {
            AlCambiarMision(def, estado);
        }
    }

    // ---------- CONDICIONES ----------
    // "flag:x"  "!flag:x"  "mision:id:estado"  "dinero:>=:50"   (el ! delante significa "no")
    public bool CumpleTodas(List<string> condiciones)
    {
        if (condiciones == null)
        {
            return true;
        }

        for (int i = 0; i < condiciones.Count; i++)
        {
            if (!Cumple(condiciones[i]))
            {
                return false;
            }
        }
        return true;
    }

    public bool Cumple(string condicion)
    {
        if (string.IsNullOrWhiteSpace(condicion))
        {
            return true;
        }

        condicion = condicion.Trim();

        bool negar = false;
        if (condicion[0] == '!')
        {
            negar = true;
            condicion = condicion.Substring(1);
        }

        string[] p = condicion.Split(':');
        bool resultado = false;

        if (p[0] == "flag" && p.Length >= 2)
        {
            resultado = Flag(p[1]);
        }
        else if (p[0] == "mision" && p.Length >= 3)
        {
            resultado = (EstadoMision(p[1]) == p[2]);
        }
        else if (p.Length >= 3)
        {
            resultado = CompararContador(p[0], p[1], p[2]);
        }
        else
        {
            Debug.LogWarning("[Progreso] Condición no válida: " + condicion);
        }

        return resultado != negar;
    }

    bool CompararContador(string nombre, string operador, string valorTexto)
    {
        int valor;
        if (!int.TryParse(valorTexto, out valor))
        {
            Debug.LogWarning("[Progreso] Número no válido en la condición: " + nombre + ":" + operador + ":" + valorTexto);
            return false;
        }

        int actual = Contador(nombre);

        switch (operador)
        {
            case ">=": return actual >= valor;
            case "<=": return actual <= valor;
            case ">": return actual > valor;
            case "<": return actual < valor;
            case "==": return actual == valor;
            case "!=": return actual != valor;
        }

        Debug.LogWarning("[Progreso] Operador no válido: " + operador);
        return false;
    }

    // ---------- EFECTOS ----------
    // "flag:x"  "unflag:x"  "mision:id:activar|completar|fallar|reiniciar"
    // "sumar:dinero:20" (puede ser negativo)  "poner:nombre:3"  "guardar"
    public void AplicarEfectos(List<string> efectos)
    {
        if (efectos == null)
        {
            return;
        }

        for (int i = 0; i < efectos.Count; i++)
        {
            AplicarEfecto(efectos[i]);
        }
    }

    public void AplicarEfecto(string efecto)
    {
        if (string.IsNullOrWhiteSpace(efecto))
        {
            return;
        }

        string[] p = efecto.Trim().Split(':');
        int numero;

        if (p[0] == "flag" && p.Length >= 2)
        {
            PonerFlag(p[1], true);
        }
        else if (p[0] == "unflag" && p.Length >= 2)
        {
            PonerFlag(p[1], false);
        }
        else if (p[0] == "mision" && p.Length >= 3)
        {
            if (p[2] == "activar")
            {
                CambiarMision(p[1], "activa");
            }
            else if (p[2] == "completar")
            {
                CambiarMision(p[1], "completada");
            }
            else if (p[2] == "fallar")
            {
                CambiarMision(p[1], "fallada");
            }
            else if (p[2] == "reiniciar")
            {
                CambiarMision(p[1], "nunca");
            }
            else
            {
                Debug.LogWarning("[Progreso] Acción de misión no válida: " + efecto);
            }
        }
        else if (p[0] == "sumar" && p.Length >= 3 && int.TryParse(p[2], out numero))
        {
            SumarContador(p[1], numero);
        }
        else if (p[0] == "poner" && p.Length >= 3 && int.TryParse(p[2], out numero))
        {
            PonerContador(p[1], numero);
        }
        else if (p[0] == "guardar")
        {
            Guardar();
        }
        else
        {
            Debug.LogWarning("[Progreso] Efecto no válido: " + efecto);
        }
    }

    // ---------- CATÁLOGO DE MISIONES ----------
    void CargarCatalogo()
    {
        TextAsset archivo = Resources.Load<TextAsset>("misiones");

        if (archivo == null)
        {
            Debug.LogWarning("[Progreso] No encuentro Assets/Resources/misiones.json");
            return;
        }

        try
        {
            CatalogoMisiones c = JsonUtility.FromJson<CatalogoMisiones>(archivo.text);
            if (c != null && c.misiones != null)
            {
                catalogo = c.misiones;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Progreso] misiones.json tiene un error: " + e.Message);
        }
    }

    // ---------- GUARDAR / CARGAR ----------
    public void Guardar()
    {
        if (AntesDeGuardar != null)
        {
            AntesDeGuardar();
        }

        DatosPartida d = new DatosPartida();

        d.flags = new List<string>(flags);

        foreach (KeyValuePair<string, string> par in misiones)
        {
            EstadoMision m = new EstadoMision();
            m.id = par.Key;
            m.estado = par.Value;
            d.misiones.Add(m);
        }

        foreach (KeyValuePair<string, int> par in contadores)
        {
            Contador c = new Contador();
            c.nombre = par.Key;
            c.valor = par.Value;
            d.contadores.Add(c);
        }

        d.tienePosicion = tienePosicion;
        d.posicion = posicionGuardada;
        d.giroY = giroGuardado;
        d.fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        try
        {
            // Se escribe en un archivo temporal y luego se cambia, así no se corrompe si el juego se cierra a medias
            string temporal = RutaGuardado + ".tmp";
            File.WriteAllText(temporal, JsonUtility.ToJson(d, true));

            if (File.Exists(RutaGuardado))
            {
                File.Delete(RutaGuardado);
            }
            File.Move(temporal, RutaGuardado);
        }
        catch (Exception e)
        {
            Debug.LogError("[Progreso] No se pudo guardar: " + e.Message);
        }
    }

    void Cargar()
    {
        flags.Clear();
        misiones.Clear();
        contadores.Clear();
        tienePosicion = false;

        if (!File.Exists(RutaGuardado))
        {
            return;
        }

        try
        {
            DatosPartida d = JsonUtility.FromJson<DatosPartida>(File.ReadAllText(RutaGuardado));
            if (d == null)
            {
                return;
            }

            for (int i = 0; i < d.flags.Count; i++)
            {
                flags.Add(d.flags[i]);
            }
            for (int i = 0; i < d.misiones.Count; i++)
            {
                misiones[d.misiones[i].id] = d.misiones[i].estado;
            }
            for (int i = 0; i < d.contadores.Count; i++)
            {
                contadores[d.contadores[i].nombre] = d.contadores[i].valor;
            }

            tienePosicion = d.tienePosicion;
            posicionGuardada = d.posicion;
            giroGuardado = d.giroY;
        }
        catch (Exception e)
        {
            Debug.LogError("[Progreso] No se pudo leer la partida: " + e.Message);
        }
    }

    // Empezar de cero (clic derecho en el componente, mientras juegas)
    [ContextMenu("Borrar partida guardada")]
    public void Borrar()
    {
        flags.Clear();
        misiones.Clear();
        contadores.Clear();
        tienePosicion = false;

        if (File.Exists(RutaGuardado))
        {
            File.Delete(RutaGuardado);
        }

        Debug.Log("[Progreso] Partida borrada: " + RutaGuardado);
    }
}
