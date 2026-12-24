
namespace RestaurantSim.Services;

// Berekent de aangepaste gewichten van een restaurantprofiel.
// De volgorde van de gewichten komt overeen met de tien doelstellingen.
public sealed class RestaurantProfileService
{
    private const int AantalDoelstellingen = 10;
    private const int AantalGekozenDoelen = 3;
    private const int BonusPerDoel = 7;
    private const int MinimumGewicht = 2;
    private const int TotaalTeVerdelen = 21;

    private static readonly string[] Doelstellingen =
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

    private static readonly Dictionary<int, RestaurantProfiel> Profielen = new()
    {
        [1] = new("Fast Food", [18, 16, 14, 12, 12, 10, 8, 5, 3, 2]),
        [2] = new("Fine Dining", [12, 4, 18, 20, 15, 6, 4, 5, 12, 4]),
        [3] = new("Casual Dining", [17, 8, 14, 14, 10, 10, 8, 6, 5, 8]),
        [4] = new("Café", [16, 10, 15, 12, 10, 7, 7, 8, 8, 7]),
        [5] = new("Bar", [20, 15, 12, 8, 7, 7, 6, 9, 10, 6]),
        [6] = new("Diner", [17, 12, 13, 13, 10, 10, 8, 6, 4, 7]),
        [7] = new("Hibachi", [14, 5, 14, 18, 15, 7, 5, 6, 11, 5]),
        [8] = new("Catering", [22, 10, 6, 11, 13, 12, 8, 5, 3, 10])
    };

    public IReadOnlyList<int> GetStartGewichten(int profielnummer)
    {
        if (!Profielen.TryGetValue(profielnummer, out var profiel))
        {
            throw new ArgumentException("Ongeldig profielnummer.");
        }

        return profiel.Gewichten.ToArray();
    }

    public ProfielResultaat Bereken(
        int profielnummer,
        IReadOnlyCollection<int> gekozenDoelen)
    {
        if (!Profielen.TryGetValue(profielnummer, out var profiel))
        {
            throw new ArgumentException("Ongeldig profielnummer.");
        }

        if (gekozenDoelen.Count != AantalGekozenDoelen ||
            gekozenDoelen.Distinct().Count() != AantalGekozenDoelen)
        {
            throw new ArgumentException(
                "Er moeten precies drie verschillende doelen gekozen worden.");
        }

        if (gekozenDoelen.Any(index =>
            index < 0 || index >= AantalDoelstellingen))
        {
            throw new ArgumentException("Ongeldige doelstellingsindex.");
        }

        var gewichten = profiel.Gewichten.ToArray();

        // De drie gekozen doelstellingen krijgen elk 7 punten erbij.
        foreach (var index in gekozenDoelen)
        {
            gewichten[index] += BonusPerDoel;
        }

        // Verdeel de 21 aftrekpunten gelijkmatig over de niet-gekozen doelstellingen.
        var resterendePunten = TotaalTeVerdelen;

        while (resterendePunten > 0)
        {
            bool puntAfgetrokken = false;

            // Loop op volgorde door alle doelstellingen.
            for (int i = 0; i < AantalDoelstellingen; i++)
            {
                // Sla gekozen doelstellingen over.
                if (gekozenDoelen.Contains(i))
                {
                    continue;
                }

                // Sla doelstellingen over die het minimum al hebben bereikt.
                if (gewichten[i] <= MinimumGewicht)
                {
                    continue;
                }

                // Trek één punt af.
                gewichten[i]--;
                resterendePunten--;
                puntAfgetrokken = true;

                // Stop zodra alle 21 punten zijn verdeeld.
                if (resterendePunten == 0)
                {
                    break;
                }
            }

            // Controleer of er nog voldoende punten afgetrokken kunnen worden.
            if (!puntAfgetrokken)
            {
                throw new InvalidOperationException(
                    "Er kunnen niet genoeg punten worden afgetrokken.");
            }
        }
        return new ProfielResultaat(
            profiel.Naam,
            Doelstellingen,
            gewichten,
            gekozenDoelen.ToArray());
    }

    private sealed record RestaurantProfiel(
        string Naam,
        int[] Gewichten);
}

public sealed record ProfielResultaat(
    string ProfielNaam,
    IReadOnlyList<string> Doelstellingen,
    IReadOnlyList<int> Gewichten,
    IReadOnlyList<int> GekozenDoelen);
