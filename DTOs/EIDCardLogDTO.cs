public class EIDCardLogDTO
{
    public int Id { get; set; }
    public int EIDCardId { get; set; }
    public DateTime InsertedAt { get; set; }

    public EIDCardDTO EIDCard { get; set; }

    // ✅ Factory method to convert `EIDCardLog` entity to DTO
    public static EIDCardLogDTO FromEntity(EIDCardLog log)
    {
        return new EIDCardLogDTO
        {
            Id = log.Id,
            EIDCardId = log.EIDCardId,
            InsertedAt = log.InsertedAt,
            EIDCard = log.EIDCard != null ? EIDCardDTO.FromEntity(log.EIDCard) : null
        };
    }
}

public class EIDCardDTO
{
    public int Id { get; set; }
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

    // ✅ Factory method to convert `EIDCard` entity to DTO
    public static EIDCardDTO FromEntity(EIDCard card)
    {
        return new EIDCardDTO
        {
            Id = card.Id,
            IdNumber = card.IdNumber,
            IssueDate = card.IssueDate,
            ExpiryDate = card.ExpiryDate,
            FullNameEnglish = card.FullNameEnglish,
            FullNameArabic = card.FullNameArabic,
            Gender = card.Gender,
            NationalityArabic = card.NationalityArabic,
            NationalityEnglish = card.NationalityEnglish,
            DateOfBirth = card.DateOfBirth,
            MobilePhoneNumber = card.MobilePhoneNumber
        };
    }
}
