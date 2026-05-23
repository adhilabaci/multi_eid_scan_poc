using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

public class AutoFillMaker
{
    public static async Task<bool> ProcessAndFillEIDCard(
        string json,
        AutoFillFieldsService _autoFillFieldsService
    )
    {
        // Check if autofill is enabled in registry
        try
        {
            {
                var value = WindowsRegistryHelper.GetRegistryValue("EID_KEYBOARD_AUTOFILL");
                LoggerHelper.Log($"Registry value (EID_KEYBOARD_AUTOFILL): {value}");

                if (
                    value == null
                    || !value.ToString().Equals("true", StringComparison.OrdinalIgnoreCase)
                )
                {
                    LoggerHelper.Log("Autofill is disabled in registry settings.");
                    return false;
                }
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error reading registry: {ex.Message}");
            return false;
        }

        var fields = await _autoFillFieldsService.GetAllAsync();
        LoggerHelper.Log("\n=== Matching Fields ===");
        var values = new List<string>();

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            var root = document.RootElement;

            // Process fields in their defined order
            foreach (var field in fields)
            {
                // Check if the field is a separator key
                string jsonKey = field.JsonKey.ToLower();
                if (
                    jsonKey == "space"
                    || jsonKey == "comma"
                    || jsonKey == "tab"
                    || jsonKey == "enter"
                )
                {
                    values.Add(jsonKey);
                    LoggerHelper.Log($"Order: {field.Order}");
                    LoggerHelper.Log($"Field Key: {field.JsonKey} (Separator)");
                    LoggerHelper.Log("-------------------");
                    continue;
                }

                // Try to find matching JSON property
                if (root.TryGetProperty(field.JsonKey, out JsonElement value))
                {
                    string valueString =
                        value.ValueKind == JsonValueKind.Null ? "" : value.ToString();
                    values.Add(valueString);

                    LoggerHelper.Log($"Order: {field.Order}");
                    LoggerHelper.Log($"Field Key: {field.JsonKey}");
                    LoggerHelper.Log($"JSON Value: {value}");
                    LoggerHelper.Log("-------------------");
                }
                else
                {
                    values.Add("");
                }
            }

            LoggerHelper.Log("\n=== Collected Values ===");
            LoggerHelper.Log(string.Join(", ", values));

            var keyboardSimulator = new KeyboardInputSimulator();
            keyboardSimulator.FillForm(new ArrayList(values));
            return true;
        }
        catch (JsonException ex)
        {
            LoggerHelper.Log($"Error parsing JSON: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error processing data: {ex.Message}");
            return false;
        }
    }
}
