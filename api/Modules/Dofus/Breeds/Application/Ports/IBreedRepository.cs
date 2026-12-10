using Tools.Api.Modules.Dofus.Breeds.Application.Views;

namespace Tools.Api.Modules.Dofus.Breeds.Application.Ports;

public interface IBreedRepository
{
    // Triées par nom.
    Task<List<BreedView>> FindAllByGameVersionId(int gameVersionId);
}
