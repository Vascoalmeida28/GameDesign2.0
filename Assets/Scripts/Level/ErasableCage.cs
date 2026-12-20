using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ErasableCage : MonoBehaviour
{
    [SerializeField] private float clearThreshold = 0.5f;
    [SerializeField] private float softEdge = 0.5f;
    [SerializeField] private float fadeOutTime = 0.6f;

    private SpriteRenderer sr;
    private Texture2D texture;
    private Color[] pixels;
    private Color[] original;
    private Color startColor;
    private Vector2 pivot;
    private float pixelsPerUnit;
    private int visibleTotal;
    private int erasedCount;
    private bool dirty;
    private bool cleared;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        startColor = sr.color;
        Sprite source = sr.sprite;
        Rect rect = source.rect;

        pixelsPerUnit = source.pixelsPerUnit;
        pivot = source.pivot;
        pixels = source.texture.GetPixels((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);
        original = (Color[])pixels.Clone();

        texture = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
        texture.filterMode = source.texture.filterMode;
        texture.SetPixels(pixels);
        texture.Apply();

        foreach (Color p in pixels)
            if (p.a > 0f) visibleTotal++;

        sr.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot / rect.size, pixelsPerUnit);
    }

    void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }

    void LateUpdate()
    {
        if (dirty)
        {
            texture.SetPixels(pixels);
            texture.Apply();
            dirty = false;
        }

        if (!cleared && visibleTotal > 0 && erasedCount >= visibleTotal * clearThreshold)
            StartCoroutine(Clear());
    }

    public void ResetCage()
    {
        StopAllCoroutines();

        System.Array.Copy(original, pixels, pixels.Length);
        erasedCount = 0;
        cleared = false;
        dirty = true;

        sr.color = startColor;
        sr.enabled = true;

        foreach (Collider2D c in GetComponentsInChildren<Collider2D>(true))
            c.enabled = true;
    }

    public void Erase(Vector2 worldPoint, float worldRadius)
    {
        if (cleared) return;

        Vector2 center = (Vector2)transform.InverseTransformPoint(worldPoint) * pixelsPerUnit + pivot;
        float radius = worldRadius * pixelsPerUnit / Mathf.Abs(transform.lossyScale.x);
        float inner = radius * softEdge;

        int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius));
        int maxX = Mathf.Min(texture.width - 1, Mathf.CeilToInt(center.x + radius));
        int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius));
        int maxY = Mathf.Min(texture.height - 1, Mathf.CeilToInt(center.y + radius));

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                if (distance > radius) continue;

                int index = y * texture.width + x;
                float alpha = pixels[index].a;
                if (alpha <= 0f) continue;

                float keep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, radius, distance));
                float newAlpha = alpha * keep;
                if (newAlpha >= alpha) continue;

                if (newAlpha < 0.01f)
                {
                    newAlpha = 0f;
                    erasedCount++;
                }

                pixels[index].a = newAlpha;
                dirty = true;
            }
        }
    }

    private IEnumerator Clear()
    {
        cleared = true;

        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            c.enabled = false;

        if (GameFlow.Instance != null)
            GameFlow.Instance.SetPhase(GamePhase.Coop);

        Color start = sr.color;
        Color end = new Color(start.r, start.g, start.b, 0f);

        for (float t = 0f; t < 1f; t += Time.deltaTime / fadeOutTime)
        {
            sr.color = Color.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        sr.enabled = false;
    }
}