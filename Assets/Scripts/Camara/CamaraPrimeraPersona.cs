using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[DefaultExecutionOrder(50)]
[RequireComponent(typeof(CharacterController))]
public class CamaraPrimeraPersona : MonoBehaviour
{
    [Header("Máscara")]
    public Volume mascaraVolume;             // arrastra el Global Volume
    public float mascaraFovReduccion = 15f;  // cuánto se estrecha el campo de visión
    public float mascaraFadeSpeed = 1.5f;    // lo rápido que aparece el efecto
    [HideInInspector] public bool mascaraPuesta;
    public PonerMascara ponerMascara;    // UAL1_Standard
    public Transform[] zonasDejar;       // arrastra aquí las ZonaDejar
    
    public Transform cameraHolder;   // Objeto vacío que tiene la cámara dentro
    public Animator animator;        // Animator del modelo del personaje (UAL1_Standard)
    
    public Transform mascara;                  // arrastra aquí Mask_Bear
    public float distanciaInteraccion = 2.5f;  // a qué distancia puedes cogerla

    [Header("Velocidades")]
    public float walkSpeed = 4f;     // Caminar
    public float sprintSpeed = 7f;   // Correr (Shift)
    public float crouchSpeed = 2f;   // Agachado (Ctrl)

    [Header("Salto")]
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Altura")]
    public float standingHeight = 1.72f;
    public float crouchHeight = 1.0f;

    [Header("Cámara")]
    public float sensitivity = 0.12f;
    public float normalFov = 70f;
    public float sprintFov = 80f;
    public float jumpFov = 85f;      // FOV mientras estás en el aire
    public float normalMaxLookDown = 87f;   // Máximo hacia abajo andando o parado
    public float sprintMaxLookDown = 70f;   // Máximo hacia abajo corriendo
    public float lookLimitSpeed = 5f;       // Lo rápido que cambia el límite (más bajo = más suave)

    [Header("Balanceo de cámara (al andar)")]
    public float bobAmount = 0.02f;  // Cuánto sube y baja (más alto = se nota más)
    public float bobFrequency = 1.5f;// Lo rápido que sube y baja
    
    [Header("Cabeza")]
    public Transform neckBone;                       // neck_01
    public Transform headBone;                       // Head
    [Min(0f)] public float bajarCabeza = 0.045f;      // metros hacia el cuello
    public Vector3 pitchAxis = Vector3.right;        // eje local en el que se inclina
    [Range(0f, 1f)] public float neckShare = 0.3f;   // cuánto del pitch gira el cuello
    [Range(0f, 1f)] public float headShare = 0.4f;   // cuánto gira la cabeza
    
    [Header("Cámara de la máscara")]
    public bool cinematicaMascara = true;
    [Range(35f, 85f)] public float anguloCinematicaMascara = 66f;
    [Min(0.8f)] public float distanciaCinematicaMascara = 2.05f;

    CharacterController controller;
    Camera cam;
    Camera camaraConModeloOculto;
    int capasCamaraOriginales;
    SkinnedMeshRenderer modeloPrimeraPersona;
    SkinnedMeshRenderer modeloSombra;
    ShadowCastingMode sombrasOriginales;
    Mesh mallaCompleta;
    Mesh mallaSinCabeza;
    Transform cabezaAjustada;
    Vector3 posicionCabezaAnimada;
    Vector3 posicionCabezaAjustada;
    readonly Stack<(Camera camara, Mesh malla)> renderizados = new();
    float yVelocity;                 // Velocidad vertical (salto y gravedad)
    float pitch;                     // Giro de la cámara arriba/abajo
    float currentHeight;             // Altura actual del personaje
    float bobTimer;                  // Contador para el balanceo
    float currentBob;                // Balanceo actual de la cámara
    bool crouching;                  // true = está agachado (se guarda entre frames)
    public bool Agachado => crouching;   // lo usan los guardias de la mansión (agachado se te ve menos)
    bool cursorLocked = true;        // true = jugando, false = menú abierto
    float currentMaxLookDown;        // Límite actual hacia abajo (cambia suavemente)
    bool sprinting = false;
    Vector3 posicionCamaraAntesMascara;
    Quaternion rotacionCamaraAntesMascara;
    int capasAntesMascara;
    bool vistaCinematicaMascara;
    bool modeloVisibleEnCinematica;
    readonly RaycastHit[] impactosCamaraMascara = new RaycastHit[24];
    public bool EnInteraccionMascara => ponerMascara != null && ponerMascara.EnCurso;
    public bool MovilEnUso { get; private set; }
    public bool InventarioEnUso { get; private set; }
    public bool EnEscenaDirigida { get; private set; }

