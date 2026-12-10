using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatCafe.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEventLogsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "event_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    aggregate_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_type = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    trace_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    correlation_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    occurred_on_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_logs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_event_logs_aggregate_id",
                table: "event_logs",
                column: "aggregate_id");

            migrationBuilder.CreateIndex(
                name: "IX_event_logs_occurred_on_utc",
                table: "event_logs",
                column: "occurred_on_utc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "event_logs");
        }
    }
}
