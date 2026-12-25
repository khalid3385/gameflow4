namespace RestaurantSim.Services;

public static class ProfielService
{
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

    private static readonly Dictionary<int, int[]> Beginwaarden = new()
    {
        [1] = [18, 16, 14, 12, 12, 10, 8, 5, 3, 2],
        [2] = [12, 4, 18, 20, 15, 6, 4, 5, 12, 4],
        [3] = [17, 8, 14, 14, 10, 10, 8, 6, 5, 8],
        [4] = [16, 10, 15, 12, 10, 7, 7, 8, 8, 7],
        [5] = [20, 15, 12, 8, 7, 7, 6, 9, 10, 6],
        [6] = [17, 12, 13, 13, 10, 10, 8, 6, 4, 7],
        [7] = [14, 5, 14, 18, 15, 7, 5, 6, 11, 5],
        [8] = [22, 10, 6, 11, 13, 12, 8, 5, 3, 10]
    };

    public static Dictionary<string, int> Bereken(
        int profielNummer,
        int[] gekozenDoelstellingen)
    {
        // Controleer of het restaurantprofiel bestaat.
        if (!Beginwaarden.TryGetValue(profielNummer, out var begin))
            throw new ArgumentException("Ongeldig restaurantprofiel.");

        // Controleer of drie verschillende doelstellingen zijn gekozen.
        if (gekozenDoelstellingen == null ||
            gekozenDoelstellingen.Length != 3 ||
            gekozenDoelstellingen.Distinct().Count() != 3 ||
            gekozenDoelstellingen.Any(i => i < 0 || i >= 10))
        {
            throw new ArgumentException(
                "Kies precies drie geldige doelstellingen.");
        }

        // Kopieer de oorspronkelijke waarden.
        var waarden = begin.ToArray();

        // Geef de gekozen doelstellingen 7 extra punten.
        foreach (var index in gekozenDoelstellingen)
        {
            waarden[index] += 7;
        }

        int resterendePunten = 21;

        var beschikbarePunten = Enumerable.Range(0, waarden.Length)
            .Where(i => !gekozenDoelstellingen.Contains(i))
            .Sum(i => Math.Max(0, waarden[i] - 2));

        if (beschikbarePunten < resterendePunten)
            throw new ArgumentException("Deze verdeling is niet mogelijk.");

        // Verwijder 21 punten van de hoogste niet-gekozen waarden.
        while (resterendePunten > 0)
        {
            var indices = Enumerable.Range(0, waarden.Length)
                .Where(i => !gekozenDoelstellingen.Contains(i)
                         && waarden[i] > 2)
                .ToList();

            int hoogsteWaarde = indices.Max(i => waarden[i]);

            var hoogsteIndices = indices
                .Where(i => waarden[i] == hoogsteWaarde)
                .ToList();

            foreach (var index in hoogsteIndices)
            {
                if (resterendePunten == 0)
                    break;

                waarden[index]--;
                resterendePunten--;
            }
        }

        return Doelstellingen
            .Select((naam, index) => new
            {
                Naam = naam,
                Waarde = waarden[index]
            })
            .ToDictionary(item => item.Naam, item => item.Waarde);
    }


    public static string GetDoelstelling(int index)
{
    return Doelstellingen[index];
}





}
