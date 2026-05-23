using System;
using System.Collections.Generic;

public class EIDCardLogSearchViewModel
{
    // ✅ Search Filters
    public string IdNumber { get; set; }
    public DateTime? IssueDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string FullNameEnglish { get; set; }
    public string FullNameArabic { get; set; }
    public string Gender { get; set; }
    public string NationalityArabic { get; set; }
    public string NationalityEnglish { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string MobilePhoneNumber { get; set; }

    // ✅ Search Results (List of Matching Logs)
    public List<EIDCardLogDTO> SearchResults { get; set; }
}
