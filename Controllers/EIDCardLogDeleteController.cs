using Microsoft.AspNetCore.Mvc;

[Route("api/[controller]")]
[ApiController]
public class EIDCardLogDeleteController : ControllerBase
{
    private readonly EIDCardLogService _eidCardLogService;

    public EIDCardLogDeleteController(EIDCardLogService eidCardLogService)
    {
        _eidCardLogService = eidCardLogService;
    }

    // ✅ Delete EIDCardLog by ID
    [HttpDelete("{id}")]
    public IActionResult DeleteEIDCardLog(int id)
    {
        bool isDeleted = _eidCardLogService.DeleteEIDCardLog(id);

        if (!isDeleted)
        {
            return BadRequest(new { message = "❌ EIDCardLog not found or could not be deleted." });
        }

        return Ok(new { message = "✅ EIDCardLog deleted successfully." });
    }
}
