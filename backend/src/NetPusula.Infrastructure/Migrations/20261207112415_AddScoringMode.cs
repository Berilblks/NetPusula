using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetPusula.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddScoringMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MockExamResults_PenaltyDivisor",
                table: "MockExamResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExamSections_PenaltyDivisor",
                table: "ExamSections");

            migrationBuilder.AlterColumn<decimal>(
                name: "PenaltyDivisorSnapshot",
                table: "MockExamResults",
                type: "numeric(10,4)",
                precision: 10,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,4)",
                oldPrecision: 10,
                oldScale: 4);

            migrationBuilder.AddColumn<int>(
                name: "ScoringModeSnapshot",
                table: "MockExamResults",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<decimal>(
                name: "PenaltyDivisor",
                table: "ExamSections",
                type: "numeric(10,4)",
                precision: 10,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,4)",
                oldPrecision: 10,
                oldScale: 4);

            migrationBuilder.AddColumn<int>(
                name: "ScoringMode",
                table: "ExamSections",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "ExamSections",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000301"),
                column: "ScoringMode",
                value: 0);

            migrationBuilder.UpdateData(
                table: "ExamSections",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000302"),
                column: "ScoringMode",
                value: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_MockExamResults_PenaltyDivisor",
                table: "MockExamResults",
                sql: "(\"ScoringModeSnapshot\" = 0 AND \"PenaltyDivisorSnapshot\" IS NOT NULL AND \"PenaltyDivisorSnapshot\" > 0) OR (\"ScoringModeSnapshot\" = 1 AND \"PenaltyDivisorSnapshot\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExamSections_PenaltyDivisor",
                table: "ExamSections",
                sql: "(\"ScoringMode\" = 0 AND \"PenaltyDivisor\" IS NOT NULL AND \"PenaltyDivisor\" > 0) OR (\"ScoringMode\" = 1 AND \"PenaltyDivisor\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // CorrectOnly snapshots cannot be represented by the old schema.
            throw new NotSupportedException("Scoring-mode rollback requires a reviewed data-preserving forward migration.");
        }
    }
}
