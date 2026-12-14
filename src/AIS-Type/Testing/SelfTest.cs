using Microsoft.Xna.Framework;

namespace AisType;

internal static class SelfTest
{
    public static void Run()
    {
        Check(Levels.All.Length == 10, "ten missions");
        Check(Levels.All.Select(l => l.Resource).Distinct().Count() == 10, "unique resources");
        Check(Levels.RescueCount == 9 && Levels.IsFinale(9) && !Levels.IsFinale(8), "open telemetry is destroyed, not rescued");
        for (int mission = 0; mission < Levels.RescueCount; mission++)
        {
            Check(AisGame.DeploymentResourceCount(mission, 9.99f) == mission, "previous platform resources remain visible");
            Check(AisGame.DeploymentResourceCount(mission, 10) == mission + 1, "rescued resource joins platform");
        }
        for (int level = 0; level < Levels.All.Length; level++)
        {
            var sim = new Simulation(level, 123);
            sim.Player = new Vector2(30, 66);
            sim.Update(0.05f, new Vector2(-1, -1), false);
            Check(sim.Player == new Vector2(30, 66), $"mission {level + 1} movement bounds");
            sim.ApplyPickup(PickupKind.Power);
            sim.ApplyPickup(PickupKind.Drone);
            sim.ApplyPickup(PickupKind.Spread);
            Check(sim.Power == 2 && sim.Drones == 1 && sim.Spread, $"mission {level + 1} upgrades");
            sim.Health = 80;
            sim.ApplyPickup(PickupKind.Repair);
            Check(sim.Health == 100, $"mission {level + 1} repair cap");
            sim.Player = new Vector2(115, 270);
            sim.Update(0.05f, Vector2.Zero, true);
            Check(sim.Shots.Count(s => s.Friendly) == 5, $"mission {level + 1} upgraded weapons add combined firepower");
            for (int i = 0; i < (int)(Simulation.FlightDuration / 0.05f) + 10 && sim.Phase == Phase.Flight; i++)
            {
                sim.Invulnerable = 100;
                sim.Update(0.05f, Vector2.Zero, false);
            }
            Check(sim.Phase == Phase.Boss && sim.Boss != null, $"mission {level + 1} boss encounter");
            Check(sim.BossMaxHealth >= 320 + level * 70 && sim.Boss!.Health == sim.BossMaxHealth,
                $"mission {level + 1} boss has increased health");
            sim.Player = new Vector2(790, 270);
            sim.Boss!.Position = new Vector2(790, 270);
            sim.Boss.Timer = 0;
            sim.Invulnerable = 0;
            sim.Health = 100;
            sim.Update(0.01f, Vector2.Zero, false);
            Check(sim.Health < 100, $"mission {level + 1} boss contact damage");
            sim.Player = new Vector2(115, 270);
            sim.Invulnerable = 100;
            int mostHostileShots = 0;
            for (int i = 0; i < 100; i++)
            {
                sim.Update(0.05f, Vector2.Zero, false);
                mostHostileShots = Math.Max(mostHostileShots, sim.Shots.Count(s => !s.Friendly));
            }
            Check(mostHostileShots >= 3, $"mission {level + 1} boss attacks");
            sim.Shots.Clear();
            sim.Shots.Add(new Shot { Position = sim.Boss!.Position, Velocity = Vector2.Zero, Friendly = true, Damage = sim.BossMaxHealth + 1, Radius = 4 });
            sim.Update(0.01f, Vector2.Zero, false);
            Check(sim.Phase == Phase.Destruction && sim.Boss != null && sim.Score >= 5000, $"mission {level + 1} destruction sequence");
            int victoryScore = sim.Score;
            for (int i = 0; i < 61; i++) sim.Update(0.05f, Vector2.Zero, true);
            Check(sim.Phase == Phase.Victory && sim.Boss == null, $"mission {level + 1} victory");
            Check(sim.Score == victoryScore && sim.Shots.Count == 0, $"mission {level + 1} destruction is safe");
        }

        var defeat = new Simulation(0, 5);
        defeat.Health = 1;
        defeat.Shots.Add(new Shot { Position = defeat.Player, Velocity = Vector2.Zero, Friendly = false, Radius = 6 });
        defeat.Update(0.01f, Vector2.Zero, false);
        Check(defeat.Phase == Phase.Defeat && defeat.Health == 0, "defeat on lethal hit");
        var upgrade = new Simulation(0, 42);
        upgrade.Health = 80;
        upgrade.ApplyPickup(PickupKind.Energy);
        Check(upgrade.MaxHealth == 125 && upgrade.Health == 115, "energy increases hull capacity");
        upgrade.ApplyPickup(PickupKind.Repair);
        Check(upgrade.Health == 125, "repair respects upgraded hull capacity");
        for (int i = 0; i < 5; i++) upgrade.ApplyPickup(PickupKind.Energy);
        Check(upgrade.MaxHealth == 175 && upgrade.Health == 175, "energy capacity cap");
        upgrade.ApplyPickup(PickupKind.Weapon);
        upgrade.ApplyPickup(PickupKind.Weapon);
        upgrade.ApplyPickup(PickupKind.Missile);
        upgrade.ApplyPickup(PickupKind.Missile);
        Check(upgrade.UnlockedWeapons == 3 && upgrade.Missiles == 2, "weapon and rocket pickups stack weapon systems");
        upgrade.Update(0.01f, Vector2.Zero, true);
        Check(upgrade.Shots.Count(s => s.Friendly && s.Kind == ShotKind.Standard) == 1 &&
            upgrade.Shots.Count(s => s.Friendly && s.Kind == ShotKind.Wave) == 2 &&
            upgrade.Shots.Count(s => s.Friendly && s.Kind == ShotKind.Homing) == 2 &&
            upgrade.Shots.Count(s => s.Friendly) == 5,
            "found lasers and rockets fire combined with the base bullets");
        upgrade.ApplyPickup(PickupKind.Drone);
        upgrade.ApplyPickup(PickupKind.Drone);
        upgrade.ApplyPickup(PickupKind.Drone);
        upgrade.ApplyPickup(PickupKind.Shield);
        upgrade.ApplyPickup(PickupKind.Power);
        upgrade.ApplyPickup(PickupKind.Spread);
        upgrade.Health = 120;
        upgrade.Score = 1234;
        PlayerLoadout checkpoint = upgrade.CaptureLoadout();
        var next = new Simulation(1, 42);
        next.RestoreLoadout(checkpoint.RepairForNextMission());
        Check(next.Drones == 3 && next.UnlockedWeapons == 3 && next.Missiles == 2 && next.Shield == 35 &&
            next.Power == 2 && next.Spread &&
            next.Health == 145 && next.Score == 1234 &&
            next.CaptureLoadout() == checkpoint.RepairForNextMission(), "upgrades and score carry to next mission");
        var retry = new Simulation(0, 42);
        retry.RestoreLoadout(checkpoint);
        Check(retry.CaptureLoadout() == checkpoint, "retry restores complete mission checkpoint");
        var shielded = new Simulation(0, 42);
        shielded.ApplyPickup(PickupKind.Shield);
        shielded.Shots.Add(new Shot { Position = shielded.Player, Radius = 6, Damage = 12 });
        shielded.Update(0.01f, Vector2.Zero, false);
        Check(shielded.Shield == 23 && shielded.Health == 100, "shield absorbs damage");
        var waves = new Simulation(0, 42);
        var enemyKinds = new HashSet<int>();
        var waveEnemies = new HashSet<Actor>();
        for (int i = 0; i < 500; i++)
        {
            waves.Invulnerable = 100;
            waves.Update(0.05f, Vector2.Zero, false);
            foreach (Actor enemy in waves.Enemies)
            {
                enemyKinds.Add(enemy.Kind);
                if (enemy.Kind is not (4 or 8)) waveEnemies.Add(enemy);
            }
        }
        Check(waves.Phase == Phase.Flight && enemyKinds.Contains(5) && enemyKinds.Contains(6) && enemyKinds.Contains(7) &&
            enemyKinds.Contains(9) && enemyKinds.Contains(10) && enemyKinds.Contains(11) && enemyKinds.Contains(14),
            "long mission includes new enemy formations");
        Check(waveEnemies.Count >= 30, "first mission sustains denser waves");
        var armed = new Simulation(0, 42) { Power = 3, Drones = 3, Spread = true, UnlockedWeapons = 3, Missiles = 2 };
        var bare = new Simulation(0, 42);
        var armedSpawns = new HashSet<Actor>();
        var bareSpawns = new HashSet<Actor>();
        float armedHealth = 0, bareHealth = 0;
        for (int i = 0; i < 500; i++)
        {
            armed.Invulnerable = bare.Invulnerable = 100;
            armed.Update(0.05f, Vector2.Zero, false);
            bare.Update(0.05f, Vector2.Zero, false);
            foreach (Actor a in armed.Enemies)
                if (a.Kind is not (4 or 8 or 12 or 13) && armedSpawns.Add(a) && a.Kind == 0)
                    armedHealth = Math.Max(armedHealth, a.Health);
            foreach (Actor a in bare.Enemies)
                if (a.Kind is not (4 or 8 or 12 or 13) && bareSpawns.Add(a) && a.Kind == 0)
                    bareHealth = Math.Max(bareHealth, a.Health);
        }
        Check(armedSpawns.Count > bareSpawns.Count * 1.3f && armedHealth > bareHealth + 1,
            "a fully armed ship faces denser and tougher waves");
        var armedBoss = new Simulation(0, 42) { Power = 3, Drones = 3, Spread = true, UnlockedWeapons = 3, Missiles = 2, Invulnerable = 100, Time = Simulation.FlightDuration };
        armedBoss.Update(0.05f, Vector2.Zero, false);
        var bareBoss = new Simulation(0, 42) { Invulnerable = 100, Time = Simulation.FlightDuration };
        bareBoss.Update(0.05f, Vector2.Zero, false);
        Check(armedBoss.BossMaxHealth > bareBoss.BossMaxHealth + 150, "a fully armed ship faces a reinforced boss");

        SaveGame.OverridePath = Path.Combine(Path.GetTempPath(), "ais-type-selftest-save.txt");
        SaveGame.Clear();
        Check(SaveGame.Read() == null, "missing save reads as empty");
        PlayerLoadout savedLoadout = new(4321, 2, 1, true, 88, 125, 12, 2, 1);
        SaveGame.Write(4, savedLoadout);
        Check(SaveGame.Read() == (4, savedLoadout), "save round-trips mission and loadout");
        // Older saves counted the rocket pair as a fourth weapon unlock
        File.WriteAllText(SaveGame.OverridePath, "1;3;900;2;1;0;80;100;0;4");
        Check(SaveGame.Read() == (3, new PlayerLoadout(900, 2, 1, false, 80, 100, 0, 3, 2)), "version 1 saves keep their rocket pair");
        File.WriteAllText(SaveGame.OverridePath, "1;3;900;2;1;0;80;100;0;2");
        Check(SaveGame.Read() == (3, new PlayerLoadout(900, 2, 1, false, 80, 100, 0, 2, 0)), "version 1 saves without rockets load");
        File.WriteAllText(SaveGame.OverridePath, "garbage;data");
        Check(SaveGame.Read() == null, "corrupt saves are ignored");
        SaveGame.Write(99, savedLoadout);
        Check(SaveGame.Read() == null, "out of range mission saves are ignored");
        SaveGame.Write(4, savedLoadout);
        SaveGame.Clear();
        Check(SaveGame.Read() == null, "clearing removes the save");
        SaveGame.OverridePath = null;
        var hitWindow = new Simulation(0, 42);
        hitWindow.Shots.Add(new Shot { Position = hitWindow.Player, Radius = 6 });
        hitWindow.Update(0, Vector2.Zero, false);
        for (int i = 0; i < 14; i++) hitWindow.Update(0.05f, Vector2.Zero, false);
        hitWindow.Shots.Add(new Shot { Position = hitWindow.Player, Radius = 6 });
        hitWindow.Update(0, Vector2.Zero, false);
        Check(hitWindow.Health == 88, "recent hits retain a short invulnerability window");
        for (int i = 0; i < 4; i++) hitWindow.Update(0.05f, Vector2.Zero, false);
        hitWindow.Shots.Add(new Shot { Position = hitWindow.Player, Radius = 6 });
        hitWindow.Update(0, Vector2.Zero, false);
        Check(hitWindow.Health == 76, "invulnerability expires before one second");
        var cache = new Simulation(0, 42);
        cache.Enemies.Add(new Actor { Position = new Vector2(400, 270), Kind = 8, Radius = 23, Health = 1 });
        cache.Shots.Add(new Shot { Position = new Vector2(400, 270), Friendly = true, Radius = 4, Damage = 2 });
        cache.Update(0.01f, Vector2.Zero, false);
        Check(cache.Score >= 1000 && cache.Pickups.Any(p => p.Kind == PickupKind.Weapon), "secret cache rewards weapon upgrade");
        var drops = new Simulation(0, 42);
        for (int i = 0; i < 29; i++)
        {
            bool isCache = i == 7;
            drops.Enemies.Add(new Actor { Position = new Vector2(400, 270), Kind = isCache ? 8 : 0, Radius = 10, Health = 1 });
            drops.Shots.Add(new Shot { Position = new Vector2(400, 270), Friendly = true, Radius = 4, Damage = 2 });
            drops.Update(0, Vector2.Zero, false);
            int normalKills = i + 1 - (i >= 7 ? 1 : 0);
            Check(drops.Pickups.Count == (i >= 7 ? 1 : 0) + normalKills / 11,
                "pickup drops are sparse and caches do not consume the enemy drop counter");
        }
        Check(drops.Pickups.Select(p => p.Kind).SequenceEqual([PickupKind.Weapon, PickupKind.Power, PickupKind.Drone]),
            "drops skip upgrades that are already maxed or not needed");
        var maxed = new Simulation(0, 42) { Power = 3, Drones = 3, Spread = true, UnlockedWeapons = 3, Missiles = 2, Shield = 100 };
        maxed.ApplyPickup(PickupKind.Energy);
        maxed.ApplyPickup(PickupKind.Energy);
        maxed.ApplyPickup(PickupKind.Energy);
        maxed.Health = maxed.MaxHealth;
        for (int i = 0; i < 12; i++)
        {
            maxed.Enemies.Add(new Actor { Position = new Vector2(400, 270), Radius = 10, Health = 1 });
            maxed.Shots.Add(new Shot { Position = new Vector2(400, 270), Friendly = true, Radius = 4, Damage = 2 });
            maxed.Update(0, Vector2.Zero, false);
        }
        Check(maxed.Pickups.Count == 0, "a fully maxed ship receives no drops");
        // An armed ship with a drained shield must not be flooded with shield pickups
        var drained = new Simulation(0, 42) { Power = 3, Drones = 3, Spread = true, UnlockedWeapons = 3, Missiles = 2, Shield = 0 };
        drained.ApplyPickup(PickupKind.Energy);
        drained.ApplyPickup(PickupKind.Energy);
        drained.ApplyPickup(PickupKind.Energy);
        drained.Health = drained.MaxHealth;
        int shieldDrops = 0;
        void KillWave(Simulation sim)
        {
            for (int i = 0; i < 11; i++)
            {
                sim.Enemies.Add(new Actor { Position = new Vector2(400, 270), Radius = 10, Health = 1 });
                sim.Shots.Add(new Shot { Position = new Vector2(400, 270), Friendly = true, Radius = 4, Damage = 2 });
                sim.Update(0, Vector2.Zero, false);
            }
            shieldDrops += sim.Pickups.Count(p => p.Kind == PickupKind.Shield);
            sim.Pickups.Clear();
        }
        for (int wave = 0; wave < 10; wave++) { drained.Time += 2; KillWave(drained); }
        Check(shieldDrops == 1, "shield pickups drop at most once per interval");
        drained.Time += Simulation.ShieldDropInterval;
        KillWave(drained);
        Check(shieldDrops == 2, "a low shield can be recharged again after the interval");
        // Drops never pile up: no kind twice on screen, and repairs only when the hull is low
        void Kill(Simulation sim, int count, int kind = 0)
        {
            for (int i = 0; i < count; i++)
            {
                sim.Enemies.Add(new Actor { Position = new Vector2(400, 270), Kind = kind, Radius = 23, Health = 1 });
                sim.Shots.Add(new Shot { Position = new Vector2(400, 270), Friendly = true, Radius = 4, Damage = 2 });
                sim.Update(0, Vector2.Zero, false);
            }
        }
        Simulation Maxed(float health)
        {
            var sim = new Simulation(0, 42) { Power = 3, Drones = 3, Spread = true, UnlockedWeapons = 3, Missiles = 2, Shield = 100 };
            for (int i = 0; i < 3; i++) sim.ApplyPickup(PickupKind.Energy);
            sim.Health = health;
            return sim;
        }
        Check(new Simulation(0, 42).DropInterval == 11 && Maxed(175).DropInterval == 20,
            "drops come every 11 kills for a new ship and every 20 for a full loadout");
        var scratched = Maxed(147);
        Kill(scratched, 80);
        Check(scratched.Pickups.Count == 0, "a lightly damaged, fully upgraded ship gets no repair drops");
        var battered = Maxed(60);
        Kill(battered, 80);
        Check(battered.Pickups.Count(p => p.Kind == PickupKind.Repair) == 1, "a low hull gets one repair at a time");
        var fresh = new Simulation(0, 42);
        Kill(fresh, 120);
        Check(fresh.Pickups.Count > 3 && fresh.Pickups.Select(p => p.Kind).Distinct().Count() == fresh.Pickups.Count,
            "uncollected pickups are never dropped twice");
        var maxedCache = Maxed(175);
        int scoreBefore = maxedCache.Score;
        Kill(maxedCache, 1, 8);
        Check(maxedCache.Pickups.Count == 0 && maxedCache.Score >= scoreBefore + 1000 + Simulation.CacheBonus &&
            maxedCache.Popups.Count == 1, "a cache gives bonus points instead of gear a ship already has");
        var finaleCache = new Simulation(Levels.All.Length - 1, 42) { UnlockedWeapons = 3, Missiles = 2, Power = 3 };
        Kill(finaleCache, 2, 8);
        Check(finaleCache.Pickups.Select(p => p.Kind).SequenceEqual([PickupKind.Drone, PickupKind.Spread]),
            "finale caches skip gear the ship has already maxed");
        var cacheSpawns = new Simulation(0, 42);
        var spawnedCaches = new HashSet<Actor>();
        for (int i = 0; i < 2500 && cacheSpawns.Phase == Phase.Flight; i++)
        {
            cacheSpawns.Invulnerable = 100;
            cacheSpawns.Update(0.05f, Vector2.Zero, false);
            foreach (Actor actor in cacheSpawns.Enemies)
                if (actor.Kind == 8) spawnedCaches.Add(actor);
        }
        Check(spawnedCaches.Count == 2, "only two caches appear during a mission");
        var charge = new Simulation(0, 42);
        charge.Update(0.05f, Vector2.Zero, false, true);
        charge.Update(0.05f, Vector2.Zero, false);
        Check(charge.ChargedShots == 0 && charge.Charge == 0, "short charge cancels");
        for (int i = 0; i < 50; i++) charge.Update(0.05f, Vector2.Zero, false, true);
        Check(charge.Charge == 2, "charge is capped");
        charge.Update(0.01f, Vector2.Zero, false);
        Check(charge.ChargedShots == 1 && charge.Charge == 0 &&
            charge.Shots.Any(s => s.Friendly && s.Radius > 8 && s.Damage > 10), "release fires charged shot");
        // A full charge is a ball twice the height of the ship (about 63 pixels)
        Check(charge.Shots.Any(s => s.Friendly && Math.Abs(s.Radius - 63) < 0.5f), "a full charge fires a ball twice the ship's height");
        var steering = new Simulation(0, 42);
        Vector2 before = steering.Player;
        for (int i = 0; i < 10; i++) steering.Update(0.05f, new Vector2(1, -1), false, true);
        Check(steering.Player.X > before.X + 70 && steering.Player.Y < before.Y - 70 && steering.Charge > 0,
            "the ship moves freely in every direction while charging");
        var impact = new Simulation(0, 42) { Charge = 2 };
        var target = new Actor { Position = impact.Player + new Vector2(56, 0), Radius = 10, Health = 300 };
        var behind = new Actor { Position = impact.Player + new Vector2(300, 0), Radius = 10, Health = 300 };
        impact.Enemies.Add(target);
        impact.Enemies.Add(behind);
        impact.Update(0.01f, Vector2.Zero, false);
        Shot orb = impact.Shots.Single(s => s.Friendly);
        float afterFirstHit = target.Health;
        for (int i = 0; i < 40; i++) impact.Update(0.01f, Vector2.Zero, false);
        Check(afterFirstHit < 290 && target.Health == afterFirstHit, "charged shot damages a target once while passing through it");
        Check(behind.Health < 290 && impact.Shots.Contains(orb), "charged shot pierces on to the targets behind");
        for (int i = 0; i < 300 && impact.Shots.Contains(orb); i++) impact.Update(0.01f, Vector2.Zero, false);
        Check(!impact.Shots.Contains(orb) && orb.Position.X > Simulation.Width + orb.Radius, "charged shot flies on until it leaves the screen at the right");
        CheckBossCombat();
        CheckMissilesAndLasers();
        CheckEnemyCombat();
        CheckWorld();
        CheckFrontPod();
        CheckAudio();
        Console.WriteLine("Self-test passed: ten missions, upgrades, charged fire, bosses, terrain, walls, turrets, the front pod, victory, defeat and audio.");
    }

