using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Concurrent;
using static Tensorboard.OpDef.Types;

public class SmartCardMonitorCardReaderService : BackgroundService
{
    private readonly Func<string, SmartCardMonitor> _monitorFactory;

    // Make the collection thread-safe
    private readonly ConcurrentDictionary<string, SmartCardMonitor> _activeMonitors = new();

    private static readonly HashSet<string> CompatibleReaders = new HashSet<string>
    {
        "ACS ACR122U",
        "ACS ACR39U ICC Reader",
        "OMNIKEY 3021",
        "OMNIKEY 3121", // ✅ Fixed for consistency
        "Gemalto IDBridge CT30",
        "HID Global OMNIKEY 3x21 Smart Card Reader",
    };
    public SmartCardMonitorCardReaderService(Func<string, SmartCardMonitor> monitorFactory)
    {
        _monitorFactory = monitorFactory;
    }

    private static string[] DetectCompatibleReaders(string[] detectedReaders)
    {
        foreach (string reader in detectedReaders)
        {
            Console.WriteLine($"reader detected: {reader}");
        }

        List<string> compatible = new();

        foreach (var reader in detectedReaders)
        {
            string cleanReader = System.Text.RegularExpressions.Regex.Replace(
                reader,
                @"\s\d+$",
                ""
            );

            foreach (var compatibleReader in CompatibleReaders)
            {
                if (cleanReader.Contains(compatibleReader, StringComparison.OrdinalIgnoreCase))
                {
                    LoggerHelper.Log(
                        $"🔎 Matched: '{reader}' (cleaned: '{cleanReader}') contains '{compatibleReader}'"
                    );

                    compatible.Add(reader); // <-- This actually adds it
                    break;                  // stop checking other compatibleReader entries
                }
            }
        }

        return compatible.ToArray();
    }

    private string GetPnPDevicePath(string readerName)
    {
        var searcher = new ManagementObjectSearcher(
            "SELECT * FROM Win32_PnPEntity WHERE Name LIKE '%" + readerName + "%'"
        );

        foreach (var obj in searcher.Get())
        {
            return obj["PNPDeviceID"]?.ToString();
        }

        return null;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var readers = GetAvailableReaders();
        var compatible = DetectCompatibleReaders(readers);
        var ports = UsbGateMapper.UsbGateMapper.EnumerateAllUsbGates();
        var map = SmartcardPortMapper.MapReadersToLocationPaths();

        foreach (var reader in compatible)
        {
            var pnpDevicePath = GetPnPDevicePath(reader);
            // use concurrent-safe TryAdd to avoid races
            if (_activeMonitors.ContainsKey(reader))
                continue;

            var monitor = _monitorFactory(reader);

            if (!_activeMonitors.TryAdd(reader, monitor))
                continue;

            _ = Task.Run(async () =>
            {
                try
                {
                    await monitor.MonitorCard();
                }
                finally
                {
                    _activeMonitors.TryRemove(reader, out _);
                }
            }, stoppingToken);
        }

        // Keep this hosted service alive until the host is stopping.
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // expected when stoppingToken is cancelled
        }
    }

    private const uint SCARD_SCOPE_USER = 0x0000;
    private const uint SCARD_STATE_UNAWARE = 0x0000;
    private const uint SCARD_STATE_EMPTY = 0x0010;
    private const uint SCARD_STATE_PRESENT = 0x0020;
    private const uint SCARD_LEAVE_CARD = 0x00000000;
    private const uint SCARD_SHARE_DIRECT = 3;
    private const uint SCARD_PROTOCOL_T0 = 0x00000001;
    private const uint SCARD_PROTOCOL_T1 = 0x00000002;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct SCARD_READERSTATE
    {
        public string szReader;
        public IntPtr pvUserData;
        public uint dwCurrentState;
        public uint dwEventState;
        public uint cbAtr;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] rgbAtr;
    }

    [DllImport("WinSCard.dll")]
    private static extern int SCardEstablishContext(
        uint dwScope,
        IntPtr pvReserved1,
        IntPtr pvReserved2,
        out IntPtr phContext
    );

    [DllImport("WinSCard.dll", CharSet = CharSet.Auto)]
    private static extern int SCardListReaders(
        IntPtr hContext,
        string mszGroups,
        IntPtr mszReaders,
        ref uint pcchReaders
    );

    [DllImport("WinSCard.dll", CharSet = CharSet.Auto)]
    private static extern int SCardConnect(
        IntPtr hContext,
        string szReader,
        uint dwShareMode,
        uint dwPreferredProtocols,
        out IntPtr phCard,
        out uint pdwActiveProtocol
    );

    [DllImport("WinSCard.dll")]
    private static extern int SCardDisconnect(
        IntPtr hCard,
        uint dwDisposition
    );

    [DllImport("WinSCard.dll")]
    private static extern int SCardGetAttrib(
        IntPtr hCard,
        uint dwAttrId,
        byte[] pbAttr,
        ref uint pcbAttrLen
    );


    [DllImport("winscard.dll", CharSet = CharSet.Unicode)]
        public static extern int SCardListReaders(
        IntPtr hContext,
        string mszGroups,
        byte[] mszReaders,
        ref uint pcchReaders
    );


    [DllImport("WinSCard.dll")]
    private static extern int SCardGetStatusChange(
        IntPtr hContext,
        uint dwTimeout,
        [In, Out] SCARD_READERSTATE[] rgReaderStates,
        uint cReaders
    );

    [DllImport("WinSCard.dll")]
    private static extern int SCardReleaseContext(IntPtr hContext);

    private static bool CheckReaderConnected(IntPtr hContext, string readerName)
    {
        string[] detectedReaders = GetAvailableReaders();
        return Array.Exists(detectedReaders, r => r == readerName);
    }
    private static string[] GetAvailableReaders()
    {
        IntPtr hContext;
        if (SCardEstablishContext(SCARD_SCOPE_USER, IntPtr.Zero, IntPtr.Zero, out hContext) != 0)
        {
            LoggerHelper.Log("❌ Failed to establish smart card context.");
            return new string[0];
        }

        uint pcchReaders = 0;
        var ret = SCardListReaders(hContext, null, null, ref pcchReaders);
        if (ret != 0) { /* handle */ }

        // pcchReaders = required byte size for multi-string buffer
        byte[] buffer = new byte[pcchReaders * sizeof(char)];

        ret = SCardListReaders(hContext, null, buffer, ref pcchReaders);
        if (ret != 0) { /* handle */ }

        // Convert multi-string (UTF-16 / Unicode) to .NET string
        string multiString = Encoding.Unicode.GetString(buffer);

        // Split on double-null terminator
        string[] readers = multiString.Split('\0', StringSplitOptions.RemoveEmptyEntries);

        return readers;
    }

}
