using RestaurantSim.Models.restaurant;

namespace RestaurantSim.Services;

public class RestaurantBerekeningService
{
    public RestaurantStatistieken Bereken(Restaurant restaurant)
    {
        var capaciteit = BerekenCapaciteit(restaurant);
        var aantalKlanten = BerekenAantalKlanten(restaurant, capaciteit);
        var salarisKosten = BerekenSalarisKosten(restaurant);

        return new RestaurantStatistieken
        {
            ChefTevredenheid = BerekenChefTevredenheid(restaurant),
            ObersTevredenheid = BerekenObersTevredenheid(restaurant),
            SalesStaffTevredenheid = BerekenSalesStaffTevredenheid(restaurant),
            KlantTevredenheid = BerekenKlantTevredenheid(restaurant),
            Hygiene = BerekenHygiene(restaurant),
            Capaciteit = capaciteit,
            AantalKlanten = aantalKlanten,
            SalarisKosten = salarisKosten,
            TotaleKosten = BerekenTotaleKosten(restaurant, salarisKosten),
            TotaleInkomsten = BerekenTotaleInkomsten(restaurant, aantalKlanten)
        };
    }

    // Tijdelijke formules

    private float BerekenChefTevredenheid(Restaurant restaurant)
    {
        return Math.Clamp(
            50f + (float)restaurant.Hr.Trainingsbudget / 100f,
            0f, 100f);
    }

    private float BerekenObersTevredenheid(Restaurant restaurant)
    {
        return Math.Clamp(
            50f + (float)restaurant.Hr.Personeelsvoorzieningen / 100f,
            0f, 100f);
    }

    private float BerekenSalesStaffTevredenheid(Restaurant restaurant)
    {
        return Math.Clamp(
            50f + (float)restaurant.Hr.PersoneelZorg / 100f,
            0f, 100f);
    }

    private float BerekenKlantTevredenheid(Restaurant restaurant)
    {
        return Math.Clamp(
            (restaurant.Keuken.ChefKwaliteit
            + restaurant.Keuken.IngredientenKwaliteit
            + restaurant.Vloer.ObersKwaliteit) / 3f * 10f,
            0f, 100f);
    }

    private float BerekenHygiene(Restaurant restaurant)
    {
        return Math.Clamp(
            restaurant.Keuken.ApparatuurKwaliteit * 10f,
            0f, 100f);
    }

    private int BerekenCapaciteit(Restaurant restaurant)
    {
        return Math.Max(0, Math.Min(
            restaurant.Keuken.ChefAantal * 20,
            restaurant.Vloer.ObersAantal * 30));
    }

    private int BerekenAantalKlanten(
        Restaurant restaurant, int capaciteit)
    {
        var vraag = 50m
            + restaurant.Sales.Advertenties / 10m
            + restaurant.Sales.Events / 20m;

        return (int)Math.Clamp(vraag, 0m, (decimal)capaciteit);
    }

    private decimal BerekenSalarisKosten(Restaurant restaurant)
    {
        return restaurant.Keuken.ChefAantal * 2000m
            + restaurant.Vloer.ObersAantal * 1500m
            + restaurant.Sales.SalesStaffSalaris;
    }

    private decimal BerekenTotaleKosten(
        Restaurant restaurant, decimal salarisKosten)
    {
        return salarisKosten
            + restaurant.Keuken.IngredientenHoeveelheid
            + restaurant.Sales.Advertenties
            + restaurant.Sales.Events
            + restaurant.Hr.Trainingsbudget
            + restaurant.Hr.Personeelsvoorzieningen
            + restaurant.Hr.PersoneelZorg;
    }

    private decimal BerekenTotaleInkomsten(
        Restaurant restaurant, int aantalKlanten)
    {
        var korting = Math.Clamp(
            (decimal)restaurant.Sales.KortingPercentage,
            0m, 100m);

        return aantalKlanten
            * restaurant.Sales.GemiddeldePrijs
            * (1m - korting / 100m);
    }
}