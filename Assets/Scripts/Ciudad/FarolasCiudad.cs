using System.Collections.Generic;
using UnityEngine;

// Enciende y apaga las farolas de la ciudad según la hora del juego.
//
// Todas las farolas del mapa usan el mismo modelo ("Props_Street Light": poste en el origen y brazo hacia +X
// con la lámpara a 2 m del poste y 6,2 m de altura). Al empezar se buscan una sola vez y a cada una se le añade:
//  - una bombilla que brilla (material emisivo, se ve desde lejos),
//  - una luz Spot que apunta al suelo (solo se activa en las farolas cercanas al jugador, para no perder FPS).
//
// Horario: apagadas de 7:00 a 18:00, se van encendiendo de 18:00 a 20:00, encendidas toda la noche
// y se apagan poco a poco de 6:00 a 7:00. Cada farola tiene un pequeño retraso propio para que no
// se enciendan todas a la vez.
public class FarolasCiudad : MonoBehaviour
{
    [Header("Modelo de farola")]
    [SerializeField] string mallaFarola = "Props_Street Light";
    [SerializeField] Vector3 posicionLampara = new Vector3(2.0f, 6.1f, 0f);

    [Header("Luz")]
    [SerializeField] Color colorCalido = new Color(1f, .78f, .5f);
    [SerializeField] Color colorNeutro = new Color(.95f, .93f, .86f);
    [SerializeField] float intensidad = 70f;
    [SerializeField] float alcance = 20f;
    [SerializeField] float apertura = 115f;

    [Header("Rendimiento")]
    [SerializeField] float distanciaLuces = 70f;   // más lejos solo se ve la bombilla
    [SerializeField] int lucesMaximas = 40;
    [SerializeField] int lucesConSombra = 3;      // solo las más cercanas proyectan sombras
    [SerializeField] float cadaCuanto = .4f;

    // Hora fija para probar desde el editor (-1 = usar la hora del juego)
    public static float horaDePrueba = -1f;

    class Farola
    {
        public Transform poste;
        public Light luz;
        public float retraso;     // en horas
        public float encendido;   // 0 apagada, 1 encendida
        public float distancia;
    }

    readonly List<Farola> farolas = new List<Farola>();
    Material bombilla;
    float espera;
    Transform camaraJugador;

    void Start()
    {
        bombilla = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        bombilla.name = "Bombilla de farola";
        bombilla.EnableKeyword("_EMISSION");
        bombilla.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

        // Se buscan las farolas una única vez
        foreach (MeshFilter malla in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (malla.sharedMesh == null || malla.sharedMesh.name != mallaFarola) continue;
            farolas.Add(PrepararFarola(malla.transform));
        }
        Actualizar(true);
    }

    Farola PrepararFarola(Transform poste)
    {
        Farola f = new Farola();
        f.poste = poste;
        f.retraso = Random.Range(0f, .5f);

        // Bombilla: un disco brillante justo debajo de la pantalla de la lámpara
        GameObject disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disco.name = "Bombilla";
        Destroy(disco.GetComponent<Collider>());
        disco.transform.SetParent(poste, false);
        disco.transform.localPosition = posicionLampara + Vector3.down * .04f;
        disco.transform.localScale = new Vector3(.42f, .015f, .3f);
        disco.GetComponent<Renderer>().sharedMaterial = bombilla;
        disco.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Luz hacia el suelo
        GameObject objetoLuz = new GameObject("Luz de farola");
        objetoLuz.transform.SetParent(poste, false);
        objetoLuz.transform.localPosition = posicionLampara + Vector3.down * .15f;
        objetoLuz.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        f.luz = objetoLuz.AddComponent<Light>();
        f.luz.type = LightType.Spot;
        f.luz.spotAngle = apertura;
        f.luz.innerSpotAngle = apertura * .45f;
        f.luz.range = alcance;
        f.luz.intensity = 0f;
        f.luz.shadows = LightShadows.None;
        f.luz.shadowStrength = .7f;
        // Zonas comerciales e industriales con luz más blanca; el resto, cálida
        string zona = poste.parent != null ? poste.parent.name.ToLower() : "";
        if (zona.Contains("comercial") || zona.Contains("industrial") || zona.Contains("aparcamiento")) f.luz.color = colorNeutro;
        else f.luz.color = colorCalido;
        f.luz.enabled = false;
        return f;
    }

    void Update()
    {
        espera -= Time.unscaledDeltaTime;
        if (espera > 0f) return;
        espera = cadaCuanto;
        Actualizar(false);
    }

    // Cuánto debe estar encendida una farola a una hora dada (0..1)
    public static float EncendidoA(float hora)
    {
        if (hora >= 20f || hora < 6f) return 1f;
        if (hora >= 18f) return Mathf.SmoothStep(0f, 1f, (hora - 18f) / 2f);
        if (hora < 7f) return 1f - Mathf.SmoothStep(0f, 1f, hora - 6f);
        return 0f;
    }

    void Actualizar(bool alEmpezar)
    {
        float hora = horaDePrueba;
        if (hora < 0f)
        {
            if (!Progreso.Existe) return;
            hora = Progreso.Instancia.HoraSolar;
        }
        Camera camara = Camera.main;
        if (camara != null) camaraJugador = camara.transform;
        Vector3 centro = camaraJugador != null ? camaraJugador.position : transform.position;

        // Brillo de las bombillas (igual para todas: así se comparte un único material)
        float general = EncendidoA(hora);
        bombilla.SetColor("_BaseColor", Color.Lerp(new Color(.35f, .33f, .3f), new Color(1f, .9f, .7f), general));
        bombilla.SetColor("_EmissionColor", new Color(1f, .78f, .45f) * (general * 1.8f));

        // Cada farola con su pequeño retraso; las luces reales solo en las más cercanas
        for (int i = 0; i < farolas.Count; i++)
        {
            Farola f = farolas[i];
            if (f.poste == null) continue;
            f.encendido = EncendidoA(Mathf.Repeat(hora - f.retraso, 24f));
            f.distancia = Vector3.Distance(centro, f.poste.position);
        }
        int encendidas = 0, conSombra = 0;
        // Recorremos de más cerca a más lejos buscando el mínimo cada vez (sencillo y suficiente para ~250 farolas)
        List<Farola> pendientes = new List<Farola>(farolas);
        while (pendientes.Count > 0)
        {
            int cercana = 0;
            for (int i = 1; i < pendientes.Count; i++)
                if (pendientes[i].distancia < pendientes[cercana].distancia) cercana = i;
            Farola f = pendientes[cercana];
            pendientes.RemoveAt(cercana);
            if (f.luz == null) continue;
            bool activa = f.encendido > .01f && f.distancia < distanciaLuces && encendidas < lucesMaximas;
            f.luz.enabled = activa;
            if (!activa) continue;
            encendidas++;
            // Se apaga suavemente al alejarse, para que no se note el corte
            float lejania = Mathf.Clamp01((distanciaLuces - f.distancia) / 15f);
            f.luz.intensity = intensidad * f.encendido * lejania;
            if (conSombra < lucesConSombra && f.distancia < 30f)
            {
                f.luz.shadows = LightShadows.Soft;
                conSombra++;
            }
            else f.luz.shadows = LightShadows.None;
        }
    }

    void OnDestroy()
    {
        if (bombilla != null) Destroy(bombilla);
    }
}
