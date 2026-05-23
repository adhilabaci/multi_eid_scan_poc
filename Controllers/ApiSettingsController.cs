using System;
using Microsoft.AspNetCore.Mvc;

[Route("api/settings")]
[ApiController]
public class ApiSettingsController : ControllerBase
{
    private const string KeyName = "API_ENDPOINT_ENABLED";
    private const string EndpointKeyName = "API_ENDPOINT_URL";

    [HttpGet("status")]
    public IActionResult GetApiStatus()
    {
        try
        {
            string? endpoint = "http://localhost:5000"; // Default endpoint
            bool isEnabled = false;

            var apiValue = WindowsRegistryHelper.GetRegistryValue(KeyName);
            isEnabled = apiValue != null && apiValue.Equals("true", StringComparison.OrdinalIgnoreCase);

            if (!isEnabled)
                return Ok(new { enabled = false });

            var endpointValue = WindowsRegistryHelper.GetRegistryValue(EndpointKeyName);
            if (!string.IsNullOrEmpty(endpointValue))
            {
                endpoint = endpointValue;
            }

            return Ok(new { enabled = isEnabled, endpoint = endpoint });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to read registry: {ex.Message}" });
        }
    }

    [HttpPost("toggle")]
    public IActionResult ToggleApi([FromBody] bool enable)
    {
        try
        {
            WindowsRegistryHelper.SetRegistryValue(KeyName, enable.ToString().ToLower());
            string endpoint = "http://localhost:5000"; // Default endpoint

            if (!enable)
                return Ok(new { enabled = false });

            var endpointValue = WindowsRegistryHelper.GetRegistryValue(EndpointKeyName);
            if (!string.IsNullOrEmpty(endpointValue))
            {
                endpoint = endpointValue;
            }
            return Ok(new { enabled = true, endpoint = endpoint });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to update registry: {ex.Message}" });
        }
    }

    [HttpPost("endpoint")]
    public IActionResult SetEndpoint([FromBody] string endpoint)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                return BadRequest(new { error = "API endpoint cannot be empty" });
            }

            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out Uri? uri)
                || (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                return BadRequest(new { error = "Invalid URL format. Must be a valid HTTP/HTTPS URL" });
            }

            WindowsRegistryHelper.SetRegistryValue(EndpointKeyName, endpoint);
            return Ok(new { endpoint = endpoint });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to update registry: {ex.Message}" });
        }
    }
}
