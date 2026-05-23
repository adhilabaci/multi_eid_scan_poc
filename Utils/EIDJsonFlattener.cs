using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

public static class EIDJsonFlattener
{
    public static string FlattenJson(string json)
    {
        try
        {
            // Parse the input JSON
            var rootNode = JsonNode.Parse(json);
            if (rootNode == null)
                throw new Exception("Invalid JSON input");

            var result = new Dictionary<string, object?>();

            // Extract PublicData fields if they exist
            if (rootNode["PublicData"] is JsonObject publicData)
            {
                ExtractFields(publicData, result);
            }

            // Extract ModifiableData fields dynamically
            if (rootNode is JsonObject rootObject)
            {
                foreach (var key in rootObject)
                {
                    if (key.Key.Contains("ModifiableData") && key.Value is JsonObject modifiableData)
                    {
                        ExtractFields(modifiableData, result);
                    }
                }
            }

            // Extract special fields like CardHolderPhoto and HolderSignatureImage
            if (rootNode["CardHolderPhoto"] != null)
                result["CardHolderPhoto"] = rootNode["CardHolderPhoto"]!.GetValue<string>();

            if (rootNode["HolderSignatureImage"] != null)
                result["HolderSignatureImage"] = rootNode["HolderSignatureImage"]!.GetValue<string>();

            // Convert dictionary to JSON
            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            return $"Error processing JSON: {ex.Message}";
        }
    }


    private static void ExtractFields(JsonObject jsonObject, Dictionary<string, object?> result)
    {
        foreach (var kvp in jsonObject)
        {
            if (kvp.Value is JsonObject nestedObject)
            {
                ExtractFields(nestedObject, result); // Recursively flatten
            }
            else if (!result.ContainsKey(kvp.Key)) // Avoid overwriting keys
            {
                if (kvp.Value is JsonValue value)
                {
                    if (value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var str))
                    {
                        str = JsonCleanerHelper.CleanCommas(str);
                        result[kvp.Key] = str;
                    }
                    else
                    {
                        result[kvp.Key] = value;
                    }
                }
                else
                {
                    result[kvp.Key] = kvp.Value;
                }
            }
        }
    }

    public static string CleanJson(string json)
    {
        try
        {
            var rootNode = JsonNode.Parse(json);
            if (rootNode == null)
                throw new Exception("Invalid JSON input");

            var cleanedNode = CleanJsonNode(rootNode);

            return cleanedNode?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "";
        }
        catch (Exception ex)
        {
            return $"Error processing JSON: {ex.Message}";
        }
    }

    private static JsonNode? CleanJsonNode(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            var cleaned = new JsonObject();
            foreach (var kvp in obj)
            {
                cleaned[kvp.Key] = CleanJsonNode(kvp.Value);
            }
            return cleaned;
        }
        else if (node is JsonArray arr)
        {
            var cleanedArray = new JsonArray();
            foreach (var item in arr)
            {
                cleanedArray.Add(CleanJsonNode(item));
            }
            return cleanedArray;
        }
        else if (node is JsonValue value && value.TryGetValue<string>(out var str))
        {
            return JsonValue.Create(JsonCleanerHelper.CleanCommas(str));
        }

        return node;
    }

}
