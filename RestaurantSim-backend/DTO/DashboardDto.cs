namespace RestaurantSim.DTO;

public record DashboardTeamDto(
    int Id,
    int GameSessionId,
    string Name,
    int ProfileNumber,
    string Strategie,
    int Punten
);

public record DashboardRoundDto(
    int Id,
    int GameSessionId,
    int RondeNummer,
    string RondeStatus,
    int? EventId
);

public record DashboardKpiDto(
    int Id,
    string KpiNaam,
    decimal Waarde,
    int TeamId,
    int RondeId
);

public record DashboardGoalDto(
    int Id,
    int TeamId,
    string Description,
    bool IsChosen
);

public record DashboardDecisionDto(
    int Id,
    string Aspect,
    string Keuze,
    int RondeId,
    int TeamId
);

public record DashboardEventDto(
    int Id,
    string Naam,
    string Beschrijving,
    string Effect,
    int GameSessionId
);

public record DashboardFeedbackDto(
    int Id,
    string FeedbackTekst,
    int TeamId,
    int RondeId
);


public record DashboardProfielWaardeDto(
    int Id,
    int TeamId,
    string KpiNaam,
    int Beginwaarde,
    bool IsGekozen
);

public record DashboardResponseDto(
    int GameSessionId,
    List<DashboardTeamDto> Teams,
    List<DashboardRoundDto> Rounds,
    List<DashboardKpiDto> Kpis,
    List<DashboardGoalDto> Goals,
    List<DashboardDecisionDto> Decisions,
    List<DashboardEventDto> Events,
    List<DashboardFeedbackDto> Feedback,
    List<DashboardProfielWaardeDto> ProfielWaarden,
    bool CompetitionFinished
);