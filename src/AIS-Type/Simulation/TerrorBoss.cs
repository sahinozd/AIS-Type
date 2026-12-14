using Microsoft.Xna.Framework;

namespace AisType;

// How Open Terrormetry's body parts are posed: jaw-like claws, a lunging head and a swaying tail
internal readonly record struct TerrorPose(Vector2 Center, float Tilt, float ClawOpen, Vector2 HeadOffset, float HeadNod, float TailSway);

// The shared skeleton of Open Terrormetry. The artwork is one 512x512 ship, nose up, cut into five parts
// that each turn around their own pivot. Gameplay (hit boxes, muzzles) and drawing both use these transforms,
// so what you see is exactly what collides.
internal static class TerrorRig
{
    public const float Scale = 0.92f;
    public const int ClawBottom = 0, ClawTop = 1, Tail = 2, Body = 3, Head = 4;
    public const int PartCount = 5;
    private static readonly Vector2 TextureCenter = new(256, 256);

    // Source rectangles in the artwork, drawn in this order: claws, tail, body, head
    public static readonly Rectangle[] Sources =
    [
        new(83, 0, 134, 512), new(295, 0, 134, 512), new(186, 392, 140, 120), new(186, 150, 140, 250), new(168, 0, 176, 170)
    ];

    public static readonly Vector2[] Pivots =
    [
        new(215, 300), new(297, 300), new(256, 402), new(256, 256), new(256, 158)
    ];

    // The scanning eye on the nose ridge, the claw tips (bottom, top) and the engine nozzles
    public static readonly Vector2 Eye = new(256, 92);
    public static readonly Vector2[] ClawTips = [new(140, 36), new(372, 36)];
    public static readonly Vector2[] Engines = [new(234, 506), new(256, 511), new(278, 506)];

    // Nineteen turrets line the spine; each one aims at the player on its own
    public static readonly Vector2[] Turrets =
    [
        new(227, 228), new(284, 228), new(230, 258), new(281, 258), new(231, 303), new(280, 303),
        new(219, 327), new(292, 327), new(231, 353), new(280, 353), new(220, 378), new(291, 378),
        new(232, 401), new(279, 401), new(222, 433), new(289, 433), new(256, 433), new(238, 448), new(273, 448)
    ];

    public static float BaseRotation(in TerrorPose pose) => -MathHelper.PiOver2 + pose.Tilt;

    public static float Angle(in TerrorPose pose, int part) => part switch
    {
        ClawBottom => -pose.ClawOpen,
        ClawTop => pose.ClawOpen,
        Tail => pose.TailSway,
        Head => pose.HeadNod,
        _ => 0
    };

    public static Vector2 PivotOnScreen(in TerrorPose pose, int part) =>
        pose.Center + Rotate((Pivots[part] - TextureCenter) * Scale, BaseRotation(pose)) +
        (part == Head ? pose.HeadOffset : Vector2.Zero);

    public static Vector2 ToScreen(in TerrorPose pose, int part, Vector2 point) =>
        PivotOnScreen(pose, part) + Rotate((point - Pivots[part]) * Scale, BaseRotation(pose) + Angle(pose, part));

    // Which spine part a point on the centerline belongs to
    public static int SpinePart(Vector2 point) => point.Y < 160 ? Head : point.Y > 398 ? Tail : Body;

    public static Vector2 Rotate(Vector2 v, float angle)
    {
        float c = MathF.Cos(angle), s = MathF.Sin(angle);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }
}

internal sealed partial class Simulation
{
    public const int TerrorAttackCount = 6;
    private readonly float[] turretFlash = new float[TerrorRig.Turrets.Length];

    // The finale's boss: Open Terrormetry, the entity that traced every battle
    public bool IsTerrormetry => LevelIndex == Levels.FinaleIndex;

    // Every other attack is one of Terrormetry's own; the rest replay the bosses it traced
    public int TerrorAttack => IsTerrormetry && BossAttackIndex % 2 == 0 ? BossAttackIndex / 2 % TerrorAttackCount : -1;

    public float TurretFlash(int index) => turretFlash[index];

    private float BossFiringTime => bossCycleTime - bossTelegraphDuration;

