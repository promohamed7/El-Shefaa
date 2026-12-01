using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shefaa.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicineNeeds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MedicineNeeds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SeekerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    Urgency = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    LocationLat = table.Column<double>(type: "float", nullable: true),
                    LocationLng = table.Column<double>(type: "float", nullable: true),
                    RadiusKm = table.Column<int>(type: "int", nullable: true),
                    Governorate = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineNeeds", x => x.Id);
                    table.CheckConstraint("CK_MedicineNeeds_Lat", "[LocationLat] IS NULL OR [LocationLat] BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_MedicineNeeds_Lng", "[LocationLng] IS NULL OR [LocationLng] BETWEEN -180 AND 180");
                    table.CheckConstraint("CK_MedicineNeeds_Location", "([LocationLat] IS NULL AND [LocationLng] IS NULL) OR ([LocationLat] IS NOT NULL AND [LocationLng] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicineNeeds_Radius", "[RadiusKm] IS NULL OR ([LocationLat] IS NOT NULL AND [RadiusKm] BETWEEN 1 AND 500)");
                    table.ForeignKey(
                        name: "FK_MedicineNeeds_AspNetUsers_SeekerId",
                        column: x => x.SeekerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicineNeeds_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineNeeds_MedicineId_Status",
                table: "MedicineNeeds",
                columns: new[] { "MedicineId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineNeeds_SeekerId_MedicineId",
                table: "MedicineNeeds",
                columns: new[] { "SeekerId", "MedicineId" },
                unique: true,
                filter: "[Status] = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineNeeds_SeekerId_Status",
                table: "MedicineNeeds",
                columns: new[] { "SeekerId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicineNeeds");
        }
    }
}
