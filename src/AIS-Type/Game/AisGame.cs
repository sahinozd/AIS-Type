using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace AisType;

internal enum Screen { Splash, Title, Intro, Briefing, Playing, Paused, Deployment, GameOver, Ending }

internal sealed partial class AisGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private readonly bool smokeTest;
    // Development preview: start at the finale's destruction scene and closing movie, without touching the save
    private readonly bool previewEnding;
    // Development preview: start at the finale boss's approach with the stripped finale loadout, without touching the save
    private readonly bool previewFinale;
    // Development preview: cycle through every boss fight with the hull kept full, without touching the save
    private readonly bool previewBosses;
    private int showcaseLevel;
    private SpriteBatch batch = null!;
    private RenderTarget2D canvas = null!;
    private PixelArt art = null!;
    private NebulaBackground backgrounds = null!;
    private BossSprites bosses = null!;
    private TerrorSprite terror = null!;
    private Texture2D pinky = null!;
    private AzureIcons azureIcons = null!;
    private GameAudio? audio;
    private bool muted;
    private (int Level, PlayerLoadout Loadout)? savedGame;
    private bool audioUnavailable;
    private float soundTimer;
    private KeyboardState previous;
    private Screen screen = Screen.Splash;
    private Simulation simulation = new(0);
    private int levelIndex;
    private float clock;
    private float screenTime;
    private bool warnedBoss;
    private PlayerLoadout checkpoint;

    private static readonly Color Ink = new(8, 15, 33);
    private static readonly Color White = new(226, 242, 240);
    private static readonly Color Muted = new(139, 173, 190);
    private static readonly Color Gold = new(255, 207, 123);

    public AisGame(bool smokeTest = false, bool previewEnding = false, bool previewFinale = false, bool previewBosses = false)
    {
        this.smokeTest = smokeTest;
        this.previewEnding = previewEnding;
        this.previewFinale = previewFinale;
        this.previewBosses = previewBosses;
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1440,
            PreferredBackBufferHeight = 810,
            PreferredBackBufferFormat = SurfaceFormat.Color,
            SynchronizeWithVerticalRetrace = true
        };
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1d / 60);
#if ANDROID
        // Phones and tablets play full screen in landscape, with touch controls from the start
        graphics.IsFullScreen = true;
        graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        touchMode = true;
        // Switching apps or locking the screen pauses a running mission
        Deactivated += (_, _) => { if (screen == Screen.Playing) ChangeScreen(Screen.Paused); };
#else
        Window.AllowUserResizing = true;
        Window.Title = "AIS-Type: Cloud Rescue";
        IsMouseVisible = true;
#endif
    }

    private void DrawRescueFlight(Level level, float time)
    {
        art.Box(0, 0, 960, 42, Ink);
        art.Box(0, 498, 960, 42, Ink);
        float cityX = 695 - time * 22;
        for (int i = 0; i < 10; i++)
        {
            float radiusX = 100 + i * 18;
            float radiusY = 44 + i * 7;
            art.Ellipse(cityX, 300, radiusX, radiusY, level.Accent * 0.018f);
        }
        art.Ellipse(cityX, 335, 195, 40, Color.Lerp(level.Haze, level.Accent, 0.25f));
        art.Ellipse(cityX - 115, 319, 89, 39, Color.Lerp(level.Haze, White, 0.14f));
        art.Ellipse(cityX + 102, 310, 100, 50, Color.Lerp(level.Haze, White, 0.19f));
        art.Ellipse(cityX - 25, 293, 125, 62, Color.Lerp(level.Haze, White, 0.23f));
        art.Ellipse(cityX + 42, 282, 91, 56, Color.Lerp(level.Haze, White, 0.30f));
        for (int i = 0; i < 6; i++)
        {
            float bx = cityX - 110 + i * 43;
            float h = 30 + (i * 41 % 75);
            art.Box(bx, 286 - h, 30, h, Color.Lerp(level.Sky, level.Haze, 0.7f));
            art.Box(bx + 2, 288 - h, 4, h - 2, White * 0.12f);
            art.Box(bx + 24, 288 - h, 4, h - 2, Ink * 0.3f);
            art.Box(bx + 4, 286 - h, 22, 3, level.Accent * 0.75f);
            art.Line(new Vector2(bx + 15, 286 - h), new Vector2(bx + 15, 275 - h), 2, level.Accent * 0.7f);
            art.Ellipse(bx + 15, 274 - h, 3, 3, White * 0.75f);
            for (int row = 0; row < (int)h / 15; row++)
            {
                art.Box(bx + 5, 294 - h + row * 15, 5, 5, level.Accent * 0.55f);
                art.Box(bx + 19, 294 - h + row * 15, 5, 5, level.Accent * 0.35f);
            }
        }
        art.Text("RESOURCE SECURED", 480, 70, 2, Gold, true);
        art.Text(level.Resource, 480, 99, 3, White, true);
        float shipX = MathHelper.Lerp(75, 365, time / 3);
        float shipY = 325 - time * 17 + MathF.Sin(time * 4) * 3;
        art.Ship(new Vector2(shipX, shipY), clock, size: 1.7f);
        art.SideDrone(new Vector2(shipX - 50, shipY - 38), clock, level.Accent);
        art.Ellipse(shipX - 46, shipY + 36, 24, 22, level.Accent * 0.16f);
        art.Frame(shipX - 58, shipY + 24, 24, 24, level.Accent, 2);
        art.Text("+", shipX - 46, shipY + 32, 1, White, true);
        art.Text("ESCORTING THE RESOURCE TO THE CLOUD", 480, 465, 2, White, true);
    }

#if ANDROID
    protected override void Initialize()
    {
        base.Initialize();
        FitBackBufferToScreen();
    }

    // The back buffer must match the game's view exactly: phones are often 20:9 or wider, and MonoGame's
    // own window bounds can report a 16:9 size, which leaves part of the screen unused. The view can
    // change size after start-up (system bars hiding, rotation), so this is checked every frame.
    private void FitBackBufferToScreen()
    {
        var view = (Android.Views.View?)Services.GetService(typeof(Android.Views.View));
        int width = view?.Width ?? 0, height = view?.Height ?? 0;
        if (width <= 0 || height <= 0) return;
        PresentationParameters current = GraphicsDevice.PresentationParameters;
        if (current.BackBufferWidth == width && current.BackBufferHeight == height) return;
        graphics.PreferredBackBufferWidth = width;
        graphics.PreferredBackBufferHeight = height;
        graphics.ApplyChanges();
        // Touches must be reported in back buffer pixels, the space the scene is placed in for drawing,
        // or the buttons would react somewhere other than where they are drawn
        Microsoft.Xna.Framework.Input.Touch.TouchPanel.DisplayWidth = width;
        Microsoft.Xna.Framework.Input.Touch.TouchPanel.DisplayHeight = height;
        Console.WriteLine($"AIS-Type view {width}x{height}, back buffer {GraphicsDevice.PresentationParameters.BackBufferWidth}x{GraphicsDevice.PresentationParameters.BackBufferHeight}");
    }

    // Back during a mission returns to the title screen. The run is saved as each mission after
    // the first starts, so "continue" there picks it up again at the start of that mission.
    private void LeaveMission()
    {
        audio?.SetBoss(false);
        warnedBoss = false;
        ChangeScreen(Screen.Title);
    }

    // Exit() would shut the game down from inside its own frame, which can deadlock with the
    // activity's shutdown and freeze the app (Android's "not responding" dialog). Instead the
    // activity is finished from Android's UI thread, and MainActivity ends the process.
    private static void CloseApp()
    {
        var activity = Activity;
        activity?.RunOnUiThread(activity.FinishAndRemoveTask);
    }
#endif

    protected override void LoadContent()
    {
        batch = new SpriteBatch(GraphicsDevice);
        // Render internally at 2x with linear filtering for smooth, less pixelated output
        canvas = new RenderTarget2D(GraphicsDevice, Simulation.Width * 2, Simulation.Height * 2, false, SurfaceFormat.Color, DepthFormat.None);
        art = new PixelArt(GraphicsDevice, batch);
        loading.Enqueue(() => backgrounds = new NebulaBackground(GraphicsDevice));
        loading.Enqueue(() => bosses = new BossSprites(GraphicsDevice));
        loading.Enqueue(() =>
        {
            terror = new TerrorSprite(GraphicsDevice);
            pinky = TerrorSprite.Load(GraphicsDevice, "cutscene-pinky.png", "Cutscenes");
        });
        loading.Enqueue(() => azureIcons = new AzureIcons(GraphicsDevice));
        loading.Enqueue(LoadPostProcessing);
        loading.Enqueue(LoadAudio);
        loading.Enqueue(FinishLoading);
        loadingSteps = loading.Count;
#if !ANDROID
        // On Android the steps run one per frame instead (see Update), so the app keeps answering
        // touches and keys while it loads: Android closes apps that stop answering for 5 seconds
        while (loading.Count > 0) loading.Dequeue()();
#endif
    }

    // Loading steps that have not run yet
    private readonly Queue<Action> loading = new();
    private int loadingSteps;
    private bool loadingStepDrawn;

    private void LoadAudio()
    {
        try { audio = new GameAudio(); }
        catch (NoAudioHardwareException error)
        {
            audioUnavailable = true;
            Console.Error.WriteLine("Audio unavailable: " + error.Message);
        }
    }

    private void FinishLoading()
    {
        savedGame = SaveGame.Read();
        if (previewEnding)
        {
            levelIndex = Levels.All.Length - 1;
            simulation = new Simulation(levelIndex);
            audio?.SetLevel(levelIndex);
            ChangeScreen(Screen.Deployment);
        }
        if (previewFinale)
        {
            levelIndex = Levels.FinaleIndex;
            simulation = FinalePreview();
            checkpoint = simulation.CaptureLoadout();
            audio?.SetLevel(levelIndex);
            ChangeScreen(Screen.Briefing);
        }
    }

    protected override void UnloadContent()
    {
        audio?.Dispose();
        backgrounds.Dispose();
        bosses.Dispose();
        terror.Dispose();
        pinky.Dispose();
        azureIcons.Dispose();
        UnloadPostProcessing();
        art.Dispose();
        canvas.Dispose();
        batch.Dispose();
        base.UnloadContent();
    }

    private bool Pressed(KeyboardState now, Keys key) => now.IsKeyDown(key) && previous.IsKeyUp(key);

    private void ChangeScreen(Screen next)
    {
        screen = next;
        screenTime = 0;
    }

    private void StartLevel(bool carryUpgrades)
    {
        Simulation old = simulation;
        simulation = new Simulation(levelIndex);
        audio?.SetLevel(levelIndex);
        audio?.SetBoss(false);
        if (carryUpgrades)
        {
            PlayerLoadout carried = old.CaptureLoadout().RepairForNextMission();
            // Entering the Observability Nexus drains all equipment: only the score survives
            if (levelIndex == Levels.All.Length - 1) carried = carried.StripForFinale();
            simulation.RestoreLoadout(carried);
        }
        checkpoint = simulation.CaptureLoadout();
        // Completing a level persists the run so it can be continued later
        if (carryUpgrades && !smokeTest && !previewBosses)
        {
            SaveGame.Write(levelIndex, checkpoint);
            savedGame = (levelIndex, checkpoint);
        }
        warnedBoss = false;
        ChangeScreen(Screen.Briefing);
    }

    // The finale a few seconds before Open Terrormetry arrives, with the loadout the finale strips you to
    private Simulation FinalePreview()
    {
        var finale = new Simulation(Levels.FinaleIndex) { Time = Simulation.FlightDuration - 4 };
        finale.RestoreLoadout(new PlayerLoadout(0, 1, 0, false, 100, 100, 0, 1).StripForFinale());
        return finale;
    }

    private void ContinueSavedGame((int Level, PlayerLoadout Loadout) save)
    {
        levelIndex = save.Level;
        simulation = new Simulation(levelIndex);
        simulation.RestoreLoadout(save.Loadout);
        checkpoint = save.Loadout;
        audio?.SetLevel(levelIndex);
        audio?.SetBoss(false);
        warnedBoss = false;
        ChangeScreen(Screen.Briefing);
    }

    // Shows each boss for about twelve seconds, then moves on to the next one, the finale included
    private void ShowcaseBosses()
    {
        if (screen == Screen.Paused) return;
        if (screen == Screen.Playing && simulation.Phase is Phase.Flight or Phase.Boss
            && simulation.Time < Simulation.FlightDuration + 13)
        {
            simulation.Health = simulation.MaxHealth;
            return;
        }
        levelIndex = showcaseLevel;
        showcaseLevel = (showcaseLevel + 1) % Levels.All.Length;
        simulation = new Simulation(levelIndex) { Time = Simulation.FlightDuration - 1 };
        audio?.SetLevel(levelIndex);
        audio?.SetBoss(false);
        warnedBoss = false;
        ChangeScreen(Screen.Playing);
    }

    protected override void Update(GameTime gameTime)
    {
#if ANDROID
        FitBackBufferToScreen();
#endif
        if (loading.Count > 0)
        {
            // One step per drawn frame: after a slow step MonoGame runs extra updates to catch up,
            // which would otherwise run the next steps without giving Android a turn in between
            if (!loadingStepDrawn)
            {
                loading.Dequeue()();
                loadingStepDrawn = true;
            }
            base.Update(gameTime);
            return;
        }
        float dt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
        clock += dt;
        screenTime += dt;
        UpdateShake(dt);
        KeyboardState keys = ReadInput();
        if (previewBosses) ShowcaseBosses();
        if (smokeTest)
        {
            if (clock > 7.1f) Exit();
            else if (clock > 5.8f)
            {
                screen = Screen.Ending;
                screenTime = new[] { 2f, 15f, 30f, 38f }[(int)((clock - 5.8f) / 0.3f) % 4];
            }
            else if (clock > 4)
            {
                levelIndex = Math.Clamp((int)((clock - 4f) / 0.25f), 0, Levels.All.Length - 1);
                if (simulation.LevelIndex != levelIndex) simulation = new Simulation(levelIndex);
                screen = Screen.Deployment;
                screenTime = ((int)((clock - 4f) / 0.075f) % 3) switch { 0 => 1.5f, 1 => 4.5f, _ => 11.5f };
            }
            else if (clock > 2)
            {
                levelIndex = Math.Clamp((int)((clock - 2f) / 0.25f), 0, Levels.All.Length - 1);
                if (simulation.LevelIndex != levelIndex || simulation.Boss == null)
                {
                    audio?.SetBoss(false);
                    warnedBoss = false;
                    simulation = new Simulation(levelIndex)
                    {
                        Phase = Phase.Boss,
                        BossMaxHealth = 100,
                        Boss = new Actor { Position = new Vector2(790, 270), Radius = 130, Health = 100 },
                        UnlockedWeapons = 3,
                        Missiles = Simulation.MaxMissiles,
                        Invulnerable = 100
                    };
                    audio?.SetLevel(levelIndex);
                    if (levelIndex == 1)
                    {
                        audio?.SetMuted(true);
                        audio?.SetMuted(muted);
                    }
                    for (int i = 0; i < 44; i++) simulation.Update(0.05f, Vector2.Zero, true);
                }
                screen = Screen.Playing;
                screenTime = 3;
            }
            else if (clock > 1.9f) screen = Screen.Paused;
            else if (clock > 1.7f)
            {
                screen = Screen.Playing;
                if (simulation.Time == 0)
                {
                    int[] kinds = [0, 1, 2, 3, 5, 6, 7, 9, 10, 11];
                    for (int i = 0; i < kinds.Length; i++)
                        simulation.Enemies.Add(new Actor
                        {
                            Kind = kinds[i], Position = new Vector2(350 + i * 62, 130 + i % 3 * 105),
                            Radius = kinds[i] is 3 or 7 or 10 ? 23 : 15, Health = 100, Timer = 1, AttackCooldown = 0.25f
                        });
                }
                if (clock > 1.85f) simulation.Time = 85;
            }
            else if (clock > 1.6f) screen = Screen.Briefing;
            else if (clock > 0.8f)
            {
                screen = Screen.Intro;
                screenTime = (clock - 0.8f) * 15;
            }
        }

        if (Pressed(keys, Keys.F11))
        {
            graphics.IsFullScreen = !graphics.IsFullScreen;
            graphics.ApplyChanges();
        }
        if (Pressed(keys, Keys.M))
        {
            muted = !muted;
            audio?.SetMuted(muted);
        }
        soundTimer = Math.Max(0, soundTimer - dt);

        switch (screen)
        {
            case Screen.Splash:
                if (screenTime >= 4.2f || (screenTime > 0.4f &&
                    (Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Space) || Pressed(keys, Keys.Escape))))
                    ChangeScreen(Screen.Title);
                break;
            case Screen.Title:
                if (Pressed(keys, Keys.Enter))
                {
                    if (!muted) audio?.Menu();
                    levelIndex = 0;
                    StartLevel(false);
                    ChangeScreen(Screen.Intro);
                }
                else if (savedGame is { } save && Pressed(keys, Keys.C))
                {
                    if (!muted) audio?.Menu();
                    ContinueSavedGame(save);
                }
#if ANDROID
                // Back on the title screen closes the game, as Android players expect
                else if (Pressed(keys, Keys.Escape)) CloseApp();
#endif
                break;
            case Screen.Intro:
#if ANDROID
                if (Pressed(keys, Keys.Escape)) { LeaveMission(); break; }
#endif
                if (screenTime >= 12 || (screenTime > 1 && (Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Space))))
                    ChangeScreen(Screen.Briefing);
                break;
            case Screen.Briefing:
#if ANDROID
                if (Pressed(keys, Keys.Escape)) { LeaveMission(); break; }
#endif
                if (Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Space))
                {
                    if (!muted) audio?.Menu();
                    ChangeScreen(Screen.Playing);
                }
                break;
            case Screen.Playing:
#if ANDROID
                // Back leaves the mission for the title screen; the pause button pauses
                if (Pressed(keys, Keys.Escape)) { LeaveMission(); break; }
                if (Pressed(keys, Keys.P))
#else
                if (Pressed(keys, Keys.Escape) || Pressed(keys, Keys.P))
#endif
                {
                    ChangeScreen(Screen.Paused);
                    break;
                }
                Vector2 movement = new(
                    (keys.IsKeyDown(Keys.Right) || keys.IsKeyDown(Keys.D) ? 1 : 0) - (keys.IsKeyDown(Keys.Left) || keys.IsKeyDown(Keys.A) ? 1 : 0),
                    (keys.IsKeyDown(Keys.Down) || keys.IsKeyDown(Keys.S) ? 1 : 0) - (keys.IsKeyDown(Keys.Up) || keys.IsKeyDown(Keys.W) ? 1 : 0));
                movement += touchMovement;
                // Charge with K, or with Left Shift or C so the left hand can charge while the right steers
                bool charging = keys.IsKeyDown(Keys.K) || keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.C);
                // The charge key also fires every gun: holding fire, charge and a direction at once is three keys,
                // which many keyboards cannot report together (W + J + K drops the W), so two keys are enough
                bool firing = keys.IsKeyDown(Keys.Space) || keys.IsKeyDown(Keys.J) || charging;
                bool podLaunch = Pressed(keys, Keys.F) || Pressed(keys, Keys.H);
                int previousPodLaunches = simulation.PodLaunches;
                float previousHealth = simulation.Health;
                float previousMaxHealth = simulation.MaxHealth;
                float previousShield = simulation.Shield;
                int previousWeapons = simulation.UnlockedWeapons;
                int previousRocketStack = simulation.Missiles;
                int previousPower = simulation.Power, previousDrones = simulation.Drones;
                int previousKills = simulation.Kills;
                int previousChargedShots = simulation.ChargedShots;
                int previousMissiles = simulation.MissileLaunches;
                int previousBossVolleys = simulation.BossVolleys;
                int previousBombs = simulation.BombDetonations;
                bool previousSpread = simulation.Spread;
                Phase previousPhase = simulation.Phase;
                simulation.Update(dt, movement, firing, charging, podLaunch);
                if (!muted && audio != null)
                {
                    if (simulation.PodLaunches > previousPodLaunches) audio.Charge();
                    if (firing && simulation.Phase is Phase.Flight or Phase.Boss && soundTimer <= 0) { audio.Fire(); soundTimer = 0.16f; }
                    if (simulation.Health < previousHealth || simulation.Shield < previousShield) audio.Impact();
                    if (simulation.Health > previousHealth || simulation.MaxHealth > previousMaxHealth || simulation.Shield > previousShield || simulation.UnlockedWeapons > previousWeapons || simulation.Missiles > previousRocketStack || simulation.Power > previousPower || simulation.Drones > previousDrones || (!previousSpread && simulation.Spread)) audio.Pickup();
                    if (simulation.Kills > previousKills) audio.Explosion();
                    if (simulation.ChargedShots > previousChargedShots) audio.Charge();
                    if (simulation.MissileLaunches > previousMissiles) audio.Missile();
                    if (simulation.BossVolleys > previousBossVolleys) audio.BossFire();
                    if (simulation.BombDetonations > previousBombs) audio.Explosion();
                    if (previousPhase != Phase.Destruction && simulation.Phase == Phase.Destruction) audio.Victory();
                }
                // Screen shake: small on kills, stronger on hits, heavy while a boss breaks apart
                if (simulation.Kills > previousKills) AddShake(1.6f);
                if (simulation.BombDetonations > previousBombs) AddShake(3f);
                if (simulation.Health < previousHealth || simulation.Shield < previousShield) AddShake(5f);
                if (simulation.Phase == Phase.Destruction) AddShake(2.5f + 1.5f * MathF.Sin(simulation.DestructionTime * 9));
                if (simulation.Phase == Phase.Boss && !warnedBoss) { audio?.SetBoss(true); if (!muted) audio?.Warning(); warnedBoss = true; screenTime = 0; }
                if (simulation.Phase == Phase.Victory) { audio?.SetBoss(false); if (!muted) audio?.Victory(); ChangeScreen(Screen.Deployment); }
                if (simulation.Phase == Phase.Defeat) { audio?.SetBoss(false); if (!muted) audio?.Warning(); ChangeScreen(Screen.GameOver); }
                break;
            case Screen.Paused:
#if ANDROID
                if (Pressed(keys, Keys.Escape)) { LeaveMission(); break; }
                if (Pressed(keys, Keys.P)) ChangeScreen(Screen.Playing);
#else
                if (Pressed(keys, Keys.Escape) || Pressed(keys, Keys.P)) ChangeScreen(Screen.Playing);
#endif
                break;
            case Screen.Deployment:
                // The finale has no rescue: it plays the shorter Open Terrormetry destruction scene
                bool destroyed = Levels.IsFinale(levelIndex);
                if (screenTime >= (destroyed ? 11 : 17) || (screenTime > (destroyed ? 4.5f : 10.5f) && Pressed(keys, Keys.Enter)))
                {
                    if (destroyed)
                    {
                        // The run is complete: clear the saved progress
                        if (!smokeTest && !previewEnding && !previewFinale && !previewBosses) SaveGame.Clear();
                        savedGame = null;
                        ChangeScreen(Screen.Ending);
                    }
                    else { levelIndex++; StartLevel(true); }
                }
                break;
            case Screen.GameOver:
                if (Pressed(keys, Keys.R) || Pressed(keys, Keys.Enter))
                {
                    // Restart the mission with the weapons held at death; score and hull reset
                    PlayerLoadout retry = simulation.CaptureLoadout().RetryFrom(checkpoint);
                    simulation = previewFinale ? FinalePreview() : new Simulation(levelIndex);
                    simulation.RestoreLoadout(retry);
                    audio?.SetBoss(false);
                    warnedBoss = false;
                    ChangeScreen(Screen.Briefing);
                }
                else if (Pressed(keys, Keys.Escape)) ChangeScreen(Screen.Title);
                break;
            case Screen.Ending:
                if (Pressed(keys, Keys.Escape)) ChangeScreen(Screen.Title);
                else if (Pressed(keys, Keys.Enter))
                {
                    // Enter advances the finale movie phase by phase
                    if (screenTime < 6) screenTime = 6;
                    else if (screenTime < 26) screenTime = 26;
                    else if (screenTime < 36) screenTime = 36;
                    else ChangeScreen(Screen.Title);
                }
                break;
        }
        previous = keys;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (loading.Count > 0)
        {
            DrawLoading();
            return;
        }
        GraphicsDevice.SetRenderTarget(canvas);
        GraphicsDevice.Clear(Ink);
        BeginCanvas(BlendState.AlphaBlend);
        DrawBackground(simulation.Level, screen is Screen.Title or Screen.Ending ? clock * 0.5f : clock);
        switch (screen)
        {
            case Screen.Splash: DrawSplash(); break;
            case Screen.Title: DrawTitle(); break;
            case Screen.Intro: DrawIntro(); break;
            case Screen.Briefing: DrawBriefing(); break;
            case Screen.Playing: DrawPlay(); break;
            case Screen.Paused: DrawPlay(); DrawPause(); break;
            case Screen.Deployment: DrawDeployment(); break;
            case Screen.GameOver: DrawPlay(); DrawGameOver(); break;
            case Screen.Ending: DrawEnding(); break;
        }
        DrawTouchControls();
        batch.End();
        BuildBloom();

        GraphicsDevice.SetRenderTarget(null);
