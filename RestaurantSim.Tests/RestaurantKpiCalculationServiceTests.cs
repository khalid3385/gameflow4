
using RestaurantSim.Models;
using RestaurantSim.Services;

namespace RestaurantSim.Tests;

public class RestaurantKpiCalculationServiceTests
{
    private readonly RestaurantKpiThresholdService _thresholdService = new();

    private RestaurantKpiCalculationService CreateService()
    {
        return new RestaurantKpiCalculationService(_thresholdService);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Bereken_AllePrestatiesMaximaal_Geeft100Punten(int profielnummer)
    {
        // Arrange
        var drempels = _thresholdService.GetDrempels(profielnummer);
        var service = CreateService();

        var servicesnelheid = profielnummer == 8
            ? 100m
            : drempels.ServicesnelheidGoed;

        var input = new RestaurantKpiInput(
            drempels.WinstmargeDoel,
            servicesnelheid,
            100m,
            100m,
            drempels.HygieneDoel,
            drempels.NauwkeurigheidDoel,
            drempels.IdealeCapaciteitsbenutting,
            100m,
            100m,
            drempels.VoedselverspillingDoel
        );

        var gewichten = Enumerable.Repeat(10, 10).ToArray();

        // Act
        var resultaat = service.Bereken(profielnummer, gewichten, input);

        // Assert
        Assert.Equal(100m, resultaat.TotaalPunten);
        Assert.Equal(10, resultaat.Doelstellingen.Count);

        Assert.All(resultaat.Doelstellingen, doelstelling =>
        {
            Assert.Equal(1m, doelstelling.ScoreFactor);
            Assert.Equal(10, doelstelling.Gewicht);
            Assert.Equal(10m, doelstelling.BehaaldePunten);
        });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Bereken_AllePrestatiesMinimaal_GeeftNulPunten(int profielnummer)
    {
        // Arrange
        var drempels = _thresholdService.GetDrempels(profielnummer);
        var service = CreateService();

        var servicesnelheid = profielnummer == 8
            ? 0m
            : drempels.ServicesnelheidSlecht;

        var input = new RestaurantKpiInput(
            0m,
            servicesnelheid,
            0m,
            0m,
            drempels.HygieneOndergrens,
            drempels.NauwkeurigheidOndergrens,
            0m,
            0m,
            0m,
            100m
        );

        var gewichten = Enumerable.Repeat(10, 10).ToArray();

        // Act
        var resultaat = service.Bereken(profielnummer, gewichten, input);

        // Assert
        Assert.Equal(0m, resultaat.TotaalPunten);

        Assert.All(resultaat.Doelstellingen, doelstelling =>
        {
            Assert.Equal(0m, doelstelling.ScoreFactor);
            Assert.Equal(0m, doelstelling.BehaaldePunten);
        });
    }

    [Theory]
    [InlineData(90, 0.9)]
    [InlineData(60, 0.6)]
    [InlineData(100, 1.0)]
    [InlineData(0, 0.0)]
    public void Bereken_CateringServicesnelheid_GebruiktPercentage(
        decimal percentage,
        decimal verwachteFactor)
    {
        // Arrange
        var drempels = _thresholdService.GetDrempels(8);
        var service = CreateService();

        var input = new RestaurantKpiInput(
            0m,
            percentage,
            0m,
            0m,
            drempels.HygieneOndergrens,
            drempels.NauwkeurigheidOndergrens,
            0m,
            0m,
            0m,
            100m
        );

        var gewichten = Enumerable.Repeat(10, 10).ToArray();

        // Act
        var resultaat = service.Bereken(8, gewichten, input);

        // Assert
        var servicesnelheid = resultaat.Doelstellingen[1];

        Assert.Equal(verwachteFactor, servicesnelheid.ScoreFactor);
    }

    [Fact]
    public void Bereken_OngeldigAantalGewichten_GooitArgumentException()
    {
        // Arrange
        var service = CreateService();
        var input = MaakMinimaleInput();

        // Act + Assert
        Assert.Throws<ArgumentException>(() =>
            service.Bereken(1, [10, 10, 10], input));
    }

    [Fact]
    public void Bereken_GewichtenTellenNietOpTot100_GooitArgumentException()
    {
        // Arrange
        var service = CreateService();
        var input = MaakMinimaleInput();
        var gewichten = Enumerable.Repeat(9, 10).ToArray();

        // Act + Assert
        Assert.Throws<ArgumentException>(() =>
            service.Bereken(1, gewichten, input));
    }

    [Fact]
    public void Bereken_NegatiefGewicht_GooitArgumentException()
    {
        // Arrange
        var service = CreateService();
        var input = MaakMinimaleInput();

        var gewichten = new[]
        {
            -1, 12, 12, 12, 12, 12, 12, 12, 12, 13
        };

        // Act + Assert
        Assert.Throws<ArgumentException>(() =>
            service.Bereken(1, gewichten, input));
    }

    private RestaurantKpiInput MaakMinimaleInput()
    {
        return new RestaurantKpiInput(
            0m, 12m, 0m, 0m,
            70m, 80m, 0m, 0m,
            0m, 100m
        );
    }
}
