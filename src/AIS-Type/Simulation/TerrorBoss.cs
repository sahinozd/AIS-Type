using Microsoft.Xna.Framework;

namespace AisType;

// One frame of Open Terrormetry's skeleton: each bone's local angle and its resulting world placement
internal sealed class TerrorPose
{
    public Vector2 Center;
    public float Tilt;
    public readonly float[] Local = new float[TerrorRig.BoneCount];
    public readonly Vector2[] Pivot = new Vector2[TerrorRig.BoneCount];
    public readonly float[] Angle = new float[TerrorRig.BoneCount];
    // Where the neck leaves the chest, and how far the head has been thrust out of it
    public Vector2 NeckSocket;
    public Vector2 HeadReach;
    public float ClawOpen, ClawCurl, JawOpen;

    public float Extension => HeadReach.Length();

    public Vector2 ToScreen(int bone, Vector2 point) =>
        Pivot[bone] + TerrorRig.Rotate((point - TerrorRig.Pivots[bone]) * TerrorRig.Scale, Angle[bone]);

    public Vector2 Forward(int bone) => TerrorRig.Rotate(new Vector2(0, -1), Angle[bone]);
}

// Open Terrormetry's skeleton. The artwork is one 512x512 ship, nose up, cut into twelve bones: a three-part
// spine, a head with two jaws on an extending neck, and two claws that each have a root, a grasping tip and a
// rear spur. Gameplay (hit boxes, muzzles) and drawing both use these transforms, so what you see is exactly
// what collides.
internal static class TerrorRig
{
    public const float Scale = 0.92f;
    public const int Chest = 0, Abdomen = 1, Tail = 2, Head = 3, JawLeft = 4, JawRight = 5,
        ClawBottom = 6, ClawBottomTip = 7, ClawBottomRear = 8, ClawTop = 9, ClawTopTip = 10, ClawTopRear = 11;
    public const int BoneCount = 12;
    public const float MaxReach = 340;
    private static readonly Vector2 TextureCenter = new(256, 256);

    public static readonly int[] Parents = [-1, Chest, Abdomen, Chest, Head, Head, Chest, ClawBottom, ClawBottom, Chest, ClawTop, ClawTop];

    // Where each bone sits in the artwork
    public static readonly Rectangle[] Sources =
    [
        new(205, 148, 102, 144), new(200, 286, 112, 118), new(190, 398, 132, 114), new(200, 62, 112, 96),
        new(204, 0, 52, 70), new(256, 0, 52, 70),
        new(83, 148, 124, 296), new(83, 0, 124, 150), new(83, 442, 124, 70),
        new(305, 148, 124, 296), new(305, 0, 124, 150), new(305, 442, 124, 70)
    ];

    // Each bone's joint, in artwork coordinates shared with its parent
    public static readonly Vector2[] Pivots =
    [
        new(256, 220), new(256, 290), new(256, 402), new(256, 154),
        new(246, 66), new(266, 66),
        new(207, 300), new(120, 150), new(112, 444),
        new(305, 300), new(392, 150), new(400, 444)
    ];

    // Back to front: claws, spine, then head and jaws on top
    public static readonly int[] DrawOrder =
        [ClawBottomRear, ClawTopRear, ClawBottom, ClawTop, ClawBottomTip, ClawTopTip, Tail, Abdomen, Chest];
    public static readonly int[] HeadDrawOrder = [Head, JawLeft, JawRight];

    public static readonly Vector2 Eye = new(256, 112);
    public static readonly Vector2 Mouth = new(256, 40);
    public static readonly Vector2 NeckJoint = new(256, 154);
    public static readonly Vector2[] Engines = [new(234, 506), new(256, 511), new(278, 506)];

    // Nineteen turrets line the spine; each one aims at the player on its own
    public static readonly Vector2[] Turrets =
    [
        new(227, 228), new(284, 228), new(230, 258), new(281, 258), new(231, 303), new(280, 303),
        new(219, 327), new(292, 327), new(231, 353), new(280, 353), new(220, 378), new(291, 378),
        new(232, 401), new(279, 401), new(222, 433), new(289, 433), new(256, 433), new(238, 448), new(273, 448)
    ];

