using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class EIDCardLogService
{
    private readonly ApplicationDbContext _context;

    public EIDCardLogService(ApplicationDbContext context)
    {
        _context = context;
    }

    // ✅ Log EIDCard Insertions
    public async Task LogEIDCardInsertion(int eidCardId)
    {
        var logEntry = new EIDCardLog { EIDCardId = eidCardId, InsertedAt = DateTime.UtcNow };

        // Check total count
        var totalLogs = await _context.EIDCardLogs.CountAsync();
        if (totalLogs >= 20000)
        {
            // Get and delete oldest logs
            var logsToDelete = await _context
                .EIDCardLogs.OrderBy(log => log.InsertedAt)
                .Take(totalLogs - 19999)
                .ToListAsync();

            _context.EIDCardLogs.RemoveRange(logsToDelete);
            LoggerHelper.Log(
                $"Removed {logsToDelete.Count} oldest logs to maintain 20000 record limit"
            );
        }

        await _context.EIDCardLogs.AddAsync(logEntry);
        await _context.SaveChangesAsync();
    }

    // ✅ Get Logs with Pagination
    public PaginatedResult<EIDCardLogDTO> GetEIDCardLogs(int page, int pageSize)
    {
        var query = _context
            .EIDCardLogs.Include(log => log.EIDCard)
            .OrderByDescending(log => log.InsertedAt)
            .Select(log => EIDCardLogDTO.FromEntity(log));

        int totalRecords = query.Count();
        var logs = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PaginatedResult<EIDCardLogDTO>
        {
            TotalRecords = totalRecords,
            PageSize = pageSize,
            Logs = logs,
        };
    }

    // ✅ Retrieve a single EIDCardLog by id
    public EIDCardLog? GetEIDCardLogById(int id)
    {
        return _context.EIDCardLogs.Include(log => log.EIDCard).FirstOrDefault(e => e.Id == id);
    }

    // ✅ Combined Search (General + Field-Specific) with Pagination
    public PaginatedResult<EIDCardLogDTO> SearchEIDCardLogs(
        string? search,
        string? idNumber,
        DateTime? issueDate,
        DateTime? expiryDate,
        string? fullNameEnglish,
        string? fullNameArabic,
        string? gender,
        string? nationalityArabic,
        string? nationalityEnglish,
        DateTime? dateOfBirth,
        string? mobilePhoneNumber,
        int page,
        int pageSize,
        bool isPaginate,
        string? ordering
    )
    {
        var query = _context.EIDCardLogs.Include(log => log.EIDCard).AsQueryable();

        if (!string.IsNullOrWhiteSpace(ordering))
        {
            // Simple ordering implementation (ascending only for demo purposes)
            if (ordering.Equals("insertedAt", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(log => log.InsertedAt);
            else if (ordering.Equals("-insertedAt", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(log => log.InsertedAt);
            // Add more ordering fields as needed
            else if (ordering.Equals("fullNameEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(log => log.EIDCard.FullNameEnglish);
            else if (ordering.Equals("-fullNameEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(log => log.EIDCard.FullNameEnglish);
            else if (ordering.Equals("idNumber", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(log => log.EIDCard.IdNumber);
            else if (ordering.Equals("-idNumber", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(log => log.EIDCard.IdNumber);
            else if (ordering.Equals("nationalityEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(log => log.EIDCard.NationalityEnglish);
            else if (ordering.Equals("-nationalityEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(log => log.EIDCard.NationalityEnglish);
            else if (ordering.Equals("dateOfBirth", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(log => log.EIDCard.DateOfBirth);
            else if (ordering.Equals("-dateOfBirth", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(log => log.EIDCard.DateOfBirth);
            else if (ordering.Equals("gender", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(log => log.EIDCard.Gender);
            else if (ordering.Equals("-gener", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(log => log.EIDCard.Gender);
            else if (ordering.Equals("expiryDate", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(log => log.EIDCard.ExpiryDate);
            else if (ordering.Equals("-expiryDate", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(log => log.EIDCard.ExpiryDate);
        }
        else
        {
            query = query.OrderByDescending(log => log.InsertedAt); // Default ordering
        }
        // ✅ General Case-Insensitive Search Across Multiple Fields
        if (!string.IsNullOrWhiteSpace(search))
        {
            string searchLower = search.ToLower();
            query = query.Where(log =>
                log.EIDCard.IdNumber.ToLower().Contains(searchLower)
                || log.EIDCard.FullNameEnglish.ToLower().Contains(searchLower)
                || log.EIDCard.FullNameArabic.ToLower().Contains(searchLower)
                || log.EIDCard.Gender.ToLower().Contains(searchLower)
                || log.EIDCard.NationalityEnglish.ToLower().Contains(searchLower)
                || log.EIDCard.MobilePhoneNumber.ToLower().Contains(searchLower)
            );
        }

        // ✅ Field-Specific Searches (Case-Insensitive)
        if (!string.IsNullOrWhiteSpace(idNumber))
            query = query.Where(log => log.EIDCard.IdNumber.ToLower().Contains(idNumber.ToLower()));

        if (issueDate.HasValue)
            query = query.Where(log => log.EIDCard.IssueDate == issueDate.Value);

        if (expiryDate.HasValue)
            query = query.Where(log => log.EIDCard.ExpiryDate == expiryDate.Value);

        if (!string.IsNullOrWhiteSpace(fullNameEnglish))
            query = query.Where(log =>
                log.EIDCard.FullNameEnglish.ToLower().Contains(fullNameEnglish.ToLower())
            );

        if (!string.IsNullOrWhiteSpace(fullNameArabic))
            query = query.Where(log =>
                log.EIDCard.FullNameArabic.ToLower().Contains(fullNameArabic.ToLower())
            );

        if (!string.IsNullOrWhiteSpace(gender))
            query = query.Where(log => log.EIDCard.Gender.ToLower() == gender.ToLower());

        if (!string.IsNullOrWhiteSpace(nationalityArabic))
            query = query.Where(log =>
                log.EIDCard.NationalityArabic.ToLower().Contains(nationalityArabic.ToLower())
            );

        if (!string.IsNullOrWhiteSpace(nationalityEnglish))
            query = query.Where(log =>
                log.EIDCard.NationalityEnglish.ToLower().Contains(nationalityEnglish.ToLower())
            );

        if (dateOfBirth.HasValue)
            query = query.Where(log => log.EIDCard.DateOfBirth == dateOfBirth.Value);

        if (!string.IsNullOrWhiteSpace(mobilePhoneNumber))
            query = query.Where(log =>
                log.EIDCard.MobilePhoneNumber.ToLower().Contains(mobilePhoneNumber.ToLower())
            );

        // ✅ Apply Pagination
        int totalRecords = query.Count();
        if(!isPaginate)
        {
            page = 1;
            pageSize = totalRecords > 0 ? totalRecords : 1; // Return all records
        }
        var logs = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(log => EIDCardLogDTO.FromEntity(log)) // ✅ Convert to DTO
            .ToList();

        return new PaginatedResult<EIDCardLogDTO>
        {
            TotalRecords = totalRecords,
            PageSize = pageSize,
            Logs = logs,
        };
    }

    public bool DeleteEIDCardLog(int id)
    {
        var eidCardLog = _context.EIDCardLogs.FirstOrDefault(log => log.Id == id);

        if (eidCardLog == null)
        {
            LoggerHelper.Log("❌ EIDCardLog not found.");
            return false;
        }

        _context.EIDCardLogs.Remove(eidCardLog);
        _context.SaveChanges();
        LoggerHelper.Log("✅ EIDCardLog deleted successfully.");
        return true;
    }
}
