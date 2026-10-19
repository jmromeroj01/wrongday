using UnityEngine;
using UnityEngine.EventSystems;

public class BotonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    public GameObject imagenNormal;
    public GameObject imagenHover;

    void Start()
    {
        imagenNormal.SetActive(true);
        imagenHover.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log("Esta bien");
        
        imagenNormal.SetActive(false);
        imagenHover.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        imagenHover.SetActive(false);
        imagenNormal.SetActive(true);
    }
}