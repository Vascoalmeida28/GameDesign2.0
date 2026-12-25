using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer), typeof(EdgeCollider2D))]
public class InkLine : MonoBehaviour
{
    [SerializeField] private float colliderRadius = 0.03f;
    [SerializeField] private float completeAt = 0.7f;
    [SerializeField] private float restoreDelay = 2f;
    [SerializeField] private float restoreSpeed = 40f;
    [SerializeField] private int pointsOffStart = 3;
    [SerializeField] private int pointsOffEnd = 3;

    private readonly List<Vector2> points = new List<Vector2>();
    private LineRenderer line;
    private EdgeCollider2D edge;
    private bool[] erased;
    private float fullWidth;
    private float lastEraseTime;
    private float pointsToRestore;
    private bool destroyed;

    public float Length { get; private set; }
    public Vector2 Last => points[points.Count - 1];

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        edge = GetComponent<EdgeCollider2D>();
        line.useWorldSpace = true;
        line.positionCount = 0;
        edge.edgeRadius = colliderRadius;
        edge.enabled = false;
        fullWidth = line.widthCurve.Evaluate(0f);
    }

    void Update()
    {
        bool sealedLine = erased != null;
        if (!sealedLine || destroyed || CountErased() == 0) return;

        bool stillWaiting = Time.time - lastEraseTime < restoreDelay;
        if (stillWaiting) return;

        Restore();
    }


    public void Begin(Vector2 first)
    {
        points.Clear();
        points.Add(first);
        Length = 0f;
        line.positionCount = 1;
        line.SetPosition(0, first);
    }

    public void Add(Vector2 point)
    {
        Length += Vector2.Distance(Last, point);
        points.Add(point);
        line.positionCount = points.Count;
        line.SetPosition(points.Count - 1, point);
    }


    public void Seal()
    {
        erased = new bool[points.Count];

        int first = pointsOffStart;
        int count = points.Count - pointsOffStart - pointsOffEnd;

        if (count < 2)
        {
            first = 0;
            count = points.Count;
        }

        edge.points = points.GetRange(first, count).ToArray();
        edge.enabled = true;
    }


    public void SetDraft(bool draft)
    {
        float alpha = draft ? 0.2f : 1f;

        Color start = line.startColor;
        Color end = line.endColor;
        start.a = alpha;
        end.a = alpha;

        line.startColor = start;
        line.endColor = end;
    }


    public bool Erase(Vector2 brushPos, float radius)
    {
        if (destroyed || erased == null) return false;

        edge.isTrigger = true;
        lastEraseTime = Time.time;
        pointsToRestore = 0f;

        for (int i = 0; i < points.Count; i++)
        {
            bool underBrush = Vector2.Distance(points[i], brushPos) <= radius;
            if (underBrush) erased[i] = true;
        }

        if (CountErased() >= points.Count * completeAt)
        {
            destroyed = true;
            Destroy(gameObject);
            return true;
        }

        UpdateVisual();
        return false;
    }


    private void Restore()
    {
        pointsToRestore += restoreSpeed * Time.deltaTime;

        for (int i = 0; i < points.Count && pointsToRestore >= 1f; i++)
        {
            if (!erased[i]) continue;

            erased[i] = false;
            pointsToRestore -= 1f;
        }

        UpdateVisual();

        if (CountErased() == 0) edge.isTrigger = false;
    }


    private int CountErased()
    {
        int count = 0;
        foreach (bool isErased in erased)
            if (isErased) count++;
        return count;
    }

    private void UpdateVisual()
    {
        Keyframe[] widths = new Keyframe[points.Count];
        float walked = 0f;

        for (int i = 0; i < points.Count; i++)
        {
            if (i > 0) walked += Vector2.Distance(points[i - 1], points[i]);

            float position = walked / Length;
            float width = erased[i] ? 0f : fullWidth;
            widths[i] = new Keyframe(position, width);
        }

        line.widthCurve = new AnimationCurve(widths);
    }
}