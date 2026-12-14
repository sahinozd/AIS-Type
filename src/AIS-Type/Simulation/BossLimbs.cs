using Microsoft.Xna.Framework;

namespace AisType;

// Every mission boss grows its own kind of limb, each with its own way of moving
internal enum BossLimbStyle
{
    Hydraulic,  // Aries: hydraulic arms with energy fins
    Pincers,    // Cancer: armored crab claws that gape while charging and snap shut on the attack
    Stingers,   // Scorpio: segmented tails that whip in waves and end in venom stingers
    Glitch,     // Gemini: wireframe twin arms that glitch and jump between positions
    Fins,       // Pisces: long fins that beat in a swimming stroke around dispatcher stalks
    Lances,     // Sagittarius: long lances that draw back while charging and thrust on the attack
    Paws,       // Leo: heavy clawed paws that take turns pounding
    Heads,      // Taurus: the hydra's pipeline necks, each ending in a snapping head
    Cranes      // Capricorn: old lattice cranes that move in jerky, geared steps
}

internal sealed partial class Simulation
{
    public BossLimbStyle LimbStyle => (BossLimbStyle)Math.Min(LevelIndex, (int)BossLimbStyle.Cranes);

    // How far each boss's limbs are pushed forward (x) and outward (y) so they reach past its own
    // silhouette, measured from the artwork: the large Cancer and Leo hulls need the longest reach
    private static readonly Vector2[] LimbReach =
    [
        new(-70, 10), new(-150, 0), new(-60, 30), new(-50, 10), new(0, 5),
        new(0, -15), new(-110, 10), new(0, 0), new(-40, 25)
    ];

    // Where every limb is rooted, inside the hull, so each limb stays attached to the body
    public Vector2 LimbRoot(int side) =>
        (Boss ?? throw new InvalidOperationException("No boss is present.")).Position + new Vector2(-8, side * 8);

    public BossArmPose GetBossArmPose(int side)
    {
        BossArmPose raw = RawArmPose(side);
        Vector2 reach = LimbReach[Math.Min(LevelIndex, LimbReach.Length - 1)];
        var offset = new Vector2(reach.X, side * reach.Y);
        return raw with { Elbow = raw.Elbow + offset, Gun = raw.Gun + offset, WingTip = raw.WingTip + offset };
    }

