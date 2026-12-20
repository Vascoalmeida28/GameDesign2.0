using UnityEngine;

public class PlayerSortSwapper : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private SpriteRenderer chroma;
    [SerializeField] private SpriteRenderer mono;

    [Header("Preso")]
    [SerializeField] private int chromaCagedOrder = 10;
    [SerializeField] private int monoCagedOrder = 0;

    [Header("Coop")]
    [SerializeField] private int topOrder = 1;
    [SerializeField] private int bottomOrder = 0;

    private bool coop;
    private bool wasOverlapping;
    private bool chromaLeftOnContact;
    private bool chromaTop = true;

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
        coop = phase == GamePhase.Coop;
        ApplyOrder();
    }

    void Update()
    {
        if (!coop) return;

        bool isOverlapping = chroma.bounds.Intersects(mono.bounds);
        bool chromaIsLeft = chroma.bounds.center.x < mono.bounds.center.x;

        if (isOverlapping && !wasOverlapping)
            chromaLeftOnContact = chromaIsLeft;
        else if (!isOverlapping && wasOverlapping && chromaIsLeft != chromaLeftOnContact)
        {
            chromaTop = !chromaTop;
            ApplyOrder();
        }

        wasOverlapping = isOverlapping;
    }

    private void ApplyOrder()
    {
        if (!coop)
        {
            chroma.sortingOrder = chromaCagedOrder;
            mono.sortingOrder = monoCagedOrder;
            return;
        }

        chroma.sortingOrder = chromaTop ? topOrder : bottomOrder;
        mono.sortingOrder = chromaTop ? bottomOrder : topOrder;
    }
}