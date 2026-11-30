using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RelojEscena : MonoBehaviour
{
    [SerializeField, Min(0)] float minutosPorSegundo = 1f;
    [SerializeField, Min(1)] int objetivoEconomico = 100000;
    [SerializeField] Light sol;
    [SerializeField, Range(0, 24)] float amanecer = 6f;
    [SerializeField, Range(0, 24)] float atardecer = 19f;
    [SerializeField, Range(0, 23)] int horaDeDespertar = 8;

    public float MinutosPorSegundo => minutosPorSegundo;
    public int ObjetivoEconomico => objetivoEconomico;
    float intensidadDiurna;
    Quaternion orientacionDiurna;
    Progreso progreso;

    void OnEnable()
    {
        if (sol != null)
        {
            intensidadDiurna = sol.intensity;
            orientacionDiurna = sol.transform.rotation;
        }
        progreso = Progreso.Instancia;
        progreso.AlAvanzarTiempo += ActualizarIluminacion;
        ActualizarIluminacion(progreso.FechaMundo, progreso.FechaMundo);
    }

    void OnDisable()
    {
        if (progreso != null) progreso.AlAvanzarTiempo -= ActualizarIluminacion;
        if (sol == null) return;
        sol.intensity = intensidadDiurna;
        sol.transform.rotation = orientacionDiurna;
    }

    [ContextMenu("Dormir hasta la hora configurada")]
    public void Dormir()
    {
        if (Application.isPlaying) Progreso.Instancia.DormirHasta(horaDeDespertar);
    }

    void ActualizarIluminacion(DateTime anterior, DateTime actual)
    {
        if (sol == null) return;
        float duracionDia = Mathf.Repeat(atardecer - amanecer, 24f);
        if (duracionDia <= 0f) return;
        float desdeAmanecer = Mathf.Repeat((float)actual.TimeOfDay.TotalHours - amanecer, 24f);
        float fase = desdeAmanecer <= duracionDia
            ? desdeAmanecer / duracionDia * 180f
            : 180f + (desdeAmanecer - duracionDia) / (24f - duracionDia) * 180f;
        float altura = Mathf.Sin(fase * Mathf.Deg2Rad);
        sol.transform.rotation = Quaternion.AngleAxis(fase - 90f, orientacionDiurna * Vector3.right) * orientacionDiurna;
        sol.intensity = intensidadDiurna * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(altura * 2f));
    }
}
