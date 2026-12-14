using UnityEngine;

// Cambia el aspecto de un personaje por uno de los modelos femeninos creados en Blender
// (Resources/Personajes/Femeninos). Solo cambia la malla y los materiales: el esqueleto, el Animator,
// las animaciones, la IA y los diálogos del personaje siguen siendo los mismos.
//
// Las mallas de Resources/Personajes/Femeninos/Mallas las prepara Wrong Day > Character Studio
// para que encajen con el esqueleto del modelo base (Caballero_Final).
public class AspectoPersonaje : MonoBehaviour
{
    [SerializeField] string personaje = "NPC_Mujer_Morena";   // nombre del modelo (sin extensión)

    public string Personaje { get { return personaje; } }

    void Awake()
    {
        Aplicar(gameObject, personaje);
    }

    // Se puede llamar desde cualquier script (por ejemplo, al crear los actores de una cinemática)
    public static bool Aplicar(GameObject raiz, string nombre)
    {
        if (raiz == null || string.IsNullOrEmpty(nombre)) return false;
        Mesh malla = Resources.Load<Mesh>("Personajes/Femeninos/Mallas/" + nombre);
        GameObject modelo = Resources.Load<GameObject>("Personajes/Femeninos/" + nombre);
        if (malla == null || modelo == null)
        {
            Debug.LogWarning("AspectoPersonaje: no encuentro el modelo " + nombre);
            return false;
        }
        SkinnedMeshRenderer origen = modelo.GetComponentInChildren<SkinnedMeshRenderer>();

        // El cuerpo es el SkinnedMeshRenderer que usa el esqueleto completo
        SkinnedMeshRenderer cuerpo = null;
        foreach (SkinnedMeshRenderer r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (r.bones.Length == malla.bindposes.Length) { cuerpo = r; break; }
        }
        if (cuerpo == null)
        {
            Debug.LogWarning("AspectoPersonaje: " + raiz.name + " no tiene el esqueleto del modelo base");
            return false;
        }
        // Guardamos el aspecto original (una vez) para poder volver a él en las copias
        AspectoOriginal original = cuerpo.GetComponent<AspectoOriginal>();
        Animator animador = cuerpo.GetComponentInParent<Animator>();
        if (original == null)
        {
            original = cuerpo.gameObject.AddComponent<AspectoOriginal>();
            original.malla = cuerpo.sharedMesh;
            original.materiales = cuerpo.sharedMaterials;
            if (animador != null) original.escala = animador.transform.localScale;
        }
        cuerpo.sharedMesh = malla;
        if (origen != null) cuerpo.sharedMaterials = origen.sharedMaterials;
        cuerpo.localBounds = malla.bounds;
        // Estatura: el esqueleto es el del modelo base (1,83 m), así que se escala el personaje entero
        // desde el Animator (las animaciones Humanoid se adaptan solas a la escala).
        if (animador != null && original.escala != Vector3.zero)
            animador.transform.localScale = original.escala * Estatura(nombre);
        return true;
    }

    // Altura de cada modelo respecto al modelo base (1,83 m). Antes todas medían lo mismo que el hombre.
    public static float Estatura(string nombre)
    {
        switch (nombre)
        {
            case "Lucia_Ferrer": return .925f;          // 1,69 m
            case "Inspectora_Navas": return .945f;      // 1,73 m
            case "Pareja_Protagonista": return .93f;    // 1,70 m
            case "NPC_Mujer_Pelirroja": return .905f;   // 1,66 m
            case "NPC_Mujer_Rubia": return .94f;        // 1,72 m
            case "NPC_Mujer_Canosa": return .875f;      // 1,60 m
            case "NPC_Mujer_Rizos": return .925f;
            case "NPC_Mujer_Morena": return .935f;
            case "NPC_Mujer_Oficina": return .915f;
            case "NPC_Mujer_Deportista": return .95f;
            case "NPC_Mujer_Abuela": return .865f;      // 1,58 m
            case "NPC_Mujer_Estudiante": return .91f;
            default: return .92f;
        }
    }

    // Vuelve al modelo base. Las cinemáticas copian NPC de la ciudad como "plantilla":
    // si la plantilla es una vecina, la copia recupera aquí el aspecto original antes de ponerle el suyo.
    public static void Restaurar(GameObject raiz)
    {
        if (raiz == null) return;
        foreach (AspectoOriginal original in raiz.GetComponentsInChildren<AspectoOriginal>(true))
        {
            SkinnedMeshRenderer cuerpo = original.GetComponent<SkinnedMeshRenderer>();
            if (cuerpo == null || original.malla == null) continue;
            cuerpo.sharedMesh = original.malla;
            cuerpo.sharedMaterials = original.materiales;
            cuerpo.localBounds = original.malla.bounds;
            Animator animador = cuerpo.GetComponentInParent<Animator>();
            if (animador != null && original.escala != Vector3.zero) animador.transform.localScale = original.escala;
        }
    }

    // Personajes de la historia que son mujeres (nombre en el juego -> modelo)
    public static string ModeloDe(string nombreEnHistoria)
    {
        if (nombreEnHistoria == "Lucía Ferrer") return "Lucia_Ferrer";
        if (nombreEnHistoria == "Inspectora Navas") return "Inspectora_Navas";
        return "";
    }
}

