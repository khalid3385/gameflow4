
using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.Models;

namespace RestaurantSim.Services;

public sealed class TeamKpiObjectiveService
{
    private readonly ApplicationDbContext _context;
    private readonly RestaurantProfileService _profileService;

    public TeamKpiObjectiveService(
        ApplicationDbContext context,
        RestaurantProfileService profileService)
    {
        _context = context;
        _profileService = profileService;
    }

    public async Task<TeamKpiObjectiveResult?> SaveAsync(
        string joinCode,
        IReadOnlyCollection<int> gekozenDoelen,
        CancellationToken cancellationToken = default)
    {
        var team = await _context.Teams
            .Include(t => t.KpiObjectives)
            .FirstOrDefaultAsync(
                t => t.JoinCode == joinCode.Trim(),
                cancellationToken);

        if (team is null)
        {
            return null;
        }

        // Bereken eerst het profiel en valideer de drie keuzes.
        // Bij een ongeldige keuze worden bestaande keuzes niet gewijzigd.
        var profielResultaat = _profileService.Bereken(
            team.ProfileNumber,
            gekozenDoelen);

        // Verwijder de bestaande KPI-keuzes.
        _context.TeamKpiObjectives.RemoveRange(team.KpiObjectives);

        // Voeg de drie nieuwe keuzes toe.
        foreach (var index in profielResultaat.GekozenDoelen)
        {
            team.KpiObjectives.Add(new TeamKpiObjective
            {
                TeamId = team.Id,
                ObjectiveIndex = index
            });
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MaakResultaat(team, profielResultaat);
    }

    public async Task<TeamKpiObjectiveResult?> GetAsync(
        string joinCode,
        CancellationToken cancellationToken = default)
    {
        var team = await _context.Teams
            .AsNoTracking()
            .Include(t => t.KpiObjectives)
            .FirstOrDefaultAsync(
                t => t.JoinCode == joinCode.Trim(),
                cancellationToken);

        if (team is null)
        {
            return null;
        }

        if (team.KpiObjectives.Count != 3)
        {
            return null;
        }

        var gekozenDoelen = team.KpiObjectives
            .Select(objective => objective.ObjectiveIndex)
            .ToArray();

        var profielResultaat = _profileService.Bereken(
            team.ProfileNumber,
            gekozenDoelen);

        return MaakResultaat(team, profielResultaat);
    }

    private static TeamKpiObjectiveResult MaakResultaat(
        Team team,
        ProfielResultaat profiel)
    {
        var gekozenDoelen = profiel.GekozenDoelen.ToHashSet();

        var doelstellingen = profiel.Doelstellingen
            .Select((naam, index) => new TeamKpiObjectiveItem(
                index,
                naam,
                profiel.Gewichten[index],
                gekozenDoelen.Contains(index)))
            .ToList();

        return new TeamKpiObjectiveResult(
            team.Id,
            team.Name,
            profiel.ProfielNaam,
            doelstellingen);
    }
}

public sealed record TeamKpiObjectiveResult(
    int TeamId,
    string TeamNaam,
    string ProfielNaam,
    IReadOnlyList<TeamKpiObjectiveItem> Doelstellingen);

public sealed record TeamKpiObjectiveItem(
    int Index,
    string Naam,
    int Gewicht,
    bool Gekozen);
