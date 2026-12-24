namespace RestaurantSim.Models;

public class TeamProfielWaarde
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    public string KpiNaam { get; set; } = string.Empty;

    public int Beginwaarde { get; set; }

    public bool IsGekozen { get; set; }
}