    private static void CheckEnemyCombat()
    {
        foreach (int kind in new[] { 0, 1, 2, 3, 5, 6, 7, 10, 11 })
        {
            var sim = new Simulation(0, 42) { Invulnerable = 100 };
            var enemy = new Actor { Position = new Vector2(650, 200), Kind = kind, Radius = 15, Health = 100 };
            sim.Enemies.Add(enemy);
            var fired = new HashSet<Shot>();
            bool aimed = false;
            for (int i = 0; i < 80; i++)
            {
                sim.Update(0.05f, Vector2.Zero, false);
                sim.Enemies.RemoveAll(e => e != enemy);
                foreach (Shot shot in sim.Shots)
                    if (!shot.Friendly && shot.Kind == (kind == 6 ? ShotKind.Mine : ShotKind.Bolt))
                    {
                        fired.Add(shot);
                        if (kind != 6 && shot.Age <= 0.051f)
                            aimed |= Vector2.Dot(Vector2.Normalize(shot.Velocity), Vector2.Normalize(sim.Player - shot.Position)) > 0.8f;
                    }
            }
            Check(fired.Count >= 2, $"enemy type {kind} repeatedly attacks while visible");
            if (kind != 6) Check(aimed, $"enemy type {kind} aims attacks toward the player");
        }

        foreach (int kind in new[] { 4, 8, 9, 12, 13 })
        {
            var passive = new Simulation(0, 42) { Invulnerable = 100 };
            var objectActor = new Actor { Position = new Vector2(650, 200), Kind = kind, Radius = 15, Health = 100 };
            passive.Enemies.Add(objectActor);
            for (int i = 0; i < 50; i++)
            {
                passive.Update(0.05f, Vector2.Zero, false);
                passive.Enemies.RemoveAll(e => e != objectActor);
            }
            Check(passive.Shots.Count == 0, $"noncombat object {kind} remains passive");
        }

        var offscreen = new Simulation(0, 42) { Invulnerable = 100 };
        var waiting = new Actor { Position = new Vector2(1000, 200), Kind = 0, Radius = 15, Health = 100 };
        offscreen.Enemies.Add(waiting);
        for (int i = 0; i < 40; i++)
        {
            offscreen.Update(0.05f, Vector2.Zero, false);
            offscreen.Enemies.RemoveAll(e => e != waiting);
        }
        Check(offscreen.Shots.Count == 0, "offscreen enemies cannot shoot");
        waiting.Position.X = 800;
        for (int i = 0; i < 10; i++) offscreen.Update(0.05f, Vector2.Zero, false);
        Check(offscreen.Shots.Count == 0, "entering enemies allow a reaction window");
        for (int i = 0; i < 10; i++) offscreen.Update(0.05f, Vector2.Zero, false);
        Check(offscreen.Shots.Any(s => !s.Friendly), "visible enemy fires after its warning");

        var capped = new Simulation(0, 42) { Invulnerable = 100 };
        var gunner = new Actor { Position = new Vector2(600, 200), Kind = 0, Radius = 15, Health = 100 };
        capped.Enemies.Add(gunner);
        for (int i = 0; i < 24; i++)
            capped.Shots.Add(new Shot { Position = new Vector2(500, 70), Radius = 1 });
        for (int i = 0; i < 25; i++)
        {
            capped.Update(0.05f, Vector2.Zero, false);
            capped.Enemies.RemoveAll(e => e != gunner);
        }
        Check(capped.Shots.Count == 24, "enemy fire is bounded under heavy pressure");
        capped.Shots.RemoveAt(0);
        capped.Update(0.05f, Vector2.Zero, false);
        Check(capped.Shots.Count == 24, "enemy fire resumes when projectile capacity is available");

        var diver = new Simulation(0, 42) { Invulnerable = 100 };
        var ram = new Actor { Position = new Vector2(650, 120), Kind = 9, Radius = 15, Health = 5, Velocity = new Vector2(-175, 0), Timer = 1 };
        diver.Enemies.Add(ram);
        for (int i = 0; i < 30; i++) diver.Update(0.05f, Vector2.Zero, false);
        Check(ram.Velocity.Y > 40 && diver.Shots.Count == 0, "diver steers into the player without shooting");
        var sniperSim = new Simulation(0, 42) { Invulnerable = 100 };
        var sniper = new Actor { Position = new Vector2(820, 150), Kind = 11, Radius = 15, Health = 100, Velocity = new Vector2(-150, 0) };
        sniperSim.Enemies.Add(sniper);
        for (int i = 0; i < 50; i++)
        {
            sniperSim.Update(0.05f, Vector2.Zero, false);
            sniperSim.Shots.RemoveAll(s => !s.Friendly);
        }
        Check(sniper.Position.X > 600 && Math.Abs(sniper.Velocity.X) < 30 && sniper.Position.Y > 220,
            "sniper holds range and tracks the player's altitude");
        var fortress = new Simulation(0, 42) { Invulnerable = 100 };
        fortress.Enemies.Add(new Actor { Position = new Vector2(650, 270), Kind = 10, Radius = 23, Health = 100, Timer = 1, AttackCooldown = 0 });
        fortress.Update(0.05f, Vector2.Zero, false);
        Check(fortress.Shots.Count(s => !s.Friendly) == 5, "fortress fires a five-shot fan");

        var gateSim = new Simulation(0, 42) { Invulnerable = 100 };
        bool sawOpenGap = false, sawLockedCore = false;
        for (int i = 0; i < 2500 && gateSim.Phase == Phase.Flight; i++)
        {
            gateSim.Invulnerable = 100;
            gateSim.Update(0.05f, Vector2.Zero, false);
            var wall = gateSim.Enemies.Where(e => e.Kind == 12 && e.Position.X > 990)
                .OrderBy(e => e.Position.Y).ToList();
            if (wall.Count < 6) continue;
            bool hasCore = gateSim.Enemies.Any(e => e.Kind == 13 && e.Position.X > 990);
            sawLockedCore |= hasCore;
            if (!hasCore)
                for (int s = 1; s < wall.Count; s++)
                    if (wall[s].Position.Y - wall[s - 1].Position.Y > 150) sawOpenGap = true;
        }
        Check(sawOpenGap && sawLockedCore, "missions alternate open gates and locked gates");
        var lockSim = new Simulation(0, 42);
        var core = new Actor { Position = new Vector2(500, 270), Kind = 13, Radius = 24, Health = 5 };
        lockSim.Enemies.Add(core);
        lockSim.Shots.Add(new Shot { Position = core.Position, Friendly = true, Damage = 10, Radius = 4 });
        lockSim.Update(0, Vector2.Zero, false);
        Check(!lockSim.Enemies.Contains(core) && lockSim.Score == 500, "gate locks are destructible for bonus score");
        var crash = new Simulation(0, 42);
        crash.Enemies.Add(new Actor { Position = crash.Player, Kind = 12, Radius = 26, Health = 30 });
        crash.Update(0, Vector2.Zero, false);
        Check(crash.Health == 70, "crashing into a gate wall costs 30 hull");
        var ramCost = new Simulation(0, 42);
        ramCost.Enemies.Add(new Actor { Position = ramCost.Player, Kind = 0, Radius = 15, Health = 5 });
        ramCost.Update(0, Vector2.Zero, false);
        Check(ramCost.Health == 76, "enemy collisions cost more hull");
        var bolts = new Simulation(0, 42);
        bolts.Enemies.Add(new Actor { Position = new Vector2(650, 270), Kind = 0, Radius = 15, Health = 100, Timer = 1, AttackCooldown = 0 });
        bolts.Update(0.05f, Vector2.Zero, false);
        Check(bolts.Shots.All(s => s.Damage >= 14), "enemy fire hits harder");
        var flashTest = new Simulation(0, 42);
        var hitTarget = new Actor { Position = new Vector2(400, 270), Radius = 15, Health = 100 };
        flashTest.Enemies.Add(hitTarget);
        flashTest.Shots.Add(new Shot { Position = hitTarget.Position, Friendly = true, Damage = 5, Radius = 4 });
        flashTest.Update(0, Vector2.Zero, false);
        Check(hitTarget.HitFlash > 0, "damaged enemies flash for visual feedback");
        for (int i = 0; i < 5; i++) flashTest.Update(0.05f, Vector2.Zero, false);
        Check(hitTarget.HitFlash == 0, "damage flash fades out");

        var leading = new Simulation(0, 42);
        leading.Enemies.Add(new Actor
        {
            Position = new Vector2(650, 270), Kind = 2, Radius = 15, Health = 100,
            Timer = 1, AttackCooldown = 0
        });
        leading.Update(0.05f, Vector2.UnitY, false);
        Check(leading.Shots.Count == 2 && leading.Shots.Average(s => s.Velocity.Y) > 30,
            "interceptors lead a moving player");
        var atBoundary = new Simulation(0, 42) { Player = new Vector2(115, 492) };
        atBoundary.Enemies.Add(new Actor
        {
            Position = new Vector2(650, 492), Kind = 2, Radius = 15, Health = 100,
            Timer = 1, AttackCooldown = 0
        });
        atBoundary.Update(0.05f, Vector2.UnitY, false);
        Check(atBoundary.Shots.Count == 2 && Math.Abs(atBoundary.Shots.Average(s => s.Velocity.Y)) < 0.01f,
            "aim prediction respects movement clamped at the playfield boundary");
    }

