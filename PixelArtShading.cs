using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// Smooth, lit drawing primitives for the 32-bit console look: soft glows, shaded
// spheres and tubes, gradients and beveled metal plates. All textures are premultiplied.
// A color with zero alpha draws additively in the premultiplied alpha blend, which
// lets highlights and glows add light without switching blend states.
internal sealed partial class PixelArt
{
    private const int SoftSize = 64;
    private Texture2D soft = null!;
    private Texture2D sphere = null!;
    private Texture2D sphereShine = null!;
    private Texture2D ramp = null!;
    private Texture2D tube = null!;

    private void CreateShading(GraphicsDevice device)
    {
        soft = Generate(device, SoftSize, SoftSize, (u, v) =>
        {
            float d = MathF.Sqrt(u * u + v * v);
            float a = d >= 1 ? 0 : (1 - d) * (1 - d);
            return new Vector4(a, a, a, a);
        });
        var light = Vector3.Normalize(new Vector3(-0.5f, -0.65f, 0.6f));
        var half = Vector3.Normalize(light + Vector3.UnitZ);
        sphere = Generate(device, SoftSize, SoftSize, (u, v) =>
        {
            float d2 = u * u + v * v;
            if (d2 >= 1) return Vector4.Zero;
            float edge = Math.Clamp((1 - MathF.Sqrt(d2)) * 24, 0, 1);
            var normal = new Vector3(u, v, MathF.Sqrt(1 - d2));
            float diffuse = Math.Max(0, Vector3.Dot(normal, light));
            // A faint bounce light from below keeps the dark side readable
            float bounce = Math.Max(0, normal.Y) * 0.22f;
            float b = Math.Min(1, 0.2f + diffuse * 0.88f + bounce);
            return new Vector4(b * edge, b * edge, b * edge, edge);
        });
        sphereShine = Generate(device, SoftSize, SoftSize, (u, v) =>
        {
            float d2 = u * u + v * v;
            if (d2 >= 1) return Vector4.Zero;
            var normal = new Vector3(u, v, MathF.Sqrt(1 - d2));
            float s = MathF.Pow(Math.Max(0, Vector3.Dot(normal, half)), 28) * 0.9f;
            float rim = MathF.Pow(1 - normal.Z, 3) * 0.18f;
            float a = Math.Min(1, s + rim);
            // Zero alpha: the highlight is added on top of whatever is below
            return new Vector4(a, a, a, 0);
        });
        ramp = Generate(device, 1, SoftSize, (_, v) =>
        {
            float a = 1 - (v + 1) / 2;
            return new Vector4(a, a, a, a);
        });
        tube = Generate(device, 1, 32, (_, v) =>
        {
            float z = MathF.Sqrt(Math.Max(0, 1 - v * v));
            float diffuse = Math.Max(0, z * 0.75f - v * 0.6f);
            float spec = MathF.Pow(Math.Max(0, 1 - MathF.Abs(v + 0.42f) * 3.2f), 3) * 0.6f;
            float b = Math.Min(1, 0.22f + diffuse * 0.8f + spec);
            float edge = Math.Clamp((1 - MathF.Abs(v)) * 10, 0, 1);
            return new Vector4(b * edge, b * edge, b * edge, edge);
        });
    }

