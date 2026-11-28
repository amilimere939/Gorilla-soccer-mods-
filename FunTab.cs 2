using System.Collections.Generic;
using GorillaLib;
using UnityEngine;

// Adds a FUN tab: snowfall, a snowman pet buddy and a juggling ball (your headset only, no colliders).
public static class FunTab
{
    private static bool _snow, _pet;
    private static readonly List<GameObject> Flakes = new();
    private static GameObject _buddy;
    private static Vector3 _buddyVelocity;
    private static Mesh _sphere;
    private static Material _white, _black, _orange;
    private static GameObject _ball;
    private static Vector3 _ballVelocity;
    private static float _floor;
    private static readonly Vector3[] LastHand = new Vector3[2];

    public static void Init()
    {
        var page = ModPage.Create("FUN", new Color(0.3f, 0.6f, 0.9f));
        page.Toggle("SNOWFALL", false, v => _snow = v, null);
        page.Toggle("PET BUDDY", false, v => _pet = v, null);
        page.Button("DROP JUGGLING BALL", DropBall, null);
        page.Button("REMOVE BALL", () => { if (_ball != null) Object.Destroy(_ball); }, null);
    }

    // Call from OnLateUpdate.
    public static void Update()
    {
        var me = Players.Local();
        Transform head = Player.Head;
        UpdateSnow(head);
        UpdateBuddy(head);
        UpdateBall(me);
    }

    // A pretend ball, separate from the match ball.
    private static void DropBall()
    {
        var me = Players.Local();
        if (me == null || Player.Head == null) return;
        Prepare();
        if (_ball == null) _ball = Ball(null, Vector3.zero, 0.22f, _orange);
        var forward = Quaternion.Euler(0f, Player.Head.eulerAngles.y, 0f) * Vector3.forward;
        _ball.transform.position = Player.Head.position + forward * 0.6f + Vector3.up * 0.3f;
        _ballVelocity = Vector3.zero;
        _floor = Player.Head.position.y - 1.0f;
    }

    private static void UpdateBall(PlayerRig me)
    {
        if (me == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;
        var hands = new[] { Player.LeftHand, Player.RightHand };
        var position = _ball == null ? Vector3.zero : _ball.transform.position;
        if (_ball != null)
        {
            _ballVelocity += Vector3.down * 3f * dt; // floaty, easier to juggle
            position += _ballVelocity * dt;
        }

        for (int i = 0; i < 2; i++)
        {
            if (hands[i] == null) continue;
            var handVelocity = Vector3.ClampMagnitude((hands[i].position - LastHand[i]) / dt, 4f);
            LastHand[i] = hands[i].position;
            var away = position - hands[i].position;
            if (_ball == null || away.magnitude > 0.2f) continue;
            var normal = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.up;
            _ballVelocity = handVelocity + normal * 1.2f;
            position = hands[i].position + normal * 0.21f;
        }

        if (_ball == null) return;
        if (position.y < _floor + 0.11f) // bounce on the floor, losing speed
        {
            position.y = _floor + 0.11f;
            _ballVelocity.y = Mathf.Abs(_ballVelocity.y) * 0.7f;
            _ballVelocity.x *= 0.95f;
            _ballVelocity.z *= 0.95f;
        }
        _ball.transform.position = position;
    }

    private static void UpdateSnow(Transform head)
    {
        if (!_snow || head == null)
        {
            foreach (var flake in Flakes)
                if (flake != null) Object.Destroy(flake);
            Flakes.Clear();
            return;
        }

        Prepare();
        Flakes.RemoveAll(f => f == null); // removed by a scene change
        while (Flakes.Count < 150) // fixed amount, so the Quest keeps up
        {
            var flake = Ball(null, Vector3.zero, 0.025f, _white);
            flake.transform.position = SnowSpot(head.position, Random.Range(-1.5f, 3f));
            Flakes.Add(flake);
        }

        foreach (var flake in Flakes)
        {
            var p = flake.transform.position;
            p.y -= 0.5f * Time.deltaTime;
            p.x += Mathf.Sin(Time.time + p.y * 3f) * 0.1f * Time.deltaTime;
            // Back to the top once it has fallen, or if you moved far away.
            if (p.y < head.position.y - 1.5f || Vector3.Distance(p, head.position) > 7f)
                p = SnowSpot(head.position, 3f);
            flake.transform.position = p;
        }
    }

    private static Vector3 SnowSpot(Vector3 center, float height) =>
        center + new Vector3(Random.Range(-4f, 4f), height, Random.Range(-4f, 4f));

    private static void UpdateBuddy(Transform head)
    {
        if (!_pet || head == null)
        {
            if (_buddy != null) Object.Destroy(_buddy);
            _buddy = null;
            return;
        }

        // Float ahead and to the right, level with the ground so it doesn't tilt with your head.
        var facing = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
        var target = head.position + facing * new Vector3(0.65f, -0.35f, 0.9f);
        target.y += Mathf.Sin(Time.time * 2f) * 0.05f;

        if (_buddy == null)
        {
            Prepare();
            _buddy = new GameObject("MyPetBuddy");
            var root = _buddy.transform;
            Ball(root, new Vector3(0f, 0f, 0f), 0.2f, _white);
            Ball(root, new Vector3(0f, 0.15f, 0f), 0.13f, _white);
            Ball(root, new Vector3(-0.025f, 0.17f, 0.06f), 0.02f, _black);
            Ball(root, new Vector3(0.025f, 0.17f, 0.06f), 0.02f, _black);
            Ball(root, new Vector3(0f, 0.145f, 0.075f), 0.025f, _orange);
            Ball(root, new Vector3(0f, 0.03f, 0.1f), 0.025f, _black);
            Ball(root, new Vector3(0f, -0.03f, 0.1f), 0.025f, _black);
            _buddy.transform.position = target;
        }

        _buddy.transform.position = Vector3.SmoothDamp(_buddy.transform.position, target, ref _buddyVelocity, 0.35f);
        var look = head.position - _buddy.transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f) _buddy.transform.rotation = Quaternion.LookRotation(look);
    }

    private static GameObject Ball(Transform parent, Vector3 position, float size, Material material)
    {
        var ball = new GameObject("Ball");
        if (parent != null) ball.transform.SetParent(parent, false);
        ball.transform.localPosition = position;
        ball.transform.localScale = Vector3.one * size;
        ball.AddComponent<MeshFilter>().sharedMesh = _sphere;
        ball.AddComponent<MeshRenderer>().sharedMaterial = material;
        return ball;
    }

    private static void Prepare()
    {
        if (_sphere != null && _white != null && _black != null && _orange != null) return;
        var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _sphere = temp.GetComponent<MeshFilter>().sharedMesh;
        var fallback = temp.GetComponent<MeshRenderer>().sharedMaterial;
        Object.DestroyImmediate(temp);
        _white = Colored(Color.white, fallback);
        _black = Colored(Color.black, fallback);
        _orange = Colored(new Color(1f, 0.5f, 0f), fallback);
    }

    private static Material Colored(Color color, Material fallback)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        var material = shader != null ? new Material(shader) : new Material(fallback);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        material.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return material;
    }
}
