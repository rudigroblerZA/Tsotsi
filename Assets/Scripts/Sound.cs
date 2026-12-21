using System;
using UnityEngine;

/// All audio is synthesised at startup, so the project needs no audio files.
/// Replace any clip with a real recording by assigning a loaded AudioClip instead.
public class Sound
{
    const int Rate = 44100;
    const float Tau = Mathf.PI * 2f;

    readonly AudioSource sfx, music, siren;
    readonly AudioClip jump, doubleJump, coin, die, hit, powerUp;
    readonly System.Random rng = new System.Random(7);

    public Sound(GameObject host)
    {
        sfx = host.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        music = host.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.clip = BuildMusic();
        music.volume = 0.35f;
        music.Play();

        // Two-tone wail. 1.4 s at a 650 Hz average is a whole number of cycles, so it loops cleanly.
        var w = new float[Samples(1.4f)];
        float phase = 0f;
        for (int i = 0; i < w.Length; i++)
        {
            phase += (650f + 250f * Mathf.Sin(Tau * i / w.Length)) / Rate;
            w[i] = Mathf.Sin(phase * Tau) * 0.5f;
        }
        siren = host.AddComponent<AudioSource>();
        siren.playOnAwake = false;
        siren.loop = true;
        siren.clip = Clip("Siren", w);
        siren.volume = 0f;
        siren.Play();

        jump = Clip("Jump", Sweep(new float[Samples(0.16f)], 0, 0.16f, 320f, 640f, 0.35f, 14f, Square));
        doubleJump = Clip("DoubleJump", Sweep(new float[Samples(0.16f)], 0, 0.16f, 480f, 960f, 0.35f, 14f, Square));

        var c = new float[Samples(0.32f)];
        Sweep(c, 0, 0.07f, 988f, 988f, 0.35f, 6f, Sine);
        Sweep(c, Samples(0.07f), 0.25f, 1319f, 1319f, 0.35f, 12f, Sine);
        coin = Clip("Coin", c);

        var d = new float[Samples(0.6f)];
        Sweep(d, 0, 0.6f, 420f, 50f, 0.4f, 5f, Square);
        Noise(d, 0, 0.25f, 0.35f, 14f);
        die = Clip("Die", d);

        var h = new float[Samples(0.2f)];
        Sweep(h, 0, 0.2f, 180f, 70f, 0.45f, 8f, Square);
        Noise(h, 0, 0.1f, 0.3f, 10f);
        hit = Clip("Hit", h);

        var u = new float[Samples(0.5f)];
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < notes.Length; i++)
            Sweep(u, Samples(0.08f * i), 0.25f, notes[i], notes[i], 0.3f, 8f, Triangle);
        powerUp = Clip("PowerUp", u);
    }

    public void Jump(bool isDouble) { sfx.PlayOneShot(isDouble ? doubleJump : jump, 0.7f); }
    public void Coin() { sfx.PlayOneShot(coin, 0.7f); }
    public void PowerUp() { sfx.PlayOneShot(powerUp, 0.8f); }
    public void Hit() { sfx.PlayOneShot(hit, 0.9f); }
    public void Die() { sfx.PlayOneShot(die, 0.9f); }

    /// Music sits lower in the menu and on the game-over screen.
    public void SetIntensity(bool playing, bool chase, float dt)
    {
        siren.volume = Mathf.MoveTowards(siren.volume, !chase ? 0f : playing ? 0.07f : 0.16f, dt * 0.5f);
        music.volume = Mathf.MoveTowards(music.volume, playing ? 0.6f : 0.3f, dt * 1.5f);
    }

    // ---- synthesis helpers ----

    static int Samples(float seconds) { return Mathf.RoundToInt(seconds * Rate); }

    static AudioClip Clip(string name, float[] data)
    {
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Sine(float phase) { return Mathf.Sin(phase * Tau); }
    static float Square(float phase) { return (phase % 1f) < 0.5f ? 0.6f : -0.6f; }
    static float Triangle(float phase) { return 1f - 4f * Mathf.Abs((phase % 1f) - 0.5f); }
    static float Bass(float phase) { return Mathf.Sin(phase * Tau) + 0.4f * Mathf.Sin(phase * Tau * 2f) + 0.25f * Mathf.Sin(phase * Tau * 3f); }

    /// Adds a tone gliding from f0 to f1 with exponential decay. Writes wrap around the buffer so loops stay seamless.
    static float[] Sweep(float[] buf, int start, float dur, float f0, float f1, float vol, float decay, Func<float, float> wave)
    {
        int n = Samples(dur);
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += Mathf.Lerp(f0, f1, t) / Rate;
            float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, i / 80f) * Mathf.Min(1f, (n - i) / 200f); // no clicks
            buf[(start + i) % buf.Length] += wave(phase) * vol * env;
        }
        return buf;
    }

    void Noise(float[] buf, int start, float dur, float vol, float decay)
    {
        int n = Samples(dur);
        for (int i = 0; i < n; i++)
        {
            float env = Mathf.Exp(-decay * i / n) * Mathf.Min(1f, (n - i) / 200f);
            buf[(start + i) % buf.Length] += ((float)rng.NextDouble() * 2f - 1f) * vol * env;
        }
    }

    /// A four-bar loop (Am, F, C, G) at 112 bpm: kick, clap, hats, syncopated bass and an arpeggio.
    AudioClip BuildMusic()
    {
        int step = Mathf.RoundToInt(Rate * 60f / 112f / 4f);   // one sixteenth note
        float stepSec = step / (float)Rate;
        var buf = new float[step * 16 * 4];

        float[] bass = { 110f, 87.31f, 130.81f, 98f };
        float[][] chords =
        {
            new[] { 440f, 523.25f, 659.25f },
            new[] { 349.23f, 440f, 523.25f },
            new[] { 523.25f, 659.25f, 783.99f },
            new[] { 392f, 493.88f, 587.33f },
        };
        int[] arp = { 0, 1, 2, 1 };

        for (int bar = 0; bar < 4; bar++)
        {
            for (int s = 0; s < 16; s++)
            {
                int at = (bar * 16 + s) * step;

                if (s % 4 == 0) Sweep(buf, at, 0.22f, 150f, 45f, 0.55f, 7f, Sine);          // kick
                if (s == 4 || s == 12) Noise(buf, at, 0.14f, 0.16f, 9f);                     // clap
                if (s % 4 == 2) Noise(buf, at, 0.05f, 0.08f, 6f);                            // hat

                if (s == 0 || s == 3 || s == 6 || s == 8 || s == 11 || s == 14)
                    Sweep(buf, at, stepSec * 2f, bass[bar], bass[bar], 0.2f, 4f, Bass);

                if (s % 2 == 0 || s == 7 || s == 15)
                {
                    float f = chords[bar][arp[s % 4]];
                    Sweep(buf, at, stepSec * 2f, f, f, 0.1f, 5f, Triangle);
                }
            }
        }
        return Clip("Music", buf);
    }
}
