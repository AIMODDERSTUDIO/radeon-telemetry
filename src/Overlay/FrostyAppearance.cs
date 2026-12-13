/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class FrostyAppearance
{
    internal readonly bool Dark;
    internal readonly Color Panel, Field, Hover, Line, Text, Muted, Primary, SwitchBorder, OnPrimary;

    private const string DefaultPalette =
        "dark|#191d24|#242a33|#29323e|#3a424e|#f0f3f7|#b1bdcd|#b42328|#aa4b4d|#ffffff";
    private static readonly string SharedPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Frosty", "ModManager-2.0.0.0", "telemetry-appearance.txt");

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int bytes);

    private FrostyAppearance(string[] values, Color[] colors)
    {
        Dark = values[0] == "dark";
        Panel = colors[0]; Field = colors[1]; Hover = colors[2]; Line = colors[3]; Text = colors[4];
        Muted = colors[5]; Primary = colors[6]; SwitchBorder = colors[7]; OnPrimary = colors[8];
    }

    internal static FrostyAppearance Load()
    {
        try
        {
            if (File.Exists(SharedPath) && new FileInfo(SharedPath).Length <= 80)
                return Parse(File.ReadAllText(SharedPath)) ?? Parse(DefaultPalette);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { }
        return Parse(DefaultPalette);
    }

    internal static FrostyAppearance Parse(string value)
    {
        var fields = value.Split('|');
        if (fields.Length != 10 || (fields[0] != "dark" && fields[0] != "light")) return null;
        var colors = new Color[9];
        for (int i = 0; i < colors.Length; i++)
        {
            var field = fields[i + 1];
            int rgb;
            if (field.Length != 7 || field[0] != '#' ||
                !int.TryParse(field.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))
                return null;
            colors[i] = Color.FromArgb(unchecked((int)0xFF000000) | rgb);
        }
        return new FrostyAppearance(fields, colors);
    }

    internal void ApplyWindow(Form form)
    {
        form.BackColor = Panel;
        form.ForeColor = Text;
        form.HandleCreated += (sender, args) =>
        {
            int enabled = Dark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int));
        };
    }

    internal void ApplyButton(Button button, bool primary = false)
    {
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = primary ? Primary : Field;
        button.ForeColor = primary ? OnPrimary : Text;
        button.FlatAppearance.BorderColor = primary ? SwitchBorder : Line;
        button.FlatAppearance.MouseOverBackColor = primary ? Primary : Hover;
    }

    internal void ApplyCombo(ComboBox combo)
    {
        combo.FlatStyle = FlatStyle.Flat;
        combo.DrawMode = DrawMode.OwnerDrawFixed;
        combo.BackColor = Field;
        combo.ForeColor = Text;
        combo.DrawItem += (sender, args) =>
        {
            if (args.Index < 0) return;
            bool chosen = (args.State & DrawItemState.Selected) != 0;
            using (var fill = new SolidBrush(chosen ? Hover : Field)) args.Graphics.FillRectangle(fill, args.Bounds);
            TextRenderer.DrawText(args.Graphics, combo.Items[args.Index].ToString(), combo.Font, args.Bounds, Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            args.DrawFocusRectangle();
        };
    }
}

internal sealed class FrostySwitch : CheckBox
{
    internal FrostyAppearance Palette { private get; set; }

    internal FrostySwitch()
    {
        AutoSize = true;
        Cursor = Cursors.Hand;
        UseMnemonic = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var label = TextRenderer.MeasureText(Text ?? "", Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        return new Size(Px(40) + label.Width, Math.Max(Px(22), label.Height + Px(4)));
    }

    protected override void OnPaint(PaintEventArgs args)
    {
        var palette = Palette ?? FrostyAppearance.Load();
        using (var panel = new SolidBrush(palette.Panel))
            args.Graphics.FillRectangle(panel, ClientRectangle);
        args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        args.Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var track = new RectangleF(Px(2), (Height - Px(16)) / 2f, Px(28), Px(16));
        var radius = track.Height;
        using (var shape = new GraphicsPath())
        using (var fill = new SolidBrush(Checked && Enabled ? palette.Primary : palette.Field))
        using (var outline = new Pen(Enabled ? palette.SwitchBorder : palette.Line))
        using (var knob = new SolidBrush(Checked && Enabled ? palette.OnPrimary : palette.Muted))
        {
            shape.AddArc(track.Left, track.Top, radius, radius, 90, 180);
            shape.AddArc(track.Right - radius, track.Top, radius, radius, 270, 180);
            shape.CloseFigure();
            args.Graphics.FillPath(fill, shape);
            args.Graphics.DrawPath(outline, shape);
            args.Graphics.FillEllipse(knob, Checked ? track.Right - Px(13) : track.Left + Px(3),
                track.Top + Px(3), Px(10), Px(10));
        }
        int offset = Px(39);
        using (var label = new SolidBrush(Enabled ? palette.Text : palette.Muted))
        using (var format = new StringFormat(StringFormat.GenericTypographic)
            { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            args.Graphics.DrawString(Text, Font, label,
                new RectangleF(offset, 0, Math.Max(0, Width - offset), Height), format);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(args.Graphics, ClientRectangle, palette.Text, palette.Panel);
    }

    protected override void OnCheckedChanged(EventArgs args) { base.OnCheckedChanged(args); Invalidate(); }
    private int Px(int value) { return (int)Math.Round(value * DeviceDpi / 96d); }
}
