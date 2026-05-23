using System;
using System.Linq;
using System.Text;
using System.Web;

public static class EncodingHelper
{
    public static string ConvertMisencodedArabic(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            // First decode any HTML entities
            string decodedInput = HttpUtility.HtmlDecode(input);

            // Try Windows-1252 to UTF-8
            byte[] bytes = Encoding.GetEncoding(1252).GetBytes(decodedInput);
            string result = Encoding.UTF8.GetString(bytes);

            // If contains special characters, try Windows-1256
            if (result.Contains("™") || result.Contains("â€"))
            {
                bytes = Encoding.GetEncoding(1256).GetBytes(decodedInput);
                result = Encoding.UTF8.GetString(bytes);
            }

            // If still not Arabic, try another approach
            if (!IsArabicText(result))
            {
                bytes = Encoding.UTF8.GetBytes(decodedInput);
                result = Encoding.GetEncoding(1256).GetString(bytes);
            }

            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Encoding error: {ex.Message}");
            return input;
        }
    }

    private static bool IsArabicText(string text)
    {
        return text.Any(c => c >= '\u0600' && c <= '\u06FF');
    }
}
