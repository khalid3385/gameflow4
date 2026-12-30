
namespace RestaurantSim.Services;

// Bevat alle prestatiedrempels van één restaurantprofiel.
// Percentages worden opgeslagen als waarden tussen 0 en 100.
// Bijvoorbeeld: 15 betekent 15%.
public sealed record RestaurantKpiThresholds(
    string ProfielNaam,
    decimal WinstmargeDoel,
    decimal ServicesnelheidGoed,
    decimal ServicesnelheidSlecht,
    decimal HygieneOndergrens,
    decimal HygieneDoel,
    decimal NauwkeurigheidOndergrens,
    decimal NauwkeurigheidDoel,
    decimal IdealeCapaciteitsbenutting,
    decimal VoedselverspillingDoel
);

public sealed class RestaurantKpiThresholdService
{
    private static readonly Dictionary<int, RestaurantKpiThresholds>
        Drempels = new()
    {
        [1] = new(
            "Fast Food",
            15m, 3m, 12m, 70m, 95m,
            80m, 98m, 85m, 15m
        ),

        [2] = new(
            "Fine Dining",
            20m, 18m, 40m, 70m, 99m,
            80m, 99m, 70m, 10m
        ),

        [3] = new(
            "Casual Dining",
            16m, 8m, 25m, 70m, 96m,
            80m, 97m, 80m, 15m
        ),

        [4] = new(
            "Café",
            15m, 5m, 18m, 70m, 95m,
            80m, 97m, 75m, 12m
        ),

        [5] = new(
            "Bar",
            20m, 2m, 10m, 70m, 93m,
            80m, 96m, 85m, 12m
        ),

        [6] = new(
            "Diner",
            15m, 5m, 20m, 70m, 95m,
            80m, 97m, 82m, 15m
        ),

        [7] = new(
            "Hibachi",
            18m, 15m, 35m, 70m, 99m,
            80m, 99m, 75m, 10m
        ),

        [8] = new(
            "Catering",
            18m, 90m, 60m, 70m, 99m,
            80m, 99m, 80m, 10m
        )
    };

    public RestaurantKpiThresholds GetDrempels(int profielnummer)
    {
        if (!Drempels.TryGetValue(profielnummer, out var drempels))
        {
            throw new ArgumentException(
                "Ongeldig restaurantprofielnummer.",
                nameof(profielnummer)
            );
        }

        return drempels;
    }
}
