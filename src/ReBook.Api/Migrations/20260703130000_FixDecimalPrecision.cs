using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReBook.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixDecimalPrecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // No schema changes - this migration registers explicit HasPrecision(18, 2)
            // configuration for decimal properties that already exist as decimal(18,2) in the database.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No schema changes to revert
        }
    }
}
