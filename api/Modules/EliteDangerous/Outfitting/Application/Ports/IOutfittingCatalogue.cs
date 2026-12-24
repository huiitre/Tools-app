using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;

public interface IOutfittingCatalogue
{
    Task<OutfittingReference> Read();
}
