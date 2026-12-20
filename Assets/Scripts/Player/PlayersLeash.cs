using UnityEngine;

[DefaultExecutionOrder(100)]
public class PlayerLeash : MonoBehaviour
{
    [SerializeField] private Rigidbody2D player1;
    [SerializeField] private Rigidbody2D player2;
    [SerializeField] private float maxDistance = 15f;

    private bool active;

    void Start()
    {
        GameFlow.Instance.PhaseChanged += OnPhase;
        OnPhase(GameFlow.Instance.Phase);
    }

    void OnDestroy()
    {
        if (GameFlow.Instance) GameFlow.Instance.PhaseChanged -= OnPhase;
    }

    void OnPhase(GamePhase phase) => active = phase >= GamePhase.RescueMono;

    void FixedUpdate()
    {
        if (!active) return;

        float dx = player1.position.x - player2.position.x;
        float excess = Mathf.Abs(dx) - maxDistance;
        if (excess <= 0f) return;

        float dir = Mathf.Sign(dx);

        bool moveFirst = IsFrozen(player2) || (!IsFrozen(player1) && player1.linearVelocity.x * dir >= player2.linearVelocity.x * -dir);

        Rigidbody2D mover = moveFirst ? player1 : player2;
        float push = moveFirst ? -dir : dir;

        mover.position += new Vector2(push * excess, 0f);
        mover.linearVelocity = new Vector2(0f, mover.linearVelocity.y);
    }

    private bool IsFrozen(Rigidbody2D rb) => (rb.constraints & RigidbodyConstraints2D.FreezePositionX) != 0;
}