using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.Models.restaurant;

namespace RestaurantSim.EndPoints;

public static class RestaurantEndpoints
{
    public static void MapRestaurantEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/restaurants/{teamId:int}");

        // 1. Restaurant en statistieken ophalen
        group.MapGet("/", async (int teamId, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
            return restaurant is not null ? Results.Ok(restaurant) : Results.NotFound();
        });

        group.MapGet("/statistieken", async (int teamId, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
            return restaurant is not null ? Results.Ok(restaurant.Statistieken) : Results.NotFound();
        });

        // 2. Instellingen per afdeling bijwerken (PUT)
        group.MapPut("/keuken", async (int teamId, KeukenInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
            if (restaurant is null) return Results.NotFound();

            restaurant.Keuken = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Keuken);
        });

        group.MapPut("/vloer", async (int teamId, VloerInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
            if (restaurant is null) return Results.NotFound();

            restaurant.Vloer = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Vloer);
        });

        group.MapPut("/sales", async (int teamId, SalesInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
            if (restaurant is null) return Results.NotFound();

            restaurant.Sales = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Sales);
        });

        group.MapPut("/hr", async (int teamId, HrInstellingen dto, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
            if (restaurant is null) return Results.NotFound();

            restaurant.Hr = dto;
            await db.SaveChangesAsync();
            return Results.Ok(restaurant.Hr);
        });

        // 3. Financiën acties (POST)
        group.MapPost("/financien/lening", async (int teamId, BedragRequest req, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
            if (restaurant is null) return Results.NotFound();
            if (req.Bedrag <= 0) return Results.BadRequest("Bedrag moet groter zijn dan 0.");

            restaurant.Financien.LeningAanvragen += req.Bedrag;
            restaurant.Kas += req.Bedrag;
            await db.SaveChangesAsync();

            return Results.Ok(new { restaurant.Kas, restaurant.Financien });
        });

        group.MapPost("/financien/aflossen", async (int teamId, BedragRequest req, ApplicationDbContext db) =>
        {
            var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.TeamId == teamId);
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
