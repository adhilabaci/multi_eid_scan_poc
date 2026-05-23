using System;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers
{
    [Route("api/autofill")]
    [ApiController]
    public class AutoFillSettingsController : ControllerBase
    {
        private const string KeyName = "EID_KEYBOARD_AUTOFILL";

        [HttpGet("status")]
        public IActionResult GetAutoFillStatus()
        {
            try
            {
                var value = WindowsRegistryHelper.GetRegistryValue(KeyName);
                bool isEnabled = value != null && value.Equals("true", StringComparison.OrdinalIgnoreCase);
                return Ok(new { enabled = isEnabled });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Failed to read registry: {ex.Message}" });
            }
        }

        [HttpPost("toggle")]
        public IActionResult ToggleAutoFill([FromBody] bool enable)
        {
            try
            {
                WindowsRegistryHelper.SetRegistryValue(KeyName, enable.ToString().ToLower());
                return Ok(new { enabled = enable });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Failed to update registry: {ex.Message}" });
            }
        }
    }
}
