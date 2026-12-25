using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(AimCursor))]
public class PhaseLock : MonoBehaviour
{
    [SerializeField] private GamePhase unlockPhase = GamePhase.Coop;
    [SerializeField] private BoxCollider2D platformZone;
    [SerializeField] private LayerMask inkLayer;

    private PlayerMovement movement;
    private AimCursor aim;
    private MonoEraser eraser;
    private bool locked;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        aim = GetComponent<AimCursor>();
        eraser = GetComponent<MonoEraser>();
    }

    void Start()
    {
        GameFlow.Instance.PhaseChanged += OnPhase;
        OnPhase(GameFlow.Instance.Phase);
    }

    void OnDestroy()
    {
        if (GameFlow.Instance) GameFlow.Instance.PhaseChanged -= OnPhase;
    }

    void Update()
    {
        if (eraser == null || platformZone == null) return;

        Bounds area = platformZone.bounds;
        bool hasPlatform = Physics2D.OverlapBox(area.center, area.size, 0f, inkLayer) != null;

        eraser.enabled = !locked || hasPlatform;
        aim.enabled = eraser.enabled;
    }

    void OnPhase(GamePhase phase)
    {
        locked = phase < unlockPhase;
        movement.SetLocked(locked);
        if (!locked) aim.RequireRelease();
    }
}