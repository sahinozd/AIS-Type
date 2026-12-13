using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// What the fight state looks like on the boss: telegraph charge, hit flash, damage and breakup
internal readonly record struct BossLook(float Charge, float Flash, bool Enraged, bool Critical, Color Glow, float Breakup);

internal sealed class BossSprites : IDisposable
{
    private static readonly string[] Files =
    [
        "oldARIES2.png", "oldCANCER2.png", "oldSCORPIO2.png", "oldGEMINI2.png",
        "oldVIRGO2.png", "oldSAGITTARIUS2.png", "oldLEO2.png", "oldVIRGO2.png",
        "oldCAPRICORN2.png", "oldSCORPIO2.png"
    ];

    private readonly Texture2D[] textures;
    private readonly Color[] palettes;

    public BossSprites(GraphicsDevice device)
    {
        textures = new Texture2D[Files.Length];
        palettes = new Color[Files.Length];
        for (int i = 0; i < Files.Length; i++)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Bosses", Files[i]);
            using FileStream stream = File.OpenRead(path);
            Texture2D texture = Texture2D.FromStream(device, stream);
            // Premultiply so glows and flashes can be layered additively without fringes
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            for (int p = 0; p < pixels.Length; p++)
                pixels[p] = Color.FromNonPremultiplied(pixels[p].R, pixels[p].G, pixels[p].B, pixels[p].A);
            texture.SetData(pixels);
            textures[i] = texture;
            palettes[i] = AverageColor(pixels);
        }
    }

    // The hull's dominant color, used to paint the limbs so they match the artwork
    public Color Palette(int level) => palettes[level];

    private static Color AverageColor(Color[] pixels)
    {
        Vector3 sum = Vector3.Zero;
        int count = 0;
        foreach (Color p in pixels)
        {
            if (p.A < 200) continue;
            sum += p.ToVector3();
            count++;
        }
        Vector3 average = count > 0 ? sum / count : new Vector3(0.5f);
        float peak = Math.Max(average.X, Math.Max(average.Y, average.Z));
        // Normalize to a mid brightness so dark artwork still yields a readable metal
        return new Color(peak > 0 ? average * (0.62f / peak) : average);
    }

    public void Draw(SpriteBatch batch, PixelArt art, Actor boss, int level, float time, BossLook look)
    {
        Texture2D texture = textures[level];
        // The Pipeline Hydra is reactor green; Open Telemetry is a colossal amber watcher
        bool hydra = level == 7;
        bool finale = level == 9;
        Color tint = hydra ? new Color(150, 255, 174) : finale ? new Color(255, 206, 128) : Color.White;
        float pulse = 1 + MathF.Sin(time * (hydra ? 4.4f : finale ? 3.4f : 2.4f) + level)
            * (hydra ? 0.055f : finale ? 0.06f : 0.035f);
        float tilt = MathF.Sin(time * (0.9f + level * 0.07f)) * 0.045f;
        float size = finale ? 580 : 440;
        float scale = size / texture.Width * pulse;
        float rotation = MathHelper.PiOver2 + tilt;
        // A slow hover bob; a damaged boss shudders
        Vector2 center = boss.Position + new Vector2(MathF.Sin(time * 1.1f) * 4, MathF.Sin(time * 1.7f + level) * 7);
        if (look.Enraged) center += new Vector2(MathF.Sin(time * 47) * 1.5f, MathF.Cos(time * 53) * 1.5f);
        // Wing sections flap around their hinges, faster once enraged
        float flap = MathF.Sin(time * (1.7f + level * 0.12f) * (look.Enraged ? 1.6f : 1) + level) * 0.13f;
        // While breaking apart the halves drift away from the hull
        float split = look.Breakup * 28;

        DrawThrusters(art, center, size, time, look);
        DrawBody(batch, texture, center + new Vector2(14, 18), rotation, flap, scale, Color.Black * 0.38f, split);
        if (look.Charge > 0)
            DrawBody(batch, texture, center, rotation, flap, scale * (1.025f + look.Charge * 0.035f),
                PixelArt.Additive(look.Glow, 0.35f + look.Charge * 0.55f), split);
        DrawBody(batch, texture, center, rotation, flap, scale, tint, split);
        if (look.Flash > 0)
            DrawBody(batch, texture, center, rotation, flap, scale, PixelArt.Additive(Color.White, Math.Min(1, look.Flash * 6)), split);
        if (look.Enraged) DrawDamage(art, center, size, time, level, look.Critical);
    }

    private static void DrawBody(SpriteBatch batch, Texture2D texture, Vector2 center, float rotation, float flap,
        float scale, Color tint, float split)
    {
        int w = texture.Width, h = texture.Height;
        int wingWidth = (int)(w * 0.38f);
        DrawPart(batch, texture, center - new Vector2(0, split), new Rectangle(0, 0, wingWidth, h),
            new Vector2(wingWidth, h * 0.5f), rotation, flap, scale, tint);
        DrawPart(batch, texture, center + new Vector2(0, split), new Rectangle(w - wingWidth, 0, wingWidth, h),
            new Vector2(w - wingWidth, h * 0.5f), rotation, -flap, scale, tint);
        int bodyX = (int)(w * 0.3f);
        DrawPart(batch, texture, center, new Rectangle(bodyX, 0, w - bodyX * 2, h),
            new Vector2(w * 0.5f, h * 0.5f), rotation, 0, scale, tint);
    }

    // Engine plumes behind the hull (bosses face left, so the engines are on the right)
    private static void DrawThrusters(PixelArt art, Vector2 center, float size, float time, BossLook look)
    {
        for (int i = -1; i <= 1; i++)
        {
            float flicker = 0.8f + 0.2f * MathF.Sin(time * 27 + i * 2.1f);
            var nozzle = center + new Vector2(size * 0.36f, i * size * 0.13f);
            float length = (48 + MathF.Abs(i) * -12) * flicker * (look.Enraged ? 1.3f : 1);
            art.GlowLine(nozzle, nozzle + new Vector2(length, 0), 14, PixelArt.Additive(new Color(255, 150, 80), 0.75f));
            art.GlowLine(nozzle, nozzle + new Vector2(length * 0.55f, 0), 6, PixelArt.Additive(new Color(255, 236, 200), 0.95f));
        }
    }

    // Battle damage: flickering fires and drifting smoke on a weakened boss
    private static void DrawDamage(PixelArt art, Vector2 center, float size, float time, int level, bool critical)
    {
        int fires = critical ? 6 : 3;
        for (int i = 0; i < fires; i++)
        {
            float ox = ((i * 73 + level * 31) % 100 / 100f - 0.5f) * size * 0.5f;
            float oy = ((i * 41 + level * 17) % 100 / 100f - 0.5f) * size * 0.45f;
            Vector2 at = center + new Vector2(ox, oy);
            float flicker = 0.6f + 0.4f * MathF.Sin(time * 19 + i * 2.7f);
            float rise = (time * 30 + i * 23) % 60;
            art.Glow(at + new Vector2(rise * 0.6f, -rise), 16 + rise * 0.4f, Color.Black * (0.4f * (1 - rise / 60)));
            art.Glow(at, 24 * flicker, PixelArt.Additive(new Color(255, 120, 50), 0.85f));
            art.Glow(at, 8 * flicker, PixelArt.Additive(new Color(255, 230, 170), 1f));
        }
    }

    private static void DrawPart(SpriteBatch batch, Texture2D texture, Vector2 center, Rectangle source,
        Vector2 pivot, float rotation, float extraRotation, float scale, Color tint)
    {
        Vector2 offset = (pivot - new Vector2(texture.Width / 2f, texture.Height / 2f)) * scale;
        var rotated = new Vector2(
            offset.X * MathF.Cos(rotation) - offset.Y * MathF.Sin(rotation),
            offset.X * MathF.Sin(rotation) + offset.Y * MathF.Cos(rotation));
        batch.Draw(texture, center + rotated, source, tint, rotation + extraRotation,
            pivot - new Vector2(source.X, source.Y), scale, SpriteEffects.None, 0);
    }

    public void Dispose()
    {
        foreach (Texture2D texture in textures) texture.Dispose();
    }
}
