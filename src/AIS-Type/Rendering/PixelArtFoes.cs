using Microsoft.Xna.Framework;

namespace AisType;

// Shaded art for walls, containers, emplacements, the newer enemy types and the front pod
internal sealed partial class PixelArt
{
    private static readonly Color Gunmetal = new(92, 104, 122);
    private static readonly Color Steel = new(128, 146, 168);
    private static readonly Color Hazard = new(255, 172, 64);

    // The original fighter craft that share sprites, exhaust and hull highlights
    public static bool IsClassicCraft(int kind) => kind is 0 or 1 or 2 or 3 or 5 or 6 or 7 or 9 or 10 or 11 or 14 or (>= 17 and <= 21);

    private bool DrawModernHull(Actor e, Color accent, float time)
    {
        Vector2 p = e.Position;
        switch (e.Kind)
        {
            case 12: WallBlock(e, accent, time); return true;
            case 13: WallLock(p, time); return true;
            case 4: Container(p, accent, time); return true;
            case 8: Cache(p, accent, time); return true;
            case 15:
            case 16: Turret(e, accent, time); return true;
        }
        return false;
    }

    private void WallBlock(Actor e, Color accent, float time)
    {
        float x = e.Position.X - 26, y = e.Position.Y - 26;
        bool shutter = e.Variant == 1;
        Color metal = shutter ? new Color(118, 104, 92) : new Color(84, 96, 116);
        Box(x + 4, y + 5, 52, 52, Color.Black * 0.3f);
        Plate(x, y, 52, 52, metal, 3);
        Plate(x + 8, y + 8, 36, 36, Shade(metal, 0.8f), 2);
        // A glowing seam runs through the armor
        float pulse = 0.55f + 0.25f * MathF.Sin(time * 3 + e.Position.Y * 0.05f);
        Box(x + 11, y + 24, 30, 4, Shade(accent, 0.5f));
        GlowLine(new Vector2(x + 12, y + 26), new Vector2(x + 40, y + 26), 5, Additive(accent, pulse));
        Rivet(x + 6, y + 6, metal);
        Rivet(x + 45, y + 6, metal);
        Rivet(x + 6, y + 45, metal);
        Rivet(x + 45, y + 45, metal);
        if (shutter)
            for (int i = 0; i < 4; i++)
            {
                Line(new Vector2(x + 4 + i * 12, y + 3), new Vector2(x + 10 + i * 12, y + 8), 4, Hazard * 0.85f);
                Line(new Vector2(x + 4 + i * 12, y + 44), new Vector2(x + 10 + i * 12, y + 49), 4, Hazard * 0.85f);
            }
    }

    private void WallLock(Vector2 p, float time)
    {
        float pulse = 0.6f + 0.4f * MathF.Sin(time * 6);
        Plate(p.X - 24, p.Y - 26, 48, 52, new Color(92, 70, 88), 3);
        Glow(p, 30 + pulse * 6, Additive(new Color(255, 110, 80), 0.55f + pulse * 0.3f));
        Sphere(p, 13, new Color(255, 96, 78));
        Glow(p, 7, Additive(new Color(255, 230, 180), 0.9f));
    }

    private void Container(Vector2 p, Color accent, float time)
    {
        Box(p.X - 26, p.Y - 27, 58, 64, Color.Black * 0.3f);
        Plate(p.X - 29, p.Y - 32, 58, 64, new Color(98, 104, 118), 3);
        for (int i = 0; i < 4; i++)
        {
            float rowY = p.Y - 22 + i * 12;
            Plate(p.X - 21, rowY, 34, 9, new Color(62, 84, 98), 1);
            bool lit = i == (int)(time * 3) % 4;
            Box(p.X + 17, rowY + 2, 5, 5, lit ? accent : new Color(35, 57, 68));
            if (lit) Glow(new Vector2(p.X + 19.5f, rowY + 4.5f), 9, Additive(accent, 0.8f));
        }
        Tube(new Vector2(p.X - 31, p.Y - 29), new Vector2(p.X - 31, p.Y + 29), 6, new Color(170, 140, 120));
        Tube(new Vector2(p.X + 31, p.Y - 29), new Vector2(p.X + 31, p.Y + 29), 6, new Color(170, 140, 120));
    }

    private void Cache(Vector2 p, Color accent, float time)
    {
        float bob = MathF.Sin(time * 3) * 1.5f;
        Glow(p, 36, Additive(new Color(255, 200, 90), 0.35f));
        Sphere(p + new Vector2(0, bob), 24, 18, new Color(196, 148, 60));
        Sphere(p + new Vector2(0, bob), 15, 11, new Color(40, 96, 110), 0.6f);
        Text("?", p.X, p.Y - 4 + bob, 1, new Color(255, 236, 170), true);
        float spin = time * 2.2f;
        for (int i = 0; i < 2; i++)
        {
            float a = spin + i * MathF.PI;
            Glow(p + new Vector2(MathF.Cos(a) * 28, MathF.Sin(a) * 10), 5, Additive(accent, 0.9f));
        }
    }

