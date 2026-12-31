using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Services;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Usecases;

// Lance l'import et rend la main aussitôt : il continue en tâche de fond.
public sealed class StartSpanshImportUseCase(UseCaseAuthorizer authorizer, SpanshImportRunner runner) : SecuredUseCase(authorizer)
{
    private const int MaxAllowedDays = 3650;

    protected override RoleCode RequiredRole => RoleCode.Admin;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    // maxAgeDays : 0 pour tout importer.
    public async Task<SpanshImportView> Execute(int maxAgeDays)
    {
        if (maxAgeDays is < 0 or > MaxAllowedDays)
            throw AppException.Validation("SPANSH_IMPORT_AGE_INVALID", $"L'âge maximum va de 0 à {MaxAllowedDays} jours.");

        var import = await runner.Start(CurrentUser.UserId, maxAgeDays)
            ?? throw AppException.Conflict("SPANSH_IMPORT_RUNNING", "Un import est déjà en cours.");
        return SpanshImportView.From(import, DateTime.UtcNow);
    }
}
