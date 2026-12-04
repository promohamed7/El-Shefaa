using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shefaa.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHandoverCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HandoverFailedAttempts",
                table: "DonationListings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_DonationListings_HandoverCode",
                table: "DonationListings",
                sql: "[HandoverCode] IS NULL OR [HandoverCode] LIKE '[0-9][0-9][0-9][0-9]'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_DonationListings_HandoverCode",
                table: "DonationListings");

            migrationBuilder.DropColumn(
                name: "HandoverFailedAttempts",
                table: "DonationListings");
        }
    }
}
