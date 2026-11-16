using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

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
    public Vector3 pitchAxis = Vector3.right;        // eje local en el que se inclina
    [Range(0f, 1f)] public float neckShare = 0.3f;   // cuánto del pitch gira el cuello
    [Range(0f, 1f)] public float headShare = 0.4f;   // cuánto gira la cabeza
    
    [Header("Cámara al interactuar")]
    public float interactionCameraDown = 0.12f;
    public float interactionCameraForward = 0.15f;
    public float interactionCameraDuration = 1f;

    CharacterController controller;
    Camera cam;
    float yVelocity;                 // Velocidad vertical (salto y gravedad)
    float pitch;                     // Giro de la cámara arriba/abajo
    float currentHeight;             // Altura actual del personaje
    float bobTimer;                  // Contador para el balanceo
    float currentBob;                // Balanceo actual de la cámara
    bool crouching;                  // true = está agachado (se guarda entre frames)
    bool cursorLocked = true;        // true = jugando, false = menú abierto
    float currentMaxLookDown;        // Límite actual hacia abajo (cambia suavemente)
    bool sprinting = false;
    float interactionTimer;
    float interactionBlend;
    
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
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb == null || mouse == null)
        {
            return;
        }

        // 1. CURSOR: Escape o Tab para mostrar/ocultar
        if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
        {
            SetCursor(!cursorLocked);
        }

        // 2. MIRAR (solo si estamos jugando)
        if (cursorLocked)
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

        if (cursorLocked)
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
            speed = sprintSpeed;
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

        // Mantener la cámara acompañando suavemente la animación de interacción.
        if (interactionTimer > 0f)
        {
            interactionTimer -= Time.deltaTime;
        }

        float targetInteractionBlend = interactionTimer > 0f ? 1f : 0f;

        interactionBlend = Mathf.MoveTowards(
            interactionBlend,
            targetInteractionBlend,
            6f * Time.deltaTime
        );

        float targetCameraY =
            eyeHeight - 0.06f + currentBob
            - interactionCameraDown * interactionBlend;

        float targetCameraZ = interactionCameraForward * interactionBlend;

        cameraHolder.localPosition = new Vector3(
            0f,
            Mathf.Lerp(
                cameraHolder.localPosition.y,
                targetCameraY,
                cameraSpeed * Time.deltaTime
            ),
            Mathf.Lerp(
                cameraHolder.localPosition.z,
                targetCameraZ,
                10f * Time.deltaTime
            )
        );
        

        float targetFov = normalFov;

        if (sprinting)
        {
            targetFov = sprintFov;
        }

        if (!controller.isGrounded)      // Si no estamos en el suelo, estamos en el aire
        {
            targetFov = jumpFov;
        }

        if (mascaraPuesta)
        {
            targetFov -= mascaraFovReduccion;
        }

        if (mascaraVolume != null)
        {
            mascaraVolume.weight = Mathf.MoveTowards(
                mascaraVolume.weight,
                mascaraPuesta ? 1f : 0f,
                mascaraFadeSpeed * Time.deltaTime
            );
        }
        
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 8f * Time.deltaTime);

        bool wantsInteract = false;
        bool wantsLeave = false;
        Transform zonaElegida = null;

        if (cursorLocked && kb.eKey.wasPressedThisFrame)
        {
            if (mascaraPuesta)
            {
                zonaElegida = ZonaCercana();
                wantsLeave = zonaElegida != null;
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
            if (wantsInteract)
            {
                if (ponerMascara != null) ponerMascara.IniciarCoger();
                animator.SetTrigger("IsInteracting");
                interactionTimer = interactionCameraDuration;
            }

            if (wantsLeave)
            {
                if (ponerMascara != null) ponerMascara.IniciarDejar(zonaElegida);
                animator.SetTrigger("IsLeaving");
                interactionTimer = interactionCameraDuration;
            }
        }
    }

    // true = cursor oculto (jugando) | false = cursor visible (menú)
    // Es público para poder llamarlo desde tu inventario o menú de pausa
    
    void LateUpdate()
    {
        if (neckBone == null || headBone == null) return;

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
        // Solo si existe, aún no se la ha puesto (sigue sin padre) y está cerca
        if (mascara == null || mascara.parent != null) return false;

        return Vector3.Distance(transform.position, mascara.position) <= distanciaInteraccion;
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