    public void FijarEscenaDirigida(bool activa)
    {
        RestaurarCamaraMascara();
        RestaurarPosicionCabeza();
        EnEscenaDirigida = activa;
    }
    public bool PuedeUsarMovil => !EnEscenaDirigida && controller != null && controller.isGrounded && !crouching
        && !EnInteraccionMascara && animator != null && animator.layerCount > 0
        && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Movimiento");

    public void BloquearParaMovil(bool bloquear) => MovilEnUso = bloquear;
    public void BloquearParaInventario(bool bloquear) => InventarioEnUso = bloquear;

    public void AjustarVistaLocal(float giro, float inclinacion)
    {
        transform.rotation = Quaternion.Euler(0f, giro, 0f);
        pitch = inclinacion;
        yVelocity = 0f;
        if (cameraHolder != null) cameraHolder.localRotation = Quaternion.Euler(pitch,0f,0f);
    }
    
    void OnEnable()
    {
        if (cameraHolder == null || animator == null)
            return;

        if (headBone == null && animator.isHuman)
            headBone = animator.GetBoneTransform(HumanBodyBones.Head);

        int capaOculta = LayerMask.NameToLayer("MascaraJugador");
        Camera camara = cameraHolder.GetComponentInChildren<Camera>();
        if (capaOculta < 0 || camara == null)
            return;

        camaraConModeloOculto = camara;
        capasCamaraOriginales = camara.cullingMask;
        camara.cullingMask &= ~(1 << capaOculta);

        foreach (SkinnedMeshRenderer modelo in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh malla = modelo.sharedMesh;
            if (malla == null)
                continue;

            Mesh variante = Resources.Load<Mesh>("PrimeraPersona/" + malla.name);
            if (variante == null || variante.vertexCount != malla.vertexCount
                || variante.subMeshCount != malla.subMeshCount)
                continue;

            modeloPrimeraPersona = modelo;
            mallaCompleta = malla;
            mallaSinCabeza = variante;
            PrepararSombra(modelo);
            Camera.onPreCull += PrepararRenderizado;
            Camera.onPostRender += RestaurarRenderizado;
            RenderPipelineManager.beginCameraRendering += PrepararRenderizadoSRP;
            RenderPipelineManager.endCameraRendering += RestaurarRenderizadoSRP;
            break;
        }
    }

    void OnDisable()
    {
        RestaurarCamaraMascara();
        RestaurarPosicionCabeza();
        Camera.onPreCull -= PrepararRenderizado;
        Camera.onPostRender -= RestaurarRenderizado;
        RenderPipelineManager.beginCameraRendering -= PrepararRenderizadoSRP;
        RenderPipelineManager.endCameraRendering -= RestaurarRenderizadoSRP;

        if (camaraConModeloOculto != null)
            camaraConModeloOculto.cullingMask = capasCamaraOriginales;
        camaraConModeloOculto = null;

        if (modeloPrimeraPersona != null)
        {
            modeloPrimeraPersona.sharedMesh = mallaCompleta;
            modeloPrimeraPersona.shadowCastingMode = sombrasOriginales;
        }
        if (modeloSombra != null)
        {
            modeloSombra.enabled = false;
            Destroy(modeloSombra.gameObject);
        }
        modeloSombra = null;
        modeloPrimeraPersona = null;
        renderizados.Clear();
    }

