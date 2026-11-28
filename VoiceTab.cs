using GorillaLib;
using UnityEngine;

// Adds a VOICE tab with preset voice effects. Others hear these.
public static class VoiceTab
{
    public static void Init()
    {
        var page = ModPage.Create("VOICE", new Color(0.5f, 0.1f, 0.6f));
        page.Button("NORMAL", () => Set(0, 0f), null);
        page.Button("CHIPMUNK", () => Set(0, 7f), null);
        page.Button("DEEP", () => Set(0, -5f), null);
        page.Button("ROBOT", () => Set(1, 0f), null);
        page.Button("ECHO", () => Set(2, 0f), null);
        page.Button("RADIO", () => Set(3, 0f), null);
        page.Button("ALIEN", () => Set(1, 5f), null);
        page.Button("UNDERWATER", () => Set(4, -2f), null);
        page.Button("8-BIT", () => Set(5, 0f), null);
        page.Button("MEGAPHONE", () => Set(6, 0f), null);
        page.Button("CAVE", () => Set(7, 0f), null);
        page.Button("GHOST", () => Set(7, 4f), null);
        page.Button("GIANT", () => Set(7, -7f), null);
        page.Button("WOBBLE", () => Set(8, 0f), null);
        page.Button("TINY ROBOT", () => Set(1, 9f), null);
        page.Button("BAD MIC", () => Set(9, 0f), null);
    }

    private static void Set(int effect, float semitones)
    {
        VoiceInject.Effect = effect;
        VoiceInject.VoicePitch = Mathf.Pow(2f, semitones / 12f);
    }
}
