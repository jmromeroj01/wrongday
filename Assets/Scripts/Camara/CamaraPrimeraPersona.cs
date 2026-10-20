using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class CamaraPrimeraPersona : MonoBehaviour
{
    public Transform cameraHolder;      // Objeto vacío que contiene la cámara

    [Header("Movimiento")]
    public float walkSpeed = 4f;
    public float sprintSpeed = 7f;
    public float crouchSpeed = 2f;
    public float acceleration = 12f;    // Más alto = acelera/frena más rápido
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Altura")]
    public float standingHeight = 1.72f;
    public float crouchHeight = 1.0f;

    [Header("Cámara")]
    public float sensitivity = 0.12f;
    public float normalFov = 70f;
    public float sprintFov = 80f;

    CharacterController controller;
    Camera cam;
    Vector3 velocity;       // Velocidad horizontal (con aceleración)
    float yVelocity;        // Velocidad vertical (gravedad y salto)
    float pitch;            // Rotación arriba/abajo de la cámara
    float height;           // Altura actual del personaje
    float bobTimer;
    bool crouching;
    bool cursorLocked = true;   // true = jugando, false = menú/inventario abierto

    void Start()
    {
        controller = GetComponent<CharacterController>();
        cam = cameraHolder.GetComponentInChildren<Camera>();
        height = standingHeight;

        SetCursor(true);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // ---------- CURSOR (Escape o Tab para mostrar/ocultar) ----------
        if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
            SetCursor(!cursorLocked);

        // Si el juego perdió el foco y el cursor se soltó, un clic lo vuelve a bloquear
        if (cursorLocked && Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            SetCursor(true);

        // ---------- MIRAR (solo con el cursor bloqueado) ----------
        if (cursorLocked)
        {
            Vector2 look = mouse.delta.ReadValue() * sensitivity;
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            cameraHolder.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        // ---------- AGACHARSE ----------
        // Rayo hacia arriba desde dentro del cuerpo: si da, hay techo y no te puedes levantar
        bool ceilingAbove = Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.up,
                                            standingHeight, ~0, QueryTriggerInteraction.Ignore);
        crouching = (cursorLocked && kb.leftCtrlKey.isPressed) || (crouching && ceilingAbove);

        height = Mathf.Lerp(height, crouching ? crouchHeight : standingHeight, 10f * Time.deltaTime);
        controller.height = height;
        controller.center = new Vector3(0f, height / 2f, 0f);

        // ---------- MOVER (sin teclas si hay un menú abierto) ----------
        float x = 0f, y = 0f;
        if (cursorLocked)
        {
            x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        }
        Vector3 direction = Vector3.ClampMagnitude(transform.right * x + transform.forward * y, 1f);

        bool grounded = controller.isGrounded;
        bool sprinting = cursorLocked && kb.leftShiftKey.isPressed && y > 0f && !crouching && grounded;

        float speed = crouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);
        velocity = Vector3.MoveTowards(velocity, direction * speed, acceleration * Time.deltaTime);

        // ---------- SALTO Y GRAVEDAD ----------
        if (grounded && yVelocity < 0f) yVelocity = -2f;
        if (cursorLocked && grounded && kb.spaceKey.wasPressedThisFrame && !crouching)
            yVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        yVelocity += gravity * Time.deltaTime;

        controller.Move((velocity + Vector3.up * yVelocity) * Time.deltaTime);

        // ---------- CÁMARA (altura, balanceo y FOV) ----------
        float bob = 0f;
        if (grounded && velocity.magnitude > 0.1f)
        {
            bobTimer += Time.deltaTime * velocity.magnitude * 1.6f;
            bob = Mathf.Sin(bobTimer * Mathf.PI) * 0.03f;
        }
        cameraHolder.localPosition = new Vector3(0f, height - 0.1f + bob, 0f);

        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, sprinting ? sprintFov : normalFov, 8f * Time.deltaTime);
    }

    // true = cursor oculto y fijo en el centro | false = cursor visible y libre
    // Es público para que lo puedas llamar desde tu inventario o menú de pausa
    public void SetCursor(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}