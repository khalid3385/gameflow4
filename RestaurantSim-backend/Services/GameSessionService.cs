using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.Models;
using RestaurantSim.DTO;
using Microsoft.AspNetCore.SignalR;
using RestaurantSim.Hubs;

namespace RestaurantSim.Services;

public sealed class SessionConflictException(string message)
    : InvalidOperationException(message)
{
}

public class GameSessionService
{
    private const int MaxGoals = 6;
    private const int GoalsToChoose = 3;

    private readonly ApplicationDbContext _db;
    private readonly IHubContext<SessionMembersHub> _hub;
    private readonly ILogger<GameSessionService> _logger;

    public GameSessionService(
        ApplicationDbContext db,
        IHubContext<SessionMembersHub> hub,
        ILogger<GameSessionService> logger)
    {
        _db = db;
        _hub = hub;
        _logger = logger;
    }

    private async Task NotifyHostAsync(GameSession session)
    {
        try
        {
            await _hub.Clients.User(session.CreatorId)
                .SendAsync("SessionMembersChanged", session.Id);
        }
        catch (Exception exception)
        {
            // The database change has already succeeded.
            _logger.LogWarning(exception,
                "Could not notify the host for session {SessionId}",
                session.Id);
        }
    }

    private async Task NotifyStatusAsync(
    GameSession session,
    string status)
    {
        try
        {
            await _hub.Clients
                .Group(SessionMembersHub.SessionGroup(
                    session.Id,
                    session.ResumeCount))
                .SendAsync(
                    "SessionStatusChanged",
                    session.Id,
                    status);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Could not notify players in session {SessionId}",
                session.Id);
        }

