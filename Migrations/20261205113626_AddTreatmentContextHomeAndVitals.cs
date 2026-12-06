using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RAQEEB.Migrations
{
    /// <inheritdoc />
    public partial class AddTreatmentContextHomeAndVitals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "CurrentCycleStartDate",
                table: "PatientChemotherapies",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.Sql(
                 @"UPDATE PatientChemotherapies
                 SET CurrentCycleStartDate = DATEADD(day, -(CurrentCycleDay - 1), CAST(GETUTCDATE() AS date))");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "PatientTreatments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.DropColumn(
                name: "CurrentCycleDay",
                table: "PatientChemotherapies");

            migrationBuilder.AddColumn<Guid>(
                name: "ProtocolId",
                table: "PatientChemotherapies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "PatientChemotherapies",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByUserId",
                table: "PatientChemotherapies",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FeelsFine",
                table: "DailyCheckIns",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "DailyCheckIns",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Evening");

            migrationBuilder.Sql(
                @"UPDATE DailyCheckIns
                SET [Type] = CASE WHEN DATEPART(hour, SubmittedAt) < 11 THEN 'Morning' ELSE 'Evening' END");

            migrationBuilder.CreateTable(
                name: "TreatmentProtocols",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Regimen = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CycleLengthDays = table.Column<int>(type: "int", nullable: false),
                    DefaultTotalCycles = table.Column<int>(type: "int", nullable: true),
                    NadirStartDay = table.Column<int>(type: "int", nullable: true),
                    NadirEndDay = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TreatmentProtocols", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VitalReadings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MeasuredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VitalReadings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VitalReadings_DailyCheckIns_CheckInId",
                        column: x => x.CheckInId,
                        principalTable: "DailyCheckIns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VitalReadings_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientChemotherapies_ProtocolId",
                table: "PatientChemotherapies",
                column: "ProtocolId");

            migrationBuilder.CreateIndex(
                name: "IX_TreatmentProtocols_Code",
                table: "TreatmentProtocols",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VitalReadings_CheckInId",
                table: "VitalReadings",
                column: "CheckInId");

            migrationBuilder.CreateIndex(
                name: "IX_VitalReadings_PatientId_Type_MeasuredAt",
                table: "VitalReadings",
                columns: new[] { "PatientId", "Type", "MeasuredAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_PatientChemotherapies_TreatmentProtocols_ProtocolId",
                table: "PatientChemotherapies",
                column: "ProtocolId",
                principalTable: "TreatmentProtocols",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PatientChemotherapies_TreatmentProtocols_ProtocolId",
                table: "PatientChemotherapies");

            migrationBuilder.DropTable(
                name: "TreatmentProtocols");

            migrationBuilder.DropTable(
                name: "VitalReadings");

            migrationBuilder.DropIndex(
                name: "IX_PatientChemotherapies_ProtocolId",
                table: "PatientChemotherapies");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "PatientTreatments");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "PatientTreatments");

            migrationBuilder.DropColumn(
                name: "CurrentCycleStartDate",
                table: "PatientChemotherapies");

            migrationBuilder.DropColumn(
                name: "ProtocolId",
                table: "PatientChemotherapies");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "PatientChemotherapies");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "PatientChemotherapies");

            migrationBuilder.DropColumn(
                name: "FeelsFine",
                table: "DailyCheckIns");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "DailyCheckIns");

            migrationBuilder.AddColumn<int>(
                name: "CurrentCycleDay",
                table: "PatientChemotherapies",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
