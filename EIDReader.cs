using System;
using System.Diagnostics;
using System.Text;
using AE.EmiratesId.IdCard;
using AE.EmiratesId.IdCard.DataModels;
using System.Security.Cryptography;
using System.Linq;

public class EIDReader : IDisposable
{
    private Toolkit toolkit;
    private CardReader cardReader;
    private string currentRequestID;
    private string? readerName;
    private readonly object _lock = new object();

    // Added: global in-process lock to serialize native toolkit calls
    private static readonly object _nativeToolkitLock = new object();

    public string ErrorMessage { get; private set; } = "";
    public bool IsInitialized { get; private set; } = false;

    public EIDReader()
    {
        //this.readerName = readerName;
        InitializeReader();
    }

    private void InitializeReader()
    {
        lock (_lock)
        {
            try
            {
            
                // Initialize the toolkit with configuration parameters

                // Ensure the install directory(Read access for config files) and
                // app data directory(Write access for log directory) are set correctly
                var installDir = AppContext.BaseDirectory;
                var appDataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MultiEIDScan"
                );
                Directory.CreateDirectory(appDataDir);

                string configParams =
                    $@"
                vg_url = http://vg-pre-prod.ica.gov.ae/ValidationGatewayService
                vg_connection_timeout = 60
                config_directory = {installDir}
                read_publicdata_offline = true
                log_directory = {appDataDir}
                log_level = ALL
                log_performance_time = true
                agent_tls_enabled = false
                config_connection_timeout = 10
                enable_digital_signature_service = false
                ";
                IsInitialized = configureReader(configParams, 3);
                if (!IsInitialized)
                {
                    ErrorMessage = ErrorMessage ?? "System Error: Failed to initialize EIDReader. Object instance not properly created.";
                    LoggerHelper.Log($"EIDReader initialization failed: {ErrorMessage}");
                }
                else
                {
                    LoggerHelper.Log("EIDReader initialized successfully");
                    ErrorMessage = ""; // Clear any previous error messages on success
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "System Error: " + ex.Message;
                LoggerHelper.Log($"EIDReader initialization exception: {ex.Message}");
                IsInitialized = false;
            }
        }
    }

    /// <summary>
    /// Attempts to reinitialize the reader if initialization failed.
    /// This can be called when the reader fails with "invalid object instance" or similar errors.
    /// </summary>
    public bool ReinitializeReader(int retryAttempts = 3)
    {
        lock (_lock)
        {
            try
            {
                LoggerHelper.Log("Attempting to reinitialize EIDReader...");
                
                // Clean up existing toolkit if it exists
                if (toolkit != null)
                {
                    try
                    {
                        cardReader?.Disconnect();
                        toolkit.Cleanup();
                    }
                    catch (Exception ex)
                    {
                        LoggerHelper.Log($"Error cleaning up toolkit before reinitialization: {ex.Message}");
                    }
                    finally
                    {
                        toolkit = null;
                        cardReader = null;
                        IsInitialized = false;
                    }
                }

                // Add a small delay to allow resources to be released
                System.Threading.Thread.Sleep(500);

                // Try to initialize with retries
                for (int attempt = 1; attempt <= retryAttempts; attempt++)
                {
                    LoggerHelper.Log($"Reinitialization attempt {attempt} of {retryAttempts}");
                    
                    // Clear previous error message for this attempt
                    ErrorMessage = "";
                    InitializeReader();
                    
                    if (IsInitialized)
                    {
                        LoggerHelper.Log($"EIDReader reinitialized successfully on attempt {attempt}");
                        return true;
                    }
                    
                    // Wait a bit before retrying (except on last attempt)
                    if (attempt < retryAttempts)
                    {
                        System.Threading.Thread.Sleep(1000 * attempt); // Exponential backoff
                    }
                }

                LoggerHelper.Log($"Failed to reinitialize EIDReader after {retryAttempts} attempts: {ErrorMessage}");
                return false;
            }
            catch (Exception ex)
            {
                ErrorMessage = "System Error: " + ex.Message;
                LoggerHelper.Log($"Exception during reinitialization: {ex.Message}");
                return false;
            }
        }
    }

