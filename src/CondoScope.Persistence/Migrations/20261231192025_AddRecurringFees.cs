using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CondoScope.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "OccurrenceDate",
                table: "FeeCharges",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecurringFeeId",
                table: "FeeCharges",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecurringFees",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    Frequency = table.Column<string>(type: "TEXT", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    PostedThrough = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    UnitId = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: false),
                    LastModifiedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "BLOB", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringFees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecurringFees_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeCharges_RecurringFeeId_OccurrenceDate",
                table: "FeeCharges",
                columns: new[] { "RecurringFeeId", "OccurrenceDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecurringFees_UnitId",
                table: "RecurringFees",
                column: "UnitId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecurringFees");

            migrationBuilder.DropIndex(
                name: "IX_FeeCharges_RecurringFeeId_OccurrenceDate",
                table: "FeeCharges");

            migrationBuilder.DropColumn(
                name: "OccurrenceDate",
                table: "FeeCharges");

            migrationBuilder.DropColumn(
                name: "RecurringFeeId",
                table: "FeeCharges");
        }
    }
}
