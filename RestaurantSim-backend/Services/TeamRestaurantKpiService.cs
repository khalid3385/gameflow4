using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.Models;

namespace RestaurantSim.Services;

public sealed class TeamRestaurantKpiService
{
    private readonly ApplicationDbContext _context;
    private readonly RestaurantProfileService _profileService;
    private readonly RestaurantKpiCalculationService _calculationService;

    public TeamRestaurantKpiService(
        ApplicationDbContext context,
        RestaurantProfileService profileService,
        RestaurantKpiCalculationService calculationService)
    {
        _context = context;
        _profileService = profileService;
        _calculationService = calculationService;
    }

    public async Task<TeamRestaurantKpiResult?> BerekenAsync(
        string joinCode,
        RestaurantKpiInput input,
        CancellationToken cancellationToken = default)
    {
        // Zoek het team en haal de opgeslagen KPI-keuzes op.
        var team = await _context.Teams
            .AsNoTracking()
            .Include(t => t.KpiObjectives)
            .FirstOrDefaultAsync(
                t => t.JoinCode == joinCode.Trim(),
                cancellationToken);

        // Het team bestaat niet.
        if (team is null)
        {
            return null;
        }

        // Een team moet precies drie KPI-doelstellingen gekozen hebben.
        if (team.KpiObjectives.Count != 3)
        {
            throw new InvalidOperationException(
                "Het team moet eerst precies drie KPI-doelstellingen kiezen."
            );
        }

        // Haal de drie gekozen doelstellingen op.
        var gekozenDoelen = team.KpiObjectives
            .Select(objective => objective.ObjectiveIndex)
            .ToArray();

        // Bereken de aangepaste profielgewichten.
        var profielResultaat = _profileService.Bereken(
            team.ProfileNumber,
            gekozenDoelen
        );

        // Bereken de prestaties met de aangepaste gewichten.
        var kpiResultaat = _calculationService.Bereken(
            team.ProfileNumber,
            profielResultaat.Gewichten,
            input
        );

        return new TeamRestaurantKpiResult(
            team.Id,
            team.Name,
            kpiResultaat
        );
    }
}

public sealed record TeamRestaurantKpiResult(
    int TeamId,
    string TeamNaam,
    RestaurantKpiResult Berekening
);
