using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RestaurantSim.Services;
using RestaurantSim.DTO;
using Microsoft.EntityFrameworkCore;

namespace RestaurantSim.Endpoints;

public static class SessionEndpoints
{
    public static IEndpointRouteBuilder MapSessionEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/sessions", async (
            [FromBody] CreateSessionRequest request,
            ClaimsPrincipal user,
            GameSessionService service,
            CancellationToken cancellationToken) =>
        {
            var creatorId =
                user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (creatorId is null)
            {
                return Results.Unauthorized();
            }

            try
            {
                var session = await service.CreateAsync(
                    creatorId,
                    request,
                    cancellationToken);

                var response = new CreateSessionResponse(
                    session.Id,
                    session.CreatedAtUtc,
                    session.StartedAtUtc,
                    session.Teams
                        .Select(team => new CreatedTeamResponse(
                            team.Id,
                            team.Name,
                            team.JoinCode,
                            team.ProfileNumber,
                            team.Members
                                .Select(member => member.Name)
                                .ToList()))
                        .ToList());

                return Results.Json(
                    response,
                    statusCode: StatusCodes.Status201Created);
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new
                {
                    error = exception.Message
                });
            }
        })
        .RequireAuthorization();

        endpoints.MapGet("/sessions/{sessionId:int}/teams", async (
            int sessionId,
            GameSessionService service,
            CancellationToken cancellationToken) =>
        {
            var teams = await service.GetSessionTeamsAsync(
                sessionId,
                cancellationToken);

            if (teams is null)
            {
                return Results.NotFound(new
                {
                    error = "The session was not found."
                });
            }

            var response = teams
                .Select(team => new SessionTeamResponse(
                    team.Id,
                    team.Name,
                    team.ProfileNumber,
                    team.Members
                        .Select(member => new TeamMemberResponse(
                            member.Id,
                            member.Name))
                        .ToList()))
                .ToList();

            return Results.Ok(response);
        })
        .AllowAnonymous();

        endpoints.MapPost("/sessions/{sessionId:int}/start", async (
            int sessionId,
            ClaimsPrincipal user,
            GameSessionService service,
            CancellationToken cancellationToken) =>
        {
            var creatorId =
                user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (creatorId is null)
            {
                return Results.Unauthorized();
            }

            try
            {
                var session = await service.StartSessionAsync(
                    sessionId,
                    creatorId,
                    cancellationToken);

                if (session is null)
                {
                    return Results.NotFound(new
                    {
                        error = "The session was not found."
                    });
                }

                return Results.Ok(new
                {
                    startedAtUtc = session.StartedAtUtc
                });
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new
                {
                    error = exception.Message
                });
            }
        })
        .RequireAuthorization();

        var controls = endpoints
            .MapGroup("/sessions/{sessionId:int}")
            .RequireAuthorization()
            .AddEndpointFilter(async (context, next) =>
            {
                try
                {
                    return await next(context);
                }
                catch (SessionConflictException ex)
                {
                    return Results.Conflict(new
                    {
                        error = ex.Message
                    });
                }
                catch (DbUpdateConcurrencyException)
                {
                    return Results.Conflict(new
                    {
                        error = "Session changed. Refresh and try again."
                    });
                }
            });

        controls.MapPost("/pause", async (
            int sessionId,
            ClaimsPrincipal user,
            GameSessionService service,
            CancellationToken ct) =>
        {
            var owner = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (owner is null)
            {
                return Results.Unauthorized();
            }

            return await service.PauseSessionAsync(
                sessionId,
                owner,
                ct)
                    ? Results.NoContent()
                    : Results.NotFound();
        });

        controls.MapPost("/resume", async (
            int sessionId,
            ClaimsPrincipal user,
            GameSessionService service,
            CancellationToken ct) =>
        {
            var owner = user.FindFirstValue(
            ClaimTypes.NameIdentifier);

            if (owner is null)
            {
                return Results.Unauthorized();
            }

            return await service.ResumeSessionAsync(
                sessionId,
                owner,
                ct)
                    ? Results.NoContent()
                    : Results.NotFound();
        });

        endpoints.MapGet("/sessions/paused", async (
            ClaimsPrincipal user,
            GameSessionService service,
            CancellationToken ct) =>
        {
            var owner = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (owner is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(
                await service.GetPausedSessionsAsync(
                    owner,
                    ct));
        })
        .RequireAuthorization();

        endpoints.MapDelete("/sessions/{sessionId:int}", async (
            int sessionId,
            ClaimsPrincipal user,
            GameSessionService service,
            CancellationToken cancellationToken) =>
        {
            var creatorId =
                user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (creatorId is null)
            {
                return Results.Unauthorized();
            }

            var stopped = await service.StopSessionAsync(
                sessionId,
                creatorId,
                cancellationToken);

            return stopped
                ? Results.NoContent()
                : Results.NotFound();
        })
        .RequireAuthorization();

        return endpoints;
    }
}