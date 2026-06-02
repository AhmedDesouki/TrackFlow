using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrackFlow.Infrastructure.Persistence.Migrations
{
#pragma warning disable CA1707
    /// <inheritdoc />
    public partial class _20260522_AddDailyHoursGoalAndTimerEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DailyHoursGoal",
                table: "UserPreferences",
                type: "int",
                nullable: false,
                defaultValue: 8);

            migrationBuilder.CreateTable(
                name: "TimerEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsBillable = table.Column<bool>(type: "bit", nullable: false),
                    HourlyRate = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    HourlyRateCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", nullable: false, defaultValue: ""),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimerEvents", x => x.Id);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserPreferences_DailyHoursGoal",
                table: "UserPreferences",
                sql: "[DailyHoursGoal] BETWEEN 1 AND 24");

            migrationBuilder.CreateIndex(
                name: "IX_TimerEvents_UserId_Kind_OccurredAt",
                table: "TimerEvents",
                columns: new[] { "UserId", "Kind", "OccurredAt" });

            // EF Core omits INCLUDE columns from filtered indexes — recreate with covering columns.
            migrationBuilder.Sql(@"
CREATE INDEX IX_TimerEvents_UserId_OccurredAt_Desc
    ON TimerEvents (UserId ASC, OccurredAt DESC)
    INCLUDE (Kind, ProjectId, ProjectTaskId, IsBillable, Description)
    WHERE [IsDeleted] = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TimerEvents_UserId_OccurredAt_Desc",
                table: "TimerEvents");

            migrationBuilder.DropTable(
                name: "TimerEvents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserPreferences_DailyHoursGoal",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "DailyHoursGoal",
                table: "UserPreferences");
        }
    }
}
