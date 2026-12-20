using UnityEngine;

public class ResetPoint : MonoBehaviour
{
    private Vector3 startPosition;
    private Rigidbody2D rb;

    void Awake()
    {
        startPosition = transform.position;
        rb = GetComponent<Rigidbody2D>();
    }

    public void Mark()
    {
        startPosition = transform.position;
    }

    public void Return()
    {
        rb.linearVelocity = Vector2.zero;
        transform.position = startPosition;
    }
}