    public TerrorPose GetTerrorPose()
    {
        if (Boss == null) throw new InvalidOperationException("No boss is present.");
        float t = Boss.Timer;
        float charge = BossCharge, firing = BossFiringTime;
        int attack = TerrorAttack;
        // The claws breathe, gape while charging the snap, slam shut when it fires and slowly reopen
        float open = 0.07f + 0.045f * MathF.Sin(t * 1.4f);
        if (attack == 0)
        {
            if (charge > 0) open += 0.27f * charge;
            else if (firing >= 0 && firing < 1.6f) open = -0.05f + 0.16f * Math.Clamp((firing - 0.15f) / 1.3f, 0, 1);
        }
        if (BossCritical) open += 0.04f * MathF.Sin(t * 13);
        // The head rears back before the trace beam and lunges while it sweeps
        var head = new Vector2(MathF.Sin(t * 2.1f) * 3, 0);
        if (attack == 2)
        {
            if (charge > 0) head.X += 18 * charge;
            else if (firing >= 0 && firing < 1.4f) head.X -= 38 * MathF.Sin(firing / 1.4f * MathF.PI);
        }
        // It glares at the player: the nose dips toward your altitude
        float aim = Math.Clamp((Player.Y - Boss.Position.Y) / 260f, -1, 1);
        float nod = -aim * 0.15f + MathF.Sin(t * 1.7f) * 0.03f;
        bool enraged = BossEnraged;
        float sway = MathF.Sin(t * (enraged ? 2.1f : 1.25f)) * (enraged ? 0.17f : 0.11f);
        float tilt = MathF.Sin(t * 0.55f) * 0.035f;
        var center = Boss.Position + new Vector2(0, MathF.Sin(t * 1.6f) * 5);
        if (enraged) center += new Vector2(MathF.Sin(t * 41) * 1.2f, MathF.Cos(t * 37) * 1.2f);
        return new TerrorPose(center, tilt, open, head, nod, sway);
    }

    public Vector2 TerrorEye => TerrorRig.ToScreen(GetTerrorPose(), TerrorRig.Head, TerrorRig.Eye);

    // side -1 is the top claw, 1 the bottom claw
    public Vector2 TerrorClawTip(int side) => side < 0
        ? TerrorRig.ToScreen(GetTerrorPose(), TerrorRig.ClawTop, TerrorRig.ClawTips[1])
        : TerrorRig.ToScreen(GetTerrorPose(), TerrorRig.ClawBottom, TerrorRig.ClawTips[0]);

    public Vector2 TerrorTurret(int index)
    {
        Vector2 point = TerrorRig.Turrets[index];
        return TerrorRig.ToScreen(GetTerrorPose(), TerrorRig.SpinePart(point), point);
    }

    public Vector2 TerrorTail => TerrorRig.ToScreen(GetTerrorPose(), TerrorRig.Tail, new Vector2(256, 498));

    private bool CollidesWithTerror(Vector2 position, float radius)
    {
        TerrorPose pose = GetTerrorPose();
        Vector2 At(int part, float x, float y) => TerrorRig.ToScreen(pose, part, new Vector2(x, y));
        if (NearSegment(position, At(TerrorRig.Head, 256, 14), At(TerrorRig.Head, 256, 150), radius + 33) ||
            NearSegment(position, At(TerrorRig.Body, 256, 160), At(TerrorRig.Body, 256, 392), radius + 46) ||
            NearSegment(position, At(TerrorRig.Tail, 256, 402), At(TerrorRig.Tail, 256, 500), radius + 32))
            return true;
        for (int claw = TerrorRig.ClawBottom; claw <= TerrorRig.ClawTop; claw++)
        {
            // The top claw is the mirror image of the bottom claw in the artwork
            Vector2 C(float x, float y) => At(claw, claw == TerrorRig.ClawTop ? 512 - x : x, y);
            if (NearSegment(position, C(140, 40), C(100, 170), radius + 18) ||
                NearSegment(position, C(100, 170), C(90, 300), radius + 20) ||
                NearSegment(position, C(90, 300), C(112, 462), radius + 18) ||
                NearSegment(position, C(205, 205), C(100, 205), radius + 16) ||
                NearSegment(position, C(205, 355), C(100, 355), radius + 16))
                return true;
        }
        return false;
    }

