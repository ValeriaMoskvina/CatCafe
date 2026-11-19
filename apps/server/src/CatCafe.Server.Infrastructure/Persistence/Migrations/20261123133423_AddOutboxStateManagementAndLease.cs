using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatCafe.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOutboxStateManagementAndLease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_outbox_messages_occurred_on_utc",
                table: "outbox_messages");

            migrationBuilder.RenameColumn(
                name: "retry_count",
                table: "outbox_messages",
                newName: "attempts");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_updated_utc",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "lease_expires_at_utc",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "leased_by",
                table: "outbox_messages",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "outbox_messages",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.Sql("UPDATE \"outbox_messages\" SET \"last_updated_utc\" = \"occurred_on_utc\" WHERE \"last_updated_utc\" = '0001-01-01 00:00:00+00';");
            migrationBuilder.Sql("UPDATE \"outbox_messages\" SET \"status\" = 'Completed' WHERE \"processed_on_utc\" IS NOT NULL;");
            migrationBuilder.Sql("UPDATE \"outbox_messages\" SET \"status\" = 'DeadLetter' WHERE \"is_dead_letter\" = TRUE;");

            migrationBuilder.DropColumn(
                name: "is_dead_letter",
                table: "outbox_messages");

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_status_lease",
                table: "outbox_messages",
                columns: new[] { "status", "lease_expires_at_utc", "occurred_on_utc" },
                filter: "\"status\" IN ('Pending', 'Processing', 'Failed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_outbox_messages_status_lease",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "last_updated_utc",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "lease_expires_at_utc",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "leased_by",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "status",
                table: "outbox_messages");

            migrationBuilder.RenameColumn(
                name: "attempts",
                table: "outbox_messages",
                newName: "retry_count");

            migrationBuilder.AddColumn<bool>(
                name: "is_dead_letter",
                table: "outbox_messages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_occurred_on_utc",
                table: "outbox_messages",
                column: "occurred_on_utc",
                filter: "\"processed_on_utc\" IS NULL AND \"is_dead_letter\" = FALSE");
        }
    }
}
