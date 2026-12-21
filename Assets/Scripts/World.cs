using System.Collections.Generic;
using UnityEngine;

/// Spawns, scrolls, collides and recycles street obstacles and loot.
/// Spike = traffic cone, Block = dumpster, Drone = police drone, Coin = dropped loot.
/// Magnet, Shield, Sprint and Double are power-ups (see Game.Collect).
public class World
{
    const int Spike = 0, Block = 1, Drone = 2, Coin = 3;
    public const int Magnet = 4, Shield = 5, Sprint = 6, Double = 7;
    const float PowerUpChance = 0.12f;     // share of patterns that are a power-up
    const float MagnetRange = 4.5f;

    class Item
    {
        public int kind;
        public GameObject go;
        public Transform t;
        public Vector2 half;       // collision half-extents (deliberately smaller than the sprite)
        public float baseY, phase;
    }

    readonly Game game;
    readonly Transform root;
    readonly List<Item> active = new List<Item>();
    readonly Stack<Item>[] pool =
    {
        new Stack<Item>(), new Stack<Item>(), new Stack<Item>(), new Stack<Item>(),
        new Stack<Item>(), new Stack<Item>(), new Stack<Item>(), new Stack<Item>(),
    };
    float untilNext;

    public World(Game game)
    {
        this.game = game;
        root = new GameObject("World").transform;
    }

    public void Clear()
    {
        for (int i = active.Count - 1; i >= 0; i--) Recycle(i);
        untilNext = 12f;
    }

    public void Tick(float dt, Player player)
    {
        float dx = game.Speed * dt;
        float killX = -game.HalfWidth - 4f;
        Vector2 pc = player.Center;
        Vector2 ph = Player.Half * 0.85f;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Item it = active[i];
            Vector3 p = it.t.position;
            p.x -= dx;
            if (it.kind == Drone) p.y = it.baseY + Mathf.Sin(Time.time * 4f + it.phase) * 0.1f;
            if (it.kind == Coin)
            {
                if (game.MagnetActive && Vector2.Distance(p, pc) < MagnetRange)
                {
                    Vector2 pulled = Vector2.MoveTowards(p, pc, 16f * dt);   // loot flies to the Tsotsi
                    p.x = pulled.x;
                    p.y = it.baseY = pulled.y;
                }
                else p.y = it.baseY + Mathf.Sin(Time.time * 5f + it.phase) * 0.08f;
            }
            if (it.kind > Coin)
            {
                p.y = it.baseY + Mathf.Sin(Time.time * 3f) * 0.15f;
                float pulse = 0.8f + Mathf.Sin(Time.time * 8f) * 0.08f;
                it.t.localScale = new Vector3(pulse, pulse, 1f);
            }
            it.t.position = p;

            if (p.x < killX) { Recycle(i); continue; }

            if (Game.Overlap(pc, ph, p, it.half))
            {
                if (it.kind == Coin) { game.AddCoin(); Recycle(i); }
                else if (it.kind > Coin) { game.Collect(it.kind); Recycle(i); }
                else { game.Hit(); if (game.State != Game.GameState.Playing) return; }
            }
        }

