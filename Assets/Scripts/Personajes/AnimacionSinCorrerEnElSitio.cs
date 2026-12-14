using System.Collections.Generic;
using UnityEngine;

// Evita que un personaje "corra en el sitio".
// Muchos scripts ponen el parámetro "Speed" del Animator con la velocidad que QUIEREN darle al personaje
// (NavMeshAgent, actores de misiones y cinemáticas...). Si algo lo frena (un diálogo, una pared, se sale
// de la malla de navegación...), el personaje se queda quieto pero con la animación de andar o correr.
// Este vigilante mide cuánto se mueve DE VERDAD cada personaje y, si lleva un momento quieto con "Speed"
// alto, baja "Speed" poco a poco hasta lo que realmente se mueve. Nunca lo sube: solo corrige.
// Se ejecuta después del resto de scripts (orden 10000) y antes de que el Animator calcule la pose.
// No toca al jugador ni a los personajes que se mueven con la propia animación (root motion).
[DefaultExecutionOrder(10000)]
public sealed class AnimacionSinCorrerEnElSitio : MonoBehaviour
{
    const float SpeedMinimo = .35f;      // por debajo de esto ya es (casi) estar parado
    const float QuietoReal = .15f;       // m/s: se considera que no se desplaza
    const float TiempoParaCorregir = .2f;
    const float Bajada = 9f;             // unidades de "Speed" por segundo al corregir

    static readonly int Speed = Animator.StringToHash("Speed");

    sealed class Seguido
    {
        public Animator animator;
        public RuntimeAnimatorController controlador;
        public bool tieneSpeed;
        public Vector3 ultima;
        public float rapidez, quieto, mostrado;
        public bool corrigiendo;
    }

    readonly Dictionary<Animator, Seguido> seguidos = new();
    readonly List<Animator> sobrantes = new();
    float proximaBusqueda;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        var objeto = new GameObject("Animación sin correr en el sitio");
        DontDestroyOnLoad(objeto);
        objeto.AddComponent<AnimacionSinCorrerEnElSitio>();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // juego en pausa
        if (Time.unscaledTime >= proximaBusqueda)
        {
            proximaBusqueda = Time.unscaledTime + 1f;
            Buscar();
        }

        foreach (var s in seguidos.Values)
        {
            var a = s.animator;
            if (a == null || !a.isActiveAndEnabled || a.applyRootMotion) { s.corrigiendo = false; continue; }
            if (!a.isInitialized) continue;
            if (a.runtimeAnimatorController != s.controlador) Comprobar(s);
            if (!s.tieneSpeed) continue;

            Vector3 posicion = a.transform.position;
            Vector3 paso = posicion - s.ultima;
            paso.y = 0f;
            s.ultima = posicion;
            float instantanea = paso.magnitude / dt;
            if (instantanea > 30f) instantanea = 0f;   // teletransporte: no cuenta como movimiento
            s.rapidez = Mathf.Lerp(s.rapidez, instantanea, 1f - Mathf.Exp(-12f * dt));

            float pedido = a.GetFloat(Speed);
            bool corriendoParado = pedido > SpeedMinimo && s.rapidez < QuietoReal;
            s.quieto = corriendoParado ? s.quieto + dt : 0f;

            if (s.quieto >= TiempoParaCorregir)
            {
                if (!s.corrigiendo) { s.corrigiendo = true; s.mostrado = pedido; }
                s.mostrado = Mathf.MoveTowards(s.mostrado, s.rapidez, Bajada * dt);
                if (pedido > s.mostrado) a.SetFloat(Speed, s.mostrado);
            }
            else s.corrigiendo = false;
        }
    }

    void Buscar()
    {
        sobrantes.Clear();
        foreach (var par in seguidos)
            if (par.Key == null) sobrantes.Add(par.Key);
        foreach (var a in sobrantes) seguidos.Remove(a);

        foreach (var a in FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (seguidos.ContainsKey(a) || !a.isActiveAndEnabled || !a.isInitialized) continue;
            if (a.GetComponentInParent<CamaraPrimeraPersona>() != null) continue;   // el jugador tiene su propio control
            var s = new Seguido { animator = a, ultima = a.transform.position };
            Comprobar(s);
            seguidos.Add(a, s);
        }
    }

    static void Comprobar(Seguido s)
    {
        s.controlador = s.animator.runtimeAnimatorController;
        s.tieneSpeed = false;
        if (s.controlador == null) return;
        foreach (var p in s.animator.parameters)
            if (p.nameHash == Speed && p.type == AnimatorControllerParameterType.Float) { s.tieneSpeed = true; break; }
    }
}
