namespace RestaurantSim.DTO;

public record PausedSessionResponse(
    int Id,
    DateTime PausedAtUtc,
    List<string> TeamNames);