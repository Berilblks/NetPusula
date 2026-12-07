using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NetPusula.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddExamProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ExamProfileId",
                table: "UserExams",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProfileCatalogVersion",
                table: "UserExams",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProfileQuestionCapacity",
                table: "UserExams",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SelectedSectionIdsJson",
                table: "UserExams",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExamProfileIdSnapshot",
                table: "MockExams",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProfileCatalogVersionSnapshot",
                table: "MockExams",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SelectedSectionIdsSnapshot",
                table: "MockExams",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresProfile",
                table: "Exams",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ExamProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    LanguageCode = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    CatalogVersion = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamProfiles", x => x.Id);
                    table.UniqueConstraint("AK_ExamProfiles_Id_ExamId", x => new { x.Id, x.ExamId });
                    table.ForeignKey(
                        name: "FK_ExamProfiles_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamProfileSections",
                columns: table => new
                {
                    ExamProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamSectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExamId = table.Column<Guid>(type: "uuid", nullable: false),
                    AlternativeGroupCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamProfileSections", x => new { x.ExamProfileId, x.ExamSectionId });
                    table.ForeignKey(
                        name: "FK_ExamProfileSections_ExamProfiles_ExamProfileId_ExamId",
                        columns: x => new { x.ExamProfileId, x.ExamId },
                        principalTable: "ExamProfiles",
                        principalColumns: new[] { "Id", "ExamId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamProfileSections_ExamSections_ExamSectionId_ExamId",
                        columns: x => new { x.ExamSectionId, x.ExamId },
                        principalTable: "ExamSections",
                        principalColumns: new[] { "Id", "ExamId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ExamProfiles",
                columns: new[] { "Id", "CatalogVersion", "Code", "CreatedAtUtc", "ExamId", "IsActive", "LanguageCode", "Name", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000005001"), 2, "GENEL", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), true, null, "MSÜ", null },
                    { new Guid("00000000-0000-0000-0000-000000006001"), 2, "DE", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "DE", "Almanca", null },
                    { new Guid("00000000-0000-0000-0000-000000006002"), 2, "AR", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "AR", "Arapça", null },
                    { new Guid("00000000-0000-0000-0000-000000006003"), 2, "FR", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "FR", "Fransızca", null },
                    { new Guid("00000000-0000-0000-0000-000000006004"), 2, "EN", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "EN", "İngilizce", null },
                    { new Guid("00000000-0000-0000-0000-000000006005"), 2, "RU", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "RU", "Rusça", null },
                    { new Guid("00000000-0000-0000-0000-000000006006"), 2, "FA", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "FA", "Farsça", null },
                    { new Guid("00000000-0000-0000-0000-000000006007"), 2, "EL", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "EL", "Yunanca", null },
                    { new Guid("00000000-0000-0000-0000-000000006008"), 2, "BG", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "BG", "Bulgarca", null },
                    { new Guid("00000000-0000-0000-0000-000000006009"), 2, "ES", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "ES", "İspanyolca", null },
                    { new Guid("00000000-0000-0000-0000-000000006010"), 2, "IT", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), true, "IT", "İtalyanca", null }
                });

            migrationBuilder.InsertData(
                table: "ExamSections",
                columns: new[] { "Id", "Code", "CreatedAtUtc", "ExamId", "GroupCode", "GroupName", "IsActive", "Name", "PenaltyDivisor", "QuestionCount", "ScoringMode", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000510"), "DIN", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Din Kültürü", 4m, 5, 0, 50, null },
                    { new Guid("00000000-0000-0000-0000-000000000511"), "ALTERNATIF_FELSEFE", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Alternatif Felsefe", 4m, 5, 0, 50, null }
                });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                column: "RequiresProfile",
                value: false);

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000002"),
                column: "RequiresProfile",
                value: false);

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000003"),
                column: "RequiresProfile",
                value: false);

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000004"),
                column: "RequiresProfile",
                value: false);

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000005"),
                columns: new[] { "CatalogVersion", "HasCompleteSectionConfiguration", "RequiresProfile", "UnavailableReason" },
                values: new object[] { 2, true, true, "ClientIntegrationRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000006"),
                columns: new[] { "CatalogVersion", "HasCompleteSectionConfiguration", "RequiresProfile", "UnavailableReason" },
                values: new object[] { 2, true, true, "ClientIntegrationRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000007"),
                column: "RequiresProfile",
                value: false);

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000008"),
                column: "RequiresProfile",
                value: false);

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000009"),
                column: "RequiresProfile",
                value: false);

            migrationBuilder.InsertData(
                table: "Exams",
                columns: new[] { "Id", "CatalogVersion", "CategoryCode", "Code", "CreatedAtUtc", "Description", "HasCompleteSectionConfiguration", "IsActive", "IsSelectable", "Name", "RequiresProfile", "SortOrder", "SourceReference", "UnavailableReason", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000010"), 1, "YKS", "TYT", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, false, "YKS TYT", true, 100, "https://dokuman.osym.gov.tr/pdfdokuman/2026/YKS/basvuru_kilavuz06022026.pdf", "ClientIntegrationRequired", null },
                    { new Guid("00000000-0000-0000-0000-000000000011"), 1, "YKS", "AYT", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, false, "YKS AYT", true, 110, "https://dokuman.osym.gov.tr/pdfdokuman/2026/YKS/basvuru_kilavuz06022026.pdf", "ClientIntegrationRequired", null },
                    { new Guid("00000000-0000-0000-0000-000000000012"), 1, "YKS", "YDT", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, false, "YKS YDT", true, 120, "https://dokuman.osym.gov.tr/pdfdokuman/2026/YKS/basvuru_kilavuz06022026.pdf", "ClientIntegrationRequired", null }
                });

            migrationBuilder.InsertData(
                table: "ExamProfileSections",
                columns: new[] { "ExamProfileId", "ExamSectionId", "AlternativeGroupCode", "ExamId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000501"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000502"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000503"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000504"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000506"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000507"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000508"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000509"), null, new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000510"), "DIN_ALTERNATIFI", new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000005001"), new Guid("00000000-0000-0000-0000-000000000511"), "DIN_ALTERNATIFI", new Guid("00000000-0000-0000-0000-000000000005") },
                    { new Guid("00000000-0000-0000-0000-000000006001"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006002"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006003"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006004"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006005"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006006"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006007"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006008"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006009"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") },
                    { new Guid("00000000-0000-0000-0000-000000006010"), new Guid("00000000-0000-0000-0000-000000000601"), null, new Guid("00000000-0000-0000-0000-000000000006") }
                });

            migrationBuilder.InsertData(
                table: "ExamProfiles",
                columns: new[] { "Id", "CatalogVersion", "Code", "CreatedAtUtc", "ExamId", "IsActive", "LanguageCode", "Name", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000010001"), 1, "GENEL", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), true, null, "TYT", null },
                    { new Guid("00000000-0000-0000-0000-000000011001"), 1, "SAY", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), true, null, "Sayısal", null },
                    { new Guid("00000000-0000-0000-0000-000000011002"), 1, "EA", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), true, null, "Eşit Ağırlık", null },
                    { new Guid("00000000-0000-0000-0000-000000011003"), 1, "SOZ", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), true, null, "Sözel", null },
                    { new Guid("00000000-0000-0000-0000-000000012001"), 1, "DE", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000012"), true, "DE", "Almanca", null },
                    { new Guid("00000000-0000-0000-0000-000000012002"), 1, "AR", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000012"), true, "AR", "Arapça", null },
                    { new Guid("00000000-0000-0000-0000-000000012003"), 1, "FR", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000012"), true, "FR", "Fransızca", null },
                    { new Guid("00000000-0000-0000-0000-000000012004"), 1, "EN", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000012"), true, "EN", "İngilizce", null },
                    { new Guid("00000000-0000-0000-0000-000000012005"), 1, "RU", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000012"), true, "RU", "Rusça", null }
                });

            migrationBuilder.InsertData(
                table: "ExamSections",
                columns: new[] { "Id", "Code", "CreatedAtUtc", "ExamId", "GroupCode", "GroupName", "IsActive", "Name", "PenaltyDivisor", "QuestionCount", "ScoringMode", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000001001"), "TURKCE", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "TURKCE", "Türkçe", true, "Türkçe", 4m, 40, 0, 0, null },
                    { new Guid("00000000-0000-0000-0000-000000001002"), "TARIH", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "SOSYAL", "Sosyal Bilimler", true, "Tarih", 4m, 5, 0, 10, null },
                    { new Guid("00000000-0000-0000-0000-000000001003"), "COGRAFYA", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "SOSYAL", "Sosyal Bilimler", true, "Coğrafya", 4m, 5, 0, 20, null },
                    { new Guid("00000000-0000-0000-0000-000000001004"), "FELSEFE", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "SOSYAL", "Sosyal Bilimler", true, "Felsefe", 4m, 5, 0, 30, null },
                    { new Guid("00000000-0000-0000-0000-000000001005"), "DIN", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "SOSYAL", "Sosyal Bilimler", true, "Din Kültürü", 4m, 5, 0, 40, null },
                    { new Guid("00000000-0000-0000-0000-000000001006"), "MATEMATIK", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "MATEMATIK", "Temel Matematik", true, "Temel Matematik", 4m, 40, 0, 50, null },
                    { new Guid("00000000-0000-0000-0000-000000001007"), "FIZIK", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "FEN", "Fen Bilimleri", true, "Fizik", 4m, 7, 0, 60, null },
                    { new Guid("00000000-0000-0000-0000-000000001008"), "KIMYA", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "FEN", "Fen Bilimleri", true, "Kimya", 4m, 7, 0, 70, null },
                    { new Guid("00000000-0000-0000-0000-000000001009"), "BIYOLOJI", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "FEN", "Fen Bilimleri", true, "Biyoloji", 4m, 6, 0, 80, null },
                    { new Guid("00000000-0000-0000-0000-000000001010"), "ALTERNATIF_FELSEFE", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000010"), "SOSYAL", "Sosyal Bilimler", true, "Alternatif Felsefe", 4m, 5, 0, 90, null },
                    { new Guid("00000000-0000-0000-0000-000000001101"), "EDEBIYAT", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "EDEBIYAT_SOSYAL1", "Edebiyat – Sosyal Bilimler 1", true, "Türk Dili ve Edebiyatı", 4m, 24, 0, 0, null },
                    { new Guid("00000000-0000-0000-0000-000000001102"), "TARIH1", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "EDEBIYAT_SOSYAL1", "Edebiyat – Sosyal Bilimler 1", true, "Tarih 1", 4m, 10, 0, 10, null },
                    { new Guid("00000000-0000-0000-0000-000000001103"), "COGRAFYA1", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "EDEBIYAT_SOSYAL1", "Edebiyat – Sosyal Bilimler 1", true, "Coğrafya 1", 4m, 6, 0, 20, null },
                    { new Guid("00000000-0000-0000-0000-000000001104"), "TARIH2", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "SOSYAL2", "Sosyal Bilimler 2", true, "Tarih 2", 4m, 11, 0, 30, null },
                    { new Guid("00000000-0000-0000-0000-000000001105"), "COGRAFYA2", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "SOSYAL2", "Sosyal Bilimler 2", true, "Coğrafya 2", 4m, 11, 0, 40, null },
                    { new Guid("00000000-0000-0000-0000-000000001106"), "FELSEFE_GRUBU", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "SOSYAL2", "Sosyal Bilimler 2", true, "Felsefe Grubu", 4m, 12, 0, 50, null },
                    { new Guid("00000000-0000-0000-0000-000000001107"), "DIN", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "SOSYAL2", "Sosyal Bilimler 2", true, "Din Kültürü", 4m, 6, 0, 60, null },
                    { new Guid("00000000-0000-0000-0000-000000001108"), "MATEMATIK", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "MATEMATIK", "Matematik", true, "Matematik", 4m, 40, 0, 70, null },
                    { new Guid("00000000-0000-0000-0000-000000001109"), "FIZIK", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "FEN", "Fen Bilimleri", true, "Fizik", 4m, 14, 0, 80, null },
                    { new Guid("00000000-0000-0000-0000-000000001110"), "KIMYA", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "FEN", "Fen Bilimleri", true, "Kimya", 4m, 13, 0, 90, null },
                    { new Guid("00000000-0000-0000-0000-000000001111"), "BIYOLOJI", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "FEN", "Fen Bilimleri", true, "Biyoloji", 4m, 13, 0, 100, null },
                    { new Guid("00000000-0000-0000-0000-000000001112"), "ALTERNATIF_FELSEFE", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000011"), "SOSYAL2", "Sosyal Bilimler 2", true, "Alternatif Felsefe Grubu", 4m, 6, 0, 110, null },
                    { new Guid("00000000-0000-0000-0000-000000001201"), "YABANCI_DIL", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000012"), null, null, true, "Yabancı Dil Testi", 4m, 80, 0, 10, null }
                });

            migrationBuilder.InsertData(
                table: "ExamProfileSections",
                columns: new[] { "ExamProfileId", "ExamSectionId", "AlternativeGroupCode", "ExamId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001001"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001002"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001003"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001004"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001005"), "DIN_ALTERNATIFI", new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001006"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001007"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001008"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001009"), null, new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000010001"), new Guid("00000000-0000-0000-0000-000000001010"), "DIN_ALTERNATIFI", new Guid("00000000-0000-0000-0000-000000000010") },
                    { new Guid("00000000-0000-0000-0000-000000011001"), new Guid("00000000-0000-0000-0000-000000001108"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011001"), new Guid("00000000-0000-0000-0000-000000001109"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011001"), new Guid("00000000-0000-0000-0000-000000001110"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011001"), new Guid("00000000-0000-0000-0000-000000001111"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011002"), new Guid("00000000-0000-0000-0000-000000001101"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011002"), new Guid("00000000-0000-0000-0000-000000001102"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011002"), new Guid("00000000-0000-0000-0000-000000001103"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011002"), new Guid("00000000-0000-0000-0000-000000001108"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001101"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001102"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001103"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001104"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001105"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001106"), null, new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001107"), "DIN_ALTERNATIFI", new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000011003"), new Guid("00000000-0000-0000-0000-000000001112"), "DIN_ALTERNATIFI", new Guid("00000000-0000-0000-0000-000000000011") },
                    { new Guid("00000000-0000-0000-0000-000000012001"), new Guid("00000000-0000-0000-0000-000000001201"), null, new Guid("00000000-0000-0000-0000-000000000012") },
                    { new Guid("00000000-0000-0000-0000-000000012002"), new Guid("00000000-0000-0000-0000-000000001201"), null, new Guid("00000000-0000-0000-0000-000000000012") },
                    { new Guid("00000000-0000-0000-0000-000000012003"), new Guid("00000000-0000-0000-0000-000000001201"), null, new Guid("00000000-0000-0000-0000-000000000012") },
                    { new Guid("00000000-0000-0000-0000-000000012004"), new Guid("00000000-0000-0000-0000-000000001201"), null, new Guid("00000000-0000-0000-0000-000000000012") },
                    { new Guid("00000000-0000-0000-0000-000000012005"), new Guid("00000000-0000-0000-0000-000000001201"), null, new Guid("00000000-0000-0000-0000-000000000012") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserExams_ExamProfileId_ExamId",
                table: "UserExams",
                columns: new[] { "ExamProfileId", "ExamId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamProfiles_ExamId_Code",
                table: "ExamProfiles",
                columns: new[] { "ExamId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamProfileSections_ExamProfileId_ExamId",
                table: "ExamProfileSections",
                columns: new[] { "ExamProfileId", "ExamId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamProfileSections_ExamSectionId_ExamId",
                table: "ExamProfileSections",
                columns: new[] { "ExamSectionId", "ExamId" });

            migrationBuilder.AddForeignKey(
                name: "FK_UserExams_ExamProfiles_ExamProfileId_ExamId",
                table: "UserExams",
                columns: new[] { "ExamProfileId", "ExamId" },
                principalTable: "ExamProfiles",
                principalColumns: new[] { "Id", "ExamId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Profile rollback requires a reviewed data-preserving forward migration.");
        }
    }
}
