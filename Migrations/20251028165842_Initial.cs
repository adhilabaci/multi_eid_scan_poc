using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "APIFields",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    JsonKey = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    FriendlyName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    CustomJsonKey = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    Order = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APIFields", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AutoFillFields",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    JsonKey = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    FriendlyName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    Order = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutoFillFields", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EIDCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CreatedTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IdNumber = table.Column<string>(type: "TEXT", nullable: true),
                    CardNumber = table.Column<string>(type: "TEXT", nullable: true),
                    IdType = table.Column<string>(type: "TEXT", nullable: true),
                    IssueDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExpiryDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TitleArabic = table.Column<string>(type: "TEXT", nullable: true),
                    FullNameArabic = table.Column<string>(type: "TEXT", nullable: true),
                    TitleEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    FullNameEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    Gender = table.Column<string>(type: "TEXT", nullable: true),
                    NationalityArabic = table.Column<string>(type: "TEXT", nullable: true),
                    NationalityEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    NationalityCode = table.Column<string>(type: "TEXT", nullable: true),
                    DateOfBirth = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PlaceOfBirthArabic = table.Column<string>(type: "TEXT", nullable: true),
                    PlaceOfBirthEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    OccupationCode = table.Column<string>(type: "TEXT", nullable: true),
                    OccupationArabic = table.Column<string>(type: "TEXT", nullable: true),
                    OccupationEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    FamilyId = table.Column<string>(type: "TEXT", nullable: true),
                    OccupationTypeArabic = table.Column<string>(type: "TEXT", nullable: true),
                    OccupationTypeEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    OccupationFieldCode = table.Column<string>(type: "TEXT", nullable: true),
                    CompanyNameArabic = table.Column<string>(type: "TEXT", nullable: true),
                    CompanyNameEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    MaritalStatusCode = table.Column<string>(type: "TEXT", nullable: true),
                    HusbandIdNumber = table.Column<string>(type: "TEXT", nullable: true),
                    SponsorTypeCode = table.Column<string>(type: "TEXT", nullable: true),
                    SponsorUnifiedNumber = table.Column<string>(type: "TEXT", nullable: true),
                    SponsorName = table.Column<string>(type: "TEXT", nullable: true),
                    ResidencyTypeCode = table.Column<string>(type: "TEXT", nullable: true),
                    ResidencyNumber = table.Column<string>(type: "TEXT", nullable: true),
                    ResidencyExpiryDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PassportNumber = table.Column<string>(type: "TEXT", nullable: true),
                    PassportTypeCode = table.Column<string>(type: "TEXT", nullable: true),
                    PassportCountryCode = table.Column<string>(type: "TEXT", nullable: true),
                    PassportCountryArabic = table.Column<string>(type: "TEXT", nullable: true),
                    PassportCountryEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    PassportIssueDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PassportExpiryDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    QualificationLevelCode = table.Column<string>(type: "TEXT", nullable: true),
                    QualificationLevelArabic = table.Column<string>(type: "TEXT", nullable: true),
                    QualificationLevelEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    DegreeDescriptionArabic = table.Column<string>(type: "TEXT", nullable: true),
                    DegreeDescriptionEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    FieldOfStudyCode = table.Column<string>(type: "TEXT", nullable: true),
                    FieldOfStudyArabic = table.Column<string>(type: "TEXT", nullable: true),
                    FieldOfStudyEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    PlaceOfStudyArabic = table.Column<string>(type: "TEXT", nullable: true),
                    PlaceOfStudyEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    DateOfGraduation = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MotherFullNameArabic = table.Column<string>(type: "TEXT", nullable: true),
                    MotherFullNameEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    AddressTypeCode = table.Column<string>(type: "TEXT", nullable: true),
                    LocationCode = table.Column<string>(type: "TEXT", nullable: true),
                    EmiratesCode = table.Column<string>(type: "TEXT", nullable: true),
                    EmiratesDescArabic = table.Column<string>(type: "TEXT", nullable: true),
                    EmiratesDescEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    CityCode = table.Column<string>(type: "TEXT", nullable: true),
                    CityDescArabic = table.Column<string>(type: "TEXT", nullable: true),
                    CityDescEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    StreetArabic = table.Column<string>(type: "TEXT", nullable: true),
                    StreetEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    POBOX = table.Column<string>(type: "TEXT", nullable: true),
                    AreaCode = table.Column<string>(type: "TEXT", nullable: true),
                    AreaDescArabic = table.Column<string>(type: "TEXT", nullable: true),
                    AreaDescEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    BuildingNameArabic = table.Column<string>(type: "TEXT", nullable: true),
                    BuildingNameEnglish = table.Column<string>(type: "TEXT", nullable: true),
                    FlatNo = table.Column<string>(type: "TEXT", nullable: true),
                    ResidentPhoneNumber = table.Column<string>(type: "TEXT", nullable: true),
                    MobilePhoneNumber = table.Column<string>(type: "TEXT", nullable: true),
                    Email = table.Column<string>(type: "TEXT", nullable: true),
                    LandPhoneNumber = table.Column<string>(type: "TEXT", nullable: true),
                    CardHolderPhoto = table.Column<byte[]>(type: "BLOB", nullable: true),
                    HolderSignatureImage = table.Column<byte[]>(type: "BLOB", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EIDCards", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PostingResultLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PostedEndpoint = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    PostedData = table.Column<string>(type: "TEXT", nullable: false),
                    PostedTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ResponseStatus = table.Column<bool>(type: "INTEGER", nullable: false),
                    ServerResponse = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostingResultLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EIDCardLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EIDCardId = table.Column<int>(type: "INTEGER", nullable: false),
                    InsertedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EIDCardLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EIDCardLogs_EIDCards_EIDCardId",
                        column: x => x.EIDCardId,
                        principalTable: "EIDCards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EIDCardLogs_EIDCardId",
                table: "EIDCardLogs",
                column: "EIDCardId");

            migrationBuilder.CreateIndex(
                name: "IX_EIDCards_IdNumber",
                table: "EIDCards",
                column: "IdNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "APIFields");

            migrationBuilder.DropTable(
                name: "AutoFillFields");

            migrationBuilder.DropTable(
                name: "EIDCardLogs");

            migrationBuilder.DropTable(
                name: "PostingResultLogs");

            migrationBuilder.DropTable(
                name: "EIDCards");
        }
    }
}
