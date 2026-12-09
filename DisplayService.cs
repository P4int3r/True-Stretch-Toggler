using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TrueStretchToggle
{
    public struct DisplayModeInfo
    {
        public int Width;
        public int Height;
        public int RefreshRate;
        public bool Valid;

        public override string ToString()
        {
            return Valid ? string.Format("{0}x{1} ({2}Hz)", Width, Height, RefreshRate) : "Unknown";
        }
    }

    public class DisplaySnapshot
    {
        public DisplayModeInfo CurrentMode;
        public DisplayModeInfo NativeMode;
        public Dictionary<string, int> MaxHzByRes = new Dictionary<string, int>();
    }

    public static class DisplayService
    {
        private const int ENUM_CURRENT_SETTINGS = -1;
        private const int CDS_UPDATEREGISTRY = 0x01;
        private const int CDS_TEST = 0x02;
        private const int DISP_CHANGE_SUCCESSFUL = 0;
        private const int DISP_CHANGE_RESTART = 1;

        private const int DM_BITSPERPEL = 0x00040000;
        private const int DM_PELSWIDTH = 0x00080000;
        private const int DM_PELSHEIGHT = 0x00100000;
        private const int DM_DISPLAYFREQUENCY = 0x00400000;
        private const int DM_DISPLAYFIXEDOUTPUT = 0x20000000;
        private const int DMDFO_DEFAULT = 0;
        private const int DMDFO_STRETCH = 1;

        // Win32 QueryDisplayConfig constants (pure user32.dll, <1ms, zero WMI)
        private const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
        private const int DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_PREFERRED_MODE = 3;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_RATIONAL
        {
            public uint Numerator;
            public uint Denominator;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public DISPLAYCONFIG_RATIONAL refreshRate;
            public uint scanLineOrdering;
            [MarshalAs(UnmanagedType.Bool)]
            public bool targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_MODE_INFO
        {
            public uint infoType;
            public uint id;
            public LUID adapterId;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
            public byte[] data;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public int type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_TARGET_PREFERRED_MODE
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint width;
            public uint height;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
            public byte[] targetMode;
        }

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern int ChangeDisplaySettings(ref DEVMODE devMode, int flags);

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(
            uint flags,
            ref uint numPathArrayElements,
            [Out] DISPLAYCONFIG_PATH_INFO[] pathArray,
            ref uint numModeInfoArrayElements,
            [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
            IntPtr currentTopologyId);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_PREFERRED_MODE requestPacket);

        private static bool TryGetHardwarePreferredMode(out int prefW, out int prefH)
        {
            prefW = 0;
            prefH = 0;
            try
            {
                uint pathCount, modeCount;
                if (GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount) != 0 || pathCount == 0)
                    return false;

                var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                if (QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0)
                    return false;

                for (int i = 0; i < pathCount; i++)
                {
                    if (!paths[i].targetInfo.targetAvailable) continue;
                    var req = new DISPLAYCONFIG_TARGET_PREFERRED_MODE
                    {
                        header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
                        {
                            type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_PREFERRED_MODE,
                            size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_PREFERRED_MODE)),
                            adapterId = paths[i].targetInfo.adapterId,
                            id = paths[i].targetInfo.id
                        },
                        targetMode = new byte[48]
                    };

                    if (DisplayConfigGetDeviceInfo(ref req) == 0 && req.width >= 640 && req.height >= 480)
                    {
                        prefW = (int)req.width;
                        prefH = (int)req.height;
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static DisplayModeInfo GetCurrentMode()
        {
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm))
            {
                return new DisplayModeInfo
                {
                    Width = dm.dmPelsWidth,
                    Height = dm.dmPelsHeight,
                    RefreshRate = dm.dmDisplayFrequency,
                    Valid = true
                };
            }
            return new DisplayModeInfo { Valid = false };
        }

        // Single-pass Win32 scan + QueryDisplayConfig hardware preferred mode (<15ms, zero WMI).
        public static DisplaySnapshot GetSnapshot()
        {
            var snap = new DisplaySnapshot();
            snap.CurrentMode = GetCurrentMode();

            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

            int maxBpp = -1;
            int maxHz = -1;
            int natW = 0, natH = 0;
            long maxAreaAtMaxHz = -1;

            var bestBppByRes = new Dictionary<string, int>();
            int idx = 0;
            while (EnumDisplaySettings(null, idx, ref dm))
            {
                idx++;
                int bpp = dm.dmBitsPerPel;
                int hz = dm.dmDisplayFrequency;
                int w = dm.dmPelsWidth;
                int h = dm.dmPelsHeight;
                string key = w + "x" + h;

                int prevBpp;
                int prevHz;
                if (!bestBppByRes.TryGetValue(key, out prevBpp) || bpp > prevBpp)
                {
                    bestBppByRes[key] = bpp;
                    snap.MaxHzByRes[key] = hz;
                }
                else if (bpp == prevBpp && (!snap.MaxHzByRes.TryGetValue(key, out prevHz) || hz > prevHz))
                {
                    snap.MaxHzByRes[key] = hz;
                }

                long area = (long)w * (long)h;
                if (bpp > maxBpp || (bpp == maxBpp && hz > maxHz))
                {
                    maxBpp = bpp;
                    maxHz = hz;
                    natW = w;
                    natH = h;
                    maxAreaAtMaxHz = area;
                }
                else if (bpp == maxBpp && hz == maxHz && area > maxAreaAtMaxHz)
                {
                    natW = w;
                    natH = h;
                    maxAreaAtMaxHz = area;
                }
            }

            // Prefer true hardware preferred mode from QueryDisplayConfig (immune to overclocked/DSR custom modes)
            int prefW, prefH, prefHz;
            if (TryGetHardwarePreferredMode(out prefW, out prefH) &&
                snap.MaxHzByRes.TryGetValue(prefW + "x" + prefH, out prefHz) && prefHz > 0)
            {
                snap.NativeMode = new DisplayModeInfo
                {
                    Width = prefW,
                    Height = prefH,
                    RefreshRate = prefHz,
                    Valid = true
                };
            }
            else if (natW > 0 && natH > 0 && maxHz > 0)
            {
                snap.NativeMode = new DisplayModeInfo
                {
                    Width = natW,
                    Height = natH,
                    RefreshRate = maxHz,
                    Valid = true
                };
            }

            return snap;
        }

        public static DisplayModeInfo GetNativeMode()
        {
            return GetSnapshot().NativeMode;
        }

        // Pre-checks whether a mode exists without touching monitors or display settings.
        public static bool CheckModeAvailable(int width, int height, int preferredHz, out string error)
        {
            error = null;
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

            bool resFound = false;
            bool exactHzFound = false;
            var availableHz = new List<int>();

            int i = 0;
            while (EnumDisplaySettings(null, i, ref dm))
            {
                i++;
                if (dm.dmPelsWidth == width && dm.dmPelsHeight == height)
                {
                    resFound = true;
                    if (!availableHz.Contains(dm.dmDisplayFrequency))
                    {
                        availableHz.Add(dm.dmDisplayFrequency);
                    }
                    if (preferredHz > 0 && dm.dmDisplayFrequency == preferredHz)
                    {
                        exactHzFound = true;
                    }
                }
            }

            if (!resFound)
            {
                error = string.Format("Mode {0}x{1} is not added in Windows display modes (add it in NVIDIA Control Panel / CRU first).", width, height);
                return false;
            }

            if (preferredHz > 0 && !exactHzFound)
            {
                availableHz.Sort((a, b) => b.CompareTo(a));
                error = string.Format("{0}x{1} @ {2}Hz not available. Supported Hz: {3}Hz.",
                    width, height, preferredHz, string.Join("Hz, ", availableHz));
                return false;
            }

            return true;
        }

        public static bool SetResolution(int width, int height, int preferredHz, out string message)
        {
            return SetResolution(width, height, preferredHz, false, out message);
        }

        public static bool SetResolution(int width, int height, int preferredHz, bool preferStretch, out string message)
        {
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            DEVMODE best = new DEVMODE();
            bool found = false;
            int bestBpp = -1;
            int bestHz = -1;
            int bestFixedScore = -1;
            var availableHz = new List<int>();

            int i = 0;
            while (EnumDisplaySettings(null, i, ref dm))
            {
                i++;
                if (dm.dmPelsWidth == width && dm.dmPelsHeight == height)
                {
                    if (!availableHz.Contains(dm.dmDisplayFrequency))
                        availableHz.Add(dm.dmDisplayFrequency);

                    if (preferredHz > 0 && dm.dmDisplayFrequency != preferredHz)
                        continue;

                    int fixedScore = preferStretch
                        ? (dm.dmDisplayFixedOutput == DMDFO_STRETCH ? 2 : (dm.dmDisplayFixedOutput == DMDFO_DEFAULT ? 1 : 0))
                        : (dm.dmDisplayFixedOutput == DMDFO_DEFAULT ? 2 : 0);

                    bool better = false;
                    if (!found)
                    {
                        better = true;
                    }
                    else if (dm.dmBitsPerPel > bestBpp)
                    {
                        better = true;
                    }
                    else if (dm.dmBitsPerPel == bestBpp && dm.dmDisplayFrequency > bestHz)
                    {
                        better = true;
                    }
                    else if (dm.dmBitsPerPel == bestBpp && dm.dmDisplayFrequency == bestHz && fixedScore > bestFixedScore)
                    {
                        better = true;
                    }

                    if (better)
                    {
                        best = dm;
                        bestBpp = dm.dmBitsPerPel;
                        bestHz = dm.dmDisplayFrequency;
                        bestFixedScore = fixedScore;
                        found = true;
                    }
                }
            }

            if (!found)
            {
                if (preferredHz > 0 && availableHz.Count > 0)
                {
                    availableHz.Sort((a, b) => b.CompareTo(a));
                    message = string.Format("{0}x{1} @ {2}Hz not found. Available: {3}Hz.",
                        width, height, preferredHz, string.Join("Hz, ", availableHz));
                }
                else
                {
                    message = string.Format("Mode {0}x{1} not found in display modes (add it in NVIDIA Control Panel / CRU first).", width, height);
                }
                return false;
            }

            best.dmFields = DM_BITSPERPEL | DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY;
            if (preferStretch && best.dmDisplayFixedOutput == DMDFO_STRETCH)
            {
                best.dmFields |= DM_DISPLAYFIXEDOUTPUT;
            }

            int testRet = ChangeDisplaySettings(ref best, CDS_TEST);
            if (testRet != DISP_CHANGE_SUCCESSFUL && testRet != DISP_CHANGE_RESTART)
            {
                message = string.Format("Display driver rejected {0}x{1} @ {2}Hz (test code {3}).", best.dmPelsWidth, best.dmPelsHeight, best.dmDisplayFrequency, testRet);
                return false;
            }

            int ret = ChangeDisplaySettings(ref best, CDS_UPDATEREGISTRY);
            if (ret == DISP_CHANGE_SUCCESSFUL)
            {
                message = string.Format("Resolution set to {0}x{1} @ {2}Hz.", best.dmPelsWidth, best.dmPelsHeight, best.dmDisplayFrequency);
                return true;
            }
            if (ret == DISP_CHANGE_RESTART)
            {
                message = string.Format("Resolution set to {0}x{1} @ {2}Hz (restart required).", best.dmPelsWidth, best.dmPelsHeight, best.dmDisplayFrequency);
                return true;
            }

            message = string.Format("ChangeDisplaySettings failed with Win32 code {0}.", ret);
            return false;
        }
    }
}
