using Microsoft.Xna.Framework;

namespace AisType;

// The world around the ship: scrolling ceiling and floor terrain with outcrops and
// narrow pipe sections, emplacements mounted on it, solid walls, the newer enemy
// types and the front pod
internal sealed partial class Simulation
{
    public const float CeilingBase = 52;
    public const float FloorBase = 506;
    public const float PodRadius = 15;
    public const float TerrainDamage = 10;
    public static readonly Vector2 PodDockOffset = new(60, 0);
    private const float PipeRamp = 280;
    private const float OutcropCell = 420;
    private (float Start, float End)[] pipes = [];
    private float terrainStart;
    private float terrainEnd;
    private float turretTimer = 3.5f;
    // Where the boss arena begins; a fight set up without the flight has a flat arena
    private float bossScroll = float.NegativeInfinity;
    private int turretCount;
    private float podSpeed;
    private bool podRecall;

    public float ScrollSpeed => 120 + LevelIndex * 5;
    // Distance flown: terrain is laid out along it, so it scrolls with the walls
    public float Scroll => Time * ScrollSpeed;
    public PodState Pod { get; private set; }
    public Vector2 PodPosition { get; private set; }
    public int PodLaunches { get; private set; }
    public bool HasPod => Drones >= 3;

    private void InitTerrain()
    {
        float speed = ScrollSpeed;
        (float, float) Window(float start, float duration) =>
            (start * speed + Width, (start + duration) * speed + Width);
        // Mission one starts inside the server room, so its only pipe comes after the ascent
        pipes = LevelIndex == 0
            ? [Window(86, 15)]
            : [Window(30 + LevelIndex % 4 * 2, 14 + LevelIndex), Window(84, 15 + LevelIndex)];
        terrainStart = Width + 260;
        terrainEnd = FlightDuration * speed + 200;
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static uint Hash(int value)
    {
        uint h = (uint)value * 2654435761u;
        h ^= h >> 15;
        h *= 2246822519u;
        h ^= h >> 13;
        return h;
    }

    private bool HasFeatures(float s) => Phase == Phase.Flight || s < bossScroll;

    // How far a pipe section has closed in at a screen position (0 open sky, 1 full pipe)
    public float PipeAt(float x) => PipeFactor(Scroll + x);

    private float PipeFactor(float s)
    {
        float factor = 0;
        if (!HasFeatures(s)) return 0;
        foreach ((float start, float end) in pipes)
            factor = Math.Max(factor, Smooth((s - start) / PipeRamp) * Smooth((end - s) / PipeRamp));
        return factor;
    }

    // Rocky outcrops on the ceiling or floor: smooth plateaus in about a third of the cells
    private float Outcrop(float s, bool ceiling)
    {
        if (s < terrainStart || s > terrainEnd || !HasFeatures(s)) return 0;
        int cell = (int)MathF.Floor(s / OutcropCell);
        uint h = Hash(cell * 2 + (ceiling ? 1 : 0) + LevelIndex * 7919);
        if (h % 5 >= 2) return 0;
        float height = 30 + h / 7 % 55;
        float local = s - cell * OutcropCell;
        return height * Smooth((local - 60) / 90) * Smooth((OutcropCell - 60 - local) / 90);
    }

    private float PipeCenter(float s) => 279 + 72 * MathF.Sin(s / 560 + LevelIndex * 1.3f);
    private float PipeHalfGap => Math.Max(86, 112 - LevelIndex * 3);

    public float CeilingAt(float x)
    {
        float s = Scroll + x;
        float pipe = PipeFactor(s);
        float open = CeilingBase + Outcrop(s, true);
        return pipe <= 0 ? open : MathHelper.Lerp(open, PipeCenter(s) - PipeHalfGap, pipe);
    }

    public float FloorAt(float x)
    {
        float s = Scroll + x;
        float pipe = PipeFactor(s);
        float open = FloorBase - Outcrop(s, false);
        return pipe <= 0 ? open : MathHelper.Lerp(open, PipeCenter(s) + PipeHalfGap, pipe);
    }

    // The hull scrapes along terrain: it is pushed back into the corridor and damaged
    private void ResolveTerrainContact()
    {
        const float halfHeight = 13;
        float top = Math.Max(CeilingAt(Player.X - 20), Math.Max(CeilingAt(Player.X), CeilingAt(Player.X + 22)));
        float bottom = Math.Min(FloorAt(Player.X - 20), Math.Min(FloorAt(Player.X), FloorAt(Player.X + 22)));
        float depth = 0;
        if (Player.Y - halfHeight < top)
        {
            depth = top - (Player.Y - halfHeight);
            Player.Y = top + halfHeight;
        }
        else if (Player.Y + halfHeight > bottom)
        {
            depth = Player.Y + halfHeight - bottom;
            Player.Y = bottom - halfHeight;
        }
        if (depth > 1.5f && Invulnerable <= 0)
        {
            TerrainScrapes++;
            HurtPlayer(TerrainDamage);
        }
    }

    public int TerrainScrapes { get; private set; }

    private void KeepInsideCorridor(Actor enemy)
    {
        float margin = enemy.Radius * 0.8f;
        float low = CeilingAt(enemy.Position.X) + margin;
        float high = FloorAt(enemy.Position.X) - margin;
        if (low < high) enemy.Position.Y = Math.Clamp(enemy.Position.Y, low, high);
    }

    public static bool IsMounted(int kind) => kind is 15 or 16;
    public static bool IsWall(int kind) => kind is 12 or 13;

    private static bool CanShoot(Actor enemy) =>
        enemy.Kind is not (4 or 8 or 9 or 12 or 13 or 18) && !(enemy.Kind == 19 && enemy.Variant > 0);

    private bool TurretHasLineOfFire(Actor turret) =>
        turret.Variant < 0 ? Player.Y > turret.Position.Y + 30 : Player.Y < turret.Position.Y - 30;

    public static Vector2 TurretMuzzle(Actor turret) =>
        turret.Position + new Vector2(MathF.Cos(turret.Angle), MathF.Sin(turret.Angle)) * (turret.Kind == 16 ? 26 : 22);

    private void UpdateNewEnemyMotion(Actor enemy, float dt)
    {
        switch (enemy.Kind)
        {
            case 12 when enemy.Variant == 1:
                // A shutter block slides between the upper and lower half of its opening
                enemy.Position.Y = enemy.Anchor + (1 - MathF.Cos(enemy.Timer * 1.6f)) * 52;
                break;
            case 15:
            case 16:
                // Emplacements ride on the terrain and swing their barrel toward the ship
                float offset = enemy.Radius * 0.6f;
                enemy.Position.Y = enemy.Variant < 0 ? CeilingAt(enemy.Position.X) + offset : FloorAt(enemy.Position.X) - offset;
                Vector2 toPlayer = Player - enemy.Position;
                float desired = MathF.Atan2(toPlayer.Y, toPlayer.X);
                desired = enemy.Variant < 0
                    ? Math.Clamp(desired, 0.2f, MathF.PI - 0.2f)
                    : desired > 0 ? (desired < MathF.PI / 2 ? -0.2f : -MathF.PI + 0.2f) : Math.Clamp(desired, -MathF.PI + 0.2f, -0.2f);
                float turn = MathHelper.WrapAngle(desired - enemy.Angle);
                enemy.Angle += Math.Clamp(turn, -2.6f * dt, 2.6f * dt);
                break;
            case 18:
                // Darts swerve toward the ship's altitude
                enemy.Velocity.Y = MathHelper.Lerp(enemy.Velocity.Y, Math.Clamp((Player.Y - enemy.Position.Y) * 2, -160, 160), Math.Min(1, dt * 2.2f));
                break;
            case 19:
                // Serpent segments follow one shared wave, so the body snakes along a path
                enemy.Position.Y = enemy.Anchor + MathF.Sin(enemy.Position.X * 0.011f + LevelIndex) * 72;
                break;
            case 20:
                enemy.Position.Y += MathF.Sin(enemy.Timer * 2.2f) * 22 * dt;
                break;
            case 21:
                // Lancers hold position to charge, track the ship slowly, then leave
                if (enemy.Timer > 8) enemy.Velocity.X = MathHelper.Lerp(enemy.Velocity.X, -260, Math.Min(1, dt * 2));
                else if (enemy.Position.X < 800) enemy.Velocity.X = MathHelper.Lerp(enemy.Velocity.X, 0, Math.Min(1, dt * 3));
                enemy.Position.Y += Math.Clamp(Player.Y - enemy.Position.Y, -45, 45) * dt;
                break;
        }
    }

    // Axis-aligned push-out against a solid wall block; returns true when the ship is crushed
    private bool CollideWithWall(Actor wall)
    {
        const float halfWidth = 22, halfHeight = 12;
        Vector2 delta = Player - wall.Position;
        float pushX = wall.Radius + halfWidth - Math.Abs(delta.X);
        float pushY = wall.Radius + halfHeight - Math.Abs(delta.Y);
        if (pushX <= 0 || pushY <= 0) return false;
        if (pushX < pushY) Player.X += delta.X < 0 ? -pushX : pushX;
        else Player.Y += delta.Y < 0 || (delta.Y == 0 && Player.Y < Height / 2f) ? -pushY : pushY;
        bool crushed = Player.X < 30 || Player.Y < 66 || Player.Y > 492;
        Player = Vector2.Clamp(Player, new Vector2(30, 66), new Vector2(905, 492));
        WallContacts++;
        HurtPlayer(30);
        return crushed;
    }

    public int WallContacts { get; private set; }

    private void SpawnTurret()
    {
        const float x = 1000;
        float ceilingDepth = CeilingAt(x) - CeilingBase;
        float floorDepth = FloorBase - FloorAt(x);
        int side = ceilingDepth > floorDepth + 10 ? -1 : floorDepth > ceilingDepth + 10 ? 1 : turretCount % 2 == 0 ? 1 : -1;
        int kind = ++turretCount % 3 == 0 ? 16 : 15;
        float radius = kind == 16 ? 20 : 16;
        float health = kind == 16 ? 11 + LevelIndex + Firepower * 0.8f : 6 + LevelIndex * 0.6f + Firepower * 0.5f;
        if (LevelIndex == Levels.All.Length - 1) health *= 0.55f;
        Enemies.Add(new Actor
        {
            Position = new Vector2(x, side < 0 ? CeilingAt(x) + radius * 0.6f : FloorAt(x) - radius * 0.6f),
            Velocity = new Vector2(-ScrollSpeed, 0),
            Radius = radius, Health = health, Kind = kind, Variant = side,
            Angle = side < 0 ? MathF.PI * 0.75f : -MathF.PI * 0.75f,
            AttackCooldown = 0.9f + turretCount % 2 * 0.4f
        });
    }

    private void SpawnNewWave(int wave, float y)
    {
        switch (wave)
        {
            case 11:
                SpawnEnemy(17, 1000, y);
                SpawnEnemy(1, 1075, y - 80);
                SpawnEnemy(1, 1075, y + 80);
                break;
            case 12:
                // A six-segment serpent: only the head fires
                for (int i = 0; i < 6; i++)
                {
                    SpawnEnemy(19, 1000 + i * 30, y);
                    Actor segment = Enemies[^1];
                    segment.Variant = i;
                    segment.Anchor = Math.Clamp(y, 160, 380);
                    segment.Radius = i == 0 ? 16 : 13;
                    if (i == 0) segment.Health += 3;
                }
                break;
            case 13:
                SpawnEnemy(20, 1000, CeilingAt(1000) + 80);
                SpawnEnemy(0, 1085, y + 60);
                break;
            case 14:
                SpawnEnemy(21, 1000, y - 90);
                SpawnEnemy(21, 1070, y + 90);
                break;
            case 15:
                for (int i = 0; i < 5; i++) SpawnEnemy(18, 1000 + Math.Abs(i - 2) * 28, y + (i - 2) * 26);
                break;
            default:
                SpawnEnemy(17, 1000, y - 70);
                SpawnEnemy(21, 1060, y + 80);
                break;
        }
    }

    private void BurstBomb(Vector2 position)
    {
        BombDetonations++;
        for (int i = 0; i < 5; i++)
        {
            float angle = -MathF.PI * (0.15f + i * 0.175f);
            Hostile(position - new Vector2(0, 8), new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 140, ShotKind.Shard);
        }
        Explode(position, new Color(255, 160, 84), 12);
    }

    private void BurstFlak(Vector2 position)
    {
        BombDetonations++;
        Ring(position, 6, 130, (float)Random.NextDouble() * MathHelper.TwoPi, ShotKind.Shard);
        Explode(position, new Color(255, 196, 120), 10);
    }

    private void Spark(Vector2 position, Color color)
    {
        for (int i = 0; i < 3; i++)
        {
            float angle = (float)Random.NextDouble() * MathHelper.TwoPi;
            Particles.Add(new Particle
            {
                Position = position, Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 90,
                Color = color, Life = 0.18f, MaxLife = 0.18f, Size = 2
            });
        }
    }

    // The front pod: launched forward, it drifts back to the nose on its own.
    // Detached it fires forward, up and down; it rams enemies and absorbs hostile fire.
    private void UpdatePod(float dt, bool launch)
    {
        Vector2 dock = Player + PodDockOffset;
        if (!HasPod)
        {
            Pod = PodState.Docked;
            PodPosition = dock;
            return;
        }
        if (launch)
        {
            if (Pod == PodState.Docked)
            {
                Pod = PodState.Launched;
                podSpeed = 620;
                podRecall = false;
                PodLaunches++;
            }
            else
            {
                // A second press calls the pod back at speed
                Pod = PodState.Returning;
                podRecall = true;
            }
        }
        switch (Pod)
        {
            case PodState.Docked:
                PodPosition = dock;
                break;
            case PodState.Launched:
                PodPosition += new Vector2(podSpeed * dt, 0);
                podSpeed -= 820 * dt;
                if (podSpeed <= 0 || PodPosition.X > Width - 45) Pod = PodState.Returning;
                break;
            case PodState.Returning:
                Vector2 toDock = dock - PodPosition;
                float distance = toDock.Length();
                float speed = podRecall ? 420 : 115;
                if (distance <= speed * dt + 1)
                {
                    Pod = PodState.Docked;
                    PodPosition = dock;
                    podRecall = false;
                }
                else PodPosition += toDock / distance * (speed * dt);
                break;
        }
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            Actor enemy = Enemies[i];
            if (enemy.Kind == 12) continue;
            if (Vector2.DistanceSquared(enemy.Position, PodPosition) >= MathF.Pow(enemy.Radius + PodRadius, 2)) continue;
            enemy.Health -= 30 * dt;
            enemy.HitFlash = 0.08f;
            if (enemy.Health <= 0) KillEnemy(i);
        }
        if (Boss != null && Phase == Phase.Boss && BossVulnerable && CollidesWithBoss(PodPosition, PodRadius))
        {
            Boss.Health -= 22 * dt;
            Boss.HitFlash = 0.06f;
            if (Boss.Health <= 0)
            {
                Score += 5000 + LevelIndex * 1000;
                Explode(Boss.Position, Level.Accent, 60);
                Phase = Phase.Destruction;
                Shots.Clear();
            }
        }
    }

    private void FirePod()
    {
        if (Pod == PodState.Docked)
        {
            AddShot(PodPosition + new Vector2(14, -5), new Vector2(600, 0), 1.3f, true, 4);
            AddShot(PodPosition + new Vector2(14, 5), new Vector2(600, 0), 1.3f, true, 4);
            return;
        }
        AddShot(PodPosition + new Vector2(16, 0), new Vector2(580, 0), 1.4f, true, 4);
        AddShot(PodPosition + new Vector2(0, -16), new Vector2(0, -540), 1.2f, true, 4);
        AddShot(PodPosition + new Vector2(0, 16), new Vector2(0, 540), 1.2f, true, 4);
    }
}
