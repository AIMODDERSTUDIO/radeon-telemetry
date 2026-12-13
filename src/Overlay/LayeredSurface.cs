/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

internal static class LayeredSurface
{
    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public uint HeaderSize;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPixelsPerMeter, YPixelsPerMeter;
        public uint ColorsUsed, ColorsImportant;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BlendFunction
    {
        public byte Operation, Flags, Opacity, AlphaFormat;
    }

    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr item);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint colors,
        out IntPtr bits, IntPtr section, uint offset);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr displayDc, ref Point position, ref Size size,
        IntPtr sourceDc, ref Point source, uint key, ref BlendFunction blend, uint flags);

    internal static void Present(IntPtr window, Rectangle bounds, Action<Graphics> draw)
    {
        IntPtr displayDc = GetDC(IntPtr.Zero);
        IntPtr sourceDc = IntPtr.Zero, dib = IntPtr.Zero, previous = IntPtr.Zero;
        if (displayDc == IntPtr.Zero) throw new InvalidOperationException("Could not open the display surface.");
        try
        {
            sourceDc = CreateCompatibleDC(displayDc);
            if (sourceDc == IntPtr.Zero) throw new InvalidOperationException("Could not create the overlay surface.");
            var info = new BitmapInfo { HeaderSize = 40, Width = bounds.Width, Height = -bounds.Height, Planes = 1, BitCount = 32 };
            IntPtr bits;
            dib = CreateDIBSection(displayDc, ref info, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero) throw new InvalidOperationException("Could not allocate the overlay surface.");
            using (var bitmap = new Bitmap(bounds.Width, bounds.Height, bounds.Width * 4, PixelFormat.Format32bppPArgb, bits))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                draw(graphics);
                graphics.Flush();
            }
            previous = SelectObject(sourceDc, dib);
            if (previous == IntPtr.Zero || previous == new IntPtr(-1)) throw new InvalidOperationException("Could not select the overlay surface.");
            var location = bounds.Location;
            var size = bounds.Size;
            var origin = Point.Empty;
            var blend = new BlendFunction { Opacity = 255, AlphaFormat = 1 };
            if (!UpdateLayeredWindow(window, displayDc, ref location, ref size, sourceDc, ref origin, 0, ref blend, 2))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not draw the telemetry overlay.");
        }
        finally
        {
            if (previous != IntPtr.Zero && previous != new IntPtr(-1)) SelectObject(sourceDc, previous);
            if (dib != IntPtr.Zero) DeleteObject(dib);
            if (sourceDc != IntPtr.Zero) DeleteDC(sourceDc);
            ReleaseDC(IntPtr.Zero, displayDc);
        }
    }
}
