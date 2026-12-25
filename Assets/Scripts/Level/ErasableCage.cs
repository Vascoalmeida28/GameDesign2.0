using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ErasableCage : MonoBehaviour
{
    [SerializeField] private SpriteMask maskPrefab;
    [SerializeField] private float requiredFraction = 0.3f;
    [SerializeField] private float fadeOutTime = 0.6f;

    private const int Grid = 30;

    private readonly List<Vector2> points = new List<Vector2>();
    private readonly List<GameObject> masks = new List<GameObject>();
    private SpriteRenderer sr;
    private Color startColor;
    private bool cleared;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
        startColor = sr.color;
        CreatePoints();
    }


    public void Erase(Vector2 brush, float radius)
    {
        if (cleared) return;

        int removed = points.RemoveAll(p => Vector2.Distance(transform.TransformPoint(p), brush) <= radius);
        if (removed == 0) return;

        AddMask(brush, radius);

        float erased = 1f - (float)points.Count / (Grid * Grid);
        if (erased >= requiredFraction) StartCoroutine(Clear());
    }

    private void CreatePoints()
    {
        points.Clear();
        Bounds area = sr.sprite.bounds;

        for (int x = 0; x < Grid; x++)
            for (int y = 0; y < Grid; y++)
                points.Add(new Vector2(area.min.x + area.size.x * (x + 0.5f) / Grid,
                                       area.min.y + area.size.y * (y + 0.5f) / Grid));
    }

    private void AddMask(Vector2 position, float radius)
    {
        SpriteMask mask = Instantiate(maskPrefab, position, Quaternion.identity);
        mask.transform.localScale = Vector3.one * (radius * 2f / mask.sprite.bounds.size.x);
        mask.transform.SetParent(transform, true);
        masks.Add(mask.gameObject);
    }

    private IEnumerator Clear()
    {
        cleared = true;
        SetColliders(false);
        if (GameFlow.Instance != null) GameFlow.Instance.SetPhase(GamePhase.Coop);

        Color color = startColor;

        for (float t = 0f; t < 1f; t += Time.deltaTime / fadeOutTime)
        {
            color.a = startColor.a * (1f - t);
            sr.color = color;
            yield return null;
        }

        sr.enabled = false;
    }

    public void ResetCage()
    {
        StopAllCoroutines();

        foreach (GameObject mask in masks) Destroy(mask);
        masks.Clear();

        CreatePoints();
        cleared = false;
        sr.color = startColor;
        sr.enabled = true;
        SetColliders(true);
    }

    private void SetColliders(bool on)
    {
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>(true))
            c.enabled = on;
    }
}