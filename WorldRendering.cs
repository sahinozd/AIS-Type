using Microsoft.Xna.Framework;

namespace AisType;

// In-flight rendering in the 32-bit console style: lit terrain and pipes, glass
// capsule pickups, glowing projectiles, soft sparks, escorts and the boss's limbs
internal sealed partial class AisGame
{
    private static readonly Color HostileRed = new(255, 100, 128);
    private static readonly Color Ember = new(255, 172, 85);

    private void DrawTerrain()
    {
        Level level = simulation.Level;
        Color metal = Color.Lerp(new Color(86, 96, 116), level.Haze, 0.3f);
        Color deep = Color.Lerp(new Color(8, 12, 24), level.Sky, 0.22f);
        Color lit = PixelArt.Shade(metal, 1.25f);
        Color pipeColor = Color.Lerp(new Color(150, 156, 170), level.Accent, 0.18f);
        const int step = 4;
        const float band = 70;
        // A thin service rail always runs under the HUD
        art.Plate(0, 51, 960, 6, PixelArt.Shade(metal, 0.8f), 1);
        float previousTop = simulation.CeilingAt(0), previousBottom = simulation.FloorAt(0);
        for (int x = 0; x < 960; x += step)
        {
            float cx = x + step / 2f;
            float top = simulation.CeilingAt(cx), bottom = simulation.FloorAt(cx);
            float pipe = simulation.PipeAt(cx);
            if (top > 57)
            {
                art.Fill(x, 51, step, top - 51, deep);
                float h = Math.Min(band, top - 51);
                art.Gradient(x, top - h, step, h, Color.Lerp(PixelArt.Shade(metal, 0.7f), deep, h / band), PixelArt.Shade(metal, 0.7f));
                art.Line(new Vector2(x, previousTop), new Vector2(x + step, top), 2, PixelArt.Shade(metal, 1.5f));
            }
            art.Fill(x, bottom, step, 540 - bottom, deep);
            float depth = Math.Min(band, 540 - bottom);
            art.Gradient(x, bottom, step, depth, lit, Color.Lerp(lit, deep, depth / band));
            art.Line(new Vector2(x, previousBottom), new Vector2(x + step, bottom), 2, Color.Lerp(lit, Color.White, 0.45f));
            if (pipe > 0.02f)
            {
                // Pipe sections are lined with heavy conduits that follow the walls
                Color conduit = pipeColor * Math.Min(1, pipe * 1.6f);
                art.TubeStrip(x, bottom + 3, step, 15, conduit);
                art.TubeStrip(x, bottom + 20, step, 9, PixelArt.Shade(conduit, 0.8f));
                art.TubeStrip(x, top - 18, step, 15, conduit);
                art.TubeStrip(x, top - 29, step, 9, PixelArt.Shade(conduit, 0.8f));
            }
            previousTop = top;
            previousBottom = bottom;
        }
        // A glossy sheen and a faint accent glow along the floor edge
        for (int x = 0; x < 960; x += 24)
        {
            float a = simulation.FloorAt(x), b = simulation.FloorAt(x + 24);
            art.GlowLine(new Vector2(x, a + 1), new Vector2(x + 24, b + 1), 4, PixelArt.Additive(level.Accent, 0.22f));
            float c = simulation.CeilingAt(x), d = simulation.CeilingAt(x + 24);
            if (c > 60 || d > 60)
                art.GlowLine(new Vector2(x, c - 1), new Vector2(x + 24, d - 1), 4, PixelArt.Additive(level.Accent, 0.16f));
        }
        float scroll = simulation.Scroll;
        // Panel seams and rivets are laid out along the flown distance, so they scroll with the walls
        for (float s = MathF.Floor(scroll / 48) * 48; s < scroll + 1000; s += 48)
        {
            float x = s - scroll;
            if (x < -4 || x > 964) continue;
            float bottom = simulation.FloorAt(x), top = simulation.CeilingAt(x);
            art.Box(x, bottom + 6, 1, 540 - bottom - 6, Color.Black * 0.35f);
            art.Box(x + 1, bottom + 6, 1, 540 - bottom - 6, Color.White * 0.06f);
            art.Rivet(x + 6, bottom + 9, metal);
            if (top > 64)
            {
                art.Box(x, 51, 1, top - 57, Color.Black * 0.35f);
                art.Rivet(x + 6, top - 9, metal);
            }
            int index = (int)(s / 48);
            if (index % 5 == 0)
            {
                bool on = ((int)(clock * 2) + index) % 3 != 0;
                art.Box(x + 16, bottom + 14, 10, 4, PixelArt.Shade(metal, 0.5f));
                if (on) art.Glow(new Vector2(x + 21, bottom + 16), 10, PixelArt.Additive(level.Accent, 0.7f));
            }
            if (index % 4 == 0 && simulation.PipeAt(x) > 0.3f)
            {
                // Clamp rings bind the conduits together
                art.Plate(x - 5, bottom, 11, 32, PixelArt.Shade(metal, 1.15f), 2);
                art.Plate(x - 5, top - 32, 11, 32, PixelArt.Shade(metal, 1.15f), 2);
            }
        }
    }

