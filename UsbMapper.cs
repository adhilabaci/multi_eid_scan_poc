using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace UsbGateMapper
{
    public static class UsbGateMapper
    {
        // ---------------- Public API ----------------

        /// <summary>
        /// Returns all physical USB ports as stable gate IDs (hub-port mapping)
        /// </summary>
        public static List<string> EnumerateAllUsbGates()
        {
            var result = new List<string>();
            var hubs = GetDevicePaths(USB_HUB_GUID);

            var seenPorts = new HashSet<string>();
            foreach (var hubPath in hubs)
            {
                using var handle = CreateFileHandle(hubPath);
                if (handle == null || handle.IsInvalid) continue;

                int portCount = GetHubPortCount(handle);
                if (portCount <= 0) continue;

                string hubId = GetHubId(hubPath);

                for (int port = 1; port <= portCount; port++)
                {
                    var conn = GetNodeConnectionInformationEx(handle, port);
                    if (conn == null) continue;
                    if (conn.Value.DeviceDescriptor.idVendor == 0 && conn.Value.DeviceDescriptor.idProduct == 0) continue;

                    string gateId = $"{hubId}-P{port}";
                    if (!seenPorts.Contains(gateId))
                    {
                        seenPorts.Add(gateId);
                        result.Add(gateId);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Given a device VID/PID and parent hub DevicePath, returns the port index it is connected to
        /// </summary>
        public static int GetDevicePort(string hubDevicePath, ushort vid, ushort pid)
        {
            using var hHub = CreateFileHandle(hubDevicePath);
            if (hHub == null || hHub.IsInvalid) return -1;

            int portCount = GetHubPortCount(hHub);
            if (portCount <= 0) return -1;

            for (int port = 1; port <= portCount; port++)
            {
                var conn = GetNodeConnectionInformationEx(hHub, port);
                if (conn == null) continue;

                if (conn.Value.DeviceDescriptor.idVendor == vid &&
                    conn.Value.DeviceDescriptor.idProduct == pid)
                    return port;
            }

            return -1;
        }

        /// <summary>
        /// Optional: Generate a stable hub ID from hub DevicePath
        /// </summary>
        private static string GetHubId(string hubDevicePath)
        {
            if (hubDevicePath.Contains("ROOT_HUB30", StringComparison.OrdinalIgnoreCase))
                return "RH30";
            if (hubDevicePath.Contains("ROOT_HUB20", StringComparison.OrdinalIgnoreCase))
                return "RH20";

            // For other hubs, extract VID/PID
            string vid = ExtractBetween(hubDevicePath, "VID_", "&");
            string pid = ExtractBetween(hubDevicePath, "PID_", "&");
            return $"H{vid}{pid}";
        }

        // ---------------- Helper Methods ----------------

        private static string ExtractBetween(string src, string start, string end)
        {
            int si = src.IndexOf(start, StringComparison.OrdinalIgnoreCase);
            if (si < 0) return "";
            si += start.Length;
            int ei = src.IndexOf(end, si, StringComparison.OrdinalIgnoreCase);
            if (ei < 0) ei = src.Length;
            return src.Substring(si, ei - si);
        }

        private static List<string> GetDevicePaths(Guid classGuid)
        {
            var paths = new List<string>();
            IntPtr devInfoSet = SetupDiGetClassDevs(ref classGuid, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (devInfoSet == IntPtr.Zero || devInfoSet == new IntPtr(-1))
                return paths;

            try
            {
                uint index = 0;
                SP_DEVICE_INTERFACE_DATA ifaceData = new();
                ifaceData.cbSize = Marshal.SizeOf(ifaceData);

                while (SetupDiEnumDeviceInterfaces(devInfoSet, IntPtr.Zero, ref classGuid, index, ref ifaceData))
                {
                    index++;

                    uint requiredSize = 0;
                    SetupDiGetDeviceInterfaceDetail(devInfoSet, ref ifaceData, IntPtr.Zero, 0, out requiredSize, IntPtr.Zero);

                    IntPtr detailBuffer = Marshal.AllocHGlobal((int)requiredSize);
                    try
                    {
                        SP_DEVINFO_DATA devInfo = new();
                        devInfo.cbSize = Marshal.SizeOf(devInfo);

                        Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 4);

                        if (!SetupDiGetDeviceInterfaceDetail(devInfoSet, ref ifaceData, detailBuffer, requiredSize, out requiredSize, IntPtr.Zero))
                            continue;

                        IntPtr pDevicePath = detailBuffer + 4;
                        string devicePath = Marshal.PtrToStringAuto(pDevicePath) ?? string.Empty;
                        paths.Add(devicePath);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(detailBuffer);
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(devInfoSet);
            }

            return paths;
        }

        private static SafeFileHandle? CreateFileHandle(string path)
        {
            var handle = CreateFile(path, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE,
                IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);

            if (handle == IntPtr.Zero || handle == new IntPtr(-1)) return null;
            return new SafeFileHandle(handle, true);
        }

        private static int GetHubPortCount(SafeFileHandle handle)
        {
            var nid = new USB_NODE_INFORMATION { NodeType = USB_HUB_NODE_TYPE.Hub };
            int bytesReturned;
            int size = Marshal.SizeOf(nid);
            IntPtr p = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(nid, p, false);
                bool ok = DeviceIoControl(handle, IOCTL_USB_GET_NODE_INFORMATION, p, size, p, size, out bytesReturned, IntPtr.Zero);
                if (!ok) return -1;

                var outNid = Marshal.PtrToStructure<USB_NODE_INFORMATION>(p);
                return outNid.HubDescriptor.bNumberOfPorts;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        private static USB_NODE_CONNECTION_INFORMATION_EX? GetNodeConnectionInformationEx(SafeFileHandle handle, int connectionIndex)
        {
            var inStruct = new USB_NODE_CONNECTION_INFORMATION_EX { ConnectionIndex = connectionIndex, _rest = new byte[512] };
            int inSize = Marshal.SizeOf(inStruct);
            IntPtr inPtr = Marshal.AllocHGlobal(inSize);
            try
            {
                Marshal.StructureToPtr(inStruct, inPtr, false);
                int outSize = Marshal.SizeOf(typeof(USB_NODE_CONNECTION_INFORMATION_EX));
                IntPtr outPtr = Marshal.AllocHGlobal(outSize);
                try
                {
                    bool ok = DeviceIoControl(handle, IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX, inPtr, inSize, outPtr, outSize, out int bytesReturned, IntPtr.Zero);
                    if (!ok) return null;
                    return Marshal.PtrToStructure<USB_NODE_CONNECTION_INFORMATION_EX>(outPtr);
                }
                finally
                {
                    Marshal.FreeHGlobal(outPtr);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(inPtr);
            }
        }

        // ---------------- Native definitions ----------------
        private const uint DIGCF_PRESENT = 0x00000002;
        private const uint DIGCF_DEVICEINTERFACE = 0x00000010;

        private static readonly Guid USB_HUB_GUID = new Guid("F18A0E88-C30C-11D0-8815-00A0C906BED8");

        private const uint IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX = 0x220448;
        private const uint IOCTL_USB_GET_NODE_INFORMATION = 0x220408;

        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint FILE_SHARE_READ = 0x00000001;
        private const uint FILE_SHARE_WRITE = 0x00000002;
        private const uint OPEN_EXISTING = 3;

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, string? enumerator, IntPtr hwndParent, uint flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData, IntPtr deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize, out uint requiredSize, IntPtr deviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode,
            IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(SafeFileHandle hDevice, uint dwIoControlCode, IntPtr lpInBuffer,
            int nInBufferSize, IntPtr lpOutBuffer, int nOutBufferSize, out int lpBytesReturned, IntPtr lpOverlapped);

        // ---------------- Structs ----------------
        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public int cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct USB_NODE_CONNECTION_INFORMATION_EX
        {
            public int ConnectionIndex;
            public USB_DEVICE_DESCRIPTOR DeviceDescriptor;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 512)]
            public byte[] _rest;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct USB_DEVICE_DESCRIPTOR
        {
            public byte bLength;
            public byte bDescriptorType;
            public ushort bcdUSB;
            public byte bDeviceClass;
            public byte bDeviceSubClass;
            public byte bDeviceProtocol;
            public byte bMaxPacketSize0;
            public ushort idVendor;
            public ushort idProduct;
            public ushort bcdDevice;
            public byte iManufacturer;
            public byte iProduct;
            public byte iSerialNumber;
            public byte bNumConfigurations;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct USB_NODE_INFORMATION
        {
            public USB_HUB_NODE_TYPE NodeType;
            public USB_NODE_INFORMATION_UNION u;
            public USB_HUB_DESCRIPTOR HubDescriptor => u.HubDescriptor;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct USB_NODE_INFORMATION_UNION
        {
            [FieldOffset(0)]
            public USB_HUB_DESCRIPTOR HubDescriptor;
        }

        private enum USB_HUB_NODE_TYPE : uint
        {
            Hub = 0
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct USB_HUB_DESCRIPTOR
        {
            public byte bDescriptorLength;
            public byte bDescriptorType;
            public byte bNumberOfPorts;
            public ushort wHubCharacteristics;
            public byte bPwrOn2PwrGood;
            public byte bHubContrCurrent;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] bDeviceRemovable;
        }
    }
}
