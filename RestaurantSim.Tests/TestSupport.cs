using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RestaurantSim.Data;
using RestaurantSim.Models;
using RestaurantSim.Services;

namespace RestaurantSim.Tests;

// Elke test maakt een eigen TestDatabase. De InMemory-database krijgt een
// unieke naam (Guid), zodat tests elkaar niet kunnen beinvloeden.
internal sealed class TestDatabase
{
    private readonly DbContextOptions<ApplicationDbContext> _options =
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    public ApplicationDbContext CreateContext() => new(_options);

    public GameSessionService CreateService(FakeHubContext? hub = null)
    {
        return new GameSessionService(
            CreateContext(),
            hub ?? new FakeHubContext(),
            NullLogger<GameSessionService>.Instance);
    }

    // Maakt een sessie met een team per opgegeven joinCode.
    public async Task<GameSession> SeedSessionAsync(
        string creatorId,
        params string[] teamJoinCodes)
    {
        using var db = CreateContext();

        var session = new GameSession
        {
            JoinCode = Guid.NewGuid().ToString("N")[..6],
            CreatorId = creatorId,
            CreatedAtUtc = DateTime.UtcNow,
            Teams = teamJoinCodes
                .Select((code, index) => new Team
                {
                    Name = $"Team {code}",
                    JoinCode = code,
                    ProfileNumber = index + 1
                })
                .ToList()
        };

        db.GameSessions.Add(session);
        await db.SaveChangesAsync();

        return session;
    }

    // Maakt een sessie met een team, plus eventueel leden en doelen.
    // De eerste chosenGoalCount doelen zijn al gekozen.
    public async Task<Team> SeedTeamAsync(
        string joinCode,
        int memberCount = 0,
        int goalCount = 0,
        int chosenGoalCount = 0,
        string creatorId = "host-1")
    {
        var session = await SeedSessionAsync(creatorId, joinCode);
        var team = session.Teams[0];

        using var db = CreateContext();

        for (var i = 1; i <= memberCount; i++)
        {
            db.TeamMembers.Add(new TeamMember
            {
                TeamId = team.Id,
                Name = $"Lid {i}"
            });
        }

        for (var i = 1; i <= goalCount; i++)
        {
            db.Goals.Add(new Goal
            {
                TeamId = team.Id,
                Description = $"Doel {i}",
                IsChosen = i <= chosenGoalCount
            });
        }

        await db.SaveChangesAsync();

        return team;
    }
}

// Nep-versie van SignalR. De service stuurt een melding naar de host;
// hier onthouden we alleen wie en wat, er gaat niets over het netwerk.
internal sealed class FakeHubContext : IHubContext<RestaurantSim.Hubs.SessionMembersHub>
{
    public FakeHubClients FakeClients { get; } = new();

    public IHubClients Clients => FakeClients;

    public IGroupManager Groups { get; } = new FakeGroupManager();
}

internal sealed class FakeHubClients : IHubClients
{
    public FakeClientProxy Proxy { get; } = new();

    public List<string> NotifiedUserIds { get; } = [];

    public IClientProxy User(string userId)
    {
        NotifiedUserIds.Add(userId);
        return Proxy;
    }

    public IClientProxy All => Proxy;
    public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy;
    public IClientProxy Client(string connectionId) => Proxy;
    public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy;
    public List<string> NotifiedGroups { get; } = [];

    public IClientProxy Group(string groupName)
    {
        NotifiedGroups.Add(groupName);

        return Proxy;
    }
    public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy;
    public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;
    public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
}

internal sealed class FakeClientProxy : IClientProxy
{
    public List<(string Method, object?[] Args)> Sent { get; } = [];

    public bool ThrowOnSend { get; set; }

    public Task SendCoreAsync(
        string method,
        object?[] args,
        CancellationToken cancellationToken = default)
    {
        if (ThrowOnSend)
        {
            throw new InvalidOperationException("Hub is niet bereikbaar.");
        }

        Sent.Add((method, args));
        return Task.CompletedTask;
    }
}

internal sealed class FakeGroupManager : IGroupManager
{
    public Task AddToGroupAsync(
        string connectionId,
        string groupName,
        CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RemoveFromGroupAsync(
        string connectionId,
        string groupName,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