    private void DrawPickup(Pickup pickup)
    {
        var p = new Vector2(pickup.Position.X, pickup.Position.Y + MathF.Sin(clock * 4) * 3);
        Color tone = pickup.Kind switch
        {
            PickupKind.Repair or PickupKind.Energy => new Color(110, 255, 160),
            PickupKind.Drone => new Color(110, 220, 255),
            PickupKind.Weapon => new Color(200, 120, 255),
            PickupKind.Shield => new Color(96, 170, 255),
            _ => Gold
        };
        art.Glow(p, 32, PixelArt.Additive(tone, 0.4f + 0.15f * MathF.Sin(clock * 5)));
        art.Sphere(p, 17, Color.Lerp(new Color(14, 22, 40), tone, 0.3f), 0.6f);
        DrawPickupIcon(pickup.Kind, p.X, p.Y);
        // A glass highlight and two orbiting sparks sell the capsule
        art.Glow(p + new Vector2(-6, -7), 6, 4, PixelArt.Additive(Color.White, 0.5f));
        for (int i = 0; i < 2; i++)
        {
            float a = clock * 3 + i * MathF.PI;
            art.Glow(p + new Vector2(MathF.Cos(a) * 21, MathF.Sin(a) * 8), 4, PixelArt.Additive(tone, 1f));
        }
    }

    private void DrawFriendlyShot(Shot shot)
    {
        Color accent = simulation.Level.Accent;
        Vector2 p = shot.Position;
        if (shot.Kind == ShotKind.Homing)
        {
            DrawMissile(shot, accent);
            return;
        }
        if (shot.Kind == ShotKind.Wave)
        {
            // Counter-air lasers: the dual beams braid in red and blue
            DrawSineLaser(shot, shot.WavePhase > 1 ? new Color(255, 84, 96) : new Color(96, 180, 255));
            return;
        }
        if (shot.Radius > 8)
        {
            art.Glow(p, shot.Radius * 3.2f, PixelArt.Additive(accent, 0.75f));
            art.Sphere(p, shot.Radius, Color.Lerp(accent, Color.White, 0.45f), 1.2f);
            art.Glow(p, shot.Radius * 0.7f, PixelArt.Additive(Color.White, 1f));
            return;
        }
        Vector2 dir = shot.Velocity.LengthSquared() > 1 ? Vector2.Normalize(shot.Velocity) : Vector2.UnitX;
        float tail = shot.Radius > 5 ? 30 : 22;
        art.GlowLine(p - dir * tail, p + dir * 6, 6, PixelArt.Additive(accent, 0.95f));
        art.GlowLine(p - dir * (tail * 0.55f), p + dir * 5, 2.2f, PixelArt.Additive(Color.White, 1f));
    }

