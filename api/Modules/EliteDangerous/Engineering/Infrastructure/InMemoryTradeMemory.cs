using System.Collections.Concurrent;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;

// En mémoire seulement : après un redémarrage de l'API, la liste est simplement recalculée.
public sealed class InMemoryTradeMemory : ITradeMemory
{
    private readonly ConcurrentDictionary<ShoppingView, AnnouncedTrades> _announced = new();

    public AnnouncedTrades? Find(ShoppingView view) => _announced.GetValueOrDefault(view);

    public void Save(ShoppingView view, AnnouncedTrades announced) => _announced[view] = announced;
}
