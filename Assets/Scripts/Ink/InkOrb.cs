using UnityEngine;

public class InkOrb : MonoBehaviour
{
    [SerializeField] private int InkValue = 1;
    private bool collected;
    void OnEnable() => collected = false;
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player == null) return;

        collected = true;
        InkCounter.Add(InkValue);
        GameLog.Write(player, "event", "orb_pickup", InkCounter.Count.ToString());
        gameObject.SetActive(false); 
    }
}