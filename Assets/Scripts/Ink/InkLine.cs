using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer), typeof(EdgeCollider2D))]
public class InkLine : MonoBehaviour
{
    [SerializeField] private float colliderRadius = 0.03f;
    [SerializeField] private float endTrim = 0.3f;
    [SerializeField, Range(0.1f, 1f)] private float completeAt = 0.7f;
    [SerializeField] private float restoreDelay = 2f;
    [SerializeField] private float restoreSpeed = 40f;

    private readonly List<Vector2> points = new List<Vector2>();
    private LineRenderer line;
    private EdgeCollider2D edge;
    private bool[] erased;
    private float[] positions;
    private int erasedCount;
    private float baseWidth;
    private float lastErase;
    private float restoreBuffer;
    private bool done;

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
        baseWidth = line.widthCurve.Evaluate(0f);
    }

    void Update()
    {
        if (done || erasedCount == 0) return;
        if (Time.time - lastErase < restoreDelay) return;

        restoreBuffer += restoreSpeed * Time.deltaTime;

        bool changed = false;
        while (restoreBuffer >= 1f && erasedCount > 0)
        {
            restoreBuffer -= 1f;
            int index = System.Array.IndexOf(erased, true);
            erased[index] = false;
            erasedCount--;
            changed = true;
        }

        if (changed) Refresh();
        if (erasedCount == 0) edge.isTrigger = false;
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
        List<Vector2> trimmed = new List<Vector2>(points);
        TrimStart(trimmed, endTrim);
        trimmed.Reverse();
        TrimStart(trimmed, endTrim);
        trimmed.Reverse();

        edge.points = trimmed.ToArray();
        edge.enabled = true;

        erased = new bool[points.Count];
        positions = new float[points.Count];

        float total = 0f;
        for (int i = 1; i < points.Count; i++)
        {
            total += Vector2.Distance(points[i - 1], points[i]);
            positions[i] = total;
        }

        for (int i = 0; i < positions.Length; i++)
            positions[i] = total > 0f ? positions[i] / total : 0f;
    }

    public bool Erase(Vector2 brushPos, float radius)
    {
        if (done || erased == null) return false;

        edge.isTrigger = true;
        lastErase = Time.time;
        restoreBuffer = 0f;

        bool changed = false;
        for (int i = 0; i < points.Count; i++)
        {
            if (erased[i]) continue;
            if (Vector2.Distance(points[i], brushPos) > radius) continue;

            erased[i] = true;
            erasedCount++;
            changed = true;
        }

        if (erasedCount >= points.Count * completeAt)
        {
            done = true;
            Destroy(gameObject);
            return true;
        }

        if (changed) Refresh();
        return false;
    }

    private void Refresh()
    {
        Keyframe[] keys = new Keyframe[points.Count];
        for (int i = 0; i < points.Count; i++)
            keys[i] = new Keyframe(positions[i], erased[i] ? 0f : baseWidth);

        line.widthCurve = new AnimationCurve(keys);
    }

    private static void TrimStart(List<Vector2> list, float distance)
    {
        while (list.Count > 2 && distance > 0f)
        {
            float segment = Vector2.Distance(list[0], list[1]);
            if (segment > distance) break;
            distance -= segment;
            list.RemoveAt(0);
        }

        if (distance <= 0f) return;

        float remaining = Vector2.Distance(list[0], list[1]);
        list[0] = Vector2.MoveTowards(list[0], list[1], Mathf.Min(distance, remaining * 0.4f));
    }
}