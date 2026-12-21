using UnityEngine;

/// The runner. Stays at a fixed screen x; the world scrolls past it.
public class Player
{
    const float Gravity = 45f;
    const float JumpVelocity = 15.5f;
    const float DoubleJumpVelocity = 13f;
    const float JumpBuffer = 0.12f;        // a tap just before landing still jumps

    public static readonly Vector2 Half = new Vector2(0.4f, 0.5f);
    public Vector2 Center { get { return new Vector2(game.PlayerX, y); } }
    public bool Grounded { get; private set; }

    readonly Game game;
    readonly Transform body;
    readonly SpriteRenderer sprite;
    readonly GameObject shieldRing;
    readonly Color color = new Color(0.3f, 0.95f, 0.9f);
    float y, vy, buffer, angle;
    int jumpsLeft;

    public Player(Game game)
    {
        this.game = game;
        var go = SpriteFactory.Create("Player", SpriteFactory.Square, color, Half * 2f, 20);
        body = go.transform;
        sprite = go.GetComponent<SpriteRenderer>();
        // Balaclava, eye slit and a loot bag on his back. Child sizes are relative to the body.
        var dark = new Color(0.08f, 0.08f, 0.12f);
        SpriteFactory.Create("Mask", SpriteFactory.Square, dark, new Vector2(1f, 0.4f), 21, body)
            .transform.localPosition = new Vector3(0f, 0.3f, 0f);
        SpriteFactory.Create("Eyes", SpriteFactory.Square, Color.white, new Vector2(0.45f, 0.1f), 22, body)
            .transform.localPosition = new Vector3(0.22f, 0.3f, 0f);
        SpriteFactory.Create("LootBag", SpriteFactory.Circle, new Color(0.75f, 0.6f, 0.35f), new Vector2(0.75f, 0.6f), 19, body)
            .transform.localPosition = new Vector3(-0.6f, -0.05f, 0f);
        shieldRing = SpriteFactory.Create("ShieldRing", SpriteFactory.Circle, new Color(0.35f, 0.65f, 1f, 0.35f), new Vector2(2.1f, 1.7f), 18, body);
        shieldRing.SetActive(false);
        Reset();
    }

    public void SetShield(bool on) { shieldRing.SetActive(on); }

    public void Reset()
    {
        y = Game.GroundY + Half.y;
        vy = 0f;
        angle = 0f;
        buffer = 0f;
        jumpsLeft = 2;
        Grounded = true;
        sprite.color = color;
        Apply();
    }

    public void Flicker(bool dim)
    {
        sprite.color = dim ? new Color(color.r, color.g, color.b, 0.35f) : color;
    }

    public void Die()
    {
        vy = 12f;
        Grounded = false;
        sprite.color = new Color(1f, 0.4f, 0.45f);
    }

    /// control: read input. solid: land on the ground (off while the dead player falls away).
    public void Tick(float dt, bool control, bool solid)
    {
        if (control)
        {
            if (Game.TapDown) buffer = JumpBuffer; else buffer -= dt;

            if (buffer > 0f && jumpsLeft > 0)
            {
                game.Sound.Jump(jumpsLeft < 2);
                vy = jumpsLeft == 2 ? JumpVelocity : DoubleJumpVelocity;
                jumpsLeft--;
                buffer = 0f;
                Grounded = false;
            }

            // Releasing early cuts the jump short, so a quick tap is a short hop.
            if (!Game.TapHeld && vy > 0f) vy -= Gravity * 1.2f * dt;
        }

        vy -= Gravity * dt;
        y += vy * dt;

        float floor = Game.GroundY + Half.y;
        if (solid && y <= floor)
        {
            y = floor;
            vy = 0f;
            Grounded = true;
            jumpsLeft = 2;
        }

        if (Grounded)
            angle = Mathf.MoveTowardsAngle(angle, Mathf.Round(angle / 90f) * 90f, 720f * dt);
        else
            angle -= 400f * dt;

        Apply();
    }

    void Apply()
    {
        body.position = new Vector3(game.PlayerX, y, 0f);
        body.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
