using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameLog
{
    private static string path;
    private static int test;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Start()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        test = PlayerPrefs.GetInt("TestNumber") + 1;
        PlayerPrefs.SetInt("TestNumber", test);

        string folder = Path.Combine(Application.dataPath, "Log");
        Directory.CreateDirectory(folder);

        path = Path.Combine(folder, "PlayTestAt_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".csv");
        Debug.Log("GameLog: " + path);
    }

    public static void Write(Component who, string category, string type, string payload)
    {
        Vector2 p = who.transform.position;
        string level = SceneManager.GetActiveScene().name;
        string time = DateTime.Now.ToString("HHmmss");

        string line = test + "," + who.name + "," + level + "," + Pos(p) + "," + time + "," + category + "," + type + "," + payload;
        File.AppendAllText(path, line + "\n");
    }

    public static string Pos(Vector2 v)
    {
        return v.x.ToString("F2") + "," + v.y.ToString("F2");
    }
}