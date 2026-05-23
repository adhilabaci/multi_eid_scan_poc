using Microsoft.Net.Http.Headers;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

public class SmartCardMonitor
{
    private readonly EIDCardService _eidCardService;
    private readonly ApiFieldsService _apiFieldsService;
    private readonly AutoFillFieldsService _autoFillFieldsService;
    private readonly ApplicationDbContext _context;
    private readonly EIDReader _eidReader;
    private readonly string _readerName;
    public SmartCardMonitor(
        string readerName,
        EIDCardService eidCardService,
        ApiFieldsService apiFieldsService,
        AutoFillFieldsService autoFillFieldsService,
        ApplicationDbContext context,
        EIDReader eidReader
    )
    {
        _readerName = readerName;
        _eidCardService = eidCardService ?? throw new ArgumentNullException(nameof(eidCardService));
        _apiFieldsService =
            apiFieldsService ?? throw new ArgumentNullException(nameof(apiFieldsService));
        _autoFillFieldsService =
            autoFillFieldsService ?? throw new ArgumentNullException(nameof(autoFillFieldsService));
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _eidReader = eidReader ?? throw new ArgumentNullException(nameof(eidReader));
    }


    private const uint SCARD_SCOPE_USER = 0x0000;
    private const uint SCARD_STATE_UNAWARE = 0x0000;
    private const uint SCARD_STATE_EMPTY = 0x0010;
    private const uint SCARD_STATE_PRESENT = 0x0020;
    private const uint SCARD_STATE_UNKNOWN = 0x00000004;
    private const uint SCARD_STATE_IGNORE = 0x00000001;
    private const uint SCARD_STATE_CHANGED = 0x00000002;
    private const uint SCARD_STATE_UNAVAILABLE = 0x00000008;
    private const uint SCARD_STATE_ATRMATCH = 0x00000040;
    private const uint SCARD_STATE_INUSE = 0x00000100;
    private const uint SCARD_STATE_MUTE = 0x00000200;

