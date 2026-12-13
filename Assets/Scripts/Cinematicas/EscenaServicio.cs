using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(120)]
public sealed class EscenaServicio : MonoBehaviour
{
    public enum Lugar { Hospital, Comisaria, Archivo }
    public static bool EnCurso { get; private set; }

    static readonly string[][] Subtitulos =
    {
        new[] { "Recepción · Hospital municipal", "Deja que te tome el pulso. Respira con calma.", "El control ha terminado. Tómate un momento antes de salir." },
        new[] { "Comisaría · Atención al ciudadano", "Aquí tienes el número de registro de tu visita.", "Puedes volver al mostrador si necesitas otra copia." },
        new[] { "Banco Central · Mesa de archivo", "En la carpeta hay una ficha separada del resto.", "Me llevo la ficha. El resto se queda en su sitio." }
    };

    // Si robaste la copia del expediente en la caja fuerte de la mansión, aquí encuentras el original
    static readonly string[] SubtitulosArchivoConCopia =
    {
        "Banco Central · Mesa de archivo", "27-B. Igual que la copia de la caja fuerte del presidente.",
        "Ahora tengo el original. Ya no es su palabra contra la mía."
    };

    string Subtitulo(int indice)
    {
        if (lugar == Lugar.Archivo && Progreso.Instancia != null && Progreso.Instancia.Flag("prueba_caja_fuerte"))
            return SubtitulosArchivoConCopia[indice];
        return Subtitulos[(int)lugar][indice];
    }

    CamaraPrimeraPersona jugador;
    Camera ojos;
    Transform utileria, portada, ficha;
    Vector3 vistaLocal, centro, frente, lado, inicio;
    Quaternion giroLocal, giroInicio;
    float campo, comienzo;
    int paso;
    Lugar lugar;
    Action terminar;
    Func<bool> vigente;
    Material carton, papel, tinta, acento;
    AudioSource audioEscena;
    AudioClip golpe;
    GUIStyle texto;
    bool activa, enMano;
    EscenaTerminal.Brazo brazo;
    readonly RaycastHit[] impactos = new RaycastHit[16];

    public bool Reproducir(CamaraPrimeraPersona control, Camera camara, Vector3 punto, Lugar sitio,
        Action alTerminar, Func<bool> sigueVigente = null)
    {
        if (IntroduccionCiudad.EnCinematica || !isActiveAndEnabled || control == null || camara == null)
            return false;
        frente = Vector3.ProjectOnPlane(camara.transform.position - punto, Vector3.up).normalized;
        if (frente.sqrMagnitude < .5f) return false;
        jugador = control;
        brazo = control.animator != null && control.animator.isHuman
            ? new EscenaTerminal.Brazo(control.animator, sitio == Lugar.Hospital) : null;
        ojos = camara;
        centro = punto;
        lado = Vector3.Cross(Vector3.up, frente);
        lugar = sitio;
        terminar = alTerminar;
        vigente = sigueVigente;
        paso = 0;
        jugador.FijarEscenaDirigida(true);
        vistaLocal = ojos.transform.localPosition;
        giroLocal = ojos.transform.localRotation;
        inicio = ojos.transform.position;
        giroInicio = ojos.transform.rotation;
        campo = ojos.fieldOfView;
        ConstruirUtileria();
        comienzo = Time.unscaledTime;
        activa = EnCurso = true;
        return true;
    }