    public static int SpineBone(Vector2 point) => point.Y < 292 ? Chest : point.Y < 402 ? Abdomen : Tail;

    // Hit capsules per bone; the top claw's are mirrored from the bottom claw's
    public static readonly (int Bone, Vector2 A, Vector2 B, float Radius)[] Capsules = BuildCapsules();

    private static (int, Vector2, Vector2, float)[] BuildCapsules()
    {
        var list = new List<(int, Vector2, Vector2, float)>
        {
            (Chest, new(256, 150), new(256, 290), 44), (Abdomen, new(256, 290), new(256, 400), 40),
            (Tail, new(256, 400), new(256, 500), 30), (Head, new(256, 70), new(256, 152), 32),
            (JawLeft, new(232, 10), new(246, 64), 12), (JawRight, new(280, 10), new(266, 64), 12)
        };
        (int Root, int Tip, int Rear)[] claws = [(ClawBottom, ClawBottomTip, ClawBottomRear), (ClawTop, ClawTopTip, ClawTopRear)];
        foreach (var (root, tip, rear) in claws)
        {
            bool top = root == ClawTop;
            Vector2 M(float x, float y) => new(top ? 512 - x : x, y);
            list.Add((root, M(100, 150), M(90, 300), 20));
            list.Add((root, M(90, 300), M(112, 440), 20));
            list.Add((root, M(205, 205), M(100, 205), 16));
            list.Add((root, M(205, 370), M(100, 370), 16));
            list.Add((tip, M(140, 36), M(108, 150), 18));
            list.Add((rear, M(112, 444), M(130, 500), 16));
        }
        return [.. list];
    }

    public static float BaseRotation(float tilt) => -MathHelper.PiOver2 + tilt;

    public static Vector2 Rotate(Vector2 v, float angle)
    {
        float c = MathF.Cos(angle), s = MathF.Sin(angle);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    public static float Wrap(float angle)
    {
        while (angle > MathF.PI) angle -= MathHelper.TwoPi;
        while (angle < -MathF.PI) angle += MathHelper.TwoPi;
        return angle;
    }

    // Place every bone from its parent, root first
    public static void Solve(TerrorPose pose)
    {
        float root = BaseRotation(pose.Tilt);
        pose.Angle[Chest] = root + pose.Local[Chest];
        pose.Pivot[Chest] = pose.Center + Rotate((Pivots[Chest] - TextureCenter) * Scale, root);
        for (int bone = 1; bone < BoneCount; bone++)
        {
            int parent = Parents[bone];
            pose.Angle[bone] = pose.Angle[parent] + pose.Local[bone];
            pose.Pivot[bone] = pose.ToScreen(parent, Pivots[bone]);
            if (bone == Head)
            {
                pose.NeckSocket = pose.Pivot[bone];
                pose.Pivot[bone] += pose.HeadReach;
            }
        }
    }
}

internal sealed partial class Simulation
{
    public const int TerrorAttackCount = 7;
    private readonly float[] turretFlash = new float[TerrorRig.Turrets.Length];
    private Vector2 strikeTarget;
    private TerrorPose? cachedPose;
    private (float, float, Vector2, Vector2, float, float) cachedPoseKey;

    // The finale's boss: Open Terrormetry, the entity that traced every battle
    public bool IsTerrormetry => LevelIndex == Levels.FinaleIndex;

    // Every other attack is one of Terrormetry's own; the rest replay the bosses it traced
    public int TerrorAttack => IsTerrormetry && BossAttackIndex % 2 == 0 ? BossAttackIndex / 2 % TerrorAttackCount : -1;

    public float TurretFlash(int index) => turretFlash[index];

    private float BossFiringTime => bossCycleTime - bossTelegraphDuration;

