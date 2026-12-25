using UnityEngine;

public class ZoneReset : MonoBehaviour
{
    [SerializeField] private ResetPoint[] players;
    [SerializeField] private ErasableCage cage;
    [SerializeField] private InkOrb orb;

    private bool saved;
    private int savedInk;
    private bool orbWasThere;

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
        orbWasThere = orb.gameObject.activeSelf;
        saved = true;
    }

    public void Run()
    {
        if (!saved) return;

        foreach (InkLine line in FindObjectsByType<InkLine>())
            Destroy(line.gameObject);

        InkCounter.Reset();
        InkCounter.Add(savedInk);

        cage.ResetCage();
        orb.gameObject.SetActive(orbWasThere);

        foreach (ResetPoint p in players) p.Return();

        GameFlow.Instance.SetPhase(GamePhase.RescueMono);
    }
}