    void ConstruirUtileria()
    {
        utileria = new GameObject("Utilería de " + lugar).transform;
        utileria.SetParent(transform);
        utileria.SetPositionAndRotation(centro, Quaternion.LookRotation(frente));
        // Material base desde Resources (con Shader.Find, en la build salía rosa)
        Material baseLit = Resources.Load<Material>("Locales/BaseLit");
        carton = new Material(baseLit) { color = new Color(.37f, .21f, .12f) };
        papel = new Material(baseLit) { color = new Color(.92f, .86f, .71f) };
        tinta = new Material(baseLit) { color = new Color(.12f, .17f, .20f) };
        acento = new Material(baseLit) { color = lugar == Lugar.Hospital ? new Color(.15f, .53f, .48f) : new Color(.64f, .23f, .13f) };
        enMano = false;
        if (lugar == Lugar.Hospital)
        {
            Pieza(utileria, "Monitor", new(-.08f,.088f,-.075f), new(.28f,.176f,.085f), tinta);
            portada = Pieza(utileria, "Pantalla", new(-.08f,.102f,-.029f), new(.242f,.105f,.008f), acento);
            Pieza(utileria, "Bandeja", new(.14f,.013f,.05f), new(.25f,.026f,.18f), tinta);
            ficha = Pieza(utileria, "Pinza de pulso", new(.12f,.047f,.06f), new(.075f,.043f,.099f), papel);
            Pieza(ficha, "Indicador de lectura", new(0,.55f,0), new(.52f,.10f,.46f), acento);
        }
        else if (ConstruirCarpetaModelada())
        {
            // Carpeta, tapa y ficha modeladas en Blender (WrongDay/Blender/ModelarCinematicas.py)
        }
        else
        {
            Pieza(utileria, "Cubierta inferior", new(0,.01f,0), new(.35f,.020f,.263f), carton);
            for (int i = 0; i < 5; i++)
                Pieza(utileria, "Hoja " + i, new(.003f * i,.023f + .004f * i,0), new(.29f,.003f,.23f), papel)
                    .localRotation = Quaternion.Euler(0, i * 1.1f, 0);
            portada = new GameObject("Bisagra").transform;
            portada.SetParent(utileria, false);
            portada.localPosition = new(-.177f,.049f,0);
            Pieza(portada, "Cubierta superior", new(.172f,0,0), new(.35f,.012f,.263f), carton);
            Pieza(portada, "Etiqueta", new(.20f,.0075f,.016f), new(.17f,.003f,.08f), papel);
            ficha = new GameObject(lugar == Lugar.Archivo ? "Ficha de archivo" : "Resguardo").transform;
            ficha.SetParent(utileria, false);
            ficha.localPosition = new(.043f,.047f,.002f);
            Pieza(ficha, "Tarjeta", Vector3.zero, new(.175f,.008f,.12f), papel);
            Pieza(ficha, "Sello", new(.05f,.005f,.028f), new(.033f,.002f,.029f), acento);
            for (int i = 0; i < 4; i++)
                Pieza(ficha, "Línea", new(-.022f,.0048f,-.037f + i * .018f), new(.092f - i * .008f,.002f,.003f), tinta);
        }
        audioEscena = utileria.gameObject.AddComponent<AudioSource>();
        audioEscena.spatialBlend = .75f;
        golpe = AudioClip.Create("Pulso de escena", 2200, 1, 24000, false);
        var datos = new float[2200];
        for (int i = 0; i < datos.Length; i++)
            datos[i] = Mathf.Sin(i * .21f) * Mathf.Exp(-i / 310f) * .18f;
        golpe.SetData(datos, 0);
    }

    // Carga un modelo de Resources/Cinematicas/Utileria y lo coloca. Devuelve null si no existe.
    static Transform Modelo(Transform padre, string nombre, Vector3 pos)
    {
        GameObject prefab = Resources.Load<GameObject>("Cinematicas/Utileria/" + nombre);
        if (prefab == null) return null;
        GameObject copia = Instantiate(prefab, padre);
        copia.name = nombre;
        copia.transform.localPosition = pos;
        copia.transform.localRotation = Quaternion.identity;
        foreach (Collider c in copia.GetComponentsInChildren<Collider>()) c.enabled = false;
        return copia.transform;
    }

