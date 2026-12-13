/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Drawing;
using System.IO;
internal static class VerifyPreferences
{
    static void Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string file = Path.Combine(dir, "settings.txt");
        try
        {
            var p = new OverlayPreferences(file);
            p.VisibleCounters = 5;
            p.AutoStart = false;
            p.BackgroundOpacity = 63;
            p.Display = "Example monitor";
            p.SetPosition(new Rectangle(-1920, 0, 1920, 1080), new Rectangle(-100, 0, 100, 50));
            p.Save();
            p.BoldLabels = true;
            p.Save();
            var saved = new OverlayPreferences(file);
            if (saved.AutoStart || !saved.BoldLabels || saved.VisibleCounters != 5 ||
                saved.BackgroundOpacity != 63 || saved.Display != p.Display ||
                saved.Position(new Rectangle(-800, 0, 800, 600), new Size(100, 50)) != new Point(-100, 0))
                throw new Exception("Preference round trip failed");
            File.WriteAllText(file, "bad\nbad\n3\n-2\nScreen\n0\nbad");
            var invalid = new OverlayPreferences(file);
            if (invalid.VisibleCounters != 15 || !invalid.AutoStart || invalid.Anchor != new PointF(1, 0))
                throw new Exception("Invalid preferences replaced defaults");
            Console.WriteLine("Preferences, repeat saves, display anchoring and invalid values passed.");
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
            if (Directory.Exists(dir)) Directory.Delete(dir);
        }
    }
}