    /// <summary>
    /// Checks if an error message indicates the device is already in use by another application.
    /// </summary>
    private bool IsDeviceInUseError(string errorMessage)
    {
        if (string.IsNullOrEmpty(errorMessage))
            return false;
            
        string errorLower = errorMessage.ToLowerInvariant();
        
        return errorLower.Contains("already in use") ||
               errorLower.Contains("device is busy") ||
               errorLower.Contains("exclusive access") ||
               errorLower.Contains("already connected") ||
               errorLower.Contains("sharing violation") ||
               errorLower.Contains("device busy") ||
               (errorLower.Contains("access denied") && errorLower.Contains("card")) ||
               errorMessage.Contains("SCARD_E_SHARING_VIOLATION") ||
               errorMessage.Contains("SCARD_W_RESET_CARD");
    }

    private bool configureReader(string configParams, int retryMax)
    {
        try
        {
            toolkit = new Toolkit(true, configParams);
            return true;
        }
        catch (Exception ex)
        {
            string errorMsg = ex.Message;
            bool isDeviceInUse = IsDeviceInUseError(errorMsg);
            
            if(retryMax < 1)
            {
                LoggerHelper.Log("Error configuring reader: " + errorMsg);
                
                if (isDeviceInUse)
                {
                    ErrorMessage = "Device already in use: The card reader is currently being used by another application. Please close other applications that may be using the card reader and try again.";
                }
                else
                {
                    ErrorMessage = "System Error: " + errorMsg;
                }
                
                LoggerHelper.Log("Retrying configuration!");
                return false;
            }
            else
            {
                // Don't retry if device is in use - it won't help
                if (isDeviceInUse)
                {
                    ErrorMessage = "Device already in use: The card reader is currently being used by another application. Please close other applications that may be using the card reader and try again.";
                    return false;
                }
                
                return configureReader(configParams, retryMax - 1);
            }
        }
    }

    public bool ConnectReader(string readerNameNew)
    {
        this.readerName = readerNameNew;
        lock (_lock)
        {
            try
            {
                if (!IsInitialized || toolkit == null)
                {
                    ErrorMessage = "System Error: EIDReader not properly initialized. Object instance not created.";
                    LoggerHelper.Log(ErrorMessage);
                    return false;
                }

                var readers = toolkit.ListReaders();
                if (readers == null || readers.Length == 0)
                {
                    ErrorMessage = "No card readers detected.";
                    return false;
                }
                var reader = readers.FirstOrDefault(r => r.Name.Contains(readerName));

                if (reader == null)
                {
                    ErrorMessage = $"Reader '{readerName}' not found.";
                    LoggerHelper.Log(ErrorMessage);
                    return false;
                }

                cardReader = reader;
                cardReader.Connect();
                return true;
            }
            catch (Exception ex)
            {
                string errorMsg = ex.Message;
                
                if (IsDeviceInUseError(errorMsg))
                {
                    ErrorMessage = "Device already in use: The card reader is currently being used by another application. Please close other applications that may be using the card reader and try again.";
                    LoggerHelper.Log($"ConnectReader error (device in use): {errorMsg}");
                }
                else
                {
                    ErrorMessage = "System Error: " + errorMsg;
                    LoggerHelper.Log($"ConnectReader error: {errorMsg}");
                }
                return false;
            }
        }
    }

