using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class EIDCardService
{
    private readonly ApplicationDbContext _context;
    private readonly EIDCardLogService _eidCardLogService;

    public EIDCardService(ApplicationDbContext context, EIDCardLogService eidCardLogService)
    {
        _context = context;
        _eidCardLogService = eidCardLogService;
    }

    // ✅ Save or Update EIDCard
    public int SaveOrUpdateEIDCard(EIDCard jsonData, out string message)
    {
        var existingCard = _context.EIDCards.FirstOrDefault(c => c.IdNumber == jsonData.IdNumber);
        int eidCardId;

        if (existingCard != null)
        {
            // ✅ Only update necessary fields
            existingCard.FullNameEnglish = jsonData.FullNameEnglish;
            existingCard.FullNameArabic = jsonData.FullNameArabic;
            existingCard.ExpiryDate = jsonData.ExpiryDate;

            _context.SaveChanges();
            message = "EID Card updated successfully!";
            eidCardId = existingCard.Id;
        }
        else
        {
            _context.EIDCards.Add(jsonData);
            _context.SaveChanges();
            eidCardId = jsonData.Id;
            message = "New EID Card created successfully!";
        }

        _eidCardLogService.LogEIDCardInsertion(eidCardId);
        return eidCardId;
    }

    // ✅ Restrict deletion if logs exist
    public bool DeleteEIDCard(int id)
    {
        var eidCard = _context
            .EIDCards.Include(e => e.EIDCardLogs) // ✅ Ensure related logs are included
            .FirstOrDefault(e => e.Id == id);

        if (eidCard == null)
        {
            LoggerHelper.Log("❌ EIDCard not found.");
            return false;
        }

        if (eidCard.EIDCardLogs.Any()) // ✅ Prevent deletion if logs exist
        {
            LoggerHelper.Log("❌ Cannot delete EIDCard because logs exist.");
            return false;
        }

        _context.EIDCards.Remove(eidCard);
        _context.SaveChanges();
        LoggerHelper.Log("✅ EIDCard deleted successfully.");
        return true;
    }

    // ✅ Retrieve a single EIDCard by IdNumber
    public EIDCard? GetEIDCardById(int id)
    {
        return _context.EIDCards.FirstOrDefault(e => e.Id == id);
    }

    // ✅ Search and paginate results
    public PaginatedResult<EIDCardDTO> SearchEIDCards(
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
        bool isPaginate = true,
        string? ordering = null
    )
    {
        var query = _context.EIDCards.AsQueryable();

        if (!string.IsNullOrWhiteSpace(ordering))
        {
            // Add more ordering fields as needed
            if (ordering.Equals("fullNameEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(card => card.FullNameEnglish);
            else if (ordering.Equals("-fullNameEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(card => card.FullNameEnglish);
            else if (ordering.Equals("idNumber", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(card => card.IdNumber);
            else if (ordering.Equals("-idNumber", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(card => card.IdNumber);
            else if (ordering.Equals("nationalityEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(card => card.NationalityEnglish);
            else if (ordering.Equals("-nationalityEnglish", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(card => card.NationalityEnglish);
            else if (ordering.Equals("dateOfBirth", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(card => card.DateOfBirth);
            else if (ordering.Equals("-dateOfBirth", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(card => card.DateOfBirth);
            else if (ordering.Equals("gender", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(card => card.Gender);
            else if (ordering.Equals("-gener", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(card => card.Gender);
            else if (ordering.Equals("expiryDate", StringComparison.OrdinalIgnoreCase))
                query = query.OrderBy(card => card.ExpiryDate);
            else if (ordering.Equals("-expiryDate", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(card => card.ExpiryDate);
        }
        else
        {
            query = query.OrderByDescending(card => card.CreatedTime); // Default ordering
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string searchLower = search.ToLower();
            query = query.Where(card =>
                card.IdNumber.ToLower().Contains(searchLower)
                || card.FullNameEnglish.ToLower().Contains(searchLower)
                || card.FullNameArabic.ToLower().Contains(searchLower)
                || card.Gender.ToLower().Contains(searchLower)
                || card.NationalityEnglish.ToLower().Contains(searchLower)
                || card.MobilePhoneNumber.ToLower().Contains(searchLower)
            );
        }

        if (!string.IsNullOrWhiteSpace(idNumber))
            query = query.Where(card => card.IdNumber.ToLower().Contains(idNumber.ToLower()));

        if (issueDate.HasValue)
            query = query.Where(card => card.IssueDate == issueDate.Value);

        if (expiryDate.HasValue)
            query = query.Where(card => card.ExpiryDate == expiryDate.Value);

        if (!string.IsNullOrWhiteSpace(fullNameEnglish))
            query = query.Where(card =>
                card.FullNameEnglish.ToLower().Contains(fullNameEnglish.ToLower())
            );

        if (!string.IsNullOrWhiteSpace(fullNameArabic))
            query = query.Where(card =>
                card.FullNameArabic.ToLower().Contains(fullNameArabic.ToLower())
            );

        if (!string.IsNullOrWhiteSpace(gender))
            query = query.Where(card => card.Gender.ToLower() == gender.ToLower());

        if (!string.IsNullOrWhiteSpace(nationalityArabic))
            query = query.Where(card =>
                card.NationalityArabic.ToLower().Contains(nationalityArabic.ToLower())
            );

        if (!string.IsNullOrWhiteSpace(nationalityEnglish))
            query = query.Where(card =>
                card.NationalityEnglish.ToLower().Contains(nationalityEnglish.ToLower())
            );

        if (dateOfBirth.HasValue)
            query = query.Where(card => card.DateOfBirth == dateOfBirth.Value);

        if (!string.IsNullOrWhiteSpace(mobilePhoneNumber))
            query = query.Where(card =>
                card.MobilePhoneNumber.ToLower().Contains(mobilePhoneNumber.ToLower())
            );

        int totalRecords = query.Count();
        if (!isPaginate)
        {
            page = 1;
            pageSize = totalRecords > 0 ? totalRecords : 1; // Return all records
        }
        var cards = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(card => EIDCardDTO.FromEntity(card))
            .ToList();

        return new PaginatedResult<EIDCardDTO>
        {
            TotalRecords = totalRecords,
            PageSize = pageSize,
            Logs = cards,
        };
    }

    public async Task<int> GetTotalRecordCount()
    {
        return await _context.EIDCards.CountAsync();
    }

    public async Task<List<EIDCard>> GetOldestRecords(int count)
    {
        return await _context.EIDCards.OrderBy(e => e.UpdatedTime).Take(count).ToListAsync();
    }

    public async Task DeleteRecords(List<EIDCard> records)
    {
        // Get all related log IDs
        var cardIds = records.Select(r => r.Id).ToList();
        var relatedLogs = await _context
            .EIDCardLogs.Where(log => cardIds.Contains(log.EIDCardId))
            .ToListAsync();

        // Remove logs first (child records)
        _context.EIDCardLogs.RemoveRange(relatedLogs);

        // Then remove the cards (parent records)
        _context.EIDCards.RemoveRange(records);

        await _context.SaveChangesAsync();
        LoggerHelper.Log($"Deleted {relatedLogs.Count} logs and {records.Count} cards");
    }
}
