using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovement))]
[DefaultExecutionOrder(-50)]
public class AimCursor : MonoBehaviour
{
    [SerializeField] private Transform crosshair;
    [SerializeField] private SpriteRenderer crosshairRenderer;
    [SerializeField] private float range = 4f;
    [SerializeField] private float cagedRange = 0f;
    [SerializeField] private float stickSpeed = 8f;
    [SerializeField] private float hideDelay = 1.5f;
    [SerializeField] private bool mouseControlled = true;

    private PlayerMovement movement;
    private Vector2 offset;
    private float idleTime;
    private bool waitRelease;

    public Vector2 Point { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsUsing { get; private set; }

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        idleTime = hideDelay;
        crosshair.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        IsActive = IsUsing = false;
        if (crosshair != null) crosshair.gameObject.SetActive(false);
    }

    void Update()
    {
        if (movement.useGamepad && movement.gamepadIndex < Gamepad.all.Count)
            ReadPad(Gamepad.all[movement.gamepadIndex]);
        else
            ReadMouse();

        if (waitRelease)
        {
            waitRelease = IsUsing;
            IsUsing = false;
        }

        bool caged = cagedRange > 0f && GameFlow.Instance != null && GameFlow.Instance.Phase < GamePhase.Coop;
        offset = Vector2.ClampMagnitude(offset, caged ? cagedRange : range);
        Point = (Vector2)transform.position + offset;

        crosshair.position = Point;
        crosshair.gameObject.SetActive(IsActive);
    }

    private void ReadPad(Gamepad pad)
    {
        Vector2 stick = pad.rightStick.ReadValue();
        bool moved = stick.magnitude > 0.2f;
        bool pressed = pad.rightTrigger.isPressed;

        if (moved) offset += stick * stickSpeed * Time.deltaTime;

        idleTime = moved || (IsActive && pressed) ? 0f : idleTime + Time.deltaTime;

        IsActive = idleTime < hideDelay;
        IsUsing = IsActive && pressed;
    }

    private void ReadMouse()
    {
        Mouse mouse = Mouse.current;
        IsActive = mouseControlled && mouse != null && mouse.rightButton.isPressed;
        IsUsing = IsActive && mouse.leftButton.isPressed;

        if (!IsActive) return;
        if (!mouse.rightButton.wasPressedThisFrame && mouse.delta.ReadValue() == Vector2.zero) return;

        Vector3 screen = mouse.position.ReadValue();
        screen.z = Mathf.Abs(Camera.main.transform.position.z);
        offset = Camera.main.ScreenToWorldPoint(screen) - transform.position;
    }


    public void RequireRelease() => waitRelease = true;

    public void SetColor(Color color) => crosshairRenderer.color = color;
}