using GorillaLib;
using UnityEngine;

public static class UtilityTab
{
    private static bool _showFps;
    private static bool _showClock;

    public static void Init()
    {
        var page = ModPage.Create("UTILITY", new Color(0.2f, 0.7f, 1f));

        page.Toggle("SHOW FPS", false, v => _showFps = v, null);
        page.Toggle("SHOW CLOCK", false, v => _showClock = v, null);

        page.Button("PRINT INFO", () =>
        {
            Debug.Log($"FPS: {(int)(1f / Time.deltaTime)}");
            Debug.Log($"Unity Version: {Application.unityVersion}");
            Debug.Log($"Platform: {Application.platform}");
        }, null);
    }

    public static void Update()
    {
        if (_showFps)
        {
            // Future HUD drawing can go here.
        }

        if (_showClock)
        {
            // Future clock display can go here.
        }
    }
}
