using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

public class ApiPostMaker
{
    private readonly ApiFieldsService _apiFieldsService;
    private readonly PostingToEndpointHandler _postingHandler;

    public ApiPostMaker(ApiFieldsService apiFieldsService, ApplicationDbContext context)
    {
        _apiFieldsService = apiFieldsService;
        _postingHandler = new PostingToEndpointHandler(context);
    }

    public static async Task<bool> ProcessAndMakeJson(
        string json,
        ApiFieldsService apiFieldsService,
        ApplicationDbContext context
    )
    {
        var maker = new ApiPostMaker(apiFieldsService, context);
        return await maker.ProcessAndMakeJsonInternal(json);
    }

    private async Task<bool> ProcessAndMakeJsonInternal(string json)
    {
        // Check if API endpoint is enabled in registry
        try
        {
            var value = WindowsRegistryHelper.GetRegistryValue("API_ENDPOINT_ENABLED");
            if (
                value == null
                || !value.ToString().Equals("true", StringComparison.OrdinalIgnoreCase)
            )
            {
                LoggerHelper.Log("API endpoint is disabled in registry settings.");
                return false;
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error reading registry: {ex.Message}");
            return false;
        }

        var fields = await _apiFieldsService.GetAllAsync();
        LoggerHelper.Log("\n=== Creating JSON ===");
        var resultDict = new Dictionary<string, string>();

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            var root = document.RootElement;

            foreach (var field in fields)
            {
                // Use CustomJsonKey if available, otherwise use FriendlyName
                string outputKey = !string.IsNullOrEmpty(field.CustomJsonKey)
                    ? field.CustomJsonKey
                    : field.FriendlyName;

                // Try to find matching JSON property
                if (root.TryGetProperty(field.JsonKey, out JsonElement value))
                {
                    string valueString =
                        value.ValueKind == JsonValueKind.Null ? "" : value.ToString();
                    resultDict[outputKey] = valueString;

                    LoggerHelper.Log($"Field Key: {outputKey}");
                    LoggerHelper.Log($"JSON Value: {valueString}");
                    LoggerHelper.Log("-------------------");
                }
                else
                {
                    // Add empty string for fields not found in the input JSON
                    resultDict[outputKey] = "";
                    LoggerHelper.Log($"Field Key: {outputKey}");
                    LoggerHelper.Log("JSON Value: <empty>");
                    LoggerHelper.Log("-------------------");
                }
            }

            string resultJson = JsonSerializer.Serialize(
                resultDict,
                new JsonSerializerOptions { WriteIndented = true }
            );
            LoggerHelper.Log("\n=== Generated JSON ===");
            LoggerHelper.Log(resultJson);

            // Post the JSON to endpoint
            bool postResult = await _postingHandler.PostJsonToEndpoint(resultJson);
            if (!postResult)
            {
                LoggerHelper.Log("Failed to post JSON to endpoint");
                return false;
            }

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
