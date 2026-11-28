using System.Collections.Generic;
using GorillaLib;
using UnityEngine;

// Adds a COLOR tab that recolors your own gorilla on your headset.
public static class ColorTab
{
    private static readonly Dictionary<Material, (string prop, Color color)> Originals = new();
    private static bool _on, _rainbow;
    private static float _speed = 0.2f;
    private static float _r = 1f, _g, _b;

    public static void Init()
    {
        var page = ModPage.Create("COLOR", new Color(0.9f, 0.4f, 0.1f));
        page.Toggle("COLOR ON", false, v => { _on = v; if (!v && !_rainbow) Restore(); }, null);
        page.Toggle("RAINBOW", false, v => { _rainbow = v; if (!v && !_on) Restore(); }, null);
        // Speed is full color cycles per second, kept low to avoid harsh flashing.
        page.Slider("RAINBOW SPEED", 0.2f, 0.1f, 0.1f, 0.5f, v => _speed = v, null);
        page.Slider("RED", 1f, 0.1f, 0f, 1f, v => _r = v, null);
        page.Slider("GREEN", 0f, 0.1f, 0f, 1f, v => _g = v, null);
        page.Slider("BLUE", 0f, 0.1f, 0f, 1f, v => _b = v, null);
    }

    public static void Update()
    {
        if (!_on && !_rainbow) return;
        var me = Players.Local();
        if (me == null) return;
        var color = _rainbow
            ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * _speed, 1f), 1f, 1f)
            : new Color(_r, _g, _b);

        foreach (Renderer renderer in me.Renderers)
        {
            if (renderer == null) continue;
            var material = renderer.material;
            if (material == null) continue;
            string prop = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            if (!material.HasProperty(prop)) continue;
            if (!Originals.ContainsKey(material)) Originals[material] = (prop, material.GetColor(prop));
            material.SetColor(prop, color);
        }
    }

    private static void Restore()
    {
        foreach (var pair in Originals)
            if (pair.Key != null) pair.Key.SetColor(pair.Value.prop, pair.Value.color);
        Originals.Clear();
    }
}