    private static string? currentReader = null;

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
    private static extern int SCardListReaders(
        IntPtr hContext,
        string mszGroups,
        StringBuilder mszReaders,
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

    private async Task<bool> WaitForCardReady(EIDReader reader, int timeoutMs = 3000)
    {
        int elapsed = 0;
        const int pollInterval = 100;
        while (elapsed < timeoutMs)
        {
            if (reader.ConnectReader(_readerName))
                return true;
            await Task.Delay(pollInterval);
            elapsed += pollInterval;
        }
        return false;
    }

    public async Task MonitorHotplugAsync(CancellationToken token)
    {
        LoggerHelper.Log("🔍 Starting hotplug monitor...");

        IntPtr hContext;
        int rc = SCardEstablishContext(SCARD_SCOPE_USER, IntPtr.Zero, IntPtr.Zero, out hContext);
        if (rc != 0)
        {
            LoggerHelper.Log($"❌ Failed to establish context: {rc}");
            return;
        }

        var state = new SCARD_READERSTATE[1];
        state[0].szReader = @"\\?\PnP?\Notification";
        state[0].dwCurrentState = SCARD_STATE_UNAWARE;

        try
        {
            while (!token.IsCancellationRequested)
            {
                rc = SCardGetStatusChange(hContext, uint.MaxValue, state, 1);
                if (rc != 0)
                {
                    LoggerHelper.Log($"❌ Hotplug monitor error: {rc}");
                    await Task.Delay(1000, token);
                    continue;
                }

                // A reader was added or removed
                LoggerHelper.Log("➕ Reader change detected, rescanning...");

                // Call your existing MonitorCard logic
                _ = Task.Run(() => MonitorCard(), token);

                // Sync state for next wait
                state[0].dwCurrentState = state[0].dwEventState;
            }
        }
        finally
        {
            SCardReleaseContext(hContext);
        }
    }

    private async Task ProcessCardInsertion()
    {
        if (!await WaitForCardReady(_eidReader))
        {
            LoggerHelper.Log("⚠️ No card connected. Please insert a card.");
            await WebSocketHelper.SendJsonMessage("card_status", new { status = "not_connected" });
            return;
        }

        string? jsonResult = null;

        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try
        {
            // Retry loop for transient sharing/device-busy errors
            const int maxAttempts = 1;
            int attempt = 0;
            string? xmlResult = null;

            while (attempt < maxAttempts && xmlResult == null)
            {
                attempt++;

                // small randomized jitter to reduce simultaneous-driver races
                await Task.Delay(Random.Shared.Next(25, 200), cts.Token);

                try
                {
                    // Use the per-call, thread-safe reader that connects/disconnects locally
                    LoggerHelper.Log($"ReadPublicDataFromReader starting for '{_readerName}' (attempt {attempt})");
                    xmlResult = await Task.Run(() =>
                        _eidReader.ReadPublicDataFromReader(
                            _readerName,
                            readNonModifiable: true,
                            readModifiable: true,
                            readPhoto: true,
                            readSignature: true,
                            readAddress: true
                        ), cts.Token);
                }
                catch (OperationCanceledException)
                {
                    LoggerHelper.Log("⚠️ Read operation cancelled by token.");
                    break;
                }
                catch (Exception ex)
                {
                    // log full exception for diagnostics
                    LoggerHelper.Log($"⚠️ Exception while reading from '{_readerName}' (attempt {attempt}): {ex.ToString()}");
                }

                if (xmlResult == null)
                {
                    // If toolkit provided an error message try to detect sharing/busy errors (best-effort)
                    var emsg = _eidReader?.ErrorMessage ?? "";
                    if (!string.IsNullOrEmpty(emsg) &&
                        (emsg.Contains("already in use", StringComparison.OrdinalIgnoreCase) ||
                         emsg.Contains("sharing violation", StringComparison.OrdinalIgnoreCase) ||
                         emsg.Contains("device is busy", StringComparison.OrdinalIgnoreCase) ||
                         emsg.Contains("SCARD_E_SHARING_VIOLATION", StringComparison.OrdinalIgnoreCase)))
                    {
                        LoggerHelper.Log($"🔁 Detected sharing/device-busy on '{_readerName}': {emsg}. Backing off then retrying.");
                        await Task.Delay(250 * attempt, cts.Token);
                        continue;
                    }
                    else
                    {
                        // non-transient failure — stop retrying
                        LoggerHelper.Log($"❌ ReadPublicDataFromReader returned null for '{_readerName}' (attempt {attempt}). Error: {emsg}");
                        break;
                    }
                }
            } // end retry loop

            if (xmlResult == null)
            {
                LoggerHelper.Log("⚠️ ReadPublicDataFromReader returned null or empty XML.");
                await WebSocketHelper.SendJsonMessage("card_status", new { status = "timeout" });
                return;
            }

            // Convert XML to JSON using existing helper
            jsonResult = XMLParser.ConvertXmlBodyToJson(xmlResult);
            var jsonDesearialized = JsonSerializer.Deserialize<Root>(jsonResult);
            var name = jsonDesearialized.PublicData.NonModifiableData.FullNameEnglish;
            LoggerHelper.Log("Name: " + name);
        }
        catch (TimeoutException)
        {
            LoggerHelper.Log("⚠️ Card reading operation timed out");
            await WebSocketHelper.SendJsonMessage("card_status", new { status = "timeout" });
            return;
        }
        finally
        {
            cts.Dispose();
        }

        string flattenedJson = EIDJsonFlattener.FlattenJson(jsonResult);

        await WebSocketHelper.SendJsonMessage("eid_card_data", flattenedJson);

        try
        {
            var cardDataObject = JsonSerializer.Deserialize<object>(flattenedJson);
            var response = new { status = true, card_data = cardDataObject };

            try
            {
                await JsonToEIDCardConverter.ProcessAndSaveEIDCard(flattenedJson, _eidCardService);
            }
            catch (JsonException ex)
            {
                LoggerHelper.Log($"Error while saving the EID Log: {ex.Message}");
            }

            try
            {
                await AutoFillMaker.ProcessAndFillEIDCard(flattenedJson, _autoFillFieldsService);
            }
            catch (Exception ex)
            {
                LoggerHelper.Log($"Error - AutoFillMaker: {ex.Message}");
            }

            try
            {
                await ApiPostMaker.ProcessAndMakeJson(flattenedJson, _apiFieldsService, _context);
            }
            catch (Exception ex)
            {
                LoggerHelper.Log($"Error - ApiPostMaker: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error processing card data: {ex.Message}");
        }
    }

    public async Task MonitorCard()
    {
        try
        {
            LoggerHelper.Log("\n🔍 Monitoring Reader:" + _readerName);

            while (true)
            {
                if (!ValidateLicense.ValidatedLicense())
                {
                    // Check less frequently when license is invalid (every 10 seconds)
                    // The license validation is now cached, so this is just a quick boolean check
                    await Task.Delay(10000);
                    continue;
                }
                currentReader = _readerName;
                await MonitorCardReader(_readerName);
                await Task.Delay(1000);
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"❌ MonitorCard Exception: {ex.Message}");
        }
    }

    private async Task<bool> MonitorCardReader(string readerName)
    {
        IntPtr hContext;
        if (SCardEstablishContext(SCARD_SCOPE_USER, IntPtr.Zero, IntPtr.Zero, out hContext) != 0)
        {
            currentReader = null;
            return true;
        }

        SCARD_READERSTATE[] readerState = new SCARD_READERSTATE[1];
        readerState[0].szReader = readerName;
        readerState[0].dwCurrentState = SCARD_STATE_UNAWARE;

        bool cardInserted = false;
        LoggerHelper.Log($"🔄 Monitoring card reader: {readerName}...");

        while (currentReader != null)
        {
            LoggerHelper.Log("⏰ SCardGetStatusChange timeout or event triggered");
            if (SCardGetStatusChange(hContext, unchecked((uint)-1), readerState, 1) == 0)
            {
                if ((readerState[0].dwEventState & SCARD_STATE_PRESENT) != 0 && !cardInserted)
                {
                    LoggerHelper.Log("💳 Card Inserted!");
                    await ProcessCardInsertion();
                    await WebSocketHelper.SendJsonMessage(
                        "card_status",
                        new { status = "inserted" }
                    );
                    cardInserted = true;
                }
                else if ((readerState[0].dwEventState & SCARD_STATE_EMPTY) != 0 && cardInserted)
                {
                    LoggerHelper.Log("💳 Card Removed!");
                    await WebSocketHelper.SendJsonMessage(
                        "card_status",
                        new { status = "removed" }
                    );
                    cardInserted = false;
                }
            }
            readerState[0].dwCurrentState = readerState[0].dwEventState;

            var ev = readerState[0].dwEventState;

            // real hardware disconnect
            if ((ev & SCARD_STATE_UNKNOWN) != 0)
            {
                LoggerHelper.Log($"❌ Reader Disconnected (actual): {readerName}");
                await NotifyReaderDisconnected(readerName);
                SCardReleaseContext(hContext);
                currentReader = null;
                return true;
            }
            //if (!CheckReaderConnected(hContext, readerName))
            //{
            //    LoggerHelper.Log($"❌ Reader Disconnected: {readerName}");
            //    await NotifyReaderDisconnected(readerName);
            //    SCardReleaseContext(hContext);
            //    currentReader = null;
            //    return true;
            //}

            await Task.Delay(500);
        }

        SCardReleaseContext(hContext);
        return false;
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
        int listResult = SCardListReaders(hContext, null, IntPtr.Zero, ref pcchReaders);
        if (listResult != 0 || pcchReaders == 0)
        {
            LoggerHelper.Log("ℹ️ No smart card readers detected.");

            SCardReleaseContext(hContext);
            return new string[0];
        }

        StringBuilder readerNames = new StringBuilder((int)pcchReaders);
        listResult = SCardListReaders(hContext, null, readerNames, ref pcchReaders);
        if (listResult != 0)
        {
            LoggerHelper.Log($"❌ SCardListReaders failed with error code: {listResult}");
            SCardReleaseContext(hContext);
            return new string[0];
        }

        string rawMultiString = readerNames.ToString();
        string[] readerstest = rawMultiString.Split('\0', StringSplitOptions.RemoveEmptyEntries);

        //LoggerHelper.Log($"🔍 Raw multi-string from SCardListReaders: \"{rawMultiString.Replace("\0", "\\0")}\"");
        //LoggerHelper.Log($"🔢 Total readers detected: {readerstest.Length}");

        string[] readers = readerNames
            .ToString()
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);

        SCardReleaseContext(hContext);
        return readers;
    }

    private static bool CheckReaderConnected(IntPtr hContext, string readerName)
    {
        string[] detectedReaders = GetAvailableReaders();
        return Array.Exists(detectedReaders, r => r == readerName);
    }

    public static string? GetCurrentReader()
    {
        return currentReader;
    }

    private static async Task NotifyReaderConnected(string readerName)
    {
        string cleanReader = System.Text.RegularExpressions.Regex.Replace(
            readerName,
            @"\s\d+$",
            ""
        );
        await WebSocketHelper.SendJsonMessage(
            "reader_detection",
            new { connected = true, reader_name = cleanReader }
        );
    }

    private static async Task NotifyReaderDisconnected(string readerName)
    {
        string cleanReader = System.Text.RegularExpressions.Regex.Replace(
            readerName,
            @"\s\d+$",
            ""
        );
        await WebSocketHelper.SendJsonMessage(
            "reader_detection",
            new { connected = false, reader_name = cleanReader }
        );
    }

    public class Root
    {
        public string ResponseStatus { get; set; }
        public PublicData PublicData { get; set; }
    }

    public class PublicData
    {
        public string IdNumber { get; set; }
        public string CardNumber { get; set; }
        public NonModifiableData NonModifiableData { get; set; }
    }

    public class NonModifiableData
    {
        public string FullNameEnglish { get; set; }
    }
}
