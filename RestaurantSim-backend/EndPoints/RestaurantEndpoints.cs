using RestaurantSim.Data;
using RestaurantSim.Models.restaurant;

namespace RestaurantSim.EndPoints;

public static class RestaurantEndpoints
{
    public static void MapTeamEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/restaurants/{id:int}");

        // 1. Restaurant en statistieken ophalen
        group.MapGet("/", async (int id, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            return restaurant is not null ? Results.Ok(restaurant) : Results.NotFound();
        });

        group.MapGet("/statistieken", async (int id, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            return restaurant is not null ? Results.Ok(restaurant.Statistieken) : Results.NotFound();
        });

        // 2. Instellingen per afdeling bijwerken (PUT)
        group.MapPut("/keuken", async (int id, KeukenInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            if (restaurant is null) return Results.NotFound();

            restaurant.Keuken = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Keuken);
        });

        group.MapPut("/vloer", async (int id, VloerInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            if (restaurant is null) return Results.NotFound();

            restaurant.Vloer = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Vloer);
        });

        group.MapPut("/sales", async (int id, SalesInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            if (restaurant is null) return Results.NotFound();

            restaurant.Sales = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Sales);
        });

        group.MapPut("/hr", async (int id, HrInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            if (restaurant is null) return Results.NotFound();

            restaurant.Hr = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Hr);
        });

        // 3. Financiën acties (POST)
        group.MapPost("/financien/lening", async (int id, BedragRequest req, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            if (restaurant is null) return Results.NotFound();
            if (req.Bedrag <= 0) return Results.BadRequest("Bedrag moet groter zijn dan 0.");

            restaurant.Financien.LeningAanvragen += req.Bedrag;
            restaurant.Kas += req.Bedrag;
            await db.SaveChangesAsync();

            return Results.Ok(new { restaurant.Kas, restaurant.Financien });
        });

        group.MapPost("/financien/aflossen", async (int id, BedragRequest req, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FindAsync(id);
            if (restaurant is null) return Results.NotFound();
            if (req.Bedrag <= 0 || req.Bedrag > restaurant.Kas)
                return Results.BadRequest("Ongeldig bedrag of onvoldoende kas.");

            restaurant.Financien.Aflossen += req.Bedrag;
            restaurant.Kas -= req.Bedrag;
            await db.SaveChangesAsync();

            return Results.Ok(new { restaurant.Kas, restaurant.Financien });
        });

    }
}

public record BedragRequest(decimal Bedrag);