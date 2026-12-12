// Builds the seven scenes from the prefabs made by BuildAssets.cs. This OVERWRITES the scene files,
// so stop using it for a scene once you have edited that scene by hand. Run from the project root:
//   unity command script run --file AgentScripts/BuildScenes.cs --entry BuildScenes.All
//   unity command script run --file AgentScripts/BuildScenes.cs --entry BuildScenes.Level --args '[2]'
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public static class BuildScenes
{
    static readonly string[] Order = { "Intro", "SuitUp", "Level1_Denial", "Level2_Anger", "Level3_Bargaining", "Level4_Sadness", "Ending" };

    // ------------------------------------------------------------ level data (1 unit = 1 tile, y = height of the surface)
    // A full jump covers about 5.3 tiles: leave at least 4.5 between a spike and the pit after it.
    class Spec
    {
        public string theme, title, body, goal;
        public int length, keys;
        public float guardSpeed = 2f;
        public int[][] ground, plats;          // { x0, x1, top }
        public float[][] guards;               // { x0, x1, y }
        public Vector2[] spikes, hearts, ammo, keyAt, barrels = new Vector2[0];
        public Color light, sky = Color.white;
        public float lightPower = 1f;
        public bool boss;
    }

    static int[] S(int a, int b, int top) { return new[] { a, b, top }; }
    static float[] G(float a, float b, float y) { return new[] { a, b, y }; }
    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    static readonly Spec[] Levels =
    {
        new Spec
        {
            theme = "denial", title = "LEVEL 1: DENIAL", body = "She is coming back. She has to be.", goal = "Reach the gate", length = 96,
            light = new Color(1f, .98f, .93f),
            ground = new[] { S(-10, 14, 0), S(17, 34, 0), S(37, 50, 1), S(50, 62, 0), S(65, 100, 0) },
            plats = new[] { S(20, 23, 2), S(25, 28, 4), S(54, 58, 2), S(79, 82, 2) },
            spikes = new[] { V(27, 0), V(72, 0) },
            guards = new[] { G(41, 48, 1), G(52, 60, 0), G(76, 87, 0) },
            hearts = new[] { V(8, .7f), V(15.5f, 2.6f), V(26.5f, 4.7f), V(56, 2.7f), V(80.5f, 2.7f) },
            ammo = new[] { V(21.5f, 2.7f), V(39, 1.7f), V(57, .7f), V(74, .7f), V(89, .7f) },
            keyAt = new Vector2[0],
        },
        new Spec
        {
            theme = "anger", title = "LEVEL 2: ANGER", body = "Burn it all down.", goal = "Reach the gate", length = 112, guardSpeed = 3.2f,
            light = new Color(1f, .72f, .62f), lightPower = .85f, sky = new Color(.95f, .82f, .8f),
            ground = new[] { S(-10, 12, 0), S(15, 28, 0), S(28, 36, 2), S(39, 56, 0), S(60, 76, 1), S(79, 116, 0) },
            plats = new[] { S(18, 21, 2), S(22, 25, 4), S(43, 46, 2), S(47, 51, 4), S(64, 68, 3), S(87, 90, 2), S(91, 95, 4) },
            spikes = new[] { V(7, 0), V(25.5f, 0), V(48, 0), V(71, 1), V(84, 0) },
            barrels = new[] { V(32, 2), V(53, 0), V(97, 0) },
            guards = new[] { G(16.5f, 23, 0), G(40.5f, 46, 0), G(61.5f, 69.5f, 1), G(100, 107, 0) },
            hearts = new[] { V(13.5f, 2.6f), V(23.5f, 4.7f), V(37.5f, 3.6f), V(49.5f, 4.7f), V(77.5f, 2.6f), V(93.5f, 4.7f) },
            ammo = new[] { V(10, .7f), V(30, 2.7f), V(48, 4.7f), V(66, 3.7f), V(82, .7f), V(98.8f, .7f) },
            keyAt = new Vector2[0],
        },
        new Spec
        {
            theme = "bargain", title = "LEVEL 3: BARGAINING", body = "Three keys, and everything goes back to how it was.", goal = "Find 3 keys to open the gate", length = 124, keys = 3, guardSpeed = 2.4f,
            light = new Color(.86f, .8f, 1f), lightPower = .8f, sky = new Color(.85f, .82f, .92f),
            ground = new[] { S(-10, 10, 0), S(13, 30, 0), S(33, 46, 1), S(46, 54, 3), S(57, 74, 0), S(78, 92, 0), S(95, 128, 0) },
            plats = new[] { S(16, 19, 2), S(20, 24, 4), S(40, 43, 3), S(60, 63, 2), S(64, 67, 4), S(68, 71, 6), S(82, 85, 2), S(86, 89, 4), S(104, 107, 2) },
            spikes = new[] { V(5, 0), V(25, 0), V(38, 1), V(65, 0), V(100, 0) },
            guards = new[] { G(14.5f, 23, 0), G(47.5f, 53, 3), G(58, 63, 0), G(80, 90, 0), G(108, 116, 0) },
            hearts = new[] { V(11.5f, 2.6f), V(41.5f, 3.7f), V(65.5f, 4.7f), V(76, 2.8f), V(93.5f, 2.6f), V(105.5f, 2.7f) },
            ammo = new[] { V(17.5f, 2.7f), V(35, 1.7f), V(51, 3.7f), V(72, .7f), V(90.5f, .7f), V(103, .7f) },
            keyAt = new[] { V(22.5f, 4.8f), V(69.5f, 6.8f), V(87.5f, 4.8f) },
        },
        new Spec
        {
            theme = "sadness", title = "LEVEL 4: SADNESS", body = "It is dark. Keep walking anyway.", goal = "Defeat the kidnapper and save Lina", length = 140, guardSpeed = 2.2f, boss = true,
            light = new Color(.6f, .72f, 1f), lightPower = .07f, sky = new Color(.62f, .68f, .8f),
            ground = new[] { S(-10, 9, 0), S(12, 26, 0), S(29, 42, 1), S(45, 60, 0), S(64, 82, 0), S(85, 144, 0) },
            plats = new[] { S(15, 18, 2), S(33, 36, 3), S(50, 53, 2), S(54, 57, 4), S(70, 73, 2), S(92, 95, 2), S(113, 116, 2), S(124, 127, 2) },
            spikes = new[] { V(4, 0), V(21.2f, 0), V(37.5f, 1), V(47.5f, 0), V(55.5f, 0), V(67, 0), V(77.5f, 0), V(90, 0), V(102, 0) },
            guards = new[] { G(13, 20, 0), G(30.5f, 36, 1), G(49.5f, 54.4f, 0), G(69.5f, 76.2f, 0), G(92.5f, 99.5f, 0) },
            hearts = new[] { V(10.5f, 2.6f), V(34.5f, 3.7f), V(43.5f, 2.8f), V(55.5f, 4.7f), V(62, 2.6f), V(93.5f, 2.7f), V(114.5f, 2.7f) },
            ammo = new[] { V(16.5f, 2.7f), V(31, 1.7f), V(51.5f, 2.7f), V(66, .7f), V(86.5f, .7f), V(105, .7f), V(125.5f, 2.7f) },
            keyAt = new Vector2[0],
        },
    };

    // ------------------------------------------------------------ helpers
    static string current;
    static void New(string name) { current = name; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }

    static T Load<T>(string p) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(p); if (!a) throw new System.Exception("missing " + p); return a; }
    static Sprite Spr(string p) { return Load<Sprite>("Assets/Sprites/" + p + ".png"); }
    static Material Mat(bool lit) { return Load<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-" + (lit ? "Lit" : "Unlit") + "-Default.mat"); }

    static GameObject Go(string name, Transform parent, Vector3 pos = default(Vector3))
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g;
    }

    static GameObject Put(string prefab, Transform parent, Vector3 pos)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/" + prefab + ".prefab"));
        if (parent) g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g;
    }

    static SpriteRenderer Pic(string sprite, Transform parent, Vector3 pos, int order, float scale = 1f, bool flip = false, bool lit = true)
    {
        var r = Go(sprite.Substring(sprite.IndexOf('/') + 1), parent, pos).AddComponent<SpriteRenderer>();
        r.sprite = Spr(sprite);
        r.sharedMaterial = Mat(lit);
        r.sortingOrder = order;
        r.flipX = flip;
        r.transform.localScale = Vector3.one * scale;
        return r;
    }

    static Light2D Light(string name, Transform parent, Vector3 pos, Light2D.LightType type, Color color, float power, float radius = 5f)
    {
        var l = Go(name, parent, pos).AddComponent<Light2D>();
        l.lightType = type;
        l.color = color;
        l.intensity = power;
        l.falloffIntensity = .6f;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = radius * .25f;
        l.targetSortingLayers = SortingLayer.layers.Select(s => s.id).ToArray();
        return l;
    }

    static Camera MakeCamera(Vector3 pos, float size)
    {
        var g = Go("Main Camera", null, pos);
        g.tag = "MainCamera";
        var cam = g.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x1B, 0x1B, 0x2F, 255);
        g.AddComponent<AudioListener>();
        g.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        return cam;
    }

    static void PostFx(float bloom, float vignette, Color filter)
    {
        string path = "Assets/Settings/Post_" + current + ".asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var b = profile.Add<Bloom>(true); b.threshold.value = .85f; b.intensity.value = bloom; b.scatter.value = .6f;
        var v = profile.Add<Vignette>(true); v.intensity.value = vignette; v.smoothness.value = .5f; v.color.value = new Color32(0x1B, 0x1B, 0x2F, 255);
        var c = profile.Add<ColorAdjustments>(true); c.colorFilter.value = filter; c.contrast.value = 6f; c.saturation.value = 8f;
        foreach (var o in profile.components) AssetDatabase.AddObjectToAsset(o, profile);
        EditorUtility.SetDirty(profile);
        var vol = Go("Post Processing", null).AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;
    }

    /// <summary>Sky fixed to the camera, plus a far and a near skyline that scroll at different speeds.</summary>
    static void Background(Camera cam, string theme, float y, float length, Color tint)
    {
        var sky = Pic("Backgrounds/" + theme + "_sky", cam.transform, new Vector3(0f, 0f, 20f), -100, 1.15f, false, false);
        sky.color = tint;
        var root = Go("Background", null).transform;
        foreach (var l in new[] { ("far", .75f, 1.5f, -90), ("near", .45f, 1.25f, -80) })
        {
            var r = Pic("Backgrounds/" + theme + "_" + l.Item1, root, new Vector3(0f, y), l.Item4, l.Item3, false, false);
            r.drawMode = SpriteDrawMode.Tiled;
            float w = 20.48f;
            int copies = Mathf.CeilToInt((length * (1f - l.Item2) + 60f) / (w * l.Item3)) + 1;
            r.size = new Vector2(w * copies, 10.24f);
            r.transform.localPosition = new Vector3(w * copies * l.Item3 * .5f - 34f, y);
            r.color = tint;
            var p = r.gameObject.AddComponent<Parallax>();
            p.cam = cam.transform;
            p.factor = l.Item2;
        }
    }

    static ParticleSystem Ambient(Transform cam, string name, string texture, Vector3 pos, Vector3 box, float rate, Vector2 life, Vector2 size, Color a, Color b, Vector3 v0, Vector3 v1, int order)
    {
        var ps = Go(name, cam, pos).AddComponent<ParticleSystem>();
        var m = ps.main;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startSpeed = 0f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        m.startColor = new ParticleSystem.MinMaxGradient(a, b);
        m.maxParticles = 1200;
        m.prewarm = true;
        var e = ps.emission; e.rateOverTime = rate;
        var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = box;
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(v0.x, v1.x); v.y = new ParticleSystem.MinMaxCurve(v0.y, v1.y); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var c = ps.colorOverLifetime; c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(1f, .75f), new GradientAlphaKey(0f, 1f) });
        c.color = g;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        string path = "Assets/Settings/Particle_" + texture + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(mat, path); mat.mainTexture = Load<Texture2D>("Assets/Sprites/Props/" + texture + ".png"); }
        r.sharedMaterial = mat;
        r.sortingOrder = order;
        return ps;
    }

    // ------------------------------------------------------------ tilemaps
    static int Top(int[][] ground, int x) { foreach (var s in ground) if (x >= s[0] && x < s[1]) return s[2]; return -99; }
    static Tile T(string theme, string part) { return Load<Tile>("Assets/Tilemaps/" + theme + "_" + part + ".asset"); }

    static void PaintTiles(string theme, int[][] ground, int[][] plats)
    {
        var grid = Go("Grid", null).AddComponent<Grid>().transform;

        var map = Go("Ground", grid).AddComponent<Tilemap>();
        map.gameObject.layer = 6;
        var tr = map.gameObject.AddComponent<TilemapRenderer>();
        tr.sharedMaterial = Mat(true);
        tr.sortingOrder = 0;
        foreach (var s in ground)
            for (int x = s[0]; x < s[1]; x++)
                for (int y = s[2] - 1; y >= -6; y--)
                {
                    bool l = Top(ground, x - 1) <= y, r = Top(ground, x + 1) <= y, top = y == s[2] - 1;
                    string part = top ? (l ? "top_l" : r ? "top_r" : "top") : (l ? "fill_l" : r ? "fill_r" : (x * 7 + y * 13) % 3 == 0 ? "fill_b" : "fill");
                    map.SetTile(new Vector3Int(x, y, 0), T(theme, part));
                }
        map.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        map.gameObject.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
        map.gameObject.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
        map.gameObject.GetComponent<CompositeCollider2D>().sharedMaterial = Load<PhysicsMaterial2D>("Assets/Settings/Slick.physicsMaterial2D");

        if (plats.Length == 0) return;
        map = Go("OneWayPlatforms", grid).AddComponent<Tilemap>();
        map.gameObject.layer = 6;
        tr = map.gameObject.AddComponent<TilemapRenderer>();
        tr.sharedMaterial = Mat(true);
        tr.sortingOrder = 1;
        foreach (var p in plats)
            for (int x = p[0]; x < p[1]; x++)
                map.SetTile(new Vector3Int(x, p[2] - 1, 0), T(theme, x == p[0] ? "plat_l" : x == p[1] - 1 ? "plat_r" : "plat_m"));
        map.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        map.gameObject.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
        var cc = map.gameObject.AddComponent<CompositeCollider2D>();
        cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
        cc.usedByEffector = true;
        var fx = map.gameObject.AddComponent<PlatformEffector2D>();
        fx.useOneWay = true;
        fx.useSideFriction = fx.useSideBounce = false;
        fx.surfaceArc = 160f;
    }

    // ------------------------------------------------------------ levels
    static void Decorate(Spec d, Transform root)
    {
        var rnd = new System.Random(d.theme.Length * 31 + d.length);
        string[] big = d.theme == "denial" ? new[] { "tree", "house_a", "tree_blossom", "house_b", "tree", "bush" }
            : d.theme == "anger" ? new[] { "tree_dead", "pillar_broken", "tree_dead" }
            : d.theme == "bargain" ? new[] { "pillar", "lantern", "pillar_broken", "tree_blossom", "lantern" }
            : new[] { "lamp", "tree_dead", "lamp", "bench", "lamp" };
        int n = 0;
        for (float x = -6f; x < d.length - 8f; x += 5f + (float)rnd.NextDouble() * 2.2f)
        {
            int cell = Mathf.FloorToInt(x), y = Top(d.ground, cell);
            string name = big[n % big.Length];
            int half = name.StartsWith("house") ? 2 : 1;
            if (Top(d.ground, cell - half) != y || Top(d.ground, cell + half) != y || y < -9) continue;
            n++;
            var pos = new Vector3(x, y);
            Pic("Props/" + name, root, pos, -20 + n % 5, 1f, name != "lamp" && name != "lantern" && rnd.Next(2) == 0);
            if (name == "lamp") Light("Lamp Light", root, pos + new Vector3(.4f, 2f), Light2D.LightType.Point, new Color(1f, .85f, .55f), 1f, 4.5f);
            if (name == "lantern") Light("Lantern Light", root, pos + new Vector3(.24f, 1.65f), Light2D.LightType.Point, new Color(1f, .65f, .35f), .9f, 4f).gameObject.AddComponent<LightFlicker>().amount = .12f;
        }
        if (d.theme != "denial") return;
        for (float x = -7f; x < d.length; x += 1.3f + (float)rnd.NextDouble() * 3f)
        {
            int cell = Mathf.FloorToInt(x), y = Top(d.ground, cell);
            if (y > -9 && Top(d.ground, cell + 1) == y && Top(d.ground, cell - 1) == y) Pic("Props/" + (rnd.Next(5) == 0 ? "bush" : "grass"), root, new Vector3(x, y - .03f), 3, .8f + (float)rnd.NextDouble() * .4f);
        }
    }

    static void Wall(string name, float x)
    {
        var g = Go(name, null, new Vector3(x, 8f));
        var b = g.AddComponent<BoxCollider2D>();
        b.size = new Vector2(1f, 40f);
        b.sharedMaterial = Load<PhysicsMaterial2D>("Assets/Settings/Slick.physicsMaterial2D");
    }

    public static string Level(int number)
    {
        var d = Levels[number - 1];
        New(Order[number + 1]);
        bool dark = d.boss;

        Put("Systems", null, Vector3.zero);
        var cam = MakeCamera(new Vector3(0f, 2f, -10f), 5f);
        cam.gameObject.AddComponent<CinemachineBrain>();
        Background(cam, d.theme, -3.2f, d.length, d.sky);
        Light("Global Light 2D", null, Vector3.zero, Light2D.LightType.Global, d.light, d.lightPower);

        PaintTiles(d.theme, d.ground, d.plats);
        Decorate(d, Go("Decor", null).transform);
        Pic("Props/sign", GameObject.Find("Decor").transform, new Vector3(-1.5f, 0f), -5);
        Wall("WallLeft", -8.5f);
        Wall("WallRight", d.length + .5f);

        var player = Put("Player", null, new Vector3(-4f, 0f));
        if (dark) Light("Player Light", player.transform, new Vector3(0f, .8f), Light2D.LightType.Point, new Color(1f, .93f, .8f), 1.05f, 5f);

        var hazards = Go("Hazards", null).transform;
        foreach (var p in d.spikes) Put("Spikes", hazards, p);
        foreach (var p in d.barrels) Put("FireBarrel", hazards, p);

        var enemies = Go("Enemies", null).transform;
        foreach (var g in d.guards)
        {
            var e = Put("Guard", enemies, new Vector3((g[0] + g[1]) / 2f, g[2])).GetComponentInChildren<EnemyPatrol>();
            e.speed = d.guardSpeed;
            e.left.localPosition = new Vector3((g[0] - g[1]) / 2f, 0f);
            e.right.localPosition = new Vector3((g[1] - g[0]) / 2f, 0f);
        }

        var pickups = Go("Pickups", null).transform;
        foreach (var p in d.hearts) Put("Pickup_Heart", pickups, p);
        foreach (var p in d.ammo) Put("Pickup_Ammo", pickups, p);
        foreach (var p in d.keyAt)
        {
            Put("Pickup_Key", pickups, p);
            Light("Key Light", pickups, p, Light2D.LightType.Point, new Color(1f, .8f, .4f), .6f, 2f);
        }

        var goal = Put("Gate", null, new Vector3(d.length - 4f, 0f)).GetComponent<LevelGoal>();
        goal.keysNeeded = d.keys;
        var hud = Put("HUD", null, Vector3.zero).GetComponent<Hud>();
        hud.title = d.title; hud.body = d.body; hud.goal = d.goal;

        if (d.boss)
        {
            var boss = Put("Kidnapper", enemies, new Vector3(120f, 0f)).GetComponentInChildren<Boss>();
            boss.left.localPosition = Vector3.left * 9f;
            boss.right.localPosition = Vector3.right * 10f;
            goal.boss = hud.boss = boss;
            var lina = Actor("Lina", "lina_sad_0", "LinaActor", null, new Vector3(138.2f, 0f), true, 3);
            lina.gameObject.AddComponent<StartState>().state = "Sad";
            Light("Lina Light", null, new Vector3(138f, 1f), Light2D.LightType.Point, new Color(1f, .75f, .8f), .9f, 3f);
            foreach (var x in new[] { 109.5f, 119.5f, 130.5f })
            {
                Pic("Props/lamp", GameObject.Find("Decor").transform, new Vector3(x, 0f), -10);
                Light("Arena Light", GameObject.Find("Decor").transform, new Vector3(x + .4f, 2f), Light2D.LightType.Point, new Color(1f, .85f, .55f), 1.1f, 6f);
            }
        }

        // Cinemachine follow camera, confined to the level
        var bounds = Go("CameraBounds", null).AddComponent<PolygonCollider2D>();
        bounds.isTrigger = true;
        bounds.gameObject.layer = 2;
        bounds.points = new[] { V(-8f, -3f), V(-8f, 12f), V(d.length, 12f), V(d.length, -3f) };
        var vcam = Go("CM Follow Camera", null, new Vector3(0f, 2f, -10f)).AddComponent<CinemachineCamera>();
        vcam.Follow = player.transform;
        var lens = vcam.Lens; lens.OrthographicSize = 5f; vcam.Lens = lens;
        var pos = vcam.gameObject.AddComponent<CinemachinePositionComposer>();
        pos.CameraDistance = 10f;
        pos.TargetOffset = new Vector3(0f, 1.4f, 0f);
        pos.Damping = new Vector3(.5f, .35f, 0f);
        pos.Composition.DeadZone.Enabled = true;
        pos.Composition.DeadZone.Size = new Vector2(.06f, .12f);
        pos.Lookahead.Enabled = true;
        pos.Lookahead.Time = .3f;
        pos.Lookahead.Smoothing = 10f;
        pos.Lookahead.IgnoreY = true;
        vcam.gameObject.AddComponent<CinemachineConfiner2D>().BoundingShape2D = bounds;
        var listen = vcam.gameObject.AddComponent<CinemachineImpulseListener>();
        listen.Gain = 1f;

        var ct = cam.transform;
        if (d.theme == "denial")
            Ambient(ct, "Pollen", "soft", new Vector3(0f, 0f, 10f), new Vector3(22f, 10f, 1f), 5f, new Vector2(3f, 6f), new Vector2(.08f, .2f), new Color(1f, .96f, .75f, .7f), new Color(1f, .75f, .8f, .6f), V(-.6f, -.3f), V(.1f, .3f), 25);
        if (d.theme == "anger")
        {
            Ambient(ct, "Embers", "soft", new Vector3(0f, -4f, 10f), new Vector3(24f, 3f, 1f), 26f, new Vector2(2f, 5f), new Vector2(.08f, .24f), new Color(1f, .5f, .15f, 1f), new Color(1f, .8f, .3f, 1f), V(-1f, 1f), V(.4f, 2.8f), 25);
            Ambient(ct, "Haze", "soft", new Vector3(0f, -2f, 10f), new Vector3(28f, 4f, 1f), 1.4f, new Vector2(7f, 11f), new Vector2(6f, 10f), new Color(.9f, .25f, .15f, .13f), new Color(.6f, .1f, .12f, .13f), V(-.6f, 0f), V(.3f, .2f), 24);
        }
        if (d.theme == "bargain")
            Ambient(ct, "Fog", "soft", new Vector3(0f, -2.4f, 10f), new Vector3(30f, 2.5f, 1f), 2.2f, new Vector2(7f, 12f), new Vector2(5f, 9f), new Color(.85f, .82f, 1f, .2f), new Color(.7f, .66f, .95f, .16f), V(-.8f, 0f), V(-.2f, .05f), 24);
        if (d.theme == "sadness")
        {
            var rain = Ambient(ct, "Rain", "rain", new Vector3(2f, 7f, 10f), new Vector3(28f, 1f, 1f), 260f, new Vector2(.8f, 1f), new Vector2(.04f, .06f), new Color(.7f, .82f, 1f, .5f), new Color(.6f, .75f, 1f, .35f), V(-3f, -17f), V(-3f, -15f), 25);
            var rr = rain.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.Stretch;
            rr.velocityScale = .035f;
            rr.lengthScale = 2f;
        }
        PostFx(d.theme == "denial" ? .35f : .7f, d.theme == "denial" ? .18f : .32f, Color.white);
        return Finish(Order[number + 1]);
    }

    // ------------------------------------------------------------ cutscenes
    static SpriteRenderer Actor(string name, string sprite, string controller, Transform parent, Vector3 pos, bool faceLeft, int order)
    {
        var r = Pic("Characters/" + sprite, parent, pos, order);
        r.name = name;
        if (faceLeft) r.transform.localScale = new Vector3(-1f, 1f, 1f);
        r.gameObject.AddComponent<Animator>().runtimeAnimatorController = Load<RuntimeAnimatorController>("Assets/Animations/" + controller + ".controller");
        return r;
    }

    static Transform Spot(string name, float x, float y) { return Go(name, null, new Vector3(x, y)).transform; }
    static AudioClip Voice(string n) { return Load<AudioClip>("Assets/Audio/Voice/" + n + ".wav"); }

    static IntroCutscene Cutscene(Camera cam, string next, bool withTitle)
    {
        var ui = Put("CutsceneUI", null, Vector3.zero).transform;
        var cut = Go("Cutscene", null).AddComponent<IntroCutscene>();
        cut.cam = cam;
        cut.nextScene = next;
        cut.dialogue = ui.Find("Dialogue").GetComponent<CanvasGroup>();
        cut.speakerText = ui.Find("Dialogue/SpeakerTag/Speaker").GetComponent<TMP_Text>();
        cut.lineText = ui.Find("Dialogue/Line").GetComponent<TMP_Text>();
        cut.prompt = ui.Find("Dialogue/Prompt").GetComponent<CanvasGroup>();
        if (withTitle) cut.title = ui.Find("Title").GetComponent<CanvasGroup>();
        else ui.Find("Title").gameObject.SetActive(false);
        return cut;
    }

    static IntroCutscene.Beat Beat(string who, string line, Animator a, string trigger, Transform at, float zoom, string voice, params IntroCutscene.Cue[] cues)
    {
        return new IntroCutscene.Beat { speaker = who, line = line, animator = a, animTrigger = trigger, camTarget = at, zoom = zoom, voice = Voice(voice), cues = cues };
    }

    static IntroCutscene.Cue Move(float delay, Transform t, Vector3 to, float time) { return new IntroCutscene.Cue { delay = delay, target = t, moveTo = to, moveTime = time }; }
    static IntroCutscene.Cue Play(float delay, Animator a, string trigger) { return new IntroCutscene.Cue { delay = delay, animator = a, trigger = trigger }; }

    public static string Intro()
    {
        New("Intro");
        Put("Systems", null, Vector3.zero);
        var cam = MakeCamera(new Vector3(0f, 2.2f, -10f), 4.6f);
        Background(cam, "dusk", -3.2f, 30f, Color.white);
        Light("Global Light 2D", null, Vector3.zero, Light2D.LightType.Global, new Color(1f, .84f, .78f), .95f);
        PaintTiles("denial", new[] { S(-22, 34, 0) }, new int[0][]);
        var decor = Go("Decor", null).transform;
        foreach (var p in new (string, float, float)[] { ("tree_blossom", -6.4f, 1.15f), ("tree", -10f, 1.1f), ("bench", -3.6f, 1f), ("lamp", 4.2f, 1f), ("tree_blossom", 7.2f, 1.2f), ("bush", 5.7f, 1f), ("bush", -8.1f, 1f), ("tree", 11f, 1f) })
            Pic("Props/" + p.Item1, decor, new Vector3(p.Item2, 0f), -10, p.Item3);
        for (int i = -18; i < 30; i++) if (i % 3 != 0) Pic("Props/grass", decor, new Vector3(i * .75f, -.03f), 3, .9f);
        Light("Lamp Light", decor, new Vector3(4.6f, 2f), Light2D.LightType.Point, new Color(1f, .85f, .55f), .7f, 4.5f);
        Ambient(cam.transform, "Petals", "soft", new Vector3(0f, 2f, 10f), new Vector3(22f, 8f, 1f), 7f, new Vector2(4f, 7f), new Vector2(.1f, .2f), new Color(1f, .68f, .78f, .9f), new Color(1f, .9f, .8f, .8f), V(-.9f, -.8f), V(-.2f, -.3f), 25);

        Animator hero = Actor("Hero", "suit_kneel_0", "HeroActor", null, new Vector3(-1f, 0f), false, 10).GetComponent<Animator>(),
            lina = Actor("Lina", "lina_idle_0", "LinaActor", null, new Vector3(1f, 0f), true, 9).GetComponent<Animator>(),
            boss = Actor("Kidnapper", "boss_run_0", "BossActor", null, new Vector3(13f, 0f), true, 8).GetComponent<Animator>();
        hero.gameObject.AddComponent<StartState>().state = "Kneel";
        lina.gameObject.AddComponent<StartState>().state = "Idle";
        boss.gameObject.AddComponent<StartState>().state = "Run";
        Transform atHero = Spot("CamHero", -.6f, .65f), atLina = Spot("CamLina", .9f, .65f), atBoth = Spot("CamBoth", .6f, 1.1f), atWide = Spot("CamWide", 1.5f, 1.4f);

        var cut = Cutscene(cam, "SuitUp", true);
        cut.beats = new[]
        {
            Beat("HERO", "Lina, I know this is sudden, but... will you marry me?", null, "", atHero, 2.3f, "intro_1"),
            Beat("LINA", "I'm sorry. You're wonderful, but my answer is no.", lina, "Sad", atLina, 2.3f, "intro_2"),
            Beat("HERO", "No... I understand. I just wanted you to know how I feel.", hero, "Suit", atHero, 2.3f, "intro_3"),
            Beat("LINA", "Wait! Who are you? Put me down!", null, "", atBoth, 3f, "intro_4",
                Move(0f, boss.transform, new Vector3(2.1f, 0f), .9f), Play(.9f, boss, "Carry"), Play(.9f, lina, "Carried"), Move(.9f, lina.transform, new Vector3(1.4f, 2.1f), .25f)),
            Beat("HERO", "Lina! Hold on! I'm coming for you!", hero, "Run", atWide, 3.8f, "intro_5",
                new IntroCutscene.Cue { target = lina.transform, newParent = boss.transform },
                Move(.1f, boss.transform, new Vector3(15f, 0f), 2.2f), Move(.7f, hero.transform, new Vector3(13f, 0f), 2.6f)),
        };
        boss.gameObject.AddComponent<FaceMovement>();
        PostFx(.5f, .28f, new Color(1f, .95f, .92f));
        return Finish("Intro");
    }

    public static string SuitUp()
    {
        New("SuitUp");
        Put("Systems", null, Vector3.zero);
        var cam = MakeCamera(new Vector3(0f, 2f, -10f), 4.4f);
        var wall = Pic("Backgrounds/dojo_near", null, new Vector3(0f, -1.6f), -80, 1f, false, false);
        wall.color = new Color(.66f, .58f, .62f);
        wall.drawMode = SpriteDrawMode.Tiled;
        wall.size = new Vector2(40.96f, 10.24f);
        Light("Global Light 2D", null, Vector3.zero, Light2D.LightType.Global, new Color(.9f, .84f, .95f), .72f);
        PaintTiles("dojo", new[] { S(-20, 20, 0) }, new int[0][]);
        var decor = Go("Decor", null).transform;
        Pic("Props/armor_stand", decor, new Vector3(2.3f, 0f), -10, 1.1f);
        foreach (var x in new[] { -3.6f, 4.8f })
        {
            Pic("Props/lantern", decor, new Vector3(x, 0f), -10);
            Light("Lantern Light", decor, new Vector3(x + .24f, 1.65f), Light2D.LightType.Point, new Color(1f, .68f, .38f), .45f, 4f).gameObject.AddComponent<LightFlicker>().amount = .12f;
        }
        Light("Key Light", null, new Vector3(0f, 1.2f), Light2D.LightType.Point, new Color(1f, .95f, .85f), .18f, 4f);
        Ambient(cam.transform, "Dust", "soft", new Vector3(0f, 0f, 10f), new Vector3(18f, 8f, 1f), 5f, new Vector2(4f, 7f), new Vector2(.05f, .12f), new Color(1f, .9f, .7f, .5f), new Color(1f, .8f, .6f, .4f), V(-.2f, -.1f), V(.2f, .2f), 25);

        var hero = Actor("Hero", "suit_idle_0", "HeroActor", null, Vector3.zero, false, 10).GetComponent<Animator>();
        hero.gameObject.AddComponent<StartState>().state = "Suit";
        Transform wide = Spot("CamWide", .3f, 1f), mid = Spot("CamMid", .1f, .8f), close = Spot("CamClose", .1f, .75f);
        var cut = Cutscene(cam, "Level1_Denial", false);
        cut.beats = new[]
        {
            Beat("HERO", "She may have said no...", hero, "Suit", wide, 3f, "suitup_1"),
            Beat("HERO", "...but I will not leave her behind.", hero, "Black", mid, 2.6f, "suitup_2"),
            Beat("HERO", "Lina, stay strong.", hero, "Armor", mid, 2.3f, "suitup_3"),
            Beat("HERO", "I am coming.", hero, "Ninja", close, 1.9f, "suitup_4"),
        };
        for (int i = 1; i < 4; i++) cut.beats[i].burst = true;
        PostFx(.35f, .32f, Color.white);
        return Finish("SuitUp");
    }

    public static string Ending()
    {
        New("Ending");
        Put("Systems", null, Vector3.zero);
        var cam = MakeCamera(new Vector3(0f, 2.2f, -10f), 4.2f);
        Background(cam, "denial", -3.2f, 20f, Color.white);
        Light("Global Light 2D", null, Vector3.zero, Light2D.LightType.Global, new Color(1f, .97f, .92f), 1f);
        PaintTiles("denial", new[] { S(-20, 20, 0) }, new int[0][]);
        var decor = Go("Decor", null).transform;
        foreach (var p in new (string, float)[] { ("tree_blossom", -5.2f), ("tree_blossom", 5f), ("house_a", -8.4f), ("bush", 3.4f), ("bush", -3.3f), ("house_b", 8.6f) })
            Pic("Props/" + p.Item1, decor, new Vector3(p.Item2, 0f), -10, 1.15f);
        for (int i = -14; i < 15; i++) if (i % 3 != 0) Pic("Props/grass", decor, new Vector3(i * .75f, -.03f), 3, .9f);
        Actor("Hero", "ninja_idle_0", "HeroActor", null, new Vector3(-.8f, 0f), false, 10).gameObject.AddComponent<StartState>().state = "Ninja";
        Actor("Lina", "lina_idle_0", "LinaActor", null, new Vector3(.8f, 0f), true, 9).gameObject.AddComponent<StartState>().state = "Idle";
        Ambient(cam.transform, "Petals", "soft", new Vector3(0f, 2f, 10f), new Vector3(20f, 8f, 1f), 12f, new Vector2(4f, 7f), new Vector2(.1f, .22f), new Color(1f, .6f, .72f, .95f), new Color(1f, .9f, .8f, .85f), V(-.9f, -.9f), V(-.2f, -.3f), 25);
        Put("EndingUI", null, Vector3.zero).GetComponent<EndingScreen>().heartsAt = Spot("HeartsAt", 0f, 1.6f);
        PostFx(.45f, .2f, Color.white);
        return Finish("Ending");
    }

    static string Finish(string name)
    {
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + name + ".unity");
        return name + ": " + scene.rootCount + " roots";
    }

    public static string All()
    {
        var log = new List<string> { Intro(), SuitUp(), Level(1), Level(2), Level(3), Level(4), Ending() };
        EditorBuildSettings.scenes = Order.Select(n => new EditorBuildSettingsScene("Assets/Scenes/" + n + ".unity", true)).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Intro.unity");
        return string.Join(" | ", log);
    }
}
