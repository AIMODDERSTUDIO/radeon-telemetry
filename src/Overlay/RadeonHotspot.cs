/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Runtime.InteropServices;

// AMD ADLX Windows C ABI. Interface method indices follow the SDK headers.
internal sealed partial class RadeonHotspot : IDisposable
{
    private const int SystemGetGpus = 1, SystemGetMonitoring = 9;
    private const int ReleaseInterface = 1, ListSize = 3, ListGetGpu = 11;
    private const int GpuName = 7, GpuVram = 11;
    private const int GetCurrentGpuMetrics = 18, GetHotspotTemperature = 8;

    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ADLXQueryFullVersion(out ulong version);
    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ADLXInitialize(ulong version, out IntPtr system);
    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ADLXTerminate();

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetInterface(IntPtr self, out IntPtr target);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint GetSize(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetItem(IntPtr self, uint index, out IntPtr target);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetUInt(IntPtr self, out uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetDouble(IntPtr self, out double value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetMetrics(IntPtr self, IntPtr gpu, out IntPtr target);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int Release(IntPtr self);

    private bool initialized;
    private IntPtr gpu, monitoring;
    private GetMetrics readMetrics;
    internal string Name { get; private set; }
    internal string Status { get; private set; }

    internal RadeonHotspot(bool requireHotspot = true)
    {
        try
        {
            ulong version;
            IntPtr system;
            if (ADLXQueryFullVersion(out version) != 0 || ADLXInitialize(version, out system) != 0)
            {
                Status = "AMD metrics unavailable";
                return;
            }
            initialized = true;
            if (!TrySelectGpu(system, requireHotspot))
            {
                Status = requireHotspot ? "No Radeon hotspot sensor" : "No supported Radeon GPU";
                return;
            }
            Status = Name;
        }
        catch (DllNotFoundException) { Status = "AMD metrics driver unavailable"; }
        catch (EntryPointNotFoundException) { Status = "AMD metrics API unavailable"; }
    }

    private bool TrySelectGpu(IntPtr system, bool requireHotspot)
    {
        if (Method<GetInterface>(system, SystemGetMonitoring)(system, out monitoring) != 0) return false;
        readMetrics = Method<GetMetrics>(monitoring, GetCurrentGpuMetrics);
        IntPtr list;
        if (Method<GetInterface>(system, SystemGetGpus)(system, out list) != 0) return false;
        try
        {
            uint maxVram = 0;
            uint count = Method<GetSize>(list, ListSize)(list);
            GetItem item = Method<GetItem>(list, ListGetGpu);
            for (uint index = 0; index < count; index++)
            {
                IntPtr device;
                if (item(list, index, out device) != 0) continue;
                try
                {
                    uint vram;
                    if (Method<GetUInt>(device, GpuVram)(device, out vram) != 0 || vram < maxVram
                        || (requireHotspot && !ReadHotspot(device).HasValue)) continue;
                    IntPtr name;
                    Name = Method<GetInterface>(device, GpuName)(device, out name) == 0
                        ? Marshal.PtrToStringAnsi(name) : "AMD Radeon";
                    ReleaseObject(ref gpu);
                    gpu = device;
                    device = IntPtr.Zero;
                    maxVram = vram;
                }
                finally { ReleaseObject(ref device); }
            }
        }
        finally { ReleaseObject(ref list); }
        return gpu != IntPtr.Zero;
    }

    internal double? Read() { return gpu == IntPtr.Zero ? (double?)null : ReadHotspot(gpu); }

    private double? ReadHotspot(IntPtr device)
    {
        IntPtr sample;
        if (readMetrics(monitoring, device, out sample) != 0 || sample == IntPtr.Zero) return null;
        try
        {
            double degrees;
            int result = Method<GetDouble>(sample, GetHotspotTemperature)(sample, out degrees);
            return result == 0 && degrees > 0 && degrees < 150 ? degrees : (double?)null;
        }
        finally { ReleaseObject(ref sample); }
    }

    private static T Method<T>(IntPtr instance, int index) where T : class
    {
        IntPtr address = Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), index * IntPtr.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
    }

    private static void ReleaseObject(ref IntPtr value)
    {
        if (value == IntPtr.Zero) return;
        Method<Release>(value, ReleaseInterface)(value);
        value = IntPtr.Zero;
    }

    public void Dispose()
    {
        ReleaseObject(ref gpu);
        ReleaseObject(ref monitoring);
        if (initialized) ADLXTerminate();
        initialized = false;
    }
}