    private void Turret(Actor e, Color accent, float time)
    {
        bool flak = e.Kind == 16;
        int side = e.Variant < 0 ? -1 : 1;
        Vector2 p = e.Position;
        float r = e.Radius;
        // The mounting plate sits against the terrain, the dome faces the corridor
        float baseWidth = flak ? 44 : 34;
        float baseY = side < 0 ? p.Y - r * 0.6f - 4 : p.Y + r * 0.6f - 6;
        Plate(p.X - baseWidth / 2, baseY, baseWidth, 10, new Color(96, 98, 112), 2);
        Vector2 dir = new(MathF.Cos(e.Angle), MathF.Sin(e.Angle));
        Vector2 normal = new(-dir.Y, dir.X);
        float barrel = flak ? 26 : 22;
        if (flak)
        {
            Tube(p + normal * 5, p + normal * 5 + dir * barrel, 7, Gunmetal);
            Tube(p - normal * 5, p - normal * 5 + dir * barrel, 7, Gunmetal);
        }
        else Tube(p, p + dir * barrel, 8, Gunmetal);
        Sphere(p + dir * barrel, 4, Shade(Gunmetal, 0.7f), 0.4f);
        Sphere(p, r * 0.8f, flak ? new Color(170, 96, 80) : Steel);
        Box(p.X - r * 0.8f, p.Y - 1, r * 1.6f, 2, Shade(Gunmetal, 0.5f) * 0.7f);
        Glow(p - new Vector2(r * 0.15f, r * 0.15f), 3, Additive(accent, 0.9f));
        // Charging muzzle warns of the next shot
        if (e.AttackCooldown < 0.45f && e.Timer >= 0.6f)
        {
            float glow = 1 - Math.Clamp(e.AttackCooldown / 0.45f, 0, 1);
            Glow(p + dir * (barrel + 3), 6 + glow * 10, Additive(new Color(255, 130, 96), 0.4f + glow * 0.6f));
        }
    }

    // Small effects on top of the sprite-based newer craft
    public void CraftExtras(Actor e, Color accent, float time)
    {
        Vector2 p = e.Position;
        if (e.Kind == 21)
        {
            // The lancer's nose swells while the lance charges
            float charge = e.Timer >= 0.6f ? 1 - Math.Clamp(e.AttackCooldown / 1.1f, 0, 1) : 0;
            if (charge > 0)
            {
                Vector2 nose = p - new Vector2(e.Radius * 1.3f, 0);
                Glow(nose, 6 + charge * 18, Additive(new Color(255, 90, 90), 0.3f + charge * 0.6f));
                Glow(nose, 3 + charge * 4, Additive(Color.White, charge));
            }
        }
        else if (e.Kind == 20 && (int)(time * 4 + p.Y) % 2 == 0)
            Glow(p + new Vector2(0, e.Radius * 0.3f), 5, Additive(new Color(255, 110, 90), 0.9f));
        else if (e.Kind == 19 && e.Variant == 0)
            Glow(p - new Vector2(e.Radius * 0.9f, 0), 5, Additive(new Color(255, 90, 80), 0.9f));
    }

    private void Exhaust(Vector2 nozzle, float size, float time, float seed)
    {
        float flicker = 0.75f + 0.25f * MathF.Sin(time * 31 + seed * 0.13f);
        GlowLine(nozzle, nozzle + new Vector2(16 * size * flicker, 0), 6 * size, Additive(new Color(255, 160, 80), 0.75f));
        Glow(nozzle, 4 * size, Additive(new Color(255, 236, 190), 0.9f));
    }

    // Side drones: compact shaded gun pods with a lens
    public void SideDrone(Vector2 p, float time, Color accent)
    {
        Exhaust(p + new Vector2(-13, 0), 0.7f, time, p.Y);
        Sphere(p, 15, 9, new Color(96, 140, 168));
        Tube(new Vector2(p.X + 4, p.Y + 1), new Vector2(p.X + 17, p.Y + 1), 4, Gunmetal);
        Sphere(new Vector2(p.X + 3, p.Y - 1), 5, 4, accent, 1.2f);
    }

    // The front pod: an energy core held by three rotating claws
    public void FrontPod(Vector2 p, float time, Color accent, bool detached)
    {
        float spin = time * (detached ? 7 : 2.5f);
        Glow(p, detached ? 34 : 26, Additive(accent, detached ? 0.55f : 0.35f));
        for (int i = 0; i < 3; i++)
        {
            float a = spin + i * MathHelper.TwoPi / 3;
            Vector2 from = p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 17;
            Vector2 to = p + new Vector2(MathF.Cos(a + 0.9f), MathF.Sin(a + 0.9f)) * 17;
            Tube(from, to, 6, new Color(206, 186, 140));
            Sphere(from, 4, new Color(230, 210, 160), 0.8f);
        }
        Sphere(p, 11, Color.Lerp(accent, Color.White, 0.35f), 1.2f);
        Glow(p, 7, Additive(Color.White, 0.85f + 0.15f * MathF.Sin(time * 12)));
    }
}
