using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FrenchNames.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FrenchNames.Domain;

namespace Tools.Api.Modules.EliteDangerous.FrenchNames.Application.Usecases;

// Ajoute aux données de référence les noms français rencontrés dans le journal du jeu.
public sealed class LearnFrenchNamesUseCase(
    UseCaseAuthorizer authorizer,
    IFrenchNameRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<int> Execute(IReadOnlyCollection<FrenchName> names)
    {
        // « $… » : texte que le jeu n'a pas su traduire.
        if (names.Any(name => string.IsNullOrWhiteSpace(name.Symbol) || string.IsNullOrWhiteSpace(name.Name) || name.Name.StartsWith('$')))
        {
            throw AppException.Validation("FRENCH_NAME_INVALID", "Un nom français ou son symbole est vide ou non traduit.");
        }
        return repository.FillMissing(names);
    }
}