    private void DrawHostileShot(Shot shot)
    {
        Vector2 p = shot.Position;
        switch (shot.Kind)
        {
            case ShotKind.Mine:
                bool armed = shot.Age > 0.95f && (int)(clock * 14) % 2 == 0;
                Color mine = armed ? White : new Color(255, 147, 80);
                art.Glow(p, 24, PixelArt.Additive(mine, 0.35f));
                for (int i = 0; i < 4; i++)
                {
                    float a = shot.Age * 3 + i * MathHelper.PiOver2;
                    art.Tube(p, p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 15, 4, new Color(150, 120, 110));
                }
                art.Sphere(p, 11, new Color(120, 70, 70));
                art.Glow(p, 5, PixelArt.Additive(mine, 1f));
                break;
            case ShotKind.Homing:
                DrawMissile(shot, HostileRed);
                break;
            case ShotKind.Wave:
                DrawSineLaser(shot, simulation.Level.Accent);
                break;
            case ShotKind.Shard:
                float spin = shot.Age * 14;
                Vector2 d = new(MathF.Cos(spin) * 5, MathF.Sin(spin) * 5);
                art.Glow(p, 12, PixelArt.Additive(Ember, 0.55f));
                art.Line(p - d, p + d, 6, Ember);
                art.Glow(p, 3, PixelArt.Additive(Color.White, 0.9f));
                break;
            case ShotKind.Flak:
                float fuse = Math.Clamp(shot.Age / 0.9f, 0, 1);
                bool blink = (int)(clock * (8 + fuse * 22)) % 2 == 0;
                art.Glow(p, 16 + fuse * 8, PixelArt.Additive(Ember, 0.3f + fuse * 0.3f));
                art.Sphere(p, 8, new Color(170, 110, 70));
                if (blink) art.Glow(p, 4, PixelArt.Additive(Color.White, 1f));
                break;
            case ShotKind.Bomb:
                art.Tube(p, p - new Vector2(shot.Velocity.X, shot.Velocity.Y) * 0.04f, 7, new Color(120, 126, 140));
                art.Sphere(p, 7, new Color(110, 112, 128));
                art.Glow(p, (int)(clock * 10) % 2 == 0 ? 7 : 4, PixelArt.Additive(HostileRed, 0.9f));
                break;
            case ShotKind.Lance:
                Vector2 dir = shot.Velocity.LengthSquared() > 1 ? Vector2.Normalize(shot.Velocity) : -Vector2.UnitX;
                art.GlowLine(p - dir * 90, p + dir * 6, 11, PixelArt.Additive(HostileRed, 0.75f));
                art.GlowLine(p - dir * 75, p + dir * 4, 3, PixelArt.Additive(Color.White, 1f));
                break;
            default:
                art.Glow(p, 13, PixelArt.Additive(HostileRed, 0.55f));
                art.Sphere(p, 5.5f, HostileRed, 1.2f);
                art.Glow(p, 2.5f, PixelArt.Additive(new Color(255, 236, 190), 1f));
                break;
        }
    }

    private void DrawEscorts()
    {
        Color accent = simulation.Level.Accent;
        for (int i = 0; i < Math.Min(simulation.Drones, 2); i++)
            art.SideDrone(simulation.Player + Simulation.DroneOffset(i), clock, accent);
        if (simulation.HasPod)
            art.FrontPod(simulation.PodPosition, clock, accent, simulation.Pod != PodState.Docked);
    }

    private void DrawShieldBubble()
    {
        Vector2 p = simulation.Player;
        Color accent = simulation.Level.Accent;
        float strength = Math.Clamp(simulation.Shield / 50f, 0.3f, 1);
        art.Glow(p, 54, 38, PixelArt.Additive(accent, 0.16f * strength));
        for (int i = 0; i < 18; i++)
        {
            float a = clock * 1.4f + i * MathHelper.TwoPi / 18;
            float shimmer = 0.5f + 0.5f * MathF.Sin(clock * 6 + i * 1.7f);
            art.Glow(p + new Vector2(MathF.Cos(a) * 46, MathF.Sin(a) * 32), 4, PixelArt.Additive(accent, (0.25f + shimmer * 0.35f) * strength));
        }
    }

