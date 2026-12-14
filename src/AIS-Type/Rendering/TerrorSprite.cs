using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// Open Terrormetry, the final boss: a crimson mothership built as a twelve-bone skeleton. The claws open,
// grasp and flex on hydraulic pistons, the spine ripples, the head shoots out on a neck of vertebrae with
// snapping jaws, and nineteen turrets ride the moving spine while tracking the player.
internal sealed class TerrorSprite : IDisposable
{
    private static readonly Color Blood = new(255, 52, 64);
    private static readonly Color Ember = new(255, 150, 80);
    private static readonly Color PistonDark = new(58, 50, 46);
    private static readonly Color PistonLight = new(168, 156, 136);
    // A slice of spine plating, repeated as the neck's vertebrae
    private static readonly Rectangle Vertebra = new(226, 160, 60, 22);
    private readonly Texture2D hull, lights, turret;

    public TerrorSprite(GraphicsDevice device)
    {
        hull = Load(device, "boss-terrormetry-hull.png");
        lights = Load(device, "boss-terrormetry-lights.png");
        turret = Load(device, "boss-terrormetry-turret.png");
    }

    internal static Texture2D Load(GraphicsDevice device, string file, string folder = "Bosses")
    {
        using FileStream stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Content", folder, file));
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
        Color lightTint = PixelArt.Additive(look.Enraged ? Blood : new Color(120, 210, 255),
            0.5f + 0.5f * (0.55f + 0.45f * MathF.Sin(time * (look.Enraged ? 9 : 4))));
        Color flashTint = PixelArt.Additive(Color.White, Math.Min(0.4f, look.Flash * 3));
        var shadow = new Vector2(16, 20);

        DrawEngines(art, pose, time, look);
        // Shadow, then the body back to front
        DrawBones(batch, hull, pose, TerrorRig.DrawOrder, Color.Black * 0.4f, 1, breakup, shadow);
        DrawBones(batch, hull, pose, TerrorRig.HeadDrawOrder, Color.Black * 0.4f, 1, breakup, shadow);
        if (look.Charge > 0)
            DrawBones(batch, hull, pose, TerrorRig.DrawOrder, PixelArt.Additive(look.Enraged ? Blood : look.Glow,
                0.3f + look.Charge * 0.5f), 1.03f + look.Charge * 0.03f, breakup, Vector2.Zero);
        if (breakup <= 0) DrawPistons(art, pose);
        DrawBones(batch, hull, pose, TerrorRig.DrawOrder, Color.White, 1, breakup, Vector2.Zero);
        DrawBones(batch, lights, pose, TerrorRig.DrawOrder, lightTint, 1, breakup, Vector2.Zero);
        if (look.Flash > 0) DrawBones(batch, hull, pose, TerrorRig.DrawOrder, flashTint, 1, breakup, Vector2.Zero);
        if (breakup <= 0) DrawTurrets(batch, art, sim);
        if (look.Enraged) DrawDamage(art, pose, time, look.Critical);
        if (breakup <= 0 && pose.Extension > 4) DrawNeck(batch, art, pose, time);
        // The head goes on top: the glowing maw shows between the jaws as they open
        if (breakup <= 0) DrawMaw(art, pose);
        DrawBones(batch, hull, pose, TerrorRig.HeadDrawOrder, Color.White, 1, breakup, Vector2.Zero);
        DrawBones(batch, lights, pose, TerrorRig.HeadDrawOrder, lightTint, 1, breakup, Vector2.Zero);
        if (look.Flash > 0) DrawBones(batch, hull, pose, TerrorRig.HeadDrawOrder, flashTint, 1, breakup, Vector2.Zero);
        DrawEye(art, sim, pose, time, look, fighting);
        if (fighting) DrawTelegraphs(art, sim, look);
    }

    private static void DrawBones(SpriteBatch batch, Texture2D texture, TerrorPose pose, int[] bones, Color tint,
        float scale, float breakup, Vector2 shift)
    {
        foreach (int bone in bones)
        {
            Rectangle source = TerrorRig.Sources[bone];
            Vector2 pivot = TerrorRig.Pivots[bone];
            Vector2 position = pose.Pivot[bone] + shift;
            float angle = pose.Angle[bone];
            if (breakup > 0)
            {
                // Destroyed, the bones tear away from the core and spin apart
                Vector2 away = position - pose.Center;
                if (away.LengthSquared() < 1) away = new Vector2(-1, 0);
                away.Normalize();
                position += away * breakup * (60 + bone * 6);
                angle += ((bone * 7) % 5 - 2) * 0.18f * breakup;
            }
            batch.Draw(texture, position, source, tint, angle, pivot - new Vector2(source.X, source.Y),
                TerrorRig.Scale * scale, SpriteEffects.None, 0);
        }
    }

