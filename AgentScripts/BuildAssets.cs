// Builds project settings, import settings, animations, tiles and prefabs for Heartbreak Run.
// Run from the project root with the Editor open:
//   unity command script run --file AgentScripts/BuildAssets.cs --entry BuildAssets.Settings
//   unity command script run --file AgentScripts/BuildAssets.cs --entry BuildAssets.All
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class BuildAssets
{
    const string Art = "Assets/Sprites/", Pre = "Assets/Prefabs/", Anim = "Assets/Animations/", Cfg = "Assets/Settings/";
    static readonly Color Ink = new Color32(0x1B, 0x1B, 0x2F, 255), Cream = new Color32(0xFF, 0xF4, 0xE0, 255), Gold = new Color32(0xFF, 0xC8, 0x57, 255),
        Red = new Color32(0xE5, 0x38, 0x3B, 255), Cyan = new Color32(0x2E, 0xC4, 0xF0, 255);

    // ------------------------------------------------------------ project settings
    public static string Settings()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tm.FindProperty("tags");
        foreach (var tag in new[] { "Enemy", "Hazard" })
            if (!UnityEditorInternal.InternalEditorUtility.tags.Contains(tag))
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        tm.FindProperty("layers").GetArrayElementAtIndex(6).stringValue = "Ground";
        tm.FindProperty("layers").GetArrayElementAtIndex(7).stringValue = "Player";
        tm.ApplyModifiedPropertiesWithoutUndo();

        var im = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset")[0]);
        var axes = im.FindProperty("m_Axes");
        for (int i = 0; i < axes.arraySize; i++)
        {
            var a = axes.GetArrayElementAtIndex(i);
            if (a.FindPropertyRelative("m_Name").stringValue != "Fire1" || a.FindPropertyRelative("positiveButton").stringValue.StartsWith("joystick")) continue;
            a.FindPropertyRelative("positiveButton").stringValue = "x";
            a.FindPropertyRelative("altPositiveButton").stringValue = "";
            break;
        }
        im.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory(Cfg);
        var rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(Cfg + "Renderer2D.asset");
        if (!rendererData)
        {
            rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
            var rd = new SerializedObject(rendererData);
            rd.FindProperty("m_PostProcessData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            rd.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(rendererData, Cfg + "Renderer2D.asset");
            ResourceReloader.ReloadAllNullIn(rendererData, "Packages/com.unity.render-pipelines.universal");
        }
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Cfg + "URP2D.asset");
        if (!urp)
        {
            urp = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(urp, Cfg + "URP2D.asset");
        }
        GraphicsSettings.defaultRenderPipeline = urp;
        int level = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; }
        QualitySettings.SetQualityLevel(level, false);

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;

        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) TMP_PackageResourceImporter.ImportResources(true, false, false);
        AssetDatabase.SaveAssets();
        return "pipeline=" + GraphicsSettings.currentRenderPipeline + " tags=" + string.Join(",", UnityEditorInternal.InternalEditorUtility.tags);
    }

    public static string All()
    {
        foreach (var d in new[] { Pre, Anim, Cfg, "Assets/Tilemaps/" }) Directory.CreateDirectory(d);
        Import();
        Font();
        ArabicFont();
        Tiles();
        Animations();
        Prefabs();
        AssetDatabase.SaveAssets();
        return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }).Length + " prefabs";
    }

    // ------------------------------------------------------------ sprites
    static readonly Dictionary<string, float> Feet = new Dictionary<string, float>
    {
        ["spikes"] = 3 / 64f, ["gate_closed"] = 6 / 256f, ["gate_open"] = 6 / 256f, ["barrel"] = 5 / 96f, ["flame"] = 16 / 80f, ["lantern"] = 4 / 320f,
        ["lamp"] = 4 / 320f, ["tree"] = 4 / 288f, ["tree_blossom"] = 4 / 288f, ["tree_dead"] = 10 / 272f, ["bush"] = 4 / 72f, ["grass"] = 3 / 48f,
        ["house_a"] = 4 / 224f, ["house_b"] = 4 / 224f, ["pillar"] = 4 / 320f, ["pillar_broken"] = 4 / 200f, ["bench"] = 5 / 80f, ["armor_stand"] = 5 / 192f, ["car"] = 10 / 264f, ["car_full"] = 10 / 264f, ["bar_counter"] = 4 / 96f, ["sign"] = 5 / 104f,
    };

    public static void Import()
    {
        AssetDatabase.Refresh();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(path);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                s.spritePixelsPerUnit = 128;
                s.spriteMeshType = SpriteMeshType.Tight;
                s.spriteAlignment = (int)SpriteAlignment.Center;
                s.spriteBorder = Vector4.zero;
                if (path.Contains("/Characters/")) Pivot(s, 16f / (name.StartsWith("boss") || name.StartsWith("ninja_draw") ? 384 : 256));
                else if (path.Contains("/Props/"))
                {
                    float f;
                    if (Feet.TryGetValue(name, out f)) Pivot(s, f);
                    if (name == "square") s.spritePixelsPerUnit = 16;
                }
                else if (path.Contains("/Tiles/")) { s.spriteMeshType = SpriteMeshType.FullRect; ti.textureCompression = TextureImporterCompression.Uncompressed; }
                else if (path.Contains("/Backgrounds/"))
                {
                    s.spriteMeshType = SpriteMeshType.FullRect;
                    s.spritePixelsPerUnit = name.EndsWith("_sky") ? 50 : 100;
                    if (!name.EndsWith("_sky")) { ti.wrapMode = TextureWrapMode.Repeat; s.wrapMode = TextureWrapMode.Repeat; Pivot(s, 0f); }
                }
                else if (path.Contains("/UI/"))
                {
                    s.spriteMeshType = SpriteMeshType.FullRect;
                    s.spritePixelsPerUnit = 100;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    if (name == "panel" || name == "button") s.spriteBorder = Vector4.one * 32;
                    if (name == "pill") s.spriteBorder = Vector4.one * 31;
                }
                ti.SetTextureSettings(s);
                ti.SaveAndReimport();
            }
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio", "Assets/Audio/Music" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ai = (AudioImporter)AssetImporter.GetAtPath(path);
                var st = ai.defaultSampleSettings;
                bool music = path.Contains("ninja_action_loop") || path.Contains("/Music/");
                st.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                st.compressionFormat = AudioCompressionFormat.Vorbis;
                st.quality = .6f;
                st.preloadAudioData = !music;
                ai.defaultSampleSettings = st;
                ai.SaveAndReimport();
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
    }

    static void Pivot(TextureImporterSettings s, float y) { s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = new Vector2(.5f, y); }
    public static Sprite Spr(string p) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + p + ".png"); if (!s) throw new System.Exception("missing sprite " + p); return s; }
    static T Load<T>(string p) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(p); if (!a) throw new System.Exception("missing " + p); return a; }

    static T Asset<T>(T obj, string path) where T : Object
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(obj, path);
        return obj;
    }

    // ------------------------------------------------------------ font
    public static void Font()
    {
        const string path = "Assets/Fonts/LilitaOne SDF.asset";
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path)) return;
        var fa = TMP_FontAsset.CreateFontAsset(Load<Font>("Assets/Fonts/LilitaOne-Regular.ttf"), 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        fa.name = "LilitaOne SDF";
        AssetDatabase.CreateAsset(fa, path);
        fa.material.name = "LilitaOne SDF Material";
        fa.atlasTexture.name = "LilitaOne SDF Atlas";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        string missing;
        fa.TryAddCharacters(new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()), out missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        var outline = new Material(fa.material) { name = "LilitaOne Outline" };
        outline.EnableKeyword("OUTLINE_ON");
        outline.SetColor("_OutlineColor", Ink);
        outline.SetFloat("_OutlineWidth", .22f);
        outline.SetFloat("_FaceDilate", .18f);
        AssetDatabase.CreateAsset(outline, "Assets/Fonts/LilitaOne Outline.mat");
        EditorUtility.SetDirty(fa);
    }

    /// <summary>Letters for the Tunisian text. LilitaOne falls back to this font for everything it does not have.</summary>
    public static void ArabicFont()
    {
        const string path = "Assets/Fonts/Lalezar SDF.asset";
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path)) return;
        var fa = TMP_FontAsset.CreateFontAsset(Load<Font>("Assets/Fonts/Lalezar-Regular.ttf"), 80, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 1024, AtlasPopulationMode.Dynamic, false);
        fa.name = "Lalezar SDF";
        var face = fa.faceInfo; face.scale = 1.25f; fa.faceInfo = face; // Lalezar letters are small next to LilitaOne
        AssetDatabase.CreateAsset(fa, path);
        fa.material.name = "Lalezar SDF Material";
        fa.atlasTexture.name = "Lalezar SDF Atlas";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        // Plain letters and punctuation, then the joined forms Loc.Shape uses. The font has no separate glyphs for the isolated forms.
        var codes = Enumerable.Range(0x621, 0x1A).Concat(Enumerable.Range(0x641, 0xA)).Concat(new[] { 0x60C, 0x61B, 0x61F, 0x67E, 0x6A4, 0xFB57, 0xFB58, 0xFB59, 0xFB6B, 0xFB6C, 0xFB6D }).Concat(Enumerable.Range(0xFE80, 0x7D));
        string missing;
        fa.TryAddCharacters(new string(codes.Select(i => (char)i).ToArray()), out missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(fa);
        FontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { fa };
        EditorUtility.SetDirty(FontAsset);
        Debug.Log("Lalezar SDF: " + fa.characterTable.Count + " characters");
    }

    static TMP_FontAsset FontAsset { get { return Load<TMP_FontAsset>("Assets/Fonts/LilitaOne SDF.asset"); } }
    static Material Outline { get { return Load<Material>("Assets/Fonts/LilitaOne Outline.mat"); } }

    // ------------------------------------------------------------ tiles
    static void Tiles()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Sprites/Tiles" }))
        {
            string src = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(src), dst = "Assets/Tilemaps/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(dst);
            if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, dst); }
            tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(src);
            tile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(tile);
        }
    }

    // ------------------------------------------------------------ animation
    static AnimationClip Clip(string name, string frames, int count, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = fps };
        var keys = Enumerable.Range(0, count + 1).Select(i => new ObjectReferenceKeyframe { time = i / fps, value = Spr("Characters/" + frames + "_" + Mathf.Min(i, count - 1)) }).ToArray();
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var set = AnimationUtility.GetAnimationClipSettings(clip);
        set.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, set);
        return Asset(clip, Anim + name + ".anim");
    }

    static AnimatorStateTransition Link(AnimatorState a, AnimatorState b) { var t = a.AddTransition(b); t.hasExitTime = false; t.duration = 0f; return t; }
    static void After(AnimatorState a, AnimatorState b) { var t = a.AddTransition(b); t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f; }

    static void Any(AnimatorController c, AnimatorState to, string trigger)
    {
        c.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        var t = c.layers[0].stateMachine.AddAnyStateTransition(to);
        t.hasExitTime = false; t.duration = 0f;
        t.AddCondition(AnimatorConditionMode.If, 0, trigger);
    }

    static AnimatorState State(AnimatorController c, string name, Motion m) { var s = c.layers[0].stateMachine.AddState(name); s.motion = m; return s; }
    static AnimatorController Controller(string name) { AssetDatabase.DeleteAsset(Anim + name + ".controller"); return AnimatorController.CreateAnimatorControllerAtPath(Anim + name + ".controller"); }

    static void Animations()
    {
        var c = Controller("Player");
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        c.AddParameter("VSpeed", AnimatorControllerParameterType.Float);
        c.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        var ninjaIdle = Clip("Ninja_Idle", "ninja_idle", 4, 5, true);
        AnimatorState idle = State(c, "Idle", ninjaIdle), run = State(c, "Run", Clip("Ninja_Run", "ninja_run", 8, 14, true)),
            jump = State(c, "Jump", Clip("Ninja_Jump", "ninja_jump", 1, 10, true)), fall = State(c, "Fall", Clip("Ninja_Fall", "ninja_fall", 1, 10, true)),
            thr = State(c, "Throw", Clip("Ninja_Throw", "ninja_throw", 4, 16, false)), hurt = State(c, "Hurt", Clip("Ninja_Hurt", "ninja_hurt", 1, 3, false));
        Link(idle, run).AddCondition(AnimatorConditionMode.Greater, .1f, "Speed");
        Link(run, idle).AddCondition(AnimatorConditionMode.Less, .1f, "Speed");
        foreach (var s in new[] { idle, run }) Link(s, jump).AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        foreach (var s in new[] { jump, fall }) Link(s, idle).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        Link(jump, fall).AddCondition(AnimatorConditionMode.Less, 0f, "VSpeed");
        Link(fall, jump).AddCondition(AnimatorConditionMode.Greater, .1f, "VSpeed");
        Any(c, thr, "Throw"); Any(c, hurt, "Hurt");
        After(thr, idle); After(hurt, idle);

        State(Controller("Guard"), "Walk", Clip("Guard_Walk", "guard_walk", 6, 9, true));

        c = Controller("Boss");
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        AnimationClip bossIdle = Clip("Boss_Idle", "boss_idle", 4, 5, true), bossRun = Clip("Boss_Run", "boss_run", 8, 11, true);
        idle = State(c, "Idle", bossIdle); run = State(c, "Run", bossRun);
        thr = State(c, "Throw", Clip("Boss_Throw", "boss_throw", 3, 5, false)); hurt = State(c, "Hurt", Clip("Boss_Hurt", "boss_hurt", 1, 1, false));
        Link(idle, run).AddCondition(AnimatorConditionMode.Greater, .1f, "Speed");
        Link(run, idle).AddCondition(AnimatorConditionMode.Less, .1f, "Speed");
        Any(c, thr, "Throw"); Any(c, hurt, "Hurt");
        After(thr, idle);

        // Cutscene actors: every state is reached by a trigger of the same name.
        Actor("HeroActor", ("Kneel", Clip("Suit_Kneel", "suit_kneel", 2, 2, true)), ("Suit", Clip("Suit_Idle", "suit_idle", 4, 5, true)), ("Run", Clip("Suit_Run", "suit_run", 8, 13, true)),
            ("Black", Clip("Black_Idle", "black_idle", 4, 5, true)), ("Armor", Clip("Armor_Idle", "armor_idle", 4, 5, true)), ("Ninja", ninjaIdle),
            ("Tear", Clip("Suit_Tear", "suit_tear", 3, 9, false)), ("Brace", Clip("Black_Brace", "black_brace", 2, 8, true)), ("Fist", Clip("Armor_Fist", "armor_fist", 3, 8, false)),
            ("Draw", Clip("Ninja_Draw", "ninja_draw", 5, 11, false)), ("Dash", Load<AnimationClip>(Anim + "Ninja_Run.anim")), ("Unmask", Clip("Ninja_Unmask", "ninja_unmask", 4, 3.5f, false)),
            ("Bare", Clip("Bare_Idle", "bare_idle", 4, 5, true)), ("BareSad", Clip("Bare_Sad", "bare_sad", 4, 5, true)), ("BareAngry", Clip("Bare_Angry", "bare_angry", 4, 5, true)),
            ("BareThrow", Clip("Bare_Throw", "bare_throw", 2, 4, false)), ("Glass", Clip("Bare_Glass", "bare_glass", 4, 4, true)), ("Sip", Clip("Bare_Sip", "bare_sip", 4, 3, false)),
            ("Toast", Clip("Bare_Toast", "bare_toast", 3, 7, false)), ("Laugh", Clip("Bare_Laugh", "bare_laugh", 4, 11, true)));
        // Carried overhead: the clip lays her on her back, the other clips fall back to upright.
        var carried = Clip("Lina_Carried", "lina_carried", 2, 6, true);
        AnimationUtility.SetEditorCurve(carried, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"), AnimationCurve.Constant(0f, 2f / 6f, -80f));
        // She drops onto her back: same trick, over half a second.
        var drop = Clip("Lina_Fall", "lina_fall", 2, 4, false);
        AnimationUtility.SetEditorCurve(drop, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"), new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(.12f, 8f, 0f, 0f), new Keyframe(.5f, -88f, -420f, 0f)));
        Actor("LinaActor", ("Fall", drop), ("Idle", Clip("Lina_Idle", "lina_idle", 4, 5, true)), ("Sad", Clip("Lina_Sad", "lina_sad", 4, 5, true)), ("Carried", carried), ("Walk", Clip("Lina_Walk", "lina_walk", 6, 8, true)));
        Actor("BossActor", ("Run", bossRun), ("Idle", bossIdle), ("Carry", Clip("Boss_Carry", "boss_carry", 8, 11, true)),
            ("Glass", Clip("Boss_Glass", "boss_glass", 4, 4, true)), ("Sip", Clip("Boss_Sip", "boss_sip", 4, 3, false)), ("Toast", Clip("Boss_Toast", "boss_toast", 3, 7, false)), ("Laugh", Clip("Boss_Laugh", "boss_laugh", 4, 9, true)));
    }

    static void Actor(string name, params (string, AnimationClip)[] states)
    {
        var c = Controller(name);
        foreach (var s in states) Any(c, State(c, s.Item1, s.Item2), s.Item1);
    }

    // ------------------------------------------------------------ prefabs
    public static GameObject Go(string name, Transform parent = null, Vector3 pos = default(Vector3))
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g;
    }

    public static SpriteRenderer Sprite(string name, string sprite, Transform parent, Vector3 pos, int order)
    {
        var r = Go(name, parent, pos).AddComponent<SpriteRenderer>();
        r.sprite = Spr(sprite);
        r.sharedMaterial = Lit;
        r.sortingOrder = order;
        return r;
    }

    public static Material Lit { get { return Load<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat"); } }

    public static SpriteRenderer Animated(string sprite, string controller, Transform parent, int order)
    {
        var r = Sprite("Visual", sprite, parent, Vector3.zero, order);
        r.gameObject.AddComponent<Animator>().runtimeAnimatorController = Load<RuntimeAnimatorController>(Anim + controller + ".controller");
        return r;
    }

    public static Light2D PointLight(Transform parent, Vector3 pos, Color color, float radius, float intensity)
    {
        var l = Go("Light", parent, pos).AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color; l.intensity = intensity;
        l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * .2f;
        l.falloffIntensity = .6f;
        l.targetSortingLayers = SortingLayer.layers.Select(s => s.id).ToArray();
        return l;
    }

    static GameObject Save(GameObject g, string name) { var p = PrefabUtility.SaveAsPrefabAsset(g, Pre + name + ".prefab"); Object.DestroyImmediate(g); return p; }
    static Rigidbody2D Kinematic(GameObject g) { var rb = g.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; return rb; }

    static BoxCollider2D Box(GameObject g, Vector2 size, Vector2 offset, bool trigger = false)
    {
        var b = g.AddComponent<BoxCollider2D>();
        b.size = size; b.offset = offset; b.isTrigger = trigger;
        return b;
    }

    static void Prefabs()
    {
        // thrown things
        var g = Go("Shuriken");
        Sprite("Visual", "Props/shuriken", g.transform, Vector3.zero, 11);
        Kinematic(g);
        var cc = g.AddComponent<CircleCollider2D>(); cc.radius = .2f; cc.isTrigger = true;
        g.AddComponent<Shuriken>();
        var shuriken = Save(g, "Shuriken");

        g = Go("Knife");
        Sprite("Visual", "Props/knife", g.transform, Vector3.zero, 11).transform.localScale = Vector3.one * 1.5f;
        Kinematic(g);
        Box(g, new Vector2(.6f, .16f), Vector2.zero, true);
        g.AddComponent<Knife>();
        var knife = Save(g, "Knife");

        // pickups
        GameObject ammo = null;
        foreach (var k in new[] { Pickup.Kind.Heart, Pickup.Kind.Ammo, Pickup.Kind.Key })
        {
            g = Go(k.ToString());
            var v = Sprite("Visual", "Props/" + k.ToString().ToLower(), g.transform, Vector3.zero, 8);
            cc = g.AddComponent<CircleCollider2D>(); cc.radius = .42f; cc.isTrigger = true;
            var p = g.AddComponent<Pickup>(); p.kind = k; p.visual = v.transform;
            var saved = Save(g, "Pickup_" + k);
            if (k == Pickup.Kind.Ammo) ammo = saved;
        }

        // hazards
        g = Sprite("Spikes", "Props/spikes", null, Vector3.zero, 4).gameObject;
        g.tag = "Hazard";
        Box(g, new Vector2(.95f, .32f), new Vector2(0f, .16f));
        Save(g, "Spikes");

        g = Sprite("FireBarrel", "Props/barrel", null, Vector3.zero, 5).gameObject;
        g.tag = "Hazard";
        Box(g, new Vector2(.5f, .62f), new Vector2(0f, .31f));
        var flame = Sprite("Flame", "Props/flame", g.transform, new Vector3(0f, .62f), 6);
        flame.sharedMaterial = Load<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        var fl = PointLight(g.transform, new Vector3(0f, .9f), new Color(1f, .55f, .2f), 4.5f, 1.1f);
        fl.gameObject.AddComponent<LightFlicker>().flame = flame.transform;
        Save(g, "FireBarrel");

        // player
        var slick = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Cfg + "Slick.physicsMaterial2D");
        if (!slick) slick = Asset(new PhysicsMaterial2D { friction = 0f, bounciness = 0f }, Cfg + "Slick.physicsMaterial2D");
        g = Go("Player");
        g.tag = "Player";
        g.layer = 7;
        var rb = g.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true; rb.gravityScale = 3f; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var cap = g.AddComponent<CapsuleCollider2D>(); cap.size = new Vector2(.66f, 1.3f); cap.offset = new Vector2(0f, .65f); cap.sharedMaterial = slick;
        var vis = Animated("Characters/ninja_idle_0", "Player", g.transform, 10);
        var pc = g.AddComponent<PlayerController>();
        pc.visual = vis.transform;
        pc.groundCheck = Go("GroundCheck", g.transform, new Vector3(0f, .05f)).transform;
        pc.firePoint = Go("FirePoint", g.transform, new Vector3(.5f, .62f)).transform;
        pc.groundMask = 1 << 6;
        pc.shurikenPrefab = shuriken;
        g.AddComponent<PlayerHealth>().sprite = vis;
        Save(g, "Player");

        // guard
        g = Go("Guard");
        var body = Go("Body", g.transform);
        body.tag = "Enemy";
        Kinematic(body);
        Box(body, new Vector2(.7f, 1.25f), new Vector2(0f, .63f));
        Animated("Characters/guard_walk_0", "Guard", body.transform, 9);
        var ep = body.AddComponent<EnemyPatrol>();
        ep.left = Go("PatrolLeft", g.transform, Vector3.left * 3f).transform;
        ep.right = Go("PatrolRight", g.transform, Vector3.right * 3f).transform;
        Save(g, "Guard");

        // boss
        g = Go("Kidnapper");
        body = Go("Body", g.transform);
        body.tag = "Enemy";
        Kinematic(body);
        Box(body, new Vector2(.9f, 1.75f), new Vector2(0f, .88f));
        var boss = body.AddComponent<Boss>();
        boss.sprite = Animated("Characters/boss_idle_0", "Boss", body.transform, 9);
        boss.firePoint = Go("FirePoint", body.transform, new Vector3(.8f, .75f)).transform;
        boss.left = Go("PatrolLeft", g.transform, Vector3.left * 7f).transform;
        boss.right = Go("PatrolRight", g.transform, Vector3.right * 7f).transform;
        boss.ammoSpawn = Go("AmmoSpawn", g.transform, new Vector3(0f, 1f)).transform;
        boss.knifePrefab = knife;
        boss.ammoPrefab = ammo;
        Save(g, "Kidnapper");

        // gate
        g = Go("Gate");
        Box(g, new Vector2(.9f, 1.6f), new Vector2(0f, .8f), true);
        var goal = g.AddComponent<LevelGoal>();
        goal.lockedVisual = Sprite("Locked", "Props/gate_closed", g.transform, Vector3.zero, 2).gameObject;
        goal.openVisual = Sprite("Open", "Props/gate_open", g.transform, Vector3.zero, 2).gameObject;
        goal.openVisual.SetActive(false);
        PointLight(goal.openVisual.transform, new Vector3(0f, .9f), Gold, 3f, .7f);
        Save(g, "Gate");

        // getaway car, used by the intro
        g = Go("Car");
        var car = g.AddComponent<Car>();
        car.body = Go("Body", g.transform).transform;
        Sprite("Empty", "Props/car", car.body, Vector3.zero, 5);
        Sprite("Full", "Props/car_full", car.body, Vector3.zero, 6).gameObject.SetActive(false);
        car.wheelRadius = .37f;
        car.wheels = new[] { -1.245f, 1.245f }.Select(x => Sprite("Wheel", "Props/wheel", g.transform, new Vector3(x, .37f), 7).transform).ToArray();
        foreach (var w in car.wheels) w.localScale = Vector3.one * 1.05f;
        var beam = PointLight(car.body, new Vector3(2f, .85f), new Color(1f, .93f, .7f), 7f, 1.3f);
        beam.transform.localEulerAngles = new Vector3(0f, 0f, -97f);
        beam.pointLightInnerAngle = 18f; beam.pointLightOuterAngle = 46f;
        Save(g, "Car");

        // floating text
        g = Go("FloatingText");
        var t3 = g.AddComponent<TextMeshPro>();
        t3.font = FontAsset; t3.fontSharedMaterial = Outline; t3.fontSize = 5f; t3.alignment = TextAlignmentOptions.Center; t3.text = "+10";
        t3.textWrappingMode = TextWrappingModes.NoWrap;
        t3.rectTransform.sizeDelta = new Vector2(8f, 1f);
        t3.sortingOrder = 60;
        g.AddComponent<FloatingText>().label = t3;
        var floating = Save(g, "FloatingText").GetComponent<FloatingText>();

        SystemsPrefab(floating);
        HudPrefab();
        CutsceneUiPrefab();
        EndingUiPrefab();
    }

    public static Material Particles(string texture)
    {
        string path = Cfg + "Particle_" + texture + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(m, path); }
        m.mainTexture = Load<Texture2D>(Art + "Props/" + texture + ".png");
        return m;
    }

    /// <summary>World-space particle system with the shared look: shrinks to nothing, never loops an emission by default.</summary>
    public static ParticleSystem System(string name, Transform parent, string texture, int order)
    {
        var ps = Go(name, parent).AddComponent<ParticleSystem>();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;
        main.maxParticles = 600;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .15f;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Particles(texture);
        r.sortingOrder = order;
        return ps;
    }

    static void SystemsPrefab(FloatingText floating)
    {
        var g = Go("Systems");
        var gm = g.AddComponent<GameManager>();
        g.AddComponent<AudioService>();
        var fx = g.AddComponent<Fx>();
        fx.textPrefab = floating;
        fx.burst = System("Burst", g.transform, "soft", 40);
        var m = fx.burst.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .75f); m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5.5f);
        m.startSize = new ParticleSystem.MinMaxCurve(.18f, .42f); m.gravityModifier = 1f;
        fx.dust = System("Dust", g.transform, "soft", 12);
        m = fx.dust.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .45f); m.startSpeed = new ParticleSystem.MinMaxCurve(.4f, 1.4f);
        m.startSize = new ParticleSystem.MinMaxCurve(.2f, .4f); m.startColor = new Color(Cream.r, Cream.g, Cream.b, .6f);
        fx.impulse = g.AddComponent<CinemachineImpulseSource>();
        fx.impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        fx.impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        fx.impulse.ImpulseDefinition.ImpulseDuration = .2f;
        fx.impulse.DefaultVelocity = new Vector3(.12f, -.35f, 0f);

        var canvas = Canvas("Fader", g.transform, 1000);
        var img = Img("Overlay", canvas.transform, null, Ink);
        Stretch(img.rectTransform);
        img.raycastTarget = true;
        gm.fader = canvas.gameObject.AddComponent<SceneFader>();
        gm.fader.overlay = img.gameObject.AddComponent<CanvasGroup>();
        Save(g, "Systems");
    }

    // ------------------------------------------------------------ UI
    static Canvas Canvas(string name, Transform parent, int order)
    {
        var g = Go(name, parent);
        var c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        if (parent && parent.GetComponentInParent<Canvas>())
        {
            // A nested canvas is not sized by the screen: it has to fill its parent, and it inherits the scaler.
            c.overrideSorting = true;
            Stretch((RectTransform)g.transform);
            g.AddComponent<GraphicRaycaster>();
            return c;
        }
        var s = g.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = .5f;
        g.AddComponent<GraphicRaycaster>();
        return c;
    }

    static RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    static Image Img(string name, Transform parent, string sprite, Color color)
    {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        var i = g.AddComponent<Image>();
        if (sprite != null) { i.sprite = Spr(sprite); if (i.sprite.border != Vector4.zero) i.type = Image.Type.Sliced; }
        i.color = color;
        i.raycastTarget = false;
        return i;
    }

    static TextMeshProUGUI Txt(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, bool outline = true)
    {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        var t = g.AddComponent<TextMeshProUGUI>();
        t.font = FontAsset;
        if (outline) t.fontSharedMaterial = Outline;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static Button Btn(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var i = Img(name, parent, "UI/button", Color.white);
        Place(i.rectTransform, anchor, pos, size);
        i.raycastTarget = true;
        var b = i.gameObject.AddComponent<Button>();
        var c = b.colors; c.highlightedColor = c.selectedColor = new Color(1f, .9f, .75f); c.pressedColor = new Color(.8f, .7f, .7f); b.colors = c;
        UnityEventTools.AddPersistentListener(b.onClick, action);
        if (label != null) Stretch(Txt("Label", i.transform, label, 46, Cream, TextAlignmentOptions.Center).rectTransform);
        return b;
    }

    static void Events(Transform parent)
    {
        var es = Go("EventSystem", parent);
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), TC = new Vector2(.5f, 1), BL = new Vector2(0, 0), BR = new Vector2(1, 0), BC = new Vector2(.5f, 0), C = new Vector2(.5f, .5f);

    static void HudPrefab()
    {
        var canvas = Canvas("HUD", null, 10);
        var root = canvas.transform;
        var hud = canvas.gameObject.AddComponent<Hud>();
        hud.heartFull = Spr("Props/heart");
        hud.heartEmpty = Spr("Props/heart_empty");

        var p = Img("Health", root, "UI/panel", Color.white);
        Place(p.rectTransform, TL, new Vector2(30, -30), new Vector2(264, 96));
        hud.hearts = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            hud.hearts[i] = Img("Heart" + (i + 1), p.transform, "Props/heart", Color.white);
            Place(hud.hearts[i].rectTransform, C, new Vector2((i - 1) * 76, 0), new Vector2(72, 72));
        }

        p = Img("Ammo", root, "UI/panel", Color.white);
        Place(p.rectTransform, TL, new Vector2(310, -30), new Vector2(200, 96));
        Place(Img("Icon", p.transform, "Props/shuriken", Color.white).rectTransform, C, new Vector2(-52, 0), new Vector2(68, 68));
        hud.ammo = Txt("Count", p.transform, "x8", 50, Cream, TextAlignmentOptions.Center, false);
        Place(hud.ammo.rectTransform, C, new Vector2(38, 0), new Vector2(100, 70));

        p = Img("Keys", root, "UI/panel", Color.white);
        Place(p.rectTransform, TL, new Vector2(526, -30), new Vector2(200, 96));
        Place(Img("Icon", p.transform, "Props/key", Color.white).rectTransform, C, new Vector2(-54, 0), new Vector2(58, 71));
        hud.keys = Txt("Count", p.transform, "0/3", 50, Gold, TextAlignmentOptions.Center, false);
        Place(hud.keys.rectTransform, C, new Vector2(34, 0), new Vector2(110, 70));
        hud.keysGroup = p.gameObject;

        p = Img("Score", root, "UI/panel", Color.white);
        Place(p.rectTransform, TR, new Vector2(-142, -30), new Vector2(310, 96));
        var label = Txt("Label", p.transform, "SCORE", 28, Gold, TextAlignmentOptions.Left, false);
        Place(label.rectTransform, C, new Vector2(-72, 0), new Vector2(110, 60));
        hud.score = Txt("Value", p.transform, "00000", 50, Cream, TextAlignmentOptions.Right, false);
        Place(hud.score.rectTransform, C, new Vector2(52, 0), new Vector2(160, 70));

        hud.objective = Txt("Objective", root, "Reach the gate", 34, Cream, TextAlignmentOptions.Left);
        Place(hud.objective.rectTransform, TL, new Vector2(42, -136), new Vector2(900, 50));

        p = Img("BossHealth", root, "UI/panel", Color.white);
        Place(p.rectTransform, TC, new Vector2(0, -150), new Vector2(760, 84));
        var back = Img("Back", p.transform, "Props/square", new Color(.25f, .2f, .35f));
        Place(back.rectTransform, C, new Vector2(120, 0), new Vector2(460, 34));
        hud.bossFill = Img("Fill", back.transform, "Props/square", Red);
        Stretch(hud.bossFill.rectTransform);
        hud.bossFill.type = Image.Type.Filled; hud.bossFill.fillMethod = Image.FillMethod.Horizontal; hud.bossFill.fillAmount = 1f;
        label = Txt("Name", p.transform, "KIDNAPPER", 34, Cream, TextAlignmentOptions.Center, false);
        Place(label.rectTransform, C, new Vector2(-242, 0), new Vector2(230, 60));
        hud.bossGroup = p.gameObject;

        var banner = new GameObject("Banner", typeof(RectTransform));
        banner.transform.SetParent(root, false);
        Place((RectTransform)banner.transform, C, new Vector2(0, 190), new Vector2(1600, 260));
        hud.banner = banner.AddComponent<CanvasGroup>();
        hud.banner.blocksRaycasts = false;
        hud.bannerTitle = Txt("Title", banner.transform, "LEVEL", 120, Gold, TextAlignmentOptions.Center);
        Place(hud.bannerTitle.rectTransform, C, new Vector2(0, 50), new Vector2(1600, 150));
        hud.bannerBody = Txt("Body", banner.transform, "", 46, Cream, TextAlignmentOptions.Center);
        Place(hud.bannerBody.rectTransform, C, new Vector2(0, -50), new Vector2(1600, 70));

        // touch controls
        var mob = Canvas("MobileControls", root, 11);
        var holder = new GameObject("Buttons", typeof(RectTransform));
        holder.transform.SetParent(mob.transform, false);
        Stretch((RectTransform)holder.transform);
        mob.gameObject.AddComponent<MobileControls>().buttons = holder;
        Touch(holder.transform, MobileButton.Action.Left, BL, new Vector2(50, 50));
        Touch(holder.transform, MobileButton.Action.Right, BL, new Vector2(260, 50));
        Touch(holder.transform, MobileButton.Action.Throw, BR, new Vector2(-260, 50));
        Touch(holder.transform, MobileButton.Action.Jump, BR, new Vector2(-50, 50));

        // pause
        var menu = canvas.gameObject.AddComponent<PauseMenu>();
        var pauseCanvas = Canvas("Pause", root, 20);
        var pb = Btn("PauseButton", pauseCanvas.transform, null, TR, new Vector2(-30, -30), new Vector2(96, 96), menu.Toggle);
        pb.image.sprite = Spr("UI/panel");
        pb.navigation = new Navigation { mode = Navigation.Mode.None };
        Place(Img("Icon", pb.transform, "UI/icon_pause", Color.white).rectTransform, C, Vector2.zero, new Vector2(72, 72));
        var dim = Img("PausePanel", pauseCanvas.transform, null, new Color(Ink.r, Ink.g, Ink.b, .75f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        var box = Img("Box", dim.transform, "UI/panel", Color.white);
        Place(box.rectTransform, C, Vector2.zero, new Vector2(620, 600));
        Place(Txt("Title", box.transform, "PAUSED", 84, Gold, TextAlignmentOptions.Center).rectTransform, TC, new Vector2(0, -40), new Vector2(560, 110));
        Btn("Resume", box.transform, "RESUME", C, new Vector2(0, 50), new Vector2(420, 100), menu.Toggle);
        Btn("Restart", box.transform, "RESTART LEVEL", C, new Vector2(0, -70), new Vector2(420, 100), menu.Restart);
        Btn("Quit", box.transform, "TITLE SCREEN", C, new Vector2(0, -190), new Vector2(420, 100), menu.QuitToTitle);
        menu.panel = dim.gameObject;
        dim.gameObject.SetActive(false);

        Events(root);
        Save(canvas.gameObject, "HUD");
    }

    static void Touch(Transform parent, MobileButton.Action action, Vector2 anchor, Vector2 pos)
    {
        var i = Img(action.ToString(), parent, "UI/round_button", Color.white);
        Place(i.rectTransform, anchor, pos, new Vector2(190, 190));
        i.raycastTarget = true;
        i.gameObject.AddComponent<MobileButton>().action = action;
        Place(Img("Icon", i.transform, "UI/icon_" + action.ToString().ToLower(), Color.white).rectTransform, C, Vector2.zero, new Vector2(110, 110));
    }

    static void CutsceneUiPrefab()
    {
        var canvas = Canvas("CutsceneUI", null, 10);
        var root = canvas.transform;

        // Screen effects the cues fade in and out, under the dialogue box
        Overlay("Tint", root, new Color(.45f, 0f, .05f));
        var slash = Overlay("Slash", root, Color.white).rectTransform;
        Place(slash, C, Vector2.zero, new Vector2(2800, 22));
        slash.localEulerAngles = new Vector3(0f, 0f, 24f);
        Overlay("Flash", root, Cream);
        Overlay("Curtain", root, new Color(.03f, .03f, .06f));
        var card = Txt("Card", root, "LATER THAT NIGHT", 76, Cream, TextAlignmentOptions.Center, false);
        Stretch(card.rectTransform);
        card.gameObject.AddComponent<CanvasGroup>().alpha = 0f;

        var box = Img("Dialogue", root, "UI/panel", Color.white);
        Place(box.rectTransform, BC, new Vector2(0, 50), new Vector2(1440, 230));
        box.gameObject.AddComponent<CanvasGroup>();
        var tag = Img("SpeakerTag", box.transform, "UI/pill", Red);
        Place(tag.rectTransform, new Vector2(0, 1), new Vector2(60, 34), new Vector2(280, 68));
        Stretch(Txt("Speaker", tag.transform, "HERO", 40, Cream, TextAlignmentOptions.Center, false).rectTransform);
        Place(Txt("Line", box.transform, "", 46, Cream, TextAlignmentOptions.Left, false).rectTransform, C, new Vector2(0, 4), new Vector2(1300, 130));
        var prompt = Txt("Prompt", box.transform, "ENTER / TAP", 28, Gold, TextAlignmentOptions.Right, false);
        Place(prompt.rectTransform, BR, new Vector2(-46, 18), new Vector2(400, 40));
        prompt.gameObject.AddComponent<CanvasGroup>();

        var title = new GameObject("Title", typeof(RectTransform));
        title.transform.SetParent(root, false);
        Stretch((RectTransform)title.transform);
        title.AddComponent<CanvasGroup>();
        Place(Txt("Name", title.transform, "HEARTBREAK RUN", 190, Gold, TextAlignmentOptions.Center).rectTransform, C, new Vector2(0, 270), new Vector2(1800, 240));
        Place(Txt("Tagline", title.transform, "She said no. Then she was taken.", 50, Cream, TextAlignmentOptions.Center).rectTransform, C, new Vector2(0, 145), new Vector2(1500, 80));
        var scrim = Img("Scrim", title.transform, "UI/panel", Color.white);
        Place(scrim.rectTransform, BC, new Vector2(0, 50), new Vector2(1240, 170));
        Place(Txt("Start", scrim.transform, "PRESS ENTER OR TAP TO START", 50, Cream, TextAlignmentOptions.Center, false).rectTransform, C, new Vector2(0, 28), new Vector2(1180, 70));
        Place(Txt("Controls", scrim.transform, "MOVE  A D or arrows     JUMP  Space     THROW  X     PAUSE  Esc", 32, Gold, TextAlignmentOptions.Center, false).rectTransform, C, new Vector2(0, -36), new Vector2(1180, 50));
        LanguageSwitch(title.transform);
        Events(root);
        Save(canvas.gameObject, "CutsceneUI");
    }

    static void LanguageSwitch(Transform title)
    {
        var language = new GameObject("Language", typeof(RectTransform)).AddComponent<LanguageButton>();
        language.transform.SetParent(title, false);
        Place((RectTransform)language.transform, TR, new Vector2(-40, -40), new Vector2(260, 96));
        var b = Btn("Button", language.transform, "ENGLISH", C, Vector2.zero, new Vector2(260, 96), language.Switch);
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        language.label = b.GetComponentInChildren<TMP_Text>();
    }

    /// <summary>Adds the Arabic font and the language button to the existing project without rebuilding anything else.</summary>
    public static string AddTunisian()
    {
        ArabicFont();
        const string path = Pre + "CutsceneUI.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var title = root.transform.Find("Title");
        if (!title.Find("Language")) { LanguageSwitch(title); PrefabUtility.SaveAsPrefabAsset(root, path); }
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        return "language button ready";
    }

    static Image Overlay(string name, Transform root, Color color)
    {
        var i = Img(name, root, null, color);
        Stretch(i.rectTransform);
        i.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
        return i;
    }

    static void EndingUiPrefab()
    {
        var canvas = Canvas("EndingUI", null, 12);
        var root = canvas.transform;
        var end = canvas.gameObject.AddComponent<EndingScreen>();
        Place(Txt("Title", root, "THE END", 170, Gold, TextAlignmentOptions.Center).rectTransform, C, new Vector2(0, 350), new Vector2(1800, 220));
        Place(Txt("Line", root, "Denial. Anger. Bargaining. Sadness.\nHe never reached acceptance.", 46, Cream, TextAlignmentOptions.Center).rectTransform, C, new Vector2(0, 205), new Vector2(1500, 130));
        var box = Img("ScoreBox", root, "UI/panel", Color.white);
        Place(box.rectTransform, BC, new Vector2(-330, 60), new Vector2(560, 150));
        Place(Txt("Label", box.transform, "FINAL SCORE", 36, Gold, TextAlignmentOptions.Left, false).rectTransform, C, new Vector2(-120, 0), new Vector2(240, 80));
        end.scoreText = Txt("Value", box.transform, "0", 76, Cream, TextAlignmentOptions.Right, false);
        Place(end.scoreText.rectTransform, C, new Vector2(120, 0), new Vector2(240, 100));
        var b = Btn("PlayAgain", root, "PLAY AGAIN", BC, new Vector2(330, 60), new Vector2(560, 150), end.PlayAgain);
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        end.prompt = b.gameObject.AddComponent<CanvasGroup>();
        end.group = canvas.gameObject.AddComponent<CanvasGroup>(); // the cutscene UI in the same scene has the event system
        Save(canvas.gameObject, "EndingUI");
    }
}
