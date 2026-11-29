using System.Collections.Generic;
using GorillaLib;
using UnityEngine;

// Adds a COLOR tab that recolors your own gorilla on your headset.
public static class ColorTab
{
    private sealed class Tinted { public Material Material; public string Prop; public Color Original; }

    // Keyed by Unity's ID number for each material, so nothing gets saved twice.
    private static readonly Dictionary<int, Tinted> Originals = new();
    private static readonly List<Tinted> Current = new(); // what is on your gorilla now
    private static bool _on, _rainbow;
    private static float _speed = 0.2f;
    private static float _r = 1f, _g, _b;
    private static float _nextLook, _nextPaint;

    public static void Init()
    {
        var page = ModPage.Create("COLOR", new Color(0.9f, 0.4f, 0.1f));
        page.Toggle("COLOR ON", false, v => { _on = v; Changed(); }, null);
        page.Toggle("RAINBOW", false, v => { _rainbow = v; Changed(); }, null);
        // Speed is full color cycles per second, kept low to avoid harsh flashing.
        page.Slider("RAINBOW SPEED", 0.2f, 0.1f, 0.1f, 0.5f, v => _speed = v, null);
        page.Slider("RED", 1f, 0.1f, 0f, 1f, v => _r = v, null);
        page.Slider("GREEN", 0f, 0.1f, 0f, 1f, v => _g = v, null);
        page.Slider("BLUE", 0f, 0.1f, 0f, 1f, v => _b = v, null);
    }

    private static void Changed()
    {
        _nextLook = _nextPaint = 0f; // react right away
        if (!_on && !_rainbow) Restore();
    }

    public static void Update()
    {
        // Paint 10 times a second instead of every frame.
        if ((!_on && !_rainbow) || Time.unscaledTime < _nextPaint) return;
        _nextPaint = Time.unscaledTime + 0.1f;

        // Searching your gorilla is the heavy part, so only do it every 3 seconds.
        if (Time.unscaledTime >= _nextLook)
        {
            _nextLook = Time.unscaledTime + 3f;
            FindMaterials();
        }

        var color = _rainbow
            ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * _speed, 1f), 1f, 1f)
            : new Color(_r, _g, _b);

        foreach (var item in Current)
            if (item.Material != null) item.Material.SetColor(item.Prop, color);
    }

    private static void FindMaterials()
    {
        Current.Clear();
        var me = Players.Local();
        if (me == null) return;

        foreach (Renderer renderer in me.Renderers)
        {
            // Skip hidden parts, such as cosmetics you aren't wearing.
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            var material = renderer.material;
            if (material == null) continue;

            int id = material.GetInstanceID();
            if (!Originals.TryGetValue(id, out var item))
            {
                string prop = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                if (!material.HasProperty(prop)) continue;
                item = new Tinted { Material = material, Prop = prop, Original = material.GetColor(prop) };
                Originals[id] = item;
            }
            Current.Add(item);
        }
    }

    private static void Restore()
    {
        foreach (var item in Originals.Values)
            if (item.Material != null) item.Material.SetColor(item.Prop, item.Original);
        Originals.Clear();
        Current.Clear();
    }
}
