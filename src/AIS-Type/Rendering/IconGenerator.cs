using Microsoft.Xna.Framework;

namespace AisType;

// Generator for the game's icons, invoked during development: --make-icon writes Icon.ico and Icon.bmp
// for Windows, --make-android-assets the Android launcher icons and launch screen. Both use one design:
// the player's ship flying right under a cloud, on a starry night sky.
internal static partial class IconGenerator
{
    private const int Size = 256;

    public static void Run(string directory)
    {
        WriteIco(Path.Combine(directory, "Icon.ico"),
            [.. new[] { 256, 64, 48, 32, 16 }.Select(size => RenderIcon(size, size, rounded: true))]);
        WriteBmp(Path.Combine(directory, "Icon.bmp"), RenderIcon(64, 64, rounded: true));
        Console.WriteLine("Icon.ico and Icon.bmp written to " + directory);
    }

    private static float Hash01(int x, int y)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + 1442695041);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFF) / 65535f;
        }
    }

    // The icon design on a 256x256 grid. Any point can be sampled, so the art can be rendered at
    // any size; without the rounded corners the sky continues past the edges for full-bleed layers.
    private static Color Sample(float x, float y, bool rounded)
    {
        int px = (int)MathF.Floor(x), py = (int)MathF.Floor(y);
        if (rounded)
        {
            const float corner = 42;
            float qx = Math.Max(MathF.Abs(x - 128) - (128 - corner), 0);
            float qy = Math.Max(MathF.Abs(y - 128) - (128 - corner), 0);
            float dist = MathF.Sqrt(qx * qx + qy * qy);
            if (dist > corner) return Color.Transparent;
        }

        float t = Math.Clamp(y / Size, 0, 1);
        var rgb = new Vector3(MathHelper.Lerp(10, 24, t), MathHelper.Lerp(18, 44, t), MathHelper.Lerp(42, 86, t));
        if (Hash01(px, py) > 0.993f)
        {
            float s = 0.5f + 0.5f * Hash01(px + 7, py + 3);
            rgb = Vector3.Lerp(rgb, new Vector3(235, 245, 255), s);
        }

        // Cloud in the top right
        float cloud = 0;
        foreach ((float ox, float oy, float cr) in new[] { (168f, 56f, 30f), (200f, 70f, 24f), (140f, 70f, 24f), (170f, 79f, 27f) })
        {
            float d = MathF.Sqrt((x - ox) * (x - ox) + (y - oy) * (y - oy));
            if (d < cr) cloud = Math.Max(cloud, Math.Min(1, (cr - d) / 6));
        }
        if (cloud > 0) rgb = Vector3.Lerp(rgb, new Vector3(208, 232, 246), cloud * 0.9f);

        rgb = PlayerShipLayer(x, y, rgb);
        return new Color((int)rgb.X, (int)rgb.Y, (int)rgb.Z, 255);
    }

    private static byte[] BgraRows(Color[][] image)
    {
        int size = image.Length;
        var rows = new byte[size * size * 4];
        int i = 0;
        for (int y = size - 1; y >= 0; y--)
            for (int x = 0; x < size; x++)
            {
                Color p = image[y][x];
                rows[i++] = p.B; rows[i++] = p.G; rows[i++] = p.R; rows[i++] = p.A;
            }
        return rows;
    }

    private static byte[] InfoHeader(int width, int height, int imageSize)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(40); writer.Write(width); writer.Write(height);
        writer.Write((short)1); writer.Write((short)32); writer.Write(0);
        writer.Write(imageSize); writer.Write(2835); writer.Write(2835); writer.Write(0); writer.Write(0);
        return stream.ToArray();
    }

    private static void WriteIco(string path, Color[][][] images)
    {
        var entries = new List<byte[]>();
        foreach (Color[][] image in images)
        {
            int size = image.Length;
            byte[] xor = BgraRows(image);
            var andMask = new byte[(size + 31) / 32 * 4 * size];
            byte[] header = InfoHeader(size, size * 2, xor.Length + andMask.Length);
            entries.Add([.. header, .. xor, .. andMask]);
        }
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write((short)0); writer.Write((short)1); writer.Write((short)images.Length);
        int offset = 6 + 16 * images.Length;
        for (int i = 0; i < images.Length; i++)
        {
            int size = images[i].Length;
            writer.Write((byte)(size % 256)); writer.Write((byte)(size % 256));
            writer.Write((byte)0); writer.Write((byte)0);
            writer.Write((short)1); writer.Write((short)32);
            writer.Write(entries[i].Length); writer.Write(offset);
            offset += entries[i].Length;
        }
        foreach (byte[] entry in entries) writer.Write(entry);
    }

    private static void WriteBmp(string path, Color[][] image)
    {
        int size = image.Length;
        byte[] pixels = BgraRows(image);
        byte[] info = InfoHeader(size, size, pixels.Length);
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write((byte)'B'); writer.Write((byte)'M');
        writer.Write(14 + info.Length + pixels.Length);
        writer.Write(0); writer.Write(14 + info.Length);
        writer.Write(info); writer.Write(pixels);
    }
}
