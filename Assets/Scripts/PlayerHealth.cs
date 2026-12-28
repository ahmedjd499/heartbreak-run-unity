using System.Collections;
using UnityEngine;

/// <summary>Damage from hazards, guards and knives, stomping, and falling into pits.</summary>
public class PlayerHealth : MonoBehaviour
{
    public float invTime = 1.5f, fallLimit = -10f;
    public SpriteRenderer sprite;

    float inv;
    bool dead;
    Rigidbody2D rb;

    void Awake() { rb = GetComponent<Rigidbody2D>(); }

    void Update()
    {
        inv -= Time.deltaTime;
        sprite.enabled = dead || inv <= 0f || Mathf.Repeat(inv, .16f) < .1f;
        if (dead || transform.position.y > fallLimit) return;
        dead = true;
        AudioService.I.PlayLose();
        GameManager.I.Retry();
    }

    public void Hurt()
    {
        if (dead || inv > 0f || GameManager.I.Loading) return;
        inv = invTime;
        GameManager.I.hp--;
        rb.linearVelocity = new Vector2(0f, 8f);
        GetComponentInChildren<Animator>().SetTrigger("Hurt");
        AudioService.I.PlayHit();
        Fx.I.Burst(transform.position + Vector3.up * .8f, Fx.Red, 12);
        Fx.I.Shake(.5f);
        Fx.I.HitStop();
        if (GameManager.I.hp <= 0) StartCoroutine(Die());
    }

    IEnumerator Die()
    {
        dead = true;
        GetComponent<PlayerController>().controlEnabled = false;
        GetComponent<Collider2D>().enabled = false;
        rb.linearVelocity = new Vector2(0f, 10f);
        AudioService.I.PlayLose();
        yield return new WaitForSeconds(.8f);
        GameManager.I.Retry();
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (c.gameObject.CompareTag("Enemy") && c.GetContact(0).normal.y > .5f) Stomp(c.gameObject.GetComponent<Enemy>());
        else Touch(c);
    }

    // Standing against a hazard hurts again once the invincibility runs out.
    void OnCollisionStay2D(Collision2D c) { Touch(c); }

    void Touch(Collision2D c)
    {
        if (c.gameObject.CompareTag("Hazard") || c.gameObject.CompareTag("Enemy")) Hurt();
    }

    void Stomp(Enemy enemy)
    {
        enemy.TakeHit(50);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 8f);
        AudioService.I.PlayStomp();
        Fx.I.HitStop();
    }
}
