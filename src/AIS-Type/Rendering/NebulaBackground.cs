using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

internal sealed class NebulaBackground : IDisposable
{
    private const int Width = 960;
    private const int Height = 540;
    private readonly Texture2D[] skies;
    private readonly Texture2D[] nebulae;
    private readonly Texture2D[] worlds;

    public NebulaBackground(GraphicsDevice device)
    {
        // Painting every sky and world takes seconds on one phone core, long enough for
        // Android to report the app as not responding, so the pixels are made side by side.
        // Only the upload to the graphics device has to happen on this thread.
        int count = Levels.All.Length;
        var skyPixels = new Color[count][];
        var worldPixels = new Color[count][];
        Parallel.For(0, count * 2, job =>
        {
            int level = job % count;
            if (job < count) skyPixels[level] = CreateSky(Levels.All[level], level);
            else worldPixels[level] = CreateWorld(Levels.All[level], level);
        });

        skies = new Texture2D[count];
        for (int level = 0; level < skies.Length; level++)
        {
            skies[level] = new Texture2D(device, Width, Height);
            skies[level].SetData(skyPixels[level]);
        }
        nebulae = new Texture2D[4];
        for (int i = 0; i < nebulae.Length; i++)
        {
            nebulae[i] = ContentFiles.LoadTexture(device, "Backgrounds", $"background-nebula-{i + 1:00}.png");
        }
        worlds = new Texture2D[count];
        for (int level = 0; level < worlds.Length; level++)
        {
            worlds[level] = new Texture2D(device, 320, 320, false, SurfaceFormat.Color);
            worlds[level].SetData(worldPixels[level]);
        }
    }

    public void Draw(SpriteBatch batch, int level, float time)
    {
        int offset = (int)(time * 4) % 960;
        var texture = skies[level];
        batch.Draw(texture, new Rectangle(-offset, 0, 960, 540), Color.White);
        batch.Draw(texture, new Rectangle(960 - offset, 0, 960, 540), Color.White);
        if (level > 0)
        {
            Texture2D nebula = nebulae[(level - 1) % nebulae.Length];
            const int tileWidth = 1200;
            float scroll = time * 7 + (level > 4 ? 480 : 0);
            int tile = (int)(scroll / tileWidth);
            int shift = (int)scroll % tileWidth;
            for (int i = 0; i < 2; i++)
            {
                var destination = new Rectangle(i * tileWidth - shift, -180, tileWidth, 900);
                SpriteEffects flip = (tile + i) % 2 == 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
                Color tint = Color.Lerp(Color.White, Levels.All[level].Accent, 0.18f) * 0.38f;
                batch.Draw(nebula, destination, null, tint, 0, Vector2.Zero, flip, 0);
            }
        }
        float worldX = 790 - (time * 2.2f % 1420);
        float worldSize = 330 + level % 3 * 22;
        batch.Draw(worlds[level], new Rectangle((int)(worldX - worldSize / 2), 50, (int)worldSize, (int)worldSize), Color.White);
    }

