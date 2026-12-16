using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SellWise.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerNameToApplicationUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OwnerName",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerName",
                table: "AspNetUsers");
        }
    }
}
