using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Services;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Views;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Usecases;

// Import en cours, sinon le dernier. Null : aucun import n'a jamais été lancé.
public sealed class GetLatestSpanshImportUseCase(
    UseCaseAuthorizer authorizer,
    SpanshImportRunner runner,
    ISpanshImportRepository repository) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Admin;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<SpanshImportView?> Execute()
    {
        var import = runner.Current ?? await repository.FindLatest();
        if (import is null) return null;

        // Encore en cours en base alors que rien ne tourne : l'API s'est arrêtée sans pouvoir écrire le bilan.
        var isOrphan = import.Status == SpanshImportStatus.Running && runner.Current is null;
        return SpanshImportView.From(isOrphan ? import with { Status = SpanshImportStatus.Interrupted } : import, DateTime.UtcNow);
    }
}
