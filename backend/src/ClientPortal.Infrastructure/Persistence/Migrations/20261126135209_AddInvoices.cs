using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClientPortal.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261126135209_AddInvoices : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Invoices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Number = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                ClientUserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                IssueDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                DueDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Invoices", x => x.Id);
                table.ForeignKey(
                    name: "FK_Invoices_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InvoiceLineItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                UnitPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InvoiceLineItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_InvoiceLineItems_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLineItems_InvoiceId",
            table: "InvoiceLineItems",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_ClientUserId",
            table: "Invoices",
            column: "ClientUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_Number",
            table: "Invoices",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_ProjectId",
            table: "Invoices",
            column: "ProjectId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "InvoiceLineItems");

        migrationBuilder.DropTable(
            name: "Invoices");
    }
}
