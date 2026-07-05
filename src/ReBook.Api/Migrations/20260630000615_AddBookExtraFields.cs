using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReBook.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBookExtraFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageBackUrl",
                table: "Books",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ImageInsideUrl",
                table: "Books",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PickupAddress",
                table: "Books",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageBackUrl",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "ImageInsideUrl",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "PickupAddress",
                table: "Books");
        }
    }
}
