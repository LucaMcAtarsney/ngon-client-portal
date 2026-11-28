using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClientPortal.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261128130649_AddNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                RecipientUserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                Message = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                LinkPath = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true),
                IsRead = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_RecipientUserId_IsRead",
            table: "Notifications",
            columns: new[] { "RecipientUserId", "IsRead" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Notifications");
    }
}
