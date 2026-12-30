
using RestaurantSim.Services;

namespace RestaurantSim.Endpoints;

public static class TeamKpiObjectiveEndpoints
{
    public static IEndpointRouteBuilder MapTeamKpiObjectiveEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/teams/{joinCode}/kpi-objectives", async (
            string joinCode,
            SaveTeamKpiObjectivesRequest request,
            TeamKpiObjectiveService service,
            CancellationToken cancellationToken) =>
        {
            if (request.GekozenDoelen is null)
            {
                return Results.BadRequest(new
                {
                    error = "KPI objectives are required."
                });
            }

            try
            {
                var result = await service.SaveAsync(
                    joinCode,
                    request.GekozenDoelen,
                    cancellationToken);

                return result is null
                    ? Results.NotFound(new
                    {
                        error = "No team was found for this code."
                    })
                    : Results.Ok(result);
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new
                {
                    error = exception.Message
                });
            }
        })
        .AllowAnonymous();

        endpoints.MapGet("/teams/{joinCode}/kpi-objectives", async (
            string joinCode,
            TeamKpiObjectiveService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetAsync(
                joinCode,
                cancellationToken);

            return result is null
                ? Results.NotFound(new
                {
                    error = "Team not found or three KPI objectives have not been selected."
                })
                : Results.Ok(result);
        })
        .AllowAnonymous();

        return endpoints;
    }
}

public sealed record SaveTeamKpiObjectivesRequest(
    int[] GekozenDoelen);
