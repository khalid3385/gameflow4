using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestaurantSim.Data;
using RestaurantSim.Endpoints;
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
builder.Services.AddScoped<RestaurantProfileService>();
builder.Services.AddScoped<TeamKpiObjectiveService>();
builder.Services.AddScoped<RestaurantKpiThresholdService>();
builder.Services.AddScoped<RestaurantKpiCalculationService>();
builder.Services.AddScoped<TeamRestaurantKpiService>();
builder.Services.AddSignalR();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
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
app.MapTeamEndpoints();
app.MapRestaurantProfileEndpoints();
app.MapTeamKpiObjectiveEndpoints();

app.MapHub<SessionMembersHub>(
    "/hubs/session-members",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    })
    .RequireAuthorization();

app.Run();