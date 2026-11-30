using UnityEngine;

// Este script va en el objeto Player.
// Guarda dónde estás y te devuelve ahí al abrir el juego.
[RequireComponent(typeof(CharacterController))]
public class GuardadoPosicion : MonoBehaviour
{
    CharacterController controller;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        Progreso progreso = Progreso.Instancia;
        progreso.AntesDeGuardar += ApuntarPosicion;

        if (progreso.tienePosicion && progreso.escenaPosicionGuardada == gameObject.scene.path)
        {
            // El CharacterController hay que apagarlo para poder teletransportarlo
            controller.enabled = false;
            transform.position = progreso.posicionGuardada;
            transform.eulerAngles = new Vector3(0f, progreso.giroGuardado, 0f);
            controller.enabled = true;
        }
    }

    void ApuntarPosicion()
    {
        Progreso progreso = Progreso.Instancia;
        progreso.tienePosicion = true;
        progreso.posicionGuardada = ConduccionCiudad.PosicionSegura(transform.position);
        progreso.giroGuardado = transform.eulerAngles.y;
        progreso.escenaPosicionGuardada = gameObject.scene.path;
    }

    void OnDestroy()
    {
        if (Progreso.Existe)
        {
            Progreso.Instancia.AntesDeGuardar -= ApuntarPosicion;
        }
    }
}
