using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class PostingResultLogsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public PostingResultLogsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedResult<PostingResultLogs>>> GetLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? idNumber = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null
    )
    {
        if (page < 1)
            page = 1;
        if (pageSize < 1)
            pageSize = 10;
        if (pageSize > 100)
            pageSize = 100;

        var query = _context.PostingResultLogs.AsQueryable();

        // Search by IdNumber in PostedData
        if (!string.IsNullOrWhiteSpace(idNumber))
        {
            query = query.Where(l => l.PostedData.Contains(idNumber));
        }

        // Date range filter
        if (startDate.HasValue)
        {
            query = query.Where(l => l.PostedTime >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(l => l.PostedTime <= endDate.Value.AddDays(1));
        }

        query = query.OrderByDescending(l => l.PostedTime);

        var totalRecords = await query.CountAsync();
        var logs = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return Ok(
            new PaginatedResult<PostingResultLogs>
            {
                TotalRecords = totalRecords,
                PageSize = pageSize,
                Logs = logs,
            }
        );
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PostingResultLogs>> GetLogById(int id)
    {
        try
        {
            var log = await _context.PostingResultLogs.FirstOrDefaultAsync(l => l.Id == id);

            if (log == null)
            {
                return NotFound(new { message = "Log not found" });
            }

            return Ok(log);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error retrieving log", error = ex.Message });
        }
    }
}
