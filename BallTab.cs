using System;
using System.Collections.Generic;
using GorillaLib;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;

// Adds a BALL tab: original ball skins, drawn on your headset only. Physics are untouched.
public static class BallTab
{
    private sealed class Saved { public string Tex, Col; public Texture Texture; public Color Color; }

    private static readonly string[] BallTypes =
        { "Il2Cpp.Match3V3SoccerBall", "Il2Cpp.BallControl", "Il2Cpp.HomeBallControl", "Il2Cpp.PenaltyBallControl" };
    private static readonly Dictionary<Material, Saved> Originals = new();
    private static readonly List<Renderer> Balls = new();
    private static Texture2D _skin;
    private static float _nextScan;
    private static List<Il2CppSystem.Type> _types; // looked up once, because it is slow

    public static void Init()
    {
        var page = ModPage.Create("BALL", new Color(0.8f, 0.3f, 0.6f));
        page.Button("CANDY CANE BALL", () => Choose((x, y) => (x + y) / 16 % 2 == 0 ? Color.red : Color.white), null);
        page.Button("ORNAMENT BALL", () => Choose((x, y) =>
            y % 32 < 6 ? new Color(1f, 0.8f, 0.2f) : new Color(0.7f, 0.02f, 0.05f)), null);
        page.Button("GALAXY BALL", () => Choose((x, y) => (x * 73 + y * 151 + x * y * 7) % 211 == 0
            ? Color.white
            : Color.Lerp(new Color(0.05f, 0.02f, 0.2f), new Color(0.6f, 0.2f, 0.8f), Mathf.PerlinNoise(x / 30f, y / 30f))), null);
        page.Button("RAINBOW BALL", () => Choose((x, y) => Color.HSVToRGB(x / 128f, 1f, 1f)), null);
        page.Button("NORMAL BALL", Remove, null);
    }

    private static void Choose(Func<int, int, Color> pattern)
    {
        if (_skin != null) UnityEngine.Object.Destroy(_skin);
        _skin = new Texture2D(128, 128);
        for (int x = 0; x < 128; x++)
            for (int y = 0; y < 128; y++)
                _skin.SetPixel(x, y, pattern(x, y));
        _skin.Apply();
        _skin.hideFlags = HideFlags.DontUnloadUnusedAsset;
        _nextScan = 0f;
    }

    // Balls come and go, so look for them now and then.
    private static void Scan()
    {
        Balls.Clear();
        if (_types == null)
        {
            _types = new List<Il2CppSystem.Type>();
            foreach (string name in BallTypes)
            {
                var type = AccessTools.TypeByName(name);
                if (type != null) _types.Add(Il2CppType.From(type));
            }
        }
        foreach (var type in _types)
        {
            foreach (var found in UnityEngine.Object.FindObjectsOfType(type))
            {
                var component = found.TryCast<Component>();
                if (component == null) continue;
                var renderers = component.GetComponentsInChildren<MeshRenderer>();
                // A ball has very few parts. Many parts means it is something bigger, so skip it.
                if (renderers.Length > 4) continue;
                foreach (var renderer in renderers)
                    Balls.Add(renderer);
            }
        }
    }

    public static void Update()
    {
        // Do the work every 3 seconds, not every frame.
        if (_skin == null || Time.unscaledTime < _nextScan) return;
        _nextScan = Time.unscaledTime + 3f;
        Scan();

        foreach (var renderer in Balls)
        {
            if (renderer == null) continue;
            var material = renderer.material;
            if (material == null) continue;
            string tex = material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            if (!material.HasProperty(tex)) continue;
            string col = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            bool hasColor = material.HasProperty(col);

            if (!Originals.ContainsKey(material))
                Originals[material] = new Saved
                {
                    Tex = tex, Col = hasColor ? col : null, Texture = material.GetTexture(tex),
                    Color = hasColor ? material.GetColor(col) : Color.white
                };

            material.SetTexture(tex, _skin);
            if (hasColor) material.SetColor(col, Color.white);
        }
    }

    private static void Remove()
    {
        foreach (var pair in Originals)
        {
            if (pair.Key == null) continue;
            pair.Key.SetTexture(pair.Value.Tex, pair.Value.Texture);
            if (pair.Value.Col != null) pair.Key.SetColor(pair.Value.Col, pair.Value.Color);
        }
        Originals.Clear();
        Balls.Clear();
        if (_skin != null) UnityEngine.Object.Destroy(_skin);
        _skin = null;
    }
}
