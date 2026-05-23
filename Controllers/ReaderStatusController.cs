using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/reader_status")]
public class ReaderStatusController : ControllerBase
{
    [HttpGet]
    public IActionResult GetReaderStatus()
    {
        // ✅ Get the currently connected reader from SmartCardMonitor
        string? readerName = SmartCardMonitor.GetCurrentReader();
        if (readerName != null)
        {
            string cleanReader = System.Text.RegularExpressions.Regex.Replace(readerName, @"\s\d+$", "");
            return Ok(new { connected = true, reader_name = cleanReader });
        }
        else
        {
            return Ok(new { connected = false, reader_name = (string?)null });
        }
    }
}
