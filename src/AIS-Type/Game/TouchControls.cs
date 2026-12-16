using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace AisType;

// Touch controls for phones and tablets. Touches and the Android Back button are turned into the
// keys the game already understands, so every screen keeps a single set of rules:
//   - in flight, a thumb anywhere on the left side becomes a floating stick and the guns fire on their own
//   - the CHARGE button holds the charge key, POD launches the front pod, the pause button pauses
//   - the title screen has NEW GAME and CONTINUE buttons, and a tap elsewhere there does nothing
//   - on every other screen a tap stands for Enter, and Back stands for Esc
internal sealed partial class AisGame
{
    // Button layout in the logical 960x540 scene
    private static readonly Vector2 ChargeButton = new(870, 448);
    private const float ChargeRadius = 54;
    private static readonly Vector2 PodButton = new(752, 490);
    private const float PodRadius = 36;
    private static readonly Vector2 PauseButton = new(926, 84);
    private const float PauseRadius = 22;
    // A thumb that lands left of this line steers; the stick reaches full speed this far from where it landed
    private const float StickZone = 600;
    private const float StickRange = 46;
    private const float StickDeadZone = 0.12f;
    // The "return to title" line on the game over panel, which a tap there selects instead of retrying
    private static readonly Rectangle TitleChoice = new(290, 320, 380, 32);
    // The title screen's buttons. Only a tap on one of them does something, so a stray tap never
    // starts a new game in place of the saved one. Without a saved game, NEW GAME sits in the middle.
    private static readonly Rectangle NewGameButton = new(175, 384, 290, 44);
    private static readonly Rectangle ContinueButton = new(495, 384, 290, 44);
    private static readonly Rectangle OnlyNewGameButton = new(335, 384, 290, 44);
    private Rectangle NewGameArea => savedGame != null ? NewGameButton : OnlyNewGameButton;

    // True while the player is using touch; on Windows a key press switches back to keyboard prompts
    private bool touchMode;
    // Where the 960x540 scene lands on the real screen, used to map touches back into the scene
    private Rectangle presentArea = new(0, 0, Simulation.Width, Simulation.Height);
    private int stickId = -1;
    private Vector2 stickOrigin, stickPosition;
    private Vector2 touchMovement;
    private bool chargeHeld;

#if ANDROID
    // Set from Android's UI thread when Back is pressed, read once by the next frame
    private int backRequested;

    // Since Android 13 the system hands Back to the activity rather than to the game view as a key,
    // and on its own would close the activity, so MainActivity passes it on here
    internal void RequestBack() => Interlocked.Exchange(ref backRequested, 1);
#endif

    // Returns the keyboard state with this frame's touches and Back press added as virtual keys
    private KeyboardState ReadInput()
    {
        KeyboardState keyboard = Keyboard.GetState();
        var keys = new List<Keys>(keyboard.GetPressedKeys());
#if ANDROID
        // Back arrives from MainActivity (see RequestBack), or on older devices as a game pad button or key
        bool back = Interlocked.Exchange(ref backRequested, 0) == 1;
        if (back || GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || keys.Contains(Keys.Back)) keys.Add(Keys.Escape);
#else
        if (keys.Count > 0) touchMode = false;
#endif

        TouchCollection touches = TouchPanel.GetState();
        if (touches.Count > 0) touchMode = true;
        bool stickHeld = false;
        chargeHeld = false;
        foreach (TouchLocation touch in touches)
        {
            if (touch.State is not (TouchLocationState.Pressed or TouchLocationState.Moved)) continue;
            Vector2 point = ToScene(touch.Position);
            bool began = touch.State == TouchLocationState.Pressed;
            if (screen != Screen.Playing)
            {
                if (began && TapKey(point) is { } key) keys.Add(key);
                continue;
            }
            if (touch.Id == stickId)
            {
                stickPosition = point;
                stickHeld = true;
            }
            else if (Vector2.Distance(point, PauseButton) < PauseRadius + 14) { if (began) keys.Add(Keys.P); }
            else if (Vector2.Distance(point, PodButton) < PodRadius + 10) { if (began) keys.Add(Keys.F); }
            else if (Vector2.Distance(point, ChargeButton) < ChargeRadius + 14)
            {
                keys.Add(Keys.K);
                chargeHeld = true;
            }
            else if (began && stickId == -1 && point.X < StickZone)
            {
                stickId = touch.Id;
                stickOrigin = stickPosition = point;
                stickHeld = true;
            }
        }

        touchMovement = Vector2.Zero;
        if (!stickHeld) stickId = -1;
        else
        {
            Vector2 offset = stickPosition - stickOrigin;
            // The stick's centre follows a thumb that slides past its edge, so turning around is instant
            if (offset.Length() > StickRange)
            {
                offset = Vector2.Normalize(offset) * StickRange;
                stickOrigin = stickPosition - offset;
            }
            touchMovement = offset / StickRange;
            if (touchMovement.Length() < StickDeadZone) touchMovement = Vector2.Zero;
        }
        // With touch the guns fire on their own: there is no spare thumb for a fire button
        if (touchMode && screen == Screen.Playing) keys.Add(Keys.Space);
        return new KeyboardState(keys.ToArray());
    }