    private static void CheckBossCombat()
    {
        // Every mission before the finale has its own boss artwork, and every file exists
        Check(BossSprites.Files.Length == Levels.FinaleIndex, "one boss image per mission before the finale");
        Check(BossSprites.Files.Distinct().Count() == BossSprites.Files.Length, "no two missions share a boss image");
        foreach (string file in BossSprites.Files)
            Check(File.Exists(Path.Combine(AppContext.BaseDirectory, "Content", "Bosses", file)), "boss image " + file + " exists");
        // ...and its own kind of limbs
        var limbStyles = Enumerable.Range(0, Levels.FinaleIndex).Select(level => new Simulation(level).LimbStyle).ToList();
        Check(limbStyles.Distinct().Count() == Levels.FinaleIndex, "no two missions share a limb style");
        ShotKind[] signature =
        [
            ShotKind.Bolt, ShotKind.Bolt, ShotKind.Mine, ShotKind.Wave,
            ShotKind.Shard, ShotKind.Bolt, ShotKind.Homing, ShotKind.Bolt, ShotKind.Shard, ShotKind.Bolt
        ];
        for (int level = 0; level < Levels.All.Length; level++)
        {
            var sim = BossTestSimulation(level, 100);
            var kinds = new HashSet<ShotKind>();
            var terrorAttacks = new HashSet<int>();
            bool telegraphed = false;
            // Open Terrormetry alternates six attacks of its own with replays, so it is watched for longer
            bool terror = level == Levels.FinaleIndex;
            for (int i = 0; i < (terror ? 1200 : 180); i++)
            {
                sim.Update(0.05f, Vector2.Zero, false);
                telegraphed |= sim.BossCharge > 0;
                if (sim.BossCharge > 0 && sim.TerrorAttack >= 0) terrorAttacks.Add(sim.TerrorAttack);
                foreach (Shot shot in sim.Shots) kinds.Add(shot.Kind);
            }
            Check(telegraphed && sim.BossAttackIndex >= 2 && sim.BossVolleys >= 10,
                $"mission {level + 1} telegraphs and alternates boss attacks");
            Check(kinds.Contains(signature[level]), $"mission {level + 1} signature weapon");
            Check(kinds.Contains(ShotKind.Homing), $"mission {level + 1} launches homing missiles");
            Check(sim.BombDetonations > 0 && kinds.Contains(ShotKind.Mine) && kinds.Contains(ShotKind.Shard),
                $"mission {level + 1} cluster bombs detonate");
            if (terror) CheckTerrormetry(sim, terrorAttacks);
            else
            {
                sim.Boss!.Timer = 0;
                BossArmPose first = sim.GetBossArmPose(-1);
                sim.Boss.Timer = 1;
                BossArmPose second = sim.GetBossArmPose(-1);
                Check(Vector2.Distance(first.Elbow, second.Elbow) > 5 &&
                    Vector2.Distance(first.Gun, second.Gun) > 5 &&
                    Vector2.Distance(first.WingTip, second.WingTip) > 5,
                    $"mission {level + 1} has independently moving arms and wings");
                Check(sim.BossGunPosition(-1) == second.Gun + new Vector2(-30, 0),
                    $"mission {level + 1} weapons fire from moving muzzle");
                float gunMovement = 0, wingMovement = 0;
                for (int i = 0; i <= 30; i++)
                {
                    sim.Boss.Timer = i * 0.1f;
                    BossArmPose pose = sim.GetBossArmPose(-1);
                    gunMovement = Math.Max(gunMovement, Vector2.Distance(first.Gun, pose.Gun));
                    wingMovement = Math.Max(wingMovement, Vector2.Distance(first.WingTip, pose.WingTip));
                }
                Check(gunMovement > 30 && wingMovement > 30, $"mission {level + 1} limbs visibly articulate");
            }

            bool finalBoss = level == Levels.All.Length - 1;
            var fight = BossTestSimulation(level, finalBoss ? 1400 : 320 + level * 70);
            fight.BossMaxHealth = fight.Boss!.Health;
            for (int i = 0; i < (finalBoss ? 4200 : 3000) && fight.Phase == Phase.Boss; i++)
            {
                float vertical = Math.Clamp((fight.Boss.Position.Y - fight.Player.Y) / 12, -1, 1);
                fight.Update(0.05f, new Vector2(0, vertical), true);
                fight.Invulnerable = 100;
            }
            Check(fight.Phase == Phase.Destruction, $"mission {level + 1} can be defeated with basic fire");
        }
        var normal = BossTestSimulation(0, 100);
        var enraged = BossTestSimulation(0, 40);
        var critical = BossTestSimulation(0, 20);
        for (int i = 0; i < 240; i++)
        {
            normal.Update(0.05f, Vector2.Zero, false);
            enraged.Update(0.05f, Vector2.Zero, false);
            critical.Update(0.05f, Vector2.Zero, false);
        }
        Check(enraged.BossVolleys > normal.BossVolleys, "enraged boss attacks faster");
        Check(critical.BossVolleys > enraged.BossVolleys, "critical boss adds a volley");
        Check(normal.BossVolleys >= 20, "bosses sustain longer volleys");
        var transition = BossTestSimulation(0, 100);
        for (int i = 0; i < 32; i++) transition.Update(0.05f, Vector2.Zero, false);
        transition.Boss!.Health = 40;
        transition.Update(0.05f, Vector2.Zero, false);
        Check(transition.BossVolleys == 0, "enrage does not shorten an active telegraph");
        for (int i = 0; i < 3; i++) transition.Update(0.05f, Vector2.Zero, false);
        Check(transition.BossVolleys == 1, "enrage does not stack volleys");
        var bomb = new Simulation(0, 42);
        bomb.Shots.Add(new Shot { Position = new Vector2(400, 270), Kind = ShotKind.Mine, Radius = 12, Age = 1.34f });
        bomb.Update(0.05f, Vector2.Zero, false);
        Check(bomb.BombDetonations == 1 && bomb.Shots.Count(s => s.Kind == ShotKind.Shard) == 8,
            "bomb releases eight fragments");
        bomb.Update(0.05f, Vector2.Zero, false);
        Check(bomb.BombDetonations == 1, "bomb detonates only once");
        var homing = new Simulation(0, 42) { Player = new Vector2(100, 150) };
        var missile = new Shot { Position = new Vector2(400, 270), Velocity = new Vector2(-145, 0), Kind = ShotKind.Homing, Radius = 8 };
        homing.Shots.Add(missile);
        homing.Update(0.05f, Vector2.Zero, false);
        Check(missile.Velocity.Y < 0, "homing missile steers toward player");
        var wingHit = BossTestSimulation(0, 100);
        while (wingHit.BossVolleys == 0) wingHit.Update(0.05f, Vector2.Zero, false);
        float preWingHealth = wingHit.Boss!.Health;
        wingHit.Shots.RemoveAll(s => !s.Friendly);
        wingHit.Update(0, Vector2.Zero, false);
        Vector2 tip = wingHit.GetBossArmPose(-1).WingTip;
        Check(Vector2.Distance(tip, wingHit.Boss!.Position) > wingHit.Boss.Radius + 4, "wing extends beyond boss body");
        wingHit.Shots.Add(new Shot { Position = tip, Friendly = true, Radius = 4, Damage = 10 });
        wingHit.Update(0, Vector2.Zero, false);
        Check(wingHit.Boss.Health == preWingHealth - 10 && wingHit.Shots.Count == 0, "moving wing takes damage");
        var wingContact = BossTestSimulation(0, 100);
        wingContact.Update(0, Vector2.Zero, false);
        wingContact.Player = wingContact.GetBossArmPose(-1).WingTip;
        wingContact.Invulnerable = 0;
        wingContact.Update(0, Vector2.Zero, false);
        Check(wingContact.Health < 100, "moving wing damages the player on contact");
        var muzzle = BossTestSimulation(0, 100);
        while (muzzle.BossVolleys == 0) muzzle.Update(0.01f, Vector2.Zero, false);
        Check(muzzle.Shots.Any(s => !s.Friendly && Vector2.Distance(s.Position, muzzle.BossGunPosition(-1)) < 5),
            "boss projectiles originate from the moving muzzle");

        var topHunter = BossTestSimulation(0, 100);
        topHunter.Player = new Vector2(115, 100);
        var bottomHunter = BossTestSimulation(0, 100);
        bottomHunter.Player = new Vector2(115, 450);
        for (int i = 0; i < 80; i++)
        {
            topHunter.Update(0.05f, Vector2.Zero, false);
            bottomHunter.Update(0.05f, Vector2.Zero, false);
            topHunter.Invulnerable = bottomHunter.Invulnerable = 100;
        }
        Check(bottomHunter.Boss!.Position.Y - topHunter.Boss!.Position.Y > 40, "boss hunts the player vertically");
        var heavy = BossTestSimulation(0, 100);
        for (int i = 0; i < 180 && heavy.Shots.Count == 0; i++) heavy.Update(0.05f, Vector2.Zero, false);
        Check(heavy.Shots.Count > 0 && heavy.Shots.All(s => s.Damage >= 16), "boss weapons hit harder");
        var leadBoss = BossTestSimulation(0, 100);
        leadBoss.Player = new Vector2(115, 450);
        var steady = BossTestSimulation(0, 100);
        for (int i = 0; i < 200 && leadBoss.BossVolleys == 0; i++)
        {
            leadBoss.Update(0.05f, new Vector2(0, -0.5f), false);
            steady.Player = leadBoss.Player;
            steady.Update(0.05f, Vector2.Zero, false);
            leadBoss.Invulnerable = steady.Invulnerable = 100;
        }
        Check(leadBoss.BossVolleys == 1 && steady.BossVolleys == 1 &&
            leadBoss.Shots.Min(s => s.Velocity.Y) < steady.Shots.Min(s => s.Velocity.Y) - 10,
            "boss leads a moving player");
        var closeRange = BossTestSimulation(0, 100);
        closeRange.Player = new Vector2(600, 270);
        var farRange = BossTestSimulation(0, 100);
        for (int i = 0; i < 44; i++)
        {
            closeRange.Update(0.05f, Vector2.Zero, false);
            farRange.Update(0.05f, Vector2.Zero, false);
            closeRange.Invulnerable = farRange.Invulnerable = 100;
        }
        Check(closeRange.Shots.Any(s => s.Kind == ShotKind.Shard) && farRange.Shots.All(s => s.Kind != ShotKind.Shard),
            "boss punishes close approaches with its heavy pattern");
        var hydra = BossTestSimulation(7, 100);
        bool sawMinion = false;
        for (int i = 0; i < 240; i++)
        {
            hydra.Update(0.05f, Vector2.Zero, false);
            sawMinion |= hydra.Enemies.Any(e => e.Kind == 9);
        }
        Check(sawMinion, "pipeline hydra dispatches drone minions");
        var preFire = BossTestSimulation(0, 100);
        preFire.Shots.Add(new Shot { Position = preFire.Boss!.Position, Friendly = true, Damage = 50, Radius = 6 });
        preFire.Update(0, Vector2.Zero, false);
        Check(preFire.Boss.Health == 100 && preFire.Shots.Count == 1, "the boss cannot be hit before it opens fire");
        var prox = new Simulation(0, 42);
        prox.Shots.Add(new Shot { Position = prox.Player + new Vector2(60, 0), Kind = ShotKind.Mine, Radius = 12, Age = 0.4f });
        prox.Update(0.01f, Vector2.Zero, false);
        Check(prox.BombDetonations == 1, "proximity mines detonate near the player");
        var uniqueFoe = new Simulation(0, 42) { Invulnerable = 100 };
        uniqueFoe.Enemies.Add(new Actor { Position = new Vector2(650, 270), Kind = 14, Radius = 15, Health = 100, Timer = 1, AttackCooldown = 0 });
        uniqueFoe.Update(0.05f, Vector2.Zero, false);
        Check(uniqueFoe.Shots.Count(s => !s.Friendly) == 2, "signature enemy fires its unique attack");
        var signatureBeam = new Simulation(3, 42) { Invulnerable = 100 };
        signatureBeam.Enemies.Add(new Actor { Position = new Vector2(650, 270), Kind = 14, Radius = 15, Health = 100, Timer = 1, AttackCooldown = 0 });
        signatureBeam.Update(0.05f, Vector2.Zero, false);
        Check(signatureBeam.Shots.Count(s => !s.Friendly) == 5, "each mission flavors the signature enemy differently");
        var nexusWaves = new Simulation(Levels.All.Length - 1, 42) { Invulnerable = 100 };
        float nexusBasic = 0;
        for (int i = 0; i < 400 && nexusBasic == 0; i++)
        {
            nexusWaves.Invulnerable = 100;
            nexusWaves.Update(0.05f, Vector2.Zero, false);
            foreach (Actor a in nexusWaves.Enemies) if (a.Kind == 0) nexusBasic = a.Health;
        }
        Check(nexusBasic > 0 && nexusBasic < 4.5f, "nexus waves are softened for the stripped ship");

        PlayerLoadout rich = new(5000, 3, 3, true, 150, 175, 50, 4);
        Check(rich.StripForFinale() == new PlayerLoadout(5000, 1, 0, false, 100, 100, 0, 1),
            "the finale strips all gear but keeps the score");
        var telemetry = BossTestSimulation(Levels.All.Length - 1, 100);
        telemetry.Boss!.Radius = 150;
        var traced = new HashSet<ShotKind>();
        for (int i = 0; i < 640; i++)
        {
            telemetry.Update(0.05f, Vector2.Zero, false);
            foreach (Shot s in telemetry.Shots) if (!s.Friendly) traced.Add(s.Kind);
            telemetry.Enemies.Clear();
        }
        Check(telemetry.BossAttackIndex >= 8 && traced.Contains(ShotKind.Bolt) && traced.Contains(ShotKind.Wave) &&
            traced.Contains(ShotKind.Mine) && traced.Contains(ShotKind.Shard) && traced.Contains(ShotKind.Homing),
            "open telemetry replays every traced boss arsenal");
        var colossus = new Simulation(Levels.All.Length - 1, 42) { Invulnerable = 100, Time = Simulation.FlightDuration };
        colossus.Update(0.05f, Vector2.Zero, false);
        Check(colossus.BossMaxHealth == 1400 && colossus.Boss!.Radius == 150,
            "the final colossus is huge and far stronger");
        var nexusGear = new Simulation(Levels.All.Length - 1, 42);
        for (int i = 0; i < 5; i++)
        {
            nexusGear.Enemies.Add(new Actor { Position = new Vector2(400, 270), Kind = 8, Radius = 23, Health = 1 });
            nexusGear.Shots.Add(new Shot { Position = new Vector2(400, 270), Friendly = true, Radius = 4, Damage = 2 });
            nexusGear.Update(0, Vector2.Zero, false);
        }
        Check(nexusGear.Pickups.Select(p => p.Kind)
                .SequenceEqual([PickupKind.Weapon, PickupKind.Missile, PickupKind.Power, PickupKind.Drone, PickupKind.Spread]),
            "finale caches return weapon, rockets, power, drone and spread");
        var nexusCaches = new Simulation(Levels.All.Length - 1, 42) { Invulnerable = 100 };
        var finaleCaches = new HashSet<Actor>();
        for (int i = 0; i < 2500 && nexusCaches.Phase == Phase.Flight; i++)
        {
            nexusCaches.Invulnerable = 100;
            nexusCaches.Update(0.05f, Vector2.Zero, false);
            foreach (Actor actor in nexusCaches.Enemies)
                if (actor.Kind == 8) finaleCaches.Add(actor);
        }
        Check(finaleCaches.Count >= 4, "the finale offers extra gear caches to recover equipment");
    }

