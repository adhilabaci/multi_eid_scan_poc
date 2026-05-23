using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class Base64TiffConverter
{
    public static byte[]? ConvertBase64TiffToPngByteArray(string? base64Tiff)
    {
        if (string.IsNullOrWhiteSpace(base64Tiff))
            return null;

        try
        {
            // Decode Base64 string to byte array
            byte[] tiffBytes = Convert.FromBase64String(base64Tiff);

            using (MemoryStream tiffStream = new MemoryStream(tiffBytes))
            using (Image tiffImage = Image.FromStream(tiffStream))
            using (MemoryStream pngStream = new MemoryStream())
            {
                // Convert TIFF to PNG and save in memory
                tiffImage.Save(pngStream, ImageFormat.Png);

                // Return PNG byte array
                return pngStream.ToArray();
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"❌ Error: {ex.Message}");
            return null;
        }
    }
}
