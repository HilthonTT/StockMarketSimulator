using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.Users.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261231120858_Add_Login_Lockout : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "access_failed_count",
            schema: "users",
            table: "users",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "lockout_end_utc",
            schema: "users",
            table: "users",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "access_failed_count",
            schema: "users",
            table: "users");

        migrationBuilder.DropColumn(
            name: "lockout_end_utc",
            schema: "users",
            table: "users");
    }
}
