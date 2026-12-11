using UnityEngine;

// Va en cada edificio al que se puede entrar (lo pone Tools/Edificios/Preparar edificios visitables).
// Solo guarda los datos; la lógica de entrar, salir y el ascensor está en GestorEdificios.
// El interior no existe en la escena: se construye al entrar (debajo del propio edificio) y se borra al salir.
// La excepción es la casa del protagonista, que tiene su interior hecho a mano (interiorFijo).
public enum TipoEdificio { Tienda, Restaurante, Casa, Pisos }

public class EdificioVisitable : MonoBehaviour
{
    public string nombre = "Edificio";
    public TipoEdificio tipo = TipoEdificio.Tienda;
    [Tooltip("Activado: la puerta se abre al pegarse a ella y se entra andando. Desactivado: se entra con E.")]
    public bool entrarCaminando = true;
    [Range(1, 8)] public int plantas = 1;
    [Tooltip("Tipo de vivienda (casas y pisos). Automático: se elige uno fijo para cada edificio.")]
    public EstiloVivienda estilo = EstiloVivienda.Automatico;
    [Tooltip("Interior ya construido en la escena (la casa del protagonista). Si está vacío se genera al entrar.")]
    public Transform interiorFijo;

    [Header("Puerta (la colocan las herramientas)")]
    public PuertaInteractiva[] puertas;
    [Tooltip("Punto del suelo en el centro de la puerta. Su eje Z mira hacia la calle.")]
    public Transform umbral;

    [Header("Tamaño del interior")]
    [Range(5f, 20f)] public float ancho = 10f;
    [Range(5f, 20f)] public float fondo = 9f;
    [Tooltip("Desplazamiento lateral del interior respecto a la puerta")]
    public float desplazamiento;

    // Lo usa GestorEdificios mientras el jugador está dentro
    [System.NonSerialized] public InteriorEdificio interior;

    public Vector3 Fuera
    {
        get { return umbral.forward; }
    }

    // Abre o cierra todas las hojas de la puerta (las puertas dobles tienen dos)
    public void AbrirPuertas(bool abrir)
    {
        if (puertas == null) return;
        foreach (PuertaInteractiva puerta in puertas)
        {
            if (puerta == null) continue;
            if (abrir) puerta.Abrir();
            else puerta.Cerrar();
        }
    }

    public float Apertura()
    {
        float mayor = 0f;
        if (puertas == null) return mayor;
        foreach (PuertaInteractiva puerta in puertas)
            if (puerta != null) mayor = Mathf.Max(mayor, puerta.Apertura);
        return mayor;
    }

    void OnDrawGizmosSelected()
    {
        if (umbral == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(umbral.position, umbral.position + umbral.forward * 1.5f);
        Gizmos.DrawWireCube(umbral.position + Vector3.up, new Vector3(1.2f, 2f, .2f));
    }
}
