using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.DTO;

namespace RestaurantSim.Hubs;

public sealed class SessionMembersHub(
    ApplicationDbContext db) : Hub
{
    internal static string SessionGroup(int id)
        => $"session:{id}";

    public async Task<string?> WatchSession(
        int sessionId,
        string joinCode)
    {
        var ct = Context.ConnectionAborted;

        var team = db.Teams.Where(t =>
            t.GameSessionId == sessionId &&
            t.JoinCode == joinCode);

        // Verify that the player belongs to this session.
        if (!await team.AnyAsync(ct))
        {
            return null;
        }

        // Add this connection to its session group.
        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            SessionGroup(sessionId),
            ct);

        // Return the current status immediately.
        return await team
            .Select(t =>
                t.GameSession.StartedAtUtc == null
                    ? "waiting"
                    : "running")
            .SingleOrDefaultAsync(ct);
    }

    [Authorize]
    public async Task<CreateSessionResponse?> GetSession(
        int sessionId)
    {
        var creatorId = Context.User?
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (creatorId is null)
        {
            return null;
        }

        var session = await db.GameSessions
            .AsNoTracking()
            .Include(session => session.Teams)
            .ThenInclude(team => team.Members)
            .SingleOrDefaultAsync(
                session =>
                    session.Id == sessionId &&
                    session.CreatorId == creatorId,
                Context.ConnectionAborted);

        if (session is null)
        {
            return null;
        }

        return new CreateSessionResponse(
            session.Id,
            session.CreatedAtUtc,
            session.StartedAtUtc,
            session.Teams
                .OrderBy(team => team.Id)
                .Select(team =>
                    new CreatedTeamResponse(
                        team.Id,
                        team.Name,
                        team.JoinCode,
                        team.ProfileNumber,
                        team.Members
                            .OrderBy(member => member.Id)
                            .Select(member => member.Name)
                            .ToList()))
                .ToList());
    }
}