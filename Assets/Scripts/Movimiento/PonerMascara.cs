using UnityEngine;

public class PonerMascara : MonoBehaviour
{
    public Transform puntoMano;
    public Transform puntoCara;
    public Transform mascara;                  // Mask_Bear
    public CamaraPrimeraPersona jugador;       // el Player

    bool dejando;
    Transform destino;
    int capaOriginal;
    Vector3 escalaOriginal;

    void Awake()
    {
        if (mascara == null) return;
        capaOriginal = mascara.gameObject.layer;
        escalaOriginal = mascara.localScale;
    }

    // Los llama CamaraPrimeraPersona antes de lanzar la animación
    public void IniciarCoger() { dejando = false; }
    public void IniciarDejar(Transform zona) { dejando = true; destino = zona; }

    // Animation Event 1
    public void CogerMascara()
    {
        if (mascara == null) return;

        if (dejando)
        {
            // Al revés: es el final, la mano suelta la máscara en la zona
            mascara.SetParent(null);
            mascara.position = destino.position;
            mascara.rotation = destino.rotation;
            mascara.localScale = escalaOriginal;
            foreach (var col in mascara.GetComponentsInChildren<Collider>())
                col.enabled = true;
            dejando = false;
            return;
        }

        foreach (var col in mascara.GetComponentsInChildren<Collider>())
            col.enabled = false;

        mascara.SetParent(puntoMano);
        mascara.localPosition = Vector3.zero;
        mascara.localRotation = Quaternion.identity;
    }

    // Animation Event 2
    public void EquiparMascara()
    {
        if (mascara == null) return;

        if (dejando)
        {
            // Al revés: es el principio, la mano quita la máscara de la cara
            mascara.SetParent(puntoMano);
            mascara.localPosition = Vector3.zero;
            mascara.localRotation = Quaternion.identity;
            SetLayerRecursivo(mascara, capaOriginal);
            if (jugador != null) jugador.mascaraPuesta = false;
            return;
        }

        mascara.SetParent(puntoCara);
        mascara.localPosition = Vector3.zero;
        mascara.localRotation = Quaternion.identity;

        SetLayerRecursivo(mascara, LayerMask.NameToLayer("MascaraJugador"));
        if (jugador != null) jugador.mascaraPuesta = true;
    }

    void SetLayerRecursivo(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        foreach (Transform hijo in t)
            SetLayerRecursivo(hijo, layer);
    }
}