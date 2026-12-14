using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// Open Terrormetry, the final boss: a crimson mothership cut into claws, head, body and tail that move
// on their own, with nineteen turrets that each track the player and a glaring eye on the nose
internal sealed class TerrorSprite : IDisposable
{
    private static readonly Color Blood = new(255, 52, 64);
    private static readonly Color Ember = new(255, 150, 80);
    private readonly Texture2D hull, lights, turret;

    public TerrorSprite(GraphicsDevice device)
    {
        hull = Load(device, "terrormetry-hull.png");
        lights = Load(device, "terrormetry-lights.png");
        turret = Load(device, "terrormetry-turret.png");
    }

    private static Texture2D Load(GraphicsDevice device, string file)
    {
        using FileStream stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Content", "Bosses", file));
        Texture2D texture = Texture2D.FromStream(device, stream);
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        for (int p = 0; p < pixels.Length; p++)
            pixels[p] = Color.FromNonPremultiplied(pixels[p].R, pixels[p].G, pixels[p].B, pixels[p].A);
        texture.SetData(pixels);
        return texture;
    }

    public void Draw(SpriteBatch batch, PixelArt art, Simulation sim, float time, BossLook look)
    {
        TerrorPose pose = sim.GetTerrorPose();
        float breakup = look.Breakup;
        bool fighting = sim.Phase == Phase.Boss;

        DrawEngines(art, pose, time, look);
        DrawHull(batch, hull, pose, Color.Black * 0.4f, 1, breakup, new Vector2(16, 20));
        // A blood-red aura swells while an attack charges
        if (look.Charge > 0)
            DrawHull(batch, hull, pose, PixelArt.Additive(look.Enraged ? Blood : look.Glow, 0.3f + look.Charge * 0.55f),
                1.03f + look.Charge * 0.03f, breakup, Vector2.Zero);
        DrawHull(batch, hull, pose, Color.White, 1, breakup, Vector2.Zero);
        // Running lights pulse in a wave down the hull, burning red once enraged
        float pulse = 0.55f + 0.45f * MathF.Sin(time * (look.Enraged ? 9 : 4));
        DrawHull(batch, lights, pose, PixelArt.Additive(look.Enraged ? Blood : new Color(120, 210, 255), 0.5f + pulse * 0.5f),
            1, breakup, Vector2.Zero);
        if (look.Flash > 0)
            DrawHull(batch, hull, pose, PixelArt.Additive(Color.White, Math.Min(0.4f, look.Flash * 3)), 1, breakup, Vector2.Zero);
        if (breakup <= 0) DrawTurrets(batch, art, sim, look);
        if (look.Enraged) DrawDamage(art, pose, time, look.Critical);
        DrawEye(art, sim, time, look, fighting);
        if (fighting) DrawTelegraphs(art, sim, look);
    }

    private static void DrawHull(SpriteBatch batch, Texture2D texture, in TerrorPose pose, Color tint, float scale,
        float breakup, Vector2 shift)
    {
        for (int part = 0; part < TerrorRig.PartCount; part++)
        {
            Rectangle source = TerrorRig.Sources[part];
            Vector2 pivot = TerrorRig.Pivots[part];
            Vector2 position = TerrorRig.PivotOnScreen(pose, part) + shift;
            float angle = TerrorRig.BaseRotation(pose) + TerrorRig.Angle(pose, part);
            if (breakup > 0)
            {
                // Destroyed, the parts tear away from the core and spin apart
                Vector2 away = position - pose.Center;
                if (away.LengthSquared() < 1) away = new Vector2(1, 0);
                away.Normalize();
                if (part == TerrorRig.ClawTop) away = new Vector2(away.X * 0.3f, -1);
                if (part == TerrorRig.ClawBottom) away = new Vector2(away.X * 0.3f, 1);
                position += away * breakup * 70;
                angle += (part - 2) * 0.22f * breakup;
            }
            batch.Draw(texture, position, source, tint, angle, pivot - new Vector2(source.X, source.Y),
                TerrorRig.Scale * scale, SpriteEffects.None, 0);
        }
    }

    // Each turret swings toward the player, kicks back when it fires and flashes at the muzzle
    private void DrawTurrets(SpriteBatch batch, PixelArt art, Simulation sim, BossLook look)
    {
        var origin = new Vector2(turret.Width / 2f, turret.Height / 2f);
        for (int i = 0; i < TerrorRig.Turrets.Length; i++)
        {
            Vector2 at = sim.TerrorTurret(i);
            Vector2 toPlayer = sim.Player - at;
            float aim = MathF.Atan2(toPlayer.Y, toPlayer.X);
            var heading = new Vector2(MathF.Cos(aim), MathF.Sin(aim));
            float flash = sim.TurretFlash(i);
            Vector2 drawn = at - heading * (flash * 22);
            // The turret artwork points its barrel to the left
            batch.Draw(turret, drawn, null, look.Flash > 0 ? Color.Lerp(Color.White, Blood, 0.3f) : Color.White,
                aim - MathF.PI, origin, 1.15f, SpriteEffects.None, 0);
            if (flash > 0)
            {
                Vector2 muzzle = drawn + heading * 11;
                art.Glow(muzzle, 9 + flash * 40, PixelArt.Additive(Ember, 0.9f));
                art.Glow(muzzle, 3 + flash * 14, PixelArt.Additive(Color.White, 1f));
            }
        }
    }

