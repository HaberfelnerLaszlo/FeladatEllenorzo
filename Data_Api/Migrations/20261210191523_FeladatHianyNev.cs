using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Data_Api.Migrations
{
    /// <inheritdoc />
    public partial class FeladatHianyNev : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FeladatNev",
                table: "FeladatHianyok",
                type: "longtext",
                nullable: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FeladatNev",
                table: "FeladatHianyok");
        }
    }
}
