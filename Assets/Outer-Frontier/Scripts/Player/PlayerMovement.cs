using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento")]
    public float walkSpeed = 1000f;
    public float runSpeed = 2000f;
    public float rotationSpeed = 15f;

    [Header("Física e Gravidade")]
    public float extraGravity = 2000f;
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.2f;
    public float groundCheckRadius = 0.3f;

    [Header("Colisão com Obstáculos")]
    public LayerMask obstacleLayer;
    public float wallCheckDistance = 2f;

    [Header("Câmera")]
    public Transform cameraTransform;

    [Header("Fome")]
    [Tooltip("Reservado para uso futuro (ex: modificador de velocidade). Hoje não afeta o movimento.")]
    public PlayerHunger hunger;

    [Header("Animação")]
    public Animator animator;

    [Header("Estamina")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 150f;
    public float staminaRegenRate = 100f;
    public float regenDelay = 1.5f;
    [Range(0f, 1f)] public float minStaminaToRunPercent = 0.5f;

    public bool IsExhausted { get; private set; } = false;
    private float regenTimer;

    private Rigidbody rb;
    private Collider playerCollider;
    private Vector3 moveDirection;
    private bool isGrounded;
    private bool isRunning;
    private float currentSpeed;
    private bool isHittingWall;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        currentStamina = maxStamina;
    }

    // Chamado quando o script é desativado (ex: transição de cena)
    void OnDisable()
    {
        StopMovement();
    }

    // Para o personagem na hora, mesmo com Shift e WASD pressionados
    public void StopMovement()
    {
        moveDirection = Vector3.zero;
        isRunning = false;
        currentSpeed = 0f;

        if (rb != null && !rb.isKinematic) rb.linearVelocity = Vector3.zero;
        if (animator != null && animator.isActiveAndEnabled) animator.SetFloat("Speed", 0f);
    }

    void Update()
    {
        if (InventoryUI.IsOpen || CraftingNpc.IsMenuOpen || PauseManager.IsPaused || HidingSpot.PlayerIsHiding)
        {
            moveDirection = Vector3.zero; isRunning = false; currentSpeed = 0f;
            if (rb != null && !rb.isKinematic) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            UpdateAnimator();
            HandleStamina();
            return;
        }

        HandleInput();
        CheckGrounded();
        CheckWall();
        UpdateAnimator();
        HandleStamina();
    }

    void HandleInput()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (KeyBindings.GetHeld(GameAction.MoveForward)) vertical += 1f;
        if (KeyBindings.GetHeld(GameAction.MoveBack)) vertical -= 1f;
        if (KeyBindings.GetHeld(GameAction.MoveRight)) horizontal += 1f;
        if (KeyBindings.GetHeld(GameAction.MoveLeft)) horizontal -= 1f;

        bool wantsToRun = KeyBindings.GetHeld(GameAction.Run) && !IsExhausted;

        Vector3 inputDir = new Vector3(horizontal, 0f, vertical).normalized;
        bool isMoving = inputDir.magnitude >= 0.1f;

        isRunning = wantsToRun && isMoving;

        if (isMoving && cameraTransform != null)
        {
            Vector3 camForward = cameraTransform.forward; Vector3 camRight = cameraTransform.right;
            camForward.y = 0f; camRight.y = 0f; camForward.Normalize(); camRight.Normalize();
            moveDirection = (camForward * vertical + camRight * horizontal).normalized;
        }
        else moveDirection = Vector3.zero;

        currentSpeed = isRunning ? runSpeed : walkSpeed;
    }

    void HandleStamina()
    {
        if (isRunning && moveDirection.magnitude >= 0.1f)
        {
            currentStamina -= staminaDrainRate * Time.deltaTime;
            regenTimer = regenDelay;
            if (currentStamina <= 0f) { currentStamina = 0f; IsExhausted = true; }
        }
        else
        {
            if (regenTimer > 0f) regenTimer -= Time.deltaTime;
            else if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                if (IsExhausted && currentStamina >= (maxStamina * minStaminaToRunPercent)) IsExhausted = false;
            }
        }
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
    }

    void FixedUpdate()
    {
        if (HidingSpot.PlayerIsHiding) return;
        rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
        MoveCharacter();
    }

    void MoveCharacter()
    {
        float currentYVelocity = Mathf.Min(rb.linearVelocity.y, 0f);

        if (moveDirection.magnitude >= 0.1f && !isHittingWall)
        {
            Vector3 targetVelocity = moveDirection * currentSpeed;
            rb.linearVelocity = new Vector3(targetVelocity.x, currentYVelocity, targetVelocity.z);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDirection), rotationSpeed * Time.deltaTime);
        }
        else rb.linearVelocity = new Vector3(0f, currentYVelocity, 0f);
    }

    void CheckWall()
    {
        isHittingWall = false;
        if (moveDirection.magnitude < 0.1f || playerCollider == null) return;

        float radius = playerCollider.bounds.extents.x * 0.8f;
        Vector3 origin = transform.position + Vector3.up * (playerCollider.bounds.size.y * 0.4f);

        if (Physics.SphereCast(origin, radius, moveDirection, out RaycastHit hit, wallCheckDistance * 10f, obstacleLayer))
            isHittingWall = true;
    }

    void UpdateAnimator()
    {
        if (animator == null) return;
        float animationSpeed = isRunning ? runSpeed : (moveDirection.magnitude >= 0.1f ? walkSpeed : 0f);
        animator.SetFloat("Speed", animationSpeed);
    }

    void CheckGrounded()
    {
        isGrounded = Physics.CheckSphere(
            transform.position + Vector3.down * (groundCheckDistance * 100f),
            groundCheckRadius * 100f,
            groundLayer
        );
    }
}