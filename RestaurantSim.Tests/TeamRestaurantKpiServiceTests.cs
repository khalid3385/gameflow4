using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.Models;
using RestaurantSim.Services;
using Xunit;

namespace RestaurantSim.Tests;

public class TeamRestaurantKpiServiceTests
{
    [Fact]
    public async Task BerekenAsync_GebruiktOpgeslagenTeamDoelen()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);

        var team = new Team
        {
            Name = "Testteam",
            JoinCode = "TEST123",
            ProfileNumber = 1,
            KpiObjectives =
            [
                new TeamKpiObjective { ObjectiveIndex = 0 },
                new TeamKpiObjective { ObjectiveIndex = 1 },
                new TeamKpiObjective { ObjectiveIndex = 2 }
            ]
        };

        context.Teams.Add(team);
        await context.SaveChangesAsync();

        var profileService = new RestaurantProfileService();
        var thresholdService = new RestaurantKpiThresholdService();
        var calculationService =
            new RestaurantKpiCalculationService(thresholdService);

        var service = new TeamRestaurantKpiService(
            context,
            profileService,
            calculationService
        );

        var input = new RestaurantKpiInput(
            15m,  // Winstmarge
            3m,   // Servicesnelheid
            100m, // Klanttevredenheid
            100m, // Voedselkwaliteit
            95m,  // Hygiëne
            98m,  // Ordernauwkeurigheid
            85m,  // Capaciteitsbenutting
            100m, // Personeelstevredenheid
            100m, // Reputatie
            15m   // Voedselverspilling
        );

        // Act
        var resultaat = await service.BerekenAsync(
            "TEST123",
            input
        );

        // Assert
        Assert.NotNull(resultaat);
        Assert.Equal("Testteam", resultaat.TeamNaam);
        Assert.Equal("Fast Food", resultaat.Berekening.ProfielNaam);
        Assert.Equal(100m, resultaat.Berekening.TotaalPunten);
        Assert.Equal(10, resultaat.Berekening.Doelstellingen.Count);
    }
    [Fact]
public async Task BerekenAsync_GeeftFoutAlsTeamGeenDrieDoelenHeeft()
{
    // Arrange
    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

    await using var context = new ApplicationDbContext(options);

    var team = new Team
    {
        Name = "Testteam",
        JoinCode = "TEST123",
        ProfileNumber = 1,
        KpiObjectives = []
    };

    context.Teams.Add(team);
    await context.SaveChangesAsync();

    var profileService = new RestaurantProfileService();
    var thresholdService = new RestaurantKpiThresholdService();
    var calculationService =
        new RestaurantKpiCalculationService(thresholdService);

    var service = new TeamRestaurantKpiService(
        context,
        profileService,
        calculationService
    );

    var input = new RestaurantKpiInput(
        15m,
        3m,
        100m,
        100m,
        95m,
        98m,
        85m,
        100m,
        100m,
        15m
    );

    // Act & Assert
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
        () => service.BerekenAsync("TEST123", input)
    );

    Assert.Equal(
        "Het team moet eerst precies drie KPI-doelstellingen kiezen.",
        exception.Message
    );
}
[Fact]
public async Task BerekenAsync_GeeftNullAlsTeamNietBestaat()
{
    // Arrange
    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

    await using var context = new ApplicationDbContext(options);

    var profileService = new RestaurantProfileService();
    var thresholdService = new RestaurantKpiThresholdService();
    var calculationService =
        new RestaurantKpiCalculationService(thresholdService);

    var service = new TeamRestaurantKpiService(
        context,
        profileService,
        calculationService
    );

    var input = new RestaurantKpiInput(
        15m, 3m, 100m, 100m, 95m,
        98m, 85m, 100m, 100m, 15m
    );

    // Act
    var resultaat = await service.BerekenAsync(
        "BESTAATNIET",
        input
    );

    // Assert
    Assert.Null(resultaat);
}
}