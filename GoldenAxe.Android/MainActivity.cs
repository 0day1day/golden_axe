using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Avalonia.Input;
using Bitmap = Android.Graphics.Bitmap;

[assembly: Application(Label = "Golden Axe", Icon = "@mipmap/icon")]

namespace GoldenAxe;

/// <summary>
/// Android host for the desktop game: shows its frame buffer and feeds it the console's buttons.
/// </summary>
[Activity(MainLauncher = true, Theme = "@android:style/Theme.Black.NoTitleBar.Fullscreen",
    ScreenOrientation = ScreenOrientation.SensorLandscape, LaunchMode = LaunchMode.SingleTask,
    // Never recreate the activity: that would restart the campaign.
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.UiMode |
        ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation)]
public sealed class MainActivity : Activity, Choreographer.IFrameCallback
{
    private const float DeadZone = 12000f / 32768; // Same stick threshold as the desktop gamepad.
    private readonly int[] m_frame = new int[ArcadeData.Width * ArcadeData.Height];
    private readonly bool[] m_stick = new bool[4];
    private Bitmap m_bitmap;
    private View m_view;
    private Campaign m_campaign;
    private long m_lastFrame;

    [DllImport("raylib")] private static extern void SuspendAudioDevice();
    [DllImport("raylib")] private static extern void ResumeAudioDevice();

    protected override void OnCreate(Bundle state)
    {
        base.OnCreate(state);
        Assembly.SetEntryAssembly(typeof(MainActivity).Assembly); // Android has none; the game asks it for its settings folder.
        ExtractAssets();
        m_bitmap = Bitmap.CreateBitmap(ArcadeData.Width, ArcadeData.Height, Bitmap.Config.Argb8888);
        m_bitmap.HasAlpha = false;
        m_campaign = new Campaign(sound: true);
        SetContentView(m_view = new GameView(this));
        Window.AddFlags(WindowManagerFlags.KeepScreenOn);
        // The simulation ticks at 60 Hz; a 120 Hz panel would only draw every frame twice.
        var attributes = Window.Attributes;
        attributes.PreferredRefreshRate = 60;
        Window.Attributes = attributes;
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (!hasFocus)
            return;
        Window.InsetsController.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
        Window.InsetsController.Hide(WindowInsets.Type.SystemBars());
    }

    protected override void OnResume()
    {
        base.OnResume();
        ResumeAudioDevice();
        m_lastFrame = 0;
        Choreographer.Instance.PostFrameCallback(this);
    }

    protected override void OnPause()
    {
        Choreographer.Instance.RemoveFrameCallback(this);
        m_campaign.ClearInput();
        SuspendAudioDevice(); // A running audio device keeps the console awake with the screen off.
        base.OnPause();
    }

    protected override void OnDestroy()
    {
        m_campaign.Dispose();
        base.OnDestroy();
    }

    public void DoFrame(long frameTimeNanos)
    {
        Choreographer.Instance.PostFrameCallback(this);
        var elapsed = m_lastFrame == 0 ? 0 : (frameTimeNanos - m_lastFrame) / 1e9;
        m_lastFrame = frameTimeNanos;
        // Vsync times wobble by a fraction of a millisecond. Fed raw into the game's 60 Hz clock, a frame now and
        // then gets no tick and the next gets two. Snap to whole refreshes (60 or 120 Hz) so every frame advances alike.
        var refreshes = Math.Round(elapsed * 120);
        if (Math.Abs(elapsed - refreshes / 120) < 0.002)
            elapsed = refreshes / 120;
        m_campaign.Update(elapsed);
        m_campaign.CopyFrame(m_frame);
        m_bitmap.SetPixels(m_frame, 0, ArcadeData.Width, 0, 0, ArcadeData.Width, ArcadeData.Height);
        m_view.Invalidate();
    }

