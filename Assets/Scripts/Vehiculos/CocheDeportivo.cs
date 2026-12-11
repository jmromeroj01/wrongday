using UnityEngine;

// Se pone en los coches de lujo. ConduccionCiudad lee estos valores al subir al coche,
// así que se conducen con el mismo sistema que el resto pero más rápidos y con más derrape.
// Todo se puede ajustar desde el Inspector (también en Play).
public class CocheDeportivo : MonoBehaviour
{
    [Header("Motor")]
    [Range(1f, 2.2f)] public float multiplicadorVelocidad = 1.8f;    // 1.6 - 2 veces la velocidad punta normal
    [Range(1f, 4f)] public float multiplicadorAceleracion = 2.4f;
    [Range(1f, 3f)] public float multiplicadorFrenado = 1.45f;
    [Range(.8f, 2f)] public float tonoMotor = 1.3f;

    [Header("Dirección")]
    [Range(1f, 2f)] public float rapidezVolante = 1.35f;   // lo rápido que gira el volante
    [Range(.8f, 1.6f)] public float giroExtra = 1.12f;     // cuánto gira el coche

    [Header("Derrape y freno de mano (Mayús)")]
    [Tooltip("Agarre lateral al derrapar. Más bajo = el coche desliza más. El normal es 1.5")]
    [Range(.3f, 1.5f)] public float agarreDerrape = .75f;
    [Tooltip("Ángulo máximo entre hacia dónde mira y hacia dónde va. El normal es 47")]
    [Range(30f, 70f)] public float anguloMaximoDerrape = 58f;
    [Tooltip("Lo que frena el freno de mano además del derrape (m/s por segundo)")]
    [Range(0f, 20f)] public float frenoDeMano = 7f;

    [Header("Cabina")]
    [Tooltip("Los deportivos son más bajos que un turismo")]
    [Range(.6f, 1f)] public float alturaCabina = .78f;
}