    bool ConstruirCarpetaModelada()
    {
        Transform baseCarpeta = Modelo(utileria, "CarpetaBase", Vector3.zero);
        if (baseCarpeta == null) return false;
        // La tapa gira sobre su bisagra (el origen del modelo está en el borde izquierdo)
        portada = new GameObject("Bisagra").transform;
        portada.SetParent(utileria, false);
        portada.localPosition = new Vector3(-.175f, .03f, 0);
        Modelo(portada, "CarpetaTapa", Vector3.zero);
        // La ficha es un objeto de verdad: empieza sobre las hojas, pasa a la mano y acaba guardada
        ficha = new GameObject(lugar == Lugar.Archivo ? "Ficha de archivo" : "Resguardo").transform;
        ficha.SetParent(utileria, false);
        ficha.localPosition = new Vector3(.043f, .027f, .002f);
        Modelo(ficha, "FichaArchivo", Vector3.zero);
        // Texto legible: es lo que el protagonista ha venido a buscar
        string contenido = lugar == Lugar.Archivo
            ? "EXPEDIENTE 27-B\nTitular: Salas Inversiones S.L.\nAutoriza: Presidencia"
            : "RESGUARDO DE VISITA\nRegistro n.º 4127";
        var texto = new GameObject("Texto de la ficha").transform;
        texto.SetParent(ficha, false);
        texto.localPosition = new Vector3(.075f, .0026f, -.036f);
        texto.localRotation = Quaternion.Euler(90, 180, 0);   // el modelo exportado tiene la cabecera en -Z
        var malla = texto.gameObject.AddComponent<TextMesh>();
        malla.text = contenido;
        malla.fontSize = 64;
        malla.characterSize = .0019f;
        malla.anchor = TextAnchor.UpperLeft;
        malla.color = new Color(.08f, .1f, .14f);
        return true;
    }

    static Transform Pieza(Transform padre, string nombre, Vector3 pos, Vector3 escala, Material material)
    {
        var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.GetComponent<Collider>().enabled = false;
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = pos;
        pieza.transform.localScale = escala;
        return pieza.transform;
    }

    void LateUpdate()
    {
        if (!activa) return;
        if (jugador == null || ojos == null || !jugador.isActiveAndEnabled || TransicionEscena.EnCurso
            || (vigente != null && !vigente()))
        {
            Finalizar(false);
            return;
        }
        float t = Time.unscaledTime - comienzo;
        if (t >= 8.5f || (t > .3f && Keyboard.current?.spaceKey.wasPressedThisFrame == true))
        {
            Finalizar(true);
            return;
        }
        int nuevo = t < 2.4f ? 0 : t < 5.6f ? 1 : 2;
        if (nuevo != paso)
        {
            audioEscena.pitch = lugar == Lugar.Hospital ? 1.35f : .67f;
            audioEscena.PlayOneShot(golpe);
            paso = nuevo;
        }
        if (lugar == Lugar.Hospital)
        {
            portada.localScale = new Vector3(.242f, .08f + Mathf.PingPong(t * .14f, .025f), .008f);
            ficha.localPosition = new Vector3(.12f,.047f,.06f + .028f * Suave(t, 2.4f, 4f));
        }
        else
        {
            portada.localRotation = Quaternion.Euler(0, 0, 165f * Suave(t, 1.35f, 3.35f));
            if (brazo == null || t < 4.6f)
            {
                // Sin brazo (o antes de cogerla): la ficha se levanta sola hacia la cámara
                if (brazo == null)
                {
                    ficha.localPosition = Vector3.Lerp(new(.043f,.047f,.002f), new(.12f,.19f,.21f), Suave(t, 4.4f, 7.2f));
                    ficha.localRotation = Quaternion.Euler(24f * Suave(t, 4.4f, 7.2f), 0, 0);
                }
            }
        }
        float peso = Suave(t, 0, 1.4f) * (1 - Suave(t, 7.45f, 8.5f));
        float detalle = Suave(t, 2.4f, 4.8f);
        Vector3 destino = centro + frente * Mathf.Lerp(1.02f,.62f,detalle) + Vector3.up * Mathf.Lerp(.48f,.39f,detalle)
            + lado * Mathf.Lerp(-.22f,.18f,Suave(t, 1f, 7.4f));
        Vector3 objetivo = centro + Vector3.up * (lugar == Lugar.Hospital ? .10f : .06f);
        Vector3 salida = destino - objetivo;
        float distancia = salida.magnitude;
        int cantidad = Physics.SphereCastNonAlloc(objetivo,.055f,salida.normalized,impactos,distancia,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for (int i = 0; i < cantidad; i++)
            if (!impactos[i].transform.IsChildOf(jugador.transform))
                distancia = Mathf.Min(distancia,Mathf.Max(.12f,impactos[i].distance-.07f));
        destino = objetivo + salida.normalized * distancia;
        ojos.transform.SetPositionAndRotation(Vector3.Lerp(inicio,destino,peso),
            Quaternion.Slerp(giroInicio,Quaternion.LookRotation(objetivo - destino),peso));
        ojos.fieldOfView = Mathf.Lerp(campo,48f,peso);
        if (brazo != null)
        {
            float gesto = Suave(t,1.8f,3.5f) * (1f-Suave(t,6.6f,7.5f));
            if (lugar == Lugar.Hospital || !enMano)
            {
                Vector3 objetivoMano = ficha.position + Vector3.up*.035f;
                brazo.Alcanzar(objetivoMano,lugar == Lugar.Hospital ? -lado : lado,gesto);
                if (lugar != Lugar.Hospital && t >= 4.6f)
                {
                    // La mano ya está encima: a partir de aquí la ficha va con ella
                    enMano = true;
                    audioEscena.pitch = 1.8f;
                    audioEscena.PlayOneShot(golpe, .5f);
                }
            }
            else
            {
                // La ficha sube de la carpeta hasta delante de la cámara (para leerla) y luego baja al bolsillo.
                // Se calcula respecto a la cámara para que siempre quede dentro del plano; la mano la acompaña.
                Vector3 enCarpeta = utileria.TransformPoint(new Vector3(.043f, .027f, .002f));
                Vector3 lectura = ojos.transform.position + ojos.transform.forward * .5f - ojos.transform.up * .02f;
                Vector3 bolsillo = ojos.transform.position + ojos.transform.forward * .25f - ojos.transform.up * .45f + ojos.transform.right * .2f;
                float subir = Suave(t, 4.6f, 5.5f);
                float guardar = Suave(t, 7.0f, 7.7f);
                ficha.position = Vector3.Lerp(Vector3.Lerp(enCarpeta, lectura, subir), bolsillo, guardar);
                Vector3 haciaCamara = ojos.transform.position - ficha.position;
                Vector3 arriba = Vector3.ProjectOnPlane(ojos.transform.up, haciaCamara).normalized;
                ficha.rotation = Quaternion.Slerp(ficha.rotation, Quaternion.LookRotation(arriba, haciaCamara) * Quaternion.Euler(0, -90, 0), .25f);
                brazo.Alcanzar(ficha.position, lado, 1f - guardar);
                if (t > 7.75f) ficha.gameObject.SetActive(false);   // ya está guardada
            }
        }
    }

    void Update() => brazo?.Restaurar();

    static float Suave(float t, float desde, float hasta) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(desde,hasta,t));

