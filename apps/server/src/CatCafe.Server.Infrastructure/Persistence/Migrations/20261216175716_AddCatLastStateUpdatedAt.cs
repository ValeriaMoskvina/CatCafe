using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatCafe.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatLastStateUpdatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_state_updated_at_utc",
                table: "cats",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_state_updated_at_utc",
                table: "cats");
        }
    }
}
