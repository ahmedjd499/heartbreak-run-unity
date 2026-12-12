# Heartbreak Run

2D platformer. Seven scenes, in build order: Intro, SuitUp, Level1_Denial, Level2_Anger, Level3_Bargaining, Level4_Sadness, Ending.

## Environment

- **Unity:** 6000.7.0f1.
- **Render pipeline:** URP with the 2D Renderer (`Assets/Settings/URP2D.asset`, `Renderer2D.asset`). Sprites use `Sprite-Lit-Default` and need a `Light2D`; backgrounds and flames use `Sprite-Unlit-Default`.
- **UI:** uGUI with TextMeshPro, authored as prefabs (`HUD`, `CutsceneUI`, `EndingUI`). UI Toolkit is not used.
- **Camera:** Cinemachine 3 API (`CinemachineCamera`, `CinemachinePositionComposer`, `CinemachineConfiner2D`).
- **Input:** legacy Input Manager (`Horizontal`, `Jump`, `Fire1` = X, `Submit`). Touch buttons go through the static `MobileInput`.
- **Enter Play Mode:** domain reload is disabled, so reset static state by hand.
- **Editor control:** Unity CLI (`unity`) with the `com.unity.pipeline` package.

## Assets layout

| Folder | Contents |
|---|---|
| `Scenes/` | The seven scenes, plus `ClaudeConnectionTest` (not in the build) |
| `Scripts/` | Runtime C#, one class per file, no namespaces or asmdefs |
| `Prefabs/` | Player, enemies, pickups, hazards, gate, UI, `Systems` |
| `Sprites/` | `Characters`, `Props`, `Tiles`, `Backgrounds`, `UI`. 128 px per unit, characters pivot at the feet |
| `Animations/`, `Tilemaps/`, `Settings/` | Clips and controllers; tiles; URP, particle and post-processing assets |
| `Audio/` | Source audio; `Voice/` has the cutscene lines, `Sfx/` the cutscene effects, `Music/` the ending music |
| `Editor/` | `PlaytestBot` (uses the Recorder package) |
| `Resources/Audio/` | Clips loaded by name in `AudioService`. Keep in sync with `Audio/` |

- Every scene contains the `Systems` prefab. The first one survives scene loads and later ones destroy themselves.
- `IntroCutscene` drives Intro, SuitUp and Ending from a list of beats and cues. A beat with no line is an action beat that moves on by itself.
- `GameManager.NextLevel` uses build order, so keep the order above.
- Layers: 6 `Ground`, 7 `Player`. Tags: `Player`, `Enemy`, `Hazard`.

## Generators (`AgentScripts/`, outside `Assets/`)

- `make_art.py`, `make_audio.py` and `make_voice.py` write sprites, sounds and the ending voices. `BuildAssets.cs` builds import settings, animations, tiles and prefabs. `BuildScenes.cs` builds the scenes and holds the level layouts.
- They overwrite their output. Once the user has edited a scene or prefab by hand, change it in the Editor instead of re-running the generator.
- `Assets/Editor/PlaytestBot.cs` plays the game from title to ending. Run it after changing levels or movement: `unity command script eval 'return PlaytestBot.Launch(false);'` (`true` also records an MP4 to `Recordings/`), then poll `PlaytestBot.Report()` for a `STOP` line.
- Check that the user is not in Play mode before recompiling or rebuilding.

## Scene, prefab and asset changes

- Use the Unity CLI against the open Editor. Do not hand-edit `.unity`, `.prefab` or `.asset` YAML.
- Run `unity status` first. Find commands with `unity command --query <term>`.
- Useful groups: `scene`, `gameobject`, `component`, `prefab`, `asset`, `package`. For anything else, use `unity command script eval --file <file.cs>` with the file outside `Assets/`.
- Check the active scene with `unity command scene list_open` before editing, and save with `unity command scene save`.
- Move, rename or delete assets through the Editor so `.meta` files and GUIDs stay intact.
- Add or update packages with `unity command package`, not by editing `Packages/manifest.json`.
- If the Editor is unreachable, check for Safe Mode (compile errors) before considering file edits.

## After editing any C# script

1. Run `unity command script recompile`.
2. Poll `unity command script recompile_status` until it reports `completed` or `up_to_date`. Connection errors during the domain reload are expected.
3. Run `unity command console status`. `compilationFailed` must be `false`.
4. Read errors with `unity command console get --level error` and fix any your change caused before calling the work done.

Do not run `console clear`; it also deletes the user's entries.
