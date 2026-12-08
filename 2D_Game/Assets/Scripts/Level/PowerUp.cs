using System.Collections;
using UnityEngine;

public enum PowerUpKind
{
    Berry,  // makes the player big; slides along the ground
    Pepper, // gives fireballs; stays where it appeared
    Star,   // a few seconds of invincibility; bounces around
}

// A power-up that rises out of its block, then moves according to its kind,
// turning around at walls and falling off ledges.
public class PowerUp : MonoBehaviour
{
    const float Gravity = 39f;
    const float RiseTime = 0.6f;
    const float StarBounce = 13f;

    public PowerUpKind Kind;

    Rigidbody2D body;
    Collider2D col;
    float direction = 1f, verticalSpeed;
    bool rising = true, collected;

    // Creates a power-up at the given position; it rises one tile from there and then moves on its own.
    // Used by bonus blocks and the admin panel.
    public static PowerUp Spawn(Transform parent, Vector2 position, PowerUpKind kind)
    {
        var go = new GameObject(kind.ToString());
        go.transform.SetParent(parent);
        go.transform.position = position;
        var sprite = kind switch
        {
            PowerUpKind.Pepper => PixelArt.Pepper,
            PowerUpKind.Star => PixelArt.Star,
            _ => PixelArt.Berry,
        };
        // Drawn behind blocks so it looks like it comes out of them.
        PixelArt.AddRenderer(go, sprite, -1);
        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        // The pepper never moves; without this it could fall asleep and stop reporting the player standing in it.
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.8f, 0.8f);
        box.isTrigger = true;
        var powerUp = go.AddComponent<PowerUp>();
        powerUp.Kind = kind;
        return powerUp;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
    }

    IEnumerator Start()
    {
        var start = transform.position;
        var end = start + Vector3.up;
        for (float t = 0f; t < RiseTime; t += Time.deltaTime)
        {
            body.position = Vector3.Lerp(start, end, t / RiseTime);
            yield return null;
        }
        body.position = end;
        rising = false;
    }

    void FixedUpdate()
    {
        if (rising || Kind == PowerUpKind.Pepper) return;
        float dt = Time.fixedDeltaTime;
        var pos = body.position;

        float dx = direction * (Kind == PowerUpKind.Star ? 4f : 3f) * dt;
        if (Mover.Blocked(col, Vector2.right * direction, Mathf.Abs(dx), out _)) direction = -direction;
        else pos.x += dx;

        verticalSpeed -= Gravity * dt;
        float dy = verticalSpeed * dt;
        if (dy < 0f && Mover.Blocked(col, Vector2.down, -dy, out float distance))
        {
            pos.y -= distance;
            // The star keeps bouncing; the berry just lands.
            verticalSpeed = Kind == PowerUpKind.Star ? StarBounce : 0f;
        }
        else if (dy > 0f && Mover.Blocked(col, Vector2.up, dy, out _)) verticalSpeed = 0f;
        else pos.y += dy;

        body.MovePosition(pos);
        if (pos.y < -3f) Destroy(gameObject);
    }

    // Called on enter and every frame of overlap, so touching it while it's still rising
    // collects it as soon as it finishes; the flag stops a double pickup in the same frame.
    public void Collect(PlayerController player)
    {
        if (rising || collected) return;
        collected = true;
        player.PowerUp(Kind);
        Destroy(gameObject);
    }
}
