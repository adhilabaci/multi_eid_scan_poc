using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Collections.Generic;

[Route("api/[controller]")]
[ApiController]
public class EIDCardLogDetailsController : ControllerBase
{
    private readonly EIDCardLogService _eidCardLogService;
    private readonly EIDCardService _eidCardService;

    public EIDCardLogDetailsController(EIDCardLogService eidCardLogService, EIDCardService eidCardService)
    {
        _eidCardLogService = eidCardLogService;
        _eidCardService = eidCardService;
    }

    // ✅ Get full EIDCardLog details, including full EIDCard data
    [HttpGet("{id}")]
    public IActionResult GetEIDCardLogById(int id)
    {
        var eidCardLog = _eidCardLogService.GetEIDCardLogById(id);

        if (eidCardLog == null)
        {
            return NotFound(new { message = "❌ EIDCardLog not found." });
        }

        var response = new
        {
            Id = eidCardLog.Id,
            EIDCardId = eidCardLog.EIDCardId,
            InsertedAt = eidCardLog.InsertedAt,
            EidCard = eidCardLog.EIDCard // ✅ Ensures full EIDCard is included
        };

        return Ok(response);
    }

    // Fixed method signature and removed unused parameter
    [HttpGet("gctrigger")]
    public IActionResult GarbageCollectionTrigger()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return Ok(new { message = "Garbage collection triggered successfully." });
    }
}