    private BossArmPose RawArmPose(int side)
    {
        if (Boss == null) throw new InvalidOperationException("No boss is present.");
        float t = Boss.Timer, charge = BossCharge, lunge = BossLunge;
        Vector2 p = Boss.Position;
        switch (LimbStyle)
        {
            case BossLimbStyle.Pincers:
            {
                float phase = t * 1.1f + side * 0.9f;
                Vector2 shoulder = p + new Vector2(-10, side * 60);
                Vector2 elbow = shoulder + new Vector2(-34 - 20 * MathF.Sin(phase), side * (70 + 12 * MathF.Cos(phase)));
                // The claw swings in toward the centre line and lunges forward when it snaps
                Vector2 gun = elbow + new Vector2(-66 - 24 * MathF.Sin(phase * 0.8f) - 40 * lunge, -side * (16 + 14 * MathF.Cos(phase)));
                Vector2 wingTip = elbow + new Vector2(42 + 26 * MathF.Cos(phase * 1.3f), side * (34 + 20 * MathF.Sin(phase * 1.3f)));
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            case BossLimbStyle.Stingers:
            {
                float phase = t * 1.6f + side * 1.2f;
                Vector2 shoulder = p + new Vector2(0, side * 60);
                Vector2 elbow = shoulder + new Vector2(-50 - 22 * MathF.Sin(phase), side * (58 + 26 * MathF.Sin(phase * 0.8f)));
                Vector2 gun = elbow + new Vector2(-70 - 26 * MathF.Cos(phase * 1.1f) - 30 * lunge,
                    side * (-10 + 36 * MathF.Sin(phase * 1.4f + 1)));
                Vector2 wingTip = elbow + new Vector2(30 + 32 * MathF.Sin(phase * 0.9f), side * (70 + 16 * MathF.Cos(phase)));
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            case BossLimbStyle.Glitch:
            {
                float phase = t * 1.2f + side * 0.5f;
                // Now and then a limb loses its reference and jumps to a corrupted position
                int frame = (int)MathF.Floor(t * 7);
                Vector2 glitch = Noise(frame, side + 3) > 0.8f
                    ? new Vector2(Noise(frame, side + 11) * 48 - 24, Noise(frame, side + 23) * 48 - 24)
                    : Vector2.Zero;
                Vector2 shoulder = p + new Vector2(-6, side * 64);
                Vector2 elbow = shoulder + new Vector2(-44 - 24 * MathF.Sin(phase), side * (44 + 18 * MathF.Cos(phase))) + glitch * 0.5f;
                Vector2 gun = elbow + new Vector2(-56 - 22 * MathF.Cos(phase * 1.3f), side * (10 + 20 * MathF.Sin(phase * 1.2f))) + glitch;
                Vector2 wingTip = elbow + new Vector2(30 + 28 * MathF.Cos(phase), side * (58 + 20 * MathF.Sin(phase))) + glitch * 0.3f;
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            case BossLimbStyle.Fins:
            {
                // Both fins beat together, like a fish swimming
                float phase = t * 2.2f;
                Vector2 shoulder = p + new Vector2(6, side * 52);
                Vector2 elbow = shoulder + new Vector2(-40 - 12 * MathF.Sin(phase * 0.5f + side), side * (40 + 10 * MathF.Cos(phase * 0.5f)));
                Vector2 gun = elbow + new Vector2(-60 - 26 * MathF.Cos(phase * 0.6f + side * 0.7f), side * (6 + 14 * MathF.Sin(phase * 0.8f)));
                float stroke = 0.45f + 0.8f * (0.5f + 0.5f * MathF.Sin(phase));
                Vector2 wingTip = elbow + new Vector2(MathF.Cos(stroke) * 112, side * MathF.Sin(stroke) * 112);
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            case BossLimbStyle.Lances:
            {
                float phase = t * 1.0f + side * 1.6f;
                Vector2 shoulder = p + new Vector2(-8, side * 72);
                Vector2 elbow = shoulder + new Vector2(-36 + 30 * charge - 12 * MathF.Sin(phase), side * (40 + 12 * MathF.Cos(phase)));
                Vector2 gun = elbow + new Vector2(-92 + 40 * charge - 60 * lunge - 24 * MathF.Sin(phase * 1.3f),
                    side * (6 + 10 * MathF.Sin(phase * 1.7f)));
                Vector2 wingTip = elbow + new Vector2(60 + 22 * MathF.Cos(phase * 1.2f), side * (46 + 28 * MathF.Sin(phase * 1.1f)));
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            case BossLimbStyle.Paws:
            {
                // The paws take turns: one rises while the other pounds forward
                float phase = t * 0.9f + side * 1.6f;
                float pound = MathF.Pow(Math.Max(0, MathF.Sin(phase)), 3);
                Vector2 shoulder = p + new Vector2(-14, side * 70);
                Vector2 elbow = shoulder + new Vector2(-34 - 14 * MathF.Sin(phase), side * (34 + 20 * pound + 8 * MathF.Cos(phase)));
                Vector2 gun = elbow + new Vector2(-46 - 38 * pound - 30 * lunge, side * (22 + 24 * MathF.Cos(phase)));
                Vector2 wingTip = elbow + new Vector2(36 + 16 * MathF.Cos(phase), side * (46 + 24 * MathF.Sin(phase * 1.3f)));
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            case BossLimbStyle.Heads:
            {
                float phase = t * 1.4f + side * 1.9f;
                Vector2 shoulder = p + new Vector2(-4, side * 62);
                Vector2 elbow = shoulder + new Vector2(-46 - 22 * MathF.Sin(phase), side * (54 + 22 * MathF.Sin(phase * 0.7f)));
                Vector2 gun = elbow + new Vector2(-64 - 26 * MathF.Cos(phase * 1.2f) - 34 * lunge,
                    side * (-8 + 30 * MathF.Sin(phase * 1.1f + 0.5f)));
                // A smaller third head sways on its own neck
                Vector2 wingTip = elbow + new Vector2(40 + 22 * MathF.Cos(phase * 0.8f), side * (60 + 26 * MathF.Sin(phase * 1.3f)));
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            case BossLimbStyle.Cranes:
            {
                float phase = Stepped(t) * 1.3f + side * 1.1f;
                Vector2 shoulder = p + new Vector2(-10, side * 66);
                Vector2 elbow = shoulder + new Vector2(-40 - 28 * MathF.Sin(phase), side * (46 + 16 * MathF.Cos(phase)));
                Vector2 gun = elbow + new Vector2(-60 - 24 * MathF.Cos(phase * 1.3f), side * (12 + 18 * MathF.Sin(phase * 1.2f)));
                Vector2 wingTip = elbow + new Vector2(36 + 26 * MathF.Cos(phase), side * (60 + 20 * MathF.Sin(phase)));
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
            default:
            {
                float phase = t * (1.35f + LevelIndex * 0.1f) + LevelIndex * 0.6f + side * 0.35f;
                Vector2 shoulder = p + new Vector2(-4, side * 68);
                Vector2 elbow = shoulder + new Vector2(-42 - 28 * MathF.Sin(phase), side * (49 + 14 * MathF.Cos(phase)));
                Vector2 gun = elbow + new Vector2(-58 - 18 * MathF.Cos(phase * 1.3f), side * (14 + 17 * MathF.Sin(phase * 1.2f)));
                Vector2 wingTip = elbow + new Vector2(38 + 22 * MathF.Cos(phase), side * (55 + 19 * MathF.Sin(phase)));
                return new BossArmPose(shoulder, elbow, gun, wingTip);
            }
        }
    }

    // Time that advances in quick geared steps with pauses in between
    internal static float Stepped(float t)
    {
        float whole = MathF.Floor(t * 2);
        float step = Math.Clamp((t * 2 - whole) * 4, 0, 1);
        return (whole + step * step * (3 - 2 * step)) / 2;
    }

    // A repeatable pseudo-random value in [0, 1) for a frame number
    internal static float Noise(int frame, int salt)
    {
        float value = MathF.Sin(frame * 12.9898f + salt * 78.233f) * 43758.547f;
        return value - MathF.Floor(value);
    }
}
