using UnityEngine;
// Guarda la malla y los materiales que tenía el personaje antes de cambiarle el aspecto
public class AspectoOriginal : MonoBehaviour
{
    public Mesh malla;
    public Material[] materiales;
    public Vector3 escala;          // escala del Animator antes de cambiar la estatura (cero = no guardada)
    public GameObject[] vello;      // bigote, perilla o barba que llevaba puesto el NPC (se esconden en las mujeres)
}
