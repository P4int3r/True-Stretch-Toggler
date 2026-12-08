using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace TrueStretchToggle
{
    public class MonitorInfo
    {
        public string Name { get; set; }
        public string InstanceId { get; set; }
        public bool IsDisabled { get; set; }
    }

    public class MonitorOpResult
    {
        public string Level { get; set; } // "OK", "SKIP", "ERR"
        public string Message { get; set; }
    }

    public static class MonitorService
    {
        private static readonly Guid GUID_DEVCLASS_MONITOR = new Guid("4d36e96e-e325-11ce-bfc1-08002be10318");

        private const uint DIGCF_PRESENT = 0x00000002;
        private const uint SPDRP_DEVICEDESC = 0x00000000;
        private const uint SPDRP_FRIENDLYNAME = 0x0000000C;

        private const uint DIF_PROPERTYCHANGE = 0x00000012;
        private const uint DICS_ENABLE = 0x00000001;
        private const uint DICS_DISABLE = 0x00000002;
        private const uint DICS_FLAG_GLOBAL = 0x00000001;

        private const uint DN_HAS_PROBLEM = 0x00000400;
        private const uint CM_PROB_DISABLED = 0x00000016;

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_CLASSINSTALL_HEADER
        {
            public uint cbSize;
            public uint InstallFunction;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_PROPCHANGE_PARAMS
        {
            public SP_CLASSINSTALL_HEADER ClassInstallHeader;
            public uint StateChange;
            public uint Scope;
            public uint HwProfile;
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(
            ref Guid ClassGuid,
            string Enumerator,
            IntPtr hwndParent,
            uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(
            IntPtr DeviceInfoSet,
            uint MemberIndex,
            ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceRegistryProperty(
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData,
            uint Property,
            out uint PropertyRegDataType,
            byte[] PropertyBuffer,
            uint PropertyBufferSize,
            out uint RequiredSize);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInstanceId(
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData,
            StringBuilder DeviceInstanceId,
            int DeviceInstanceIdSize,
            out int RequiredSize);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiSetClassInstallParams(
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData,
            ref SP_PROPCHANGE_PARAMS ClassInstallParams,
            uint ClassInstallParamsSize);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiCallClassInstaller(
            uint InstallFunction,
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_DevNode_Status(
            out uint pulStatus,
            out uint pulProblemNumber,
            uint dnDevInst,
            uint ulFlags);

        private static string GetDeviceStringProperty(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfoData, uint property)
        {
            uint regType, required;
            byte[] buffer = new byte[512];
            if (SetupDiGetDeviceRegistryProperty(devInfoSet, ref devInfoData, property, out regType, buffer, (uint)buffer.Length, out required))
            {
                string val = Encoding.Unicode.GetString(buffer, 0, (int)required).TrimEnd('\0');
                if (!string.IsNullOrWhiteSpace(val)) return val;
            }
            return null;
        }

        private static string GetDeviceInstanceId(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfoData)
        {
            var sb = new StringBuilder(512);
            int required;
            if (SetupDiGetDeviceInstanceId(devInfoSet, ref devInfoData, sb, sb.Capacity, out required))
            {
                return sb.ToString();
            }
            return "";
        }

        private static bool IsDevNodeDisabled(uint devInst)
        {
            uint status, problem;
            if (CM_Get_DevNode_Status(out status, out problem, devInst, 0) == 0)
            {
                return (status & DN_HAS_PROBLEM) != 0 && problem == CM_PROB_DISABLED;
            }
            return false;
        }

        public static List<MonitorInfo> GetPresentMonitors()
        {
            var list = new List<MonitorInfo>();
            Guid monitorGuid = GUID_DEVCLASS_MONITOR;
            IntPtr devInfoSet = SetupDiGetClassDevs(ref monitorGuid, null, IntPtr.Zero, DIGCF_PRESENT);
            if (devInfoSet == IntPtr.Zero || devInfoSet == new IntPtr(-1))
            {
                return list;
            }

            try
            {
                uint index = 0;
                while (true)
                {
                    SP_DEVINFO_DATA devData = new SP_DEVINFO_DATA();
                    devData.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                    if (!SetupDiEnumDeviceInfo(devInfoSet, index, ref devData))
                    {
                        break;
                    }
                    index++;

                    string name = GetDeviceStringProperty(devInfoSet, ref devData, SPDRP_FRIENDLYNAME);
                    if (string.IsNullOrEmpty(name))
                    {
                        name = GetDeviceStringProperty(devInfoSet, ref devData, SPDRP_DEVICEDESC);
                    }
                    string instanceId = GetDeviceInstanceId(devInfoSet, ref devData);
                    if (string.IsNullOrEmpty(name)) name = instanceId;

                    list.Add(new MonitorInfo
                    {
                        Name = name,
                        InstanceId = instanceId,
                        IsDisabled = IsDevNodeDisabled(devData.DevInst)
                    });
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(devInfoSet);
            }

            return list;
        }

        public static List<MonitorOpResult> SetAllPresentMonitors(bool enable, out bool anyChanged)
        {
            anyChanged = false;
            var results = new List<MonitorOpResult>();
            Guid monitorGuid = GUID_DEVCLASS_MONITOR;
            IntPtr devInfoSet = SetupDiGetClassDevs(ref monitorGuid, null, IntPtr.Zero, DIGCF_PRESENT);
            if (devInfoSet == IntPtr.Zero || devInfoSet == new IntPtr(-1))
            {
                results.Add(new MonitorOpResult { Level = "ERR", Message = "Failed to enumerate monitors." });
                return results;
            }

            try
            {
                uint index = 0;
                int count = 0;
                while (true)
                {
                    SP_DEVINFO_DATA devData = new SP_DEVINFO_DATA();
                    devData.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                    if (!SetupDiEnumDeviceInfo(devInfoSet, index, ref devData))
                    {
                        break;
                    }
                    index++;
                    count++;

                    string name = GetDeviceStringProperty(devInfoSet, ref devData, SPDRP_FRIENDLYNAME)
                                  ?? GetDeviceStringProperty(devInfoSet, ref devData, SPDRP_DEVICEDESC)
                                  ?? GetDeviceInstanceId(devInfoSet, ref devData);

                    bool isDisabled = IsDevNodeDisabled(devData.DevInst);
                    if (enable && !isDisabled)
                    {
                        results.Add(new MonitorOpResult { Level = "SKIP", Message = name + " is already enabled." });
                        continue;
                    }
                    if (!enable && isDisabled)
                    {
                        results.Add(new MonitorOpResult { Level = "SKIP", Message = name + " is already disabled." });
                        continue;
                    }

                    SP_PROPCHANGE_PARAMS propChange = new SP_PROPCHANGE_PARAMS();
                    propChange.ClassInstallHeader.cbSize = (uint)Marshal.SizeOf(typeof(SP_CLASSINSTALL_HEADER));
                    propChange.ClassInstallHeader.InstallFunction = DIF_PROPERTYCHANGE;
                    propChange.StateChange = enable ? DICS_ENABLE : DICS_DISABLE;
                    propChange.Scope = DICS_FLAG_GLOBAL;
                    propChange.HwProfile = 0;

                    if (!SetupDiSetClassInstallParams(devInfoSet, ref devData, ref propChange, (uint)Marshal.SizeOf(typeof(SP_PROPCHANGE_PARAMS))) ||
                        !SetupDiCallClassInstaller(DIF_PROPERTYCHANGE, devInfoSet, ref devData))
                    {
                        int err = Marshal.GetLastWin32Error();
                        string errMsg = new Win32Exception(err).Message;
                        results.Add(new MonitorOpResult
                        {
                            Level = "ERR",
                            Message = string.Format("Failed to {0} {1}: {2} (0x{3:X})", enable ? "enable" : "disable", name, errMsg, err)
                        });
                    }
                    else
                    {
                        anyChanged = true;
                        results.Add(new MonitorOpResult
                        {
                            Level = "OK",
                            Message = string.Format("{0} {1}.", enable ? "Enabled" : "Disabled", name)
                        });
                    }
                }

                if (count == 0)
                {
                    results.Add(new MonitorOpResult { Level = "ERR", Message = "No present monitors detected." });
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(devInfoSet);
            }

            return results;
        }
    }
}
