// Root entity

using System.Text.Json.Serialization;

namespace RestaurantSim.Models.restaurant;

public class Restaurant
{
    public int Id { get; set; }
    public string Naam { get; set; } = string.Empty;
    public decimal Kas { get; set; }

    // Foreign key naar Team (1-to-1)
    public int TeamId { get; set; }
    [JsonIgnore] // reference error voorkomen
    public Team Team { get; set; } = null!;

    // Aanpasbare waardes per rol
    public KeukenInstellingen Keuken { get; set; } = new();
    public VloerInstellingen Vloer { get; set; } = new();
    public SalesInstellingen Sales { get; set; } = new();
    public HrInstellingen Hr { get; set; } = new();
    public FinancienInstellingen Financien { get; set; } = new();

    // Beïnvloede waardes (huidige status)
    public RestaurantStatistieken Statistieken { get; set; } = new();
}