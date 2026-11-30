using UnityEngine;

public sealed class RecogibleInventario : MonoBehaviour
{
    public ObjetoInventario objeto;
    [Min(1)] public int cantidad = 1;
    [Tooltip("Identificador único de una instancia colocada en la escena.")]
    public string identificador;
    internal string Clave => gameObject.scene.path + "::" + identificador;

    void OnEnable() => InventarioJugador.Registrar(this);
    void OnDisable() => InventarioJugador.QuitarRegistro(this);
}
