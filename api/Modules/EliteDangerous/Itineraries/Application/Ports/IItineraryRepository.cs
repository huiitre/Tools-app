using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Views;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

public interface IItineraryRepository
{
    Task<List<ItinerarySummaryView>> FindAllByUserId(long userId);
    Task<ItineraryDetailView?> FindByIdAndUserId(Guid itineraryId, long userId);
    Task<string?> FindRouteDataByIdAndUserId(Guid itineraryId, long userId);
    Task<List<Guid>> SaveAll(long userId, List<Itinerary> itineraries);
    Task UpdateProgress(Guid id, long userId, int currentSystemIndex, List<long> currentBodiesDone);
    Task Rename(Guid id, long userId, string name);
    Task Delete(Guid id, long userId);
    Task<bool> ExistsByIdAndUserId(Guid id, long userId);
    Task<int> CountByUserId(long userId);
}
