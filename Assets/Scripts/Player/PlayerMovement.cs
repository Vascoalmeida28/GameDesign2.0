using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class PlayerMovement : MonoBehaviour
{
    private const float StickDeadzone = 0.2f;
    private const float GroundCheckRadius = 0.2f;
    private const float CrouchHitboxMultiplier = 0.5f;
    private const float CanStandBoxScale = 0.95f;
    private const float JumpLockoutTime = 0.1f;
    private const float InputThreshold = 0.05f;

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [FormerlySerializedAs("collider")]
    [SerializeField] private CapsuleCollider2D capsule;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    [Header("Input")]
    public bool useGamepad;
    public int gamepadIndex = 0;

    [Header("Speed")]
    [SerializeField] private float maxSpeed = 5.0f;
    [Range(0.1f, 1f)]
    [SerializeField] private float crouchSpeedMultiplier = 0.5f;

    [Header("Horizontal smoothing")]
    [SerializeField] private float groundAccelTime = 0.17f;
    [SerializeField] private float groundDecelTime = 0.15f;
    [SerializeField] private float airAccelTime = 0.27f;
    [SerializeField] private float airDecelTime = 0.38f;
    [SerializeField] private float turnMultiplier = 1.2f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.6f;
    [SerializeField] private float timeToApex = 0.38f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Gravity")]
    [SerializeField] private float fallMultiplier = 1.25f;
    [SerializeField] private float apexMultiplier = 0.8f;
    [SerializeField] private float apexSpeed = 1f;
    [SerializeField] private float jumpCutMultiplier = 2f;
    [SerializeField] private float maxFallSpeed = 12f;

    [Header("Lock")]
    [SerializeField] private bool movementLocked;

    public bool IsGrounded => isGrounded;
    public bool IsCrouched => isCrouched;
    public Vector2 Velocity => rb.linearVelocity;
    public bool MovementLocked => movementLocked;

    private Vector2 standSize, standOffset;
    private Vector2 crouchSize, crouchOffset;

    private float horizontalInput;
    private bool crouchInput;
    private bool jumpHeld;

    private bool isGrounded;
    private bool isCrouched;
    private bool isFacingRight = true;

    private float coyoteCounter;
    private float jumpBufferCounter;
    private float jumpLockout;
    private float velocityXRef;
    private int lastLoggedDirection;

    private bool inputBlocked;

    private float JumpVelocity => 2f * jumpHeight / timeToApex;
    private float BaseGravityScale => 2f * jumpHeight / (timeToApex * timeToApex) / Mathf.Abs(Physics2D.gravity.y);

    void Awake()
    {
        standSize = capsule.size;
        standOffset = capsule.offset;

        crouchSize = new Vector2(standSize.x, standSize.y * CrouchHitboxMultiplier);
        crouchOffset = standOffset - new Vector2(0f, (standSize.y - crouchSize.y) * 0.5f);

        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    void Start()
    {
        InkCounter.Reset();
        SetLocked(movementLocked);
    }

    void OnDisable()
    {
        horizontalInput = 0f;
        jumpBufferCounter = 0f;
    }

    void Update()
    {
        ReadInput();
        LogMovement();
        HandleFlip();
    }

    void FixedUpdate()
    {
        UpdateGroundState();
        if (movementLocked) return;
        UpdateCrouch();
        TryJump();
        MoveHorizontally();
        ApplyGravity();
    }


    private void ReadInput()
    {
        horizontalInput = 0f;
        crouchInput = false;
        jumpHeld = false;

        bool jumpPressed = useGamepad ? ReadGamepad() : ReadKeyboard();

        if (inputBlocked)
        {
            horizontalInput = 0f;
            crouchInput = false;
            jumpHeld = false;
            jumpBufferCounter = 0f;
            return;
        }

        if (movementLocked)
        {
            jumpBufferCounter = 0f;
            return;
        }

        if (!jumpPressed) return;

        GameLog.Write(this, "action", "jump", "");
        jumpBufferCounter = jumpBufferTime;
    }


    private bool ReadKeyboard()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;

        if (kb.aKey.isPressed) horizontalInput -= 1f;
        if (kb.dKey.isPressed) horizontalInput += 1f;

        crouchInput = kb.leftCtrlKey.isPressed;
        jumpHeld = kb.spaceKey.isPressed;
        return kb.spaceKey.wasPressedThisFrame;
    }

    private bool ReadGamepad()
    {
        if (gamepadIndex >= Gamepad.all.Count) return false;
        Gamepad pad = Gamepad.all[gamepadIndex];

        float stick = pad.leftStick.x.ReadValue();
        float magnitude = Mathf.Abs(stick);
        horizontalInput = magnitude < StickDeadzone ? 0f : Mathf.Sign(stick) * Mathf.InverseLerp(StickDeadzone, 1f, magnitude);

        if (pad.dpad.left.isPressed) horizontalInput = -1f;
        if (pad.dpad.right.isPressed) horizontalInput = 1f;

        crouchInput = pad.buttonEast.isPressed;
        jumpHeld = pad.buttonSouth.isPressed;
        return pad.buttonSouth.wasPressedThisFrame;
    }


    private void UpdateGroundState()
    {
        jumpLockout -= Time.fixedDeltaTime;
        jumpBufferCounter -= Time.fixedDeltaTime;

        isGrounded = jumpLockout <= 0f && Physics2D.OverlapCircle(groundCheck.position, GroundCheckRadius, groundLayer);

        coyoteCounter = isGrounded ? coyoteTime : coyoteCounter - Time.fixedDeltaTime;
    }


    private void TryJump()
    {
        if (jumpBufferCounter <= 0f || coyoteCounter <= 0f) return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, JumpVelocity);

        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        jumpLockout = JumpLockoutTime;
        isGrounded = false;
    }


    private void MoveHorizontally()
    {
        float speed = maxSpeed * (isCrouched ? crouchSpeedMultiplier : 1f);
        float target = horizontalInput * speed;
        float velocityX = rb.linearVelocity.x;

        bool onGround = coyoteCounter > 0f;

        float smoothTime;
        if (Mathf.Abs(horizontalInput) > InputThreshold)
        {
            smoothTime = onGround ? groundAccelTime : airAccelTime;

            bool turning = Mathf.Abs(velocityX) > 0.1f && Mathf.Sign(target) != Mathf.Sign(velocityX);
            if (turning) smoothTime /= turnMultiplier;
        }
        else
        {
            smoothTime = onGround ? groundDecelTime : airDecelTime;
        }

        velocityX = Mathf.SmoothDamp(velocityX, target, ref velocityXRef, Mathf.Max(0.01f, smoothTime));
        rb.linearVelocity = new Vector2(velocityX, rb.linearVelocity.y);
    }


    private void ApplyGravity()
    {
        float velocityY = rb.linearVelocity.y;
        float scale = BaseGravityScale;

        if (!isGrounded)
        {
            if (Mathf.Abs(velocityY) < apexSpeed) scale *= apexMultiplier;
            else if (velocityY < 0f) scale *= fallMultiplier;
            else if (!jumpHeld) scale *= jumpCutMultiplier;
        }

        rb.gravityScale = scale;

        if (velocityY < -maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
    }


    private void UpdateCrouch()
    {
        if (crouchInput == isCrouched) return;

        if (!crouchInput && !CanStand()) return;

        isCrouched = crouchInput;
        GameLog.Write(this, "action", "crouch", isCrouched ? "1" : "0");

        capsule.size = isCrouched ? crouchSize : standSize;
        capsule.offset = isCrouched ? crouchOffset : standOffset;
    }

    private bool CanStand()
    {
        Vector2 origin = transform.TransformPoint(standOffset);

        Vector3 s = transform.lossyScale;
        Vector2 size = new Vector2(standSize.x * Mathf.Abs(s.x), standSize.y * Mathf.Abs(s.y)) * CanStandBoxScale;

        return !Physics2D.OverlapBox(origin, size, 0f, groundLayer);
    }


    private void HandleFlip()
    {
        bool shouldFlip = (isFacingRight && horizontalInput < -InputThreshold) || (!isFacingRight && horizontalInput > InputThreshold);
        if (!shouldFlip) return;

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

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, GroundCheckRadius);
    }


    public void SetLocked(bool locked)
    {
        movementLocked = locked;
        if (locked)
        {
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
        }
        else
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }


    public void SetInputBlocked(bool blocked)
    {
        inputBlocked = blocked;
        if (blocked) jumpBufferCounter = 0f;
    }
}