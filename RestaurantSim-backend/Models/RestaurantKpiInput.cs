
namespace RestaurantSim.Models;

// De actuele prestaties van een restaurant.
// Alle percentages worden aangeleverd als waarden tussen 0 en 100.
// Servicesnelheid is normaal gesproken in minuten.
// Bij Catering is servicesnelheid het percentage op tijd geleverde opdrachten.
public sealed record RestaurantKpiInput(
    decimal WinstmargePercentage,
    decimal Servicesnelheid,
    decimal Klanttevredenheid,
    decimal Voedselkwaliteit,
    decimal Hygiene,
    decimal Ordernauwkeurigheid,
    decimal Capaciteitsbenutting,
    decimal Personeelstevredenheid,
    decimal Reputatie,
    decimal Voedselverspilling
);
