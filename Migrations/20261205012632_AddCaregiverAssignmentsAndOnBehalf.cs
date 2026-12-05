using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RAQEEB.Migrations
{
    /// <inheritdoc />
    public partial class AddCaregiverAssignmentsAndOnBehalf : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPrimaryCaregiver",
                table: "PatientAssignments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Relationship",
                table: "PatientAssignments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubmittedByRelationship",
                table: "DailyCheckIns",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubmittedByRole",
                table: "DailyCheckIns",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PatientAssignments_OnePrimaryCaregiver",
                table: "PatientAssignments",
                column: "PatientId",
                unique: true,
                filter: "[IsActive] = 1 AND [IsPrimaryCaregiver] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PatientAssignments_OnePrimaryCaregiver",
                table: "PatientAssignments");

            migrationBuilder.DropColumn(
                name: "IsPrimaryCaregiver",
                table: "PatientAssignments");

            migrationBuilder.DropColumn(
                name: "Relationship",
                table: "PatientAssignments");

            migrationBuilder.DropColumn(
                name: "SubmittedByRelationship",
                table: "DailyCheckIns");

            migrationBuilder.DropColumn(
                name: "SubmittedByRole",
                table: "DailyCheckIns");
        }
    }
}
