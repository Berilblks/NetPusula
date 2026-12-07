using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetPusula.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPreparationArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "UX_UserExams_OneActivePerUser",
                table: "UserExams",
                newName: "UX_UserExams_OneSelectedPerUser");

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "UserExams",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserExams_ArchivedNotSelected",
                table: "UserExams",
                sql: "NOT (\"IsArchived\" AND \"IsActive\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.NotSupportedException("Archive rollback requires a reviewed data-preserving forward migration.");
        }
    }
}
