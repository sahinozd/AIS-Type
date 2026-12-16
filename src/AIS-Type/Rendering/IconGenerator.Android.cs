using System.IO.Compression;
using Microsoft.Xna.Framework;

namespace AisType;

// Generates the Android launcher icons and launch splash images from the same design as Icon.ico.
// Invoked during development with: --make-android-assets <path to src/AIS-Type.Android/Resources>
internal static partial class IconGenerator
{
    // Android density buckets and their scale relative to mdpi (1 dp = 1 px at mdpi)
    private static readonly (string Name, float Scale)[] Densities =
        [("mdpi", 1f), ("hdpi", 1.5f), ("xhdpi", 2f), ("xxhdpi", 3f), ("xxxhdpi", 4f)];

    private static readonly Color Ink = new(8, 15, 33);
    private static readonly Color TitleWhite = Color.Lerp(new Color(226, 242, 240), new Color(92, 224, 225), 0.25f);
    private static readonly Color Gold = new(255, 207, 123);

    public static void RunAndroid(string resources)
    {
        foreach ((string name, float scale) in Densities)
        {
            string mipmap = Path.Combine(resources, "mipmap-" + name);
            Directory.CreateDirectory(mipmap);
            // Classic launcher icon (Android 7 and older): the rounded square, 48 dp
            int legacy = (int)(48 * scale);
            WritePng(Path.Combine(mipmap, "icon.png"), RenderIcon(legacy, legacy, rounded: true));
            // Adaptive icon layer (Android 8 and newer): 108 dp, of which the launcher shows the middle 72 dp
            // through a mask of its own choosing, so the design is shrunk to keep the ship inside it.
            // The Android 12 splash screen uses the same layer: it shows the middle two thirds as well.
            int layer = (int)(108 * scale);
            WritePng(Path.Combine(mipmap, "icon_foreground.png"), RenderIcon(layer, layer * 78f / 108, rounded: false));
        }

        // Launch screen for Android 11 and older, drawn centred on the splash background colour
        string drawable = Path.Combine(resources, "drawable-xxxhdpi");
        Directory.CreateDirectory(drawable);
        WritePng(Path.Combine(drawable, "splash_logo.png"), RenderSplashLogo());
        Console.WriteLine("Android icons and splash images written to " + resources);
    }

    // Renders the design so that its 256x256 grid spans designSize pixels in the middle of a size x size
    // image, averaging 4x4 samples per pixel for smooth edges
    private static Color[][] RenderIcon(int size, float designSize, bool rounded)
    {
        const int samples = 4;
        float offset = (size - designSize) / 2, unit = Size / designSize;
        var image = new Color[size][];
        for (int y = 0; y < size; y++)
        {
            image[y] = new Color[size];
            for (int x = 0; x < size; x++)
            {
                float r = 0, g = 0, b = 0, a = 0;
                for (int sy = 0; sy < samples; sy++)
                    for (int sx = 0; sx < samples; sx++)
                    {
                        Color p = Sample((x + (sx + 0.5f) / samples - offset) * unit, (y + (sy + 0.5f) / samples - offset) * unit, rounded);
                        float alpha = p.A / 255f;
                        r += p.R * alpha; g += p.G * alpha; b += p.B * alpha; a += alpha;
                    }
                image[y][x] = a <= 0 ? Color.Transparent
                    : new Color((int)(r / a), (int)(g / a), (int)(b / a), (int)(a / (samples * samples) * 255));
            }
        }
        return image;
    }

    // The rounded icon above the game title in the game's pixel font, on a transparent background
    private static Color[][] RenderSplashLogo()
    {
        const int width = 1024, height = 820, iconSize = 480;
        var image = new Color[height][];
        for (int y = 0; y < height; y++) image[y] = new Color[width];

        Color[][] icon = RenderIcon(iconSize, iconSize, rounded: true);
        int left = (width - iconSize) / 2;
        for (int y = 0; y < iconSize; y++)
            for (int x = 0; x < iconSize; x++) image[y][left + x] = icon[y][x];

        // The title has a dark drop shadow, as on the in-game splash
        DrawText(image, "AIS-TYPE", width / 2 + 6, 578, 16, Ink);
        DrawText(image, "AIS-TYPE", width / 2, 572, 16, TitleWhite);
        DrawText(image, "CLOUD RESCUE", width / 2, 744, 8, Gold);
        return image;
    }

    private static void DrawText(Color[][] image, string text, int centerX, int top, int scale, Color color)
    {
        int x = centerX - PixelArt.Measure(text, scale) / 2;
        foreach (char c in text)
        {
            string[] rows = PixelArt.Font[c].Split('/');
            for (int row = 0; row < 7; row++)
                for (int col = 0; col < 5; col++)
                    if (rows[row][col] == '1')
                        for (int dy = 0; dy < scale; dy++)
                            for (int dx = 0; dx < scale; dx++)
                                image[top + row * scale + dy][x + col * scale + dx] = color;
            x += 6 * scale;
        }
    }

    // A minimal 8-bit RGBA PNG writer: one IHDR, one zlib-compressed IDAT and an IEND chunk
    private static void WritePng(string path, Color[][] image)
    {
        int height = image.Length, width = image[0].Length;
        var raw = new byte[height * (width * 4 + 1)];
        int i = 0;
        for (int y = 0; y < height; y++)
        {
            raw[i++] = 0; // no filter
            foreach (Color p in image[y]) { raw[i++] = p.R; raw[i++] = p.G; raw[i++] = p.B; raw[i++] = p.A; }
        }
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true)) zlib.Write(raw);

        var header = new byte[13];
        WriteBigEndian(header, 0, width);
        WriteBigEndian(header, 4, height);
        header[8] = 8; // bits per channel
        header[9] = 6; // RGBA

        using var file = File.Create(path);
        file.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        WriteChunk(file, "IHDR", header);
        WriteChunk(file, "IDAT", compressed.ToArray());
        WriteChunk(file, "IEND", []);
    }

    private static void WriteChunk(Stream file, string type, byte[] data)
    {
        var length = new byte[4];
        WriteBigEndian(length, 0, data.Length);
        file.Write(length);
        byte[] typeAndData = [.. System.Text.Encoding.ASCII.GetBytes(type), .. data];
        file.Write(typeAndData);
        var crc = new byte[4];
        WriteBigEndian(crc, 0, (int)Crc32(typeAndData));
        file.Write(crc);
    }

    private static void WriteBigEndian(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> 24); buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8); buffer[offset + 3] = (byte)value;
    }

    private static uint Crc32(byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }
        return ~crc;
    }
}
