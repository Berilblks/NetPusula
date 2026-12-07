using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NetPusula.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ExpandExamCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CatalogVersion",
                table: "Exams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CategoryCode",
                table: "Exams",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsSelectable",
                table: "Exams",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SourceReference",
                table: "Exams",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnavailableReason",
                table: "Exams",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.InsertData(
                table: "ExamSections",
                columns: new[] { "Id", "Code", "CreatedAtUtc", "ExamId", "GroupCode", "GroupName", "IsActive", "Name", "PenaltyDivisor", "QuestionCount", "ScoringMode", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000401"), "SAYISAL", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000004"), null, null, true, "Sayısal", 4m, 50, 0, 10, null },
                    { new Guid("00000000-0000-0000-0000-000000000402"), "SOZEL", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000004"), null, null, true, "Sözel", 4m, 50, 0, 20, null },
                    { new Guid("00000000-0000-0000-0000-000000000501"), "TURKCE", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Türkçe", 4m, 40, 0, 10, null },
                    { new Guid("00000000-0000-0000-0000-000000000502"), "TARIH", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Tarih", 4m, 5, 0, 20, null },
                    { new Guid("00000000-0000-0000-0000-000000000503"), "COGRAFYA", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Coğrafya", 4m, 5, 0, 30, null },
                    { new Guid("00000000-0000-0000-0000-000000000504"), "FELSEFE", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Felsefe", 4m, 5, 0, 40, null },
                    { new Guid("00000000-0000-0000-0000-000000000505"), "DIN_VEYA_FELSEFE", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Din Kültürü / alternatif Felsefe", 4m, 5, 0, 50, null },
                    { new Guid("00000000-0000-0000-0000-000000000506"), "MATEMATIK", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Temel Matematik", 4m, 40, 0, 60, null },
                    { new Guid("00000000-0000-0000-0000-000000000507"), "FIZIK", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Fizik", 4m, 7, 0, 70, null },
                    { new Guid("00000000-0000-0000-0000-000000000508"), "KIMYA", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Kimya", 4m, 7, 0, 80, null },
                    { new Guid("00000000-0000-0000-0000-000000000509"), "BIYOLOJI", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000005"), null, null, true, "Biyoloji", 4m, 6, 0, 90, null },
                    { new Guid("00000000-0000-0000-0000-000000000601"), "YABANCI_DIL", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000006"), null, null, true, "Yabancı Dil Testi", null, 80, 1, 10, null }
                });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "CatalogVersion", "CategoryCode", "IsSelectable", "SourceReference", "UnavailableReason" },
                values: new object[] { 1, "YKS", false, "https://dokuman.osym.gov.tr/pdfdokuman/2026/YKS/basvuru_kilavuz06022026.pdf", "SubtypeSelectionRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000002"),
                columns: new[] { "CatalogVersion", "CategoryCode", "IsSelectable", "SourceReference", "UnavailableReason" },
                values: new object[] { 1, "KPSS", false, "https://dokuman.osym.gov.tr/pdfdokuman/2026/KPSS/LISANS/kilavuz_Ld01072026.pdf", "SubtypeSelectionRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000003"),
                columns: new[] { "CatalogVersion", "CategoryCode", "IsSelectable", "SourceReference", "UnavailableReason" },
                values: new object[] { 1, "ALES", true, "https://dokuman.osym.gov.tr/web/2026/10/basvuru-kilavuzu-pijez5-06105839.pdf", null });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000004"),
                columns: new[] { "CatalogVersion", "CategoryCode", "HasCompleteSectionConfiguration", "IsSelectable", "SourceReference", "UnavailableReason" },
                values: new object[] { 1, "DGS", true, true, "https://dokuman.osym.gov.tr/web/2026/7/genel-bilgiler-temel-lke-ve-kurallar-q1jd4s-30102212.pdf", null });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000005"),
                columns: new[] { "CatalogVersion", "CategoryCode", "IsSelectable", "SourceReference", "UnavailableReason" },
                values: new object[] { 1, "MSU", false, "https://dokuman.osym.gov.tr/pdfdokuman/2026/MSU/kilavuz_msd06012026.pdf", "AlternativeSelectionRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000006"),
                columns: new[] { "CatalogVersion", "CategoryCode", "IsSelectable", "SourceReference", "UnavailableReason" },
                values: new object[] { 1, "YDS", false, "https://dokuman.osym.gov.tr/web/2026/9/basvuru-kilavuzu-8g5h1l-29160339.pdf", "LanguageSelectionRequired" });

            migrationBuilder.InsertData(
                table: "Exams",
                columns: new[] { "Id", "CatalogVersion", "CategoryCode", "Code", "CreatedAtUtc", "Description", "HasCompleteSectionConfiguration", "IsActive", "IsSelectable", "Name", "SortOrder", "SourceReference", "UnavailableReason", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000007"), 1, "KPSS", "KPSS_LISANS", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, true, "KPSS Lisans GY-GK", 70, "https://dokuman.osym.gov.tr/pdfdokuman/2026/KPSS/LISANS/kilavuz_Ld01072026.pdf", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000008"), 1, "KPSS", "KPSS_ONLISANS", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, true, "KPSS Ön Lisans GY-GK", 80, "https://dokuman.osym.gov.tr/web/2026/8/basvuru-kilavuzu-fqs59p-13083438.pdf", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000009"), 1, "KPSS", "KPSS_ORTAOGRETIM", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, true, "KPSS Ortaöğretim GY-GK", 90, "https://dokuman.osym.gov.tr/web/2026/8/basvuru-kilavuzu-ci4pae-27090228.pdf", null, null }
                });

            migrationBuilder.InsertData(
                table: "ExamSections",
                columns: new[] { "Id", "Code", "CreatedAtUtc", "ExamId", "GroupCode", "GroupName", "IsActive", "Name", "PenaltyDivisor", "QuestionCount", "ScoringMode", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000701"), "GY", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000007"), null, null, true, "Genel Yetenek", 4m, 60, 0, 10, null },
                    { new Guid("00000000-0000-0000-0000-000000000702"), "GK", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000007"), null, null, true, "Genel Kültür", 4m, 60, 0, 20, null },
                    { new Guid("00000000-0000-0000-0000-000000000801"), "GY", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000008"), null, null, true, "Genel Yetenek", 4m, 60, 0, 10, null },
                    { new Guid("00000000-0000-0000-0000-000000000802"), "GK", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000008"), null, null, true, "Genel Kültür", 4m, 60, 0, 20, null },
                    { new Guid("00000000-0000-0000-0000-000000000901"), "GY", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000009"), null, null, true, "Genel Yetenek", 4m, 60, 0, 10, null },
                    { new Guid("00000000-0000-0000-0000-000000000902"), "GK", new DateTime(2026, 9, 29, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("00000000-0000-0000-0000-000000000009"), null, null, true, "Genel Kültür", 4m, 60, 0, 20, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // New catalog rows may already be referenced by user preparations/results.
            throw new NotSupportedException("Catalog rollback requires a reviewed data-preserving forward migration.");
        }
    }
}
