using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;

// Lecture des marchés relevés. Écartés : les chantiers de colonisation, temporaires, et les bases où l'on se bat.
public interface IStationOfferRepository
{
    // Marchandises rares en stock, de la station la plus proche à la plus lointaine.
    Task<List<StationOffer>> FindRareGoods(GalacticPosition from, int limit);

    // Marchandises achetées par les stations de ces systèmes à maxPrice au plus, marchés relevés depuis observedAfter : les plus
    // demandées de chaque système.
    Task<List<StationOffer>> FindCheapGoodsBuyers(
        IReadOnlyCollection<long> systemAddresses, int maxPrice, DateTime observedAfter, int limitPerSystem);

    // Stations de ces systèmes qui offrent ce service, stations spatiales d'abord, puis les plus proches de l'étoile d'arrivée. inSpace : sans les bases au sol.
    Task<List<StationPlace>> FindStations(IReadOnlyCollection<long> systemAddresses, StationService service, bool inSpace, int limitPerSystem);
}
