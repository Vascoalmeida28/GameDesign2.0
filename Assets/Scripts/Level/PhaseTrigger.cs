using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PhaseTrigger : MonoBehaviour
{
    [SerializeField] private GamePhase phaseToSet;
    [SerializeField] private string requiredTag = "Chroma";

    private bool used;

    void Reset() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used || !other.CompareTag(requiredTag)) return;
        used = true;
        GameFlow.Instance.SetPhase(phaseToSet);
    }
}