    private Vector2 ToScene(Vector2 screenPoint) => new(
        (screenPoint.X - presentArea.X) * Simulation.Width / Math.Max(1, presentArea.Width),
        (screenPoint.Y - presentArea.Y) * Simulation.Height / Math.Max(1, presentArea.Height));

    // What a tap means outside of flight, or null when it means nothing
    private Keys? TapKey(Vector2 point) => screen switch
    {
        Screen.Title when savedGame != null && Grown(ContinueButton).Contains(point) => Keys.C,
        Screen.Title when Grown(NewGameArea).Contains(point) => Keys.Enter,
        Screen.Title => null,
        Screen.Paused => Keys.P,
        Screen.GameOver when TitleChoice.Contains(point) => Keys.Escape,
        _ => Keys.Enter
    };

    // A touch target a little larger than the button drawn for it, which is easier to hit with a thumb
    private static Rectangle Grown(Rectangle area)
    {
        area.Inflate(8, 8);
        return area;
    }

    private void DrawTitleButtons()
    {
        DrawButton(NewGameArea, "NEW GAME", primary: savedGame == null);
        if (savedGame is { } save)
        {
            DrawButton(ContinueButton, $"CONTINUE MISSION {save.Level + 1}", primary: true);
            art.Text($"SCORE {save.Loadout.Score:000000}", ContinueButton.Center.X, ContinueButton.Bottom + 6, 1, Muted, true);
        }
    }

    // The button the player most likely wants is drawn in gold
    private void DrawButton(Rectangle area, string label, bool primary)
    {
        art.Box(area.X, area.Y, area.Width, area.Height, Ink * 0.8f);
        art.Frame(area.X, area.Y, area.Width, area.Height, primary ? Gold : Muted * 0.7f, 2);
        art.Text(label, area.Center.X, area.Y + 15, 2, primary ? Gold : White, true);
    }

    // Keyboard text on Windows, touch text once the player is using touch
    private string Hint(string keyboard, string touch) => touchMode ? touch : keyboard;

    private void DrawTouchControls()
    {
        if (!touchMode || screen != Screen.Playing) return;
        Color accent = simulation.Level.Accent;
        if (stickId != -1)
        {
            art.Ellipse(stickOrigin.X, stickOrigin.Y, StickRange + 14, StickRange + 14, White * 0.07f);
            Vector2 knob = stickOrigin + Vector2.Clamp(stickPosition - stickOrigin, new Vector2(-StickRange), new Vector2(StickRange));
            art.Ellipse(knob.X, knob.Y, 21, 21, White * 0.22f);
        }

        art.Ellipse(ChargeButton.X, ChargeButton.Y, ChargeRadius, ChargeRadius, chargeHeld ? accent * 0.4f : White * 0.09f);
        art.Ellipse(ChargeButton.X, ChargeButton.Y, ChargeRadius * simulation.Charge / 2, ChargeRadius * simulation.Charge / 2, accent * 0.25f);
        art.Text("CHARGE", ChargeButton.X, ChargeButton.Y - 5, 2, White * 0.75f, true);

        bool podReady = simulation.HasPod;
        art.Ellipse(PodButton.X, PodButton.Y, PodRadius, PodRadius, White * (podReady ? 0.09f : 0.04f));
        art.Text("POD", PodButton.X, PodButton.Y - 5, 2, White * (podReady ? 0.75f : 0.3f), true);

        art.Ellipse(PauseButton.X, PauseButton.Y, PauseRadius, PauseRadius, White * 0.09f);
        art.Box(PauseButton.X - 8, PauseButton.Y - 9, 5, 18, White * 0.7f);
        art.Box(PauseButton.X + 3, PauseButton.Y - 9, 5, 18, White * 0.7f);
    }
}
