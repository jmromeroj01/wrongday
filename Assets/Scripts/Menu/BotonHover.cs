using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BotonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public GameObject imagenNormal;
    public GameObject imagenHover;

    Graphic grafico;
    Color colorNormal;
    public event Action Pulsado;

    void Start()
    {
        grafico = imagenNormal.GetComponent<Graphic>();
        if (grafico != null) colorNormal = grafico.color;
        if (imagenHover.TryGetComponent(out Graphic hover)) hover.raycastTarget = false;
        MostrarHover(false);
    }

    void OnDisable()
    {
        if (grafico != null) MostrarHover(false);
    }

    public void OnPointerEnter(PointerEventData eventData) => MostrarHover(!TransicionEscena.EnCurso);
    public void OnPointerExit(PointerEventData eventData) => MostrarHover(false);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!TransicionEscena.EnCurso && eventData.button == PointerEventData.InputButton.Left)
            Pulsado?.Invoke();
    }

    void MostrarHover(bool encima)
    {
        imagenNormal.SetActive(true);
        imagenHover.SetActive(encima);
        if (grafico != null)
        {
            Color color = colorNormal;
            if (encima) color.a = .01f;
            grafico.color = color;
        }
    }
}
