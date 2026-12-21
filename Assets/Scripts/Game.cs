using UnityEngine;

/// Entry point and game loop. Spawns itself on play, builds the whole scene in code,
/// and drives the player, world and background each frame.
public class Game : MonoBehaviour
{
    public enum GameState { Menu, Playing, Dead }

    public const float GroundY = -3f;      // world y of the ground surface
    const float StartSpeed = 8f;           // units / second
    const float MaxSpeed = 18f;
    const float Acceleration = 0.12f;      // units / second^2
    const int LootValue = 10;             // rand per pickup
    const float HitCost = 0.4f;            // lead lost per stumble (lead runs 1 = safe .. 0 = caught)
    const float LeadRecovery = 0.03f;      // lead regained per second of clean running
    const float StumbleTime = 1f;          // seconds of immunity after a stumble
    const float MagnetTime = 8f;           // seconds the loot magnet lasts
    const float DoubleTime = 10f;          // seconds loot is worth double
    const string MuteKey = "muted";

    public GameState State { get; private set; }
    public float Speed { get; private set; }
    public float Distance { get; private set; }
    public float HalfWidth { get { return cam.orthographicSize * cam.aspect; } }
    public float PlayerX { get { return -HalfWidth * 0.55f; } }

    Camera cam;
    Player player;
    World world;
    Parallax parallax;
    Police police;
    public Sound Sound { get; private set; }
    int coins, lastRank = -1;             // lastRank: where the latest run landed on the board
    Leaderboard board;
    bool enteringName;                     // the busted screen is asking for a name
    string nameInput = "";
    bool paused, newBest, muted;
    static Rect muteRect, pauseRect;       // in GUI coordinates (origin top-left)
    float deadTimer, lead, invulnerable, magnetTimer, doubleTimer, bannerTimer;
    bool shield;
    string banner = "";
    Color bannerColor;

    public bool MagnetActive { get { return magnetTimer > 0f; } }
    GUIStyle big, small, tiny;
    int styleHeight;

    // Taps on the HUD buttons never count as game input.
    public static bool TapDown { get { return (Input.GetMouseButtonDown(0) && !Over(muteRect) && !Over(pauseRect)) || Input.GetKeyDown(KeyCode.Space); } }
    static bool Over(Rect r)
    {
        return r.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
    }

