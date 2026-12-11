using System;
using System.Collections.Generic;
using UnityEngine;

// Posición de un coche aparcado. Se guarda dentro de partida.json junto al resto del progreso.
[Serializable]
public class DatosVehiculo
{
    public string id;
    public Vector3 posicion;
    public Vector3 rotacion;
}

public partial class Progreso
{
    readonly List<DatosVehiculo> vehiculosGuardados = new List<DatosVehiculo>();

    // Apunta (o actualiza) dónde está un coche. Se llama justo antes de guardar.
    public void ApuntarVehiculo(string id, Vector3 posicion, Vector3 rotacion)
    {
        if (string.IsNullOrEmpty(id)) return;
        DatosVehiculo datos = BuscarVehiculo(id);
        if (datos == null)
        {
            datos = new DatosVehiculo();
            datos.id = id;
            vehiculosGuardados.Add(datos);
        }
        datos.posicion = posicion;
        datos.rotacion = rotacion;
    }

    // Devuelve null si ese coche nunca se ha guardado (partida nueva): entonces se queda en su sitio original.
    public DatosVehiculo BuscarVehiculo(string id)
    {
        for (int i = 0; i < vehiculosGuardados.Count; i++)
        {
            if (vehiculosGuardados[i].id == id)
            {
                return vehiculosGuardados[i];
            }
        }
        return null;
    }

    List<DatosVehiculo> CopiaVehiculos()
    {
        return new List<DatosVehiculo>(vehiculosGuardados);
    }

    void LeerVehiculos(List<DatosVehiculo> lista)
    {
        if (lista == null) return;
        for (int i = 0; i < lista.Count; i++)
        {
            // Si el archivo tuviera el mismo id repetido, se queda solo el primero
            if (lista[i] != null && BuscarVehiculo(lista[i].id) == null)
            {
                vehiculosGuardados.Add(lista[i]);
            }
        }
    }
}