    void PrepararSombra(SkinnedMeshRenderer modelo)
    {
        sombrasOriginales = modelo.shadowCastingMode;
        if (sombrasOriginales != ShadowCastingMode.On
            && sombrasOriginales != ShadowCastingMode.TwoSided)
            return;

        // La sombra usa los mismos huesos y la malla completa, incluso en primera persona.
        GameObject objetoSombra = new GameObject("Sombra del personaje");
        objetoSombra.layer = modelo.gameObject.layer;
        objetoSombra.transform.SetParent(modelo.transform, false);
        modeloSombra = objetoSombra.AddComponent<SkinnedMeshRenderer>();
        modeloSombra.sharedMesh = mallaCompleta;
        modeloSombra.sharedMaterials = modelo.sharedMaterials;
        modeloSombra.bones = modelo.bones;
        modeloSombra.rootBone = modelo.rootBone;
        modeloSombra.localBounds = modelo.localBounds;
        modeloSombra.quality = modelo.quality;
        modeloSombra.updateWhenOffscreen = modelo.updateWhenOffscreen;
        modeloSombra.renderingLayerMask = modelo.renderingLayerMask;
        modeloSombra.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        modeloSombra.enabled = modelo.enabled && !modelo.forceRenderingOff;
        modelo.shadowCastingMode = ShadowCastingMode.Off;
    }

    void PrepararRenderizado(Camera camara)
    {
        if (modeloPrimeraPersona == null)
            return;

        if (modeloSombra != null)
            modeloSombra.enabled = modeloPrimeraPersona.enabled && !modeloPrimeraPersona.forceRenderingOff;

        // Un reflejo puede renderizar su cámara mientras se está dibujando la del jugador.
        renderizados.Push((camara, modeloPrimeraPersona.sharedMesh));
        modeloPrimeraPersona.sharedMesh = camara == camaraConModeloOculto && !modeloVisibleEnCinematica && !EnEscenaDirigida
            ? mallaSinCabeza
            : mallaCompleta;
    }

    void RestaurarRenderizado(Camera camara)
    {
        if (modeloPrimeraPersona != null && renderizados.TryPeek(out var anterior)
            && anterior.camara == camara)
            modeloPrimeraPersona.sharedMesh = renderizados.Pop().malla;
    }

    void PrepararRenderizadoSRP(ScriptableRenderContext contexto, Camera camara)
    {
        PrepararRenderizado(camara);
    }

    void RestaurarRenderizadoSRP(ScriptableRenderContext contexto, Camera camara)
    {
        RestaurarRenderizado(camara);
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        cam = cameraHolder.GetComponentInChildren<Camera>();
        currentHeight = standingHeight;
        SetCursor(true);
        currentMaxLookDown = normalMaxLookDown;
    }

    void Update()
    {
        RestaurarCamaraMascara();
        RestaurarPosicionCabeza();
        // En conversaciones de la campaña (escena dirigida) el personaje se queda quieto: antes se salía
        // aquí sin tocar "Speed" y seguía con la animación de andar/correr que llevaba al llegar.
        if (EnEscenaDirigida && animator != null) animator.SetFloat("Speed", 0f, 0.1f, Time.deltaTime);
        if (EnEscenaDirigida || PausaJuego.Activa || TransicionEscena.EnCurso) return;
        if (MovilEnUso || InventarioEnUso)
        {
            if (animator != null) animator.SetFloat("Speed", 0f, 0.1f, Time.deltaTime);   // quieto con el móvil o el inventario
            yVelocity = controller.isGrounded ? -2f : yVelocity + gravity * Time.deltaTime;
            controller.Move(Vector3.up * (yVelocity * Time.deltaTime));
            if (animator != null) animator.SetBool("IsGrounded", controller.isGrounded);
            return;
        }

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb == null || mouse == null)
        {
            return;
        }

        // Tab abre el inventario (InventarioJugador). Escape lo gestiona el menú de pausa.

        // 2. MIRAR (solo si estamos jugando)
        bool interaccionMascara = EnInteraccionMascara;
        if (cursorLocked && !interaccionMascara)
        {
            Vector2 look = mouse.delta.ReadValue() * sensitivity;

            transform.Rotate(0f, look.x, 0f);        // Girar izquierda/derecha
            pitch = pitch - look.y;                  // Mirar arriba/abajo (el límite se pone en el paso 4)
        }

        // 3. LEER TECLAS (si hay menú abierto, todo queda en falso)
        float x = 0f;   // Izquierda / derecha
        float z = 0f;   // Atrás / adelante
        bool wantsSprint = false;
        bool wantsCrouch = false;
        bool wantsJump = false;

