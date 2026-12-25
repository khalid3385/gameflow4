using System.Security.Claims;
using RestaurantSim.Services;
using RestaurantSim.DTO;

namespace RestaurantSim.Endpoints;

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this WebApplication app)
    {
        // Host dashboard.
        app.MapGet(
            "/sessions/{gameSessionId:int}/dashboard",
            GetHostDashboardAsync
        ).RequireAuthorization();

        // Player dashboard.
        app.MapPost(
            "/teams/dashboard",
            GetPlayerDashboardAsync
        ).AllowAnonymous();

        // Final results.
        app.MapPost(
            "/teams/final-results",
            GetFinalResultsAsync
        ).AllowAnonymous();
    }

    private static async Task<IResult> GetHostDashboardAsync(
        int gameSessionId,
        ClaimsPrincipal user,
        DashboardService service)
    {
        var userId = user.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId == null)
            return Results.Unauthorized();

        var dashboard = await service.GetHostDashboardAsync(
            gameSessionId,
            userId);

        if (dashboard == null)
            return Results.NotFound();

        return Results.Ok(dashboard);
    }

    private static async Task<IResult> GetPlayerDashboardAsync(
        JoinTeamRequest request,
        DashboardService service)
    {
        var joinCode = request.JoinCode?.Trim();

        if (!IsValidJoinCode(joinCode))
            return Results.BadRequest(new
            {
                error = "A valid team code is required."
            });

        var dashboard = await service.GetPlayerDashboardAsync(
            joinCode!);

        if (dashboard == null)
            return Results.NotFound();

        return Results.Ok(dashboard);
    }

    private static async Task<IResult> GetFinalResultsAsync(
        JoinTeamRequest request,
        DashboardService service)
    {
        var joinCode = request.JoinCode?.Trim();

        if (!IsValidJoinCode(joinCode))
            return Results.BadRequest(new
            {
                error = "A valid team code is required."
            });

        var dashboard = await service.GetPlayerDashboardAsync(
            joinCode!,
            finalResults: true);

        if (dashboard == null)
            return Results.NotFound();

        return Results.Ok(dashboard);
    }

    private static bool IsValidJoinCode(string? joinCode)
    {
        return !string.IsNullOrWhiteSpace(joinCode)
            && joinCode.Length == 6
            && joinCode.All(c => c >= '0' && c <= '9');
    }
}