using UnityEngine;

/// <summary>A guard that walks between two points and dies in one hit.</summary>
public class EnemyPatrol : Enemy
{
    public Transform left, right;
    public float speed = 2f;

    int dir = 1;
    bool dead;
    Vector2 fall;

    void Update()
    {
        if (dead)
        {
            fall += Vector2.down * (30f * Time.deltaTime);
            transform.position += (Vector3)(fall * Time.deltaTime);
            transform.Rotate(0f, 0f, -dir * 400f * Time.deltaTime);
            return;
        }
        transform.Translate(Vector2.right * (dir * speed * Time.deltaTime));
        if (transform.position.x > right.position.x) dir = -1;
        if (transform.position.x < left.position.x) dir = 1;
        transform.localScale = new Vector3(dir, 1f, 1f);
    }

    public override void TakeHit(int points)
    {
        if (dead) return;
        GameManager.I.AddScore(points);
        Fx.I.Text(transform.position + Vector3.up * 1.6f, "+" + points, Fx.Gold);
        Die();
    }

    public void Die()
    {
        dead = true;
        fall = new Vector2(-dir * 2f, 8f);
        GetComponent<Collider2D>().enabled = false;
        GetComponentInChildren<Animator>().enabled = false;
        Fx.I.Burst(transform.position + Vector3.up * .8f, Fx.Red, 14);
        Fx.I.Shake(.2f);
        Destroy(gameObject, 1.2f);
    }
}