    // Buttons by position, as on the desktop gamepad: left attacks, top jumps, right casts.
    public override bool DispatchKeyEvent(KeyEvent e)
    {
        var key = e.KeyCode switch
        {
            Keycode.ButtonX => Key.LeftCtrl,
            Keycode.ButtonY => Key.Space,
            Keycode.ButtonB => Key.Tab,
            Keycode.ButtonL1 => Key.LeftShift,
            Keycode.ButtonStart => Key.P,
            Keycode.ButtonSelect => Key.Escape,
            Keycode.DpadLeft => Key.Left,
            Keycode.DpadRight => Key.Right,
            Keycode.DpadUp => Key.Up,
            Keycode.DpadDown => Key.Down,
            _ => Key.None
        };
        if (key == Key.None || e.Action is not (KeyEventActions.Down or KeyEventActions.Up))
            return base.DispatchKeyEvent(e);
        m_campaign.SetKey(key, e.Action == KeyEventActions.Down);
        return true;
    }

    // Left stick and the D-pad when it reports as a hat. The campaign ORs these with the key events above.
    public override bool DispatchGenericMotionEvent(MotionEvent e)
    {
        if (!e.IsFromSource(InputSourceType.Joystick) || e.Action != MotionEventActions.Move)
            return base.DispatchGenericMotionEvent(e);
        var x = e.GetAxisValue(Axis.X) + e.GetAxisValue(Axis.HatX);
        var y = e.GetAxisValue(Axis.Y) + e.GetAxisValue(Axis.HatY);
        SetStick(0, Key.Left, x < -DeadZone);
        SetStick(1, Key.Right, x > DeadZone);
        SetStick(2, Key.Up, y < -DeadZone);
        SetStick(3, Key.Down, y > DeadZone);
        return true;
    }

    private void SetStick(int index, Key key, bool down)
    {
        if (m_stick[index] == down)
            return;
        m_stick[index] = down;
        m_campaign.SetGamepadKey(key, down);
    }

    /// <summary>
    /// The game reads plain files, so unpack the APK's copy once per install or update.
    /// </summary>
    private void ExtractAssets()
    {
        var stamp = Path.Combine(ArcadeData.AssetDirectory, ".stamp");
        var version = PackageManager.GetPackageInfo(PackageName, 0).LastUpdateTime.ToString();
        if (File.Exists(stamp) && File.ReadAllText(stamp) == version)
            return;
        Extract("GoldenAxe", ArcadeData.AssetDirectory);
        File.WriteAllText(stamp, version);
    }

    private void Extract(string asset, string target)
    {
        var children = Assets.List(asset);
        if (children.Length == 0)
        {
            using var input = Assets.Open(asset);
            using var output = File.Create(target);
            input.CopyTo(output);
            return;
        }
        Directory.CreateDirectory(target);
        foreach (var child in children)
            Extract($"{asset}/{child}", Path.Combine(target, child));
    }

    private sealed class GameView(MainActivity activity) : View(activity)
    {
        private readonly Android.Graphics.Paint m_paint = new() { FilterBitmap = false };
        private readonly Android.Graphics.Rect m_area = new();
        private readonly Android.Graphics.RenderNode m_enlarged = new("game");

        protected override void OnDraw(Android.Graphics.Canvas canvas)
        {
            // Fill the screen. That is rarely a whole multiple of the arcade picture, and scaling pixel art by a
            // fraction makes its pixels uneven. So enlarge to the next whole multiple off screen, then let the
            // GPU shrink that smoothly: pixels stay sharp and all the same size.
            var fit = Math.Min((float)Width / ArcadeData.Width, (float)Height / ArcadeData.Height);
            var whole = (int)Math.Ceiling(fit);
            m_area.Set(0, 0, ArcadeData.Width * whole, ArcadeData.Height * whole);
            m_enlarged.SetPosition(m_area);
            m_enlarged.SetUseCompositingLayer(true, null);
            m_enlarged.BeginRecording().DrawBitmap(activity.m_bitmap, null, m_area, m_paint);
            m_enlarged.EndRecording();
            canvas.Translate((Width - ArcadeData.Width * fit) / 2, (Height - ArcadeData.Height * fit) / 2);
            canvas.Scale(fit / whole, fit / whole);
            canvas.DrawRenderNode(m_enlarged);
        }
    }
}
