using Microsoft.Xna.Framework;

namespace AisType;

internal readonly record struct BossArmPose(Vector2 Shoulder, Vector2 Elbow, Vector2 Gun, Vector2 WingTip);

internal sealed partial class Simulation
{
    private float bossCycleTime = -0.7f;
    private float bossTelegraphDuration = 1f;
    private float bossRecoveryDuration = 0.9f;
    private float bossVolleySpacing = 0.21f;
    private int bossVolleyLimit = 6;
    private int bossVolleyInCycle;
    public int BossAttackIndex { get; private set; }
    public int BossVolleys { get; private set; }
    public int BombDetonations { get; private set; }
    public float BossMuzzleFlash { get; private set; }
    public bool BossEnraged => Boss != null && Boss.Health < BossMaxHealth * 0.5f;
    public bool BossCritical => Boss != null && Boss.Health < BossMaxHealth * 0.25f;
    // The boss cannot be damaged until it opens fire itself
    public bool BossVulnerable => BossVolleys > 0;
    public float BossCharge => bossCycleTime > 0 && bossCycleTime < bossTelegraphDuration
        ? bossCycleTime / bossTelegraphDuration : 0;
    public float BossLunge
    {
        get
        {
            float t = (bossCycleTime - bossTelegraphDuration) / 1.1f;
            return t > 0 && t < 1 ? MathF.Sin(t * MathF.PI) : 0;
        }
    }

    public BossArmPose GetBossArmPose(int side)
    {
        if (Boss == null) throw new InvalidOperationException("No boss is present.");
        float phase = Boss.Timer * (1.35f + LevelIndex * 0.1f) + LevelIndex * 0.6f + side * 0.35f;
        Vector2 shoulder = Boss.Position + new Vector2(-4, side * 68);
        Vector2 elbow = shoulder + new Vector2(-42 - 28 * MathF.Sin(phase), side * (49 + 14 * MathF.Cos(phase)));
        Vector2 gun = elbow + new Vector2(-58 - 18 * MathF.Cos(phase * 1.3f), side * (14 + 17 * MathF.Sin(phase * 1.2f)));
        Vector2 wingTip = elbow + new Vector2(38 + 22 * MathF.Cos(phase), side * (55 + 19 * MathF.Sin(phase)));
        return new BossArmPose(shoulder, elbow, gun, wingTip);
    }

    public Vector2 BossGunPosition(int side) => IsTerrormetry ? TerrorClawTip(side) : GetBossArmPose(side).Gun + new Vector2(-30, 0);

    private bool CollidesWithBoss(Vector2 position, float radius)
    {
        if (Boss == null) return false;
        if (IsTerrormetry) return CollidesWithTerror(position, radius);
        if (Vector2.DistanceSquared(position, Boss.Position) < MathF.Pow(Boss.Radius + radius, 2)) return true;
        for (int side = -1; side <= 1; side += 2)
        {
            BossArmPose arm = GetBossArmPose(side);
            if (NearSegment(position, arm.Shoulder, arm.Elbow, radius + 16) ||
                NearSegment(position, arm.Elbow, arm.Gun, radius + 14) ||
                NearSegment(position, arm.Elbow, arm.WingTip, radius + 14) ||
                Vector2.DistanceSquared(position, arm.Gun) < MathF.Pow(radius + 25, 2))
                return true;
        }
        return false;
    }

    private static bool NearSegment(Vector2 point, Vector2 start, Vector2 end, float radius)
    {
        Vector2 segment = end - start;
        float lengthSquared = segment.LengthSquared();
        float t = lengthSquared > 0 ? Math.Clamp(Vector2.Dot(point - start, segment) / lengthSquared, 0, 1) : 0;
        return Vector2.DistanceSquared(point, start + segment * t) < radius * radius;
    }

    private void UpdateBossWeapons(float dt)
    {
        if (Boss == null) return;
        BossMuzzleFlash = Math.Max(0, BossMuzzleFlash - dt);
        UpdateTerrorTurrets(dt);
        if (Boss.Position.X > 880) return;
        if (bossCycleTime <= 0) ConfigureBossCycle();
        bossCycleTime += dt;
        while (bossVolleyInCycle < bossVolleyLimit && bossCycleTime >= bossTelegraphDuration + bossVolleyInCycle * bossVolleySpacing)
        {
            // AI: punish a player flying close to the boss with the mine and ring pattern
            int variant = Player.X > 480 ? 2 : BossAttackIndex % 3;
            FireBossVolley(bossVolleyInCycle, variant);
            bossVolleyInCycle++;
            BossVolleys++;
            BossMuzzleFlash = 0.12f;
        }
        float cycleLength = bossTelegraphDuration + 1.1f + bossRecoveryDuration;
        if (bossCycleTime >= cycleLength)
        {
            bossCycleTime -= cycleLength;
            bossVolleyInCycle = 0;
            BossAttackIndex++;
            ConfigureBossCycle();
        }
    }

