
using RestaurantSim.Models;

namespace RestaurantSim.Services;

public sealed record RestaurantKpiResult(
    string ProfielNaam,
    IReadOnlyList<RestaurantKpiScore> Doelstellingen,
    decimal TotaalPunten
);

public sealed record RestaurantKpiScore(
    int Index,
    string Naam,
    decimal ScoreFactor,
    int Gewicht,
    decimal BehaaldePunten
);

public sealed class RestaurantKpiCalculationService
{
    private readonly RestaurantKpiThresholdService _thresholdService;

    private static readonly string[] DoelstellingNamen =
    [
        "Winst",
        "Servicesnelheid",
        "Klanttevredenheid",
        "Voedselkwaliteit",
        "Hygiëne",
        "Ordernauwkeurigheid",
        "Capaciteitsbenutting",
        "Personeelstevredenheid",
        "Reputatie",
        "Voedselverspilling"
    ];

    public RestaurantKpiCalculationService(
        RestaurantKpiThresholdService thresholdService)
    {
        _thresholdService = thresholdService;
    }

    public RestaurantKpiResult Bereken(
        int profielnummer,
        IReadOnlyList<int> gewichten,
        RestaurantKpiInput input)
    {
        if (gewichten.Count != 10)
        {
            throw new ArgumentException(
                "Er moeten precies 10 gewichten worden aangeleverd.",
                nameof(gewichten)
            );
        }

        if (gewichten.Any(g => g < 0) || gewichten.Sum() != 100)
        {
            throw new ArgumentException(
                "De gewichten moeten samen precies 100 punten zijn.",
                nameof(gewichten)
            );
        }

        var drempels = _thresholdService.GetDrempels(profielnummer);

        var factoren = new decimal[]
        {
            BerekenWinst(input.WinstmargePercentage, drempels.WinstmargeDoel),
            BerekenServicesnelheid(
                input.Servicesnelheid,
                drempels.ServicesnelheidGoed,
                drempels.ServicesnelheidSlecht,
                profielnummer
            ),
            PercentageFactor(input.Klanttevredenheid),
            PercentageFactor(input.Voedselkwaliteit),
            BerekenHygiëne(input.Hygiene, drempels.HygieneOndergrens, drempels.HygieneDoel),
            BerekenNauwkeurigheid(
                input.Ordernauwkeurigheid,
                drempels.NauwkeurigheidOndergrens,
                drempels.NauwkeurigheidDoel
            ),
            BerekenCapaciteit(
                input.Capaciteitsbenutting,
                drempels.IdealeCapaciteitsbenutting
            ),
            PercentageFactor(input.Personeelstevredenheid),
            PercentageFactor(input.Reputatie),
            BerekenVoedselverspilling(
                input.Voedselverspilling,
                drempels.VoedselverspillingDoel
            )
        };

        var resultaten = new List<RestaurantKpiScore>();

        for (var i = 0; i < 10; i++)
        {
            var behaaldePunten = factoren[i] * gewichten[i];

            resultaten.Add(new RestaurantKpiScore(
                i,
                DoelstellingNamen[i],
                factoren[i],
                gewichten[i],
                behaaldePunten
            ));
        }

        return new RestaurantKpiResult(
            drempels.ProfielNaam,
            resultaten,
            resultaten.Sum(r => r.BehaaldePunten)
        );
    }

    private static decimal BerekenWinst(
        decimal winstmarge,
        decimal doel)
    {
        return Clamp(winstmarge / doel);
    }

    private static decimal BerekenServicesnelheid(
        decimal actueleWaarde,
        decimal goed,
        decimal slecht,
        int profielnummer)
    {
        // Catering gebruikt het percentage opdrachten dat op tijd is geleverd.
        // Het percentage wordt rechtstreeks omgerekend naar een factor.
        if (profielnummer == 8)
        {
            return PercentageFactor(actueleWaarde);
        }

        // Bij de andere restauranttypen geldt:
        // sneller dan of gelijk aan de goede tijd = 1.
        // Langzamer dan of gelijk aan de slechte tijd = 0.
        return Clamp((slecht - actueleWaarde) / (slecht - goed));
    }

    private static decimal PercentageFactor(decimal percentage)
    {
        return Clamp(percentage / 100m);
    }

    private static decimal BerekenHygiëne(
        decimal actueleWaarde,
        decimal ondergrens,
        decimal doel)
    {
        return Clamp((actueleWaarde - ondergrens) / (doel - ondergrens));
    }

    private static decimal BerekenNauwkeurigheid(
        decimal actueleWaarde,
        decimal ondergrens,
        decimal doel)
    {
        return Clamp((actueleWaarde - ondergrens) / (doel - ondergrens));
    }

    private static decimal BerekenCapaciteit(
        decimal actueleWaarde,
        decimal ideaal)
    {
        var maximaleAfwijking = Math.Max(ideaal, 100m - ideaal);
        var afwijking = Math.Abs(actueleWaarde - ideaal);

        return Math.Max(0m, 1m - afwijking / maximaleAfwijking);
    }

    private static decimal BerekenVoedselverspilling(
        decimal actueleWaarde,
        decimal doel)
    {
        return Clamp((100m - actueleWaarde) / (100m - doel));
    }

    private static decimal Clamp(decimal waarde)
    {
        return Math.Max(0m, Math.Min(1m, waarde));
    }
}
