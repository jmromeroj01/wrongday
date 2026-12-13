using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public sealed class MovimientoEconomico
{
    public string cuenta;
    public long importe;
    public string concepto;
    public long minutoMundo;
}

public partial class Progreso
{
    const int MinutosDia = 1440;
    static readonly DateTime InicioMundo = new DateTime(2026, 11, 1, 8, 0, 0);
    static readonly double MinutosMaximos = Math.Floor((DateTime.MaxValue - InicioMundo).TotalMinutes) - 1;
    double minutosMundo;
    readonly List<MovimientoEconomico> movimientos = new List<MovimientoEconomico>();
    CamaraPrimeraPersona jugadorMundo;
    RelojEscena relojEscena;
    bool jornadaEnCiudad, guardandoNoche;
    public bool PruebaDesenlace { get; private set; }
    public static bool PruebaDesenlacePendiente
    {
        get
        {
#if UNITY_EDITOR
            return System.IO.File.Exists(SeñalDesenlace("bueno")) || System.IO.File.Exists(SeñalDesenlace("malo"))
                || System.IO.File.Exists(SeñalDesenlace("valores"));
#else
            return false;
#endif
        }
    }

#if UNITY_EDITOR
    static string SeñalDesenlace(string final) =>
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wrongday-prueba-final-"+final);
#endif
#if UNITY_EDITOR
    public const string PruebaBancoPendiente = "WrongDay.PruebaBancoPendiente";
    public const string PruebaBancoActiva = "WrongDay.PruebaBancoActiva";
    public const string PruebaCinematicaActiva = "WrongDay.PruebaCinematicaActiva";

    public void PrepararProgresoPruebaBanco()
    {
        foreach (var mision in Catalogo)
            if (mision.tipoOperacion == "fabrica") misiones[mision.id] = "completada";
        minutosMundo = (FechaMundo.Date.AddHours(21) - InicioMundo).TotalMinutes;
    }
#endif

    // true mientras se prueba algo desde las herramientas del editor (banco, finales, Cinematic Manager)
    public static bool EnPruebaDeEditor
    {
        get
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(PruebaBancoActiva, false)) return true;
            if (UnityEditor.SessionState.GetBool(PruebaCinematicaActiva, false)) return true;
#endif
            return false;
        }
    }

    public bool PuedeEscribirPartida =>
#if UNITY_EDITOR
        !UnityEditor.SessionState.GetBool(PruebaBancoActiva, false) &&
        !UnityEditor.SessionState.GetBool(PruebaCinematicaActiva, false) &&   // Cinematic Manager
