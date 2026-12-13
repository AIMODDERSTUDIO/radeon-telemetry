/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class TelemetrySettings : Form
{
    private readonly OverlayPreferences prefs;
    private readonly string settingsPath;
    private readonly FrostyAppearance appearance;
    private readonly Action<OverlayPreferences> previewChanged;
    private readonly string overlayDisplay;
    private readonly ComboBox size = new ComboBox(), layout = new ComboBox(), position = new ComboBox();
    private readonly FrostySwitch autoStart = new FrostySwitch { Text = "Show telemetry when launching a Battlefront II pack" };
    private readonly FrostySwitch[] counters = new FrostySwitch[4];
    private readonly FrostySwitch boldLabels = new FrostySwitch { Text = "Bold labels" };
    private readonly FrostySwitch fullscreen = new FrostySwitch { Text = "Full-screen display" };
    private readonly Button textColor = new Button(), accentColor = new Button(), backgroundColor = new Button();
    private readonly FrostySwitch showBackground = new FrostySwitch { Text = "Show background" };
    private readonly TrackBar backgroundOpacity = new TrackBar { Minimum = 0, Maximum = 100, TickFrequency = 25, SmallChange = 1, LargeChange = 10, Width = 210 };
    private readonly Label opacityPercent = new Label { AutoSize = true, Margin = new Padding(8, 11, 0, 0) };
    private readonly Panel preview = new SamplePreviewSurface { Dock = DockStyle.Fill, MinimumSize = new Size(0, 155) };
    private static readonly string[] Example = { "72 °C", "83", "79", "162" };

    internal TelemetrySettings() : this(OverlayPreferences.UserPath) {}

    internal TelemetrySettings(string settingsPath, FrostyAppearance appearance = null,
        OverlayPreferences initialValues = null, Action<OverlayPreferences> previewChanged = null, string overlayDisplay = null)
    {
        this.settingsPath = settingsPath;
        this.overlayDisplay = overlayDisplay;
        this.appearance = appearance ?? FrostyAppearance.Load();
        prefs = initialValues ?? new OverlayPreferences(settingsPath);
        Text = "AMD Telemetry Plugin";
        Font = new Font("Segoe UI", 10);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(670, 615);
        MinimumSize = new Size(675, 650);
        this.appearance.ApplyWindow(this);
        preview.BackColor = this.appearance.Field;
        backgroundOpacity.BackColor = this.appearance.Panel;
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, AutoScroll = true };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(body);
        AddChoice(body, "Size", size, new[] { "Small", "Medium", "Large" }, (int)prefs.Size);
        AddChoice(body, "Layout", layout, new[] { "Horizontal row", "Vertical stack" }, (int)prefs.Layout);
        int selected = 9;
        for (int index = 0; index < 9; index++)
            if (PositionAt(index) == prefs.Anchor) selected = index;
        AddChoice(body, "Position", position, new[] { "Top left", "Top center", "Top right", "Center left", "Center", "Center right",
            "Bottom left", "Bottom center", "Bottom right", "Custom position" }, selected);

        body.Controls.Add(TitleLabel("Counters"), 0, 3);
        var checkRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        body.Controls.Add(checkRow, 1, 3);
        for (int i = 0; i < counters.Length; i++)
        {
            counters[i] = new FrostySwitch { Palette = this.appearance, Text = TelemetryCard.Names[i],
                Checked = (prefs.VisibleCounters & (1 << i)) != 0 };
            counters[i].CheckedChanged += ChangePreview;
            checkRow.Controls.Add(counters[i]);
        }
        autoStart.Palette = this.appearance;
        autoStart.Checked = prefs.AutoStart;
        body.Controls.Add(autoStart, 0, 4);
        body.SetColumnSpan(autoStart, 2);
        var colors = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        colors.Controls.Add(textColor);
        colors.Controls.Add(accentColor);
        colors.Controls.Add(backgroundColor);
        SetColorButton(textColor, "Text", prefs.TextColor);
        SetColorButton(accentColor, "Accent", prefs.AccentColor);
        SetColorButton(backgroundColor, "Background", prefs.BackgroundColor);
        body.Controls.Add(TitleLabel("Colors"), 0, 5);
        body.Controls.Add(colors, 1, 5);
        var background = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        showBackground.Palette = this.appearance;
        showBackground.Margin = new Padding(3, 8, 4, 0);
        showBackground.Text = "Show";
        showBackground.AccessibleName = "Show background";
        background.Controls.Add(showBackground);
        background.Controls.Add(backgroundOpacity);
        background.Controls.Add(opacityPercent);
        body.Controls.Add(TitleLabel("Background"), 0, 6);
        body.Controls.Add(background, 1, 6);
        showBackground.Checked = prefs.ShowBackground;
        backgroundOpacity.Value = prefs.BackgroundOpacity;
        showBackground.CheckedChanged += (sender, args) => UpdateBackgroundControls();
        backgroundOpacity.ValueChanged += (sender, args) => UpdateBackgroundControls();
        backgroundOpacity.AccessibleName = "Background opacity";
        UpdateBackgroundControls();
        boldLabels.Palette = this.appearance;
        boldLabels.Checked = prefs.BoldLabels;
        boldLabels.CheckedChanged += ChangePreview;
        fullscreen.Palette = this.appearance;
        fullscreen.Checked = prefs.Fullscreen;
        var styleOptions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = Padding.Empty };
        styleOptions.Controls.Add(boldLabels);
        styleOptions.Controls.Add(fullscreen);
        body.Controls.Add(styleOptions, 1, 7);
        var previewLabel = TitleLabel("Sample preview");
        body.Controls.Add(previewLabel, 0, 8);
        body.SetColumnSpan(previewLabel, 2);
        body.Controls.Add(preview, 0, 9);
        body.SetColumnSpan(preview, 2);
        for (int i = 0; i < 9; i++) body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var moveHint = TitleLabel("Press Alt+T to move the overlay while it’s running.");
        body.Controls.Add(moveHint, 0, 10);
        body.SetColumnSpan(moveHint, 2);
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "Save", AutoSize = true, MinimumSize = new Size(90, 32) };
        var cancel = new Button { Text = "Cancel", AutoSize = true, MinimumSize = new Size(90, 32), DialogResult = DialogResult.Cancel };
        this.appearance.ApplyButton(save, true);
        this.appearance.ApplyButton(cancel);
        save.Click += (sender, args) => Save();
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        body.Controls.Add(buttons, 0, 11);
        body.SetColumnSpan(buttons, 2);
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        AcceptButton = save;
        CancelButton = cancel;
        size.SelectedIndexChanged += ChangePreview;
        layout.SelectedIndexChanged += ChangePreview;
        position.SelectedIndexChanged += ChangePreview;
        fullscreen.CheckedChanged += (sender, args) => UpdateDisplayControls();
        preview.Paint += DrawPreview;
        ResizeEnd += (sender, args) => preview.Invalidate();
        UpdateDisplayControls();
        this.previewChanged = previewChanged;
    }

    private static Label TitleLabel(string text)
    {
        return new Label { Text = text, AutoSize = true, Margin = new Padding(3, 8, 3, 5) };
    }

    private void AddChoice(TableLayoutPanel table, string name, ComboBox list, string[] options, int selected)
    {
        var row = table.Controls.Count / 2;
        table.Controls.Add(TitleLabel(name), 0, row);
        list.DropDownStyle = ComboBoxStyle.DropDownList;
        list.Width = 230;
        list.Items.AddRange(options);
        list.SelectedIndex = selected;
        appearance.ApplyCombo(list);
        table.Controls.Add(list, 1, row);
    }

    private static PointF PositionAt(int index) { return new PointF((index % 3) * 0.5f, (index / 3) * 0.5f); }
    private void ChangePreview(object sender, EventArgs args)
    {
        preview.Invalidate();
        previewChanged?.Invoke(Values(SelectedCounters()));
    }

    private void SetColorButton(Button button, string name, Color color)
    {
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = appearance.Line;
        button.AutoSize = true;
        button.AccessibleName = name + " color";
        void Display(Color value)
        {
            button.Text = name + "  #" + (value.ToArgb() & 0xFFFFFF).ToString("X6");
            button.BackColor = value;
            button.ForeColor = value.GetBrightness() < 0.5 ? Color.White : Color.Black;
        }
        Display(color);
        button.Click += (sender, args) =>
        {
            Color original = button.BackColor;
            void PreviewColor(Color value)
            {
                if (button.BackColor.ToArgb() == value.ToArgb()) return;
                Display(value);
                ChangePreview(sender, args);
            }
            using (var picker = new LiveColorDialog(original, PreviewColor))
                PreviewColor(picker.ShowDialog(this) == DialogResult.OK ? picker.Color : original);
        };
    }

    private sealed class LiveColorDialog : ColorDialog
    {
        private const int InitDialog = 0x0110;
        private const int Destroy = 0x0002;
        // RGB edit controls in the standard Windows color dialog.
        private const int RedField = 706, GreenField = 707, BlueField = 708;

        [DllImport("user32.dll")]
        private static extern uint GetDlgItemInt(IntPtr dialog, int controlId,
            [MarshalAs(UnmanagedType.Bool)] out bool parsed, bool signed);

        private readonly Timer sampleTimer = new Timer { Interval = 25 };
        private readonly Action<Color> changed;
        private IntPtr window;

        internal LiveColorDialog(Color initial, Action<Color> changed)
        {
            Color = initial;
            FullOpen = true;
            this.changed = changed;
            sampleTimer.Tick += (sender, args) => Sample();
        }

        protected override IntPtr HookProc(IntPtr handle, int message, IntPtr wParam, IntPtr lParam)
        {
            IntPtr result = base.HookProc(handle, message, wParam, lParam);
            if (message == InitDialog)
            {
                window = handle;
                sampleTimer.Start();
            }
            else if (message == Destroy)
            {
                sampleTimer.Stop();
                window = IntPtr.Zero;
            }
            return result;
        }

        private void Sample()
        {
            if (window == IntPtr.Zero) return;
            uint red = GetDlgItemInt(window, RedField, out bool redValid, false);
            uint green = GetDlgItemInt(window, GreenField, out bool greenValid, false);
            uint blue = GetDlgItemInt(window, BlueField, out bool blueValid, false);
            if (redValid && greenValid && blueValid && red <= 255 && green <= 255 && blue <= 255)
                changed(Color.FromArgb((int)red, (int)green, (int)blue));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) sampleTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    private void UpdateBackgroundControls()
    {
        backgroundColor.Enabled = backgroundOpacity.Enabled = showBackground.Checked;
        opacityPercent.Text = backgroundOpacity.Value + "% opacity";
        ChangePreview(this, EventArgs.Empty);
    }

    private void UpdateDisplayControls()
    {
        size.Enabled = layout.Enabled = position.Enabled = !fullscreen.Checked;
        ChangePreview(this, EventArgs.Empty);
    }

    private int SelectedCounters()
    {
        int mask = 0;
        for (int i = 0; i < counters.Length; i++) if (counters[i].Checked) mask |= 1 << i;
        return mask;
    }

    private OverlayPreferences Values(int mask)
    {
        string display = prefs.Display;
        if (fullscreen.Checked && !prefs.Fullscreen)
            display = overlayDisplay ?? (string.IsNullOrEmpty(display) ? Screen.FromControl(this).DeviceName : display);
        return new OverlayPreferences(settingsPath, false)
        {
            Size = (OverlayPreferences.OverlaySize)size.SelectedIndex,
            Layout = (OverlayPreferences.OverlayLayout)layout.SelectedIndex,
            Anchor = position.SelectedIndex == 9 ? prefs.Anchor : PositionAt(position.SelectedIndex),
            Display = display,
            VisibleCounters = mask,
            AutoStart = autoStart.Checked,
            TextColor = textColor.BackColor,
            AccentColor = accentColor.BackColor,
            BackgroundColor = backgroundColor.BackColor,
            ShowBackground = showBackground.Checked,
            BackgroundOpacity = backgroundOpacity.Value,
            BoldLabels = boldLabels.Checked,
            Fullscreen = fullscreen.Checked
        };
    }

    private void DrawPreview(object sender, PaintEventArgs args)
    {
        using (var tiles = new System.Drawing.Drawing2D.HatchBrush(System.Drawing.Drawing2D.HatchStyle.LargeCheckerBoard,
            appearance.Line, preview.BackColor))
            args.Graphics.FillRectangle(tiles, preview.ClientRectangle);
        var mask = SelectedCounters();
        if (mask == 0)
        {
            TextRenderer.DrawText(args.Graphics, "Select a counter to preview it.", Font, preview.ClientRectangle,
                appearance.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        var settings = Values(mask);
        var area = preview.ClientRectangle;
        if (settings.Fullscreen)
        {
            var screen = Screen.AllScreens.FirstOrDefault(candidate => candidate.DeviceName == settings.Display)
                ?? Screen.FromControl(this);
            var space = Rectangle.Inflate(area, -8, -8);
            if (space.Width <= 0 || space.Height <= 0) return;
            float scale = Math.Min((float)space.Width / screen.Bounds.Width, (float)space.Height / screen.Bounds.Height);
            var scaled = new Size(Math.Max(1, (int)(screen.Bounds.Width * scale)), Math.Max(1, (int)(screen.Bounds.Height * scale)));
            var center = new Point(area.Left + (area.Width - scaled.Width) / 2, area.Top + (area.Height - scaled.Height) / 2);
            TelemetryCard.DrawFullscreen(args.Graphics, new Rectangle(center, scaled), settings, Example, "");
            return;
        }
        var size = TelemetryCard.Measure(settings, false);
        var origin = new Point(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2);
        TelemetryCard.Draw(args.Graphics, new Rectangle(origin, size), settings, Example, "");
    }

    private sealed class SamplePreviewSurface : Panel
    {
        internal SamplePreviewSurface()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        }
    }

    private void Save()
    {
        var mask = SelectedCounters();
        if (mask == 0)
        {
            MessageBox.Show(this, "Select at least one counter.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            Values(mask).Save();
            DialogResult = DialogResult.OK;
        }
        catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException)
        {
            MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
