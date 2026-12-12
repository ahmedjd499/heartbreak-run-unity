# Heartbreak Run: Unity implementation guide

A 2D side-scrolling platformer in Unity (C#). The hero proposes, is refused, sees his girlfriend kidnapped, suits up as an armored ninja, and fights through 4 levels. The HTML prototype (`heartbreak-run.html`) is the reference for look, timing and difficulty.

## 1. Project setup

1. Unity 2022 LTS or Unity 6, template **2D (URP)**.
2. Install via Package Manager: **Cinemachine**, **TextMeshPro**, **2D Tilemap Editor**, **2D Animation**.
3. Project Settings:
   - Player > Default Orientation > **Landscape Left** (Auto Rotation: only Landscape Left/Right).
   - Input Manager: set `Fire1` positive button to `x`.
   - Tags: `Player`, `Enemy`, `Hazard`. Layers: `Ground`, `Player`.
4. Game view: 16:9 (800x448 in the prototype, so use 1920x1080 and a Pixel Perfect or Cinemachine camera with orthographic size 5).

## 2. Folders and scenes

```
Assets/
  Scripts/  Sprites/  Animations/  Prefabs/  Tilemaps/  Audio/  Scenes/
```

Build order (File > Build Settings):

| Index | Scene | Content |
|---|---|---|
| 0 | `Intro` | Proposal, refusal, kidnapping cutscene |
| 1 | `SuitUp` | Ninja transformation |
| 2 | `Level1_Denial` | Town, trees, 3 pits |
| 3 | `Level2_Anger` | Fire barrels, faster guards |
| 4 | `Level3_Bargaining` | 3 keys open the gate |
| 5 | `Level4_Sadness` | Dark, rain, light around the player |
| 6 | `Ending` | "Lina is safe", final score, restart |

## 3. Scripts

Put each class in its own file in `Scripts/`. In Unity 6 replace `rb.velocity` with `rb.linearVelocity`.

**GameManager.cs** (singleton: score, health, ammo, keys)

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {
    public static GameManager I;
    public int score, hp = 3, ammo = 8, keysGot, keysNeeded;

    void Awake() {
        if (I != null) { Destroy(gameObject); return; }
        I = this; DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += (_, __) => { hp = 3; ammo = 8; keysGot = 0; };
    }
    public void AddScore(int n) => score += n;
    public void NextLevel() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    public void Retry() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
}
```

**PlayerController.cs** (move, jump with coyote time, throw shuriken)

```csharp
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour {
    public float speed = 6f, jumpForce = 13f, throwCooldown = 0.3f;
    public Transform groundCheck, firePoint;
    public LayerMask groundMask;
    public GameObject shurikenPrefab;
    Rigidbody2D rb; Animator anim;
    float coyote, cd; int facing = 1;

    void Awake() { rb = GetComponent<Rigidbody2D>(); anim = GetComponent<Animator>(); }

    void Update() {
        float h = Input.GetAxisRaw("Horizontal");
        bool grounded = Physics2D.OverlapCircle(groundCheck.position, 0.15f, groundMask);
        coyote = grounded ? 0.1f : coyote - Time.deltaTime;

        if (Input.GetButtonDown("Jump") && coyote > 0) {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce); coyote = 0;
        }
        if (Input.GetButtonUp("Jump") && rb.velocity.y > 4) rb.velocity = new Vector2(rb.velocity.x, 4);

        if (h != 0) { facing = h > 0 ? 1 : -1; transform.localScale = new Vector3(facing, 1, 1); }
        rb.velocity = new Vector2(h * speed, rb.velocity.y);

        cd -= Time.deltaTime;
        if (Input.GetButtonDown("Fire1") && cd <= 0 && GameManager.I.ammo > 0) {
            GameManager.I.ammo--; cd = throwCooldown; anim.SetTrigger("Throw");
            Instantiate(shurikenPrefab, firePoint.position, Quaternion.identity)
                .GetComponent<Shuriken>().Launch(facing);
        }
        anim.SetFloat("Speed", Mathf.Abs(h));
        anim.SetBool("Grounded", grounded);
    }
}
```

**Shuriken.cs** (prefab: sprite, `CircleCollider2D` as trigger, `Rigidbody2D` set to Kinematic)

```csharp
using UnityEngine;

