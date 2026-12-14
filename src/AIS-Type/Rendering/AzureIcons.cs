using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// Official Azure service icons for the rescued resources (and the Open Terrormetry
// target), with procedural fallbacks for services without a bundled icon file.
// The source files are kept unchanged; at load time each icon is cleaned up for
// the dark game scenes: opaque white backgrounds are removed, empty padding is
// trimmed, alpha is premultiplied for BlendState.AlphaBlend, and a smooth mipmap
// chain is built so the large artwork stays crisp at small on-screen sizes.
internal sealed class AzureIcons : IDisposable
{
    private static readonly string?[] Files =
    [
        "azure-logic-apps.png", "azure-api-management.png", "azure-service-bus.png", "azure-functions.png",
        "azure-event-grid.png", "azure-event-hubs.png", "azure-storage.png", "azure-data-factory.png",
        "azure-integration-account.png", "azure-open-telemetry.png"
    ];

    // Largest on-screen size is ~95 logical pixels on a 2x supersampled canvas
    private const int MaxTextureSize = 256;

    private readonly Texture2D?[] textures = new Texture2D?[Files.Length];

    public AzureIcons(GraphicsDevice device)
    {
        for (int i = 0; i < Files.Length; i++)
        {
            if (Files[i] == null) continue;
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Azure", Files[i]!);
            if (!File.Exists(path)) continue;
            using FileStream stream = File.OpenRead(path);
            using Texture2D source = Texture2D.FromStream(device, stream);
            textures[i] = Prepare(device, source);
        }
    }

    public void Draw(SpriteBatch batch, PixelArt art, int level, Vector2 center, float size)
    {
        Texture2D? texture = level >= 0 && level < textures.Length ? textures[level] : null;
        if (texture != null)
        {
            float scale = size / Math.Max(texture.Width, texture.Height);
            batch.Draw(texture, center, null, Color.White, 0,
                new Vector2(texture.Width / 2f, texture.Height / 2f), scale, SpriteEffects.None, 0);
            return;
        }
        float x = center.X, y = center.Y, r = size / 2;
        if (level == 8)
        {
            // Integration Account: blue document with a seal
            art.Box(x - r * 0.7f, y - r, r * 1.4f, r * 2, new Color(0, 120, 212));
            art.Box(x - r * 0.45f, y - r * 0.65f, r * 0.9f, r * 0.2f, Color.White);
            art.Box(x - r * 0.45f, y - r * 0.25f, r * 0.9f, r * 0.2f, Color.White);
            art.Ellipse(x, y + r * 0.45f, r * 0.32f, r * 0.32f, new Color(80, 230, 255));
        }
        else
        {
            // Open Terrormetry emblem: orange rings with an observing core
            art.Ellipse(x, y, r, r, new Color(245, 168, 0));
            art.Ellipse(x, y, r * 0.66f, r * 0.66f, new Color(20, 24, 40));
            art.Ellipse(x, y, r * 0.34f, r * 0.34f, new Color(66, 92, 199));
            art.Ellipse(x - r * 0.1f, y - r * 0.1f, r * 0.12f, r * 0.12f, Color.White);
        }
    }

    // Draws the icon broken into a grid of tumbling shards; burst runs from 0 (intact)
    // to 1 (fully scattered and faded). Returns false when there is no icon texture.
    public bool DrawShards(SpriteBatch batch, int level, Vector2 center, float size, float burst)
    {
        Texture2D? texture = level >= 0 && level < textures.Length ? textures[level] : null;
        if (texture == null) return false;
        const int grid = 4;
        float scale = size / Math.Max(texture.Width, texture.Height);
        float alpha = 1 - burst * burst;
        int cw = texture.Width / grid, ch = texture.Height / grid;
        for (int gy = 0; gy < grid; gy++)
            for (int gx = 0; gx < grid; gx++)
            {
                int w = gx == grid - 1 ? texture.Width - gx * cw : cw;
                int h = gy == grid - 1 ? texture.Height - gy * ch : ch;
                var source = new Rectangle(gx * cw, gy * ch, w, h);
                var local = new Vector2(source.Center.X - texture.Width / 2f, source.Center.Y - texture.Height / 2f) * scale;
                Vector2 direction = local == Vector2.Zero ? Vector2.UnitY : Vector2.Normalize(local);
                int seed = gx * 7 + gy * 13;
                float distance = burst * (90 + seed % 5 * 40);
                var position = center + local + direction * distance + new Vector2(0, burst * burst * 120);
                float spin = burst * (seed % 2 == 0 ? 1 : -1) * (2.5f + seed % 3);
                batch.Draw(texture, position, source, Color.White * alpha, spin,
                    new Vector2(w / 2f, h / 2f), scale * (1 - burst * 0.35f), SpriteEffects.None, 0);
            }
        return true;
    }