    private static Texture2D Generate(GraphicsDevice device, int width, int height, Func<float, float, Vector4> shade)
    {
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = width == 1 ? 0 : (x + 0.5f) / width * 2 - 1;
                float v = (y + 0.5f) / height * 2 - 1;
                pixels[y * width + x] = new Color(shade(u, v));
            }
        var texture = new Texture2D(device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    private void DisposeShading()
    {
        soft.Dispose();
        sphere.Dispose();
        sphereShine.Dispose();
        ramp.Dispose();
        tube.Dispose();
    }

    // Scales the brightness of a color while keeping its alpha
    public static Color Shade(Color color, float factor) => new(
        (int)Math.Min(255, color.R * factor), (int)Math.Min(255, color.G * factor),
        (int)Math.Min(255, color.B * factor), color.A);

    public static Color Additive(Color color, float strength = 1) => new(
        (int)Math.Min(255, color.R * strength), (int)Math.Min(255, color.G * strength),
        (int)Math.Min(255, color.B * strength), 0);

    public void Glow(Vector2 center, float radiusX, float radiusY, Color color)
    {
        if (radiusX <= 0 || radiusY <= 0) return;
        batch.Draw(soft, center, null, color, 0, new Vector2(SoftSize / 2f),
            new Vector2(radiusX * 2 / SoftSize, radiusY * 2 / SoftSize), SpriteEffects.None, 0);
    }

    public void Glow(Vector2 center, float radius, Color color) => Glow(center, radius, radius, color);

    // A soft, additive streak along a line: laser cores, engine trails and beams
    public void GlowLine(Vector2 start, Vector2 end, float width, Color color)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length < 0.5f) { Glow(start, width, color); return; }
        batch.Draw(soft, (start + end) / 2, null, color, MathF.Atan2(delta.Y, delta.X), new Vector2(SoftSize / 2f),
            new Vector2((length + width) / SoftSize, width * 2 / SoftSize), SpriteEffects.None, 0);
    }

    public void Sphere(Vector2 center, float radiusX, float radiusY, Color color, float shine = 1)
    {
        if (radiusX <= 0 || radiusY <= 0) return;
        var scale = new Vector2(radiusX * 2 / SoftSize, radiusY * 2 / SoftSize);
        batch.Draw(sphere, center, null, color, 0, new Vector2(SoftSize / 2f), scale, SpriteEffects.None, 0);
        if (shine > 0)
            batch.Draw(sphereShine, center, null, Color.White * shine, 0, new Vector2(SoftSize / 2f), scale, SpriteEffects.None, 0);
    }

    public void Sphere(Vector2 center, float radius, Color color, float shine = 1) => Sphere(center, radius, radius, color, shine);

    // A box at sub-pixel precision: on the supersampled canvas slopes stay smooth
    public void Fill(float x, float y, float w, float h, Color color)
    {
        if (w <= 0 || h <= 0) return;
        batch.Draw(pixel, new Vector2(x, y), null, color, 0, Vector2.Zero, new Vector2(w, h), SpriteEffects.None, 0);
    }

    public void Gradient(float x, float y, float w, float h, Color top, Color bottom)
    {
        if (w <= 0 || h <= 0) return;
        Fill(x, y, w, h, bottom);
        batch.Draw(ramp, new Vector2(x, y), null, top, 0, Vector2.Zero, new Vector2(w, h / SoftSize), SpriteEffects.None, 0);
    }

    // A lit cylinder between two points, shaded across its width
    public void Tube(Vector2 start, Vector2 end, float thickness, Color color)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length < 0.5f || thickness <= 0) return;
        batch.Draw(tube, start, null, color, MathF.Atan2(delta.Y, delta.X), new Vector2(0, 16),
            new Vector2(length, thickness / 32), SpriteEffects.None, 0);
    }

    // A horizontal tube segment: the cross-section shading fills the rectangle top to bottom
    public void TubeStrip(float x, float y, float w, float h, Color color)
    {
        if (w <= 0 || h <= 0) return;
        batch.Draw(tube, new Vector2(x, y), null, color, 0, Vector2.Zero, new Vector2(w, h / 32), SpriteEffects.None, 0);
    }

    // A beveled metal plate lit from the top left
    public void Plate(float x, float y, float w, float h, Color metal, int bevel = 2)
    {
        if (w <= 0 || h <= 0) return;
        Gradient(x, y, w, h, Shade(metal, 1.3f), Shade(metal, 0.62f));
        Box(x, y, w, bevel, Shade(metal, 1.75f) * 0.9f);
        Box(x, y, bevel, h, Shade(metal, 1.45f) * 0.7f);
        Box(x, y + h - bevel, w, bevel, Shade(metal, 0.35f));
        Box(x + w - bevel, y, bevel, h, Shade(metal, 0.45f));
    }

    public void Rivet(float x, float y, Color metal)
    {
        Box(x - 1, y - 1, 3, 3, Shade(metal, 0.4f));
        Box(x - 1, y - 1, 2, 2, Shade(metal, 1.8f));
    }
}