public class Shuriken : MonoBehaviour {
    public float speed = 14f, spin = 720f, life = 1.5f;
    int dir;
    public void Launch(int d) { dir = d; Destroy(gameObject, life); }
    void Update() {
        transform.Translate(Vector2.right * dir * speed * Time.deltaTime, Space.World);
        transform.Rotate(0, 0, -spin * Time.deltaTime);
    }
    void OnTriggerEnter2D(Collider2D c) {
        if (c.CompareTag("Enemy")) {
            c.GetComponent<EnemyPatrol>().Die();
            GameManager.I.AddScore(75); Destroy(gameObject);
        } else if (c.gameObject.layer == LayerMask.NameToLayer("Ground")) Destroy(gameObject);
    }
}
```

**EnemyPatrol.cs** (guards walk between two empty transforms)

```csharp
using UnityEngine;

public class EnemyPatrol : MonoBehaviour {
    public Transform left, right;
    public float speed = 2f;
    int dir = 1;
    void Update() {
        transform.Translate(Vector2.right * dir * speed * Time.deltaTime);
        if (transform.position.x > right.position.x) dir = -1;
        if (transform.position.x < left.position.x) dir = 1;
        transform.localScale = new Vector3(dir, 1, 1);
    }
    public void Die() { Destroy(gameObject); } // add a particle burst here
}
```

**PlayerHealth.cs** (spikes, guard contact, stomp, falling into pits)

```csharp
using UnityEngine;

public class PlayerHealth : MonoBehaviour {
    public float invTime = 1.5f; float inv;
    void Update() {
        inv -= Time.deltaTime;
        if (transform.position.y < -10) GameManager.I.Retry();
    }
    public void Hurt() {
        if (inv > 0) return;
        inv = invTime; GameManager.I.hp--;
        GetComponent<Rigidbody2D>().velocity = new Vector2(0, 8);
        if (GameManager.I.hp <= 0) GameManager.I.Retry();
    }
    void OnCollisionEnter2D(Collision2D c) {
        if (c.gameObject.CompareTag("Hazard")) Hurt();
        if (c.gameObject.CompareTag("Enemy")) {
            if (c.GetContact(0).normal.y > 0.5f) { // landed on top
                c.gameObject.GetComponent<EnemyPatrol>().Die();
                GetComponent<Rigidbody2D>().velocity = new Vector2(0, 8);
                GameManager.I.AddScore(50);
            } else Hurt();
        }
    }
}
```

**Pickup.cs** (hearts, shuriken bundles, keys: set `Is Trigger` on the collider)

```csharp
using UnityEngine;

public class Pickup : MonoBehaviour {
    public enum Kind { Heart, Ammo, Key }
    public Kind kind;
    void OnTriggerEnter2D(Collider2D c) {
        if (!c.CompareTag("Player")) return;
        var g = GameManager.I;
        if (kind == Kind.Heart) g.AddScore(10);
        else if (kind == Kind.Ammo) g.ammo += 4;
        else { g.keysGot++; g.AddScore(25); }
        Destroy(gameObject);
    }
}
```

**LevelGoal.cs** (the gate; set `keysNeeded` to 3 in Level 3, 0 elsewhere)

```csharp
using UnityEngine;

public class LevelGoal : MonoBehaviour {
    public int keysNeeded;
    public GameObject lockedVisual, openVisual;
    void Start() { GameManager.I.keysNeeded = keysNeeded; }
    void Update() {
        bool open = GameManager.I.keysGot >= keysNeeded;
        lockedVisual.SetActive(!open); openVisual.SetActive(open);
    }
    void OnTriggerEnter2D(Collider2D c) {
        if (c.CompareTag("Player") && GameManager.I.keysGot >= keysNeeded) {
            GameManager.I.AddScore(100); GameManager.I.NextLevel();
        }
    }
}
```

**IntroCutscene.cs** (zooming dialogue; also drives `SuitUp` with one beat per outfit stage)

```csharp
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class IntroCutscene : MonoBehaviour {
    [System.Serializable] public class Beat {
        public string speaker, line, animTrigger;
        public Animator animator;
        public Transform camTarget;
        public float zoom = 3f;
    }
    public Beat[] beats;
    public TMP_Text speakerText, lineText;
    public Camera cam;
    public string nextScene;

    IEnumerator Start() {
        foreach (var b in beats) {
            speakerText.text = b.speaker; lineText.text = b.line;
            if (b.animator && b.animTrigger != "") b.animator.SetTrigger(b.animTrigger);
            Vector3 p0 = cam.transform.position, p1 = new Vector3(b.camTarget.position.x, b.camTarget.position.y, p0.z);
            float z0 = cam.orthographicSize, t = 0;
            while (t < 1) {
                t += Time.deltaTime * 1.5f;
                cam.transform.position = Vector3.Lerp(p0, p1, t);
                cam.orthographicSize = Mathf.Lerp(z0, b.zoom, t);
                yield return null;
            }
            yield return null;
            yield return new WaitUntil(() => Input.GetButtonDown("Submit") || Input.GetMouseButtonDown(0));
        }
        SceneManager.LoadScene(nextScene);
    }
}
```

**Parallax.cs** (skyline layers; assign the camera, use factor 0.2 for far and 0.45 for near)

```csharp
using UnityEngine;