    private void DrawParticles()
    {
        foreach (Particle particle in simulation.Particles)
        {
            float fade = Math.Clamp(particle.Life / particle.MaxLife, 0, 1);
            float size = particle.Size;
            Vector2 p = particle.Position;
            // Pixel sparks: a translucent square halo around a hot square core
            art.Box(p.X - size * 1.5f, p.Y - size * 1.5f, size * 3, size * 3, particle.Color * (fade * 0.3f));
            art.Box(p.X - size / 2, p.Y - size / 2, size, size, particle.Color * fade);
            art.Box(p.X - size / 4, p.Y - size / 4, Math.Max(1, size / 2), Math.Max(1, size / 2), Color.White * (fade * 0.8f));
        }
    }

    // Mechanical limbs carry the boss's guns and energy fins: they move with the pose the
    // simulation uses for hits and muzzles, so what is seen is what collides
    private Color BossGlow => simulation.BossEnraged ? new Color(255, 105, 104) : simulation.Level.Accent;
    private Color BossArmMetal => Color.Lerp(new Color(112, 118, 138), bosses.Palette(levelIndex), 0.6f);

    // Limbs are drawn behind the hull artwork, so only the parts that reach out are seen
    private void DrawBossLimbs()
    {
        Actor boss = simulation.Boss!;
        Color glow = BossGlow, metal = BossArmMetal;
        for (int side = -1; side <= 1; side += 2)
        {
            BossArmPose arm = simulation.GetBossArmPose(side);
            float fin = 0.45f + 0.2f * MathF.Sin(boss.Timer * 5 + side);
            // Energy fin: a glowing blade from the elbow to the wing tip
            Vector2 along = arm.WingTip - arm.Elbow;
            Vector2 across = along.LengthSquared() > 1 ? Vector2.Normalize(new Vector2(-along.Y, along.X)) * 9 : Vector2.Zero;
            art.GlowLine(arm.Elbow, arm.WingTip, 26, PixelArt.Additive(glow, fin * 0.6f));
            art.Tube(arm.Elbow + across, arm.WingTip, 7, PixelArt.Shade(metal, 1.05f));
            art.Tube(arm.Elbow - across, arm.WingTip, 5, PixelArt.Shade(metal, 0.8f));
            art.GlowLine(arm.Elbow, arm.WingTip, 3, PixelArt.Additive(Color.Lerp(glow, Color.White, 0.5f), fin + 0.3f));
            art.Glow(arm.WingTip, 10, PixelArt.Additive(glow, 1f));
            // Armored upper arm with a bright hydraulic piston, and a heavy forearm
            art.Tube(arm.Shoulder, arm.Elbow, 24, PixelArt.Shade(metal, 0.75f));
            art.Tube(arm.Shoulder, arm.Elbow, 9, PixelArt.Shade(metal, 1.35f));
            art.Tube(arm.Elbow, arm.Gun, 18, PixelArt.Shade(metal, 0.9f));
            for (int band = 1; band <= 2; band++)
            {
                Vector2 at = Vector2.Lerp(arm.Elbow, arm.Gun, band / 3f);
                art.Glow(at, 5, PixelArt.Additive(glow, 0.7f));
            }
            art.Sphere(arm.Elbow, 15, PixelArt.Shade(metal, 1.05f));
            art.Glow(arm.Elbow, 5, PixelArt.Additive(glow, 0.8f));
        }
    }

    // Gun pods ride on top of the artwork and kick back when they fire
    private void DrawBossGuns()
    {
        Color glow = BossGlow, metal = BossArmMetal;
        float recoil = simulation.BossMuzzleFlash > 0 ? simulation.BossMuzzleFlash / 0.12f * 7 : 0;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 gun = simulation.GetBossArmPose(side).Gun + new Vector2(recoil, 0);
            art.Tube(gun + new Vector2(0, -5), gun + new Vector2(-30, -5), 7, new Color(84, 92, 110));
            art.Tube(gun + new Vector2(0, 5), gun + new Vector2(-30, 5), 7, new Color(84, 92, 110));
            art.Tube(gun + new Vector2(-22, 0), gun + new Vector2(-33, 0), 22, new Color(62, 68, 84));
            art.Sphere(gun, 19, 15, Color.Lerp(metal, glow, 0.15f));
            art.Glow(gun + new Vector2(5, -3), 5, PixelArt.Additive(glow, 1f));
        }
    }
}
