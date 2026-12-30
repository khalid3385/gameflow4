using RestaurantSim.Models;

namespace RestaurantSim.Tests;

public class StopSessionTests
{
    [Fact]
    public async Task StartOnlyBroadcastsToTheStartedSession()
    {
        var database = new TestDatabase();

        var session = await database.SeedSessionAsync(
            "host", "111111");

        var hub = new FakeHubContext();
        var service = database.CreateService(hub);

        Assert.Null(await service.StartSessionAsync(
            session.Id, "wrong-host"));

        Assert.Empty(hub.FakeClients.Proxy.Sent);

        await service.StartSessionAsync(
            session.Id, "host");

        Assert.Equal(
            $"session:{session.Id}",
            Assert.Single(hub.FakeClients.NotifiedGroups));

        var message = Assert.Single(
            hub.FakeClients.Proxy.Sent,
            m => m.Method == "SessionStatusChanged");

        Assert.Equal(session.Id, message.Args[0]);
        Assert.Equal("running", message.Args[1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HostCanStopWaitingOrStartedSession(
        bool started)
    {
        var database = new TestDatabase();

        var session = await database.SeedSessionAsync(
            "host", "111111", "222222");

        var other = await database.SeedTeamAsync(
            "333333", 1, 1, creatorId: "host");

        var hub = new FakeHubContext();
        var service = database.CreateService(hub);

        if (started)
        {
            await database.CreateService()
                .StartSessionAsync(session.Id, "host");
        }

        Assert.True(await service.StopSessionAsync(
            session.Id, "host"));

        Assert.Null(await service.JoinTeamAsync("111111"));
        Assert.Null(await service.JoinTeamAsync("222222"));
        Assert.NotNull(await service.JoinTeamAsync("333333"));

        Assert.False(await service.StopSessionAsync(
            session.Id, "host"));

        using var db = database.CreateContext();

        Assert.Equal(
            other.GameSessionId,
            Assert.Single(db.GameSessions).Id);

        Assert.Equal(
            other.Id,
            Assert.Single(db.Teams).Id);

        Assert.Equal(
            other.Id,
            Assert.Single(db.TeamMembers).TeamId);

        Assert.Equal(
            other.Id,
            Assert.Single(db.Goals).TeamId);

        Assert.Equal(
            "host",
            Assert.Single(hub.FakeClients.NotifiedUserIds));

        Assert.Equal(
            $"session:{session.Id}",
            Assert.Single(hub.FakeClients.NotifiedGroups));

        var update = Assert.Single(
            hub.FakeClients.Proxy.Sent,
            m => m.Method == "SessionStatusChanged");

        Assert.Equal(session.Id, update.Args[0]);
        Assert.Equal("stopped", update.Args[1]);

        var notification = Assert.Single(
            hub.FakeClients.Proxy.Sent,
            m => m.Method == "SessionMembersChanged");

        Assert.Equal(
            session.Id,
            Assert.Single(notification.Args));
    }

    [Fact]
    public async Task OtherHostCannotStopSession()
    {
        var database = new TestDatabase();

        var team = await database.SeedTeamAsync(
            "123456", 2, 1);

        var hub = new FakeHubContext();
        var service = database.CreateService(hub);

        Assert.False(await service.StopSessionAsync(
            team.GameSessionId, "host-2"));

        Assert.Empty(hub.FakeClients.Proxy.Sent);

        using var db = database.CreateContext();

        Assert.Single(db.GameSessions);
        Assert.Single(db.Teams);
        Assert.Equal(2, db.TeamMembers.Count());
        Assert.Single(db.Goals);
    }

    [Fact]
    public async Task StopRemovesAllGameDataEvenWhenHostNotificationFails()
    {
        var database = new TestDatabase();

        var team = await database.SeedTeamAsync(
            "123456", 2, 3);

        var id = team.GameSessionId;

        using (var db = database.CreateContext())
        {
            var gameEvent = new Event
            {
                GameSessionId = id
            };

            db.Events.Add(gameEvent);

            var round = new Ronde
            {
                GameSessionId = id,
                EventId = gameEvent.Id
            };

            db.Rondes.Add(round);

            db.SessionParticipants.Add(
                new SessionParticipant
                {
                    GameSessionId = id,
                    TeamId = team.Id
                });

            db.Beslissingen.Add(new Beslissing
            {
                TeamId = team.Id,
                RondeId = round.Id
            });

            db.Feedbacks.Add(new Feedback
            {
                TeamId = team.Id,
                RondeId = round.Id
            });

            db.KPIs.Add(new KPI
            {
                TeamId = team.Id,
                RondeId = round.Id
            });

            await db.SaveChangesAsync();
        }

        var hub = new FakeHubContext();
        hub.FakeClients.Proxy.ThrowOnSend = true;

        var service = database.CreateService(hub);

        Assert.True(await service.StopSessionAsync(
            id, "host-1"));

        using var check = database.CreateContext();

        Assert.Empty(check.GameSessions);
        Assert.Empty(check.Teams);
        Assert.Empty(check.TeamMembers);
        Assert.Empty(check.Goals);
        Assert.Empty(check.SessionParticipants);
        Assert.Empty(check.Events);
        Assert.Empty(check.Rondes);
        Assert.Empty(check.Beslissingen);
        Assert.Empty(check.Feedbacks);
        Assert.Empty(check.KPIs);
    }
}