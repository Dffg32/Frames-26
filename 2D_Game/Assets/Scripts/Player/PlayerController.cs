using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PowerLevel { Small, Big, Fire }

// Arrows / A-D to move, Space / W / Up to jump (hold for a higher jump), X / J / Shift to throw fire.
// Gamepad works too (A to jump, X to throw).
// A berry makes the player big: big players can smash stone blocks and survive one hit
// (they shrink back and blink for a moment instead of dying). A pepper adds fireballs.
// A star makes the player invincible for a while: touching enemies defeats them.
public class PlayerController : MonoBehaviour
{
    const float RunSpeed = 7f;
    const float Acceleration = 60f;
    const float JumpSpeed = 18.5f;
    const float StompBounce = 12f;
    const float CoyoteTime = 0.1f;
    const float JumpBuffer = 0.12f;
    const float NormalGravity = 4f;
    const float ShortJumpGravity = 9f;
    const float InvincibleTime = 2f;
    const int MaxFireballs = 2;
    const float StarTime = 10f;
    // Draws the player (and its collider) a bit smaller than a tile.
    const float Scale = 0.8f;

    Rigidbody2D body;
    CapsuleCollider2D col;
    SpriteRenderer sprite;
    float lastGroundedTime = -1f, lastJumpPressTime = -1f, walkTimer, invincibleUntil, starUntil = -1f;
    bool dead, frozen, transforming;
    PowerLevel level;
    Coroutine starGlow;

