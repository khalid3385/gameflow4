using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantSim.Migrations
{
    /// <inheritdoc />
    public partial class MergeGameFlowModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Punten",
                table: "Teams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Strategie",
                table: "Teams",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "TeamId",
                table: "SessionParticipants",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Events",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    E_naam = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Beschrijving = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Effect = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    GameSessionId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Events_GameSessions_GameSessionId",
                        column: x => x.GameSessionId,
                        principalTable: "GameSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Rondes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GameSessionId = table.Column<int>(type: "int", nullable: false),
                    RondeNummer = table.Column<int>(type: "int", nullable: false),
                    RondeStatus = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EventId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rondes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rondes_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rondes_GameSessions_GameSessionId",
                        column: x => x.GameSessionId,
                        principalTable: "GameSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Beslissingen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Aspect = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Keuze = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RondeId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Beslissingen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Beslissingen_Rondes_RondeId",
                        column: x => x.RondeId,
                        principalTable: "Rondes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Beslissingen_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Feedbacks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Feedback_Tekst = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RondeId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Feedbacks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Feedbacks_Rondes_RondeId",
                        column: x => x.RondeId,
                        principalTable: "Rondes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Feedbacks_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KPIs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KPI_Naam = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Waarde = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    RondeId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KPIs_Rondes_RondeId",
                        column: x => x.RondeId,
                        principalTable: "Rondes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KPIs_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SessionParticipants_TeamId",
                table: "SessionParticipants",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_Beslissingen_RondeId",
                table: "Beslissingen",
                column: "RondeId");

            migrationBuilder.CreateIndex(
                name: "IX_Beslissingen_TeamId_RondeId",
                table: "Beslissingen",
                columns: new[] { "TeamId", "RondeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Events_GameSessionId",
                table: "Events",
                column: "GameSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_Feedbacks_RondeId",
                table: "Feedbacks",
                column: "RondeId");

            migrationBuilder.CreateIndex(
                name: "IX_Feedbacks_TeamId",
                table: "Feedbacks",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_RondeId",
                table: "KPIs",
                column: "RondeId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_TeamId_RondeId_KPI_Naam",
                table: "KPIs",
                columns: new[] { "TeamId", "RondeId", "KPI_Naam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rondes_EventId",
                table: "Rondes",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_Rondes_GameSessionId_RondeNummer",
                table: "Rondes",
                columns: new[] { "GameSessionId", "RondeNummer" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SessionParticipants_Teams_TeamId",
                table: "SessionParticipants",
                column: "TeamId",
                principalTable: "Teams",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SessionParticipants_Teams_TeamId",
                table: "SessionParticipants");

            migrationBuilder.DropTable(
                name: "Beslissingen");

            migrationBuilder.DropTable(
                name: "Feedbacks");

            migrationBuilder.DropTable(
                name: "KPIs");

            migrationBuilder.DropTable(
                name: "Rondes");

            migrationBuilder.DropTable(
                name: "Events");

            migrationBuilder.DropIndex(
                name: "IX_SessionParticipants_TeamId",
                table: "SessionParticipants");

            migrationBuilder.DropColumn(
                name: "Punten",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Strategie",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "TeamId",
                table: "SessionParticipants");
        }
    }
}
