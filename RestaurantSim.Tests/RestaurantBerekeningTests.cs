using RestaurantSim.Models.restaurant;
using RestaurantSim.Services;
using Xunit;

namespace RestaurantSim.Tests;

public class RestaurantBerekeningTests
{
    [Fact]
    public void Bereken_GeeftVerwachteStatistieken()
    {
        // Arrange
        var service = new RestaurantBerekeningService();

        var restaurant = new Restaurant
        {
            Keuken = new KeukenInstellingen
            {
                ChefAantal = 2,
                ChefKwaliteit = 8,
                ApparatuurKwaliteit = 6,
                IngredientenKwaliteit = 7,
                IngredientenHoeveelheid = 500
            },
            Vloer = new VloerInstellingen
            {
                ObersAantal = 3,
                ObersKwaliteit = 9
            },
            Sales = new SalesInstellingen
            {
                Advertenties = 100,
                Events = 200,
                SalesStaffSalaris = 1000,
                GemiddeldePrijs = 25,
                KortingPercentage = 10
            },
            Hr = new HrInstellingen
            {
                Trainingsbudget = 1000,
                Personeelsvoorzieningen = 500,
                PersoneelZorg = 200
            }
        };

        // Act
        var resultaat = service.Bereken(restaurant);

        // Assert
        Assert.Equal(60f, resultaat.ChefTevredenheid);
        Assert.Equal(55f, resultaat.ObersTevredenheid);
        Assert.Equal(52f, resultaat.SalesStaffTevredenheid);
        Assert.Equal(80f, resultaat.KlantTevredenheid);
        Assert.Equal(60f, resultaat.Hygiene);
        Assert.Equal(40, resultaat.Capaciteit);
        Assert.Equal(40, resultaat.AantalKlanten);
        Assert.Equal(9500m, resultaat.SalarisKosten);
        Assert.Equal(12000m, resultaat.TotaleKosten);
        Assert.Equal(900m, resultaat.TotaleInkomsten);
    }
    [Fact]
    public void Bereken_ZonderPersoneel_RespecteertGrenswaarden()
    {
        // Arrange
        var service = new RestaurantBerekeningService();

        var restaurant = new Restaurant
        {
            Keuken = new KeukenInstellingen
            {
                ChefAantal = 0
            },
            Vloer = new VloerInstellingen
            {
                ObersAantal = 0
            },
            Hr = new HrInstellingen
            {
                Trainingsbudget = 100000
            },
            Sales = new SalesInstellingen
            {
                Advertenties = 500,
                GemiddeldePrijs = 25
            }
        };

        // Act
        var resultaat = service.Bereken(restaurant);

        // Assert
        Assert.Equal(0, resultaat.Capaciteit);
        Assert.Equal(0, resultaat.AantalKlanten);
        Assert.Equal(0m, resultaat.TotaleInkomsten);
        Assert.Equal(100f, resultaat.ChefTevredenheid);
    }
}