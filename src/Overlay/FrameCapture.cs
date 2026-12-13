/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

internal sealed class FrameRates
{
    internal double? Game, Generated, Displayed;
}

internal sealed class FrameCapture : IDisposable
{
    private sealed class Frame
    {
        internal long Cpu;
        internal double? Screen;
        internal bool Generated, Repeated;
    }

    private const double WindowSeconds = 2.0;
    private static readonly double TicksPerMs = Stopwatch.Frequency / 1000.0;
    private readonly object sync = new object();
    private readonly Dictionary<string, Queue<Frame>> streams = new Dictionary<string, Queue<Frame>>();
    private readonly Process process;
    private readonly string session;
    private int pidIndex = -1, chainIndex = -1, clockIndex = -1, typeIndex = -1, latencyIndex = -1, displayIndex = -1;
    private int lastColumn = -1;
    private readonly string processName;
    private string error;

    internal FrameCapture(string executable, string captureProcess)
    {
        processName = captureProcess;
        session = "SWBFII-Overlay-" + Guid.NewGuid().ToString("N");
        process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = executable,
            Arguments = "--session_name " + session + " --process_name " + processName +
                " --output_stdout --no_console_stats --v2_metrics --track_frame_type" +
                " --no_track_input --no_track_gpu --qpc_time",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        process.OutputDataReceived += (sender, evt) => ReadFrame(evt.Data);
        process.ErrorDataReceived += (sender, evt) =>
        {
            if (evt.Data != null && (evt.Data.StartsWith("error", StringComparison.OrdinalIgnoreCase)
                || evt.Data.IndexOf("access denied", StringComparison.OrdinalIgnoreCase) >= 0))
                lock (sync) error = evt.Data.Trim();
        };
        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            process.Dispose();
            process = null;
            error = "Could not start PresentMon";
        }
    }

    // Also used for replaying captured CSV in the diagnostic build.
    internal FrameCapture(string captureProcess) { processName = captureProcess; }

    internal string Status
    {
        get
        {
            lock (sync)
            {
                if (error != null) return error;
                return process != null && process.HasExited ? "Frame capture stopped" : null;
            }
        }
    }

    internal void ReadFrame(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        string[] values = line.Split(',');
        if (values[0] == "Application")
        {
            chainIndex = Array.IndexOf(values, "SwapChainAddress");
            pidIndex = Array.IndexOf(values, "ProcessID");
            clockIndex = Array.IndexOf(values, "CPUStartQPC");
            typeIndex = Array.IndexOf(values, "FrameType");
            latencyIndex = Array.IndexOf(values, "DisplayLatency");
            displayIndex = Array.IndexOf(values, "DisplayedTime");
            int[] columns = { pidIndex, chainIndex, clockIndex, typeIndex, displayIndex, latencyIndex };
            lastColumn = columns.Min() < 0 ? -1 : columns.Max();
            return;
        }
        if (!values[0].Equals(processName, StringComparison.OrdinalIgnoreCase) ||
            lastColumn < 0 || values.Length <= lastColumn) return;
        long ticks;
        if (!long.TryParse(values[clockIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks) || ticks <= 0)
            return;

        string type = values[typeIndex];
        double latency, duration;
        var frame = new Frame
        {
            Cpu = ticks,
            Generated = type == "AMD AFMF" || type == "Intel XeSS-FG",
            Repeated = type == "Repeated"
        };
        if (TryDecimal(values[displayIndex], out duration) && duration > 0 &&
            TryDecimal(values[latencyIndex], out latency) && latency >= 0)
            frame.Screen = ticks + latency * TicksPerMs;

        string key = values[pidIndex] + "/" + values[chainIndex];
        lock (sync)
        {
            Queue<Frame> frames;
            if (!streams.TryGetValue(key, out frames)) streams[key] = frames = new Queue<Frame>();
            frames.Enqueue(frame);
            while (frames.Count > 8192) frames.Dequeue();
        }
    }

    internal FrameRates ReadRates(long now, int? gamePid)
    {
        double cutoff = now - Stopwatch.Frequency * WindowSeconds;
        Frame[] stream;
        lock (sync)
        {
            foreach (var key in streams.Keys.ToArray())
            {
                var frames = streams[key];
                while (frames.Count > 0 && (frames.Peek().Screen ?? frames.Peek().Cpu) < cutoff) frames.Dequeue();
                if (frames.Count == 0) streams.Remove(key);
            }
            string prefix = gamePid.HasValue ? gamePid.Value.ToString(CultureInfo.InvariantCulture) + "/" : null;
            stream = streams.Where(pair => prefix == null || pair.Key.StartsWith(prefix, StringComparison.Ordinal))
                .Select(pair => pair.Value.ToArray())
                .OrderByDescending(frames => frames.Count(frame => frame.Screen >= cutoff))
                .ThenByDescending(frames => frames.Length).FirstOrDefault();
        }
        if (stream == null) return new FrameRates();
        var nativeTimes = stream.Where(frame => !frame.Generated && !frame.Repeated && frame.Cpu >= cutoff)
            .Select(frame => frame.Cpu).Distinct().OrderBy(time => time).ToArray();
        var displayed = stream.Where(frame => frame.Screen >= cutoff)
            .GroupBy(frame => Math.Round(frame.Screen.Value / TicksPerMs, 2))
            .Select(group => group.OrderByDescending(frame => frame.Generated).First())
            .OrderBy(frame => frame.Screen).ToArray();
        double? displaySpan = displayed.Length < 2 ? (double?)null
            : (displayed[displayed.Length - 1].Screen - displayed[0].Screen) / Stopwatch.Frequency;
        int generatedIntervals = displayed.Skip(1).Count(frame => frame.Generated);
        return new FrameRates
        {
            Game = nativeTimes.Length < 2 ||
                nativeTimes[nativeTimes.Length - 1] - nativeTimes[0] < Stopwatch.Frequency / 3
                ? (double?)null
                : (nativeTimes.Length - 1.0) * Stopwatch.Frequency / (nativeTimes[nativeTimes.Length - 1] - nativeTimes[0]),
            Displayed = displaySpan >= 0.33 ? (displayed.Length - 1.0) / displaySpan : null,
            Generated = displaySpan >= 0.33 && generatedIntervals > 0 ? generatedIntervals / displaySpan : null
        };
    }

    private static bool TryDecimal(string value, out double result)
    {
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result)
            && !double.IsNaN(result) && !double.IsInfinity(result);
    }

    public void Dispose()
    {
        if (process == null) return;
        try
        {
            if (!process.HasExited)
            {
                using (Process stop = Process.Start(new ProcessStartInfo
                {
                    FileName = process.StartInfo.FileName,
                    Arguments = "--session_name " + session + " --terminate_existing_session",
                    UseShellExecute = false,
                    CreateNoWindow = true
                }))
                {
                    if (stop != null) stop.WaitForExit(1000);
                }
                if (!process.WaitForExit(1200)) process.Kill();
            }
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
        finally { process.Dispose(); }
    }
}
