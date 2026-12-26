using UnityEngine;

[DefaultExecutionOrder(100)]
public class PlayersLeash : MonoBehaviour
{
    public Rigidbody2D player1;
    public Rigidbody2D player2;
    public float maxDistance = 15f;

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

        Limit(player1, player2);
        Limit(player2, player1);
    }

    void Limit(Rigidbody2D me, Rigidbody2D other)
    {
        float dx = me.position.x - other.position.x;
        if (Mathf.Abs(dx) < maxDistance) return;

        float dir = Mathf.Sign(dx);

        Vector2 v = me.linearVelocity;
        if (Mathf.Sign(v.x) == dir) v.x = 0f;
        me.linearVelocity = v;

        float excess = Mathf.Abs(dx) - maxDistance;
        if (excess > 0f)
            me.position -= new Vector2(dir * excess, 0f);
    }
}