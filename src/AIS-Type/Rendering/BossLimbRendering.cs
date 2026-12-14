using Microsoft.Xna.Framework;

namespace AisType;

// Each mission boss has its own kind of limb. Limbs are built from the boss's own artwork:
// segments are plated with a strip of its hull, outlined like the sprite, and the details are
// painted in the hull's main color with the same hard shading bands. The pose comes from the
// simulation, so what is seen is exactly what collides. Whole limbs are drawn behind the hull,
// rooted inside it, and reach out past its silhouette.
internal sealed partial class AisGame
{
    private Color LimbMetal => Color.Lerp(bosses.Palette(levelIndex), BossSprites.HullTint(levelIndex), 0.2f);
    private static readonly Color LimbOutline = new(14, 12, 18);

    private static Vector2 Rotate(Vector2 v, float angle) => new(
        v.X * MathF.Cos(angle) - v.Y * MathF.Sin(angle), v.X * MathF.Sin(angle) + v.Y * MathF.Cos(angle));

    private static Vector2 Direction(Vector2 from, Vector2 to)
    {
        Vector2 d = to - from;
        return d.LengthSquared() > 0.01f ? Vector2.Normalize(d) : new Vector2(-1, 0);
    }

    // A smooth curve through a, b and c that reaches b exactly halfway along, so a limb bends at
    // its elbow where the other parts join it (a Catmull-Rom spline, which does not overshoot)
    private static Vector2 Spline(Vector2 a, Vector2 b, Vector2 c, float t) => t < 0.5f
        ? Vector2.CatmullRom(a, a, b, c, t * 2)
        : Vector2.CatmullRom(a, b, c, c, t * 2 - 1);

    // A plated segment with the sprite's dark outline and a lit edge
    private void Segment(Vector2 start, Vector2 end, float thickness, int seed)
    {
        art.Tube(start, end, thickness + 4, LimbOutline);
        bosses.DrawPlating(batch, levelIndex, start, end, thickness, BossSprites.HullTint(levelIndex), seed);
        Vector2 normal = Rotate(Direction(start, end), -MathHelper.PiOver2) * thickness * 0.3f;
        art.Line(start + normal, end + normal, 2, PixelArt.Shade(LimbMetal, 1.5f) * 0.5f);
    }

    // A hard-edged detail in the hull's color: an outline and two shading bands
    private void Plate(Vector2 start, Vector2 end, float thickness, float shade = 1)
    {
        art.Tube(start, end, thickness + 3, LimbOutline);
        art.Tube(start, end, thickness, PixelArt.Shade(LimbMetal, 0.7f * shade));
        art.Tube(start, end, Math.Max(1, thickness * 0.45f), PixelArt.Shade(LimbMetal, 1.2f * shade));
    }

    private void Joint(Vector2 at, float radius)
    {
        radius *= 0.65f;
        art.Sphere(at, radius + 2, LimbOutline, 0);
        art.Sphere(at, radius, PixelArt.Shade(LimbMetal, 0.9f));
    }

    // A tapering spike, as on the hull's own spines and horns
    private void Spike(Vector2 root, Vector2 tip, float thickness)
    {
        Vector2 mid = Vector2.Lerp(root, tip, 0.55f);
        Plate(root, mid, thickness);
        Plate(mid, tip, Math.Max(2, thickness * 0.45f), 1.15f);
    }

    // A chain of plated links along a curve, thinning toward its end
    private void Chain(Vector2 a, Vector2 b, Vector2 c, int links, float from, float to, float thick, float thin, int seed, bool joints)
    {
        Vector2 previous = Spline(a, b, c, from);
        for (int i = 1; i <= links; i++)
        {
            float t = from + (to - from) * i / links;
            Vector2 next = Spline(a, b, c, t);
            float thickness = MathHelper.Lerp(thick, thin, t);
            Segment(previous, next, thickness, seed + i);
            if (joints) Joint(previous, thickness * 0.5f);
            previous = next;
        }
    }

