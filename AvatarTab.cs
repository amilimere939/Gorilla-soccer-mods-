using System.Collections.Generic;
using GorillaLib;
using UnityEngine;

// Adds an AVATAR tab: a robot, snowman or alien you can wear or watch as a mirror (your headset only).
public static class AvatarTab
{
    private static GameObject _root, _head, _body, _left, _right;
    private static int _kind;   // 0 = none, 1 = robot, 2 = snowman, 3 = alien
    private static Vector3 _mirrorPoint, _mirrorNormal;
    private static bool _worn;
    private static readonly List<Renderer> Hidden = new(); // your gorilla, while wearing
    private static Mesh _cube, _sphere;
    private static Material _fallback;
    private static readonly Dictionary<Color, Material> Materials = new();

    public static void Init()
    {
        var page = ModPage.Create("AVATAR", new Color(0.4f, 0.4f, 0.45f));
        page.Toggle("WEAR IT", true, v => { int kind = _kind; _worn = v; if (kind != 0) Summon(kind); }, null);
        _worn = true;
        page.Button("ROBOT", () => Summon(1), null);
        page.Button("SNOWMAN", () => Summon(2), null);
        page.Button("ALIEN", () => Summon(3), null);
        page.Button("REMOVE AVATAR", Remove, null);
    }

    // Puts an invisible mirror about 1.2 m ahead; the avatar is your reflection in it.
    private static void Summon(int kind)
    {
        if (Player.Head == null) return;
        Remove();
        _kind = kind;
        _mirrorNormal = Quaternion.Euler(0f, Player.Head.eulerAngles.y, 0f) * Vector3.forward;
        _mirrorPoint = Player.Head.position + _mirrorNormal * 1.2f;
    }

    private static void Remove()
    {
        _kind = 0;
        foreach (var renderer in Hidden)
            if (renderer != null) renderer.enabled = true;
        Hidden.Clear();
        if (_root != null) Object.Destroy(_root);
        _root = null;
    }

    // Call from OnLateUpdate.
    public static void Update()
    {
        if (_kind == 0 || Player.Head == null) return;
        if (_root == null) Build(); // first time, or after a scene change

        if (_worn) HideGorilla();

        Follow(_head, Player.Head);
        Follow(_left, Player.LeftHand);
        Follow(_right, Player.RightHand);
        _body.transform.position = _head.transform.position + Vector3.down * 0.4f;
        var facing = _head.transform.forward;
        facing.y = 0f;
        if (facing.sqrMagnitude > 0.01f) _body.transform.rotation = Quaternion.LookRotation(facing);
    }

    private static void Follow(GameObject part, Transform source)
    {
        if (source == null) return;
        if (_worn)
        {
            part.transform.position = source.position;
            part.transform.rotation = source.rotation;
            return;
        }
        var p = source.position;
        part.transform.position = p - 2f * Vector3.Dot(p - _mirrorPoint, _mirrorNormal) * _mirrorNormal;
        part.transform.rotation = Quaternion.LookRotation(
            Vector3.Reflect(source.forward, _mirrorNormal), Vector3.Reflect(source.up, _mirrorNormal));
    }

    private static void HideGorilla()
    {
        var me = Players.Local();
        if (me == null) return;
        foreach (Renderer renderer in me.Renderers)
        {
            if (renderer == null || !renderer.enabled) continue;
            renderer.enabled = false;
            Hidden.Add(renderer);
        }
    }

    private static void Build()
    {
        _root = new GameObject("MyAvatar");
        _head = Group("Head");
        _body = Group("Body");
        _left = Group("LeftHand");
        _right = Group("RightHand");

        bool robot = _kind == 1, alien = _kind == 3;
        Color skin = robot ? new Color(0.55f, 0.6f, 0.65f) : alien ? new Color(0.35f, 0.85f, 0.25f) : Color.white;
        var shape = robot ? PrimitiveType.Cube : PrimitiveType.Sphere;

        Part(_head, shape, Vector3.zero, alien ? new Vector3(0.36f, 0.42f, 0.3f) : Vector3.one * 0.3f, skin);
        Part(_body, shape, Vector3.zero, new Vector3(0.36f, 0.46f, 0.26f), skin);
        Part(_left, shape, Vector3.zero, Vector3.one * 0.13f, skin);
        Part(_right, shape, Vector3.zero, Vector3.one * 0.13f, skin);

        Color eyes = robot ? Color.cyan : Color.black;
        // No face while worn: it would sit right in front of your eyes.
        if (!_worn) foreach (float side in new[] { -1f, 1f })
            Part(_head, PrimitiveType.Sphere, new Vector3(side * 0.07f, 0.03f, 0.15f),
                alien ? new Vector3(0.09f, 0.12f, 0.04f) : Vector3.one * 0.05f, eyes);

        if (robot)
        {
            Part(_head, PrimitiveType.Cube, new Vector3(0f, 0.21f, 0f), new Vector3(0.02f, 0.12f, 0.02f), Color.black);
            Part(_head, PrimitiveType.Sphere, new Vector3(0f, 0.29f, 0f), Vector3.one * 0.06f, Color.red);
        }
        else if (!alien && !_worn) // carrot nose and buttons
        {
            Part(_head, PrimitiveType.Cube, new Vector3(0f, -0.03f, 0.19f), new Vector3(0.04f, 0.04f, 0.12f), new Color(1f, 0.5f, 0f));
            for (int i = -1; i <= 1; i++)
                Part(_body, PrimitiveType.Sphere, new Vector3(0f, i * 0.1f, 0.13f), Vector3.one * 0.05f, Color.black);
        }
    }

    private static GameObject Group(string name)
    {
        var group = new GameObject(name);
        group.transform.SetParent(_root.transform, false);
        return group;
    }

    private static void Part(GameObject parent, PrimitiveType type, Vector3 position, Vector3 size, Color color)
    {
        if (_cube == null) _cube = MeshOf(PrimitiveType.Cube);
        if (_sphere == null) _sphere = MeshOf(PrimitiveType.Sphere);

        var part = new GameObject("Part");
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.AddComponent<MeshFilter>().sharedMesh = type == PrimitiveType.Cube ? _cube : _sphere;
        part.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
    }

    private static Mesh MeshOf(PrimitiveType type)
    {
        var temp = GameObject.CreatePrimitive(type);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        _fallback = temp.GetComponent<MeshRenderer>().sharedMaterial;
        Object.DestroyImmediate(temp);
        return mesh;
    }

    private static Material MaterialFor(Color color)
    {
        if (Materials.TryGetValue(color, out var material) && material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        material = shader != null ? new Material(shader) : new Material(_fallback);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        material.hideFlags = HideFlags.DontUnloadUnusedAsset;
        Materials[color] = material;
        return material;
    }
}
