using UnityEngine;

[RequireComponent(typeof(AimCursor))]
public class MonoEraser : MonoBehaviour
{
    [Header("Eraser")]
    [SerializeField] private ErasableCage cage;
    [SerializeField] private LayerMask inkLayer;
    [SerializeField] private float radius = 0.4f;
    [SerializeField] private int inkRefund = 1;

    private AimCursor aim;
    private Vector2 lastPoint;
    private bool hasLast;

    void Awake()
    {
        aim = GetComponent<AimCursor>();
    }

    void OnDisable()
    {
        hasLast = false;
    }

    void Update()
    {
        if (aim.IsActive && aim.IsUsing) EraseAlong(aim.Point);
        else hasLast = false;
    }

    private void EraseAlong(Vector2 target)
    {
        if (!hasLast) lastPoint = target;

        float step = Mathf.Max(0.05f, radius * 0.4f);

        do
        {
            lastPoint = Vector2.MoveTowards(lastPoint, target, step);
            EraseAt(lastPoint);
        }
        while (lastPoint != target);
        hasLast = true;
    }

    private void EraseAt(Vector2 point)
    {
        if (cage != null) cage.Erase(point, radius);

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, radius, inkLayer))
        {
            InkLine line = hit.GetComponentInParent<InkLine>();
            if (line == null || !line.Erase(point, radius)) continue;

            InkCounter.Add(inkRefund);
            GameLog.Write(this, "action", "erase_line", InkCounter.Count.ToString());
        }
    }
}