    // The upper limbs; drawn before the hull, like everything else on the limbs
    private void DrawBossLimbs()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            BossArmPose arm = simulation.GetBossArmPose(side);
            // A plated root ties every limb to the body
            Segment(simulation.LimbRoot(side), arm.Shoulder, 20, 40);
            Joint(arm.Shoulder, 15);
            switch (simulation.LimbStyle)
            {
                case BossLimbStyle.Pincers:
                    Segment(arm.Elbow, arm.WingTip, 13, 7);
                    Spike(arm.WingTip, arm.WingTip + Direction(arm.Elbow, arm.WingTip) * 22 + new Vector2(0, side * 8), 8);
                    Joint(arm.WingTip, 8);
                    Segment(arm.Shoulder, arm.Elbow, 30, 2);
                    break;
                case BossLimbStyle.Stingers:
                    Chain(arm.Elbow, (arm.Elbow + arm.WingTip) / 2 + new Vector2(18, 0), arm.WingTip, 4, 0, 1, 14, 8, 20, true);
                    Spike(arm.WingTip, arm.WingTip + Direction(arm.Elbow, arm.WingTip) * 22, 8);
                    Chain(arm.Shoulder, arm.Elbow, arm.Gun, 4, 0, 0.5f, 26, 14, 0, true);
                    break;
                case BossLimbStyle.Glitch:
                    DrawGlitchBack(arm, side);
                    break;
                case BossLimbStyle.Fins:
                    DrawFin(arm, side);
                    Segment(arm.Shoulder, arm.Elbow, 18, 3);
                    break;
                case BossLimbStyle.Lances:
                {
                    Vector2 across = Rotate(Direction(arm.Elbow, arm.WingTip), MathHelper.PiOver2) * 9;
                    Plate(arm.Elbow + across, arm.WingTip + across * 0.4f, 4);
                    Plate(arm.Elbow - across, arm.WingTip - across * 0.4f, 4);
                    Segment(arm.Elbow, arm.WingTip, 9, 13);
                    Segment(arm.Shoulder, arm.Elbow, 26, 1);
                    break;
                }
                case BossLimbStyle.Paws:
                {
                    Vector2 mane = arm.WingTip - arm.Elbow;
                    for (int spike = -1; spike <= 1; spike++)
                        Spike(arm.Elbow, arm.Elbow + Rotate(mane, spike * 0.38f) * (spike == 0 ? 1.15f : 0.9f), 14);
                    Segment(arm.Shoulder, arm.Elbow, 36, 2);
                    break;
                }
                case BossLimbStyle.Heads:
                    DrawPipeNeck(arm.Elbow, (arm.Elbow + arm.WingTip) / 2 + new Vector2(14, 0), arm.WingTip, 0, 1, 4, 14, 30);
                    DrawPipeNeck(arm.Shoulder, arm.Elbow, arm.Gun, 0, 0.5f, 3, 24, 0);
                    break;
                case BossLimbStyle.Cranes:
                {
                    art.Line(arm.Elbow, arm.WingTip, 2, LimbOutline);
                    Vector2 hook = arm.WingTip;
                    Plate(hook, hook + new Vector2(0, side * 12), 5);
                    Plate(hook + new Vector2(0, side * 12), hook + new Vector2(-10, side * 7), 5);
                    Lattice(arm.Shoulder, arm.Elbow, 22, 1);
                    Gear(arm.Shoulder, 16, Simulation.Stepped(simulation.Boss!.Timer) * 2.6f * side);
                    break;
                }
                default:
                {
                    Color glow = BossGlow;
                    float fin = 0.45f + 0.2f * MathF.Sin(simulation.Boss!.Timer * 5 + side);
                    art.GlowLine(arm.Elbow, arm.WingTip, 24, PixelArt.Additive(glow, fin * 0.55f));
                    Segment(arm.Elbow, arm.WingTip, 9, 5);
                    art.GlowLine(arm.Elbow, arm.WingTip, 3, PixelArt.Additive(Color.Lerp(glow, Color.White, 0.5f), fin + 0.3f));
                    art.Glow(arm.WingTip, 10, PixelArt.Additive(glow, 1f));
                    Segment(arm.Shoulder, arm.Elbow, 24, 1);
                    // A bright hydraulic piston along the upper arm
                    art.Tube(Vector2.Lerp(arm.Shoulder, arm.Elbow, 0.15f), Vector2.Lerp(arm.Shoulder, arm.Elbow, 0.85f), 5,
                        PixelArt.Shade(LimbMetal, 1.5f));
                    break;
                }
            }
        }
    }

    // The forearms and weapons, also behind the hull; the weapons kick back when they fire
    private void DrawBossGuns()
    {
        float recoil = simulation.BossMuzzleFlash > 0 ? simulation.BossMuzzleFlash / 0.12f * 7 : 0;
        float charge = simulation.BossCharge, lunge = simulation.BossLunge;
        Color glow = BossGlow;
        for (int side = -1; side <= 1; side += 2)
        {
            BossArmPose arm = simulation.GetBossArmPose(side);
            Vector2 gun = arm.Gun + new Vector2(recoil, 0);
            Vector2 forward = Direction(arm.Elbow, arm.Gun);
            switch (simulation.LimbStyle)
            {
                case BossLimbStyle.Pincers:
                    Segment(arm.Elbow, gun, 24, 9);
                    Joint(arm.Elbow, 15);
                    DrawPincer(gun, forward, Math.Clamp(0.22f + 0.55f * charge - 0.6f * lunge, 0.05f, 0.8f));
                    break;
                case BossLimbStyle.Stingers:
                    Chain(arm.Shoulder, arm.Elbow, gun, 4, 0.5f, 1, 26, 14, 5, true);
                    DrawStinger(gun, forward, glow);
                    break;
                case BossLimbStyle.Glitch:
                    DrawGlitchFront(arm, gun, side, glow);
                    break;
                case BossLimbStyle.Fins:
                    Segment(arm.Elbow, gun, 12, 12);
                    Joint(arm.Elbow, 12);
                    DrawDispatcher(gun, forward, glow);
                    break;
                case BossLimbStyle.Lances:
                    Segment(arm.Elbow, gun, 14, 6);
                    // Event streams flow along the lance toward its tip
                    for (int i = 0; i < 6; i++)
                    {
                        float f = (clock * 1.6f + i / 6f) % 1;
                        art.Glow(Vector2.Lerp(arm.Elbow, gun, f), 4, PixelArt.Additive(glow, 0.9f * MathF.Sin(f * MathF.PI)));
                    }
                    Joint(arm.Elbow, 13);
                    DrawLanceHead(gun, forward, glow, charge);
                    break;
                case BossLimbStyle.Paws:
                    Segment(arm.Elbow, gun, 30, 10);
                    Joint(arm.Elbow, 18);
                    DrawPaw(gun, forward, lunge);
                    break;
                case BossLimbStyle.Heads:
                    DrawPipeNeck(arm.Shoulder, arm.Elbow, gun, 0.5f, 1, 3, 24, 5);
                    DrawHydraHead(gun, forward, 1.4f, 0.12f + 0.45f * charge + 0.3f * lunge, glow);
                    DrawHydraHead(arm.WingTip, Direction(arm.Elbow, arm.WingTip), 0.85f,
                        0.15f + 0.2f * MathF.Max(0, MathF.Sin(simulation.Boss!.Timer * 3 + side)), glow);
                    break;
                case BossLimbStyle.Cranes:
                    Lattice(arm.Elbow, gun, 16, 7);
                    Gear(arm.Elbow, 13, -Simulation.Stepped(simulation.Boss!.Timer) * 3.4f * side);
                    DrawCannon(gun, forward);
                    break;
                default:
                    Segment(arm.Elbow, gun, 18, 3);
                    Joint(arm.Elbow, 13);
                    art.Glow(arm.Elbow, 5, PixelArt.Additive(glow, 0.8f));
                    DrawGunPod(gun, glow);
                    break;
            }
            // Every weapon glows brighter while the boss charges its next attack
            if (charge > 0)
                art.Glow(simulation.BossGunPosition(side) + new Vector2(recoil, 0), 6 + charge * 14, PixelArt.Additive(glow, charge));
        }
    }

    // ---- Aries: hydraulic arms with an energy fin and a twin-barrel pod ----
    private void DrawGunPod(Vector2 gun, Color glow)
    {
        Plate(gun + new Vector2(0, -5), gun + new Vector2(-30, -5), 6);
        Plate(gun + new Vector2(0, 5), gun + new Vector2(-30, 5), 6);
        Plate(gun + new Vector2(-22, 0), gun + new Vector2(-33, 0), 20, 0.8f);
        art.Sphere(gun, 19, 15, LimbOutline, 0);
        art.Sphere(gun, 17, 13, LimbMetal);
        art.Glow(gun + new Vector2(5, -3), 5, PixelArt.Additive(glow, 1f));
    }

    // ---- Cancer: armored claws that gape while charging and snap shut ----
    private void DrawPincer(Vector2 gun, Vector2 forward, float open)
    {
        Segment(gun - forward * 10, gun + forward * 8, 30, 2);
        for (int jaw = -1; jaw <= 1; jaw += 2)
        {
            Vector2 mid = gun + Rotate(forward, jaw * open) * 40;
            Vector2 tip = mid + Rotate(forward, -jaw * 0.6f) * 34;
            Segment(gun, mid, 22, 4 + jaw);
            Spike(mid, tip, 17);
        }
    }

    // ---- Scorpio: segmented tails ending in venom stingers ----
    private void DrawStinger(Vector2 gun, Vector2 forward, Color glow)
    {
        Joint(gun, 16);
        Vector2 tip = gun + Rotate(forward, 0.35f) * 42;
        Spike(gun, tip, 13);
        float pulse = 0.6f + 0.4f * MathF.Sin(clock * 9);
        art.Glow(tip, 7 + pulse * 4, PixelArt.Additive(glow, pulse));
    }

    // ---- Gemini: twin arms that glitch between positions ----
    private bool LimbGlitching(int side)
    {
        int frame = (int)MathF.Floor(simulation.Boss!.Timer * 7);
        return Simulation.Noise(frame, side + 3) > 0.8f;
    }

    private void GhostLine(Vector2 start, Vector2 end, float thickness, bool glitching)
    {
        float split = glitching ? 7 : 3;
        art.Line(start + new Vector2(split, 0), end + new Vector2(split, 0), thickness, PixelArt.Additive(new Color(255, 60, 90), 0.4f));
        art.Line(start - new Vector2(split, 0), end - new Vector2(split, 0), thickness, PixelArt.Additive(new Color(60, 220, 255), 0.4f));
    }

    private void SquareJoint(Vector2 at, float half)
    {
        art.Box(at.X - half - 2, at.Y - half - 2, half * 2 + 4, half * 2 + 4, LimbOutline);
        art.Box(at.X - half, at.Y - half, half * 2, half * 2, PixelArt.Shade(LimbMetal, 0.75f));
        art.Box(at.X - half, at.Y - half, half * 2, half * 0.6f, PixelArt.Shade(LimbMetal, 1.3f));
    }

    private void DrawGlitchBack(BossArmPose arm, int side)
    {
        bool glitching = LimbGlitching(side);
        GhostLine(arm.Shoulder, arm.Elbow, 18, glitching);
        GhostLine(arm.Elbow, arm.WingTip, 9, glitching);
        Segment(arm.Elbow, arm.WingTip, 11, 6);
        SquareJoint(arm.WingTip, 8);
        Segment(arm.Shoulder, arm.Elbow, 24, 2);
    }

    private void DrawGlitchFront(BossArmPose arm, Vector2 gun, int side, Color glow)
    {
        bool glitching = LimbGlitching(side);
        GhostLine(arm.Elbow, gun, 14, glitching);
        Segment(arm.Elbow, gun, 18, 11);
        SquareJoint(arm.Elbow, 11);
        float split = glitching ? 7 : 3;
        art.Box(gun.X - 44 + split, gun.Y - 12, 50, 24, PixelArt.Additive(new Color(255, 60, 90), 0.35f));
        art.Box(gun.X - 44 - split, gun.Y - 12, 50, 24, PixelArt.Additive(new Color(60, 220, 255), 0.35f));
        art.Box(gun.X - 46, gun.Y - 14, 54, 28, LimbOutline);
        art.Box(gun.X - 44, gun.Y - 12, 50, 24, PixelArt.Shade(LimbMetal, 0.7f));
        art.Box(gun.X - 44, gun.Y - 12, 50, 9, LimbMetal);
        art.Box(gun.X - 44, gun.Y - 12, 50, 3, PixelArt.Shade(LimbMetal, 1.5f));
        art.Glow(gun + new Vector2(-40, 0), 6, PixelArt.Additive(glow, 1f));
        // A torn slice through the arm while it glitches
        if (glitching)
        {
            Vector2 at = Vector2.Lerp(arm.Shoulder, gun, 0.55f);
            art.Box(at.X - 46, at.Y - 2, 92, 4, PixelArt.Additive(Color.White, 0.7f));
        }
    }

    // ---- Pisces: fins that beat around dispatcher stalks ----
    private void DrawFin(BossArmPose arm, int side)
    {
        Color glow = BossGlow;
        Vector2 spine = arm.WingTip - arm.Elbow;
        // The membrane is a fan of rays, like the fins on the hull
        for (int ray = 6; ray >= 1; ray--)
        {
            Vector2 end = arm.Elbow + Rotate(spine, -side * ray * 0.14f) * (1 - ray * 0.08f);
            art.Line(arm.Elbow, end, 8, PixelArt.Shade(LimbMetal, 0.5f + ray * 0.04f) * 0.9f);
            art.Line(arm.Elbow, end, 2, PixelArt.Shade(LimbMetal, 1.35f));
            art.Glow(end, 3, PixelArt.Additive(glow, 0.5f));
        }
        Segment(arm.Elbow, arm.WingTip, 11, 8);
    }

    private void DrawDispatcher(Vector2 gun, Vector2 forward, Color glow)
    {
        for (int prong = -1; prong <= 1; prong++)
            Spike(gun, gun + Rotate(forward, prong * 0.55f) * (prong == 0 ? 36 : 24), 8);
        Joint(gun, 15);
        // Events orbit the emitter before they are dispatched
        for (int i = 0; i < 3; i++)
        {
            float angle = clock * 4 + i * MathHelper.TwoPi / 3;
            art.Glow(gun + new Vector2(MathF.Cos(angle) * 20, MathF.Sin(angle) * 12), 4, PixelArt.Additive(glow, 0.95f));
        }
    }

    // ---- Sagittarius: long lances carrying event streams ----
    private void DrawLanceHead(Vector2 gun, Vector2 forward, Color glow, float charge)
    {
        Spike(gun, gun + forward * 48, 16);
        Plate(gun + Rotate(forward, 1.6f) * 15, gun + Rotate(forward, -1.6f) * 15, 7);
        art.Glow(gun + forward * 48, 5 + charge * 9, PixelArt.Additive(glow, 0.6f + charge * 0.4f));
    }

    // ---- Leo: heavy clawed paws that take turns pounding ----
    private void DrawPaw(Vector2 gun, Vector2 forward, float lunge)
    {
        Segment(gun - forward * 12, gun + forward * 12, 38, 6);
        float spread = 0.42f + 0.25f * lunge;
        for (int talon = -1; talon <= 1; talon++)
        {
            Vector2 dir = Rotate(forward, talon * spread);
            Vector2 root = gun + dir * 14;
            Spike(root, root + Rotate(dir, -talon * 0.4f + 0.25f) * 34, 14);
        }
    }

    // ---- Taurus: the Pipeline Hydra's necks and heads ----
    private void DrawPipeNeck(Vector2 a, Vector2 b, Vector2 c, float from, float to, int links, float thickness, int seed)
    {
        Vector2 previous = Spline(a, b, c, from);
        for (int i = 1; i <= links; i++)
        {
            Vector2 next = Spline(a, b, c, from + (to - from) * i / links);
            Segment(previous, next, thickness, seed + i);
            // Pipe flanges between the sections
            Vector2 across = Rotate(Direction(previous, next), MathHelper.PiOver2) * (thickness * 0.65f);
            Plate(next + across, next - across, 5, 0.9f);
            previous = next;
        }
    }

    private void DrawHydraHead(Vector2 at, Vector2 forward, float size, float open, Color glow)
    {
        Vector2 across = Rotate(forward, MathHelper.PiOver2);
        // Horns sweep back from the skull, like the hull's own
        Spike(at - forward * 4 * size + across * 9 * size, at - forward * 22 * size + across * 20 * size, 7 * size);
        Spike(at - forward * 4 * size - across * 9 * size, at - forward * 22 * size - across * 20 * size, 7 * size);
        for (int jaw = -1; jaw <= 1; jaw += 2)
            Spike(at + forward * 6 * size, at + forward * 6 * size + Rotate(forward, jaw * open) * 30 * size, 9 * size);
        Joint(at, 14 * size);
        Segment(at, at + forward * 16 * size, 18 * size, 3);
        for (int eye = -1; eye <= 1; eye += 2)
            art.Glow(at + forward * 4 * size + across * eye * 6 * size, 3.5f * size, PixelArt.Additive(glow, 1f));
    }

    // ---- Capricorn: old lattice cranes with geared joints ----
    private void Lattice(Vector2 start, Vector2 end, float width, int seed)
    {
        Vector2 across = Rotate(Direction(start, end), MathHelper.PiOver2) * (width / 2);
        Segment(start + across, end + across, 7, seed);
        Segment(start - across, end - across, 7, seed + 1);
        int braces = Math.Max(2, (int)((end - start).Length() / 12));
        for (int i = 0; i < braces; i++)
        {
            Vector2 a = Vector2.Lerp(start, end, i / (float)braces) + (i % 2 == 0 ? across : -across);
            Vector2 b = Vector2.Lerp(start, end, (i + 1) / (float)braces) + (i % 2 == 0 ? -across : across);
            Plate(a, b, 3, 1.1f);
        }
    }

    private void Gear(Vector2 at, float radius, float turn)
    {
        for (int tooth = 0; tooth < 8; tooth++)
        {
            Vector2 dir = Rotate(new Vector2(1, 0), turn + tooth * MathHelper.TwoPi / 8);
            Plate(at + dir * radius * 0.7f, at + dir * (radius + 5), 6, 0.9f);
        }
        Joint(at, radius * 0.8f);
        art.Sphere(at, radius * 0.3f, LimbOutline, 0);
    }

    private void DrawCannon(Vector2 gun, Vector2 forward)
    {
        Vector2 muzzle = gun + forward * 40;
        Segment(gun, muzzle, 22, 4);
        Vector2 across = Rotate(forward, MathHelper.PiOver2) * 14;
        for (int band = 1; band <= 2; band++)
        {
            Vector2 at = Vector2.Lerp(gun, muzzle, band / 3f);
            Plate(at + across, at - across, 5, 0.85f);
        }
        art.Sphere(muzzle, 11, LimbOutline, 0);
        Joint(gun, 16);
        // Old machinery belches smoke when it fires
        if (simulation.BossMuzzleFlash > 0)
            art.Glow(muzzle + forward * 12, 16, Color.Black * 0.45f);
    }
}
