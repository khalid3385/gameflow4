
namespace RestaurantSim.Models;

public class TeamKpiObjective
{
    public int Id { get; set; }

    public int TeamId { get; set; }

    public int ObjectiveIndex { get; set; }

    public Team Team { get; set; } = null!;
}
