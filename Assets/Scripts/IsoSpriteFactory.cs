// IsoSpriteFactory.cs
//
// Procedurally draws the sprites used by the isometric board (tile diamonds,
// building squares) so the scene has distinct shapes/colors without needing
// imported art. Swap these out for real sprites later — every call site just
// asks for a Sprite by color, so nothing else needs to change.

using System.Collections.Generic;
using UnityEngine;

public static class IsoSpriteFactory {
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    // Matches the TileW:TileH = 2:1 ratio from IsoGridUtil.
    public static Sprite Diamond(Color fill, Color outline) {
        string key = "d:" + ColorUtility.ToHtmlStringRGBA(fill) + ":" + ColorUtility.ToHtmlStringRGBA(outline);
        Sprite existing;
        if (Cache.TryGetValue(key, out existing)) return existing;

        const int w = 128, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                float nx = (x + 0.5f - w / 2f) / (w / 2f);
                float ny = (y + 0.5f - h / 2f) / (h / 2f);
                float d = Mathf.Abs(nx) + Mathf.Abs(ny);
                Color32 c = d > 1.05f ? new Color32(0, 0, 0, 0)
                    : d > 0.9f ? (Color32)outline
                    : (Color32)fill;
                pixels[y * w + x] = c;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
        Cache[key] = sprite;
        return sprite;
    }

    // Rounded square used for the building tiles (pasture/bakery/creamery/shop).
    public static Sprite RoundedSquare(Color fill, Color outline) {
        string key = "s:" + ColorUtility.ToHtmlStringRGBA(fill) + ":" + ColorUtility.ToHtmlStringRGBA(outline);
        Sprite existing;
        if (Cache.TryGetValue(key, out existing)) return existing;

        const int size = 96;
        float half = size / 2f;
        float r = size * 0.28f;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float cx = x + 0.5f - half;
                float cy = y + 0.5f - half;
                float qx = Mathf.Max(Mathf.Abs(cx) - (half - r), 0f);
                float qy = Mathf.Max(Mathf.Abs(cy) - (half - r), 0f);
                float dist = Mathf.Sqrt(qx * qx + qy * qy) - r;
                Color32 c = dist > 0f ? new Color32(0, 0, 0, 0)
                    : dist > -4f ? (Color32)outline
                    : (Color32)fill;
                pixels[y * size + x] = c;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        Cache[key] = sprite;
        return sprite;
    }
}
