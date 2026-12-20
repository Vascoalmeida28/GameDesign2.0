using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovement))]
[DefaultExecutionOrder(-50)]
public class AimCursor : MonoBehaviour
{
    private const float StickDeadzone = 0.2f;

    [Header("References")]
    [SerializeField] private Transform crosshair;
    [SerializeField] private SpriteRenderer crosshairRenderer;

    [Header("Aim")]
    [SerializeField] private float range = 4f;
    [SerializeField] private float cagedRange = 0f;
    [SerializeField] private float stickSpeed = 8f;
    [SerializeField] private float hideDelay = 1.5f;
    [SerializeField] private bool mouseControlled = true;

    private PlayerMovement movement;
    private Camera cam;
    private Vector2 offset;
    private float idleTimer;
    private bool waitRelease;

    public Vector2 Point { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsUsing { get; private set; }

    private float CurrentRange
    {
        get
        {
            bool caged = cagedRange > 0f && GameFlow.Instance != null && GameFlow.Instance.Phase < GamePhase.Coop;
            return caged ? cagedRange : range;
        }
    }

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        cam = Camera.main;
        idleTimer = hideDelay;
        crosshair.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        IsActive = false;
        IsUsing = false;
        if (crosshair != null) crosshair.gameObject.SetActive(false);
    }

    void Update()
    {
        bool padAvailable = movement.useGamepad && movement.gamepadIndex < Gamepad.all.Count;

        if (padAvailable) UpdatePad(Gamepad.all[movement.gamepadIndex]);
        else UpdateMouse();

        offset = Vector2.ClampMagnitude(offset, CurrentRange);

        if (waitRelease)
        {
            if (IsUsing) IsUsing = false;
            else waitRelease = false;
        }

        Point = (Vector2)transform.position + offset;

        if (crosshair.gameObject.activeSelf != IsActive)
            crosshair.gameObject.SetActive(IsActive);

        if (IsActive) crosshair.position = Point;
    }

    public void RequireRelease()
    {
        waitRelease = true;
    }

    public void SetColor(Color color)
    {
        crosshairRenderer.color = color;
    }

    public void SetSize(float diameter)
    {
        Sprite sprite = crosshairRenderer.sprite;
        if (sprite == null) return;

        float spriteWidth = sprite.bounds.size.x;
        float parentScale = crosshair.parent != null ? crosshair.parent.lossyScale.x : 1f;
        float scale = diameter / spriteWidth / Mathf.Max(0.0001f, parentScale);
        crosshair.localScale = new Vector3(scale, scale, 1f);
    }

    private void UpdatePad(Gamepad pad)
    {
        Vector2 stick = pad.rightStick.ReadValue();
        bool moved = stick.magnitude > StickDeadzone;
        bool pressed = pad.rightTrigger.isPressed;

        if (moved)
            offset += stick * stickSpeed * Time.deltaTime;

        if (moved || (IsActive && pressed)) idleTimer = 0f;
        else idleTimer += Time.deltaTime;

        IsActive = idleTimer < hideDelay;
        IsUsing = IsActive && pressed;
    }

    private void UpdateMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouseControlled)
        {
            IsActive = false;
            IsUsing = false;
            return;
        }

        IsActive = mouse.rightButton.isPressed;
        IsUsing = IsActive && mouse.leftButton.isPressed;

        if (!IsActive) return;

        bool refresh = mouse.rightButton.wasPressedThisFrame || mouse.delta.ReadValue() != Vector2.zero;
        if (!refresh) return;

        Vector3 screen = mouse.position.ReadValue();
        screen.z = Mathf.Abs(cam.transform.position.z);
        Vector2 world = cam.ScreenToWorldPoint(screen);
        offset = world - (Vector2)transform.position;
    }
}