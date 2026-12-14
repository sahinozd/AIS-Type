using Microsoft.Xna.Framework;

namespace AisType;

internal enum Phase { Flight, Boss, Destruction, Victory, Defeat }
internal enum PickupKind { Repair, Power, Drone, Spread, Energy, Weapon, Shield, Missile }
internal enum ShotKind { Standard, Bolt, Wave, Mine, Homing, Shard, Flak, Bomb, Lance }
internal enum PodState { Docked, Launched, Returning }

internal readonly record struct PlayerLoadout(
    int Score, int Power, int Drones, bool Spread, float Health, float MaxHealth,
    float Shield, int UnlockedWeapons, int Missiles = 0)
{
    public PlayerLoadout RepairForNextMission() => this with { Health = Math.Min(MaxHealth, Health + 25) };

    // The Nexus drains all equipment on entry: only the score survives
    public PlayerLoadout StripForFinale() => new(Score, 1, 0, false, 100, 100, 0, 1);

    // A retry restarts the mission with the gear held at the moment of death,
    // but the score, hull and shield go back to the mission checkpoint
    public PlayerLoadout RetryFrom(PlayerLoadout checkpoint) => this with
    {
        Score = checkpoint.Score,
        MaxHealth = Math.Max(MaxHealth, checkpoint.MaxHealth),
        Health = Math.Max(checkpoint.Health, 1),
        Shield = checkpoint.Shield
    };
}

internal sealed class Actor
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Health;
    public float Timer;
    public float AttackCooldown = 0.9f;
    public float HitFlash;
    public int Kind;
    public float Radius;
    // Kind-specific data: turret side (-1 ceiling, 1 floor), serpent segment index, wall role
    public int Variant;
    // Kind-specific anchor: the serpent's path baseline or a shutter's travel origin
    public float Anchor;
    // Turret barrel heading in radians, turned smoothly toward the player
    public float Angle;
}

internal sealed class Shot
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Damage = 12;
    public float Radius;
    public bool Friendly;
    public ShotKind Kind;
    public float Age;
    public float WavePhase;
    // Set on a charged shot: it pierces everything on its way to the edge of the screen, and
    // remembers what it has struck so each enemy and the boss take its damage only once
    public List<Actor>? Struck;
}

internal sealed class Pickup
{
    public Vector2 Position;
    public PickupKind Kind;
}

internal sealed class ScorePopup
{
    public Vector2 Position;
    public string Text = "";
    public float Life = 1.4f;
}

internal sealed class Particle
{
    public Vector2 Position;
    public Vector2 Velocity;
    public Color Color;
    public float Life;
    public float MaxLife;
    public float Size;
}

internal sealed partial class Simulation
{
    public const int Width = 960;
    public const int Height = 540;
    public const float FlightDuration = 120f;
    public readonly List<Actor> Enemies = [];
    public readonly List<Shot> Shots = [];
    public readonly List<Pickup> Pickups = [];
    public readonly List<Particle> Particles = [];
    public readonly List<ScorePopup> Popups = [];
    public readonly Random Random;
    public readonly int LevelIndex;
    public readonly Level Level;
    public Vector2 Player = new(115, 270);
    private Vector2 playerVelocity;
    public float Health = 100;
    public float MaxHealth = 100;
    public float Shield;
    public int UnlockedWeapons = 1;
    // Homing rocket pickups collected: each adds one rocket to every launch, two at most
    public const int MaxMissiles = 2;
    public int Missiles;
    public float Charge;
    // The charge ball grows until it is twice the height of the ship, and flies off at that size
    public static float ChargeRadius(float charge) => 8 + Math.Clamp(charge, 0, 2) * 27.5f;
    public int ChargedShots;
    public float Invulnerable;
    public int Power = 1;
    public int Drones;
    public bool Spread;
    public int Score;
    public float Time;
    // Adaptive pressure rating: how much firepower the player has collected
    public float Firepower => (Power - 1) * 0.5f + Drones * 0.35f + (Spread ? 0.4f : 0) + (UnlockedWeapons - 1) * 0.55f + Missiles * 0.3f;
    public Phase Phase = Phase.Flight;
    public Actor? Boss;
    public float BossMaxHealth;
    public int Kills;
    public float DestructionTime;
    public float MissileCooldown { get; private set; }
    public int MissileLaunches { get; private set; }
    private float spawnTimer = 1.2f;
    private float obstacleTimer = 5.5f;
    private float cacheTimer = 30;
    private float gateTimer = 20;
    private int gateCount;
    private int gearCount;
    private float fireTimer;
    private int spawnCount;
    private int dropCount;
    private int enemiesSinceDrop;
    // Shield pickups are rare: only when the shield is low, and at most one per interval
    public const float ShieldDropInterval = 30f;
    private float lastShieldDrop = -ShieldDropInterval;
    private float destructionBurst;

    public Simulation(int levelIndex, int? seed = null)
    {
        LevelIndex = levelIndex;
        Level = Levels.All[levelIndex];
        Random = seed.HasValue ? new Random(seed.Value) : new Random();
        // The finale offers more frequent gear caches so a few upgrades can be recovered
        if (levelIndex == Levels.All.Length - 1) cacheTimer = 14;
        InitTerrain();
    }

    public PlayerLoadout CaptureLoadout() =>
        new(Score, Power, Drones, Spread, Health, MaxHealth, Shield, UnlockedWeapons, Missiles);

