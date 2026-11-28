using System.Collections.Generic;
using GorillaLib;
using UnityEngine;

// Adds a HOLIDAY tab: a decoration-only Christmas area and a name icon (your headset only).
// Nothing here has a collider, so it never changes where anyone can walk.
public static class HolidayTab
{
    private static GameObject _area, _icon;
    private static float _floorDrop = 1.2f;
    private static string[] _iconRows;
    private static Color _iconColor;
    private static Mesh _cube, _sphere, _cylinder;
    private static Material _fallback;
    private static readonly Dictionary<Color, Material> Materials = new();

    private static readonly Color Green = new(0.05f, 0.45f, 0.15f);
    private static readonly Color Brown = new(0.35f, 0.2f, 0.08f);
    private static readonly Color Gold = new(1f, 0.8f, 0.2f);

    private static readonly string[] Star = { "...#...", "...#...", "#######", ".#####.", "..###..", ".##.##.", ".#...#." };
    private static readonly string[] Heart = { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." };
    private static readonly string[] Tree = { "...#...", "..###..", ".#####.", "..###..", ".#####.", "#######", "...#..." };

    public static void Init()
    {
        var page = ModPage.Create("HOLIDAY", new Color(0.05f, 0.5f, 0.2f));
        page.Button("PLACE HERE", Place, null);
        page.Slider("FLOOR HEIGHT", 1.2f, 0.1f, 0.5f, 2f, v => _floorDrop = v, null);
        page.Button("REMOVE AREA", () => { if (_area != null) Object.Destroy(_area); }, null);
        page.Button("ICON STAR", () => SetIcon(Star, Gold), null);
        page.Button("ICON HEART", () => SetIcon(Heart, Color.red), null);
        page.Button("ICON TREE", () => SetIcon(Tree, Green), null);
        page.Button("REMOVE ICON", () => SetIcon(null, Color.white), null);
    }

    private static void Place()
    {
        var me = Players.Local();
        if (me == null || Player.Head == null) return;
        if (_area != null) Object.Destroy(_area);
        _area = new GameObject("MyChristmasArea");
        _area.transform.position = Player.Head.position + Vector3.down * _floorDrop;
        var root = _area.transform;

        // Christmas tree with a star
        Part(root, 2, new Vector3(0f, 0.2f, 2.5f), new Vector3(0.25f, 0.2f, 0.25f), Brown);
        for (int i = 0; i < 6; i++)
        {
            float width = 1.4f - i * 0.2f;
            Part(root, 2, new Vector3(0f, 0.55f + i * 0.3f, 2.5f), new Vector3(width, 0.1f, width), Green);
            Part(root, 1, new Vector3((i % 2 == 0 ? 1f : -1f) * width * 0.4f, 0.55f + i * 0.3f, 2.5f - width * 0.3f),
                Vector3.one * 0.12f, i % 2 == 0 ? Color.red : Gold);
        }
        Part(root, 1, new Vector3(0f, 2.3f, 2.5f), Vector3.one * 0.22f, Gold);

        // Presents
        Present(root, new Vector3(0.9f, 0.15f, 2.2f), 0.3f, Color.red, Gold);
        Present(root, new Vector3(-0.9f, 0.2f, 2.3f), 0.4f, Color.blue, Color.white);

        // Two snowmen
        foreach (float x in new[] { -2.2f, 2.2f })
        {
            Part(root, 1, new Vector3(x, 0.35f, 1f), Vector3.one * 0.7f, Color.white);
            Part(root, 1, new Vector3(x, 0.85f, 1f), Vector3.one * 0.48f, Color.white);
            Part(root, 1, new Vector3(x, 1.22f, 1f), Vector3.one * 0.34f, Color.white);
            Part(root, 2, new Vector3(x, 1.45f, 1f), new Vector3(0.25f, 0.09f, 0.25f), Color.black);
        }

        // Ring of lights on the floor
        var lights = new[] { Color.red, Green, Gold, Color.blue };
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI * 2f / 32f;
            Part(root, 1, new Vector3(Mathf.Cos(angle) * 3f, 0.05f, Mathf.Sin(angle) * 3f), Vector3.one * 0.1f, lights[i % 4]);
        }
    }

    private static void Present(Transform root, Vector3 position, float size, Color box, Color ribbon)
    {
        Part(root, 0, position, Vector3.one * size, box);
        Part(root, 0, position, new Vector3(size * 1.04f, size * 1.04f, size * 0.18f), ribbon);
        Part(root, 0, position, new Vector3(size * 0.18f, size * 1.04f, size * 1.04f), ribbon);
    }

    private static void SetIcon(string[] rows, Color color)
    {
        _iconRows = rows;
        _iconColor = color;
        if (_icon != null) Object.Destroy(_icon);
        _icon = null;
    }

    // Call from OnLateUpdate so the icon follows your head.
    public static void Update()
    {
        if (_iconRows == null) return;
        var me = Players.Local();
        if (me == null || Player.Head == null) return;

        if (_icon == null) // first time, or after a scene change
        {
            _icon = new GameObject("MyNameIcon");
            for (int y = 0; y < _iconRows.Length; y++)
                for (int x = 0; x < _iconRows[y].Length; x++)
                    if (_iconRows[y][x] == '#')
                        Part(_icon.transform, 0, new Vector3((x - 3) * 0.03f, (3 - y) * 0.03f, 0f), Vector3.one * 0.029f, _iconColor);
        }
        _icon.transform.position = Player.Head.position + Vector3.up * 0.7f;
        _icon.transform.rotation = Quaternion.Euler(0f, Player.Head.eulerAngles.y, 0f);
    }

    // shape: 0 = cube, 1 = sphere, 2 = cylinder
    private static void Part(Transform root, int shape, Vector3 position, Vector3 size, Color color)
    {
        var part = new GameObject("Part");
        part.transform.SetParent(root, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;

        if (_cube == null) _cube = MeshOf(PrimitiveType.Cube);
        if (_sphere == null) _sphere = MeshOf(PrimitiveType.Sphere);
        if (_cylinder == null) _cylinder = MeshOf(PrimitiveType.Cylinder);
        part.AddComponent<MeshFilter>().sharedMesh = shape == 0 ? _cube : shape == 1 ? _sphere : _cylinder;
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
