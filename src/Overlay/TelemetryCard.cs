/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Drawing;
using System.Drawing.Text;

internal static class TelemetryCard
{
    internal static readonly Color Background = Color.FromArgb(19, 26, 37);
    internal static readonly Color Muted = Color.FromArgb(172, 189, 209);
    internal static readonly Color Accent = Color.FromArgb(105, 210, 246);
    internal static readonly string[] Names = { "Hotspot", "Game FPS", "Generated FPS", "Displayed FPS" };
    private static readonly string[] HorizontalNames = { "HOTSPOT", "GAME FPS", "GEN FPS", "DISPLAY FPS" };
    private const int HorizontalCellWidth = 76;

    internal static Size Measure(OverlayPreferences prefs, bool showStatus)
    {
        int count = CountVisibleCounters(prefs);
        bool row = prefs.Layout == OverlayPreferences.OverlayLayout.Row;
        int width = row ? count * HorizontalCellWidth + 12 : 153;
        if (showStatus) width = Math.Max(width, 180);
        int height = (row ? 48 : 12 + count * 23) + (showStatus ? 16 : 0);
        return new Size(Scale(prefs, width), Scale(prefs, height));
    }

    internal static void Draw(Graphics graphics, Rectangle bounds, OverlayPreferences prefs, string[] values, string status, bool moving = false)
    {
        bool row = prefs.Layout == OverlayPreferences.OverlayLayout.Row;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var text = new SolidBrush(prefs.TextColor))
        using (var accent = new SolidBrush(prefs.AccentColor))
        using (var label = new Font("Segoe UI", Scale(prefs, 10), FontStyle.Regular, GraphicsUnit.Pixel))
        using (var counterLabel = new Font(label, prefs.BoldLabels ? FontStyle.Bold : FontStyle.Regular))
        using (var number = new Font("Segoe UI Semibold", Scale(prefs, row ? 20 : 17), FontStyle.Regular, GraphicsUnit.Pixel))
        using (var left = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap })
        using (var centered = new StringFormat(left) { Alignment = StringAlignment.Center })
        using (var right = new StringFormat(left) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
        using (var footer = new StringFormat(left) { Trimming = StringTrimming.EllipsisCharacter })
        {
            DrawBackground(graphics, bounds, prefs, accent, 2, moving);
            int cell = 0;
            float middleCell = (CountVisibleCounters(prefs) - 1) / 2f;
            for (int i = 0; i < Names.Length; i++)
            {
                if ((prefs.VisibleCounters & (1 << i)) == 0) continue;
                if (row)
                {
                    float center = bounds.Left + bounds.Width / 2f + Scale(prefs, HorizontalCellWidth) * (cell - middleCell);
                    int labelTop = bounds.Top + Scale(prefs, 7);
                    graphics.DrawString(HorizontalNames[i], counterLabel, text, new PointF(center, labelTop), centered);
                    graphics.DrawString(values[i], number, accent, new PointF(center, labelTop + Scale(prefs, 12)), centered);
                }
                else
                {
                    int x = bounds.Left + Scale(prefs, 9);
                    int y = bounds.Top + Scale(prefs, 6 + cell * 23);
                    graphics.DrawString(Names[i], counterLabel, text, new PointF(x, y + Scale(prefs, 4)), left);
                    int numericRight = bounds.Right - Scale(prefs, 31);
                    string value = values[i];
                    bool showDegrees = i == 0 && value.EndsWith(" °C", StringComparison.Ordinal);
                    if (showDegrees) value = value.Substring(0, value.Length - 3);
                    graphics.DrawString(value, number, accent,
                        new RectangleF(x, y, numericRight - x, Scale(prefs, 21)), right);
                    if (showDegrees)
                        graphics.DrawString("°C", label, accent, new PointF(numericRight + Scale(prefs, 5), y + Scale(prefs, 4)), left);
                }
                cell++;
            }
            if (status.Length > 0)
                graphics.DrawString(status, label, text,
                    new RectangleF(bounds.Left + Scale(prefs, 9), bounds.Bottom - Scale(prefs, 17),
                        bounds.Width - Scale(prefs, 18), Scale(prefs, 15)), footer);
        }
    }

    internal static void DrawFullscreen(Graphics graphics, Rectangle bounds, OverlayPreferences prefs, string[] values, string status)
    {
        int count = CountVisibleCounters(prefs);
        if (count == 0) return;
        int columns = bounds.Width >= bounds.Height * 2.6f ? count
            : bounds.Width >= bounds.Height * 1.15f ? Math.Min(2, count) : 1;
        int rows = (count + columns - 1) / columns;
        float margin = Math.Min(bounds.Width, bounds.Height) * 0.055f;
        float footerRoom = string.IsNullOrEmpty(status) ? 0 : margin * 1.15f;
        var area = RectangleF.Inflate(bounds, -margin, -margin);
        area.Height -= footerRoom;
        float cellWidth = area.Width / columns;
        float cellHeight = area.Height / rows;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var text = new SolidBrush(prefs.TextColor))
        using (var accent = new SolidBrush(prefs.AccentColor))
        using (var center = new StringFormat(StringFormat.GenericTypographic)
            { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
        using (var footer = new StringFormat(center) { Trimming = StringTrimming.EllipsisCharacter })
        using (var label = FitFont(graphics, "Segoe UI", prefs.BoldLabels ? FontStyle.Bold : FontStyle.Regular,
            "Generated FPS", cellWidth * 0.86f, cellHeight * 0.15f, center))
        using (var number = FitFont(graphics, "Segoe UI Semibold", FontStyle.Regular,
            (prefs.VisibleCounters & 1) != 0 ? "0000 °C" : "0000", cellWidth * 0.86f, cellHeight * 0.52f, center))
        {
            DrawBackground(graphics, bounds, prefs, accent, Math.Max(1, margin / 12), false);
            float labelHeight = label.GetHeight(graphics), numberHeight = number.GetHeight(graphics);
            float gap = cellHeight * 0.02f;
            int index = 0;
            for (int i = 0; i < Names.Length; i++)
            {
                if ((prefs.VisibleCounters & (1 << i)) == 0) continue;
                int row = index / columns;
                int rowCount = Math.Min(columns, count - row * columns);
                float x = area.Left + area.Width / 2 + (index % columns - (rowCount - 1) / 2f) * cellWidth;
                float y = area.Top + (row + 0.5f) * cellHeight - (labelHeight + gap + numberHeight) / 2;
                graphics.DrawString(Names[i], label, text, new PointF(x, y), center);
                graphics.DrawString(values[i], number, accent, new PointF(x, y + labelHeight + gap), center);
                index++;
            }
            if (footerRoom > 0)
            {
                using (var statusFont = new Font("Segoe UI", Math.Max(1, margin * 0.42f), GraphicsUnit.Pixel))
                    graphics.DrawString(status, statusFont, text,
                        new RectangleF(area.Left, area.Bottom, area.Width, footerRoom), footer);
            }
        }
    }

    private static Font FitFont(Graphics graphics, string family, FontStyle style, string example,
        float width, float height, StringFormat format)
    {
        using (var probe = new Font(family, 100, style, GraphicsUnit.Pixel))
        {
            float ratio = graphics.MeasureString(example, probe, PointF.Empty, format).Width / probe.Size;
            return new Font(family, Math.Max(1, Math.Min(width / ratio, height)), style, GraphicsUnit.Pixel);
        }
    }

    private static void DrawBackground(Graphics graphics, Rectangle bounds, OverlayPreferences prefs, Brush accent,
        float lineWidth, bool moving)
    {
        int opacity = prefs.ShowBackground ? (int)Math.Round(prefs.BackgroundOpacity * 255.0 / 100) : 0;
        if (moving) opacity = Math.Max(opacity, 185);
        if (opacity == 0) return;
        using (var background = new SolidBrush(Color.FromArgb(opacity, prefs.BackgroundColor)))
            graphics.FillRectangle(background, bounds);
        graphics.FillRectangle(accent, bounds.Left, bounds.Top, bounds.Width, lineWidth);
    }

    private static int CountVisibleCounters(OverlayPreferences prefs)
    {
        int count = 0;
        for (int i = 0; i < Names.Length; i++)
            if ((prefs.VisibleCounters & (1 << i)) != 0) count++;
        return count;
    }

    private static int Scale(OverlayPreferences prefs, int length)
    {
        return (int)Math.Round(length * (prefs.Size == OverlayPreferences.OverlaySize.Large ? 1.5
            : prefs.Size == OverlayPreferences.OverlaySize.Medium ? 1.23 : 1.0));
    }
}
