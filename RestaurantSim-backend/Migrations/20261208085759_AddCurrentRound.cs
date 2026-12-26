using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantSim.Migrations
{
    /// <inheritdoc />
    public partial class AddCurrentRound : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrentRound",
                table: "GameSessions",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentRound",
                table: "GameSessions");
        }
    }
}
