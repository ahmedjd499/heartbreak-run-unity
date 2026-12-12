# Heartbreak Run

A 2D platformer in Unity 6. Lina says no, a kidnapper takes her, and the hero suits up and runs through four stages of heartbreak to bring her back.

## Open and run

Open this folder in Unity 6000.7.0f1, open `Assets/Scenes/Intro.unity` and press Play.

| Action | Keyboard | Touch |
|---|---|---|
| Move | A / D or arrow keys | left and right buttons |
| Jump (hold for higher) | Space | jump button |
| Throw a shuriken | X | throw button |
| Pause | Esc | pause button |
| Next line in a cutscene | Enter | tap |
| Skip a cutscene | Esc | |

The touch buttons appear on phones, or as soon as a touch is detected.

## Scenes

| Scene | What happens |
|---|---|
| Intro | Title, proposal, kidnapping |
| SuitUp | Four outfit stages |
| Level1_Denial | Sunny town, 3 pits |
| Level2_Anger | Fire barrels, faster guards, higher platforms |
| Level3_Bargaining | The gate needs 3 keys |
| Level4_Sadness | Dark and rainy; the kidnapper (5 hits) guards the gate |
| Ending | Final score, play again |

## Rules

Three hearts and eight shurikens per level; both reset when a level loads. Falling or losing all hearts restarts the level with the score it started with.

| Event | Score |
|---|---|
| Guard hit by a shuriken | 75 |
| Guard stomped | 50 |
| Heart pickup (score only, it does not heal) | 10 |
| Key | 25 |
| Gate | 100 |

An ammo bundle gives four shurikens.

## Project layout

- `Assets/Prefabs`: player, guard, kidnapper, pickups, hazards, gate, HUD, and `Systems` (game manager, audio, effects, screen fade), which every scene contains.
- `Assets/Scenes`: levels are ordinary scenes with tilemaps and prefab instances. Edit them in the Editor.
- `Assets/Scripts`: one class per file.
- `Assets/Sprites`, `Assets/Animations`, `Assets/Tilemaps`, `Assets/Settings`: art, animator controllers, tiles, and URP, particle and post-processing assets.
- `AgentScripts`: the tools that generated the art, prefabs and scenes. They **overwrite** what they generate, so do not re-run one after editing its output by hand.

## Audio

Runtime clips are loaded from `Assets/Resources/Audio`. Voice lines for the cutscenes are in `Assets/Audio/Voice`, cut from the original dialogue recordings. The spoken text is in `dialogue_transcript.txt`. Change the music and effects volume in `AudioService.cs`.

## Credits

Font: Lilita One, SIL Open Font License (`Assets/Fonts/LilitaOne-OFL.txt`).
