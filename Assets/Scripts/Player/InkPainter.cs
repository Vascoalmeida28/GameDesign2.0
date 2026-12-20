using UnityEngine;

[RequireComponent(typeof(AimCursor))]
public class InkPainter : MonoBehaviour
{
    private const int InkCost = 1;

    [Header("References")]
    [SerializeField] private InkLine linePrefab;
    [SerializeField] private Transform linesParent;

    [Header("Limits")]
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private float minLength = 1f;
    [SerializeField] private float maxLength = 4f;

    [Header("Line quality")]
    [SerializeField] private float pointSpacing = 0.1f;
    [SerializeField] private float pointRadius = 0.08f;

    [Header("Feedback")]
    [SerializeField] private float crosshairSize = 0.3f;
    [SerializeField] private Color validColor = Color.green;
    [SerializeField] private Color invalidColor = Color.red;
    [SerializeField] private Color fullColor = Color.yellow;

    private AimCursor aim;
    private InkLine current;
    private bool full;

    void Awake()
    {
        aim = GetComponent<AimCursor>();
    }

    void Start()
    {
        aim.SetSize(crosshairSize);
    }

    void OnDisable()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
    }

    void Update()
    {
        if (!aim.IsActive)
        {
            if (current != null) Finish();
            return;
        }

        Vector2 target = aim.Point;
        bool blocked = IsBlocked(target);
        bool painting = aim.IsUsing;

        if (painting && current == null) Begin(target, blocked);
        else if (painting && current != null) Extend(target);
        else if (!painting && current != null) Finish();

        UpdateColor(blocked);
    }

    private bool IsBlocked(Vector2 point)
    {
        return Physics2D.OverlapCircle(point, pointRadius, blockingLayers);
    }

    private void Begin(Vector2 target, bool blocked)
    {
        if (blocked || InkCounter.Count < InkCost) return;

        current = Instantiate(linePrefab, Vector3.zero, Quaternion.identity, linesParent);
        current.Begin(target);
        full = false;
    }

    private void Extend(Vector2 target)
    {
        if (full) return;

        Vector2 last = current.Last;
        float distance = Vector2.Distance(last, target);
        if (distance < pointSpacing) return;
        if (IsBlocked(target)) return;
        if (Physics2D.Linecast(last, target, blockingLayers)) return;

        float remaining = maxLength - current.Length;
        if (distance >= remaining)
        {
            target = last + (target - last) / distance * remaining;
            full = true;
        }

        current.Add(target);
    }

    private void Finish()
    {
        if (current.Length < minLength)
        {
            Destroy(current.gameObject);
        }
        else
        {
            current.Seal();
            InkCounter.Add(-InkCost);
        }

        current = null;
    }

    private void UpdateColor(bool blocked)
    {
        Color color;

        if (current != null)
        {
            if (full) color = fullColor;
            else if (current.Length < minLength) color = invalidColor;
            else color = validColor;
        }
        else
        {
            color = (!blocked && InkCounter.Count >= InkCost) ? validColor : invalidColor;
        }

        aim.SetColor(color);
    }
}