        // Refresh other connected host tabs.
        await NotifyHostAsync(session);
    }

    public async Task<GameSession> CreateAsync(
        string creatorId,
        CreateSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Teams is null || request.Teams.Count == 0)
        {
            throw new ArgumentException(
                "At least one team is required.");
        }

        if (request.Teams.Count > 8)
        {
            throw new ArgumentException(
                "A session can have at most 8 teams.");
        }

        var preparedTeams = new List<PreparedTeam>();

        foreach (var requestedTeam in request.Teams)
        {
            var teamName = requestedTeam.Name?.Trim();

            if (string.IsNullOrWhiteSpace(teamName))
            {
                throw new ArgumentException(
                    "Every team must have a name.");
            }

            if (teamName.Length > 50)
            {
                throw new ArgumentException(
                    "A team name must be at most 50 characters.");
            }

            if (requestedTeam.ProfileNumber < 1
                || requestedTeam.ProfileNumber > 8)
            {
                throw new ArgumentException(
                    "A profile number must be between 1 and 8.");
            }

            preparedTeams.Add(new PreparedTeam(
                teamName,
                requestedTeam.ProfileNumber));
        }

        if (preparedTeams
                .Select(team => team.ProfileNumber)
                .Distinct()
                .Count() != preparedTeams.Count)
        {
            throw new ArgumentException(
                "Every team must have a different profile number.");
        }

        const int maxAttempts = 5;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var generatedCodes = new HashSet<string>();

            string GenerateDifferentCode()
            {
                string code;

                do
                {
                    code = SessionCodeGenerator.Generate();
                }
                while (!generatedCodes.Add(code));

                return code;
            }

            var session = new GameSession
            {
                // Tijdelijk nodig zolang de oude databasekolom bestaat.
                JoinCode = GenerateDifferentCode(),

                CreatorId = creatorId,
                CreatedAtUtc = DateTime.UtcNow,

                Teams = preparedTeams.Select(preparedTeam =>
                    new Team
                    {
                        Name = preparedTeam.TeamName,
                        JoinCode = GenerateDifferentCode(),
                        ProfileNumber = preparedTeam.ProfileNumber
                    })
                    .ToList()
            };

            _db.GameSessions.Add(session);

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
                return session;
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is SqlException
                {
                    Number: 2601 or 2627
                })
            {
                // A generated join code already exists. Retry with new codes.
                _db.ChangeTracker.Clear();
            }
        }

        throw new InvalidOperationException(
            "Could not generate unique team codes.");
    }

    public async Task<Team?> JoinTeamAsync(
        string joinCode,
        CancellationToken cancellationToken = default)
    {
        return await _db.JoinableTeams
            .AsNoTracking()
            .Include(team => team.Members)
            .Include(team => team.GameSession)
            .SingleOrDefaultAsync(
                team => team.JoinCode == joinCode,
                cancellationToken);
    }

    public async Task<TeamMember?> AddTeamMemberAsync(
        string joinCode,
        string name,
        CancellationToken cancellationToken = default)
    {
        var team = await _db.JoinableTeams
            .Include(team => team.Members)
            .Include(team => team.GameSession)
            .SingleOrDefaultAsync(
                team => team.JoinCode == joinCode,
                cancellationToken);

        if (team is null)
        {
            return null;
        }

        if (team.Members.Count >= 20)
        {
            throw new ArgumentException(
                "A team can have at most 20 names.");
        }

        var cleanedName = name.Trim();

        if (string.IsNullOrWhiteSpace(cleanedName))
        {
            throw new ArgumentException(
                "A name is required.");
        }

        if (cleanedName.Length > 50)
        {
            throw new ArgumentException(
                "A name must be at most 50 characters.");
        }

        var member = new TeamMember
        {
            TeamId = team.Id,
            Name = cleanedName
        };

        _db.TeamMembers.Add(member);

        await _db.SaveChangesAsync(cancellationToken);

        await NotifyHostAsync(team.GameSession);

        return member;
    }

    public async Task<bool> DeleteTeamMemberAsync(
        int memberId,
        string joinCode,
        CancellationToken cancellationToken = default)
    {
        var member = await _db.TeamMembers
            .Include(member => member.Team)
            .ThenInclude(team => team.GameSession)
            .SingleOrDefaultAsync(
                member => member.Id == memberId
                && member.Team.JoinCode == joinCode
                && member.Team.GameSession.PausedAtUtc == null,
                cancellationToken);

        if (member is null)
        {
            return false;
        }

        var session = member.Team.GameSession;

        _db.TeamMembers.Remove(member);

        await _db.SaveChangesAsync(cancellationToken);

        await NotifyHostAsync(session);

        return true;
    }

    public async Task<List<Team>?> GetSessionTeamsAsync(
        int sessionId,
        CancellationToken cancellationToken = default)
    {
        var sessionExists = await _db.GameSessions
            .AsNoTracking()
            .AnyAsync(
                session =>
                    session.Id == sessionId &&
                    session.PausedAtUtc == null,
                cancellationToken);

        if (!sessionExists)
        {
            return null;
        }

        return await _db.JoinableTeams
            .AsNoTracking()
            .Include(team => team.Members)
            .Where(team => team.GameSessionId == sessionId)
            .OrderBy(team => team.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<GameSession?> StartSessionAsync(
        int sessionId,
        string creatorId,
        CancellationToken cancellationToken = default)
    {
        var session = await _db.GameSessions
            .SingleOrDefaultAsync(
                session => session.Id == sessionId
                    && session.CreatorId == creatorId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.StartedAtUtc is not null)
        {
            throw new ArgumentException(
                "The session has already been started.");
        }

        session.StartedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await NotifyStatusAsync(session, "running");

        return session;
    }

    public async Task<bool> PauseSessionAsync(
    int sessionId,
    string creatorId,
    CancellationToken ct = default)
    {
        var session = await _db.GameSessions
            .SingleOrDefaultAsync(
                s => s.Id == sessionId
                    && s.CreatorId == creatorId,
                ct);

        if (session is null)
        {
            return false;
        }

        if (session.StartedAtUtc is null ||
            session.FinishedAtUtc is not null ||
            session.PausedAtUtc is not null)
        {
            throw new SessionConflictException(
                "Only a running session can be paused.");
        }

        // TODO: Save gameplay progress.

        session.PausedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        await NotifyStatusAsync(session, "paused");

        return true;
    }

    public Task<List<PausedSessionResponse>> GetPausedSessionsAsync(
    string creatorId,
    CancellationToken ct = default)
    {
        return _db.GameSessions
            .AsNoTracking()
            .Where(s =>
                s.CreatorId == creatorId &&
                s.PausedAtUtc != null &&
                s.StartedAtUtc != null &&
                s.FinishedAtUtc == null)
            .OrderByDescending(s => s.PausedAtUtc)
            .Select(s => new PausedSessionResponse(
                s.Id,
                s.PausedAtUtc!.Value,
                s.Teams
                    .OrderBy(t => t.Id)
                    .Select(t => t.Name)
                    .ToList()))
            .ToListAsync(ct);
    }

    public async Task<bool> ResumeSessionAsync(
    int sessionId,
    string creatorId,
    CancellationToken ct = default)
    {
        var session = await _db.GameSessions
            .Include(s => s.Teams)
            .SingleOrDefaultAsync(
                s => s.Id == sessionId
                    && s.CreatorId == creatorId,
                ct);

        if (session is null)
        {
            return false;
        }

        // Only paused sessions can be resumed.
        if (session.PausedAtUtc is null ||
            session.StartedAtUtc is null ||
            session.FinishedAtUtc is not null)
        {
            throw new SessionConflictException(
                "Only a paused session can be resumed.");
        }

        // Prevent any of the previous team codes
        // from being issued again during this resume.
        var excluded = session.Teams
            .Select(t => t.JoinCode)
            .ToHashSet();

        // TODO: Restore gameplay progress.

        session.PausedAtUtc = null;
        session.ResumeCount++;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            foreach (var team in session.Teams)
            {
                string code;

                do
                {
                    code = SessionCodeGenerator.Generate();
                }
                while (!excluded.Add(code));

                team.JoinCode = code;
            }

            try
            {
                // Save all new codes and the session
                // status together.
                await _db.SaveChangesAsync(ct);

                await NotifyHostAsync(session);

                return true;
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException
                {
                    Number: 2601 or 2627
                })
            {
                // Another session owns a generated code.
                // Generate another set and try again.
            }
        }

        throw new SessionConflictException(
            "Could not issue new team codes. Try again.");
    }

    public async Task<List<Goal>?> GetGoalsAsync(
        string joinCode,
        CancellationToken cancellationToken = default)
    {
        var team = await _db.JoinableTeams
            .AsNoTracking()
            .Include(team => team.Goals)
            .SingleOrDefaultAsync(
                team => team.JoinCode == joinCode,
                cancellationToken);

        return team?.Goals
            .OrderBy(goal => goal.Id)
            .ToList();
    }

    public async Task<Goal?> AddGoalAsync(
        string joinCode,
        string description,
        CancellationToken cancellationToken = default)
    {
        var team = await _db.JoinableTeams
            .Include(team => team.Goals)
            .SingleOrDefaultAsync(
                team => team.JoinCode == joinCode,
                cancellationToken);

        if (team is null)
        {
            return null;
        }

        if (team.Goals.Any(goal => goal.IsChosen))
        {
            throw new ArgumentException(
                "The goals have already been chosen.");
        }

        if (team.Goals.Count >= MaxGoals)
        {
            throw new ArgumentException(
                "A team can have at most 6 goals.");
        }

        var cleanedDescription = description.Trim();

        if (string.IsNullOrWhiteSpace(cleanedDescription))
        {
            throw new ArgumentException(
                "A goal description is required.");
        }

        if (cleanedDescription.Length > 200)
        {
            throw new ArgumentException(
                "A goal description must be at most 200 characters.");
        }

        var goal = new Goal
        {
            TeamId = team.Id,
            Description = cleanedDescription
        };

        _db.Goals.Add(goal);

        await _db.SaveChangesAsync(cancellationToken);

        return goal;
    }

    public async Task<List<Goal>?> ChooseGoalsAsync(
        string joinCode,
        List<int> goalIds,
        CancellationToken cancellationToken = default)
    {
        var team = await _db.JoinableTeams
            .Include(team => team.Goals)
            .SingleOrDefaultAsync(
                team => team.JoinCode == joinCode,
                cancellationToken);

        if (team is null)
        {
            return null;
        }

        if (team.Goals.Any(goal => goal.IsChosen))
        {
            throw new ArgumentException(
                "The goals have already been chosen.");
        }

        if (team.Goals.Count != MaxGoals)
        {
            throw new ArgumentException(
                "A team must have 6 goals before choosing 3.");
        }

        var distinctIds = goalIds.Distinct().ToList();

        if (distinctIds.Count != GoalsToChoose)
        {
            throw new ArgumentException(
                "Choose exactly 3 different goals.");
        }

        if (distinctIds.Any(
            id => team.Goals.All(goal => goal.Id != id)))
        {
            throw new ArgumentException(
                "Every chosen goal must belong to this team.");
        }

        foreach (var goal in team.Goals)
        {
            goal.IsChosen = distinctIds.Contains(goal.Id);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return team.Goals
            .Where(goal => goal.IsChosen)
            .OrderBy(goal => goal.Id)
            .ToList();
    }

    // Bereken en sla de profielwaarden van een team op.
    public async Task<List<TeamProfielWaarde>?> SaveProfielWaardenAsync(
        string joinCode,
        int[] gekozenDoelstellingen,
        CancellationToken cancellationToken = default)
    {
        var team = await _db.JoinableTeams
            .SingleOrDefaultAsync(
                t => t.JoinCode == joinCode,
                cancellationToken);

        if (team is null)
        {
            return null;
        }

        // Voorkom dat de beginwaarden opnieuw worden ingesteld.
        var bestaatAl = await _db.TeamProfielWaarden
            .AnyAsync(
                p => p.TeamId == team.Id,
                cancellationToken);

        if (bestaatAl)
        {
            throw new ArgumentException(
                "De beginwaarden zijn al opgeslagen.");
        }

        var heeftResultaten = await _db.KPIs
            .AnyAsync(
                k => k.TeamId == team.Id,
                cancellationToken);

        if (heeftResultaten)
        {
            throw new ArgumentException(
                "Het team heeft al KPI-resultaten.");
        }

        // Bereken de waarden op basis van het toegewezen profiel.
        var berekendeWaarden = ProfielService.Bereken(
            team.ProfileNumber,
            gekozenDoelstellingen);

        var gekozenNamen = gekozenDoelstellingen
            .Select(ProfielService.GetDoelstelling)
            .ToHashSet();

        // Maak de records voor de database.
        var profielWaarden = berekendeWaarden.Select(item =>
            new TeamProfielWaarde
            {
                TeamId = team.Id,
                KpiNaam = item.Key,
                Beginwaarde = item.Value,
                IsGekozen = gekozenNamen.Contains(item.Key)
            }).ToList();

        _db.TeamProfielWaarden.AddRange(profielWaarden);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException
            {
                Number: 2601 or 2627
            })
        {
            throw new ArgumentException(
                "De beginwaarden zijn al opgeslagen.");
        }

        return profielWaarden;
    }

    // Haal de opgeslagen profielwaarden van een team op.
    public async Task<List<TeamProfielWaarde>?> GetProfielWaardenAsync(
        string joinCode,
        CancellationToken cancellationToken = default)
    {
        var team = await _db.JoinableTeams
            .AsNoTracking()
            .SingleOrDefaultAsync(
                t => t.JoinCode == joinCode,
                cancellationToken);

        if (team is null)
        {
            return null;
        }

        return await _db.TeamProfielWaarden
            .AsNoTracking()
            .Where(p => p.TeamId == team.Id)
            .ToListAsync(cancellationToken);
    }

    private sealed record PreparedTeam(
        string TeamName,
        int ProfileNumber);

    public async Task<bool> StopSessionAsync(
    int sessionId,
    string creatorId,
    CancellationToken cancellationToken = default)
    {
        var session = await _db.GameSessions
            .SingleOrDefaultAsync(
                s => s.Id == sessionId
                    && s.CreatorId == creatorId,
                cancellationToken);

        if (session is null)
        {
            return false;
        }

        var teams = _db.JoinableTeams
            .Where(t => t.GameSessionId == sessionId);

        await teams
            .Include(t => t.Members)
            .LoadAsync(cancellationToken);

        var teamIds = teams.Select(t => t.Id);

        // Load cascade relationships.
        await _db.Goals
            .Where(g => teamIds.Contains(g.TeamId))
            .LoadAsync(cancellationToken);

        await _db.SessionParticipants
            .Where(p => p.GameSessionId == sessionId)
            .LoadAsync(cancellationToken);

        await _db.Rondes
            .Where(r => r.GameSessionId == sessionId)
            .LoadAsync(cancellationToken);

        await _db.Events
            .Where(e => e.GameSessionId == sessionId)
            .LoadAsync(cancellationToken);

        // Remove restricted relationships.
        _db.Beslissingen.RemoveRange(
            await _db.Beslissingen
                .Where(b => teamIds.Contains(b.TeamId))
                .ToListAsync(cancellationToken));

        _db.Feedbacks.RemoveRange(
            await _db.Feedbacks
                .Where(f => teamIds.Contains(f.TeamId))
                .ToListAsync(cancellationToken));

        _db.KPIs.RemoveRange(
            await _db.KPIs
                .Where(k => teamIds.Contains(k.TeamId))
                .ToListAsync(cancellationToken));

        _db.GameSessions.Remove(session);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (await _db.GameSessions.AnyAsync(
                s => s.Id == sessionId,
                cancellationToken))
            {
                throw;
            }

            return false;
        }

        // Immediately notify all connected players.
        await NotifyStatusAsync(session, "stopped");

        return true;
    }
}