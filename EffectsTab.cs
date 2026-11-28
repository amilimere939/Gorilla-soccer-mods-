using System.Collections.Generic;
using GorillaLib;
using HarmonyLib;
using UnityEngine;

// Adds an EFFECTS tab: a Christmas hand trail and a goal celebration (your headset only).
public static class EffectsTab
{
    private sealed class Bit { public GameObject Obj; public Vector3 Velocity; public float Dies; public bool Falls; }

    private static readonly List<Bit> Bits = new();
    private static readonly Color[] Colors = { Color.red, Color.green, Color.white, new Color(1f, 0.8f, 0.2f) };
    private static readonly Material[] Materials = new Material[4];
    private static Mesh _mesh;
    private static bool _trail, _goal = true;
    private static float _nextTrail;
    private static int _count;

    public static void Init(HarmonyLib.Harmony harmony)
    {
        var page = ModPage.Create("EFFECTS", new Color(0.7f, 0.1f, 0.1f));
        page.Toggle("CHRISTMAS TRAIL", false, v => _trail = v, null);
        page.Toggle("GOAL EFFECT", true, v => _goal = v, null);
        page.Button("TEST GOAL EFFECT", Celebrate, null);

        // Watch the game's score changes without changing them.
        var match = AccessTools.TypeByName("Il2Cpp.Match3V3Control");
        foreach (string name in new[] { "BlueScoreChange", "RedScoreChange" })
        {
            var method = match == null ? null : AccessTools.Method(match, name);
            if (method != null) harmony.Patch(method, postfix: new HarmonyMethod(typeof(EffectsTab), nameof(OnScore)));
            else MelonLoader.MelonLogger.Warning("Goal hook not found: " + name);
        }
    }

    private static void OnScore(int __0, int __1)
    {
        if (_goal && __1 > __0) Celebrate(); // old score, new score
    }

    private static void Celebrate()
    {
        var me = Players.Local();
        if (me == null || Player.Head == null) return;
        Vector3 origin = Player.Head.position + Vector3.up * 1f;
        for (int i = 0; i < 80; i++)
            Spawn(origin, Random.onUnitSphere * Random.Range(1f, 3f) + Vector3.up, 0.07f, 2f, true);
    }

    public static void Update()
    {
        var me = Players.Local();
        if (_trail && me != null && Time.unscaledTime >= _nextTrail)
        {
            _nextTrail = Time.unscaledTime + 0.05f;
            foreach (Transform hand in new[] { Player.LeftHand, Player.RightHand })
                if (hand != null) Spawn(hand.position, Vector3.down * 0.15f, 0.04f, 0.8f, false);
        }

        for (int i = Bits.Count - 1; i >= 0; i--)
        {
            var bit = Bits[i];
            if (bit.Obj == null || Time.unscaledTime > bit.Dies)
            {
                if (bit.Obj != null) Object.Destroy(bit.Obj);
                Bits.RemoveAt(i);
                continue;
            }
            if (bit.Falls) bit.Velocity += Vector3.down * 2.5f * Time.unscaledDeltaTime;
            bit.Obj.transform.position += bit.Velocity * Time.unscaledDeltaTime;
        }
    }

    private static void Spawn(Vector3 position, Vector3 velocity, float size, float life, bool falls)
    {
        if (Bits.Count >= 300) return; // keeps the Quest from slowing down
        int c = _count++ % Colors.Length;
        if (_mesh == null || Materials[c] == null) Prepare();

        var obj = new GameObject("EffectBit");
        obj.transform.position = position;
        obj.transform.localScale = Vector3.one * size;
        obj.AddComponent<MeshFilter>().sharedMesh = _mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = Materials[c];
        Bits.Add(new Bit { Obj = obj, Velocity = velocity, Dies = Time.unscaledTime + life, Falls = falls });
    }

    private static void Prepare()
    {
        var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        var fallback = temp.GetComponent<MeshRenderer>().sharedMaterial;
        Object.DestroyImmediate(temp);

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        for (int i = 0; i < Colors.Length; i++)
        {
            var material = shader != null ? new Material(shader) : new Material(fallback);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Colors[i]);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Colors[i]);
            material.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Materials[i] = material;
        }
    }
}