    private static void CheckMissilesAndLasers()
    {
        var locked = new Simulation(0, 42) { UnlockedWeapons = 3 };
        locked.Update(0.01f, Vector2.Zero, true);
        Check(locked.MissileLaunches == 0 && locked.Shots.All(s => s.Kind != ShotKind.Homing),
            "rockets stay locked until a rocket pickup is found, even with every laser");
        locked.ApplyPickup(PickupKind.Weapon);
        Check(locked.UnlockedWeapons == 3 && locked.Missiles == 0, "weapon pickups no longer unlock rockets");
        locked.ApplyPickup(PickupKind.Missile);
        locked.ApplyPickup(PickupKind.Missile);
        locked.ApplyPickup(PickupKind.Missile);
        Check(locked.Missiles == Simulation.MaxMissiles, "two rocket pickups at most");
        var launcher = new Simulation(0, 42) { Missiles = 2 };
        var enemy = new Actor { Position = new Vector2(400, 180), Radius = 15, Health = 100 };
        launcher.Enemies.Add(enemy);
        launcher.Update(0.01f, Vector2.Zero, true);
        Check(launcher.MissileLaunches == 1 && launcher.Shots.Count(s => s.Friendly && s.Kind == ShotKind.Homing) == 2,
            "two rocket pickups launch a pair of homing rockets with every volley");
        Shot lower = launcher.Shots.Single(s => s.Kind == ShotKind.Homing && s.Position.Y > launcher.Player.Y);
        Check(lower.Velocity.Y / lower.Velocity.X < 90f / 260, "player missile steers toward enemy");
        for (int i = 0; i < 125; i++) launcher.Update(0.01f, Vector2.Zero, false);
        Check(enemy.Health < 100, "player homing missiles damage enemies");

        var cooldown = new Simulation(0, 42) { Missiles = 1 };
        cooldown.Update(0.01f, Vector2.Zero, true);
        Check(cooldown.Shots.Count(s => s.Kind == ShotKind.Homing) == 1, "one rocket pickup launches a single rocket");
        for (int i = 0; i < 180; i++) cooldown.Update(0.01f, Vector2.Zero, true);
        Check(cooldown.MissileLaunches == 1, "missiles respect reload time");
        for (int i = 0; i < 15; i++) cooldown.Update(0.01f, Vector2.Zero, true);
        Check(cooldown.MissileLaunches == 2, "holding fire launches rockets again after reload");
        var idle = new Simulation(0, 42) { Missiles = 2 };
        idle.Update(0.01f, Vector2.Zero, false, charging: true);
        Check(idle.MissileLaunches == 0, "rockets launch only while firing");

        var bossTarget = BossTestSimulation(0, 100);
        bossTarget.Missiles = 2;
        bossTarget.Boss!.Position = new Vector2(600, 160);
        bossTarget.Update(0.01f, Vector2.Zero, true);
        Shot bossMissile = bossTarget.Shots.First(s => s.Friendly && s.Kind == ShotKind.Homing && s.Position.Y > bossTarget.Player.Y);
        Check(bossMissile.Velocity.Y / bossMissile.Velocity.X < 90f / 260, "player missiles acquire the boss");
        bossTarget.Boss = null;
        bossTarget.Update(0.01f, Vector2.Zero, false);
        Check(float.IsFinite(bossMissile.Position.X), "missile continues safely when target disappears");
        var bossImpact = BossTestSimulation(0, 100);
        bossImpact.Missiles = 2;
        bossImpact.Update(0.01f, Vector2.Zero, true);
        for (int i = 0; i < 180; i++) bossImpact.Update(0.01f, Vector2.Zero, false);
        Check(bossImpact.Boss!.Health < 100, "player missiles damage bosses");

        var retarget = new Simulation(0, 42);
        var near = new Actor { Position = new Vector2(400, 170), Radius = 10, Health = 100 };
        var far = new Actor { Position = new Vector2(600, 400), Radius = 10, Health = 100 };
        retarget.Enemies.Add(near);
        retarget.Enemies.Add(far);
        var seeking = new Shot { Position = new Vector2(200, 270), Velocity = new Vector2(310, 0), Friendly = true, Kind = ShotKind.Homing, Radius = 4 };
        retarget.Shots.Add(seeking);
        retarget.Update(0.01f, Vector2.Zero, false);
        Check(seeking.Velocity.Y < 0, "missile chooses the nearer target");
        retarget.Enemies.Remove(near);
        for (int i = 0; i < 60; i++) retarget.Update(0.01f, Vector2.Zero, false);
        Check(seeking.Velocity.Y > 0, "missile reacquires a remaining target");

        var laserSim = new Simulation(0, 42);
        var laser = new Shot { Position = new Vector2(300, 270), Velocity = new Vector2(100, 0), Friendly = true, Kind = ShotKind.Wave, Radius = 3 };
        laserSim.Shots.Add(laser);
        for (int i = 0; i < 13; i++) laserSim.Update(0.01f, Vector2.Zero, false);
        Check(laser.Position.Y > 283, "laser rises on its tighter sinusoidal path");
        for (int i = 0; i < 26; i++) laserSim.Update(0.01f, Vector2.Zero, false);
        Check(laser.Position.Y < 257, "laser crosses its baseline within a short wavelength");
        Check(Math.Abs(laser.Position.Y - (270 + 14 * MathF.Sin(laser.Age * 12))) < 0.02f,
            "laser follows the measured compact sine wave");
        var blueOnly = new Simulation(0, 42) { UnlockedWeapons = 2 };
        blueOnly.Update(0.01f, Vector2.Zero, true);
        Check(blueOnly.Shots.Count(s => s.Kind == ShotKind.Wave) == 1 &&
            blueOnly.Shots.Single(s => s.Kind == ShotKind.Wave).WavePhase == 0,
            "the first laser pickup grants only the blue beam");
        var lance = new Simulation(0, 42) { UnlockedWeapons = 3 };
        lance.Update(0.01f, Vector2.Zero, true);
        var beams = lance.Shots.Where(s => s.Friendly && s.Kind == ShotKind.Wave).ToList();
        Check(beams.Count == 2 && Math.Abs(beams[0].WavePhase - beams[1].WavePhase - MathF.PI) < 0.01f
            || beams.Count == 2 && Math.Abs(beams[1].WavePhase - beams[0].WavePhase - MathF.PI) < 0.01f,
            "dual lasers join the main guns with opposing wave phases");
        for (int i = 0; i < 13; i++) lance.Update(0.01f, Vector2.Zero, false);
        Check(Math.Abs(beams[0].Position.Y + beams[1].Position.Y - 540) < 0.02f &&
            Math.Abs(beams[0].Position.Y - beams[1].Position.Y) > 20,
            "dual lasers braid as sinus and inverted sinus around the firing line");
        var multi = new Simulation(0, 42);
        for (int i = 0; i < 5; i++) multi.ApplyPickup(PickupKind.Power);
        Check(multi.Power == 3, "bullet power is capped at three barrels");
        multi.Update(0.01f, Vector2.Zero, true);
        Check(multi.Shots.Count(s => s.Friendly) == 3 && multi.Shots.All(s => s.Kind == ShotKind.Standard),
            "base bullets upgrade to three parallel barrels at most");
        var rockets = new Simulation(0, 42) { Power = 3, Missiles = 5 };
        rockets.RestoreLoadout(rockets.CaptureLoadout());
        rockets.Update(0.01f, Vector2.Zero, true);
        Check(rockets.Shots.Count(s => s.Friendly && s.Kind == ShotKind.Homing) == 2,
            "rockets launch as a pair of two at most");
        var autoRockets = new Simulation(0, 42) { Missiles = 1 };
        autoRockets.Update(0.01f, Vector2.Zero, true);
        Check(autoRockets.MissileLaunches == 1 && autoRockets.Shots.Any(s => s.Kind == ShotKind.Homing),
            "found rockets launch automatically with the main guns");
        var pulse = new Simulation(0, 42) { Drones = 1, Spread = true };
        pulse.Update(0.01f, Vector2.Zero, true);
        Check(pulse.Shots.All(s => s.Friendly && s.Kind == ShotKind.Standard),
            "base guns, spread and drones fire classic straight bullets");
    }

