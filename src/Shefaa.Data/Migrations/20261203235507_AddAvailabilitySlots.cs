using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shefaa.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAvailabilitySlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduledAt",
                table: "Consultations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SlotId",
                table: "Consultations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AvailabilitySlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DoctorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsBooked = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvailabilitySlots", x => x.Id);
                    table.CheckConstraint("CK_AvailabilitySlots_Times", "[EndsAt] > [StartsAt]");
                    table.ForeignKey(
                        name: "FK_AvailabilitySlots_AspNetUsers_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_SlotId",
                table: "Consultations",
                column: "SlotId",
                unique: true,
                filter: "[SlotId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AvailabilitySlots_DoctorId_StartsAt",
                table: "AvailabilitySlots",
                columns: new[] { "DoctorId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AvailabilitySlots_IsBooked_StartsAt",
                table: "AvailabilitySlots",
                columns: new[] { "IsBooked", "StartsAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Consultations_AvailabilitySlots_SlotId",
                table: "Consultations",
                column: "SlotId",
                principalTable: "AvailabilitySlots",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Consultations_AvailabilitySlots_SlotId",
                table: "Consultations");

            migrationBuilder.DropTable(
                name: "AvailabilitySlots");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_SlotId",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "ScheduledAt",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "SlotId",
                table: "Consultations");
        }
    }
}
