using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public class Base64ImageConverter
{
    public static string ConvertBase64TiffToBase64Png(string base64Tiff)
    {
        try
        {
            // Convert Base64 TIFF string to byte array
            byte[] tiffBytes = Convert.FromBase64String(base64Tiff);

            using (MemoryStream tiffStream = new MemoryStream(tiffBytes))
            using (Image tiffImage = Image.FromStream(tiffStream)) // Load TIFF image
            using (MemoryStream pngStream = new MemoryStream()) // Create PNG memory stream
            {
                // Convert TIFF to PNG
                tiffImage.Save(pngStream, ImageFormat.Png);

                // Convert PNG byte array to Base64
                return Convert.ToBase64String(pngStream.ToArray());
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log("Error converting Base64 TIFF to PNG: " + ex.Message);
            return null; // Or handle error as needed
        }
    }
}