    public string ReadPublicData(
        bool readNonModifiable,
        bool readModifiable,
        bool readPhoto,
        bool readSignature,
        bool readAddress
    )
    {
        try
        {
            if (cardReader == null)
            {
                ErrorMessage = "System Error: Card reader not connected. Object instance not available.";
                LoggerHelper.Log(ErrorMessage);
                return null;
            }
            lock (_lock)
            {
                // Use a local request ID to avoid races between concurrent callers
                string requestId = GenerateRequestID();
                LoggerHelper.Log($"{readerName} Reading data started...");
                // Serialize access to the shared cardReader to avoid toolkit races when callers share the same instance

                var cardPublicData = cardReader.ReadPublicData(
                    requestId,
                    readNonModifiable,
                    readModifiable,
                    readPhoto,
                    readSignature,
                    readAddress
                );
                LoggerHelper.Log("Reading data finished..." + (cardPublicData?.XmlString ?? "<null>"));

                if (cardPublicData != null)
                {
                    return cardPublicData.XmlString; // Return the raw XML response
                }
                else
                {
                    ErrorMessage = "No ID card found. Please insert a card.";
                    return null;
                }
            }
        }
        catch (ToolkitException ex)
        {
            string errorMsg = ex.Message;
            
            if (IsDeviceInUseError(errorMsg))
            {
                ErrorMessage = "Device already in use: The card reader is currently being used by another application. Please close other applications that may be using the card reader and try again.";
            }
            else
            {
                ErrorMessage = "Toolkit Error: " + errorMsg;
            }
            LoggerHelper.Log($"ReadPublicData ToolkitException: {errorMsg}");
            return null;
        }
        catch (Exception ex)
        {
            string errorMsg = ex.Message;
            
            if (IsDeviceInUseError(errorMsg))
            {
                ErrorMessage = "Device already in use: The card reader is currently being used by another application. Please close other applications that may be using the card reader and try again.";
            }
            else
            {
                ErrorMessage = "System Error: " + errorMsg;
            }
            LoggerHelper.Log($"ReadPublicData error: {errorMsg}");
            return null;
        }
    }

    /// <summary>
    /// Thread-safe, per-reader read that performs its own connect/disconnect.
    /// Use this method when you need to read from multiple readers in parallel.
    /// </summary>
    public string ReadPublicDataFromReader(
        string readerNameForCall,
        bool readNonModifiable,
        bool readModifiable,
        bool readPhoto,
        bool readSignature,
        bool readAddress
    )
    {
        if (!IsInitialized || toolkit == null)
        {
            ErrorMessage = ErrorMessage ?? "System Error: EIDReader not properly initialized. Object instance not created.";
            LoggerHelper.Log(ErrorMessage);
            return null;
        }

        try
        {
            var readers = toolkit.ListReaders();
            if (readers == null || readers.Length == 0)
            {
                ErrorMessage = "No card readers detected.";
                return null;
            }

            var reader = readers.FirstOrDefault(r => r.Name.Contains(readerNameForCall));
            if (reader == null)
            {
                ErrorMessage = $"Reader '{readerNameForCall}' not found.";
                return null;
            }

            // Use a local reader instance and local request id so this call is isolated
            CardReader localReader = reader;
            try
            {
                // Serialize calls into the native toolkit to avoid native-level races.
                // This may reduce parallel throughput but prevents corrupted/valid responses.
                //lock (_nativeToolkitLock)
                //{
                    LoggerHelper.Log($"Entering native toolkit lock for '{readerNameForCall}'");
                    localReader.Connect();
                    string requestId = GenerateRequestID();
                    LoggerHelper.Log($"ReadPublicDataFromReader started for '{readerNameForCall}' (requestId={requestId})");

                    var cardPublicData = localReader.ReadPublicData(
                        requestId,
                        readNonModifiable,
                        readModifiable,
                        readPhoto,
                        readSignature,
                        readAddress
                    );

                    LoggerHelper.Log($"ReadPublicDataFromReader finished for '{readerNameForCall}' (requestId={requestId})");

                    if (cardPublicData != null)
                        return cardPublicData.XmlString;

                    ErrorMessage = "No ID card found. Please insert a card.";
                    return null;
                //}
            }
            catch(Exception ex)
            {
                LoggerHelper.Log("Card lock removed error:" + ex.ToString());
                return null;
            }
            finally
            {
                try { localReader.Disconnect(); } catch (Exception ex) { LoggerHelper.Log($"Error disconnecting local reader '{readerNameForCall}': {ex.Message}"); }
            }
        }
        catch (ToolkitException ex)
        {
            string errorMsg = ex.Message;
            if (IsDeviceInUseError(errorMsg))
                ErrorMessage = "Device already in use: The card reader is currently being used by another application. Please close other applications that may be using the card reader and try again.";
            else
                ErrorMessage = "Toolkit Error: " + errorMsg;

            LoggerHelper.Log($"ReadPublicDataFromReader ToolkitException: {errorMsg}");
            return null;
        }
        catch (Exception ex)
        {
            string errorMsg = ex.Message;
            if (IsDeviceInUseError(errorMsg))
                ErrorMessage = "Device already in use: The card reader is currently being used by another application. Please close other applications that may be using the card reader and try again.";
            else
                ErrorMessage = "System Error: " + errorMsg;

            LoggerHelper.Log($"ReadPublicDataFromReader error: {errorMsg}");
            return null;
        }
    }

