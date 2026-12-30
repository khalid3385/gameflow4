using RestaurantSim.Services;

namespace RestaurantSim.Endpoints;

public static class RestaurantProfileEndpoints
{
    public static void MapRestaurantProfileEndpoints(this WebApplication app)
    {
        app.MapPost(
            "/restaurant-profiles/{profielnummer:int}/calculate",
            (int profielnummer,
             BerekenProfielRequest request,
             RestaurantProfileService profileService) =>
            {
                if (request.GekozenDoelen is null ||
                    request.GekozenDoelen.Length != 3 ||
                    request.GekozenDoelen.Distinct().Count() != 3 ||
                    request.GekozenDoelen.Any(index => index < 0 || index >= 10))
                {
                    return Results.BadRequest(new
                    {
                        message = "Kies precies 3 verschillende doelstellingen. Gebruik indices van 0 tot en met 9."
                    });
                }

                try
                {
                    var resultaat = profileService.Bereken(
                        profielnummer,
                        request.GekozenDoelen);

                    return Results.Ok(resultaat);
                }
                catch (ArgumentException exception)
                {
                    return Results.BadRequest(new
                    {
                        message = exception.Message
                    });
                }
            });
    }
}

public sealed record BerekenProfielRequest(int[] GekozenDoelen);