    private static void CheckWorld()
    {
        var start = new PlayerLoadout(2500, 1, 0, false, 90, 100, 10, 1);
        var dying = new Simulation(2, 42);
        dying.RestoreLoadout(start);
        dying.ApplyPickup(PickupKind.Weapon);
        dying.ApplyPickup(PickupKind.Power);
        dying.ApplyPickup(PickupKind.Drone);
        dying.ApplyPickup(PickupKind.Spread);
        dying.ApplyPickup(PickupKind.Energy);
        dying.Score = 9000;
        dying.Health = 0;
        Check(dying.CaptureLoadout().RetryFrom(start) == new PlayerLoadout(2500, 2, 1, true, 90, 125, 10, 2),
            "a retry keeps the weapons held at death but resets score, hull and shield");

        for (int level = 0; level < Levels.All.Length; level++)
        {
            var sim = new Simulation(level, 42);
            Check(sim.CeilingAt(0) == Simulation.CeilingBase && sim.FloorAt(959) == Simulation.FloorBase,
                $"mission {level + 1} starts in open sky");
            float narrowest = float.MaxValue, deepestPipe = 0;
            for (float t = 0; t < Simulation.FlightDuration; t += 0.5f)
            {
                sim.Time = t;
                for (int x = 0; x < 960; x += 16)
                {
                    narrowest = Math.Min(narrowest, sim.FloorAt(x) - sim.CeilingAt(x));
                    deepestPipe = Math.Max(deepestPipe, sim.PipeAt(x));
                }
            }
            Check(deepestPipe == 1 && narrowest < 240, $"mission {level + 1} narrows into a pipe");
            Check(narrowest >= 170, $"mission {level + 1} pipes stay wide enough to fly");
        }
        var arena = new Simulation(3, 42) { Phase = Phase.Boss, Time = 45 };
        Check(arena.CeilingAt(480) == Simulation.CeilingBase && arena.FloorAt(480) == Simulation.FloorBase,
            "a boss arena is open sky");
        var flown = new Simulation(4, 42) { Invulnerable = 100 };
        for (int i = 0; i < 2800 && flown.Phase == Phase.Flight; i++)
        {
            flown.Invulnerable = 100;
            flown.Update(0.05f, Vector2.Zero, false);
        }
        for (int i = 0; i < 200; i++)
        {
            flown.Invulnerable = 100;
            flown.Update(0.05f, Vector2.Zero, false);
        }
        bool cleared = true;
        for (int x = 0; x < 960; x += 8)
            cleared &= flown.CeilingAt(x) == Simulation.CeilingBase && flown.FloorAt(x) == Simulation.FloorBase;
        Check(flown.Phase == Phase.Boss && cleared, "terrain scrolls away when the boss arrives");

        var scrape = new Simulation(3, 42);
        for (float t = 0; t < Simulation.FlightDuration && scrape.PipeAt(scrape.Player.X + 22) < 1; t += 0.25f)
            scrape.Time = t;
        float ceiling = scrape.CeilingAt(scrape.Player.X);
        scrape.Player = new Vector2(scrape.Player.X, ceiling - 5);
        scrape.Update(0, Vector2.Zero, false);
        Check(scrape.Player.Y >= ceiling + 12 && scrape.Health == 100 - Simulation.TerrainDamage && scrape.TerrainScrapes == 1,
            "pipe walls push the ship back and scrape the hull");

        var wallSim = new Simulation(0, 42) { Player = new Vector2(200, 270) };
        var block = new Actor { Position = new Vector2(300, 270), Kind = 12, Radius = 26, Health = 1000 };
        wallSim.Enemies.Add(block);
        for (int i = 0; i < 40; i++) wallSim.Update(0.05f, Vector2.UnitX, false);
        Check(wallSim.Player.X <= block.Position.X - 26 - 21 && wallSim.Enemies.Contains(block),
            "walls are solid: the ship cannot fly through them");
        Check(wallSim.Health < 100 && wallSim.Health >= 10, "pressing against a wall scrapes the hull with pauses");

        var layouts = new Simulation(1, 42) { Invulnerable = 100 };
        bool staggered = false, shutter = false;
        for (int i = 0; i < 2800 && layouts.Phase == Phase.Flight; i++)
        {
            layouts.Invulnerable = 100;
            layouts.Update(0.05f, Vector2.Zero, false);
            var walls = layouts.Enemies.Where(e => e.Kind == 12).ToList();
            staggered |= walls.Any(a => walls.Any(b => Math.Abs(b.Position.X - a.Position.X - 190) < 1));
            shutter |= walls.Any(w => w.Variant == 1);
        }
        Check(staggered && shutter, "walls include staggered double walls and sliding shutters");
        var sliding = new Simulation(0, 42);
        var shutterBlock = new Actor { Position = new Vector2(600, 200), Kind = 12, Radius = 26, Health = 100, Variant = 1, Anchor = 200 };
        sliding.Enemies.Add(shutterBlock);
        for (int i = 0; i < 20; i++) sliding.Update(0.05f, Vector2.Zero, false);
        Check(shutterBlock.Position.Y > 230, "shutter blocks slide across their opening");

        var turrets = new Simulation(2, 42) { Invulnerable = 100 };
        var mounted = new HashSet<Actor>();
        bool onTerrain = true;
        for (int i = 0; i < 2800 && turrets.Phase == Phase.Flight; i++)
        {
            turrets.Invulnerable = 100;
            turrets.Update(0.05f, Vector2.Zero, false);
            foreach (Actor e in turrets.Enemies.Where(e => Simulation.IsMounted(e.Kind)))
            {
                mounted.Add(e);
                float surface = e.Variant < 0 ? turrets.CeilingAt(e.Position.X) : turrets.FloorAt(e.Position.X);
                onTerrain &= Math.Abs(e.Position.Y - surface) <= e.Radius;
            }
        }
        Check(mounted.Any(e => e.Kind == 15) && mounted.Any(e => e.Kind == 16) &&
            mounted.Any(e => e.Variant < 0) && mounted.Any(e => e.Variant > 0), "gun and flak turrets appear on the ceiling and floor");
        Check(onTerrain, "turrets stay mounted on the terrain");
        var gun = new Simulation(0, 42) { Invulnerable = 100, Player = new Vector2(300, 400) };
        gun.Enemies.Add(new Actor
        {
            Kind = 15, Variant = 1, Radius = 16, Health = 100, Position = new Vector2(600, 496),
            Angle = -MathF.PI / 2, Timer = 1, AttackCooldown = 0
        });
        for (int i = 0; i < 40; i++)
        {
            gun.Update(0.05f, Vector2.Zero, false);
            gun.Enemies.RemoveAll(e => e.Kind != 15);
        }
        Check(gun.Shots.Any(s => !s.Friendly && s.Velocity.Y < 0 && s.Velocity.X < 0), "floor turrets swing up and fire at the ship");

        var roster = new HashSet<int>();
        var mix = new Simulation(1, 42) { Invulnerable = 100 };
        for (int i = 0; i < 2800 && mix.Phase == Phase.Flight; i++)
        {
            mix.Invulnerable = 100;
            mix.Update(0.05f, Vector2.Zero, false);
            foreach (Actor e in mix.Enemies) roster.Add(e.Kind);
        }
        Check(new[] { 17, 18, 19, 20, 21 }.All(roster.Contains), "splitters, darts, serpents, bombers and lancers join the waves");
        var split = new Simulation(0, 42);
        var splitter = new Actor { Kind = 17, Position = new Vector2(500, 270), Radius = 23, Health = 1 };
        split.Enemies.Add(splitter);
        split.Shots.Add(new Shot { Position = splitter.Position, Friendly = true, Damage = 5, Radius = 4 });
        split.Update(0, Vector2.Zero, false);
        Check(!split.Enemies.Contains(splitter) && split.Enemies.Count(e => e.Kind == 18) == 3, "splitters burst into three darts");
        var bombing = new Simulation(0, 42) { Invulnerable = 100, Player = new Vector2(100, 120) };
        bombing.Enemies.Add(new Actor { Kind = 20, Position = new Vector2(600, 150), Radius = 26, Health = 100, Timer = 1, AttackCooldown = 0 });
        bool dropped = false, fragments = false;
        for (int i = 0; i < 60; i++)
        {
            bombing.Update(0.05f, Vector2.Zero, false);
            bombing.Enemies.RemoveAll(e => e.Kind != 20);
            dropped |= bombing.Shots.Any(s => s.Kind == ShotKind.Bomb);
            fragments |= bombing.Shots.Any(s => s.Kind == ShotKind.Shard);
        }
        Check(dropped && fragments && bombing.BombDetonations > 0, "bombers drop bombs that burst on the floor");
        var flak = new Simulation(0, 42) { Invulnerable = 100 };
        flak.Shots.Add(new Shot { Position = new Vector2(500, 270), Velocity = new Vector2(-50, 0), Kind = ShotKind.Flak, Radius = 8, Damage = 14 });
        for (int i = 0; i < 20; i++) flak.Update(0.05f, Vector2.Zero, false);
        Check(flak.BombDetonations == 1 && flak.Shots.Count(s => s.Kind == ShotKind.Shard) == 6, "flak shells burst into shrapnel");
        var lancing = new Simulation(0, 42) { Invulnerable = 100 };
        lancing.Enemies.Add(new Actor { Kind = 21, Position = new Vector2(700, 270), Radius = 15, Health = 100, Timer = 1, AttackCooldown = 0 });
        lancing.Update(0.05f, Vector2.Zero, false);
        Check(lancing.Shots.Any(s => s.Kind == ShotKind.Lance && s.Velocity.X < -400), "lancers fire a fast lance");
        var blocked = new Simulation(0, 42);
        blocked.Shots.Add(new Shot { Position = new Vector2(400, 300), Velocity = new Vector2(0, 300), Kind = ShotKind.Bolt, Radius = 6, Damage = 14 });
        for (int i = 0; i < 30; i++) blocked.Update(0.05f, Vector2.Zero, false);
        Check(blocked.Shots.All(s => s.Kind != ShotKind.Bolt || s.Position.Y <= Simulation.FloorBase + 3), "shots break on the floor");
    }

