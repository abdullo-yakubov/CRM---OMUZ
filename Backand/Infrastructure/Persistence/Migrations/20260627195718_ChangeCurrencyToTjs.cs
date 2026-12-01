using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChangeCurrencyToTjs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"PaymentsSet\" SET \"Currency\" = 'TJS' WHERE \"Currency\" = 'UZS';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"PaymentsSet\" SET \"Currency\" = 'UZS' WHERE \"Currency\" = 'TJS';");
        }
    }
}
