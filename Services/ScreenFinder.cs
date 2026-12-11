using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Screen = System.Windows.Forms.Screen;

namespace TempOverlay.Services;

// Laptopun kendi ekranı olmayan (HDMI/DisplayPort ile takılı) monitörü bulur.
// "Primary" bilgisine güvenemeyiz: Windows'ta harici monitör ana ekran yapılmış olabilir.
public static class ScreenFinder
{
    // Harici monitörü döner; yoksa null (o zaman overlay gizlenir).
    public static Screen? FindExternalScreen()
    {
        HashSet<string> externalNames = GetExternalDeviceNames();

        // Birden fazla harici varsa ana olmayanı tercih et (false, true'dan önce sıralanır).
        return Screen.AllScreens
            .Where(s => externalNames.Contains(s.DeviceName))
            .OrderBy(s => s.Primary)
            .FirstOrDefault();
    }

    // Windows'a "hangi ekran hangi kabloyla bağlı" diye sorar; dahili olmayanların adlarını (ör. \\.\DISPLAY5) toplar.
    private static HashSet<string> GetExternalDeviceNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Önce kaç kayıt geleceğini öğren, sonra o boyutta dizi açıp bilgileri iste.
        if (GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint pathCount, out uint modeCount) != 0)
        {
            return names;
        }

        var paths = new PathInfo[pathCount];
        var modes = new ModeInfo[modeCount];
        if (QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0)
        {
            return names;
        }

        foreach (PathInfo path in paths.Take((int)pathCount))
        {
            // Laptop paneli "dahili" (internal/embedded) bağlantı türüyle görünür; onları atla.
            uint tech = path.TargetOutputTechnology;
            if (tech is OUTPUT_INTERNAL or OUTPUT_DISPLAYPORT_EMBEDDED or OUTPUT_UDI_EMBEDDED)
            {
                continue;
            }

            // Bu bağlantının Windows'taki ekran adını (\\.\DISPLAYn) iste; Screen.DeviceName ile aynı biçim.
            var source = new SourceDeviceName
            {
                Type = DEVICE_INFO_GET_SOURCE_NAME,
                Size = (uint)Marshal.SizeOf<SourceDeviceName>(),
                AdapterIdLow = path.SourceAdapterIdLow,
                AdapterIdHigh = path.SourceAdapterIdHigh,
                Id = path.SourceId,
            };
            if (DisplayConfigGetDeviceInfo(ref source) == 0)
            {
                names.Add(source.ViewGdiDeviceName);
            }
        }

        return names;
    }

    // ---- Windows API tanımları (user32.dll). Alan sırası ve boyutları Windows'taki C yapılarıyla birebir aynı olmalı. ----

    private const uint QDC_ONLY_ACTIVE_PATHS = 0x2;
    private const uint DEVICE_INFO_GET_SOURCE_NAME = 1;
    private const uint OUTPUT_INTERNAL = 0x80000000;
    private const uint OUTPUT_DISPLAYPORT_EMBEDDED = 11;
    private const uint OUTPUT_UDI_EMBEDDED = 13;

    // DISPLAYCONFIG_PATH_INFO: bir "kaynak (ekran kartı çıkışı) → hedef (monitör)" bağlantısı. 72 bayt.
    [StructLayout(LayoutKind.Sequential)]
    private struct PathInfo
    {
        public uint SourceAdapterIdLow;
        public int SourceAdapterIdHigh;
        public uint SourceId;
        public uint SourceModeInfoIdx;
        public uint SourceStatusFlags;
        public uint TargetAdapterIdLow;
        public int TargetAdapterIdHigh;
        public uint TargetId;
        public uint TargetModeInfoIdx;
        public uint TargetOutputTechnology; // HDMI, DisplayPort, dahili...
        public uint TargetRotation;
        public uint TargetScaling;
        public uint TargetRefreshNumerator;
        public uint TargetRefreshDenominator;
        public uint TargetScanLineOrdering;
        public int TargetAvailable;
        public uint TargetStatusFlags;
        public uint Flags;
    }

    // DISPLAYCONFIG_MODE_INFO: içini kullanmıyoruz, sadece doğru boyutta (64 bayt) yer ayırıyoruz.
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    private struct ModeInfo
    {
    }

    // DISPLAYCONFIG_SOURCE_DEVICE_NAME: kaynağın \\.\DISPLAYn adını döner.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SourceDeviceName
    {
        public uint Type;
        public uint Size;
        public uint AdapterIdLow;
        public int AdapterIdHigh;
        public uint Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string ViewGdiDeviceName;
    }

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, [Out] PathInfo[] pathArray,
        ref uint numModeInfoArrayElements, [Out] ModeInfo[] modeInfoArray, IntPtr currentTopologyId);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref SourceDeviceName requestPacket);
}
