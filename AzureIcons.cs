using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// Official Azure service icons for the rescued resources, with procedural
// fallbacks for services without a bundled icon file.
internal sealed class AzureIcons : IDisposable
{
    private static readonly string?[] Files =
    [
        "logic-apps.png", "api-management.png", "service-bus.png", "functions.png",
        "event-grid.png", "event-hubs.png", "storage.png", "data-factory.png",
        "integration-account.png", "open-telemetry.png"
    ];

    private readonly Texture2D?[] textures = new Texture2D?[Files.Length];

    public AzureIcons(GraphicsDevice device)
    {
        for (int i = 0; i < Files.Length; i++)
        {
            if (Files[i] == null) continue;
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Azure", Files[i]!);
            if (!File.Exists(path)) continue;
            using FileStream stream = File.OpenRead(path);
            textures[i] = Texture2D.FromStream(device, stream);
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
            // OpenTelemetry: orange rings with an observing core
            art.Ellipse(x, y, r, r, new Color(245, 168, 0));
            art.Ellipse(x, y, r * 0.66f, r * 0.66f, new Color(20, 24, 40));
            art.Ellipse(x, y, r * 0.34f, r * 0.34f, new Color(66, 92, 199));
            art.Ellipse(x - r * 0.1f, y - r * 0.1f, r * 0.12f, r * 0.12f, Color.White);
        }
    }

    public void Dispose()
    {
        foreach (Texture2D? texture in textures) texture?.Dispose();
    }
}
