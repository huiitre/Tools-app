using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Breeds.Application.Ports;
using Tools.Api.Modules.Dofus.Breeds.Application.Views;

namespace Tools.Api.Modules.Dofus.Breeds.Application.Usecases;

public sealed class ListBreedsUseCase(
    UseCaseAuthorizer authorizer,
    IBreedRepository breedRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task<List<BreedView>> Execute(int gameVersionId)
    {
        return breedRepository.FindAllByGameVersionId(gameVersionId);
    }
}