        if (cursorLocked && !interaccionMascara)
        {
            if (kb.dKey.isPressed)
            {
                x += 1f;
            }
            if (kb.aKey.isPressed)
            {
                x -= 1f;
            }
            if (kb.wKey.isPressed)
            {
                z += 1f;
            }
            if (kb.sKey.isPressed)
            {
                z -= 1f;
            }

            wantsSprint = kb.leftShiftKey.isPressed;
            wantsCrouch = kb.leftCtrlKey.isPressed;
            wantsJump = kb.spaceKey.wasPressedThisFrame;
        }

        // 3b. AGACHARSE: si sueltas Ctrl pero hay techo encima, te quedas agachado
        if (wantsCrouch)
        {
            crouching = true;
        }
        else if (crouching)
        {
            // Lanzamos una esfera hacia arriba para ver si hay algo que nos impida levantarnos
            float checkRadius = controller.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * controller.radius;
            float distance = standingHeight - controller.radius - checkRadius;

            bool ceilingAbove = Physics.SphereCast(origin, checkRadius, Vector3.up, out RaycastHit hit,
                                                   distance, ~0, QueryTriggerInteraction.Ignore);

            if (!ceilingAbove)
            {
                crouching = false;       // Hay espacio, nos levantamos
            }
        }

        // 4. SPRINT: se puede activar en cualquier momento mientras avanzas
        sprinting = false;
        if (wantsSprint && z > 0f && !crouching)
        {
            sprinting = true;
        }

        // 4b. LIMITAR LA MIRADA HACIA ABAJO (con transición suave)
        float targetMaxLookDown = normalMaxLookDown;
        if (sprinting)
        {
            targetMaxLookDown = sprintMaxLookDown;
        }

        currentMaxLookDown = Mathf.Lerp(currentMaxLookDown, targetMaxLookDown, lookLimitSpeed * Time.deltaTime);

        pitch = Mathf.Clamp(pitch, -85f, currentMaxLookDown);
        cameraHolder.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        // 5. ELEGIR VELOCIDAD
        float speed = walkSpeed;
        if (crouching)
        {
            speed = crouchSpeed;
        }
        else if (sprinting)
        {
            speed = sprintSpeed*(LocalesCiudad.EnRefrigerio ? 1.12f : 1f);
        }

        // 6. AGACHARSE (cambiar altura poco a poco)
        float targetHeight = standingHeight;
        if (crouching)
        {
            targetHeight = crouchHeight;
        }

        currentHeight = Mathf.Lerp(currentHeight, targetHeight, 10f * Time.deltaTime);
        controller.height = currentHeight;
        controller.center = new Vector3(0f, currentHeight / 2f, 0f);

        // 7. SALTO Y GRAVEDAD
        if (controller.isGrounded && yVelocity < 0f)
        {
            yVelocity = -2f;                                     // Mantenerse pegado al suelo
        }

        if (wantsJump && controller.isGrounded && !crouching)
        {
            yVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        yVelocity += gravity * Time.deltaTime;

        // 8. MOVER AL PERSONAJE
        Vector3 direction = transform.right * x + transform.forward * z;
        direction = Vector3.ClampMagnitude(direction, 1f);       // Evita ir más rápido en diagonal

        Vector3 movement = direction * speed;
        movement.y = yVelocity;
        controller.Move(movement * Time.deltaTime);

        // 8b. GOLPE EN LA CABEZA: si chocamos con un techo al subir, dejamos de subir
        if ((controller.collisionFlags & CollisionFlags.Above) != 0 && yVelocity > 0f)
        {
            yVelocity = 0f;
        }

        // 9. BALANCEO: la cámara sube y baja un poquito al andar
        float targetBob = 0f;
        bool moving = (x != 0f || z != 0f);

        if (moving && controller.isGrounded)
        {
            bobTimer += Time.deltaTime * speed * bobFrequency;   // Más velocidad = balanceo más rápido
            targetBob = Mathf.Sin(bobTimer) * bobAmount;
        }

        // Si paramos o saltamos, el balanceo vuelve a 0 suavemente
        currentBob = Mathf.Lerp(currentBob, targetBob, 15f * Time.deltaTime);

        // 10. CÁMARA: altura, interacción y FOV

        float eyeHeight = crouching
            ? crouchHeight - 0.10f
            : standingHeight - 0.10f;

        // La cámara baja más rápido al agacharse.
        float cameraSpeed = crouching ? 25f : 10f;

        cameraHolder.localPosition = new Vector3(0f,
            Mathf.Lerp(cameraHolder.localPosition.y, eyeHeight - 0.06f + currentBob, cameraSpeed * Time.deltaTime),
            Mathf.Lerp(cameraHolder.localPosition.z, 0f, 10f * Time.deltaTime));

        float targetFov = normalFov;

        if (sprinting)
        {
            targetFov = sprintFov;
        }

        if (!controller.isGrounded)      // Si no estamos en el suelo, estamos en el aire
        {
            targetFov = jumpFov;
        }

        if (mascaraPuesta && !interaccionMascara)
        {
            targetFov -= mascaraFovReduccion;
        }

        if (mascaraVolume != null)
        {
            mascaraVolume.weight = Mathf.MoveTowards(
                mascaraVolume.weight,
                mascaraPuesta && !interaccionMascara ? 1f : 0f,
                mascaraFadeSpeed * Time.deltaTime
            );
        }
        
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 8f * Time.deltaTime);

