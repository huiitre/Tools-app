using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Views;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application.Usecases;

// Systèmes les plus proches où agir pour une Puissance. Départ : la position donnée, sinon celle du système nommé.
// systemName : système imposé par une mission, rendu seul, quels que soient l'objectif et l'état.
public sealed class SearchPowerplaySystemsUseCase(UseCaseAuthorizer authorizer, IPowerplaySearchRepository repository)
    : SecuredUseCase(authorizer)
{
    private const int MaxSystems = 100;

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<PowerplaySearchResultView> Execute(
        PowerplaySearch search, string? systemName, string? originName, GalacticPosition? originPosition)
    {
        search.Validate();
        var origin = originPosition ?? await FindOrigin(originName);
        if (!string.IsNullOrWhiteSpace(systemName))
        {
            return new PowerplaySearchResultView(origin, null, [PowerplaySystemView.From(await FindSystem(systemName))]);
        }

        var check = search.Check(await repository.FindOrigin(search, origin));
        var systems = await repository.FindNearest(search, origin, MaxSystems);
        return new PowerplaySearchResultView(origin, OriginCheckView.From(check), systems.ConvertAll(PowerplaySystemView.From));
    }

    private async Task<SystemPowerplay> FindSystem(string name) =>
        await repository.FindByName(name.Trim())
            ?? throw AppException.Validation("POWERPLAY_SYSTEM_UNKNOWN", "Aucun relevé Powerplay pour ce système.");

    private async Task<GalacticPosition> FindOrigin(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw AppException.Validation("POWERPLAY_ORIGIN_REQUIRED", "Le système de départ est obligatoire.");
        return await repository.FindPosition(name.Trim())
            ?? throw AppException.Validation("POWERPLAY_ORIGIN_UNKNOWN", "Système de départ inconnu : choisis un système habité.");
    }
}
