using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(25)]
public sealed class InventarioJugador : MonoBehaviour
{
    [Serializable] sealed class Espacio { public string id; public int cantidad; }
    [Serializable] sealed class ObjetoSoltado { public string id, escena, clave; public int cantidad; public Vector3 posicion; }
    [Serializable] sealed class Datos
    {
        public List<Espacio> espacios = new();
        public List<string> recogidos = new();
        public List<ObjetoSoltado> soltados = new();
        public List<string> estrenados = new();
        public string equipo;
        public string rapido;
        public bool recienteMascara;
    }

    const int Capacidad = 20;
    const int EspacioMascara = Capacidad;
    const string IdPistola = "prop_pistola";
    static readonly HashSet<RecogibleInventario> recogibles = new();
    static InventarioJugador instancia;
    static string Ruta => Path.Combine(Application.persistentDataPath, "inventario.json");
    public static bool Ocupado => instancia != null && (instancia.abierto || instancia.gestoRecogida || instancia.guardando);
    public static bool TieneObjetoEnMano => instancia != null && instancia.objetoEnMano != null;
    public static bool TieneCategoria(CategoriaObjeto categoria) => instancia != null &&
        instancia.datos.espacios.Exists(e => e.cantidad > 0 && e.id != null
            && instancia.catalogo.TryGetValue(e.id, out var objeto) && objeto.categoria == categoria);

    public static string Comprar(ObjetoInventario objeto, int precio)
    {
        if (instancia == null || objeto == null) return "Producto no disponible";
        if (instancia.Disponible(objeto) < 1) return "Inventario lleno";
        if (!Progreso.Instancia.IntentarPagar(precio, "Compra: " + objeto.nombre))
            return "Efectivo insuficiente";
        instancia.Añadir(objeto, 1);
        Progreso.Instancia.Guardar();
        return objeto.nombre + " · comprado";
    }
    // La campaña te da una pistola antes de un tiroteo si no llevas ninguna
    public static bool DarPistolaSiFalta()
    {
        if (instancia == null) return false;
        if (TieneCategoria(CategoriaObjeto.Armas)) return true;
        if (!instancia.catalogo.TryGetValue("m1911_oscura", out var pistola)) return false;
        if (instancia.Disponible(pistola) < 1) return false;
        instancia.Añadir(pistola, 1);
        return true;
    }

#if UNITY_EDITOR
    public static bool PrepararEquipoPruebaBanco()
    {
        if (instancia == null) return false;
        var pistola = instancia.catalogo["m1911_oscura"];
        var mascara = instancia.catalogo["mascara_oso"];
        bool faltaPistola = !TieneCategoria(CategoriaObjeto.Armas);
        bool faltaMascara = !TieneCategoria(CategoriaObjeto.Mascaras);
        int huecos = instancia.datos.espacios.GetRange(0, Capacidad).FindAll(e => e.cantidad == 0).Count;
        if (huecos < (faltaPistola ? 1 : 0) + (faltaMascara ? 1 : 0)) return false;
        if (faltaPistola) instancia.Añadir(pistola, 1);
        if (faltaMascara) instancia.Añadir(mascara, 1);
        return true;
    }
#endif
    public static bool ParaMovil() => instancia == null || instancia.GuardarAntesDeMovil();

