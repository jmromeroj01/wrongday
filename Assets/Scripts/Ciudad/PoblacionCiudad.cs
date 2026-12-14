using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class PoblacionCiudad : MonoBehaviour
{
    [SerializeField] Transform calles;
    [SerializeField] Transform decoracion;
    [SerializeField] Transform edificios;
    [SerializeField] Animator[] habitantes;
    [SerializeField] TextAsset conversaciones;
    [SerializeField] CamaraDialogo dialogo;
    [SerializeField] Vector3 centro = new Vector3(60f, 0f, 60f);
    [SerializeField] Vector3 extension = new Vector3(220f, 16f, 200f);

    sealed class Paseante
    {
        public Animator animator;
        public NavMeshAgent agente;
        public Vector3 barrio;
        public float siguiente;
        public Quaternion mirando;
        public bool caminando;
    }

    readonly List<Paseante> paseantes = new();
    readonly Dictionary<string, Transform> vecinos = new();
    readonly List<NavMeshBuildSource> fuentes = new();
    readonly List<NavMeshBuildSource> grupo = new();
    readonly SuperficiesPeatonales aceras = new();
    NavMeshPath recorrido;
    NavMeshData datos;
    NavMeshDataInstance navegacion;
    Bounds limites;
    VidaSocialCiudad vidaSocial;
    public static PoblacionCiudad Actual { get; private set; }

    public bool BuscarVecino(string nombre, out Transform objetivo)
    {
        return vecinos.TryGetValue(nombre,out objetivo) && objetivo!=null && objetivo.gameObject.activeInHierarchy;
    }

    void Start()
    {
        Actual = this;
        vidaSocial=gameObject.AddComponent<VidaSocialCiudad>();
        vidaSocial.Vincular(dialogo);
        limites = new Bounds(centro, extension);
        recorrido = new NavMeshPath();
        AjustarColisionMansiones();
        var ajustes = NavMesh.GetSettingsByIndex(0);
        aceras.Recoger(calles, fuentes);
        Recoger(decoracion, 1);
        Recoger(edificios, 1);
        datos = NavMeshBuilder.BuildNavMeshData(ajustes, fuentes, limites, Vector3.zero, Quaternion.identity);
        if (datos != null) navegacion = NavMesh.AddNavMeshData(datos);

        var dialogos = ConversacionesCiudad.Cargar(conversaciones, habitantes.Length);
        for (int i = 0; i < habitantes.Length; i++)
        {
            var animator = habitantes[i];
            if (animator == null) continue;
            var npc = animator.GetComponentInParent<NpcDialogo>();
            if (npc == null) continue;
            dialogos?.Configurar(i, npc);
            // Las vecinas usan su modelo femenino (mismo esqueleto y animaciones)
            if (dialogos != null && dialogos.Aspecto(i) != "") AspectoPersonaje.Aplicar(animator.gameObject, dialogos.Aspecto(i));
            var raiz = npc.transform;
            vecinos[npc.nombre]=raiz;
            animator.SetBool("IsGrounded", true);
            animator.applyRootMotion = false;
            if (raiz.position.y < -18f)
            {
                SeguridadCiudad.Registrar(npc,animator,null);
                vidaSocial.Registrar(npc,animator,null);
                continue;
            }
            if (!navegacion.valid || !Muestrear(raiz.position, 16f, out var inicio))
            {
                Debug.LogWarning($"[Ciudad] No hay acera navegable cerca de {raiz.name}.", raiz);
                raiz.gameObject.SetActive(false);
                continue;
            }
            raiz.position = inicio;
            if (!raiz.TryGetComponent(out NavMeshAgent agente)) agente = raiz.gameObject.AddComponent<NavMeshAgent>();
            agente.speed = Random.Range(1.15f, 2.15f);
            agente.stoppingDistance = .45f;
            agente.autoBraking = true;
            SeguridadCiudad.Registrar(npc,animator,agente);
            vidaSocial.Registrar(npc,animator,agente);
            paseantes.Add(new Paseante { agente = agente, animator = animator, barrio = inicio,
                siguiente = Time.time + Random.Range(.3f, 7f), mirando = raiz.rotation });
        }
    }

    void AjustarColisionMansiones()
    {
        if (edificios == null) return;
        foreach (Transform edificio in edificios)
        {
            if (!edificio.gameObject.activeInHierarchy || !edificio.name.StartsWith("Building_Mansion")) continue;
            var mallas = edificio.GetComponentsInChildren<MeshFilter>();
            var cajas = edificio.GetComponentsInChildren<BoxCollider>();
            if (mallas.Length == 0 || cajas.Length == 0) continue;
            foreach (var filtro in mallas)
            {
                if (filtro.sharedMesh == null) continue;
                if (!filtro.TryGetComponent(out MeshCollider malla)) malla = filtro.gameObject.AddComponent<MeshCollider>();
                malla.sharedMesh = filtro.sharedMesh;
            }
            foreach (var caja in cajas) caja.enabled = false;
        }
    }

    void Recoger(Transform raiz, int area)
    {
        if (raiz == null) return;
        NavMeshBuilder.CollectSources(raiz, ~0, NavMeshCollectGeometry.PhysicsColliders,
            area, new List<NavMeshBuildMarkup>(), grupo);
        fuentes.AddRange(grupo);
    }

    void Update()
    {
        foreach (var npc in paseantes)
        {
            var agente = npc.agente;
            if (agente == null) continue;
            if (!agente.isOnNavMesh)
            {
                // Fuera de la malla no se mueve: antes se saltaba y "Speed" se quedaba con el último valor
                // (el vecino seguía con la animación de andar/correr estando quieto).
                if (npc.animator != null && npc.animator.isActiveAndEnabled) npc.animator.SetFloat("Speed", 0f, .1f, Time.deltaTime);
                continue;
            }
            // Si está hablando CONTIGO se para del todo, aunque esté asustado (antes el susto tenía prioridad
            // y podía seguir con la animación de huir mientras la cámara del diálogo le giraba hacia ti).
            if (dialogo != null && dialogo.NpcEnConversacion == agente.transform)
            {
                if (!agente.isStopped) { agente.isStopped = true; agente.velocity = Vector3.zero; }
                npc.animator.SetFloat("Speed", 0f, .1f, Time.deltaTime);
                continue;
            }
            if(agente.TryGetComponent<NpcDialogo>(out var civil) && SeguridadCiudad.EstaAlterado(civil))
            {
                npc.animator.SetFloat("Speed",agente.velocity.magnitude,.12f,Time.deltaTime);
                continue;
            }
            if(agente.speed>3f) agente.speed=1.65f;
            bool hablando = vidaSocial.EstaConversando(agente.transform);
            if (agente.isStopped != hablando)
            {
                agente.isStopped = hablando;
                if (hablando) agente.velocity = Vector3.zero;   // sin "patinar" los primeros pasos de la charla
            }
            npc.animator.SetFloat("Speed", hablando ? 0f : agente.velocity.magnitude, .15f, Time.deltaTime);
            if (hablando || agente.pathPending) continue;
            if (npc.caminando)
            {
                if (agente.hasPath && agente.remainingDistance > agente.stoppingDistance + .1f) continue;
                npc.caminando = false;
                npc.siguiente = Time.time + Random.Range(2f, 12f);
                npc.mirando = Quaternion.Euler(0, agente.transform.eulerAngles.y + Random.Range(-65f, 65f), 0);
            }
            if (Time.time < npc.siguiente)
            {
                agente.transform.rotation = Quaternion.RotateTowards(agente.transform.rotation,npc.mirando,Time.deltaTime*65f);
                continue;
            }
            npc.siguiente = Time.time + Random.Range(1f, 3f);
            var circulo = Random.insideUnitCircle * Random.Range(8f, 27f);
            var destino = npc.barrio + new Vector3(circulo.x, 0f, circulo.y);
            if (Muestrear(destino, 7f, out var punto) && agente.CalculatePath(punto, recorrido)
                && recorrido.status == NavMeshPathStatus.PathComplete)
                npc.caminando = agente.SetPath(recorrido);
        }
    }

    bool Muestrear(Vector3 origen, float radio, out Vector3 punto)
    {
        punto = default;
        if (!NavMesh.SamplePosition(origen, out var resultado, radio, NavMesh.AllAreas)
            || !limites.Contains(resultado.position) || Mathf.Abs(resultado.position.y - centro.y) > 1.5f)
            return false;
        punto = resultado.position;
        return true;
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        if (navegacion.valid) navegacion.Remove();
        if (datos != null) Destroy(datos);
        aceras.Liberar();
    }
}