    // The scanning eye glares red and swells while the beam or spiral charges
    private static void DrawEye(PixelArt art, Simulation sim, float time, BossLook look, bool fighting)
    {
        Vector2 eye = sim.TerrorEye;
        float pulse = 0.6f + 0.4f * MathF.Sin(time * 6);
        float charge = fighting && sim.TerrorAttack is 2 or 3 ? look.Charge : 0;
        art.Glow(eye, 26 + pulse * 8 + charge * 34, PixelArt.Additive(Blood, 0.55f + charge * 0.35f));
        art.Sphere(eye, 9, new Color(40, 16, 22), 0.7f);
        art.Sphere(eye, 5 + pulse * 2 + charge * 3, Color.Lerp(Blood, Color.White, 0.2f + charge * 0.5f), 1.3f);
        // The slit pupil tracks your ship
        Vector2 look2 = sim.Player - eye;
        if (look2.LengthSquared() > 1) look2.Normalize();
        art.Glow(eye + look2 * 3, 3, PixelArt.Additive(Color.White, 1f));
    }

    private static void DrawTelegraphs(PixelArt art, Simulation sim, BossLook look)
    {
        float charge = look.Charge;
        Color glow = look.Enraged ? Blood : look.Glow;
        if (charge > 0)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 tip = sim.TerrorClawTip(side);
                art.Glow(tip, 10 + charge * 28, PixelArt.Additive(glow, 0.3f + charge * 0.5f));
                art.Glow(tip, 3 + charge * 7, PixelArt.Additive(Color.White, 0.5f + charge * 0.5f));
            }
        // The trace beam shows its sweep as a faint scan line before it fires
        if (charge > 0 && sim.TerrorAttack == 2)
        {
            Vector2 eye = sim.TerrorEye;
            for (int i = -1; i <= 1; i += 2)
            {
                float angle = MathF.PI + i * 0.6f * charge;
                art.Line(eye, eye + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 700, 2, Blood * (0.25f + charge * 0.35f));
            }
        }
        if (sim.BossMuzzleFlash > 0)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 tip = sim.TerrorClawTip(side);
                art.Glow(tip, 26, 15, PixelArt.Additive(glow, 0.9f));
                art.Glow(tip, 11, 7, PixelArt.Additive(Color.White, 1f));
            }
    }

    // Plasma pours from the three engines; enraged, they roar longer
    private static void DrawEngines(PixelArt art, in TerrorPose pose, float time, BossLook look)
    {
        for (int i = 0; i < TerrorRig.Engines.Length; i++)
        {
            Vector2 nozzle = TerrorRig.ToScreen(pose, TerrorRig.Tail, TerrorRig.Engines[i]);
            Vector2 back = TerrorRig.Rotate(new Vector2(0, 1), TerrorRig.BaseRotation(pose) + pose.TailSway);
            float flicker = 0.8f + 0.2f * MathF.Sin(time * 27 + i * 2.1f);
            float length = (i == 1 ? 62 : 46) * flicker * (look.Enraged ? 1.4f : 1);
            art.GlowLine(nozzle, nozzle + back * length, 14, PixelArt.Additive(new Color(255, 80, 70), 0.75f));
            art.GlowLine(nozzle, nozzle + back * (length * 0.5f), 6, PixelArt.Additive(new Color(255, 225, 200), 0.95f));
        }
    }

    // Battle damage: fires and smoke break out along the hull
    private static void DrawDamage(PixelArt art, in TerrorPose pose, float time, bool critical)
    {
        Vector2[] spots = [new(240, 120), new(275, 210), new(236, 300), new(290, 360), new(150, 250), new(362, 330), new(256, 440)];
        int[] parts = [TerrorRig.Head, TerrorRig.Body, TerrorRig.Body, TerrorRig.Body, TerrorRig.ClawBottom, TerrorRig.ClawTop, TerrorRig.Tail];
        int count = critical ? spots.Length : 3;
        for (int i = 0; i < count; i++)
        {
            Vector2 at = TerrorRig.ToScreen(pose, parts[i], spots[i]);
            float flicker = 0.6f + 0.4f * MathF.Sin(time * 19 + i * 2.7f);
            float rise = (time * 30 + i * 23) % 60;
            art.Glow(at + new Vector2(rise * 0.6f, -rise), 16 + rise * 0.4f, Color.Black * (0.4f * (1 - rise / 60)));
            art.Glow(at, 22 * flicker, PixelArt.Additive(new Color(255, 110, 50), 0.85f));
            art.Glow(at, 7 * flicker, PixelArt.Additive(new Color(255, 230, 170), 1f));
        }
    }

    public void Dispose()
    {
        hull.Dispose();
        lights.Dispose();
        turret.Dispose();
    }
}
