using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class RutinaNpc : MonoBehaviour
{
    public enum Actividad { Casa, Trabajo, Paseo, Espera, Visita }

    [Serializable]
    public struct Tramo
    {
        public Actividad actividad;
        [Range(0, 1439)] public int desde;
        [Range(0, 1439)] public int hasta;
        public Transform destino;
    }

    [SerializeField] string id;
    [SerializeField] Tramo[] horario = Array.Empty<Tramo>();
    [SerializeField] Transform destinoPorDefecto;
    [SerializeField, Range(0, 120)] int variacionMinutos = 20;
    [SerializeField, Min(.1f)] float intervalo = 1.5f;
    [SerializeField, Min(0)] float velocidadAdicional = .3f;
    [SerializeField] Animator animator;
    [SerializeField] string parametroVelocidad;

    Progreso progreso;
    NavMeshAgent agente;
    Transform destinoActual;
    Transform destinoInterrupcion;
    float siguienteRevision;
    float velocidadOriginal;
    float factorIndividual;
    bool detenido;

    public string Id => id;
    public Actividad ActividadActual { get; private set; }

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        velocidadOriginal = agente.speed;
        uint hash = 2166136261;
        foreach (char letra in string.IsNullOrEmpty(id) ? gameObject.name : id)
            hash = unchecked((hash ^ letra) * 16777619);
        factorIndividual = (hash % 997) / 996f;
    }

    void OnEnable()
    {
        progreso = Progreso.Instancia;
        siguienteRevision = Time.time + intervalo * factorIndividual;
        agente.speed = Mathf.Max(.1f, velocidadOriginal + (2f * factorIndividual - 1f) * velocidadAdicional);
    }

    void OnDisable()
    {
        if (agente.isOnNavMesh)
            agente.ResetPath();
        agente.speed = velocidadOriginal;
        destinoActual = null;
        AjustarAnimacion(0f);
    }

    public void Interrumpir(Transform destino)
    {
        destinoInterrupcion = destino;
        siguienteRevision = Time.time;
    }

    public void Detener(bool detener)
    {
        detenido = detener;
        siguienteRevision = Time.time;
        if (agente.isOnNavMesh) agente.isStopped = detenido;
    }

    void Update()
    {
        if (!agente.isOnNavMesh) return;
        AjustarAnimacion(agente.velocity.magnitude);
        if (Time.time < siguienteRevision || detenido) return;
        siguienteRevision = Time.time + intervalo;
        agente.isStopped = false;
        var hora = progreso.FechaMundo;
        int desfase = Mathf.RoundToInt((2f * factorIndividual - 1f) * variacionMinutos);
        int minuto = (hora.Hour * 60 + hora.Minute + desfase + 1440) % 1440;
        Transform destino = destinoInterrupcion;
        ActividadActual = Actividad.Espera;
        if (destino == null)
        {
            foreach (var tramo in horario)
            {
                if (tramo.destino == null || !Progreso.EnHorario(minuto, tramo.desde, tramo.hasta)) continue;
                destino = tramo.destino;
                ActividadActual = tramo.actividad;
                break;
            }
            if (destino == null) destino = destinoPorDefecto;
        }
        if (destino == null)
        {
            if (agente.hasPath || agente.pathPending) agente.ResetPath();
            destinoActual = null;
        }
        else if (destino != destinoActual || (!agente.pathPending && agente.isPathStale))
        {
            if (NavMesh.SamplePosition(destino.position, out NavMeshHit punto, 1f, agente.areaMask)
                && agente.SetDestination(punto.position))
                destinoActual = destino;
        }
    }

    void AjustarAnimacion(float velocidad)
    {
        if (animator != null && !string.IsNullOrEmpty(parametroVelocidad))
            animator.SetFloat(parametroVelocidad, velocidad);
    }
}
