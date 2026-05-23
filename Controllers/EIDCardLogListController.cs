using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Collections.Generic;

[Route("api/[controller]")]
[ApiController]
public class EIDCardLogController : ControllerBase
{
    private readonly EIDCardLogService _eidCardLogService;

    public EIDCardLogController(EIDCardLogService eidCardLogService)
    {
        _eidCardLogService = eidCardLogService;
    }

    // ✅ Supports both `?search=Zoha` and field-specific queries `?FullNameEnglish=Zoha`
    [HttpGet]
    public IActionResult GetEIDCardLogs(
        [FromQuery] string? search = null,  // General search (like Django)
        [FromQuery] string? IdNumber = null,
        [FromQuery] DateTime? IssueDate = null,
        [FromQuery] DateTime? ExpiryDate = null,
        [FromQuery] string? FullNameEnglish = null,
        [FromQuery] string? FullNameArabic = null,
        [FromQuery] string? Gender = null,
        [FromQuery] string? NationalityArabic = null,
        [FromQuery] string? NationalityEnglish = null,
        [FromQuery] DateTime? DateOfBirth = null,
        [FromQuery] string? MobilePhoneNumber = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool isPaginate = true,
        [FromQuery] string? ordering = null)
    {
        var searchResults = _eidCardLogService.SearchEIDCardLogs(
            search, IdNumber, IssueDate, ExpiryDate, FullNameEnglish, FullNameArabic,
            Gender, NationalityArabic, NationalityEnglish, DateOfBirth, MobilePhoneNumber,
            page, pageSize, isPaginate, ordering
        );

        return Ok(searchResults);
    }
}