    private static Texture2D Prepare(GraphicsDevice device, Texture2D source)
    {
        int w = source.Width, h = source.Height;
        var data = new Color[w * h];
        source.GetData(data);
        var pixels = new Vector4[w * h];
        for (int i = 0; i < data.Length; i++) pixels[i] = data[i].ToVector4();

        RemoveWhiteBackground(pixels, w, h);
        Premultiply(pixels);
        (pixels, w, h) = Trim(pixels, w, h);

        // Downscale to the working size, then derive every mip level from it
        float fit = Math.Min(1f, MaxTextureSize / (float)Math.Max(w, h));
        int tw = Math.Max(1, (int)MathF.Round(w * fit)), th = Math.Max(1, (int)MathF.Round(h * fit));
        Vector4[] level = Resample(pixels, w, h, tw, th);
        var texture = new Texture2D(device, tw, th, true, SurfaceFormat.Color);
        int lw = tw, lh = th;
        for (int mip = 0; mip < texture.LevelCount; mip++)
        {
            if (mip > 0)
            {
                int nw = Math.Max(1, lw >> 1), nh = Math.Max(1, lh >> 1);
                level = Resample(level, lw, lh, nw, nh);
                lw = nw;
                lh = nh;
            }
            var output = new Color[lw * lh];
            for (int i = 0; i < output.Length; i++) output[i] = new Color(level[i]);
            texture.SetData(mip, null, output, 0, output.Length);
        }
        return texture;
    }

    // Some icons carry no real transparency: they are drawn on an opaque white
    // background, or have a fake "transparency" checkerboard baked into the pixels.
    // Both are cleared, and the anti-aliased artwork edges next to them are un-mixed
    // from white so no light fringe remains against the dark scenes.
    private static void RemoveWhiteBackground(Vector4[] pixels, int w, int h)
    {
        var background = new bool[w * h];
        var visited = new bool[w * h];
        int whiteBorder = 0, border = 0;
        for (int x = 0; x < w; x++) { CountBorder(x, 0); CountBorder(x, h - 1); }
        for (int y = 0; y < h; y++) { CountBorder(0, y); CountBorder(w - 1, y); }
        bool opaqueWhiteBackground = whiteBorder >= border / 2;

        for (int i = 0; i < pixels.Length; i++)
        {
            if (visited[i] || !IsLight(pixels[i])) continue;
            List<int> region = Region(i);
            int white = 0, grey = 0;
            bool touchesBorder = false;
            foreach (int p in region)
            {
                Vector4 c = pixels[p];
                if (Math.Min(c.X, Math.Min(c.Y, c.Z)) > 0.985f) white++;
                else if (Math.Max(c.X, Math.Max(c.Y, c.Z)) < 0.97f) grey++;
                int x = p % w, y = p / w;
                if (x == 0 || y == 0 || x == w - 1 || y == h - 1) touchesBorder = true;
            }
            // Two alternating light tones in one region: a baked checkerboard
            bool checkerboard = region.Count >= 16 && white >= region.Count * 0.15f && grey >= region.Count * 0.15f;
            // On an opaque white canvas: everything around the artwork, and large framed panels
            bool canvas = opaqueWhiteBackground && (touchesBorder || region.Count > pixels.Length * 0.12f);
            if (checkerboard || canvas)
                foreach (int p in region) background[p] = true;
        }

        for (int i = 0; i < pixels.Length; i++)
        {
            if (background[i]) { pixels[i] = Vector4.Zero; continue; }
            bool edge = false;
            foreach (int n in Neighbours(i, w, h)) if (background[n]) { edge = true; break; }
            if (!edge) continue;
            // Composited over white: C = a*F + (1-a); pick the least alpha that keeps F valid
            Vector4 c = pixels[i];
            float a = Math.Max(1 - c.X, Math.Max(1 - c.Y, 1 - c.Z));
            if (a <= 0.02f) { pixels[i] = Vector4.Zero; continue; }
            if (a >= 1) continue;
            pixels[i] = new Vector4((c.X - (1 - a)) / a, (c.Y - (1 - a)) / a, (c.Z - (1 - a)) / a, a * c.W);
        }

        void CountBorder(int x, int y)
        {
            border++;
            Vector4 c = pixels[y * w + x];
            if (IsLight(c) && Math.Min(c.X, Math.Min(c.Y, c.Z)) > 0.9f) whiteBorder++;
        }

        List<int> Region(int start)
        {
            var region = new List<int>();
            var stack = new Stack<int>();
            stack.Push(start);
            visited[start] = true;
            while (stack.Count > 0)
            {
                int p = stack.Pop();
                region.Add(p);
                foreach (int n in Neighbours(p, w, h))
                    if (!visited[n] && IsLight(pixels[n])) { visited[n] = true; stack.Push(n); }
            }
            return region;
        }
    }