    // Hydraulic pistons drive each claw: cylinders on the spine, rods into the claw roots
    private static void DrawPistons(PixelArt art, TerrorPose pose)
    {
        (int Anchor, Vector2 From, int Claw, Vector2 To)[] pistons =
        [
            (TerrorRig.Chest, new(212, 200), TerrorRig.ClawBottom, new(160, 200)),
            (TerrorRig.Abdomen, new(212, 385), TerrorRig.ClawBottom, new(160, 385)),
            (TerrorRig.Chest, new(300, 200), TerrorRig.ClawTop, new(352, 200)),
            (TerrorRig.Abdomen, new(300, 385), TerrorRig.ClawTop, new(352, 385))
        ];
        foreach (var (anchor, from, claw, to) in pistons)
        {
            Vector2 a = pose.ToScreen(anchor, from), b = pose.ToScreen(claw, to);
            Vector2 middle = Vector2.Lerp(a, b, 0.55f);
            art.Line(a, middle, 9, PistonDark);
            art.Line(middle, b, 4, PistonLight);
            art.Line(middle, b, 1.5f, Color.White * 0.7f);
            art.Sphere(b, 4, PistonDark, 0.8f);
        }
    }

    // The neck: vertebrae strung along a curving spine cable from the chest socket to the head
    private void DrawNeck(SpriteBatch batch, PixelArt art, TerrorPose pose, float time)
    {
        Vector2 start = pose.NeckSocket, end = pose.Pivot[TerrorRig.Head];
        float length = Vector2.Distance(start, end);
        Vector2 forward = pose.Forward(TerrorRig.Chest);
        var side = new Vector2(-forward.Y, forward.X);
        Vector2 control = start + forward * (length * 0.45f) + side * (MathF.Sin(time * 5) * length * 0.12f);
        Vector2 Curve(float s) => Vector2.Lerp(Vector2.Lerp(start, control, s), Vector2.Lerp(control, end, s), s);
        Vector2 previous = start;
        for (int i = 1; i <= 12; i++)
        {
            Vector2 point = Curve(i / 12f);
            art.Line(previous, point, 10, new Color(70, 20, 26));
            art.Line(previous, point, 3, PixelArt.Additive(Blood, 0.6f));
            previous = point;
        }
        int count = Math.Max(1, (int)(length / 17));
        var origin = new Vector2(Vertebra.Width / 2f, Vertebra.Height / 2f);
        for (int i = count; i >= 1; i--)
        {
            float s = i / (count + 1f);
            Vector2 tangent = Curve(Math.Min(1, s + 0.02f)) - Curve(Math.Max(0, s - 0.02f));
            float angle = MathF.Atan2(tangent.X, -tangent.Y);
            float size = TerrorRig.Scale * (0.75f + 0.25f * (1 - s));
            batch.Draw(hull, Curve(s), Vertebra, Color.White, angle, origin, size, SpriteEffects.None, 0);
        }
    }

    // Inside the jaws: a furnace glow that brightens as they open
    private static void DrawMaw(PixelArt art, TerrorPose pose)
    {
        float open = Math.Clamp(pose.JawOpen / 0.5f, 0, 1);
        Vector2 maw = pose.ToScreen(TerrorRig.Head, new Vector2(256, 58));
        art.Glow(maw, 10 + open * 30, PixelArt.Additive(Blood, 0.5f + open * 0.5f));
        art.Glow(maw, 4 + open * 12, PixelArt.Additive(new Color(255, 220, 190), 0.4f + open * 0.6f));
    }

