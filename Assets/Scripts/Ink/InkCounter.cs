using Unity.Mathematics;
using UnityEngine;

public static class InkCounter
{
    public static int Count
    {
        get;
        private set;
    }

    public static void Add(int amount)
    {
        Count = math.max(0, Count + amount);
    }

    public static void Reset()
    {
        Count = 0;
    }
}