    private static Color[] CreateWorld(Level level, int seed)
    {
        const int size = 320;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f - size / 2f) / (size * 0.4f);
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - size / 2f) / (size * 0.4f);
                float distance = MathF.Sqrt(nx * nx + ny * ny);
                if (distance > 1.18f) continue;
                if (distance > 1)
                {
                    float alpha = Math.Clamp((1.18f - distance) / 0.18f, 0, 1) * 0.2f;
                    pixels[y * size + x] = new Color(new Vector4(level.Accent.ToVector3() * alpha, alpha));
                    continue;
                }
                float z = MathF.Sqrt(Math.Max(0, 1 - distance * distance));
                float light = Math.Clamp(0.18f + 0.82f * Math.Max(0, -nx * 0.55f - ny * 0.35f + z * 0.76f), 0, 1);
                float u = (nx + 1) * 0.5f, v = (ny + 1) * 0.5f;
                float terrain = Noise(u, v, 5, 5, seed + 301) * 0.65f + Noise(u, v, 13, 11, seed + 401) * 0.35f;
                float cloud = Noise(u, v, 9, 6, seed + 607);
                Color surface = Color.Lerp(level.Sky, level.Haze, Math.Clamp(terrain * 1.25f, 0, 1));
                surface = Color.Lerp(surface, level.Accent, Math.Clamp((cloud - 0.53f) * 0.65f, 0, 0.22f));
                float rim = MathF.Pow(1 - z, 3) * 0.3f;
                Vector3 rgb = surface.ToVector3() * (0.32f + light * 0.72f) + level.Accent.ToVector3() * rim;
                pixels[y * size + x] = new Color(new Vector4(Vector3.Clamp(rgb, Vector3.Zero, Vector3.One), 1f));
            }
        }
        return pixels;
    }

    private static Color[] CreateSky(Level level, int seed)
    {
        var pixels = new Color[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            float vertical = y / (float)Height;
            for (int x = 0; x < Width; x++)
            {
                float nx = x / (float)Width;
                float cloud = Noise(nx, vertical, 4, 3, seed) * 0.53f
                            + Noise(nx, vertical, 8, 6, seed + 41) * 0.28f
                            + Noise(nx, vertical, 16, 12, seed + 79) * 0.13f
                            + Noise(nx, vertical, 32, 24, seed + 113) * 0.06f;
                float band = MathF.Exp(-MathF.Pow((vertical - 0.52f - 0.16f * MathF.Sin(nx * MathF.Tau)) * 3.2f, 2));
                float cloudLight = Math.Clamp((cloud - 0.32f) * 1.4f, 0, 1) * band;
                Color baseColor = Color.Lerp(level.Sky, level.Haze, 0.12f + cloudLight * 0.65f);
                baseColor = Color.Lerp(baseColor, level.Accent, cloudLight * cloudLight * 0.12f);
                // Aurora ribbon and horizon glow deepen the sky
                float aurora = MathF.Exp(-MathF.Pow((vertical - 0.3f - 0.07f * MathF.Sin(nx * MathF.Tau * 2 + seed)) * 9f, 2));
                baseColor = Color.Lerp(baseColor, level.Accent, aurora * 0.1f);
                float horizon = MathF.Exp(-MathF.Pow((vertical - 0.87f) * 5f, 2));
                baseColor = Color.Lerp(baseColor, level.Haze, horizon * 0.35f);
                float vignette = 0.72f + 0.28f * MathF.Sin(vertical * MathF.PI);
                Color result = baseColor * vignette;
                if (Hash(x, y, seed + 501) > 0.9988f && cloud < 0.67f)
                    result = Color.Lerp(result, Color.White, 0.4f + 0.4f * Hash(x, y, seed + 97));
                pixels[y * Width + x] = new Color(result.R, result.G, result.B, byte.MaxValue);
            }
        }
        return pixels;
    }

    private static float Noise(float x, float y, int cellsX, int cellsY, int seed)
    {
        float gx = x * cellsX, gy = y * cellsY;
        int ix = (int)gx, iy = (int)gy;
        float fx = gx - ix, fy = gy - iy;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        float a = MathHelper.Lerp(Hash(ix % cellsX, iy, seed), Hash((ix + 1) % cellsX, iy, seed), fx);
        float b = MathHelper.Lerp(Hash(ix % cellsX, iy + 1, seed), Hash((ix + 1) % cellsX, iy + 1, seed), fx);
        return MathHelper.Lerp(a, b, fy);
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            n = (n ^ (n >> 13)) * 1274126177u;
            return (n ^ (n >> 16)) / (float)uint.MaxValue;
        }
    }

    public void Dispose()
    {
        foreach (Texture2D sky in skies) sky.Dispose();
        foreach (Texture2D nebula in nebulae) nebula.Dispose();
        foreach (Texture2D world in worlds) world.Dispose();
    }
}
