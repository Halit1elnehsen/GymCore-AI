using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GymCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipFreezes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "membership_freezes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    membership_id = table.Column<long>(type: "bigint", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date_exclusive = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    released_on = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_freezes", x => x.id);
                    table.CheckConstraint("ck_freezes_dates", "end_date_exclusive > start_date");
                    table.CheckConstraint("ck_freezes_reason", "length(btrim(reason)) BETWEEN 1 AND 300");
                    table.CheckConstraint("ck_freezes_release", "released_on IS NULL OR released_on < end_date_exclusive");
                    table.ForeignKey(
                        name: "FK_membership_freezes_memberships_membership_id",
                        column: x => x.membership_id,
                        principalTable: "memberships",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_freezes_membership_dates",
                table: "membership_freezes",
                columns: new[] { "membership_id", "start_date", "end_date_exclusive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "membership_freezes");
        }
    }
}