    public TerrorPose GetTerrorPose()
    {
        if (Boss == null) throw new InvalidOperationException("No boss is present.");
        var key = (Boss.Timer, bossCycleTime, Player, Boss.Position, Boss.HitFlash, Boss.Health);
        if (cachedPose != null && cachedPoseKey == key) return cachedPose;
        var pose = new TerrorPose();
        float t = Boss.Timer;
        float charge = BossCharge, firing = BossFiringTime;
        int attack = TerrorAttack;
        bool enraged = BossEnraged, critical = BossCritical;
        // A hit makes the whole skeleton flinch
        float flinch = Boss.HitFlash > 0 ? MathF.Sin(t * 80) * 0.02f : 0;

        pose.Center = Boss.Position + new Vector2(0, MathF.Sin(t * 1.6f) * 5);
        if (enraged) pose.Center += new Vector2(MathF.Sin(t * 41) * 1.2f, MathF.Cos(t * 37) * 1.2f);
        pose.Tilt = MathF.Sin(t * 0.55f) * 0.03f;

        // The spine ripples from chest to tail like a living thing
        float speed = enraged ? 2.2f : 1.4f;
        pose.Local[TerrorRig.Chest] = MathF.Sin(t * speed) * 0.025f + flinch;
        pose.Local[TerrorRig.Abdomen] = MathF.Sin(t * speed - 0.8f) * 0.07f - flinch;
        pose.Local[TerrorRig.Tail] = MathF.Sin(t * speed - 1.6f) * 0.15f * (enraged ? 1.3f : 1);

        // The claws breathe; their tips and rear spurs flex a beat apart
        float open = 0.04f + 0.03f * MathF.Sin(t * 1.3f);
        float curl = 0.1f * MathF.Sin(t * 1.9f + 0.5f);
        float spur = 0.12f * MathF.Sin(t * 1.9f - 0.6f);
        if (attack == 0)
        {
            // Claw snap: the claws gape with tips flared, then slam shut and grasp
            if (charge > 0) { open += 0.22f * charge; curl = -0.3f * charge; }
            else if (firing >= 0 && firing < 1.6f)
            {
                open = -0.04f + 0.12f * Smooth((firing - 0.15f) / 1.3f);
                curl = 0.42f * (1 - Smooth((firing - 0.2f) / 1.2f));
            }
        }
        if (critical) open += 0.035f * MathF.Sin(t * 13);
        pose.ClawOpen = open;
        pose.ClawCurl = curl;
        pose.Local[TerrorRig.ClawBottom] = -open;
        pose.Local[TerrorRig.ClawTop] = open;
        pose.Local[TerrorRig.ClawBottomTip] = curl;
        pose.Local[TerrorRig.ClawTopTip] = -curl;
        pose.Local[TerrorRig.ClawBottomRear] = -spur;
        pose.Local[TerrorRig.ClawTopRear] = spur;
        // Critical damage leaves the lower claw tip hanging limp
        if (critical) pose.Local[TerrorRig.ClawBottomTip] += 0.3f + 0.05f * MathF.Sin(t * 7);

        // The jaws work slowly, chatter once enraged and gape while the head charges
        float jaw = 0.06f + 0.05f * MathF.Max(0, MathF.Sin(t * 2.6f));
        if (enraged) jaw += 0.04f * MathF.Sin(t * 17);
        if (attack is 2 or 3 or 6 && charge > 0) jaw = 0.08f + 0.38f * charge;
        if (attack == 2 && firing >= 0 && firing < 1.4f) jaw = 0.4f;

        // Solve the body first: the head hangs from the chest's neck socket
        TerrorRig.Solve(pose);
        Vector2 socket = pose.NeckSocket;
        Vector2 chestForward = pose.Forward(TerrorRig.Chest);
        Vector2 aimAt = Player;
        float aimLimit = 0.45f, aimShare = 0.6f;
        Vector2 reach = chestForward * (MathF.Sin(t * 2.1f) * 3);
        if (attack == 2)
        {
            // Trace beam: the head rears back, then lunges while it sweeps
            if (charge > 0) reach -= chestForward * (16 * charge);
            else if (firing >= 0 && firing < 1.4f) reach += chestForward * (40 * MathF.Sin(firing / 1.4f * MathF.PI));
        }
        if (attack == 6)
        {
            // Head strike: the head coils back, shoots out on its neck at where you were, bites and retracts
            if (firing >= 0) aimAt = strikeTarget;
            Vector2 toTarget = aimAt - socket;
            float distance = toTarget.Length();
            Vector2 direction = distance > 1 ? toTarget / distance : chestForward;
            aimLimit = 1.1f;
            aimShare = 1;
            if (charge > 0)
            {
                reach -= direction * (24 * charge);
                jaw = 0.1f + 0.45f * charge;
            }
            else if (firing >= 0 && firing < 1.7f)
            {
                float extend = firing < 0.32f ? Smooth(firing / 0.32f)
                    : firing < 0.62f ? 1 : 1 - Smooth((firing - 0.62f) / 1f);
                reach += direction * (Math.Clamp(distance - 30, 0, TerrorRig.MaxReach) * extend);
                jaw = firing < 0.3f ? 0.55f : firing < 0.5f ? -0.05f : 0.06f;
            }
        }
        Vector2 aim = aimAt - (socket + reach);
        float wanted = MathF.Atan2(aim.Y, aim.X) - MathF.Atan2(chestForward.Y, chestForward.X);
        pose.Local[TerrorRig.Head] = Math.Clamp(TerrorRig.Wrap(wanted) * aimShare, -aimLimit, aimLimit) + MathF.Sin(t * 1.7f) * 0.03f;
        pose.HeadReach = reach;
        pose.JawOpen = jaw;
        pose.Local[TerrorRig.JawLeft] = -jaw;
        pose.Local[TerrorRig.JawRight] = jaw;
        TerrorRig.Solve(pose);

        cachedPose = pose;
        cachedPoseKey = key;
        return pose;
    }

