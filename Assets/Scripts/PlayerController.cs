using UnityEngine;

/// <summary>Run, jump (coyote time, input buffer, variable height) and shuriken throwing.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public float speed = 6f, jumpForce = 13f, throwCooldown = .3f, coyoteTime = .1f, jumpBuffer = .12f;
    public Transform groundCheck, firePoint, visual;
    public LayerMask groundMask;
    public GameObject shurikenPrefab;
    public bool controlEnabled = true;

    Rigidbody2D rb;
    Animator anim;
    float coyote, buffer, cooldown, fallSpeed;
    int facing = 1;
    bool wasGrounded = true;

    void Awake() { rb = GetComponent<Rigidbody2D>(); anim = GetComponentInChildren<Animator>(); }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        float h = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + MobileInput.Horizontal, -1f, 1f);
        bool jumpDown = Input.GetButtonDown("Jump") | MobileInput.TakeJumpPress();
        bool jumpUp = Input.GetButtonUp("Jump") | MobileInput.TakeJumpRelease();
        bool throwDown = Input.GetButtonDown("Fire1") | MobileInput.TakeThrow();
        if (!controlEnabled) { h = 0f; jumpDown = jumpUp = throwDown = false; }

        // Moving up through a one-way platform must not count as standing on it.
        bool grounded = rb.linearVelocity.y < .1f && Physics2D.OverlapCircle(groundCheck.position, .15f, groundMask);
        if (grounded && !wasGrounded && fallSpeed < -5f) Land();
        wasGrounded = grounded;
        fallSpeed = rb.linearVelocity.y;

        coyote = grounded ? coyoteTime : coyote - Time.deltaTime;
        buffer = jumpDown ? jumpBuffer : buffer - Time.deltaTime;
        if (buffer > 0f && coyote > 0f) Jump();
        if (jumpUp && rb.linearVelocity.y > 4f) rb.linearVelocity = new Vector2(rb.linearVelocity.x, 4f);

        if (Mathf.Abs(h) > .01f) { facing = h > 0f ? 1 : -1; transform.localScale = new Vector3(facing, 1f, 1f); }
        rb.linearVelocity = new Vector2(h * speed, rb.linearVelocity.y);

        cooldown -= Time.deltaTime;
        if (throwDown && cooldown <= 0f && GameManager.I.ammo > 0) Throw();

        visual.localScale = Vector3.Lerp(visual.localScale, Vector3.one, 12f * Time.deltaTime);
        anim.SetFloat("Speed", Mathf.Abs(h));
        anim.SetFloat("VSpeed", rb.linearVelocity.y);
        anim.SetBool("Grounded", grounded);
    }

    void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        coyote = buffer = 0f;
        visual.localScale = new Vector3(.82f, 1.18f, 1f);
        AudioService.I.PlayJump();
        Fx.I.Dust(groundCheck.position);
    }

    void Land()
    {
        visual.localScale = new Vector3(1.18f, .82f, 1f);
        Fx.I.Dust(groundCheck.position);
    }

    void Throw()
    {
        GameManager.I.ammo--;
        cooldown = throwCooldown;
        anim.SetTrigger("Throw");
        AudioService.I.PlayThrow();
        Instantiate(shurikenPrefab, firePoint.position, Quaternion.identity).GetComponent<Shuriken>().Launch(facing);
    }
}
