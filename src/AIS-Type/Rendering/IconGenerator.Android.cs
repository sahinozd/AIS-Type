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

    // Where the player's ship sits on the 256x256 design grid, flying right like in the game
    private const float ShipCenterX = 124, ShipCenterY = 156, ShipLength = 168;
    private static (int Width, int Height, Vector4[] Pixels)? playerSprite;

    // The braided lasers, the exhaust and the player's sprite, over the sky and cloud
    private static Vector3 PlayerShipLayer(float x, float y, Vector3 rgb)
    {
        if (x is >= 204 and <= 248)
        {
            float wave = 10 * MathF.Sin((x - 204) / 7.5f);
            if (MathF.Abs(y - ShipCenterY - wave) < 3.2f) rgb = new Vector3(96, 180, 255);
            if (MathF.Abs(y - ShipCenterY + wave) < 3.2f) rgb = new Vector3(255, 84, 96);
        }
        if (x is >= 16 and <= 52)
        {
            float halfFlame = 12 * (x - 16) / 36;
            if (MathF.Abs(y - ShipCenterY) < halfFlame)
            {
                float glow = 1 - MathF.Abs(y - ShipCenterY) / Math.Max(1, halfFlame);
                rgb = new Vector3(255, MathHelper.Lerp(150, 230, glow), MathHelper.Lerp(60, 150, glow));
            }
        }

        (int width, int height, Vector4[] pixels) = playerSprite ??= LoadPlayerSprite();
        // The sprite points up; turned a quarter clockwise it points right, as the game draws it
        float unit = ShipLength / height;
        float col = width / 2f + (y - ShipCenterY) / unit - 0.5f;
        float row = height / 2f - (x - ShipCenterX) / unit - 0.5f;
        int c0 = (int)MathF.Floor(col), r0 = (int)MathF.Floor(row);
        float fx = col - c0, fy = row - r0;
        Vector4 Texel(int c, int r) => c < 0 || r < 0 || c >= width || r >= height ? Vector4.Zero : pixels[r * width + c];
        Vector4 p = Vector4.Lerp(Vector4.Lerp(Texel(c0, r0), Texel(c0 + 1, r0), fx),
            Vector4.Lerp(Texel(c0, r0 + 1), Texel(c0 + 1, r0 + 1), fx), fy);
        return rgb * (1 - p.W) + new Vector3(p.X, p.Y, p.Z);
    }

    // The game's player sprite, brightened the same way the game does, as premultiplied colours
    private static (int, int, Vector4[]) LoadPlayerSprite()
    {
        (int width, int height, byte[] rgba) = ReadPng(Path.Combine(AppContext.BaseDirectory, "Content", "Ships", "ship-player.png"));
        var pixels = new Vector4[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            float a = rgba[i * 4 + 3] / 255f;
            float r = Math.Min(255, rgba[i * 4] * 1.35f + 5), g = Math.Min(255, rgba[i * 4 + 1] * 1.35f + 8), b = Math.Min(255, rgba[i * 4 + 2] * 1.35f + 15);
            pixels[i] = new Vector4(r * a, g * a, b * a, a);
        }
        return (width, height, pixels);
    }

    // Reads an 8-bit RGB or RGBA, non-interlaced PNG, which is what the game's sprites are
    private static (int Width, int Height, byte[] Rgba) ReadPng(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        int ReadInt(int at) => file[at] << 24 | file[at + 1] << 16 | file[at + 2] << 8 | file[at + 3];
        int width = 0, height = 0, channels = 4;
        using var idat = new MemoryStream();
        for (int at = 8; at < file.Length;)
        {
            int length = ReadInt(at);
            string type = System.Text.Encoding.ASCII.GetString(file, at + 4, 4);
            if (type == "IHDR")
            {
                width = ReadInt(at + 8);
                height = ReadInt(at + 12);
                if (file[at + 16] != 8 || file[at + 18] != 0 || file[at + 20] != 0 || file[at + 17] is not (2 or 6))
                    throw new NotSupportedException(path + " is not an 8-bit RGB or RGBA PNG");
                channels = file[at + 17] == 6 ? 4 : 3;
            }
            else if (type == "IDAT") idat.Write(file, at + 8, length);
            at += length + 12;
        }

        idat.Position = 0;
        using var inflated = new MemoryStream();
        using (var zlib = new ZLibStream(idat, CompressionMode.Decompress)) zlib.CopyTo(inflated);
        byte[] data = inflated.ToArray();
        int stride = width * channels;
        var image = new byte[height * stride];
        for (int y = 0; y < height; y++)
        {
            byte filter = data[y * (stride + 1)];
            for (int x = 0; x < stride; x++)
            {
                int raw = data[y * (stride + 1) + 1 + x];
                int left = x >= channels ? image[y * stride + x - channels] : 0;
                int up = y > 0 ? image[(y - 1) * stride + x] : 0;
                int upLeft = x >= channels && y > 0 ? image[(y - 1) * stride + x - channels] : 0;
                int predicted = filter switch
                {
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, upLeft),
                    _ => 0
                };
                image[y * stride + x] = (byte)(raw + predicted);
            }
        }

        var rgba = new byte[width * height * 4];
        for (int i = 0; i < width * height; i++)
        {
            rgba[i * 4] = image[i * channels];
            rgba[i * 4 + 1] = image[i * channels + 1];
            rgba[i * 4 + 2] = image[i * channels + 2];
            rgba[i * 4 + 3] = channels == 4 ? image[i * channels + 3] : (byte)255;
        }
        return (width, height, rgba);
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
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

    // The Google Play Games on PC logo: 600x400, transparent, which Play centres over the feature
    // graphic to make the game card. Invoked with: --make-play-logo <output png>
    public static void RunPlayLogo(string path)
    {
        const int width = 600, height = 400, titleScale = 11, subtitleScale = 5, gap = 26;
        var image = new Color[height][];
        for (int y = 0; y < height; y++) image[y] = new Color[width];

        int titleTop = (height - (7 * titleScale + gap + 7 * subtitleScale)) / 2;
        int subtitleTop = titleTop + 7 * titleScale + gap;
        // A dark outline and drop shadow keep the white title readable over the busy feature graphic
        DrawOutlinedText(image, "AIS-TYPE", width / 2, titleTop, titleScale, TitleWhite, outline: 5, shadow: 6);
        DrawOutlinedText(image, "CLOUD RESCUE", width / 2, subtitleTop, subtitleScale, Gold, outline: 4, shadow: 4);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        WritePng(path, image);
        Console.WriteLine("Google Play Games on PC logo written to " + path);
    }

    private static void DrawOutlinedText(Color[][] image, string text, int centerX, int top, int scale, Color color, int outline, int shadow)
    {
        // The outline is the text stamped in a disc around itself; the shadow drags that disc down and right
        var offsets = new HashSet<(int, int)>();
        for (int s = 0; s <= shadow; s++)
            for (int dy = -outline; dy <= outline; dy++)
                for (int dx = -outline; dx <= outline; dx++)
                    if (dx * dx + dy * dy <= outline * outline) offsets.Add((dx + s, dy + s));
        foreach ((int dx, int dy) in offsets) DrawText(image, text, centerX + dx, top + dy, scale, Ink);
        DrawText(image, text, centerX, top, scale, color);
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