    public string ReadPublicDataAsJson(
        bool readNonModifiable,
        bool readModifiable,
        bool readPhoto,
        bool readSignature,
        bool readAddress
    )
    {
        if (!IsInitialized || toolkit == null)
        {
            ErrorMessage = ErrorMessage ?? "System Error: EIDReader not properly initialized. Object instance not created.";
            LoggerHelper.Log(ErrorMessage);
            return null;
        }

        if (!ConnectReader(readerName))
        {
            DisconnectCardReader();
            return null;
        }

        string xmlResponse = ReadPublicData(
            readNonModifiable,
            readModifiable,
            readPhoto,
            readSignature,
            readAddress
        );
        
        DisconnectCardReader();

        if (string.IsNullOrEmpty(xmlResponse))
        {
            return null;
        }

        return XMLParser.ConvertXmlBodyToJson(xmlResponse);
    }

    /// <summary>
    /// Disconnects the card reader but keeps the toolkit alive for reuse.
    /// The toolkit will only be cleaned up on Dispose().
    /// </summary>
    public void DisconnectCardReader()
    {
        lock (_lock)
        {
            try
            {
                cardReader?.Disconnect();
                cardReader = null;
            }
            catch (Exception ex)
            {
                LoggerHelper.Log($"Error disconnecting card reader: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Disconnects reader - kept for backward compatibility.
    /// Only disconnects card reader, does NOT cleanup toolkit.
    /// </summary>
    public void DisconnectReader()
    {
        DisconnectCardReader();
    }

    private string GenerateRequestID()
    {
        byte[] randBytes = new byte[40];
        RandomNumberGenerator.Fill(randBytes);
        return Convert.ToBase64String(randBytes);
    }

    /// <summary>
    /// Final cleanup - cleans up the toolkit. Called on application shutdown.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            try
            {
                cardReader?.Disconnect();
                cardReader = null;
                
                if (toolkit != null)
                {
                    toolkit.Cleanup();
                    toolkit = null;
                }
                
                IsInitialized = false;
                LoggerHelper.Log("EIDReader disposed and cleaned up");
            }
            catch (Exception ex)
            {
                LoggerHelper.Log($"Error disposing EIDReader: {ex.Message}");
            }
        }
    }

    public void LogReadersAndCsnsOnce()
    {
        if (toolkit == null)
        {
            LoggerHelper.Log("Toolkit is null - not initialized");
            return;
        }

        try
        {
            var readers = toolkit.ListReaders();
            if (readers == null || readers.Length == 0)
            {
                LoggerHelper.Log("No readers returned by toolkit.ListReaders()");
                return;
            }

            foreach (var r in readers)
            {
                string name = r.Name ?? "<null>";
                string serial = r.ReaderSerialNumber ?? "<null>";
                LoggerHelper.Log($"Enumerated reader: Name='{name}', Serial='{serial}'");

                try
                {
                    // Connect, get CSN (card serial number), then disconnect
                    r.Connect();
                    string csn = "<getcsn-failed>";
                    try { csn = r.GetCSN() ?? "<no-card>"; }
                    catch (Exception exCs) { csn = $"GetCSN error: {exCs.Message}"; }
                    LoggerHelper.Log($" -> Connected to '{name}' (Serial:{serial}) - Card CSN: {csn}");
                }
                catch (Exception exConn)
                {
                    LoggerHelper.Log($" -> Connect failed for '{name}' (Serial:{serial}): {exConn.Message}");
                }
                finally
                {
                    try { r.Disconnect(); } catch (Exception exD) { LoggerHelper.Log($" -> Disconnect failed for '{name}': {exD.Message}"); }
                }
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"LogReadersAndCsnsOnce failed: {ex.Message}");
        }
    }
}
