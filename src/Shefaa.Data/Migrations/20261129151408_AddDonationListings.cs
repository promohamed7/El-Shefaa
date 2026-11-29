using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shefaa.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDonationListings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DonationListings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ListingType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: true),
                    EquipmentTypeId = table.Column<int>(type: "int", nullable: true),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Condition = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    LocationLat = table.Column<double>(type: "float", nullable: false),
                    LocationLng = table.Column<double>(type: "float", nullable: false),
                    District = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Governorate = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HandoverMethod = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    PartnerId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsPharmacyVerified = table.Column<bool>(type: "bit", nullable: false),
                    HandoverCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    ReservedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonationListings", x => x.Id);
                    table.CheckConstraint("CK_DonationListings_Item", "([ListingType] = 'Medicine' AND [MedicineId] IS NOT NULL AND [EquipmentTypeId] IS NULL) OR ([ListingType] = 'Equipment' AND [EquipmentTypeId] IS NOT NULL AND [MedicineId] IS NULL)");
                    table.CheckConstraint("CK_DonationListings_Lat", "[LocationLat] BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_DonationListings_Lng", "[LocationLng] BETWEEN -180 AND 180");
                    table.CheckConstraint("CK_DonationListings_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_DonationListings_AspNetUsers_DonorId",
                        column: x => x.DonorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DonationListings_EquipmentTypes_EquipmentTypeId",
                        column: x => x.EquipmentTypeId,
                        principalTable: "EquipmentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DonationListings_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DonationListings_PartnerProfiles_PartnerId",
                        column: x => x.PartnerId,
                        principalTable: "PartnerProfiles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ListingImages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ListingId = table.Column<int>(type: "int", nullable: false),
                    FileUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    ImageType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ListingImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ListingImages_DonationListings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "DonationListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DonationListings_DonorId",
                table: "DonationListings",
                column: "DonorId");

            migrationBuilder.CreateIndex(
                name: "IX_DonationListings_EquipmentTypeId",
                table: "DonationListings",
                column: "EquipmentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_DonationListings_Governorate",
                table: "DonationListings",
                column: "Governorate");

            migrationBuilder.CreateIndex(
                name: "IX_DonationListings_MedicineId",
                table: "DonationListings",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_DonationListings_PartnerId",
                table: "DonationListings",
                column: "PartnerId");

            migrationBuilder.CreateIndex(
                name: "IX_DonationListings_Status",
                table: "DonationListings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ListingImages_ListingId",
                table: "ListingImages",
                column: "ListingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ListingImages");

            migrationBuilder.DropTable(
                name: "DonationListings");
        }
    }
}