    void OnGUI()
    {
        if (!activa || Event.current.type != EventType.Repaint) return;
        float h = Screen.height, w = Screen.width;
        Color anterior = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0,0,w,h*.075f),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,h*.86f,w,h*.14f),Texture2D.whiteTexture);
        GUI.color = anterior;
        texto ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        texto.fontSize = Mathf.Clamp(Screen.height / 43,16,28);
        GUI.Label(new Rect(w*.12f,h*.865f,w*.76f,h*.09f),Subtitulo(paso),texto);
        GUI.Label(new Rect(w-120,h*.95f,116,h*.05f),"Espacio · Saltar");
    }

    void Finalizar(bool completar)
    {
        if (!activa) return;
        activa = EnCurso = false;
        brazo?.Restaurar();
        brazo = null;
        if (ojos != null)
        {
            ojos.transform.SetLocalPositionAndRotation(vistaLocal,giroLocal);
            ojos.fieldOfView = campo;
        }
        if (jugador != null) jugador.FijarEscenaDirigida(false);
        if (utileria != null)
        {
            utileria.gameObject.SetActive(false);
            Destroy(utileria.gameObject);
        }
        Destroy(carton);
        Destroy(papel);
        Destroy(tinta);
        Destroy(acento);
        Destroy(golpe);
        Action alTerminar = terminar;
        terminar = null;
        vigente = null;
        if (completar && lugar == Lugar.Archivo && Progreso.Instancia != null)
            Progreso.Instancia.PonerFlag("expediente_27b_original", true);   // el original del banco ya es tuyo
        if (completar) alTerminar?.Invoke();
    }

    void OnDisable() => Finalizar(false);
}
