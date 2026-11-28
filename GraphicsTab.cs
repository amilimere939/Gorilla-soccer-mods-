using System.Collections.Generic;
using GorillaLib;
using HarmonyLib;
using UnityEngine;

// Adds a GRAPHICS tab: sharper picture and warmer light on your headset only.
public static class GraphicsTab
{
    private static bool _sharp, _sunlight;
    private static float _resolution = 1f, _nextScan;
    private static AnisotropicFiltering _oldFiltering;
    private static float _oldLod;
    private static readonly Dictionary<Light, (Color color, float intensity)> Lights = new();

    public static void Init()
    {
        var page = ModPage.Create("GRAPHICS", new Color(0.2f, 0.2f, 0.7f));
        page.Toggle("SHARP DETAILS", false, SetSharp, null);
        page.Toggle("WARM SUNLIGHT", false, SetSunlight, null);
        // Above 1.0 looks crisper but costs speed and battery.
        page.Slider("RESOLUTION", 1f, 0.1f, 0.8f, 1.4f, SetResolution, null);
    }

    private static void SetSharp(bool on)
    {
        if (on == _sharp) return;
        if (on)
        {
            _oldFiltering = QualitySettings.anisotropicFiltering;
            _oldLod = QualitySettings.lodBias;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.lodBias = _oldLod * 1.5f;
        }
        else
        {
            QualitySettings.anisotropicFiltering = _oldFiltering;
            QualitySettings.lodBias = _oldLod;
        }
        _sharp = on;
    }

    private static void SetSunlight(bool on)
    {
        _sunlight = on;
        _nextScan = 0f;
        if (on) return;
        foreach (var pair in Lights)
        {
            if (pair.Key == null) continue;
            pair.Key.color = pair.Value.color;
            pair.Key.intensity = pair.Value.intensity;
        }
        Lights.Clear();
    }

    private static void SetResolution(float value)
    {
        if (Mathf.Approximately(value, _resolution)) return;
        var type = AccessTools.TypeByName("UnityEngine.XR.XRSettings");
        var property = type == null ? null : AccessTools.Property(type, "eyeTextureResolutionScale");
        if (property == null) return;
        property.SetValue(null, value);
        _resolution = value;
    }

    // Warms the scene's sun. Checks once a second so new scenes are covered.
    public static void Update()
    {
        if (!_sunlight || Time.unscaledTime < _nextScan) return;
        _nextScan = Time.unscaledTime + 1f;
        foreach (var light in Object.FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional || Lights.ContainsKey(light)) continue;
            Lights[light] = (light.color, light.intensity);
            light.color = light.color * new Color(1f, 0.92f, 0.8f);
            light.intensity *= 1.2f;
        }
    }
}
