namespace RestaurantSim.Models;

public class GameSession
{
    public int Id { get; set; }

    public string JoinCode { get; set; } = string.Empty;

    public string CreatorId { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? PausedAtUtc { get; set; }

    public int ResumeCount { get; set; }

    public DateTime? FinishedAtUtc { get; set; }

    public List<Team> Teams { get; set; } = [];
}