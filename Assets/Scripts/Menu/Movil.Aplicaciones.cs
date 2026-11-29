using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class Movil
{
    enum App { Bloqueo, Camara, Galeria, Foto, Llamadas, Mapa, Notas, Detalle, Misiones, Musica, Avisos, Ajustes, Alta }
    [Serializable] sealed class NotaTelefono { public string titulo, contenido; }
    [Serializable] sealed class MarcaTelefono { public string escena; public Vector3 posicion; }
    [Serializable] sealed class DatosApps
    {
        public List<NotaTelefono> notas = new();
        public List<MarcaTelefono> marcas = new();
        public bool sonidos = true, notificaciones = true;
        public float volumen = 0.8f, brillo = 1f;
        public string mision;
    }

    [SerializeField] AudioClip[] canciones = Array.Empty<AudioClip>();
    DatosApps datosApps = new();
    static string RutaApps => Path.Combine(Application.persistentDataPath, "movil-apps.json");
    static string RutaFotos => Path.Combine(Application.persistentDataPath, "fotos-movil");
    GameObject paginaAplicacion;
    App app;
    readonly List<(RectTransform zona, Action accion)> botonesApp = new();
    readonly Dictionary<string, Texture2D> cacheFotos = new();
    readonly List<(RectTransform icono, Vector3 posicion)> marcasVisibles = new();
    Camera visor;
    RenderTexture captura;
    RawImage vista;
    Image filtroBrillo, destello;
    Text relojApp, textoAplicacion;
    Keyboard entradaApp;
    Action<string> alEscribir;
    AudioSource reproductor;
    int paginaApp, pista;
    float zoomFoto = 48f, zoomMapa = 22f, flashHasta, siguienteReloj;
    float animacionApp;
    Action salidaApp;
    CanvasGroup transicionApp;
    float guardarNotaEn;
    string fotoActual, numeroMarcado = "", llamada, nombreNuevo = "", numeroNuevo = "";
    bool entrante, conectada;
    NotaTelefono notaActual;

    void CargarAplicaciones()
    {
        if (File.Exists(RutaApps))
            try { datosApps = JsonUtility.FromJson<DatosApps>(File.ReadAllText(RutaApps)) ?? new DatosApps(); }
            catch (Exception e) { Debug.LogWarning("[Móvil] Ajustes: " + e.Message); }
        if (canciones == null || canciones.Length == 0) canciones = Resources.LoadAll<AudioClip>("Movil/Musica");
        reproductor = gameObject.AddComponent<AudioSource>();
        reproductor.playOnAwake = false;
        reproductor.volume = datosApps.volumen;
        Progreso.Instancia.AntesDeGuardar += GuardarAplicaciones;
        var marco = panelMovil.transform;
        filtroBrillo = CrearImagen("Brillo", marco, new Rect(0, 0, W, H), Color.clear);
        AplicarBrillo();
    }

    void GuardarAplicaciones()
    {
        guardarNotaEn = 0f;
        try
        {
            string temporal = RutaApps + ".tmp";
            File.WriteAllText(temporal, JsonUtility.ToJson(datosApps));
            if (File.Exists(RutaApps)) File.Replace(temporal, RutaApps, null);
            else File.Move(temporal, RutaApps);
        }
        catch (IOException e) { Debug.LogWarning("[Móvil] Guardado: " + e.Message); }
    }

    public string MisionSeguida => datosApps.mision;

    public void AñadirNota(string titulo, string contenido)
    {
        datosApps.notas.Add(new NotaTelefono { titulo = titulo, contenido = contenido });
        GuardarAplicaciones();
    }

    public bool MostrarLlamadaEntrante(string numero)
    {
        if (!string.IsNullOrEmpty(llamada) || string.IsNullOrWhiteSpace(numero)) return false;
        llamada = numero;
        entrante = true;
        conectada = false;
        if (datosApps.sonidos && sonidoNotificacion != null)
            audioFuente.PlayOneShot(sonidoNotificacion, datosApps.volumen);
        if (pantalla == Pantalla.Aplicacion && app == App.Llamadas) DibujarApp();
        return true;
    }

    public event Action<string, string> EventoLlamada;

    void EstadoLlamada(string estado)
    {
        EventoLlamada?.Invoke(llamada, estado);
        if (estado == "finalizada" || estado == "rechazada") llamada = null;
        if (estado == "aceptada") conectada = true;
        if (estado != "saliente") entrante = false;
        if (pantalla == Pantalla.Aplicacion) DibujarApp();
    }

    void AplicarBrillo() => filtroBrillo.color = new Color(0f, 0f, 0f, 1f - datosApps.brillo);

    void AbrirAplicacion(App nueva)
    {
        CerrarAplicacion();
        app = nueva;
        paginaApp = 0;
        IrA(Pantalla.Aplicacion);
        DibujarApp();
        animacionApp = 0f;
        if (transicionApp == null) transicionApp = paginaAplicacion.AddComponent<CanvasGroup>();
        transicionApp.alpha = 0f;
    }

    void SalirConTransicion(Action destino)
    {
        if (salidaApp == null) salidaApp = destino;
    }

    void VolverApp()
    {
        if (app == App.Foto) AbrirAplicacion(App.Galeria);
        else if (app == App.Detalle) AbrirAplicacion(App.Notas);
        else if (app == App.Alta) IrA(Pantalla.Contactos);
        else IrA(Pantalla.Inicio);
    }

    void CerrarAplicacion()
    {
        salidaApp = null;
        DejarTextoApp();
        if (visor != null) visor.enabled = false;
        if (guardarNotaEn > 0f) GuardarAplicaciones();
    }

    void DejarTextoApp()
    {
        if (entradaApp != null) entradaApp.onTextInput -= EscribirApp;
        entradaApp = null;
        textoAplicacion = null;
        alEscribir = null;
    }

    void EscribirApp(char letra)
    {
        if (textoAplicacion == null || !presentacion.Interactivo) return;
        string valor = textoAplicacion.text;
        if (letra == '\b') { if (valor.Length > 0) valor = valor.Substring(0, valor.Length - 1); }
        else if ((!char.IsControl(letra) || letra == '\n') && valor.Length < 750) valor += letra;
        textoAplicacion.text = valor;
        alEscribir?.Invoke(valor);
    }

    bool PulsarAplicacion(Vector2 posicion)
    {
        if (salidaApp != null) return true;
        foreach (var boton in botonesApp)
            if (Dentro(boton.zona, posicion))
            {
                presentacion.Tocar();
                boton.accion();
                return true;
            }
        if (app == App.Mapa && vista != null && Dentro(vista.rectTransform, posicion) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(vista.rectTransform, posicion, presentacion.Camara, out var local))
        {
            var rect = vista.rectTransform.rect;
            var rayo = visor.ViewportPointToRay(new Vector3(Mathf.InverseLerp(rect.xMin, rect.xMax, local.x),
                Mathf.InverseLerp(rect.yMin, rect.yMax, local.y), 0f));
            var punto = Physics.Raycast(rayo, out var impacto, 400f) ? impacto.point : rayo.origin;
            string escena = SceneManager.GetActiveScene().path;
            int cercana = datosApps.marcas.FindIndex(m => m.escena == escena &&
                Vector2.Distance(new Vector2(m.posicion.x,m.posicion.z),new Vector2(punto.x,punto.z)) < zoomMapa * .07f);
            if (cercana >= 0) datosApps.marcas.RemoveAt(cercana);
            else datosApps.marcas.Add(new MarcaTelefono { escena = escena, posicion = punto });
            GuardarAplicaciones();
            DibujarApp();
            return true;
        }
        DejarTextoApp();
        return false;
    }

    void ActualizarAplicacion()
    {
        if (pantalla != Pantalla.Aplicacion) return;
        if (guardarNotaEn > 0f && Time.unscaledTime >= guardarNotaEn) GuardarAplicaciones();
        animacionApp = Mathf.MoveTowards(animacionApp, salidaApp != null ? 0f : 1f, Time.unscaledDeltaTime * 7f);
        paginaAplicacion.transform.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, Mathf.SmoothStep(0f, 1f, animacionApp));
        if (transicionApp != null) transicionApp.alpha = animacionApp;
        if (salidaApp != null && animacionApp <= 0f)
        {
            var destino = salidaApp;
            salidaApp = null;
            destino();
            return;
        }
        if (relojApp != null && Time.unscaledTime >= siguienteReloj)
        {
            relojApp.text = DateTime.Now.ToString("HH:mm   ·   d MMM");
            siguienteReloj = Time.unscaledTime + 1f;
        }
        if (destello != null) destello.color = new Color(1, 1, 1, Mathf.Clamp01((flashHasta - Time.unscaledTime) * 6f));
        if (visor == null || !visor.enabled || presentacion.Pantalla == null) return;
        if (app == App.Camara)
        {
            Transform pantallaFisica = presentacion.Pantalla;
            Vector3 direccion = Vector3.Lerp(jugador.transform.forward, pantallaFisica.forward, 0.28f);
            visor.transform.SetPositionAndRotation(pantallaFisica.position + pantallaFisica.forward * .035f,
                Quaternion.LookRotation(direccion, jugador.transform.up));
        }
        else if (app == App.Mapa)
        {
            visor.transform.SetPositionAndRotation(jugador.transform.position + Vector3.up * 80f,
                Quaternion.LookRotation(Vector3.down, Vector3.forward));
            foreach (var marca in marcasVisibles)
            {
                Vector3 uv = visor.WorldToViewportPoint(marca.posicion);
                marca.icono.gameObject.SetActive(uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1);
                marca.icono.anchorMin = marca.icono.anchorMax = new Vector2(uv.x, uv.y);
            }
        }
    }

    void DibujarApp()
    {
        DejarTextoApp();
        foreach (Transform hijo in paginaAplicacion.transform) { hijo.gameObject.SetActive(false); Destroy(hijo.gameObject); }
        botonesApp.Clear();
        marcasVisibles.Clear();
        vista = null;
        destello = null;
        Transform raiz = paginaAplicacion.transform;
        relojApp = NuevoTexto("Estado", raiz, new Rect(194, 92, 396, 65), 34, TextAnchor.MiddleLeft, Color.white, true);
        relojApp.text = DateTime.Now.ToString("HH:mm   ·   d MMM");
        NuevoTexto("Indicadores", raiz, new Rect(605, 92, 220, 65), 31, TextAnchor.MiddleRight, Color.white, false).text = "▮▮▮   100%";
        string titulo = app switch { App.Bloqueo => "Wrong Day", App.Alta => "Nuevo contacto", App.Detalle => "Nota",
            App.Foto => "Fotografía", App.Camara => "Cámara", App.Musica => "Música", _ => app.ToString() };
        TextoApp(titulo, 166, 75, 59);
        if (app == App.Bloqueo)
        {
            TextoApp(DateTime.Now.ToString("dddd, d MMMM"), 425, 95, 46);
            BotonApp("Desbloquear", 1150, () => SalirConTransicion(() => IrA(Pantalla.Inicio)));
            if (!string.IsNullOrEmpty(llamada)) BotonApp("Ver llamada", 1010, () => AbrirAplicacion(App.Llamadas));
            return;
        }

        BotonApp("‹ Atrás", new Rect(193, 1365, 300, 72), () => SalirConTransicion(VolverApp));
        BotonApp("Inicio", new Rect(523, 1365, 305, 72), () => SalirConTransicion(() => IrA(Pantalla.Inicio)));
        switch (app)
        {
            case App.Camara: DibujarCamara(); break;
            case App.Galeria: DibujarGaleria(); break;
            case App.Foto:
                MostrarFoto(raiz, new Rect(193, 285, 635, 730), CargarFoto(fotoActual));
                BotonApp("Eliminar foto", 1150, () => ConfirmarApp("Eliminar esta foto", EliminarFoto));
                break;
            case App.Mapa: DibujarMapa(); break;
            case App.Notas: DibujarNotas(); break;
            case App.Detalle:
                CampoApp("Título", 285, 112, notaActual.titulo, v => { notaActual.titulo = v; guardarNotaEn = Time.unscaledTime + .45f; });
                CampoApp("Contenido", 450, 635, notaActual.contenido, v => { notaActual.contenido = v; guardarNotaEn = Time.unscaledTime + .45f; });
                BotonApp("Eliminar nota", 1160, () => ConfirmarApp("Eliminar esta nota", () => { datosApps.notas.Remove(notaActual); GuardarAplicaciones(); AbrirAplicacion(App.Notas); }));
                break;
            case App.Llamadas: DibujarLlamadas(); break;
            case App.Misiones:
                var misiones = Progreso.Instancia.MisionesConEstado("activa").Select(m => (m, "Activa"))
                    .Concat(Progreso.Instancia.MisionesConEstado("completada").Select(m => (m, "Completada"))).ToList();
                ListaApp(misiones.Count, 4, (i, y) => {
                    var (m, estado) = misiones[i];
                    string objetivos = m.objetivos != null && m.objetivos.Count > 0
                        ? string.Join("\n", m.objetivos.Select((o, j) =>
                            (Progreso.Instancia.ObjetivoCompletado(m.id, j) ? "✓ " : "○ ") + o))
                        : m.descripcion;
                    BotonApp((datosApps.mision == m.id ? "• " : "") + m.titulo + "\n" + estado + " · " + objetivos,
                        new Rect(190, y, 640, 202), () => { datosApps.mision = datosApps.mision == m.id ? null : m.id; GuardarAplicaciones(); DibujarApp(); });
                }, "Sin misiones registradas");
                break;
            case App.Avisos:
                var avisos = contactos.Where(c => c.sinLeer > 0).ToList();
                ListaApp(avisos.Count, 6, (i,y) => BotonApp(avisos[i].nombre + " · " + avisos[i].sinLeer + " sin leer", y,
                    () => AbrirChat(contactos.IndexOf(avisos[i]))), "Estás al día");
                break;
            case App.Musica: DibujarMusica(); break;
            case App.Ajustes:
                BotonApp("Fondo · " + nombresTema[tema], 310, () => { tema = (tema + 1) % tonosInicio.Length; MarcarCambio(); DibujarApp(); });
                BotonApp("Sonidos · " + (datosApps.sonidos ? "Sí" : "No"), 460, () => { datosApps.sonidos = !datosApps.sonidos; CambiarAjustes(); });
                BotonApp("Avisos · " + (datosApps.notificaciones ? "Sí" : "No"), 610, () => { datosApps.notificaciones = !datosApps.notificaciones; CambiarAjustes(); });
                AjusteApp("Volumen", datosApps.volumen, 790, v => datosApps.volumen = v, 0f);
                AjusteApp("Brillo", datosApps.brillo, 980, v => datosApps.brillo = v, 0.35f);
                break;
            case App.Alta:
                CampoApp("Nombre", 330, 125, nombreNuevo, v => nombreNuevo = v);
                CampoApp("Número", 520, 125, numeroNuevo, v => numeroNuevo = v);
                BotonApp("Guardar contacto", 730, () => {
                    string n = numeroNuevo.Trim(); string nombre = nombreNuevo.Trim();
                    if (n.Length == 0 || nombre.Length == 0 || BuscarContactoPorId(n) != null) { TextoApp("Introduce un nombre y número únicos", 865, 90, 30); return; }
                    contactos.Insert(0, new Contacto { id = n, nombre = nombre }); nombreNuevo = numeroNuevo = "";
                    MarcarCambio(); IrA(Pantalla.Contactos);
                });
                break;
        }
    }

    void CambiarAjustes()
    {
        reproductor.volume = datosApps.volumen;
        AplicarBrillo();
        GuardarAplicaciones();
        DibujarApp();
    }

    void AjusteApp(string nombre, float valor, int y, Action<float> cambiar, float minimo)
    {
        TextoApp(nombre + " · " + Mathf.RoundToInt(valor * 100) + "%", y, 66, 34);
        BotonApp("−", new Rect(190,y+70,302,70), () => { cambiar(Mathf.Max(minimo, valor - .1f)); CambiarAjustes(); });
        BotonApp("+", new Rect(526,y+70,302,70), () => { cambiar(Mathf.Min(1f, valor + .1f)); CambiarAjustes(); });
    }

    void DibujarNotas()
    {
        ListaApp(datosApps.notas.Count, 5, (i,y) => BotonApp(datosApps.notas[i].titulo, y, () => { notaActual = datosApps.notas[i]; AbrirAplicacion(App.Detalle); }), "Sin notas");
        BotonApp("Nueva nota", 1210, () => { AñadirNota("Nueva nota", ""); notaActual = datosApps.notas[datosApps.notas.Count-1]; AbrirAplicacion(App.Detalle); });
    }

    void DibujarLlamadas()
    {
        if (!string.IsNullOrEmpty(llamada))
        {
            TextoApp((conectada ? "En llamada" : entrante ? "Llamada entrante" : "Llamada saliente") + "\n" +
                (BuscarContactoPorId(llamada)?.nombre ?? llamada), 390, 250, 49);
            if (entrante) BotonApp("Aceptar", 850, () => EstadoLlamada("aceptada"));
            BotonApp(entrante ? "Rechazar" : "Finalizar", 1030, () => EstadoLlamada(entrante ? "rechazada" : "finalizada"));
            return;
        }
        CampoApp("Número", 265, 120, numeroMarcado, v => numeroMarcado = v);
        for (int i=0;i<10;i++)
        {
            int digito=(i+1)%10;
            BotonApp(digito.ToString(), new Rect(190+i%3*217,435+i/3*115,205,100),
                () => { if (numeroMarcado.Length < 24) numeroMarcado += digito; DibujarApp(); });
        }
        BotonApp("Borrar", new Rect(407,780,205,100), () => { if (numeroMarcado.Length > 0) numeroMarcado=numeroMarcado.Substring(0,numeroMarcado.Length-1); DibujarApp(); });
        BotonApp("Llamar", 910, () => { if (string.IsNullOrWhiteSpace(numeroMarcado)) return; llamada=numeroMarcado.Trim(); entrante=conectada=false; EstadoLlamada("saliente"); });
        if (contactos.Count > 0)
        {
            var c = contactos[paginaApp % contactos.Count];
            BotonApp(c.nombre, 1055, () => { numeroMarcado = c.id; DibujarApp(); });
            BotonApp("Siguiente contacto", 1180, () => { paginaApp++; DibujarApp(); });
        }
    }

    void DibujarMusica()
    {
        if (canciones.Length == 0) { TextoApp("Sin pistas disponibles", 380, 90, 38); return; }
        ListaApp(canciones.Length, 4, (i,y) => BotonApp(canciones[i].name, y, () => Reproducir(i)), "Sin pistas");
        BotonApp(reproductor.isPlaying ? "Pausa" : "Reproducir", 1035, () => {
            if (reproductor.isPlaying) reproductor.Pause();
            else if (reproductor.clip != null) reproductor.UnPause();
            else Reproducir(pista);
            DibujarApp();
        });
        BotonApp("Anterior", new Rect(190,1160,304,84), () => Reproducir(pista - 1));
        BotonApp("Siguiente", new Rect(525,1160,305,84), () => Reproducir(pista + 1));
    }

    void Reproducir(int indice)
    {
        pista = (indice + canciones.Length) % canciones.Length;
        reproductor.clip = canciones[pista];
        reproductor.Play();
        DibujarApp();
    }

    void AbrirVisor(bool mapa)
    {
        if (visor == null)
        {
            var objeto = new GameObject("Visor del teléfono", typeof(Camera));
            objeto.transform.SetParent(transform, false);
            visor = objeto.GetComponent<Camera>();
            captura = new RenderTexture(640, 640, 24);
            visor.targetTexture = captura;
            visor.nearClipPlane = .055f;
            visor.farClipPlane = 350f;
            visor.depth = -20f;
        }
        // Excluye la pantalla y el cuerpo del dispositivo para evitar que se filmen a sí mismos.
        visor.cullingMask = presentacion.Camara.cullingMask & ~(1 << canvasObj.layer);
        visor.orthographic = mapa;
        visor.orthographicSize = zoomMapa;
        visor.fieldOfView = zoomFoto;
        visor.enabled = true;
        MostrarFoto(paginaAplicacion.transform, new Rect(190, 285, 640, 640), captura);
    }

    void DibujarCamara()
    {
        AbrirVisor(false);
        destello = CrearImagen("Flash", paginaAplicacion.transform, new Rect(190,285,640,640), Color.clear);
        BotonApp("− Zoom", new Rect(191,960,300,84), () => { zoomFoto=Mathf.Min(78,zoomFoto+8); visor.fieldOfView=zoomFoto; });
        BotonApp("+ Zoom", new Rect(522,960,305,84), () => { zoomFoto=Mathf.Max(20,zoomFoto-8); visor.fieldOfView=zoomFoto; });
        BotonApp("Tomar foto", 1090, TomarFoto);
        BotonApp("Galería", 1210, () => AbrirAplicacion(App.Galeria));
    }

    void TomarFoto()
    {
        if (captura == null || !captura.IsCreated()) return;
        var anterior = RenderTexture.active;
        var foto = new Texture2D(captura.width, captura.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = captura;
            foto.ReadPixels(new Rect(0,0,captura.width,captura.height),0,0);
            foto.Apply();
            Directory.CreateDirectory(RutaFotos);
            File.WriteAllBytes(Path.Combine(RutaFotos, DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + Guid.NewGuid().ToString("N").Substring(0,6) + ".jpg"), foto.EncodeToJPG(85));
            flashHasta = Time.unscaledTime + .16f;
            if (datosApps.sonidos && sonidoNotificacion != null) audioFuente.PlayOneShot(sonidoNotificacion, datosApps.volumen);
        }
        catch (IOException e) { Debug.LogWarning("[Móvil] Foto: " + e.Message); }
        finally { RenderTexture.active = anterior; Destroy(foto); }
    }

    Texture2D CargarFoto(string archivo)
    {
        if (cacheFotos.TryGetValue(archivo, out var textura)) return textura;
        if (!File.Exists(archivo)) return null;
        if (cacheFotos.Count >= 16)
        {
            string antigua = cacheFotos.Keys.First();
            Destroy(cacheFotos[antigua]);
            cacheFotos.Remove(antigua);
        }
        textura = new Texture2D(2, 2);
        if (!textura.LoadImage(File.ReadAllBytes(archivo), true)) { Destroy(textura); return null; }
        cacheFotos[archivo] = textura;
        return textura;
    }

    void DibujarGaleria()
    {
        var fotos = Directory.Exists(RutaFotos) ? Directory.GetFiles(RutaFotos, "*.jpg").OrderByDescending(f=>f).ToArray() : Array.Empty<string>();
        if (fotos.Length == 0) { TextoApp("Aún no hay fotos", 440, 100, 39); return; }
        paginaApp = Mathf.Clamp(paginaApp, 0, (fotos.Length-1)/6);
        for (int i=0;i<6 && paginaApp*6+i<fotos.Length;i++)
        {
            string archivo=fotos[paginaApp*6+i];
            var miniatura=MostrarFoto(paginaAplicacion.transform,new Rect(190+i%2*324,290+i/2*301,306,284),CargarFoto(archivo));
            botonesApp.Add((miniatura.rectTransform, () => { fotoActual=archivo; AbrirAplicacion(App.Foto); }));
        }
        PaginacionApp(fotos.Length, 6);
    }

    void EliminarFoto()
    {
        try
        {
            File.Delete(fotoActual);
            if (cacheFotos.Remove(fotoActual, out var textura)) Destroy(textura);
            AbrirAplicacion(App.Galeria);
        }
        catch (IOException e) { Debug.LogWarning("[Móvil] Eliminar foto: " + e.Message); }
    }

    void DibujarMapa()
    {
        AbrirVisor(true);
        AgregarMarcaVisual(jugador.transform.position, new Color(.38f,.81f,1));
        string escena = SceneManager.GetActiveScene().path;
        foreach (var marca in datosApps.marcas)
            if (marca.escena == escena) AgregarMarcaVisual(marca.posicion, new Color(1f,.71f,.32f));
        BotonApp("− Zoom", new Rect(191,965,300,84), () => { zoomMapa=Mathf.Min(100,zoomMapa+5); visor.orthographicSize=zoomMapa; });
        BotonApp("+ Zoom", new Rect(523,965,304,84), () => { zoomMapa=Mathf.Max(8,zoomMapa-5); visor.orthographicSize=zoomMapa; });
        TextoApp("Pulsa en el mapa para marcar", 1070, 57, 31);
        BotonApp("Quitar última marca", 1180, () => {
            int i=datosApps.marcas.FindLastIndex(m=>m.escena==escena);
            if (i>=0) datosApps.marcas.RemoveAt(i);
            GuardarAplicaciones(); DibujarApp();
        });
    }

    void AgregarMarcaVisual(Vector3 posicion, Color color)
    {
        var marca = CrearImagen("Marcador", vista.transform, new Rect(0,0,16,16), color);
        marca.sprite = spriteCirculo;
        marca.rectTransform.anchorMin = marca.rectTransform.anchorMax = new Vector2(.5f,.5f);
        marca.rectTransform.sizeDelta = new Vector2(18,18) * k;
        marca.rectTransform.anchoredPosition = Vector2.zero;
        marcasVisibles.Add((marca.rectTransform, posicion));
    }

    RawImage MostrarFoto(Transform padre, Rect region, Texture textura)
    {
        var zona = Zona(padre, "Imagen", region);
        vista = zona.gameObject.AddComponent<RawImage>();
        vista.texture = textura;
        vista.raycastTarget = false;
        return vista;
    }

    void ListaApp(int cantidad, int porPagina, Action<int,int> fila, string vacio)
    {
        if (cantidad == 0) { TextoApp(vacio, 390, 90, 36); return; }
        paginaApp = Mathf.Clamp(paginaApp,0,(cantidad-1)/porPagina);
        int salto = 865 / porPagina;
        for(int i=0;i<porPagina && paginaApp*porPagina+i<cantidad;i++) fila(paginaApp*porPagina+i,285+i*salto);
        PaginacionApp(cantidad,porPagina);
    }

    void PaginacionApp(int cantidad, int porPagina)
    {
        if (paginaApp>0) BotonApp("Anterior",new Rect(190,1150,300,75),()=>{paginaApp--;DibujarApp();});
        if ((paginaApp+1)*porPagina<cantidad) BotonApp("Siguiente",new Rect(530,1150,300,75),()=>{paginaApp++;DibujarApp();});
    }

    void ConfirmarApp(string titulo, Action confirmar)
    {
        DibujarApp();
        botonesApp.Clear();
        CrearImagen("Confirmación",paginaAplicacion.transform,new Rect(162,250,706,1070),new Color(.07f,.12f,.19f));
        TextoApp(titulo, 495, 120, 44);
        BotonApp("Eliminar", 745, confirmar);
        BotonApp("Cancelar", 882, DibujarApp);
    }

    void CampoApp(string etiqueta, int y, int alto, string valor, Action<string> editar)
    {
        TextoApp(etiqueta,y-58,56,33);
        var fondoCampo = CrearImagen(etiqueta,paginaAplicacion.transform,new Rect(190,y,640,alto),new Color(.15f,.22f,.31f));
        var texto = NuevoTexto("Valor", fondoCampo.transform,new Rect(25,20,974,1490),36,TextAnchor.UpperLeft,Color.white,false);
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.text = valor ?? "";
        botonesApp.Add((fondoCampo.rectTransform,()=>{
            DejarTextoApp(); entradaApp=Keyboard.current; textoAplicacion=texto; alEscribir=editar;
            if (entradaApp!=null) entradaApp.onTextInput+=EscribirApp;
        }));
    }

    void TextoApp(string texto, int y, int alto, int tamaño)
    {
        NuevoTexto(texto,paginaAplicacion.transform,new Rect(190,y,640,alto),tamaño,TextAnchor.MiddleLeft,Color.white,true).text=texto;
    }

    void BotonApp(string texto, int y, Action accion) => BotonApp(texto,new Rect(190,y,640,100),accion);
    void BotonApp(string texto, Rect rect, Action accion)
    {
        var fondoBoton = CrearImagen(texto,paginaAplicacion.transform,rect,new Color(.16f,.25f,.35f));
        Redondear(fondoBoton,14);
        var rotulo = NuevoTexto("Etiqueta",fondoBoton.transform,new Rect(25,0,974,H),35,TextAnchor.MiddleCenter,Color.white,true);
        rotulo.horizontalOverflow = HorizontalWrapMode.Wrap;
        rotulo.text=texto;
        botonesApp.Add((fondoBoton.rectTransform,accion));
    }

    void OnDestroy()
    {
        CerrarAplicacion();
        if (reproductor != null && Progreso.Existe) Progreso.Instancia.AntesDeGuardar -= GuardarAplicaciones;
        if (captura != null) { captura.Release(); Destroy(captura); }
        foreach (var foto in cacheFotos.Values) Destroy(foto);
    }
}
