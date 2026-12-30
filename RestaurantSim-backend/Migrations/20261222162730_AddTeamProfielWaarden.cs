using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantSim.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamProfielWaarden : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TeamProfielWaarden",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    KpiNaam = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Beginwaarde = table.Column<int>(type: "int", nullable: false),
                    IsGekozen = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamProfielWaarden", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeamProfielWaarden_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeamProfielWaarden_TeamId_KpiNaam",
                table: "TeamProfielWaarden",
                columns: new[] { "TeamId", "KpiNaam" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TeamProfielWaarden");
        }
    }
}
