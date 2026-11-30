using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RelojEscena : MonoBehaviour
{
    [SerializeField, Min(0)] float minutosPorSegundo = 1f;
    [SerializeField, Min(1)] int objetivoEconomico = 100000;
    [SerializeField] Light sol;
    [SerializeField] Material cieloCiudad;
    [SerializeField, Range(0, 24)] float amanecer = 6f;
    [SerializeField, Range(0, 24)] float atardecer = 19f;
    [SerializeField, Range(0, 23)] int horaDeDespertar = 8;

    public float MinutosPorSegundo => minutosPorSegundo;
    public int ObjetivoEconomico => objetivoEconomico;
    float intensidadDiurna;
    Quaternion orientacionDiurna;
    Progreso progreso;
    Material cielo, cieloAnterior;
    Color colorSol, brumaAnterior, ambienteAlto, ambienteMedio, ambienteBajo;
    float densidadAnterior, reflejoAnterior, ultimaHora = -1f;

    static readonly Color Noche = new Color(.105f, .145f, .235f);
    static readonly Color Dia = new Color(.65f, .76f, .84f);
    static readonly Color Ocaso = new Color(.87f, .60f, .48f);

    void OnEnable()
    {
        if (sol != null)
        {
            intensidadDiurna = sol.intensity;
            orientacionDiurna = sol.transform.rotation;
        }
        progreso = Progreso.Instancia;
        if (cieloCiudad != null && sol != null)
        {
            cieloAnterior = RenderSettings.skybox;
            colorSol = sol.color;
            brumaAnterior = RenderSettings.fogColor;
            densidadAnterior = RenderSettings.fogDensity;
            ambienteAlto = RenderSettings.ambientSkyColor;
            ambienteMedio = RenderSettings.ambientEquatorColor;
            ambienteBajo = RenderSettings.ambientGroundColor;
            reflejoAnterior = RenderSettings.reflectionIntensity;
            cielo = new Material(cieloCiudad);
            RenderSettings.skybox = cielo;
            ultimaHora = -1f;
            ActualizarHorizonte();
            return;
        }
        progreso.AlAvanzarTiempo += ActualizarIluminacion;
        ActualizarIluminacion(progreso.FechaMundo, progreso.FechaMundo);
    }

    void OnDisable()
    {
        if (progreso != null) progreso.AlAvanzarTiempo -= ActualizarIluminacion;
        if (cielo != null)
        {
            if (RenderSettings.skybox == cielo)
            {
                RenderSettings.skybox = cieloAnterior;
                RenderSettings.fogColor = brumaAnterior;
                RenderSettings.fogDensity = densidadAnterior;
                RenderSettings.ambientSkyColor = ambienteAlto;
                RenderSettings.ambientEquatorColor = ambienteMedio;
                RenderSettings.ambientGroundColor = ambienteBajo;
                RenderSettings.reflectionIntensity = reflejoAnterior;
            }
            if (sol != null) sol.color = colorSol;
            Destroy(cielo);
            cielo = null;
        }
        if (sol == null) return;
        sol.intensity = intensidadDiurna;
        sol.transform.rotation = orientacionDiurna;
    }

    void LateUpdate()
    {
        if (cielo != null) ActualizarHorizonte();
    }

    void ActualizarHorizonte()
    {
        float hora = progreso.HoraSolar;
        if (hora == ultimaHora) return;
        ultimaHora = hora;
        float dia = Mathf.Clamp(Mathf.Repeat(atardecer - amanecer, 24f), .01f, 23.99f);
        float horas = Mathf.Repeat(hora - amanecer, 24f);
        float angulo = Mathf.PI * (horas < dia ? horas / dia : 1f + (horas - dia) / (24f - dia));
        Vector3 direccionMediodia = orientacionDiurna * Vector3.back;
        Vector3 este = orientacionDiurna * Vector3.right;
        Vector3 haciaSol = (este * Mathf.Cos(angulo) + direccionMediodia * Mathf.Sin(angulo)).normalized;
        sol.transform.rotation = Quaternion.LookRotation(-haciaSol, Vector3.up);
        float altura = haciaSol.y;
        float luz = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.16f, .25f, altura));
        float calidez = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.025f, .31f, Mathf.Abs(altura)));
        Color bruma = Color.Lerp(Color.Lerp(Noche, Dia, luz), Ocaso, calidez * luz);
        sol.color = Color.Lerp(colorSol, new Color(1f, .61f, .36f), calidez);
        sol.intensity = intensidadDiurna * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.015f, .48f, altura));
        cielo.SetVector("_DireccionSol", haciaSol);
        cielo.SetFloat("_LuzDia", luz);
        cielo.SetFloat("_Crepusculo", calidez);
        cielo.SetColor("_Bruma", bruma);
        RenderSettings.fogColor = bruma;
        RenderSettings.fogDensity = Mathf.Lerp(.0021f, densidadAnterior, luz) + .0003f * calidez;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.12f,.16f,.27f), new Color(.68f,.77f,.9f), luz);
        RenderSettings.ambientEquatorColor = bruma * .7f;
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.045f,.055f,.075f), new Color(.31f,.30f,.28f), luz);
        RenderSettings.reflectionIntensity = reflejoAnterior * Mathf.Lerp(.15f, 1f, luz);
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
