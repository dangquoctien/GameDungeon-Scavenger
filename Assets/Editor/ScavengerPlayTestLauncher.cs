#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DungeonCleaner.DebugTools;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

/// <summary>
/// Tự vào Play mode ở scene Game để chạy bài thử cơ chế lén lút.
/// Kích hoạt bằng menu Tools hoặc file yêu cầu Temp/scavenger_playtest.request.
/// </summary>
[InitializeOnLoad]
public static class ScavengerPlayTestLauncher
{
    public const string RequestFile = "Temp/scavenger_playtest.request";
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const string RunningKey = "ScavengerPlayTest.Running";

    static double waitStart;

    static ScavengerPlayTestLauncher()
    {
        EditorApplication.delayCall += Boot;
        EditorApplication.update += PollRequest;
    }

    static double nextPoll;

    /// <summary>Nhặt file yêu cầu mà không cần biên dịch lại (không cần domain reload).</summary>
    static void PollRequest()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 0.5;
        if (!File.Exists(RequestFile)) return;
        Boot();
    }

    [MenuItem("Tools/Chạy thử cơ chế lén lút (Play mode)")]
    public static void QueueFromMenu()
    {
        Directory.CreateDirectory("Temp");
        File.WriteAllText(RequestFile, "run");
        EditorApplication.delayCall += Boot;
        Debug.Log("Đã xếp lịch chạy thử scene Game.");
    }

    static void Boot()
    {
        if (!File.Exists(RequestFile))
        {
            if (SessionState.GetBool(RunningKey, false) && EditorApplication.isPlaying)
            {
                waitStart = EditorApplication.timeSinceStartup;
                EditorApplication.update -= Watch;
                EditorApplication.update += Watch;
            }
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.update -= RetryWhenFree;
            EditorApplication.update += RetryWhenFree;
            return;
        }

        File.Delete(RequestFile);
        SessionState.SetBool(RunningKey, true);

        var gameScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath);
        if (gameScene == null)
        {
            Debug.LogError("[Chạy thử] Không tìm thấy scene " + GameScenePath);
            SessionState.SetBool(RunningKey, false);
            return;
        }

        // Dự án đặt play mode bắt đầu ở Lobby; bài thử cần vào thẳng scene Game.
        EditorSceneManager.playModeStartScene = gameScene;
        waitStart = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Watch;
        EditorApplication.update += Watch;
        Debug.Log("[Chạy thử] Bắt đầu chạy thử scene Game...");
        EditorApplication.EnterPlaymode();
    }

    static void RetryWhenFree()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= RetryWhenFree;
        Boot();
    }

    static void Watch()
    {
        if (!EditorApplication.isPlaying)
        {
            if (EditorApplication.timeSinceStartup - waitStart > 3.0)
                EditorApplication.update -= Watch;
            return;
        }
        if (EditorApplication.timeSinceStartup - waitStart < 0.5) return;
        if (Object.FindFirstObjectByType<ScavengerPlayTestDriver>() != null)
        {
            EditorApplication.update -= Watch;
            return;
        }
        if (Object.FindFirstObjectByType<GameManager>() == null) return;
        if (Object.FindFirstObjectByType<PlayerStats>() == null) return;

        var driverObject = new GameObject("ScavengerPlayTestDriver");
        driverObject.AddComponent<ScavengerPlayTestDriver>();
        EditorApplication.update -= Watch;
    }
}
#endif
