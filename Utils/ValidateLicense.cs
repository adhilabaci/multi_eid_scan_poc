using System;
using System.Diagnostics;

internal class ValidateLicense
{
    private const string EncryptedKeyName = "EIDLINK_SERIAL_KEY";
    private const string ActivationDateKey = "EIDLINK_ACTIVATION_DATE";
    private const string MSStoreTestKeyPrefix = "MSSTORE_";
    private const string MSStoreExpirationDateKey = "EIDLINK_MSSTORE_EXPIRATION";
    
    // Cache license validation result for 5 minutes to avoid excessive checks
    private static bool? _cachedLicenseStatus = null;
    private static DateTime _lastValidationTime = DateTime.MinValue;
    private static readonly TimeSpan ValidationCacheDuration = TimeSpan.FromMinutes(5);
    private static readonly object _lockObject = new object();

    /// <summary>
    /// Checks if a license key is an MS Store test key (starts with MSSTORE_ prefix)
    /// </summary>
    private static bool IsMSStoreTestKey(string licenseKey)
    {
        return !string.IsNullOrEmpty(licenseKey) && 
               licenseKey.StartsWith(MSStoreTestKeyPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Extracts the expiration date from an MS Store test license key.
    /// Expected format: MSSTORE_<encrypted_date_base64>_<identifier>
    /// The encrypted date is a Base64-encoded AES-encrypted string of the date in "yyyy-MM-dd" format.
    /// </summary>
    /// <param name="licenseKey">The MS Store test license key</param>
    /// <param name="expirationDate">The parsed expiration date</param>
    /// <returns>True if the expiration date was successfully extracted, false otherwise</returns>
    private static bool ExtractExpirationDateFromKey(string licenseKey, out DateTime expirationDate)
    {
        expirationDate = DateTime.MinValue;
        
        if (!IsMSStoreTestKey(licenseKey))
        {
            return false;
        }

        try
        {
            // Remove the prefix "MSSTORE_"
            string keyWithoutPrefix = licenseKey.Substring(MSStoreTestKeyPrefix.Length);
            
            // Expected format: <encrypted_date_base64>_<rest>
            // Find the first underscore after the prefix (separates encrypted date from identifier)
            int firstUnderscoreIndex = keyWithoutPrefix.IndexOf('_');
            if (firstUnderscoreIndex < 0)
            {
                LoggerHelper.Log("❌ MS Store test key missing date separator");
                return false;
            }

            // Extract the encrypted date part (Base64 string)
            string encryptedDatePart = keyWithoutPrefix.Substring(0, firstUnderscoreIndex);
            
            // Decrypt the date
            string decryptedDateStr = LicenseKeyValidator.DecryptString(encryptedDatePart);
            if (string.IsNullOrEmpty(decryptedDateStr))
            {
                LoggerHelper.Log("❌ Failed to decrypt expiration date from MS Store test key");
                return false;
            }
            
            // Parse the decrypted date (format: yyyy-MM-dd)
            if (DateTime.TryParseExact(decryptedDateStr, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.AssumeUniversal, out expirationDate))
            {
                // Set time to end of day (23:59:59) for the expiration
                expirationDate = expirationDate.Date.AddDays(1).AddSeconds(-1);
                return true;
            }
            else
            {
                LoggerHelper.Log($"❌ Invalid date format in decrypted MS Store test key: {decryptedDateStr}");
                return false;
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"❌ Error extracting expiration date from MS Store test key: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Validates an MS Store test license key by checking its expiration date
    /// The expiration date is extracted directly from the key itself
    /// </summary>
    private static bool ValidateMSStoreTestKey(string licenseKey)
    {
        if (!IsMSStoreTestKey(licenseKey))
        {
            return false;
        }

        // Extract expiration date directly from the key
        if (!ExtractExpirationDateFromKey(licenseKey, out DateTime expirationDate))
        {
            LoggerHelper.Log("❌ Failed to extract expiration date from MS Store test key");
            return false;
        }

        // Check if the key has expired
        bool isValid = DateTime.UtcNow <= expirationDate;
        if (!isValid)
        {
            LoggerHelper.Log($"❌ MS Store test license key expired on {expirationDate:yyyy-MM-dd HH:mm:ss} UTC");
        }
        
        return isValid;
    }

    public static bool ValidatedLicense()
    {
        lock (_lockObject)
        {
            // Return cached result if it's still valid
            if (_cachedLicenseStatus.HasValue && 
                DateTime.UtcNow - _lastValidationTime < ValidationCacheDuration)
            {
                return _cachedLicenseStatus.Value;
            }

            // Perform actual validation
            LoggerHelper.Log("🔑 Starting license validation...");
            Debug.WriteLine("License Validation Started");

            string encryptedLicenseKey = WindowsRegistryHelper.GetRegistryValue(EncryptedKeyName);
            if (string.IsNullOrEmpty(encryptedLicenseKey))
            {
                LoggerHelper.Log("❌ No license key found in registry");
                _cachedLicenseStatus = false;
                _lastValidationTime = DateTime.UtcNow;
                return false;
            }

            string encryptedActivationDate = WindowsRegistryHelper.GetRegistryValue(ActivationDateKey);
            if (string.IsNullOrEmpty(encryptedActivationDate))
            {
                LoggerHelper.Log("❌ No activation date found in registry");
                _cachedLicenseStatus = false;
                _lastValidationTime = DateTime.UtcNow;
                return false;
            }
            string licenseKey = LicenseKeyValidator.DecryptString(encryptedLicenseKey);
            string activationDate = LicenseKeyValidator.DecryptString(encryptedActivationDate);

            // Check for MS Store test license key (independent of deviceId)
            if (IsMSStoreTestKey(licenseKey))
            {
                bool isValid = ValidateMSStoreTestKey(licenseKey);
                LoggerHelper.Log(isValid ? "✅ MS Store test license key is valid" : "❌ MS Store test license key is invalid or expired");
                _cachedLicenseStatus = isValid;
                _lastValidationTime = DateTime.UtcNow;
                return isValid;
            }

            string deviceId = PCUniqueIDGenerator.GenerateUniqueID();
            LoggerHelper.Log("📍 Generated unique machine ID: " + deviceId);

            bool validated = LicenseKeyValidator.ValidateKey(licenseKey, activationDate, deviceId);
            LoggerHelper.Log(validated ? "✅ License is valid" : "❌ License is invalid");
            Debug.WriteLine($"License validation result: {validated}");

            // Cache the result
            _cachedLicenseStatus = validated;
            _lastValidationTime = DateTime.UtcNow;

            return validated;
        }
    }
    
    /// <summary>
    /// Invalidates the cached license status, forcing a re-validation on next check
    /// </summary>
    public static void InvalidateCache()
    {
        lock (_lockObject)
        {
            _cachedLicenseStatus = null;
            _lastValidationTime = DateTime.MinValue;
        }
    }

    public static bool CheckLicense(string serialNo)
    {
        if (string.IsNullOrEmpty(serialNo))
        {
            Debug.WriteLine("Serial number is empty or null");
            return false;
        }

        try
        {
            string activationDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
            
            // Check for MS Store test license key (independent of deviceId)
            if (IsMSStoreTestKey(serialNo))
            {
                // Extract expiration date from the key itself
                // Expected format: MSSTORE_<encrypted_date_base64>_<identifier>
                if (!ExtractExpirationDateFromKey(serialNo, out DateTime expirationDate))
                {
                    Debug.WriteLine("❌ Failed to extract expiration date from MS Store test key");
                    return false;
                }

                // Check if the key has already expired
                if (DateTime.UtcNow > expirationDate)
                {
                    Debug.WriteLine($"❌ MS Store test license key expired on {expirationDate:yyyy-MM-dd HH:mm:ss} UTC");
                    return false;
                }

                string expirationDateStr = expirationDate.ToString("yyyy-MM-dd HH:mm:ss");
                
                WindowsRegistryHelper.SetRegistryValue(
                    EncryptedKeyName,
                    LicenseKeyValidator.EncryptString(serialNo)
                );
                WindowsRegistryHelper.SetRegistryValue(
                    ActivationDateKey,
                    LicenseKeyValidator.EncryptString(activationDate)
                );
                WindowsRegistryHelper.SetRegistryValue(
                    MSStoreExpirationDateKey,
                    LicenseKeyValidator.EncryptString(expirationDateStr)
                );
                Debug.WriteLine($"✅ MS Store test license key accepted. Expires on {expirationDate:yyyy-MM-dd HH:mm:ss} UTC");
                
                // Invalidate cache so next validation uses the new license
                InvalidateCache();
                return true;
            }

            string deviceId = PCUniqueIDGenerator.GenerateUniqueID();
            bool isValid = LicenseKeyValidator.ValidateKey(serialNo, activationDate, deviceId);

            if (isValid)
            {
                WindowsRegistryHelper.SetRegistryValue(
                    EncryptedKeyName,
                    LicenseKeyValidator.EncryptString(serialNo)
                );
                WindowsRegistryHelper.SetRegistryValue(
                    ActivationDateKey,
                    LicenseKeyValidator.EncryptString(activationDate)
                );
                Debug.WriteLine("License updated successfully");
                
                // Invalidate cache so next validation uses the new license
                InvalidateCache();
            }

            Debug.WriteLine($"License validation result: {isValid}");
            return isValid;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error validating license: {ex.Message}");
            return false;
        }
    }
}
