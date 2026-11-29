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
    private static int _glove; // 0 none, 1 clown, 2 zombie, 3 robot, 4 santa, 5 boxing, 6 skeleton, 7 alien, 8 golden, 9 cat paws, 10 snowman
    private static float _gloveSize = 2f, _gloveForward = 0.05f, _gloveUp;
    private static GameObject _leftGlove, _rightGlove;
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
        page.Button("CLOWN GLOVES", () => SetGlove(1), null);
        page.Button("ZOMBIE HANDS", () => SetGlove(2), null);
        page.Button("ROBOT CLAWS", () => SetGlove(3), null);
        page.Button("SANTA MITTENS", () => SetGlove(4), null);
        page.Button("BOXING GLOVES", () => SetGlove(5), null);
        page.Button("SKELETON HANDS", () => SetGlove(6), null);
        page.Button("ALIEN HANDS", () => SetGlove(7), null);
        page.Button("GOLDEN GLOVES", () => SetGlove(8), null);
        page.Button("CAT PAWS", () => SetGlove(9), null);
        page.Button("SNOWMAN HANDS", () => SetGlove(10), null);
        page.Button("NO GLOVES", () => SetGlove(0), null);
        page.Slider("GLOVE SIZE", 2f, 0.2f, 0.6f, 4f, v => _gloveSize = v, null);
        page.Slider("GLOVE FORWARD", 0.05f, 0.025f, -0.2f, 0.3f, v => _gloveForward = v, null);
        page.Slider("GLOVE UP", 0f, 0.025f, -0.2f, 0.2f, v => _gloveUp = v, null);
        page.Slider("ITEM SIZE", 1f, 0.1f, 0.5f, 2f, v => _size = v, null);
        page.Slider("HEIGHT", 0f, 0.02f, -0.3f, 0.3f, v => _height = v, null);
    }

    // Call from OnLateUpdate so items follow the head after it has moved.
    public static void Update()
    {
        Transform head = Player.Head;
        Show(ref _hatObj, _hat && head != null, head, BuildHat);
        Show(ref _haloObj, _halo && head != null, head, BuildHalo);
        Show(ref _hornsObj, _horns && head != null, head, BuildHorns);

        Glove(ref _leftGlove, Player.LeftHand, 1f);   // thumbs face inward
        Glove(ref _rightGlove, Player.RightHand, -1f);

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

    private static void SetGlove(int kind)
    {
        _glove = kind;
        if (_leftGlove != null) Object.Destroy(_leftGlove);
        if (_rightGlove != null) Object.Destroy(_rightGlove);
        _leftGlove = _rightGlove = null;
    }

    private static void Glove(ref GameObject item, Transform hand, float thumbSide)
    {
        if (_glove == 0 || hand == null) return;
        if (item == null) item = BuildGlove(thumbSide); // also rebuilds after a scene change
        item.transform.position = hand.position + hand.forward * _gloveForward + hand.up * _gloveUp;
        item.transform.rotation = hand.rotation;
        item.transform.localScale = Vector3.one * _gloveSize;
    }

    // Fingers point forward (+z).
    private static GameObject BuildGlove(float thumbSide)
    {
        var root = new GameObject("MyGlove");
        var zombie = new Color(0.4f, 0.55f, 0.3f);
        var metal = new Color(0.55f, 0.6f, 0.65f);
        Color main = _glove == 1 ? Color.white : _glove == 2 ? zombie : _glove == 3 ? metal : Color.red;
        Color cuff = _glove == 1 ? Color.blue : _glove == 2 ? new Color(0.25f, 0.18f, 0.12f)
            : _glove == 3 ? new Color(0.15f, 0.15f, 0.15f) : Color.white;

        var bone = new Color(0.93f, 0.9f, 0.8f);
        var gold = new Color(1f, 0.78f, 0.15f);
        var orange = new Color(0.95f, 0.55f, 0.15f);
        if (_glove == 6) { main = bone; cuff = Color.black; }
        if (_glove == 7) { main = new Color(0.55f, 0.3f, 0.85f); cuff = Color.green; }
        if (_glove == 8) { main = gold; cuff = new Color(0.6f, 0.4f, 0.05f); }
        if (_glove == 9) { main = orange; cuff = Color.white; }
        if (_glove == 10) { main = Color.white; cuff = Color.red; }

        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.07f), new Vector3(0.1f, 0.025f, 0.1f), new Vector3(90f, 0f, 0f), cuff);

        if (_glove == 5) // boxing: one big round fist
        {
            Part(root, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.03f), new Vector3(0.17f, 0.16f, 0.19f), Vector3.zero, main);
            Part(root, PrimitiveType.Sphere, new Vector3(thumbSide * 0.08f, 0f, 0.01f), Vector3.one * 0.07f, Vector3.zero, main);
            return root;
        }

        Part(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.12f, 0.08f, 0.13f), Vector3.zero, main);
        Part(root, PrimitiveType.Capsule, new Vector3(thumbSide * 0.07f, 0f, 0.025f), new Vector3(0.035f, 0.035f, 0.035f),
            new Vector3(90f, thumbSide * 45f, 0f), main);

        if (_glove == 4) // mitten: rounded top and a furry cuff
        {
            Part(root, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.07f), new Vector3(0.11f, 0.07f, 0.11f), Vector3.zero, main);
            return root;
        }

        if (_glove == 9) // paw: three toes and pink pads underneath
        {
            var pink = new Color(1f, 0.55f, 0.65f);
            for (int i = -1; i <= 1; i++)
            {
                Part(root, PrimitiveType.Sphere, new Vector3(i * 0.038f, 0f, 0.065f), Vector3.one * 0.045f, Vector3.zero, main);
                Part(root, PrimitiveType.Sphere, new Vector3(i * 0.036f, -0.022f, 0.065f), Vector3.one * 0.022f, Vector3.zero, pink);
            }
            Part(root, PrimitiveType.Sphere, new Vector3(0f, -0.035f, 0f), new Vector3(0.055f, 0.025f, 0.05f), Vector3.zero, pink);
            return root;
        }

        if (_glove == 10) // twig fingers
        {
            var twig = new Color(0.35f, 0.2f, 0.08f);
            for (int i = -1; i <= 1; i++)
                Part(root, PrimitiveType.Cylinder, new Vector3(i * 0.045f, 0f, 0.1f), new Vector3(0.012f, 0.06f, 0.012f),
                    new Vector3(90f, i * 20f, 0f), twig);
            return root;
        }

        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 0.04f;
            if (_glove == 3) // claws
                Part(root, PrimitiveType.Cube, new Vector3(x, 0f, 0.1f), new Vector3(0.018f, 0.018f, 0.09f), Vector3.zero, metal);
            else
                Part(root, PrimitiveType.Capsule, new Vector3(x, 0f, 0.085f), new Vector3(0.035f, 0.04f, 0.035f), new Vector3(90f, 0f, 0f), main);
            if (_glove == 6) // knuckle bones
                Part(root, PrimitiveType.Sphere, new Vector3(x, 0f, 0.13f), Vector3.one * 0.032f, Vector3.zero, bone);
            if (_glove == 7) // glowing-looking fingertips
                Part(root, PrimitiveType.Sphere, new Vector3(x, 0f, 0.13f), Vector3.one * 0.045f, Vector3.zero, Color.green);
            if (_glove == 8) // a gem on each knuckle
                Part(root, PrimitiveType.Sphere, new Vector3(x, 0.035f, 0.035f), Vector3.one * 0.022f, Vector3.zero, Color.cyan);
            if (_glove == 2) // dark nails
                Part(root, PrimitiveType.Sphere, new Vector3(x, 0.008f, 0.122f), Vector3.one * 0.018f, Vector3.zero, Color.black);
        }

        if (_glove == 1) // colorful dots on the back of the hand
        {
            Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0.025f), Vector3.one * 0.03f, Vector3.zero, Color.red);
            Part(root, PrimitiveType.Sphere, new Vector3(-0.03f, 0.036f, -0.02f), Vector3.one * 0.025f, Vector3.zero, Color.yellow);
            Part(root, PrimitiveType.Sphere, new Vector3(0.03f, 0.036f, -0.02f), Vector3.one * 0.025f, Vector3.zero, Color.green);
        }
        return root;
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
