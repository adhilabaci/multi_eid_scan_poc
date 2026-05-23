using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class ImageConversionHelper  
{

    // Converts a TIFF byte array to a JPEG byte array
    public static byte[] TiffBytesToJpegBytes(byte[] tiffBytes)
    {
        if (tiffBytes == null || tiffBytes.Length == 0)
            return tiffBytes;

        try
        {
            using (var inputStream = new MemoryStream(tiffBytes))
            using (var image = Image.FromStream(inputStream))
            using (var outputStream = new MemoryStream())
            {
                image.Save(outputStream, ImageFormat.Jpeg);
                return outputStream.ToArray();
            }
        }
        catch (Exception ex)
        {
            // Log or handle the exception as needed
            throw new InvalidOperationException("Failed to convert TIFF bytes to JPEG bytes.", ex);
        }
    }

    public static string TiffBase64ToJpegBase64(string tiffBase64)
    {
        if (string.IsNullOrWhiteSpace(tiffBase64))
            return tiffBase64;

        try
        {
            // Step 1: Decode base64 to TIFF bytes
            byte[] tiffBytes = Convert.FromBase64String(tiffBase64);

            // Step 2: Convert TIFF bytes to JPEG bytes
            byte[] jpegBytes = TiffBytesToJpegBytes(tiffBytes);

            // Step 3: Encode JPEG bytes to base64
            return Convert.ToBase64String(jpegBytes);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to convert TIFF base64 to JPEG base64.", ex);
        }
    }
}