        untilNext -= dx;
        if (untilNext <= 0f)
        {
            float width = SpawnPattern(game.HalfWidth + 2f);
            // Gap scales with speed so there is always time to land and react.
            untilNext = width + game.Speed * Random.Range(0.75f, 1.3f);
        }
    }

    /// Spawns one pattern starting at x and returns its width.
    float SpawnPattern(float x)
    {
        float d = game.Distance;
        if (d > 100f && Random.value < PowerUpChance)
        {
            Spawn(Random.Range(Magnet, Double + 1), x + 0.5f, Game.GroundY + 2.2f);   // needs a jump to grab
            return 1f;
        }

        int options = d < 150f ? 2 : d < 300f ? 3 : 4;   // harder patterns unlock with distance

        switch (Random.Range(0, options + 1))
        {
            case 0: // coin arc, a breather
                CoinArc(x + 2.5f, 5, 2.4f);
                return 5f;

            case 3: // tall block: needs a full jump or a double jump
                Spawn(Block, x + 0.5f, Game.GroundY + 0.9f);
                if (Random.value < 0.5f) CoinArc(x + 0.5f, 3, 3.6f);
                return 1f;

            case 4: // drone: stay on the ground and run under it
                float droneX = x + 0.7f;
                Spawn(Drone, droneX, Game.GroundY + 1.75f);
                for (int i = -1; i <= 1; i++) Spawn(Coin, droneX + i * 0.9f, Game.GroundY + 0.5f);
                return 1.4f;

            default: // 1..3 spikes in a row
                int maxSpikes = d < 500f ? 2 : 3;
                int n = Random.Range(1, maxSpikes + 1);
                for (int i = 0; i < n; i++) Spawn(Spike, x + 0.5f + i, Game.GroundY + 0.5f);
                if (Random.value < 0.6f) CoinArc(x + n * 0.5f, 3, 2.6f);
                return n;
        }
    }

    void CoinArc(float centerX, int count, float peak)
    {
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : i / (float)(count - 1);
            float y = Game.GroundY + peak - 1.2f + Mathf.Sin(t * Mathf.PI) * 1.2f;
            Spawn(Coin, centerX + (t - 0.5f) * (count - 1) * 0.9f, y);
        }
    }

    void Spawn(int kind, float x, float y)
    {
        Item it = pool[kind].Count > 0 ? pool[kind].Pop() : Build(kind);
        it.baseY = y;
        it.phase = x;
        it.t.position = new Vector3(x, y, 0f);
        it.go.SetActive(true);
        active.Add(it);
    }

    void Recycle(int index)
    {
        Item it = active[index];
        it.go.SetActive(false);
        active.RemoveAt(index);
        pool[it.kind].Push(it);
    }

    Item Build(int kind)
    {
        var it = new Item { kind = kind };
        switch (kind)
        {
            case Spike:
                it.go = SpriteFactory.Create("Cone", SpriteFactory.Triangle, new Color(1f, 0.55f, 0.15f), new Vector2(1f, 1f), 10, root);
                it.half = new Vector2(0.28f, 0.38f);
                break;
            case Block:
                it.go = SpriteFactory.Create("Dumpster", SpriteFactory.Square, new Color(0.2f, 0.55f, 0.4f), new Vector2(1f, 1.8f), 10, root);
                it.half = new Vector2(0.45f, 0.85f);
                break;
            case Drone:
                it.go = SpriteFactory.Create("PoliceDrone", SpriteFactory.Square, new Color(0.6f, 0.75f, 1f), new Vector2(1.4f, 0.5f), 10, root);
                it.half = new Vector2(0.65f, 0.2f);
                break;
            case Magnet:
                it.go = SpriteFactory.Create("Magnet", SpriteFactory.Circle, new Color(0.95f, 0.3f, 0.85f), new Vector2(0.8f, 0.8f), 12, root);
                it.half = new Vector2(0.5f, 0.5f);
                break;
            case Shield:
                it.go = SpriteFactory.Create("Shield", SpriteFactory.Circle, new Color(0.35f, 0.65f, 1f), new Vector2(0.8f, 0.8f), 12, root);
                it.half = new Vector2(0.5f, 0.5f);
                break;
            case Sprint:
                it.go = SpriteFactory.Create("Sprint", SpriteFactory.Circle, new Color(0.45f, 1f, 0.45f), new Vector2(0.8f, 0.8f), 12, root);
                it.half = new Vector2(0.5f, 0.5f);
                break;
            case Double:
                it.go = SpriteFactory.Create("Double", SpriteFactory.Circle, new Color(1f, 0.95f, 0.55f), new Vector2(0.8f, 0.8f), 12, root);
                it.half = new Vector2(0.5f, 0.5f);
                break;
            default:
                it.go = SpriteFactory.Create("Coin", SpriteFactory.Circle, new Color(1f, 0.85f, 0.3f), new Vector2(0.5f, 0.5f), 12, root);
                it.half = new Vector2(0.35f, 0.35f);
                break;
        }
        if (kind > Coin)
        {
            Sprite icon = kind == Magnet ? SpriteFactory.MagnetIcon : kind == Shield ? SpriteFactory.ShieldIcon
                : kind == Sprint ? SpriteFactory.SprintIcon : SpriteFactory.DoubleIcon;
            SpriteFactory.Create("Icon", icon, new Color(0.08f, 0.08f, 0.12f), new Vector2(0.72f, 0.72f), 13, it.go.transform);
        }
        it.t = it.go.transform;
        return it;
    }
}
