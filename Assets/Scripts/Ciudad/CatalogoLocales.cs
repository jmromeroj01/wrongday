using UnityEngine;

// Lista de prefabs de otros packs (muebles del House Interior Pack, props de la ciudad...) que
// DecoracionLocales necesita en tiempo de juego. Vive en Resources/Locales para poder cargarla
// sin tener que arrastrar nada a la escena. Solo guarda referencias: no duplica los modelos.
[CreateAssetMenu(menuName = "Wrong Day/Catálogo de locales")]
public class CatalogoLocales : ScriptableObject
{
    public GameObject[] prefabs;

    public GameObject Buscar(string nombre)
    {
        if (prefabs == null) return null;
        foreach (GameObject p in prefabs)
        {
            if (p != null && p.name == nombre) return p;
        }
        return null;
    }
}
