using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.Endpoints;
using RestaurantSim.EndPoints;
using RestaurantSim.Hubs;
using RestaurantSim.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing or empty.");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sqlOptions => sqlOptions.EnableRetryOnFailure()));

builder.Services.AddAuthorization();

builder.Services
    .AddIdentityApiEndpoints<IdentityUser>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddScoped<GameSessionService>();

// TEMPORARY: Used by the development preview.
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<RestaurantBerekeningService>();
}

builder.Services.AddSignalR();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();

 // TEMPORARY: Development-only calculation endpoint.
    app.MapRestaurantPreviewEndpoints();
//.................
}
else
{
    // Local development uses HTTP through the Vite proxy.
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapSessionEndpoints();
RestaurantEndpoints.MapTeamEndpoints(app);

app.MapHub<SessionMembersHub>(
    "/hubs/session-members",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    })
    .RequireAuthorization();

app.Run();