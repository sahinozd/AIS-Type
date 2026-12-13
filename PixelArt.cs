using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

internal sealed class PixelArt : IDisposable
{
    private readonly SpriteBatch batch;
    private readonly Texture2D pixel;
    private readonly Texture2D playerSprite;
    private readonly Dictionary<int, Texture2D> enemySprites = [];
    private static readonly Dictionary<char, string> Font = new()
    {
        ['A']="01110/10001/10001/11111/10001/10001/10001", ['B']="11110/10001/10001/11110/10001/10001/11110",
        ['C']="01111/10000/10000/10000/10000/10000/01111", ['D']="11110/10001/10001/10001/10001/10001/11110",
        ['E']="11111/10000/10000/11110/10000/10000/11111", ['F']="11111/10000/10000/11110/10000/10000/10000",
        ['G']="01111/10000/10000/10111/10001/10001/01111", ['H']="10001/10001/10001/11111/10001/10001/10001",
        ['I']="11111/00100/00100/00100/00100/00100/11111", ['J']="00111/00010/00010/00010/10010/10010/01100",
        ['K']="10001/10010/10100/11000/10100/10010/10001", ['L']="10000/10000/10000/10000/10000/10000/11111",
        ['M']="10001/11011/10101/10101/10001/10001/10001", ['N']="10001/11001/10101/10011/10001/10001/10001",
        ['O']="01110/10001/10001/10001/10001/10001/01110", ['P']="11110/10001/10001/11110/10000/10000/10000",
        ['Q']="01110/10001/10001/10001/10101/10010/01101", ['R']="11110/10001/10001/11110/10100/10010/10001",
        ['S']="01111/10000/10000/01110/00001/00001/11110", ['T']="11111/00100/00100/00100/00100/00100/00100",
        ['U']="10001/10001/10001/10001/10001/10001/01110", ['V']="10001/10001/10001/10001/10001/01010/00100",
        ['W']="10001/10001/10001/10101/10101/10101/01010", ['X']="10001/10001/01010/00100/01010/10001/10001",
        ['Y']="10001/10001/01010/00100/00100/00100/00100", ['Z']="11111/00001/00010/00100/01000/10000/11111",
        ['0']="01110/10011/10101/10101/11001/10001/01110", ['1']="00100/01100/00100/00100/00100/00100/01110",
        ['2']="01110/10001/00001/00010/00100/01000/11111", ['3']="11110/00001/00001/01110/00001/00001/11110",
        ['4']="00010/00110/01010/10010/11111/00010/00010", ['5']="11111/10000/10000/11110/00001/00001/11110",
        ['6']="01110/10000/10000/11110/10001/10001/01110", ['7']="11111/00001/00010/00100/01000/01000/01000",
        ['8']="01110/10001/10001/01110/10001/10001/01110", ['9']="01110/10001/10001/01111/00001/00001/01110",
        ['-']="00000/00000/00000/11111/00000/00000/00000", ['.']="00000/00000/00000/00000/00000/00110/00110",
        [':']="00000/00110/00110/00000/00110/00110/00000", ['/']="00001/00010/00010/00100/01000/01000/10000",
        ['+']="00000/00100/00100/11111/00100/00100/00000", ['!']="00100/00100/00100/00100/00100/00000/00100",
        ['?']="01110/10001/00001/00010/00100/00000/00100", [' ']="00000/00000/00000/00000/00000/00000/00000"
    };

    public PixelArt(GraphicsDevice device, SpriteBatch batch)
    {
        this.batch = batch;
        pixel = new Texture2D(device, 1, 1);
        pixel.SetData(new[] { Color.White });
        playerSprite = LoadShip(device, "player.png", illuminate: true);
        foreach (int kind in new[] { 0, 1, 2, 3, 5, 6, 7 })
            enemySprites.Add(kind, LoadShip(device, $"enemy-{kind}.png"));
        // New hostile variants reuse licensed hulls with distinct tints
        enemySprites.Add(9, enemySprites[5]);
        enemySprites.Add(10, enemySprites[3]);
        enemySprites.Add(11, enemySprites[2]);
        enemySprites.Add(14, enemySprites[1]);
    }