        bool wantsInteract = false;
        bool wantsLeave = false;
        Transform zonaElegida = null;

        if (cursorLocked && !interaccionMascara && ponerMascara != null && controller.isGrounded
            && !InventarioJugador.ReservaInteraccion(this)
            && !InventarioJugador.TieneObjetoEnMano
            && !crouching && kb.eKey.wasPressedThisFrame)
        {
            if (mascaraPuesta)
            {
                zonaElegida = ZonaCercana();
                wantsLeave = zonaElegida != null && !ponerMascara.Comprada;
            }
            else
            {
                wantsInteract = MascaraAlAlcance();
            }
        }
        
        // 11. ANIMACIONES: le contamos al Animator qué está haciendo el personaje
        if (animator != null)
        {
            // Velocidad solo en horizontal (sin contar si sube o baja)
            float horizontalSpeed = 0f;
            if (moving)
            {
                horizontalSpeed = speed;
            }

            animator.SetFloat("Speed", horizontalSpeed, 0.1f, Time.deltaTime);
            animator.SetBool("IsGrounded", controller.isGrounded);
            animator.SetBool("IsCrouching", crouching);
            if (wantsInteract) ponerMascara.IniciarCoger();
            if (wantsLeave) ponerMascara.IniciarDejar(zonaElegida);
        }
    }

    // true = cursor oculto (jugando) | false = cursor visible (menú)
    // Es público para poder llamarlo desde tu inventario o menú de pausa
    
    void LateUpdate()
    {
        if (EnEscenaDirigida) return;
        AplicarCamaraMascara();
        if (headBone == null) return;

        if (neckBone != null && !MovilEnUso && !EnInteraccionMascara)
            AplicarInclinacionCabeza();

        if (bajarCabeza > 0f && headBone.parent != null)
        {
            cabezaAjustada = headBone;
            posicionCabezaAnimada = headBone.localPosition;
            posicionCabezaAjustada = posicionCabezaAnimada
                - headBone.parent.InverseTransformVector(transform.up * bajarCabeza);
            headBone.localPosition = posicionCabezaAjustada;
        }
    }

    void RestaurarCamaraMascara()
    {
        if (!vistaCinematicaMascara) return;
        if (cameraHolder != null)
            cameraHolder.SetLocalPositionAndRotation(posicionCamaraAntesMascara, rotacionCamaraAntesMascara);
        if (cam != null) cam.cullingMask = capasAntesMascara;
        vistaCinematicaMascara = modeloVisibleEnCinematica = false;
    }

    void AplicarCamaraMascara()
    {
        if (!cinematicaMascara || !EnInteraccionMascara || cam == null || cameraHolder == null) return;
        float avance = ponerMascara.Avance;
        float mezcla = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.30f, avance))
            * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.83f, 1f, avance)));
        if (mezcla <= 0f) return;

        Vector3 origen = cam.transform.position;
        Vector3 baseFrontal = Quaternion.AngleAxis(Mathf.Lerp(35f, anguloCinematicaMascara, mezcla), transform.up)
            * transform.forward;
        Vector3 desplazamiento = (baseFrontal * distanciaCinematicaMascara + transform.up * 0.15f) * mezcla;
        Vector3 direccion = desplazamiento.normalized;
        float distancia = desplazamiento.magnitude;
        int impactos = distancia > 0f ? Physics.SphereCastNonAlloc(origen, 0.12f, direccion,
            impactosCamaraMascara, distancia, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) : 0;
        for (int i = 0; i < impactos; i++)
        {
            Transform obstaculo = impactosCamaraMascara[i].transform;
            if (obstaculo.IsChildOf(transform) || (mascara != null && obstaculo.IsChildOf(mascara)))
                continue;
            distancia = Mathf.Min(distancia, Mathf.Max(0f, impactosCamaraMascara[i].distance - 0.035f));
        }

        Vector3 posicion = origen + direccion * distancia;
        Vector3 pecho = headBone != null ? headBone.position - transform.up * 0.24f : origen - transform.up * 0.24f;
        Vector3 foco = Vector3.Lerp(pecho, ponerMascara.PuntoAccion, 0.40f);
        Vector3 hacia = foco - posicion;
        float giro = mezcla * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 0.92f, distancia));
        Quaternion orientacion = hacia.sqrMagnitude > 1e-5f
            ? Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(hacia, transform.up), giro)
            : cam.transform.rotation;

        posicionCamaraAntesMascara = cameraHolder.localPosition;
        rotacionCamaraAntesMascara = cameraHolder.localRotation;
        capasAntesMascara = cam.cullingMask;
        vistaCinematicaMascara = true;
        modeloVisibleEnCinematica = distancia > 0.52f;
        int capa = LayerMask.NameToLayer("MascaraJugador");
        if (modeloVisibleEnCinematica && capa >= 0) cam.cullingMask |= 1 << capa;

        Quaternion giroHolder = orientacion * Quaternion.Inverse(cam.transform.rotation) * cameraHolder.rotation;
        cameraHolder.rotation = giroHolder;
        cameraHolder.position += posicion - cam.transform.position;
    }

    void RestaurarPosicionCabeza()
    {
        // Si el Animator ya escribió otra pose, se respeta la nueva posición.
        if (cabezaAjustada != null && cabezaAjustada.localPosition.Equals(posicionCabezaAjustada))
            cabezaAjustada.localPosition = posicionCabezaAnimada;
        cabezaAjustada = null;
    }

    void AplicarInclinacionCabeza()
    {
        // Si estamos corriendo, no inclinamos el cuello
        // ni la cabeza verticalmente.
        float verticalPitch = sprinting ? 0f : pitch;

        neckBone.localRotation *= Quaternion.AngleAxis(
            verticalPitch * neckShare,
            pitchAxis
        );

        headBone.localRotation *= Quaternion.AngleAxis(
            verticalPitch * headShare,
            pitchAxis
        );
    }
    
    Transform ZonaCercana()
    {
        Transform mejor = null;
        float mejorDist = distanciaInteraccion;

        foreach (var z in zonasDejar)
        {
            if (z == null) continue;
            float d = Vector3.Distance(transform.position, z.position);
            if (d <= mejorDist)
            {
                mejor = z;
                mejorDist = d;
            }
        }
        return mejor;
    }
    
    bool MascaraAlAlcance()
    {
        if (cam == null || mascara == null || mascara.parent != null
            || Vector3.Distance(transform.position, mascara.position) > distanciaInteraccion)
            return false;

        Ray mira = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float distanciaVisible = Vector3.Distance(mira.origin, mascara.position) + 0.25f;
        int impactos = Physics.RaycastNonAlloc(mira, impactosCamaraMascara, distanciaVisible,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        float masCercano = float.PositiveInfinity;
        bool apuntaAMascara = false;
        for (int i = 0; i < impactos; i++)
        {
            RaycastHit impacto = impactosCamaraMascara[i];
            bool esMascara = impacto.transform.IsChildOf(mascara);
            if (impacto.distance >= masCercano || impacto.transform.IsChildOf(transform)
                || (impacto.collider.isTrigger && !esMascara))
                continue;

            masCercano = impacto.distance;
            apuntaAMascara = esMascara;
        }
        return apuntaAMascara;
    }

    public void SetCursor(bool locked)
    {
        cursorLocked = locked;

        if (locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
