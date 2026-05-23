using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

public class LicenseKeyValidator
{
    private static readonly byte[] SecretKey = new byte[]
    {
        0x7B,
        0xF6,
        0x3A,
        0x9C,
        0xD4,
        0x2E,
        0x8F,
        0x51,
        0x1C,
        0xB5,
        0x4A,
        0x7D,
        0x9E,
        0x3F,
        0x6B,
        0x2C,
    };

    private static readonly byte[] SecretIV = new byte[]
    {
        0x4A,
        0xD3,
        0x8E,
        0x1F,
        0x5B,
        0x9C,
        0x2A,
        0x7D,
        0x6F,
        0x3E,
        0x8B,
        0x4C,
        0x1D,
        0x5A,
        0x9F,
        0x2E,
    };

    public static bool ValidateKey(string licenseKey, string activationDate, string deviceId)
    {
        if (
            string.IsNullOrEmpty(licenseKey)
            || licenseKey.Length != 16
            || !licenseKey.All(char.IsLetterOrDigit)
        )
            return false;

        try
        {
            string data = $"{deviceId}:{activationDate}";

            // First encrypt the data using AES
            using (Aes aes = Aes.Create())
            {
                aes.Key = SecretKey;
                aes.IV = SecretIV;

                using (var encryptor = aes.CreateEncryptor())
                using (var msEncrypt = new System.IO.MemoryStream())
                {
                    using (
                        var csEncrypt = new CryptoStream(
                            msEncrypt,
                            encryptor,
                            CryptoStreamMode.Write
                        )
                    )
                    using (var swEncrypt = new System.IO.StreamWriter(csEncrypt))
                    {
                        swEncrypt.Write(data);
                    }

                    byte[] encryptedBytes = msEncrypt.ToArray();
                    string encryptedBase64 = Convert.ToBase64String(encryptedBytes);

                    // Generate key from encrypted data
                    using (var sha256 = SHA256.Create())
                    {
                        byte[] hashBytes = sha256.ComputeHash(
                            Encoding.UTF8.GetBytes(encryptedBase64)
                        );
                        string hashHex = BitConverter.ToString(hashBytes).Replace("-", "");

                        string expectedKey = new string(
                            hashHex
                                .Take(16)
                                .Select(c => char.IsLetterOrDigit(c) ? c : (char)(((c % 26) + 65)))
                                .ToArray()
                        ).ToUpper();

                        return licenseKey == expectedKey;
                    }
                }
            }
        }
        catch
        {
            return false;
        }
    }

    // Helper method to generate key (same as Python for testing)
    // Update GenerateDeactivationKey method
    public static string GenerateDeactivationKey(string deviceId, string deactivationDate)
    {
        string data = $"DEACTIVATE:{deviceId}:{deactivationDate}";

        try
        {
            // First encrypt the data using AES
            using (Aes aes = Aes.Create())
            {
                aes.Key = SecretKey;
                aes.IV = SecretIV;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var encryptor = aes.CreateEncryptor())
                using (var msEncrypt = new System.IO.MemoryStream())
                {
                    using (
                        var csEncrypt = new CryptoStream(
                            msEncrypt,
                            encryptor,
                            CryptoStreamMode.Write
                        )
                    )
                    using (var swEncrypt = new System.IO.StreamWriter(csEncrypt))
                    {
                        swEncrypt.Write(data);
                    }

                    byte[] encryptedBytes = msEncrypt.ToArray();
                    string encryptedBase64 = Convert.ToBase64String(encryptedBytes);

                    // Generate key from encrypted data
                    using (var sha256 = SHA256.Create())
                    {
                        byte[] hashBytes = sha256.ComputeHash(
                            Encoding.UTF8.GetBytes(encryptedBase64)
                        );
                        string hashHex = BitConverter.ToString(hashBytes).Replace("-", "");

                        return new string(
                            hashHex
                                .Take(16)
                                .Select(c => char.IsLetterOrDigit(c) ? c : (char)(((c % 26) + 65)))
                                .ToArray()
                        ).ToUpper();
                    }
                }
            }
        }
        catch
        {
            return null;
        }
    }

    // Add ValidateDeactivationKey method
    public static bool ValidateDeactivationKey(
        string providedKey,
        string deviceId,
        string deactivationDate
    )
    {
        if (string.IsNullOrEmpty(providedKey) || providedKey.Length != 16)
            return false;

        string expectedKey = GenerateDeactivationKey(deviceId, deactivationDate);
        return providedKey == expectedKey;
    }

    public static string EncryptString(string plainText)
    {
        try
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = SecretKey;
                aes.IV = SecretIV;

                using (var encryptor = aes.CreateEncryptor())
                using (var msEncrypt = new System.IO.MemoryStream())
                {
                    using (
                        var csEncrypt = new CryptoStream(
                            msEncrypt,
                            encryptor,
                            CryptoStreamMode.Write
                        )
                    )
                    using (var swEncrypt = new System.IO.StreamWriter(csEncrypt))
                    {
                        swEncrypt.Write(plainText);
                    }

                    return Convert.ToBase64String(msEncrypt.ToArray());
                }
            }
        }
        catch
        {
            return null;
        }
    }

    public static string DecryptString(string encryptedText)
    {
        try
        {
            byte[] cipherText = Convert.FromBase64String(encryptedText);

            using (Aes aes = Aes.Create())
            {
                aes.Key = SecretKey;
                aes.IV = SecretIV;

                using (var decryptor = aes.CreateDecryptor())
                using (var msDecrypt = new System.IO.MemoryStream(cipherText))
                using (
                    var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read)
                )
                using (var srDecrypt = new System.IO.StreamReader(csDecrypt))
                {
                    return srDecrypt.ReadToEnd();
                }
            }
        }
        catch
        {
            return null;
        }
    }
}