    private static Texture2D LoadShip(GraphicsDevice device, string name, bool illuminate = false)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Ships", name);
        using FileStream stream = File.OpenRead(path);
        Texture2D texture = Texture2D.FromStream(device, stream);
        if (illuminate)
        {
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color p = pixels[i];
                byte r = (byte)Math.Min(p.A, p.R * 1.35f + p.A * 0.02f);
                byte g = (byte)Math.Min(p.A, p.G * 1.35f + p.A * 0.03f);
                byte b = (byte)Math.Min(p.A, p.B * 1.35f + p.A * 0.06f);
                pixels[i] = new Color(r, g, b, p.A);
            }
            texture.SetData(pixels);
        }
        return texture;
    }

    public void Box(float x, float y, float w, float h, Color color)
    {
        if (w <= 0 || h <= 0) return;
        batch.Draw(pixel, new Rectangle((int)x, (int)y, (int)w, (int)h), color);
    }

    public void Line(Vector2 start, Vector2 end, float thickness, Color color)
    {
        Vector2 delta = end - start;
        if (delta.LengthSquared() == 0) return;
        batch.Draw(pixel, start, null, color, MathF.Atan2(delta.Y, delta.X),
            new Vector2(0, 0.5f), new Vector2(delta.Length(), thickness), SpriteEffects.None, 0);
    }

    public void Frame(float x, float y, float w, float h, Color color, int thickness = 2)
    {
        Box(x, y, w, thickness, color);
        Box(x, y + h - thickness, w, thickness, color);
        Box(x, y, thickness, h, color);
        Box(x + w - thickness, y, thickness, h, color);
    }

    public void Ellipse(float x, float y, float radiusX, float radiusY, Color color)
    {
        const int step = 1;
        for (int dy = -(int)radiusY; dy < radiusY; dy += step)
        {
            float normalized = dy / radiusY;
            float halfWidth = radiusX * MathF.Sqrt(Math.Max(0, 1 - normalized * normalized));
            Box(x - halfWidth, y + dy, halfWidth * 2, step, color);
        }
    }

    private void Shape(float x, float y, float scale, Color color, params Vector2[] points)
    {
        float minY = points.Min(p => p.Y);
        float maxY = points.Max(p => p.Y);
        var intersections = new List<float>(points.Length);
        for (float row = minY; row < maxY; row += 1 / scale)
        {
            intersections.Clear();
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Length];
                if ((a.Y <= row && b.Y > row) || (b.Y <= row && a.Y > row))
                    intersections.Add(a.X + (row - a.Y) * (b.X - a.X) / (b.Y - a.Y));
            }
            intersections.Sort();
            for (int i = 0; i + 1 < intersections.Count; i += 2)
                Box(x + intersections[i] * scale, y + row * scale,
                    (intersections[i + 1] - intersections[i]) * scale, 1, color);
        }
    }

    public void Text(string text, float x, float y, int scale, Color color, bool centered = false)
    {
        text = text.ToUpperInvariant();
        if (centered) x -= Measure(text, scale) / 2f;
        float start = x;
        foreach (char c in text)
        {
            if (c == '\n') { y += 9 * scale; x = start; continue; }
            if (Font.TryGetValue(c, out string? glyph))
            {
                string[] rows = glyph.Split('/');
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if (rows[row][col] == '1') Box(x + col * scale, y + row * scale, scale, scale, color);
            }
            x += 6 * scale;
        }
    }

    public static int Measure(string text, int scale) => text.Length * 6 * scale - scale;

    public void Dispose()
    {
        pixel.Dispose();
        playerSprite.Dispose();
        foreach (Texture2D texture in enemySprites.Values.Distinct()) texture.Dispose();
    }

    public void Ship(Vector2 p, float time, bool damaged = false, float size = 1)
    {
        if (damaged && ((int)(time * 15) % 2 == 0)) return;
        float x = p.X, y = p.Y, s = size;
        float flicker = 4 + MathF.Sin(time * 31) * 3;
        Ellipse(x, y, 48*s, 31*s, new Color(71, 207, 239) * 0.08f);
        Ellipse(x - 34*s, y, (18 + flicker)*s, 9*s, new Color(255, 120, 55) * 0.3f);
        Line(new Vector2(x - (54 + flicker)*s, y), new Vector2(x - 29*s, y), 8*s, new Color(255, 153, 70));
        Line(new Vector2(x - (48 + flicker)*s, y), new Vector2(x - 29*s, y), 3*s, new Color(255, 239, 177));
        batch.Draw(playerSprite, p, null, Color.White, MathHelper.PiOver2,
            new Vector2(playerSprite.Width / 2f, playerSprite.Height / 2f),
            90f * size / playerSprite.Height, SpriteEffects.None, 0);
    }

    public void Drone(Vector2 p, float time, Color accent)
    {
        Ellipse(p.X - 13, p.Y, 10, 6, new Color(255, 151, 75) * 0.3f);
        Box(p.X - 16 - (int)(time * 10) % 4, p.Y - 2, 8, 4, new Color(255, 200, 125));
        Ellipse(p.X, p.Y, 15, 10, new Color(24, 48, 73));
        Ellipse(p.X, p.Y - 1, 12, 8, new Color(88, 147, 168));
        Ellipse(p.X + 2, p.Y - 2, 8, 5, new Color(179, 225, 219));
        Ellipse(p.X + 3, p.Y - 1, 5, 3, accent);
        Box(p.X - 7, p.Y + 4, 12, 2, new Color(39, 93, 122));
    }

    public void Enemy(Actor e, Color accent, float time, bool warning)
    {
        float x = e.Position.X, y = e.Position.Y;
        if (e.Kind is not (4 or 8 or 12 or 13))
        {
            Ellipse(x + 3, y + 4, e.Radius * 1.35f, e.Radius * 0.8f, Color.Black * 0.28f);
            // Flickering engine exhaust
            float flicker = 0.75f + 0.25f * MathF.Sin(time * 29 + e.Position.Y * 0.13f + e.Kind);
            Ellipse(x + e.Radius + 6, y, (9 + e.Radius * 0.3f) * flicker, 4.5f, new Color(255, 176, 96) * 0.4f);
            Ellipse(x + e.Radius + 2, y, 6 * flicker, 3, new Color(255, 236, 180) * 0.55f);
            Ellipse(x + e.Radius + 4, y, 16, 8, accent * 0.12f);
        }
        DrawEnemyHull(e, accent, time);
        if (enemySprites.TryGetValue(e.Kind, out Texture2D? sprite))
        {
            float bank = MathF.Sin(e.Timer * 3 + e.Kind) * 0.08f;
            Color tint = e.Kind switch
            {
                9 => new Color(255, 168, 132),
                10 => new Color(188, 158, 255),
                11 => new Color(148, 219, 255),
                14 => Color.Lerp(Color.White, accent, 0.55f),
                _ => Color.White
            };
            batch.Draw(sprite, e.Position, null, tint, -MathHelper.PiOver2 + bank,
                new Vector2(sprite.Width / 2f, sprite.Height / 2f),
                e.Radius * 2.8f / Math.Max(sprite.Width, sprite.Height), SpriteEffects.None, 0);
        }
        // Damage feedback flash
        if (e.HitFlash > 0)
            Ellipse(x, y, e.Radius + 4, e.Radius + 4, Color.White * (e.HitFlash * 2.4f));
        if (e.Kind is not (4 or 8 or 12 or 13))
        {
            float radius = e.Radius;
            Line(new Vector2(x - radius * 0.35f, y - radius * 0.55f),
                new Vector2(x + radius * 0.45f, y - radius * 0.5f), 2, new Color(255, 224, 199) * 0.65f);
            Line(new Vector2(x - radius * 0.25f, y + radius * 0.55f),
                new Vector2(x + radius * 0.45f, y + radius * 0.5f), 2, new Color(27, 24, 43) * 0.7f);
            Box(x + radius * 0.35f, y - 2, 3, 3, accent * 0.8f);
            if (warning)
            {
                float glow = 1 - Math.Clamp(e.AttackCooldown / 0.35f, 0, 1);
                Ellipse(x - radius - 3, y, 8 + glow * 8, 8 + glow * 8, new Color(255, 127, 103) * (0.18f + glow * 0.2f));
                Ellipse(x - radius - 3, y, 3 + glow * 3, 3 + glow * 3, new Color(255, 222, 154));
            }
        }
    }

    private void DrawEnemyHull(Actor e, Color accent, float time)
    {
        float x = e.Position.X, y = e.Position.Y;
        if (e.Kind == 12)
        {
            Box(x - 26, y - 27, 52, 54, new Color(31, 38, 54));
            Box(x - 22, y - 23, 44, 46, new Color(92, 102, 122));
            Frame(x - 22, y - 23, 44, 46, new Color(56, 66, 88), 3);
            Box(x - 14, y - 3, 28, 6, accent * 0.5f);
            Box(x - 14, y - 15, 28, 4, new Color(58, 66, 86));
            Box(x - 14, y + 11, 28, 4, new Color(58, 66, 86));
            return;
        }
        if (e.Kind == 13)
        {
            float pulse = 0.6f + 0.4f * MathF.Sin(time * 6);
            Box(x - 24, y - 26, 48, 52, new Color(54, 38, 58));
            Frame(x - 24, y - 26, 48, 52, new Color(255, 141, 94) * pulse, 2);
            Ellipse(x, y, 14 * pulse + 5, 14 * pulse + 5, new Color(255, 120, 90) * 0.75f);
            Ellipse(x, y, 7, 7, new Color(255, 224, 170));
            return;
        }
        if (e.Kind == 4)
        {
            Box(x - 29, y - 32, 58, 64, new Color(32, 41, 58));
            Box(x - 25, y - 28, 50, 56, new Color(86, 91, 104));
            Box(x - 20, y - 23, 40, 46, new Color(37, 54, 70));
            for (int i = 0; i < 4; i++)
            {
                Box(x - 16, y - 18 + i * 10, 32, 7, new Color(78, 111, 121));
                Box(x + 7, y - 16 + i * 10, 4, 3, i == (int)(time * 3) % 4 ? accent : new Color(35, 57, 68));
            }
            Box(x - 31, y - 27, 5, 54, new Color(148, 127, 120));
            Box(x + 26, y - 27, 5, 54, new Color(148, 127, 120));
            return;
        }
        if (e.Kind == 5)
        {
            float wing = MathF.Sin(time * 7) * 3;
            Shape(x, y, 1, new Color(46, 28, 48),
                new(-22,0), new(-4,-10), new(16,-23-wing), new(12,-7), new(23,0),
                new(12,7), new(16,23+wing), new(-4,10));
            Shape(x, y, 1, new Color(163, 72, 81),
                new(-17,0), new(2,-7), new(12,-16-wing), new(8,-4), new(18,0),
                new(8,4), new(12,16+wing), new(2,7));
            Ellipse(x - 5, y, 5, 4, new Color(255, 197, 112));
            Box(x + 13, y - 2, 9 + (int)(time * 9) % 4, 4, accent * 0.6f);
            return;
        }
        if (e.Kind == 6)
        {
            Shape(x, y, 1, new Color(43, 42, 54),
                new(-20,-8), new(-9,-17), new(12,-17), new(23,-9), new(23,9),
                new(12,17), new(-9,17), new(-20,8));
            Shape(x, y, 1, new Color(141, 98, 79),
                new(-16,-7), new(-7,-13), new(10,-13), new(18,-7), new(18,7), new(10,13), new(-7,13), new(-16,7));
            Ellipse(x - 5, y, 8, 8, new Color(255, 149, 83));
            Ellipse(x - 5, y, 4, 4, new Color(255, 226, 172));
            Box(x + 7, y - 9, 8, 18, new Color(64, 48, 57));
            return;
        }
        if (e.Kind == 7)
        {
            Shape(x, y, 1, new Color(39, 38, 57),
                new(-30,-12), new(-16,-24), new(14,-24), new(30,-14),
                new(30,14), new(14,24), new(-16,24), new(-30,12));
            Shape(x, y, 1, new Color(115, 83, 106),
                new(-25,-10), new(-13,-19), new(12,-19), new(24,-11),
                new(24,11), new(12,19), new(-13,19), new(-25,10));
            Box(x - 26, y - 12, 22, 5, new Color(205, 143, 133));
            Box(x - 26, y + 7, 22, 5, new Color(205, 143, 133));
            Ellipse(x - 4, y, 10, 10, new Color(245, 104, 111));
            Ellipse(x - 6, y - 2, 4, 4, new Color(255, 228, 185));
            return;
        }
        if (e.Kind == 8)
        {
            Ellipse(x, y, 27, 21, accent * 0.15f);
            Box(x - 22, y - 16, 44, 32, new Color(34, 52, 65));
            Frame(x - 22, y - 16, 44, 32, new Color(234, 190, 100), 3);
            Box(x - 15, y - 9, 30, 18, new Color(31, 74, 83));
            Text("?", x, y - 4, 1, new Color(255, 227, 155), true);
            return;
        }
        if (e.Kind == 3)
        {
            Shape(x, y, 1, new Color(38, 35, 54),
                new(-27,-13), new(-15,-26), new(13,-26), new(27,-13), new(27,13), new(13,26), new(-15,26), new(-27,13));
            Shape(x, y, 1, new Color(107, 81, 103),
                new(-22,-12), new(-12,-21), new(11,-21), new(22,-12), new(22,12), new(11,21), new(-12,21), new(-22,12));
            Ellipse(x, y, 15, 15, new Color(42, 42, 65));
            Ellipse(x - 2, y - 1, 10, 10, new Color(255, 104, 110));
            Ellipse(x - 4, y - 3, 5, 5, new Color(255, 220, 174));
            Box(x - 18, y - 15, 11, 3, new Color(209, 157, 157));
            Box(x + 10, y + 10, 8, 3, new Color(209, 157, 157));
            return;
        }
        Color shadow = new(43, 35, 66), body = new(130, 73, 111), light = new(221, 130, 149);
        if (e.Kind == 1)
        {
            float flap = MathF.Sin(time * 9) * 5;
            Shape(x, y, 1, shadow, new(-19,-4), new(-5,-11), new(7,-24-flap), new(11,-8),
                new(20,-3), new(20,3), new(11,8), new(7,24+flap), new(-5,11), new(-19,4));
            Shape(x, y, 1, body, new(-16,-3), new(-3,-8), new(6,-18-flap), new(7,-5),
                new(16,0), new(7,5), new(6,18+flap), new(-3,8), new(-16,3));
        }
        else if (e.Kind == 2)
        {
            Shape(x, y, 1, shadow, new(-21,0), new(-9,-13), new(10,-16), new(20,-9),
                new(15,0), new(20,9), new(10,16), new(-9,13));
            Shape(x, y, 1, body, new(-17,0), new(-7,-9), new(8,-12), new(15,-7),
                new(11,0), new(15,7), new(8,12), new(-7,9));
            Ellipse(x + 10, y, 5, 5, accent * 0.7f);
        }
        else
        {
            Shape(x, y, 1, shadow, new(-22,0), new(-10,-8), new(0,-16), new(12,-14),
                new(20,-6), new(16,0), new(20,6), new(12,14), new(0,16), new(-10,8));
            Shape(x, y, 1, body, new(-18,0), new(-7,-6), new(1,-12), new(10,-11),
                new(15,-6), new(12,0), new(15,6), new(10,11), new(1,12), new(-7,6));
        }
        Box(x - 5, y - 8, 12, 2, light);
        Ellipse(x - 8, y, 5, 4, new Color(255, 193, 122));
        Box(x - 10, y - 2, 3, 2, Color.White);
        Box(x + 16, y - 2, 7 + (int)(time * 8) % 5, 4, accent * 0.7f);
    }

}
