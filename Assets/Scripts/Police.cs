using UnityEngine;

/// The police van on the Tsotsi's tail. Its distance shows his lead: every stumble brings it closer
/// and when it reaches him he is busted.
public class Police
{
    readonly Game game;
    readonly Transform root;
    readonly SpriteRenderer red, blue;
    float x;

    public Police(Game game)
    {
        this.game = game;
        root = new GameObject("Police").transform;
        Part("Body", SpriteFactory.Square, new Color(0.92f, 0.93f, 0.96f), 0f, 0.65f, 2.6f, 0.7f, 15);
        Part("Stripe", SpriteFactory.Square, new Color(0.15f, 0.3f, 0.75f), 0f, 0.6f, 2.6f, 0.18f, 16);
        Part("Cabin", SpriteFactory.Square, new Color(0.92f, 0.93f, 0.96f), -0.2f, 1.25f, 1.6f, 0.5f, 15);
        Part("Window", SpriteFactory.Square, new Color(0.2f, 0.25f, 0.4f), 0.25f, 1.25f, 0.55f, 0.34f, 16);
        Part("WheelBack", SpriteFactory.Circle, new Color(0.08f, 0.08f, 0.1f), -0.8f, 0.28f, 0.56f, 0.56f, 17);
        Part("WheelFront", SpriteFactory.Circle, new Color(0.08f, 0.08f, 0.1f), 0.8f, 0.28f, 0.56f, 0.56f, 17);
        red = Part("LightRed", SpriteFactory.Square, Color.red, -0.45f, 1.6f, 0.4f, 0.2f, 16);
        blue = Part("LightBlue", SpriteFactory.Square, Color.blue, 0.05f, 1.6f, 0.4f, 0.2f, 16);
        x = -30f;
        Apply(0f);
    }

    SpriteRenderer Part(string name, Sprite sprite, Color color, float px, float py, float w, float h, int order)
    {
        var go = SpriteFactory.Create(name, sprite, color, new Vector2(w, h), order, root);
        go.transform.localPosition = new Vector3(px, py, 0f);
        return go.GetComponent<SpriteRenderer>();
    }

    public void Tick(float dt, Game.GameState state, float lead)
    {
        float target;
        if (state == Game.GameState.Menu) target = -game.HalfWidth - 3f;          // out of sight
        else if (state == Game.GameState.Playing)
            target = Mathf.Lerp(game.PlayerX - 1.9f, -game.HalfWidth + 0.3f, lead);  // bumper-close .. screen edge
        else target = game.PlayerX - 1.2f;                                         // busted

        x = Mathf.MoveTowards(x, target, (state == Game.GameState.Dead ? 14f : 5f) * dt);
        Apply(state == Game.GameState.Playing ? Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.04f : 0f);

        bool flash = Mathf.Repeat(Time.time, 0.3f) < 0.15f;
        red.color = flash ? new Color(1f, 0.15f, 0.15f) : new Color(0.3f, 0.05f, 0.05f);
        blue.color = flash ? new Color(0.05f, 0.08f, 0.35f) : new Color(0.25f, 0.45f, 1f);
    }

    void Apply(float bounce)
    {
        root.position = new Vector3(x, Game.GroundY + bounce, 0f);
    }
}
