using System;
using System.IO;
using System.Security.Cryptography;

public static class TokenGenerator
{
    public static void GenerateAndSaveToken()
    {
        string token = RandomStringGenerator.GenerateRandomString(32);
        string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EIDLinkService"); ;
        string filePath = Path.Combine(folderPath, "auth.token");

        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        File.WriteAllText(filePath, token);
        Console.WriteLine($"?? Token saved at: {filePath}");
    }
}