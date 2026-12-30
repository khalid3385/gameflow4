namespace RestaurantSim.DTO;

public record ProfielWaardenRequest(
    string? JoinCode,
    int[]? GekozenDoelstellingen
);