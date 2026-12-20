using UnityEngine;

public class ZoneReset : MonoBehaviour
{
    [SerializeField] private ResetPoint[] players;
    [SerializeField] private ErasableCage cage;

    private bool saved;
    private int savedInk;

    void Start()
    {
        GameFlow.Instance.PhaseChanged += OnPhase;
        OnPhase(GameFlow.Instance.Phase);
    }

    void OnDestroy()
    {
        if (GameFlow.Instance) GameFlow.Instance.PhaseChanged -= OnPhase;
    }

    void OnPhase(GamePhase phase)
    {
        if (phase != GamePhase.RescueMono || saved) return;

        foreach (ResetPoint p in players) p.Mark();
        savedInk = InkCounter.Count;
        saved = true;
        Debug.Log("ZoneReset checkpoint guardado");
    }

    public void Run()
    {
        Debug.Log("ZoneReset.Run saved=" + saved);
        if (!saved) return;

        foreach (InkLine line in FindObjectsByType<InkLine>())
            Destroy(line.gameObject);

        InkCounter.Reset();
        InkCounter.Add(savedInk);

        cage.ResetCage();

        foreach (ResetPoint p in players) p.Return();

        GameFlow.Instance.SetPhase(GamePhase.RescueMono);
    }
}