    void SetMuted(bool value)
    {
        muted = value;
        AudioListener.volume = muted ? 0f : 1f;
        PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
    }
    public static bool TapHeld { get { return Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space); } }

    int Loot { get { return coins * LootValue; } }
    int Score { get { return (int)Distance + Loot; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.11f, 0.20f);

        SpriteFactory.Create("Ground", SpriteFactory.Square, new Color(0.16f, 0.17f, 0.28f),
            new Vector2(200f, 10f), 5).transform.position = new Vector3(0f, GroundY - 5f, 0f);

        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        Sound = new Sound(gameObject);

        parallax = new Parallax(this);
        world = new World(this);
        player = new Player(this);
        police = new Police(this);

        board = new Leaderboard();
        SetMuted(PlayerPrefs.GetInt(MuteKey, 0) == 1);
        State = GameState.Menu;
        Speed = 2f;
    }

    void StartRun()
    {
        world.Clear();
        player.Reset();
        coins = 0;
        Distance = 0f;
        Speed = StartSpeed;
        newBest = false;
        lastRank = -1;
        lead = 1f;
        invulnerable = 0f;
        magnetTimer = 0f;
        doubleTimer = 0f;
        bannerTimer = 0f;
        shield = false;
        player.SetShield(false);
        State = GameState.Playing;
    }

    public void AddCoin() { coins += doubleTimer > 0f ? 2 : 1; Sound.Coin(); }

    /// Power-up pickups. Magnet pulls loot in, Shield soaks up one stumble, Sprint shakes the van off,
    /// Double makes each loot pickup count twice.
    public void Collect(int kind)
    {
        Sound.PowerUp();
        bannerTimer = 1.6f;
        if (kind == World.Magnet)
        {
            magnetTimer = MagnetTime;
            banner = "LOOT MAGNET!";
            bannerColor = new Color(0.95f, 0.3f, 0.85f);
        }
        else if (kind == World.Shield)
        {
            shield = true;
            player.SetShield(true);
            banner = "SHIELD!";
            bannerColor = new Color(0.35f, 0.65f, 1f);
        }
        else if (kind == World.Double)
        {
            doubleTimer = DoubleTime;
            banner = "DOUBLE LOOT!";
            bannerColor = new Color(1f, 0.95f, 0.55f);
        }
        else
        {
            lead = 1f;
            banner = "SECOND WIND! THE VAN DROPS BACK";
            bannerColor = new Color(0.45f, 1f, 0.45f);
        }
    }

    /// Hitting an obstacle makes the Tsotsi stumble and lets the van gain. No lead left means busted.
    public void Hit()
    {
        if (State != GameState.Playing || invulnerable > 0f) return;
        if (shield)
        {
            shield = false;
            player.SetShield(false);
            invulnerable = StumbleTime;
            Sound.Hit();
            return;
        }
        lead -= HitCost;
        if (lead <= 0f) { Kill(); return; }
        invulnerable = StumbleTime;
        Sound.Hit();
    }

    void Kill()
    {
        if (State != GameState.Playing) return;
        State = GameState.Dead;
        deadTimer = 0f;
        player.Die();
        Sound.Die();
        lastRank = board.Submit(Score, (int)Distance, Loot);   // saved at once under the last-used name
        enteringName = lastRank >= 0;
        nameInput = board.LastName;
        if (lastRank == 0)
        {
            newBest = true;
            PlayerPrefs.Save();
        }
    }

    void OnApplicationPause(bool isPaused)
    {
        if (isPaused && State == GameState.Playing) paused = true;
    }

    void Update()
    {
        // Mute button: top centre, inside the safe area.
        Rect safe = Screen.safeArea;
        float h = Screen.height * 0.1f, w = h * 4.4f;
        float pw = h * 3.2f, gap = h * 0.25f, top = Screen.height - safe.yMax + Screen.height * 0.03f;
        float left = safe.center.x - (w + gap + pw) / 2f;
        muteRect = new Rect(left, top, w, h);
        // The pause button only exists during a run; elsewhere that spot is an ordinary tap.
        pauseRect = State == GameState.Playing ? new Rect(left + w + gap, top, pw, h) : new Rect(0f, 0f, 0f, 0f);
        if (Input.GetMouseButtonDown(0) && Over(muteRect)) SetMuted(!muted);
        if (Input.GetMouseButtonDown(0) && Over(pauseRect)) paused = !paused;
        AudioListener.pause = paused;

        if (paused)
        {
            if (TapDown) paused = false;
            return;
        }

        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);

        switch (State)
        {
            case GameState.Menu:
                player.Tick(dt, false, true);
                if (TapDown) StartRun();
                break;

            case GameState.Playing:
                Speed = Mathf.Min(MaxSpeed, Speed + Acceleration * dt);
                Distance += Speed * dt;
                invulnerable -= dt;
                magnetTimer -= dt;
                doubleTimer -= dt;
                bannerTimer -= dt;
                lead = Mathf.Min(1f, lead + LeadRecovery * dt);
                player.Flicker(invulnerable > 0f && Mathf.Repeat(Time.time, 0.16f) < 0.08f);
                player.Tick(dt, true, true);
                world.Tick(dt, player);
                break;

            case GameState.Dead:
                Speed = Mathf.MoveTowards(Speed, 0f, 30f * dt);
                deadTimer += dt;
                player.Tick(dt, false, false);
                if (deadTimer > 0.6f && !enteringName && TapDown) StartRun();
                break;
        }

        police.Tick(dt, State, lead);
        Sound.SetIntensity(State == GameState.Playing, State != GameState.Menu, dt);
        parallax.Tick(Speed * dt);
    }

    void OnGUI()
    {
        if (big == null || styleHeight != Screen.height)
        {
            styleHeight = Screen.height;
            big = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 8, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            tiny = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            small = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        // Keep the HUD clear of notches and rounded corners.
        Rect sa = Screen.safeArea;
        float pad = Screen.height * 0.03f;
        var area = new Rect(sa.x + pad, Screen.height - sa.yMax + pad, sa.width - pad * 2f, sa.height - pad * 2f);
        float line = small.fontSize * 1.4f;

        if (State != GameState.Menu)
        {
            small.alignment = TextAnchor.UpperLeft;
            Label(new Rect(area.x, area.y, area.width, line), (int)Distance + " m", small, Color.white);
            small.alignment = TextAnchor.UpperRight;
            Label(new Rect(area.x, area.y, area.width, line), "R " + Loot, small, new Color(1f, 0.85f, 0.3f));
            small.alignment = TextAnchor.MiddleCenter;
        }

        GUI.Box(muteRect, GUIContent.none);
        Label(muteRect, muted ? "SOUND OFF" : "SOUND ON", small, muted ? new Color(1f, 0.4f, 0.45f) : Color.white);

        if (State == GameState.Playing)
        {
            string status = (MagnetActive ? "MAGNET " + Mathf.CeilToInt(magnetTimer) + "s   " : "")
                + (doubleTimer > 0f ? "x2 LOOT " + Mathf.CeilToInt(doubleTimer) + "s   " : "") + (shield ? "SHIELD" : "");
            small.alignment = TextAnchor.UpperLeft;
            Label(new Rect(area.x, area.y + line, area.width, line), status, small, new Color(0.75f, 0.8f, 0.95f));
            small.alignment = TextAnchor.MiddleCenter;
            if (bannerTimer > 0f && !paused)
                Label(new Rect(area.x, area.y + area.height * 0.22f, area.width, line), banner, small, bannerColor);

            GUI.Box(pauseRect, GUIContent.none);
            Label(pauseRect, paused ? "RESUME" : "PAUSE", small, Color.white);
        }

        var mid = new Rect(area.x, area.y + area.height * 0.2f, area.width, big.fontSize * 1.4f);
        var sub1 = new Rect(area.x, mid.yMax, area.width, line);
        var sub2 = new Rect(area.x, sub1.yMax, area.width, line);
        var sub3 = new Rect(area.x, sub2.yMax, area.width, line);

        if (paused)
        {
            Label(mid, "PAUSED", big, Color.white);
            Label(sub1, "Tap to resume", small, Color.white);
        }
        else if (State == GameState.Menu)
        {
            Label(mid, "TSOTSI", big, new Color(0.3f, 0.95f, 0.9f));
            Label(sub1, "Jozi, midnight. The job is done. Now outrun the cops.", small, Color.white);
            Label(sub2, "Tap to jump, tap again to double jump. Every stumble lets the van gain.", small, new Color(0.75f, 0.8f, 0.95f));
            Label(sub3, "Tap to start", small, new Color(1f, 0.85f, 0.3f));
            DrawBoard(area.x, sub3.yMax, area.width, 3, -1);
        }
        else if (State == GameState.Dead)
        {
            Label(mid, newBest ? "BUSTED — NEW BEST!" : "BUSTED!", big, new Color(1f, 0.4f, 0.45f));
            Label(sub1, "Score " + Score + "   ·   " + (int)Distance + " m   ·   Loot R " + Loot, small, Color.white);
            if (enteringName)
            {
                DrawNameEntry(area, sub1.yMax, line);
                return;
            }
            float end = DrawBoard(area.x, sub1.yMax, area.width, Leaderboard.Size, lastRank);
            if (deadTimer > 0.6f) Label(new Rect(area.x, end, area.width, line), "Tap to run again", small, new Color(1f, 0.85f, 0.3f));
        }
    }

    /// Name prompt for a run that made the board. Tapping the field opens the phone keyboard.
    void DrawNameEntry(Rect area, float y, float line)
    {
        Label(new Rect(area.x, y, area.width, line), "You made the board at #" + (lastRank + 1) + ". Enter your name:", small, new Color(1f, 0.85f, 0.3f));
        y += line * 1.2f;

        var fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = small.fontSize, alignment = TextAnchor.MiddleCenter };
        var buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = small.fontSize, fontStyle = FontStyle.Bold };
        float fieldWidth = Screen.height * 0.7f, buttonWidth = Screen.height * 0.3f, gap = Screen.height * 0.03f, h = line * 1.3f;
        float left = area.center.x - (fieldWidth + gap + buttonWidth) / 2f;

        nameInput = Leaderboard.Clean(GUI.TextField(new Rect(left, y, fieldWidth, h), nameInput, Leaderboard.MaxNameLength, fieldStyle));
        if (GUI.Button(new Rect(left + fieldWidth + gap, y, buttonWidth, h), "SAVE", buttonStyle))
        {
            board.Rename(lastRank, nameInput);
            enteringName = false;
            deadTimer = 0f;   // brief pause so the SAVE tap can't also start a new run
        }
    }

    /// Draws the top runs from y downwards and returns the y below the last row. The row at highlight is picked out.
    float DrawBoard(float x, float y, float width, int rows, int highlight)
    {
        float h = tiny.fontSize * 1.4f;
        if (board.Entries.Count == 0) return y;
        Label(new Rect(x, y, width, h), "TOP RUNS", tiny, new Color(0.75f, 0.8f, 0.95f));
        y += h;
        for (int i = 0; i < rows && i < board.Entries.Count; i++, y += h)
        {
            Leaderboard.Entry e = board.Entries[i];
            string text = (i + 1) + ".   " + e.name + "   " + e.score + "   (" + e.distance + " m, R " + e.loot + ")" + (i == highlight ? "   < THIS RUN" : "");
            Label(new Rect(x, y, width, h), text, tiny, i == highlight ? new Color(1f, 0.85f, 0.3f) : Color.white);
        }
        return y;
    }

    static void Label(Rect r, string text, GUIStyle style, Color color)
    {
        float o = Mathf.Max(1f, style.fontSize / 16f);
        style.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, style);
        style.normal.textColor = color;
        GUI.Label(r, text, style);
    }

    public static bool Overlap(Vector2 aCenter, Vector2 aHalf, Vector2 bCenter, Vector2 bHalf)
    {
        return Mathf.Abs(aCenter.x - bCenter.x) < aHalf.x + bHalf.x
            && Mathf.Abs(aCenter.y - bCenter.y) < aHalf.y + bHalf.y;
    }
}