    private void ConfigureBossCycle()
    {
        bossTelegraphDuration = BossCritical ? 0.55f : BossEnraged ? 0.7f : 1f;
        // Bosses recover faster and add volleys when facing a heavily armed player
        bossRecoveryDuration = (BossEnraged ? 0.55f : 0.9f) - Math.Min(0.35f, Firepower * 0.1f);
        bossVolleySpacing = BossCritical ? 0.18f : 0.21f;
        bossVolleyLimit = (BossCritical ? 7 : 6) + (Firepower >= 2.5f ? 1 : 0);
    }

    private void FireBossVolley(int volley, int variant)
    {
        if (Boss == null) return;
        Vector2 top = BossGunPosition(-1), bottom = BossGunPosition(1);
        Vector2 gun = volley % 2 == 0 ? top : bottom;
        // Open Terrormetry alternates its own attacks with replays of every boss it traced
        if (TerrorAttack >= 0)
        {
            FireTerrorVolley(volley, TerrorAttack);
            return;
        }
        int pattern = IsTerrormetry ? BossAttackIndex / 2 % 9 : LevelIndex;
        switch (pattern)
        {
            case 0:
                for (int i = -1; i <= 1; i++)
                    Aim(gun, 175, i * (variant == 0 ? 0.15f : 0.27f), ShotKind.Bolt);
                if (variant == 1 && volley == 2) LaunchMine(bottom);
                if (variant == 2 && volley == 1) Beam(top, 300);
                break;
            case 1:
                Aim(top, 220, -0.08f - volley * 0.035f, ShotKind.Bolt);
                Aim(bottom, 220, 0.08f + volley * 0.035f, ShotKind.Bolt);
                if (variant == 1 && volley % 2 == 0) Aim(gun, 165, 0, ShotKind.Wave);
                if (variant == 1 && volley == 2) LaunchMine(gun);
                // Policy Crusher deploys rapid-fire gate turrets
                if (variant == 2 && volley == 0)
                    Enemies.Add(new Actor
                    {
                        Position = Boss.Position + new Vector2(-130, BossAttackIndex % 2 == 0 ? -110 : 110),
                        Velocity = new Vector2(-55, 0), Radius = 15,
                        Health = 8 + LevelIndex, Kind = 11, Timer = 0.6f, AttackCooldown = 0.4f
                    });
                break;
            case 2:
                if (volley is 0 or 3) LaunchMine(gun);
                Aim(gun, 155, variant == 0 ? -0.2f : 0.2f, ShotKind.Wave);
                Aim(gun, 155, variant == 0 ? 0.2f : -0.2f, ShotKind.Wave);
                break;
            case 3:
                Aim(top, 185, -0.28f + volley * 0.1f, ShotKind.Wave);
                Aim(bottom, 185, 0.28f - volley * 0.1f, ShotKind.Wave);
                if (variant == 1 && volley == 2) LaunchMine(gun);
                if (variant == 1 && volley == 1) Beam(gun, 260);
                break;
            case 4:
                if (volley % 2 == 0) Ring(Boss.Position, 6, 135, Boss.Timer * 0.8f, ShotKind.Shard);
                Aim(gun, 170, 0, variant == 0 ? ShotKind.Bolt : ShotKind.Homing);
                if (variant == 1 && volley == 3) LaunchMine(gun);
                break;
            case 5:
                int gap = (volley + variant * 2) % 5;
                for (int i = 0; i < 5; i++)
                    if (i != gap)
                        Hostile(Boss.Position + new Vector2(-140, (i - 2) * 54), new Vector2(-205, 0), ShotKind.Bolt);
                if (variant == 1 && volley == 2) LaunchMine(gun);
                break;
            case 6:
                if (volley is 0 or 3) Aim(gun, 145, 0, ShotKind.Homing);
                Aim(top, 155, -0.2f + volley * 0.08f, ShotKind.Wave);
                Aim(bottom, 155, 0.2f - volley * 0.08f, ShotKind.Wave);
                if (variant == 1 && volley == 2) LaunchMine(gun);
                break;
            case 7:
                // Pipeline Hydra: streams of data bolts flow down three pipeline lanes
                // with a moving gap, while extraction drones are dispatched at the player
                for (int lane = 0; lane < 3; lane++)
                    if ((volley + lane) % 3 != variant)
                        Hostile(new Vector2(Boss.Position.X - 110, 150 + lane * 120 + volley * 18),
                            new Vector2(-230 - LevelIndex * 5, 0), ShotKind.Bolt);
                if (variant == 1 && volley == 2) LaunchMine(gun);
                if (variant == 2 && volley == 0)
                    for (int m = -1; m <= 1; m += 2)
                        Enemies.Add(new Actor
                        {
                            Position = Boss.Position + new Vector2(-60, m * 90),
                            Velocity = new Vector2(-170, 0),
                            Radius = 15, Health = 3 + LevelIndex * 0.4f, Kind = 9, Timer = 0.6f
                        });
                break;
            case 8:
                if (volley % 2 == 0) Ring(Boss.Position, 8, 145, Boss.Timer * 0.55f, ShotKind.Shard);
                Aim(gun, 210, 0, ShotKind.Bolt);
                if (variant == 1 && volley is 1 or 3) LaunchMine(gun);
                if (variant == 2 && volley == 1) Beam(bottom, 320);
                break;
        }
        if (variant == 2 && volley == 2)
        {
            switch (pattern)
            {
                case 0: Ring(Boss.Position, 6, 125, Boss.Timer * 0.3f, ShotKind.Shard); break;
                case 1: Aim(gun, 145, 0, ShotKind.Homing); break;
                case 2: LaunchMine(top); LaunchMine(bottom); break;
                case 3: for (int i = -2; i <= 2; i++) Aim(gun, 180, i * 0.18f, ShotKind.Wave); break;
                case 4: Ring(Boss.Position, 10, 125, Boss.Timer, ShotKind.Shard); break;
                case 5: Aim(top, 145, 0, ShotKind.Homing); Aim(bottom, 145, 0, ShotKind.Homing); break;
                case 6: LaunchMine(top); LaunchMine(bottom); break;
                case 7: Ring(Boss.Position, 8, 150, Boss.Timer * 0.6f, ShotKind.Shard); break;
                case 8: Ring(Boss.Position, 10, 160, Boss.Timer * 0.75f, ShotKind.Shard); break;
            }
        }
        if (variant == 2 && volley == 0)
            Aim(gun, 165, (BossAttackIndex / 3) % 2 == 0 ? 0.45f : -0.45f, ShotKind.Homing);
        // Enraged bosses, armed players, and the final colossus face extra aimed bolts
        if (BossEnraged || LevelIndex == Levels.All.Length - 1 || Firepower >= 2.5f)
            Aim(volley % 2 == 0 ? bottom : top, 235 + LevelIndex * 8, 0, ShotKind.Bolt);
    }

