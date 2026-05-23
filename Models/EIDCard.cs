using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

[Index(nameof(IdNumber), IsUnique = true)]
public class EIDCard
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime UpdatedTime { get; set; } = DateTime.UtcNow;

    public string? IdNumber { get; set; } // Unique Identification Number

    public string? CardNumber { get; set; } // Unique Card Number

    public string? IdType { get; set; } // "ID", "IR", "IL"
    public DateTime? IssueDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? TitleArabic { get; set; }
    public string? FullNameArabic { get; set; }
    public string? TitleEnglish { get; set; }
    public string? FullNameEnglish { get; set; }
    public string? Gender { get; set; } // "M", "F"
    public string? NationalityArabic { get; set; }
    public string? NationalityEnglish { get; set; }
    public string? NationalityCode { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? PlaceOfBirthArabic { get; set; }
    public string? PlaceOfBirthEnglish { get; set; }

    // Occupation Details
    public string? OccupationCode { get; set; }
    public string? OccupationArabic { get; set; }
    public string? OccupationEnglish { get; set; }
    public string? FamilyId { get; set; }
    public string? OccupationTypeArabic { get; set; }
    public string? OccupationTypeEnglish { get; set; }
    public string? OccupationFieldCode { get; set; }

    // Company Details
    public string? CompanyNameArabic { get; set; }
    public string? CompanyNameEnglish { get; set; }

    // Marital Details
    public string? MaritalStatusCode { get; set; }
    public string? HusbandIdNumber { get; set; }

    // Sponsor Details
    public string? SponsorTypeCode { get; set; }
    public string? SponsorUnifiedNumber { get; set; }
    public string? SponsorName { get; set; }

    // Residency Details
    public string? ResidencyTypeCode { get; set; }
    public string? ResidencyNumber { get; set; }
    public DateTime? ResidencyExpiryDate { get; set; }

    // Passport Details
    public string? PassportNumber { get; set; }
    public string? PassportTypeCode { get; set; }
    public string? PassportCountryCode { get; set; }
    public string? PassportCountryArabic { get; set; }
    public string? PassportCountryEnglish { get; set; }
    public DateTime? PassportIssueDate { get; set; }
    public DateTime? PassportExpiryDate { get; set; }

    // Education Details
    public string? QualificationLevelCode { get; set; }
    public string? QualificationLevelArabic { get; set; }
    public string? QualificationLevelEnglish { get; set; }
    public string? DegreeDescriptionArabic { get; set; }
    public string? DegreeDescriptionEnglish { get; set; }
    public string? FieldOfStudyCode { get; set; }
    public string? FieldOfStudyArabic { get; set; }
    public string? FieldOfStudyEnglish { get; set; }
    public string? PlaceOfStudyArabic { get; set; }
    public string? PlaceOfStudyEnglish { get; set; }
    public DateTime? DateOfGraduation { get; set; }

    // Mother Details
    public string? MotherFullNameArabic { get; set; }
    public string? MotherFullNameEnglish { get; set; }

    // Address Details
    public string? AddressTypeCode { get; set; }
    public string? LocationCode { get; set; }
    public string? EmiratesCode { get; set; }
    public string? EmiratesDescArabic { get; set; }
    public string? EmiratesDescEnglish { get; set; }
    public string? CityCode { get; set; }
    public string? CityDescArabic { get; set; }
    public string? CityDescEnglish { get; set; }
    public string? StreetArabic { get; set; }
    public string? StreetEnglish { get; set; }
    public string? POBOX { get; set; }
    public string? AreaCode { get; set; }
    public string? AreaDescArabic { get; set; }
    public string? AreaDescEnglish { get; set; }
    public string? BuildingNameArabic { get; set; }
    public string? BuildingNameEnglish { get; set; }
    public string? FlatNo { get; set; }
    public string? ResidentPhoneNumber { get; set; }
    public string? MobilePhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? LandPhoneNumber { get; set; }

    // Photo & Signature
    public byte[]? CardHolderPhoto { get; set; } // Store as byte array
    public byte[]? HolderSignatureImage { get; set; } // Store as byte array
    // ✅ Fix: Add navigation property to reference logs
    [JsonIgnore]
    public virtual ICollection<EIDCardLog> EIDCardLogs { get; set; } = new List<EIDCardLog>();


    public void UpdateTimestamp()
    {
        UpdatedTime = DateTime.UtcNow;
    }
}
