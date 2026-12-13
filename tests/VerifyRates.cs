/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Diagnostics;
using System.Globalization;

internal static class VerifyRates
{
    private static void Near(string metric, double? value, double expected)
    {
        if (!value.HasValue || Math.Abs(value.Value - expected) > 1.5)
            throw new InvalidOperationException(metric + " was " + value + ", expected " + expected);
    }

    private static void Main()
    {
        using (var capture = new FrameCapture("starwarsbattlefrontii.exe"))
        {
            capture.ReadFrame("Application,ProcessID,SwapChainAddress,FrameType,CPUStartQPC,DisplayLatency,DisplayedTime");
            long start = Stopwatch.GetTimestamp();
            for (int index = 0; index < 120; index++)
            {
                long stamp = start + index * Stopwatch.Frequency / 60;
                var cpu = stamp.ToString(CultureInfo.InvariantCulture);
                capture.ReadFrame("starwarsbattlefrontii.exe,42,0x1,Application," + cpu + ",4,8.3333");
                capture.ReadFrame("starwarsbattlefrontii.exe,42,0x1,AMD AFMF," + cpu + ",12.3333,8.3333");
                if (index % 4 == 0)
                    capture.ReadFrame("starwarsbattlefrontii.exe,42,0x2,Application," + cpu + ",NA,NA");
            }
            long end = start + Stopwatch.Frequency * 2;
            FrameRates rates = capture.ReadRates(end, 42);
            Near("Game FPS", rates.Game, 60);
            Near("Generated FPS", rates.Generated, 60);
            Near("Displayed FPS", rates.Displayed, 120);
            if (capture.ReadRates(end, 31).Game.HasValue)
                throw new InvalidOperationException("Wrong process supplied readings");
            if (capture.ReadRates(end + Stopwatch.Frequency * 3, 42).Displayed.HasValue)
                throw new InvalidOperationException("Stale frames supplied readings");
            for (int index = 0; index < 120; index++)
            {
                long stamp = end + Stopwatch.Frequency * 4 + index * Stopwatch.Frequency / 60;
                capture.ReadFrame("starwarsbattlefrontii.exe,42,0x1,Application," + stamp + ",NA,NA");
            }
            rates = capture.ReadRates(end + Stopwatch.Frequency * 6, 42);
            Near("Game FPS with dropped frames", rates.Game, 60);
            if (rates.Generated.HasValue || rates.Displayed.HasValue)
                throw new InvalidOperationException("Unreported generation or undisplayed frames were counted");
            Console.WriteLine("Frame classification, swap chains, PID filtering, dropped frames and stale samples passed.");
        }
    }
}
