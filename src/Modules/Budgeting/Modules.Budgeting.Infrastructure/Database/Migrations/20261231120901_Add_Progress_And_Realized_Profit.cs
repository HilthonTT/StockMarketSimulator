using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.Budgeting.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261231120901_Add_Progress_And_Realized_Profit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_transactions_user_id",
            schema: "budgeting",
            table: "transactions");

        migrationBuilder.AddColumn<decimal>(
            name: "realized_profit",
            schema: "budgeting",
            table: "transactions",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "progress_rewards",
            schema: "budgeting",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                day = table.Column<DateOnly>(type: "date", nullable: false),
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                xp = table.Column<int>(type: "integer", nullable: false),
                earned_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_progress_rewards", x => new { x.user_id, x.day, x.code });
            });

        migrationBuilder.CreateIndex(
            name: "ix_transactions_user_id_created_on_utc",
            schema: "budgeting",
            table: "transactions",
            columns: new[] { "user_id", "created_on_utc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "progress_rewards",
            schema: "budgeting");

        migrationBuilder.DropIndex(
            name: "ix_transactions_user_id_created_on_utc",
            schema: "budgeting",
            table: "transactions");

        migrationBuilder.DropColumn(
            name: "realized_profit",
            schema: "budgeting",
            table: "transactions");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_user_id",
            schema: "budgeting",
            table: "transactions",
            column: "user_id");
    }
}