#if ANDROID
        // On screens wider than 16:9 the side bars take the game's background colour instead of black
        GraphicsDevice.Clear(Ink);
#else
        GraphicsDevice.Clear(Color.Black);
#endif
        int width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        float scale = Math.Min(width / (float)Simulation.Width, height / (float)Simulation.Height);
        var destination = new Rectangle((int)((width - Simulation.Width * scale) / 2), (int)((height - Simulation.Height * scale) / 2), (int)(Simulation.Width * scale), (int)(Simulation.Height * scale));
        presentArea = destination;
        PresentCanvas(destination);
        base.Draw(gameTime);
    }

    // A plain progress screen while the loading steps run, in the splash screen's colour
    private void DrawLoading()
    {
        loadingStepDrawn = false;
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Ink);
        int width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        float scale = Math.Min(width / (float)Simulation.Width, height / (float)Simulation.Height);
        var place = Matrix.CreateScale(scale) * Matrix.CreateTranslation((width - Simulation.Width * scale) / 2, (height - Simulation.Height * scale) / 2, 0);
        float progress = 1 - loading.Count / (float)loadingSteps;
        batch.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp, transformMatrix: place);
        art.Text("LOADING", 480, 254, 2, Muted, true);
        art.Box(380, 284, 200, 4, Muted * 0.25f);
        art.Box(380, 284, 200 * progress, 4, Gold);
        batch.End();
    }


    private void DrawBackground(Level level, float time)
    {
        bool firstMissionFlight = level.Pattern == 0 && screen is (Screen.Playing or Screen.Paused or Screen.GameOver);
        if (firstMissionFlight && simulation.Time < 80)
        {
            DrawServerRoom(simulation.Time);
            DrawAscentTransition();
            return;
        }
        backgrounds.Draw(batch, level.Pattern, time);
        for (int i = 0; i < 65; i++)
        {
            float x = ((i * 197 + 41 - time * (8 + i % 3 * 7)) % 1000 + 1000) % 1000 - 20;
            int y = 55 + (i * 83 % 330);
            art.Box(x, y, i % 9 == 0 ? 3 : 2, i % 9 == 0 ? 3 : 2, level.Accent * (0.25f + (i % 3) * 0.12f));
            if (i % 11 == 0)
            {
                float shine = 0.25f + 0.2f * (1 + MathF.Sin(time * 2 + i));
                art.Box(x - 4, y + 1, 10, 1, White * shine);
                art.Box(x + 1, y - 4, 1, 10, White * shine);
            }
        }

        // Drifting haze banks add depth behind the scenery
        for (int i = 0; i < 5; i++)
        {
            float x = ((i * 260 - time * 6) % 1300 + 1300) % 1300 - 170;
            float y = 95 + i * 57 % 190;
            Color haze = level.Haze * (0.16f + i % 3 * 0.06f);
            art.Glow(new Vector2(x, y), 190, 34, haze);
            art.Glow(new Vector2(x + 70, y + 9), 130, 24, haze * 0.85f);
        }

        // Soft light shafts falling from above
        for (int i = 0; i < 3; i++)
        {
            float x = ((i * 390 + 120 - time * 13) % 1300 + 1300) % 1300 - 160;
            art.GlowLine(new Vector2(x, 30), new Vector2(x + 120, 420), 64, PixelArt.Additive(level.Accent, 0.08f));
        }

        // Two parallax silhouette layers on the horizon: ridges or tech towers per world,
        // shaded from a hazy lit top to a dark base with a thin rim light
        for (int layer = 0; layer < 2; layer++)
        {
            float speed = 11 + layer * 9;
            float baseY = 442 - layer * 26;
            float opacity = 0.55f + layer * 0.3f;
            Color ridge = Color.Lerp(level.Sky, new Color(8, 10, 22), 0.5f + layer * 0.22f);
            Color ridgeTop = Color.Lerp(ridge, level.Haze, 0.35f);
            Color rim = level.Accent * (0.16f + layer * 0.08f);
            for (int i = 0; i < 16; i++)
            {
                float x = ((i * 95 + layer * 48 - time * speed) % 1250 + 1250) % 1250 - 130;
                int h = 42 + (i * 73 + layer * 37 + level.Pattern * 29) % 110;
                if ((level.Pattern + layer) % 2 == 0)
                {
                    for (int tier = 0; tier < 4; tier++)
                    {
                        float width = 78 - tier * 18;
                        float top = baseY - h * (tier + 1) / 4f;
                        art.Gradient(x - width / 2, top, width, h * (tier + 1) / 4f + 28, ridgeTop * opacity, ridge * opacity);
                        art.Box(x - width / 2, top, width, 1, rim);
                    }
                }
                else
                {
                    art.Gradient(x - 24, baseY - h, 48, h + 28, ridgeTop * opacity, ridge * opacity);
                    art.Box(x - 24, baseY - h, 48, 1, rim);
                    art.Box(x - 24, baseY - h, 1, h + 28, rim * 0.6f);
                    art.Gradient(x - 10, baseY - h - 14, 20, 14, ridgeTop * opacity, ridge * opacity);
                    art.Box(x - 1, baseY - h - 30, 3, 17, ridge * opacity);
                    if (layer == 1 && ((int)(time * 2) + i) % 5 < 2)
                        art.Glow(new Vector2(x, baseY - h - 30), 8,
                            PixelArt.Additive(new Color(255, 120, 110), 0.5f + 0.3f * MathF.Sin(time * 7 + i)));
                }
            }
        }

        for (int i = 0; i < 6; i++)
        {
            float x = ((i * 225 - time * 25) % 1350 + 1350) % 1350 - 150;
            float y = 110 + (i % 3) * 55;
            Color structure = Color.Lerp(level.Sky, level.Haze, 0.38f);
            DrawBackgroundStructure(level, x, y, structure, time);
        }

        art.Box(0, 51, 960, 12, Ink * 0.55f);
        for (int i = 0; i < 16; i++)
        {
            float x = ((i * 85 - time * 65) % 1400 + 1400) % 1400 - 80;
            art.Box(x, 51, 40, 4, level.Accent * 0.24f);
            art.Box(x + 9, 58, 21, 4, level.Haze * 0.7f);
        }

        // Hanging tech on the ceiling with blinking beacons
        for (int i = 0; i < 9; i++)
        {
            float x = ((i * 130 - time * 48) % 1200 + 1200) % 1200 - 90;
            int d = 8 + i * 29 % 16;
            art.Gradient(x, 57, 26, d + 6, Ink * 0.8f, Color.Lerp(level.Haze, Ink, 0.45f) * 0.85f);
            art.Box(x, 57, 1, d + 6, level.Accent * 0.15f);
            art.Box(x + 10, 63 + d, 6, 3, level.Accent * 0.3f);
            if (((int)(time * 2) + i) % 4 == 0)
                art.Glow(new Vector2(x + 13, 66 + d), 7, PixelArt.Additive(new Color(255, 120, 110), 0.5f + 0.3f * MathF.Sin(time * 8 + i)));
        }

        // Distant city layer behind the main skyline: shaded towers with softly lit windows
        Color farTop = Color.Lerp(Color.Lerp(level.Sky, Ink, 0.55f), level.Haze, 0.2f) * 0.9f;
        Color farBase = Color.Lerp(level.Sky, Ink, 0.8f) * 0.9f;
        for (int i = 0; i < 20; i++)
        {
            float x = ((i * 64 - time * 20) % 1200 + 1200) % 1200 - 60;
            int h = 26 + i * 41 % 70;
            art.Gradient(x, 470 - h, 40, h + 24, farTop, farBase);
            art.Box(x, 470 - h, 40, 1, level.Accent * 0.12f);
            for (int w = 0; w < 3; w++)
                if ((i + w) % 3 != 0)
                    art.Glow(new Vector2(x + 8 + w * 11, 477 - h + (i * 7 + w * 13) % 18), 4, PixelArt.Additive(level.Accent, 0.35f));
        }

        art.Gradient(0, 470, 960, 70, Ink * 0.3f, Ink * 0.75f);
        Color nearTop = Color.Lerp(Ink, level.Sky, 0.3f) * 0.95f;
        for (int i = 0; i < 14; i++)
        {
            float x = ((i * 90 - time * 38) % 1100 + 1100) % 1100 - 80;
            int h = 18 + i * 19 % 65;
            art.Gradient(x, 500 - h, 52, h + 40, nearTop, Ink * 0.9f);
            art.Box(x, 500 - h, 52, 1, level.Accent * 0.2f);
            art.Box(x, 500 - h, 1, h + 40, level.Accent * 0.1f);
            art.Glow(new Vector2(x + 9.5f, 510.5f - h), 6, 4, PixelArt.Additive(level.Accent, 0.55f));
            art.Glow(new Vector2(x + 26.5f, 510.5f - h), 6, 4, PixelArt.Additive(level.Accent, 0.55f));
            art.Glow(new Vector2(x + 9.5f, 523.5f - h), 6, 4, PixelArt.Additive(level.Accent, 0.35f));
            // Rooftop beacons and antennas on the near skyline
            art.Box(x + 24, 492 - h, 2, 8, Ink * 0.9f);
            if (((int)(time * 3) + i) % 3 == 0)
                art.Glow(new Vector2(x + 25, 491 - h), 7, PixelArt.Additive(new Color(255, 130, 115), 0.8f));
        }
        art.Box(0, 527, 960, 3, level.Accent * 0.4f);
        for (int i = 0; i < 16; i++)
        {
            float x = ((i * 72 - time * 80) % 1100 + 1100) % 1100 - 70;
            art.Box(x, 533, 38, 2, level.Accent * 0.25f);
        }

        // Fast foreground dust streaks sell the flying speed
        for (int i = 0; i < 10; i++)
        {
            float x = ((i * 173 - time * 260) % 1150 + 1150) % 1150 - 100;
            float y = 80 + i * 211 % 390;
            art.Box(x, y, 34, 1, White * 0.06f);
        }
        if (firstMissionFlight) DrawAscentTransition();
    }

    private void DrawAscentTransition()
    {
        float darkness = Math.Max(0, 1 - MathF.Abs(simulation.Time - 80) / 2);
        if (darkness > 0) art.Box(0, 51, 960, 489, Ink * (darkness * 0.85f));
    }

    private void DrawServerRoom(float time)
    {
        Color steel = new(34, 57, 75);
        Color dark = new(12, 27, 41);
        Color teal = new(91, 220, 220);
        for (int y = 51; y < 540; y += 4)
        {
            float light = Math.Max(0, 1 - MathF.Abs(y - 275) / 270);
            art.Box(0, y, 960, 4, Color.Lerp(new Color(9, 19, 34), new Color(28, 54, 68), light * 0.7f));
        }

        float wallOffset = time * 10 % 320;
        for (int i = -1; i < 5; i++)
        {
            float x = i * 320 - wallOffset;
            art.Box(x, 64, 10, 423, dark);
            art.Box(x + 10, 72, 4, 400, steel * 0.55f);
            art.Frame(x + 25, 98, 270, 310, steel * 0.45f, 3);
            art.Box(x + 30, 104, 260, 2, teal * 0.16f);
            art.Box(x + 40, 399, 240, 2, teal * 0.12f);
            art.Ellipse(x + 160, 142, 100, 58, teal * 0.035f);
            art.Box(x + 68, 109, 184, 4, teal * 0.17f);
        }

        float rackOffset = time * 26 % 208;
        int firstRack = (int)(time * 26 / 208);
        for (int i = -1; i < 7; i++)
        {
            float x = i * 208 - rackOffset;
            int variant = ((i + firstRack) % 4 + 4) % 4;
            art.Box(x + 8, 145, 169, 267, Color.Black * 0.22f);
            art.Box(x, 131, 167, 274, new Color(18, 36, 51));
            art.Frame(x, 131, 167, 274, new Color(65, 92, 103), 3);
            art.Frame(x + 4, 135, 159, 266, new Color(120, 157, 160) * 0.28f, 1);
            art.Box(x + 5, 135, 3, 265, new Color(129, 165, 165) * 0.3f);
            art.Box(x + 8, 140, 151, 255, new Color(9, 24, 37));
            art.Box(x + 12, 145, 143, 23, new Color(39, 68, 80));
            art.Box(x + 13, 146, 141, 2, new Color(164, 209, 207) * 0.4f);
            art.Text(variant % 2 == 0 ? "BIZTALK" : "INTEGRATION", x + 20, 153, 1, new Color(123, 170, 172));
            for (int row = 0; row < 7; row++)
            {
                float y = 176 + row * 28;
                art.Box(x + 12, y, 143, 24, new Color(36, 58, 70));
                art.Box(x + 15, y + 3, 137, 17, new Color(17, 35, 48));
                art.Box(x + 16, y + 3, 135, 1, new Color(158, 196, 194) * 0.25f);
                art.Box(x + 16, y + 19, 135, 1, Color.Black * 0.6f);
                art.Box(x + 20, y + 7, 42, 2, new Color(77, 111, 121));
                art.Box(x + 20, y + 12, 60, 2, new Color(55, 87, 97));
                art.Ellipse(x + 88, y + 11, 6, 6, new Color(73, 110, 117));
                art.Ellipse(x + 88, y + 11, 4, 4, new Color(13, 28, 38));
                art.Box(x + 85, y + 10, 6, 1, teal * 0.4f);
                art.Box(x + 87, y + 8, 1, 6, teal * 0.4f);
                for (int lamp = 0; lamp < 5; lamp++)
                {
                    bool lit = ((int)(time * 3) + (i + firstRack) * 3 + row * 5 + lamp * 7) % 9 < 4;
                    Color lampColor = variant == 3 && lamp == 4 ? new Color(255, 151, 92) : teal;
                    art.Box(x + 103 + lamp * 8, y + 8, 4, 4, lit ? lampColor * 0.8f : new Color(39, 69, 73));
                }
            }
            if (variant == 1)
            {
                art.Box(x + 17, 181, 133, 74, new Color(12, 31, 44));
                art.Frame(x + 17, 181, 133, 74, new Color(65, 110, 117), 2);
                art.Text("MESSAGE FLOW", x + 24, 189, 1, teal * 0.75f);
                for (int graph = 0; graph < 20; graph++)
                {
                    float height = 4 + (graph * 17 + (int)(time * 8)) % 24;
                    art.Box(x + 26 + graph * 6, 244 - height, 3, height, teal * (graph % 3 == 0 ? 0.8f : 0.35f));
                }
            }
            else if (variant == 2)
            {
                art.Box(x + 17, 293, 133, 78, new Color(13, 31, 42));
                art.Frame(x + 17, 293, 133, 78, new Color(65, 110, 117), 2);
                for (int drive = 0; drive < 4; drive++)
                {
                    float dx = x + 24 + drive * 29;
                    art.Box(dx, 304, 21, 54, new Color(45, 70, 79));
                    art.Box(dx + 3, 309, 15, 36, new Color(17, 40, 50));
                    art.Box(dx + 7, 316, 7, 19, teal * (0.25f + drive * 0.1f));
                    art.Box(dx + 7, 351, 7, 3, new Color(231, 179, 105) * 0.7f);
                }
            }
            art.Box(x + 2, 136, 4, 263, new Color(91, 121, 127));
            art.Box(x + 159, 136, 4, 263, new Color(47, 74, 84));
            art.Box(x + 18, 390, 129, 2, teal * 0.3f);
            art.Line(new Vector2(x + 18, 141), new Vector2(x + 10, 238), 3, White * 0.035f);
            art.Line(new Vector2(x + 153, 265), new Vector2(x + 143, 384), 2, teal * 0.08f);
        }

        float beamOffset = time * 39 % 624;
        for (int i = -1; i < 3; i++)
        {
            float x = i * 624 + 183 - beamOffset;
            art.Box(x + 10, 85, 22, 385, Color.Black * 0.18f);
            art.Box(x, 82, 20, 388, new Color(25, 45, 56));
            art.Box(x + 2, 87, 4, 376, new Color(76, 105, 107) * 0.6f);
            art.Box(x + 14, 87, 4, 376, new Color(8, 22, 32));
            for (int bolt = 0; bolt < 7; bolt++)
                art.Box(x + 7, 105 + bolt * 53, 5, 5, new Color(127, 150, 143) * 0.55f);
            art.Box(x - 5, 416, 30, 30, new Color(51, 74, 77));
            art.Box(x - 1, 421, 22, 3, new Color(226, 173, 86) * 0.7f);
        }

        art.Box(0, 51, 960, 33, dark);
        art.Box(0, 75, 960, 7, new Color(47, 74, 83));
        art.Box(0, 80, 960, 2, teal * 0.35f);
        float ceilingOffset = time * 50 % 180;
        for (int i = -1; i < 7; i++)
        {
            float x = i * 180 - ceilingOffset;
            art.Box(x, 56, 110, 13, new Color(45, 70, 79));
            art.Box(x + 8, 60, 94, 4, new Color(139, 221, 214) * 0.8f);
            art.Box(x + 123, 51, 12, 31, new Color(58, 75, 79));
            art.Ellipse(x + 56, 90, 75, 20, teal * 0.035f);
        }
        art.Box(0, 468, 960, 72, new Color(9, 20, 32));
        art.Box(0, 469, 960, 7, new Color(63, 83, 91));
        art.Box(0, 477, 960, 2, teal * 0.35f);
        float floorOffset = time * 72 % 120;
        for (int i = -1; i < 10; i++)
        {
            float x = i * 120 - floorOffset;
            art.Box(x, 494, 90, 5, new Color(45, 64, 73));
            art.Box(x + 8, 505, 72, 2, new Color(100, 145, 148) * 0.5f);
            art.Box(x + 92, 483, 5, 37, new Color(46, 65, 73));
            art.Box(x + 94, 484, 2, 25, new Color(219, 171, 83) * 0.7f);
        }
        art.Box(0, 527, 960, 3, teal * 0.4f);
        for (int i = -1; i < 7; i++)
        {
            float x = i * 180 - ceilingOffset + 55;
            art.Line(new Vector2(x, 479), new Vector2(x - 20, 526), 15, teal * 0.035f);
            art.Box(x - 17, 481, 35, 2, teal * 0.2f);
        }
    }

    private void DrawBackgroundStructure(Level level, float x, float y, Color structure, float time)
    {
        Color glow = level.Accent * 0.35f;
        switch (level.Pattern)
        {
            case 0:
                art.Box(x, y, 95, 250, structure * 0.8f);
                art.Box(x + 8, y - 17, 79, 17, structure * 0.8f);
                art.Box(x + 14, y + 14, 67, 175, level.Sky * 0.65f);
                for (int j = 0; j < 5; j++)
                {
                    art.Box(x + 20, y + 23 + j * 31, 55, 17, structure);
                    art.Box(x + 25, y + 28 + j * 31, 25, 4, glow);
                    art.Box(x + 64, y + 28 + j * 31, 4, 4, level.Accent * 0.5f);
                }
                break;
            case 1:
                art.Box(x, y, 22, 200, structure);
                art.Box(x + 78, y, 22, 200, structure);
                art.Box(x, y, 100, 25, structure);
                art.Box(x + 8, y + 8, 84, 6, glow);
                art.Box(x + 8, y + 26, 6, 166, glow);
                art.Box(x + 86, y + 26, 6, 166, glow);
                art.Ellipse(x + 50, y + 90, 34, 34, level.Accent * 0.09f);
                art.Frame(x + 32, y + 72, 36, 36, glow, 3);
                break;
            case 2:
                art.Box(x + 5, y + 20, 90, 180, structure);
                for (int j = 0; j < 5; j++)
                {
                    art.Box(x + 12, y + 27 + j * 33, 75, 25, level.Sky);
                    art.Frame(x + 12, y + 27 + j * 33, 75, 25, glow, 2);
                    for (int k = 0; k < 4; k++)
                        art.Box(x + 19 + k * 16, y + 36 + j * 33, 8, 6, glow);
                }
                break;
            case 3:
                for (int j = 0; j < 3; j++)
                {
                    art.Box(x + j * 31, y + 15 + j * 12, 24, 180 - j * 12, structure);
                    art.Box(x + 8 + j * 31, y + 28 + j * 12, 8, 140 - j * 12, glow);
                    art.Ellipse(x + 12 + j * 31, y + 50 + ((time * 35 + j * 40) % 105), 5, 9, level.Accent * 0.6f);
                }
                break;
            case 4:
                art.Box(x + 46, y + 20, 7, 180, structure);
                for (int j = 0; j < 4; j++)
                {
                    float nx = x + (j % 2 == 0 ? 20 : 80);
                    float ny = y + 35 + j * 44;
                    DrawLink(new Vector2(x + 49, ny), new Vector2(nx, ny), structure);
                    art.Ellipse(nx, ny, 14, 14, structure);
                    art.Ellipse(nx, ny, 7, 7, glow);
                }
                break;
            case 5:
                art.Box(x, y, 100, 200, structure * 0.6f);
                for (int j = 0; j < 8; j++)
                {
                    float sy = y + ((time * (22 + j * 4) + j * 31) % 190);
                    art.Box(x + 8 + j * 11, y + 8, 2, 184, glow * 0.5f);
                    art.Box(x + 6 + j * 11, sy, 6, 15, glow);
                }
                break;
            case 6:
                art.Box(x, y + 20, 100, 180, structure);
                for (int j = 0; j < 4; j++)
                {
                    art.Box(x + 7, y + 28 + j * 40, 86, 33, level.Sky * 0.75f);
                    art.Frame(x + 7, y + 28 + j * 40, 86, 33, structure, 2);
                    art.Box(x + 18, y + 39 + j * 40, 44, 4, glow);
                    art.Ellipse(x + 78, y + 45 + j * 40, 4, 4, glow);
                }
                break;
            default:
                art.Box(x + 28, y + 20, 44, 180, structure);
                art.Box(x + 38, y - 8, 24, 30, structure);
                art.Box(x + 45, y - 26, 10, 20, glow);
                art.Ellipse(x + 50, y + 82, 30, 36, level.Accent * 0.12f);
                art.Ellipse(x + 50, y + 82, 22, 26, level.Sky);
                art.Ellipse(x + 50, y + 82, 12, 14, glow);
                art.Box(x + 14, y + 165, 72, 12, structure);
                break;
        }
        art.Box(x - 8, y + 195, 110, 8, structure);
    }

    private void Panel(int x, int y, int width, int height, Color accent)
    {
        art.Box(x + 7, y + 7, width, height, Color.Black * 0.45f);
        art.Box(x, y, width, height, new Color(9, 20, 38) * 0.94f);
        for (int row = 0; row < height; row += 4)
        {
            float light = 1 - row / (float)height;
            art.Box(x + 2, y + row + 2, width - 4, 4, accent * (0.025f + light * 0.035f));
        }
        art.Frame(x, y, width, height, accent * 0.65f, 2);
        art.Frame(x + 4, y + 4, width - 8, height - 8, White * 0.1f, 1);
        art.Box(x + 2, y + 2, width - 4, 1, White * 0.28f);
        art.Box(x + 10, y + 10, 36, 3, accent);
        art.Box(x + width - 46, y + height - 13, 36, 3, accent);
    }

    private void DrawSplash()
    {
        art.Box(0, 0, 960, 540, Ink * 0.92f);
        float t = screenTime;
        float fadeIn = Math.Clamp(t / 0.8f, 0, 1);
        Color accent = new(92, 224, 225);
        art.Text("SAHIN OZDEMIR", 480, 142, 4, White * fadeIn, true);
        art.Text("PRESENTS", 480, 194, 2, Gold * fadeIn, true);
        art.Box(290, 226, 380, 2, accent * (0.4f * fadeIn));
        float sweep = (t * 420) % 600;
        if (sweep < 340) art.Box(290 + sweep, 224, 42, 6, White * (0.55f * fadeIn));
        if (t > 1.3f)
        {
            float reveal = Math.Clamp((t - 1.3f) / 0.9f, 0, 1);
            for (int i = 0; i < 3; i++)
            {
                float radius = (62 + i * 36) * reveal + MathF.Sin(clock * 2 + i) * 5;
                art.Ellipse(480, 330, radius * 1.9f, radius * 0.62f, accent * (0.08f * reveal));
            }
            art.Text("AIS-TYPE", 484, 305, 8, Ink * reveal, true);
            art.Text("AIS-TYPE", 480, 301, 8, Color.Lerp(White, accent, 0.25f) * reveal, true);
            // The ship sweeps through trailing its red and blue braided lasers
            float shipX = -60 + (t - 1.3f) * 400 % 1120;
            float shipY = 408 + MathF.Sin(t * 3) * 7;
            for (int i = 0; i < 16; i++)
            {
                float px = shipX - 16 - i * 9;
                float wave = MathF.Sin(t * 9 - i * 0.55f) * 8;
                art.Box(px, shipY + wave - 1.5f, 8, 3, new Color(96, 180, 255) * (0.75f - i * 0.045f));
                art.Box(px, shipY - wave - 1.5f, 8, 3, new Color(255, 84, 96) * (0.75f - i * 0.045f));
            }
            art.Ship(new Vector2(shipX, shipY), clock, size: 1.3f);
        }
        if (t > 2.4f) art.Text("AN AZURE INTEGRATION RESCUE", 480, 472, 2, Muted, true);
        float fadeOut = Math.Clamp((t - 3.7f) / 0.5f, 0, 1);
        if (fadeOut > 0) art.Box(0, 0, 960, 540, Color.Black * fadeOut);
    }

    private void DrawTitle()
    {
        art.Box(0, 0, 960, 540, Ink * 0.25f);
        art.Text("AN INTEGRATION ARCADE ADVENTURE", 480, 65, 2, simulation.Level.Accent, true);
        art.Text("AIS-TYPE", 484, 123, 10, Ink, true);
        art.Text("AIS-TYPE", 480, 118, 10, White, true);
        art.Text("CLOUD RESCUE", 480, 207, 3, Gold, true);
        art.Text("A GAME BY SAHIN OZDEMIR", 480, 243, 2, White, true);
        art.Box(306, 268, 348, 2, simulation.Level.Accent * 0.65f);
        art.Ship(new Vector2(270 + MathF.Sin(clock * 1.5f) * 9, 320), clock, size: 2);
        art.SideDrone(new Vector2(205, 285), clock, simulation.Level.Accent);
        art.SideDrone(new Vector2(205, 355), clock, simulation.Level.Accent);
        art.Text("THE CLOUD IS UNDER ATTACK.", 365, 295, 2, White);
        art.Text("YOUR MIGRATION STARTS HERE.", 365, 320, 2, Muted);
        if (touchMode) DrawTitleButtons();
        else
        {
            if ((int)(clock * 2) % 2 == 0) art.Text("PRESS ENTER FOR NEW GAME", 480, 403, 2, Gold, true);
            if (savedGame is { } save)
                art.Text($"C  CONTINUE MISSION {save.Level + 1} - SCORE {save.Loadout.Score:000000}", 480, 432, 2, White, true);
        }
        art.Text(Hint("ARROWS / WASD MOVE    SPACE / J FIRE", "LEFT THUMB STEERS    GUNS FIRE ON THEIR OWN"), 480, 463, 2, White, true);
        art.Text(Hint("K / SHIFT CHARGE    F FRONT POD    P PAUSE    F11 FULLSCREEN    M MUTE",
            "HOLD CHARGE AND RELEASE    POD LAUNCHES THE FRONT POD    II PAUSES"), 480, 487, 1, Muted, true);
        art.Text("SHIP ART: RSL LABS / SKORPIO / WUBITOG - CC BY SA 3.0", 480, 512, 1, Muted * 0.75f, true);
        if (audioUnavailable) art.Text("AUDIO UNAVAILABLE", 480, 445, 1, Gold, true);
    }

    private void DrawIntro()
    {
        art.Box(0, 0, 960, 540, Ink * 0.48f);
        if (screenTime < 4)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = 70 + i * 120;
                art.Box(x, 115, 98, 250, new Color(28, 44, 60));
                art.Frame(x, 115, 98, 250, new Color(71, 105, 121), 3);
                for (int j = 0; j < 5; j++)
                {
                    art.Box(x + 10, 128 + j * 43, 78, 33, new Color(10, 23, 36));
                    art.Box(x + 18, 137 + j * 43, 35, 3, new Color(48, 96, 114));
                    art.Ellipse(x + 71, 145 + j * 43, 3, 3,
                        (int)(clock * 3 + i + j) % 4 == 0 ? Gold : simulation.Level.Accent);
                }
            }
            art.Text("BIZTALK", 264, 380, 3, White, true);
            art.Box(624, 152, 166, 216, new Color(19, 42, 59));
            art.Frame(624, 152, 166, 216, simulation.Level.Accent * 0.6f, 3);
            art.Ellipse(708, 216, 39, 43, new Color(207, 151, 110));
            art.Box(670, 174, 76, 25, new Color(24, 29, 42));
            art.Box(661, 264, 94, 88, new Color(48, 109, 142));
            art.Box(646, 298, 125, 8, simulation.Level.Accent);
            art.Text("INTEGRATION DEVELOPER", 708, 390, 1, White, true);
            IntroCaption("ON PREMISES, BIZTALK KEEPS THE MESSAGES MOVING.", "BUT THE CLOUD MIGRATION IS UNDER ATTACK.");
        }
        else if (screenTime < 8)
        {
            art.Text("CLOUD RESOURCES CAPTURED", 480, 83, 3, new Color(255, 120, 132), true);
            for (int i = 0; i < Levels.All.Length; i++)
            {
                float x = 32 + (i % 5) * 182;
                float y = 161 + (i / 5) * 120;
                float pulse = 0.6f + 0.4f * MathF.Sin(clock * 4 + i);
                art.Box(x, y, 170, 86, Ink * 0.9f);
                if (Levels.IsFinale(i))
                {
                    // Open Terrormetry is no hostage: it is the captor, marked for destruction
                    Color amber = Levels.All[i].Accent;
                    art.Frame(x, y, 170, 86, amber * pulse, 2);
                    azureIcons.Draw(batch, art, i, new Vector2(x + 85, y + 31), 36);
                    DrawTargetLock(new Vector2(x + 85, y + 31), 24, new Color(255, 70, 80) * pulse);
                    art.Text("THE CAPTOR", x + 85, y + 64, 1, new Color(255, 120, 132), true);
                    art.Text(Levels.All[i].Resource, x + 85, y + 75, 1, amber, true);
                    continue;
                }
                art.Frame(x, y, 170, 86, new Color(255, 93, 112) * pulse, 2);
                azureIcons.Draw(batch, art, i, new Vector2(x + 85, y + 31), 36);
                for (int bar = 0; bar < 4; bar++)
                    art.Box(x + 29 + bar * 36, y + 8, 3, 49, new Color(255, 110, 125) * 0.7f);
                art.Text(Levels.All[i].Resource, x + 85, y + 64, 1, White, true);
            }
            IntroCaption("OPEN TERRORMETRY HAS IMPRISONED THE SERVICES.", "RESCUE THEM. THEN DESTROY THE CAPTOR.");
        }
        else
        {
            float t = Math.Clamp((screenTime - 8) / 4, 0, 1);
            art.Ellipse(746, 229, 135, 120, simulation.Level.Accent * 0.12f);
            art.Ellipse(746, 229, 96, 100, simulation.Level.Accent * 0.25f);
            art.Ellipse(746, 229, 62, 70, new Color(127, 218, 255) * 0.5f);
            art.Ship(new Vector2(135 + t * 490, 245 + MathF.Sin(clock * 3) * 8), clock, size: 2);
            art.Text("THE CLOUD", 746, 361, 2, White, true);
            IntroCaption("ONE INTEGRATION DEVELOPER TAKES FLIGHT.", "RESCUE THE SERVICES. BUILD THE PLATFORM.");
        }
        art.Text(Hint("ENTER / SPACE TO SKIP", "TAP TO SKIP"), 480, 515, 1, Muted, true);
    }

    private void IntroCaption(string first, string second)
    {
        art.Box(0, 425, 960, 75, Ink * 0.9f);
        art.Text(first, 480, 439, 2, White, true);
        art.Text(second, 480, 466, 2, Gold, true);
    }

    private void DrawBriefing()
    {
        Level l = simulation.Level;
        Panel(120, 70, 720, 395, l.Accent);
        art.Text($"MISSION {levelIndex + 1} / {Levels.All.Length}", 155, 103, 2, l.Accent);
        art.Text(l.Name, 155, 145, 3, White);
        art.Box(155, 187, 650, 2, l.Accent * 0.45f);
        art.Text("OBJECTIVE", 155, 213, 2, Gold);
        art.Text(l.Brief, 155, 241, 2, White);
        bool finale = Levels.IsFinale(levelIndex);
        art.Text(finale ? "DESTROY" : "RESCUE", 155, 285, 2, finale ? new Color(255, 110, 125) : Gold);
        art.Text(l.Resource, 155, 313, 3, l.Accent);
        azureIcons.Draw(batch, art, levelIndex, new Vector2(740, 300), 95);
        if (finale)
            DrawTargetLock(new Vector2(740, 300), 60, new Color(255, 70, 80) * (0.75f + 0.25f * MathF.Sin(clock * 6)));
        art.Text("BOSS: " + l.Boss, 155, 363, 2, Muted);
        if (levelIndex == Levels.All.Length - 1)
            art.Text("WARNING: THE NEXUS DRAINS ALL EQUIPMENT ON ENTRY", 155, 390, 1,
                new Color(255, 130, 115) * (0.7f + 0.3f * MathF.Sin(clock * 4)));
        art.Text(Hint("ENTER / SPACE TO LAUNCH", "TAP TO LAUNCH"), 480, 418, 2, White, true);
    }

    private void DrawPlay()
    {
        DrawTerrain();
        foreach (Pickup pickup in simulation.Pickups) DrawPickup(pickup);
        foreach (Actor e in simulation.Enemies)
        {
            bool warning = simulation.Phase == Phase.Flight && PixelArt.IsClassicCraft(e.Kind) && Simulation.CanShoot(e) &&
                e.Position.X <= Simulation.Width - 25 && e.Position.X > simulation.Player.X + 60 &&
                e.Timer >= 0.6f && e.AttackCooldown < 0.35f;
            art.Enemy(e, simulation.Level.Accent, clock, warning);
        }
        if (simulation.Boss != null)
        {
            Actor boss = simulation.Boss;
            if (simulation.Phase != Phase.Destruction || (int)(simulation.DestructionTime * 12) % 3 != 0)
            {
                var look = new BossLook(simulation.BossCharge, boss.HitFlash, simulation.BossEnraged, simulation.BossCritical,
                    simulation.BossEnraged ? new Color(255, 105, 104) : simulation.Level.Accent,
                    simulation.Phase == Phase.Destruction ? simulation.DestructionTime / 3 : 0);
                if (simulation.IsTerrormetry) terror.Draw(batch, art, simulation, clock, look);
                else
                {
                    if (simulation.Phase == Phase.Boss)
                    {
                        DrawBossLimbs();
                        DrawBossGuns();
                    }
                    bosses.Draw(batch, art, boss, levelIndex, clock, look);
                }
                if (simulation.Phase == Phase.Boss && !simulation.IsTerrormetry)
                {
                    DrawBossWeapons();
                }
            }
            if (simulation.Phase == Phase.Destruction)
            {
                float radius = 30 + simulation.DestructionTime * 46;
                art.Glow(boss.Position, radius * 1.6f, radius * 1.3f,
                    PixelArt.Additive(simulation.Level.Accent, 0.6f * (1 - simulation.DestructionTime / 3)));
                art.Glow(boss.Position, radius * 0.5f, PixelArt.Additive(Color.White, 0.7f * (1 - simulation.DestructionTime / 3)));
            }
        }
        foreach (Shot shot in simulation.Shots)
        {
            if (shot.Friendly) DrawFriendlyShot(shot);
            else DrawHostileShot(shot);
        }
        DrawEscorts();
        if (simulation.Shield > 0) DrawShieldBubble();
        art.Ship(simulation.Player, clock, simulation.Invulnerable > 0);
        if (simulation.Charge > 0)
        {
            // The ball grows in front of the nose, where the charged shot will leave from
            float radius = Simulation.ChargeRadius(simulation.Charge);
            var ball = new Vector2(simulation.Player.X + 34 + radius, simulation.Player.Y);
            DrawPlasmaOrb(ball, radius, simulation.Charge / 2, Vector2.Zero, 0);
        }
        // Explosion sparks add light instead of painting over the scene
        batch.End();
        BeginCanvas(BlendState.Additive);
        DrawParticles();
        batch.End();
        BeginCanvas(BlendState.AlphaBlend);
        foreach (ScorePopup popup in simulation.Popups)
            art.Text(popup.Text, popup.Position.X, popup.Position.Y, 2, Gold * Math.Clamp(popup.Life / 0.5f, 0, 1), true);
        DrawVignette();
        DrawHud();
        if (levelIndex == 0 && simulation.Time >= 78 && simulation.Time < 84 && simulation.Phase == Phase.Flight)
        {
            art.Box(230, 93, 500, 35, Ink * 0.75f);
            art.Text("ASCENDING TO THE CLOUD", 480, 103, 2, simulation.Level.Accent, true);
        }
        if (simulation.Phase == Phase.Destruction)
        {
            art.Box(0, 195, 960, 56, Ink * 0.65f);
            art.Text("THREAT NEUTRALIZED", 480, 213, 3, Gold, true);
        }
        if (simulation.Phase == Phase.Boss && screenTime < 2.5f)
        {
            art.Box(0, 206, 960, 82, Ink * 0.8f);
            art.Text("WARNING", 480, 216, 3, new Color(255, 110, 125), true);
            art.Text(simulation.Level.Boss, 480, 253, 2, White, true);
        }
    }

    private void DrawBossWeapons()
    {
        Actor boss = simulation.Boss!;
        Color glow = simulation.BossEnraged ? new Color(255, 105, 104) : simulation.Level.Accent;
        float pulse = 0.6f + 0.4f * MathF.Sin(boss.Timer * 4);
        // The reactor eye: a lit lens in an armored socket, ringed by orbiting shield nodes
        art.Glow(boss.Position, 46 + pulse * 10, PixelArt.Additive(glow, 0.45f));
        art.Sphere(boss.Position, 21, new Color(46, 50, 66), 0.7f);
        art.Sphere(boss.Position, 13 + pulse * 3, Color.Lerp(glow, White, 0.25f), 1.3f);
        art.Glow(boss.Position - new Vector2(3, 3), 5, PixelArt.Additive(White, 1f));
        float spin = boss.Timer * (simulation.BossEnraged ? 2.5f : 1.2f);
        for (int i = 0; i < 6; i++)
        {
            float angle = spin + i * MathHelper.TwoPi / 6;
            Vector2 point = boss.Position + new Vector2(MathF.Cos(angle) * 31, MathF.Sin(angle) * 31);
            art.Sphere(point, 4, glow, 0.8f);
            art.Glow(point, 7, PixelArt.Additive(glow, 0.5f));
        }
        // Telegraphs and muzzle flashes sit on the moving gun pods
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 muzzle = simulation.BossGunPosition(side);
            float charge = simulation.BossCharge;
            if (charge > 0)
            {
                art.Glow(muzzle, 10 + charge * 30, PixelArt.Additive(glow, 0.3f + charge * 0.5f));
                art.Glow(muzzle, 3 + charge * 7, PixelArt.Additive(White, 0.5f + charge * 0.5f));
            }
            if (simulation.BossMuzzleFlash > 0)
            {
                art.Glow(muzzle - new Vector2(4, 0), 28, 16, PixelArt.Additive(glow, 0.9f));
                art.Glow(muzzle - new Vector2(4, 0), 12, 7, PixelArt.Additive(White, 1f));
            }
        }
    }

    private void DrawMissile(Shot shot, Color color)
    {
        Vector2 heading = shot.Velocity;
        if (heading.LengthSquared() > 0) heading.Normalize();
        Vector2 side = new(-heading.Y, heading.X);
        art.GlowLine(shot.Position - heading * 34, shot.Position - heading * 8, 7, PixelArt.Additive(new Color(255, 170, 90), 0.8f));
        art.Glow(shot.Position - heading * 11, 5, PixelArt.Additive(new Color(255, 240, 200), 1f));
        art.Line(shot.Position - heading * 10 - side * 7, shot.Position - heading * 4 + side * 7, 3, PixelArt.Shade(color, 0.7f));
        art.Tube(shot.Position - heading * 12, shot.Position + heading * 8, 7, Color.Lerp(color, new Color(180, 184, 200), 0.5f));
        art.Sphere(shot.Position + heading * 7, 3, color, 1f);
    }

    private void DrawSineLaser(Shot shot, Color color)
    {
        // Wave lasers draw long tapered ribbon trails tracing their helix path
        bool ribbon = shot.Kind == ShotKind.Wave;
        Vector2 previous = shot.Position;
        float trail = Math.Min(shot.Age, ribbon ? 0.34f : 0.19f);
        int segments = ribbon ? 18 : 12;
        for (int i = 1; i <= segments; i++)
        {
            float elapsed = trail * i / segments;
            Vector2 point = shot.Position - shot.Velocity * elapsed
                + Simulation.LaserOffset(shot, shot.Age - elapsed) - Simulation.LaserOffset(shot, shot.Age);
            float taper = 0.4f + 0.6f * (1 - (i - 1) / (float)segments);
            art.GlowLine(previous, point, (ribbon ? 11 : 8) * taper, PixelArt.Additive(color, 0.55f));
            art.Line(previous, point, (ribbon ? 5 : 3) * taper, color);
            if (ribbon && i <= segments / 3)
                art.Line(previous, point, 2, Color.Lerp(color, Color.White, 0.75f));
            previous = point;
        }
        art.Glow(shot.Position, ribbon ? 14 : 9, PixelArt.Additive(color, 0.7f));
        art.Glow(shot.Position, ribbon ? 5 : 3.5f, PixelArt.Additive(White, 1f));
    }

    private void DrawHud()
    {
        art.Box(0, 0, 960, 51, Ink * 0.9f);
        art.Box(0, 0, 960, 16, simulation.Level.Accent * 0.06f);
        art.Box(0, 0, 960, 1, White * 0.2f);
        art.Box(0, 49, 960, 2, simulation.Level.Accent * 0.5f);
        art.Text("HULL", 18, 12, 2, White);
        art.Box(84, 12, 153, 14, new Color(35, 51, 65));
        Color hull = simulation.Health > simulation.MaxHealth * 0.3f ? simulation.Level.Accent : new Color(255, 103, 118);
        art.Gradient(86, 14, 149 * simulation.Health / simulation.MaxHealth, 10, PixelArt.Shade(hull, 1.35f), PixelArt.Shade(hull, 0.65f));
        art.Frame(84, 12, 153, 14, simulation.Level.Accent * 0.65f, 1);
        art.Text($"{(int)Math.Ceiling(simulation.Health)}", 243, 15, 1, White);
        art.Text($"P{simulation.Power} D{Math.Min(simulation.Drones, 2)}" + (simulation.HasPod ? "+POD" : "") + (simulation.Spread ? " S" : ""), 18, 32, 1, Gold);
        art.Text(simulation.Missiles > 0 ? $"MSL X{simulation.Missiles} " + (simulation.MissileCooldown <= 0 ? "READY" : "RELOAD") : "MSL NONE",
            293, 35, 1, simulation.Missiles > 0 ? simulation.Level.Accent : Muted);
        art.Text("CHG", 102, 32, 1, Muted);
        art.Box(126, 32, 109, 6, new Color(35, 51, 65));
        art.Box(127, 33, 107 * simulation.Charge / 2, 4, simulation.Level.Accent);
        art.Text($"SCORE {simulation.Score:000000}", 293, 15, 2, White);
        art.Text("GUNS" + (simulation.UnlockedWeapons >= 2 ? "+LAS" : "") + (simulation.Missiles > 0 ? "+MSL" : "")
            + $" SH{(int)simulation.Shield:000}", 520, 17, 1, simulation.Level.Accent);
        art.Text($"MISSION {levelIndex + 1}/{Levels.All.Length}", 733, 15, 2, Muted);
        if (simulation.Boss != null)
        {
            art.Box(275, 59, 410, 15, Ink * 0.9f);
            art.Gradient(278, 62, 404 * Math.Max(0, simulation.Boss.Health / simulation.BossMaxHealth), 9, new Color(255, 160, 170), new Color(190, 60, 80));
            art.Text("BOSS", 223, 60, 1, White);
            if (simulation.BossCritical) art.Text("CRITICAL", 706, 60, 1, new Color(255, 110, 125));
            else if (simulation.BossEnraged) art.Text("ENRAGED", 706, 60, 1, new Color(255, 110, 125));
            else if (simulation.BossCharge > 0) art.Text("CHARGING", 706, 60, 1, Gold);
        }
        else if (simulation.Phase == Phase.Flight)
        {
            art.Box(650, 35, 290, 4, new Color(46, 65, 80));
            art.Box(650, 35, 290 * Math.Min(1, simulation.Time / Simulation.FlightDuration), 4, simulation.Level.Accent);
        }
    }

    // Pickup icons: every upgrade is drawn as a symbol instead of a letter
    private void DrawPickupIcon(PickupKind kind, float x, float y)
    {
        switch (kind)
        {
            case PickupKind.Repair:
                // Medical cross: repairs the hull
                art.Box(x - 9, y - 3, 18, 6, new Color(126, 255, 168));
                art.Box(x - 3, y - 9, 6, 18, new Color(126, 255, 168));
                break;
            case PickupKind.Power:
                // Stacked bullets: more firepower
                for (int i = 0; i < 3; i++)
                {
                    float by = y - 7 + i * 7;
                    art.Box(x - 9, by - 1, 12, 3, Gold);
                    art.Ellipse(x + 6, by + 0.5f, 2.5f, 2.5f, White);
                }
                break;
            case PickupKind.Drone:
                // Attached force pod
                art.Ellipse(x + 1, y, 9, 6, new Color(88, 147, 168));
                art.Ellipse(x + 3, y - 1, 5, 3, new Color(179, 225, 219));
                art.Ellipse(x + 4, y, 2.5f, 2.5f, simulation.Level.Accent);
                art.Box(x - 11, y - 1, 5, 3, new Color(255, 200, 125));
                break;
            case PickupKind.Spread:
                // Fan of diverging shots
                art.Line(new Vector2(x - 8, y), new Vector2(x + 9, y - 8), 2, Gold);
                art.Line(new Vector2(x - 8, y), new Vector2(x + 10, y), 2, Gold);
                art.Line(new Vector2(x - 8, y), new Vector2(x + 9, y + 8), 2, Gold);
                art.Ellipse(x - 8, y, 3, 3, White);
                break;
            case PickupKind.Energy:
                // Battery: bigger hull capacity
                art.Frame(x - 9, y - 6, 16, 12, White, 2);
                art.Box(x + 7, y - 3, 3, 6, White);
                art.Box(x - 6, y - 3, 4, 6, new Color(126, 255, 168));
                art.Box(x - 1, y - 3, 4, 6, new Color(126, 255, 168));
                break;
            case PickupKind.Weapon:
                // Red and blue braided laser: weapon expansion
                for (int i = 0; i < 10; i++)
                {
                    float px = x - 9 + i * 2;
                    float wave = MathF.Sin(i * 0.9f) * 4.5f;
                    art.Box(px, y + wave - 1, 2, 3, new Color(96, 180, 255));
                    art.Box(px, y - wave - 1, 2, 3, new Color(255, 84, 96));
                }
                break;
            case PickupKind.Shield:
                // Energy ring: shield charge
                art.Ellipse(x, y, 10, 10, new Color(96, 180, 255));
                art.Ellipse(x, y, 7, 7, Ink);
                art.Ellipse(x, y, 3, 3, White);
                break;
            case PickupKind.Missile:
                // Homing rocket: adds one rocket to every launch
                art.Box(x - 8, y - 2, 13, 5, White);
                art.Ellipse(x + 6, y + 0.5f, 3.5f, 2.5f, new Color(255, 120, 90));
                art.Box(x - 10, y - 5, 4, 3, new Color(255, 120, 90));
                art.Box(x - 10, y + 3, 4, 3, new Color(255, 120, 90));
                art.Box(x - 13, y - 1, 3, 3, Gold);
                break;
        }
    }

    private void DrawPause()
    {
        art.Box(0, 0, 960, 540, Color.Black * 0.6f);
        Panel(250, 95, 460, 350, simulation.Level.Accent);
        art.Text("PAUSED", 480, 128, 4, White, true);
        art.Text(Hint("P / ESC TO RESUME", "TAP TO RESUME"), 480, 192, 2, Gold, true);
        string[,] controls = touchMode ? new[,]
        {
            { "LEFT THUMB", "MOVE" },
            { "AUTOMATIC", "FIRE ALL GUNS" },
            { "CHARGE", "HOLD AND RELEASE" },
            { "POD", "LAUNCH FRONT POD" }
        } : new[,]
        {
            { "ARROWS / WASD", "MOVE" },
            { "SPACE / J", "FIRE ALL GUNS" },
            { "K / SHIFT / C", "CHARGE + FIRE" },
            { "F / H", "LAUNCH FRONT POD" },
            { "M", "MUTE" },
            { "F11", "FULLSCREEN" }
        };
        for (int i = 0; i < controls.GetLength(0); i++)
        {
            art.Text(controls[i, 0], 455 - PixelArt.Measure(controls[i, 0], 2), 230 + i * 24, 2, White);
            art.Text(controls[i, 1], 485, 230 + i * 24, 2, Muted);
        }
        art.Text("FOUND LASERS AND ROCKETS COMBINE INTO YOUR FIRE", 480, 408, 1, Gold, true);
    }

    private void DrawGameOver()
    {
        art.Box(0, 0, 960, 540, Color.Black * 0.68f);
        Panel(230, 150, 500, 240, new Color(255, 110, 125));
        art.Text("SHIP LOST", 480, 187, 4, White, true);
        art.Text("THE MIGRATION IS NOT OVER", 480, 250, 2, Muted, true);
        art.Text(Hint("ENTER / R TO RETRY WITH YOUR WEAPONS", "TAP TO RETRY WITH YOUR WEAPONS"), 480, 300, 2, Gold, true);
        if (touchMode) art.Frame(TitleChoice.X, TitleChoice.Y, TitleChoice.Width, TitleChoice.Height, Muted * 0.6f, 1);
        art.Text(Hint("ESC TO RETURN TO TITLE", "TAP HERE FOR THE TITLE"), 480, 333, 2, Muted, true);
    }

    private void DrawTargetLock(Vector2 center, float radius, Color color)
    {
        // Corner brackets around the target
        float corner = radius * 0.38f;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                var c = new Vector2(center.X + sx * radius, center.Y + sy * radius);
                art.Line(c, c - new Vector2(sx * corner, 0), 2, color);
                art.Line(c, c - new Vector2(0, sy * corner), 2, color);
            }
        // Crosshair ticks that stop short of the target itself
        float inner = radius * 0.55f, outer = radius * 1.2f;
        art.Line(center - new Vector2(outer, 0), center - new Vector2(inner, 0), 2, color);
        art.Line(center + new Vector2(inner, 0), center + new Vector2(outer, 0), 2, color);
        art.Line(center - new Vector2(0, outer), center - new Vector2(0, inner), 2, color);
        art.Line(center + new Vector2(0, inner), center + new Vector2(0, outer), 2, color);
    }

    // Open Terrormetry is the end boss: after the finale it is destroyed, not rescued
    private void DrawTerrormetryDestroyed(Level level, float t)
    {
        art.Box(0, 0, 960, 540, Ink * 0.7f);
        art.Box(0, 0, 960, 42, Ink);
        art.Box(0, 498, 960, 42, Ink);
        Color red = new(255, 82, 96);
        var center = new Vector2(480, 236);
        const float lockTime = 2.4f;
        if (t < lockTime)
        {
            float charge = t / lockTime;
            float shake = charge * charge * 7;
            var jitter = new Vector2(MathF.Sin(t * 47) * shake, MathF.Cos(t * 39) * shake);
            art.Ellipse(center.X, center.Y, 105, 105, level.Accent * (0.08f + 0.1f * charge));
            azureIcons.Draw(batch, art, levelIndex, center + jitter, 150);
            // Red damage flicker as the core overloads
            if ((int)(t * 14) % 3 == 0) art.Ellipse(center.X, center.Y, 70 * charge, 70 * charge, red * (0.25f * charge));
            DrawTargetLock(center, MathHelper.Lerp(170, 98, Math.Min(1, charge * 1.6f)), red * (0.7f + 0.3f * MathF.Sin(t * 12)));
            art.Text("TARGET LOCKED", 480, 66, 2, red, true);
            art.Text(level.Resource, 480, 420, 3, level.Accent, true);
            art.Text("CORE OVERLOAD", 480, 456, 2, Muted * (0.6f + 0.4f * MathF.Sin(t * 9)), true);
            return;
        }

        float burst = Math.Clamp((t - lockTime) / 2.6f, 0, 1);
        float eased = 1 - (1 - burst) * (1 - burst);
        // Shockwave rings and the shattering icon
        for (int i = 0; i < 3; i++)
        {
            float ring = Math.Clamp(eased * 1.4f - i * 0.2f, 0, 1);
            art.Ellipse(center.X, center.Y, 60 + ring * 360, 40 + ring * 220, (i == 1 ? red : level.Accent) * (0.16f * (1 - ring)));
        }
        if (!azureIcons.DrawShards(batch, levelIndex, center, 150, eased))
            art.Ellipse(center.X, center.Y, 75 * (1 - eased), 75 * (1 - eased), level.Accent);
        for (int i = 0; i < 36; i++)
        {
            float angle = i * 2.39996f;
            float speed = 160 + i * 37 % 260;
            float age = t - lockTime;
            var p = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed * eased + new Vector2(0, age * age * 22);
            float s = 2 + i % 4;
            art.Box(p.X - s / 2, p.Y - s / 2, s, s, (i % 3 == 0 ? red : i % 3 == 1 ? level.Accent : White) * (1 - burst * 0.8f));
        }
        // Dropped trace spans tumble out of the wreck
        for (int i = 0; i < 7; i++)
        {
            float age = t - lockTime;
            float x = 330 + i * 52 + MathF.Sin(i * 1.7f) * 20 * eased;
            float y = 200 + i * 9 + age * age * (18 + i * 5);
            if (y > 495) continue;
            float width = 34 + i * 23 % 60;
            float tilt = (i % 2 == 0 ? 1 : -1) * age * (0.12f + i * 0.03f);
            var start = new Vector2(x, y);
            art.Line(start, start + new Vector2(MathF.Cos(tilt), MathF.Sin(tilt)) * width, 6,
                (i % 2 == 0 ? level.Accent : new Color(66, 92, 199)) * Math.Clamp(1.4f - age * 0.25f, 0, 0.85f));
        }
        float flash = 1 - Math.Clamp((t - lockTime) / 0.5f, 0, 1);
        if (flash > 0) art.Box(0, 0, 960, 540, Color.White * (0.85f * flash));

        if (t > 3.1f)
        {
            float pulse = 0.8f + 0.2f * MathF.Sin(clock * 5);
            art.Text("OPEN TERRORMETRY", 480, 64, 4, level.Accent * pulse, true);
            art.Text("DESTROYED", 480, 108, 4, red * pulse, true);
        }
        if (t > 4.2f) art.Text("ALL SPANS DROPPED. ALL METRICS LOST. ALL LOGS PURGED.", 480, 396, 2, White, true);
        if (t > 5.3f) art.Text("NOBODY IS WATCHING YOUR PLATFORM ANYMORE.", 480, 430, 2, Gold, true);
        if (t > 4.5f) art.Text(Hint("ENTER TO CONTINUE", "TAP TO CONTINUE"), 480, 512, 1, Muted, true);
    }

    private void DrawDeployment()
    {
        Level l = simulation.Level;
        if (Levels.IsFinale(levelIndex))
        {
            DrawTerrormetryDestroyed(l, screenTime);
            return;
        }
        if (screenTime < 3)
        {
            DrawExtraction(l, screenTime);
            return;
        }
        if (screenTime < 6)
        {
            DrawRescueFlight(l, screenTime - 3);
            return;
        }
        float t = screenTime - 6;
        art.Box(0, 0, 960, 540, Ink * 0.6f);
        art.Text("RESOURCE RESCUED", 480, 25, 2, Gold, true);
        art.Text(l.Resource, 480, 52, 3, White, true);
        art.Text("YOUR EAI PLATFORM IS GROWING", 480, 87, 2, l.Accent, true);

        Vector2[] nodes =
        [
            new(380, 289), new(165, 230), new(165, 383), new(595, 230),
            new(380, 410), new(595, 383), new(800, 230), new(800, 306), new(800, 383),
            new(595, 306)
        ];
        int[] parent = [-1, 0, 0, 0, 0, 3, 3, 6, 0, 0];
        bool activated = screenTime >= 10;
        int visible = DeploymentResourceCount(levelIndex, screenTime);

        Panel(50, 160, 860, 290, l.Accent);
        art.Text($"INTEGRATION PLATFORM   {visible} / {Levels.RescueCount} RESOURCES", 75, 174, 1, Muted);
        for (int i = 1; i < visible; i++)
        {
            Vector2 a = nodes[parent[i]], b = nodes[i];
            Color color = Levels.All[i].Accent * 0.6f;
            Vector2 elbow = new(b.X, a.Y);
            DrawLink(a, elbow, color);
            DrawLink(elbow, b, color);
            if (i != 8)
            {
                float phase = (clock * 0.55f + i * 0.17f) % 1;
                Vector2 packet = phase < 0.5f ? Vector2.Lerp(a, elbow, phase * 2) : Vector2.Lerp(elbow, b, (phase - 0.5f) * 2);
                art.Box(packet.X - 3, packet.Y - 3, 6, 6, White);
            }
        }
        for (int i = 0; i < visible; i++)
        {
            Vector2 node = nodes[i];
            Color c = Levels.All[i].Accent;
            art.Ellipse(node.X, node.Y, 87, 28, c * 0.07f);
            art.Box(node.X - 79, node.Y - 20, 158, 40, new Color(16, 39, 57));
            art.Frame(node.X - 79, node.Y - 20, 158, 40, c, 2);
            art.Box(node.X - 75, node.Y - 16, 150, 2, White * 0.16f);
            azureIcons.Draw(batch, art, i, new Vector2(node.X - 62, node.Y), 26);
            art.Text(Levels.All[i].Resource, node.X + 10, node.Y - 3, 1, White, true);
            if (i == levelIndex && activated && t < 5.2f)
            {
                float glow = (5.2f - t) / 1.2f;
                art.Frame(node.X - 83, node.Y - 24, 166, 48, c * glow, 3);
            }
        }
        if (!activated)
        {
            float travel = Math.Clamp((t - 1.5f) / 2.5f, 0, 1);
            Vector2 pod = Vector2.Lerp(new Vector2(225, 125), nodes[levelIndex], travel);
            art.Box(pod.X - 15, pod.Y - 15, 30, 30, Ink);
            art.Frame(pod.X - 15, pod.Y - 15, 30, 30, l.Accent, 2);
            azureIcons.Draw(batch, art, levelIndex, pod, 22);
            art.Ship(new Vector2(MathHelper.Lerp(-30, 185, Math.Min(1, t / 1.5f)), 125), clock);
        }
        if (activated) art.Text(l.Role, 480, 468, 2, l.Accent, true);
        else art.Text("TRANSFERRING RESOURCE TO CLOUD", 480, 468, 2, Muted, true);
        if (screenTime > 10.5f) art.Text(Hint("ENTER TO CONTINUE", "TAP TO CONTINUE"), 480, 505, 1, Muted, true);
    }

    internal static int DeploymentResourceCount(int mission, float time) => mission + (time >= 10 ? 1 : 0);

    private void DrawExtraction(Level level, float time)
    {
        art.Box(0, 0, 960, 42, Ink);
        art.Box(0, 498, 960, 42, Ink);
        float release = Math.Clamp((time - 0.8f) / 1.4f, 0, 1);
        float shake = (1 - release) * MathF.Sin(time * 32) * 3;
        float x = 610 + shake, y = 266;
        for (int i = 4; i >= 1; i--)
            art.Ellipse(x, y, 44 + i * 18 + release * 20, 44 + i * 18 + release * 20, level.Accent * 0.04f);
        art.Ellipse(x, y, 45, 45, level.Accent * 0.22f);
        art.Ellipse(x, y, 28, 28, level.Accent * 0.8f);
        azureIcons.Draw(batch, art, levelIndex, new Vector2(x, y), 42);
        float separation = release * 95;
        art.Frame(x - 67 - separation, y - 70, 58, 140, new Color(133, 87, 100), 5);
        art.Frame(x + 9 + separation, y - 70, 58, 140, new Color(133, 87, 100), 5);
        for (int i = 0; i < 3; i++)
        {
            art.Box(x - 57 - separation + i * 17, y - 65, 4, 130, new Color(240, 113, 118) * (1 - release * 0.65f));
            art.Box(x + 18 + separation + i * 17, y - 65, 4, 130, new Color(240, 113, 118) * (1 - release * 0.65f));
        }
        for (int i = 0; i < 16; i++)
        {
            float angle = i * MathHelper.TwoPi / 16 + time;
            float distance = 55 + release * (65 + i % 4 * 13);
            float px = x + MathF.Cos(angle) * distance;
            float py = y + MathF.Sin(angle) * distance;
            art.Box(px, py, 3 + i % 3, 3 + i % 3, level.Accent * release);
        }
        art.Ship(new Vector2(180 + time * 38, 290 + MathF.Sin(time * 4) * 4), clock, size: 1.4f);
        if (time > 0.8f && time < 1.7f)
            art.Line(new Vector2(260 + time * 38, 290), new Vector2(x - 55 - separation, y), 5, White * 0.8f);
        art.Text("HOSTAGE SIGNAL LOCATED", 480, 80, 2, Gold, true);
        art.Text(level.Resource, 480, 111, 3, White, true);
        art.Text(release < 1 ? "BREAKING THE CONTAINMENT FIELD" : "RESOURCE SECURED", 480, 445, 2, level.Accent, true);
    }

    private void DrawLink(Vector2 start, Vector2 end, Color color)
    {
        art.Line(start, end, 5, color * 0.15f);
        float distance = Vector2.Distance(start, end);
        int steps = Math.Max(1, (int)(distance / 4));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(start, end, i / (float)steps);
            art.Box(p.X - 1, p.Y - 1, 3, 3, color);
        }
    }

    private void DrawEnding()
    {
        if (screenTime < 6) DrawEndingTrophy();
        else if (screenTime < 26) DrawEndingWorkflow(screenTime - 6);
        else if (screenTime < 36) DrawEndingInvocation(screenTime - 26);
        else DrawEndingCredits();
        if (screenTime > 1.5f)
            art.Text(Hint("ENTER FOR NEXT SCENE    ESC TO SKIP", "TAP FOR NEXT SCENE    BACK TO SKIP"), 480, 522, 1, Muted * 0.8f, true);
    }

    private void DrawEndingTrophy()
    {
        art.Box(0, 0, 960, 540, Ink * 0.72f);
        float reveal = Math.Min(1, screenTime / 1.2f);
        Color gold = new(255, 211, 110);
        // After three seconds the trophy slides aside to make room for the pinky
        float aside = Math.Clamp((screenTime - 3) / 0.7f, 0, 1);
        aside = aside * aside * (3 - 2 * aside);
        float cx = 480 - 175 * aside;
        // Rotating sparkle burst behind the trophy
        for (int i = 0; i < 18; i++)
        {
            float angle = i * MathHelper.TwoPi / 18 + clock * 0.4f;
            float len = (120 + 36 * MathF.Sin(clock * 2 + i)) * reveal;
            art.Line(new Vector2(cx, 262), new Vector2(cx + MathF.Cos(angle) * len, 262 + MathF.Sin(angle) * len * 0.6f),
                2, gold * (0.1f + 0.05f * MathF.Sin(clock * 3 + i)));
        }
        art.Ellipse(cx, 262, 150 * reveal, 95 * reveal, gold * 0.1f);
        // The trophy cup
        art.Ellipse(cx, 238, 56 * reveal, 42 * reveal, gold);
        art.Ellipse(cx, 230, 44 * reveal, 30 * reveal, new Color(255, 240, 180));
        art.Box(cx - 40 * reveal, 238, 80 * reveal, 26, gold);
        art.Box(cx - 8, 264, 16, 22, gold * 0.85f);
        art.Box(cx - 28, 286, 56, 12, gold);
        art.Box(cx - 36, 298, 72, 8, new Color(173, 128, 54));
        art.Text("$", cx, 226, 3, new Color(120, 80, 20), true);
        float shine = (clock * 160) % 520 - 140;
        art.Line(new Vector2(cx - 60 + shine * 0.2f, 206), new Vector2(cx - 50 + shine * 0.2f, 290), 5, Color.White * 0.25f);

        art.Text("THE FINAL TROPHY", 480, 86, 2, Muted, true);
        if (screenTime > 1.1f)
            art.Text("ONE MILLION DOLLARS", 480, 122, 4, gold, true);
        if (screenTime > 2.1f)
            art.Text("OF AZURE CREDITS", 480, 168, 2, White, true);
        if (screenTime > 3.2f)
            DrawPinky(Math.Min(1, (screenTime - 3.2f) / 0.9f), gold);
        if (screenTime > 4)
            art.Text("TIME TO BUILD THE INTEGRATION OF A LIFETIME", 480, 398, 2, simulation.Level.Accent, true);
    }

    // The pinky-to-lips portrait scans in line by line, like an old video feed locking on
    private void DrawPinky(float appear, Color gold)
    {
        const float Left = 500, Top = 186, Width = 300, Height = 200;
        float cx = Left + Width / 2, cy = Top + Height * 0.46f;
        art.Ellipse(cx, cy, 168 * appear, 116 * appear, gold * (0.07f + 0.02f * MathF.Sin(clock * 4)));
        // Each art pixel is 4 texture pixels, so reveal whole art rows
        int rows = (int)(pinky.Height / 4 * appear) * 4;
        if (rows > 0)
        {
            float shown = Height * rows / pinky.Height;
            batch.Draw(pinky, new Rectangle((int)Left, (int)Top, (int)Width, (int)MathF.Ceiling(shown)),
                new Rectangle(0, 0, pinky.Width, rows), Color.White * (0.35f + 0.65f * appear));
            if (appear < 1)
                art.Box(Left + 30, Top + shown - 1, Width - 60, 2, PixelArt.Additive(gold) * 0.8f);
        }
    }

    private void DrawEndingWorkflow(float t)
    {
        art.Box(0, 0, 960, 540, Ink * 0.78f);
        Color accent = simulation.Level.Accent;
        Color card = new(18, 40, 56);
        Color chipGreen = new(70, 150, 66);
        Color chipRed = new(150, 54, 54);
        Color header = new(30, 36, 52);
        Panel(55, 40, 850, 452, accent);
        art.Text("HOME > MYRESOURCEGROUP > MISSION-COMPLETED", 75, 52, 1, Muted);
        art.Text("STATEFUL-WORKFLOW | DESIGNER", 75, 66, 2, White);
        art.Box(75, 86, 810, 2, accent * 0.4f);

        int step = (int)(t / 1.55f);
        // Node layout mirrors the Logic Apps designer: label, center x, top y, width, style
        (string Label, float X, float Y, float W, int Style, float LinkX, float LinkY)[] nodes =
        [
            ("WHEN A HTTP REQUEST IS RECEIVED", 480, 102, 230, 0, 480, 102),
            ("CONDITION", 480, 148, 140, 1, 480, 132),
            ("SEND MANUAL REVIEW EMAIL", 300, 216, 230, 0, 480, 178),
            ("REVIEW", 300, 264, 140, 1, 300, 246),
            ("PROCESS ORDER", 150, 334, 150, 0, 300, 294),
            ("SEND ESCALATION EMAIL", 330, 334, 190, 0, 300, 294),
            ("CHECK RESPONSE", 330, 382, 150, 1, 330, 364),
            ("PROCESS AFTER ESCALATION", 215, 450, 200, 0, 330, 412),
            ("SEND AN EMAIL", 455, 450, 150, 0, 330, 412),
            ("DEFAULT (NO ACTION)", 585, 334, 150, 2, 300, 294),
            ("PROCESS ORDER WITHOUT REVIEW", 770, 216, 220, 0, 480, 178)
        ];
        string[] chips = ["", "", "TRUE", "", "APPROVE", "ESCALATE", "", "TRUE", "FALSE", "DEFAULT", "FALSE"];
        for (int i = 0; i <= Math.Min(step, nodes.Length - 1); i++)
        {
            var n = nodes[i];
            bool placing = i == step && t - step * 1.55f < 0.7f;
            float alpha = placing ? (t - step * 1.55f) / 0.7f : 1;
            // Connector from parent anchor
            art.Line(new Vector2(n.LinkX, n.LinkY), new Vector2(n.X, n.Y - 12), 2, Muted * (0.4f * alpha));
            art.Ellipse(n.X, n.Y - 12, 4, 4, accent * (0.5f * alpha));
            if (chips[i].Length > 0)
            {
                Color chip = chips[i] is "FALSE" ? chipRed : chips[i] is "TRUE" or "APPROVE" ? chipGreen : header;
                float cw = chips[i].Length * 6 + 14;
                art.Box(n.X - cw / 2, n.Y - 9, cw, 13, chip * alpha);
                art.Text(chips[i], n.X, n.Y - 6, 1, Color.White * alpha, true);
            }
            Color body = n.Style == 1 ? header : n.Style == 2 ? new Color(26, 30, 42) : card;
            art.Box(n.X - n.W / 2, n.Y + 6, n.W, 30, body * alpha);
            art.Frame(n.X - n.W / 2, n.Y + 6, n.W, 30, (placing ? Gold : accent * 0.55f) * alpha, 2);
            art.Box(n.X - n.W / 2, n.Y + 6, 5, 30, (n.Style == 0 ? accent : Muted) * (0.8f * alpha));
            art.Text(n.Label, n.X + 2, n.Y + 17, 1, White * alpha, true);
        }
        // The ship flies in and places each action with a tractor beam
        int target = Math.Min(step, nodes.Length - 1);
        Vector2 from = target == 0 ? new Vector2(-40, 120) : new Vector2(nodes[target - 1].X, nodes[target - 1].Y - 24);
        Vector2 goal = new(nodes[target].X, nodes[target].Y - 24);
        float travel = Math.Clamp((t - target * 1.55f) / 0.7f, 0, 1);
        Vector2 ship = Vector2.Lerp(from, goal, travel) + new Vector2(0, MathF.Sin(clock * 5) * 3);
        if (travel < 1)
            art.Line(ship + new Vector2(8, 6), goal + new Vector2(0, 18), 3, Gold * 0.5f);
        art.Ship(ship, clock, size: 0.8f);
        string status = step < nodes.Length ? $"ADDING ACTION {Math.Min(step + 1, nodes.Length)} / {nodes.Length}" : "WORKFLOW COMPLETE";
        if (t > nodes.Length * 1.55f)
        {
            status = "WORKFLOW SAVED AND PUBLISHED";
            art.Frame(60, 45, 840, 442, Gold * (0.4f + 0.3f * MathF.Sin(clock * 4)), 3);
        }
        art.Text(status, 480, 500, 1, Gold, true);
    }

    private void DrawEndingInvocation(float t)
    {
        art.Box(0, 0, 960, 540, Ink * 0.78f);
        Color accent = simulation.Level.Accent;
        Panel(60, 100, 840, 340, accent);
        art.Text("POST HTTPS://APIM/MISSION-COMPLETED", 480, 122, 2, White, true);
        art.Text("API MANAGEMENT INVOKES THE INTEGRATION", 480, 148, 1, Muted, true);

        (string Label, float X, float Y)[] services =
        [
            ("API MANAGEMENT", 170, 250), ("LOGIC APP", 390, 250),
            ("BLOB STORAGE", 610, 190), ("SERVICE BUS", 610, 310), ("FUNCTION", 810, 310)
        ];
        (int From, int To, float Start, string Caption)[] hops =
        [
            (0, 1, 0.4f, "CALLING THE WORKFLOW"),
            (1, 2, 1.9f, "STORING PAYLOAD ON BLOB"),
            (1, 3, 3.4f, "SENDING SERVICE BUS MESSAGE"),
            (3, 4, 4.9f, "FUNCTION PICKS UP THE MESSAGE")
        ];
        foreach (var (label, x, y) in services)
        {
            art.Box(x - 75, y - 26, 150, 52, new Color(16, 39, 57));
            art.Frame(x - 75, y - 26, 150, 52, accent * 0.7f, 2);
            art.Box(x - 65, y - 8, 10, 10, accent);
            art.Text(label, x + 5, y - 3, 1, White, true);
        }
        foreach (var (from, to, _, _) in hops)
            art.Line(new Vector2(services[from].X + 75, services[from].Y),
                new Vector2(services[to].X - 75, services[to].Y), 2, Muted * 0.3f);
        string caption = "";
        foreach (var (from, to, start, text) in hops)
        {
            float progress = Math.Clamp((t - start) / 1.1f, 0, 1);
            if (t < start) continue;
            caption = text;
            Vector2 a = new(services[from].X + 75, services[from].Y);
            Vector2 b = new(services[to].X - 75, services[to].Y);
            Vector2 p = Vector2.Lerp(a, b, progress);
            if (progress < 1)
            {
                art.Ellipse(p.X, p.Y, 9, 9, Gold * 0.4f);
                art.Box(p.X - 4, p.Y - 4, 8, 8, Color.White);
            }
            else
                art.Ellipse(b.X + 8, b.Y, 6, 6, new Color(126, 255, 168) * 0.8f);
        }
        if (t >= 6.4f)
        {
            float pulse = 0.75f + 0.25f * MathF.Sin(clock * 5);
            art.Text("HTTP 200 OK", 480, 374, 4, new Color(126, 255, 168) * pulse, true);
            art.Text("COMPLETED GAME", 480, 412, 2, Gold, true);
            for (int i = 0; i < 14; i++)
            {
                float angle = i * MathHelper.TwoPi / 14 + clock;
                float len = 40 + 18 * MathF.Sin(clock * 3 + i);
                art.Box(480 + MathF.Cos(angle) * len * 3 - 2, 388 + MathF.Sin(angle) * len - 2, 4, 4,
                    (i % 2 == 0 ? Gold : accent) * 0.6f);
            }
        }
        else
        {
            art.Text(caption, 480, 374, 2, Gold, true);
        }
    }

    private void DrawEndingCredits()
    {
        Panel(120, 65, 720, 405, simulation.Level.Accent);
        art.Text("PLATFORM ONLINE", 480, 112, 4, White, true);
        art.Text("ALL NINE RESOURCES RESCUED", 480, 175, 2, simulation.Level.Accent, true);
        art.Text("OPEN TERRORMETRY IS DESTROYED. NO MORE TRACES.", 480, 226, 2, White, true);
        art.Text("THE MIGRATION IS COMPLETE. 200 OK.", 480, 255, 2, Muted, true);
        art.Text($"FINAL SCORE {simulation.Score:000000}", 480, 316, 2, Gold, true);
        art.Text("THANKS FOR PLAYING", 480, 376, 2, White, true);
        art.Text(Hint("ENTER TO RETURN TO TITLE", "TAP TO RETURN TO TITLE"), 480, 418, 1, Muted, true);
    }
}