    // Opaque, near-white and colorless: canvas white or a checkerboard tone
    private static bool IsLight(Vector4 c) =>
        c.W > 0.9f && Math.Min(c.X, Math.Min(c.Y, c.Z)) > 0.88f &&
        Math.Max(c.X, Math.Max(c.Y, c.Z)) - Math.Min(c.X, Math.Min(c.Y, c.Z)) < 0.06f;

    private static IEnumerable<int> Neighbours(int p, int w, int h)
    {
        int x = p % w, y = p / w;
        if (x > 0) yield return p - 1;
        if (x < w - 1) yield return p + 1;
        if (y > 0) yield return p - w;
        if (y < h - 1) yield return p + w;
    }

    private static void Premultiply(Vector4[] pixels)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            Vector4 c = pixels[i];
            pixels[i] = new Vector4(c.X * c.W, c.Y * c.W, c.Z * c.W, c.W);
        }
    }

    // Crop to the visible artwork with a small transparent margin for filtering
    private static (Vector4[] Pixels, int W, int H) Trim(Vector4[] pixels, int w, int h)
    {
        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (pixels[y * w + x].W > 0.03f)
                {
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                }
        if (maxX < 0) return (pixels, w, h);
        int margin = Math.Max(2, Math.Max(maxX - minX, maxY - minY) / 64);
        int nw = maxX - minX + 1 + margin * 2, nh = maxY - minY + 1 + margin * 2;
        var result = new Vector4[nw * nh];
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
                result[(y - minY + margin) * nw + x - minX + margin] = pixels[y * w + x];
        return (result, nw, nh);
    }

    // Area-averaging resample of premultiplied pixels (box filter with partial coverage)
    private static Vector4[] Resample(Vector4[] src, int sw, int sh, int dw, int dh)
    {
        if (sw == dw && sh == dh) return (Vector4[])src.Clone();
        var dst = new Vector4[dw * dh];
        float sx = sw / (float)dw, sy = sh / (float)dh;
        for (int y = 0; y < dh; y++)
        {
            float y0 = y * sy, y1 = y0 + sy;
            for (int x = 0; x < dw; x++)
            {
                float x0 = x * sx, x1 = x0 + sx;
                Vector4 sum = Vector4.Zero;
                float weight = 0;
                for (int yy = (int)y0; yy < Math.Min(sh, (int)MathF.Ceiling(y1)); yy++)
                {
                    float wy = Math.Min(y1, yy + 1) - Math.Max(y0, yy);
                    for (int xx = (int)x0; xx < Math.Min(sw, (int)MathF.Ceiling(x1)); xx++)
                    {
                        float wx = Math.Min(x1, xx + 1) - Math.Max(x0, xx);
                        sum += src[yy * sw + xx] * (wx * wy);
                        weight += wx * wy;
                    }
                }
                dst[y * dw + x] = weight > 0 ? sum / weight : Vector4.Zero;
            }
        }
        return dst;
    }

    public void Dispose()
    {
        foreach (Texture2D? texture in textures) texture?.Dispose();
    }
}
