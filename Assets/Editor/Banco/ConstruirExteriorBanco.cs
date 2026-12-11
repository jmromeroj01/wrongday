using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Construye el edificio del Banco Central en la calle (Tools/Banco/Construir exterior).
// Sustituye al edificio "Building_Books Shop" (que se desactiva, no se borra) y se asigna como fachada
// del banco en LocalesCiudad, así la puerta de entrada y la interacción con E siguen funcionando igual.
// Usa los mismos materiales que el interior (Assets/Banco/Materiales).
//
// Medidas (en coordenadas locales de "Bank/Exterior"):
//   x = 0 es la fachada principal (mira a la calle, +X del mundo). El edificio va de x=-11 a x=0.
//   z = 0 es el eje de la puerta. El edificio va de z=-6.3 a z=5.5. La acera está a y=0.2.
public static class ConstruirExteriorBanco
{
    const string NombreRaiz = "Bank";
    const string EdificioAntiguo = "Building_Books Shop";
    static readonly Vector3 Origen = new(110f, 0f, 15.9f);
    const float Fondo = -11f, Sur = -6.3f, Norte = 5.5f, Alto = 11f, Acera = .2f;
    const string Mats = "Assets/Banco/Materiales/";
    const string SP = "Assets/SimplePoly City - Low Poly Assets/Prefab/";

    static Material piedra, blanco, granito, dorado, vidrioFachada, negro, grisOscuro, gris, acero, luzCalida, luzFria,
        pantalla, marmol, granate, tierra, ledRojo, rotulo;
    static Font fuente;
    static Transform colisiones;

