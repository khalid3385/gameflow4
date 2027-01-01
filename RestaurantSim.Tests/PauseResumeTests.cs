using Microsoft.EntityFrameworkCore;
using RestaurantSim.Services;

namespace RestaurantSim.Tests;

public class PauseResumeTests
{
    [Fact]
    public async Task PauseClosesExistingCodesAndKeepsTheTeamForLater()
    {
        var database = new TestDatabase();

        var team = await database.SeedTeamAsync(
            "123456",
            memberCount: 2,
            goalCount: 1);

        var id = team.GameSessionId;

        await database.CreateService()
            .StartSessionAsync(id, "host-1");

        var hub = new FakeHubContext();
        var service = database.CreateService(hub);

        Assert.True(
            await service.PauseSessionAsync(id, "host-1"));

        // The old code cannot access the session.
        Assert.Null(await service.JoinTeamAsync(team.JoinCode));

        Assert.Null(await service.GetSessionTeamsAsync(id));

        Assert.Null(await service.GetGoalsAsync(team.JoinCode));

        Assert.Null(
            await service.GetProfielWaardenAsync(team.JoinCode));

        Assert.Null(
            await service.AddTeamMemberAsync(
                team.JoinCode,
                "Late"));

        Assert.Null(
            await service.AddGoalAsync(
                team.JoinCode,
                "Late"));

        Assert.Null(
            await service.ChooseGoalsAsync(
                team.JoinCode,
                [1, 2, 3]));

        Assert.Null(
            await service.SaveProfielWaardenAsync(
                team.JoinCode,
                [1, 2, 3]));

        using var db = database.CreateContext();

        Assert.False(
            await service.DeleteTeamMemberAsync(
                db.TeamMembers.First().Id,
                team.JoinCode));

        Assert.Null(
            await new DashboardService(db)
                .GetPlayerDashboardAsync(team.JoinCode));

        // Existing information is preserved.
        Assert.Equal(2, db.TeamMembers.Count());
        Assert.Single(db.Goals);

        Assert.NotNull(
            db.GameSessions.Single().PausedAtUtc);

        // SignalR informed the correct group.
        Assert.Equal(
            $"session:{id}",
            Assert.Single(hub.FakeClients.NotifiedGroups));

        var message = Assert.Single(
            hub.FakeClients.Proxy.Sent,
            m => m.Method == "SessionStatusChanged");

        Assert.Equal("paused", message.Args[1]);
    }

    [Fact]
    public async Task ResumeFromNewContextPreservesIdsMembersAndStartTimeAndReplacesAllCodes()
    {
        var database = new TestDatabase();

        var original = await database.SeedSessionAsync(
            "host",
            "111111",
            "222222");

        var id = original.Id;
        var service = database.CreateService();

        var member = await service.AddTeamMemberAsync(
            "111111",
            "Alice");

        var started = await service.StartSessionAsync(
            id,
            "host");

        await service.PauseSessionAsync(id, "host");

        // Simulate returning on another day.
        var nextDay = database.CreateService();

        var saved = Assert.Single(
            await nextDay.GetPausedSessionsAsync("host"));

        Assert.Equal(id, saved.Id);
        Assert.Equal(2, saved.TeamNames.Count);

        Assert.True(
            await nextDay.ResumeSessionAsync(id, "host"));

        Assert.Empty(
            await nextDay.GetPausedSessionsAsync("host"));

        // Previous codes must no longer work.
        Assert.Null(await nextDay.JoinTeamAsync("111111"));
        Assert.Null(await nextDay.JoinTeamAsync("222222"));

        using var db = database.CreateContext();

        var session = db.GameSessions
            .Include(s => s.Teams)
            .Single();

        Assert.Equal(
            started!.StartedAtUtc,
            session.StartedAtUtc);

        Assert.Equal("host", session.CreatorId);
        Assert.Equal(1, session.ResumeCount);
        Assert.Null(session.PausedAtUtc);

        Assert.Equal(
            2,
            session.Teams
                .Select(t => t.JoinCode)
                .Distinct()
                .Count());

        foreach (var team in session.Teams)
        {
            var previous = original.Teams
                .Single(t => t.Id == team.Id);

            Assert.Equal(previous.Name, team.Name);

            Assert.Equal(
                previous.ProfileNumber,
                team.ProfileNumber);

            Assert.Matches(
                "^[0-9]{6}$",
                team.JoinCode);

            Assert.Equal(
                team.Id,
                (await nextDay.JoinTeamAsync(team.JoinCode))!.Id);
        }

        Assert.Equal(
            member!.Id,
            Assert.Single(db.TeamMembers).Id);

        // Cannot resume an already running session.
        await Assert.ThrowsAsync<SessionConflictException>(
            () => nextDay.ResumeSessionAsync(id, "host"));

        // A second pause uses the new SignalR group.
        var hub = new FakeHubContext();

        Assert.True(
            await database.CreateService(hub)
                .PauseSessionAsync(id, "host"));

        Assert.Equal(
            $"session:{id}:1",
            Assert.Single(hub.FakeClients.NotifiedGroups));
    }

