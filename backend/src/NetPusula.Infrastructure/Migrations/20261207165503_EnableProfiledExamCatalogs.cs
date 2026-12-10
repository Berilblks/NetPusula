using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetPusula.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnableProfiledExamCatalogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000005"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000006"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000010"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000011"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000012"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { true, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000005"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { false, "ClientIntegrationRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000006"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { false, "ClientIntegrationRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000010"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { false, "ClientIntegrationRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000011"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { false, "ClientIntegrationRequired" });

            migrationBuilder.UpdateData(
                table: "Exams",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000012"),
                columns: new[] { "IsSelectable", "UnavailableReason" },
                values: new object[] { false, "ClientIntegrationRequired" });
        }
    }
}
