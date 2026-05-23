using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

public class JsonToEIDCardConverter
{
    public static async Task<EIDCard?> ProcessAndSaveEIDCard(
        string json,
        EIDCardService _eidCardService
    )
    {
        try
        {
            // Deserialize JSON into a Dictionary
            var data = JsonSerializer.Deserialize<Dictionary<string, object>>(json);

            if (data == null)
            {
                Console.WriteLine("Error: Invalid JSON data.");
                return null;
            }

            // Function to safely parse date fields
            DateTime? TryParseDate(string key)
            {
                if (data.TryGetValue(key, out var value))
                {
                    if (
                        value is JsonElement jsonElement
                        && jsonElement.ValueKind == JsonValueKind.String
                    )
                    {
                        string dateString = jsonElement.GetString();
                        if (
                            DateTime.TryParseExact(
                                dateString,
                                "dd/MM/yyyy",
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.None,
                                out DateTime parsedDate
                            )
                        )
                        {
                            return parsedDate;
                        }
                    }
                }
                return null;
            }

            // ✅ Convert CardHolderPhoto (Base64 to byte[])
            byte[]? cardHolderPhotoBytes = null;
            string? cardHolderPhotoBase64 = data.GetValueOrDefault("CardHolderPhoto")?.ToString();
            if (!string.IsNullOrWhiteSpace(cardHolderPhotoBase64))
            {
                cardHolderPhotoBytes = Base64Converter.ConvertBase64ToByteArray(
                    cardHolderPhotoBase64
                );
            }

            // ✅ Convert HolderSignatureImage (Base64 to byte[])
            byte[]? holderSignatureBytes = null;
            string? holderSignatureBase64 = data.GetValueOrDefault("HolderSignatureImage")
                ?.ToString();
            if (!string.IsNullOrWhiteSpace(holderSignatureBase64))
            {
                holderSignatureBytes = Base64TiffConverter.ConvertBase64TiffToPngByteArray(
                    holderSignatureBase64
                );
            }

            // Create EIDCard object and map all 76 fields
            var jsonData = new EIDCard
            {
                IdNumber = data.GetValueOrDefault("IdNumber")?.ToString(),
                CardNumber = data.GetValueOrDefault("CardNumber")?.ToString(),
                IdType = data.GetValueOrDefault("IdType")?.ToString(),
                IssueDate = TryParseDate("IssueDate"),
                ExpiryDate = TryParseDate("ExpiryDate"),
                DateOfBirth = TryParseDate("DateOfBirth"),
                PassportIssueDate = TryParseDate("PassportIssueDate"),
                PassportExpiryDate = TryParseDate("PassportExpiryDate"),
                DateOfGraduation = TryParseDate("DateOfGraduation"),
                TitleArabic = data.GetValueOrDefault("TitleArabic")?.ToString(),
                FullNameArabic = data.GetValueOrDefault("FullNameArabic")?.ToString(),
                TitleEnglish = data.GetValueOrDefault("TitleEnglish")?.ToString(),
                FullNameEnglish = data.GetValueOrDefault("FullNameEnglish")?.ToString(),
                Gender = data.GetValueOrDefault("Gender")?.ToString(),
                NationalityArabic = data.GetValueOrDefault("NationalityArabic")?.ToString(),
                NationalityEnglish = data.GetValueOrDefault("NationalityEnglish")?.ToString(),
                NationalityCode = data.GetValueOrDefault("NationalityCode")?.ToString(),
                PlaceOfBirthArabic = data.GetValueOrDefault("PlaceOfBirthArabic")?.ToString(),
                PlaceOfBirthEnglish = data.GetValueOrDefault("PlaceOfBirthEnglish")?.ToString(),
                OccupationCode = data.GetValueOrDefault("OccupationCode")?.ToString(),
                OccupationArabic = data.GetValueOrDefault("OccupationArabic")?.ToString(),
                OccupationEnglish = data.GetValueOrDefault("OccupationEnglish")?.ToString(),
                FamilyId = data.GetValueOrDefault("FamilyId")?.ToString(),
                OccupationTypeArabic = data.GetValueOrDefault("OccupationTypeArabic")?.ToString(),
                OccupationTypeEnglish = data.GetValueOrDefault("OccupationTypeEnglish")?.ToString(),
                OccupationFieldCode = data.GetValueOrDefault("OccupationFieldCode")?.ToString(),
                CompanyNameArabic = data.GetValueOrDefault("CompanyNameArabic")?.ToString(),
                CompanyNameEnglish = data.GetValueOrDefault("CompanyNameEnglish")?.ToString(),
                MaritalStatusCode = data.GetValueOrDefault("MaritalStatusCode")?.ToString(),
                HusbandIdNumber = data.GetValueOrDefault("HusbandIdNumber")?.ToString(),
                SponsorTypeCode = data.GetValueOrDefault("SponsorTypeCode")?.ToString(),
                SponsorUnifiedNumber = data.GetValueOrDefault("SponsorUnifiedNumber")?.ToString(),
                SponsorName = data.GetValueOrDefault("SponsorName")?.ToString(),
                ResidencyTypeCode = data.GetValueOrDefault("ResidencyTypeCode")?.ToString(),
                ResidencyNumber = data.GetValueOrDefault("ResidencyNumber")?.ToString(),
                ResidencyExpiryDate = TryParseDate("ResidencyExpiryDate"),
                PassportNumber = data.GetValueOrDefault("PassportNumber")?.ToString(),
                PassportTypeCode = data.GetValueOrDefault("PassportTypeCode")?.ToString(),
                PassportCountryCode = data.GetValueOrDefault("PassportCountryCode")?.ToString(),
                PassportCountryArabic = data.GetValueOrDefault("PassportCountryArabic")?.ToString(),
                PassportCountryEnglish = data.GetValueOrDefault("PassportCountryEnglish")
                    ?.ToString(),
                QualificationLevelCode = data.GetValueOrDefault("QualificationLevelCode")
                    ?.ToString(),
                QualificationLevelArabic = data.GetValueOrDefault("QualificationLevelArabic")
                    ?.ToString(),
                QualificationLevelEnglish = data.GetValueOrDefault("QualificationLevelEnglish")
                    ?.ToString(),
                DegreeDescriptionArabic = data.GetValueOrDefault("DegreeDescriptionArabic")
                    ?.ToString(),
                DegreeDescriptionEnglish = data.GetValueOrDefault("DegreeDescriptionEnglish")
                    ?.ToString(),
                FieldOfStudyCode = data.GetValueOrDefault("FieldOfStudyCode")?.ToString(),
                FieldOfStudyArabic = data.GetValueOrDefault("FieldOfStudyArabic")?.ToString(),
                FieldOfStudyEnglish = data.GetValueOrDefault("FieldOfStudyEnglish")?.ToString(),
                PlaceOfStudyArabic = data.GetValueOrDefault("PlaceOfStudyArabic")?.ToString(),
                PlaceOfStudyEnglish = data.GetValueOrDefault("PlaceOfStudyEnglish")?.ToString(),
                AddressTypeCode = data.GetValueOrDefault("AddressTypeCode")?.ToString(),
                LocationCode = data.GetValueOrDefault("LocationCode")?.ToString(),
                EmiratesCode = data.GetValueOrDefault("EmiratesCode")?.ToString(),
                EmiratesDescArabic = data.GetValueOrDefault("EmiratesDescArabic")?.ToString(),
                EmiratesDescEnglish = data.GetValueOrDefault("EmiratesDescEnglish")?.ToString(),
                CityCode = data.GetValueOrDefault("CityCode")?.ToString(),
                CityDescArabic = data.GetValueOrDefault("CityDescArabic")?.ToString(),
                CityDescEnglish = data.GetValueOrDefault("CityDescEnglish")?.ToString(),
                POBOX = data.GetValueOrDefault("POBOX")?.ToString(),
                StreetArabic = data.GetValueOrDefault("StreetArabic")?.ToString(),
                StreetEnglish = data.GetValueOrDefault("StreetEnglish")?.ToString(),
                AreaCode = data.GetValueOrDefault("AreaCode")?.ToString(),
                AreaDescArabic = data.GetValueOrDefault("AreaDescArabic")?.ToString(),
                AreaDescEnglish = data.GetValueOrDefault("AreaDescEnglish")?.ToString(),
                BuildingNameArabic = data.GetValueOrDefault("BuildingNameArabic")?.ToString(),
                BuildingNameEnglish = data.GetValueOrDefault("BuildingNameEnglish")?.ToString(),
                FlatNo = data.GetValueOrDefault("FlatNo")?.ToString(),
                ResidentPhoneNumber = data.GetValueOrDefault("ResidentPhoneNumber")?.ToString(),
                MobilePhoneNumber = data.GetValueOrDefault("MobilePhoneNumber")?.ToString(),
                Email = data.GetValueOrDefault("Email")?.ToString(),
                LandPhoneNumber = data.GetValueOrDefault("LandPhoneNumber")?.ToString(),
                CardHolderPhoto = cardHolderPhotoBytes,
                HolderSignatureImage = holderSignatureBytes,
            };
            // Before saving, check and remove old records if count exceeds 10000
            var totalRecords = await _eidCardService.GetTotalRecordCount();
            if (totalRecords >= 10000)
            {
                var recordsToDelete = await _eidCardService.GetOldestRecords(totalRecords - 9999);
                await _eidCardService.DeleteRecords(recordsToDelete);
                Console.WriteLine(
                    $"Removed {recordsToDelete.Count} oldest records to maintain 10000 record limit"
                );
            }

            // Save to the database
            int eidCardId = _eidCardService.SaveOrUpdateEIDCard(jsonData, out string message);
            Console.WriteLine(
                "✅ EID Card saved successfully: " + message + " (ID: " + eidCardId + ")"
            );
            return jsonData;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing EID card: {ex.Message}");
            return null;
        }
    }
}
