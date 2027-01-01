using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.DTO;

namespace RestaurantSim.Services;

public class DashboardService
{
    private readonly ApplicationDbContext _db;

    public DashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Dashboard voor de host.
    public async Task<DashboardResponseDto?> GetHostDashboardAsync(
        int gameSessionId,
        string userId)
    {
        var sessionExists = await _db.GameSessions.AnyAsync(
            s => s.Id == gameSessionId
            && s.CreatorId == userId
            && s.PausedAtUtc == null);

        if (!sessionExists)
            return null;

        return await GetDashboardAsync(gameSessionId);
    }

    // Dashboard voor een speler.
    public async Task<DashboardResponseDto?> GetPlayerDashboardAsync(
        string joinCode,
        bool finalResults = false)
    {
        var team = await _db.JoinableTeams
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.JoinCode == joinCode);

        if (team is null)
            return null;

        return await GetDashboardAsync(
            team.GameSessionId,
            team.Id,
            finalResults);
    }

    // Gedeelde databasequeries voor de dashboards.
    private async Task<DashboardResponseDto> GetDashboardAsync(
        int gameSessionId,
        int? teamId = null,
        bool finalResults = false)
    {


        // Controleer of de sessie definitief is afgerond.
        var sessionFinished = await _db.GameSessions.AnyAsync(
            s => s.Id == gameSessionId
              && s.StartedAtUtc != null
              && s.FinishedAtUtc != null
        );

        // Haal alle rondes van de sessie op.
        var rounds = await _db.Rondes
            .Where(r => r.GameSessionId == gameSessionId)
            .OrderBy(r => r.RondeNummer)
            .Select(r => new DashboardRoundDto(
                r.Id,
                r.GameSessionId,
                r.RondeNummer,
                r.RondeStatus,
                teamId == null || r.RondeStatus == "Afgerond"
                    ? r.EventId
                    : null
            ))
            .ToListAsync();

        // Controleer of alle rondes zijn afgerond.
        var competitionFinished =
    sessionFinished &&
    rounds.Count > 0 &&
    rounds.All(r => r.RondeStatus == "Afgerond");

        // Alleen de host of afgeronde eindresultaten
        // mogen alle teams vergelijken.
        var showAllTeams =
            teamId == null ||
            (finalResults && competitionFinished);

        // Haal de teams op.
        var teams = await _db.Teams
            .Where(t => t.GameSessionId == gameSessionId
                     && (showAllTeams || t.Id == teamId))
            .Select(t => new DashboardTeamDto(
                t.Id,
                t.GameSessionId,
                t.Name,
                t.ProfileNumber,
                teamId == null || t.Id == teamId
                    ? t.Strategie
                    : string.Empty,
                t.Punten
            ))
            .ToListAsync();

        var teamIds = teams.Select(t => t.Id).ToList();

        // Spelers mogen alleen afgeronde rondes bekijken.
        var visibleRounds = rounds
            .Where(r => teamId == null
                     || r.RondeStatus == "Afgerond")
            .ToList();

        var roundIds = visibleRounds
            .Select(r => r.Id)
            .ToList();

        // Privégegevens blijven beperkt tot het eigen team.
        var privateTeamIds = teams
            .Where(t => teamId == null || t.Id == teamId)
            .Select(t => t.Id)
            .ToList();

        // Haal de KPI-resultaten op.
        var kpis = await _db.KPIs
            .Where(k => teamIds.Contains(k.TeamId)
                     && roundIds.Contains(k.RondeId))
            .Select(k => new DashboardKpiDto(
                k.Id,
                k.KPI_Naam,
                k.Waarde,
                k.TeamId,
                k.RondeId
            ))
            .ToListAsync();

        // Haal de doelstellingen op.
        var goals = await _db.Goals
            .Where(g => privateTeamIds.Contains(g.TeamId))
            .Select(g => new DashboardGoalDto(
                g.Id,
                g.TeamId,
                g.Description,
                g.IsChosen
            ))
            .ToListAsync();

        // Haal de beslissingen op.
        var decisions = await _db.Beslissingen
            .Where(b => privateTeamIds.Contains(b.TeamId)
                     && roundIds.Contains(b.RondeId))
            .Select(b => new DashboardDecisionDto(
                b.Id,
                b.Aspect,
                b.Keuze,
                b.RondeId,
                b.TeamId
            ))
            .ToListAsync();

        // Bepaal welke events zichtbaar mogen zijn.
        var eventIds = visibleRounds
            .Where(r => r.EventId.HasValue)
            .Select(r => r.EventId!.Value)
            .ToList();

        // Haal de events op.
        var events = await _db.Events
            .Where(e => e.GameSessionId == gameSessionId
                     && (teamId == null || eventIds.Contains(e.Id)))
            .Select(e => new DashboardEventDto(
                e.Id,
                e.E_naam,
                e.Beschrijving,
                e.Effect,
                e.GameSessionId
            ))
            .ToListAsync();

        // Haal de feedback op.
        var feedback = await _db.Feedbacks
            .Where(f => privateTeamIds.Contains(f.TeamId)
                     && roundIds.Contains(f.RondeId))
            .Select(f => new DashboardFeedbackDto(
                f.Id,
                f.Feedback_Tekst,
                f.TeamId,
                f.RondeId
            ))
            .ToListAsync();

        // Haal de opgeslagen beginwaarden op.
        var profielWaarden = await _db.TeamProfielWaarden
            .Where(p => privateTeamIds.Contains(p.TeamId))
            .Select(p => new DashboardProfielWaardeDto(
                p.Id,
                p.TeamId,
                p.KpiNaam,
                p.Beginwaarde,
                p.IsGekozen
            ))
            .ToListAsync();

        return new DashboardResponseDto(
     gameSessionId,
     teams,
     rounds,
     kpis,
     goals,
     decisions,
     events,
     feedback,
     profielWaarden,
     competitionFinished
 );
    }
}