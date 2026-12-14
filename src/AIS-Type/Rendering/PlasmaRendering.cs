using Microsoft.Xna.Framework;

namespace AisType;

// The charged shot: a plasma orb with a white-hot core, stepped energy shells, a spinning
// spiral and crackling lightning. While charging, sparks are drawn into it; in flight it
// trails afterimages and plasma flames behind a bright shock front.
internal sealed partial class AisGame
{
    private static float PlasmaHash(int n)
    {
        float value = MathF.Sin(n * 12.9898f) * 43758.547f;
        return value - MathF.Floor(value);
    }

    // charge: 0..1 of a full charge; velocity is zero while the orb is still on the nose
    private void DrawPlasmaOrb(Vector2 center, float radius, float charge, Vector2 velocity, int seed)
    {
        Color accent = simulation.Level.Accent;
        Color hot = Color.Lerp(accent, Color.White, 0.55f);
        bool flying = velocity.LengthSquared() > 1;
        Vector2 forward = flying ? Vector2.Normalize(velocity) : Vector2.UnitX;
        Vector2 across = new(-forward.Y, forward.X);
        float pulse = 1 + 0.05f * MathF.Sin(clock * 20 + seed);
        float r = radius * pulse;

        if (flying)
        {
            // Afterimages fading out behind the orb
            for (int i = 5; i >= 1; i--)
            {
                Vector2 ghost = center - forward * r * 0.5f * i;
                art.Ellipse(ghost.X, ghost.Y, r * (1 - i * 0.13f), r * (1 - i * 0.13f), PixelArt.Additive(accent, 0.1f * (1 - i / 6f)));
            }
            // Plasma flames streaming back from the rear edge
            for (int i = 0; i < 7; i++)
            {
                float offset = (i - 3) / 3f;
                Vector2 start = center - forward * r * 0.6f + across * offset * r * 0.75f;
                float length = r * (1.6f + 0.9f * PlasmaHash(i * 31 + (int)(clock * 18) + seed));
                Vector2 previous = start;
                for (int s = 1; s <= 5; s++)
                {
                    float f = s / 5f;
                    Vector2 next = start - forward * length * f
                        + across * MathF.Sin(clock * 16 + i * 1.7f + f * 5) * r * 0.12f * f;
                    art.Line(previous, next, Math.Max(1, 5 * (1 - f)), PixelArt.Additive(f < 0.4f ? hot : accent, 0.75f * (1 - f)));
                    previous = next;
                }
            }
        }
        else
        {
            // Sparks pulled in from all around while it charges
            for (int i = 0; i < 14; i++)
            {
                float phase = (clock * 1.4f + PlasmaHash(i * 7)) % 1;
                float angle = PlasmaHash(i * 13 + (int)(clock * 1.4f + PlasmaHash(i * 7))) * MathHelper.TwoPi;
                Vector2 dir = new(MathF.Cos(angle), MathF.Sin(angle));
                float distance = r * (2.6f - 1.7f * phase);
                Vector2 at = center + dir * distance;
                art.Line(at, at - dir * (8 + 10 * phase), 2, PixelArt.Additive(hot, phase));
                art.Box(at.X - 1.5f, at.Y - 1.5f, 3, 3, PixelArt.Additive(Color.White, phase));
            }
        }

        // Aura and stepped energy shells, brightening toward a white-hot core
        art.Glow(center, r * 1.8f, PixelArt.Additive(accent, 0.12f + 0.06f * charge));
        art.Glow(center, r * 1.25f, PixelArt.Additive(accent, 0.18f));
        art.Ellipse(center.X, center.Y, r, r, PixelArt.Additive(accent, 0.22f));
        art.Ellipse(center.X, center.Y, r * 0.78f, r * 0.78f, PixelArt.Additive(accent, 0.22f));
        art.Ellipse(center.X, center.Y, r * 0.52f, r * 0.52f, PixelArt.Additive(hot, 0.3f));
        art.Ellipse(center.X, center.Y, r * 0.26f, r * 0.26f, PixelArt.Additive(Color.White, 0.75f));

        // Three spiral arms spinning through the orb
        for (int arm = 0; arm < 3; arm++)
            for (int dot = 0; dot < 9; dot++)
            {
                float f = dot / 8f;
                float angle = clock * 7 + arm * MathHelper.TwoPi / 3 + f * 2.6f;
                Vector2 at = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * r * (0.2f + 0.8f * f);
                float size = 2 + 3 * (1 - f);
                art.Box(at.X - size / 2, at.Y - size / 2, size, size, PixelArt.Additive(f < 0.5f ? Color.White : hot, 0.75f - 0.4f * f));
            }

        // Lightning: jagged arcs from the core out past the rim, re-formed about 24 times a second
        int frame = (int)(clock * 24) + seed * 101;
        int arcs = 3 + (int)(charge * 3);
        for (int a = 0; a < arcs; a++)
        {
            float angle = PlasmaHash(frame * 7 + a * 19) * MathHelper.TwoPi;
            Vector2 dir = new(MathF.Cos(angle), MathF.Sin(angle));
            Vector2 side = new(-dir.Y, dir.X);
            Vector2 previous = center + dir * r * 0.3f;
            const int Steps = 5;
            for (int s = 1; s <= Steps; s++)
            {
                float reach = r * (0.3f + (0.95f + 0.35f * charge) * s / Steps);
                float jitter = (PlasmaHash(frame * 13 + a * 31 + s * 5) - 0.5f) * r * 0.45f;
                Vector2 next = center + dir * reach + side * jitter;
                art.Line(previous, next, 4, PixelArt.Additive(accent, 0.35f));
                art.Line(previous, next, 2, PixelArt.Additive(Color.White, 0.8f));
                previous = next;
            }
            art.Glow(previous, 5, PixelArt.Additive(hot, 0.9f));
        }

        if (flying)
        {
            // A bright shock front pushing ahead of the orb
            Vector2 front = center + forward * r * 0.8f;
            art.Glow(front, r * 0.3f, r * 0.95f, PixelArt.Additive(hot, 0.2f));
            art.Glow(front, r * 0.12f, r * 0.7f, PixelArt.Additive(Color.White, 0.35f));
        }
        else if (charge >= 1)
        {
            // Fully charged: a bright ring of beads circles the orb
            for (int bead = 0; bead < 20; bead++)
            {
                float angle = -clock * 3 + bead * MathHelper.TwoPi / 20;
                Vector2 at = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * r * 1.15f;
                art.Box(at.X - 2, at.Y - 2, 4, 4, PixelArt.Additive(Color.White, 0.6f + 0.4f * MathF.Sin(clock * 12 + bead)));
            }
        }
    }
}
