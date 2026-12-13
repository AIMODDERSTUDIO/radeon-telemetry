/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    internal const string Game = "starwarsbattlefrontii";
    private const string SettingsRequest = "Local\\SWBFII.Telemetry.OpenLiveSettings";

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--diagnostics")
        {
            Diagnostics(args);
            return;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 0 && args[0] == "--settings")
        {
            if (EventWaitHandle.TryOpenExisting(SettingsRequest, EventWaitHandleRights.Modify, out var request))
            {
                using (request) request.Set();
                return;
            }
            bool startOverlay;
            using (var settings = new TelemetrySettings())
                startOverlay = settings.ShowDialog() == DialogResult.OK
                    && new OverlayPreferences(OverlayPreferences.UserPath).AutoStart;
            if (startOverlay)
            {
                var games = Process.GetProcessesByName(Game);
                if (games.Length > 0)
                    using (Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--autostart") { UseShellExecute = false })) { }
                foreach (var game in games) game.Dispose();
            }
            return;
        }
        bool autoLaunched = args.Length > 0 && args[0] == "--autostart";
        bool first;
        using (var instance = new Mutex(true, "Local\\SWBFII.Telemetry.Overlay", out first))
        {
            if (!first)
            {
                if (autoLaunched) return;
                MessageBox.Show("The overlay is already running. Look for its icon in the Windows notification area.",
                    "Battlefront II telemetry", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var settingsRequest = new EventWaitHandle(false, EventResetMode.AutoReset, SettingsRequest))
            using (var overlay = new Overlay(autoLaunched, settingsRequest: settingsRequest))
            using (var context = new ApplicationContext())
            {
                overlay.FormClosed += (sender, evt) => context.ExitThread();
                Application.Run(context);
            }
        }
    }

    private static void Diagnostics(string[] args)
    {
        string processName = args.Length > 1 ? args[1] : Game + ".exe";
        using (var output = args.Length > 2 ? File.CreateText(args[2]) : Console.Out)
        using (var gpu = new RadeonHotspot())
        using (var capture = new FrameCapture(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PresentMon.exe"), processName))
        {
            for (int sample = 0; sample < 7; sample++)
            {
                Thread.Sleep(550);
                var fps = capture.ReadRates(Stopwatch.GetTimestamp(), null);
                output.WriteLine("{0}, hotspot {1:0.0}, rendered {2:0.0}, generated {3:0.0}, displayed {4:0.0} {5}",
                    gpu.Status, gpu.Read(), fps.Game, fps.Generated, fps.Displayed, capture.Status);
                output.Flush();
            }
        }
    }

}

internal sealed class Overlay : Form
{
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    private const int MoveHotkey = 1;

    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    private readonly NotifyIcon tray = new NotifyIcon();
    private readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
    private readonly string settingsPath;
    private readonly OverlayPreferences prefs;
    private OverlayPreferences previewPrefs;
    private readonly RadeonHotspot hotspot = new RadeonHotspot();
    private readonly FrameCapture capture;
    private readonly ToolStripMenuItem preview;
    private readonly ToolStripMenuItem move;
    private readonly OverlayGear gear;
    private QuickAppearance quickAppearance;
    private bool editingFullSettings;
    private bool moving;
    private bool fullscreenActive;
    private string displayedOn;
    private Rectangle overlayBounds;
    private string lastFullscreenFrame;
    private Rectangle lastFullscreenBounds;
    private Point? dragStart;
    private Point dragOrigin;
    private Screen moveScreen;
    private IntPtr resumeGame;
    private double? degrees;
    private FrameRates rates = new FrameRates();
    private IntPtr gameWindow;
    private int? gamePid;
    private int nextPoll = Environment.TickCount;
    private string footer = "";
    private bool resourcesDisposed;
    private readonly bool autoLaunched;
    private readonly Stopwatch uptime = Stopwatch.StartNew();
    private double? lastGameSeen;

    internal Overlay(bool autoLaunched, string settingsPath = null, EventWaitHandle settingsRequest = null)
    {
        this.autoLaunched = autoLaunched;
        this.settingsPath = settingsPath ?? OverlayPreferences.UserPath;
        prefs = new OverlayPreferences(this.settingsPath);
        var presentMon = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PresentMon.exe");
        capture = new FrameCapture(presentMon, Program.Game + ".exe");
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        Size = TelemetryCard.Measure(prefs, false);
        overlayBounds = new Rectangle(Point.Empty, Size);

        tray.Text = "AMD Telemetry Plugin";
        tray.Icon = SystemIcons.Information;
        tray.ContextMenuStrip = trayMenu;
        gear = new OverlayGear(OpenQuickAppearance);
        trayMenu.Items.Add("Settings…", null, (sender, evt) => OpenFullSettings());
        move = new ToolStripMenuItem("Move overlay") { CheckOnClick = true, ShortcutKeyDisplayString = "Alt+T" };
        trayMenu.Items.Add(move);
        preview = new ToolStripMenuItem("Show on desktop") { CheckOnClick = true };
        preview.CheckedChanged += (sender, evt) => UpdateMetrics();
        move.CheckedChanged += (sender, evt) => SetMoveMode();
        trayMenu.Items.Add(preview);
        trayMenu.Items.Add("Copy current readings", null, (sender, evt) => CopyReadings());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Exit", null, (sender, evt) => Application.ExitThread());
        tray.DoubleClick += (sender, evt) => preview.Checked = !preview.Checked;
        tray.Visible = true;
        // Register the shortcut even while the overlay is hidden.
        var window = Handle;
        timer.Interval = 250;
        timer.Tick += (sender, evt) =>
        {
            UpdateMetrics();
            if (settingsRequest != null && settingsRequest.WaitOne(0))
                OpenFullSettings(GetForegroundWindow() == gameWindow ? gameWindow : IntPtr.Zero);
        };
        timer.Start();
        UpdateMetrics();
    }

    protected override bool ShowWithoutActivation { get { return !moving; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var result = base.CreateParams;
            result.ExStyle |= 0x80 | 0x80000; // Tool window, per-pixel alpha.
            if (!moving) result.ExStyle |= 0x08000000 | 0x20; // No activation, click through.
            return result;
        }
    }

    protected override void OnHandleCreated(EventArgs args)
    {
        base.OnHandleCreated(args);
        lastFullscreenFrame = null;
        // MOD_ALT | MOD_NOREPEAT, VK_T.
        RegisterHotKey(Handle, MoveHotkey, 0x4001, 0x54);
    }

    protected override void OnHandleDestroyed(EventArgs args)
    {
        if (IsHandleCreated) UnregisterHotKey(Handle, MoveHotkey);
        base.OnHandleDestroyed(args);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x84 && !moving)
        {
            message.Result = new IntPtr(-1); // HTTRANSPARENT
            return;
        }
        if (message.Msg == 0x0312 && message.WParam.ToInt32() == MoveHotkey)
        {
            if (editingFullSettings) return;
            quickAppearance?.Close();
            move.Checked = !move.Checked;
            return;
        }
        base.WndProc(ref message);
    }

    protected override bool ProcessCmdKey(ref Message message, Keys keyData)
    {
        if (moving && keyData == Keys.Escape)
        {
            move.Checked = false;
            return true;
        }
        return base.ProcessCmdKey(ref message, keyData);
    }

    private void SetMoveMode()
    {
        moving = move.Checked;
        if (moving) quickAppearance?.Close();
        move.Text = moving ? "Lock overlay" : "Move overlay";
        Cursor = moving ? Cursors.SizeAll : Cursors.Default;
        if (moving)
        {
            resumeGame = GetForegroundWindow() == gameWindow ? gameWindow : IntPtr.Zero;
            moveScreen = Visible ? FindScreen(displayedOn) ?? Screen.FromRectangle(overlayBounds) : Screen.FromPoint(Cursor.Position);
        }
        else { dragStart = null; Capture = false; }
        if (IsHandleCreated) RecreateHandle();
        UpdateMetrics();
        if (moving) Activate();
        else if (resumeGame != IntPtr.Zero)
        {
            SetForegroundWindow(resumeGame);
            resumeGame = IntPtr.Zero;
        }
    }

    private void OpenQuickAppearance()
    {
        if (quickAppearance != null) { quickAppearance.Close(); return; }
        if (moving || editingFullSettings || !Visible) return;
        IntPtr restore = GetForegroundWindow() == gameWindow ? gameWindow : IntPtr.Zero;
        var draft = new OverlayPreferences(settingsPath);
        string activeDisplay = displayedOn ?? Screen.FromRectangle(overlayBounds).DeviceName;
        bool originalFullscreen = draft.Fullscreen;
        string originalDisplay = draft.Display;
        var popup = new QuickAppearance(draft, (showBackground, opacity, fullscreen) =>
        {
            draft.ShowBackground = showBackground;
            draft.BackgroundOpacity = opacity;
            draft.Fullscreen = fullscreen;
            draft.Display = fullscreen && !originalFullscreen ? activeDisplay : originalDisplay;
            previewPrefs = draft;
            UpdateMetrics();
        });
        bool originalBackground = draft.ShowBackground;
        int originalOpacity = draft.BackgroundOpacity;
        quickAppearance = popup;
        popup.Location = popup.Place(gear.Bounds, Screen.FromRectangle(gear.Bounds).WorkingArea);
        popup.FormClosed += (sender, args) =>
        {
            quickAppearance = null;
            if (resourcesDisposed) return;
            if (popup.OpenFullSettings)
            {
                BeginInvoke(new Action(() => OpenFullSettings(restore, draft)));
                return;
            }
            if (popup.Accepted && (draft.ShowBackground != originalBackground || draft.BackgroundOpacity != originalOpacity ||
                draft.Fullscreen != originalFullscreen))
                SaveQuickAppearance(draft);
            previewPrefs = null;
            prefs.Reload();
            if (!popup.DismissedByFocusLoss && restore != IntPtr.Zero) SetForegroundWindow(restore);
            UpdateMetrics();
        };
        popup.Show();
        popup.Activate();
    }

    private void SaveQuickAppearance(OverlayPreferences draft)
    {
        // Retain other changes made in Frosty while the quick controls were open.
        var saved = new OverlayPreferences(settingsPath)
        {
            ShowBackground = draft.ShowBackground,
            BackgroundOpacity = draft.BackgroundOpacity,
            Fullscreen = draft.Fullscreen
        };
        if (draft.Fullscreen) saved.Display = draft.Display;
        try { saved.Save(); }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            tray.ShowBalloonTip(2500, tray.Text, "Could not save the appearance.", ToolTipIcon.Warning);
        }
    }

    private void OpenFullSettings(IntPtr restore = default(IntPtr), OverlayPreferences draft = null)
    {
        if (editingFullSettings) return;
        quickAppearance?.Close();
        if (moving) move.Checked = false;
        editingFullSettings = true;
        try
        {
            string activeDisplay = Visible ? displayedOn : null;
            using (var settings = new TelemetrySettings(settingsPath, initialValues: draft, overlayDisplay: activeDisplay, previewChanged: updated =>
            {
                previewPrefs = updated;
                UpdateMetrics();
            }) { TopMost = true })
            {
                UpdateMetrics();
                settings.ShowDialog();
            }
        }
        finally
        {
            editingFullSettings = false;
            previewPrefs = null;
            prefs.Reload();
            if (restore != IntPtr.Zero) SetForegroundWindow(restore);
            UpdateMetrics();
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs args)
    {
        base.OnMouseCaptureChanged(args);
        if (!Capture) dragStart = null;
    }

    protected override void OnMouseDown(MouseEventArgs args)
    {
        base.OnMouseDown(args);
        if (!moving || args.Button != MouseButtons.Left) return;
        dragStart = Cursor.Position;
        dragOrigin = overlayBounds.Location;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs args)
    {
        base.OnMouseMove(args);
        if (!dragStart.HasValue) return;
        Point cursor = Cursor.Position;
        overlayBounds.Location = new Point(dragOrigin.X + cursor.X - dragStart.Value.X, dragOrigin.Y + cursor.Y - dragStart.Value.Y);
        RenderOverlay();
    }

    protected override void OnMouseUp(MouseEventArgs args)
    {
        base.OnMouseUp(args);
        if (!dragStart.HasValue || args.Button != MouseButtons.Left) return;
        dragStart = null;
        Capture = false;
        var screen = Screen.FromPoint(Cursor.Position);
        prefs.SetPosition(Rectangle.Inflate(screen.Bounds, -14, -14), new Rectangle(overlayBounds.Location, WithGear(overlayBounds.Size)));
        prefs.Display = screen.DeviceName;
        try { prefs.Save(); }
        catch (IOException) { tray.ShowBalloonTip(2500, tray.Text, "Could not save the position.", ToolTipIcon.Warning); }
        catch (UnauthorizedAccessException) { tray.ShowBalloonTip(2500, tray.Text, "Could not save the position.", ToolTipIcon.Warning); }
        move.Checked = false;
    }

    private static Size WithGear(Size card) => new Size(card.Width + OverlayGear.ButtonSize + OverlayGear.Gap, card.Height);

    private void UpdateMetrics()
    {
        if (unchecked(Environment.TickCount - nextPoll) >= 0)
        {
            nextPoll = unchecked(Environment.TickCount + 1000);
            gameWindow = IntPtr.Zero;
            gamePid = null;
            var games = Process.GetProcessesByName(Program.Game);
            foreach (var game in games)
            {
                using (game)
                {
                    if (gameWindow != IntPtr.Zero || game.MainWindowHandle == IntPtr.Zero) continue;
                    gameWindow = game.MainWindowHandle;
                    gamePid = game.Id;
                }
            }
            degrees = hotspot.Read();
            if (!moving) prefs.Reload();
            gear.ApplyAppearance(FrostyAppearance.Load());
            double seconds = uptime.Elapsed.TotalSeconds;
            if (games.Length > 0) lastGameSeen = seconds;
            if (autoLaunched && games.Length == 0 && (lastGameSeen.HasValue ? seconds - lastGameSeen.Value > 15 : seconds > 300))
            {
                Application.ExitThread();
                return;
            }
        }
        uint focusedPid;
        GetWindowThreadProcessId(GetForegroundWindow(), out focusedPid);
        bool gameFocused = gamePid.HasValue && gamePid.Value == focusedPid;
        var settings = previewPrefs ?? prefs;
        var gameScreen = gameWindow != IntPtr.Zero ? Screen.FromHandle(gameWindow) : null;
        var savedScreen = FindScreen(settings.Display);
        bool onSeparateScreen = savedScreen != null && gameScreen != null && savedScreen.DeviceName != gameScreen.DeviceName;
        bool editing = quickAppearance != null || editingFullSettings;
        if (settings.VisibleCounters == 0 ||
            !gameFocused && !onSeparateScreen && !preview.Checked && !moving && !editing)
        {
            lastFullscreenFrame = null;
            if (Visible) Hide();
            if (gear.Visible) gear.Hide();
            return;
        }
        rates = gamePid.HasValue ? capture.ReadRates(Stopwatch.GetTimestamp(), gamePid) : new FrameRates();
        footer = moving ? "Drag to place the overlay" : capture.Status ?? (!gamePid.HasValue ? "Waiting for Battlefront II"
            : rates.Game.HasValue ? "" : "Waiting for frame data");
        if (!dragStart.HasValue)
        {
            var screen = moving ? moveScreen : savedScreen ?? ((gameFocused || editing) ? gameScreen : null)
                ?? Screen.FromPoint(Cursor.Position);
            displayedOn = screen.DeviceName;
            // A missing target falls back to a compact card so it cannot cover the game.
            fullscreenActive = !moving && settings.Fullscreen && savedScreen != null;
            if (fullscreenActive) overlayBounds = screen.Bounds;
            else
            {
                var size = TelemetryCard.Measure(settings, footer.Length > 0);
                var location = settings.Position(Rectangle.Inflate(screen.Bounds, -14, -14), WithGear(size));
                overlayBounds = new Rectangle(location, size);
            }
        }
        if (!Visible) Show();
        RenderOverlay();
        if (moving || editingFullSettings)
        {
            if (gear.Visible) gear.Hide();
        }
        else
        {
            gear.Location = fullscreenActive
                ? new Point(overlayBounds.Right - gear.Width - 14, overlayBounds.Top + 14)
                : new Point(overlayBounds.Right + OverlayGear.Gap, overlayBounds.Top);
            if (!gear.Visible) gear.Show();
        }
    }

    private static string Format(double? value, string unit)
    {
        return value.HasValue ? value.Value.ToString("0", CultureInfo.CurrentCulture) + unit : "—";
    }

    private static Screen FindScreen(string display)
    {
        return string.IsNullOrEmpty(display) ? null : Screen.AllScreens.FirstOrDefault(screen => screen.DeviceName == display);
    }

    private void RenderOverlay()
    {
        string[] values = { Format(degrees, " °C"), Format(rates.Game, ""), Format(rates.Generated, ""), Format(rates.Displayed, "") };
        var settings = previewPrefs ?? prefs;
        // Pass both dashboard and card sizes to the layered window directly. Form.Bounds can clamp to the primary display.
        var area = new Rectangle(Point.Empty, overlayBounds.Size);
        if (fullscreenActive)
        {
            string frame = string.Join("\n", string.Join("|", values), footer, settings.VisibleCounters,
                settings.TextColor.ToArgb(), settings.AccentColor.ToArgb(), settings.BackgroundColor.ToArgb(),
                settings.ShowBackground ? settings.BackgroundOpacity : 0, settings.BoldLabels);
            if (frame == lastFullscreenFrame && overlayBounds == lastFullscreenBounds) return;
            LayeredSurface.Present(Handle, overlayBounds,
                graphics => TelemetryCard.DrawFullscreen(graphics, area, settings, values, footer));
            lastFullscreenFrame = frame;
            lastFullscreenBounds = overlayBounds;
            return;
        }
        lastFullscreenFrame = null;
        LayeredSurface.Present(Handle, overlayBounds, graphics => TelemetryCard.Draw(graphics, area, settings, values, footer, moving));
    }

    private void CopyReadings()
    {
        var current = capture.ReadRates(Stopwatch.GetTimestamp(), gamePid);
        string text = string.Join(Environment.NewLine, new[]
        {
            "Battlefront II Telemetry", hotspot.Status + " hotspot: " + Format(degrees, " °C"),
            "Game FPS: " + Format(current.Game, ""),
            "Generated FPS: " + Format(current.Generated, ""),
            "Displayed FPS: " + Format(current.Displayed, ""),
            capture.Status ?? "A dash means no current measurement."
        });
        try { Clipboard.SetText(text); }
        catch (ExternalException) { tray.ShowBalloonTip(2000, "Battlefront II Telemetry", "Clipboard is busy. Try again.", ToolTipIcon.Info); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !resourcesDisposed)
        {
            resourcesDisposed = true;
            timer.Dispose();
            quickAppearance?.Dispose();
            gear.Dispose();
            tray.Visible = false;
            tray.Dispose();
            trayMenu.Dispose();
            capture.Dispose();
            hotspot.Dispose();
        }
        base.Dispose(disposing);
    }
}
