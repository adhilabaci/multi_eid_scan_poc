using System;
using System.Diagnostics;
using System.Management;
using System.Security.Cryptography;
using System.Text;

class PCUniqueIDGenerator
{
    public static string GenerateUniqueID()
    {
        string cpuId = GetHardwareInfo("Win32_Processor", "ProcessorId");
        string motherboardId = GetHardwareInfo("Win32_BaseBoard", "SerialNumber");
        string appSpecificId = "EID_LINK";

        string rawData = $"{cpuId}-{motherboardId}-{appSpecificId}";

        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            // Convert directly to hex string without using BitConverter
            return string.Concat(hash.Take(8).Select(b => b.ToString("X2")));
        }
    }

    private static string GetHardwareInfo(string wmiClass, string property)
    {
        try
        {
            ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                $"SELECT {property} FROM {wmiClass}"
            );
            foreach (ManagementObject obj in searcher.Get())
            {
                return obj[property]?.ToString() ?? "Unknown";
            }
        }
        catch (Exception ex)
        {
            //Debug.WriteLine($"Error retrieving {property} from {wmiClass}: {ex.Message}");
        }

        // Ensure the method always returns a value
        return "Unknown";
    }
}
