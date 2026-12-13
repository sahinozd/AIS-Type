using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

internal sealed class BossSprites : IDisposable
{
    private static readonly string[] Files =
    [
        "oldARIES2.png", "oldCANCER2.png", "oldSCORPIO2.png", "oldGEMINI2.png",
        "oldVIRGO2.png", "oldSAGITTARIUS2.png", "oldLEO2.png", "oldVIRGO2.png",
        "oldCAPRICORN2.png", "oldSCORPIO2.png"
    ];

    private readonly Texture2D[] textures;

    public BossSprites(GraphicsDevice device)
    {
        textures = new Texture2D[Files.Length];
        for (int i = 0; i < Files.Length; i++)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Bosses", Files[i]);
            using FileStream stream = File.OpenRead(path);
            textures[i] = Texture2D.FromStream(device, stream);
        }
    }

    public void Draw(SpriteBatch batch, Actor boss, int level, float time)
    {
        Texture2D texture = textures[level];
        // The Pipeline Hydra is reactor green; Open Telemetry is a colossal amber watcher
        bool hydra = level == 7;
        bool finale = level == 9;
        Color tint = hydra ? new Color(150, 255, 174) : finale ? new Color(255, 206, 128) : Color.White;
        float pulse = 1 + MathF.Sin(time * (hydra ? 4.4f : finale ? 3.4f : 2.4f) + level)
            * (hydra ? 0.055f : finale ? 0.06f : 0.025f);
        float tilt = MathF.Sin(time * (0.9f + level * 0.07f)) * 0.025f;
        float size = finale ? 580 : 440;
        float scale = size / texture.Width * pulse;
        float rotation = MathHelper.PiOver2 + tilt;
        int w = texture.Width, h = texture.Height;
        // The artwork itself is animated: its own wing sections flap around hinges
        // while the rigid central hull is drawn on top to cover the joints
        float flap = MathF.Sin(time * (1.7f + level * 0.12f) + level) * 0.085f;
        int wingWidth = (int)(w * 0.38f);
        DrawPart(batch, texture, boss.Position, new Rectangle(0, 0, wingWidth, h),
            new Vector2(wingWidth, h * 0.5f), rotation, flap, scale, tint);
        DrawPart(batch, texture, boss.Position, new Rectangle(w - wingWidth, 0, wingWidth, h),
            new Vector2(w - wingWidth, h * 0.5f), rotation, -flap, scale, tint);
        int bodyX = (int)(w * 0.3f);
        DrawPart(batch, texture, boss.Position, new Rectangle(bodyX, 0, w - bodyX * 2, h),
            new Vector2(w * 0.5f, h * 0.5f), rotation, 0, scale, tint);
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
