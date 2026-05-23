using Microsoft.AspNetCore.Mvc;

[Route("api/[controller]")]
[ApiController]
public class EIDCardDeleteController : ControllerBase
{
    private readonly EIDCardService _eidCardService;

    public EIDCardDeleteController(EIDCardService eidCardService)
    {
        _eidCardService = eidCardService;
    }

    // ✅ Delete EIDCard by ID
    [HttpDelete("{id}")]
    public IActionResult DeleteEIDCard(int id)
    {
        bool isDeleted = _eidCardService.DeleteEIDCard(id);

        if (!isDeleted)
        {
            return BadRequest(new { message = "❌ Cannot delete EIDCard because logs exist or it does not exist." });
        }

        return Ok(new { message = "✅ EIDCard deleted successfully." });
    }
}