    // A straight laser lance: a tight train of fast bolts along one line
    private void Beam(Vector2 origin, float speed)
    {
        Vector2 delta = Player - origin;
        if (delta.LengthSquared() < 1) delta = new Vector2(-1, 0);
        delta.Normalize();
        for (int i = 0; i < 5; i++)
            Hostile(origin - delta * (i * 26), delta * speed, ShotKind.Bolt);
    }

    private Vector2 PredictedPlayer(Vector2 origin, float speed)
    {
        float leadTime = Math.Min(0.7f, Vector2.Distance(origin, Player) / speed * 0.45f);
        return Vector2.Clamp(Player + playerVelocity * leadTime, new Vector2(30, 66), new Vector2(905, 492));
    }

    private void Aim(Vector2 origin, float speed, float offset, ShotKind kind, Vector2? target = null)
    {
        Vector2 aimPoint = target ?? (Phase == Phase.Boss ? PredictedPlayer(origin, speed) : Player);
        Vector2 delta = aimPoint - origin;
        float angle = MathF.Atan2(delta.Y, delta.X) + offset;
        Hostile(origin, new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed, kind);
    }

    private void LaunchMine(Vector2 origin) =>
        Hostile(origin, new Vector2(-135, (Player.Y - origin.Y) * 0.07f), ShotKind.Mine);

    private void Ring(Vector2 origin, int count, float speed, float offset, ShotKind kind)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = offset + i * MathHelper.TwoPi / count;
            Hostile(origin, new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed, kind);
        }
    }

    private void Hostile(Vector2 origin, Vector2 velocity, ShotKind kind) =>
        Shots.Add(new Shot
        {
            Position = origin, Velocity = velocity, Kind = kind, Friendly = false,
            Radius = kind switch { ShotKind.Mine => 12, ShotKind.Homing or ShotKind.Flak or ShotKind.Bomb => 8, ShotKind.Lance => 7, _ => 6 },
            // Boss weapons hit harder than ordinary enemy fire and scale with the mission
            Damage = (kind is ShotKind.Mine or ShotKind.Lance or ShotKind.Bomb ? 18 : 14) + (Phase == Phase.Boss ? 4 + LevelIndex * 0.5f : 0)
        });

    private void DetonateMine(Vector2 position)
    {
        BombDetonations++;
        Ring(position, 8, 125, MathHelper.PiOver4, ShotKind.Shard);
        Explode(position, new Color(255, 143, 84), 12);
    }
}
