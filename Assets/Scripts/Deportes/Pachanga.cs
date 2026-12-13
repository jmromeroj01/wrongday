using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(180)]
public sealed class Pachanga : MonoBehaviour
{
    [SerializeField] GameObject modelo;
    [SerializeField] RuntimeAnimatorController controlador;
    CamaraPrimeraPersona jugador;
    Camera cam;
    Renderer estadio;
    CanchaBarrio cancha;
    PartidoBarrio partido;
    readonly AnimacionFutbolista[] actores = new AnimacionFutbolista[8];
    Vector3 posicion, foco;
    Quaternion rotacion;
    float campoVisual, acumulado;
    CursorLockMode bloqueo;
    bool cursor, cerca, eligiendo, estadioOculto;
    public static bool EnCurso { get; private set; }

    // Apuesta a que gana el barrio: cuanto más difícil el rival, más paga
    static readonly int[] Apuestas = { 0, 100, 500, 1000 };
    static readonly float[] Multiplicador = { 1.5f, 2.5f, 4f };
    int apuestaElegida, apuestaEnJuego, nivelPartido;

    void Start()
    {
        enabled = gameObject.scene.name == "MapaV1";
        if (!enabled) return;
        estadio = GetComponent<Renderer>();
        var limite = gameObject.AddComponent<BoxCollider>();
        limite.center = estadio.localBounds.center;
        limite.size = estadio.localBounds.size;
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (partido == null)
        {
            if (!jugador) jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
            cerca = jugador && jugador.isActiveAndEnabled && !EnCurso && !jugador.EnEscenaDirigida
                && !jugador.MovilEnUso && !jugador.InventarioEnUso && !PausaJuego.Activa
                && !IntroduccionCiudad.EnCinematica && !TransicionEscena.EnCurso && !ConduccionCiudad.AlVolante
                && Cursor.lockState == CursorLockMode.Locked && estadio.bounds.SqrDistance(jugador.transform.position) < 16;
            if (!cerca || k.escapeKey.wasPressedThisFrame) eligiendo = false;
            else if (k.fKey.wasPressedThisFrame) eligiendo = true;
            if (eligiendo)
            {
                if (k.bKey.wasPressedThisFrame) apuestaElegida = (apuestaElegida + 1) % Apuestas.Length;
                if (k.digit1Key.wasPressedThisFrame) Iniciar(0);
                else if (k.digit2Key.wasPressedThisFrame) Iniciar(1);
                else if (k.digit3Key.wasPressedThisFrame) Iniciar(2);
            }
            return;
        }
        if (k.escapeKey.wasPressedThisFrame || (partido.Final && k.enterKey.wasPressedThisFrame))
        {
            Salir();
            return;
        }
        Vector2 mov = new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),
            (k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)).normalized;
        var mouse = Mouse.current;
        Vector2 objetivo = new Vector2(18,0);
        if (mouse != null)
        {
            var r = cam.ScreenPointToRay(mouse.position.ReadValue());
            var plano = new Plane(Vector3.up, cancha.raiz.position);
            if (plano.Raycast(r,out float distancia))
            {
                var p = cancha.raiz.InverseTransformPoint(r.GetPoint(distancia));
                objetivo = new Vector2(p.x,p.z);
            }
        }
        int goles = partido.locales + partido.visitantes;
        bool terminado = partido.Final;
        if (!terminado)
        {
            if (k.tabKey.wasPressedThisFrame) partido.CambiarDefensor();
            if (k.spaceKey.wasPressedThisFrame) partido.Regate(mov,objetivo);
            if (k.eKey.wasPressedThisFrame) partido.Pasar(objetivo);
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame) partido.Tirar(objetivo);
            acumulado += Mathf.Min(.15f,Time.deltaTime);
            const float paso = 1f/60;
            while (acumulado >= paso)
            {
                partido.Avanzar(paso,mov,k.leftShiftKey.isPressed,mouse != null && mouse.leftButton.isPressed);
                acumulado -= paso;
            }
        }
        if (partido.sonido > 0) { cancha.Toque(partido.sonido); partido.sonido = 0; }
        if (partido.locales + partido.visitantes > goles) cancha.Celebrar();
        if (!terminado && partido.Final)
        {
            cancha.Silbar();
            CobrarApuesta();
            Progreso.Instancia.AvanzarTiempo(12 * 60);
        }
        for (int i=0;i<actores.Length;i++) actores[i].Mover(partido.equipo[i],Time.deltaTime);
        cancha.balon.localPosition = new Vector3(partido.balon.x,partido.altura,partido.balon.y);
        cancha.balon.Rotate(Vector3.Cross(Vector3.up,new Vector3(partido.velocidadBalon.x,0,partido.velocidadBalon.y))*Time.deltaTime*180);
        var cap = partido.equipo[partido.Seleccionado].punto;
        cancha.marca.localPosition = new Vector3(cap.x,.05f,cap.y);
        cancha.AnimarPublico(Time.time,partido.aplauso);
        var centro = Vector2.Lerp(cap,partido.balon,.6f);
        foco = Vector3.Lerp(foco,new Vector3(centro.x*.7f,0,centro.y*.45f),1-Mathf.Exp(-5*Time.deltaTime));
    }

    void Iniciar(int nivel)
    {
        cam = jugador.cameraHolder.GetComponentInChildren<Camera>();
        if (!cam || !modelo || !controlador) return;
        posicion = cam.transform.localPosition;
        rotacion = cam.transform.localRotation;
        campoVisual = cam.fieldOfView;
        bloqueo = Cursor.lockState;
        cursor = Cursor.visible;
        eligiendo = false;
        // La apuesta se paga al empezar; si no tienes efectivo, se juega sin apostar
        apuestaEnJuego = Apuestas[apuestaElegida];
        nivelPartido = nivel;
        if (apuestaEnJuego > 0 && !Progreso.Instancia.IntentarPagar(apuestaEnJuego, "Apuesta en la pachanga"))
        {
            GestorDialogo.Instancia.Aviso("No tienes " + apuestaEnJuego + " € en efectivo: se juega sin apostar");
            apuestaEnJuego = 0;
        }
        partido = new PartidoBarrio(nivel);
        EnCurso = true;
        cerca = false;
        try
        {
            jugador.FijarEscenaDirigida(true);
            jugador.SetCursor(false);
            estadioOculto = estadio.forceRenderingOff;
            cancha = new CanchaBarrio(transform);
            estadio.forceRenderingOff = true;
            for (int i=0;i<actores.Length;i++)
            {
                var camiseta = i==0?cancha.oro:i==4?cancha.verde:i<4?cancha.azul:cancha.coral;
                actores[i] = new AnimacionFutbolista(modelo,controlador,cancha.raiz,camiseta,i+1);
                actores[i].Mover(partido.equipo[i],0);
            }
            foco = Vector3.zero;
            acumulado = 0;
            cam.fieldOfView = 65;
            cancha.Silbar();
        }
        catch (System.Exception error) { Salir(); Debug.LogException(error,this); }
    }

    void LateUpdate()
    {
        if (partido == null) return;
        for (int i=0;i<actores.Length;i++) actores[i].Posar(partido.equipo[i]);
        var destino = cancha.raiz.TransformPoint(foco);
        var vista = cancha.raiz.TransformPoint(foco+new Vector3(0,20,-13));
        cam.transform.SetPositionAndRotation(vista,Quaternion.LookRotation(destino-vista));
    }

    void CobrarApuesta()
    {
        if (apuestaEnJuego <= 0) return;
        if (partido.locales > partido.visitantes)
        {
            int premio = Mathf.RoundToInt(apuestaEnJuego * Multiplicador[nivelPartido]);
            Progreso.Instancia.RegistrarIngreso(premio, "Apuesta ganada en la pachanga");
            Progreso.Instancia.SumarContador("apuestas_ganadas", 1);
            partido.aviso = "¡Apuesta ganada! +" + premio + " €";
        }
        else if (partido.locales == partido.visitantes)
        {
            Progreso.Instancia.RegistrarIngreso(apuestaEnJuego, "Apuesta devuelta (empate)");
            partido.aviso = "Empate: te devuelven la apuesta";
        }
        else partido.aviso = "Pierdes la apuesta de " + apuestaEnJuego + " €";
        apuestaEnJuego = 0;
    }

    void OnDisable() { if (partido != null) Salir(); }
    void Salir()
    {
        partido = null;
        if (cancha != null) estadio.forceRenderingOff = estadioOculto;
        cancha?.Dispose();
        cancha = null;
        EnCurso = false;
        if (jugador) { jugador.FijarEscenaDirigida(false); jugador.SetCursor(bloqueo==CursorLockMode.Locked); }
        if (cam) { cam.transform.SetLocalPositionAndRotation(posicion,rotacion); cam.fieldOfView = campoVisual; }
        Cursor.lockState = bloqueo;
        Cursor.visible = cursor;
    }

    void OnGUI()
    {
        if (eligiendo)
        {
            string apuesta = "Sin apuesta";
            if (Apuestas[apuestaElegida] > 0) apuesta = "Apuestas " + Apuestas[apuestaElegida] + " € a que gana el barrio (paga x1,5 · x2,5 · x4)";
            GUI.Box(new Rect(Screen.width/2-260,Screen.height-110,520,68),"Elige dificultad · El partido consume medio día\n1 Fácil      2 Difícil      3 Experto      Esc cancelar\nB · " + apuesta);
        }
        else if (cerca) GUI.Box(new Rect(Screen.width/2-125,Screen.height-90,250,32),"F   ·   Jugar una pachanga 4 contra 4");
        if (partido == null) return;
        int segundos = Mathf.CeilToInt(partido.tiempo);
        GUI.Box(new Rect(Screen.width/2-165,18,330,48),
            $"BARRIO   {partido.locales}   —   {partido.visitantes}   VISITANTES\n{segundos/60}:{segundos%60:00}");
        if (partido.Final)
        {
            string texto = "Final del partido   ·   Intro para volver";
            if (!string.IsNullOrEmpty(partido.aviso) && partido.aviso.Contains("puesta")) texto = partido.aviso + "\nIntro para volver";
            GUI.Box(new Rect(Screen.width/2-200,80,400,48),texto);
        }
        else if (partido.reposo>0) GUI.Box(new Rect(Screen.width/2-180,80,360,32),partido.aviso);
        GUI.Box(new Rect(0,Screen.height-55,Screen.width,55),
            $"WASD mover   ·   Mayús correr   ·   Espacio regate / entrada   ·   E pasar   ·   Tab cambiar defensa   ·   Esc salir\nApunta con el ratón y mantén el clic para cargar el tiro   ·   Potencia {partido.carga:P0}");
    }
}
