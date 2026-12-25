using UnityEngine;

[RequireComponent(typeof(AimCursor))]
public class InkPainter : MonoBehaviour
{
    private const int InkCost = 1;

    [Header("References")]
    [SerializeField] private InkLine linePrefab;
    [SerializeField] private Transform linesParent;
    [SerializeField] private BoxCollider2D tutorialZone;

    [Header("Limits")]
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private float minLength = 1f;
    [SerializeField] private float maxLength = 4f;

    [Header("Line quality")]
    [SerializeField] private float pointSpacing = 0.1f;
    [SerializeField] private float pointRadius = 0.08f;

    [Header("Feedback")]
    [SerializeField] private Color validColor = Color.green;
    [SerializeField] private Color invalidColor = Color.red;
    [SerializeField] private Color fullColor = Color.yellow;

    private AimCursor aim;
    private InkLine current;
    private bool full;

    private bool LongEnough => current.Length >= minLength;

    void Awake()
    {
        aim = GetComponent<AimCursor>();
    }

    void OnDisable()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
    }

    void Update()
    {
        if (aim.IsUsing)
        {
            if (current == null) Begin(aim.Point);
            else Extend(aim.Point);
        }
        else if (current != null)
        {
            Finish();
        }

        if (aim.IsActive) aim.SetColor(CrosshairColor());
    }


    private void Begin(Vector2 point)
    {
        if (!CanStart(point)) return;

        current = Instantiate(linePrefab, Vector3.zero, Quaternion.identity, linesParent);
        current.Begin(point);
        current.SetDraft(true);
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
            target = Vector2.MoveTowards(last, target, remaining);
            full = true;
        }

        current.Add(target);
        current.SetDraft(!LongEnough);
    }


    private void Finish()
    {
        if (LongEnough)
        {
            current.Seal();
            InkCounter.Add(-InkCost);
        }
        else
        {
            Destroy(current.gameObject);
        }

        current = null;
    }


    private bool CanStart(Vector2 point)
    {
        return InkCounter.Count >= InkCost && !IsBlocked(point);
    }

    private bool IsBlocked(Vector2 point)
    {
        if (tutorialZone != null && GameFlow.Instance.Phase < GamePhase.Coop)
        {
            if (!tutorialZone.OverlapPoint(point)) return true;
        }

        return Physics2D.OverlapCircle(point, pointRadius, blockingLayers);
    }


    private Color CrosshairColor()
    {
        if (current == null) return CanStart(aim.Point) ? validColor : invalidColor;
        if (full) return fullColor;
        if (!LongEnough) return invalidColor;
        return validColor;
    }
}