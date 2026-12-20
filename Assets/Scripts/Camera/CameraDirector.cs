using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

public class CameraDirector : MonoBehaviour
{
    [SerializeField] private CinemachineCamera solo;
    [SerializeField] private CinemachineCamera cageFocus;
    [SerializeField] private CinemachineCamera coop;
    [SerializeField] private float cageFocusTime = 2.5f;

    [SerializeField] private PlayerMovement chroma;

    private const int Active = 10;
    private const int Inactive = 0;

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
        solo.Priority = phase == GamePhase.Intro ? Active : Inactive;
        cageFocus.Priority = phase == GamePhase.FoundMono ? Active : Inactive;
        coop.Priority = phase >= GamePhase.RescueMono ? Active : Inactive;

        chroma.SetInputBlocked(phase == GamePhase.FoundMono);

        if (phase == GamePhase.FoundMono)
            StartCoroutine(CageRevealRoutine());
    }

    IEnumerator CageRevealRoutine()
    {
        yield return new WaitForSeconds(cageFocusTime);
        GameFlow.Instance.SetPhase(GamePhase.RescueMono);
    }
}