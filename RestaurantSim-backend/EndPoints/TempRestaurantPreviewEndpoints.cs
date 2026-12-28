using RestaurantSim.Models.restaurant;
using RestaurantSim.Services;

namespace RestaurantSim.EndPoints;

// TEMPORARY: Development preview only.
public static class RestaurantPreviewEndpoints
{
    public static void MapRestaurantPreviewEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/preview/restaurant-formules", (
            RestaurantPreviewRequest request,
            RestaurantBerekeningService service) =>
        {
            if (request.Keuken is null ||
                request.Vloer is null ||
                request.Sales is null ||
                request.Hr is null)
            {
                return Results.BadRequest("Missing restaurant settings.");
            }

            var restaurant = new Restaurant
            {
                Keuken = request.Keuken,
                Vloer = request.Vloer,
                Sales = request.Sales,
                Hr = request.Hr
            };

            var resultaat = service.Bereken(restaurant);

            return Results.Ok(resultaat);
        });
    }
}

// TEMPORARY: Input for the calculation preview.
public record RestaurantPreviewRequest(
    KeukenInstellingen Keuken,
    VloerInstellingen Vloer,
    SalesInstellingen Sales,
    HrInstellingen Hr
);