    [MenuItem("Tools/Banco/Construir exterior")]
    public static void Construir()
    {
        var escena = EditorSceneManager.GetActiveScene();
        Transform banco = RaizBanco(true);
        Quitar(banco, false);
        CargarMateriales();

        // El interior decorado pasa a colgar de "Bank" (no cambia de sitio ni de nombre)
        foreach (var r in escena.GetRootGameObjects())
            if (r.name == "Bank_Interior") Undo.SetTransformParent(r.transform, banco, "Ordenar banco");

        var exterior = Grupo(banco, "Exterior");
        exterior.position = Origen;
        var puertas = Grupo(banco, "Doors");
        puertas.position = Origen;
        var decoracion = Grupo(banco, "Decoration");
        decoracion.position = Origen;
        var iluminacion = Grupo(banco, "Lighting");
        iluminacion.position = Origen;
        colisiones = Grupo(exterior, "Colliders");

        Cuerpo(exterior);
        FachadaPrincipal(exterior);
        FachadaSur(exterior);
        Traseras(exterior, puertas);
        Cubierta(exterior);
        // Los colisionadores del mobiliario van aparte: LocalesCiudad solo debe "ver" la pared del edificio
        colisiones = Grupo(decoracion, "Colliders");
        Mobiliario(decoracion);
        Luces(iluminacion);

        foreach (var t in banco.GetComponentsInChildren<Transform>(true))
        {
            if (t.IsChildOf(puertas) || t.name == "Bank_Interior" || t.IsChildOf(iluminacion)) continue;
            if (t.GetComponentInParent<BancoDecorado>() != null) continue;
            if (t.GetComponent<TextMesh>() == null)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // El edificio antiguo se apaga (se puede recuperar con "Quitar exterior")
        var antiguo = BuscarAntiguo();
        if (antiguo != null)
        {
            Undo.RecordObject(antiguo, "Apagar edificio antiguo");
            antiguo.SetActive(false);
        }
        AsignarFachada(exterior);

        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = exterior.gameObject;
        Debug.Log("Exterior del banco construido: " + exterior.GetComponentsInChildren<Renderer>().Length + " piezas.");
    }

    [MenuItem("Tools/Banco/Quitar exterior (volver al original)")]
    public static void QuitarExterior()
    {
        Transform banco = RaizBanco(false);
        if (banco != null) Quitar(banco, true);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    static void Quitar(Transform banco, bool restaurarAntiguo)
    {
        foreach (string grupo in new[] { "Exterior", "Doors", "Decoration", "Lighting" })
        {
            var hijo = banco.Find(grupo);
            if (hijo != null) Undo.DestroyObjectImmediate(hijo.gameObject);
        }
        if (!restaurarAntiguo) return;
        var antiguo = BuscarAntiguo();
        if (antiguo == null) return;
        Undo.RecordObject(antiguo, "Recuperar edificio antiguo");
        antiguo.SetActive(true);
        AsignarFachada(antiguo.transform);
    }

    static Transform RaizBanco(bool crear)
    {
        foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (r.name == NombreRaiz) return r.transform;
        if (!crear) return null;
        var nuevo = new GameObject(NombreRaiz);
        Undo.RegisterCreatedObjectUndo(nuevo, "Crear banco");
        return nuevo.transform;
    }

    static GameObject BuscarAntiguo()
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == EdificioAntiguo && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    // LocalesCiudad busca la pared de la fachada con rayos para colocar la puerta: le damos el edificio nuevo
    static void AsignarFachada(Transform fachada)
    {
        var locales = Object.FindAnyObjectByType<LocalesCiudad>();
        if (locales == null) return;
        var so = new SerializedObject(locales);
        var lista = so.FindProperty("fachadas");
        if (lista.arraySize > 3)
        {
            lista.GetArrayElementAtIndex(3).objectReferenceValue = fachada;
            so.ApplyModifiedProperties();
        }
    }

    // ───────────────────────────── Volumen principal ─────────────────────────────

    static void Cuerpo(Transform e)
    {
        float largo = Norte - Sur, centroZ = (Norte + Sur) * .5f;
        Solida(e, "Cuerpo del edificio", new(Fondo * .5f, Alto * .5f, centroZ), new(-Fondo, Alto, largo), piedra);

        // Zócalo de granito (en la fachada principal se corta en la puerta)
        Caja(e, "Zócalo", new(.05f, .5f, (Sur + -1.15f) * .5f), new(.12f, 1f, -1.15f - Sur), granito);
        Caja(e, "Zócalo", new(.05f, .5f, (1.15f + Norte) * .5f), new(.12f, 1f, Norte - 1.15f), granito);
        Caja(e, "Zócalo", new(Fondo * .5f, .5f, Sur - .05f), new(-Fondo + .2f, 1f, .12f), granito);
        Caja(e, "Zócalo", new(Fondo * .5f, .5f, Norte + .05f), new(-Fondo + .2f, 1f, .12f), granito);

        // Impostas (molduras horizontales) entre plantas y cornisa
        foreach (float y in new[] { 4.2f, 8.35f })
            Moldura(e, "Imposta", y, .2f, .12f, blanco);
        Moldura(e, "Cornisa", 10.75f, .4f, .45f, blanco);
        Moldura(e, "Filete dorado", 10.47f, .06f, .2f, dorado);
        Moldura(e, "Dentellón", 10.53f, .1f, .28f, piedra);

        // Pilastras en las esquinas
        foreach (float z in new[] { Sur + .3f, Norte - .3f })
            Caja(e, "Pilastra", new(.08f, 5.7f, z), new(.16f, 9.4f, .6f), blanco);
        foreach (float x in new[] { -.3f, Fondo + .3f })
        {
            Caja(e, "Pilastra", new(x, 5.7f, Sur - .08f), new(.6f, 9.4f, .16f), blanco);
            Caja(e, "Pilastra", new(x, 5.7f, Norte + .08f), new(.6f, 9.4f, .16f), blanco);
        }
    }

    // Moldura que da la vuelta a las cuatro caras
    static void Moldura(Transform e, string nombre, float y, float alto, float vuelo, Material m)
    {
        float largo = Norte - Sur, centroZ = (Norte + Sur) * .5f;
        Caja(e, nombre, new(vuelo * .5f, y, centroZ), new(vuelo, alto, largo + vuelo * 2), m);
        Caja(e, nombre, new(Fondo - vuelo * .5f, y, centroZ), new(vuelo, alto, largo + vuelo * 2), m);
        Caja(e, nombre, new(Fondo * .5f, y, Sur - vuelo * .5f), new(-Fondo, alto, vuelo), m);
        Caja(e, nombre, new(Fondo * .5f, y, Norte + vuelo * .5f), new(-Fondo, alto, vuelo), m);
    }

    // ───────────────────────────── Fachada principal (este) ─────────────────────────────

    static void FachadaPrincipal(Transform e)
    {
        var f = Grupo(e, "MainFacade");
        f.localPosition = Vector3.zero;
        Vector3 fuera = Vector3.right;

        // Escalinata: dos peldaños de mármol bajo las columnas. La puerta queda a nivel de acera (acceso sin escalones).
        foreach (int lado in new[] { -1, 1 })
        {
            float z0 = lado * .8f, z1 = lado * 3.95f;
            float zc = (z0 + z1) * .5f, largo = Mathf.Abs(z1 - z0);
            Solida(f, "Peldaño inferior", new(1.13f, Acera + .065f, zc), new(.44f, .13f, largo + .3f), marmol);
            Solida(f, "Peldaño superior", new(.46f, Acera + .13f, zc), new(.92f, .26f, largo), marmol);
            Caja(f, "Canto de peldaño", new(1.355f, Acera + .125f, zc), new(.01f, .01f, largo + .3f), dorado);
        }
        Caja(f, "Pavimento de entrada", new(.75f, Acera + .006f, 0), new(1.5f, .012f, 1.6f), marmol);
        Caja(f, "Cenefa de entrada", new(.75f, Acera + .008f, 0), new(1.3f, .012f, 1.4f), granito);
        Caja(f, "Felpudo", new(.6f, Acera + .012f, 0), new(.7f, .012f, 1.1f), negro);

        // Columnas del pórtico (doble altura)
        foreach (float z in new[] { -3.5f, -1.25f, 1.25f, 3.5f })
        {
            Caja(f, "Basa", new(.75f, Acera + .26f + .12f, z), new(.78f, .24f, .78f), blanco);
            Cilindro(f, "Fuste", new(.75f, 3.6f, z), .56f, 6.44f, piedra);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Cilindro(f, "Estría", new(.75f + Mathf.Cos(a) * .27f, 3.6f, z + Mathf.Sin(a) * .27f), .05f, 6.2f, blanco);
            }
            Caja(f, "Collarino", new(.75f, 6.6f, z), new(.66f, .08f, .66f), dorado);
            Caja(f, "Capitel", new(.75f, 6.75f, z), new(.86f, .22f, .86f), blanco);
            Solido(colisiones, "Columna", new(.75f, 3.6f, z), new(.56f, 7.2f, .56f));
        }

        // Entablamento con el rótulo del banco
        Caja(f, "Techo del pórtico", new(.68f, 6.86f, 0), new(1.36f, .08f, 8.5f), blanco);
        foreach (float z in new[] { -2.375f, 0f, 2.375f })
        {
            Cilindro(f, "Plafón", new(.65f, 6.815f, z), .34f, .02f, luzCalida);
            Cilindro(f, "Aro del plafón", new(.65f, 6.82f, z), .42f, .01f, dorado);
        }
        Caja(f, "Entablamento", new(.75f, 7.42f, 0), new(1.2f, 1.04f, 8.5f), piedra);
        Caja(f, "Friso dorado", new(1.36f, 6.97f, 0), new(.02f, .06f, 8.5f), dorado);
        Caja(f, "Placa del rótulo", new(1.355f, 7.46f, 0), new(.02f, .72f, 7.4f), grisOscuro);
        Caja(f, "Filete del rótulo", new(1.35f, 7.46f, 0), new(.02f, .8f, 7.5f), dorado);
        Texto(f, "BANCO CENTRAL", new(1.375f, 7.47f, 0), fuera, .1f, new Color(1f, .84f, .5f));
        Caja(f, "Cornisa del pórtico", new(.8f, 8.06f, 0), new(1.6f, .22f, 8.9f), blanco);
        Caja(f, "Remate del pórtico", new(.7f, 8.2f, 0), new(1.4f, .06f, 8.7f), dorado);

        // Portada de la entrada: jambas, dintel y montante de cristal (la puerta la pone LocalesCiudad)
        foreach (int lado in new[] { -1, 1 })
        {
            Caja(f, "Jamba de bronce", new(.12f, Acera + 1.6f, lado * 1.02f), new(.24f, 3.2f, .18f), dorado);
            Caja(f, "Retranqueo", new(.03f, Acera + 1.6f, lado * .84f), new(.06f, 3.2f, .2f), granito);
            Aplique(f, new(.1f, 2.6f, lado * 1.75f), fuera);
        }
        Caja(f, "Dintel de bronce", new(.12f, Acera + 3.3f, 0), new(.24f, .2f, 2.22f), dorado);
        Caja(f, "Montante de cristal", new(.03f, Acera + 2.9f, 0), new(.04f, .6f, 1.86f), vidrioFachada);
        for (int i = -1; i <= 1; i++)
            Caja(f, "Parteluz", new(.055f, Acera + 2.9f, i * .62f), new(.03f, .6f, .03f), dorado);
        Caja(f, "Rejilla de ventilación", new(.035f, Acera + 3.62f, 0), new(.03f, .3f, 1.8f), negro);

        // Ventanales: planta baja grande entre columnas, plantas altas regulares
        foreach (int lado in new[] { -1, 1 })
            Ventana(f, new(0, 2.6f, lado * 2.375f), fuera, 1.6f, 2.9f, true);
        foreach (float z in new[] { -2.375f, 0f, 2.375f })
        {
            Ventana(f, new(0, 5.55f, z), fuera, 1.3f, 1.85f, false);
            Ventana(f, new(0, 9.35f, z), fuera, 1.3f, 1.5f, false);
        }

        // En los extremos: cajeros automáticos abajo y estandartes arriba
        Cajero(f, new(0, 0, -4.95f), fuera);
        Cajero(f, new(0, 0, 4.55f), fuera);
        Estandarte(f, new(0, 0, -4.95f), fuera);
        Estandarte(f, new(0, 0, 4.55f), fuera);
    }

    // ───────────────────────────── Fachada sur (da a la otra calle) ─────────────────────────────

    static void FachadaSur(Transform e)
    {
        var f = Grupo(e, "SouthFacade");
        Vector3 fuera = Vector3.back;
        foreach (float x in new[] { -2.3f, -4.75f, -7.2f, -9.6f })
        {
            Ventana(f, new(x, 2.5f, Sur), fuera, 1.7f, 2.8f, true);
            Ventana(f, new(x, 5.55f, Sur), fuera, 1.3f, 1.85f, false);
            Ventana(f, new(x, 9.35f, Sur), fuera, 1.3f, 1.5f, false);
        }
        // Placa de fundación junto a la esquina
        Caja(f, "Placa de fundación", new(-1.05f, 1.75f, Sur - .03f), new(.75f, .5f, .04f), dorado);
        Texto(f, "BANCO CENTRAL\nFUNDADO EN 1924", new(-1.05f, 1.75f, Sur - .056f), fuera, .012f, new Color(.2f, .13f, .05f));
    }

    // ───────────────────────────── Fachadas traseras (callejones) ─────────────────────────────

    static void Traseras(Transform e, Transform puertas)
    {
        var f = Grupo(e, "BackFacades");
        // Norte: da al callejón de detrás. Puerta de servicio cerrada con llave.
        foreach (float x in new[] { -2.4f, -5.6f, -8.8f })
        {
            Ventana(f, new(x, 5.55f, Norte), Vector3.forward, 1.3f, 1.85f, false);
            Ventana(f, new(x, 9.35f, Norte), Vector3.forward, 1.3f, 1.5f, false);
        }
        Ventana(f, new(-7.6f, 2.6f, Norte), Vector3.forward, 1.2f, 1.2f, false);
        for (int i = 0; i < 5; i++)
            Caja(f, "Barrote", new(-8.1f + i * .25f, 2.6f, Norte + .2f), new(.04f, 1.3f, .04f), acero);

        var modelo = PrepararPuertas.Prefab("Puerta_Servicio");
        if (modelo != null)
        {
            var servicio = (GameObject)PrefabUtility.InstantiatePrefab(modelo, puertas);
            servicio.name = "Puerta de servicio (cerrada)";
            servicio.transform.localPosition = new Vector3(-3.2f, 0, Norte + .07f);
            servicio.transform.localRotation = Quaternion.identity;
        }
        Caja(f, "Marquesina de servicio", new(-3.2f, 2.55f, Norte + .35f), new(1.6f, .08f, .7f), grisOscuro);
        Aplique(f, new(-2.15f, 2.2f, Norte + .1f), Vector3.forward);
        CamaraDeSeguridad(f, new(-4.3f, 3.2f, Norte + .1f), Vector3.forward);
        CamaraDeSeguridad(f, new(.1f, 3.8f, Sur + .6f), Vector3.right);

        // Oeste: callejón estrecho, solo ventanas altas
        foreach (float z in new[] { -3.4f, 0f, 3.0f })
            Ventana(f, new(Fondo, 9.35f, z), Vector3.left, 1.1f, 1.4f, false);
    }

    // ───────────────────────────── Cubierta ─────────────────────────────

    static void Cubierta(Transform e)
    {
        var c = Grupo(e, "Roof");
        float largo = Norte - Sur, centroZ = (Norte + Sur) * .5f;
        Caja(c, "Tela asfáltica", new(Fondo * .5f, Alto + .02f, centroZ), new(-Fondo - .4f, .04f, largo - .4f), grisOscuro);
        // Pretil con albardilla
        Caja(c, "Pretil", new(-.15f, Alto + .4f, centroZ), new(.3f, .8f, largo), piedra);
        Caja(c, "Pretil", new(Fondo + .15f, Alto + .4f, centroZ), new(.3f, .8f, largo), piedra);
        Caja(c, "Pretil", new(Fondo * .5f, Alto + .4f, Sur + .15f), new(-Fondo, .8f, .3f), piedra);
        Caja(c, "Pretil", new(Fondo * .5f, Alto + .4f, Norte - .15f), new(-Fondo, .8f, .3f), piedra);
        Caja(c, "Albardilla", new(-.15f, Alto + .83f, centroZ), new(.42f, .06f, largo + .1f), blanco);
        Caja(c, "Albardilla", new(Fondo + .15f, Alto + .83f, centroZ), new(.42f, .06f, largo + .1f), blanco);
        Caja(c, "Albardilla", new(Fondo * .5f, Alto + .83f, Sur + .15f), new(-Fondo, .06f, .42f), blanco);
        Caja(c, "Albardilla", new(Fondo * .5f, Alto + .83f, Norte - .15f), new(-Fondo, .06f, .42f), blanco);

        // Ático central con el escudo del banco
        Caja(c, "Ático", new(-.25f, Alto + 1.05f, 0), new(.5f, 2.1f, 4.2f), piedra);
        Caja(c, "Remate del ático", new(-.2f, Alto + 2.15f, 0), new(.62f, .12f, 4.4f), blanco);
        Cilindro(c, "Medallón", new(.02f, Alto + 1.15f, 0), 1.35f, .06f, dorado, new Vector3(0, 0, 90));
        Cilindro(c, "Fondo del medallón", new(.055f, Alto + 1.15f, 0), 1.1f, .02f, grisOscuro, new Vector3(0, 0, 90));
        Texto(c, "BC", new(.07f, Alto + 1.2f, 0), Vector3.right, .07f, new Color(1f, .84f, .5f));
        Texto(c, "1924", new(.07f, Alto + .85f, 0), Vector3.right, .018f, new Color(1f, .84f, .5f));

        // Instalaciones: climatización, claraboya y antena
        foreach (float z in new[] { -3.6f, -1.4f })
        {
            Caja(c, "Climatizador", new(-8.6f, Alto + .5f, z), new(1.6f, .95f, 1.5f), gris);
            Cilindro(c, "Ventilador", new(-8.6f, Alto + .985f, z), .95f, .02f, negro);
            Caja(c, "Rejilla", new(-7.79f, Alto + .45f, z), new(.02f, .6f, 1.2f), grisOscuro);
        }
        Caja(c, "Conducto", new(-7.0f, Alto + .3f, -2.5f), new(1.8f, .4f, .4f), acero);
        Caja(c, "Claraboya · base", new(-4.6f, Alto + .2f, .8f), new(3.0f, .35f, 3.0f), blanco);
        Caja(c, "Claraboya · cristal", new(-4.6f, Alto + .5f, .8f), new(2.7f, .3f, 2.7f), vidrioFachada);
        Caja(c, "Caseta de escalera", new(-8.4f, Alto + 1.2f, 3.3f), new(2.6f, 2.4f, 2.2f), piedra);
        Caja(c, "Puerta de cubierta", new(-7.09f, Alto + 1.0f, 3.3f), new(.02f, 2.0f, .9f), grisOscuro);
        Cilindro(c, "Antena", new(-9.2f, Alto + 3.9f, 3.6f), .07f, 3.0f, acero);
        Cilindro(c, "Baliza", new(-9.2f, Alto + 5.45f, 3.6f), .14f, .1f, ledRojo);
    }

    // ───────────────────────────── Mobiliario urbano ─────────────────────────────

    static void Mobiliario(Transform d)
    {
        // Jardineras de granito en la acera, a los lados de la escalinata
        Jardinera(d, new(1.9f, 0, -5.6f));
        Jardinera(d, new(1.9f, 0, 5.15f));
        // Macetas junto a la puerta
        foreach (int lado in new[] { -1, 1 })
        {
            var maceta = Prefab(d, SP + "Natures/Natures_Pot Bush_small.prefab", new(.55f, Acera + .26f, lado * 3.0f), 0, .8f);
            if (maceta != null) maceta.name = "Maceta";
        }
        // Bolardos de seguridad junto al bordillo
        for (int i = -2; i <= 2; i++)
        {
            float z = i * 1.25f;
            Cilindro(d, "Bolardo", new(2.95f, Acera + .45f, z), .2f, .9f, acero);
            Cilindro(d, "Remate del bolardo", new(2.95f, Acera + .92f, z), .23f, .05f, dorado);
            Solido(colisiones, "Bolardo", new(2.95f, Acera + .45f, z), new(.22f, .9f, .22f));
        }
        // Papeleras
        Papelera(d, new(2.55f, 0, -3.2f));
        Papelera(d, new(-2.0f, 0, Sur - 2.2f));
        // Banco de la acera sur, apoyado en la fachada
        var asiento = Prefab(d, SP + "Props/Props_Bench_1.prefab", new(-5.9f, Acera, Sur - .75f), 180, 1f);
        if (asiento != null) asiento.name = "Banco de la calle";
        // Contenedor en el callejón de detrás
        Caja(d, "Contenedor", new(-10.2f, .65f, Norte + 1.5f), new(1.1f, 1.3f, 1.9f), gris);
        Caja(d, "Tapa del contenedor", new(-10.2f, 1.33f, Norte + 1.5f), new(1.15f, .06f, 1.95f), negro);
        Solido(colisiones, "Contenedor", new(-10.2f, .65f, Norte + 1.5f), new(1.1f, 1.3f, 1.9f));
    }

    // ───────────────────────────── Luces ─────────────────────────────

    static void Luces(Transform l)
    {
        Color calida = new(1f, .82f, .6f), fria = new(.75f, .88f, 1f);
        Luz(l, "Entrada", new(1.0f, 3.4f, 0), calida, 6.5f, 2.6f);
        foreach (int lado in new[] { -1, 1 })
            Foco(l, "Columnas", new(1.35f, Acera + .3f, lado * 2.375f), new(.4f, 7.4f, lado * 2.375f), calida, 10f, 5f, 55f);
        Luz(l, "Cajero sur", new(.8f, 2.5f, -4.95f), fria, 3.5f, 1.4f);
        Luz(l, "Cajero norte", new(.8f, 2.5f, 4.55f), fria, 3.5f, 1.4f);
        Luz(l, "Puerta de servicio", new(-3.2f, 2.4f, Norte + .8f), calida, 4.5f, 1.3f);
    }

    // ───────────────────────────── Piezas ─────────────────────────────

    // Ventana sobre una fachada. "centro" está en el plano de la pared y "fuera" es hacia la calle.
    static void Ventana(Transform p, Vector3 centro, Vector3 fuera, float ancho, float alto, bool grande)
    {
        var g = Grupo(p, grande ? "Ventanal" : "Ventana");
        g.localPosition = centro;
        g.localRotation = Quaternion.LookRotation(fuera);
        // Dentro del grupo: x a lo largo de la fachada, y arriba, z hacia fuera
        Caja(g, "Cristal", new(0, 0, .03f), new(ancho, alto, .06f), vidrioFachada);
        Caja(g, "Recerco", new(0, alto * .5f + .07f, .06f), new(ancho + .28f, .14f, .12f), blanco);
        Caja(g, "Recerco", new(0, -alto * .5f - .07f, .06f), new(ancho + .28f, .14f, .12f), blanco);
        Caja(g, "Recerco", new(-ancho * .5f - .07f, 0, .06f), new(.14f, alto, .12f), blanco);
        Caja(g, "Recerco", new(ancho * .5f + .07f, 0, .06f), new(.14f, alto, .12f), blanco);
        Caja(g, "Parteluz", new(0, 0, .07f), new(.05f, alto, .03f), negro);
        Caja(g, "Travesaño", new(0, alto * .22f, .07f), new(ancho, .05f, .03f), negro);
        Caja(g, "Alféizar", new(0, -alto * .5f - .17f, .12f), new(ancho + .42f, .07f, .24f), blanco);
        if (grande)
        {
            Caja(g, "Guardapolvo", new(0, alto * .5f + .22f, .13f), new(ancho + .5f, .1f, .26f), blanco);
            Caja(g, "Clave", new(0, alto * .5f + .07f, .13f), new(.22f, .2f, .06f), dorado);
            Caja(g, "Barandilla", new(0, -alto * .5f + .35f, .12f), new(ancho, .04f, .04f), dorado);
        }
    }

    static void Cajero(Transform p, Vector3 pie, Vector3 fuera)
    {
        var g = Grupo(p, "Cajero automático");
        g.localPosition = pie + Vector3.up * Acera;
        g.localRotation = Quaternion.LookRotation(fuera);
        Caja(g, "Marco de granito", new(0, 1.15f, .06f), new(1.2f, 2.3f, .12f), granito);
        Caja(g, "Fondo", new(0, 1.1f, .125f), new(.98f, 2.05f, .01f), negro);
        Caja(g, "Cuerpo", new(0, .82f, .27f), new(.8f, 1.64f, .3f), acero);
        Caja(g, "Frente", new(0, 1.16f, .43f), new(.72f, .62f, .02f), grisOscuro);
        Caja(g, "Pantalla", new(0, 1.27f, .443f), new(.44f, .3f, .01f), pantalla);
        Caja(g, "Teclado", new(0, .93f, .47f), new(.32f, .06f, .14f), negro);
        Caja(g, "Ranura de tarjeta", new(.25f, 1.02f, .442f), new(.11f, .03f, .02f), dorado);
        Caja(g, "Dispensador", new(0, .78f, .422f), new(.4f, .05f, .02f), negro);
        Caja(g, "Franja luminosa", new(0, 1.69f, .43f), new(.8f, .06f, .02f), luzFria);
        Caja(g, "Visera", new(0, 2.2f, .35f), new(1.1f, .06f, .5f), blanco);
        Texto(g, "24H", new(0, 1.96f, .135f), Vector3.forward, .012f, new Color(1f, .84f, .5f), true);
        Solido(colisiones, "Cajero", g.TransformPoint(new Vector3(0, .82f, .27f)) - Origen, new(.8f, 1.64f, .8f));
    }

    // Estandarte granate colgado entre la primera y la segunda planta
    static void Estandarte(Transform p, Vector3 pie, Vector3 fuera)
    {
        var g = Grupo(p, "Estandarte");
        g.localPosition = pie;
        g.localRotation = Quaternion.LookRotation(fuera);
        Caja(g, "Barra", new(0, 8.0f, .25f), new(1.1f, .05f, .05f), dorado);
        Caja(g, "Soporte", new(0, 8.0f, .12f), new(.05f, .05f, .25f), dorado);
        Caja(g, "Tela", new(0, 6.45f, .25f), new(.95f, 3.1f, .03f), granate);
        Caja(g, "Fleco", new(0, 4.88f, .25f), new(.95f, .06f, .035f), dorado);
        Texto(g, "BC", new(0, 6.9f, .27f), Vector3.forward, .075f, new Color(1f, .84f, .5f), true);
        Texto(g, "1924", new(0, 6.05f, .27f), Vector3.forward, .03f, new Color(1f, .84f, .5f), true);
    }

    static void Aplique(Transform p, Vector3 pos, Vector3 fuera)
    {
        var g = Grupo(p, "Aplique");
        g.localPosition = pos;
        g.localRotation = Quaternion.LookRotation(fuera);
        Caja(g, "Placa", new(0, 0, .01f), new(.14f, .3f, .02f), dorado);
        Caja(g, "Brazo", new(0, 0, .09f), new(.04f, .04f, .16f), dorado);
        Cilindro(g, "Farol", new(0, .05f, .18f), .14f, .26f, luzCalida);
        Caja(g, "Sombrero", new(0, .2f, .18f), new(.2f, .03f, .2f), dorado);
    }

    static void CamaraDeSeguridad(Transform p, Vector3 pos, Vector3 fuera)
    {
        var g = Grupo(p, "Cámara de seguridad");
        g.localPosition = pos;
        g.localRotation = Quaternion.LookRotation(fuera);
        Caja(g, "Soporte", new(0, 0, .1f), new(.05f, .05f, .2f), blanco);
        var cuerpo = Caja(g, "Cámara", new(0, -.05f, .28f), new(.12f, .12f, .3f), blanco);
        cuerpo.localRotation = Quaternion.Euler(25, 0, 0);
        Cilindro(g, "Piloto", new(.05f, -.02f, .2f), .02f, .01f, ledRojo);
    }

    static void Jardinera(Transform p, Vector3 pie)
    {
        var g = Grupo(p, "Jardinera");
        g.localPosition = pie + Vector3.up * Acera;
        Caja(g, "Vaso de granito", new(0, .3f, 0), new(.95f, .6f, .95f), granito);
        Caja(g, "Borde", new(0, .61f, 0), new(1.02f, .04f, 1.02f), blanco);
        Caja(g, "Tierra", new(0, .6f, 0), new(.85f, .02f, .85f), tierra);
        var arbusto = Prefab(g, SP + "Natures/Natures_Bush_01.prefab", new(0, .6f, 0), 25, .7f);
        if (arbusto != null) arbusto.name = "Arbusto";
        Solido(colisiones, "Jardinera", pie + new Vector3(0, Acera + .3f, 0), new(.95f, .6f, .95f));
    }

    static void Papelera(Transform p, Vector3 pie)
    {
        var g = Grupo(p, "Papelera");
        g.localPosition = pie + Vector3.up * Acera;
        Cilindro(g, "Cubo", new(0, .42f, 0), .46f, .84f, negro);
        Cilindro(g, "Aro", new(0, .7f, 0), .48f, .05f, dorado);
        Cilindro(g, "Tapa", new(0, .87f, 0), .5f, .06f, grisOscuro);
        Solido(colisiones, "Papelera", pie + new Vector3(0, Acera + .45f, 0), new(.48f, .9f, .48f));
    }

    // ───────────────────────────── Ayudas ─────────────────────────────

    static Transform Grupo(Transform padre, string nombre)
    {
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        if (padre == null) Undo.RegisterCreatedObjectUndo(g.gameObject, "Crear " + nombre);
        else if (padre.parent == null) Undo.RegisterCreatedObjectUndo(g.gameObject, "Crear " + nombre);
        return g;
    }

    static Transform Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = tam;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    // Caja que además bloquea al jugador (y a los coches)
    static Transform Solida(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material m)
    {
        var t = Caja(padre, nombre, pos, tam, m);
        t.gameObject.AddComponent<BoxCollider>();
        return t;
    }

    static void Solido(Transform padre, string nombre, Vector3 centro, Vector3 tam)
    {
        var go = new GameObject("Collider · " + nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = centro;
        go.AddComponent<BoxCollider>().size = tam;
    }

    static Transform Cilindro(Transform padre, string nombre, Vector3 pos, float diametro, float alto, Material m, Vector3? giro = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(giro ?? Vector3.zero);
        go.transform.localScale = new(diametro, alto * .5f, diametro);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    static GameObject Prefab(Transform padre, string ruta, Vector3 pos, float giro, float escala)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (asset == null) { Debug.LogWarning("Banco: no existe el prefab " + ruta); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, padre);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, giro, 0) * asset.transform.localRotation;
        go.transform.localScale = asset.transform.localScale * escala;
        return go;
    }

    // Rótulo que se lee desde fuera (el que mira hacia -"fuera"). "local" = la dirección ya es local del padre.
    static void Texto(Transform padre, string texto, Vector3 pos, Vector3 fuera, float tam, Color color, bool local = false)
    {
        var go = new GameObject("Rótulo · " + texto.Replace('\n', ' '));
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.LookRotation(-fuera);
        var tm = go.AddComponent<TextMesh>();
        tm.font = fuente;
        tm.text = texto;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 64;
        tm.characterSize = tam;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = rotulo != null ? rotulo : fuente.material;
    }

    static void Luz(Transform padre, string nombre, Vector3 pos, Color color, float rango, float intensidad)
    {
        var go = new GameObject("Luz · " + nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = rango;
        l.intensity = intensidad;
        l.shadows = LightShadows.None;
    }

    static void Foco(Transform padre, string nombre, Vector3 pos, Vector3 objetivo, Color color, float rango, float intensidad, float angulo)
    {
        var go = new GameObject("Foco · " + nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.LookRotation(objetivo - pos);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = color;
        l.range = rango;
        l.intensity = intensidad;
        l.spotAngle = angulo;
        l.innerSpotAngle = angulo * .5f;
        l.shadows = LightShadows.None;
    }

    // ───────────────────────────── Materiales ─────────────────────────────

    static void CargarMateriales()
    {
        piedra = Cargar("Banco_Crema");
        blanco = Cargar("Banco_Blanco");
        granito = Cargar("Banco_MarmolOscuro");
        dorado = Cargar("Banco_Dorado");
        negro = Cargar("Banco_Negro");
        grisOscuro = Cargar("Banco_GrisOscuro");
        gris = Cargar("Banco_Gris");
        acero = Cargar("Banco_Acero");
        luzCalida = Cargar("Banco_LuzCalida");
        luzFria = Cargar("Banco_LuzFria");
        pantalla = Cargar("Banco_Pantalla");
        marmol = Cargar("Banco_Marmol");
        granate = Cargar("Banco_AlfombraGranate");
        ledRojo = Cargar("Banco_LedRojo");
        rotulo = Cargar("Banco_Rotulo");
        vidrioFachada = Nuevo("Banco_VidrioFachada", new Color(.16f, .22f, .27f), .93f, .35f);
        tierra = Nuevo("Banco_Tierra", new Color(.22f, .15f, .1f), .05f, 0f);
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    static Material Cargar(string nombre)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + nombre + ".mat");
        if (m == null) Debug.LogWarning("Falta el material " + nombre + ". Construye antes el interior (Tools/Banco/Construir interior).");
        return m;
    }

    static Material Nuevo(string nombre, Color color, float suavidad, float metalico)
    {
        string ruta = Mats + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suavidad);
        m.SetFloat("_Metallic", metalico);
        EditorUtility.SetDirty(m);
        return m;
    }
}
