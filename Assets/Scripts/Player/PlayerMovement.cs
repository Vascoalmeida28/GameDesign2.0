using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private CapsuleCollider2D capsule;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    [Header("Input")]
    public bool useGamepad;
    public int gamepadIndex = 0;

    [Header("Speed")]
    [SerializeField] private float maxSpeed = 5f;
    [SerializeField] private float crouchSpeedMultiplier = 0.5f;

    [Header("Horizontal smoothing")]
    [SerializeField] private float groundAccelTime = 0.17f;   // acel no chão
    [SerializeField] private float groundDecelTime = 0.15f;   // travar no chão
    [SerializeField] private float airAccelTime = 0.27f;      // acel no ar
    [SerializeField] private float airDecelTime = 0.38f;      // travar no ar
    [SerializeField] private float turnMultiplier = 1.2f;     // inverter mais depressa

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.6f;         // altura do salto
    [SerializeField] private float timeToApex = 0.38f;        // tempo até ao topo
    [SerializeField] private float coyoteTime = 0.12f;        // saltar depois de sair da borda
    [SerializeField] private float jumpBufferTime = 0.12f;    // carregar antes de aterrar

    [Header("Gravity")]
    [SerializeField] private float fallMultiplier = 1.25f;    // cair mais depressa
    [SerializeField] private float apexMultiplier = 0.8f;     // flutuar no topo
    [SerializeField] private float apexSpeed = 1f;            // o que conta como "topo"
    [SerializeField] private float jumpCutMultiplier = 2f;    // largar o botão = salto baixo
    [SerializeField] private float maxFallSpeed = 12f;

    [Header("Lock")]
    [SerializeField] private bool movementLocked;

    public bool IsGrounded { get; private set; }
    public bool IsCrouched { get; private set; }
    public Vector2 Velocity => rb.linearVelocity;
    public bool MovementLocked => movementLocked;

    private float horizontalInput;
    private bool crouchInput;
    private bool jumpHeld;
    private bool inputBlocked;

    private float coyoteTimer;
    private float jumpBufferTimer;
    private float jumpLockoutTimer;

    private Vector2 standSize;
    private Vector2 standOffset;
    private float smoothVelocity;
    private bool isFacingRight = true;
    private int lastLoggedDirection;

    public float autoMove;

    void Awake()
    {
        standSize = capsule.size;
        standOffset = capsule.offset;
    }

    void Start()
    {
        InkCounter.Reset();
        SetLocked(movementLocked);
    }

    void OnDisable()
    {
        horizontalInput = 0f;
        jumpBufferTimer = 0f;
    }

    void Update()
    {
        ReadInput();
        LogMovement();
        Flip();
    }

    void FixedUpdate()
    {
        CheckGround();

        if (movementLocked) return;

        Crouch();
        Jump();
        Move();
        ApplyGravity();
    }


    private void ReadInput()
    {
        horizontalInput = 0f;
        crouchInput = false;
        jumpHeld = false;

        if (autoMove != 0f)
        {
            horizontalInput = autoMove;
            return;
        }

        if (inputBlocked)
        {
            jumpBufferTimer = 0f;
            return;
        }

        bool jumpPressed = false;

        if (useGamepad) jumpPressed = ReadGamepad();
        else jumpPressed = ReadKeyboard();

        if (movementLocked)
        {
            jumpBufferTimer = 0f;
            return;
        }

        if (jumpPressed)
        {
            GameLog.Write(this, "action", "jump", "");
            jumpBufferTimer = jumpBufferTime;
        }
    }


    private bool ReadKeyboard()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;

        if (keyboard.aKey.isPressed) horizontalInput -= 1f;
        if (keyboard.dKey.isPressed) horizontalInput += 1f;

        crouchInput = keyboard.leftCtrlKey.isPressed;
        jumpHeld = keyboard.spaceKey.isPressed;

        return keyboard.spaceKey.wasPressedThisFrame;
    }

    private bool ReadGamepad()
    {
        if (gamepadIndex >= Gamepad.all.Count) return false;
        Gamepad pad = Gamepad.all[gamepadIndex];

        float stick = pad.leftStick.x.ReadValue();
        float strength = Mathf.InverseLerp(0.2f, 1f, Mathf.Abs(stick));
        horizontalInput = strength * Mathf.Sign(stick);

        if (pad.dpad.left.isPressed) horizontalInput = -1f;
        if (pad.dpad.right.isPressed) horizontalInput = 1f;

        crouchInput = pad.buttonEast.isPressed;
        jumpHeld = pad.buttonSouth.isPressed;

        return pad.buttonSouth.wasPressedThisFrame;
    }


    private void Move()
    {
        float targetSpeed = horizontalInput * maxSpeed;
        if (IsCrouched) targetSpeed *= crouchSpeedMultiplier;

        float currentSpeed = rb.linearVelocity.x;
        bool onGround = coyoteTimer > 0f;
        bool moving = Mathf.Abs(horizontalInput) > 0.05f;
        float smoothTime;

        if (moving)
        {
            if (onGround) smoothTime = groundAccelTime;
            else smoothTime = airAccelTime;

            bool turning = Mathf.Abs(currentSpeed) > 0.1f && Mathf.Sign(targetSpeed) != Mathf.Sign(currentSpeed);
            if (turning) smoothTime /= turnMultiplier;
        }
        else
        {
            if (onGround) smoothTime = groundDecelTime;
            else smoothTime = airDecelTime;
        }

        float newSpeed = Mathf.SmoothDamp(currentSpeed, targetSpeed, ref smoothVelocity, Mathf.Max(0.01f, smoothTime));
        rb.linearVelocity = new Vector2(newSpeed, rb.linearVelocity.y);
    }


    private void CheckGround()
    {
        jumpLockoutTimer -= Time.fixedDeltaTime;
        jumpBufferTimer -= Time.fixedDeltaTime;
        coyoteTimer -= Time.fixedDeltaTime;

        bool touching = Physics2D.OverlapCircle(groundCheck.position, 0.2f, groundLayer);
        IsGrounded = touching && jumpLockoutTimer <= 0f;

        if (IsGrounded) coyoteTimer = coyoteTime;
    }

    private void Jump()
    {
        if (jumpBufferTimer <= 0f) return;
        if (coyoteTimer <= 0f) return;

        float jumpSpeed = 2f * jumpHeight / timeToApex;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);

        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        jumpLockoutTimer = 0.1f;
        IsGrounded = false;
    }


    private void ApplyGravity()
    {
        float gravity = 2f * jumpHeight / (timeToApex * timeToApex);
        float scale = gravity / Mathf.Abs(Physics2D.gravity.y);

        float verticalSpeed = rb.linearVelocity.y;

        if (!IsGrounded)
        {
            if (Mathf.Abs(verticalSpeed) < apexSpeed) scale *= apexMultiplier;
            else if (verticalSpeed < 0f) scale *= fallMultiplier;
            else if (!jumpHeld) scale *= jumpCutMultiplier;
        }

        rb.gravityScale = scale;

        if (verticalSpeed < -maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
    }


    private void Crouch()
    {
        if (crouchInput == IsCrouched) return;
        if (!crouchInput && !CanStand()) return;

        IsCrouched = crouchInput;

        if (IsCrouched)
        {
            capsule.size = new Vector2(standSize.x, standSize.y / 2f);
            capsule.offset = new Vector2(standOffset.x, standOffset.y - standSize.y / 4f);
            GameLog.Write(this, "action", "crouch", "1");
        }
        else
        {
            capsule.size = standSize;
            capsule.offset = standOffset;
            GameLog.Write(this, "action", "crouch", "0");
        }
    }

    private bool CanStand()
    {
        Vector2 center = transform.TransformPoint(standOffset);
        float width = standSize.x * Mathf.Abs(transform.lossyScale.x);
        float height = standSize.y * Mathf.Abs(transform.lossyScale.y);
        Vector2 size = new Vector2(width, height) * 0.95f;

        return !Physics2D.OverlapBox(center, size, 0f, groundLayer);
    }

    private void Flip()
    {
        if (movementLocked) return;
        
        bool turnLeft = isFacingRight && horizontalInput < -0.05f;
        bool turnRight = !isFacingRight && horizontalInput > 0.05f;
        if (!turnLeft && !turnRight) return;

        isFacingRight = !isFacingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private void LogMovement()
    {
        int direction = Mathf.RoundToInt(horizontalInput);
        if (direction == lastLoggedDirection) return;

        GameLog.Write(this, "action", "move", direction.ToString());
        lastLoggedDirection = direction;
    }


    public void SetLocked(bool locked)
    {
        movementLocked = locked;

        if (locked)
        {
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }
        else
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    public void SetInputBlocked(bool blocked)
    {
        inputBlocked = blocked;
        if (blocked) jumpBufferTimer = 0f;
    }
}