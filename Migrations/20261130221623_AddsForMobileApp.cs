using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RAQEEB.Migrations
{
    /// <inheritdoc />
    public partial class AddsForMobileApp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DailyCheckIns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CheckInDate = table.Column<DateTime>(type: "date", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    OverallGrade = table.Column<int>(type: "int", nullable: true),
                    RiskLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    HasUrgent = table.Column<bool>(type: "bit", nullable: false),
                    LibraryVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyCheckIns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyCheckIns_AspNetUsers_SubmittedByUserId",
                        column: x => x.SubmittedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DailyCheckIns_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CheckInSymptoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SymptomCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SymptomNameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SymptomNameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Grade = table.Column<int>(type: "int", nullable: true),
                    RiskLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsUrgent = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckInSymptoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CheckInSymptoms_DailyCheckIns_CheckInId",
                        column: x => x.CheckInId,
                        principalTable: "DailyCheckIns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PatientAlerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    AcknowledgedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AcknowledgedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientAlerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PatientAlerts_AspNetUsers_AcknowledgedByUserId",
                        column: x => x.AcknowledgedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientAlerts_DailyCheckIns_CheckInId",
                        column: x => x.CheckInId,
                        principalTable: "DailyCheckIns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientAlerts_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CheckInAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInSymptomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    QuestionOrder = table.Column<int>(type: "int", nullable: false),
                    QuestionTextEn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    QuestionTextAr = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AnswerLabelEn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AnswerLabelAr = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    GradeHint = table.Column<int>(type: "int", nullable: true),
                    IsUrgent = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckInAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CheckInAnswers_CheckInSymptoms_CheckInSymptomId",
                        column: x => x.CheckInSymptomId,
                        principalTable: "CheckInSymptoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CheckInAnswers_CheckInSymptomId",
                table: "CheckInAnswers",
                column: "CheckInSymptomId");

            migrationBuilder.CreateIndex(
                name: "IX_CheckInSymptoms_CheckInId",
                table: "CheckInSymptoms",
                column: "CheckInId");

            migrationBuilder.CreateIndex(
                name: "IX_CheckInSymptoms_SymptomCode",
                table: "CheckInSymptoms",
                column: "SymptomCode");

            migrationBuilder.CreateIndex(
                name: "IX_DailyCheckIns_PatientId_CheckInDate",
                table: "DailyCheckIns",
                columns: new[] { "PatientId", "CheckInDate" });

            migrationBuilder.CreateIndex(
                name: "IX_DailyCheckIns_SubmittedByUserId",
                table: "DailyCheckIns",
                column: "SubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientAlerts_AcknowledgedByUserId",
                table: "PatientAlerts",
                column: "AcknowledgedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientAlerts_CheckInId",
                table: "PatientAlerts",
                column: "CheckInId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientAlerts_PatientId_AcknowledgedAt_CreatedAt",
                table: "PatientAlerts",
                columns: new[] { "PatientId", "AcknowledgedAt", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CheckInAnswers");

            migrationBuilder.DropTable(
                name: "PatientAlerts");

            migrationBuilder.DropTable(
                name: "CheckInSymptoms");

            migrationBuilder.DropTable(
                name: "DailyCheckIns");
        }
    }
}
