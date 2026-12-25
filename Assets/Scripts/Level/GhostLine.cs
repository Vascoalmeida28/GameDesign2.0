using UnityEngine;

public class GhostLine : MonoBehaviour
{
    [SerializeField] private InkLine linePrefab;
    [SerializeField] private BoxCollider2D zone;
    [SerializeField] private LayerMask inkLayer;
    [SerializeField] private float pointSpacing = 0.1f;
    [SerializeField] private float drawTime = 1.5f;
    [SerializeField] private float pauseTime = 0.7f;

    private InkLine ghost;
    private float timer;

    void Update()
    {
        Bounds area = zone.bounds;
        bool painted = Physics2D.OverlapBox(area.center, area.size, 0f, inkLayer) != null;
        bool show = GameFlow.Instance.Phase < GamePhase.Coop && InkCounter.Count > 0 && !painted;

        timer += Time.deltaTime;

        if (!show || timer > drawTime + pauseTime)
        {
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
            timer = 0f;
            return;
        }

        Vector2 start = new Vector2(area.min.x + 0.2f, area.center.y);
        Vector2 end = new Vector2(area.max.x - 0.2f, area.center.y);
        Vector2 tip = Vector2.Lerp(start, end, timer / drawTime);

        if (ghost == null)
        {
            ghost = Instantiate(linePrefab, Vector3.zero, Quaternion.identity, transform);
            ghost.Begin(start);
            ghost.SetDraft(true);
        }

        while (Vector2.Distance(ghost.Last, tip) >= pointSpacing)
        {
            ghost.Add(Vector2.MoveTowards(ghost.Last, tip, pointSpacing));
        }

        foreach (Collider2D col in ghost.GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }
    }
}