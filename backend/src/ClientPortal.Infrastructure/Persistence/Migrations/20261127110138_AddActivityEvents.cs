using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClientPortal.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261127110138_AddActivityEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ActivityEvents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ActorUserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                Action = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                EntityType = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                Summary = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                ClientUserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: true),
                LinkPath = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityEvents", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityEvents_ClientUserId",
            table: "ActivityEvents",
            column: "ClientUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ActivityEvents");
    }
}
