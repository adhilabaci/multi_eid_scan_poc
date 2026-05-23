using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;

public class AESCryptoHelper
{
    private static readonly byte[] Key = Encoding.UTF8.GetBytes("ABACI-EID-LINK-16");
    private static readonly byte[] IV = Encoding.UTF8.GetBytes("ABACI-EID-LINK-16");

    public static string Encrypt(string plainText)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = Key;
            aes.IV = IV;

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

            using (MemoryStream msEncrypt = new MemoryStream())
            {
                using (
                    CryptoStream csEncrypt = new CryptoStream(
                        msEncrypt,
                        encryptor,
                        CryptoStreamMode.Write
                    )
                )
                using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                {
                    swEncrypt.Write(plainText);
                }

                return Convert.ToBase64String(msEncrypt.ToArray());
            }
        }
    }

    private static readonly string SecretKey =
        "d5819babb04fc9ec4f7bd355a85b8a25578c90b5a4a7a15b6ab203167838c154";

    private static byte[] GetKeyBytes()
    {
        return ConvertHexStringToByteArray(SecretKey); // Convert hex to byte array
    }

    public static string Decrypt(string encryptedHex)
    {
        try
        {
            byte[] key = GetKeyBytes();
            byte[] iv = new byte[16]; // Fixed 16-byte IV (must match encryption)
            byte[] encryptedBytes = ConvertHexStringToByteArray(encryptedHex);

            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = key;
                aesAlg.IV = iv;
                aesAlg.Mode = CipherMode.CBC;
                aesAlg.Padding = PaddingMode.PKCS7;

                using (MemoryStream msDecrypt = new MemoryStream(encryptedBytes))
                using (
                    CryptoStream csDecrypt = new CryptoStream(
                        msDecrypt,
                        aesAlg.CreateDecryptor(),
                        CryptoStreamMode.Read
                    )
                )
                using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                {
                    return srDecrypt.ReadToEnd(); // Return decrypted text
                }
            }
        }
        catch (Exception ex)
        {
            //Debug.WriteLine("Decryption failed: " + ex.Message);
            return null;
        }
    }

    private static byte[] ConvertHexStringToByteArray(string hex)
    {
        int length = hex.Length;
        byte[] bytes = new byte[length / 2];

        for (int i = 0; i < length; i += 2)
        {
            bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
        }
        return bytes;
    }
}
