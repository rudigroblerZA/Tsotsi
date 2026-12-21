using System;
using UnityEngine;

/// Builds the few primitive sprites the game needs at runtime, so the project ships with no art assets.
public static class SpriteFactory
{
    static Sprite square, circle, triangle, magnetIcon, shieldIcon, sprintIcon, doubleIcon;

    public static Sprite Square
    {
        get { if (square == null) square = Build(4, (x, y, n) => true); return square; }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle == null)
                circle = Build(64, (x, y, n) =>
                {
                    float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                    return dx * dx + dy * dy <= n * n / 4f;
                });
            return circle;
        }
    }

    public static Sprite Triangle
    {
        get
        {
            if (triangle == null)
                triangle = Build(64, (x, y, n) => Mathf.Abs(x + 0.5f - n / 2f) <= (n - y) / 2f);
            return triangle;
        }
    }

    // Power-up icons. u and v run from -0.5 to 0.5 across the sprite, v pointing up.

    /// Horseshoe magnet, poles up.
    public static Sprite MagnetIcon
    {
        get
        {
            if (magnetIcon == null)
                magnetIcon = Build(64, (x, y, n) =>
                {
                    float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
                    if (v > 0f) return Mathf.Abs(u) > 0.2f && Mathf.Abs(u) < 0.42f && v < 0.42f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    return r > 0.2f && r < 0.42f;
                });
            return magnetIcon;
        }
    }

    /// Heraldic shield: flat top, tapering to a point.
    public static Sprite ShieldIcon
    {
        get
        {
            if (shieldIcon == null)
                shieldIcon = Build(64, (x, y, n) =>
                {
                    float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
                    if (v > 0.4f || v < -0.45f) return false;
                    float halfWidth = v > 0f ? 0.38f : 0.38f * (1f - Mathf.Pow(-v / 0.45f, 1.5f));
                    return Mathf.Abs(u) < halfWidth;
                });
            return shieldIcon;
        }
    }

    /// Double chevron pointing right, as on a fast-forward button.
    public static Sprite SprintIcon
    {
        get
        {
            if (sprintIcon == null)
                sprintIcon = Build(64, (x, y, n) =>
                {
                    float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
                    if (Mathf.Abs(v) > 0.35f) return false;
                    float back = 0.09f - Mathf.Abs(v) * 0.8f - u, front = back + 0.3f;
                    return (back >= 0f && back < 0.2f) || (front >= 0f && front < 0.2f);
                });
            return sprintIcon;
        }
    }

    /// "x2" in chunky pixel lettering.
    public static Sprite DoubleIcon
    {
        get
        {
            if (doubleIcon == null)
            {
                string[] rows = { ".....###.", "#.#....#.", ".#...###.", "#.#..#...", ".....###." };
                doubleIcon = Build(64, (x, y, n) =>
                {
                    float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
                    int col = Mathf.FloorToInt((u + 0.45f) / 0.1f), row = Mathf.FloorToInt((0.25f - v) / 0.1f);
                    return row >= 0 && row < 5 && col >= 0 && col < 9 && rows[row][col] == '#';
                });
            }
            return doubleIcon;
        }
    }

    static Sprite Build(int n, Func<int, int, int, bool> inside)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = inside(x, y, n) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    public static GameObject Create(string name, Sprite sprite, Color color, Vector2 size, int order, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        return go;
    }
}
