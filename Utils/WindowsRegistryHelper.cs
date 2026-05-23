using System;
using Microsoft.Win32;

class WindowsRegistryHelper
{
    private const string RegistryPath = @"SOFTWARE\EIDLINK"; // Change "LAKAEID" to your application name

    /// <summary>
    /// Sets a registry key value.
    /// </summary>
    /// <param name="keyName">The name of the key.</param>
    /// <param name="value">The value to store.</param>
    public static void SetRegistryValue(string keyName, string value)
    {
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath, true))
            {
                key?.SetValue(keyName, value, RegistryValueKind.String);
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error setting registry value: {ex.Message}");
        }
    }

    /// <summary>
    /// Gets a registry key value.
    /// </summary>
    /// <param name="keyName">The name of the key.</param>
    /// <returns>The value from the registry or null if not found.</returns>
    public static string GetRegistryValue(string keyName)
    {
        try
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath, false))
            {
                return key?.GetValue(keyName) as string;
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error getting registry value: {ex.Message}");
            return null;
        }
    }

    public static void DeleteRegistryValue(string valueName)
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RegistryPath, true))
            {
                if (key != null)
                {
                    key.DeleteValue(valueName, false);
                }
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error deleting registry value: {ex.Message}");
        }
    }
}