public class Parallax : MonoBehaviour {
    public Transform cam; public float factor = 0.3f; Vector3 last;
    void Start() { last = cam.position; }
    void LateUpdate() {
        transform.position += new Vector3((cam.position.x - last.x) * factor, 0, 0);
        last = cam.position;
    }
}
```

## 4. Scene setup

- **Camera:** Cinemachine 2D virtual camera following the player, with a `CinemachineConfiner2D` bounded to the level and a little look-ahead.
- **Ground:** Tilemap on layer `Ground` with `TilemapCollider2D` + `CompositeCollider2D` (Rigidbody2D static). Thin platforms: add a `PlatformEffector2D` with one-way enabled.
- **Player:** sprite, `Rigidbody2D` (Freeze Rotation Z), `CapsuleCollider2D`, `PlayerController`, `PlayerHealth`, tag `Player`. Child `GroundCheck` at the feet and `FirePoint` at the hand.
- **Guard prefab:** `EnemyPatrol`, `BoxCollider2D`, tag `Enemy`. Two empty child-less transforms as patrol points.
- **Spikes:** `BoxCollider2D`, tag `Hazard`.
- **Level 4 darkness:** a 2D `Light2D` (Spot or Point, radius about 5) parented to the player, with the Global Light 2D intensity near 0.05. Add a rain Particle System.
- **UI:** a Canvas with TMP texts for hearts, score and shurikens, read from `GameManager.I` in a small `Hud` script.
- **Mobile controls:** four UI buttons (left, right, throw, jump) on a Canvas. Give each an `EventTrigger` or a small `IPointerDownHandler` script writing to static booleans that `PlayerController` reads alongside `Input`. Hide the Canvas in `Intro` and `SuitUp`.

## 5. Animation

Animator parameters: `Speed` (float), `Grounded` (bool), `Throw` (trigger). States: Idle, Run, Jump, Throw. For the suit-up, use the same character with four sprite variants (suit, black clothes, armor, mask and katana) swapped by triggers on each `IntroCutscene` beat. Free sprite sources: Kenney.nl, itch.io (search "ninja platformer sprites"), Unity Asset Store free packs.

## 6. Level design (from the prototype)

| Level | Theme | Hazards | Extras |
|---|---|---|---|
| 1 Denial | Town, trees, sunny | 3 pits, 2 spikes, 3 guards | Tutorial pacing |
| 2 Anger | Fire barrels, red haze, embers | 4 pits, 5 spikes, 4 guards (faster) | Higher platforms |
| 3 Bargaining | Stone pillars, lanterns, fog | 5 pits, 5 spikes, 5 guards | 3 keys, locked gate |
| 4 Sadness | Rain, street lamps, dark | 5 pits, 9 spikes, 5 guards | Light radius around player |

Each level: 3 to 7 hearts, a shuriken bundle every 15 to 20 tiles, and the gate at the end. Optional boss in level 4: the kidnapper with 5 hit points who throws knives, hit by shurikens.

## 7. Prototype to Unity map

| HTML prototype | Unity |
|---|---|
| `fig()` / `ninja()` drawing | Character sprites plus Animator |
| `L[]` level arrays | Tilemaps per scene |
| `guard(e)` patrol | `EnemyPatrol` |
| `SH` array of shurikens | `Shuriken` prefab |
| `ammo`, `score`, `hp` | `GameManager` |
| Intro zoom and dialogue | `IntroCutscene` and Cinemachine |
| `drawEnd()` | `Ending` scene |

## 8. Suggested order of work

1. Player movement and a test level with a Tilemap.
2. Guards, spikes, health and stomping.
3. Shurikens and pickups.
4. Level 1 complete, with `LevelGoal`.
5. Intro and SuitUp scenes.
6. Levels 2 to 4 and the ending.
7. HUD, mobile buttons, audio (jump, throw, hit, music loop).
8. Build for Android (landscape) and test.

## 9. Checklist for the university requirements

- [ ] At least 4 playable levels, with the intro and ending scenes
- [ ] Clear scene flow and a restart or retry
- [ ] Player controls, physics, animation
- [ ] Enemies with simple AI, hazards, collectibles
- [ ] A weapon system (shurikens with limited ammo)
- [ ] UI (health, score, ammo, keys)
- [ ] Audio and visual polish (parallax, particles, lighting)
- [ ] Short report: concept, scripts, screenshots, difficulties
