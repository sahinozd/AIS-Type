using Microsoft.Xna.Framework;

namespace AisType;

// Pixel-art shading primitives for a 32-bit era 2D look: shapes are lit and shaded,
// but in hard color bands snapped to the logical pixel grid instead of soft gradients.
// A color with zero alpha draws additively in the premultiplied alpha blend, which
// lets highlights and glows add light without switching blend states.
internal sealed partial class PixelArt
{
    // Scales the brightness of a color while keeping its alpha
    public static Color Shade(Color color, float factor) => new(
        (int)Math.Min(255, color.R * factor), (int)Math.Min(255, color.G * factor),
        (int)Math.Min(255, color.B * factor), color.A);

    public static Color Additive(Color color, float strength = 1) => new(
        (int)Math.Min(255, color.R * strength), (int)Math.Min(255, color.G * strength),
        (int)Math.Min(255, color.B * strength), 0);

    // A stepped halo: concentric bands that brighten toward the center
    public void Glow(Vector2 center, float radiusX, float radiusY, Color color)
    {
        radiusX *= 0.75f;
        radiusY *= 0.75f;
        if (radiusX < 0.5f || radiusY < 0.5f) return;
        int bands = radiusX < 6 ? 2 : 3;
        for (int i = 0; i < bands; i++)
        {
            float f = 1 - i / (float)bands;
            Ellipse(center.X, center.Y, radiusX * f, radiusY * f, color * (1f / bands));
        }
    }

    public void Glow(Vector2 center, float radius, Color color) => Glow(center, radius, radius, color);

    // A banded beam: a translucent outer band around a brighter core
    public void GlowLine(Vector2 start, Vector2 end, float width, Color color)
    {
        if ((end - start).LengthSquared() < 0.25f) { Glow(start, width, color); return; }
        Line(start, end, width, color * 0.45f);
        Line(start, end, Math.Max(1, width * 0.45f), color * 0.55f);
    }

    // A pixel-art sphere: dark rim, mid tone, lit face and a hard highlight
    public void Sphere(Vector2 center, float radiusX, float radiusY, Color color, float shine = 1)
    {
        if (radiusX < 0.5f || radiusY < 0.5f) return;
        Ellipse(center.X, center.Y, radiusX, radiusY, Shade(color, 0.45f));
        Ellipse(center.X - radiusX * 0.1f, center.Y - radiusY * 0.12f, radiusX * 0.8f, radiusY * 0.78f, Shade(color, 0.75f));
        Ellipse(center.X - radiusX * 0.22f, center.Y - radiusY * 0.26f, radiusX * 0.5f, radiusY * 0.46f, color);
        if (radiusX >= 3)
            Ellipse(center.X - radiusX * 0.32f, center.Y - radiusY * 0.38f, radiusX * 0.2f, radiusY * 0.18f, Shade(color, 1.5f));
        if (shine > 0 && radiusX >= 5)
            Box(center.X - radiusX * 0.38f, center.Y - radiusY * 0.45f, 2, 2, Color.White * Math.Min(1, shine * 0.8f));
    }

    public void Sphere(Vector2 center, float radius, Color color, float shine = 1) => Sphere(center, radius, radius, color, shine);

    public void Fill(float x, float y, float w, float h, Color color) => Box(x, y, w, h, color);

    // A vertical ramp in hard steps
    public void Gradient(float x, float y, float w, float h, Color top, Color bottom)
    {
        if (w <= 0 || h <= 0) return;
        int bands = (int)Math.Clamp(h / 7, 2, 5);
        int start = (int)y, end = (int)(y + h);
        for (int i = 0; i < bands; i++)
        {
            int from = start + (end - start) * i / bands;
            int to = start + (end - start) * (i + 1) / bands;
            Box(x, from, w, to - from, Color.Lerp(top, bottom, (i + 0.5f) / bands));
        }
    }

    // A cylinder between two points: shadow, body and a highlight line on the lit side
    public void Tube(Vector2 start, Vector2 end, float thickness, Color color)
    {
        Vector2 delta = end - start;
        if (delta.LengthSquared() < 0.25f || thickness <= 0) return;
        delta.Normalize();
        Vector2 normal = new(-delta.Y, delta.X);
        // Light comes from the top left
        if (normal.Y > 0 || (normal.Y == 0 && normal.X > 0)) normal = -normal;
        Line(start, end, thickness, Shade(color, 0.5f));
        Vector2 body = normal * (thickness * 0.12f);
        Line(start + body, end + body, thickness * 0.66f, Shade(color, 0.9f));
        Vector2 shine = normal * (thickness * 0.24f);
        Line(start + shine, end + shine, Math.Max(1, thickness * 0.2f), Shade(color, 1.5f));
    }

    // A horizontal tube segment in bands: used for conduits that follow the terrain
    public void TubeStrip(float x, float y, float w, float h, Color color)
    {
        if (w <= 0 || h <= 0) return;
        Box(x, y, w, h, Shade(color, 0.5f));
        Box(x, y + h * 0.12f, w, h * 0.56f, Shade(color, 0.9f));
        Box(x, y + h * 0.2f, w, Math.Max(1, h * 0.16f), Shade(color, 1.5f));
    }

    // A beveled metal plate lit from the top left
    public void Plate(float x, float y, float w, float h, Color metal, int bevel = 2)
    {
        if (w <= 0 || h <= 0) return;
        Gradient(x, y, w, h, Shade(metal, 1.2f), Shade(metal, 0.7f));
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
