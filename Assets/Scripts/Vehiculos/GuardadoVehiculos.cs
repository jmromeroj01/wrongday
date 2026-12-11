using System.Collections.Generic;
using UnityEngine;

// Va en Managers. Al empezar la escena coloca cada coche donde se dejó, y antes de cada guardado
// apunta dónde están todos. Los datos van en la partida normal (Progreso), no en un archivo aparte.
// Se ejecuta después de ConduccionCiudad para que los coches de las plazas ya existan.
[DefaultExecutionOrder(100)]
public class GuardadoVehiculos : MonoBehaviour
{
    readonly List<IdentidadVehiculo> coches = new List<IdentidadVehiculo>();

    void Start()
    {
        BuscarCoches();
        Restaurar();
        Progreso.Instancia.AntesDeGuardar += ApuntarCoches;
    }

    void OnDestroy()
    {
        if (Progreso.Existe)
        {
            Progreso.Instancia.AntesDeGuardar -= ApuntarCoches;
        }
    }

    void BuscarCoches()
    {
        coches.Clear();
        List<string> ids = new List<string>();
        // Los coches apagados (los que estaban encima de la calzada) no se cuentan
        IdentidadVehiculo[] encontrados = FindObjectsByType<IdentidadVehiculo>(FindObjectsSortMode.None);
        foreach (IdentidadVehiculo coche in encontrados)
        {
            if (string.IsNullOrEmpty(coche.id))
            {
                Debug.LogWarning("[Vehículos] " + coche.name + " no tiene id, no se guardará.");
                continue;
            }
            if (ids.Contains(coche.id))
            {
                Debug.LogWarning("[Vehículos] Id repetido: " + coche.id + " (" + coche.name + "). Solo se guarda el primero.");
                continue;
            }
            ids.Add(coche.id);
            coches.Add(coche);
        }
    }

    void Restaurar()
    {
        Progreso progreso = Progreso.Instancia;
        int colocados = 0;
        foreach (IdentidadVehiculo coche in coches)
        {
            DatosVehiculo datos = progreso.BuscarVehiculo(coche.id);
            if (datos == null) continue;

            Quaternion rotacion = Quaternion.Euler(datos.rotacion);
            coche.transform.SetPositionAndRotation(datos.posicion, rotacion);

            Rigidbody cuerpo = coche.GetComponent<Rigidbody>();
            if (cuerpo != null)
            {
                cuerpo.position = datos.posicion;
                cuerpo.rotation = rotacion;
                if (!cuerpo.isKinematic)
                {
                    cuerpo.linearVelocity = Vector3.zero;
                    cuerpo.angularVelocity = Vector3.zero;
                }
            }
            colocados++;
        }
        if (colocados > 0)
        {
            Physics.SyncTransforms();
        }
    }

    void ApuntarCoches()
    {
        Progreso progreso = Progreso.Instancia;
        foreach (IdentidadVehiculo coche in coches)
        {
            if (coche == null) continue;
            progreso.ApuntarVehiculo(coche.id, coche.transform.position, coche.transform.eulerAngles);
        }
    }
}
