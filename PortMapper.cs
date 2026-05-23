// SmartcardPortMapper.cs
// .NET 8 (net8.0-windows) — maps PC/SC reader name -> raw LocationPaths string
// Compile target: <TargetFramework>net8.0-windows</TargetFramework>

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using static NativeMethods;

public static class SmartcardPortMapper
{
    // Public API: returns mapping ReaderName -> LocationPaths (raw string) or null if not available
    public static Dictionary<string, string?> MapReadersToLocationPaths()
    {
        var readers = PcscHelpers.ListReaders();
        var mapping = new Dictionary<string, string?>();

        // Enumerate device interfaces for smartcard readers
        IntPtr devInfoSet = NativeMethods.SetupDiGetClassDevs(
            ref NativeMethods.GUID_DEVINTERFACE_SMARTCARD_READER,
            null,
            IntPtr.Zero,
            NativeMethods.DIGCF_PRESENT | NativeMethods.DIGCF_DEVICEINTERFACE);

        if (devInfoSet == IntPtr.Zero || devInfoSet == new IntPtr(-1))
        {
            // no device info
            foreach (var r in readers) mapping[r] = null;
            return mapping;
        }

        try
        {
            uint index = 0;
            while (true)
            {
                NativeMethods.SP_DEVICE_INTERFACE_DATA ifData = new NativeMethods.SP_DEVICE_INTERFACE_DATA();
                ifData.cbSize = (uint)Marshal.SizeOf(ifData);

                bool ok = NativeMethods.SetupDiEnumDeviceInterfaces(
                    devInfoSet,
                    IntPtr.Zero,
                    ref NativeMethods.GUID_DEVINTERFACE_SMARTCARD_READER,
                    index,
                    ref ifData);

                if (!ok)
                    break; // done enumerating

                // get required size for detail
                uint requiredSize = 0;
                NativeMethods.SetupDiGetDeviceInterfaceDetail(devInfoSet, ref ifData, IntPtr.Zero, 0, ref requiredSize, IntPtr.Zero);

                IntPtr detailBuffer = Marshal.AllocHGlobal((int)requiredSize);
                try
                {
                    // The structure's cbSize is different for x86/x64:
                    // write cbSize at start of allocated buffer
                    if (IntPtr.Size == 8)
                        Marshal.WriteInt64(detailBuffer, 8); // offset to DevicePath is 8 on x64
                    else
                        Marshal.WriteInt32(detailBuffer, 4); // offset to DevicePath is 4 on x86

                    NativeMethods.SP_DEVINFO_DATA devInfo = new NativeMethods.SP_DEVINFO_DATA();
                    devInfo.cbSize = (uint)Marshal.SizeOf(devInfo);

                    bool gotDetail = NativeMethods.SetupDiGetDeviceInterfaceDetail(
                        devInfoSet,
                        ref ifData,
                        detailBuffer,
                        requiredSize,
                        ref requiredSize,
                        ref devInfo);

                    if (!gotDetail)
                    {
                        // skip this interface
                        index++;
                        continue;
                    }

                    // Read friendly name and location paths
                    string? friendlyName = GetDeviceRegistryPropertyString(
                        devInfoSet,
                        ref devInfo,
                        NativeMethods.SPDRP_FRIENDLYNAME);

                    if (string.IsNullOrEmpty(friendlyName))
                    {
                        friendlyName = GetDeviceRegistryPropertyString(
                            devInfoSet,
                            ref devInfo,
                            NativeMethods.SPDRP_DEVICEDESC);
                    }
                    //string? friendlyName = GetDevicePropertyString(devInfoSet, ref devInfo, NativeMethods.SPDRP_FRIENDLYNAME);
                    string? locationPaths = GetDevicePropertyString(devInfoSet, ref devInfo, NativeMethods.DEVPKEY_Device_LocationPaths);
                    string? loc_info = GetDevicePropertyString(devInfoSet, ref devInfo, NativeMethods.DEVPKEY_Device_LocationInfo);

                    // Match against the PC/SC readers we have
                    if (!string.IsNullOrEmpty(friendlyName))
                    {
                        // Try to find a reader whose name starts with this friendly name OR vice versa
                        // PC/SC reader names often are equal or begin with model name; use a few heuristics
                        var matches = readers.Where(r =>
                            r.StartsWith(friendlyName, StringComparison.OrdinalIgnoreCase) ||
                            friendlyName.StartsWith(r, StringComparison.OrdinalIgnoreCase) ||
                            r.IndexOf(friendlyName, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

                        if (matches.Count == 0)
                        {
                            // Some drivers have friendly names that differ; try a looser contains match
                            matches = readers.Where(r => r.IndexOf(GetAlphaNumeric(friendlyName), StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                        }

                        foreach (var reader in matches)
                        {
                            // Only set once (first match wins). If multiple interfaces match same reader, keep first.
                            if (!mapping.ContainsKey(reader))
                                mapping[reader] = locationPaths;
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(detailBuffer);
                }

                index++;
            } // end while
        }
        finally
        {
            NativeMethods.SetupDiDestroyDeviceInfoList(devInfoSet);
        }

        // ensure all readers are present as keys
        foreach (var r in readers)
            if (!mapping.ContainsKey(r))
                mapping[r] = null;

        return mapping;
    }

    // Helper: get string property via SetupDiGetDeviceProperty
    private static string? GetDevicePropertyString(IntPtr devInfoSet, ref NativeMethods.SP_DEVINFO_DATA devInfo, NativeMethods.DEVPROPKEY key)
    {
        uint propertyType;
        uint requiredSize = 0;

        // first call to get required size
        bool okSize = NativeMethods.SetupDiGetDeviceProperty(
            devInfoSet,
            ref devInfo,
            ref key,
            out propertyType,
            IntPtr.Zero,
            0,
            out requiredSize,
            0);

        if (!okSize && requiredSize == 0)
            return null;

        IntPtr buffer = Marshal.AllocHGlobal((int)requiredSize);
        try
        {
            bool ok = NativeMethods.SetupDiGetDeviceProperty(
                devInfoSet,
                ref devInfo,
                ref key,
                out propertyType,
                buffer,
                requiredSize,
                out requiredSize,
                0);

            if (!ok)
                return null;

            // property buffer is UTF-16 (Unicode) string
            string? value = Marshal.PtrToStringUni(buffer);
            return value;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static string? GetDeviceRegistryPropertyString(
    IntPtr infoSet,
    ref NativeMethods.SP_DEVINFO_DATA devInfo,
    int property)
    {
        int dataType;
        int requiredSize = 0;

        // First call to get required size
        NativeMethods.SetupDiGetDeviceRegistryProperty(
            infoSet, ref devInfo, property,
            out dataType, null, 0, out requiredSize);

        if (requiredSize == 0)
            return null;

        byte[] buffer = new byte[requiredSize];

        if (!NativeMethods.SetupDiGetDeviceRegistryProperty(
            infoSet, ref devInfo, property,
            out dataType, buffer, buffer.Length, out requiredSize))
        {
            return null;
        }

        return Encoding.Unicode.GetString(buffer).TrimEnd('\0');
    }
    private static string GetAlphaNumeric(string input)
    {
        var sb = new StringBuilder();
        foreach (var c in input)
            if (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c))
                sb.Append(c);
        return sb.ToString();
    }
}

// small PC/SC helper to list readers (winscard)
static class PcscHelpers
{
    const uint SCARD_SCOPE_USER = 0;
    [DllImport("winscard.dll", CharSet = CharSet.Auto)]
    static extern int SCardEstablishContext(uint dwScope, IntPtr pvReserved1, IntPtr pvReserved2, out IntPtr phContext);

    [DllImport("winscard.dll", CharSet = CharSet.Auto)]
    static extern int SCardReleaseContext(IntPtr hContext);

    [DllImport("winscard.dll", CharSet = CharSet.Auto)]
    static extern int SCardListReaders(IntPtr hContext, string? groups, IntPtr mszReaders, ref uint pcchReaders);

    [DllImport("winscard.dll", CharSet = CharSet.Auto)]
    static extern int SCardListReaders(IntPtr hContext, string? groups, StringBuilder mszReaders, ref uint pcchReaders);

    public static List<string> ListReaders()
    {
        IntPtr ctx;
        int rc = SCardEstablishContext(SCARD_SCOPE_USER, IntPtr.Zero, IntPtr.Zero, out ctx);
        if (rc != 0) return new List<string>();

        uint pcchReaders = 0;
        int rc2 = SCardListReaders(ctx, null, IntPtr.Zero, ref pcchReaders);
        if (rc2 != 0 || pcchReaders == 0)
        {
            SCardReleaseContext(ctx);
            return new List<string>();
        }

        StringBuilder sb = new StringBuilder((int)pcchReaders);
        rc2 = SCardListReaders(ctx, null, sb, ref pcchReaders);
        SCardReleaseContext(ctx);
        if (rc2 != 0) return new List<string>();

        string multi = sb.ToString();
        var arr = multi.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        return arr.ToList();
    }
}

// Native P/Invoke declarations
internal static class NativeMethods
{
    public const int DIGCF_PRESENT = 0x2;
    public const int DIGCF_DEVICEINTERFACE = 0x10;

    public static Guid GUID_DEVINTERFACE_SMARTCARD_READER =
        new Guid("50DD5230-BA8A-11D1-BF5D-0000F805F530");

    [DllImport("setupapi.dll", SetLastError = true)]
    public static extern IntPtr SetupDiGetClassDevs(
        ref Guid ClassGuid,
        string? Enumerator,
        IntPtr hwndParent,
        uint Flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    public static extern bool SetupDiEnumDeviceInterfaces(
        IntPtr DeviceInfoSet,
        IntPtr DeviceInfoData,
        ref Guid InterfaceClassGuid,
        uint MemberIndex,
        ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern bool SetupDiGetDeviceRegistryProperty(
    IntPtr deviceInfoSet,
    ref SP_DEVINFO_DATA deviceInfoData,
    int property,
    out int propertyRegDataType,
    byte[]? propertyBuffer,
    int propertyBufferSize,
    out int requiredSize);

    public const int SPDRP_DEVICEDESC = 0x00000000;
    public const int SPDRP_FRIENDLYNAME = 0x0000000C;

    //[StructLayout(LayoutKind.Sequential)]
    //public struct SP_DEVINFO_DATA
    //{
    //    public int cbSize;
    //    public Guid ClassGuid;
    //    public int DevInst;
    //    public IntPtr Reserved;
    //}

    [DllImport("setupapi.dll", SetLastError = true)]
    public static extern bool SetupDiGetDeviceInterfaceDetail(
        IntPtr DeviceInfoSet,
        ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData,
        IntPtr DeviceInterfaceDetailData,
        uint DeviceInterfaceDetailDataSize,
        ref uint RequiredSize,
        IntPtr DeviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    public static extern bool SetupDiGetDeviceInterfaceDetail(
        IntPtr DeviceInfoSet,
        ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData,
        IntPtr DeviceInterfaceDetailData,
        uint DeviceInterfaceDetailDataSize,
        ref uint RequiredSize,
        ref SP_DEVINFO_DATA DeviceInfoData);

    [StructLayout(LayoutKind.Sequential)]
    public struct SP_DEVICE_INTERFACE_DATA
    {
        public uint cbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SP_DEVINFO_DATA
    {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    // SetupDiGetDeviceProperty (Windows Vista+)
    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool SetupDiGetDeviceProperty(
        IntPtr DeviceInfoSet,
        ref SP_DEVINFO_DATA DeviceInfoData,
        ref DEVPROPKEY PropertyKey,
        out uint PropertyType,
        IntPtr PropertyBuffer,
        uint PropertyBufferSize,
        out uint RequiredSize,
        uint Flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    public static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

    [StructLayout(LayoutKind.Sequential)]
    public struct DEVPROPKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    // Common device property keys we use:
    public static readonly DEVPROPKEY DEVPKEY_Device_FriendlyName =
        new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };

    public static readonly DEVPROPKEY DEVPKEY_Device_LocationPaths =
        new DEVPROPKEY { fmtid = new Guid("9B174B35-40FF-11D3-AE3C-00C04FB1728B"), pid = 37 };

    public static readonly DEVPROPKEY DEVPKEY_Device_LocationInfo =
        new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 15 };

}
