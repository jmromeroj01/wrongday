using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LocalesCiudad : MonoBehaviour
{
    [SerializeField] CamaraPrimeraPersona jugador;
    [SerializeField] Transform[] fachadas;
    [Tooltip("Puerta de cada local (mismo orden que los nombres). Si está vacía se usa la puerta de cajas de siempre.")]
    [SerializeField] GameObject[] puertasEntrada;
    [Header("Casa del protagonista (opcional)")]
    [Tooltip("Cama de la casa del protagonista: se duerme y se guarda en ella, y ahí se despierta. Vacío = solo 'Mi piso'.")]
    [SerializeField] Transform camaCasa;
    [Tooltip("Sillón de la casa del protagonista para descansar una hora")]
    [SerializeField] Transform sillonCasa;
    int accionCasa = -1;   // 6 = dormir, 7 = descansar (las mismas acciones que en "Mi piso")
    const string Encargo = "noche-de-ensayo";
    const string Favor = "pedido-del-bar";
    const int Taller=5, Cafeteria=6, Estacion=7, Hospital=8, Comisaria=9;
    const int MiPiso=4;
    static readonly string[] Nombres = { "Bar El Cruce", "Máscaras", "Armería", "Banco Central", "Mi piso",
        "Taller La Nave","Café del Norte","Estación Oeste","Hospital municipal","Comisaría" };
    static readonly Vector3[] Puertas =
    {
        new(47.9f, .22f, 51.5f), new(68.55f, .22f, 85.9f),
        new(90f, .22f, 68.55f), new(111.5f, .22f, 15.9f), new(68.55f,.22f,26.8f),
        new(328.5f,.22f,40.8f), new(90.6f,.22f,111.4f), new(26.85f,.22f,68.45f),
        new(196.83f,.22f,9f), new(287f,.22f,171.1f)
    };
    static readonly Vector3[] HaciaCalle = { Vector3.forward, Vector3.left, Vector3.back, Vector3.right, Vector3.left,
        Vector3.left,Vector3.forward,Vector3.back,Vector3.back,Vector3.left };
    static readonly Color[] Acentos =
    {
        new(.54f,.28f,.12f), new(.61f,.39f,.17f), new(.29f,.39f,.43f), new(.32f,.46f,.41f), new(.51f,.42f,.3f),
        new(.65f,.30f,.11f),new(.31f,.43f,.26f),new(.22f,.34f,.53f),
        new(.27f,.53f,.49f),new(.24f,.38f,.56f)
    };
    readonly Vector3[] interiores = new Vector3[Nombres.Length];
    readonly Vector3[] accesos = new Vector3[Nombres.Length];
    ObjetoInventario[] armas, mascaras;
    Material madera, pared, metal;
    readonly Material[] coloresLocales = new Material[Nombres.Length];
    static Material rotulos;
    static readonly Vector3 Cama = new(-3.15f,0,2.65f);
    bool vencioNoche, durmiendo;
    CharacterController controlador;
    Camera ojos;
    EscenaServicio escenaServicio;
    GUIStyle titulo, indicacion;
    int dentro = -1, cerca = -1;
    bool panel;
    int plazaTaller;
    public static bool EnRefrigerio => Progreso.Existe &&
        Progreso.Instancia.Contador("refrigerio-hasta") > Progreso.Instancia.MinutoActual;
    string aviso;
    float hasta;
    float fundidoAlDespertar;
    static LocalesCiudad activa;

    void Awake()
    {
        activa = this;
        controlador = jugador.GetComponent<CharacterController>();
        ojos = jugador.cameraHolder.GetComponentInChildren<Camera>();
        escenaServicio = gameObject.AddComponent<EscenaServicio>();
        var objetos = Resources.LoadAll<ObjetoInventario>("Inventario");
        armas = objetos.Where(o => o.categoria == CategoriaObjeto.Armas && !o.propPistola)
            .OrderBy(o => o.nombre).ToArray();
        mascaras = objetos.Where(o => o.categoria == CategoriaObjeto.Mascaras)
            .OrderBy(o => o.nombre).ToArray();
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        madera = MaterialDe(shader, new Color(.38f,.21f,.12f));
        pared = MaterialDe(shader, new Color(.66f,.57f,.45f));
        metal = MaterialDe(shader, new Color(.18f,.21f,.23f));
        for (int i = 0; i < interiores.Length; i++) Construir(i, shader);
        Progreso.Instancia.AlAvanzarTiempo += RevisarHora;
    }

    static Material MaterialDe(Shader shader, Color color) => new Material(shader) { color = color };

    void Construir(int local, Shader shader)
    {
        Vector3 origen = new(50 + local * 24, -22, 60);
        interiores[local] = origen;
        var raiz = new GameObject(Nombres[local]);
        raiz.transform.SetParent(transform, false);
        raiz.transform.position = origen;
        var acento = coloresLocales[local] = MaterialDe(shader, Acentos[local]);
        Caja(raiz.transform, "Suelo", new(0,-.15f,0),new(11,.3f,12),madera);
        Caja(raiz.transform, "Techo", new(0,3.1f,0),new(11,.2f,12),pared);
        for (int signo = -1; signo <= 1; signo += 2)
        {
            Caja(raiz.transform, "Pared", new(signo*5.5f,1.5f,0),new(.2f,3,12),pared);
            if(local!=3 || signo<0) Caja(raiz.transform, "Pared", new(0,1.5f,signo*6),new(11,3,.2f),pared);
        }
        var salidaLocal = Caja(raiz.transform, "Salida", new(0,1.05f,-5.87f),new(1.45f,2.1f,.12f),acento);
        GameObject modeloSalida = ModeloPuerta(local);
        if (modeloSalida != null && local != 3)
        {
            // Por dentro la puerta es solo decorativa: para salir se sigue usando E como siempre
            salidaLocal.GetComponent<Renderer>().enabled = false;
            var puertaSalida = Instantiate(modeloSalida,raiz.transform);
            puertaSalida.name = "Puerta de salida";
            puertaSalida.transform.SetLocalPositionAndRotation(new Vector3(0,0,-5.87f),Quaternion.Euler(0,180,0));
            var control = puertaSalida.GetComponent<PuertaInteractiva>();
            if (control != null) Destroy(control);
        }
        // Sin cartel de "SALIDA" encima de la puerta
        if (local!=4)
        {
            Caja(raiz.transform, "Mostrador", new(0,.54f,3.15f),new(6,1.08f,.85f),acento);
            Caja(raiz.transform, "Encimera", new(0,1.1f,3.15f),new(6.15f,.12f,.99f),madera);
        }
        if(local==3) Texto(raiz.transform,Nombres[local],new(0,2.63f,-5.77f),180,.085f);
        else if (DecoracionLocales.DecoraInterior(local))
            DecoracionLocales.Letrero(raiz.transform, Nombres[local], new Vector3(0, 2.62f, 5.84f), 3.4f, .55f,
                new Color(.12f, .12f, .13f), new Color(.95f, .9f, .78f));
        else Texto(raiz.transform,Nombres[local],new(0,2.62f,5.73f),0,.085f);
        for (int i = -1; i <= 1; i++)
        {
            var lampara = new GameObject("Luz del local");
            lampara.transform.SetParent(raiz.transform,false);
            lampara.transform.localPosition = new Vector3(i*3.3f,2.7f,i==0 ? 2.8f : -2.5f);
            var luz = lampara.AddComponent<Light>();
            luz.color = new Color(1,.85f,.68f);
            luz.range = 8f;
            luz.intensity = 5f;
        }
        bool decorado = DecoracionLocales.DecoraInterior(local);
        if (!decorado && (local == 0 || local == Cafeteria || local == Estacion))
        {
            for (int i = 0; i < 4; i++)
            {
                float x = i<2 ? -3.6f : 3.6f, z = i%2==0 ? -2.8f : .4f;
                if(local!=Estacion)
                {
                    Caja(raiz.transform,"Mesa",new(x,.85f,z),new(1.2f,.12f,1.2f),madera);
                    Caja(raiz.transform,"Pata",new(x,.4f,z),new(.18f,.8f,.18f),metal);
                }
                Caja(raiz.transform,"Banco",new(x,.28f,z-1.05f),new(1.1f,.56f,.52f),acento);
            }
        }
        if(local==Taller && !decorado)
        {
            var t=raiz.transform;
            for(int lado=-1;lado<=1;lado+=2)
            {
                Caja(t,"Banco de trabajo",new(lado*3.51f,.61f,.25f),new(1.1f,1.22f,3.5f),metal);
                Caja(t,"Cajonera",new(lado*4.65f,.55f,-2.85f),new(1.1f,1.1f,1.45f),acento);
                for(int i=0;i<4;i++) Caja(t,"Herramienta",new(lado*3.51f,1.26f,(i-1.5f)*.53f),new(.41f,.06f,.14f),acento);
            }
        }
        if (local == 2)
        {
            var productos = armas;
            Caja(raiz.transform,"Panel de exposición",new(0,1.66f,5.66f),new(8,1.5f,.16f),metal);
            for (int i = 0; i < productos.Length; i++)
            {
                if (productos[i].modelo == null) continue;
                float x = (i-(productos.Length-1)*.5f)*1.75f;
                Caja(raiz.transform,"Repisa",new(x,1.3f,5.27f),new(1.2f,.12f,.76f),madera);
                var muestra = Instantiate(productos[i].modelo,raiz.transform);
                muestra.transform.SetLocalPositionAndRotation(new Vector3(x,1.64f,5.16f),
                    Quaternion.Euler(local == 1 ? 0 : -18, local == 1 ? 180 : 90,0));
                foreach (var colision in muestra.GetComponentsInChildren<Collider>()) colision.enabled = false;
                foreach (var cuerpo in muestra.GetComponentsInChildren<Rigidbody>()) cuerpo.isKinematic = true;
                Texto(raiz.transform,productos[i].nombre,new(x,1.13f,5.02f),0,.041f);
            }
        }
        if (local == 1 && jugador.mascara != null)
        {
            jugador.mascara.gameObject.SetActive(false);
        }
        if (local == 3) gameObject.AddComponent<OperacionesCiudad>().Inicializar(jugador,raiz.transform);
        if (local == Hospital || local == Comisaria)
        {
            var t = raiz.transform;
            Texto(t,local == Hospital ? "C O N S U L T A   0 1" : "A T E N C I Ó N   A L   C I U D A D A N O",
                new(0,1.98f,5.71f),0,.055f);
            foreach (int signo in new[] { -1, 1 })
            {
                if (decorado) break;   // los bancos y archivadores los pone DecoracionLocales
                Caja(t,"Asiento de espera",new(signo*3.81f,.29f,-.25f),new(1.40f,.58f,2.1f),acento);
                Caja(t,"Respaldo",new(signo*4.42f,.75f,-.25f),new(.18f,.58f,2.1f),metal);
                Caja(t,"Zócalo",new(signo*5.37f,.13f,0),new(.1f,.26f,11.6f),acento);
            }
            if (!decorado)
                Caja(t,local == Hospital ? "Archivador de consulta" : "Registro",
                    new(-3.7f,.82f,4.4f),new(1.36f,1.64f,.76f),metal);
        }
        if (local==4)
        {
            var t=raiz.transform;
            Caja(t,"Somier",Cama+Vector3.up*.23f,new(1.6f,.46f,2.3f),madera);
            Caja(t,"Colchón",Cama+Vector3.up*.56f,new(1.53f,.23f,2.22f),pared);
            Caja(t,"Edredón",Cama+new Vector3(0,.69f,-.26f),new(1.54f,.085f,1.64f),acento);
            Caja(t,"Almohada",Cama+new Vector3(0,.74f,.73f),new(.85f,.13f,.4f),pared);
            Caja(t,"Cabecero",Cama+new Vector3(0,.75f,1.13f),new(1.68f,1.2f,.11f),madera);
            if (!decorado)
            {
                Caja(t,"Armario",new(4.44f,1.04f,3.72f),new(1.28f,2.08f,1.56f),madera);
                Caja(t,"Mesa",new(3.69f,.44f,-.6f),new(1.55f,.88f,.8f),madera);
                Caja(t,"Sillón",new(2.86f,.37f,-3.14f),new(1.18f,.74f,.93f),acento);
                Caja(t,"Respaldo",new(2.86f,.86f,-3.56f),new(1.18f,.48f,.16f),acento);
            }
            Caja(t,"Alfombra",new(0,.018f,-.1f),new(2.69f,.036f,2.35f),acento).GetComponent<Collider>().enabled=false;
        }

        DecoracionLocales.Interior(local, raiz.transform);
        RotularPuerta(local, acento);
    }

    void RotularPuerta(int local, Material acento)
    {
        Vector3 calle = HaciaCalle[local];
        Vector3 acera = Puertas[local];
        Transform edificio = fachadas != null && local < fachadas.Length ? fachadas[local] : null;
        if (local == Hospital || local == Comisaria)
            edificio = GameObject.Find(local == Hospital ? "Building_Hospital" : "Building_Comisaria")?.transform;
        if ((local == Hospital || local == Comisaria) && edificio == null)
        {
            accesos[local] = new Vector3(0,-10000,0);
            return;
        }
        // Con la casa del protagonista (el chalet) su casa es esa: el piso del centro no tiene puerta ni entrada
        if (local == MiPiso && camaCasa != null)
        {
            accesos[local] = new Vector3(0,-10000,0);
            return;
        }
        var rayo = new Ray(acera + calle * 4f + Vector3.up, -calle);
        Vector3 paredExterior = acera - calle * 2.5f;
        Vector3 normal = calle;
        float distancia = 25f;
        if (edificio != null)
        {
            Vector3 lado = Vector3.Cross(Vector3.up,calle);
            float puntuacion = float.PositiveInfinity;
            foreach (var collider in edificio.GetComponentsInChildren<Collider>())
                foreach (float ajuste in new[] { 0f, -.65f, .65f, -1.3f, 1.3f })
                {
                    var candidato = new Ray(rayo.origin+lado*ajuste,rayo.direction);
                    if (!collider.Raycast(candidato,out var hit,distancia) || Mathf.Abs(hit.normal.y)>=.25f
                        || Vector3.Dot(hit.normal,calle)<=.7f) continue;
                    float valor = hit.distance+Mathf.Abs(ajuste)*2.5f;
                    if (valor>=puntuacion) continue;
                    puntuacion = valor;
                    paredExterior = new Vector3(hit.point.x,acera.y,hit.point.z);
                    normal = hit.normal;
                }
        }
        accesos[local] = paredExterior + normal * 1.1f;
        var entrada = new GameObject("Puerta · "+Nombres[local]);
        entrada.transform.SetParent(transform,false);
        entrada.transform.SetPositionAndRotation(paredExterior + normal * .11f,Quaternion.LookRotation(-normal));
        GameObject modelo = ModeloPuerta(local);
        if (modelo == null)
        {
            Caja(entrada.transform,"Marco de entrada",new(0,.98f,.04f),new(1.35f,1.96f,.10f),metal)
                .GetComponent<Collider>().enabled = false;
            Caja(entrada.transform,"Hoja de puerta",new(0,.93f,-.035f),new(1.18f,1.85f,.08f),madera)
                .GetComponent<Collider>().enabled = false;
            DecoracionLocales.Fachada(local, entrada.transform);
            return;
        }
        // Puerta del pack: se abre sola al acercarse y se entra con E como siempre.
        // Detrás va un fondo oscuro para que al abrirse parezca que hay un recibidor.
        bool doble = DecoracionLocales.PuertaDoble(local);
        float anchoHueco = doble ? 2.2f : 1.02f;
        Caja(entrada.transform,"Recibidor oscuro",new(0,1.05f,.05f),new(anchoHueco,2.1f,.04f),Oscuro())
            .GetComponent<Collider>().enabled = false;
        if (!doble) CrearHoja(local, modelo, entrada.transform, 0f, false);
        else
        {
            // Dos hojas: la izquierda normal y la derecha girada, para que cada una tenga la bisagra en su lado
            CrearHoja(local, modelo, entrada.transform, -.56f, false);
            CrearHoja(local, modelo, entrada.transform, .56f, true);
        }
        // Sin carteles flotantes: el nombre va en el letrero físico de la fachada
        DecoracionLocales.Fachada(local, entrada.transform);
    }

    void CrearHoja(int local, GameObject modelo, Transform entrada, float x, bool girada)
    {
        var puerta = Instantiate(modelo, entrada);
        puerta.name = girada ? "Puerta (hoja derecha)" : "Puerta";
        Quaternion giro = girada ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
        puerta.transform.SetLocalPositionAndRotation(new Vector3(x, 0, -.02f), giro);
        var control = puerta.GetComponent<PuertaInteractiva>();
        if (control != null)
        {
            control.abrirAlAcercarse = true;
            // Girada 180°, la hoja derecha tiene que abrir en sentido contrario para ir también hacia dentro
            if (girada) control.anguloAbierta = -control.anguloAbierta;
        }
        if (DecoracionLocales.PuertaDeCristal(local))
        {
            Transform hoja = puerta.transform.Find("Door");
            if (hoja != null)
            {
                Renderer pintor = hoja.GetComponent<Renderer>();
                if (pintor != null) pintor.sharedMaterial = DecoracionLocales.Cristal();
            }
        }
    }

    GameObject ModeloPuerta(int local)
    {
        if (puertasEntrada == null || local >= puertasEntrada.Length) return null;
        return puertasEntrada[local];
    }

    Material oscuro;
    Material Oscuro()
    {
        if (oscuro == null) oscuro = MaterialDe(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"), new Color(.03f,.025f,.02f));
        return oscuro;
    }

    public static int CantidadLocales => Nombres.Length;
    public static string NombreLocal(int indice) => Nombres[indice];
    public static Vector3 PuntoLocal(int indice)
    {
        if (activa == null) return Puertas[indice];
        if (indice == MiPiso && activa.camaCasa != null) return activa.PuertaChalet();
        return activa.accesos[indice];
    }

    // Puerta de la calle del chalet del protagonista (el edificio cuyo interior tiene la cama)
    Vector3? puertaChalet;
    EdificioVisitable edificioChalet;
    Vector3 PuertaChalet()
    {
        if (puertaChalet == null)
        {
            puertaChalet = camaCasa.position;
            foreach (var edificio in FindObjectsByType<EdificioVisitable>(FindObjectsInactive.Include))
                if (edificio.interiorFijo != null && edificio.umbral != null && camaCasa.IsChildOf(edificio.interiorFijo))
                { puertaChalet = edificio.umbral.position; edificioChalet = edificio; break; }
        }
        return puertaChalet.Value;
    }

    static GameObject Caja(Transform padre,string nombre,Vector3 posicion,Vector3 escala,Material material)
    {
        var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.transform.SetParent(padre,false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localScale = escala;
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        return pieza;
    }

    static void Texto(Transform padre,string texto,Vector3 posicion,float giro,float tamaño)
    {
        var objeto = new GameObject(texto);
        objeto.transform.SetParent(padre,false);
        objeto.transform.SetLocalPositionAndRotation(posicion,Quaternion.Euler(0,giro,0));
        var rotulo = objeto.AddComponent<TextMesh>();
        if (rotulo.font == null)
        {
            rotulo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            objeto.GetComponent<MeshRenderer>().sharedMaterial = rotulo.font.material;
        }
        rotulo.text = texto;
        rotulo.anchor = TextAnchor.MiddleCenter;
        rotulo.alignment = TextAlignment.Center;
        rotulo.fontSize = 64;
        rotulo.characterSize = tamaño;
        rotulo.color = new Color(1,.91f,.76f);
        if(rotulos==null)
        {
            var shader=Resources.Load<Shader>("RotuloConProfundidad");
            if(shader!=null) rotulos=new Material(shader) {mainTexture=rotulo.font.material.mainTexture};
        }
        if(rotulos!=null) objeto.GetComponent<MeshRenderer>().sharedMaterial=rotulos;
    }

    void Update()
    {
        if (jugador == null || ojos == null) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if(Time.unscaledTime<fundidoAlDespertar) return;
        dentro = Array.FindIndex(interiores,p => Mathf.Abs(jugador.transform.position.y-p.y)<4f
            && Mathf.Abs(jugador.transform.position.x-p.x)<6f && Mathf.Abs(jugador.transform.position.z-p.z)<7f);
        if(OperacionesCiudad.DentroBanco(jugador.transform.position)) dentro=3;
        if(vencioNoche && !TransicionEscena.EnCurso && !PausaJuego.Activa && !IntroduccionCiudad.EnCinematica)
        {
            TerminarJornada(true);
            return;
        }
        if (panel)
        {
            if (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) Cerrar();
            return;
        }
        cerca = -1;
        accionCasa = -1;
        if (!jugador.enabled || jugador.EnEscenaDirigida || jugador.MovilEnUso || jugador.InventarioEnUso || jugador.EnInteraccionMascara
            || PausaJuego.Activa || TransicionEscena.EnCurso || Cursor.lockState != CursorLockMode.Locked) return;
        if (dentro < 0 && camaCasa != null && AUnPaso(camaCasa.position,2.45f))
        {
            accionCasa=6;
            if(kb.eKey.wasPressedThisFrame) TerminarJornada(false);
        }
        else if (dentro < 0 && sillonCasa != null && AUnPaso(sillonCasa.position,1.9f))
        {
            accionCasa=7;
            if(kb.eKey.wasPressedThisFrame) Progreso.Instancia.AvanzarTiempo(60);
        }
        else if (dentro < 0)
        {
            cerca = Array.FindIndex(accesos,p=>AUnPaso(p,2.25f));
            if (cerca>=0 && kb.eKey.wasPressedThisFrame)
                Mover(interiores[cerca]+new Vector3(0,1.08f,-4.25f),0);
        }
        else if (AUnPaso(interiores[dentro]+new Vector3(0,0,-5.72f),2.15f))
        {
            cerca = 4;
            if (kb.eKey.wasPressedThisFrame)
            {
                Vector3 salida = HaciaCalle[dentro];
                Mover(PuntoLocal(dentro)+Vector3.up*1.05f+salida*.48f,Mathf.Atan2(salida.x,salida.z)*Mathf.Rad2Deg);
            }
        }
        else if (dentro==4 && AUnPaso(interiores[4]+Cama,2.45f))
        {
            cerca=6;
            if(kb.eKey.wasPressedThisFrame) TerminarJornada(false);
        }
        else if (dentro==4 && AUnPaso(interiores[4]+new Vector3(2.86f,0,-3.14f),2.1f))
        {
            cerca=7;
            if(kb.eKey.wasPressedThisFrame) Progreso.Instancia.AvanzarTiempo(60);
        }
        else if (dentro!=4 && AUnPaso(interiores[dentro]+new Vector3(0,0,2.53f),2.9f))
        {
            cerca = 5;
            if (kb.eKey.wasPressedThisFrame)
            {
                if (dentro == Hospital || dentro == Comisaria)
                {
                    PresentarServicio(dentro);
                    return;
                }
                if(dentro==Taller) plazaTaller=Mathf.Clamp(Progreso.Instancia.Contador("garaje-ultimo"),0,ConduccionCiudad.PlazasMejorables-1);
                panel = true;
                jugador.BloquearParaInventario(true);
                jugador.SetCursor(false);
            }
        }
    }

    void PresentarServicio(int local)
    {
        bool hospital = local == Hospital;
        void Terminar()
        {
            if (hospital)
            {
                Progreso.Instancia.AvanzarTiempo(15);
                Aviso("Consulta terminada · Han pasado 15 minutos.");
            }
            else
            {
                Progreso.Instancia.PonerFlag("resguardo-comisaria", true);
                Aviso("Visita registrada · Resguardo de atención.");
            }
        }
        escenaServicio.Reproducir(jugador, ojos, interiores[local] + new Vector3(0,1.16f,3.0f),
            hospital ? EscenaServicio.Lugar.Hospital : EscenaServicio.Lugar.Comisaria, Terminar);
    }

    void RevisarHora(DateTime antes,DateTime despues)
    {
        DateTime limite=antes.Date.AddHours(2);
        if(limite<=antes) limite=limite.AddDays(1);
        if(!durmiendo && despues>=limite) vencioNoche=true;
    }

    void TerminarJornada(bool multa)
    {
        vencioNoche=false;
        durmiendo=true;
        if(panel) Cerrar();
        Movil.CerrarPorJornada();
        CasinoClandestino.CerrarPorJornada();
        GestorDialogo.Instancia.InterrumpirJornada();
        Vector3 llegada=interiores[4]+Cama+new Vector3(1.42f,1.04f,0);
        float giroLlegada=0;
        if(camaCasa!=null)
        {
            // Se despierta en su casa, de pie junto a la cama
            llegada=camaCasa.position+camaCasa.right*1.45f+Vector3.up*1.04f;
            giroLlegada=camaCasa.eulerAngles.y+90f;
        }
        if(!ConduccionCiudad.SalirPorJornada(llegada)) Mover(llegada,giroLlegada);
        if(camaCasa!=null) CocheACasa();
        jugador.SetCursor(true);
        var p=Progreso.Instancia;
        if(multa) p.SumarContador("dinero",-100);
        p.DormirHasta(8);
        SeguridadCiudad.RestaurarCalma();
        p.GuardarNoche();
        cerca=-1;
        fundidoAlDespertar=Time.unscaledTime+.8f;
        GestorDialogo.Instancia.Aviso(multa ? "02:00 · Has vuelto a casa. −100 €" : "08:00 · Día nuevo · Partida guardada");
        durmiendo=false;
    }

    // El coche del chófer amanece delante del chalet
    void CocheACasa()
    {
        PuertaChalet();
        if (edificioChalet != null) ConduccionCiudad.AparcarEnCasa(edificioChalet.umbral.position, edificioChalet.Fuera);
    }

    bool AUnPaso(Vector3 p,float radio)
    {
        var delta = p + Vector3.up*.9f - ojos.transform.position;
        return delta.sqrMagnitude < radio*radio && Vector3.Dot(ojos.transform.forward,delta.normalized) > .25f;
    }

    void Mover(Vector3 posicion,float giro)
    {
        controlador.enabled = false;
        jugador.transform.position = posicion;
        jugador.AjustarVistaLocal(giro,0);
        controlador.enabled = true;
    }

    void Cerrar()
    {
        panel = false;
        jugador.BloquearParaInventario(false);
        jugador.SetCursor(true);
    }

    public static bool Objetivo(string mision, out Vector3 posicion, out string nombre)
    {
        var p = Progreso.Instancia;
        int local = mision == Favor ? (p.ObjetivoCompletado(Favor,0) ? 0 : 1)
            : mision == Encargo ? (!p.ObjetivoCompletado(Encargo,0)
                ? (!InventarioJugador.TieneCategoria(CategoriaObjeto.Armas) ? 2 : TieneMascara() ? 3 : 1)
                : p.ObjetivoCompletado(Encargo,1) ? 0 : 3) : -1;
        posicion = local < 0 ? default : PuntoLocal(local);
        nombre = local < 0 ? null : Nombres[local];
        return local >= 0;
    }

    static bool TieneMascara() => InventarioJugador.TieneCategoria(CategoriaObjeto.Mascaras)
        || (activa != null && activa.jugador != null && activa.jugador.mascaraPuesta)
        || Progreso.Instancia.Flag("mascara-guardada:" + TransicionEscena.Partida);

    public static Vector3 PosicionDeMapa(Vector3 posicion)
    {
        if(OperacionesCiudad.EnFabrica(posicion)) return OperacionesCiudad.MapaFabrica;
        if(OperacionesCiudad.DentroBanco(posicion)) return PuntoLocal(3);
        if(CasinoClandestino.EstaDentro(posicion)) return CasinoClandestino.PuertaBar;   // el casino está bajo el bar
        if(posicion.y > -18f || posicion.y < -24f) return posicion;
        int local = Mathf.RoundToInt((posicion.x-50f)/24f);
        return local>=0 && local<Puertas.Length ? PuntoLocal(local) : posicion;
    }

    void OnGUI()
    {
        if(Time.unscaledTime<fundidoAlDespertar && Event.current.type==EventType.Repaint)
        {
            var color=GUI.color;
            GUI.color=new Color(0,0,0,Mathf.SmoothStep(0,1,(fundidoAlDespertar-Time.unscaledTime)/.8f));
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=color;
        }
        if (cerca < 0 && accionCasa < 0 && !panel) return;
        titulo ??= new GUIStyle(GUI.skin.label) { fontSize=25,fontStyle=FontStyle.Bold,wordWrap=true };
        indicacion ??= new GUIStyle(GUI.skin.label) { fontSize=15,alignment=TextAnchor.MiddleCenter };
        if (!panel)
        {
            string accion = cerca<0 ? "" : dentro<0 ? "Entrar · "+Nombres[cerca] : cerca == 4 ? "Salir" : cerca == 5
                ? (dentro == Hospital ? "Pedir consulta" : dentro == Comisaria ? "Pedir resguardo" : "Mostrador") : cerca==6 ? "Dormir y guardar"
                : cerca==7 ? "Descansar una hora" : "Entrar · "+Nombres[cerca];
            if (accionCasa==6) accion="Dormir y guardar";
            else if (accionCasa==7) accion="Descansar una hora";
            EstiloWD.Indicacion("E · "+accion);
            return;
        }
        if (dentro < 0) return;
        float ancho = Mathf.Min(520,Screen.width-24);
        GUILayout.BeginArea(new Rect((Screen.width-ancho)/2,Mathf.Max(12,(Screen.height-445)/2),ancho,435),GUI.skin.box);
        GUILayout.Label(Nombres[dentro],titulo);
        GUILayout.Label($"Efectivo   {Progreso.Instancia.Efectivo:N0} €");
        GUILayout.Space(12);
        if (dentro == 0) Barra();
        if (dentro == 1 || dentro == 2) Tienda();
        if (dentro == 3) Banco();
        if (dentro == Taller) Mejoras();
        if (dentro == Cafeteria) Refrigerios();
        if (dentro == Estacion) Billetes();
        GUILayout.FlexibleSpace();
        if (Time.unscaledTime < hasta) GUILayout.Label(aviso,indicacion);
        if (GUILayout.Button("Cerrar  ·  Esc",GUILayout.Height(34))) Cerrar();
        GUILayout.EndArea();
    }

    void Tienda()
    {
        var p = Progreso.Instancia;
        if (dentro==1 && p.EstadoMision(Favor)=="activa" && !p.ObjetivoCompletado(Favor,0))
            if (GUILayout.Button("Recoger el pedido del bar",GUILayout.Height(32)))
            {
                p.CompletarObjetivo(Favor,0);
                p.Guardar();
                Aviso("Pedido recogido. Vuelve al bar.");
            }
        var productos = dentro == 1 ? mascaras : armas;
        for (int i=0;i<productos.Length;i++)
        {
            int precio = dentro == 1 ? 35+i*10 : 95+i*25;
            if (GUILayout.Button(productos[i].nombre+"   ·   "+precio+" €",GUILayout.Height(33)))
                Aviso(InventarioJugador.Comprar(productos[i],precio));
        }
    }

    void Barra()
    {
        var p = Progreso.Instancia;
        GUILayout.Label("Encargos del barrio");
        if (p.EstadoMision(Favor)=="nunca" && GUILayout.Button("Pedido del bar  ·  160 €",GUILayout.Height(34)))
            Estado(p,Favor,"activa","Recoge el pedido en la tienda de máscaras.");
        if (p.EstadoMision(Favor)=="activa" && p.ObjetivoCompletado(Favor,0)
            && GUILayout.Button("Entregar el pedido",GUILayout.Height(34)))
        {
            p.CompletarObjetivo(Favor,1);
            Estado(p,Favor,"completada","Pedido entregado.");
            FinalHistoria.CambiarEtica(3,"Ciudadano ayudado","ciudadanos_ayudados");
        }
        if (p.EstadoMision(Encargo)=="activa" && p.ObjetivoCompletado(Encargo,1)
            && GUILayout.Button("Cerrar el encargo",GUILayout.Height(34)))
        {
            p.CompletarObjetivo(Encargo,2);
            Estado(p,Encargo,"completada","Encargo pagado.");
        }
        else if (p.EstadoMision(Encargo)=="activa") p.CambiarMision(Encargo,"fallada");
        OperacionesCiudad.Mesa();
    }

    void Banco()
    {
        var p = Progreso.Instancia;
        GUILayout.Label($"Cuenta bancaria   {p.Banco:N0} €");
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("Ingresar 500 €")) Aviso(p.TransferirDinero(500,true)?"Ingreso realizado.":"Efectivo insuficiente.");
        if(GUILayout.Button("Retirar 500 €")) Aviso(p.TransferirDinero(500,false)?"Retirada realizada.":"Saldo insuficiente.");
        GUILayout.EndHorizontal();
        GUILayout.Label("El vestíbulo conecta con el archivo, la galería y la cámara.");
    }

    void Mejoras()
    {
        var p=Progreso.Instancia;
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("◀",GUILayout.Width(45))) plazaTaller=(plazaTaller+ConduccionCiudad.PlazasMejorables-1)%ConduccionCiudad.PlazasMejorables;
        GUILayout.Label($"Coche {plazaTaller+1} · {ConduccionCiudad.NombrePlaza(plazaTaller)}",indicacion);
        if(GUILayout.Button("▶",GUILayout.Width(45))) plazaTaller=(plazaTaller+1)%ConduccionCiudad.PlazasMejorables;
        GUILayout.EndHorizontal();
        ComprarMejora(p,"motor","Motor · +13 % de velocidad punta por nivel",1600);
        ComprarMejora(p,"transmision","Transmisión · +17 % de aceleración por nivel",1200);
        ComprarMejora(p,"frenos","Frenos · +24 % de frenado por nivel",900);
    }

    void ComprarMejora(Progreso p,string id,string nombre,int precioBase)
    {
        int nivel=ConduccionCiudad.NivelMejora(plazaTaller,id);
        GUILayout.Label(nombre);
        if(nivel>=2) { GUILayout.Label("Nivel máximo instalado"); return; }
        int precio=precioBase*(nivel+1);
        if(!GUILayout.Button($"Instalar nivel {nivel+1}   ·   {precio:N0} €",GUILayout.Height(32))) return;
        if(!p.IntentarPagar(precio,"Taller: "+id)) { Aviso("Efectivo insuficiente."); return; }
        p.PonerContador($"garaje-{plazaTaller}-{id}",nivel+1);
        Aviso($"Mejora instalada en el coche {plazaTaller+1}.");
    }

    void Refrigerios()
    {
        GUILayout.Label("Los refrigerios aumentan un 12 % la velocidad al correr.");
        if(EnRefrigerio) GUILayout.Label("El efecto sigue activo.");
        ComprarRefrigerio("Café",12,45);
        ComprarRefrigerio("Bocadillo y zumo",28,110);
    }

    void ComprarRefrigerio(string nombre,int precio,int duracion)
    {
        if(!GUILayout.Button($"{nombre}   ·   {precio} €   ·   {duracion} min",GUILayout.Height(35))) return;
        var p=Progreso.Instancia;
        long fin=p.MinutoActual+duracion;
        if(p.Contador("refrigerio-hasta")>=fin) { Aviso("Ya tienes un efecto más largo."); return; }
        if(!p.IntentarPagar(precio,nombre)) { Aviso("Efectivo insuficiente."); return; }
        p.PonerContador("refrigerio-hasta",(int)Math.Min(int.MaxValue,fin));
        Aviso(nombre+" · Efecto activo.");
    }

    void Billetes()
    {
        GUILayout.Label("Billete urbano · 35 € · 12 minutos");
        foreach(int destino in new[]{0,4,Taller,Cafeteria})
        {
            if(!GUILayout.Button(Nombres[destino],GUILayout.Height(33))) continue;
            if(SeguridadCiudad.HayBusqueda) { Aviso("El servicio está bloqueado durante una persecución."); return; }
            var p=Progreso.Instancia;
            if(!p.IntentarPagar(35,"Billete urbano")) { Aviso("Efectivo insuficiente."); return; }
            Vector3 salida=HaciaCalle[destino];
            Cerrar();
            p.AvanzarTiempo(12);
            Mover(PuntoLocal(destino)+Vector3.up*1.05f+salida*.62f,
                Mathf.Atan2(salida.x,salida.z)*Mathf.Rad2Deg);
            return;
        }
    }

    void Estado(Progreso p,string id,string estado,string mensaje)
    {
        p.CambiarMision(id,estado);
        p.Guardar();
        Aviso(mensaje);
    }

    void Aviso(string mensaje)
    {
        aviso=mensaje;
        hasta=Time.unscaledTime+4f;
    }

    void OnDisable()
    {
        if (panel && jugador != null) Cerrar();
    }

    void OnDestroy()
    {
        if(Progreso.Existe) Progreso.Instancia.AlAvanzarTiempo-=RevisarHora;
        if (activa == this) activa = null;
        Destroy(madera);
        Destroy(pared);
        Destroy(metal);
        foreach (var color in coloresLocales) Destroy(color);
    }
}