    private static void CheckFrontPod()
    {
        Check(Simulation.DroneOffset(2).X > 0, "the third drone sits ahead of the ship");
        var pod = new Simulation(0, 42) { Drones = 3 };
        pod.Update(0.01f, Vector2.Zero, false);
        Check(pod.HasPod && pod.Pod == PodState.Docked && pod.PodPosition == pod.Player + Simulation.PodDockOffset,
            "the front pod docks on the nose");
        pod.Update(0.01f, Vector2.Zero, true);
        Check(pod.Shots.Count(s => s.Friendly && Vector2.Distance(s.Position, pod.PodPosition) < 25) == 2,
            "a docked pod fires forward");
        pod.Shots.Clear();
        pod.Update(0.05f, Vector2.Zero, false, podLaunch: true);
        Check(pod.Pod == PodState.Launched && pod.PodLaunches == 1, "the pod launches forward");
        float farthest = 0;
        for (int i = 0; i < 40; i++)
        {
            pod.Update(0.05f, Vector2.Zero, false);
            farthest = Math.Max(farthest, pod.PodPosition.X - pod.Player.X);
        }
        Check(farthest > 200 && pod.Pod == PodState.Returning, "the pod flies out and turns back");
        pod.Shots.Clear();
        pod.Update(0.01f, Vector2.Zero, true);
        var podShots = pod.Shots.Where(s => s.Friendly && Vector2.Distance(s.Position, pod.PodPosition) < 25).ToList();
        Check(podShots.Count == 3 && podShots.Any(s => s.Velocity.Y < -400) && podShots.Any(s => s.Velocity.Y > 400) &&
            podShots.Any(s => s.Velocity.X > 400), "a detached pod fires forward, up and down");
        int steps = 0;
        while (pod.Pod != PodState.Docked && steps < 400)
        {
            pod.Update(0.05f, Vector2.Zero, false);
            steps++;
        }
        Check(pod.Pod == PodState.Docked && steps > 10, "the pod drifts back slowly and docks again");
        var recall = new Simulation(0, 42) { Drones = 3 };
        recall.Update(0.05f, Vector2.Zero, false, podLaunch: true);
        for (int i = 0; i < 16; i++) recall.Update(0.05f, Vector2.Zero, false);
        recall.Update(0.05f, Vector2.Zero, false, podLaunch: true);
        int recallSteps = 0;
        while (recall.Pod != PodState.Docked && recallSteps < 400)
        {
            recall.Update(0.05f, Vector2.Zero, false);
            recallSteps++;
        }
        Check(recallSteps < steps, "a second press calls the pod back faster");

        var guard = new Simulation(0, 42) { Drones = 3 };
        guard.Update(0.01f, Vector2.Zero, false);
        guard.Shots.Add(new Shot { Position = guard.PodPosition + new Vector2(30, 0), Velocity = new Vector2(-300, 0), Radius = 6, Damage = 14 });
        for (int i = 0; i < 5; i++) guard.Update(0.05f, Vector2.Zero, false);
        Check(guard.Health == 100 && guard.Shots.All(s => s.Friendly), "the pod absorbs hostile fire");
        var ram = new Simulation(0, 42) { Drones = 3 };
        ram.Update(0.01f, Vector2.Zero, false);
        var foe = new Actor { Kind = 0, Position = ram.PodPosition, Radius = 15, Health = 5 };
        ram.Enemies.Add(foe);
        for (int i = 0; i < 10; i++) ram.Update(0.05f, Vector2.Zero, false);
        Check(!ram.Enemies.Contains(foe) && ram.Kills == 1, "the pod destroys enemies it touches");
        var sides = new Simulation(0, 42) { Drones = 2 };
        sides.Update(0.01f, Vector2.Zero, false);
        Check(!sides.HasPod, "two drones fly as side drones without a pod");
    }

