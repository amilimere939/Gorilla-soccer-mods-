using System.Collections.Generic;
using GorillaLib;
using UnityEngine;

// Adds a COSMETICS tab with homemade items. Only your headset draws them.
public static class CosmeticsTab
{
    private static bool _hat, _halo, _horns;
    private static bool _leg, _cane, _leftHand;
    private static float _tilt = 45f;
    private static GameObject _legObj, _caneObj;
    private static float _height, _size = 1f;
    private static GameObject _hatObj, _haloObj, _hornsObj;

    public static void Init()
    {
        var page = ModPage.Create("COSMETICS", new Color(0.1f, 0.7f, 0.6f));
        page.Toggle("TOP HAT", false, v => _hat = v, null);
        page.Toggle("HALO", false, v => _halo = v, null);
        page.Toggle("HORNS", false, v => _horns = v, null);
        page.Toggle("HOLD TURKEY LEG", false, v => { _leg = v; }, null);
        page.Toggle("HOLD CANDY CANE", false, v => { _cane = v; }, null);
        page.Toggle("USE LEFT HAND", false, v => _leftHand = v, null);
        page.Slider("HOLD TILT", 45f, 15f, -90f, 90f, v => _tilt = v, null);
        page.Slider("ITEM SIZE", 1f, 0.1f, 0.5f, 2f, v => _size = v, null);
        page.Slider("HEIGHT", 0f, 0.02f, -0.3f, 0.3f, v => _height = v, null);
    }

    // Call from OnLateUpdate so items follow the head after it has moved.
    public static void Update()
    {
        var me = Players.Local();
        Transform head = Player.Head;
        Show(ref _hatObj, _hat && head != null, head, BuildHat);
        Show(ref _haloObj, _halo && head != null, head, BuildHalo);
        Show(ref _hornsObj, _horns && head != null, head, BuildHorns);

        Transform hand = _leftHand ? Player.LeftHand : Player.RightHand;
        Hold(ref _legObj, _leg && hand != null, hand, BuildTurkeyLeg);
        Hold(ref _caneObj, _cane && hand != null, hand, BuildCandyCane);
    }

    private static void Show(ref GameObject item, bool wanted, Transform head, System.Func<GameObject> build)
    {
        if (!wanted)
        {
            if (item != null) Object.Destroy(item);
            item = null;
            return;
        }
        if (item == null) item = build(); // also rebuilds after a scene change
        item.transform.position = head.position + head.up * _height;
        item.transform.rotation = head.rotation;
        item.transform.localScale = Vector3.one * _size;
    }

    private static void Hold(ref GameObject item, bool wanted, Transform hand, System.Func<GameObject> build)
    {
        if (!wanted)
        {
            if (item != null) Object.Destroy(item);
            item = null;
            return;
        }
        if (item == null) item = build();
        item.transform.position = hand.position;
        item.transform.rotation = hand.rotation * Quaternion.Euler(_tilt, 0f, 0f);
        item.transform.localScale = Vector3.one * _size;
    }

    // Items point "up" from the grip at (0, 0, 0).
    private static GameObject BuildTurkeyLeg()
    {
        var root = new GameObject("MyTurkeyLeg");
        var bone = new Color(0.95f, 0.9f, 0.75f);
        var meat = new Color(0.6f, 0.28f, 0.08f);
        Part(root, PrimitiveType.Sphere, new Vector3(-0.015f, -0.05f, 0f), Vector3.one * 0.04f, Vector3.zero, bone);
        Part(root, PrimitiveType.Sphere, new Vector3(0.015f, -0.05f, 0f), Vector3.one * 0.04f, Vector3.zero, bone);
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.03f, 0.07f, 0.03f), Vector3.zero, bone);
        Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.11f, 0f), new Vector3(0.08f, 0.09f, 0.08f), Vector3.zero, meat);
        Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.17f, 0f), new Vector3(0.14f, 0.15f, 0.12f), Vector3.zero, meat);
        return root;
    }

    private static GameObject BuildCandyCane()
    {
        var root = new GameObject("MyCandyCane");
        // Straight part, in alternating stripes.
        for (int i = 0; i < 8; i++)
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, -0.06f + i * 0.04f, 0f), new Vector3(0.035f, 0.02f, 0.035f),
                Vector3.zero, i % 2 == 0 ? Color.red : Color.white);
        // The hook: a half circle starting at the top of the stick.
        for (int i = 0; i <= 12; i++)
        {
            float angle = i * Mathf.PI / 12f;
            var spot = new Vector3(0f, 0.24f + Mathf.Sin(angle) * 0.06f, 0.06f - Mathf.Cos(angle) * 0.06f);
            Part(root, PrimitiveType.Sphere, spot, Vector3.one * 0.038f, Vector3.zero, i / 2 % 2 == 0 ? Color.red : Color.white);
        }
        return root;
    }

    private static GameObject BuildHat()
    {
        var root = new GameObject("MyTopHat");
        var black = new Color(0.05f, 0.05f, 0.05f);
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.17f, 0f), new Vector3(0.34f, 0.01f, 0.34f), Vector3.zero, black);
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.29f, 0f), new Vector3(0.22f, 0.11f, 0.22f), Vector3.zero, black);
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.205f, 0f), new Vector3(0.226f, 0.025f, 0.226f), Vector3.zero, Color.red);
        return root;
    }

    private static GameObject BuildHalo()
    {
        var root = new GameObject("MyHalo");
        for (int i = 0; i < 24; i++)
        {
            float angle = i * Mathf.PI * 2f / 24f;
            var spot = new Vector3(Mathf.Cos(angle) * 0.15f, 0.45f, Mathf.Sin(angle) * 0.15f);
            Part(root, PrimitiveType.Sphere, spot, Vector3.one * 0.045f, Vector3.zero, Color.yellow);
        }
        return root;
    }

    private static GameObject BuildHorns()
    {
        var root = new GameObject("MyHorns");
        foreach (float side in new[] { -1f, 1f })
        {
            Part(root, PrimitiveType.Capsule, new Vector3(side * 0.11f, 0.2f, 0f), new Vector3(0.06f, 0.08f, 0.06f), new Vector3(0f, 0f, -side * 30f), Color.red);
        }
        return root;
    }

    // Copies a primitive's shape without its collider, so items never block movement.
    private static void Part(GameObject root, PrimitiveType type, Vector3 position, Vector3 size, Vector3 angles, Color color)
    {
        var temp = GameObject.CreatePrimitive(type);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        var fallback = temp.GetComponent<MeshRenderer>().sharedMaterial;
        Object.DestroyImmediate(temp);

        var part = new GameObject("Part");
        part.transform.SetParent(root.transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.transform.localEulerAngles = angles;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        var material = shader != null ? new Material(shader) : new Material(fallback);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }
}
