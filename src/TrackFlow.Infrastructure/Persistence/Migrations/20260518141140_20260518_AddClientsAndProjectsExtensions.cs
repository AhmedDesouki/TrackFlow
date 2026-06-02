using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrackFlow.Infrastructure.Persistence.Migrations
{
#pragma warning disable CA1707
    /// <inheritdoc />
    public partial class _20260518_AddClientsAndProjectsExtensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1: Rename existing Projects columns (no data risk)
            migrationBuilder.RenameColumn(
                name: "DefaultHourlyRateCurrency",
                table: "Projects",
                newName: "HourlyRateCurrency");

            migrationBuilder.RenameColumn(
                name: "DefaultHourlyRateAmount",
                table: "Projects",
                newName: "HourlyRateAmount");

            migrationBuilder.RenameColumn(
                name: "Color",
                table: "Projects",
                newName: "ColorAccent");

            // Step 2: Create Clients table (must exist before FK and backfill)
            migrationBuilder.CreateTable(
                name: "Clients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Industry = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Website = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false, defaultValue: ""),
                    AvatarColor = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    NameLower = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true, computedColumnSql: "LOWER(LTRIM(RTRIM([Name])))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clients", x => x.Id);
                });

            // Step 3: Add ClientId as NULL initially (for the backfill)
            migrationBuilder.AddColumn<Guid>(
                name: "ClientId",
                table: "Projects",
                type: "uniqueidentifier",
                nullable: true);

            // Step 4: R-003 backfill — create "Personal" client for each user with projects,
            // then link existing projects to that client
            migrationBuilder.Sql(@"
INSERT INTO Clients (Id, UserId, Name, Industry, Email, AvatarColor, CreatedAt, UpdatedAt, IsDeleted)
SELECT NEWID(), P.UserId, N'Personal', N'Personal', N'', 'slate', SYSUTCDATETIME(), SYSUTCDATETIME(), 0
FROM (SELECT DISTINCT UserId FROM Projects WHERE IsDeleted = 0) AS P;

UPDATE P
SET P.ClientId = C.Id
FROM Projects P
INNER JOIN Clients C ON C.UserId = P.UserId AND C.Name = N'Personal';
");

            // Step 5: Add remaining extended Projects columns
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Projects",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<decimal>(
                name: "BudgetAmount",
                table: "Projects",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<string>(
                name: "BudgetType",
                table: "Projects",
                type: "varchar(8)",
                nullable: false,
                defaultValue: "time");

            migrationBuilder.AddColumn<DateOnly>(
                name: "Deadline",
                table: "Projects",
                type: "date",
                nullable: false,
                defaultValueSql: "CAST(DATEADD(day, 30, SYSUTCDATETIME()) AS date)");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Projects",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "StartDate",
                table: "Projects",
                type: "date",
                nullable: false,
                defaultValueSql: "CAST(SYSUTCDATETIME() AS date)");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Projects",
                type: "varchar(16)",
                nullable: false,
                defaultValueSql: "'active'");

            migrationBuilder.AddColumn<string>(
                name: "TeamMembersJson",
                table: "Projects",
                type: "nvarchar(max)",
                nullable: false,
                defaultValueSql: "N'[]'");

            // Step 6: Finalize ClientId as NOT NULL and add FK constraint
            migrationBuilder.Sql("ALTER TABLE [Projects] ALTER COLUMN [ClientId] uniqueidentifier NOT NULL");
            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Clients_ClientId",
                table: "Projects",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Step 7: Add Projects check constraints
            migrationBuilder.AddCheckConstraint(
                name: "CK_Projects_BudgetAmount",
                table: "Projects",
                sql: "[BudgetAmount] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Projects_DeadlineAfterStart",
                table: "Projects",
                sql: "[Deadline] >= [StartDate]");

            // Step 8: Add Projects indexes
            migrationBuilder.CreateIndex(
                name: "IX_Projects_Client_Status_Deadline",
                table: "Projects",
                columns: new[] { "ClientId", "Status", "Deadline" },
                filter: "[IsDeleted] = 0");

            // Step 9: Extend ProjectTasks
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ProjectTasks",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "Assignee",
                table: "ProjectTasks",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DueDate",
                table: "ProjectTasks",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedHours",
                table: "ProjectTasks",
                type: "decimal(9,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "ProjectTasks",
                type: "varchar(16)",
                nullable: false,
                defaultValueSql: "'open'");

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ProjectTasks",
                type: "varchar(16)",
                nullable: false,
                defaultValueSql: "'category'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectTasks_EstimatedHours",
                table: "ProjectTasks",
                sql: "[EstimatedHours] IS NULL OR [EstimatedHours] >= 0");

            // Step 10: Create UserPreferences table
            migrationBuilder.CreateTable(
                name: "UserPreferences",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastSelectedClientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPreferences", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserPreferences_Clients_LastSelectedClientId",
                        column: x => x.LastSelectedClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            // Step 11: Create Clients and UserPreferences indexes
            migrationBuilder.CreateIndex(
                name: "IX_Clients_User_Name",
                table: "Clients",
                columns: new[] { "UserId", "Name" },
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_Clients_User_NameCi",
                table: "Clients",
                columns: new[] { "UserId", "NameLower" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_UserPreferences_LastSelectedClientId",
                table: "UserPreferences",
                column: "LastSelectedClientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserPreferences");

            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Clients_ClientId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_Client_Status_Deadline",
                table: "Projects");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Projects_BudgetAmount",
                table: "Projects");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Projects_DeadlineAfterStart",
                table: "Projects");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectTasks_EstimatedHours",
                table: "ProjectTasks");

            migrationBuilder.DropColumn(name: "Assignee", table: "ProjectTasks");
            migrationBuilder.DropColumn(name: "DueDate", table: "ProjectTasks");
            migrationBuilder.DropColumn(name: "EstimatedHours", table: "ProjectTasks");
            migrationBuilder.DropColumn(name: "Status", table: "ProjectTasks");
            migrationBuilder.DropColumn(name: "Type", table: "ProjectTasks");

            migrationBuilder.DropColumn(name: "BudgetAmount", table: "Projects");
            migrationBuilder.DropColumn(name: "BudgetType", table: "Projects");
            migrationBuilder.DropColumn(name: "ClientId", table: "Projects");
            migrationBuilder.DropColumn(name: "Deadline", table: "Projects");
            migrationBuilder.DropColumn(name: "Description", table: "Projects");
            migrationBuilder.DropColumn(name: "StartDate", table: "Projects");
            migrationBuilder.DropColumn(name: "Status", table: "Projects");
            migrationBuilder.DropColumn(name: "TeamMembersJson", table: "Projects");

            migrationBuilder.DropTable(
                name: "Clients");

            migrationBuilder.RenameColumn(
                name: "HourlyRateCurrency",
                table: "Projects",
                newName: "DefaultHourlyRateCurrency");

            migrationBuilder.RenameColumn(
                name: "HourlyRateAmount",
                table: "Projects",
                newName: "DefaultHourlyRateAmount");

            migrationBuilder.RenameColumn(
                name: "ColorAccent",
                table: "Projects",
                newName: "Color");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ProjectTasks",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Projects",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);
        }
    }
}
