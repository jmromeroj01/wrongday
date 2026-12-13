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
        if (original == null)
        {
            original = cuerpo.gameObject.AddComponent<AspectoOriginal>();
            original.malla = cuerpo.sharedMesh;
            original.materiales = cuerpo.sharedMaterials;
        }
        cuerpo.sharedMesh = malla;
        if (origen != null) cuerpo.sharedMaterials = origen.sharedMaterials;
        cuerpo.localBounds = malla.bounds;
        return true;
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

