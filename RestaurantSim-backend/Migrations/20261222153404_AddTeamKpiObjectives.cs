using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantSim.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamKpiObjectives : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TeamKpiObjectives",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    ObjectiveIndex = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamKpiObjectives", x => x.Id);
                    table.CheckConstraint("CK_TeamKpiObjectives_ObjectiveIndex", "[ObjectiveIndex] BETWEEN 0 AND 9");
                    table.ForeignKey(
                        name: "FK_TeamKpiObjectives_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeamKpiObjectives_TeamId_ObjectiveIndex",
                table: "TeamKpiObjectives",
                columns: new[] { "TeamId", "ObjectiveIndex" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TeamKpiObjectives");
        }
    }
}
