using UnityEngine;

public enum CategoriaObjeto { General, Armas, Mascaras, Ropa, Consumibles, Mision }

[CreateAssetMenu(menuName = "Wrong Day/Objeto de inventario")]
public sealed class ObjetoInventario : ScriptableObject
{
    public string id;
    public string nombre;
    [TextArea] public string descripcion;
    public Sprite icono;
    public GameObject modelo;
    public CategoriaObjeto categoria;
    [Min(1)] public int maximoPorEspacio = 1;
    public bool equipable;
    public bool sePuedeSoltar = true;
    public Vector3 posicionMano;
    public Vector3 giroMano;
    public bool propPistola;
}
