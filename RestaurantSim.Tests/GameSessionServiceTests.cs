using RestaurantSim.DTO;
using RestaurantSim.Services;

namespace RestaurantSim.Tests;

public class GameSessionServiceTests
{
    // ---------- CreateAsync ----------

    [Fact]
    public async Task CreateAsync_ValidRequest_SavesSessionWithTeams()
    {
        // Arrange
        var database = new TestDatabase();
        var service = database.CreateService();
        var request = new CreateSessionRequest(
        [
            new CreateTeamRequest("Chefs", 1),
            new CreateTeamRequest("Bediening", 2)
        ]);
        var before = DateTime.UtcNow;

        // Act
        var session = await service.CreateAsync("host-1", request);

        // Assert
        Assert.Equal("host-1", session.CreatorId);
        Assert.InRange(session.CreatedAtUtc, before, DateTime.UtcNow);
        Assert.Null(session.StartedAtUtc);
        Assert.Equal(0, session.CurrentRound);

        using var db = database.CreateContext();
        var saved = Assert.Single(db.GameSessions.Where(s => s.Id == session.Id));
        var teams = db.Teams.Where(t => t.GameSessionId == saved.Id).OrderBy(t => t.Id).ToList();
        Assert.Equal(2, teams.Count);
        Assert.Equal("Chefs", teams[0].Name);
        Assert.Equal(2, teams[1].ProfileNumber);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_GivesEveryTeamADifferentSixDigitCode()
    {
        // Arrange
        var database = new TestDatabase();
        var service = database.CreateService();
        var request = new CreateSessionRequest(
        [
            new CreateTeamRequest("A", 1),
            new CreateTeamRequest("B", 2),
            new CreateTeamRequest("C", 3)
        ]);

        // Act
        var session = await service.CreateAsync("host-1", request);

        // Assert
        var codes = session.Teams.Select(t => t.JoinCode).ToList();
        Assert.Equal(3, codes.Distinct().Count());
        Assert.All(codes, code =>
        {
            Assert.Equal(6, code.Length);
            Assert.True(code.All(char.IsDigit));
        });
    }

    [Fact]
    public async Task CreateAsync_NameWithSpaces_TrimsTheName()
    {
        // Arrange
        var service = new TestDatabase().CreateService();
        var request = new CreateSessionRequest([new CreateTeamRequest("  Chefs  ", 1)]);

        // Act
        var session = await service.CreateAsync("host-1", request);

        // Assert
        Assert.Equal("Chefs", Assert.Single(session.Teams).Name);
    }

    [Fact]
    public async Task CreateAsync_NullTeams_ThrowsArgumentException()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("host-1", new CreateSessionRequest(null)));
        Assert.Equal("At least one team is required.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_EmptyTeamList_ThrowsArgumentException()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("host-1", new CreateSessionRequest([])));
        Assert.Equal("At least one team is required.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_NineTeams_ThrowsArgumentException()
    {
        // Arrange
        var service = new TestDatabase().CreateService();
        var teams = Enumerable.Range(1, 9)
            .Select(i => new CreateTeamRequest($"Team {i}", i))
            .ToList();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("host-1", new CreateSessionRequest(teams)));
        Assert.Equal("A session can have at most 8 teams.", ex.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_EmptyTeamName_ThrowsArgumentException(string? name)
    {
        // Arrange
        var service = new TestDatabase().CreateService();
        var request = new CreateSessionRequest([new CreateTeamRequest(name, 1)]);

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("host-1", request));
        Assert.Equal("Every team must have a name.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_TeamNameOf51Characters_ThrowsArgumentException()
    {
        // Arrange
        var service = new TestDatabase().CreateService();
        var request = new CreateSessionRequest([new CreateTeamRequest(new string('a', 51), 1)]);

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("host-1", request));
        Assert.Equal("A team name must be at most 50 characters.", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(9)]
    public async Task CreateAsync_ProfileNumberOutOfRange_ThrowsArgumentException(int profileNumber)
    {
        // Arrange
        var service = new TestDatabase().CreateService();
        var request = new CreateSessionRequest([new CreateTeamRequest("Chefs", profileNumber)]);

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("host-1", request));
        Assert.Equal("A profile number must be between 1 and 8.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_DuplicateProfileNumber_ThrowsAndSavesNothing()
    {
        // Arrange
        var database = new TestDatabase();
        var service = database.CreateService();
        var request = new CreateSessionRequest(
        [
            new CreateTeamRequest("A", 1),
            new CreateTeamRequest("B", 1)
        ]);

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("host-1", request));
        Assert.Equal("Every team must have a different profile number.", ex.Message);

        using var db = database.CreateContext();
        Assert.Empty(db.GameSessions);
    }

    // ---------- JoinTeamAsync ----------

    [Fact]
    public async Task JoinTeamAsync_KnownCode_ReturnsTeamWithMembers()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", memberCount: 2);
        var service = database.CreateService();

        // Act
        var team = await service.JoinTeamAsync("111111");

        // Assert
        Assert.NotNull(team);
        Assert.Equal("111111", team.JoinCode);
        Assert.Equal(2, team.Members.Count);
        Assert.NotNull(team.GameSession);
    }

    [Fact]
    public async Task JoinTeamAsync_UnknownCode_ReturnsNull()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act
        var team = await service.JoinTeamAsync("999999");

        // Assert
        Assert.Null(team);
    }

    // ---------- AddTeamMemberAsync ----------

    [Fact]
    public async Task AddTeamMemberAsync_ValidName_SavesMemberAndNotifiesHost()
    {
        // Arrange
        var database = new TestDatabase();
        var team = await database.SeedTeamAsync("111111", creatorId: "host-1");
        var hub = new FakeHubContext();
        var service = database.CreateService(hub);

        // Act
        var member = await service.AddTeamMemberAsync("111111", "  Sanne  ");

        // Assert
        Assert.NotNull(member);
        Assert.Equal("Sanne", member.Name);

        using var db = database.CreateContext();
        var saved = Assert.Single(db.TeamMembers.Where(m => m.TeamId == team.Id));
        Assert.Equal("Sanne", saved.Name);

        Assert.Equal(new[] { "host-1" }, hub.FakeClients.NotifiedUserIds);
        var sent = Assert.Single(hub.FakeClients.Proxy.Sent);
        Assert.Equal("SessionMembersChanged", sent.Method);
        Assert.Equal(team.GameSessionId, sent.Args[0]);
    }

    [Fact]
    public async Task AddTeamMemberAsync_UnknownCode_ReturnsNullAndSavesNothing()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act
        var member = await service.AddTeamMemberAsync("999999", "Sanne");

        // Assert
        Assert.Null(member);
        using var db = database.CreateContext();
        Assert.Empty(db.TeamMembers);
    }

    [Fact]
    public async Task AddTeamMemberAsync_TeamAlreadyHas20Members_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", memberCount: 20);
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddTeamMemberAsync("111111", "Een te veel"));
        Assert.Equal("A team can have at most 20 names.", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddTeamMemberAsync_EmptyName_ThrowsArgumentException(string name)
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddTeamMemberAsync("111111", name));
        Assert.Equal("A name is required.", ex.Message);
    }

    [Fact]
    public async Task AddTeamMemberAsync_NameOf51Characters_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddTeamMemberAsync("111111", new string('a', 51)));
        Assert.Equal("A name must be at most 50 characters.", ex.Message);
    }

    [Fact]
    public async Task AddTeamMemberAsync_HubThrows_StillSavesAndReturnsMember()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var hub = new FakeHubContext();
        hub.FakeClients.Proxy.ThrowOnSend = true;
        var service = database.CreateService(hub);

        // Act
        var member = await service.AddTeamMemberAsync("111111", "Sanne");

        // Assert
        Assert.NotNull(member);
        using var db = database.CreateContext();
        Assert.Single(db.TeamMembers);
    }

    // ---------- DeleteTeamMemberAsync ----------

    [Fact]
    public async Task DeleteTeamMemberAsync_CorrectIdAndCode_RemovesMemberAndNotifiesHost()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", memberCount: 2, creatorId: "host-1");
        int memberId;
        using (var db = database.CreateContext())
        {
            memberId = db.TeamMembers.OrderBy(m => m.Id).First().Id;
        }
        var hub = new FakeHubContext();
        var service = database.CreateService(hub);

        // Act
        var deleted = await service.DeleteTeamMemberAsync(memberId, "111111");

        // Assert
        Assert.True(deleted);
        using var check = database.CreateContext();
        var remaining = Assert.Single(check.TeamMembers);
        Assert.NotEqual(memberId, remaining.Id);
        Assert.Equal(new[] { "host-1" }, hub.FakeClients.NotifiedUserIds);
    }

    [Fact]
    public async Task DeleteTeamMemberAsync_CodeOfAnotherTeam_ReturnsFalseAndKeepsMember()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", memberCount: 1);
        await database.SeedTeamAsync("222222");
        int memberId;
        using (var db = database.CreateContext())
        {
            memberId = db.TeamMembers.Single().Id;
        }
        var service = database.CreateService();

        // Act
        var deleted = await service.DeleteTeamMemberAsync(memberId, "222222");

        // Assert
        Assert.False(deleted);
        using var check = database.CreateContext();
        Assert.Single(check.TeamMembers);
    }

    [Fact]
    public async Task DeleteTeamMemberAsync_UnknownMemberId_ReturnsFalse()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act
        var deleted = await service.DeleteTeamMemberAsync(12345, "111111");

        // Assert
        Assert.False(deleted);
    }

    // ---------- GetSessionTeamsAsync ----------

    [Fact]
    public async Task GetSessionTeamsAsync_KnownSession_ReturnsOnlyItsTeamsOrderedById()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111", "222222");
        await database.SeedSessionAsync("host-2", "333333");
        var service = database.CreateService();

        // Act
        var teams = await service.GetSessionTeamsAsync(session.Id);

        // Assert
        Assert.NotNull(teams);
        Assert.Equal(new[] { "111111", "222222" }, teams.Select(t => t.JoinCode));
    }

    [Fact]
    public async Task GetSessionTeamsAsync_UnknownSession_ReturnsNull()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act
        var teams = await service.GetSessionTeamsAsync(12345);

        // Assert
        Assert.Null(teams);
    }

    // ---------- StartSessionAsync ----------

    [Fact]
    public async Task StartSessionAsync_CreatorStartsSession_SetsStartTime()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        var service = database.CreateService();
        var before = DateTime.UtcNow;

        // Act
        var started = await service.StartSessionAsync(session.Id, "host-1");

        // Assert
        Assert.NotNull(started);
        Assert.NotNull(started.StartedAtUtc);
        Assert.InRange(started.StartedAtUtc.Value, before, DateTime.UtcNow);

        using var db = database.CreateContext();
        Assert.NotNull(db.GameSessions.Single().StartedAtUtc);
    }

    [Fact]
    public async Task StartSessionAsync_OtherUser_ReturnsNullAndDoesNotStart()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        var service = database.CreateService();

        // Act
        var started = await service.StartSessionAsync(session.Id, "someone-else");

        // Assert
        Assert.Null(started);
        using var db = database.CreateContext();
        Assert.Null(db.GameSessions.Single().StartedAtUtc);
    }

    [Fact]
    public async Task StartSessionAsync_UnknownSession_ReturnsNull()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act
        var started = await service.StartSessionAsync(12345, "host-1");

        // Assert
        Assert.Null(started);
    }

    [Fact]
    public async Task StartSessionAsync_AlreadyStarted_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        await database.CreateService().StartSessionAsync(session.Id, "host-1");
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.StartSessionAsync(session.Id, "host-1"));
        Assert.Equal("The session has already been started.", ex.Message);
    }

    // ---------- StartRoundAsync ----------

    [Fact]
    public async Task StartRoundAsync_StartedSession_SetsCurrentRoundToOne()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        await database.CreateService().StartSessionAsync(session.Id, "host-1");
        var service = database.CreateService();

        // Act
        var result = await service.StartRoundAsync(session.Id, "host-1");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.CurrentRound);

        using var db = database.CreateContext();
        Assert.Equal(1, db.GameSessions.Single().CurrentRound);
    }

    [Fact]
    public async Task StartRoundAsync_CalledTwice_SetsCurrentRoundToTwo()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        await database.CreateService().StartSessionAsync(session.Id, "host-1");
        await database.CreateService().StartRoundAsync(session.Id, "host-1");
        var service = database.CreateService();

        // Act
        var result = await service.StartRoundAsync(session.Id, "host-1");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.CurrentRound);
    }

    [Fact]
    public async Task StartRoundAsync_AfterLastRound_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        await database.CreateService().StartSessionAsync(session.Id, "host-1");

        for (var round = 1; round <= GameSessionService.MaxRounds; round++)
        {
            await database.CreateService().StartRoundAsync(session.Id, "host-1");
        }

        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.StartRoundAsync(session.Id, "host-1"));
        Assert.Equal("All 4 rounds have already been played.", ex.Message);

        using var db = database.CreateContext();
        Assert.Equal(GameSessionService.MaxRounds, db.GameSessions.Single().CurrentRound);
    }

    [Fact]
    public async Task StartRoundAsync_SimulationNotStarted_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.StartRoundAsync(session.Id, "host-1"));
        Assert.Equal("The simulation must be started before a round can start.", ex.Message);

        using var db = database.CreateContext();
        Assert.Equal(0, db.GameSessions.Single().CurrentRound);
    }

    [Fact]
    public async Task StartRoundAsync_OtherUser_ReturnsNullAndKeepsRoundAtZero()
    {
        // Arrange
        var database = new TestDatabase();
        var session = await database.SeedSessionAsync("host-1", "111111");
        await database.CreateService().StartSessionAsync(session.Id, "host-1");
        var service = database.CreateService();

        // Act
        var result = await service.StartRoundAsync(session.Id, "someone-else");

        // Assert
        Assert.Null(result);
        using var db = database.CreateContext();
        Assert.Equal(0, db.GameSessions.Single().CurrentRound);
    }

    [Fact]
    public async Task StartRoundAsync_UnknownSession_ReturnsNull()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act
        var result = await service.StartRoundAsync(12345, "host-1");

        // Assert
        Assert.Null(result);
    }

    // ---------- GetGoalsAsync ----------

    [Fact]
    public async Task GetGoalsAsync_KnownCode_ReturnsGoalsOrderedById()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 3);
        var service = database.CreateService();

        // Act
        var goals = await service.GetGoalsAsync("111111");

        // Assert
        Assert.NotNull(goals);
        Assert.Equal(new[] { "Doel 1", "Doel 2", "Doel 3" }, goals.Select(g => g.Description));
    }

    [Fact]
    public async Task GetGoalsAsync_UnknownCode_ReturnsNull()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act
        var goals = await service.GetGoalsAsync("999999");

        // Assert
        Assert.Null(goals);
    }

    // ---------- AddGoalAsync ----------

    [Fact]
    public async Task AddGoalAsync_ValidDescription_SavesTrimmedGoal()
    {
        // Arrange
        var database = new TestDatabase();
        var team = await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act
        var goal = await service.AddGoalAsync("111111", "  Meer omzet  ");

        // Assert
        Assert.NotNull(goal);
        Assert.Equal("Meer omzet", goal.Description);
        Assert.False(goal.IsChosen);

        using var db = database.CreateContext();
        var saved = Assert.Single(db.Goals.Where(g => g.TeamId == team.Id));
        Assert.Equal("Meer omzet", saved.Description);
    }

    [Fact]
    public async Task AddGoalAsync_UnknownCode_ReturnsNull()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act
        var goal = await service.AddGoalAsync("999999", "Meer omzet");

        // Assert
        Assert.Null(goal);
    }

    [Fact]
    public async Task AddGoalAsync_TeamAlreadyHasSixGoals_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 6);
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddGoalAsync("111111", "Een te veel"));
        Assert.Equal("A team can have at most 6 goals.", ex.Message);
    }

    [Fact]
    public async Task AddGoalAsync_GoalsAlreadyChosen_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 6, chosenGoalCount: 3);
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddGoalAsync("111111", "Te laat"));
        Assert.Equal("The goals have already been chosen.", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddGoalAsync_EmptyDescription_ThrowsArgumentException(string description)
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddGoalAsync("111111", description));
        Assert.Equal("A goal description is required.", ex.Message);
    }

    [Fact]
    public async Task AddGoalAsync_DescriptionOf201Characters_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111");
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddGoalAsync("111111", new string('a', 201)));
        Assert.Equal("A goal description must be at most 200 characters.", ex.Message);
    }

    // ---------- ChooseGoalsAsync ----------

    [Fact]
    public async Task ChooseGoalsAsync_ThreeOfSixGoals_MarksOnlyThoseAsChosen()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 6);
        var goalIds = GetGoalIds(database);
        var chosenIds = goalIds.Take(3).ToList();
        var service = database.CreateService();

        // Act
        var chosen = await service.ChooseGoalsAsync("111111", chosenIds);

        // Assert
        Assert.NotNull(chosen);
        Assert.Equal(chosenIds, chosen.Select(g => g.Id));

        using var db = database.CreateContext();
        Assert.Equal(3, db.Goals.Count(g => g.IsChosen));
        Assert.Equal(3, db.Goals.Count(g => !g.IsChosen));
    }

    [Fact]
    public async Task ChooseGoalsAsync_UnknownCode_ReturnsNull()
    {
        // Arrange
        var service = new TestDatabase().CreateService();

        // Act
        var chosen = await service.ChooseGoalsAsync("999999", [1, 2, 3]);

        // Assert
        Assert.Null(chosen);
    }

    [Fact]
    public async Task ChooseGoalsAsync_FewerThanSixGoals_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 5);
        var goalIds = GetGoalIds(database);
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChooseGoalsAsync("111111", goalIds.Take(3).ToList()));
        Assert.Equal("A team must have 6 goals before choosing 3.", ex.Message);
    }

    [Fact]
    public async Task ChooseGoalsAsync_TwoGoals_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 6);
        var goalIds = GetGoalIds(database);
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChooseGoalsAsync("111111", goalIds.Take(2).ToList()));
        Assert.Equal("Choose exactly 3 different goals.", ex.Message);
    }

    [Fact]
    public async Task ChooseGoalsAsync_SameGoalTwice_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 6);
        var goalIds = GetGoalIds(database);
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChooseGoalsAsync("111111", [goalIds[0], goalIds[0], goalIds[1]]));
        Assert.Equal("Choose exactly 3 different goals.", ex.Message);
    }

    [Fact]
    public async Task ChooseGoalsAsync_GoalOfAnotherTeam_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 6);
        await database.SeedTeamAsync("222222", goalCount: 6);
        var ownIds = GetGoalIds(database, "111111");
        var foreignGoalId = GetGoalIds(database, "222222")[0];
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChooseGoalsAsync("111111", [ownIds[0], ownIds[1], foreignGoalId]));
        Assert.Equal("Every chosen goal must belong to this team.", ex.Message);
    }

    [Fact]
    public async Task ChooseGoalsAsync_GoalsAlreadyChosen_ThrowsArgumentException()
    {
        // Arrange
        var database = new TestDatabase();
        await database.SeedTeamAsync("111111", goalCount: 6, chosenGoalCount: 3);
        var goalIds = GetGoalIds(database);
        var service = database.CreateService();

        // Act + Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChooseGoalsAsync("111111", goalIds.Take(3).ToList()));
        Assert.Equal("The goals have already been chosen.", ex.Message);
    }

    // ---------- helpers ----------

    private static List<int> GetGoalIds(TestDatabase database, string? joinCode = null)
    {
        using var db = database.CreateContext();

        return db.Goals
            .Where(g => joinCode == null || g.Team.JoinCode == joinCode)
            .OrderBy(g => g.Id)
            .Select(g => g.Id)
            .ToList();
    }
}