#endif
        !PruebaDesenlace &&   // en las pruebas de finales nunca se toca la partida real
        (guardandoNoche || (!jornadaEnCiudad &&
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != TransicionEscena.Partida));

    public DateTime FechaMundo => InicioMundo.AddMinutes((long)minutosMundo);
    public float HoraSolar => (float)((InicioMundo.TimeOfDay.TotalMinutes + minutosMundo) % MinutosDia / 60.0);
    public long MinutoActual => (long)minutosMundo;
    public DateTime FechaLimite => new DateTime(InicioMundo.Year, InicioMundo.Month, 1).AddMonths(1);
    public int DiasTranscurridos => Math.Max(1, (int)Math.Ceiling((FechaMundo - InicioMundo).TotalDays));
    public int DiasRestantes => Math.Max(0, (int)Math.Ceiling((FechaLimite - FechaMundo).TotalDays));
    public int ObjetivoEconomico => relojEscena != null ? relojEscena.ObjetivoEconomico : 100000;
    public int Efectivo => Contador("dinero");
    public int Banco => Contador("dinero_banco");
    public long DineroPendiente => Math.Max(0, ObjetivoEconomico - (long)Efectivo - Banco);
    public IReadOnlyList<MovimientoEconomico> HistorialEconomico => movimientos;
    // El intervalo permite detectar eventos aunque el jugador duerma y salte varias horas.
    public event Action<DateTime, DateTime> AlAvanzarTiempo;

    void IniciarMundo()
    {
        SceneManager.sceneLoaded += EscenaMundoCargada;
        VincularEscenaMundo();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= EscenaMundoCargada;
    }

    void EscenaMundoCargada(Scene escena, LoadSceneMode modo) => VincularEscenaMundo();

    void VincularEscenaMundo()
    {
        bool enCiudad = SceneManager.GetActiveScene().path == TransicionEscena.Partida;
        jornadaEnCiudad |= enCiudad;
        PruebaDesenlace = false;
#if UNITY_EDITOR
        if (enCiudad)
        {
            string señalBueno = SeñalDesenlace("bueno");
            string señalMalo = SeñalDesenlace("malo");
            bool finalBueno = System.IO.File.Exists(señalBueno);
            if (finalBueno || System.IO.File.Exists(señalMalo))
            {
                System.IO.File.Delete(señalBueno);
                System.IO.File.Delete(señalMalo);
                PruebaDesenlace = true;
                minutosMundo = (FechaLimite.AddMinutes(-10) - InicioMundo).TotalMinutes;
                contadores["dinero"] = finalBueno ? ObjetivoEconomico : 0;
                contadores["dinero_banco"] = 0;
                PonerFlag("historia-introduccion-vista", true);
            }
            // Prueba de los cuatro finales (Tools/Finales): el archivo trae "dinero;etica"
            string señalValores = SeñalDesenlace("valores");
            if (System.IO.File.Exists(señalValores))
            {
                string[] partes = System.IO.File.ReadAllText(señalValores).Split(';');
                System.IO.File.Delete(señalValores);
                int dineroPrueba = 0, eticaPrueba = 50;
                if (partes.Length > 0) int.TryParse(partes[0], out dineroPrueba);
                if (partes.Length > 1) int.TryParse(partes[1], out eticaPrueba);
                PruebaDesenlace = true;   // así no se guarda nada en la partida real
                minutosMundo = (FechaLimite.AddMinutes(-10) - InicioMundo).TotalMinutes;
                contadores["dinero"] = dineroPrueba;
                contadores["dinero_banco"] = 0;
                contadores["etica"] = eticaPrueba;
                // Tercer valor opcional: 1 = misión secreta completada (para probar el final secreto)
                if (partes.Length > 2 && partes[2].Trim() == "1") contadores[FinalHistoria.ContadorSecreto] = 1;
                else contadores.Remove(FinalHistoria.ContadorSecreto);
                PonerFlag("historia-introduccion-vista", true);
            }
        }
#endif
        jugadorMundo = FindAnyObjectByType<CamaraPrimeraPersona>();
        relojEscena = FindAnyObjectByType<RelojEscena>();
    }

    void Update()
    {
        if(IntroduccionCiudad.EnCinematica) return;
        if (jugadorMundo != null || relojEscena != null)
            AvanzarTiempo(Time.deltaTime * (relojEscena != null ? relojEscena.MinutosPorSegundo : 1f));
    }

    public void AvanzarTiempo(double minutos)
    {
        if (minutos <= 0 || double.IsNaN(minutos) || double.IsInfinity(minutos)) return;
        long anterior = (long)minutosMundo;
        minutosMundo = Math.Min(MinutosMaximos, minutosMundo + minutos);
        if ((long)minutosMundo != anterior)
            AlAvanzarTiempo?.Invoke(InicioMundo.AddMinutes(anterior), FechaMundo);
    }

    public void DormirHasta(int hora)
    {
        if (hora < 0 || hora >= 24) return;
        DateTime ahora = FechaMundo;
        DateTime despertar = ahora.Date.AddHours(hora);
        double espera = (despertar - ahora).TotalMinutes;
        AvanzarTiempo(espera > 0 ? espera : espera + MinutosDia);
        Guardar();
    }

    public void GuardarNoche()
    {
        if (PruebaDesenlace) return;
        guardandoNoche=true;
        try
        {
            Guardar();
            Movil.Instancia.GuardarPartida();
            PlayerPrefs.DeleteKey(IntroduccionCiudad.ReiniciarAlJugar);
            PlayerPrefs.Save();
        }
        finally { guardandoNoche=false; }
    }

    public static bool EnHorario(int minuto, int apertura, int cierre)
    {
        if (apertura == cierre) return true;
        return apertura < cierre ? minuto >= apertura && minuto < cierre : minuto >= apertura || minuto < cierre;
    }

    public bool RegistrarIngreso(int importe, string concepto, bool alBanco = false)
    {
        if (importe <= 0) return false;
        return AplicarMovimiento(alBanco ? "dinero_banco" : "dinero", importe, concepto);
    }

    public bool IntentarPagar(int importe, string concepto, bool desdeBanco = false)
    {
        if (importe <= 0) return false;
        return AplicarMovimiento(desdeBanco ? "dinero_banco" : "dinero", -importe, concepto);
    }

    public bool TransferirDinero(int importe, bool ingresarAlBanco)
    {
        string origen = ingresarAlBanco ? "dinero" : "dinero_banco";
        string destino = ingresarAlBanco ? "dinero_banco" : "dinero";
        if (importe <= 0 || Contador(origen) < importe || (long)Contador(destino) + importe > int.MaxValue)
            return false;
        AplicarMovimiento(origen, -importe, "Traspaso");
        AplicarMovimiento(destino, importe, "Traspaso");
        return true;
    }

    bool AplicarMovimiento(string cuenta, int importe, string concepto)
    {
        long saldo = (long)Contador(cuenta) + importe;
        if (saldo < int.MinValue || saldo > int.MaxValue || (importe < 0 && saldo < 0)) return false;
        contadores[cuenta] = (int)saldo;
        RegistrarMovimiento(cuenta, importe, concepto);
        return true;
    }

    void RegistrarMovimiento(string cuenta, long importe, string concepto)
    {
        if (importe == 0) return;
        movimientos.Add(new MovimientoEconomico
        {
            cuenta = cuenta, importe = importe, concepto = concepto, minutoMundo = (long)minutosMundo
        });
    }

    void ReiniciarMundo()
    {
        minutosMundo = 0;
        movimientos.Clear();
        vehiculosGuardados.Clear();   // Partida nueva: los coches vuelven a su sitio original
    }
}
