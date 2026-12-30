using RestaurantSim.Models;
using RestaurantSim.Services;

namespace RestaurantSim.Tests;

public class DashboardServiceTests
{
    // ---------- Host Dashboard ----------

    [Fact]
    public async Task GetHostDashboardAsync_OwnSession_ReturnsOnlySessionTeams()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await SeedDashboardAsync(database);

        // Create another session that must not be visible.
        await database.SeedSessionAsync("host-2", "333333");

        using var db = database.CreateContext();
        var service = new DashboardService(db);

        // Act
        var result = await service.GetHostDashboardAsync(
            session.Id,
            "host-1"
        );

        // Assert
        Assert.NotNull(result);
        Assert.Equal(session.Id, result.GameSessionId);
        Assert.Equal(2, result.Teams.Count);
        Assert.Equal(2, result.ProfielWaarden.Count);
        Assert.Equal(2, result.Kpis.Count);

        Assert.All(result.Teams, team =>
            Assert.Equal(session.Id, team.GameSessionId)
        );
    }

    [Fact]
    public async Task GetHostDashboardAsync_OtherHost_ReturnsNull()
    {
        // Arrange
        var database = new TestDatabase();

        var session = await database.SeedSessionAsync(
            "host-1",
            "111111"
        );

        using var db = database.CreateContext();
        var service = new DashboardService(db);

        // Act
        var result = await service.GetHostDashboardAsync(
            session.Id,
            "host-2"
        );

        // Assert
        Assert.Null(result);
    }

    // ---------- Player Dashboard ----------

    [Fact]
    public async Task GetPlayerDashboardAsync_UnknownCode_ReturnsNull()
    {
        // Arrange
        var database = new TestDatabase();

        await database.SeedSessionAsync(
            "host-1",
            "111111"
        );

        using var db = database.CreateContext();
        var service = new DashboardService(db);

        // Act
        var result = await service.GetPlayerDashboardAsync(
            "999999"
        );

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetPlayerDashboardAsync_ValidCode_ReturnsOwnDataOnly()
    {
        // Arrange
        var database = new TestDatabase();

        var session = await SeedDashboardAsync(
            database,
            includeActiveRound: true
        );

        var teamId = session.Teams[0].Id;

        using var db = database.CreateContext();
        var service = new DashboardService(db);

        // Act
        var result = await service.GetPlayerDashboardAsync(
            "111111"
        );

        // Assert
        Assert.NotNull(result);

        var team = Assert.Single(result.Teams);
        Assert.Equal(teamId, team.Id);

        var profile = Assert.Single(result.ProfielWaarden);

        Assert.Equal(teamId, profile.TeamId);
        Assert.Equal("Winst", profile.KpiNaam);
        Assert.Equal(18, profile.Beginwaarde);

        var kpi = Assert.Single(result.Kpis);

        Assert.Equal(teamId, kpi.TeamId);
        Assert.Equal(25m, kpi.Waarde);

        // KPI values from active rounds must remain hidden.
       var round = Assert.Single(
    result.Rounds,
    r => r.Id == kpi.RondeId
);

        Assert.Equal("Afgerond", round.RondeStatus);

        var goal = Assert.Single(result.Goals);
        Assert.Equal(teamId, goal.TeamId);
    }

    // ---------- Final Results ----------

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task GetFinalResultsAsync_UnfinishedCompetition_HidesOtherTeams(
        bool finished,
        bool includeActiveRound)
    {
        // Arrange
        var database = new TestDatabase();

        var session = await SeedDashboardAsync(
            database,
            finished,
            includeActiveRound
        );

        using var db = database.CreateContext();
        var service = new DashboardService(db);

        // Act
        var result = await service.GetPlayerDashboardAsync(
            "111111",
            finalResults: true
        );

        // Assert
        Assert.NotNull(result);
        Assert.False(result.CompetitionFinished);

        var team = Assert.Single(result.Teams);
        Assert.Equal(session.Teams[0].Id, team.Id);

        Assert.All(result.Kpis, kpi =>
            Assert.Equal(team.Id, kpi.TeamId)
        );
    }

    [Fact]
    public async Task GetFinalResultsAsync_FinishedCompetition_ReturnsAllSessionTeams()
    {
        // Arrange
        var database = new TestDatabase();

        var session = await SeedDashboardAsync(
            database,
            finished: true
        );

        // Results from another session must not be visible.
        await database.SeedSessionAsync(
            "host-2",
            "333333"
        );

        using var db = database.CreateContext();
        var service = new DashboardService(db);

        // Act
        var result = await service.GetPlayerDashboardAsync(
            "111111",
            finalResults: true
        );

        // Assert
        Assert.NotNull(result);
        Assert.True(result.CompetitionFinished);

        Assert.Equal(2, result.Teams.Count);
        Assert.Equal(2, result.Kpis.Count);

        Assert.All(result.Teams, team =>
            Assert.Equal(session.Id, team.GameSessionId)
        );

        // Private profile values stay limited to the player's team.
        var profile = Assert.Single(result.ProfielWaarden);

        Assert.Equal(session.Teams[0].Id, profile.TeamId);

        // Private goals also remain limited to the player's team.
        var goal = Assert.Single(result.Goals);

        Assert.Equal(session.Teams[0].Id, goal.TeamId);
    }

    [Fact]
    public async Task GetPlayerDashboardAsync_FinishedCompetition_StillReturnsOwnTeamOnly()
    {
        // Arrange
        var database = new TestDatabase();

        var session = await SeedDashboardAsync(
            database,
            finished: true
        );

        using var db = database.CreateContext();
        var service = new DashboardService(db);

        // Act
        var result = await service.GetPlayerDashboardAsync(
            "111111"
        );

        // Assert
        Assert.NotNull(result);

        var team = Assert.Single(result.Teams);

        Assert.Equal(session.Teams[0].Id, team.Id);

        var kpi = Assert.Single(result.Kpis);

        Assert.Equal(team.Id, kpi.TeamId);
    }

    // ---------- Test helper ----------

    private static async Task<GameSession> SeedDashboardAsync(
        TestDatabase database,
        bool finished = false,
        bool includeActiveRound = false)
    {
        var session = await database.SeedSessionAsync(
            "host-1",
            "111111",
            "222222"
        );

        var teamA = session.Teams[0];
        var teamB = session.Teams[1];

        using var db = database.CreateContext();

        var savedSession = db.GameSessions.Single(
            s => s.Id == session.Id
        );

        var now = DateTime.UtcNow;

        savedSession.StartedAtUtc = now.AddHours(-1);
        savedSession.FinishedAtUtc = finished ? now : null;

        var completedRound = new Ronde
        {
            GameSessionId = session.Id,
            RondeNummer = 1,
            RondeStatus = "Afgerond"
        };

        db.Rondes.Add(completedRound);

        await db.SaveChangesAsync();

        // Saved starting values.
        db.TeamProfielWaarden.Add(new()
        {
            TeamId = teamA.Id,
            KpiNaam = "Winst",
            Beginwaarde = 18,
            IsGekozen = true
        });

        db.TeamProfielWaarden.Add(new()
        {
            TeamId = teamB.Id,
            KpiNaam = "Winst",
            Beginwaarde = 12,
            IsGekozen = true
        });

        // Completed round results.
        db.KPIs.Add(new()
        {
            TeamId = teamA.Id,
            RondeId = completedRound.Id,
            KPI_Naam = "Winst",
            Waarde = 25
        });

        db.KPIs.Add(new()
        {
            TeamId = teamB.Id,
            RondeId = completedRound.Id,
            KPI_Naam = "Winst",
            Waarde = 19
        });

        // Private goals.
        db.Goals.Add(new Goal
        {
            TeamId = teamA.Id,
            Description = "Meer winst",
            IsChosen = true
        });

        db.Goals.Add(new Goal
        {
            TeamId = teamB.Id,
            Description = "Betere kwaliteit",
            IsChosen = true
        });

        if (includeActiveRound)
        {
            var activeRound = new Ronde
            {
                GameSessionId = session.Id,
                RondeNummer = 2,
                RondeStatus = "Actief"
            };

            db.Rondes.Add(activeRound);

            await db.SaveChangesAsync();

            // This unfinished result must remain hidden from players.
            db.KPIs.Add(new()
            {
                TeamId = teamA.Id,
                RondeId = activeRound.Id,
                KPI_Naam = "Winst",
                Waarde = 30
            });
        }

        await db.SaveChangesAsync();

        return session;
    }
}