    public void RestoreLoadout(PlayerLoadout loadout)
    {
        Score = loadout.Score;
        Power = loadout.Power;
        Drones = loadout.Drones;
        Spread = loadout.Spread;
        Health = loadout.Health;
        MaxHealth = loadout.MaxHealth;
        Shield = loadout.Shield;
        UnlockedWeapons = loadout.UnlockedWeapons;
        Missiles = Math.Clamp(loadout.Missiles, 0, MaxMissiles);
    }

    public void Update(float dt, Vector2 movement, bool firing, bool charging = false, bool podLaunch = false)
    {
        if (Phase is Phase.Victory or Phase.Defeat) return;
        dt = Math.Clamp(dt, 0, 0.05f);
        Time += dt;
        if (Phase == Phase.Destruction)
        {
            DestructionTime += dt;
            destructionBurst -= dt;
            if (destructionBurst <= 0 && Boss != null)
            {
                var offset = new Vector2(Random.Next(-115, 116), Random.Next(-115, 116));
                Explode(Boss.Position + offset, Random.Next(2) == 0 ? Level.Accent : new Color(255, 170, 82), 18);
                destructionBurst = 0.16f;
            }
            UpdateParticles(dt);
            if (DestructionTime >= 3)
            {
                Boss = null;
                Phase = Phase.Victory;
            }
            return;
        }
        Invulnerable = Math.Max(0, Invulnerable - dt);
        if (movement.LengthSquared() > 1) movement.Normalize();
        Vector2 previousPlayer = Player;
        Player += movement * (240 * dt);
        Player = Vector2.Clamp(Player, new Vector2(30, 66), new Vector2(905, 492));
        ResolveTerrainContact();
        if (Phase == Phase.Defeat) return;
        playerVelocity = dt > 0 ? (Player - previousPlayer) / dt : Vector2.Zero;
        UpdatePod(dt, podLaunch);
        if (Phase == Phase.Destruction) return;

        MissileCooldown = Math.Max(0, MissileCooldown - dt);
        // Homing rockets launch automatically with the main guns: one rocket per rocket pickup
        if (firing && MissileCooldown <= 0 && Missiles > 0)
        {
            // A single rocket alternates between the upper and lower launcher; two launch as a pair
            for (int i = 0; i < Missiles; i++)
            {
                int side = Missiles == 1 ? (MissileLaunches % 2 == 0 ? -1 : 1) : (i == 0 ? -1 : 1);
                Shots.Add(new Shot
                {
                    Position = Player + new Vector2(10, side * 14),
                    Velocity = new Vector2(260, side * 90),
                    Damage = 4 + Power * 0.5f, Radius = 6, Friendly = true, Kind = ShotKind.Homing
                });
            }
            MissileCooldown = 1.9f;
            MissileLaunches++;
        }

        fireTimer -= dt;
        if (firing && fireTimer <= 0)
        {
            FirePlayer();
            fireTimer = Math.Max(0.09f, 0.18f - (Power - 1) * 0.015f);
        }
        if (charging)
            Charge = Math.Min(2, Charge + dt);
        else if (Charge > 0)
        {
            if (Charge >= 0.5f)
            {
                float radius = ChargeRadius(Charge);
                Shots.Add(new Shot
                {
                    Position = Player + new Vector2(34 + radius, 0), Velocity = new Vector2(480, 0),
                    Damage = 5 + Power * 1.5f + Charge * 4, Friendly = true, Radius = radius, Struck = []
                });
                ChargedShots++;
            }
            Charge = 0;
        }

        if (Phase == Phase.Flight)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0)
            {
                SpawnWave();
                // Stronger loadouts face denser waves; a bare ship gets the base cadence
                spawnTimer = Math.Max(0.75f, 1.7f - LevelIndex * 0.05f - Time / FlightDuration * 0.15f - Firepower * 0.16f);
            }
            obstacleTimer -= dt;
            if (obstacleTimer <= 0)
            {
                // Data containers drift along the edges, but never inside a narrow pipe
                if (PipeAt(1010) < 0.05f)
                    Enemies.Add(new Actor
                    {
                        Position = new Vector2(1010, spawnCount % 2 == 0 ? 105 : 455),
                        Velocity = new Vector2(-105, 0), Radius = 30,
                        Health = 13 + LevelIndex, Kind = 4
                    });
                obstacleTimer = Math.Max(5, 8 - LevelIndex * 0.35f);
            }
            turretTimer -= dt;
            if (turretTimer <= 0)
            {
                SpawnTurret();
                // Pipes are lined with more emplacements than the open sky
                bool inPipe = PipeAt(1000) > 0.5f;
                turretTimer = Math.Max(inPipe ? 1.6f : 3f, (inPipe ? 2.4f : 4.8f) - LevelIndex * 0.12f);
            }
            cacheTimer -= dt;
            if (cacheTimer <= 0)
            {
                SpawnEnemy(8, 1000, Random.Next(115, 435));
                cacheTimer = LevelIndex == Levels.All.Length - 1 ? 22 : 45;
            }
            gateTimer -= dt;
            if (gateTimer <= 0)
            {
                // Walls wait until the corridor is open: a wall never seals a pipe
                if (PipeAt(1020) > 0.02f || PipeAt(1250) > 0.02f) gateTimer = 2;
                else
                {
                    SpawnGate();
                    gateTimer = 26 - LevelIndex * 0.5f;
                }
            }
            if (Time >= FlightDuration) StartBoss();
        }
        else if (Boss != null)
        {
            Boss.Timer += dt;
            Boss.HitFlash = Math.Max(0, Boss.HitFlash - dt);
            if (IsTerrormetry)
            {
                // The colossus barely fits the arena: it drifts slowly and only partly follows your altitude
                float driftX = 785 + MathF.Sin(Boss.Timer * 0.45f) * 18;
                Boss.Position.X = MathHelper.Lerp(Boss.Position.X, driftX, Math.Min(1, dt * 1.2f));
                float driftY = 272 + MathF.Sin(Boss.Timer * 0.5f) * 26;
                float followY = MathHelper.Lerp(driftY, Math.Clamp(Player.Y, 225, 320), BossEnraged ? 0.5f : 0.3f);
                Boss.Position.Y = MathHelper.Lerp(Boss.Position.Y, followY, Math.Min(1, dt * 1.4f));
            }
            else
            {
                float horizontal = 790 + MathF.Sin(Boss.Timer * (0.6f + LevelIndex * 0.05f)) * (15 + LevelIndex * 2)
                    - BossLunge * (35 + LevelIndex * 4);
                Boss.Position.X = MathHelper.Lerp(Boss.Position.X, horizontal, Math.Min(1, dt * 1.5f));
                float patternY = 275 + MathF.Sin(Boss.Timer * (0.65f + LevelIndex * 0.06f)) * (38 + LevelIndex * 2)
                    + MathF.Sin(Boss.Timer * (1.3f + LevelIndex * 0.05f) + LevelIndex) * (8 + LevelIndex);
                // The boss hunts the player's altitude, more aggressively once enraged
                float hunt = BossEnraged ? 0.55f : 0.3f;
                float desiredY = MathHelper.Lerp(patternY, Math.Clamp(Player.Y, 150, 400), hunt);
                Boss.Position.Y = MathHelper.Lerp(Boss.Position.Y, desiredY, Math.Min(1, dt * 2.2f));
            }
            if (CollidesWithBoss(Player, 10))
                HurtPlayer(30);
            if (Phase == Phase.Defeat) return;
            UpdateBossWeapons(dt);
        }

        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            Actor enemy = Enemies[i];
            enemy.Timer += dt;
            enemy.HitFlash = Math.Max(0, enemy.HitFlash - dt);
            enemy.Position += enemy.Velocity * dt;
            if (enemy.Kind == 1) enemy.Position.Y += MathF.Sin(enemy.Timer * 4) * 60 * dt;
            if (enemy.Kind == 5 && enemy.Timer > 0.5f)
                enemy.Position.Y += Math.Clamp(Player.Y - enemy.Position.Y, -85, 85) * dt;
            if (enemy.Kind == 9 && enemy.Timer > 0.7f)
            {
                // Diver: locks on and rams the player
                Vector2 toPlayer = Player - enemy.Position;
                if (toPlayer.LengthSquared() > 1)
                {
                    toPlayer.Normalize();
                    enemy.Velocity = Vector2.Lerp(enemy.Velocity, toPlayer * (250 + LevelIndex * 10), Math.Min(1, dt * 2.5f));
                }
            }
            if (enemy.Kind == 11)
            {
                // Sniper: holds range on the right and tracks the player's altitude
                if (enemy.Position.X < 780)
                    enemy.Velocity.X = MathHelper.Lerp(enemy.Velocity.X, 0, Math.Min(1, dt * 3));
                enemy.Position.Y += Math.Clamp(Player.Y - enemy.Position.Y, -70, 70) * dt;
            }
            if (enemy.Kind == 14)
            {
                // Signature enemy: each mission gets its own movement flavor
                switch (LevelIndex % 5)
                {
                    case 0: enemy.Position.Y += MathF.Sin(enemy.Timer * 6) * 120 * dt; break;
                    case 1:
                        if (enemy.Position.X < 760) enemy.Velocity.X = MathHelper.Lerp(enemy.Velocity.X, 0, Math.Min(1, dt * 2));
                        enemy.Position.Y += MathF.Cos(enemy.Timer * 2.4f) * 90 * dt;
                        break;
                    case 2:
                        enemy.Position.Y += MathF.Sin(enemy.Timer * 3) * 150 * dt;
                        enemy.Velocity.X = -150 + MathF.Cos(enemy.Timer * 3) * 110;
                        break;
                    case 3: enemy.Velocity.X = enemy.Timer % 1.6f < 0.9f ? -260 : -20; break;
                    default: enemy.Position.Y += MathF.Sin(enemy.Timer * 1.4f) * 45 * dt; break;
                }
            }
            UpdateNewEnemyMotion(enemy, dt);
            bool mounted = IsMounted(enemy.Kind);
            if (!mounted && !IsWall(enemy.Kind))
                KeepInsideCorridor(enemy);
            if (Phase is Phase.Flight or Phase.Boss && CanShoot(enemy) && enemy.Position.X <= Width - 25 &&
                (mounted ? enemy.Position.X > 40 && TurretHasLineOfFire(enemy) : enemy.Position.X > Player.X + 60))
            {
                enemy.AttackCooldown -= dt;
                if (enemy.Timer >= 0.6f && enemy.AttackCooldown <= 0 && Shots.Count(s => !s.Friendly) < 24)
                {
                    FireEnemy(enemy);
                    enemy.AttackCooldown = enemy.Kind switch
                    {
                        5 => 1.8f, 6 => 2.8f, 7 => 2.6f, 3 => 2.4f, 10 => 3f, 11 => 1.7f, 14 => 2.1f,
                        15 => 1.9f, 16 => 3.1f, 17 => 2.5f, 19 => 2.3f, 20 => 1.5f, 21 => 3.2f, _ => 2.2f
                    } + LevelIndex * -0.03f;
                }
            }
            if (IsWall(enemy.Kind) && enemy.Kind != 13)
            {
                // Walls are solid: the ship is pushed out and scraped instead of passing through
                if (CollideWithWall(enemy))
                {
                    Explode(enemy.Position, Level.Accent, 14);
                    Enemies.RemoveAt(i);
                }
            }
            else if (Vector2.DistanceSquared(enemy.Position, Player) < MathF.Pow(enemy.Radius + 12, 2))
            {
                HurtPlayer(enemy.Kind == 13 ? 30 : mounted ? 20 : 24);
                Explode(enemy.Position, Level.Accent, 8);
                Enemies.RemoveAt(i);
            }
            else if (enemy.Position.X < -60 || enemy.Position.Y < -80 || enemy.Position.Y > Height + 80)
                Enemies.RemoveAt(i);
            if (Phase == Phase.Defeat) return;
        }

        for (int i = Shots.Count - 1; i >= 0; i--)
        {
            Shot shot = Shots[i];
            shot.Age += dt;
            if (shot.Kind == ShotKind.Homing && shot.Age < (shot.Friendly ? 5 : 3))
            {
                Vector2? targetPosition = shot.Friendly ? FindMissileTarget(shot.Position) : Player;
                if (targetPosition is Vector2 destination)
                {
                    Vector2 target = destination - shot.Position;
                    if (target.LengthSquared() > 1)
                    {
                        target.Normalize();
                        float speed = shot.Friendly ? 310 : 165;
                        Vector2 steer = Vector2.Lerp(shot.Velocity, target * speed, Math.Min(1, dt * (shot.Friendly ? 3f : 1.5f)));
                        if (steer.LengthSquared() > 1) { steer.Normalize(); shot.Velocity = steer * speed; }
                    }
                }
            }
            if (shot.Kind == ShotKind.Bomb) shot.Velocity.Y += 300 * dt;
            shot.Position += shot.Velocity * dt;
            if (shot.Kind == ShotKind.Wave)
                shot.Position += LaserOffset(shot, shot.Age) - LaserOffset(shot, shot.Age - dt);
            bool remove = shot.Position.X < -40 || shot.Position.X > Width + 40 + (shot.Struck != null ? shot.Radius : 0) ||
                          shot.Position.Y < 45 || shot.Position.Y > Height + 20 ||
                          (shot.Kind == ShotKind.Homing && shot.Age > 6);
            // Shots break on the ceiling, the floor and the pipe walls
            if (!remove && shot.Struck == null && (shot.Position.Y < CeilingAt(shot.Position.X) - 3 || shot.Position.Y > FloorAt(shot.Position.X) + 3))
            {
                if (shot.Kind == ShotKind.Bomb) BurstBomb(shot.Position);
                else if (shot.Kind == ShotKind.Mine && !shot.Friendly) DetonateMine(shot.Position);
                else Spark(shot.Position, shot.Friendly ? Level.Accent : new Color(255, 150, 90));
                remove = true;
            }
            if (!remove && !shot.Friendly && shot.Kind == ShotKind.Flak &&
                (shot.Age >= 0.9f || Vector2.DistanceSquared(shot.Position, Player) < 75 * 75))
            {
                BurstFlak(shot.Position);
                remove = true;
            }
            // The front pod soaks up hostile fire wherever it is
            if (!remove && !shot.Friendly && HasPod &&
                Vector2.DistanceSquared(shot.Position, PodPosition) < MathF.Pow(PodRadius + shot.Radius, 2))
            {
                if (shot.Kind == ShotKind.Mine) DetonateMine(shot.Position);
                else Spark(shot.Position, Color.White);
                remove = true;
            }
            // Armed proximity mines detonate early when the player drifts close
            if (!remove && !shot.Friendly && shot.Kind == ShotKind.Mine &&
                (shot.Age >= 1.35f || (shot.Age > 0.35f && Vector2.DistanceSquared(shot.Position, Player) < 85 * 85)))
            {
                DetonateMine(shot.Position);
                remove = true;
            }
            if (!remove && shot.Friendly)
            {
                for (int e = Enemies.Count - 1; e >= 0; e--)
                {
                    Actor enemy = Enemies[e];
                    if (Vector2.DistanceSquared(shot.Position, enemy.Position) >= MathF.Pow(shot.Radius + enemy.Radius, 2)) continue;
                    if (shot.Struck?.Contains(enemy) == true) continue;
                    enemy.Health -= shot.Damage;
                    enemy.HitFlash = 0.14f;
                    if (enemy.Health <= 0) KillEnemy(e);
                    // A charged shot keeps going through every enemy in its path
                    if (shot.Struck != null) { shot.Struck.Add(enemy); continue; }
                    remove = true;
                    break;
                }
                if (!remove && Boss != null && BossVulnerable && shot.Struck?.Contains(Boss) != true && CollidesWithBoss(shot.Position, shot.Radius))
                {
                    Boss.Health -= shot.Damage;
                    Boss.HitFlash = 0.1f;
                    if (shot.Struck != null) shot.Struck.Add(Boss);
                    else remove = true;
                    if (Boss.Health <= 0)
                    {
                        Score += 5000 + LevelIndex * 1000;
                        Explode(Boss.Position, Level.Accent, 60);
                        Phase = Phase.Destruction;
                    }
                }
            }
            else if (!remove && !shot.Friendly && Vector2.DistanceSquared(shot.Position, Player) < MathF.Pow(shot.Radius + 10, 2))
            {
                HurtPlayer(shot.Damage);
                remove = true;
            }
            if (remove) Shots.RemoveAt(i);
            if (Phase == Phase.Destruction)
            {
                Shots.Clear();
                return;
            }
            if (Phase == Phase.Defeat) return;
        }

        for (int i = Pickups.Count - 1; i >= 0; i--)
        {
            Pickup pickup = Pickups[i];
            pickup.Position.X -= 85 * dt;
            if (Vector2.DistanceSquared(pickup.Position, Player) < 27 * 27)
            {
                ApplyPickup(pickup.Kind);
                Explode(pickup.Position, Color.White, 12);
                Pickups.RemoveAt(i);
            }
            else if (pickup.Position.X < -30) Pickups.RemoveAt(i);
        }
        UpdateParticles(dt);
    }

    private void KillEnemy(int index)
    {
        Actor enemy = Enemies[index];
        Score += 100 + LevelIndex * 25;
        Kills++;
        Explode(enemy.Position, Level.Accent, 10);
        if (enemy.Kind == 8)
        {
            Score += 1000;
            if (CacheReward() is PickupKind reward)
                Pickups.Add(new Pickup { Position = enemy.Position, Kind = reward });
            else
            {
                // A ship that has everything turns the cache into bonus points
                Score += CacheBonus;
                Popups.Add(new ScorePopup { Position = enemy.Position, Text = "+" + CacheBonus });
            }
        }
        else if (enemy.Kind == 13)
        {
            Score += 400;
        }
        else if (++enemiesSinceDrop >= DropInterval)
        {
            enemiesSinceDrop = 0;
            // Only drop upgrades the player can still use; a maxed ship gets nothing
            if (NextUsefulDrop() is PickupKind usefulKind)
                Pickups.Add(new Pickup { Position = enemy.Position, Kind = usefulKind });
        }
        Enemies.RemoveAt(index);
        // A splitter bursts into three darts that scatter and dive at the ship
        if (enemy.Kind == 17)
            for (int d = -1; d <= 1; d++)
                Enemies.Add(new Actor
                {
                    Position = enemy.Position + new Vector2(0, d * 10),
                    Velocity = new Vector2(-210 - LevelIndex * 6, d * 150),
                    Radius = 9, Health = 1.5f + LevelIndex * 0.2f, Kind = 18, Timer = 0.2f
                });
    }

    private Vector2? FindMissileTarget(Vector2 origin)
    {
        Vector2? result = null;
        float nearest = float.MaxValue;
        foreach (Actor enemy in Enemies)
        {
            if (enemy.Position.X < -40 || enemy.Position.X > Width + 40 || enemy.Health <= 0) continue;
            float distance = Vector2.DistanceSquared(origin, enemy.Position);
            if (distance < nearest) { nearest = distance; result = enemy.Position; }
        }
        if (Boss != null && Phase == Phase.Boss && Boss.Position.X <= Width + Boss.Radius && Boss.Health > 0)
        {
            float distance = Vector2.DistanceSquared(origin, Boss.Position);
            if (distance < nearest) result = Boss.Position;
        }
        return result;
    }

    public static Vector2 LaserOffset(Shot shot, float age)
    {
        if (shot.Velocity.LengthSquared() < 1) return Vector2.Zero;
        Vector2 direction = Vector2.Normalize(shot.Velocity);
        Vector2 perpendicular = new(-direction.Y, direction.X);
        float amplitude = shot.Kind == ShotKind.Wave ? 14 : 9;
        return perpendicular * (amplitude * MathF.Sin(Math.Max(0, age) * 12 + shot.WavePhase));
    }

    private void UpdateParticles(float dt)
    {
        for (int i = Popups.Count - 1; i >= 0; i--)
        {
            Popups[i].Position.Y -= 34 * dt;
            Popups[i].Life -= dt;
            if (Popups[i].Life <= 0) Popups.RemoveAt(i);
        }
        for (int i = Particles.Count - 1; i >= 0; i--)
        {
            Particle p = Particles[i];
            p.Position += p.Velocity * dt;
            p.Life -= dt;
            if (p.Life <= 0) Particles.RemoveAt(i);
        }
    }

    public void ApplyPickup(PickupKind kind)
    {
        switch (kind)
        {
            case PickupKind.Repair: Health = Math.Min(MaxHealth, Health + 28); break;
            case PickupKind.Power: Power = Math.Min(3, Power + 1); break;
            case PickupKind.Drone: Drones = Math.Min(3, Drones + 1); break;
            case PickupKind.Spread: Spread = true; break;
            case PickupKind.Energy:
                float previousMax = MaxHealth;
                MaxHealth = Math.Min(175, MaxHealth + 25);
                Health = Math.Min(MaxHealth, Health + (MaxHealth - previousMax) + 10);
                break;
            case PickupKind.Weapon: UnlockedWeapons = Math.Min(3, UnlockedWeapons + 1); break;
            case PickupKind.Missile: Missiles = Math.Min(MaxMissiles, Missiles + 1); break;
            case PickupKind.Shield: Shield = Math.Min(100, Shield + 35); break;
        }
    }

    public const int CacheBonus = 2000;

    // Upgrades the ship still lacks: power, drones, spread, weapons and hull extensions
    private int MissingUpgrades =>
        (3 - Power) + (3 - Drones) + (Spread ? 0 : 1) + (3 - UnlockedWeapons) + (MaxMissiles - Missiles) + (int)MathF.Ceiling((175 - MaxHealth) / 25);

    // Kills between drops: every 11 for a new ship, stretching to 20 as it nears a full loadout
    public int DropInterval => 11 + (int)MathF.Round(9 * (1 - Math.Min(MissingUpgrades, 12) / 12f));

    // A kind is useful only if the ship can still use it and none is already floating on screen
    private bool IsUsefulDrop(PickupKind kind)
    {
        if (Pickups.Any(p => p.Kind == kind)) return false;
        return kind switch
        {
            PickupKind.Repair => Health < MaxHealth * 0.6f,
            PickupKind.Power => Power < 3,
            PickupKind.Drone => Drones < 3,
            PickupKind.Spread => !Spread,
            PickupKind.Energy => MaxHealth < 175,
            PickupKind.Weapon => UnlockedWeapons < 3,
            PickupKind.Missile => Missiles < MaxMissiles,
            _ => Shield < 50 && Time - lastShieldDrop >= ShieldDropInterval
        };
    }

    private PickupKind? NextUsefulDrop()
    {
        int kinds = Enum.GetValues<PickupKind>().Length;
        for (int i = 0; i < kinds; i++)
        {
            var kind = (PickupKind)(dropCount++ % kinds);
            if (!IsUsefulDrop(kind)) continue;
            if (kind == PickupKind.Shield) lastShieldDrop = Time;
            return kind;
        }
        return null;
    }

    // Caches hold gear: weapons first, the finale rotates through all gear; nothing useful means bonus points
    private PickupKind? CacheReward()
    {
        if (LevelIndex == Levels.All.Length - 1)
            for (int i = 0; i < 5; i++)
            {
                var kind = new[] { PickupKind.Weapon, PickupKind.Missile, PickupKind.Power, PickupKind.Drone, PickupKind.Spread }[gearCount++ % 5];
                if (IsUsefulDrop(kind)) return kind;
            }
        if (IsUsefulDrop(PickupKind.Weapon)) return PickupKind.Weapon;
        if (IsUsefulDrop(PickupKind.Missile)) return PickupKind.Missile;
        return NextUsefulDrop();
    }

    // Two side drones fly beside the hull; the third upgrade is the front pod on the nose
    public static Vector2 DroneOffset(int index) => index switch
    {
        0 => new Vector2(-14, -31),
        1 => new Vector2(-14, 31),
        _ => PodDockOffset
    };

    // Every collected weapon system fires together with the existing guns
    private void FirePlayer()
    {
        // Base armament: classic straight bullets, one barrel per power level
        for (int i = 0; i < Power; i++)
            AddShot(Player + new Vector2(25, (i - (Power - 1) * 0.5f) * 11),
                new Vector2(590, 0), 1.5f + Power * 0.3f, true, 4);
        // Expansions found in the levels: first the blue laser, then the red one
        if (UnlockedWeapons >= 2)
            for (int i = 0; i < UnlockedWeapons - 1 && i < 2; i++)
                Shots.Add(new Shot
                {
                    Position = Player + new Vector2(25, 0), Velocity = new Vector2(760, 0),
                    Damage = 0.9f + Power * 0.45f, Friendly = true, Radius = 7, Kind = ShotKind.Wave,
                    WavePhase = i * MathF.PI
                });
        if (Spread)
        {
            AddShot(Player + new Vector2(18, -6), new Vector2(520, -135), 1, true, 3);
            AddShot(Player + new Vector2(18, 6), new Vector2(520, 135), 1, true, 3);
        }
        for (int i = 0; i < Math.Min(Drones, 2); i++)
            AddShot(Player + DroneOffset(i), new Vector2(550, 0), 1, true, 3);
        if (HasPod) FirePod();
    }

    private void SpawnWave()
    {
        int wave = (spawnCount++ + LevelIndex * 3) % 17;
        float y = Random.Next(135, 405);
        if (wave >= 11)
        {
            SpawnNewWave(wave, y);
            wave = -1;
        }
        switch (wave)
        {
            case 0:
                for (int i = 0; i < 3; i++) SpawnEnemy(0, 1000 + i * 65, y + (i - 1) * 38);
                break;
            case 1:
                SpawnEnemy(1, 1000, y - 55);
                SpawnEnemy(1, 1080, y + 55);
                SpawnEnemy(5, 1150, y);
                break;
            case 2:
                SpawnEnemy(2, 1000, y);
                SpawnEnemy(0, 1080, y - 70);
                SpawnEnemy(0, 1080, y + 70);
                break;
            case 3:
                for (int i = 0; i < 3; i++) SpawnEnemy(5, 1000 + i * 72, y + (i - 1) * 48);
                break;
            case 4:
                SpawnEnemy(6, 1000, y - 65);
                SpawnEnemy(6, 1100, y + 65);
                break;
            case 5:
                SpawnEnemy(7, 1000, y);
                SpawnEnemy(1, 1070, y - 85);
                SpawnEnemy(1, 1070, y + 85);
                break;
            case 6:
                for (int i = 0; i < 4; i++) SpawnEnemy(1, 1000 + i * 55, y + (i % 2 == 0 ? -55 : 55));
                break;
            case 7:
                SpawnEnemy(3, 1000, y);
                SpawnEnemy(2, 1100, y - 70);
                SpawnEnemy(5, 1100, y + 70);
                break;
            case 8:
                SpawnEnemy(9, 1000, y - 60);
                SpawnEnemy(9, 1060, y + 60);
                SpawnEnemy(0, 1130, y);
                break;
            case 9:
                SpawnEnemy(10, 1000, y);
                SpawnEnemy(1, 1080, y - 75);
                SpawnEnemy(1, 1080, y + 75);
                break;
            case 10:
                SpawnEnemy(11, 1000, 140);
                SpawnEnemy(11, 1000, 400);
                SpawnEnemy(5, 1100, y);
                break;
        }
        // Late-mission pressure: an extra hunter joins every other wave, sooner for armed ships.
        // The gear-stripped Nexus skips this until some firepower is recovered.
        if ((Time > FlightDuration * 0.5f || LevelIndex >= 5 || Firepower >= 2.2f) && spawnCount % 2 == 0 &&
            !(LevelIndex == Levels.All.Length - 1 && Firepower < 1.5f))
            SpawnEnemy(Random.Next(3) == 0 ? 9 : Random.Next(2) == 0 ? 5 : 0, 1040 + Random.Next(120), Random.Next(100, 440));
        // Every mission's signature enemy joins periodically
        if (spawnCount % 5 == 2) SpawnEnemy(14, 1020, Random.Next(120, 420));
    }

    private void SpawnGate()
    {
        // Solid walls in four layouts that rotate through a mission:
        // an open gap, a gap sealed by a destructible lock, two staggered walls to weave
        // through, and a sliding shutter that opens the upper and lower passage in turn
        int pattern = gateCount++ % 4;
        int gap = 1 + Random.Next(5);
        switch (pattern)
        {
            case 0:
            case 1:
                WallColumn(1020, gap, 2);
                if (pattern == 1)
                    Enemies.Add(new Actor
                    {
                        Position = new Vector2(1020, WallCellY(gap) + 26),
                        Velocity = new Vector2(-ScrollSpeed, 0),
                        Radius = 24, Health = 12 + LevelIndex * 2, Kind = 13
                    });
                break;
            case 2:
                int second = gap <= 2 ? gap + 3 + Random.Next(2) : gap - 3 - Random.Next(Math.Min(2, gap - 2));
                WallColumn(1020, gap, 2);
                WallColumn(1020 + 190, Math.Clamp(second, 0, 6), 2);
                break;
            default:
                int top = 1 + Random.Next(3);
                WallColumn(1020, top, 4);
                for (int s = 0; s < 2; s++)
                    Enemies.Add(new Actor
                    {
                        Position = new Vector2(1020, WallCellY(top + s)),
                        Velocity = new Vector2(-ScrollSpeed, 0),
                        Radius = 26, Health = 60 + LevelIndex * 5, Kind = 12,
                        Variant = 1, Anchor = WallCellY(top + s)
                    });
                break;
        }
    }

    private static float WallCellY(int cell) => 92 + cell * 52;

    private void WallColumn(float x, int gap, int gapCells)
    {
        for (int i = 0; i < 8; i++)
        {
            if (i >= gap && i < gap + gapCells) continue;
            float y = WallCellY(i);
            // Outcrops already close the corridor here: no block is needed inside the rock
            if (y < CeilingAt(x) - 8 || y > FloorAt(x) + 8) continue;
            Enemies.Add(new Actor
            {
                Position = new Vector2(x, y),
                Velocity = new Vector2(-ScrollSpeed, 0),
                Radius = 26, Health = 30 + LevelIndex * 3, Kind = 12
            });
        }
    }

    private void SpawnEnemy(int kind, float x, float y)
    {
        float speed = kind switch
        {
            3 => 125, 6 => 135, 7 => 110, 8 => 145, 5 => 205, 9 => 175, 10 => 95, 11 => 150, 14 => 150,
            17 => 120, 18 => 230, 19 => 170, 20 => 115, 21 => 165, _ => 160 + kind * 12
        };
        // Enemies toughen with the player's collected firepower; gear caches never do
        float toughen = kind == 8 ? 0 : Firepower * (kind is 3 or 7 or 10 or 17 or 20 ? 1.1f : 0.55f);
        float health = toughen + kind switch
        {
            3 or 7 or 8 or 17 => 7 + LevelIndex,
            10 => 10 + LevelIndex,
            9 => 2.5f + LevelIndex * 0.35f,
            11 or 21 => 4 + LevelIndex * 0.5f,
            14 => 5 + LevelIndex * 0.5f,
            20 => 8 + LevelIndex * 0.8f,
            18 => 1.5f + LevelIndex * 0.25f,
            _ => 3 + LevelIndex * 0.5f
        };
        // The Nexus strips the player's gear, so its waves are softer to stay fair
        if (LevelIndex == Levels.All.Length - 1 && kind != 8) health *= 0.55f;
        float radius = kind switch { 3 or 7 or 8 or 10 or 17 => 23, 20 => 26, 21 => 18, 18 => 11, _ => 15 };
        Enemies.Add(new Actor
        {
            Position = new Vector2(x, Math.Clamp(y, CeilingAt(x) + radius + 14, FloorAt(x) - radius - 14)),
            Velocity = new Vector2(-speed - LevelIndex * 8, 0),
            Radius = radius,
            Health = health,
            Kind = kind, AttackCooldown = 0.8f + (spawnCount % 3) * 0.18f + kind * 0.04f
        });
    }

    private void FireEnemy(Actor enemy)
    {
        Vector2 muzzle = enemy.Position - new Vector2(enemy.Radius + 3, 0);
        float speed = 180 + LevelIndex * 7;
        float leadTime = Math.Min(0.7f, Vector2.Distance(muzzle, Player) / speed * 0.45f);
        Vector2 lead = Vector2.Clamp(Player + playerVelocity * leadTime, new Vector2(30, 66), new Vector2(905, 492));
        switch (enemy.Kind)
        {
            case 6:
                LaunchMine(muzzle);
                break;
            case 3:
            case 7:
                for (int angle = -1; angle <= 1; angle++) Aim(muzzle, speed, angle * 0.2f, ShotKind.Bolt, enemy.Kind == 7 ? lead : null);
                break;
            case 2:
                Aim(muzzle, speed + 20, -0.1f, ShotKind.Bolt, lead);
                Aim(muzzle, speed + 20, 0.1f, ShotKind.Bolt, lead);
                break;
            case 10:
                for (int angle = -2; angle <= 2; angle++) Aim(muzzle, speed, angle * 0.22f, ShotKind.Bolt, lead);
                break;
            case 11:
                Aim(muzzle, speed + 110, 0, ShotKind.Bolt, lead);
                break;
            case 15:
                // Ceiling and floor guns fire a short aimed pair from the barrel tip
                Vector2 barrel = TurretMuzzle(enemy);
                Aim(barrel, speed + 30, -0.05f, ShotKind.Bolt, lead);
                Aim(barrel, speed + 30, 0.05f, ShotKind.Bolt, lead);
                break;
            case 16:
                // Flak cannons lob a shell that bursts into shrapnel near the ship
                Aim(TurretMuzzle(enemy), 165, 0, ShotKind.Flak, lead);
                break;
            case 17:
                Aim(muzzle, speed, -0.3f, ShotKind.Bolt);
                Aim(muzzle, speed, 0.3f, ShotKind.Bolt);
                break;
            case 19:
                Aim(muzzle, speed + 25, 0, ShotKind.Bolt, lead);
                break;
            case 20:
                // Bombers drop gravity bombs that burst on the floor
                Hostile(enemy.Position + new Vector2(0, enemy.Radius * 0.5f), new Vector2(-70, 30), ShotKind.Bomb);
                break;
            case 21:
                // Lancers fire one long, fast lance after a visible charge-up
                Aim(muzzle - new Vector2(12, 0), 520, 0, ShotKind.Lance);
                break;
            case 14:
                // Signature enemy: a unique attack per mission family
                switch (LevelIndex % 5)
                {
                    case 0:
                        Aim(muzzle, speed + 40, -0.35f, ShotKind.Bolt, lead);
                        Aim(muzzle, speed + 40, 0.35f, ShotKind.Bolt, lead);
                        break;
                    case 1: Ring(enemy.Position, 6, 140, enemy.Timer, ShotKind.Shard); break;
                    case 2:
                        LaunchMine(muzzle);
                        Aim(muzzle, speed, 0, ShotKind.Bolt);
                        break;
                    case 3: Beam(muzzle, 300); break;
                    default:
                        for (int b = 0; b < 3; b++)
                            Hostile(muzzle - new Vector2(b * 22, 0), new Vector2(-240, 0), ShotKind.Bolt);
                        break;
                }
                break;
            default:
                Aim(muzzle, speed, 0, ShotKind.Bolt);
                break;
        }
    }

    private void StartBoss()
    {
        Phase = Phase.Boss;
        // Terrain already on screen scrolls away; no new outcrops or pipes appear in the arena
        bossScroll = Scroll + Width;
        // Open Terrormetry is a colossus that traced every previous boss.
        // Every boss gains reinforced armor against a heavily armed player.
        bool finale = LevelIndex == Levels.All.Length - 1;
        BossMaxHealth = (finale ? 1400 : 320 + LevelIndex * 70) + (int)(Firepower * 110);
        Boss = new Actor { Position = new Vector2(1120, 270), Radius = finale ? 150 : 130, Health = BossMaxHealth };
        Enemies.Clear();
        Shots.RemoveAll(s => !s.Friendly);
    }

    private void AddShot(Vector2 position, Vector2 velocity, float damage, bool friendly, float radius, ShotKind kind = ShotKind.Standard) =>
        Shots.Add(new Shot { Position = position, Velocity = velocity, Damage = damage, Friendly = friendly, Radius = radius, Kind = kind });

    private void HurtPlayer(float amount)
    {
        if (Invulnerable > 0) return;
        float absorbed = Math.Min(Shield, amount);
        Shield -= absorbed;
        amount -= absorbed;
        Health = Math.Max(0, Health - amount);
        Invulnerable = 0.85f;
        Explode(Player, new Color(255, 177, 91), 16);
        if (Health <= 0) Phase = Phase.Defeat;
    }

    private void Explode(Vector2 position, Color color, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (float)Random.NextDouble() * MathHelper.TwoPi;
            float speed = 25 + (float)Random.NextDouble() * 150;
            float life = 0.25f + (float)Random.NextDouble() * 0.55f;
            Particles.Add(new Particle { Position = position, Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed, Color = color, Life = life, MaxLife = life, Size = Random.Next(2, 6) });
        }
    }
}