    private void UpdateTerrorTurrets(float dt)
    {
        for (int i = 0; i < turretFlash.Length; i++) turretFlash[i] = Math.Max(0, turretFlash[i] - dt);
    }

    private void FireTurret(int index, float speed, float spread)
    {
        Aim(TerrorTurret(index), speed, spread, ShotKind.Bolt);
        turretFlash[index] = 0.16f;
    }

    private void FireTerrorVolley(int volley, int attack)
    {
        if (Boss == null) return;
        Vector2 eye = TerrorEye, top = TerrorClawTip(-1), bottom = TerrorClawTip(1);
        int turrets = TerrorRig.Turrets.Length;
        switch (attack)
        {
            case 0:
                // Claw snap: the jaws slam shut and spit converging shard fans, then keep biting
                if (volley == 0 || volley == 4)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        Aim(top, 195, i * 0.16f, ShotKind.Shard);
                        Aim(bottom, 195, i * 0.16f, ShotKind.Shard);
                    }
                    if (volley == 0) Ring(eye, 12, 115, Boss.Timer, ShotKind.Shard);
                }
                else Aim(volley % 2 == 0 ? top : bottom, 245, 0, ShotKind.Bolt);
                break;
            case 1:
                // Turret storm: a ripple of fire runs down the nineteen spine turrets
                for (int i = volley % 3; i < turrets; i += 3)
                    FireTurret(i, 170 + volley * 6, ((i * 7) % 5 - 2) * 0.035f);
                break;
            case 2:
                // Trace beam: the head lunges and sweeps a curtain of lances across the arena
                float progress = volley / (float)Math.Max(1, bossVolleyLimit - 1);
                float direction = BossAttackIndex / 2 / TerrorAttackCount % 2 == 0 ? 1 : -1;
                float angle = MathF.PI + (progress - 0.5f) * 1.2f * direction;
                var heading = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                for (int k = 0; k < 3; k++)
                    Hostile(eye - heading * (k * 24), heading * 360, ShotKind.Lance);
                break;
            case 3:
                // Span spiral: twin spirals of shards wind out of the eye in opposite directions
                float spin = Boss.Timer * 1.6f + volley * 0.32f;
                Ring(eye, 5, 128, spin, ShotKind.Shard);
                Ring(eye, 5, 112, -spin, ShotKind.Shard);
                break;
            case 4:
                // Log swarm: the tail releases hunter drones while the claws launch homing rockets
                if (volley == 0)
                    for (int side = -1; side <= 1; side += 2)
                        Enemies.Add(new Actor
                        {
                            Position = TerrorTail + new Vector2(-30, side * 60),
                            Velocity = new Vector2(-170, side * 40),
                            Radius = 15, Health = 3 + LevelIndex * 0.4f, Kind = 9, Timer = 0.6f
                        });
                if (volley is 1 or 4)
                {
                    Aim(top, 150, -0.3f, ShotKind.Homing);
                    Aim(bottom, 150, 0.3f, ShotKind.Homing);
                }
                else FireTurret((volley * 5) % turrets, 200, 0);
                break;
            case 5:
                // Metric rain: the claws lob cluster mines and gravity bombs that burst into shrapnel
                if (volley % 2 == 0) LaunchMine(volley % 4 == 0 ? top : bottom);
                else
                {
                    Hostile(top, new Vector2(-150 - volley * 14, -95), ShotKind.Bomb);
                    Hostile(bottom, new Vector2(-175 - volley * 14, -40), ShotKind.Bomb);
                }
                break;
        }
        // Enraged, a rolling turret keeps firing through every attack; critical, the eye adds shard bursts
        if (BossEnraged) FireTurret((BossVolleys * 7) % turrets, 215, 0);
        if (BossCritical && volley == 0) Ring(eye, 14, 140, Boss.Timer, ShotKind.Shard);
        // Flying close to the colossus is punished with point-blank rings
        if (Player.X > 470 && volley % 2 == 1) Ring(eye, 8, 150, Boss.Timer * 0.7f, ShotKind.Shard);
    }
}