    public Vector2 TerrorEye => GetTerrorPose().ToScreen(TerrorRig.Head, TerrorRig.Eye);
    public Vector2 TerrorMouth => GetTerrorPose().ToScreen(TerrorRig.Head, TerrorRig.Mouth);

    // side -1 is the top claw, 1 the bottom claw
    public Vector2 TerrorClawTip(int side) => side < 0
        ? GetTerrorPose().ToScreen(TerrorRig.ClawTopTip, new Vector2(372, 36))
        : GetTerrorPose().ToScreen(TerrorRig.ClawBottomTip, new Vector2(140, 36));

    public Vector2 TerrorTurret(int index)
    {
        Vector2 point = TerrorRig.Turrets[index];
        return GetTerrorPose().ToScreen(TerrorRig.SpineBone(point), point);
    }

    public Vector2 TerrorTail => GetTerrorPose().ToScreen(TerrorRig.Tail, new Vector2(256, 498));

    private bool CollidesWithTerror(Vector2 position, float radius)
    {
        TerrorPose pose = GetTerrorPose();
        foreach (var (bone, a, b, r) in TerrorRig.Capsules)
            if (NearSegment(position, pose.ToScreen(bone, a), pose.ToScreen(bone, b), radius + r))
                return true;
        // The extended neck is solid too
        return pose.Extension > 4 && NearSegment(position, pose.NeckSocket, pose.Pivot[TerrorRig.Head], radius + 16);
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
                // Trace beam: the head lunges and sweeps a curtain of lances from its jaws
                float progress = volley / (float)Math.Max(1, bossVolleyLimit - 1);
                float direction = BossAttackIndex / 2 / TerrorAttackCount % 2 == 0 ? 1 : -1;
                float angle = MathF.PI + (progress - 0.5f) * 1.2f * direction;
                var heading = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                Vector2 mouth = TerrorMouth;
                for (int k = 0; k < 3; k++)
                    Hostile(mouth - heading * (k * 24), heading * 360, ShotKind.Lance);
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
            case 6:
                // Head strike: the target is locked as the head shoots out; at full reach it bites
                // and sprays shards point-blank, then spits bolts while it retracts
                if (volley == 0) strikeTarget = PredictedPlayer(TerrorEye, 600);
                else if (volley == 2) Ring(TerrorMouth, 10, 150, Boss.Timer, ShotKind.Shard);
                else if (volley is 3 or 5) Aim(TerrorMouth, 230, 0, ShotKind.Bolt);
                break;
        }
        // Enraged, a rolling turret keeps firing through every attack; critical, the eye adds shard bursts
        if (BossEnraged) FireTurret((BossVolleys * 7) % turrets, 215, 0);
        if (BossCritical && volley == 0) Ring(eye, 14, 140, Boss.Timer, ShotKind.Shard);
        // Flying close to the colossus is punished with point-blank rings
        if (Player.X > 470 && volley % 2 == 1) Ring(eye, 8, 150, Boss.Timer * 0.7f, ShotKind.Shard);
    }
}