    public bool IsBig => level != PowerLevel.Small;
    public bool HasStar => Time.time < starUntil;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        sprite = GetComponent<SpriteRenderer>();
        transform.localScale = Vector3.one * Scale;
        SetLevel(PowerLevel.Small);
    }

    void Update()
    {
        if (dead || frozen || transforming) return;

        float input = 0f;
        bool jumpPressed = false, jumpHeld = false, firePressed = false;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) input -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) input += 1f;
            jumpPressed = kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
            jumpHeld = kb.spaceKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed;
            firePressed = kb.xKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            input += pad.leftStick.x.ReadValue() + pad.dpad.x.ReadValue();
            jumpPressed |= pad.buttonSouth.wasPressedThisFrame;
            jumpHeld |= pad.buttonSouth.isPressed;
            firePressed |= pad.buttonWest.wasPressedThisFrame;
        }
        input = Mathf.Clamp(input, -1f, 1f);

        bool grounded = IsGrounded();
        if (grounded) lastGroundedTime = Time.time;
        if (jumpPressed) lastJumpPressTime = Time.time;

        var v = body.linearVelocity;
        v.x = Mathf.MoveTowards(v.x, input * RunSpeed, Acceleration * Time.deltaTime);
        if (Time.time - lastJumpPressTime < JumpBuffer && Time.time - lastGroundedTime < CoyoteTime)
        {
            v.y = JumpSpeed;
            lastJumpPressTime = lastGroundedTime = -1f;
        }
        body.linearVelocity = v;
        // Releasing jump early pulls the player down faster, giving a shorter hop.
        body.gravityScale = !jumpHeld && v.y > 0f ? ShortJumpGravity : NormalGravity;

        if (input != 0f) sprite.flipX = input < 0f;
        walkTimer = grounded && Mathf.Abs(v.x) > 0.5f ? walkTimer + Time.deltaTime : 0f;
        sprite.sprite = SpriteFor(level, !grounded || (int)(walkTimer * 10f) % 2 == 1);

        if (firePressed && level == PowerLevel.Fire && Fireball.Alive < MaxFireballs) ThrowFireball();
        if (transform.position.y < -2f) Die();
    }

    static Sprite SpriteFor(PowerLevel level, bool walkFrame) => level switch
    {
        PowerLevel.Fire => walkFrame ? PixelArt.HeroFireWalk : PixelArt.HeroFire,
        PowerLevel.Big => walkFrame ? PixelArt.HeroBigWalk : PixelArt.HeroBig,
        _ => walkFrame ? PixelArt.HeroWalk : PixelArt.Hero,
    };

    void ThrowFireball()
    {
        float direction = sprite.flipX ? -1f : 1f;
        var go = new GameObject("Fireball");
        go.transform.SetParent(transform.parent);
        go.transform.position = transform.position + new Vector3(direction * 0.5f, 0.9f);
        PixelArt.AddRenderer(go, PixelArt.Fireball, 12);
        var fireBody = go.AddComponent<Rigidbody2D>();
        fireBody.bodyType = RigidbodyType2D.Kinematic;
        fireBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.4f, 0.4f);
        box.isTrigger = true;
        go.AddComponent<Fireball>().Direction = direction;
    }

    bool IsGrounded()
    {
        if (body.linearVelocity.y > 0.1f) return false;
        var b = col.bounds;
        var hits = Physics2D.OverlapBoxAll(new Vector2(b.center.x, b.min.y - 0.05f), new Vector2(b.size.x * 0.8f, 0.1f), 0f);
        foreach (var hit in hits)
        {
            if (hit == col || hit.isTrigger || hit.TryGetComponent<Enemy>(out _)) continue;
            // A one-way plank only counts once the feet are on top of it, not while passing up through it.
            if (hit.usedByEffector && b.min.y < hit.bounds.max.y - 0.05f) continue;
            return true;
        }
        return false;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (dead || frozen) return;
        var mine = col.bounds;
        var other = collision.collider;

        if (other.TryGetComponent(out Enemy enemy))
        {
            if (enemy.IsDead) return;
            if (HasStar)
            {
                enemy.Kill();
                Game.Instance.AddScore(200);
            }
            else if (mine.min.y > other.bounds.center.y && enemy.CanBeStomped)
            {
                enemy.Stomp();
                body.linearVelocity = new Vector2(body.linearVelocity.x, StompBounce);
                Game.Instance.AddScore(100);
            }
            else Hurt();
        }
        else if (mine.max.y <= other.bounds.min.y + 0.15f)
        {
            if (other.TryGetComponent(out BonusBlock block)) block.Hit(this);
            else if (other.TryGetComponent(out Brick brick)) brick.Hit(IsBig);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (dead || frozen) return;
        if (other.TryGetComponent(out Coin coin)) coin.Collect();
        else if (other.TryGetComponent(out PowerUp powerUp)) powerUp.Collect(this);
        else if (other.TryGetComponent(out Goal _)) Game.Instance.Win();
        else if (other.TryGetComponent(out Lava _)) Die();
        else TouchDanger(other);
    }

    // A power-up touched while it was still rising out of its block gets picked up once it's ready.
    // Dangers keep hurting while you stay in them, once the blinking after a hit is over.
    void OnTriggerStay2D(Collider2D other)
    {
        if (dead || frozen) return;
        if (other.TryGetComponent(out PowerUp powerUp)) powerUp.Collect(this);
        else TouchDanger(other);
    }

    // Things you pass through instead of bumping into: projectiles, sparks, ghosts and the boss.
    void TouchDanger(Collider2D other)
    {
        if (other.TryGetComponent(out Hazard _)) Hurt();
        else if (other.TryGetComponent(out Boss boss)) boss.Touch(this);
        else if (other.TryGetComponent(out Enemy ghost) && !ghost.IsDead)
        {
            if (!HasStar) Hurt();
            else
            {
                ghost.Kill();
                Game.Instance.AddScore(200);
            }
        }
    }

    public Bounds Bounds => col.bounds;

    // 1 when facing right, -1 when facing left.
    public float Facing => sprite.flipX ? -1f : 1f;

    // Bounces up off something stomped (the boss uses this).
    public void Bounce() => body.linearVelocity = new Vector2(body.linearVelocity.x, StompBounce);

    public void PowerUp(PowerUpKind kind)
    {
        Game.Instance.AddScore(1000);
        if (kind == PowerUpKind.Star)
        {
            starUntil = Time.time + StarTime;
            if (starGlow != null) StopCoroutine(starGlow);
            starGlow = StartCoroutine(StarGlow());
            return;
        }
        var target = kind == PowerUpKind.Pepper ? PowerLevel.Fire : PowerLevel.Big;
        if (target > level && !transforming) StartCoroutine(ChangeLevel(target));
    }

    // Cycles through rainbow colors while the star lasts, faster near the end as a warning.
    IEnumerator StarGlow()
    {
        while (HasStar && !dead)
        {
            float speed = starUntil - Time.time < 2f ? 8f : 3f;
            sprite.color = Color.HSVToRGB(Time.time * speed % 1f, 0.6f, 1f);
            yield return null;
        }
        sprite.color = Color.white;
        starGlow = null;
    }

    // Used by hidden blocks: true when the player is jumping up into the block from underneath.
    public bool IsJumpingUnder(Bounds block)
    {
        var b = col.bounds;
        float overlap = Mathf.Min(b.max.x, block.max.x) - Mathf.Max(b.min.x, block.min.x);
        return !dead && body.linearVelocity.y > 0f && b.min.y < block.min.y - 0.2f && overlap > 0.2f;
    }

    // Stops the jump right below a block that just appeared over the player's head.
    public void BumpHead(float ceiling)
    {
        float overlap = col.bounds.max.y - ceiling;
        if (overlap > 0f) body.position += Vector2.down * overlap;
        body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
    }

    // Small players die; big ones shrink and blink for a moment.
    public void Hurt()
    {
        if (transforming || HasStar || Time.time < invincibleUntil) return;
        if (level == PowerLevel.Small)
        {
            Die();
            return;
        }
        StartCoroutine(ChangeLevel(PowerLevel.Small));
        StartCoroutine(Invincibility());
    }

    // Pauses the game briefly while the player flickers between the old and new look.
    IEnumerator ChangeLevel(PowerLevel target)
    {
        transforming = true;
        Time.timeScale = 0f;
        var from = level;
        for (int i = 0; i < 9; i++)
        {
            sprite.sprite = SpriteFor(i % 2 == 0 ? target : from, false);
            yield return new WaitForSecondsRealtime(0.08f);
        }
        SetLevel(target);
        Time.timeScale = 1f;
        transforming = false;
    }

    // After shrinking, enemies pass through the blinking player for a moment.
    IEnumerator Invincibility()
    {
        invincibleUntil = Time.time + InvincibleTime;
        var enemies = FindObjectsByType<Enemy>();
        foreach (var e in enemies) Physics2D.IgnoreCollision(col, e.GetComponent<Collider2D>(), true);

        while (Time.time < invincibleUntil && !dead)
        {
            sprite.enabled = !sprite.enabled;
            yield return new WaitForSeconds(0.08f);
        }
        sprite.enabled = true;
        foreach (var e in enemies)
            if (e != null) Physics2D.IgnoreCollision(col, e.GetComponent<Collider2D>(), false);
    }

    void SetLevel(PowerLevel value)
    {
        level = value;
        sprite.sprite = SpriteFor(level, false);
        // The transform sits at the player's feet, so only the collider's height changes.
        col.size = IsBig ? new Vector2(0.8f, 1.9f) : new Vector2(0.7f, 0.94f);
        col.offset = new Vector2(0f, col.size.y / 2f);
    }

    public void Freeze()
    {
        frozen = true;
        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Kinematic;
        sprite.sprite = SpriteFor(level, false);
        sprite.enabled = true;
    }

    void Die()
    {
        dead = true;
        Time.timeScale = 1f;
        col.enabled = false;
        body.gravityScale = NormalGravity;
        body.linearVelocity = new Vector2(0f, 14f);
        sprite.flipY = true;
        sprite.sortingOrder = 20;
        sprite.enabled = true;
        sprite.color = Color.white;
        Game.Instance.PlayerDied();
    }
}
