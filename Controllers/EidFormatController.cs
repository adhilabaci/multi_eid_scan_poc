using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Threading.Tasks;
using System.Text.Json;

[ApiController]
[Route("api/[controller]")]
public class EidFormatController : ControllerBase
{
    private readonly string _filePath;

    public EidFormatController()
    {
        _filePath = Path.Combine(Directory.GetCurrentDirectory(), "eidFormat.json");
    }

    [HttpGet]
    public async Task<IActionResult> GetEidFormat()
    {
        if (!System.IO.File.Exists(_filePath))
        {
            return NotFound(new { message = "eidFormat.json not found in project root." });
        }

        var jsonData = await System.IO.File.ReadAllTextAsync(_filePath);

        try
        {
            // Deserialize to ensure valid JSON structure
            var jsonObject = JsonSerializer.Deserialize<object>(jsonData);
            return Ok(jsonObject);
        }
        catch (JsonException)
        {
            return BadRequest(new { message = "Invalid JSON format in eidFormat.json." });
        }
    }
}
