using UnityEngine;

// Nombre fijo de un coche para poder guardarlo. No se usa GetInstanceID porque cambia cada vez que se abre el juego.
// Los coches de la escena ya traen su id puesto (Tools/Vehiculos/Asignar ids). Los de las plazas de
// ConduccionCiudad se crean al empezar y reciben "plaza-0", "plaza-1"...
public class IdentidadVehiculo : MonoBehaviour
{
    public string id;
}
