using System.Collections;
using UnityEngine;

/// <summary>The kidnapper: patrols the arena, throws knives, takes five hits.</summary>
public class Boss : Enemy
{
    public int maxHp = 5;
    public float speed = 2.4f, wakeDistance = 10f, throwInterval = 2f;
    public Transform left, right, firePoint, ammoSpawn;
    public GameObject knifePrefab, ammoPrefab;
    public SpriteRenderer sprite;

    public int Hp { get; private set; }
    public bool Awoken { get; private set; }

    Transform player;
    Animator anim;
    GameObject spareAmmo;
    float throwTimer, inv, spareTimer;
    int dir = -1;
    bool busy, dead;

    void Awake() { Hp = maxHp; throwTimer = throwInterval; anim = GetComponentInChildren<Animator>(); }
    void Start() { player = GameObject.FindWithTag("Player").transform; }

    void Update()
    {
        if (dead) return;
        inv -= Time.deltaTime;
        sprite.color = inv > 0f ? new Color(1f, .5f, .5f) : Color.white;

        if (!Awoken)
        {
            if (Mathf.Abs(player.position.x - transform.position.x) > wakeDistance) return;
            Awoken = true;
            if (Hud.I) Hud.I.Banner("THE KIDNAPPER", "Dodge the knives. Hit him 5 times.");
        }

        DropSpareAmmo();
        anim.SetFloat("Speed", busy ? 0f : 1f);
        if (busy) return;

        transform.Translate(Vector2.right * (dir * speed * Time.deltaTime));
        if (transform.position.x > right.position.x) dir = -1;
        if (transform.position.x < left.position.x) dir = 1;
        transform.localScale = new Vector3(dir, 1f, 1f);

        throwTimer -= Time.deltaTime;
        if (throwTimer <= 0f) StartCoroutine(Throw());
    }

    IEnumerator Throw()
    {
        busy = true;
        int aim = player.position.x > transform.position.x ? 1 : -1;
        transform.localScale = new Vector3(aim, 1f, 1f);
        anim.SetTrigger("Throw");
        yield return new WaitForSeconds(.45f); // wind-up the player can read
        if (dead) yield break;
        Instantiate(knifePrefab, firePoint.position, Quaternion.identity).GetComponent<Knife>().Launch(aim);
        AudioService.I.PlayThrow();
        yield return new WaitForSeconds(.35f);
        throwTimer = throwInterval;
        busy = false;
    }

    // An empty-handed player must always be able to finish the fight.
    void DropSpareAmmo()
    {
        spareTimer = GameManager.I.ammo > 0 || spareAmmo ? 2f : spareTimer - Time.deltaTime;
        if (spareTimer <= 0f) spareAmmo = Instantiate(ammoPrefab, ammoSpawn.position, Quaternion.identity);
    }

    public override void TakeHit(int points)
    {
        if (dead || inv > 0f) return;
        Hp--;
        inv = .5f;
        GameManager.I.AddScore(points);
        Fx.I.Text(transform.position + Vector3.up * 2.4f, "+" + points, Fx.Gold);
        Fx.I.Burst(transform.position + Vector3.up * 1.2f, Fx.Violet, 14);
        Fx.I.Shake(.4f);
        if (Hp <= 0) StartCoroutine(Die());
    }

    IEnumerator Die()
    {
        dead = true;
        GetComponent<Collider2D>().enabled = false;
        anim.SetTrigger("Hurt");
        AudioService.I.PlayWin();
        Fx.I.Confetti(transform.position + Vector3.up);
        if (Hud.I) Hud.I.Banner("KIDNAPPER DEFEATED", "The gate is open. Go to Lina!");
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            transform.position += new Vector3(-transform.localScale.x * 2f, 6f - 22f * t) * Time.deltaTime;
            yield return null;
        }
        Destroy(gameObject);
    }
}
