namespace RestaurantSim.Models.restaurant;

public class RestaurantStatistieken
{
    // Tevredenheid (bijv. 0–100)
    public float ChefTevredenheid { get; set; }
    public float ObersTevredenheid { get; set; }
    public float SalesStaffTevredenheid { get; set; }
    public float KlantTevredenheid { get; set; }

    // Operationeel
    public float Hygiene { get; set; }
    public int AantalKlanten { get; set; }
    public int Capaciteit { get; set; }

    // Financieel (berekend per tick/maand)
    public decimal TotaleKosten { get; set; }
    public decimal TotaleInkomsten { get; set; }
    public decimal SalarisKosten { get; set; }
}