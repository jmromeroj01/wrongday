using UnityEngine;
using UnityEngine.UI;

// Este script va en el objeto Player.
// Crea solo un Canvas con un punto en el centro de la pantalla. No hay que montar nada en la escena.
public class MiraPantalla : MonoBehaviour
{
    [Header("Aspecto")]
    public float tamano = 6f;                 // Tamaño del punto (para pantalla de 1080p)
    public float grosorBorde = 1.5f;          // Grosor del borde oscuro que lo rodea
    public Color colorMira = new Color(1f, 1f, 1f, 0.9f);
    public Color colorBorde = new Color(0f, 0f, 0f, 0.5f);

    [Header("Comportamiento")]
    public bool ocultarConCursorLibre = true; // Se oculta cuando hay un menú abierto (cursor visible)
    public float crecerAlInteractuar = 1.8f;  // Cuánto crece cuando estás cerca de un NPC
    public float velocidadAnimacion = 10f;    // Lo rápido que aparece, desaparece y crece
    public int ordenCanvas = -100;            // Más bajo = más al fondo. Tus menús deben tener un número más alto

    GameObject canvasObj;
    CanvasGroup grupo;
    RectTransform contenedor;
    CamaraDialogo dialogo;                    // Para saber si estamos hablando con un NPC (puede ser null)
    CamaraPrimeraPersona jugador;

    void Start()
    {
        dialogo = GetComponent<CamaraDialogo>();
        jugador = GetComponent<CamaraPrimeraPersona>();
        CrearMira();
    }

    void Update()
    {
        // 1. ¿Se tiene que ver la mira?
        bool mostrar = jugador == null || (!jugador.MovilEnUso && !jugador.InventarioEnUso);

        if (ocultarConCursorLibre && Cursor.lockState != CursorLockMode.Locked)
        {
            mostrar = false;                  // Hay un menú abierto (inventario, pausa...)
        }

        if (IntroduccionCiudad.EnCinematica || CasinoClandestino.Jugando)
        {
            mostrar = false;                  // En las cinemáticas y sentado en el casino no se ve la mira
        }

        if (Time.timeScale <= 0f)
        {
            mostrar = false;                  // El juego está en pausa
        }

        if (dialogo != null && dialogo.EnDialogo)
        {
            mostrar = false;                  // Estamos hablando con un NPC
        }

        float alfaObjetivo = 0f;
        if (mostrar)
        {
            alfaObjetivo = 1f;
        }

        // Aparece y desaparece poco a poco (Unscaled = funciona aunque el juego esté en pausa)
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, alfaObjetivo, velocidadAnimacion * Time.unscaledDeltaTime);

        // 2. Crece un poco cuando puedes interactuar con un NPC
        float escalaObjetivo = 1f;
        if (dialogo != null && dialogo.PuedeInteractuar)
        {
            escalaObjetivo = crecerAlInteractuar;
        }

        float escala = Mathf.Lerp(contenedor.localScale.x, escalaObjetivo, velocidadAnimacion * Time.unscaledDeltaTime);
        contenedor.localScale = new Vector3(escala, escala, 1f);
    }

    // ---------- CREAR LA MIRA ----------
    void CrearMira()
    {
        // Canvas que cubre la pantalla, con un orden bajo para que los menús queden por encima
        canvasObj = new GameObject("MiraCanvas");

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordenCanvas;

        CanvasScaler escalador = canvasObj.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        grupo = canvasObj.AddComponent<CanvasGroup>();
        grupo.interactable = false;
        grupo.blocksRaycasts = false;         // Que nunca bloquee los clics de los menús

        // Contenedor en el centro (es el que crece al interactuar)
        GameObject objContenedor = new GameObject("Mira", typeof(RectTransform));
        objContenedor.transform.SetParent(canvasObj.transform, false);

        contenedor = objContenedor.GetComponent<RectTransform>();
        contenedor.anchorMin = new Vector2(0.5f, 0.5f);
        contenedor.anchorMax = new Vector2(0.5f, 0.5f);
        contenedor.anchoredPosition = Vector2.zero;
        contenedor.sizeDelta = Vector2.zero;

        // Dos círculos: uno oscuro más grande (borde) y encima el blanco
        Sprite circulo = CrearSpriteCirculo(64);

        CrearImagen("Borde", contenedor, circulo, tamano + grosorBorde * 2f, colorBorde);
        CrearImagen("Punto", contenedor, circulo, tamano, colorMira);
    }

    void CrearImagen(string nombre, Transform padre, Sprite sprite, float lado, Color color)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(padre, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(lado, lado);

        Image imagen = obj.GetComponent<Image>();
        imagen.sprite = sprite;
        imagen.color = color;
        imagen.raycastTarget = false;
    }

    // Dibuja un círculo blanco con el borde suave y lo convierte en sprite
    Sprite CrearSpriteCirculo(int tam)
    {
        Texture2D textura = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        textura.filterMode = FilterMode.Bilinear;
        textura.wrapMode = TextureWrapMode.Clamp;

        float radio = tam / 2f - 1f;
        Vector2 centro = new Vector2(tam / 2f, tam / 2f);

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float distancia = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro);
                float alfa = Mathf.Clamp01(radio - distancia + 0.5f);
                textura.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
            }
        }

        textura.Apply();
        return Sprite.Create(textura, new Rect(0f, 0f, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }

    void OnDestroy()
    {
        if (canvasObj != null)
        {
            Destroy(canvasObj);
        }
    }
}
