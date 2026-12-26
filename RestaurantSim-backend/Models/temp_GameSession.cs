namespace RestaurantSim.Models;

public class GameSession
{
    public int Id { get; set; }

    public string JoinCode { get; set; } = string.Empty;

    public string CreatorId { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    // 0 = er is nog geen ronde gestart. Elke gestarte ronde telt dit met 1 op.
    public int CurrentRound { get; set; }

    public List<Team> Teams { get; set; } = [];
}