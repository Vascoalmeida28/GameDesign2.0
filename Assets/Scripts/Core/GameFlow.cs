using System;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance 
    { 
        get; 
        private set; 
    }

    public GamePhase Phase 
    { 
        get; 
        private set; 
    } = GamePhase.Intro;
    
    public event Action<GamePhase> PhaseChanged;

    void Awake()
    {
        Instance = this;
    }

    void Start() 
    {
        PhaseChanged?.Invoke(Phase);
    }

    public void SetPhase(GamePhase next)
    {
        if (next == Phase) return;
        Phase = next;
        Debug.Log($"[GameFlow] Phase -> {next}");
        PhaseChanged?.Invoke(next);
    }
}