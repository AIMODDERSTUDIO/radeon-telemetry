/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Drawing;
using System.Globalization;
using System.IO;

internal sealed class OverlayPreferences
{
    private readonly string path;
    internal enum OverlaySize { Small, Medium, Large }
    internal enum OverlayLayout { Row, Stack }

    internal OverlaySize Size = OverlaySize.Small;
    internal OverlayLayout Layout = OverlayLayout.Row;
    internal PointF Anchor = new PointF(1, 0);
    internal string Display = "";
    internal int VisibleCounters = 15;
    internal bool AutoStart = true;
    internal Color TextColor = Color.FromArgb(237, 242, 250);
    internal Color AccentColor = Color.FromArgb(105, 210, 246);
    internal Color BackgroundColor = Color.FromArgb(19, 26, 37);
    internal bool ShowBackground = true;
    internal int BackgroundOpacity = 100;
    internal bool BoldLabels;
    internal bool Fullscreen;
    internal static string UserPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SWBFII Telemetry", "overlay-settings.txt");

    internal OverlayPreferences(string path, bool load = true)
    {
        this.path = path;
        if (load) Reload();
    }

    internal void Reload()
    {
        try
        {
            if (!File.Exists(path)) return;
            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 5) return;
            OverlaySize size;
            OverlayLayout layout;
            float x, y;
            if (Enum.TryParse(lines[0], out size) && Enum.IsDefined(typeof(OverlaySize), size)) Size = size;
            if (Enum.TryParse(lines[1], out layout) && Enum.IsDefined(typeof(OverlayLayout), layout)) Layout = layout;
            if (TryAnchor(lines[2], out x) && TryAnchor(lines[3], out y)) Anchor = new PointF(x, y);
            Display = lines[4];
            int mask;
            if (lines.Length > 5 && int.TryParse(lines[5], out mask) && mask >= 1 && mask <= 15) VisibleCounters = mask;
            bool autoStart;
            if (lines.Length > 6 && bool.TryParse(lines[6], out autoStart)) AutoStart = autoStart;
            if (lines.Length > 7) TextColor = ReadColor(lines[7], TextColor);
            if (lines.Length > 8) AccentColor = ReadColor(lines[8], AccentColor);
            if (lines.Length > 9) BackgroundColor = ReadColor(lines[9], BackgroundColor);
            bool background;
            if (lines.Length > 10 && bool.TryParse(lines[10], out background)) ShowBackground = background;
            int opacity;
            if (lines.Length > 11 && int.TryParse(lines[11], NumberStyles.None, CultureInfo.InvariantCulture, out opacity)
                && opacity <= 100) BackgroundOpacity = opacity;
            bool boldLabels;
            if (lines.Length > 12 && bool.TryParse(lines[12], out boldLabels)) BoldLabels = boldLabels;
            Fullscreen = lines.Length > 13 && bool.TryParse(lines[13], out bool fullscreen) && fullscreen;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static bool TryAnchor(string text, out float value)
    {
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && value >= 0 && value <= 1;
    }

    private static string WriteColor(Color color)
    {
        return (color.ToArgb() & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);
    }

    private static Color ReadColor(string text, Color fallback)
    {
        int rgb;
        return text.Length == 6 && int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb)
            ? Color.FromArgb(unchecked((int)0xFF000000) | rgb) : fallback;
    }

    internal void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var contents = new[]
        {
            Size.ToString(), Layout.ToString(), Anchor.X.ToString("R", CultureInfo.InvariantCulture),
            Anchor.Y.ToString("R", CultureInfo.InvariantCulture), Display, VisibleCounters.ToString(CultureInfo.InvariantCulture),
            AutoStart.ToString(), WriteColor(TextColor), WriteColor(AccentColor), WriteColor(BackgroundColor),
            ShowBackground.ToString(), BackgroundOpacity.ToString(CultureInfo.InvariantCulture), BoldLabels.ToString(),
            Fullscreen.ToString()
        };
        string pending = path + "." + Guid.NewGuid().ToString("N") + ".new";
        try
        {
            File.WriteAllLines(pending, contents);
            if (File.Exists(path)) File.Replace(pending, path, null);
            else File.Move(pending, path);
        }
        finally { if (File.Exists(pending)) File.Delete(pending); }
    }

    internal Point Position(Rectangle area, Size size)
    {
        return new Point(area.Left + (int)Math.Round(Room(area.Width, size.Width) * Anchor.X),
            area.Top + (int)Math.Round(Room(area.Height, size.Height) * Anchor.Y));
    }

    internal void SetPosition(Rectangle area, Rectangle bounds)
    {
        Anchor = new PointF(Fraction(bounds.Left - area.Left, Room(area.Width, bounds.Width)),
            Fraction(bounds.Top - area.Top, Room(area.Height, bounds.Height)));
    }

    private static int Room(int available, int size) { return Math.Max(0, available - size); }
    private static float Fraction(int position, int room)
    {
        return room == 0 ? 0 : Math.Max(0, Math.Min(1, (float)position / room));
    }
}
