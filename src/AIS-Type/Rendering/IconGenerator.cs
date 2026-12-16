using Microsoft.Xna.Framework;

namespace AisType;

// One-shot generator for Icon.ico and Icon.bmp, invoked with --make-icon during development
internal static partial class IconGenerator
{
    private const int Size = 256;

    public static void Run(string directory)
    {
        Color[][] baseImage = Render();
        WriteIco(Path.Combine(directory, "Icon.ico"),
            [baseImage, Downscale(baseImage, 64), Downscale(baseImage, 48), Downscale(baseImage, 32), Downscale(baseImage, 16)]);
        WriteBmp(Path.Combine(directory, "Icon.bmp"), Downscale(baseImage, 64));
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

    private static Color Pixel(int px, int py) => Sample(px + 0.5f, py + 0.5f, rounded: true);

    // The icon design on a 256x256 grid. Any point can be sampled, so the art can be rendered at
    // any size; without the rounded corners the sky continues past the edges for full-bleed layers.
    // With playerShip the player's own sprite flies in place of the drawn fighter (the Android icons).
    private static Color Sample(float x, float y, bool rounded, bool playerShip = false)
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
        foreach ((float ox, float oy, float cr) in new[] { (168f, 74f, 30f), (200f, 88f, 24f), (140f, 88f, 24f), (170f, 97f, 27f) })
        {
            float cy = playerShip ? oy - 18 : oy;
            float d = MathF.Sqrt((x - ox) * (x - ox) + (y - cy) * (y - cy));
            if (d < cr) cloud = Math.Max(cloud, Math.Min(1, (cr - d) / 6));
        }
        if (cloud > 0) rgb = Vector3.Lerp(rgb, new Vector3(208, 232, 246), cloud * 0.9f);
        if (playerShip)
        {
            rgb = PlayerShipLayer(x, y, rgb);
            return new Color((int)rgb.X, (int)rgb.Y, (int)rgb.Z, 255);
        }

        // Braided red and blue lasers ahead of the nose
        if (x is >= 196 and <= 242)
        {
            float wave = 10 * MathF.Sin((x - 196) / 7.5f);
            if (MathF.Abs(y - 150 - wave) < 3.2f) rgb = new Vector3(96, 180, 255);
            if (MathF.Abs(y - 150 + wave) < 3.2f) rgb = new Vector3(255, 84, 96);
        }

        // Exhaust flame
        if (x is >= 40 and <= 74)
        {
            float taper = 9 * (1 - (74 - x) / 34);
            float halfFlame = Math.Max(0, 9 - taper);
            if (MathF.Abs(y - 150) < halfFlame)
            {
                float glow = 1 - MathF.Abs(y - 150) / Math.Max(1, halfFlame);
                rgb = new Vector3(255, MathHelper.Lerp(150, 230, glow), MathHelper.Lerp(60, 150, glow));
            }
        }

        // Swept fighter body pointing right
        if (x is >= 70 and <= 204)
        {
            float progress = (x - 70) / 134f;
            float half = 30 * MathF.Pow(1 - progress, 0.75f) + 3;
            float dy = y - 150;
            if (MathF.Abs(dy) < half)
            {
                float shade = 0.55f + 0.45f * Math.Max(0, 1 - MathF.Abs(dy + half * 0.35f) / half);
                rgb = new Vector3(MathHelper.Lerp(70, 226, shade), MathHelper.Lerp(84, 240, shade), MathHelper.Lerp(104, 246, shade));
                if (MathF.Abs(dy) > half - 4) rgb = new Vector3(36, 48, 70);
                float ex = (x - 128) / 20f, ey = (y - 143) / 9f;
                if (ex * ex + ey * ey < 1) rgb = new Vector3(92, 224, 225);
            }
        }

        return new Color((int)rgb.X, (int)rgb.Y, (int)rgb.Z, 255);
    }

    private static Color[][] Render()
    {
        var image = new Color[Size][];
        for (int y = 0; y < Size; y++)
        {
            image[y] = new Color[Size];
            for (int x = 0; x < Size; x++) image[y][x] = Pixel(x, y);
        }
        return image;
    }

    private static Color[][] Downscale(Color[][] source, int size)
    {
        int step = Size / size;
        var image = new Color[size][];
        for (int y = 0; y < size; y++)
        {
            image[y] = new Color[size];
            for (int x = 0; x < size; x++)
            {
                long r = 0, g = 0, b = 0, a = 0;
                for (int dy = 0; dy < step; dy++)
                    for (int dx = 0; dx < step; dx++)
                    {
                        Color p = source[y * step + dy][x * step + dx];
                        r += p.R * p.A; g += p.G * p.A; b += p.B * p.A; a += p.A;
                    }
                image[y][x] = a == 0
                    ? Color.Transparent
                    : new Color((int)(r / a), (int)(g / a), (int)(b / a), (int)(a / (step * step)));
            }
        }
        return image;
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