    // Each turret swings toward the player, kicks back when it fires and flashes at the muzzle
    private void DrawTurrets(SpriteBatch batch, PixelArt art, Simulation sim)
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
            batch.Draw(turret, drawn, null, Color.White, aim - MathF.PI, origin, 1.15f, SpriteEffects.None, 0);
            if (flash > 0)
            {
                Vector2 muzzle = drawn + heading * 11;
                art.Glow(muzzle, 9 + flash * 40, PixelArt.Additive(Ember, 0.9f));
                art.Glow(muzzle, 3 + flash * 14, PixelArt.Additive(Color.White, 1f));
            }
        }
    }

    // The same reactor eye as every other boss, in an armored socket ringed by orbiting nodes; it glares
    // red and swells while the beam, spiral or strike charges
    private static void DrawEye(PixelArt art, Simulation sim, TerrorPose pose, float time, BossLook look, bool fighting)
    {
        Vector2 eye = pose.ToScreen(TerrorRig.Head, TerrorRig.Eye);
        float pulse = 0.6f + 0.4f * MathF.Sin(time * 4);
        float charge = fighting && sim.TerrorAttack is 2 or 3 or 6 ? look.Charge : 0;
        art.Glow(eye, 36 + pulse * 10 + charge * 30, PixelArt.Additive(Blood, 0.45f + charge * 0.4f));
        art.Sphere(eye, 17, new Color(46, 30, 36), 0.7f);
        art.Sphere(eye, 10 + pulse * 3 + charge * 3, Color.Lerp(Blood, Color.White, 0.25f + charge * 0.4f), 1.3f);
        Vector2 gaze = sim.Player - eye;
        if (gaze.LengthSquared() > 1) gaze.Normalize();
        art.Glow(eye + gaze * 4 - new Vector2(2, 2), 5, PixelArt.Additive(Color.White, 1f));
        float spin = time * (look.Enraged ? 2.5f : 1.2f);
        for (int i = 0; i < 6; i++)
        {
            float angle = spin + i * MathHelper.TwoPi / 6;
            Vector2 point = eye + new Vector2(MathF.Cos(angle) * 26, MathF.Sin(angle) * 26);
            art.Sphere(point, 4, Blood, 0.8f);
            art.Glow(point, 7, PixelArt.Additive(Blood, 0.5f));
        }
    }

    private static void DrawTelegraphs(PixelArt art, Simulation sim, BossLook look)
    {
        float charge = look.Charge;
        Color glow = look.Enraged ? Blood : look.Glow;
        bool clawAttack = sim.TerrorAttack is 0 or 5 or -1;
        if (charge > 0 && clawAttack)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 tip = sim.TerrorClawTip(side);
                art.Glow(tip, 10 + charge * 28, PixelArt.Additive(glow, 0.3f + charge * 0.5f));
                art.Glow(tip, 3 + charge * 7, PixelArt.Additive(Color.White, 0.5f + charge * 0.5f));
            }
        // The trace beam shows its sweep as faint scan lines; the head strike locks on with a closing crosshair
        if (charge > 0 && sim.TerrorAttack == 2)
        {
            Vector2 mouth = sim.TerrorMouth;
            for (int i = -1; i <= 1; i += 2)
            {
                float angle = MathF.PI + i * 0.6f * charge;
                art.Line(mouth, mouth + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 700, 2, Blood * (0.25f + charge * 0.35f));
            }
        }
        if (charge > 0 && sim.TerrorAttack == 6)
        {
            Vector2 target = sim.Player;
            float size = 34 - charge * 18;
            Color lockColor = Blood * (0.4f + charge * 0.5f);
            art.Line(target - new Vector2(size, 0), target - new Vector2(size * 0.4f, 0), 2, lockColor);
            art.Line(target + new Vector2(size * 0.4f, 0), target + new Vector2(size, 0), 2, lockColor);
            art.Line(target - new Vector2(0, size), target - new Vector2(0, size * 0.4f), 2, lockColor);
            art.Line(target + new Vector2(0, size * 0.4f), target + new Vector2(0, size), 2, lockColor);
        }
        if (sim.BossMuzzleFlash > 0 && clawAttack)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 tip = sim.TerrorClawTip(side);
                art.Glow(tip, 26, 15, PixelArt.Additive(glow, 0.9f));
                art.Glow(tip, 11, 7, PixelArt.Additive(Color.White, 1f));
            }
    }

    // Plasma pours from the three engines on the swaying tail; enraged, they roar longer
    private static void DrawEngines(PixelArt art, TerrorPose pose, float time, BossLook look)
    {
        Vector2 back = -pose.Forward(TerrorRig.Tail);
        for (int i = 0; i < TerrorRig.Engines.Length; i++)
        {
            Vector2 nozzle = pose.ToScreen(TerrorRig.Tail, TerrorRig.Engines[i]);
            float flicker = 0.8f + 0.2f * MathF.Sin(time * 27 + i * 2.1f);
            float length = (i == 1 ? 62 : 46) * flicker * (look.Enraged ? 1.4f : 1);
            art.GlowLine(nozzle, nozzle + back * length, 14, PixelArt.Additive(new Color(255, 80, 70), 0.75f));
            art.GlowLine(nozzle, nozzle + back * (length * 0.5f), 6, PixelArt.Additive(new Color(255, 225, 200), 0.95f));
        }
    }

    // Battle damage: fires and smoke break out along the hull
    private static void DrawDamage(PixelArt art, TerrorPose pose, float time, bool critical)
    {
        (int Bone, Vector2 Spot)[] spots =
        [
            (TerrorRig.Head, new(240, 120)), (TerrorRig.Chest, new(275, 210)), (TerrorRig.Abdomen, new(236, 330)),
            (TerrorRig.Abdomen, new(290, 370)), (TerrorRig.ClawBottom, new(150, 250)), (TerrorRig.ClawTop, new(362, 330)),
            (TerrorRig.Tail, new(256, 440)), (TerrorRig.ClawBottomTip, new(118, 110))
        ];
        int count = critical ? spots.Length : 3;
        for (int i = 0; i < count; i++)
        {
            Vector2 at = pose.ToScreen(spots[i].Bone, spots[i].Spot);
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
