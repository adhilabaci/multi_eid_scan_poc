using Microsoft.AspNetCore.Mvc;
using System;
using System.Data.SqlTypes;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

[ApiController]
[Route("api/eid_card")]
public class EIDCardController : ControllerBase
{
    private readonly EIDReader _reader;

    public EIDCardController(EIDReader reader)
    {
        _reader = reader;
    }

    [HttpGet]
    public async Task<IActionResult> GetEIDCard(
        [FromQuery] bool readNonModifiable = false, 
        [FromQuery] bool readModifiable = false, 
        [FromQuery] bool readPhoto = false, 
        [FromQuery] bool readSignature = false, 
        [FromQuery] bool readAddress = false)
    {
        try
        {
            // Check if reader was properly initialized, and attempt reinitialization if needed
            if (!_reader.IsInitialized)
            {
                // Check if the error is due to device being in use
                if (!string.IsNullOrEmpty(_reader.ErrorMessage) && 
                    _reader.ErrorMessage.Contains("Device already in use"))
                {
                    LoggerHelper.Log($"❌ Device already in use during initialization: {_reader.ErrorMessage}");
                    return StatusCode(409, new {
                        error = "Device already in use",
                        message = _reader.ErrorMessage,
                        details = "Another application is currently using the card reader. Please close other applications that may be accessing the card reader and try again."
                    });
                }
                
                LoggerHelper.Log($"❌ EIDReader not initialized. Error: {_reader.ErrorMessage}");
                LoggerHelper.Log("Attempting to reinitialize EIDReader...");
                
                // Attempt to reinitialize with 3 retries
                bool reinitialized = await Task.Run(() => _reader.ReinitializeReader(3));
                
                if (!reinitialized)
                {
                    // Check again for device in use after reinitialization attempt
                    if (!string.IsNullOrEmpty(_reader.ErrorMessage) && 
                        _reader.ErrorMessage.Contains("Device already in use"))
                    {
                        LoggerHelper.Log($"❌ Device already in use after reinitialization: {_reader.ErrorMessage}");
                        return StatusCode(409, new {
                            error = "Device already in use",
                            message = _reader.ErrorMessage,
                            details = "Another application is currently using the card reader. Please close other applications that may be accessing the card reader and try again."
                        });
                    }
                    
                    LoggerHelper.Log($"❌ Failed to reinitialize EIDReader after retries: {_reader.ErrorMessage}");
                    return StatusCode(500, new { 
                        error = "Failed to initialize EID reader.", 
                        message = _reader.ErrorMessage ?? "System Error: Object instance not properly created." 
                    });
                }
                
                LoggerHelper.Log("✅ EIDReader reinitialized successfully");
            }

            // ✅ Read data based on query parameters
            string rawJsonResult = await Task.Run(() => _reader.ReadPublicDataAsJson(
                readNonModifiable, 
                readModifiable, 
                readPhoto, 
                readSignature, 
                readAddress
            ));

            // Check if the read operation returned null with an error message (possible initialization issue)
            if (rawJsonResult == null && !string.IsNullOrEmpty(_reader.ErrorMessage))
            {
                string errorLower = _reader.ErrorMessage.ToLowerInvariant();
                bool isInitializationError = errorLower.Contains("invalid object instance") || 
                                             errorLower.Contains("object instance not") ||
                                             errorLower.Contains("not properly initialized") ||
                                             errorLower.Contains("object instance") ||
                                             errorLower.Contains("failed to initialize");
                                             
                if (isInitializationError)
                {
                    LoggerHelper.Log($"⚠️ Read operation failed with initialization error. Attempting reinitialization...");
                    
                    // Attempt reinitialization and retry once
                    bool reinitialized = await Task.Run(() => _reader.ReinitializeReader(3));
                    
                    if (reinitialized)
                    {
                        LoggerHelper.Log("✅ Reinitialized successfully. Retrying read operation...");
                        
                        // Retry the read operation
                        rawJsonResult = await Task.Run(() => _reader.ReadPublicDataAsJson(
                            readNonModifiable, 
                            readModifiable, 
                            readPhoto, 
                            readSignature, 
                            readAddress
                        ));
                    }
                    else
                    {
                        LoggerHelper.Log($"❌ Reinitialization failed: {_reader.ErrorMessage}");
                    }
                }
            }

            LoggerHelper.Log(rawJsonResult);

            // Check for device already in use error and return specific response
            if (rawJsonResult == null && !string.IsNullOrEmpty(_reader.ErrorMessage) && 
                _reader.ErrorMessage.Contains("Device already in use"))
            {
                LoggerHelper.Log($"❌ Device already in use: {_reader.ErrorMessage}");
                return StatusCode(409, new { // 409 Conflict status code
                    error = "Device already in use",
                    message = _reader.ErrorMessage,
                    details = "Another application is currently using the card reader. Please close other applications that may be accessing the card reader and try again."
                });
            }

            // Early-return the raw hardware output but stringify it safely inside a JSON object
            // so clients receive the original raw response as an escaped string instead of a parse error.

            var jsonResult = EIDJsonFlattener.CleanJson(rawJsonResult);

            if (string.IsNullOrEmpty(jsonResult))
            {
                return StatusCode(400, new { status = false, card_data = (object?)null });
            }

            // ✅ Deserialize jsonResult to a JSON object
            var cardDataObject = JsonSerializer.Deserialize<JsonObject>(jsonResult);

            // ✅ Convert HolderSignatureImage from TIFF to JPEG if it exists
            try
            {
                if (cardDataObject is JsonObject obj)
                {
                    if (obj.ContainsKey("PublicData") && obj["PublicData"] is JsonObject publicData)
                    {
                        // Log and convert the signature image if needed
                        if (publicData.ContainsKey("HolderSignatureImage") && publicData["HolderSignatureImage"] is JsonValue holdersSign && holdersSign.TryGetValue<string>(out var signString))
                        {
                            obj["PublicData"]["HolderSignatureImage"] = ImageConversionHelper.TiffBase64ToJpegBase64(signString);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LoggerHelper.Log($"❌ Error converting TIFF HolderSignatureImage to JPEG: {ex.Message}");
            }

            // ✅ Wrap the JSON object in the required structure
            var response = new
            {
                status = true,
                card_data = cardDataObject
            };

            return Ok(response); // ✅ Return JSON in the correct format
        }
        catch (Exception ex)
        {
            if (ex.Message.Contains("Card not connected")) // ✅ Handle "Card not connected" error gracefully
            {
                return StatusCode(400, new { status = false, card_data = (object?)null });
            }

            LoggerHelper.Log($"❌ Error reading EID card: {ex.Message}");
            return StatusCode(400, new { error = "No EID card detected. Please insert a valid card.", message = ex.Message });
        }
    }
}
