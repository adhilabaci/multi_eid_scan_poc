using Microsoft.AspNetCore.Mvc;

[Route("api/license")]
[ApiController]
public class LicenseController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public LicenseController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet("status")]
    public IActionResult GetLicenseStatus()
    {
        try
        {
            bool isValid = ValidateLicense.ValidatedLicense();
            string uniqueID = PCUniqueIDGenerator.GenerateUniqueID();
            string version = _configuration["Version"] ?? "1.0.0";

            string registrationDate = null;
            if (isValid)
            {
                string encryptedDate = WindowsRegistryHelper.GetRegistryValue(
                    "EIDLINK_ACTIVATION_DATE"
                );
                if (!string.IsNullOrEmpty(encryptedDate))
                {
                    registrationDate = LicenseKeyValidator.DecryptString(encryptedDate);
                }
            }

            return Ok(
                new
                {
                    isValid,
                    uniqueID,
                    registrationDate,
                    version,
                    message = isValid ? "License is valid" : "License is invalid",
                }
            );
        }
        catch (Exception ex)
        {
            return StatusCode(
                500,
                new { error = "Error checking license status", message = ex.Message }
            );
        }
    }

    [HttpPost("register")]
    public IActionResult RegisterLicense([FromBody] string licenseKey)
    {
        try
        {
            if (string.IsNullOrEmpty(licenseKey))
            {
                return BadRequest(new { success = false, message = "License key is required" });
            }

            bool isValid = ValidateLicense.CheckLicense(licenseKey);
            string registrationDate = null;
            if (isValid)
            {
                string encryptedDate = WindowsRegistryHelper.GetRegistryValue(
                    "EIDLINK_ACTIVATION_DATE"
                );
                if (!string.IsNullOrEmpty(encryptedDate))
                {
                    registrationDate = LicenseKeyValidator.DecryptString(encryptedDate);
                }
            }
            return Ok(
                new
                {
                    registrationDate,
                    success = isValid,
                    message = isValid ? "License registered successfully" : "Invalid license key",
                }
            );
        }
        catch (Exception ex)
        {
            return StatusCode(
                500,
                new
                {
                    success = false,
                    message = "Error registering license",
                    error = ex.Message,
                }
            );
        }
    }

    [HttpPost("deactivate")]
    public IActionResult DeactivateLicense([FromBody] string serialKey)
    {
        try
        {
            if (string.IsNullOrEmpty(serialKey))
            {
                return BadRequest(new { success = false, message = "Serial key is required" });
            }

            string storedEncryptedKey = WindowsRegistryHelper.GetRegistryValue(
                "EIDLINK_SERIAL_KEY"
            );
            if (string.IsNullOrEmpty(storedEncryptedKey))
            {
                return BadRequest(new { success = false, message = "No license found" });
            }

            string decryptedStoredKey = LicenseKeyValidator.DecryptString(storedEncryptedKey);
            if (serialKey != decryptedStoredKey)
            {
                return BadRequest(new { success = false, message = "Invalid serial key" });
            }

            string deviceId = PCUniqueIDGenerator.GenerateUniqueID();
            string deactivationDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
            string deactivationKey = LicenseKeyValidator.GenerateDeactivationKey(
                deviceId,
                deactivationDate
            );

            // Clean registry values
            WindowsRegistryHelper.DeleteRegistryValue("EIDLINK_SERIAL_KEY");
            WindowsRegistryHelper.DeleteRegistryValue("EIDLINK_ACTIVATION_DATE");

            return Ok(
                new
                {
                    success = true,
                    message = "License deactivated successfully",
                    deactivationKey = deactivationKey,
                    deviceId = deviceId,
                    deactivationDate = deactivationDate,
                }
            );
        }
        catch (Exception ex)
        {
            return StatusCode(
                500,
                new
                {
                    success = false,
                    message = "Error deactivating license",
                    error = ex.Message,
                }
            );
        }
    }
}
