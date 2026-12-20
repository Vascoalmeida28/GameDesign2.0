using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(AimCursor))]
public class PhaseLock : MonoBehaviour
{
    [SerializeField] private GamePhase unlockPhase = GamePhase.Coop;

    private PlayerMovement movement;
    private AimCursor aim;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        aim = GetComponent<AimCursor>();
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

    void OnPhase(GamePhase phase)
    {
        bool locked = phase < unlockPhase;
        movement.SetLocked(locked);
        if (!locked) aim.RequireRelease();
    }
}