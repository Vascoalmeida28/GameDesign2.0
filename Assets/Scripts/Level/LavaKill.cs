using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LavaKill : MonoBehaviour
{
    [SerializeField] private ZoneReset zone;
    [SerializeField] private float delay = 1f;

    private float timer = -1f;

    void Reset() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (timer >= 0f) return;
        if (other.GetComponent<PlayerMovement>() == null) return;
        if (GameFlow.Instance.Phase < GamePhase.RescueMono) return;

        timer = delay;
    }

    void Update()
    {
        if (timer < 0f) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = -1f;
        zone.Run();
    }
}