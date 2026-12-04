using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shefaa.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBloodDonation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BloodDonors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BloodType = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Governorate = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LocationLat = table.Column<double>(type: "float", nullable: false),
                    LocationLng = table.Column<double>(type: "float", nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false),
                    LastDonationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BloodDonors", x => x.Id);
                    table.CheckConstraint("CK_BloodDonors_BloodType", "[BloodType] IN ('A+','A-','B+','B-','AB+','AB-','O+','O-')");
                    table.CheckConstraint("CK_BloodDonors_Lat", "[LocationLat] BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_BloodDonors_Lng", "[LocationLng] BETWEEN -180 AND 180");
                    table.ForeignKey(
                        name: "FK_BloodDonors_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BloodRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequesterId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BloodType = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Units = table.Column<int>(type: "int", nullable: false),
                    HospitalName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Governorate = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LocationLat = table.Column<double>(type: "float", nullable: false),
                    LocationLng = table.Column<double>(type: "float", nullable: false),
                    RadiusKm = table.Column<int>(type: "int", nullable: false),
                    Urgency = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    AlertedDonors = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BloodRequests", x => x.Id);
                    table.CheckConstraint("CK_BloodRequests_BloodType", "[BloodType] IN ('A+','A-','B+','B-','AB+','AB-','O+','O-')");
                    table.CheckConstraint("CK_BloodRequests_Lat", "[LocationLat] BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_BloodRequests_Lng", "[LocationLng] BETWEEN -180 AND 180");
                    table.CheckConstraint("CK_BloodRequests_Radius", "[RadiusKm] BETWEEN 1 AND 200");
                    table.CheckConstraint("CK_BloodRequests_Units", "[Units] BETWEEN 1 AND 20");
                    table.ForeignKey(
                        name: "FK_BloodRequests_AspNetUsers_RequesterId",
                        column: x => x.RequesterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "BloodResponses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BloodRequestId = table.Column<int>(type: "int", nullable: false),
                    DonorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BloodResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BloodResponses_AspNetUsers_DonorUserId",
                        column: x => x.DonorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BloodResponses_BloodRequests_BloodRequestId",
                        column: x => x.BloodRequestId,
                        principalTable: "BloodRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BloodDonors_IsAvailable_BloodType_LocationLat_LocationLng",
                table: "BloodDonors",
                columns: new[] { "IsAvailable", "BloodType", "LocationLat", "LocationLng" });

            migrationBuilder.CreateIndex(
                name: "IX_BloodDonors_UserId",
                table: "BloodDonors",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BloodRequests_RequesterId_Status",
                table: "BloodRequests",
                columns: new[] { "RequesterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BloodRequests_Status_BloodType",
                table: "BloodRequests",
                columns: new[] { "Status", "BloodType" });

            migrationBuilder.CreateIndex(
                name: "IX_BloodResponses_BloodRequestId_DonorUserId",
                table: "BloodResponses",
                columns: new[] { "BloodRequestId", "DonorUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BloodResponses_DonorUserId",
                table: "BloodResponses",
                column: "DonorUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BloodDonors");

            migrationBuilder.DropTable(
                name: "BloodResponses");

            migrationBuilder.DropTable(
                name: "BloodRequests");
        }
    }
}
