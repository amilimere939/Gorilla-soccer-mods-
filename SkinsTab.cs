using System;
using System.Collections.Generic;
using GorillaLib;
using UnityEngine;

// Adds a SKINS tab with original patterns for your own gorilla (your headset only).
public static class SkinsTab
{
    private sealed class Saved { public string Tex, Col; public Texture Texture; public Color Color; }

    private static readonly Dictionary<Material, Saved> Originals = new();
    private static Texture2D _skin;

    public static void Init()
    {
        var page = ModPage.Create("SKINS", new Color(0.2f, 0.4f, 0.9f));
        page.Button("CANDY CANE", () => Choose((x, y) => (x + y) / 16 % 2 == 0 ? Color.red : Color.white), null);
        page.Button("GALAXY", () => Choose(Galaxy), null);
        page.Button("LAVA", () => Choose((x, y) => Color.Lerp(new Color(0.15f, 0f, 0f), new Color(1f, 0.55f, 0f),
            Mathf.PerlinNoise(x / 14f, y / 14f) * 1.8f - 0.4f)), null);
        page.Button("CHECKERS", () => Choose((x, y) => (x / 16 + y / 16) % 2 == 0 ? Color.black : Color.cyan), null);
        page.Button("NORMAL SKIN", Remove, null);
    }

    private static Color Galaxy(int x, int y)
    {
        if ((x * 73 + y * 151 + x * y * 7) % 211 == 0) return Color.white; // stars
        return Color.Lerp(new Color(0.03f, 0.02f, 0.15f), new Color(0.55f, 0.15f, 0.7f),
            Mathf.PerlinNoise(x / 30f, y / 30f));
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
    }

    public static void Update()
    {
        if (_skin == null) return;
        var me = Players.Local();
        if (me == null) return;

        foreach (Renderer renderer in me.Renderers)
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
        if (_skin != null) UnityEngine.Object.Destroy(_skin);
        _skin = null;
    }
}
