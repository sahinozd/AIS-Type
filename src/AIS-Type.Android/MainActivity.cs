using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;

namespace AisType;

[Activity(
    Label = "AIS-Type",
    MainLauncher = true,
    Icon = "@mipmap/icon",
    RoundIcon = "@mipmap/icon",
    Theme = "@style/AisTheme.Splash",
    AlwaysRetainTaskState = true,
    LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout)]
public sealed class MainActivity : AndroidGameActivity
{
    private AisGame? game;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // Draw beside the camera cutout too, so the whole width of the screen is used
        if (OperatingSystem.IsAndroidVersionAtLeast(28) && Window?.Attributes is { } attributes)
        {
            attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
            Window.Attributes = attributes;
        }
        game = new AisGame();
        SetContentView((View)game.Services.GetService(typeof(View))!);
        HideSystemBars();
        // Back goes to the game, which decides what it means on each screen
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new BackToGame(game));
        game.Run();
    }

    // Before Android 13 the system calls this for Back instead
    public override void OnBackPressed() => game?.RequestBack();

    private sealed class BackToGame(AisGame game) : Java.Lang.Object, Android.Window.IOnBackInvokedCallback
    {
        public void OnBackInvoked() => game.RequestBack();
    }

    // Back on the title screen finishes the activity. The process ends here, before MonoGame's own
    // shutdown, which can hang; the run is already saved when each mission starts.
    protected override void OnDestroy()
    {
        if (IsFinishing) Process.KillProcess(Process.MyPid());
        base.OnDestroy();
    }

    // Android shows the bars again after a dialog, a notification pull-down or switching apps
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus) HideSystemBars();
    }

    // Immersive full screen: the status and navigation bars stay hidden until swiped in from an edge
    private void HideSystemBars()
    {
        if (Window == null) return;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            // Android 15 and newer always draw edge to edge; older versions must be asked to
            if (!OperatingSystem.IsAndroidVersionAtLeast(35)) Window.SetDecorFitsSystemWindows(false);
            if (Window.InsetsController is { } controller)
            {
                controller.Hide(WindowInsets.Type.SystemBars());
                controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
            }
        }
        else
        {
#pragma warning disable CA1422 // The replacement above needs Android 11; this path serves older versions
            Window.DecorView.SystemUiFlags = SystemUiFlags.ImmersiveSticky | SystemUiFlags.Fullscreen |
                SystemUiFlags.HideNavigation | SystemUiFlags.LayoutStable | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation;
#pragma warning restore CA1422
        }
    }
}
