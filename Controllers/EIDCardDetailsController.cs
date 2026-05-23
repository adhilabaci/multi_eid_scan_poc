using Microsoft.AspNetCore.Mvc;
using System;

[Route("api/[controller]")]
[ApiController]
public class EIDCardDetailsController : ControllerBase
{
    private readonly EIDCardService _eidCardService;

    public EIDCardDetailsController(EIDCardService eidCardService)
    {
        _eidCardService = eidCardService;
    }

    // ✅ Fetch a single EID Card by ID
    [HttpGet("{id}")]
    public IActionResult GetEIDCardById(int id)
    {
        var eidCard = _eidCardService.GetEIDCardById(id);

        if (eidCard == null)
        {
            return NotFound(new { message = "EID Card not found" });
        }

        return Ok(eidCard); // Returns full JSON of the record
    }
}