    // Open Terrormetry: a multi-part colossus with six attacks of its own
    private static void CheckTerrormetry(Simulation watched, HashSet<int> attacks)
    {
        Check(attacks.Count == Simulation.TerrorAttackCount, "Open Terrormetry uses all six of its own attacks");
        int finale = Levels.FinaleIndex;
        var sim = BossTestSimulation(finale, 100);
        sim.Update(0, Vector2.Zero, false);
        TerrorPose rest = sim.GetTerrorPose();
        Check(Vector2.Distance(rest.ToScreen(TerrorRig.ClawTop, new Vector2(422, 300)),
            rest.ToScreen(TerrorRig.ClawBottom, new Vector2(90, 300))) > 300, "Open Terrormetry is a colossus");
        Check(sim.BossGunPosition(-1) == sim.TerrorClawTip(-1) && sim.BossGunPosition(1) == sim.TerrorClawTip(1),
            "Open Terrormetry fires replayed attacks from its claw tips");
        // Claws, head and tail move on their own
        float minOpen = 1, maxOpen = -1, minSway = 1, maxSway = -1, minNod = 1, maxNod = -1;
        for (int i = 0; i <= 80; i++)
        {
            sim.Boss!.Timer = i * 0.1f;
            TerrorPose pose = sim.GetTerrorPose();
            minOpen = Math.Min(minOpen, pose.ClawOpen); maxOpen = Math.Max(maxOpen, pose.ClawOpen);
            minSway = Math.Min(minSway, pose.Local[TerrorRig.Tail]); maxSway = Math.Max(maxSway, pose.Local[TerrorRig.Tail]);
            minNod = Math.Min(minNod, pose.Local[TerrorRig.ClawBottomTip]); maxNod = Math.Max(maxNod, pose.Local[TerrorRig.ClawBottomTip]);
        }
        Check(maxOpen - minOpen > 0.05f && maxSway - minSway > 0.15f && maxNod - minNod > 0.04f,
            "Open Terrormetry's claws, claw tips and tail move independently");
        sim.Player = new Vector2(150, 120);
        float nodUp = sim.GetTerrorPose().Local[TerrorRig.Head];
        sim.Player = new Vector2(150, 460);
        Check(sim.GetTerrorPose().Local[TerrorRig.Head] < nodUp, "Open Terrormetry's head turns toward the player");
        // The claws gape while charging the snap and slam shut when it fires
        var snap = BossTestSimulation(finale, 100);
        float gape = 0, shut = 1;
        for (int i = 0; i < 400 && (gape == 0 || shut == 1); i++)
        {
            snap.Update(0.02f, Vector2.Zero, false);
            if (snap.TerrorAttack != 0) continue;
            if (snap.BossCharge > 0.9f) gape = Math.Max(gape, snap.GetTerrorPose().ClawOpen);
            if (gape > 0 && snap.BossCharge == 0) shut = Math.Min(shut, snap.GetTerrorPose().ClawOpen);
        }
        Check(gape > 0.2f && shut < 0, "Open Terrormetry's claws gape while charging and snap shut when firing");
        // Turret storm: bolts leave from the turrets, which flash as they fire
        var storm = BossTestSimulation(finale, 100);
        bool fromTurret = false;
        for (int i = 0; i < 800 && !fromTurret; i++)
        {
            int volleys = storm.BossVolleys;
            storm.Update(0.02f, Vector2.Zero, false);
            if (storm.TerrorAttack != 1 || storm.BossVolleys == volleys) continue;
            for (int t = 0; t < TerrorRig.Turrets.Length; t++)
                if (storm.TurretFlash(t) > 0 && storm.Shots.Any(s => !s.Friendly && s.Kind == ShotKind.Bolt &&
                    Vector2.Distance(s.Position, storm.TerrorTurret(t)) < 8))
                    fromTurret = true;
        }
        Check(fromTurret, "Open Terrormetry's turrets fire on their own");
        // The moving claws are part of the hit box, both for your shots and for contact
        var clawHit = BossTestSimulation(finale, 100);
        while (clawHit.BossVolleys == 0) clawHit.Update(0.05f, Vector2.Zero, false);
        clawHit.Shots.Clear();
        clawHit.Update(0, Vector2.Zero, false);
        float health = clawHit.Boss!.Health;
        clawHit.Shots.Add(new Shot { Position = clawHit.GetTerrorPose().ToScreen(TerrorRig.ClawTopTip, new Vector2(392, 105)), Friendly = true, Radius = 4, Damage = 5 });
        clawHit.Update(0, Vector2.Zero, false);
        Check(clawHit.Boss.Health == health - 5, "shots damage Open Terrormetry's claws");
        var clawContact = BossTestSimulation(finale, 100);
        clawContact.Update(0, Vector2.Zero, false);
        clawContact.Player = clawContact.GetTerrorPose().ToScreen(TerrorRig.ClawBottomTip, new Vector2(120, 105));
        clawContact.Invulnerable = 0;
        clawContact.Update(0, Vector2.Zero, false);
        Check(clawContact.Health < 100, "Open Terrormetry's claws hurt on contact");
        // Head strike: the head shoots out on its neck toward a nearby player, bites and comes back
        var strike = BossTestSimulation(finale, 100);
        strike.Player = new Vector2(380, 200);
        float longest = 0, after = 0;
        bool bitten = false;
        for (int i = 0; i < 2000 && after == 0; i++)
        {
            strike.Invulnerable = 0;
            strike.Health = 100;
            strike.Update(0.02f, Vector2.Zero, false);
            if (strike.TerrorAttack == 6) longest = Math.Max(longest, strike.GetTerrorPose().Extension);
            bitten |= strike.TerrorAttack == 6 && strike.Health < 100;
            if (longest > 0 && strike.TerrorAttack != 6) after = strike.GetTerrorPose().Extension + 0.001f;
        }
        Check(longest > 150, "Open Terrormetry's head extends on its neck to strike");
        Check(bitten, "Open Terrormetry's head strike hurts");
        Check(after < 30, "Open Terrormetry's head retracts after a strike");
        Check(watched.BossVolleys > 40, "Open Terrormetry keeps up a relentless barrage");
    }

