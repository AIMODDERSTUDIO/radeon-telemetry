/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class OverlayGear : Form
{
    internal const int ButtonSize = 26;
    internal const int Gap = 4;
    private readonly Button button;

    internal OverlayGear(Action open)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(ButtonSize, ButtonSize);
        button = new Button
        {
            Text = "\uE713", AccessibleName = "Telemetry quick settings",
            Font = new Font("Segoe MDL2 Assets", 10, FontStyle.Regular, GraphicsUnit.Point),
            Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        ApplyAppearance(FrostyAppearance.Load());
        button.Click += (sender, args) => open();
        Controls.Add(button);
    }

    internal void ApplyAppearance(FrostyAppearance appearance)
    {
        appearance.ApplyButton(button);
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get
        {
            var result = base.CreateParams;
            result.ExStyle |= 0x08000080; // No activation, tool window.
            return result;
        }
    }
}

internal sealed class QuickAppearance : Form
{
    private readonly FrostySwitch background = new FrostySwitch { Text = "Show background" };
    private readonly FrostySwitch fullscreen = new FrostySwitch { Text = "Full-screen display" };
    private readonly TrackBar opacity = new TrackBar { Minimum = 0, Maximum = 100, TickFrequency = 25, Width = 182 };
    private readonly Label percent = new Label { AutoSize = true, Margin = new Padding(4, 12, 0, 0) };

    internal bool OpenFullSettings { get; private set; }
    internal bool Accepted { get; private set; }
    internal bool DismissedByFocusLoss { get; private set; }
    internal bool ShowBackground => background.Checked;
    internal int OpacityPercent => opacity.Value;

    internal QuickAppearance(OverlayPreferences initial, Action<bool, int, bool> changed)
    {
        var appearance = FrostyAppearance.Load();
        Text = "Telemetry settings";
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(276, 158);
        appearance.ApplyWindow(this);
        background.Palette = appearance;
        fullscreen.Palette = appearance;
        opacity.BackColor = appearance.Panel;
        var rows = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 6),
            WrapContents = false, FlowDirection = FlowDirection.TopDown
        };
        Controls.Add(rows);
        background.Checked = initial.ShowBackground;
        fullscreen.Checked = initial.Fullscreen;
        opacity.Value = initial.BackgroundOpacity;
        opacity.AccessibleName = "Background opacity";
        opacity.Height = 42;
        var sliderRow = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        sliderRow.Controls.Add(opacity);
        sliderRow.Controls.Add(percent);
        rows.Controls.Add(fullscreen);
        rows.Controls.Add(background);
        rows.Controls.Add(sliderRow);
        var actions = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        var full = new Button { Text = "Full settings…", AutoSize = true };
        var done = new Button { Text = "Done", AutoSize = true };
        appearance.ApplyButton(full);
        appearance.ApplyButton(done, true);
        full.Click += (sender, args) => { OpenFullSettings = true; Close(); };
        done.Click += (sender, args) => { Accepted = true; Close(); };
        AcceptButton = done;
        actions.Controls.Add(full);
        actions.Controls.Add(done);
        rows.Controls.Add(actions);
        RefreshOpacity();
        background.CheckedChanged += (sender, args) => Apply();
        fullscreen.CheckedChanged += (sender, args) => Apply();
        opacity.ValueChanged += (sender, args) => Apply();
        Deactivate += (sender, args) =>
        {
            if (!Visible || Disposing) return;
            DismissedByFocusLoss = true;
            Close();
        };

        void Apply()
        {
            RefreshOpacity();
            changed(ShowBackground, OpacityPercent, fullscreen.Checked);
        }
    }

    private void RefreshOpacity()
    {
        opacity.Enabled = ShowBackground;
        percent.Text = OpacityPercent + "%";
    }

    internal Point Place(Rectangle gear, Rectangle screen)
    {
        int horizontal = Math.Max(screen.Left, Math.Min(screen.Right - Width, gear.Right - Width));
        int vertical = gear.Bottom + 6;
        if (vertical + Height > screen.Bottom) vertical = Math.Max(screen.Top, gear.Top - Height - 6);
        return new Point(horizontal, vertical);
    }

    protected override bool ProcessCmdKey(ref Message message, Keys key)
    {
        if (key != Keys.Escape) return base.ProcessCmdKey(ref message, key);
        Close();
        return true;
    }
}
