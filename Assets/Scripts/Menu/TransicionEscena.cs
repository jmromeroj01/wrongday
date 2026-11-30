using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TransicionEscena : MonoBehaviour
{
    public const string Menu = "Assets/Scenes/MenuPrincipal.unity";
    public const string Partida = "Assets/Scenes/MapaV1.unity";
    const float Entrada = .3f, Viaje = 2.8f, Salida = .65f;
    static TransicionEscena instancia;
    public static bool EnCurso => instancia != null;

    CanvasGroup fundido;
    RectTransform coche, progreso;
    readonly RawImage[] marcas = new RawImage[9];
    readonly RectTransform[] ejes = new RectTransform[2];
    const float AnchoBarra = 240f;
    const float SeparacionMarcas = 32f;

    public static bool Disponible(string ruta)
    {
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(ruta) != null;
#else
        return SceneUtility.GetBuildIndexByScenePath(ruta) >= 0;
#endif
    }

    public static bool Cargar(string ruta, bool nuevaPartida = false)
    {
        if (EnCurso || !Disponible(ruta)) return false;
        var objeto = new GameObject("Transición de carretera");
        instancia = objeto.AddComponent<TransicionEscena>();
        DontDestroyOnLoad(objeto);
        instancia.StartCoroutine(instancia.Viajar(ruta,nuevaPartida));
        return true;
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    IEnumerator Viajar(string ruta,bool nuevaPartida)
    {
        CrearPantalla();
        fundido.alpha = 0f;
        float inicio = Time.unscaledTime;
        while (Time.unscaledTime - inicio < Entrada)
        {
            float t = Time.unscaledTime - inicio;
            fundido.alpha = Mathf.SmoothStep(0f, 1f, t / Entrada);
            Animar(t, 0f);
            yield return null;
        }
        fundido.alpha = 1f;
        if(ruta==Partida)
        {
            bool nueva=nuevaPartida || (PlayerPrefs.GetInt(IntroduccionCiudad.ReiniciarAlJugar)==1
                && !Progreso.PruebaDesenlacePendiente);
            if(nueva)
            {
                if (!Progreso.Instancia.BorrarCampañaGuardada())
                {
                    Destroy(gameObject);
                    yield break;
                }
                PlayerPrefs.DeleteKey(IntroduccionCiudad.ReiniciarAlJugar);
                PlayerPrefs.DeleteKey(IntroduccionCiudad.IntroVista);
                PlayerPrefs.Save();
            }
            else Progreso.Instancia.ReanudarJornada();
            InventarioJugador.RecuperarJornada(nueva);
            Movil.RecuperarJornada(nueva);
        }

#if UNITY_EDITOR
        var carga = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ruta,
            new LoadSceneParameters(LoadSceneMode.Single));
#else
        var carga = SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(ruta), LoadSceneMode.Single);
#endif
        if (carga != null)
        {
            carga.allowSceneActivation = false;
            while (carga.progress < .9f || Time.unscaledTime - inicio < Viaje)
            {
                float t = Time.unscaledTime - inicio;
                Animar(t, Mathf.Min(.97f, Mathf.Min(t / Viaje, carga.progress / .9f)));
                yield return null;
            }
            Animar(Time.unscaledTime - inicio, 1f);
            carga.allowSceneActivation = true;
            yield return carga;
        }

        float llegada = Time.unscaledTime;
        while (Time.unscaledTime - llegada < Salida)
        {
            float t = Time.unscaledTime - llegada;
            fundido.alpha = Mathf.SmoothStep(1f, 0f, t / Salida);
            Animar(Time.unscaledTime - inicio, 1f);
            yield return null;
        }
        fundido.alpha = 0f;
        Destroy(gameObject);
    }

    void CrearPantalla()
    {
        var interfaz = new GameObject("Pantalla de carga", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasGroup), typeof(GraphicRaycaster), typeof(CanvasScaler));
        interfaz.transform.SetParent(transform, false);
        var canvas = interfaz.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var escalador = interfaz.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1280f, 720f);
        escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        fundido = interfaz.GetComponent<CanvasGroup>();
        RectTransform pantalla = (RectTransform)interfaz.transform;
        Imagen("Fondo", pantalla, new Rect(0, 0, 1, 1), Color.black).raycastTarget = true;

        Texto(pantalla);
        Colocar(Imagen("Pista de progreso", pantalla, Rect.zero, new Color(.19f, .19f, .19f)).rectTransform,
            new Vector2(0, 39f), new Vector2(AnchoBarra, 2f));
        progreso = Imagen("Progreso de carga", pantalla, Rect.zero, Color.white).rectTransform;
        progreso.pivot = new Vector2(0f, .5f);
        Colocar(progreso, new Vector2(-AnchoBarra / 2f, 39f), new Vector2(0, 2f));

        for (int i = 0; i < marcas.Length; i++)
            marcas[i] = Imagen("Marca del carril", pantalla, Rect.zero, Color.white);
        coche = Imagen("Coche de perfil", pantalla, Rect.zero, Color.white,
            Resources.Load<Texture2D>("Menu/Coche")).rectTransform;
        for (int i = 0; i < ejes.Length; i++)
        {
            ejes[i] = Imagen("Eje de rueda", coche, Rect.zero, Color.white).rectTransform;
            ejes[i].anchorMin = ejes[i].anchorMax = new Vector2(i == 0 ? 102 / 420f : 326 / 420f, 41 / 156f);
            ejes[i].sizeDelta = new Vector2(7f, 1.4f);
        }
    }

    void Animar(float t, float avance)
    {
        // La entrada recorre la pantalla y el asfalto deslizante mantiene el movimiento al llegar al centro.
        float entradaCoche = Mathf.SmoothStep(0f, 1f, t / 1.08f);
        float x = Mathf.Lerp(-((RectTransform)coche.parent).rect.width / 2f - 90f, 0f, entradaCoche);
        float suspension = Mathf.Sin(t * 22f) * .65f;
        Colocar(coche, new Vector2(x, -23f + suspension), new Vector2(168f, 62.4f));
        foreach (var eje in ejes) eje.localRotation = Quaternion.Euler(0, 0, -t * 880f);

        for (int i = 0; i < marcas.Length; i++)
        {
            float marca = i * SeparacionMarcas - Mathf.Repeat(t * 157f, SeparacionMarcas) - 112f;
            float intensidad = Mathf.InverseLerp(112f, 52f, Mathf.Abs(marca));
            marcas[i].color = new Color(1f, 1f, 1f, .34f * intensidad);
            Colocar(marcas[i].rectTransform, new Vector2(marca, -54f), new Vector2(15f, 1.5f));
        }
        progreso.sizeDelta = new Vector2(avance * AnchoBarra, 2f);
    }

    static void Colocar(RectTransform elemento, Vector2 centro, Vector2 tamaño)
    {
        elemento.anchorMin = elemento.anchorMax = new Vector2(.5f, .5f);
        elemento.anchoredPosition = centro;
        elemento.sizeDelta = tamaño;
    }

    static RawImage Imagen(string nombre, RectTransform padre, Rect rect, Color color, Texture textura = null)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(RawImage));
        objeto.transform.SetParent(padre, false);
        var imagen = objeto.GetComponent<RawImage>();
        imagen.texture = textura != null ? textura : Texture2D.whiteTexture;
        imagen.color = color;
        imagen.raycastTarget = false;
        Anclar(imagen.rectTransform, rect);
        return imagen;
    }

    static void Texto(RectTransform padre)
    {
        var objeto = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        objeto.transform.SetParent(padre, false);
        var texto = objeto.GetComponent<Text>();
        texto.font = Resources.Load<Font>("Movil/Roboto-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.text = "CARGANDO";
        texto.alignment = TextAnchor.MiddleCenter;
        texto.color = Color.white;
        texto.fontSize = 22;
        texto.raycastTarget = false;
        Colocar(texto.rectTransform, new Vector2(0, 69f), new Vector2(240f, 38f));
    }

    static void Anclar(RectTransform elemento, Rect rect)
    {
        elemento.anchorMin = rect.min;
        elemento.anchorMax = rect.max;
        elemento.offsetMin = elemento.offsetMax = Vector2.zero;
    }
}
