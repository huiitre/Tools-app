using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.GameTexts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.GameTexts.Domain;

namespace Tools.Api.Modules.EliteDangerous.GameTexts.Application.Usecases;

// Textes du jeu dans une langue, pour traduire au front tout ce qui n'est ni un objet ni un module.
public sealed class ListGameTextsUseCase(UseCaseAuthorizer authorizer, IGameTextRepository repository) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<GameText>> Execute(string language) => repository.List(language);
}
