using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;

// Dernier état des stations et de leurs marchés. Un relevé plus ancien que celui en base ne l'écrase jamais.
public interface IStationMarketRepository
{
    Task SaveStation(Station station);

    // Crée la station si aucun amarrage ne l'a encore fait connaître.
    Task SaveMarket(StationMarket market);
}
