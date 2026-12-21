using System.Collections.Generic;
using UnityEngine;

/// Endless scrolling background: two skyline layers plus ground markings, each wrapping around.
public class Parallax
{
    class Layer
    {
        public float factor, gapMin, gapMax, rightEdge;
        public readonly List<Transform> pieces = new List<Transform>();
    }

    readonly Game game;
    readonly List<Layer> layers = new List<Layer>();

    public Parallax(Game game)
    {
        this.game = game;
        var root = new GameObject("Background").transform;
        // factor, colour, width range, height range, gap range, sorting order, sits on (true) or in (false) the ground
        Add(root, 0.12f, new Color(0.14f, 0.15f, 0.27f), 2.5f, 5f, 2.5f, 5.5f, 0f, 1.5f, 0, true);
        Add(root, 0.35f, new Color(0.18f, 0.20f, 0.36f), 1.5f, 3.5f, 1f, 3f, 0.5f, 3f, 1, true);
        Add(root, 1f, new Color(0.22f, 0.24f, 0.40f), 0.8f, 2f, 0.12f, 0.12f, 2f, 5f, 6, false);
    }

    void Add(Transform root, float factor, Color color, float wMin, float wMax, float hMin, float hMax,
             float gapMin, float gapMax, int order, bool above)
    {
        var layer = new Layer { factor = factor, gapMin = gapMin, gapMax = gapMax, rightEdge = -30f };
        while (layer.rightEdge < 30f)
        {
            float w = Random.Range(wMin, wMax), h = Random.Range(hMin, hMax);
            var t = SpriteFactory.Create("Piece", SpriteFactory.Square, color, new Vector2(w, h), order, root).transform;
            float y = above ? Game.GroundY + h / 2f : Game.GroundY - 0.5f - Random.Range(0f, 1.2f);
            t.position = new Vector3(0f, y, 0f);
            Place(layer, t);
            layer.pieces.Add(t);
        }
        layers.Add(layer);
    }

    static void Place(Layer layer, Transform t)
    {
        float w = t.localScale.x;
        float x = layer.rightEdge + Random.Range(layer.gapMin, layer.gapMax) + w / 2f;
        t.position = new Vector3(x, t.position.y, 0f);
        layer.rightEdge = x + w / 2f;
    }

    public void Tick(float dx)
    {
        float leftLimit = -game.HalfWidth - 1f;
        foreach (Layer layer in layers)
        {
            float move = dx * layer.factor;
            layer.rightEdge -= move;
            foreach (Transform t in layer.pieces)
            {
                Vector3 p = t.position;
                p.x -= move;
                t.position = p;
                if (p.x + t.localScale.x / 2f < leftLimit) Place(layer, t);
            }
        }
    }
}