    [Fact]
    public async Task OnlyTheOwnerCanPauseListOrResumeAndOtherSessionsStayOpen()
    {
        var database = new TestDatabase();

        var session = await database.SeedSessionAsync(
            "host",
            "111111");

        await database.SeedSessionAsync(
            "host",
            "222222");

        var service = database.CreateService();

        await service.StartSessionAsync(
            session.Id,
            "host");

        // Another host cannot pause this session.
        Assert.False(
            await service.PauseSessionAsync(
                session.Id,
                "other"));

        Assert.NotNull(
            await service.JoinTeamAsync("111111"));

        Assert.True(
            await service.PauseSessionAsync(
                session.Id,
                "host"));

        // Another host cannot see or resume it.
        Assert.Empty(
            await service.GetPausedSessionsAsync("other"));

        Assert.False(
            await service.ResumeSessionAsync(
                session.Id,
                "other"));

        Assert.Single(
            await service.GetPausedSessionsAsync("host"));

        // The other session is unaffected.
        Assert.NotNull(
            await service.JoinTeamAsync("222222"));

        // A paused session can still be stopped.
        Assert.True(
            await service.StopSessionAsync(
                session.Id,
                "host"));

        Assert.False(
            await service.ResumeSessionAsync(
                session.Id,
                "host"));

        Assert.NotNull(
            await service.JoinTeamAsync("222222"));
    }

    [Fact]
    public async Task RejectInvalidTransitionsWithoutSendingEvents()
    {
        var database = new TestDatabase();

        var session = await database.SeedSessionAsync(
            "host",
            "111111");

        var hub = new FakeHubContext();
        var service = database.CreateService(hub);

        // A waiting session cannot be paused or resumed.
        await Assert.ThrowsAsync<SessionConflictException>(
            () => service.PauseSessionAsync(
                session.Id,
                "host"));

        await Assert.ThrowsAsync<SessionConflictException>(
            () => service.ResumeSessionAsync(
                session.Id,
                "host"));

        using (var db = database.CreateContext())
        {
            var finished = db.GameSessions.Single();

            finished.StartedAtUtc = DateTime.UtcNow.AddDays(-1);
            finished.FinishedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync();
        }

        var other = database.CreateService(hub);

        // A finished session cannot be paused or resumed.
        await Assert.ThrowsAsync<SessionConflictException>(
            () => other.PauseSessionAsync(
                session.Id,
                "host"));

        await Assert.ThrowsAsync<SessionConflictException>(
            () => other.ResumeSessionAsync(
                session.Id,
                "host"));

        Assert.Empty(hub.FakeClients.Proxy.Sent);
    }

    [Fact]
    public async Task ASecondHostTabCannotOverwriteAnAlreadyResumedSession()
    {
        var database = new TestDatabase();

        var session = await database.SeedSessionAsync(
            "host",
            "111111");

        var firstTab = database.CreateService();

        await firstTab.StartSessionAsync(
            session.Id,
            "host");

        await firstTab.PauseSessionAsync(
            session.Id,
            "host");

        // The second tab retrieves the paused session.
        using var stale = database.CreateContext();

        var previous = await stale.GameSessions.SingleAsync();

        // The first tab resumes it.
        Assert.True(
            await firstTab.ResumeSessionAsync(
                session.Id,
                "host"));

        // The second tab still has outdated information.
        previous.PausedAtUtc = null;
        previous.ResumeCount++;

        // Entity Framework should reject the outdated update.
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => stale.SaveChangesAsync());

        using var check = database.CreateContext();

        Assert.Equal(
            1,
            (await check.GameSessions.SingleAsync()).ResumeCount);
    }
}