    readonly Dictionary<string, ObjetoInventario> catalogo = new();
    Datos datos = new();
    CamaraPrimeraPersona jugador;
    Animator animador;
    Camera camaraInteraccion;
    PoseMovil pose;
    GameObject objetoEnMano;
    RecogibleInventario recogiendo;
    Transform mano;
    bool abierto, guardarPendiente, guardando, gestoRecogida;
    float avanceUi, tiempoGesto, tiempoEquipo;
    float tiempoAcercamiento;
    int seleccionado = -1, arrastrado = -1, filtro = -1;
    string aviso;
    float avisoHasta;
    CursorLockMode cursorAnterior;
    bool cursorVisibleAnterior;
    Texture2D blanco, iconoMascara;
    GUIStyle titulo, texto, pequeño, boton, slot, cifra;
    static readonly Color Oro = new(.85f,.64f,.30f);   // ámbar de la guía de estilo (EstiloWD)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { instancia = null; recogibles.Clear(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (instancia == null) new GameObject("Inventario del jugador").AddComponent<InventarioJugador>();
    }

    public static void Registrar(RecogibleInventario item)
    {
        recogibles.Add(item);
        if (instancia != null) instancia.ValidarInstancia(item);
    }
    public static void QuitarRegistro(RecogibleInventario item) => recogibles.Remove(item);

    void Awake()
    {
        instancia = this;
        DontDestroyOnLoad(gameObject);
        foreach (var objeto in Resources.LoadAll<ObjetoInventario>("Inventario"))
            if (!string.IsNullOrWhiteSpace(objeto.id)) catalogo.TryAdd(objeto.id, objeto);
        if (!catalogo.ContainsKey(IdPistola))
        {
            var prop = ScriptableObject.CreateInstance<ObjetoInventario>();
            prop.id = IdPistola;
            prop.nombre = "Pistola";
            prop.descripcion = "Objeto de equipamiento.";
            prop.icono = Resources.Load<Sprite>("Inventario/PropPistola");
            prop.categoria = CategoriaObjeto.Armas;
            prop.propPistola = true;
            catalogo.Add(prop.id, prop);
        }
        if (PlayerPrefs.GetInt(IntroduccionCiudad.ReiniciarAlJugar)!=1 && File.Exists(Ruta))
            try { datos = JsonUtility.FromJson<Datos>(File.ReadAllText(Ruta)) ?? new Datos(); }
            catch (Exception e) { Debug.LogWarning("[Inventario] " + e.Message); }
        datos.estrenados ??= new List<string>();
        if (datos.equipo == IdPistola) datos.equipo = null;
        while (datos.espacios.Count < Capacidad) datos.espacios.Add(new Espacio());
        SceneManager.sceneLoaded += AlCargarEscena;
        Progreso.Instancia.AntesDeGuardar += Guardar;
        PrepararEscena(SceneManager.GetActiveScene());
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        if (Progreso.Existe) Progreso.Instancia.AntesDeGuardar -= Guardar;
        if (abierto) Cerrar();
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Single)
        {
            if (abierto) Cerrar();
            if (jugador != null) jugador.BloquearParaInventario(false);
            abierto = guardarPendiente = guardando = gestoRecogida = false;
            recogiendo = null;
            jugador = null;
            objetoEnMano = null;
        }
        PrepararEscena(escena);
    }

    void PrepararEscena(Scene escena)
    {
        foreach (var item in new List<RecogibleInventario>(recogibles))
            if (item != null) ValidarInstancia(item);
        foreach (var item in datos.soltados)
            if (item.escena == escena.path && catalogo.TryGetValue(item.id, out var objeto) && !objeto.propPistola
                && !ExisteRecogible(escena.path + "::" + item.clave))
                CrearRecogible(objeto, item.cantidad, item.posicion, item.clave, escena);

        if (escena.name == "PruebaCamara")
        {
            var zona = GameObject.Find("ZonaDejar");
            bool existe = Array.Exists(escena.GetRootGameObjects(), g => g.name == "Pistola (marcador)" || g.CompareTag("Pistola"));
            if (zona != null && !existe)
            {
                var marcador = Modelo(catalogo[IdPistola]);
                marcador.name = "Pistola (marcador)";
                marcador.tag = "Pistola";
                marcador.transform.position = zona.transform.position + Vector3.right * .31f;
                SceneManager.MoveGameObjectToScene(marcador, escena);
            }
        }
    }

    bool ExisteRecogible(string clave)
    {
        foreach (var item in recogibles) if (item != null && item.Clave == clave) return true;
        return false;
    }

    void ValidarInstancia(RecogibleInventario item)
    {
        if (item.objeto == null || string.IsNullOrEmpty(item.objeto.id)) return;
        catalogo.TryAdd(item.objeto.id, item.objeto);
        if (!string.IsNullOrEmpty(item.identificador) && datos.recogidos.Contains(item.Clave))
            item.gameObject.SetActive(false);
    }

    void Guardar()
    {
        if (!Progreso.Instancia.PuedeEscribirPartida) return;
        try
        {
            string temporal = Ruta + ".tmp";
            File.WriteAllText(temporal, JsonUtility.ToJson(datos));
            if (File.Exists(Ruta)) File.Replace(temporal, Ruta, null);
            else File.Move(temporal, Ruta);
        }
        catch (IOException e) { Debug.LogWarning("[Inventario] " + e.Message); }
    }

    public static void RecuperarJornada(bool desdeCero=false)
    {
        if(instancia==null) return;
        var inventario=instancia;
        inventario.datos=new Datos();
        if(!desdeCero && File.Exists(Ruta))
            try { inventario.datos=JsonUtility.FromJson<Datos>(File.ReadAllText(Ruta)) ?? new Datos(); }
            catch(Exception e) { Debug.LogWarning("[Inventario] "+e.Message); }
        inventario.datos.estrenados ??= new List<string>();
        while(inventario.datos.espacios.Count<Capacidad) inventario.datos.espacios.Add(new Espacio());
    }

    int Disponible(ObjetoInventario objeto)
    {
        int total = 0;
        for (int i = 0; i < Capacidad; i++)
        {
            var s = datos.espacios[i];
            if (s.cantidad == 0) total += objeto.maximoPorEspacio;
            else if (s.id == objeto.id) total += Mathf.Max(0, objeto.maximoPorEspacio - s.cantidad);
        }
        return total;
    }

    bool Añadir(ObjetoInventario objeto, int cantidad)
    {
        if (Disponible(objeto) < cantidad) return false;
        for (int pase = 0; pase < 2 && cantidad > 0; pase++)
            for (int i = 0; i < Capacidad && cantidad > 0; i++)
            {
                var s = datos.espacios[i];
                if (pase == 0 ? s.cantidad == 0 || s.id != objeto.id : s.cantidad != 0) continue;
                int entra = Mathf.Min(cantidad, objeto.maximoPorEspacio - s.cantidad);
                if (entra <= 0) continue;
                s.id = objeto.id;
                s.cantidad += entra;
                cantidad -= entra;
            }
        return true;
    }

    void Update()
    {
        if (jugador == null)
        {
            jugador = FindAnyObjectByType<CamaraPrimeraPersona>();
            if (jugador == null) return;
            animador = jugador.animator;
            camaraInteraccion = jugador.cameraHolder != null ? jugador.cameraHolder.GetComponentInChildren<Camera>() : null;
            mano = animador != null && animador.isHuman ? animador.GetBoneTransform(HumanBodyBones.RightHand) : null;
            MostrarEquipo();
        }
        var kb = Keyboard.current;
        if (kb == null || TransicionEscena.EnCurso) return;
        if (gestoRecogida && recogiendo == null)
        {
            gestoRecogida = false;
            if (pose != null) pose.Restaurar();
            jugador.BloquearParaInventario(false);
        }
        if (recogiendo != null || guardando || (objetoEnMano != null && !abierto && !jugador.MovilEnUso && !jugador.EnInteraccionMascara))
            if (pose != null) pose.Restaurar();
        if (recogiendo != null || guardando) return;

        if (abierto)
        {
            if (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) Cerrar();
            return;
        }
        if (!PuedeUsar()) return;
        if (kb.qKey.wasPressedThisFrame)
        {
            AlternarRapido();
            return;
        }
        if (kb.tabKey.wasPressedThisFrame)   // el inventario se abre con Tab
        {
            abierto = true;
            cursorAnterior = Cursor.lockState;
            cursorVisibleAnterior = Cursor.visible;
            jugador.BloquearParaInventario(true);
            jugador.SetCursor(false);
            return;
        }
        if (!kb.eKey.wasPressedThisFrame) return;
        var item = Cercano();
        if (item == null) return;
        if (objetoEnMano != null) { Avisar("Guarda el objeto equipado antes de recoger otro"); return; }
        if (!jugador.GetComponent<CharacterController>().isGrounded) return;
        if (Disponible(item.objeto) < item.cantidad) { Avisar("Inventario lleno"); return; }
        if (animador == null || !animador.isHuman) { Avisar("El personaje no tiene un Avatar Humanoid"); return; }
        PrepararPose();
        if (pose == null) return;
        recogiendo = item;
        gestoRecogida = true;
        tiempoGesto = 0f;
        tiempoAcercamiento = 0f;
        jugador.BloquearParaInventario(true);
    }

    bool PuedeUsar() => jugador.enabled && !jugador.EnEscenaDirigida && !PausaJuego.Activa && !jugador.MovilEnUso && !jugador.EnInteraccionMascara
        && !GestorDialogo.Instancia.Activo && Cursor.lockState == CursorLockMode.Locked;

    RecogibleInventario Cercano()
    {
        if (jugador == null) return null;
        float distancia = 1.65f;
        Transform ojos = camaraInteraccion != null ? camaraInteraccion.transform : jugador.transform;
        float minimaAlineacion = .85f;
        if (!jugador.mascaraPuesta && jugador.mascara != null && jugador.mascara.parent == null
            && Vector3.Distance(jugador.transform.position, jugador.mascara.position) <= jugador.distanciaInteraccion)
            minimaAlineacion = Mathf.Max(minimaAlineacion,
                Vector3.Dot(ojos.forward, (jugador.mascara.position - ojos.position).normalized));
        RecogibleInventario elegido = null;
        foreach (var item in recogibles)
        {
            if (item == null || item.objeto == null || item.objeto.propPistola || !item.isActiveAndEnabled
                || string.IsNullOrEmpty(item.identificador)) continue;
            Vector3 diferencia = item.transform.position - jugador.transform.position;
            float lejanía = diferencia.magnitude;
            Vector3 hacia = item.transform.position - ojos.position;
            float alineacion = Vector3.Dot(ojos.forward, hacia.normalized);
            if (lejanía < 1.65f && (alineacion > minimaAlineacion ||
                elegido != null && Mathf.Approximately(alineacion, minimaAlineacion) && lejanía < distancia))
            { distancia = lejanía; minimaAlineacion = alineacion; elegido = item; }
        }
        return elegido;
    }

    public static bool ReservaInteraccion(CamaraPrimeraPersona control) =>
        instancia != null && instancia.jugador == control &&
        (instancia.recogiendo != null || (instancia.PuedeUsar() && instancia.Cercano() != null));

    void PrepararPose()
    {
        if (animador == null || !animador.isHuman) return;
        pose = animador.GetComponent<PoseMovil>();
        if (pose == null) pose = animador.gameObject.AddComponent<PoseMovil>();
        if (!pose.Vincular(animador)) pose = null;
    }

    bool GuardarAntesDeMovil()
    {
        if (objetoEnMano == null && !guardando) return true;
        if (!guardando)
        {
            datos.rapido = datos.equipo;
            guardando = true;
            guardarPendiente = true;
            tiempoEquipo = 0f;
            if (jugador != null) jugador.BloquearParaInventario(true);
        }
        return false;
    }

    bool Equipar(ObjetoInventario objeto)
    {
        if (objeto == null || !objeto.equipable || objeto.propPistola || mano == null) return false;
        if(jugador.mascaraPuesta && (objeto.categoria==CategoriaObjeto.Mascaras || jugador.ponerMascara?.Comprada==true))
        {
            Avisar("Guarda la máscara antes de cambiar de equipo.");
            return false;
        }
        if(objeto.categoria==CategoriaObjeto.Mascaras)
        {
            if(objetoEnMano!=null) { Avisar("Guarda lo que llevas en la mano primero."); return false; }
            if(!CargarMascaraComprada(objeto,false)) return false;
            datos.rapido=objeto.id;
            return jugador.ponerMascara.AlternarInventario();
        }
        datos.equipo = datos.rapido = objeto.id;
        datos.recienteMascara = false;
        MostrarEquipo();
        Guardar();
        return true;
    }

    string idMascaraComprada;

    bool CargarMascaraComprada(ObjetoInventario objeto,bool puesta)
    {
        var mascara=jugador.ponerMascara;
        if(mascara==null || mascara.EnCurso || jugador.mascaraPuesta) return false;
        var instanciaModelo=Modelo(objeto);
        idMascaraComprada=objeto.id;
        mascara.AlColocarComprada-=RegistrarMascaraComprada;
        mascara.AlColocarComprada+=RegistrarMascaraComprada;
        if(mascara.UsarComprada(instanciaModelo.transform,puesta)) return true;
        Destroy(instanciaModelo);
        return false;
    }

    void RegistrarMascaraComprada(bool puesta)
    {
        datos.equipo=puesta ? idMascaraComprada : null;
        datos.rapido=idMascaraComprada;
        datos.recienteMascara=false;
        Guardar();
    }

    bool AlternarRapido()
    {
        if (objetoEnMano != null)
        {
            datos.rapido = datos.equipo;
            guardando = true;
            guardarPendiente = false;
            tiempoEquipo = 0f;
            jugador.BloquearParaInventario(true);
            return true;
        }

        var mascara = jugador.ponerMascara;
        if (mascara != null && (jugador.mascaraPuesta || (datos.recienteMascara && mascara.Guardada))
            && mascara.AlternarInventario())
        {
            datos.recienteMascara = !mascara.Comprada;
            Guardar();
            return true;
        }
        if (!string.IsNullOrEmpty(datos.rapido) && datos.espacios.Exists(e => e.id == datos.rapido && e.cantidad > 0)
            && catalogo.TryGetValue(datos.rapido, out var rapido) && Equipar(rapido))
            return true;
        if (mascara != null && !mascara.Comprada && mascara.Guardada && mascara.AlternarInventario())
        {
            datos.recienteMascara = true;
            Guardar();
            return true;
        }
        return false;
    }

    void LateUpdate()
    {
        avanceUi = Mathf.MoveTowards(avanceUi, abierto ? 1 : 0, Time.unscaledDeltaTime * 8);
        if (pose == null || jugador == null) return;
        if (recogiendo != null)
        {
            var punto = recogiendo.transform.position;
            var cuerpo = jugador.transform;
            Vector3 hacia = Vector3.ProjectOnPlane(punto - cuerpo.position, cuerpo.up);
            if (tiempoGesto == 0f && tiempoAcercamiento < .65f && hacia.magnitude > .57f)
            {
                var controlador = jugador.GetComponent<CharacterController>();
                tiempoAcercamiento += Time.deltaTime;
                if (controlador.enabled)
                    controlador.Move(hacia.normalized * Mathf.Min(hacia.magnitude - .57f, Time.deltaTime * 1.2f));
                return;
            }
            tiempoGesto += Time.deltaTime;
            float t = Mathf.Clamp01(tiempoGesto / 1.25f);
            float peso = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.52f,t))
                * (1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,1,t)));
            float lado = Vector3.Dot(mano.position - animador.transform.position, cuerpo.right) < 0f ? -1f : 1f;
            float alturaObjeto = Vector3.Dot(punto - cuerpo.position, cuerpo.up);
            pose.AgacharseParaObjeto(cuerpo, Mathf.Clamp(0.96f - alturaObjeto, 0, .68f) * peso);
            pose.InclinarParaMascara(cuerpo, punto, 34f, peso);
            pose.PosarMascara(cuerpo, punto, punto, pose.OrientarAgarre(cuerpo.forward, cuerpo.up),
                lado, peso, 0f, peso, punto);
            if (t >= .58f && t < .76f && recogiendo.gameObject.activeSelf
                && Vector3.Distance(mano.position, punto) <= .20f && Añadir(recogiendo.objeto, recogiendo.cantidad))
            {
                if (datos.soltados.RemoveAll(s=>s.escena+"::"+s.clave==recogiendo.Clave)==0)
                    datos.recogidos.Add(recogiendo.Clave);
                string clave = recogiendo.Clave;
                foreach (var registrado in new List<RecogibleInventario>(recogibles))
                    if (registrado != null && registrado.Clave == clave)
                        registrado.gameObject.SetActive(false);
                Guardar();
            }
            if (t >= 1f)
            {
                var recogido = recogiendo.objeto;
                bool guardado = !recogiendo.gameObject.activeSelf;
                if (!guardado) Avisar("Acércate al objeto para recogerlo");
                recogiendo = null;
                gestoRecogida = false;
                pose.Restaurar();
                jugador.BloquearParaInventario(false);
                if (guardado && recogido.equipable && !recogido.propPistola && !datos.estrenados.Contains(recogido.id)
                    && Equipar(recogido))
                {
                    datos.estrenados.Add(recogido.id);
                    Guardar();
                }
            }
            return;
        }

        if (guardando)
        {
            tiempoEquipo += Time.deltaTime;
            PosturaEquipo(1f-Mathf.SmoothStep(0,1,Mathf.Clamp01(tiempoEquipo/.42f)));
            if (tiempoEquipo >= .42f)
            {
                if (objetoEnMano != null) Destroy(objetoEnMano);
                objetoEnMano = null;
                datos.equipo = null;
                guardando = false;
                jugador.BloquearParaInventario(false);
                Guardar();
                if (guardarPendiente) { guardarPendiente = false; Movil.Instancia.AbrirTrasGuardarEquipo(); }
            }
        }
        else if (objetoEnMano != null && !abierto && !jugador.MovilEnUso && !jugador.EnInteraccionMascara
            && !GestorDialogo.Instancia.Activo)
        {
            tiempoEquipo += Time.deltaTime;
            PosturaEquipo(Mathf.SmoothStep(0,1,Mathf.Clamp01(tiempoEquipo/.45f)));
            if (!objetoEnMano.activeSelf && tiempoEquipo >= .18f) objetoEnMano.SetActive(true);
        }
    }

    void PosturaEquipo(float peso)
    {
        var cuerpo = jugador.transform;
        var pecho = animador.GetBoneTransform(HumanBodyBones.Chest);
        if (pecho == null) return;
        float lado = Vector3.Dot(mano.position - pecho.position, cuerpo.right) < 0 ? -1 : 1;
        if (catalogo.TryGetValue(datos.equipo ?? "", out var equipo) && equipo.categoria == CategoriaObjeto.Mascaras)
            return;
        float velocidad = Mathf.Clamp01(animador.GetFloat("Speed") / 7f);
        float fase = Time.time * Mathf.Lerp(2.2f, 14f, velocidad);
        float balanceo = Mathf.Sin(fase) * Mathf.Lerp(.003f, .022f, velocidad);
        Vector3 objetivo = pecho.position + cuerpo.forward * (.11f + .15f*peso) + cuerpo.right * (.18f*lado)
            - cuerpo.up * (.31f - .11f*peso - balanceo) + cuerpo.right * (balanceo * .65f);
        Vector3 orientacion = cuerpo.forward;
        bool arma = equipo != null && equipo.categoria == CategoriaObjeto.Armas;
        bool puedeDisparar=arma && !guardando && objetoEnMano.activeSelf && Cursor.lockState==CursorLockMode.Locked
            && !PausaJuego.Activa && Mouse.current!=null && jugador.enabled && !jugador.EnEscenaDirigida;
        bool tiro=puedeDisparar && Mouse.current.leftButton.wasPressedThisFrame && Time.time>=siguienteTiro;
        if(tiro)
        {
            siguienteTiro=Time.time+.17f;
            gestoArma=1f;
        }
        float hacia = puedeDisparar && (Mouse.current.rightButton.isPressed || gestoArma>.08f) ? 1f : 0f;
        posturaArma = Mathf.MoveTowards(posturaArma, hacia, Time.deltaTime * 5f);
        float retroceso=0;
        if (arma && camaraInteraccion != null)
        {
            retroceso = Mathf.Sqrt(gestoArma) * .062f;
            gestoArma = Mathf.MoveTowards(gestoArma, 0, Time.deltaTime * 6f);
            orientacion = Vector3.Slerp(cuerpo.forward, camaraInteraccion.transform.forward, posturaArma);
            objetivo = Vector3.Lerp(pecho.position+cuerpo.forward*.27f+cuerpo.right*.20f-cuerpo.up*.095f,
                pecho.position+orientacion*.44f+cuerpo.right*.16f+cuerpo.up*.145f,posturaArma*peso);
            objetivo-=orientacion*retroceso;
        }
        var muñeca=arma ? pose.OrientarAgarre((orientacion*.43f-cuerpo.up*.87f).normalized,-cuerpo.right)
            : pose.OrientarAgarre(orientacion,cuerpo.up);
        pose.PosarMascara(cuerpo, objetivo, objetivo, muñeca,
            lado, 1f, 0f, peso, objetivo+orientacion*.04f);
        if(arma)
        {
            Quaternion rotacion=Quaternion.LookRotation(orientacion,cuerpo.up)*Quaternion.Euler(-retroceso*146f,0,0);
            Transform indice=animador.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            Transform medio=animador.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Vector3 agarre=indice!=null && medio!=null ? Vector3.Lerp(mano.position,(indice.position+medio.position)*.5f,.64f)
                : mano.position;
            objetoEnMano.transform.SetPositionAndRotation(agarre-cuerpo.right*.008f-rotacion*new Vector3(0,.025f,.01f),rotacion);
            if(tiro) DispararArma();
        }
    }

    float posturaArma, gestoArma, siguienteTiro;
    Transform bocaArma;
    AudioClip sonidoArma;
    readonly RaycastHit[] impactosArma=new RaycastHit[18];

    void DispararArma()
    {
        if(camaraInteraccion==null) return;
        // en los tiroteos de la campaña los disparos no son un delito tuyo: no viene la policía
        if(!AccionCampana.EnCombate) SeguridadCiudad.Incidente(1,jugador.transform.position);
        Vector3 boca=bocaArma!=null ? bocaArma.position : objetoEnMano.transform.TransformPoint(0,.1f,.19f);
        if(sonidoArma==null)
        {
            const int frecuencia=22050;
            var muestras=new float[5072];
            var azar=new System.Random(1703);
            for(int i=0;i<muestras.Length;i++)
            {
                float t=(float)i/frecuencia;
                float ruido=(float)(azar.NextDouble()*2-1);
                muestras[i]=(.49f*ruido+.31f*Mathf.Sin(t*620f))*Mathf.Exp(-t*39f);
            }
            sonidoArma=AudioClip.Create("Disparo virtual breve",muestras.Length,1,frecuencia,false);
            sonidoArma.SetData(muestras,0);
        }
        AudioSource.PlayClipAtPoint(sonidoArma,boca,.65f);
        var efecto=new GameObject("Destello breve");
        efecto.transform.position=boca;
        var luz=efecto.AddComponent<Light>();
        luz.color=new Color(1,.59f,.22f);
        luz.intensity=3f;
        luz.range=4f;
        Destroy(efecto,.055f);
        Transform ojos=camaraInteraccion.transform;
        int total=Physics.RaycastNonAlloc(ojos.position,ojos.forward,impactosArma,90,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        RaycastHit impacto=default;
        for(int i=0;i<total;i++)
        {
            var hit=impactosArma[i];
            if(hit.transform.IsChildOf(jugador.transform) || (impacto.collider!=null && impacto.distance<hit.distance)) continue;
            impacto=hit;
        }
        if(impacto.collider==null) return;
        AccionCampana.Impacto(impacto.collider,impacto.point);
        SeguridadCiudad.ImpactoPatrulla(impacto.collider,jugador.transform.position);
        SeguridadCiudad.ImpactoCivil(impacto.collider,100,jugador.transform.position);
        var marca=GameObject.CreatePrimitive(PrimitiveType.Quad);
        marca.name="Impacto visual";
        marca.GetComponent<Collider>().enabled=false;
        marca.transform.SetPositionAndRotation(impacto.point+impacto.normal*.008f,Quaternion.LookRotation(-impacto.normal));
        marca.transform.localScale=Vector3.one*.035f;
        marca.GetComponent<Renderer>().material.color=new Color(.14f,.12f,.105f);
        Destroy(marca,4f);
    }

    void MostrarEquipo()
    {
        if (objetoEnMano != null) Destroy(objetoEnMano);
        objetoEnMano = null;
        if (mano == null || string.IsNullOrEmpty(datos.equipo) || !catalogo.TryGetValue(datos.equipo, out var objeto)
            || objeto.propPistola || !objeto.equipable) return;
        if (objeto.categoria==CategoriaObjeto.Mascaras)
        {
            CargarMascaraComprada(objeto,true);
            return;
        }
        PrepararPose();
        if (pose == null) return;
        objetoEnMano = Modelo(objeto);
        bocaArma=null;
        posturaArma=gestoArma=0;
        if(objeto.categoria==CategoriaObjeto.Armas)
            foreach(var pieza in objetoEnMano.GetComponentsInChildren<Transform>())
                if(pieza.name=="Barrel_Location") { bocaArma=pieza; break; }
        objetoEnMano.transform.SetParent(mano, false);
        objetoEnMano.transform.SetLocalPositionAndRotation(objeto.posicionMano,Quaternion.Euler(objeto.giroMano));
        foreach (var colision in objetoEnMano.GetComponentsInChildren<Collider>()) colision.enabled = false;
        foreach (var cuerpo in objetoEnMano.GetComponentsInChildren<Rigidbody>())
        {
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
        }
        objetoEnMano.SetActive(false);
        tiempoEquipo = 0f;
    }

    void CrearRecogible(ObjetoInventario objeto, int cantidad, Vector3 posicion, string clave, Scene escena)
    {
        var raiz = Modelo(objeto);
        raiz.SetActive(false);
        SceneManager.MoveGameObjectToScene(raiz, escena);
        raiz.transform.position = posicion;
        var item = raiz.GetComponent<RecogibleInventario>();
        if (item == null) item = raiz.AddComponent<RecogibleInventario>();
        item.identificador = clave;
        item.objeto = objeto;
        item.cantidad = cantidad;
        raiz.SetActive(true);
    }

    GameObject Modelo(ObjetoInventario objeto)
    {
        if (objeto.modelo != null) return Instantiate(objeto.modelo);
        var raiz = new GameObject(objeto.nombre);
        if (objeto.propPistola)
        {
            Pieza(raiz.transform, new Vector3(0,.062f,.049f),new Vector3(.032f,.039f,.19f),Quaternion.identity);
            Pieza(raiz.transform, new Vector3(0,.011f,-.017f),new Vector3(.031f,.095f,.045f),Quaternion.Euler(-17,0,0));
        }
        else Pieza(raiz.transform, Vector3.zero, Vector3.one*.12f,Quaternion.identity);
        return raiz;
    }

    static void Pieza(Transform padre, Vector3 posicion, Vector3 escala, Quaternion giro)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(padre,false);
        go.transform.SetLocalPositionAndRotation(posicion,giro);
        go.transform.localScale=escala;
        go.GetComponent<Collider>().enabled=false;
    }

    void Eliminar(int indice, int cantidad, bool soltar)
    {
        var s = datos.espacios[indice];
        if(jugador!=null && jugador.mascaraPuesta && datos.equipo==s.id && s.id==idMascaraComprada)
        { Avisar("Guarda la máscara antes de sacarla del inventario."); return; }
        if (s.cantidad <= 0 || !catalogo.TryGetValue(s.id,out var objeto) || (soltar && !objeto.sePuedeSoltar)) return;
        cantidad = Mathf.Min(cantidad,s.cantidad);
        if (soltar)
        {
            Scene escena = SceneManager.GetActiveScene();
            Vector3 posicion = jugador.transform.position + jugador.transform.forward*.72f;
            if (Physics.Raycast(posicion+Vector3.up*.7f,Vector3.down,out var impacto,1.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                posicion=impacto.point + Vector3.up*.04f;
            string clave = "soltado-" + Guid.NewGuid().ToString("N");
            datos.soltados.Add(new ObjetoSoltado { id=s.id, cantidad=cantidad, posicion=posicion, escena=escena.path, clave=clave });
            CrearRecogible(objeto,cantidad,posicion,clave,escena);
        }
        s.cantidad -= cantidad;
        if (s.cantidad == 0)
        {
            bool queda = datos.espacios.Exists(e=>e.id==s.id && e.cantidad>0);
            if (!queda && datos.equipo==s.id) { datos.equipo=null; MostrarEquipo(); }
            s.id = null;
        }
        Guardar();
    }

    void Mover(int desde, int hasta)
    {
        if (desde == hasta || desde < 0 || hasta < 0) return;
        var a=datos.espacios[desde]; var b=datos.espacios[hasta];
        if (a.cantidad==0) return;
        if (b.cantidad>0 && a.id==b.id && catalogo.TryGetValue(a.id,out var objeto))
        {
            int mueve=Mathf.Min(a.cantidad,Mathf.Max(0,objeto.maximoPorEspacio-b.cantidad));
            b.cantidad+=mueve; a.cantidad-=mueve;
            if (a.cantidad==0) a.id=null;
        }
        else { datos.espacios[desde]=b; datos.espacios[hasta]=a; }
        seleccionado=hasta;
        Guardar();
    }

    void Dividir(int indice)
    {
        var s=datos.espacios[indice];
        int libre=datos.espacios.FindIndex(x=>x.cantidad==0);
        if (libre<0 || s.cantidad<2) return;
        datos.espacios[libre].id=s.id;
        datos.espacios[libre].cantidad=s.cantidad/2;
        s.cantidad-=datos.espacios[libre].cantidad;
        Guardar();
    }

    void Cerrar()
    {
        abierto=false;
        arrastrado=-1;
        if (jugador==null) return;
        jugador.BloquearParaInventario(false);
        jugador.SetCursor(cursorAnterior==CursorLockMode.Locked);
        Cursor.lockState=cursorAnterior;
        Cursor.visible=cursorVisibleAnterior;
    }

    void Avisar(string mensaje) { aviso=mensaje; avisoHasta=Time.unscaledTime+2; }

    void Estilos()
    {
        blanco=Texture2D.whiteTexture;
        iconoMascara=Resources.Load<Texture2D>("Inventario/IconoMascara");
        // Letras de la guía de estilo: Barlow Condensed para títulos y Barlow para el resto
        Font condensada=Resources.Load<Font>("UI/Fuentes/BarlowCondensed-SemiBold");
        Font media=Resources.Load<Font>("UI/Fuentes/Barlow-Medium");
        Font negrita=Resources.Load<Font>("UI/Fuentes/Barlow-SemiBold");
        titulo=new GUIStyle(GUI.skin.label){font=condensada,fontSize=44,normal={textColor=EstiloWD.Papel}};
        texto=new GUIStyle(GUI.skin.label){font=media,fontSize=18,wordWrap=true,normal={textColor=EstiloWD.Papel}};
        pequeño=new GUIStyle(texto){font=media,fontSize=15,normal={textColor=EstiloWD.PapelApagado}};
        boton=new GUIStyle(pequeño){font=negrita,alignment=TextAnchor.MiddleCenter,normal={textColor=EstiloWD.Papel}};
        slot=new GUIStyle(pequeño){font=media,alignment=TextAnchor.LowerLeft,padding=new RectOffset(9,9,6,8),normal={textColor=EstiloWD.Papel}};
        cifra=new GUIStyle(pequeño){font=negrita,alignment=TextAnchor.MiddleCenter,normal={textColor=Oro}};
    }
    void Fondo(Rect rect, Color color)
    {
        Color antes=GUI.color; GUI.color=color; GUI.DrawTexture(rect,blanco); GUI.color=antes;
    }
    bool Boton(Rect rect,string mensaje)
    {
        Fondo(rect,rect.Contains(Event.current.mousePosition)?new Color(.24f,.20f,.13f):new Color(.13f,.135f,.15f));
        return GUI.Button(rect,mensaje,boton);
    }

    void OnGUI()
    {
        if (jugador == null || TransicionEscena.EnCurso || IntroduccionCiudad.EnCinematica) return;
        if (titulo == null) Estilos();
        if (avanceUi < .001f)
        {
            if (PuedeUsar() && Cercano() is RecogibleInventario item)
            {
                EstiloWD.Indicacion("E · Recoger " + item.objeto.nombre);
            }
            if (Time.unscaledTime<avisoHasta) GUI.Label(new Rect(25,25,400,60),aviso,texto);
            return;
        }
        bool habilitado = GUI.enabled;
        Matrix4x4 matrizAnterior = GUI.matrix;
        Color colorAnterior = GUI.color;
        GUI.enabled = abierto;
        float factor=Mathf.Min(Screen.width/1120f,Screen.height/760f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*factor)*matrizAnterior;
        float ancho=Screen.width/factor, alto=Screen.height/factor;
        Fondo(new Rect(0,0,ancho,alto),new Color(.01f,.01f,.015f,.6f*avanceUi));
        var panel=new Rect((ancho-1064)/2,(alto-688)/2+18*(1-avanceUi),1064,688);
        GUI.color=new Color(1,1,1,avanceUi);
        Fondo(panel,new Color(.055f,.058f,.068f,.98f*avanceUi));
        Fondo(new Rect(panel.x,panel.y,panel.width,3),Oro);
        GUI.BeginGroup(panel);

        GUI.Label(new Rect(30,19,180,27),"WRONG DAY",pequeño);
        GUI.Label(new Rect(28,38,540,55),"Inventario",titulo);
        if (Boton(new Rect(887,38,147,43),"Cerrar    Tab")) Cerrar();

        int usados=datos.espacios.FindAll(e=>e.cantidad>0).Count;
        GUI.Label(new Rect(32,107,185,25),"CAPACIDAD",pequeño);
        Fondo(new Rect(225,119,245,5),EstiloWD.Linea);
        Fondo(new Rect(225,119,245*usados/(float)Capacidad,5),Oro);
        GUI.Label(new Rect(486,106,130,25),usados+" / "+Capacidad,pequeño);

        string[] filtros={"Todo","General","Armas","Máscaras","Ropa","Consumo","Misión"};
        for(int f=0;f<filtros.Length;f++)
        {
            var r=new Rect(31+f*90,151,84,37);
            if(Boton(r,filtros[f])){ filtro=f-1; seleccionado=-1; }
            if(filtro==f-1) Fondo(new Rect(r.x,r.yMax-2,r.width,2),Oro);
        }

        Fondo(new Rect(660,108,374,519),new Color(.08f,.083f,.095f));
        Fondo(new Rect(660,108,1,519),EstiloWD.Linea);
        string manoActual = catalogo.TryGetValue(datos.equipo??"",out var equipo) ? equipo.nombre : "Vacía";
        string mascaraActual = jugador.mascaraPuesta ? "Puesta"
            : jugador.ponerMascara != null && jugador.ponerMascara.Guardada ? "En inventario" : "—";
        GUI.Label(new Rect(681,124,330,26),"MANO  ·  "+manoActual,pequeño);
        GUI.Label(new Rect(681,153,330,26),"MÁSCARA  ·  "+mascaraActual,pequeño);
        Fondo(new Rect(680,189,334,1),EstiloWD.Linea);

        var mascara = jugador.ponerMascara;
        bool tieneMascara = mascara != null && !mascara.Comprada && (mascara.Guardada || jugador.mascaraPuesta);
        if (!tieneMascara && seleccionado == EspacioMascara) seleccionado = -1;
        int encima=-1, visible=0;
        for (int posicion=-1;posicion<Capacidad;posicion++)
        {
            int i = posicion < 0 ? EspacioMascara : posicion;
            // La máscara tiene un espacio propio y comparte la cuadrícula con las pilas.
            bool esMascara = i == Capacidad;
            Espacio s = esMascara ? null : datos.espacios[i];
            catalogo.TryGetValue(s?.id ?? "",out var objeto);
            if (esMascara ? !tieneMascara || (filtro >= 0 && filtro != (int)CategoriaObjeto.Mascaras)
                : filtro >= 0 && (objeto == null || (int)objeto.categoria != filtro)) continue;
            var r=new Rect(31+visible%6*103,215+visible/6*101,97,92);
            visible++;
            bool sobre=r.Contains(Event.current.mousePosition);
            if (sobre) encima=i;
            bool elegido=i==seleccionado;
            Fondo(r,elegido?new Color(.20f,.17f,.11f):sobre?new Color(.15f,.155f,.17f):new Color(.10f,.105f,.12f));
            if(elegido || sobre) Fondo(new Rect(r.x,r.y, r.width,2),elegido?Oro:EstiloWD.PapelApagado);
            if (!esMascara) GUI.Label(new Rect(r.x+8,r.y+4,27,23),(i+1).ToString("00"),pequeño);
            if (esMascara)
            {
                DibujarMascara(new Rect(r.x+22,r.y+7,53,54));
                GUI.Label(r,"Máscara",slot);
                continue;
            }
            if (objeto==null) continue;
            if (objeto.icono!=null) DibujarIcono(objeto.icono,new Rect(r.x+22,r.y+15,54,47));
            else GUI.Label(new Rect(r.x+25,r.y+18,48,42),"◇",cifra);
            GUI.Label(new Rect(r.xMax-27,r.y+6,23,22),s.cantidad.ToString(),cifra);
            GUI.Label(r,objeto.nombre,slot);
        }
        if(visible==0) GUI.Label(new Rect(35,224,590,42),"No hay objetos en esta categoría.",texto);
        if (abierto && Event.current.type==EventType.MouseDown && encima>=0)
        { seleccionado=encima; arrastrado=encima == EspacioMascara ? -1 : encima; Event.current.Use(); }
        if (abierto && Event.current.type==EventType.MouseUp && arrastrado>=0)
        {
            if (encima>=0 && encima<Capacidad) Mover(arrastrado,encima);
            arrastrado=-1; Event.current.Use();
        }
        if (arrastrado>=0 && Event.current.type==EventType.Repaint
            && catalogo.TryGetValue(datos.espacios[arrastrado].id??"",out var moviendo) && moviendo.icono!=null)
        {
            var cursor=Event.current.mousePosition;
            DibujarIcono(moviendo.icono,new Rect(cursor.x-20,cursor.y-20,40,40));
        }

        if (seleccionado == EspacioMascara)
        {
            GUI.Label(new Rect(680,208,334,55),"Máscara",titulo);
            GUI.Label(new Rect(682,268,330,29),"Máscaras   ·   " + mascaraActual,pequeño);
            DibujarMascara(new Rect(792,298,108,105));
            GUI.Label(new Rect(682,411,324,60),"Máscara dorada de oso.",texto);
            bool anteriorBoton = GUI.enabled;
            GUI.enabled = anteriorBoton && !TieneObjetoEnMano;
            if (Boton(new Rect(681,477,332,43),jugador.mascaraPuesta ? "Guardar  ·  Q" : "Equipar  ·  Q"))
            {
                Cerrar();
                if (mascara.AlternarInventario())
                {
                    datos.recienteMascara = true;
                    Guardar();
                }
            }
            GUI.enabled = anteriorBoton;
        }
        else if (seleccionado>=0 && catalogo.TryGetValue(datos.espacios[seleccionado].id??"",out var detalle))
        {
            int i=seleccionado;
            GUI.Label(new Rect(680,208,334,55),detalle.nombre,titulo);
            GUI.Label(new Rect(682,268,330,29),detalle.categoria+"   ·   "+datos.espacios[i].cantidad,pequeño);
            if (detalle.icono!=null) DibujarIcono(detalle.icono,new Rect(810,307,76,64));
            GUI.Label(new Rect(682,372,324,77),detalle.descripcion,texto);
            if (detalle.equipable && !detalle.propPistola && Boton(new Rect(681,449,332,43),datos.equipo==detalle.id?"Guardar   ·   Q":"Equipar"))
            {
                if(datos.equipo==detalle.id && detalle.categoria==CategoriaObjeto.Mascaras)
                {
                    Cerrar();
                    jugador.ponerMascara?.AlternarInventario();
                }
                else if (datos.equipo==detalle.id) { guardando=true; tiempoEquipo=0; Cerrar(); jugador.BloquearParaInventario(true); }
                else if (Equipar(detalle)) Cerrar();
            }
            if (detalle.sePuedeSoltar && Boton(new Rect(681,503,160,39),"Soltar uno")) Eliminar(i,1,true);
            if (Boton(new Rect(851,503,162,39),"Eliminar uno")) Eliminar(i,1,false);
            if (datos.espacios[i].cantidad>1 && Boton(new Rect(681,554,332,39),"Dividir pila")) Dividir(i);
        }
        else GUI.Label(new Rect(681,236,330,85),"Selecciona un objeto para ver sus detalles.",texto);

        if (encima == EspacioMascara)
            GUI.Label(new Rect(32,625,625,26),"Máscara   ·   " + mascaraActual,pequeño);
        else if (encima>=0 && catalogo.TryGetValue(datos.espacios[encima].id??"",out var tooltip))
            GUI.Label(new Rect(32,625,625,26),tooltip.nombre+"   ·   "+tooltip.categoria,pequeño);
        else GUI.Label(new Rect(32,625,625,26),"Arrastra para mover   ·   Q guarda o recupera el equipo",pequeño);
        GUI.Label(new Rect(682,639,330,27),"Q   ACCESO RÁPIDO",pequeño);
        GUI.EndGroup();
        GUI.matrix=matrizAnterior;
        GUI.color=colorAnterior;
        GUI.enabled=habilitado;
    }

    void DibujarMascara(Rect rect)
    {
        if (iconoMascara != null) GUI.DrawTexture(rect, iconoMascara, ScaleMode.ScaleToFit, true);
        else GUI.Label(rect, "◆", cifra);
    }

    static void DibujarIcono(Sprite sprite, Rect rect)
    {
        Rect uv = sprite.textureRect;
        uv = new Rect(uv.x/sprite.texture.width,uv.y/sprite.texture.height,uv.width/sprite.texture.width,uv.height/sprite.texture.height);
        GUI.DrawTextureWithTexCoords(rect,sprite.texture,uv,true);
    }
}