    private static Simulation BossTestSimulation(int level, float health) => new(level, 42)
    {
        Phase = Phase.Boss,
        BossMaxHealth = 100,
        Boss = new Actor { Position = new Vector2(790, 270), Radius = 130, Health = health },
        Invulnerable = 100
    };

    private static void CheckAudio()
    {
        var themeHashes = new HashSet<string>();
        for (int level = 0; level < Levels.All.Length + 1; level++)
        {
            bool boss = level == Levels.All.Length;
            byte[] pcm = TrackerAudio.Music(boss ? 0 : level, boss);
            Check(pcm.Length > TrackerAudio.SampleRate * 4 * 10 && pcm.Length % 4 == 0, "stereo music duration");
            Check(pcm[0] == 0 && pcm[1] == 0 && pcm[^2] == 0 && pcm[^1] == 0, "music loop fades");
            long energy = 0, stereoDifference = 0;
            for (int i = 0; i < pcm.Length; i += 40)
            {
                short left = BitConverter.ToInt16(pcm, i);
                short right = BitConverter.ToInt16(pcm, i + 2);
                energy += Math.Abs((int)left) + Math.Abs((int)right);
                stereoDifference += Math.Abs((int)left - right);
            }
            Check(energy > pcm.Length / 4 && stereoDifference > pcm.Length / 40, "music is audible and stereo");
            Check(themeHashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pcm))), "mission themes are distinct");
        }
        foreach (ArcadeEffect effect in Enum.GetValues<ArcadeEffect>())
        {
            byte[] pcm = TrackerAudio.Effect(effect);
            Check(pcm.Length > 0 && pcm.Length % 4 == 0 && pcm.Any(b => b != 0), $"{effect} sound");
        }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("Self-test failed: " + name);
    }
}
