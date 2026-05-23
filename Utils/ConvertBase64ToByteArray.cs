using System;

public static class Base64Converter
{
    public static byte[]? ConvertBase64ToByteArray(string? base64String)
    {
        if (string.IsNullOrWhiteSpace(base64String))
            return null;

        try
        {
            return Convert.FromBase64String(base64String);
        }
        catch (FormatException)
        {
            LoggerHelper.Log("❌ Invalid Base64 format.");
            return null;
        }
    }
}
